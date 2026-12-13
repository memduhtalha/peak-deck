// The words on the display (Y): the line that is sung now fills up with light, the next one waits below.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;

namespace RetroDeck
{
    public class LyricPicture
    {
        public string Big, Small;           // a remark instead of words
        public bool Waiting;
        public string[] Lines;
        public int At = -1;                 // the line that is sung now, -1 = before the first one
        public double Age, Left;            // seconds since it began, seconds until the next one
        public bool Listing;                // a list to look through
        public int Selected, First;
        public double MarkAge;
        public string Header, Hint;
        public bool Guess;                  // the radio: the place in the song is only estimated
    }

    partial class Radio
    {
        // Where we are on the tape, and where this song began there (-1 = we were not there).
        public double TapeAt { get { var f = feed; return f == null ? 0 : f.Here; } }

        public double SongBegan()
        {
            var f = feed;
            var s = Station;
            if (f == null || s == null) return -1;
            double here = f.Here;
            if (f.Tells && KralNumber(s.Url) == 0)
            {
                double from;
                var note = f.NoteAt(here, 0, out from);
                return note == null || from <= f.First + 0.5 || TitleOf(note, s).Length == 0 ? -1 : from;
            }
            // these stations tell it some seconds late
            lock (log)
                for (int i = log.Count - 1; i > 0; i--) if (log[i].When <= here) return log[i].Title.Length == 0 ? -1 : Math.Max(0, log[i].When - 8);
            return -1;
        }
    }

    partial class Deck
    {
        Lyrics lyrics;
        bool InLyrics() { return settings.View == View.Lyrics; }
        string lyricSong = "";
        Words lyricWords;
        double lyricShift = double.NaN;     // radio: from the place on the tape to the place in the song
        double lyricHand = -1, lyricMoved, lyricPos;      // until when the list stays open
        int lyricSelected, lyricFirst, lyricAt;
        bool lyricTimed;                    // we know where in the song we are

        void ToggleLyrics()
        {
            if (InLyrics()) { LeaveReview(); return; }
            CloseList();
            NotePage();
            settings.View = View.Lyrics;
            lyricHand = -1;
            if (lyrics == null) lyrics = new Lyrics(AppDomain.CurrentDomain.BaseDirectory);
            oel.Wipe();
        }

        LyricPicture LyricsNow(double t)
        {
            if (!InLyrics() || lyrics == null) return null;
            var p = new LyricPicture();
            if (!settings.Lyrics)
            {
                p.Big = T("Fetch the words?|Liedtexte holen?");
                p.Small = T("Title and artist go to lrclib.net.  ENTER = yes|Titel und Künstler gehen an lrclib.net.  ENTER = ja");
                return p;
            }
            var track = Source_;
            bool named = track != null && track.Title.Length > 0 && track.Artist.Length > 0 && (!radio.On || radio.Station != null && track.Title != radio.Station.Name && track.Artist != radio.Station.Name);
            if (!named)
            {
                lyrics.Forget(); lyricSong = "";
                p.Big = track == null ? T("No music|Keine Musik") : T("No song name|Kein Songname");
                p.Small = radio.On ? T("This station does not tell what it plays|Dieser Sender nennt seine Titel nicht") : T("Start a song|Starte einen Song");
                return p;
            }
            string song = track.Title + "\n" + track.Artist;
            if (song != lyricSong) { lyricSong = song; lyricShift = double.NaN; lyricHand = -1; lyricWords = null; }
            lyrics.Want(track.Title, track.Artist, radio.On ? 0 : track.Length, music.On ? music.PathNow : null);
            var words = lyrics.Text;
            var state = lyrics.Now;
            if (words == null || words.Instrumental || words.Lines.Length == 0)
            {
                p.Waiting = state == Lyrics.State.Loading || state == Lyrics.State.Nothing;
                p.Big = p.Waiting ? T("Looking for the words|Suche den Text") : words != null ? "Instrumental" : state == Lyrics.State.Offline ? T("No answer|Keine Antwort") : T("No words found|Kein Text gefunden");
                p.Small = track.Title + "  -  " + track.Artist;
                return p;
            }
            if (words != lyricWords) { lyricWords = words; lyricSelected = lyricFirst = 0; lyricMoved = t; }
            if (radio.On)
            {
                double began = double.IsNaN(lyricShift) ? radio.SongBegan() : 0;
                lyricTimed = !double.IsNaN(lyricShift) || began >= 0;
                lyricPos = radio.TapeAt + (double.IsNaN(lyricShift) ? -Math.Max(0, began) : lyricShift);
            }
            else { lyricTimed = true; lyricPos = track.Now() + settings.LyricShift / 100.0; }
            p.Lines = words.Lines;
            int last = p.Lines.Length - 1;
            if (words.Times != null && lyricTimed)
            {
                int at = -1;
                while (at < last && words.Times[at + 1] <= lyricPos + 0.12) at++;
                p.At = lyricAt = at;
                p.Age = at < 0 ? lyricPos : lyricPos - words.Times[at];
                p.Left = at < last ? words.Times[at + 1] - lyricPos : 999;
                p.Listing = t < lyricHand;
            }
            else
            {
                p.Listing = true;
                lyricAt = p.At = -1;
                // without times: go through it as fast as the song does
                if (words.Times == null && !radio.On && track.Length > 0 && t >= lyricHand) SelectLyric((int)(p.Lines.Length * Math.Max(0, Math.Min(0.999, (track.Now() - track.Length * 0.05) / (track.Length * 0.88)))), t);
            }
            p.Selected = lyricSelected; p.First = lyricFirst; p.MarkAge = t - lyricMoved;
            p.Header = track.Title;
            p.Guess = radio.On && double.IsNaN(lyricShift);
            p.Hint = words.Times == null ? T("WITHOUT TIMES|OHNE ZEITEN") : !lyricTimed ? T("ENTER = SUNG NOW|ENTER = LÄUFT JETZT") : radio.On ? T("ENTER = SUNG NOW|ENTER = LÄUFT JETZT") : T("ENTER = JUMP|ENTER = HINSPRINGEN");
            return p;
        }

