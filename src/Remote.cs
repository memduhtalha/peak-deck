// The phone as a remote control: a small web server for the own network. It hears on one address only, that of
// the home network, and answers only those who know the secret part of the address. The code on the display tells it.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;

namespace RetroDeck
{
    public class Remote
    {
        public static IPAddress Only;                       // tests stay on this machine
        public const int FirstPort = 8790;
        const int MostGuests = 16;

        public readonly ConcurrentQueue<string> Commands = new ConcurrentQueue<string>();
        public volatile string State = "{}";                // what the phone shows, as JSON
        public volatile byte[] Cover;
        public volatile string Problem;                     // why nobody can come in
        public Func<string, string, string> Lists;          // "r" or "m" and the words to look for
        volatile byte[] screen, window;
        int screenNo, windowNo;
        long windowWatched;
        public volatile bool Dev;                           // the window mirror: a tool for the developer only
        public bool WindowWatched { get { return on && Within(Interlocked.Read(ref windowWatched), 2500); } }       // somebody looks at the whole window
        readonly object fresh = new object();

        public volatile bool Secure;                        // https: set before Start
        volatile bool tls;
        volatile bool on;
        volatile string secret = "";
        volatile IPEndPoint at;
        TcpListener listener;
        int guests;
        long seen, watched;
        volatile string last = "";
        readonly HashSet<TcpClient> open = new HashSet<TcpClient>();
        readonly Dictionary<string, long[]> strikes = new Dictionary<string, long[]>();      // who guessed wrong: how often, since when, shut out until
        const int MostGuesses = 10;

        // Whoever guesses wrong ten times in a minute is ignored for five minutes. A right code always gets in.
        bool Blocked(string who) { lock (strikes) { long[] s; return strikes.TryGetValue(who, out s) && s[2] > DateTime.UtcNow.Ticks; } }

        void Strike(string who)
        {
            lock (strikes)
            {
                long now = DateTime.UtcNow.Ticks;
                long[] s;
                if (!strikes.TryGetValue(who, out s) || now - s[1] > TimeSpan.TicksPerMinute)
                {
                    if (strikes.Count > 500) strikes.Clear();
                    strikes[who] = s = new long[] { 0, now, 0 };
                }
                if (++s[0] >= MostGuesses) s[2] = now + 5 * TimeSpan.TicksPerMinute;
            }
        }

        static long Ticks { get { return Environment.TickCount & 0x7FFFFFFF; } }
        static bool Within(long when, int ms) { return when != 0 && Math.Abs(Ticks - when) < ms; }

        public bool On { get { return on; } }
        public bool Connected { get { return on && Within(Interlocked.Read(ref seen), 5000); } }
        public bool Watched { get { return on && Within(Interlocked.Read(ref watched), 2500); } }       // somebody looks at the picture
        public string Guest { get { return last; } }
        public string Scheme { get { return tls ? "https" : "http"; } }
        public string Address { get { var a = at; return a == null ? null : a + "/" + secret; } }

        // 16 letters = 80 bits; no letters that look alike
        public static string NewSecret()
        {
            const string signs = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var raw = new byte[16];
            using (var dice = RandomNumberGenerator.Create()) dice.GetBytes(raw);
            return new string(raw.Select(b => signs[b & 31]).ToArray());
        }

        public static bool IsSecret(string s) { return s != null && s.Length == 16 && s.All(c => c >= 'A' && c <= 'Z' || c >= '2' && c <= '9'); }

        public void Start(string code)
        {
            Stop();
            secret = code;
            tls = Secure;
            lock (strikes) strikes.Clear();
            on = true;
            new Thread(Listen) { IsBackground = true, Name = "remote" }.Start();
        }

        public void Stop()
        {
            on = false;
            at = null;
            var l = listener; listener = null;
            if (l != null) l.Stop();
            lock (open) foreach (var c in open) c.Close();
            lock (fresh) Monitor.PulseAll(fresh);
            Interlocked.Exchange(ref seen, 0); Interlocked.Exchange(ref watched, 0);
        }

