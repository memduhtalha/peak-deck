// The words of a song: from a .lrc file beside it or from lrclib.net, which is free and needs no account.
// Only title and artist are sent, and only while the words are on the display.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace RetroDeck
{
    public class Words
    {
        public string[] Lines = new string[0];
        public double[] Times;              // null = nobody wrote down when they are sung
        public bool Instrumental;

        static readonly Regex Stamp = new Regex(@"\G\s*\[(\d{1,3}):(\d{1,2}(?:[.:]\d{1,3})?)\]", RegexOptions.CultureInvariant);

        // "[01:23.45]words"; one line may have several times.
        public static Words Read(string lrc)
        {
            var found = new List<KeyValuePair<double, string>>();
            double shift = 0;
            foreach (var raw in (lrc ?? "").Replace("\r", "").Split('\n'))
            {
                var o = Regex.Match(raw, @"^\s*\[offset:\s*([+-]?\d{1,6})\s*\]", RegexOptions.IgnoreCase);
                if (o.Success) { shift = int.Parse(o.Groups[1].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) / 1000.0; continue; }
                var times = new List<double>();
                int at = 0;
                for (var m = Stamp.Match(raw, 0); m.Success; m = Stamp.Match(raw, at))
                {
                    times.Add(int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) * 60 + double.Parse(m.Groups[2].Value.Replace(':', '.'), CultureInfo.InvariantCulture));
                    at = m.Index + m.Length;
                }
                string text = Regex.Replace(raw.Substring(at), @"<\d{1,3}:\d{1,2}(?:[.:]\d{1,3})?>", "").Trim();       // times of single words
                if (text == "♪" || text == "♫") text = "";
                foreach (double t in times) found.Add(new KeyValuePair<double, string>(Math.Max(0, t - shift), text));
            }
            if (found.Count == 0) return null;
            var lines = found.OrderBy(p => p.Key).ToList();
            for (int i = lines.Count - 1; i > 0; i--) if (lines[i].Value.Length == 0 && lines[i - 1].Value.Length == 0) lines.RemoveAt(i);
            return new Words { Lines = lines.Select(p => p.Value).ToArray(), Times = lines.Select(p => p.Key).ToArray() };
        }

        public static Words Plain(string text)
        {
            var lines = (text ?? "").Replace("\r", "").Split('\n').Select(l => l.Trim()).ToList();
            for (int i = lines.Count - 1; i >= 0; i--) if (lines[i].Length == 0 && (i == 0 || i == lines.Count - 1 || lines[i - 1].Length == 0)) lines.RemoveAt(i);
            return lines.Count == 0 ? null : new Words { Lines = lines.ToArray() };
        }
    }

    public class Lyrics
    {
        public enum State { Nothing, Loading, Found, None, Offline }
        public volatile State Now;
        public volatile Words Text;
        public static string Server = "https://lrclib.net";
        public int Asked;                       // requests sent, for the tests
        readonly string folder;
        readonly object gate = new object();
        readonly Dictionary<string, DateTime> missing = new Dictionary<string, DateTime>();
        string wanted, name;
        DateTime again;

        public Lyrics(string home) { folder = Path.Combine(home, "lyrics"); }

        public void Forget() { lock (gate) { wanted = name = null; Text = null; Now = State.Nothing; } }

        // Called for every picture while the words are shown; the work happens elsewhere.
        public void Want(string title, string artist, double length, string beside)
        {
            string song = title + "\n" + artist;
            lock (gate)
            {
                // the length of a song often comes a moment after its name
                string key = song + "\n" + Math.Round(length).ToString(CultureInfo.InvariantCulture) + "\n" + beside;
                if (key == wanted && (Now != State.Offline || DateTime.Now < again)) return;
                if (song != name) { Text = null; Now = State.Loading; }
                wanted = key; name = song;
                DateTime when;
                if (missing.TryGetValue(key, out when) && (DateTime.Now - when).TotalMinutes < 20) { Text = null; Now = State.None; return; }
                if (Text == null) Now = State.Loading;
                ThreadPool.QueueUserWorkItem(_ => Find(key, title, artist, length, beside));
            }
        }

        void Find(string key, string title, string artist, double length, string beside)
        {
            Thread.Sleep(350);                  // somebody who skips through songs needs no words
            lock (gate) if (wanted != key) return;
            Words words = null;
            bool offline = false;
            try
            {
                words = Beside(beside) ?? Kept(key);
                if (words == null)
                {
                    string kind, text;
                    if (Ask(title, artist, length, out kind, out text)) { words = Make(kind, text); if (words != null) Keep(key, kind, text); }
                }
            }
            catch (Exception) { offline = true; }       // no network, no such server, nonsense in the answer
            lock (gate)
            {
                if (wanted != key) return;
                Text = words;
                Now = words != null ? State.Found : offline ? State.Offline : State.None;
                if (offline) again = DateTime.Now.AddSeconds(20);
                else if (words == null) missing[key] = DateTime.Now;
            }
        }

        static Words Make(string kind, string text) { return kind == "I" ? new Words { Instrumental = true } : kind == "S" ? Words.Read(text) : Words.Plain(text); }

        static Words Beside(string song)
        {
            if (string.IsNullOrEmpty(song)) return null;
            string lrc = Path.ChangeExtension(song, ".lrc");
            return File.Exists(lrc) && new FileInfo(lrc).Length < 500000 ? Words.Read(File.ReadAllText(lrc)) : null;
        }

        string FileOf(string key) { using (var md5 = MD5.Create()) return Path.Combine(folder, string.Concat(md5.ComputeHash(Encoding.UTF8.GetBytes(key)).Select(b => b.ToString("x2"))) + ".txt"); }

        Words Kept(string key)
        {
            string file = FileOf(key);
            if (!File.Exists(file)) return null;
            string all = File.ReadAllText(file);
            return all.Length < 2 ? null : Make(all.Substring(0, 1), all.Substring(2));
        }

        void Keep(string key, string kind, string text)
        {
            try { Directory.CreateDirectory(folder); File.WriteAllText(FileOf(key), kind + "\n" + text, new UTF8Encoding(false)); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        // ---------- asking ----------
        // "Song (Official Video) [HD]" and "Song - 2011 Remaster" are only "Song"
        public static string Pure(string title)
        {
            string s = Regex.Replace(title, @"\s*[\(\[][^\)\]]*\b(feat|ft|featuring|official|offizielles|resmi|video|audio|lyrics?|visuali[sz]er|remaster(ed)?|hd|hq|4k|clip|klip|with|prod|version|edit|explicit)\b[^\)\]]*[\)\]]", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            s = Regex.Replace(s, @"\s+-\s+[^-]*\b(remaster(ed)?|version|edit|mix|live|single|mono|stereo)\b[^-]*$", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            s = Regex.Replace(s, @"\s+(feat\.?|ft\.?|featuring)\s.*$", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant).Trim();
            return s.Length > 0 ? s : title.Trim();
        }

        static string First(string artist) { return Regex.Split(artist, @"\s*(?:,|;|/|&|\+)\s+|\s+(?:feat\.?|ft\.?|featuring|x|vs\.?|und|and|ve)\s+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)[0].Trim(); }

        public static List<string[]> Tries(string title, string artist)
        {
            var list = new List<string[]>();
            Action<string, string> add = (t, a) => { if (t.Length > 0 && a.Length > 0 && !list.Any(l => Radio.Fold(l[0]) == Radio.Fold(t) && Radio.Fold(l[1]) == Radio.Fold(a))) list.Add(new[] { t, a }); };
            string pure = Pure(title), who = Regex.Replace(artist, @"(\s+-\s+Topic|VEVO)$", "", RegexOptions.IgnoreCase).Trim();
            int cut = pure.IndexOf(" - ", StringComparison.Ordinal);
            if (cut > 0) add(pure.Substring(cut + 3).Trim(), First(pure.Substring(0, cut)));       // a video: "Artist - Song", and the artist is the channel
            add(pure, who);
            add(pure, First(who));
            return list;
        }

        bool Ask(string title, string artist, double length, out string kind, out string text)
        {
            kind = text = null;
            foreach (var t in Tries(title, artist))
            {
                Interlocked.Increment(ref Asked);
                string json = Fetch(Server + "/api/search?track_name=" + Uri.EscapeDataString(t[0]) + "&artist_name=" + Uri.EscapeDataString(t[1]));
                if (Choose(json, t[0], t[1], length, out kind, out text)) return true;
            }
            return false;
        }

        static string Fetch(string url)
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;      // TLS 1.2
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "PEAK";
            request.Timeout = request.ReadWriteTimeout = 10000;
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (var response = request.GetResponse())
            using (var stream = response.GetResponseStream())
            using (var all = new MemoryStream())
            {
                var part = new byte[16384];
                for (int n; (n = stream.Read(part, 0, part.Length)) > 0; ) { all.Write(part, 0, n); if (all.Length > 4000000) throw new IOException("too long"); }
                return Encoding.UTF8.GetString(all.ToArray());
            }
        }

        static string Bare(string s) { return new string(Radio.Fold(Pure(s)).Where(char.IsLetterOrDigit).ToArray()); }

        // The same song is often there many times; the right one is as long as ours.
        public static bool Choose(string json, string title, string artist, double length, out string kind, out string text)
        {
            kind = text = null;
            var all = new JavaScriptSerializer { MaxJsonLength = 8000000 }.Deserialize<List<Dictionary<string, object>>>(json);
            if (all == null) return false;
            string bareTitle = Bare(title), bareArtist = Bare(artist);
            Func<Dictionary<string, object>, string, string> get = (d, k) => { object v; return d.TryGetValue(k, out v) && v != null ? Convert.ToString(v, CultureInfo.InvariantCulture) : ""; };
            var fits = all.Where(d => d != null).Select(d => {
                double time; double.TryParse(get(d, "duration"), NumberStyles.Float, CultureInfo.InvariantCulture, out time);
                return new { Title = Bare(get(d, "trackName")), Artist = Bare(get(d, "artistName")), Time = time, Synced = get(d, "syncedLyrics"), Plain = get(d, "plainLyrics"), Empty = get(d, "instrumental") == "True" };
            }).Where(s => s.Artist.Length > 0 && (s.Artist.Contains(bareArtist) || bareArtist.Contains(s.Artist)) && (s.Title == bareTitle || s.Title.StartsWith(bareTitle, StringComparison.Ordinal) && bareTitle.Length > 3)).ToList();
            if (fits.Count == 0) return false;
            fits = fits.OrderBy(s => s.Title == bareTitle ? 0 : 1).ToList();
            var timed = fits.Where(s => s.Synced.Length > 0).ToList();
            if (length > 0) timed = timed.Where(s => Math.Abs(s.Time - length) <= 8).OrderBy(s => (int)(Math.Abs(s.Time - length) / 1.6)).ToList();
            else if (timed.Count > 0)
            {
                // the radio tells no length: take the one most people have
                int usual = timed.GroupBy(s => (int)Math.Round(s.Time)).OrderByDescending(g => g.Count()).First().Key;
                timed = timed.OrderBy(s => (int)Math.Round(s.Time) == usual ? 0 : 1).ToList();
            }
            if (timed.Count > 0) { kind = "S"; text = timed[0].Synced; return true; }
            var plain = fits.FirstOrDefault(s => s.Plain.Length > 0) ?? fits.FirstOrDefault(s => s.Synced.Length > 0);
            if (plain != null) { kind = "P"; text = plain.Plain.Length > 0 ? plain.Plain : string.Join("\n", Words.Read(plain.Synced).Lines); return true; }
            if (fits.Any(s => s.Empty)) { kind = "I"; text = ""; return true; }
            return false;
        }
    }
}