        void SelectLyric(int to, double t)
        {
            int count = lyricWords == null ? 0 : lyricWords.Lines.Length;
            to = Math.Max(0, Math.Min(count - 1, to));
            if (to == lyricSelected) return;
            lyricSelected = to;
            lyricFirst = Math.Max(0, Math.Min(count - 4, to < lyricFirst ? to : to > lyricFirst + 3 ? to - 3 : lyricFirst));
            lyricMoved = t;
        }

        void MoveLyric(int step)
        {
            if (lyricWords == null) return;
            double t = clock.Elapsed.TotalSeconds;
            if (t >= lyricHand && lyricWords.Times != null && lyricTimed) { lyricFirst = Math.Max(0, lyricAt - 1); lyricSelected = Math.Max(0, lyricAt); lyricMoved = t; }
            lyricHand = t + 6;
            SelectLyric(lyricSelected + step, t);
            Hurry();
        }

        // Jump there, or tell the radio that this line is sung now.
        void PickLyric()
        {
            if (!settings.Lyrics) { settings.Lyrics = true; settings.Save(); return; }
            if (lyricWords == null || lyricWords.Times == null) return;
            double t = clock.Elapsed.TotalSeconds;
            if (lyricTimed && t >= lyricHand) { MoveLyric(0); return; }
            double time = lyricWords.Times[Math.Min(lyricSelected, lyricWords.Times.Length - 1)];
            if (radio.On) lyricShift = time - radio.TapeAt;
            else if (Source_ != null && Source_.Length > 0) Send("seekto:" + Math.Max(0, time - settings.LyricShift / 100.0).ToString("0.0", CultureInfo.InvariantCulture));
            lyricHand = -1;
            oel.Switch();
        }

        // The words come too late or too early.
        void ShiftLyrics(int step)
        {
            if (lyricWords == null || lyricWords.Times == null || !lyricTimed) return;
            if (radio.On) { lyricShift = lyricPos - radio.TapeAt + step * 0.25; Say(step > 0 ? T("WORDS EARLIER|TEXT FRÜHER") : T("WORDS LATER|TEXT SPÄTER")); return; }
            settings.LyricShift = Math.Max(-500, Math.Min(500, settings.LyricShift + step * 25));
            Say(T("WORDS |TEXT ") + (settings.LyricShift > 0 ? "+" : "") + (settings.LyricShift / 100.0).ToString("0.00", Lang.Culture) + " S");
        }

        bool LyricKey(KeyEventArgs e)
        {
            if (!InLyrics() || Keyboard.Modifiers != ModifierKeys.None) return false;
            if (e.Key == Key.Up) MoveLyric(-1);
            else if (e.Key == Key.Down) MoveLyric(1);
            else if (e.Key == Key.PageUp) MoveLyric(-4);
            else if (e.Key == Key.PageDown) MoveLyric(4);
            else if (e.Key == Key.Enter) { if (!e.IsRepeat) PickLyric(); }
            else if (e.Key == Key.OemPeriod) ShiftLyrics(1);
            else if (e.Key == Key.OemComma) ShiftLyrics(-1);
            else if (e.Key == Key.Escape) { if (clock.Elapsed.TotalSeconds < lyricHand && lyricTimed) lyricHand = -1; else LeaveReview(); }
            else return false;
            return true;
        }