        static bool Private(IPAddress a)
        {
            var b = a.GetAddressBytes();
            return b.Length == 4 && (b[0] == 10 || b[0] == 127 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] >= 16 && b[1] < 32 || b[0] == 169 && b[1] == 254);
        }

        // The address in the home network: a real network card with a router, no VPN and no virtual machine.
        static IPAddress Home()
        {
            if (Only != null) return Only;
            var strange = new[] { "virtual", "hyper-v", "vpn", "tap-", "wireguard", "nordlynx", "tunnel", "vmware", "virtualbox", "bluetooth" };
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback && n.NetworkInterfaceType != NetworkInterfaceType.Tunnel && n.NetworkInterfaceType != NetworkInterfaceType.Ppp)
                .OrderBy(n => strange.Any(s => (n.Description + " " + n.Name).ToLowerInvariant().Contains(s)))         // those only when there is no other: with Hyper-V the real network runs through one
                .Select(n => n.GetIPProperties())
                .Where(p => p.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)))
                .SelectMany(p => p.UnicastAddresses).Select(u => u.Address)
                .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && Private(a));
        }

        // One certificate of its own for this installation: it makes the connection private, not known to the phone.
        static X509Certificate2 Certificate()
        {
            string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "remote-cert.pfx");
            try { if (File.Exists(file)) return new X509Certificate2(File.ReadAllBytes(file), "", X509KeyStorageFlags.Exportable); }
            catch (CryptographicException) { }          // damaged: make a new one
            byte[] pfx;
            using (var key = new RSACryptoServiceProvider(2048))
            {
                var request = new CertificateRequest("CN=PEAK", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
                request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection { new Oid("1.3.6.1.5.5.7.3.1") }, false));
                using (var made = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(5))) pfx = made.Export(X509ContentType.Pfx, "");
            }
            try { File.WriteAllBytes(file, pfx); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            return new X509Certificate2(pfx, "", X509KeyStorageFlags.Exportable);
        }

        Stream Wrap(Stream raw, X509Certificate2 cert)
        {
            if (cert == null) return raw;
            var ssl = new SslStream(raw, false);
            ssl.AuthenticateAsServer(cert, false, SslProtocols.Tls12, false);
            return ssl;
        }

        void Listen()
        {
            string mine = secret;
            X509Certificate2 cert = null;
            if (tls)
            {
                try { cert = Certificate(); }
                catch (Exception) { Problem = "No certificate|Kein Zertifikat"; return; }
            }
            TcpListener door = null;
            IPAddress here = null;
            long looked = -100000;
            try
            {
                while (on && mine == secret)
                {
                    if (Math.Abs(Ticks - looked) > 5000)           // another network, another address
                    {
                        looked = Ticks;
                        IPAddress home = null;
                        try { home = Home(); } catch (NetworkInformationException) { }
                        if (home == null || !home.Equals(here))
                        {
                            if (door != null) { door.Stop(); door = null; at = null; }
                            here = null;
                            Problem = home == null ? "No home network found|Kein Heimnetz gefunden" : null;
                            for (int i = 0; home != null && i < 10 && door == null; i++)
                            {
                                var l = new TcpListener(home, FirstPort + i) { ExclusiveAddressUse = true };
                                try { l.Start(8); } catch (SocketException) { continue; }
                                door = listener = l; here = home;
                                at = new IPEndPoint(home, FirstPort + i);
                                if (!on) { l.Stop(); return; }
                            }
                            if (home != null && door == null) Problem = "No free port|Kein freier Anschluss";
                        }
                    }
                    if (door == null) { Thread.Sleep(500); continue; }
                    if (!door.Pending()) { Thread.Sleep(Connected ? 30 : 100); continue; }
                    TcpClient guest = null;
                    try
                    {
                        guest = door.AcceptTcpClient();
                        if (Volatile.Read(ref guests) >= MostGuests || !Private(((IPEndPoint)guest.Client.RemoteEndPoint).Address)) { guest.Close(); continue; }
                    }
                    catch (SocketException) { if (guest != null) guest.Close(); if (!on) break; Thread.Sleep(50); continue; }        // it hung up at once: the door stays open for others
                    Interlocked.Increment(ref guests);
                    lock (open) open.Add(guest);
                    new Thread(() => Serve(guest, mine, cert)) { IsBackground = true, Name = "remote guest" }.Start();
                }
            }
            catch (SocketException) { }                 // the door was closed
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
            finally { if (door != null) door.Stop(); }
        }

        void Serve(TcpClient guest, string mine, X509Certificate2 cert)
        {
            try
            {
                guest.NoDelay = true;
                guest.SendTimeout = 5000;
                string who = ((IPEndPoint)guest.Client.RemoteEndPoint).Address.ToString();
                guest.ReceiveTimeout = 5000;
                using (var raw = guest.GetStream())
                using (var stream = Wrap(raw, cert))
                {
                    var buffer = new byte[12000];
                    int have = 0;
                    while (on && mine == secret)
                    {
                        // the head: at most 8000 letters, and it has to come quickly
                        int end;
                        long began = Ticks;
                        while ((end = HeadEnd(buffer, have)) < 0)
                        {
                            if (have >= 8000) return;
                            guest.ReceiveTimeout = have == 0 ? 15000 : 3000;
                            int n = stream.Read(buffer, have, 8000 - have);
                            if (n <= 0) return;
                            if (have == 0) began = Ticks;
                            have += n;
                            if (Math.Abs(Ticks - began) > 5000) return;
                        }
                        var lines = Encoding.ASCII.GetString(buffer, 0, end).Split(new[] { "\r\n" }, StringSplitOptions.None);
                        var first = lines[0].Split(' ');
                        if (first.Length != 3) return;
                        int length = 0;
                        foreach (var l in lines.Skip(1))
                        {
                            if (l.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase) && (!int.TryParse(l.Substring(15).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out length) || length > 2000)) return;
                            if (l.StartsWith("Transfer-Encoding:", StringComparison.OrdinalIgnoreCase)) return;
                        }
                        int all = end + 4 + length;
                        guest.ReceiveTimeout = 3000;
                        while (have < all) { int n = stream.Read(buffer, have, all - have); if (n <= 0) return; have += n; if (Math.Abs(Ticks - began) > 8000) return; }
                        string body = Encoding.UTF8.GetString(buffer, end + 4, length);
                        Buffer.BlockCopy(buffer, all, buffer, 0, have - all);
                        have -= all;
                        if (!Answer(stream, first[0], first[1], body, who, mine)) return;
                    }
                }
            }
            catch (IOException) { }                     // gone
            catch (AuthenticationException) { }         // a browser that does not trust the certificate yet
            catch (SocketException) { }
            catch (System.ComponentModel.Win32Exception) { }          // the secure channel refused
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
            finally
            {
                lock (open) open.Remove(guest);
                guest.Close();
                Interlocked.Decrement(ref guests);
            }
        }

        static int HeadEnd(byte[] b, int have)
        {
            for (int i = 3; i < have; i++) if (b[i] == 10 && b[i - 1] == 13 && b[i - 2] == 10 && b[i - 3] == 13) return i - 3;
            return -1;
        }

        static bool Same(string a, string b)
        {
            int wrong = a.Length ^ b.Length;
            for (int i = 0; i < a.Length && i < b.Length; i++) wrong |= a[i] ^ b[i];
            return wrong == 0;
        }

        // false = say goodbye
        bool Answer(Stream to, string how, string path, string body, string who, string mine)
        {
            string query = "";
            int ask = path.IndexOf('?');
            if (ask >= 0) { query = path.Substring(ask + 1); path = path.Substring(0, ask); }
            var parts = path.Split('/');
            if (parts.Length < 2 || parts.Length > 3 || !Same(parts[1].ToUpperInvariant(), mine))
            {
                if (Blocked(who)) return false;         // not even an answer
                Strike(who);
                Thread.Sleep(300);
                Send(to, "404 Not Found", "text/plain", new byte[0], false);
                return false;
            }
            string what = parts.Length == 3 ? parts[2] : "";
            if (how == "POST" && what == "do")
            {
                Interlocked.Exchange(ref seen, Math.Max(1, Ticks));
                if (body.Length < 200 && Commands.Count < 60) Commands.Enqueue(body);
                return Send(to, "200 OK", "text/plain", new byte[0], true);
            }
            if (how != "GET") { Send(to, "405 Method Not Allowed", "text/plain", new byte[0], false); return false; }
            if (what == "")
            {
                last = who;
                return Send(to, "200 OK", "text/html; charset=utf-8", Page, true);
            }
            if (what == "state") { last = who; Interlocked.Exchange(ref seen, Math.Max(1, Ticks)); return Send(to, "200 OK", "application/json", Encoding.UTF8.GetBytes(State), true); }
            if (what == "cover") { var c = Cover; return c == null ? Send(to, "204 No Content", null, new byte[0], true) : Send(to, "200 OK", c.Length > 2 && c[0] == 0xFF ? "image/jpeg" : c.Length > 2 && c[0] == 0x89 ? "image/png" : "application/octet-stream", c, true); }
            if (what == "screen")
            {
                Interlocked.Exchange(ref watched, Math.Max(1, Ticks));
                int known; int.TryParse(query, NumberStyles.None, CultureInfo.InvariantCulture, out known);
                byte[] picture; int no;
                lock (fresh)
                {
                    if (screenNo == known || screen == null) Monitor.Wait(fresh, 1200);       // wait for the next picture
                    picture = screen; no = screenNo;
                }
                Interlocked.Exchange(ref watched, Math.Max(1, Ticks));
                if (picture == null || no == known) return Send(to, "204 No Content", null, new byte[0], true);
                return Send(to, "200 OK", "image/png", picture, true, "X-No: " + no + "\r\n");
            }
            if (what == "window" && Dev)                            // the whole radio, as a picture that can be touched
            {
                Interlocked.Exchange(ref windowWatched, Math.Max(1, Ticks));
                Interlocked.Exchange(ref seen, Math.Max(1, Ticks));
                int known; int.TryParse(query, NumberStyles.None, CultureInfo.InvariantCulture, out known);
                byte[] picture; int no;
                lock (fresh)
                {
                    if (windowNo == known || window == null) Monitor.Wait(fresh, 1200);
                    picture = window; no = windowNo;
                }
                Interlocked.Exchange(ref windowWatched, Math.Max(1, Ticks));
                if (picture == null || no == known) return Send(to, "204 No Content", null, new byte[0], true);
                return Send(to, "200 OK", "image/jpeg", picture, true, "X-No: " + no + "\r\n");
            }
            if (what == "list")
            {
                string kind = query.Length > 0 ? query.Substring(0, 1) : "r", words = query.Length > 1 ? Uri.UnescapeDataString(query.Substring(1)) : "";
                if (words.Length > 80) words = words.Substring(0, 80);
                var lists = Lists;
                string json;
                try { json = lists == null ? "{}" : lists(kind, words); }
                catch (Exception) { json = "{\"error\":1}"; }         // the station list did not answer
                return Send(to, "200 OK", "application/json", Encoding.UTF8.GetBytes(json), true);
            }
            Send(to, "404 Not Found", "text/plain", new byte[0], false);
            return false;
        }

        public void ShowWindow(byte[] jpg) { lock (fresh) { window = jpg; windowNo = windowNo % 1000000 + 1; Monitor.PulseAll(fresh); } }

        public void Show(byte[] png) { lock (fresh) { screen = png; screenNo = screenNo % 1000000 + 1; Monitor.PulseAll(fresh); } }

        static bool Send(Stream to, string status, string type, byte[] data, bool stay, string more = "")
        {
            string head = "HTTP/1.1 " + status + "\r\n" + (type == null ? "" : "Content-Type: " + type + "\r\n") + (status.StartsWith("204") ? "" : "Content-Length: " + data.Length + "\r\n") + more
                + "Cache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nX-Content-Type-Options: nosniff\r\nX-Frame-Options: DENY\r\n"
                + "Content-Security-Policy: default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; img-src 'self' blob: data:; connect-src 'self'; base-uri 'none'; form-action 'none'\r\n"
                + "Connection: " + (stay ? "keep-alive" : "close") + "\r\n\r\n";
            var h = Encoding.ASCII.GetBytes(head);
            var all = new byte[h.Length + data.Length];
            Buffer.BlockCopy(h, 0, all, 0, h.Length);
            Buffer.BlockCopy(data, 0, all, h.Length, data.Length);
            to.Write(all, 0, all.Length);
            return stay;
        }

        static byte[] page;
        static byte[] Page
        {
            get
            {
                if (page == null)
                    using (var s = typeof(Remote).Assembly.GetManifestResourceStream("remote.html"))
                    using (var m = new MemoryStream()) { s.CopyTo(m); page = m.ToArray(); }
                return page;
            }
        }
    }

    // A QR code of the second size (25 x 25), room for 47 capital letters and digits.
    public static class Qr
    {
        public const int Size = 25;
        const string Letters = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ $%*+-./:";

        public static bool[,] Make(string text)
        {
            if (text.Length > 47 || text.Any(c => Letters.IndexOf(c) < 0)) return null;
            var bits = new List<int>();
            Action<int, int> put = (value, count) => { for (int i = count - 1; i >= 0; i--) bits.Add(value >> i & 1); };
            put(2, 4); put(text.Length, 9);
            for (int i = 0; i + 1 < text.Length; i += 2) put(Letters.IndexOf(text[i]) * 45 + Letters.IndexOf(text[i + 1]), 11);
            if (text.Length % 2 == 1) put(Letters.IndexOf(text[text.Length - 1]), 6);
            put(0, Math.Min(4, 272 - bits.Count));
            while (bits.Count % 8 != 0) bits.Add(0);
            for (int i = 0; bits.Count < 272; i++) put(i % 2 == 0 ? 0xEC : 0x11, 8);
            var data = Enumerable.Range(0, 34).Select(i => Enumerable.Range(0, 8).Aggregate(0, (a, b) => a * 2 + bits[i * 8 + b])).ToArray();
            foreach (int c in Repair(data, 10)) put(c, 8);
            bits.AddRange(new int[7]);

            bool[,] best = null;
            int least = int.MaxValue;
            for (int mask = 0; mask < 8; mask++)
            {
                var m = Draw(bits, mask);
                int bad = Ugly(m);
                if (bad < least) { least = bad; best = m; }
            }
            return best;
        }

        static int Times(int a, int b)
        {
            int r = 0;
            for (; b > 0; b >>= 1) { if ((b & 1) != 0) r ^= a; a <<= 1; if (a > 255) a ^= 0x11D; }
            return r;
        }

        // Reed-Solomon: what repairs a code with scratches
        static int[] Repair(int[] data, int count)
        {
            var g = new int[count]; g[count - 1] = 1;
            int root = 1;
            for (int i = 0; i < count; i++)
            {
                for (int j = 0; j < count; j++) g[j] = Times(g[j], root) ^ (j + 1 < count ? g[j + 1] : 0);
                root = Times(root, 2);
            }
            var r = new int[count];
            foreach (int d in data)
            {
                int f = d ^ r[0];
                for (int j = 0; j < count; j++) r[j] = (j + 1 < count ? r[j + 1] : 0) ^ Times(g[j], f);
            }
            return r;
        }

        static bool[,] Draw(List<int> bits, int mask)
        {
            var m = new bool[Size, Size];           // [row, column], true = dark
            var taken = new bool[Size, Size];
            Action<int, int, bool> set = (y, x, dark) => { if (x >= 0 && y >= 0 && x < Size && y < Size) { m[y, x] = dark; taken[y, x] = true; } };
            for (int i = 0; i < Size; i++) { set(6, i, i % 2 == 0); set(i, 6, i % 2 == 0); }
            foreach (var c in new[] { new[] { 3, 3 }, new[] { 3, Size - 4 }, new[] { Size - 4, 3 } })
                for (int dy = -4; dy <= 4; dy++) for (int dx = -4; dx <= 4; dx++) { int far = Math.Max(Math.Abs(dx), Math.Abs(dy)); set(c[0] + dy, c[1] + dx, far != 2 && far != 4); }
            for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) set(18 + dy, 18 + dx, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
            int kind = 1 << 3 | mask, rest = kind;
            for (int i = 0; i < 10; i++) rest = rest << 1 ^ (rest >> 9) * 0x537;
            int format = (kind << 10 | rest) ^ 0x5412;
            Func<int, bool> bit = i => (format >> i & 1) != 0;
            for (int i = 0; i < 6; i++) set(i, 8, bit(i));
            set(7, 8, bit(6)); set(8, 8, bit(7)); set(8, 7, bit(8));
            for (int i = 9; i < 15; i++) set(8, 14 - i, bit(i));
            for (int i = 0; i < 8; i++) set(8, Size - 1 - i, bit(i));
            for (int i = 8; i < 15; i++) set(Size - 15 + i, 8, bit(i));
            set(Size - 8, 8, true);

            int at = 0;
            for (int right = Size - 1; right > 0; right -= 2)
            {
                if (right == 6) right = 5;
                bool up = (right + 1 & 2) == 0;
                for (int step = 0; step < Size; step++)
                    for (int x = right; x > right - 2; x--)
                    {
                        int y = up ? Size - 1 - step : step;
                        if (taken[y, x]) continue;
                        m[y, x] = (at < bits.Count && bits[at] != 0) ^ Flips(mask, y, x);
                        at++;
                    }
            }
            return m;
        }

        static bool Flips(int mask, int y, int x)
        {
            switch (mask)
            {
                case 0: return (y + x) % 2 == 0;
                case 1: return y % 2 == 0;
                case 2: return x % 3 == 0;
                case 3: return (y + x) % 3 == 0;
                case 4: return (y / 2 + x / 3) % 2 == 0;
                case 5: return y * x % 2 + y * x % 3 == 0;
                case 6: return (y * x % 2 + y * x % 3) % 2 == 0;
                default: return ((y + x) % 2 + y * x % 3) % 2 == 0;
            }
        }

        // Long rows and large spots of one colour are hard to read.
        static int Ugly(bool[,] m)
        {
            int bad = 0, dark = 0;
            for (int a = 0; a < Size; a++)
                for (int way = 0; way < 2; way++)
                {
                    int run = 0;
                    for (int b = 0; b < Size; b++)
                    {
                        bool now = way == 0 ? m[a, b] : m[b, a], before = b > 0 && (way == 0 ? m[a, b - 1] : m[b - 1, a]);
                        run = b > 0 && now == before ? run + 1 : 1;
                        if (run == 5) bad += 3; else if (run > 5) bad++;
                    }
                }
            for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++)
                {
                    if (m[y, x]) dark++;
                    if (x > 0 && y > 0 && m[y, x] == m[y - 1, x] && m[y, x] == m[y, x - 1] && m[y, x] == m[y - 1, x - 1]) bad += 3;
                }
            return bad + Math.Abs(dark * 20 - Size * Size * 10) / (Size * Size) * 10;
        }
    }
}
