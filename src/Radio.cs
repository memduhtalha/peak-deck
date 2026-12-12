// Internet radio. Stations come from the free directory radio-browser.info, Windows plays the stream.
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
    public class Station
    {
        public string Id = "", Name = "", Url = "", Icon = "", Country = "", Code = "";
        public int Bitrate;
        public bool Hls;

        // one line of stations.txt
        public string Line() { return string.Join("\t", new[] { Id, Name, Url, Icon, Country, Code, Bitrate.ToString(), Hls ? "1" : "0" }); }

        public static Station Parse(string[] p, int at)
        {
            if (p.Length < at + 8 || !Radio.IsWeb(p[at + 2])) return null;
            int rate;
            int.TryParse(p[at + 6], out rate);
            return new Station { Id = p[at], Name = p[at + 1], Url = p[at + 2], Icon = p[at + 3], Country = p[at + 4], Code = p[at + 5], Bitrate = rate, Hls = p[at + 7] == "1" };
        }
    }

    public class StationEntry : LibraryEntry { public Station Station; }

    public class Radio
    {
        public static readonly string[] Places = { "DE", "TR", "AT", "CH", "GB", "US", "FR", "IT", "ES", "NL" };
        public static readonly string[] Genres = { "pop", "rock", "hip hop", "dance", "techno", "jazz", "classical", "80s", "news" };
        static readonly string[] Servers = { "de1", "de2", "fi1", "all" };

        public static string Own = Path.GetFileName(System.Reflection.Assembly.GetEntryAssembly() == null ? "PeakDeck.exe" : System.Reflection.Assembly.GetEntryAssembly().Location);

        public bool On;
        public volatile QueueState List = new QueueState { Status = "LOADING ...|LADE ..." };
        public volatile string Query;           // null = favorites and the stations of the chosen place
        public volatile string Message;         // short news for the display
        public string Place;                    // country code or "tag:pop"
        public Station Station;
        public List<Station> Favorites = new List<Station>();

        readonly string file;
        readonly Sound sound;
        List<Station> row = new List<Station>();        // the list the station was chosen from: skipping goes through it
        volatile bool running = true, playing, failed, quiet;
        volatile string song = "";
        volatile byte[] icon;
        volatile int iconId = -1;
        int turn, search;
        DateTime asked;                         // when the current station was chosen
        readonly AutoResetEvent wake = new AutoResetEvent(false);

        public Station AlarmStation;            // the one that wakes you

        public Radio(string folder, Sound sound)
        {
            this.sound = sound;
            file = Path.Combine(folder, "stations.txt");
            Place = RegionInfo.CurrentRegion.TwoLetterISORegionName;
            try
            {
                foreach (var line in File.ReadAllLines(file))
                {
                    var p = line.Split('\t');
                    if (p[0] == "place" && p.Length > 1 && p[1].Length > 0) Place = p[1];
                    if (p[0] == "last") Station = Station.Parse(p, 1);
                    if (p[0] == "alarm") AlarmStation = Station.Parse(p, 1);
                    if (p[0] == "favorite") { var s = Station.Parse(p, 1); if (s != null) Favorites.Add(s); }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public void Save()
        {
            var lines = new List<string> { "place\t" + Place };
            if (Station != null) lines.Add("last\t" + Station.Line());
            if (AlarmStation != null) lines.Add("alarm\t" + AlarmStation.Line());
            lines.AddRange(Favorites.Select(s => "favorite\t" + s.Line()));
            try { File.WriteAllLines(file, lines); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public void Start()
        {
            var t = new Thread(WatchSong);
            t.IsBackground = true;
            t.Start();
        }

        public void Close()
        {
            running = false;
            wake.Set();
            Stop();
        }

        // ---------- playing ----------
        public bool Playing { get { return playing; } }

        public void Play(Station station)
        {
            if (station == null) return;
            bool other = Station == null || Station.Url != station.Url;
            Station = station;
            playing = true; failed = false; quiet = true; song = ""; asked = DateTime.UtcNow;
            if (other) { icon = null; iconId--; }
            int mine = Interlocked.Increment(ref turn);
            sound.Open(station.Url, true, 0, true, () => { if (mine == turn) Fail(); }, () => { if (mine == turn) Fail(); });     // a station never ends by itself
            ShowOutside();
            ThreadPool.QueueUserWorkItem(x => Visit(station, mine));
        }

        void Visit(Station station, int mine)
        {
            wake.Set();
            if (icon == null) LoadIcon(station, mine);
            // the directory counts listeners; that is how it knows which stations work
            if (station.Id.Length > 0) try { Fetch("https://" + Servers[0] + ".api.radio-browser.info/json/url/" + Uri.EscapeDataString(station.Id), 100000, 5000); } catch (Exception) { }
        }

        void Fail()
        {
            if (!playing) return;
            failed = true;
            playing = false;
            Message = "STATION IS SILENT|SENDER STUMM";
            sound.Stop();
            ShowOutside();
        }

        // Live radio cannot wait, so pause ends the connection.
        public void Stop()
        {
            playing = false;
            Interlocked.Increment(ref turn);
            sound.Stop();
            ShowOutside();
        }

        // Windows shows the station at its volume control and on the lock screen.
        void ShowOutside()
        {
            var s = Station;
            if (s == null) sound.Show(false, "", "", false);
            else sound.Show(On, song.Length > 0 ? song : s.Name, song.Length > 0 ? s.Name : s.Country, playing);
        }

        // What the display shows while the radio is the source.
        public Track Track()
        {
            var t = new Track { Source = "RADIO", AppId = Own, Playing = playing, Cover = icon, CoverId = iconId };
            var s = Station;
            if (s == null) { t.Title = Lang.T("Choose a station|Sender wählen"); t.Artist = Lang.T("LIST or SEARCH|LIST oder SEARCH"); return t; }
            if (playing)
            {
                quiet = !sound.Sounding;
                // no connection, or the stream dried up
                if (quiet ? (DateTime.UtcNow - asked).TotalSeconds > 15 : sound.Silence > 25) Fail();
            }
            string about = s.Country + (s.Bitrate > 0 ? "  " + s.Bitrate + " kbit/s" : "");
            t.Title = s.Name;
            t.Artist = failed ? Lang.T("Station does not answer|Sender antwortet nicht") : playing && quiet ? Lang.T("Connecting ...|Verbinde ...") : about;
            string now = song;
            if (playing && now.Length > 0)
            {
                int cut = now.IndexOf(" - ", StringComparison.Ordinal);
                t.Title = cut > 0 ? now.Substring(cut + 3).Trim() : now;
                t.Artist = cut > 0 ? now.Substring(0, cut).Trim() : s.Name;
                t.Source = Short(s.Name);
            }
            return t;
        }

        // For the small dot letters, which know no Turkish ones.
        public static string Short(string name)
        {
            name = name.Trim().ToUpperInvariant().Replace('İ', 'I').Replace('ı', 'I').Replace('Ş', 'S').Replace('Ğ', 'G').Replace('Ç', 'C').Replace('Â', 'A').Replace('É', 'E');
            return name.Length > 17 ? name.Substring(0, 17).Trim() : name;
        }

        void LoadIcon(Station station, int mine)
        {
            if (!IsWeb(station.Icon)) return;
            try
            {
                var bytes = Fetch(station.Icon, 2000000, 6000);
                if (mine == turn) { icon = bytes; iconId--; }
            }
            catch (Exception) { }
        }

        // ---------- the song on air ----------
        // Most stations write the title between the sound data when asked to ("icy"). A short second
        // connection reads one such note; the player itself does not hand it out.
        void WatchSong()
        {
            string silent = null;
            while (running)
            {
                wake.WaitOne(15000);
                var s = Station;
                if (!running || !playing || s == null || s.Hls || s.Url == silent) continue;
                int mine = turn;
                string title;
                try { title = ReadSong(s); }
                catch (Exception) { continue; }
                if (title == null) { silent = s.Url; continue; }
                if (mine != turn || title == song) continue;
                song = title;
                ShowOutside();
            }
        }

        // null = this station never tells
        static string ReadSong(Station s)
        {
            var request = Request(s.Url, 6000);
            request.Headers["Icy-MetaData"] = "1";
            try
            {
                using (var response = request.GetResponse())
                {
                    int every;
                    if (!int.TryParse(response.Headers["icy-metaint"], out every) || every <= 0 || every > 200000) return null;
                    var stream = response.GetResponseStream();
                    for (int block = 0; block < 2; block++)
                    {
                        Read(stream, every);
                        int size = Read(stream, 1)[0] * 16;
                        if (size == 0) continue;
                        var m = Regex.Match(Letters(Read(stream, size), s.Code), "StreamTitle='(.*?)';", RegexOptions.Singleline);
                        return m.Success ? Clean(m.Groups[1].Value) : "";
                    }
                    return "";
                }
            }
            finally { request.Abort(); }            // a live stream has no end: hang up
        }

        static byte[] Read(Stream stream, int count)
        {
            var data = new byte[count];
            for (int at = 0; at < count; )
            {
                int n = stream.Read(data, at, count - at);
                if (n <= 0) throw new EndOfStreamException();
                at += n;
            }
            return data;
        }

        public static string Letters(byte[] data, string code)
        {
            try { return new UTF8Encoding(false, true).GetString(data).TrimEnd('\0'); }
            catch (ArgumentException) { return Encoding.GetEncoding(code == "TR" ? 1254 : 1252).GetString(data).TrimEnd('\0'); }
        }

        static string Clean(string title)
        {
            title = WebUtility.HtmlDecode(title).Replace('_', ' ').Trim(' ', '-', '\t', '\r', '\n');
            if (!title.Any(char.IsLetterOrDigit)) return "";          // "***" between two songs
            return title.Length > 120 ? title.Substring(0, 120) : title;
        }

        // ---------- station lists ----------
        public string Header { get { return Place.StartsWith("tag:") ? Place.Substring(4) : PlaceName(Place); } }

        public static string PlaceName(string code)
        {
            string[] names = { "DE|Germany|Deutschland", "TR|Turkey|Türkei", "AT|Austria|Österreich", "CH|Switzerland|Schweiz", "GB|United Kingdom|Großbritannien", "US|USA|USA",
                "FR|France|Frankreich", "IT|Italy|Italien", "ES|Spain|Spanien", "NL|Netherlands|Niederlande" };
            var known = names.FirstOrDefault(n => n.StartsWith(code + "|", StringComparison.Ordinal));
            if (known != null) return Lang.T(known.Substring(3));
            try { return new RegionInfo(code).EnglishName; }
            catch (ArgumentException) { return code; }
        }

        public void Choose(string place) { Place = place; Search(null); }

        // text null or empty = favorites and the chosen place
        public void Search(string text)
        {
            Query = string.IsNullOrWhiteSpace(text) ? null : text.Trim();
            int mine = Interlocked.Increment(ref search);
            string query = Query, place = Place;
            var first = new QueueState { App = Short(Header), Status = "LOADING ...|LADE ..." };
            if (query == null) Add(first, Favorites, true);
            List = first;
            ThreadPool.QueueUserWorkItem(x => {
                var state = new QueueState { App = first.App, Status = "NO STATIONS|KEINE SENDER" };
                if (query == null) Add(state, Favorites, true);
                try
                {
                    foreach (var part in query == null ? new[] { place.StartsWith("tag:") ? "tag=" + Uri.EscapeDataString(place.Substring(4)) : "countrycode=" + place } : Filters(query))
                        Add(state, Ask(part), false);
                }
                catch (Exception) { state.Status = "NO CONNECTION|KEINE VERBINDUNG"; }
                if (mine == search) List = state;
            });
        }

        void Add(QueueState state, IEnumerable<Station> stations, bool star)
        {
            foreach (var s in stations.ToList())
            {
                if (state.Entries.Count >= 80) return;
                if (state.Entries.Any(e => ((StationEntry)e).Station.Url == s.Url || Fold(e.Title) == Fold(s.Name))) continue;
                state.Entries.Add(new StationEntry { Title = s.Name, Artist = s.Country, Station = s, Star = star || IsFavorite(s), Source = "radio" });
            }
        }

        // "kral" = name or genre, "türkei" = the country, "türkei pop" = both
        public static string[] Filters(string query)
        {
            string code = CountryOf(query);
            if (code != null) return new[] { "countrycode=" + code };
            var words = query.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).ToList();
            foreach (var word in words)
                if (words.Count > 1 && (code = CountryOf(word)) != null) { words.Remove(word); break; }
            string rest = Uri.EscapeDataString(string.Join(" ", words)), land = code == null ? "" : "&countrycode=" + code;
            return new[] { "name=" + rest + land, "tag=" + rest.ToLowerInvariant() + land };
        }

        static Dictionary<string, string> countries;

        static string CountryOf(string text)
        {
            if (countries == null)
            {
                var all = new Dictionary<string, string>();
                foreach (var culture in CultureInfo.GetCultures(CultureTypes.SpecificCultures))
                {
                    RegionInfo r;
                    try { r = new RegionInfo(culture.Name); } catch (ArgumentException) { continue; }
                    if (r.TwoLetterISORegionName.Length == 2) foreach (var name in new[] { r.EnglishName, r.NativeName, r.DisplayName }) all[Fold(name)] = r.TwoLetterISORegionName;
                }
                foreach (var pair in "turkei=TR,turkey=TR,turkiye=TR,turkish=TR,turkisch=TR,deutschland=DE,german=DE,deutsch=DE,osterreich=AT,schweiz=CH,england=GB,uk=GB,grossbritannien=GB,usa=US,amerika=US,frankreich=FR,italien=IT,spanien=ES,holland=NL,niederlande=NL,griechenland=GR,polen=PL,belgien=BE,russland=RU,japan=JP".Split(','))
                    all[pair.Split('=')[0]] = pair.Split('=')[1];
                countries = all;
            }
            string code;
            return countries.TryGetValue(Fold(text), out code) ? code : null;
        }

        // without accents and capitals
        public static string Fold(string text)
        {
            var sb = new StringBuilder();
            foreach (char c in text.Trim().ToLowerInvariant().Replace('ı', 'i').Replace("ß", "ss").Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            return sb.ToString();
        }

        static List<Station> Ask(string filter)
        {
            string path = ".api.radio-browser.info/json/stations/search?hidebroken=true&order=clickcount&reverse=true&limit=60&" + filter;
            Exception last = null;
            foreach (var server in Servers)
                try { return ParseList(Encoding.UTF8.GetString(Fetch("https://" + server + path, 4000000, 8000))); }
                catch (Exception ex) { last = ex; }
            throw last;
        }

        public static List<Station> ParseList(string json)
        {
            var result = new List<Station>();
            var all = new JavaScriptSerializer { MaxJsonLength = 8000000 }.Deserialize<List<Dictionary<string, object>>>(json);
            foreach (var d in all)
            {
                Func<string, string> text = key => { object v; return d.TryGetValue(key, out v) && v != null ? Regex.Replace(Convert.ToString(v, CultureInfo.InvariantCulture), @"\s+", " ").Trim() : ""; };
                var s = new Station { Id = text("stationuuid"), Name = text("name"), Url = text("url_resolved"), Icon = text("favicon"), Code = text("countrycode"), Hls = text("hls") == "1" };
                int.TryParse(text("bitrate"), out s.Bitrate);
                s.Country = s.Code.Length == 2 ? PlaceName(s.Code) : text("country");
                string codec = text("codec").ToUpperInvariant();
                if (s.Name.Length == 0 || !IsWeb(s.Url) || codec.Contains("OGG") || codec.Contains("OPUS")) continue;      // Windows has no player for these
                result.Add(s);
            }
            return result;
        }

        public static bool IsWeb(string url)
        {
            Uri u;
            return Uri.TryCreate(url, UriKind.Absolute, out u) && (u.Scheme == "http" || u.Scheme == "https");
        }

        // ---------- favorites ----------
        public bool IsFavorite(Station s) { return s != null && Favorites.Any(f => f.Url == s.Url); }

        // returns true when it is a favorite now
        public bool ToggleFavorite(Station s)
        {
            bool was = IsFavorite(s);
            if (was) Favorites.RemoveAll(f => f.Url == s.Url); else Favorites.Add(s);
            foreach (StationEntry e in List.Entries) if (e.Station.Url == s.Url) e.Star = !was;
            Save();
            return !was;
        }

        // Skipping goes through the favorites, or through the list that is shown now.
        public void Remember(bool favorites) { row = favorites ? Favorites.ToList() : List.Entries.Select(e => ((StationEntry)e).Station).ToList(); }

        // The station before or after this one, in the list it was chosen from.
        public Station Neighbour(int step)
        {
            int at = Station == null ? -1 : row.FindIndex(s => s.Url == Station.Url);
            if (at < 0 || row.Count < 2)
            {
                Remember(Favorites.Count > 1);
                at = Station == null ? -1 : row.FindIndex(s => s.Url == Station.Url);
            }
            if (row.Count == 0) return null;
            return row[at < 0 ? (step > 0 ? 0 : row.Count - 1) : (at + step + row.Count) % row.Count];
        }

        // ---------- network ----------
        static HttpWebRequest Request(string url, int wait)
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;      // TLS 1.2
            if (ServicePointManager.DefaultConnectionLimit < 8) ServicePointManager.DefaultConnectionLimit = 8;
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "PeakDeck";
            request.Timeout = request.ReadWriteTimeout = wait;
            return request;
        }

        static byte[] Fetch(string url, int limit, int wait)
        {
            var request = Request(url, wait);
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (var response = request.GetResponse())
            using (var stream = response.GetResponseStream())
            {
                var data = new MemoryStream();
                var buffer = new byte[32768];
                int n;
                while ((n = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    data.Write(buffer, 0, n);
                    if (data.Length > limit) { request.Abort(); throw new InvalidDataException("too large"); }
                }
                return data.ToArray();
            }
        }
    }
}
