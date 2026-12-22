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
        public string Tags = "";              // from the directory, not kept
        public int Bitrate, Clicks;           // Clicks: how often it was tuned lately; only for the order of a list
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

    public partial class Radio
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
        public readonly Station[] Buttons = new Station[6];             // the station keys below the display
        public Func<Dictionary<string, double>> Listened;               // seconds heard per station name, null = not known

        // The favorites, the ones heard most on top; among equals the order in which they were kept.
        public List<Station> Mine()
        {
            var heard = Listened == null ? null : Listened();
            if (heard == null) return Favorites.ToList();
            return Favorites.OrderByDescending(s => { double v; return heard.TryGetValue(s.Name, out v) ? v : 0; }).ToList();
        }

        readonly string file;
        readonly Sound sound;
        List<Station> row = new List<Station>();        // the list the station was chosen from: skipping goes through it
        volatile bool running = true, playing, failed, quiet;
        volatile string song = "";
        volatile byte[] icon;
        volatile int iconId = -1;
        int turn, search;
        readonly AutoResetEvent wake = new AutoResetEvent(false);

        public Station AlarmStation;            // the one that wakes you

        public Radio(string folder, Sound sound)
        {
            this.sound = sound;
            sound.Reopening = () => { var fed = feed; if (On && fed != null) { fed.Again(); jumped = DateTime.UtcNow; } };
            try { File.Delete(Path.Combine(folder, "recognition.txt")); } catch (IOException) { } catch (UnauthorizedAccessException) { }     // the key of the old song recognition
            file = Path.Combine(folder, "stations.txt");
            Place = RegionInfo.CurrentRegion.TwoLetterISORegionName;
            bool keys = false;
            try
            {
                foreach (var line in Safe.Read(file))
                {
                    var p = line.Split('\t');
                    if (p[0] == "place" && p.Length > 1 && p[1].Length > 0) Place = p[1];
                    if (p[0] == "last") Station = Station.Parse(p, 1);
                    if (p[0] == "alarm") AlarmStation = Station.Parse(p, 1);
                    if (p[0] == "favorite") { var s = Station.Parse(p, 1); if (s != null) Favorites.Add(s); }
                    if (p[0] == "buttons") keys = true;
                    int n;
                    if (p[0] == "button" && p.Length > 1 && int.TryParse(p[1], out n) && n >= 0 && n < Buttons.Length) Buttons[n] = Station.Parse(p, 2);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            // the first time the keys get the first favorites, as Ctrl+1 to 6 had them
            if (!keys) for (int i = 0; i < Buttons.Length && i < Favorites.Count; i++) Buttons[i] = Favorites[i];
        }

        public void Save()
        {
            var lines = new List<string> { "place\t" + Place };
            if (Station != null) lines.Add("last\t" + Station.Line());
            if (AlarmStation != null) lines.Add("alarm\t" + AlarmStation.Line());
            lines.AddRange(Favorites.Select(s => "favorite\t" + s.Line()));
            lines.Add("buttons");
            for (int i = 0; i < Buttons.Length; i++) if (Buttons[i] != null) lines.Add("button\t" + i + "\t" + Buttons[i].Line());
            try { Safe.Write(file, lines); }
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
        public bool Quiet { get { return quiet; } }             // nothing to be heard: connecting, or the line is gone
        public bool GaveUp { get { return failed; } }           // the station does not answer

        public void Play(Station station)
        {
            if (station == null) return;
            bool sounds = sound.Sounding && !sound.Waiting;
            if (playing && sounds) heard = true;
            bool soft = playing && !winding && (before != null && !heard || sounds && sound.Silence < 1);
            if (soft) { if (heard) { Leave(); before = Station; parting = feed; feed = null; } }          // not heard yet: the one before it is still playing
            else { before = null; Leave(); }
            bool other = Station == null || Station.Url != station.Url;
            Station = station;
            tunes++;
            playing = true; held = winding = false; behind = 0; failed = false; quiet = true; heard = false; attempts = 0; detour = null; plain = barred = false;
            if (other) { icon = null; iconId--; }
            if (feed != null) { if (!other || !Park(feed)) feed.Close(); feed = null; }        // the same one again, from the list or after a long pause: always live
            returning = false;
            tunedAt = DateTime.UtcNow; tonedAt = DateTime.MinValue;
            NewStation();
            Connect(Sound.Change.Soft);
            ShowOutside();
            ThreadPool.QueueUserWorkItem(x => Visit(station));
        }

        void Visit(Station station)
        {
            wake.Set();
            if (icon == null) LoadIcon(station);
            // the directory counts listeners; that is how it knows which stations work
            if (station.Id.Length > 0) try { Fetch("https://" + Servers[0] + ".api.radio-browser.info/json/url/" + Uri.EscapeDataString(station.Id), 100000, 5000); } catch (Exception) { }
        }

        void Fail()
        {
            if (!playing) return;
            if (sound.Carrying && before != null) { GiveUp(); return; }
            failed = true;
            playing = false;
            Message = "STATION IS SILENT|SENDER STUMM";
            Leave();
            if (feed != null) { feed.Close(); feed = null; }
            sound.Stop();
            ShowOutside();
            Rescue(Station);
        }

        // Ends the connection. Pause is Hold, see TimeMachine.cs.
        public void Stop()
        {
            tunes++;
            playing = held = winding = false; behind = 0;
            Interlocked.Increment(ref turn);
            before = null;
            Leave();
            if (feed != null) { feed.Close(); feed = null; }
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
            var t = new Track { Source = "RADIO", AppId = Own, Playing = playing, Cover = picture ?? icon, CoverId = iconId };
            var s = Station;
            if (s == null) { t.Title = Lang.T("Choose a station|Sender wählen"); t.Artist = Lang.T("LIST or SEARCH|LIST oder SEARCH"); return t; }
            string about = s.Country + (s.Bitrate > 0 ? "  " + s.Bitrate + " kbit/s" : "");
            t.Title = s.Name;
            t.Artist = failed ? Lang.T("Station does not answer|Sender antwortet nicht") : playing && quiet && Network.Offline ? Lang.T("No internet, PEAK keeps trying|Kein Internet, PEAK versucht es weiter") : playing && quiet ? Lang.T(heard ? "Reconnecting ...|Verbinde neu ..." : "Connecting ...|Verbinde ...") : about;
            var fed = feed;
            t.Live = true;
            if (fed != null && Winds) { t.Behind = Behind; t.Room = Math.Max(0, fed.Here - fed.First); }
            if (playing && quiet && !heard && before != null) t.Artist = Lang.T("Coming up ...|Gleich ...");
            string now = song;
            if ((playing || held) && now.Length > 0 && !(quiet && heard))
            {
                int cut = now.IndexOf(" - ", StringComparison.Ordinal);
                t.Title = cut > 0 ? now.Substring(cut + 3).Trim() : now;
                t.Artist = cut > 0 ? now.Substring(0, cut).Trim() : s.Name;
                t.Source = Short(s.Name);
            }
            return t;
        }

        static readonly char[] Turkish = { 'İ', 'ı', 'Ş', 'ş', 'Ğ', 'ğ' };

        // For the small dot letters.
        public static string Short(string name)
        {
            name = name.Trim();
            name = name.IndexOfAny(Turkish) >= 0 ? name.ToUpper(CultureInfo.GetCultureInfo("tr-TR")) : name.ToUpperInvariant();
            return name.Length > 17 ? name.Substring(0, 17).Trim() : name;
        }

        void LoadIcon(Station station)
        {
            if (!IsWeb(station.Icon)) return;
            try
            {
                var bytes = Fetch(station.Icon, 2000000, 6000);
                if (station == Station) { icon = bytes; iconId--; }
            }
            catch (Exception) { }
        }

        // Most stations write the title between the sound data when asked to ("icy"). A short second
        // connection reads one such note; the player itself does not hand it out. Some servers with a
        // port of their own say it on a page instead.
        // null = this station never tells
        static string ReadSong(Station s)
        {
            string title = ReadNote(s);
            return string.IsNullOrEmpty(title) ? ReadElsewhere(s) ?? title : title;
        }

        // When the stream itself says nothing: the song list of the ad network, or the status page of the server.
        // Asked again after a while only where none of them knew anything.
        static readonly System.Collections.Concurrent.ConcurrentDictionary<string, DateTime> knowsNothing = new System.Collections.Concurrent.ConcurrentDictionary<string, DateTime>();

        internal static string ReadElsewhere(Station s)
        {
            DateTime until;
            if (knowsNothing.TryGetValue(s.Url, out until) && DateTime.UtcNow < until) return null;
            string title = ReadTriton(s) ?? ReadServer(s) ?? ReadStats(s) ?? ReadIcecast(s);
            if (title == null) { if (knowsNothing.Count > 3000) knowsNothing.Clear(); knowsNothing[s.Url] = DateTime.UtcNow.AddMinutes(10); }
            return title;
        }

        // StreamTheWorld (Triton) keeps a list of what each of its stations plays.
        static string ReadTriton(Station s)
        {
            if (s.Url.IndexOf("streamtheworld.com", StringComparison.OrdinalIgnoreCase) < 0) return null;
            var mount = Regex.Matches(s.Url.Split('?')[0], @"[A-Z][A-Z0-9_]{2,}").Cast<Match>().Select(m => m.Value).LastOrDefault();
            if (mount == null) return null;
            foreach (var name in new[] { mount, Regex.Replace(mount, "(AAC)?(_SC)?$", ""), Regex.Replace(mount, "_SC$", "") }.Distinct())
                try
                {
                    string xml = Encoding.UTF8.GetString(Fetch("https://np.tritondigital.com/public/nowplaying?mountName=" + Uri.EscapeDataString(name) + "&numberToFetch=1&eventType=track", 100000, 5000));
                    Func<string, string> part = key => { var m = Regex.Match(xml, "name=\"" + key + "\"><!\\[CDATA\\[(.*?)\\]\\]>", RegexOptions.Singleline); return m.Success ? WebUtility.HtmlDecode(m.Groups[1].Value).Trim() : ""; };
                    string title = part("cue_title"), artist = part("track_artist_name");
                    if (title.Length > 0) return Clean(artist.Length > 0 ? artist + " - " + title : title);
                }
                catch (Exception) { }
            return null;
        }

        // SHOUTcast 2 tells it as JSON.
        static string ReadStats(Station s)
        {
            Uri u;
            if (!Uri.TryCreate(s.Url, UriKind.Absolute, out u)) return null;
            try
            {
                var j = Json(Letters(Fetch(u.GetLeftPart(UriPartial.Authority) + "/stats?sid=1&json=1", 100000, 4000), s.Code));
                object v;
                string title = j != null && j.TryGetValue("songtitle", out v) && v != null ? Convert.ToString(v).Trim() : "";
                return title.Length == 0 ? null : Clean(title);
            }
            catch (Exception) { return null; }
        }

        // Icecast tells all its streams on one page; ours is the one with our path.
        static string ReadIcecast(Station s)
        {
            Uri u;
            if (!Uri.TryCreate(s.Url, UriKind.Absolute, out u)) return null;
            try
            {
                var j = Json(Letters(Fetch(u.GetLeftPart(UriPartial.Authority) + "/status-json.xsl", 400000, 4000), s.Code));
                var stats = Part(j, "icestats");
                object source;
                if (stats == null || !stats.TryGetValue("source", out source)) return null;
                var all = source is System.Collections.ArrayList ? ((System.Collections.ArrayList)source).OfType<Dictionary<string, object>>().ToList() : new List<Dictionary<string, object>> { source as Dictionary<string, object> };
                all.RemoveAll(x => x == null);
                var mine = all.FirstOrDefault(x => Text(x, "listenurl").EndsWith(u.AbsolutePath, StringComparison.OrdinalIgnoreCase)) ?? (all.Count == 1 ? all[0] : null);
                if (mine == null) return null;
                string title = Text(mine, "title"), artist = Text(mine, "artist");
                if (title.Length == 0) return null;
                return Clean(artist.Length > 0 && title.IndexOf(" - ", StringComparison.Ordinal) < 0 ? artist + " - " + title : title);
            }
            catch (Exception) { return null; }
        }

        static string ReadServer(Station s)
        {
            Uri u;
            if (!Uri.TryCreate(s.Url, UriKind.Absolute, out u) || u.IsDefaultPort) return null;
            try
            {
                string text = Letters(Fetch(u.GetLeftPart(UriPartial.Authority) + "/currentsong?sid=1", 400, 4000), s.Code).Trim();
                return text.Length == 0 || text.Contains("<") || text.Contains("\n") ? null : Clean(text);
            }
            catch (Exception) { return null; }          // another kind of server
        }

        static string ReadNote(Station s)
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
            if (Regex.IsMatch(title, @"^(https?://|www\.)\S+$", RegexOptions.IgnoreCase)) return "";          // only the address of the station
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
            var mine_ = query == null ? Mine() : null;
            var first = new QueueState { App = Short(Header), Status = "LOADING ...|LADE ..." };
            if (query == null) Add(first, mine_, true);
            List = first;
            ThreadPool.QueueUserWorkItem(x => {
                var state = new QueueState { App = first.App, Status = "NO STATIONS|KEINE SENDER" };
                if (query == null) Add(state, mine_, true);
                try
                {
                    var found = new List<Station>();
                    // a country or a genre: nearly all of it; a search: the best of names and genres
                    foreach (var part in query == null ? new[] { place.StartsWith("tag:") ? "tag=" + Uri.EscapeDataString(place.Substring(4)) : "countrycode=" + place } : Filters(query))
                        found.AddRange(Ask(part, query == null ? 500 : 200));
                    Add(state, found.OrderByDescending(s => s.Clicks), false);      // the most popular first, by name and by genre together
                }
                catch (Exception) { state.Status = "NO CONNECTION|KEINE VERBINDUNG"; }
                if (mine == search) List = state;
            });
        }

        void Add(QueueState state, IEnumerable<Station> stations, bool star)
        {
            foreach (var s in stations.ToList())
            {
                if (state.Entries.Count >= 500) return;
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

        static List<Station> Ask(string filter, int limit = 60)
        {
            string path = ".api.radio-browser.info/json/stations/search?hidebroken=true&order=clickcount&reverse=true&limit=" + limit + "&" + filter;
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
                var s = new Station { Id = text("stationuuid"), Name = text("name"), Url = text("url_resolved"), Icon = text("favicon"), Code = text("countrycode"), Hls = text("hls") == "1", Tags = text("tags") };
                int.TryParse(text("bitrate"), out s.Bitrate);
                int.TryParse(text("clickcount"), out s.Clicks);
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
        public void Remember(bool favorites) { row = favorites ? Mine() : List.Entries.Select(e => ((StationEntry)e).Station).ToList(); }

        // The same, but only looking: null when this station is not in the row.
        public Station NextInRow(int step)
        {
            if (Station == null) return null;
            var r = row;
            int at = r.FindIndex(s => s.Url == Station.Url);
            if (at < 0 || r.Count < 2)          // no list yet, as after the start: skipping will go through the favorites
            {
                if (Favorites.Count < 2) return null;
                r = Mine();
                at = r.FindIndex(s => s.Url == Station.Url);
                if (at < 0) return r[step > 0 ? (step - 1) % r.Count : r.Count - 1];
            }
            return r[(at + step + r.Count) % r.Count];
        }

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

        internal static byte[] Fetch(string url, int limit, int wait)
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
