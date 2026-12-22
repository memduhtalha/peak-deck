// The world trip (F6): the globe turns, you stop it and hear a station from there.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Input;

namespace RetroDeck
{
    public class Stop
    {
        public string Code, City, Land, Zone, State;
        public double Lat, Lon;

        public DateTime Clock()
        {
            try { return TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, Zone); }
            catch (TimeZoneNotFoundException) { return DateTime.UtcNow.AddHours(Math.Round(Lon / 15)); }        // by the sun
            catch (InvalidTimeZoneException) { return DateTime.UtcNow.AddHours(Math.Round(Lon / 15)); }
        }
    }

    public class TripPicture
    {
        public double Lat, Lon;                 // what the globe turns towards us
        public bool Spinning, Landed, Plane, Rolling;
        public double Roll;                     // 0..1 of the rolling out
        public int Stamps, Total;               // the passport
        public bool NewStamp;                   // a city seen for the first time
        public Stop From, To;                   // To = where we go or are
        public double Way;                      // 0..1 of the flight
        public double LandedFor;
        public string Station, Song;            // null = none yet
        public Report Report;
        public bool Star;
        public double Zoom = 1;                 // the globe moves back for a long flight
        public double StateFor = 99;            // since the globe spins, flies or landed: the panel opens
        public Stop[] Trail;                    // the last places of the trip, oldest first
        public HashSet<string> Stamped;         // cities in the passport
        public string SongBefore, StationBefore;
        public double SongFor = 99, StationFor = 99;
        public int StationWay = 1, StationAt, StationCount;
    }

    public partial class Radio
    {
        // Has the station that was chosen last been heard?
        public bool Heard { get { return heard; } }

        // The stations skipping goes through.
        public void Row(List<Station> stations) { row = stations.ToList(); }
        public List<Station> Row() { return row.ToList(); }

        // The most popular stations of a country; null = no connection.
        public static void Land(string code, string state, Action<List<Station>> got)
        {
            ThreadPool.QueueUserWorkItem(x => {
                List<Station> all = null;
                try { all = Ask("countrycode=" + code + (state.Length > 0 ? "&state=" + Uri.EscapeDataString(state) : "")); }
                catch (Exception) { }
                got(all);
            });
        }
    }

    partial class Deck
    {
        // code; city; country; latitude; longitude; time zone; part of the country
        static readonly Stop[] Stops = (
            "US;New York;USA;40.71;-74.01;Eastern Standard Time;New York\n" +
            "US;Los Angeles;USA;34.05;-118.24;Pacific Standard Time;California\n" +
            "US;Honolulu;Hawaii;21.31;-157.86;Hawaiian Standard Time;Hawaii\n" +
            "CA;Vancouver;Canada|Kanada;49.28;-123.12;Pacific Standard Time;British Columbia\n" +
            "CA;Montreal;Canada|Kanada;45.50;-73.57;Eastern Standard Time;Quebec\n" +
            "MX;Mexico City|Mexiko-Stadt;Mexico|Mexiko;19.43;-99.13;Central Standard Time (Mexico);\n" +
            "CU;Havana|Havanna;Cuba|Kuba;23.11;-82.37;Cuba Standard Time;\n" +
            "JM;Kingston;Jamaica|Jamaika;17.97;-76.79;SA Pacific Standard Time;\n" +
            "CO;Bogota;Colombia|Kolumbien;4.71;-74.07;SA Pacific Standard Time;\n" +
            "PE;Lima;Peru;-12.05;-77.04;SA Pacific Standard Time;\n" +
            "BR;Rio;Brazil|Brasilien;-22.91;-43.17;E. South America Standard Time;\n" +
            "AR;Buenos Aires;Argentina|Argentinien;-34.60;-58.38;Argentina Standard Time;\n" +
            "CL;Santiago;Chile;-33.45;-70.67;Pacific SA Standard Time;\n" +
            "UY;Montevideo;Uruguay;-34.90;-56.16;Montevideo Standard Time;\n" +
            "IS;Reykjavik;Iceland|Island;64.15;-21.94;Greenwich Standard Time;\n" +
            "IE;Dublin;Ireland|Irland;53.35;-6.26;GMT Standard Time;\n" +
            "GB;London;Great Britain|Großbritannien;51.51;-0.13;GMT Standard Time;\n" +
            "PT;Lisbon|Lissabon;Portugal;38.72;-9.14;GMT Standard Time;\n" +
            "ES;Madrid;Spain|Spanien;40.42;-3.70;Romance Standard Time;\n" +
            "FR;Paris;France|Frankreich;48.86;2.35;Romance Standard Time;\n" +
            "NL;Amsterdam;Netherlands|Niederlande;52.37;4.90;W. Europe Standard Time;\n" +
            "DE;Berlin;Germany|Deutschland;52.52;13.41;W. Europe Standard Time;\n" +
            "CH;Zurich|Zürich;Switzerland|Schweiz;47.38;8.54;W. Europe Standard Time;\n" +
            "AT;Vienna|Wien;Austria|Österreich;48.21;16.37;W. Europe Standard Time;\n" +
            "IT;Rome|Rom;Italy|Italien;41.90;12.50;W. Europe Standard Time;\n" +
            "DK;Copenhagen|Kopenhagen;Denmark|Dänemark;55.68;12.57;Romance Standard Time;\n" +
            "NO;Oslo;Norway|Norwegen;59.91;10.75;W. Europe Standard Time;\n" +
            "SE;Stockholm;Sweden|Schweden;59.33;18.07;W. Europe Standard Time;\n" +
            "FI;Helsinki;Finland|Finnland;60.17;24.94;FLE Standard Time;\n" +
            "PL;Warsaw|Warschau;Poland|Polen;52.23;21.01;Central European Standard Time;\n" +
            "CZ;Prague|Prag;Czechia|Tschechien;50.08;14.44;Central Europe Standard Time;\n" +
            "HU;Budapest;Hungary|Ungarn;47.50;19.04;Central Europe Standard Time;\n" +
            "HR;Zagreb;Croatia|Kroatien;45.81;15.98;Central European Standard Time;\n" +
            "RS;Belgrade|Belgrad;Serbia|Serbien;44.79;20.45;Central Europe Standard Time;\n" +
            "GR;Athens|Athen;Greece|Griechenland;37.98;23.73;GTB Standard Time;\n" +
            "RO;Bucharest|Bukarest;Romania|Rumänien;44.43;26.10;GTB Standard Time;\n" +
            "BG;Sofia;Bulgaria|Bulgarien;42.70;23.32;FLE Standard Time;\n" +
            "UA;Kyiv|Kiew;Ukraine;50.45;30.52;FLE Standard Time;\n" +
            "TR;Istanbul;Turkey|Türkei;41.01;28.98;Turkey Standard Time;\n" +
            "GE;Tbilisi|Tiflis;Georgia|Georgien;41.72;44.79;Georgian Standard Time;\n" +
            "EG;Cairo|Kairo;Egypt|Ägypten;30.04;31.24;Egypt Standard Time;\n" +
            "MA;Casablanca;Morocco|Marokko;33.57;-7.59;Morocco Standard Time;\n" +
            "SN;Dakar;Senegal;14.72;-17.47;Greenwich Standard Time;\n" +
            "GH;Accra;Ghana;5.60;-0.19;Greenwich Standard Time;\n" +
            "NG;Lagos;Nigeria;6.52;3.38;W. Central Africa Standard Time;\n" +
            "KE;Nairobi;Kenya|Kenia;-1.29;36.82;E. Africa Standard Time;\n" +
            "ZA;Cape Town|Kapstadt;South Africa|Südafrika;-33.92;18.42;South Africa Standard Time;\n" +
            "IL;Tel Aviv;Israel;32.09;34.78;Israel Standard Time;\n" +
            "LB;Beirut;Lebanon|Libanon;33.89;35.50;Middle East Standard Time;\n" +
            "AE;Dubai;Emirates|Emirate;25.20;55.27;Arabian Standard Time;\n" +
            "IN;Mumbai;India|Indien;19.08;72.88;India Standard Time;\n" +
            "LK;Colombo;Sri Lanka;6.93;79.86;Sri Lanka Standard Time;\n" +
            "NP;Kathmandu;Nepal;27.72;85.32;Nepal Standard Time;\n" +
            "TH;Bangkok;Thailand;13.76;100.50;SE Asia Standard Time;\n" +
            "VN;Hanoi;Vietnam;21.03;105.85;SE Asia Standard Time;\n" +
            "SG;Singapore|Singapur;Singapore|Singapur;1.35;103.82;Singapore Standard Time;\n" +
            "ID;Jakarta;Indonesia|Indonesien;-6.21;106.85;SE Asia Standard Time;\n" +
            "PH;Manila;Philippines|Philippinen;14.60;120.98;Singapore Standard Time;\n" +
            "HK;Hong Kong|Hongkong;China;22.32;114.17;China Standard Time;\n" +
            "TW;Taipei|Taipeh;Taiwan;25.03;121.57;Taipei Standard Time;\n" +
            "KR;Seoul;South Korea|Südkorea;37.57;126.98;Korea Standard Time;\n" +
            "JP;Tokyo|Tokio;Japan;35.68;139.69;Tokyo Standard Time;\n" +
            "MN;Ulaanbaatar|Ulan-Bator;Mongolia|Mongolei;47.89;106.91;Ulaanbaatar Standard Time;\n" +
            "AU;Sydney;Australia|Australien;-33.87;151.21;AUS Eastern Standard Time;New South Wales\n" +
            "AU;Perth;Australia|Australien;-31.95;115.86;W. Australia Standard Time;Western Australia\n" +
            "NZ;Auckland;New Zealand|Neuseeland;-36.85;174.76;New Zealand Standard Time;").Split('\n').Select(line => {
                var p = line.Split(';');
                return new Stop { Code = p[0], City = p[1], Land = p[2], Lat = double.Parse(p[3], CultureInfo.InvariantCulture), Lon = double.Parse(p[4], CultureInfo.InvariantCulture), Zone = p[5], State = p[6] };
            }).OrderBy(s => s.Lon).ToArray();

        public static IEnumerable<Stop> AllStops { get { return Stops; } }

        enum Going { Spin, Fly, There, Hold }      // Hold: a hand on the globe
        const double SpinSpeed = 110;           // degrees in a second

        Going going;
        double globeLat = 18, globeLon = 10, goFrom, goTime, goLon, goWay, goLat, tripLast;
        Stop stop, stopBefore;
        bool byPlane;
        readonly List<Stop> visited = new List<Stop>();
        readonly Weather away = new Weather();
        volatile List<Station> tripStations;    // what the directory said
        volatile bool tripLoading, tripOffline;
        int tripTurn, tripAt, tripTries;
        Station tripStation;                    // the one we tuned to
        double tripTuned;

        bool InTrip() { return settings.View == View.World; }

        void ToggleTrip()
        {
            if (InTrip()) { LeaveReview(); return; }
            CloseList();
            NotePage();
            NoteMusic();
            settings.View = View.World;
            tripLast = clock.Elapsed.TotalSeconds;
            if (stop == null) Spin();           // otherwise we are still where we were
            oel.Wipe();
        }

        // What was playing before the trip; Esc goes back to it.
        string cameFrom;                        // "radio", "music", "player"; null = silence
        Station cameStation;
        List<Station> cameRow;
        bool tripTold;

        void NoteMusic()
        {
            cameFrom = null;
            var track = Source_;
            if (radio.On) { if (radio.Playing && radio.Station != null) { cameFrom = "radio"; cameStation = radio.Station; cameRow = radio.Row(); } }
            else if (music.On) { if (music.Playing) cameFrom = "music"; }
            else if (track != null && track.Playing) cameFrom = "player";
        }

        void BackToMusic()
        {
            string from = cameFrom;
            cameFrom = null;
            // only when a station of the trip is what is heard now
            if (from == null || !radio.On || tripStation == null || radio.Station == null || radio.Station.Url != tripStation.Url) return;
            if (from == "radio" && cameStation.Url == radio.Station.Url) return;        // we never left it
            tripStation = null;
            if (from == "radio") { radio.Row(cameRow); Tune(cameStation); }
            else if (from == "music") MusicOn(true);
            else { RadioOff(); media.Send("wake"); }
            Spin();
            Say(T("BACK TO YOUR MUSIC|ZURÜCK ZUR MUSIK"));
        }

        void Spin() { going = Going.Spin; spinFrom = clock.Elapsed.TotalSeconds; }

        double spinFrom;
        readonly List<Stop> trail = new List<Stop>();
        HashSet<string> passShown;
        string songShown, songBefore, stationShown, stationBefore;
        double songAt = -99, stationAt = -99;
        int stationWay = 1;

        // The globe runs out and stops where it stops: the name on the display is the place.
        void StopGlobe() { Roll(SpinSpeed); }

        // speed in degrees a second, + = the way it spins; it slows down evenly and halts on a city not seen lately
        void Roll(double speed)
        {
            int way = speed < 0 ? -1 : 1;
            double fast = Math.Max(40, Math.Min(700, Math.Abs(speed))), wish = fast * 1.2;
            Func<Stop, double> ahead = s => { double d = ((s.Lon - globeLon) * way % 360 + 360) % 360; return d < wish * 0.35 ? d + 360 : d; };
            var fresh = Stops.Where(s => !visited.Contains(s)).ToArray();
            if (settings.TripFill)                                 // the passport is filled first
            {
                ReadPass();
                var unseen = fresh.Where(s => !pass.Contains(s.City)).ToArray();
                if (unseen.Length > 0) fresh = unseen;
            }
            var near = fresh.Where(s => ahead(s) > wish * 0.6 && ahead(s) < wish * 1.6).ToArray();
            var to = near.Length > 0 ? near[dice.Next(near.Length)] : fresh.OrderBy(s => Math.Abs(ahead(s) - wish)).First();
            double far = ahead(to);
            GoTo(to, false, far * way, Math.Max(0.9, Math.Min(7, 2 * far / fast)));
        }

        void GoTo(Stop to, bool plane) { GoTo(to, plane, 0, 0); }

        void GoTo(Stop to, bool plane, double rollWay, double rollTime)
        {
            stopBefore = plane ? stop : null;
            stop = to;
            visited.Remove(to); visited.Add(to);
            if (visited.Count > 20) visited.RemoveAt(0);
            byPlane = plane && stopBefore != null;
            going = Going.Fly;
            goFrom = clock.Elapsed.TotalSeconds;
            goLon = globeLon; goLat = globeLat;
            if (byPlane)
            {
                goWay = Turned(to.Lon - globeLon);
                goTime = 2.2 + Oel.Apart(stopBefore, to) / 180 * 3;
            }
            else if (rollTime > 0) { goWay = rollWay; goTime = rollTime; }
            else
            {
                goWay = ((to.Lon - globeLon) % 360 + 360) % 360;
                if (goWay < 170) goWay += 360;
                goTime = 2 * goWay / SpinSpeed;
            }
            rolledPast = null;
            // the stations and the weather come while we are on the way
            int mine = Interlocked.Increment(ref tripTurn);
            tripStations = null; tripLoading = true; tripOffline = false; tripStation = null; tripTries = 0; tripChosen = -1;
            Radio.Land(to.Code, to.State, all => { if (mine != tripTurn) return; tripOffline = all == null; tripStations = all ?? new List<Station>(); tripLoading = false; });
            away.Go(new Town { Name = to.City, Lat = to.Lat, Lon = to.Lon });
        }

        static double Turned(double degrees) { return (degrees % 360 + 540) % 360 - 180; }

        void NextStop(int step)
        {
            if (going == Going.Hold) return;
            if (going == Going.Spin || stop == null) { StopGlobe(); return; }
            int at = Array.IndexOf(Stops, stop);
            Stop next = null;
            if (settings.TripFill)
            {
                ReadPass();
                for (int i = 1; i < Stops.Length && next == null; i++) { var s = Stops[((at + step * i) % Stops.Length + Stops.Length) % Stops.Length]; if (!pass.Contains(s.City)) next = s; }
            }
            GoTo(next ?? Stops[(at + step + Stops.Length) % Stops.Length], true);
        }

        void NextTripStation(int step)
        {
            var all = tripStations;
            if (going != Going.There || all == null || all.Count == 0) return;
            tripAt = (tripAt + step + all.Count) % all.Count;
            tripTries = 0;
            stationWay = step < 0 ? -1 : 1;
            TuneTrip(all);
        }

        // Words, prayers and sport: the trip wants music. Names and tags in many languages.
        static readonly Regex Talk = new Regex(@"news|talk|info|notici|nachricht|haber|sport|quran|koran|coran|qur'an|islam|religio|christ|church|kirche|gospel|sermon|predigt|bible|bibel|catholic|katoli|worship|prayer|ilahi|dini|parlament|parliament|politic|قرآن|القرآن|إسلام|دين|بث مباشر", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        static bool Music(Station s) { return !Talk.IsMatch(s.Name + " " + s.Tags); }

        // ---------- the passport: where we were, and which stations we heard there ----------
        HashSet<string> pass, passHeard;
        string PassFile { get { return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "passport.txt"); } }

        void ReadPass()
        {
            if (pass != null) return;
            pass = new HashSet<string>(); passHeard = new HashSet<string>();
            try
            {
                if (System.IO.File.Exists(PassFile))
                    foreach (var line in Safe.Read(PassFile))
                    {
                        if (line.StartsWith("C\t")) pass.Add(line.Substring(2));
                        else if (line.StartsWith("S\t")) passHeard.Add(line.Substring(2));
                    }
            }
            catch (Exception) { }
        }

        void WritePass()
        {
            if (demo) return;
            try { Safe.Write(PassFile, pass.Select(c => "C\t" + c).Concat(passHeard.Select(s => "S\t" + s)).ToArray()); }
            catch (Exception) { }
        }

        int Stamps { get { ReadPass(); return Stops.Count(s => pass.Contains(s.City)); } }

        void TuneTrip(List<Station> all)
        {
            tripStation = all[tripAt];
            tripTuned = clock.Elapsed.TotalSeconds;
            radio.Row(all);
            Tune(tripStation);
            if (!InTrip()) settings.View = View.World;      // the radio was switched on for the first time and shows its list
        }

        void FollowTrip(double t)
        {
            double dt = Math.Min(0.1, t - tripLast);
            tripLast = t;
            if (!InTrip()) return;
            away.Follow();
            if (going == Going.Spin)
            {
                globeLon = Turned(globeLon + SpinSpeed * dt);
                globeLat += (18 - globeLat) * (1 - Math.Exp(-dt * 2));
            }
            else if (going == Going.Fly)
            {
                // the station is chosen on the way, so that it can be fetched before we are there
                var ahead = tripStations;
                if (tripChosen < 0 && ahead != null && ahead.Count > 0) tripChosen = ChooseTrip(ahead);
                double part = Math.Min(1, (t - goFrom) / goTime), eased = byPlane ? part * part * (3 - 2 * part) : 1 - (1 - part) * (1 - part), aim = Math.Max(-42, Math.Min(42, stop.Lat));
                // the view follows the plane a little late: it flies away from the middle and is caught up at the end
                double lag = Math.Max(0, Math.Min(1, (part - 0.12) / 0.88)), view = lag * lag * (3 - 2 * lag);
                if (byPlane) Oel.Along(stopBefore, stop, view, out globeLat, out globeLon); else { globeLon = Turned(goLon + goWay * eased); globeLat = goLat + (aim - goLat) * eased; }
                globeLat = Math.Max(-42, Math.Min(42, globeLat));
                if (!byPlane)                                   // every city that passes ticks, slower and slower
                {
                    var past = Nearest();
                    if (past != rolledPast) { if (rolledPast != null && part < 0.97) Clicks.Tick(); rolledPast = past; }
                }
                if (part < 1) return;
                going = Going.There;
                goFrom = t;
                tripAt = -1;
                ReadPass();
                newStamp = pass.Add(stop.City);
                if (trail.Count == 0 || trail[trail.Count - 1] != stop) trail.Add(stop);
                if (trail.Count > 8) trail.RemoveAt(0);
                if (newStamp) { WritePass(); Clicks.Down(); }
            }
            if (going != Going.There) return;
            var all = tripStations;
            if (all == null || all.Count == 0) return;
            if (tripAt < 0)                                     // just landed: music we have not heard there yet, among the better known
            {
                tripAt = tripChosen >= 0 && tripChosen < all.Count ? tripChosen : ChooseTrip(all);
                passHeard.Add(all[tripAt].Url);
                WritePass();
                TuneTrip(all);
                if (cameFrom != null && !tripTold) { tripTold = true; Notice(T("ESC = BACK TO YOUR MUSIC,  F6 = KEEP THE STATION|ESC = ZURÜCK ZUR MUSIK,  F6 = SENDER BEHALTEN")); }
                return;
            }
            // it does not answer: the next one, please
            bool ours = radio.On && radio.Station != null && tripStation != null && radio.Station.Url == tripStation.Url;
            if (tripStation == null || !radio.On || ours && radio.Heard || tripTries >= 5) return;
            if (ours && (radio.Playing || radio.Held) && t - tripTuned < 14) return;
            if (!ours && t - tripTuned > 20) { tripStation = null; return; }        // somebody chose another one
            tripTries++;
            if (tripStation != null) deadTrip.Add(tripStation.Url);
            tripAt = (tripAt + 1) % all.Count;
            TuneTrip(all);
        }

        Stop rolledPast;
        bool newStamp;
        int tripChosen = -1;
        static readonly HashSet<string> deadTrip = new HashSet<string>();      // stations of the trip that did not answer, until PEAK closes

        // Music we have not heard there yet, among the better known; stations that greet with an ad come last.
        int ChooseTrip(List<Station> all)
        {
            ReadPass();
            var music = Enumerable.Range(0, all.Count).Where(i => Music(all[i])).ToArray();
            var unheard = music.Where(i => !passHeard.Contains(all[i].Url)).ToArray();
            if (unheard.Length == 0) { foreach (var i in music) passHeard.Remove(all[i].Url); unheard = music; }      // all heard: from the start
            var top = unheard.Take(25).ToArray();
            var alive = top.Where(i => !deadTrip.Contains(all[i].Url)).ToArray();
            if (alive.Length > 0) top = alive;
            var clean = top.Where(i => !Radio.AdsLikely(all[i])).ToArray();
            if (clean.Length > 0) top = clean;
            return top.Length > 0 ? top[dice.Next(top.Length)] : 0;
        }

        // ---------- what is fetched ahead ----------
        double warmedAt;

        void WarmUp(double t)
        {
            if (t - warmedAt < 1) return;
            warmedAt = t;
            var alarm = AlarmCheck(t);
            Network.Look();
            bool ahead = settings.Prewarm && !Network.Metered;          // not where every megabyte counts
            radio.Prewarm = (ahead || alarm != null) && !demo;
            var wish = new List<Station>();
            // only while something plays, and two minutes longer: a paused radio must not load all night
            if (radio.Playing) playedAt = t;
            bool live = t - playedAt < 120;
            var all = tripStations;
            if (InTrip() && all != null && all.Count > 0)
            {
                if (going == Going.Fly && tripChosen >= 0 && tripChosen < all.Count) wish.Add(all[tripChosen]);
                else if (live && going == Going.There && tripAt >= 0 && tripAt < all.Count) { wish.Add(all[(tripAt + 1) % all.Count]); wish.Add(all[(tripAt - 1 + all.Count) % all.Count]); }
            }
            else if (radio.On && live)
            {
                if (escapeFrom != null) wish.Add(escapeFrom);
                if (InLib() && t - selectedSince > 0.6 && selected < radio.List.Entries.Count) { var e = radio.List.Entries[selected] as StationEntry; if (e != null) wish.Add(e.Station); }
                wish.Add(radio.NextInRow(1)); wish.Add(radio.NextInRow(-1)); wish.Add(radio.NextInRow(2));       // two ahead: skipping on, the next one is ready too
            }
            // just started: the station from last time and its neighbours are ready when somebody presses play
            else if (radio.On && t < 300 && playedAt < 0) { wish.Add(radio.Station); wish.Add(radio.NextInRow(1)); wish.Add(radio.NextInRow(-1)); }
            if (!ahead) wish.Clear();
            if (alarm != null) wish.InsertRange(0, alarm);
            radio.Warm(wish.Where(s => s != null).GroupBy(s => s.Url).Select(g => g.First()));
            FleeAds(t);
            WatchFavorites(t);
        }

        // ---------- away from an ad break, and back ----------
        Station escapeFrom, escapeTo;
        double escapeAt, escapeUntil, playedAt = -999;

        void FleeAds(double t)
        {
            if (!radio.Playing && !radio.GaveUp) { escapeFrom = null; return; }          // paused or stopped: PEAK never starts to play by itself
            if (escapeFrom != null)
            {
                if (!radio.On || radio.Station == null || radio.Station.Url != escapeTo.Url) { escapeFrom = null; return; }     // the user chose something else
                if (radio.GaveUp || t - escapeAt > 6 && t >= escapeUntil && radio.AdOver(escapeFrom.Url) || t - escapeAt > 240)
                {
                    var back = escapeFrom;
                    escapeFrom = null;
                    Tune(back);
                    Notice(T("BACK ON|ZURÜCK AUF") + " " + back.Name.ToUpperInvariant());
                }
                return;
            }
            if (!settings.AdEscape || !radio.On || !radio.Playing || InTrip() || radio.Station == null || radio.Behind > 1.5 || radio.AdLeft < 8) return;
            var to = new[] { radio.NextInRow(1), radio.NextInRow(-1) }.Where(s => s != null).OrderByDescending(s => radio.IsWarm(s.Url)).FirstOrDefault();
            if (to == null) return;
            escapeFrom = radio.Station; escapeTo = to; escapeAt = t; escapeUntil = t + Math.Min(200, radio.AdLeft);
            Tune(to);
            Notice(T("AD BREAK ON|WERBEPAUSE AUF") + " " + escapeFrom.Name.ToUpperInvariant() + T(": BACK WHEN IT IS OVER|: ZURÜCK, SOBALD SIE VORBEI IST"));
        }

        // ---------- a remembered song on one of my stations ----------
        double favoritesAt;
        Station songOn;
        double songOnAt = -999;
        readonly HashSet<string> songsTold = new HashSet<string>();

        Station SongFound() { return songOn != null && clock.Elapsed.TotalSeconds - songOnAt < 120 && (radio.Station == null || radio.Station.Url != songOn.Url) ? songOn : null; }

        void GoToSong()
        {
            var s = SongFound();
            if (s == null) { Say(T("NO REMEMBERED SONG ON AIR|KEIN GEMERKTER SONG IM RADIO")); return; }
            songOn = null;
            radio.Remember(true);
            Tune(s);
        }

        void WatchFavorites(double t)
        {
            if (!settings.SongAlert || settings.Stream || Network.Metered || !radio.Playing || asleep || InTrip() || t - favoritesAt < 5) return;
            favoritesAt = t;
            var likes = Likes;
            if (likes.Count == 0) return;
            foreach (var s in radio.Favorites.Take(8).ToList())
            {
                if (radio.Station != null && s.Url == radio.Station.Url) continue;
                string song = radio.Probe(s);
                if (string.IsNullOrEmpty(song)) continue;
                int dash = song.IndexOf(" - ", StringComparison.Ordinal);
                if (dash <= 0) continue;
                string a = song.Substring(0, dash).Trim(), b = song.Substring(dash + 3).Trim();
                if (!likes.Any(l => l.Is(a, b) || l.Is(b, a))) continue;
                if (!songsTold.Add(s.Url + "\n" + song)) continue;
                if (songsTold.Count > 500) songsTold.Clear();
                songOn = s; songOnAt = t;
                Clicks.Tick();
                Notice(T("YOUR SONG ON|DEIN SONG AUF") + " " + s.Name.ToUpperInvariant() + ": " + song + T("   F7 = GO THERE|   F7 = HIN"));
                return;
            }
        }

        Stop Nearest() { return Stops.OrderBy(s => Math.Abs(Turned(s.Lon - globeLon))).First(); }

        TripPicture TripNow(double t)
        {
            if (!InTrip()) return null;
            ReadPass();
            if (passShown == null || passShown.Count != pass.Count) passShown = new HashSet<string>(pass);
            var p = new TripPicture { Lat = globeLat, Lon = globeLon, Spinning = going == Going.Spin || going == Going.Hold, Landed = going == Going.There, Plane = byPlane, From = stopBefore, To = stop, LandedFor = t - goFrom, Stamps = Stamps, Total = Stops.Length, NewStamp = newStamp,
                Trail = trail.ToArray(), Stamped = passShown };
            if (p.Spinning) { p.To = Nearest(); p.StateFor = going == Going.Hold ? 99 : t - spinFrom; return p; }
            p.Way = going == Going.There ? 1 : Math.Min(1, (t - goFrom) / goTime);
            if (going == Going.Fly && !byPlane) { p.Rolling = true; p.Roll = p.Way; p.To = p.Way > 0.92 ? stop : Nearest(); return p; }
            p.StateFor = t - goFrom;
            if (going == Going.Fly && byPlane && stopBefore != null)
                p.Zoom = 1 - 0.22 * Math.Sin(Math.PI * p.Way) * Math.Min(1, Oel.Apart(stopBefore, stop) / 40);
            if (going == Going.There && p.LandedFor < 0.45) p.Zoom = 1 + 0.07 * Math.Sin(Math.PI * p.LandedFor / 0.45);      // it lands with a small thump
            if (going != Going.There) return p;
            p.Report = away.Now;
            if (tripLoading) p.Station = T("Looking for stations ...|Suche Sender ...");
            else if (tripOffline) p.Station = T("No connection|Keine Verbindung");
            else if (tripStations != null && tripStations.Count == 0) p.Station = T("No stations here|Hier gibt es keine Sender");
            else if (radio.On && radio.Station != null)
            {
                var track = radio.Track();
                p.Station = radio.Station.Name;
                p.Star = radio.IsFavorite(radio.Station);
                p.Song = !radio.Heard || track.Title == radio.Station.Name ? track.Artist : track.Artist == radio.Station.Name ? track.Title : track.Title + "  -  " + track.Artist;
                var all = tripStations;
                if (all != null && tripStation != null && radio.Station.Url == tripStation.Url) { p.StationAt = tripAt + 1; p.StationCount = all.Count; }
            }
            // a new song or station slides in, the one before slides out
            if (p.Song != songShown) { songBefore = songShown; songShown = p.Song; songAt = t; }
            if (p.Station != stationShown) { stationBefore = stationShown; stationShown = p.Station; stationAt = t; }
            p.SongBefore = songBefore; p.SongFor = t - songAt;
            p.StationBefore = stationBefore; p.StationFor = t - stationAt; p.StationWay = stationWay;
            return p;
        }

        bool TripKey(KeyEventArgs e)
        {
            if (!InTrip() || Keyboard.Modifiers != ModifierKeys.None) return false;
            if (e.Key == Key.Enter || e.Key == Key.Space && going == Going.Spin) { if (!e.IsRepeat) TripEnter(); }
            else if (e.Key == Key.Left) { if (!e.IsRepeat) NextStop(-1); }
            else if (e.Key == Key.Right) { if (!e.IsRepeat) NextStop(1); }
            else if (e.Key == Key.Up) NextTripStation(-1);
            else if (e.Key == Key.Down) NextTripStation(1);
            else if (e.Key == Key.Escape) { LeaveReview(); BackToMusic(); }
            else return false;
            return true;
        }

        void TripEnter() { if (going == Going.Spin) StopGlobe(); else if (going == Going.There) Spin(); }

        // ---------- the hand on the globe: a click stops it, pulling turns it, letting go rolls it out ----------
        bool tripDrag, tripMoved;
        double dragX, dragAt, dragSpeed;

        void TripPress(double x)
        {
            if (x > 70 || going == Going.Fly) { TripEnter(); return; }
            tripDrag = true; tripMoved = false; dragX = x; dragAt = clock.Elapsed.TotalSeconds; dragSpeed = 0;
        }

        void TripPull(double x)
        {
            if (!tripDrag) return;
            double t = clock.Elapsed.TotalSeconds, dx = x - dragX, dt = Math.Max(0.005, t - dragAt);
            if (!tripMoved && Math.Abs(dx) < 1.5) return;
            if (!tripMoved) { tripMoved = true; going = Going.Hold; }
            double turn = -dx * 2.0;                            // a dot on the display is two degrees on the globe
            globeLon = Turned(globeLon + turn);
            dragSpeed = dragSpeed * 0.5 + turn / dt * 0.5;
            dragX = x; dragAt = t;
        }

        void TripLetGo()
        {
            if (!tripDrag) return;
            tripDrag = false;
            if (!tripMoved) { TripEnter(); return; }
            double speed = clock.Elapsed.TotalSeconds - dragAt > 0.15 ? 0 : dragSpeed;
            Roll(Math.Abs(speed) < 40 ? (speed < 0 ? -40 : 40) : speed);
        }
    }
}
