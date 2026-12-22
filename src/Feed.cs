// PEAK fetches a station itself and hands it on as one endless stream, through an address only this PC can
// reach. The player of Windows loses some stations after a few minutes; here a lost connection is made
// again at once and joined to the last sound we have, so that the reserve in between hides the gap.
// Stations that send in small pieces (HLS) are unpacked on the way.
// The last half hour stays in memory: that is what the time machine plays from.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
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
        public readonly string Address, Source;
        public volatile bool Unfit;             // a kind of stream we cannot hand on
        public volatile int Seams, Cuts;        // connections made again: joined without a gap, or with one
        public volatile int Refused;            // so many times in a row the station did not let us in
        public volatile bool Warm;              // fetched before it is wanted: keeps only the last minutes
        readonly TcpListener door;
        readonly ManualResetEvent over = new ManualResetEvent(false);
        readonly string secret = Guid.NewGuid().ToString("N");
        volatile bool running = true, mpeg;
        volatile HttpWebRequest live;
        int patience = 1800;                    // milliseconds
        int part = -1;                          // which part of a transport stream is the sound

        public static bool IsPlaylist(string url) { return Regex.IsMatch(url, @"\.m3u8(\?|$)", RegexOptions.IgnoreCase); }

        public Feed(string url)
        {
            Source = url;
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;      // TLS 1.2
            if (ServicePointManager.DefaultConnectionLimit < 8) ServicePointManager.DefaultConnectionLimit = 8;
            door = new TcpListener(IPAddress.Loopback, 0);
            door.Start(2);
            Address = "http://127.0.0.1:" + ((IPEndPoint)door.LocalEndpoint).Port + "/" + secret;
            foreach (ThreadStart work in new ThreadStart[] { Gather, Serve }) { var t = new Thread(work); t.IsBackground = true; t.Start(); }
        }

        public void Close()
        {
            running = false;
            over.Set();
            var request = live;
            if (request != null) ThreadPool.QueueUserWorkItem(x => request.Abort());
            try { door.Stop(); } catch (SocketException) { }
            lock (gate) Monitor.PulseAll(gate);
        }

        // ---------- the sound we have ----------
        public static double Memory = 1800;     // seconds
        const long Most = 90000000, Little = 5000000;       // bytes; the little one when the sound cannot be measured
        class Piece { public byte[] Data; public long At; public double When; public DateTime Came; }

        readonly object gate = new object();
        readonly List<Piece> store = new List<Piece>();
        long first, total;                      // the place of the first byte we still have, and of the next one
        double seconds;                         // how long everything is that ever came
        long cameAt;                            // when the last sound arrived
        byte[] rest = new byte[0];              // the beginning of a frame that is not complete yet

        static double Since(long stamp) { return (Stopwatch.GetTimestamp() - stamp) / (double)Stopwatch.Frequency; }

        void Add(byte[] data, int from)
        {
            int size = data.Length - from;
            if (size <= 0) return;
            if (from > 0) { var rest = new byte[size]; Buffer.BlockCopy(data, from, rest, 0, size); data = rest; }
            lock (gate)
            {
                store.Add(new Piece { Data = data, At = total, When = seconds, Came = DateTime.UtcNow });
                total += size;
                seconds += Measure(data);
                cameAt = Stopwatch.GetTimestamp();
                int old = 0;
                double keep = Warm ? 150 : Memory;
                while (old < store.Count - 1 && (seconds - store[old + 1].When > keep || total - store[old + 1].At > (seconds > 0 ? Most : Little))) old++;
                if (old > 0) store.RemoveRange(0, old);
                first = store[0].At;
                while (notes.Count > 1 && notes[1].When < store[0].When) notes.RemoveAt(0);
                Monitor.PulseAll(gate);
            }
        }

        // The sound from this place on, at most so much; empty when there is none yet.
        byte[] Take(ref long at, int most)
        {
            lock (gate)
            {
                if (at < first) at = first;
                int size = (int)Math.Min(most, total - at);
                if (size <= 0) return new byte[0];
                var result = new byte[size];
                int done = 0;
                for (int i = IndexAt(at); done < size; i++)
                {
                    int skip = (int)(at + done - store[i].At), n = Math.Min(store[i].Data.Length - skip, size - done);
                    Buffer.BlockCopy(store[i].Data, skip, result, done, n);
                    done += n;
                }
                at += size;
                return result;
            }
        }

        // Seconds without anything new from the station.
        public double Waiting { get { lock (gate) return total == 0 ? 999 : Since(cameAt); } }

        // ---------- places in the sound, counted in seconds since the station was switched on ----------
        // The piece with this byte, or the last one that begins before this second. Call with the gate locked.
        int IndexAt(long at)
        {
            int low = 0, high = store.Count - 1;
            while (low < high) { int middle = (low + high + 1) / 2; if (store[middle].At <= at) low = middle; else high = middle - 1; }
            return low;
        }

        int IndexOf(double when)
        {
            int low = 0, high = store.Count - 1;
            while (low < high) { int middle = (low + high + 1) / 2; if (store[middle].When <= when) low = middle; else high = middle - 1; }
            return low;
        }

        double LengthOf(int i) { return (i + 1 < store.Count ? store[i + 1].When : seconds) - store[i].When; }

        double SecondAt(long at)
        {
            if (store.Count == 0) return 0;
            int i = IndexAt(at);
            return store[i].When + LengthOf(i) * Math.Max(0, Math.Min(1, (at - store[i].At) / (double)store[i].Data.Length));
        }

        public double First { get { lock (gate) return store.Count == 0 ? 0 : store[0].When; } }
        public double End { get { lock (gate) return seconds; } }

        public Func<double> Played;             // the player tells how many seconds it has played since it began
        double beginWhen;

        // What is to be heard now.
        public double Here { get { var played = Played; return beginWhen + (played == null ? 0 : played()); } }

        // When the station sent this.
        public DateTime Came(double when) { lock (gate) return store.Count == 0 ? DateTime.UtcNow : store[IndexOf(when)].Came; }

        // No room for more without losing the sound from here on.
        public bool Full(double here) { lock (gate) return store.Count > 1 && (seconds - here > Memory - 20 || total - store[IndexOf(here)].At > Most - 2000000); }

        // The next player begins here.
        public void Go(double when)
        {
            lock (gate)
            {
                if (store.Count == 0) return;
                when = Math.Max(store[0].When, Math.Min(seconds, when));
                int i = IndexOf(when);
                double part = LengthOf(i) <= 0 ? 0 : Math.Min(1, (when - store[i].When) / LengthOf(i));
                begin = store[i].At + (long)(part * store[i].Data.Length);
                beginWhen = when;
                sentSince = 0;
            }
        }

        // The radio is paused and the memory is full: nothing more from the station until the music goes on.
        volatile bool halted;
        public bool Halted
        {
            get { return halted; }
            set { if (halted && !value) Interlocked.Exchange(ref cameAt, Stopwatch.GetTimestamp()); halted = value; }
        }

        // Seconds of sound that were not to be heard yet.
        public double Reserve { get { lock (gate) return seconds <= 0 || sentSince == 0 ? 99 : seconds - Here; } }

        // The player starts again: go on with what was to be heard now.
        public void Again() { if (Interlocked.Read(ref sentSince) != 0) Go(Math.Min(Here, End - 2)); }

        // ---------- what the station writes between the sound ----------
        class Note { public double When; public byte[] Text; }
        readonly List<Note> notes = new List<Note>();
        bool anyNote;                           // the very first one belongs to a song that had begun before
        bool asks = true;                       // we ask for the notes; very few servers cannot stand that
        public volatile bool Tells;

        // Advertising that the station's ad server puts in, as it tells in its notes; the second where it ends.
        static readonly Regex AdNote = new Regex(@"adw_ad='?true|insertionType='?(preroll|midroll)|adContext|StreamTitle='(advert\w*|werbung|reklam\w*|publicit\w*|commercial\w*)'", RegexOptions.IgnoreCase);
        public volatile bool Ads;
        double adEnd = -1;
        public double AdEnd { get { lock (gate) return adEnd; } }

        // Where the song that plays at the end began; -1 = not known (the first note belongs to a song that had begun before).
        public double SongStart { get { lock (gate) return notes.Count == 0 || notes[notes.Count - 1].When <= 0 ? -1 : notes[notes.Count - 1].When; } }

        void Hear(byte[] text)
        {
            string words = Encoding.UTF8.GetString(text);
            if (AdNote.IsMatch(words))
            {
                var ms = Regex.Match(words, @"durationMilliseconds='?(\d+)", RegexOptions.IgnoreCase);
                double length = ms.Success ? Math.Min(180, int.Parse(ms.Groups[1].Value) / 1000.0) : 30;
                lock (gate) adEnd = Math.Max(adEnd, seconds + length);
                Ads = true;
                return;                                 // an ad is no song
            }
            lock (gate)
            {
                if (notes.Count > 0 && notes[notes.Count - 1].Text.SequenceEqual(text)) return;
                notes.Add(new Note { When = anyNote ? seconds : 0, Text = text });
                anyNote = true;
            }
        }

        // The note that belongs to this second, null = none. step -1 = the one before, and so on.
        public byte[] NoteAt(double when, int step, out double from)
        {
            lock (gate)
            {
                int i = notes.FindLastIndex(n => n.When <= when + 0.2) + step;
                from = i < 0 || i >= notes.Count ? -1 : notes[i].When;
                return from < 0 ? null : notes[i].Text;
            }
        }

        // ---------- frames: the small units of MP3 and AAC ----------
        static readonly int[] Rates1 = { 0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320, 0 }, Rates2 = { 0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160, 0 };
        static readonly int[] Tones = { 96000, 88200, 64000, 48000, 44100, 32000, 24000, 22050, 16000, 12000, 11025, 8000, 7350, 0, 0, 0 };

        // Length of the frame at this place, 0 = there is none.
        static int Frame(byte[] d, int at, out double seconds)
        {
            seconds = 0;
            if (at + 6 > d.Length || d[at] != 0xFF) return 0;
            if ((d[at + 1] & 0xF6) == 0xF0)
            {
                int tone = Tones[(d[at + 2] >> 2) & 15], size = (d[at + 3] & 3) << 11 | d[at + 4] << 3 | d[at + 5] >> 5;
                if (tone == 0 || size < 8) return 0;
                seconds = 1024.0 * ((d.Length > at + 6 ? d[at + 6] & 3 : 0) + 1) / tone;
                return size;
            }
            if ((d[at + 1] & 0xE6) != 0xE2) return 0;                       // only layer 3
            int version = (d[at + 1] >> 3) & 3, speed = (d[at + 2] >> 4) & 15, which = (d[at + 2] >> 2) & 3;
            if (version == 1 || which == 3) return 0;
            int hertz = new[] { 44100, 48000, 32000 }[which] / (version == 3 ? 1 : version == 2 ? 2 : 4), kilobits = (version == 3 ? Rates1 : Rates2)[speed];
            if (kilobits == 0) return 0;
            seconds = (version == 3 ? 1152.0 : 576.0) / hertz;
            return (version == 3 ? 144000 : 72000) * kilobits / hertz + ((d[at + 2] >> 1) & 1);
        }

        // The first place where three frames follow each other, -1 = none.
        public static int Sync(byte[] d, int from)
        {
            double s;
            for (int i = from; i + 6 < d.Length; i++)
            {
                int at = i, n = 0, size;
                while (n < 3 && (size = Frame(d, at, out s)) > 0) { at += size; n++; }
                if (n == 3) return i;
            }
            return -1;
        }

        // How many seconds these bytes last, together with what was left over from the ones before.
        double Measure(byte[] data)
        {
            var d = new byte[rest.Length + data.Length];
            Buffer.BlockCopy(rest, 0, d, 0, rest.Length);
            Buffer.BlockCopy(data, 0, d, rest.Length, data.Length);
            double all = 0, s;
            int at = 0;
            while (at + 7 <= d.Length)
            {
                int size = Frame(d, at, out s);
                if (size == 0) { at++; continue; }
                if (at + size > d.Length) break;
                at += size;
                all += s;
            }
            rest = new byte[d.Length - at];
            Buffer.BlockCopy(d, at, rest, 0, rest.Length);
            return all;
        }

        static int Find(byte[] data, int size, byte[] what)
        {
            for (int i = 0; i + what.Length <= size; i++)
            {
                if (data[i] != what[0] || data[i + 1] != what[1]) continue;
                int n = 2;
                while (n < what.Length && data[i + n] == what[n]) n++;
                if (n == what.Length) return i;
            }
            return -1;
        }

        // ---------- from the station ----------
        static HttpWebRequest Request(string url, int wait)
        {
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "PeakDeck";
            request.Timeout = request.ReadWriteTimeout = wait;
            return request;
        }

        static byte[] Get(string url, int limit)
        {
            var request = Request(url, 6000);
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (var response = request.GetResponse())
            using (var stream = response.GetResponseStream())
            {
                var data = new MemoryStream();
                var part = new byte[16384];
                int n;
                while ((n = stream.Read(part, 0, part.Length)) > 0) { data.Write(part, 0, n); if (data.Length > limit) { request.Abort(); throw new IOException("too long"); } }
                return data.ToArray();
            }
        }

        void Refuse() { Unfit = true; Close(); }

        void Gather()
        {
            if (IsPlaylist(Source)) { Pieces(); return; }
            int troubles = 0;
            while (running)
            {
                if (halted) { over.WaitOne(200); continue; }
                long before = total;
                try { if (!Stream()) { if (running) Pieces(); return; } }
                catch (WebException ex)
                {
                    // very old servers answer in a way only Windows' own player understands
                    if (total == 0 && ex.Status == WebExceptionStatus.ServerProtocolViolation) { if (!asks) { Refuse(); return; } asks = false; }
                }
                // no word for a while; some stations always pause between two portions, so wait longer next time
                catch (IOException) { if (total > 0 && Waiting * 1000 > patience - 300) patience = Math.Min(5000, patience + 700); }
                catch (Exception) { if (!running) return; }
                Refused = troubles = total > before ? 0 : troubles + 1;
                over.WaitOne(Warm ? Math.Min(30000, troubles * 1000) : Math.Min(3000, troubles * 300));        // nobody waits for one that is only fetched ahead
            }
        }

        // One connection to a station that sends without end. Returns false if it is a playlist after all.
        bool Stream()
        {
            var request = Request(Source, 7000);
            request.ReadWriteTimeout = patience;            // silence on the line: do not wait, ask again
            request.KeepAlive = false;
            if (asks) request.Headers["Icy-MetaData"] = "1";
            live = request;
            try
            {
                using (var response = request.GetResponse())
                using (var stream = response.GetResponseStream())
                {
                    string kind = (response.ContentType ?? "").ToLowerInvariant();
                    if (kind.Contains("mpegurl")) { if (kind.Contains("apple")) return false; Refuse(); return true; }
                    if (Warm && kind.Contains("text/html")) throw new IOException("a page, no sound");         // a dead address that leads somewhere else
                    if (kind.Contains("ogg") || kind.Contains("flac") || kind.Contains("scpls") || kind.Contains("video") || kind.Contains("text")) { Refuse(); return true; }
                    int every;                                      // so many bytes of sound between two notes
                    if (!asks || !int.TryParse(response.Headers["icy-metaint"], out every) || every <= 0 || every > 200000) every = 0;
                    Tells = every > 0;
                    int left = every;
                    byte[] note = null, tail = null;
                    if (total > 0) { long at = Math.Max(first, total - 4096); tail = Take(ref at, 4096); }
                    bool joined = false;
                    var fresh = new MemoryStream();
                    var part = new byte[16384];
                    long since = 0;
                    int n;
                    while (running && !halted)
                    {
                        if (every > 0 && left == 0)
                        {
                            int size = stream.ReadByte() * 16;
                            if (size < 0) break;
                            left = every;
                            if (size == 0) continue;
                            var text = new byte[size];
                            for (int got = 0, m; got < size; got += m) if ((m = stream.Read(text, got, size - got)) <= 0) throw new IOException("cut off");
                            if (joined) Hear(text); else note = text;
                            continue;
                        }
                        if ((n = stream.Read(part, 0, every > 0 ? Math.Min(left, part.Length) : part.Length)) <= 0) break;
                        left -= n;
                        if (joined) { var piece = new byte[n]; Buffer.BlockCopy(part, 0, piece, 0, n); Add(piece, 0); continue; }
                        if (since == 0) since = Stopwatch.GetTimestamp();
                        fresh.Write(part, 0, n);
                        var data = fresh.ToArray();
                        if (tail != null)
                        {
                            // servers begin with the last seconds: go on exactly behind what we have
                            int at = Find(data, data.Length, tail);
                            if (at >= 0) { Add(data, at + tail.Length); joined = true; Seams++; if (note != null) Hear(note); continue; }
                            if (Since(since) < 1.2 && data.Length < 1500000) continue;
                        }
                        int start = Sync(data, 0);
                        if (start < 0) { if (data.Length > 100000) { if (total == 0) { if (asks) asks = false; else Refuse(); } return true; } continue; }
                        mpeg = (data[start + 1] & 6) != 0;          // AAC says layer 0 here
                        if (tail != null) Cuts++;
                        Add(data, start);
                        joined = true;
                        if (note != null) Hear(note);
                    }
                }
            }
            finally { live = null; request.Abort(); }
            return true;
        }

        static string FileOf(string url) { string file = url.Split('?')[0]; return file.Substring(file.LastIndexOf('/') + 1); }

        // The same piece may have another name after a new login; its long running numbers stay.
        public static string NumberOf(string url)
        {
            string number = string.Join(" ", Regex.Matches(FileOf(url), @"\d{6,}").Cast<Match>().Select(m => m.Value));
            return number.Length > 0 ? number : FileOf(url);
        }

        // A station that sends in small pieces: look at its list again and again.
        void Pieces()
        {
            string list = null;
            var known = new Queue<string>();
            int troubles = 0;
            bool login = false, waited = false;
            long news = Stopwatch.GetTimestamp();
            while (running)
            {
                double pause = 2;
                if (halted) { waited = true; news = Stopwatch.GetTimestamp(); over.WaitOne(200); continue; }
                try
                {
                    if (list == null) { list = FindList(Source); login = true; }
                    var lines = Encoding.UTF8.GetString(Get(list, 1000000)).Split('\n').Select(l => l.Trim()).ToList();
                    if (lines.Any(l => l.StartsWith("#EXT-X-MAP") || (l.StartsWith("#EXT-X-KEY") && l.IndexOf("METHOD=NONE") < 0))) { Refuse(); return; }
                    var all = lines.Where(l => l.Length > 0 && l[0] != '#').Select(l => new Uri(new Uri(list), l).ToString()).ToList();
                    var fresh = all.Where(u => !known.Contains(FileOf(u)) && !(login && known.Contains(NumberOf(u)))).ToList();
                    login = false;
                    if ((known.Count == 0 || waited) && fresh.Count > 4) fresh = fresh.Skip(fresh.Count - 4).ToList();
                    waited = false;
                    foreach (var url in fresh)
                    {
                        if (!running) return;
                        var piece = Unpack(Get(url, 8000000));
                        if (piece == null) { Refuse(); return; }
                        known.Enqueue(FileOf(url)); known.Enqueue(NumberOf(url));
                        while (known.Count > 120) known.Dequeue();
                        Add(piece, 0);
                        troubles = 0;
                        news = Stopwatch.GetTimestamp();
                    }
                    // the next piece is overdue: log in again while the reserve still plays
                    double length = lines.Select(l => Regex.Match(l, @"^#EXTINF:([\d.]+)")).Where(m => m.Success).Select(m => double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)).DefaultIfEmpty(6).Max();
                    if (Since(news) > Math.Max(5, length * 1.4 + 1)) { list = null; news = Stopwatch.GetTimestamp(); pause = 0.2; Seams++; }
                    else pause = Math.Max(0.5, Math.Min(2, length / 3));
                }
                catch (Exception)
                {
                    if (++troubles % 2 == 0) list = null;
                    pause = Math.Min(3, troubles * 0.3);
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
                        if (d[q] == 0x0F || d[q] == 3 || d[q] == 4) { part = (d[q + 1] & 31) << 8 | d[q + 2]; break; }
                }
                else if (pid == part && part >= 0)
                {
                    if (first) { if (at + 9 > end || d[at] != 0 || d[at + 1] != 0 || d[at + 2] != 1) continue; at += 9 + d[at + 8]; begun = true; }
                    if (begun && at < end) result.Write(d, at, end - at);
                }
            }
            return part < 0 ? null : result.ToArray();
        }

        // ---------- to the player ----------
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

        long begin, sentSince;                  // where the player began, and since when
        int guests;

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
                    lock (gate) while (running && total == 0) Monitor.Wait(gate, 500);
                    if (!running) return;
                    var head = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: " + (mpeg ? "audio/mpeg" : "audio/aac") + "\r\nCache-Control: no-cache\r\nConnection: close\r\n\r\n");
                    stream.Write(head, 0, head.Length);
                    if (ask.StartsWith("HEAD")) return;
                    int mine = Interlocked.Increment(ref guests);       // a newer player takes over
                    long at = begin;
                    if (at > 0) { long look = at; var near = Take(ref look, 20000); at = look - near.Length + Math.Max(0, Sync(near, 0)); }
                    while (running && mine == guests)
                    {
                        // half a minute ahead is enough, the player would swallow everything we have
                        long since = Interlocked.Read(ref sentSince);
                        bool ahead;
                        lock (gate) ahead = since != 0 && seconds > 0 && SecondAt(at) > beginWhen + Since(since) + 30;
                        if (ahead) { over.WaitOne(100); continue; }
                        var piece = Take(ref at, 65536);
                        if (piece.Length == 0) { lock (gate) if (at >= total && running) Monitor.Wait(gate, 300); continue; }
                        if (sentSince == 0) Interlocked.Exchange(ref sentSince, Stopwatch.GetTimestamp());
                        stream.Write(piece, 0, piece.Length);
                    }
                }
            }
            catch (IOException) { }
            catch (SocketException) { }
            catch (ObjectDisposedException) { }
        }
    }
}
