// Many stations send their program in small pieces (HLS). The player of Windows loses such streams after
// a few minutes, so PEAK fetches the pieces itself and hands them on as one endless stream, through an
// address only this PC can reach. Half a minute of program in reserve hides short network troubles.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace RetroDeck
{
    public class Feed
    {
        public readonly string Address;
        public volatile bool Unfit;             // a kind of stream we cannot unpack
        readonly string source;
        readonly TcpListener door;
        readonly BlockingCollection<byte[]> pieces = new BlockingCollection<byte[]>(8);
        readonly ManualResetEvent over = new ManualResetEvent(false);
        readonly string secret = Guid.NewGuid().ToString("N");
        volatile bool running = true, mpeg;
        int sound = -1;                         // which part of a transport stream is the sound

        public static bool IsPlaylist(string url) { return Regex.IsMatch(url, @"\.m3u8(\?|$)", RegexOptions.IgnoreCase); }

        public Feed(string url)
        {
            source = url;
            door = new TcpListener(IPAddress.Loopback, 0);
            door.Start(2);
            Address = "http://127.0.0.1:" + ((IPEndPoint)door.LocalEndpoint).Port + "/" + secret;
            foreach (ThreadStart work in new ThreadStart[] { Gather, Serve }) { var t = new Thread(work); t.IsBackground = true; t.Start(); }
        }

        public void Close()
        {
            running = false;
            over.Set();
            try { door.Stop(); } catch (SocketException) { }
        }

        static byte[] Get(string url, int limit)
        {
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "PeakDeck";
            request.Timeout = request.ReadWriteTimeout = 9000;
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (var response = request.GetResponse())
            using (var stream = response.GetResponseStream())
            {
                var data = new MemoryStream();
                var part = new byte[16384];
                int n;
                while ((n = stream.Read(part, 0, part.Length)) > 0) { data.Write(part, 0, n); if (data.Length > limit) throw new IOException("too long"); }
                return data.ToArray();
            }
        }

        static string FileOf(string url) { string file = url.Split('?')[0]; return file.Substring(file.LastIndexOf('/') + 1); }

        // The same piece may have another name after a new login; its long running numbers stay.
        public static string NumberOf(string url)
        {
            string number = string.Join(" ", Regex.Matches(FileOf(url), @"\d{6,}").Cast<Match>().Select(m => m.Value));
            return number.Length > 0 ? number : FileOf(url);
        }

        void Gather()
        {
            string list = null;
            var known = new Queue<string>();
            int troubles = 0;
            bool login = false;
            while (running)
            {
                double pause = 2;
                try
                {
                    if (list == null) { list = FindList(source); login = true; }
                    var lines = Encoding.UTF8.GetString(Get(list, 1000000)).Split('\n').Select(l => l.Trim()).ToList();
                    if (lines.Any(l => l.StartsWith("#EXT-X-MAP") || (l.StartsWith("#EXT-X-KEY") && l.IndexOf("METHOD=NONE") < 0))) { Unfit = true; Close(); return; }
                    var all = lines.Where(l => l.Length > 0 && l[0] != '#').Select(l => new Uri(new Uri(list), l).ToString()).ToList();
                    var fresh = all.Where(u => !known.Contains(FileOf(u)) && !(login && known.Contains(NumberOf(u)))).ToList();
                    login = false;
                    if (known.Count == 0 && fresh.Count > 4) fresh = fresh.Skip(fresh.Count - 4).ToList();
                    foreach (var url in fresh)
                    {
                        if (!running) return;
                        var piece = Unpack(Get(url, 8000000));
                        if (piece == null) { Unfit = true; Close(); return; }
                        known.Enqueue(FileOf(url)); known.Enqueue(NumberOf(url));
                        while (known.Count > 120) known.Dequeue();
                        while (running && !pieces.TryAdd(piece, 500)) { }
                        troubles = 0;
                    }
                    if (lines.Contains("#EXT-X-ENDLIST")) list = null;
                    // nothing new for a long time: log in again
                    if (fresh.Count == 0 && ++troubles > 12) { list = null; troubles = 0; }
                }
                catch (Exception)
                {
                    if (++troubles % 2 == 0) list = null;
                    pause = Math.Min(5, 0.5 + troubles * 0.5);
                }
                over.WaitOne((int)(pause * 1000));
            }
        }

        static string FindList(string url)
        {
            for (int i = 0; i < 4; i++)
            {
                var lines = Encoding.UTF8.GetString(Get(url, 1000000)).Split('\n').Select(l => l.Trim()).ToList();
                int best = -1; long most = -1;
                for (int n = 0; n < lines.Count; n++)
                {
                    if (!lines[n].StartsWith("#EXT-X-STREAM-INF")) continue;
                    var rate = Regex.Match(lines[n], @"[:,]BANDWIDTH=(\d+)");
                    long value = rate.Success ? long.Parse(rate.Groups[1].Value) : 0;
                    if (value > 400000) value = 1;      // that would be a film
                    int at = lines.FindIndex(n + 1, l => l.Length > 0 && l[0] != '#');
                    if (at > 0 && value > most) { most = value; best = at; }
                }
                if (best < 0) return url;
                url = new Uri(new Uri(url), lines[best]).ToString();
            }
            return url;
        }

        // Only the sound of a piece, or null when we do not know this kind.
        byte[] Unpack(byte[] data)
        {
            if (data.Length < 8) return new byte[0];
            if (data[0] == 0x47 && (data.Length <= 188 || data[188] == 0x47)) data = FromTransport(data);
            if (data == null) return null;
            int from = 0;
            while (data.Length > from + 10 && data[from] == 'I' && data[from + 1] == 'D' && data[from + 2] == '3')
                from += 10 + ((data[from + 6] & 127) << 21 | (data[from + 7] & 127) << 14 | (data[from + 8] & 127) << 7 | data[from + 9] & 127);
            if (data.Length < from + 4) return new byte[0];
            if (data[from] != 0xFF || (data[from + 1] & 0xE0) != 0xE0) return null;
            mpeg = (data[from + 1] & 6) != 0;           // AAC says layer 0 here
            return from == 0 ? data : data.Skip(from).ToArray();
        }

        byte[] FromTransport(byte[] d)
        {
            var result = new MemoryStream(d.Length);
            int map = -1;
            bool begun = false;
            for (int p = 0; p + 188 <= d.Length; p += 188)
            {
                if (d[p] != 0x47) return null;
                int pid = (d[p + 1] & 31) << 8 | d[p + 2], at = p + 4, end = p + 188;
                bool first = (d[p + 1] & 64) != 0;
                if ((d[p + 3] & 16) == 0) continue;
                if ((d[p + 3] & 32) != 0) at += 1 + d[at];
                if (at >= end) continue;
                if (pid == 0 && first)
                {
                    at += 1 + d[at];
                    for (int q = at + 8; q + 4 <= end && q < at + 3 + ((d[at + 1] & 15) << 8 | d[at + 2]) - 4; q += 4)
                        if ((d[q] << 8 | d[q + 1]) != 0) { map = (d[q + 2] & 31) << 8 | d[q + 3]; break; }
                }
                else if (pid == map && first)
                {
                    at += 1 + d[at];
                    int stop = Math.Min(end, at + 3 + ((d[at + 1] & 15) << 8 | d[at + 2]) - 4);
                    for (int q = at + 12 + ((d[at + 10] & 15) << 8 | d[at + 11]); q + 5 <= stop; q += 5 + ((d[q + 3] & 15) << 8 | d[q + 4]))
                        if (d[q] == 0x0F || d[q] == 3 || d[q] == 4) { sound = (d[q + 1] & 31) << 8 | d[q + 2]; break; }
                }
                else if (pid == sound && sound >= 0)
                {
                    if (first) { if (at + 9 > end || d[at] != 0 || d[at + 1] != 0 || d[at + 2] != 1) continue; at += 9 + d[at + 8]; begun = true; }
                    if (begun && at < end) result.Write(d, at, end - at);
                }
            }
            return sound < 0 ? null : result.ToArray();
        }

        // Answers the player of this program, nobody else knows the address.
        void Serve()
        {
            try
            {
                while (running)
                {
                    var guest = door.AcceptTcpClient();
                    ThreadPool.QueueUserWorkItem(x => Send(guest));
                }
            }
            catch (SocketException) { }
            catch (InvalidOperationException) { }
        }

        byte[] carried;                         // a piece the last connection did not take

        void Send(TcpClient guest)
        {
            try
            {
                using (guest)
                using (var stream = guest.GetStream())
                {
                    stream.ReadTimeout = 5000;
                    var reader = new StreamReader(stream, Encoding.ASCII);
                    string ask = reader.ReadLine() ?? "", line;
                    while (!string.IsNullOrEmpty(line = reader.ReadLine())) { }
                    if (ask.IndexOf(secret, StringComparison.Ordinal) < 0) return;
                    byte[] piece = carried;
                    while (running && piece == null) pieces.TryTake(out piece, 300);
                    if (piece == null) return;
                    carried = piece;
                    var head = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: " + (mpeg ? "audio/mpeg" : "audio/aac") + "\r\nCache-Control: no-cache\r\nConnection: close\r\n\r\n");
                    stream.Write(head, 0, head.Length);
                    if (ask.StartsWith("HEAD")) return;
                    while (running)
                    {
                        if (piece != null) stream.Write(piece, 0, piece.Length);
                        carried = null;
                        pieces.TryTake(out piece, 300);
                    }
                }
            }
            catch (IOException) { }
            catch (SocketException) { }
            catch (ObjectDisposedException) { }
        }
    }
}
