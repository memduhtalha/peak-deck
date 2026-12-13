// The weather from open-meteo.com: free, no account. It only learns the town that was typed in.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace RetroDeck
{
    public class Town
    {
        public string Name = "", Where = "";
        public double Lat, Lon;

        static string Short(double v) { return v.ToString("0.00", CultureInfo.InvariantCulture); }
        public string Query { get { return "latitude=" + Short(Lat) + "&longitude=" + Short(Lon); } }

        // one line of settings.ini
        public string Line() { return Short(Lat) + ";" + Short(Lon) + ";" + Name.Replace(';', ' ').Replace('=', ' ').Replace('\n', ' ').Replace('\r', ' '); }

        public static Town Parse(string line)
        {
            var p = (line ?? "").Split(new[] { ';' }, 3);
            double lat, lon;
            if (p.Length < 3 || p[2].Trim().Length == 0) return null;
            if (!double.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out lat) || !double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out lon)) return null;
            return Math.Abs(lat) <= 90 && Math.Abs(lon) <= 180 ? new Town { Lat = lat, Lon = lon, Name = p[2].Trim() } : null;
        }
    }

    public enum Sky { Clear, Fair, Cloudy, Fog, Drizzle, Rain, Snow, Storm }

    public class Report
    {
        public class Hour { public DateTime Time; public double Degrees, Chance, Rain; public Sky Sky; public bool Night; }
        public class Day { public DateTime Date, Rise, Set; public double Low, High, Chance; public Sky Sky; }
        public class Quarter { public DateTime From; public double Rain; }      // UTC, mm

        public DateTime Got;                    // UTC
        public double Degrees, Feels, Wind;
        public Sky Sky;
        public int Code;
        public bool Night;
        public List<Hour> Hours = new List<Hour>();
        public List<Day> Days = new List<Day>();
        public List<Quarter> Soon = new List<Quarter>();

        // WMO weather codes
        public static Sky Of(int code)
        {
            if (code <= 1) return Sky.Clear;
            if (code == 2) return Sky.Fair;
            if (code == 45 || code == 48) return Sky.Fog;
            if (code >= 51 && code <= 57) return Sky.Drizzle;
            if (code >= 71 && code <= 77 || code == 85 || code == 86) return Sky.Snow;
            if (code >= 95) return Sky.Storm;
            return code >= 61 && code <= 82 ? Sky.Rain : Sky.Cloudy;
        }

        public static string Word(int code)
        {
            switch (code)
            {
                case 0: return "Clear|Klar";
                case 1: return "Mostly clear|Meist klar";
                case 2: return "Some clouds|Leicht bewölkt";
                case 3: return "Overcast|Bedeckt";
                case 45: case 48: return "Fog|Nebel";
                case 51: case 53: case 55: return "Drizzle|Nieselregen";
                case 56: case 57: case 66: case 67: return "Freezing rain|Eisregen";
                case 61: return "Light rain|Leichter Regen";
                case 63: return "Rain|Regen";
                case 65: return "Heavy rain|Starker Regen";
                case 71: return "Light snow|Leichter Schnee";
                case 73: case 77: return "Snow|Schneefall";
                case 75: return "Heavy snow|Starker Schnee";
                case 80: case 81: return "Showers|Schauer";
                case 82: return "Heavy showers|Starke Schauer";
                case 85: case 86: return "Snow showers|Schneeschauer";
                case 95: return "Thunderstorm|Gewitter";
                case 96: case 99: return "Storm with hail|Hagelgewitter";
                default: return "Changeable|Wechselhaft";
            }
        }

        // Minutes until it begins to rain; -1 = not within the next hour, or it rains already.
        public int RainIn(DateTime utc)
        {
            int at = Soon.FindLastIndex(s => s.From <= utc);
            if (at < 0 || Soon[at].Rain >= 0.1 || Sky >= Sky.Drizzle) return -1;
            for (int i = at + 1; i < Soon.Count; i++)
                if (Soon[i].Rain >= 0.1)
                {
                    double minutes = (Soon[i].From - utc).TotalMinutes;
                    return minutes <= 60 ? Math.Max(5, (int)Math.Ceiling(minutes / 5) * 5) : -1;
                }
            return -1;
        }
    }

    public class Weather
    {
        public static string Server = "https://api.open-meteo.com", Finder = "https://geocoding-api.open-meteo.com";
        public volatile Report Now;
        public volatile bool Failed;
        public volatile List<Town> Found;       // null = still looking
        public volatile bool NoFinder;          // the finder did not answer
        Town town;
        long next;                              // ticks, UTC
        int turn, find;
        volatile bool busy;

        public void Go(Town t) { Interlocked.Increment(ref turn); town = t; Now = null; Failed = false; Interlocked.Exchange(ref next, 0); busy = false; }

        // Called now and then; asks once every quarter of an hour.
        public void Follow()
        {
            var t = town;
            if (t == null || busy || DateTime.UtcNow.Ticks < Interlocked.Read(ref next)) return;
            busy = true;
            int mine = turn;
            ThreadPool.QueueUserWorkItem(x => {
                Report r = null;
                try
                {
                    r = Read(Fetch(Server + "/v1/forecast?" + t.Query
                        + "&current=temperature_2m,apparent_temperature,weather_code,wind_speed_10m,is_day&minutely_15=precipitation&forecast_minutely_15=12"
                        + "&hourly=temperature_2m,precipitation_probability,precipitation,weather_code,is_day&forecast_hours=25"
                        + "&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max,sunrise,sunset&forecast_days=7&timeformat=unixtime&timezone=auto"));
                }
                catch (Exception) { }           // no network or nonsense in the answer: try again later
                if (mine != turn) return;
                var old = Now;
                if (r != null) Now = r;
                else if (old != null && (DateTime.UtcNow - old.Got).TotalHours > 3) Now = null;
                Failed = r == null;
                Interlocked.Exchange(ref next, DateTime.UtcNow.AddMinutes(r != null ? 15 : 1).Ticks);
                busy = false;
            });
        }

        public void Find(string name, bool german)
        {
            int mine = Interlocked.Increment(ref find);
            Found = null; NoFinder = false;
            ThreadPool.QueueUserWorkItem(x => {
                var list = new List<Town>();
                bool bad = false;
                try
                {
                    object rows;
                    if (Parse(Fetch(Finder + "/v1/search?name=" + Uri.EscapeDataString(name) + "&count=8&format=json&language=" + (german ? "de" : "en"))).TryGetValue("results", out rows))
                        foreach (Dictionary<string, object> r in (IEnumerable)rows)
                        {
                            string land = Word(r, "country"), part = Word(r, "admin1"), own = Word(r, "name");
                            list.Add(new Town { Name = own, Where = part.Length > 0 && part != own ? part + ", " + land : land, Lat = Number(r["latitude"]), Lon = Number(r["longitude"]) });
                        }
                }
                catch (Exception) { bad = true; }
                if (mine != find) return;
                NoFinder = bad; Found = list;
            });
        }

        static string Word(Dictionary<string, object> r, string key) { object v; return r.TryGetValue(key, out v) ? v as string ?? "" : ""; }
        static double Number(object v) { return v == null ? double.NaN : Convert.ToDouble(v, CultureInfo.InvariantCulture); }
        static double Some(object v) { return v == null ? 0 : Number(v); }
        static Dictionary<string, object> Parse(string json) { return new JavaScriptSerializer { MaxJsonLength = 1000000 }.Deserialize<Dictionary<string, object>>(json); }
        static List<object> Row(object part, string key) { return ((IEnumerable)((Dictionary<string, object>)part)[key]).Cast<object>().ToList(); }
        static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public static Report Read(string json)
        {
            var all = Parse(json);
            double shift = Number(all["utc_offset_seconds"]);
            Func<object, DateTime> local = v => Epoch.AddSeconds(Some(v) + shift);         // the clock of that town
            Func<object, Sky> sky = v => Report.Of(v == null ? 3 : (int)Number(v));
            var now = (Dictionary<string, object>)all["current"];
            var r = new Report { Got = DateTime.UtcNow, Degrees = Number(now["temperature_2m"]), Feels = Number(now["apparent_temperature"]), Wind = Some(now["wind_speed_10m"]), Code = (int)Number(now["weather_code"]), Night = Number(now["is_day"]) == 0 };
            if (double.IsNaN(r.Degrees)) return null;
            if (double.IsNaN(r.Feels)) r.Feels = r.Degrees;
            r.Sky = Report.Of(r.Code);
            object part = all["hourly"];
            var time = Row(part, "time"); var code = Row(part, "weather_code"); var chance = Row(part, "precipitation_probability");
            var degrees = Row(part, "temperature_2m"); var rain = Row(part, "precipitation"); var light = Row(part, "is_day");
            for (int i = 0; i < time.Count; i++)
                if (degrees[i] != null) r.Hours.Add(new Report.Hour { Time = local(time[i]), Degrees = Number(degrees[i]), Chance = Some(chance[i]), Rain = Some(rain[i]), Sky = sky(code[i]), Night = Some(light[i]) == 0 });
            part = all["daily"];
            time = Row(part, "time"); code = Row(part, "weather_code"); chance = Row(part, "precipitation_probability_max");
            var high = Row(part, "temperature_2m_max"); var low = Row(part, "temperature_2m_min"); var rise = Row(part, "sunrise"); var set = Row(part, "sunset");
            for (int i = 0; i < time.Count; i++)
                if (high[i] != null && low[i] != null) r.Days.Add(new Report.Day { Date = local(time[i]), High = Number(high[i]), Low = Number(low[i]), Chance = Some(chance[i]), Sky = sky(code[i]), Rise = local(rise[i]), Set = local(set[i]) });
            if (all.TryGetValue("minutely_15", out part))
            {
                time = Row(part, "time"); rain = Row(part, "precipitation");
                for (int i = 0; i < time.Count; i++) r.Soon.Add(new Report.Quarter { From = Epoch.AddSeconds(Number(time[i])), Rain = Some(rain[i]) });
            }
            return r;
        }

        static string Fetch(string url)
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;      // TLS 1.2
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "PEAK";
            request.Timeout = request.ReadWriteTimeout = 10000;
            request.AutomaticDecompression = DecompressionMethods.GZip;       // their deflate is not the kind .NET reads
            using (var response = request.GetResponse())
            using (var stream = response.GetResponseStream())
            using (var all = new MemoryStream())
            {
                var part = new byte[8192];
                for (int n; (n = stream.Read(part, 0, part.Length)) > 0; ) { all.Write(part, 0, n); if (all.Length > 500000) throw new IOException("too long"); }
                return Encoding.UTF8.GetString(all.ToArray());
            }
        }
    }
}