        void LyricMouse(double x, double y)
        {
            if (!settings.Lyrics) { PickLyric(); return; }
            if (lyricWords == null) return;
            double t = clock.Elapsed.TotalSeconds;
            if (lyricTimed && lyricWords.Times != null && t >= lyricHand) { MoveLyric(0); return; }
            int row = (int)((y - Oel.ListTop) / Oel.ListRow);
            if (y < Oel.ListTop || row > 3 || lyricFirst + row >= lyricWords.Lines.Length) { lyricHand = -1; return; }
            bool same = lyricFirst + row == lyricSelected;
            lyricHand = t + 6;
            SelectLyric(lyricFirst + row, t);
            if (same) PickLyric();
        }
    }

    public partial class Oel
    {
        // The words in letters that fit: one row as large as possible, or two.
        Mask[] Fit(string line)
        {
            foreach (int size in new[] { 19, 17, 15, 13 }) { var one = Text(line, size, true); if (one.W <= 250) return new[] { one }; }
            foreach (int size in new[] { 14, 12, 11 })
            {
                int best = -1, least = 9999;
                for (int i = line.IndexOf(' '); i > 0; i = line.IndexOf(' ', i + 1))
                {
                    int wide = Math.Max(Text(line.Substring(0, i), size, true).W, Text(line.Substring(i + 1), size, true).W);
                    if (wide < least) { least = wide; best = i; }
                }
                if (best > 0 && least <= 250) return new[] { Text(line.Substring(0, best), size, true), Text(line.Substring(best + 1), size, true) };
            }
            // very long: three rows, the neighbours make room
            var rows = new List<Mask>();
            string row = "";
            foreach (var word in line.Split(' '))
            {
                if (row.Length > 0 && rows.Count < 2 && Text(row + " " + word, 11, true).W > 250) { rows.Add(Text(row, 11, true)); row = word; }
                else row = row.Length == 0 ? word : row + " " + word;
            }
            rows.Add(Text(row, 11, true));
            return rows.ToArray();
        }

        string fitted;
        Mask[] fit;

        void LyricScreen(Frame f)
        {
            var p = f.Words;
            if (p == null) return;
            if (p.Lines == null)
            {
                ink = Silver;
                Center(p.Big + (p.Waiting ? new string('.', (int)(f.Time * 3) % 4) : ""), 14, true, 14, 0.95f);
                ink = Glow;
                string small = Plain(p.Small ?? "");
                if (Text(small, 10, false).W <= 246) Center(small, 10, false, 38, 0.7f); else Marquee(small, 10, false, 5, 38, 246, 0.7f, f.TrackAge);
                return;
            }
            if (p.Listing) { LyricList(p); return; }
            // Slow songs hold a line for long: the light takes the time there is, up to a quarter of a second a letter.
            int letters = p.At >= 0 ? p.Lines[p.At].Length : 0;
            double speak = Math.Min(0.35 + letters * 0.25, (p.Age + p.Left) * 0.88);
            if (p.Left > 900) speak = 0.35 + letters * 0.09;         // the last line
            string next = null;
            for (int i = p.At + 1; i < p.Lines.Length && next == null; i++) if (p.Lines[i].Length > 0) next = Plain(p.Lines[i]);
            bool pause = p.At < 0 || p.Lines[p.At].Length == 0 || p.Age > Math.Max(speak + 3, 9) && p.Left > 4;
            if (pause)
            {
                // What we wait for, and how long. Below 30 dots the spectrum has no floor and fills the whole width.
                ink = Glow; int end = Label(next == null ? Lang.T("THE END|ENDE") : p.At < 0 ? "INTRO" : Lang.T("BREAK|PAUSE"), 2, 1, 0.8f);
                bool tip = next != null && p.Guess && f.Time % 9 > 4;
                if (tip) Label(Lang.T("WRONG LINE? CLICK HERE|FALSCHE ZEILE? KLICK HIER"), end + 12, 1, 0.8f);
                if (next != null && !tip) { ink = Silver; LabelRight(Lang.T("WORDS IN |TEXT IN ") + (int)Math.Ceiling(p.Left) + " S", 254, 1, 0.9f); }
                ink = Glow;
                Spectrum(f.Audio, 2, 11, 252, 25, f.Delta);
                ink = Glow;
                if (next == null) return;
                // three lights count down to the next line
                if (p.Left < 3.2) for (int i = 0; i < 3; i++) { bool lit = i < Math.Ceiling(p.Left); ink = lit ? Hot : Glow; Ball(116 + i * 12, 42, 2.2, lit ? 1f : 0.25f); }
                ink = Silver;
                LyricSmall(next, 47, p.Left < 3.2 ? 0.95f : 0.6f);
                ink = Glow;
                return;
            }
            double come = Ease(p.Age / 0.24);
            string line = Plain(p.Lines[p.At]);
            if (line != fitted) { fitted = line; fit = Fit(line); }
            if (fit.Length < 3 && p.At > 0 && p.Lines[p.At - 1].Length > 0) { ink = Glow; LyricSmall(Plain(p.Lines[p.At - 1]), 1 + (int)((1 - come) * 14), (float)(0.3 + 0.3 * (1 - come))); }
            int high = fit.Sum(m => m.H) - 3 * (fit.Length - 1), y = 31 - high / 2 + (int)((1 - come) * 16);
            double done = Math.Max(0, Math.Min(1, p.Age / Math.Max(0.2, speak))) * fit.Sum(m => m.W);
            foreach (var m in fit)
            {
                int x = Math.Max(2, (W - m.W) / 2), edge = x + (int)Math.Max(-1, Math.Min(m.W, done));
                ink = Glow; Blit(m, x, y, (float)(0.5 * come), Math.Max(0, edge), W);
                Chrome(m, x, y, come, done > 0 && done < m.W ? edge : -100, 0, Math.Max(0, edge));
                done -= m.W;
                y += m.H - 3;
            }
            if (next != null && fit.Length < 3) { ink = Glow; LyricSmall(next, 49 + (int)((1 - come) * 8), (float)(0.6 * come)); }
            ink = Glow;
        }

