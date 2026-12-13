// Keeps a station on air, and finds out which song it plays: from the station itself if it tells,
// otherwise by listening (AudD, only with the user's own access key).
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
    public partial class Radio
    {
        // ---------- staying connected ----------
        static readonly int[] Pauses = { 0, 2, 4, 8, 15, 30 };      // seconds before each new attempt
        volatile bool broken;                   // the stream ended or could not be opened
        bool heard;                             // this station has played already: then we never give up
        int attempts;
        DateTime opened, nextTry;
        volatile string detour;                 // a newer address from the directory, when the old one is dead
        public int Reconnects;
        Feed feed;                              // fetches stations that send in small pieces
        bool plain;                             // ... but not this one: Windows has to play it

        void Connect(Sound.Change how = Sound.Change.Hard)
        {
            int mine = Interlocked.Increment(ref turn);
            broken = false;
            opened = DateTime.UtcNow;
            nextTry = DateTime.MinValue;
            Action lost = () => { if (mine == turn) broken = true; };       // a station never ends by itself
            string address = detour ?? Station.Url;
            if (feed != null && feed.Unfit || !heard && attempts == 2) plain = true;        // perhaps Windows can do it alone
            if (feed != null && !plain && feed.Source == address && (feed.Waiting < 20 || feed.Reserve > 5)) { feed.Again(); address = feed.Address; }      // only the player had trouble
            else
            {
                if (feed != null) { feed.Close(); feed = null; }
                if (!plain) try { feed = new Feed(address) { Played = () => sound.Played }; address = feed.Address; behind = 0; } catch (System.Net.Sockets.SocketException) { }
            }
            sound.About = Station.Url;
            sound.Open(address, true, 0, true, lost, lost, how);
        }

        // Called a few times per second, also while the display rests.
        public void Watch()
        {
            var now = DateTime.UtcNow;
            WatchMemory(now);
            if (!playing || winding) return;
            WatchTuning(now);
            if (!playing) return;
            bool open = sound.Sounding && !broken;
            double silence = sound.Silence;
            quiet = (!open || silence > 3 || sound.Waiting) && (now - jumped).TotalSeconds > 2.5;
            var fed = feed;
            if (open && silence < (fed != null && !fed.Unfit ? 2.5 : 5))
            {
                if (silence < 1 && !sound.Waiting) heard = true;
                if ((now - opened).TotalSeconds > 20 && silence < 1) attempts = 0;
                return;
            }
            // the reserve is used up and the station sends nothing: the feed is already asking again
            if (fed != null && !fed.Unfit && heard && fed.Waiting > 1 && fed.Waiting < 25 && fed.Reserve < 1.5) return;
            if (!open && !broken && (now - opened).TotalSeconds < 15) return;        // still connecting
            if (!heard && attempts >= 3) { Fail(); return; }
            if (nextTry == DateTime.MinValue) nextTry = now.AddSeconds(fed != null && !fed.Unfit && heard && attempts < 6 && fed.Reserve > 1.5 ? 0 : Pauses[Math.Min(attempts, Pauses.Length - 1)]);
            if (now < nextTry) return;
            attempts++;
            Reconnects++;
            if (attempts == 2) LookUp(Station);       // a newer address is ready for the third try
            Connect(heard ? Sound.Change.Hard : Sound.Change.Again);
        }

        void LookUp(Station station)
        {
            if (station.Id.Length == 0) return;
            ThreadPool.QueueUserWorkItem(x => {
                try
                {
                    var found = ParseList(Encoding.UTF8.GetString(Fetch("https://" + Servers[0] + ".api.radio-browser.info/json/stations/byuuid/" + Uri.EscapeDataString(station.Id), 200000, 6000)));
                    if (found.Count > 0 && station == Station && found[0].Url != station.Url) detour = found[0].Url;
                }
                catch (Exception) { }
            });
        }

        // ---------- the song on air ----------
        public readonly Recognizer Ear;
        volatile byte[] picture;                // the cover of the song
        volatile string songFrom = "";          // "station" or "ear"
        string told = "";                       // the song as the station spelled it
        volatile bool askNow;                   // the user wants to know
        DateTime askAt, blankSince;
        int misses;
        readonly HashSet<string> hinted = new HashSet<string>();

        void NewStation()
        {
            song = ""; songFrom = ""; told = ""; picture = null;
            askNow = false; misses = 0;
            blankSince = DateTime.MinValue;
            askAt = DateTime.UtcNow.AddSeconds(14);
            Ear.Trouble = false;
        }

        // The user pressed the key. Returns false without an access key.
        public bool Identify()
        {
            if (!Ear.Ready) return false;
            Ear.Trouble = false;
            askNow = true;
            wake.Set();
            return true;
        }

        void WatchSong()
        {
            string silent = null;               // this station never tells
            string latest = "", latestCover = null;
            Feed before = null;
            DateTime pollAt = DateTime.MinValue;
            while (running)
            {
                var fed = feed;
                bool near = askNow || fed != null && (fed.Tells || Behind > 1.5 || fed.End <= 0);
                wake.WaitOne(near ? 1000 : 12000);
                var s = Station;
                fed = feed;
                if (!running || !(playing || held) || s == null) { askNow = false; continue; }
                if (fed != before) { before = fed; lock (log) log.Clear(); latest = ""; latestCover = null; pollAt = DateTime.MinValue; }
                string title = null, cover = null;
                bool apart = KralNumber(s.Url) > 0;         // this one tells its songs somewhere else
                if (fed != null && !fed.Unfit && fed.End <= 0 && !apart && (DateTime.UtcNow - opened).TotalSeconds < 10) continue;      // we will know in a moment
                if (fed != null && !fed.Unfit && fed.Tells && !apart)
                {
                    double from;
                    title = TitleOf(fed.NoteAt(fed.Here, 0, out from), s);
                }
                else if (s.Url == silent) { }
                else if (DateTime.UtcNow < pollAt) title = latest;
                else
                {
                    pollAt = DateTime.UtcNow.AddSeconds(11);
                    try
                    {
                        title = KralNumber(s.Url) > 0 ? ReadKral(KralNumber(s.Url), out cover) : s.Hls || s.Url.IndexOf(".m3u8", StringComparison.OrdinalIgnoreCase) > 0 ? ReadPlaylist(detour ?? s.Url) : ReadSong(s);
                        if (title == null) silent = s.Url;
                        else if (IsName(title, s.Name)) title = "";
                    }
                    catch (Exception) { title = latest; cover = latestCover; }      // the network hiccups: keep it
                    if (title != null && title != latest && fed != null) lock (log) log.Add(new Aired { When = log.Count == 0 ? 0 : fed.End, Title = title, Cover = cover });
                    if (title != null) { latest = title; latestCover = cover; }
                }
                if (title != null && fed != null && !(fed.Tells && !apart))
                {
                    cover = latestCover;
                    if (Behind > 1.5) lock (log) { var then = log.LastOrDefault(a => a.When <= fed.Here); if (then != null) { title = then.Title; cover = then.Cover; } }
                }
                if (s != Station) continue;
                // tell once that listening could help
                if (title == null && playing && !Ear.Ready && !quiet && (DateTime.UtcNow - opened).TotalSeconds > 15 && hinted.Add(s.Url)) Message = "WHICH SONG? KEY H|WELCHER SONG? TASTE H";
                if (!string.IsNullOrEmpty(title))
                {
                    blankSince = DateTime.MinValue;
                    if (title != told || songFrom != "station" || song.Length == 0)
                    {
                        string shown = s.Code == "TR" ? Spelling.Turkish(title, ref cover) : title;
                        if (s != Station) continue;
                        told = title;
                        NewSong(shown, "station");
                        LoadPicture(cover, s);
                    }
                    if (!askNow) continue;
                }
                else
                {
                    if (blankSince == DateTime.MinValue) blankSince = DateTime.UtcNow;
                    // news or adverts: a station that usually tells its songs is believed for a while
                    if (title != null && (DateTime.UtcNow - blankSince).TotalSeconds < 60) { if (songFrom == "station" && song.Length > 0) NewSong("", "station"); if (!askNow) continue; }
                }
                Listen(s);
            }
        }

        // The display only changes for another song.
        void NewSong(string title, string from)
        {
            song = title; songFrom = from;
            picture = null; iconId--;
            ShowOutside();
        }

        void LoadPicture(string address, Station s)
        {
            if (address == null || !IsWeb(address)) return;
            string now = song;
            try
            {
                var bytes = Fetch(address, 3000000, 8000);
                if (now == song && s == Station) { picture = bytes; iconId--; }
            }
            catch (Exception) { }
        }

        // Listening costs the user a request each time, so ask about once per song.
        void Listen(Station s)
        {
            bool asked = askNow;
            if (!playing || (!asked && Behind > 1.5)) { askNow = false; return; }
            if (!Ear.Ready || (!asked && (!Ear.Auto || Ear.Trouble || DateTime.UtcNow < askAt))) { askNow = false; return; }
            var wav = quiet ? null : sound.Record(11);
            if (wav == null) return;            // not enough heard yet
            askNow = false;
            var found = Ear.Ask(wav, s.Code);
            if (s != Station || !playing) return;
            if (Ear.Trouble) { Message = Ear.Problem; return; }
            if (found == null)
            {
                misses++;
                askAt = DateTime.UtcNow.AddSeconds(Math.Min(240, 30 << Math.Min(3, misses)));
                if (asked) Message = "SONG NOT RECOGNIZED|SONG NICHT ERKANNT";
                if (songFrom == "ear" && song.Length > 0) NewSong("", "ear");
                return;
            }
            misses = 0;
            // the next question comes when this song should be over
            double left = found.Length > 0 && found.At >= 0 ? found.Length - found.At + 15 : 150;
            askAt = DateTime.UtcNow.AddSeconds(Math.Max(40, Math.Min(420, left)));
            string title = found.Artist + " - " + found.Title;
            if (title == song) return;
            NewSong(title, "ear");
            LoadPicture(found.Cover, s);
        }

        // "Radyo 7" or "Radyo 7 - Live" is no song
        public static bool IsName(string title, string station)
        {
            string a = Regex.Replace(Fold(title), "[^a-z0-9]", ""), b = Regex.Replace(Fold(station), "[^a-z0-9]", "");
            return a.Length == 0 || a == b || (b.Length > 3 && a.StartsWith(b, StringComparison.Ordinal) && a.Length < b.Length + 6);
        }

        // KRAL shows the song on its own page; the stream itself says nothing.
        public static int KralNumber(string url)
        {
            return url.IndexOf("radyotvonline.", StringComparison.OrdinalIgnoreCase) < 0 ? 0 : url.IndexOf("/kralfm/", StringComparison.OrdinalIgnoreCase) > 0 ? 112 : url.IndexOf("/kralpop/", StringComparison.OrdinalIgnoreCase) > 0 ? 113 : 0;
        }

        static string ReadKral(int number, out string cover)
        {
            cover = null;
            var all = Json(Encoding.UTF8.GetString(Fetch("https://www.kralmuzik.com.tr/rds/mobile?radio_id=" + number, 100000, 8000)));
            var now = Part(all, "CurrentSong");
            // their page has the two names the wrong way round
            string artist = Names(Text(now, "SongName")), title = Names(Text(now, "ArtistName"));
            if (artist.Length == 0 || title.Length == 0) return "";
            cover = Text(Part(all, "ServiceItuneResponse"), "songImage");
            return artist + " - " + title;
        }

        // SIBEL CAN -> Sibel Can
        public static string Names(string text)
        {
            text = Clean(text.Trim('﻿', ' '));
            if (text.Any(char.IsLower)) return text;
            var culture = text.IndexOfAny(new[] { 'İ', 'Ş', 'Ğ' }) >= 0 ? CultureInfo.GetCultureInfo("tr-TR") : CultureInfo.InvariantCulture;
            return culture.TextInfo.ToTitleCase(text.ToLower(culture));
        }

        // Some stations write the song beside every piece of their playlist. null = this one does not.
        static string ReadPlaylist(string url)
        {
            for (int i = 0; i < 3; i++)
            {
                string text = Encoding.UTF8.GetString(Fetch(url, 300000, 8000));
                var lines = text.Split('\n').Select(l => l.Trim()).ToList();
                if (lines.Any(l => l.StartsWith("#EXT-X-STREAM-INF")))
                {
                    var next = lines.FirstOrDefault(l => l.Length > 0 && l[0] != '#');
                    if (next == null) return null;
                    url = new Uri(new Uri(url), next).ToString();
                    continue;
                }
                return PlaylistSong(lines);
            }
            return null;
        }

        public static string PlaylistSong(List<string> lines)
        {
            string last = lines.LastOrDefault(l => l.StartsWith("#EXTINF"));
            int comma = last == null ? -1 : last.IndexOf(',');
            if (comma < 0) return null;
            string title = last.Substring(comma + 1);
            if (title.Trim().Length == 0) return null;
            // letters that were turned into UTF-8 twice
            if (title.IndexOf('Ã') >= 0 || title.IndexOf('Ä') >= 0 || title.IndexOf('Å') >= 0)
                try { title = new UTF8Encoding(false, true).GetString(Encoding.GetEncoding(28591).GetBytes(title)); }
                catch (ArgumentException) { }
            return Clean(title);
        }

        // ---------- small helpers for answers ----------
        internal static Dictionary<string, object> Json(string text) { return new JavaScriptSerializer { MaxJsonLength = 4000000 }.Deserialize<Dictionary<string, object>>(text); }

        internal static Dictionary<string, object> Part(Dictionary<string, object> from, string key)
        {
            object v;
            return from != null && from.TryGetValue(key, out v) ? v as Dictionary<string, object> : null;
        }

        internal static string Text(Dictionary<string, object> from, string key)
        {
            object v;
            return from != null && from.TryGetValue(key, out v) && v != null ? Convert.ToString(v, CultureInfo.InvariantCulture) : "";
        }
    }

    public class Found
    {
        public string Artist, Title, Cover;
        public double At = -1, Length;          // where in the song we are, seconds
    }

    // Recognizes a song by its sound: sends some seconds of the radio program to audd.io.
    public class Recognizer
    {
        public const string SignUp = "https://dashboard.audd.io/";
        public volatile bool Auto = true;       // without being asked
        public volatile bool Trouble;           // the key is wrong or used up: do not go on asking
        public volatile string Problem;
        public int Asked;                       // how many requests so far
        readonly string file;
        string key = "";

        public Recognizer(string folder)
        {
            file = Path.Combine(folder, "recognition.txt");
            try
            {
                foreach (var line in File.ReadAllLines(file))
                {
                    var p = line.Split('\t');
                    if (p[0] == "asked" && p.Length > 1) int.TryParse(p[1], out Asked);
                    // readable only for this Windows user
                    if (p[0] == "key" && p.Length > 1) key = Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(p[1]), null, DataProtectionScope.CurrentUser));
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (CryptographicException) { }
            catch (FormatException) { }
        }

        public bool Ready { get { return key.Length > 0; } }

        public void SetKey(string text)
        {
            string fresh = (text ?? "").Trim();
            if (fresh != key) Asked = 0;
            key = fresh;
            Trouble = false;
            Save();
        }

        void Save()
        {
            try
            {
                if (key.Length == 0) { File.Delete(file); return; }
                File.WriteAllLines(file, new[] { "asked\t" + Asked, "key\t" + Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(key), null, DataProtectionScope.CurrentUser)) });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (CryptographicException) { }
        }

        // null = not known, or no answer
        public Found Ask(byte[] wav, string country)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;      // TLS 1.2
                string border = "----peak" + Guid.NewGuid().ToString("N");
                var body = new MemoryStream();
                Action<string> write = t => { var b = Encoding.UTF8.GetBytes(t); body.Write(b, 0, b.Length); };
                foreach (var field in new[] { "api_token=" + key, "return=apple_music", "market=" + (country.Length == 2 ? country.ToLowerInvariant() : "de") })
                    write("--" + border + "\r\nContent-Disposition: form-data; name=\"" + field.Substring(0, field.IndexOf('=')) + "\"\r\n\r\n" + field.Substring(field.IndexOf('=') + 1) + "\r\n");
                write("--" + border + "\r\nContent-Disposition: form-data; name=\"file\"; filename=\"radio.wav\"\r\nContent-Type: audio/wav\r\n\r\n");
                body.Write(wav, 0, wav.Length);
                write("\r\n--" + border + "--\r\n");

                var request = (HttpWebRequest)WebRequest.Create("https://api.audd.io/");
                request.Method = "POST";
                request.UserAgent = "PeakDeck";
                request.Timeout = request.ReadWriteTimeout = 20000;
                request.ContentType = "multipart/form-data; boundary=" + border;
                request.ContentLength = body.Length;
                using (var to = request.GetRequestStream()) body.WriteTo(to);
                string answer;
                using (var response = request.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8)) answer = reader.ReadToEnd();
                Asked++;
                Save();
                return Read(answer);
            }
            catch (WebException) { return null; }
            catch (IOException) { return null; }
            catch (ArgumentException) { return null; }
            catch (InvalidOperationException) { return null; }
        }

        public Found Read(string answer)
        {
            var all = Radio.Json(answer);
            if (Radio.Text(all, "status") != "success")
            {
                string code = Radio.Text(Radio.Part(all, "error"), "error_code");
                if (code == "900" || code == "901" || code == "902")
                {
                    Trouble = true;
                    Problem = code == "900" ? "ACCESS KEY IS WRONG|ZUGANGSSCHLÜSSEL FALSCH" : "RECOGNITION USED UP|ERKENNUNG AUFGEBRAUCHT";
                }
                return null;
            }
            var r = Radio.Part(all, "result");
            if (r == null || Radio.Text(r, "title").Length == 0) return null;
            var found = new Found { Artist = Radio.Text(r, "artist"), Title = Radio.Text(r, "title") };
            var time = Radio.Text(r, "timecode").Split(':');
            int minutes, seconds;
            if (time.Length == 2 && int.TryParse(time[0], out minutes) && int.TryParse(time[1], out seconds)) found.At = minutes * 60 + seconds;
            var apple = Radio.Part(r, "apple_music");
            double ms;
            if (double.TryParse(Radio.Text(apple, "durationInMillis"), NumberStyles.Float, CultureInfo.InvariantCulture, out ms)) found.Length = ms / 1000;
            string art = Radio.Text(Radio.Part(apple, "artwork"), "url");
            if (art.Length > 0) found.Cover = art.Replace("{w}", "300").Replace("{h}", "300");
            return found;
        }
    }
}
