// What was heard, kept in history.txt beside the program and nowhere else. A song counts from 30 seconds on;
// a station that names no songs counts with its time.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace RetroDeck
{
    public class Heard
    {
        public DateTime When;           // when it began, local time
        public double Seconds;          // how long we listened
        public char Kind;               // R = radio, M = my music, P = a player
        public string Where = "", Title = "", Artist = "", Extra = "";      // station or app; Extra = address, country and kind of the station
        public DateTime Air;            // radio: when it was on air. Only known until the radio is switched off

        public bool Counts { get { return Title.Length > 0 && Seconds >= Diary.Least; } }
        public string Song { get { return Diary.Same(Title) + "\n" + Diary.Same(Artist); } }

        public string Line() { return string.Join("\t", new[] { When.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), ((int)Math.Round(Seconds)).ToString(CultureInfo.InvariantCulture), Kind.ToString(), Where, Title, Artist, Extra }); }

        public static Heard Parse(string line)
        {
            var p = line.Split('\t');
            DateTime when; int seconds;
            if (p.Length < 7 || p[2].Length != 1 || !DateTime.TryParseExact(p[0], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out when)
                || !int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out seconds) || seconds < 0) return null;
            return new Heard { When = when, Seconds = seconds, Kind = p[2][0], Where = p[3], Title = p[4], Artist = p[5], Extra = p[6] };
        }
    }

    public class Ranked { public string Title = "", Artist = ""; public int Plays, Before; public double Seconds; public Heard Last; }     // Before: 0 = new, -1 = nothing to compare with

    public class Diary
    {
        public const double Least = 30;
        readonly object gate = new object(), disk = new object();
        readonly string file;
        readonly List<Heard> all = new List<Heard>();       // oldest first
        Heard current, left;                                // left: the one before, in case it comes back at once
        DateTime leftAt, seenAt;
        double lastPosition;
        public volatile int Changes;
        public volatile bool Ready;
        public Action<Heard> Counted;                       // a song just reached its 30 seconds

        public Diary(string folder)
        {
            file = Path.Combine(folder, "history.txt");
            ThreadPool.QueueUserWorkItem(_ => Load());
        }

        void Load()
        {
            var old = new List<Heard>();
            try
            {
                lock (disk)
                {
                    if (File.Exists(file))
                        foreach (var line in File.ReadLines(file, Encoding.UTF8)) { var h = Heard.Parse(line); if (h != null) Join(old, h); }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            old = old.OrderBy(h => h.When).ToList();        // the clock of the PC may have been wrong for a while
            lock (gate) all.InsertRange(0, old);
            Ready = true;
            Changes++;
        }

        // Hours of one station are written in pieces; here they become one again.
        static void Join(List<Heard> list, Heard h)
        {
            var last = list.Count > 0 ? list[list.Count - 1] : null;
            if (last != null && h.Title.Length == 0 && last.Title.Length == 0 && last.Where == h.Where && last.Kind == h.Kind && Math.Abs((h.When - last.When).TotalSeconds - last.Seconds) < 300)
                list[list.Count - 1] = new Heard { When = last.When, Seconds = last.Seconds + h.Seconds, Kind = h.Kind, Where = h.Where, Extra = h.Extra, Air = last.Air };
            else list.Add(h);
        }

        static string Clean(string s) { return (s ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim(); }

        // "Song (feat. X)" and "song" are the same one.
        public static string Same(string s)
        {
            s = s.ToLowerInvariant();
            foreach (var cut in new[] { " (feat", " [feat", " (ft.", " feat. ", " ft. " }) { int at = s.IndexOf(cut, StringComparison.Ordinal); if (at > 0) s = s.Substring(0, at); }
            return s.Trim();
        }

        static readonly string[] Adverts = { "advertisement", "werbung", "reklam", "reklamlar", "commercial", "commercial break", "ad break", "anzeige" };

        // Called a few times a second. what = null: nothing sounds now.
        public void Follow(Heard what, double seconds, double position, double length, double behind)
        {
            var now = DateTime.Now;
            lock (gate)
            {
                if (what == null)
                {
                    if (current != null && (now - seenAt).TotalMinutes > 5) Finish(now);
                    return;
                }
                what.Where = Clean(what.Where); what.Title = Clean(what.Title); what.Artist = Clean(what.Artist); what.Extra = Clean(what.Extra);
                if (Adverts.Contains(what.Title.ToLowerInvariant()) || Adverts.Contains(what.Artist.ToLowerInvariant()))
                {
                    if (what.Kind != 'R') return;
                    what.Title = what.Artist = "";
                }
                bool again = length > 0 && current != null && position < 6 && lastPosition > length * 0.5 && current.Seconds > Least;     // repeat this song
                lastPosition = position;
                if (current == null || again || !Equal(current, what))
                {
                    if (!again && left != null && current != null && current.Seconds < 12 && Equal(left, what) && (now - leftAt).TotalSeconds < 25) { current = left; left = null; }
                    else
                    {
                        Finish(now);
                        what.When = now;
                        what.Air = now.AddSeconds(-behind);
                        what.Seconds = 0;
                        current = what;
                    }
                    Changes++;
                }
                if (left != null && current.Seconds >= 12) Keep();
                double before = current.Seconds;
                current.Seconds += Math.Max(0, Math.Min(2, seconds));
                seenAt = now;
                if (before < Least && current.Seconds >= Least && current.Title.Length > 0) { Changes++; if (Counted != null) Counted(current); }
                if (current.Title.Length == 0 && current.Seconds >= 600) { Finish(now); Keep(); }     // a long evening must not get lost
            }
        }

        static bool Equal(Heard a, Heard b) { return a.Kind == b.Kind && a.Where == b.Where && a.Title == b.Title && a.Artist == b.Artist; }

        void Finish(DateTime now)
        {
            Keep();
            left = current;
            leftAt = now;
            current = null;
        }

        void Keep()
        {
            var h = left;
            left = null;
            if (h == null || h.Seconds < Least) return;
            string line = h.Line() + Environment.NewLine;
            Join(all, h);
            Changes++;
            ThreadPool.QueueUserWorkItem(_ => Write(line));
        }

        void Write(string line)
        {
            lock (disk)
                try { File.AppendAllText(file, line, new UTF8Encoding(false)); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
        }

        public void Close()
        {
            string last = "";
            lock (gate) foreach (var h in new[] { left, current }) if (h != null && h.Seconds >= Least) last += h.Line() + Environment.NewLine;
            lock (gate) left = current = null;
            if (last.Length > 0) Write(last);
        }

        public void Clear()
        {
            lock (gate) { all.Clear(); left = current = null; }
            lock (disk)
                try { File.Delete(file); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            Changes++;
        }

        // ---------- what the pages show ----------
        List<Heard> Everything()
        {
            lock (gate)
            {
                var list = new List<Heard>(all);
                foreach (var h in new[] { left, current }) if (h != null && h.Seconds >= Least) Join(list, h);
                return list;
            }
        }

        public Heard Now { get { lock (gate) return current; } }
        public int Count { get { lock (gate) return all.Count; } }

        public List<Heard> Log(int most)
        {
            var list = Everything();
            lock (gate) if (current != null && current.Seconds < Least && current.Title.Length > 0) list.Add(current);
            list.Reverse();
            return list.Take(most).ToList();
        }

        // 0 = today, 1 = 7 days, 2 = 30 days, 3 = everything
        public static DateTime From(int period) { return period == 0 ? DateTime.Today : period == 1 ? DateTime.Today.AddDays(-6) : period == 2 ? DateTime.Today.AddDays(-29) : DateTime.MinValue; }

        public List<Heard> Since(int period) { var from = From(period); return Everything().Where(h => h.When >= from).ToList(); }

        // by: 0 = songs, 1 = artists, 2 = stations and players; of: only this artist
        public List<Ranked> Chart(int by, int period, string of, int most)
        {
            var list = Everything();
            var from = From(period);
            var now = Rank(list.Where(h => h.When >= from), by, of);
            if (period == 3) foreach (var r in now) r.Before = -1;
            else
            {
                var earlier = from.AddDays(period == 0 ? -1 : period == 1 ? -7 : -30);
                var old = Rank(list.Where(h => h.When >= earlier && h.When < from), by, of);
                var places = new Dictionary<string, int>();
                for (int i = 0; i < old.Count; i++) places[KeyOf(old[i].Last, by)] = i + 1;
                foreach (var r in now) { int place; r.Before = old.Count == 0 ? -1 : places.TryGetValue(KeyOf(r.Last, by), out place) ? place : 0; }
            }
            return now.Take(most).ToList();
        }

        static string KeyOf(Heard h, int by) { return by == 0 ? h.Song : by == 1 ? Same(h.Artist) : h.Kind + h.Where; }

        static List<Ranked> Rank(IEnumerable<Heard> list, int by, string of)
        {
            var found = new Dictionary<string, Ranked>();
            foreach (var h in list)
            {
                if (by < 2 && !h.Counts || by == 1 && h.Artist.Length == 0 || of != null && Same(h.Artist) != Same(of)) continue;
                string key = KeyOf(h, by);
                Ranked r;
                if (!found.TryGetValue(key, out r)) found[key] = r = new Ranked();
                r.Plays++;
                r.Seconds += h.Seconds;
                r.Last = h;
                r.Title = by == 0 ? h.Title : by == 1 ? h.Artist : h.Where;
                r.Artist = by == 0 ? h.Artist : "";
            }
            return (by == 2 ? found.Values.OrderByDescending(r => r.Seconds) : found.Values.OrderByDescending(r => r.Plays).ThenByDescending(r => r.Seconds)).ThenBy(r => r.Title, StringComparer.Ordinal).ToList();
        }

        public int Plays(Heard of) { string song = of.Song; return Everything().Count(h => h.Counts && h.Song == song); }
    }
}
