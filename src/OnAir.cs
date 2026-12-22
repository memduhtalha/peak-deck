// Keeps a station on air, and finds out which song it plays, if the station tells.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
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
        bool barred;                            // the server turned us away: Windows gets one try, not two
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
                if (feed != null) { if (feed.Source == address || !Park(feed)) feed.Close(); feed = null; }
                var ready = plain ? null : TakeWarm(address);
                if (ready != null)
                {
                    // fetched in the background already: the ad at the start is over, and a song that began can be heard from its start
                    ready.Warm = false;
                    ready.Played = () => sound.Played;
                    ready.Go(StartOf(ready));
                    feed = ready; address = feed.Address; behind = 0;
                    WarmStarts++;
                }
                else if (!plain) try { feed = new Feed(address) { Played = () => sound.Played }; address = feed.Address; behind = 0; } catch (System.Net.Sockets.SocketException) { }
            }
            sound.About = Station.Url;
            sound.Open(address, true, 0, true, lost, lost, how);
        }

        // Called a few times per second, also while the display rests.
        public void Watch()
        {
            var now = DateTime.UtcNow;
            var fedNow = feed;
            if (fedNow != null && fedNow.Ads && Station != null) NoteAds(Station.Url);
            if (sound.NoSpeaker) { opened = now; return; }          // not the fault of the station
            WatchMemory(now);
            WatchRescue();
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
            // an address that turns us away again and again is not waited for
            bool shut = !heard && fed != null && !fed.Unfit && fed.End <= 0 && fed.Refused >= 3 && (now - opened).TotalSeconds > 4;
            if (shut) barred = true;
            if (!open && !broken && !shut && (now - opened).TotalSeconds < 15) return;        // still connecting
            if (!heard && (attempts >= 3 || barred && plain && attempts >= 2))
            {
                if (!Network.Offline) { Fail(); return; }
                attempts = 1; plain = barred = false; nextTry = now.AddSeconds(4);          // without internet the station is not to blame: go on trying
            }
            if (nextTry == DateTime.MinValue) nextTry = now.AddSeconds(fed != null && !fed.Unfit && heard && attempts < 6 && fed.Reserve > 1.5 ? 0 : Pauses[Math.Min(attempts, Pauses.Length - 1)]);
            if (now < nextTry) return;
            attempts++;
            Reconnects++;
            if (attempts == 2 || attempts == 5) LookUp(Station);       // a newer address is ready for the next try
            Connect(heard ? Sound.Change.Hard : Sound.Change.Again);
        }

        void LookUp(Station station)
        {
            ThreadPool.QueueUserWorkItem(x => {
                try
                {
                    string now = detour ?? station.Url;
                    if (station.Id.Length > 0)
                    {
                        var found = ParseList(Encoding.UTF8.GetString(Fetch("https://" + Servers[0] + ".api.radio-browser.info/json/stations/byuuid/" + Uri.EscapeDataString(station.Id), 200000, 6000)));
                        if (found.Count > 0 && station == Station && found[0].Url != now) { detour = found[0].Url; return; }
                    }
                    // the directory often knows the same station more than once: another address of it
                    var twins = Ask("name=" + Uri.EscapeDataString(station.Name) + "&nameExact=true" + (station.Code.Length == 2 ? "&countrycode=" + station.Code : ""), 20)
                        .Where(s => Fold(s.Name) == Fold(station.Name) && s.Url != station.Url && s.Url != now).ToList();
                    if (twins.Count > 0 && station == Station) detour = twins[0].Url;
                }
                catch (Exception) { }
            });
        }

        // ---------- the song on air ----------
        volatile byte[] picture;                // the cover of the song
        string told = "";                       // the song as the station spelled it

        void NewStation()
        {
            song = ""; told = ""; picture = null;
        }

        void WatchSong()
        {
            string silent = null;               // this station does not tell ...
            DateTime silentUntil = DateTime.MinValue;       // ... and is asked again after a while
            string latest = "", latestCover = null;
            Feed before = null;
            DateTime pollAt = DateTime.MinValue, askAt = DateTime.MinValue;
            string elsewhere = null;
            while (running)
            {
                var fed = feed;
                bool near = fed != null && (fed.Tells || Behind > 1.5 || fed.End <= 0);
                wake.WaitOne(near ? 1000 : 12000);
                var s = Station;
                fed = feed;
                if (!running || !(playing || held) || s == null) continue;
                if (fed != before) { before = fed; lock (log) log.Clear(); latest = ""; latestCover = null; pollAt = DateTime.MinValue; askAt = DateTime.MinValue; elsewhere = null; }
                string title = null, cover = null;
                bool apart = KralNumber(s.Url) > 0;         // this one tells its songs somewhere else
                if (fed != null && !fed.Unfit && fed.End <= 0 && !apart && (DateTime.UtcNow - opened).TotalSeconds < 10) continue;      // we will know in a moment
                if (fed != null && !fed.Unfit && fed.Tells && !apart)
                {
                    double from;
                    title = TitleOf(fed.NoteAt(fed.Here, 0, out from), s);
                    // the stream has notes but leaves the song out: perhaps somebody else knows it
                    if (string.IsNullOrEmpty(title) && (DateTime.UtcNow - opened).TotalSeconds > 8)
                    {
                        if (DateTime.UtcNow >= askAt)
                        {
                            askAt = DateTime.UtcNow.AddSeconds(20);
                            try { elsewhere = ReadElsewhere(s); } catch (Exception) { elsewhere = null; }
                            if (elsewhere != null && IsName(elsewhere, s.Name)) elsewhere = null;
                        }
                        if (elsewhere != null) title = elsewhere;
                    }
                    else if (!string.IsNullOrEmpty(title)) elsewhere = null;
                }
                else if (s.Url == silent && DateTime.UtcNow < silentUntil) { }
                else if (DateTime.UtcNow < pollAt) title = latest;
                else
                {
                    pollAt = DateTime.UtcNow.AddSeconds(11);
                    try
                    {
                        title = KralNumber(s.Url) > 0 ? ReadKral(KralNumber(s.Url), out cover) : s.Hls || s.Url.IndexOf(".m3u8", StringComparison.OrdinalIgnoreCase) > 0 ? ReadPlaylist(detour ?? s.Url) : ReadSong(s);
                        if (title == null) { silent = s.Url; silentUntil = DateTime.UtcNow.AddMinutes(7); }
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
                if (!string.IsNullOrEmpty(title))
                {
                    if (title != told || song.Length == 0)
                    {
                        string shown = s.Code == "TR" ? Spelling.Turkish(title, ref cover) : title;
                        if (s != Station) continue;
                        told = title;
                        NewSong(shown);
                        LoadPicture(cover, s);
                    }
                }
                else if (title != null && song.Length > 0) NewSong("");     // news or adverts
            }
        }

        // ---------- stations fetched before they are wanted ----------
        // The ones you will probably hear next play silently into memory: switching is at once, and the ad
        // a station plays to everyone who comes in is over before you are there.
        readonly Dictionary<string, Feed> warm = new Dictionary<string, Feed>();
        readonly Dictionary<string, DateTime> wanted = new Dictionary<string, DateTime>();
        readonly Dictionary<string, DateTime> unfitUntil = new Dictionary<string, DateTime>();       // kinds of stream that cannot be fetched ahead
        public int WarmStarts;
        public bool Prewarm = true;

        // The wish list, most wanted first; called about once a second. Those no longer wished for go after a while.
        public void Warm(IEnumerable<Station> wish)
        {
            var now = DateTime.UtcNow;
            var first = wish.Where(s => s != null && Radio.IsWeb(s.Url)).Take(4).ToList();
            lock (warm)
            {
                if (Prewarm)
                    foreach (var s in first)
                    {
                        if (Station != null && s.Url == Station.Url && (playing || held)) continue;
                        DateTime until;
                        if (unfitUntil.TryGetValue(s.Url, out until) && now < until) continue;
                        wanted[s.Url] = now;
                        if (warm.ContainsKey(s.Url)) continue;
                        if (warm.Count >= 4)            // one that nobody wishes for any more makes room
                        {
                            string old = warm.Keys.FirstOrDefault(k => first.All(f => f.Url != k));
                            if (old == null) continue;
                            warm[old].Close(); warm.Remove(old); wanted.Remove(old);
                        }
                        try { warm[s.Url] = new Feed(s.Url) { Warm = true }; } catch (System.Net.Sockets.SocketException) { }
                    }
                foreach (var url in warm.Keys.ToList())
                {
                    var f = warm[url];
                    if (f.Ads) NoteAds(url);
                    DateTime when;
                    if (Prewarm && !f.Unfit && wanted.TryGetValue(url, out when) && (now - when).TotalSeconds < 20) continue;
                    if (f.Unfit) { if (unfitUntil.Count > 1000) unfitUntil.Clear(); unfitUntil[url] = now.AddMinutes(30); }
                    f.Close(); warm.Remove(url); wanted.Remove(url);
                }
            }
        }

        // Does a station that is fetched ahead really send? 1 = yes, 0 = not yet, -1 = cannot be told, only Windows can play it.
        public int Fetched(string url)
        {
            lock (warm)
            {
                DateTime until;
                if (playing && heard && Station != null && Station.Url == url) return 1;
                if (unfitUntil.TryGetValue(url, out until) && DateTime.UtcNow < until) return -1;
                Feed f;
                return !warm.TryGetValue(url, out f) ? 0 : f.Unfit ? -1 : f.End > 1.5 ? 1 : 0;
            }
        }

        public int Warmed { get { lock (warm) return warm.Count; } }

        Feed TakeWarm(string url)
        {
            lock (warm)
            {
                Feed f;
                if (!warm.TryGetValue(url, out f)) return null;
                warm.Remove(url); wanted.Remove(url);
                if (!f.Unfit && f.End > 1.5) return f;
                f.Close();
                return null;
            }
        }

        // The station we leave stays fetched for a while: switching back is at once.
        bool Park(Feed f)
        {
            lock (warm)
            {
                if (!Prewarm || f.Unfit || warm.ContainsKey(f.Source) || warm.Count >= 4) return false;
                f.Warm = true; f.Played = null; f.Halted = false;
                warm[f.Source] = f; wanted[f.Source] = DateTime.UtcNow;
                return true;
            }
        }

        public bool IsWarm(string url) { lock (warm) return warm.ContainsKey(url); }

        // Seconds of a marked ad still to come on the station we hear; 0 = none.
        public double AdLeft { get { var f = feed; return f == null ? 0 : Math.Max(0, f.AdEnd - f.Here); } }

        // A station fetched in the background has its ad behind it (or never had one).
        public bool AdOver(string url) { lock (warm) { Feed f; return !warm.TryGetValue(url, out f) || f.End > f.AdEnd + 0.5; } }

        public void CloseWarm() { lock (warm) { foreach (var f in warm.Values) f.Close(); warm.Clear(); wanted.Clear(); } }

        // A little reserve behind the newest sound; the start of the song when it began not long ago; never inside an ad.
        public static double Lead = 6;          // seconds of reserve: with 3 the player waits a second for more before it starts, with 5 it does not
        static double StartOf(Feed f)
        {
            double end = f.End, start = end - Lead, song = f.SongStart;
            if (song > f.First && end - song < 150) start = Math.Max(f.First, song - 0.5);
            if (f.AdEnd > start) start = Math.Min(f.AdEnd, end - 1);
            return Math.Max(f.First, start);
        }

        // ---------- stations that play an ad to everyone who tunes in ----------
        static readonly string[] AdServers = { "zeno.fm", "streamtheworld.com", "adswizz.com", "tritondigital.com", "spreaker.com" };
        static HashSet<string> adsSeen;
        static string AdsFile { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ads.txt"); } }

        public static bool AdsLikely(Station s)
        {
            Uri u;
            if (s == null || !Uri.TryCreate(s.Url, UriKind.Absolute, out u)) return false;
            if (AdServers.Any(a => u.Host.EndsWith(a, StringComparison.OrdinalIgnoreCase))) return true;
            lock (AdServers) { LoadAds(); return adsSeen.Contains(s.Url); }
        }

        static void LoadAds()
        {
            if (adsSeen != null) return;
            adsSeen = new HashSet<string>();
            try { if (File.Exists(AdsFile)) foreach (var line in Safe.Read(AdsFile)) if (line.Length > 0) adsSeen.Add(line); } catch (Exception) { }
        }

        static void NoteAds(string url)
        {
            lock (AdServers)
            {
                LoadAds();
                if (!adsSeen.Add(url)) return;
                if (adsSeen.Count > 3000) adsSeen.Clear();
                try { File.WriteAllLines(AdsFile, adsSeen.ToArray()); } catch (Exception) { }
            }
        }

        // ---------- what the stations in the list play now ----------
        readonly Dictionary<string, Tuple<string, DateTime>> onNow = new Dictionary<string, Tuple<string, DateTime>>();
        readonly HashSet<string> asking = new HashSet<string>();

        // The rows in sight show the song instead of the country, when the station tells it. Three at a time, each again after a minute.
        public void Peek(IEnumerable<StationEntry> rows)
        {
            foreach (var e in rows)
            {
                string song = Probe(e.Station), shown = string.IsNullOrEmpty(song) ? e.Station.Country : song;
                if (song != null && e.Artist != shown) e.Artist = shown;
            }
        }

        // What a station plays now, as far as known: null = not asked yet, "" = it does not tell. Asks again when it is old.
        public string Probe(Station s)
        {
            string url = s.Url, result = null;
            lock (onNow)
            {
                Tuple<string, DateTime> known;
                if (onNow.TryGetValue(url, out known))
                {
                    result = known.Item1;
                    if ((DateTime.UtcNow - known.Item2).TotalSeconds < (known.Item1.Length > 0 ? 60 : 300)) return result;
                }
                if (asking.Count >= 3 || !asking.Add(url)) return result;
                if (onNow.Count > 2000) onNow.Clear();
            }
            {
                ThreadPool.QueueUserWorkItem(x => {
                    string title = null;
                    try { title = NowOn(s); }
                    catch (Exception) { }
                    if (title == null || IsName(title, s.Name)) title = "";
                    else if (s.Code == "TR") { string cover = null; title = Spelling.Turkish(title, ref cover); }
                    lock (onNow) { asking.Remove(url); onNow[url] = Tuple.Create(title, DateTime.UtcNow); }
                });
            }
            return result;
        }

        static string NowOn(Station s)
        {
            int kral = KralNumber(s.Url);
            string cover;
            if (kral > 0) return ReadKral(kral, out cover);
            return s.Hls || s.Url.IndexOf(".m3u8", StringComparison.OrdinalIgnoreCase) > 0 ? ReadPlaylist(s.Url) : ReadSong(s);
        }

        // The display only changes for another song.
        void NewSong(string title)
        {
            song = title;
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

        // "Radyo 7" or "Radyo 7 - Live" is no song
        public static bool IsName(string title, string station)
        {
            string a = Regex.Replace(Fold(title), "[^a-z0-9]", ""), b = Regex.Replace(Fold(station), "[^a-z0-9]", "");
            return a.Length == 0 || a == b || (b.Length > 3 && a.StartsWith(b, StringComparison.Ordinal) && a.Length < b.Length + 6);
        }

        // KRAL shows the song on its own page; the stream itself says nothing.
        public static int KralNumber(string url)
        {
            // the directory knows them under ".../kralpop/playlist.m3u8" and under ".../smil:kralpop.smil/playlist.m3u8"
            var m = url.IndexOf("radyotvonline.", StringComparison.OrdinalIgnoreCase) < 0 ? null : Regex.Match(url, "[/:](kralfm|kralpop)([/.])", RegexOptions.IgnoreCase);
            return m == null || !m.Success ? 0 : m.Groups[1].Value.ToLowerInvariant() == "kralfm" ? 112 : 113;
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
            int web = title.IndexOf(",http", StringComparison.OrdinalIgnoreCase);      // some add the picture here
            if (web >= 0) title = title.Substring(0, web);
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
}