        void LyricSmall(string line, int y, float v)
        {
            var m = Text(line, 10, false);
            while (m.W > 250 && line.LastIndexOf(' ') > 8) { line = line.Substring(0, line.LastIndexOf(' ')); m = Text(line + " ...", 10, false); }
            Blit(m, Math.Max(2, (W - m.W) / 2), y, v, 0, W);
        }

        void LyricList(LyricPicture p)
        {
            var hint = Pixel(p.Hint);
            string head = Plain(p.Header ?? "").ToUpperInvariant();
            while (head.Length > 4 && Pixel(head).W > 244 - hint.W) head = head.Substring(0, head.Length - 1).Trim();
            ink = Silver; Label(head, 2, 1, 0.95f);
            ink = Hot; Blit(hint, 254 - hint.W, 1, 0.9f, 0, W);
            ink = Glow; Rect(0, 10, W, 1, 0.4f);
            for (int row = 0; row < 4; row++)
            {
                int i = p.First + row, y = ListTop + row * ListRow;
                if (i >= p.Lines.Length) break;
                string line = p.Lines[i].Length == 0 ? "..." : Plain(p.Lines[i]);
                if (i == p.Selected)
                {
                    ink = Silver;
                    for (int j = 0; j < ListRow; j++) { int s = Inset(j, ListRow, 5); Rect(s, y + j, W - 6 - 2 * s, 1, j < 6 ? 0.95f - j * 0.055f : 0.48f + (j - 6) * 0.05f); }
                    var m = Text(line, 10, true);
                    int loop = m.W + 40, offset = m.W <= 236 ? 0 : (int)(Math.Max(0, p.MarkAge - 1) * 30) % loop;
                    Cut(m, 7 - offset, y - 1, 7, 243);
                    if (offset > 0) Cut(m, 7 - offset + loop, y - 1, 7, 243);
                }
                else { ink = i == p.At ? Hot : Glow; Blit(Text(line, 10, false), 7, y - 1, i == p.At ? 1f : 0.75f, 0, 246); }
            }
            if (p.Lines.Length > 4)
            {
                int track = H - ListTop, size = Math.Max(6, track * 4 / p.Lines.Length), at = (track - size) * p.First / (p.Lines.Length - 4);
                ink = Glow; Rect(W - 2, ListTop, 1, track, 0.16f);
                ink = Silver; Pill(W - 3, ListTop + Math.Min(track - size, at), 3, size, 1, 0.85f);
            }
            ink = Glow;
        }
    }
}
