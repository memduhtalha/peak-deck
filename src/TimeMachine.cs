// The time machine: pause live radio, wind it back, hear a song from its beginning, return to the program on
// air. The sound comes from the memory of the feed (Feed.cs), half an hour at most.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Controls;

namespace RetroDeck
{
    public partial class Radio
    {
        class Aired { public double When; public string Title, Cover; }
        readonly List<Aired> log = new List<Aired>();       // the songs of stations that tell them apart from the sound

        volatile bool held, winding;            // paused; the tape is being wound
        bool loose;                             // paused for long: the player is closed and has to open again
        double behind;                          // seconds between the program on air and what is heard
        DateTime heldAt, jumped;

        public bool Held { get { return held; } }

        // Is there a memory to wind in? Not for the few stations that only Windows can play.
        public bool Winds { get { var f = feed; return f != null && !f.Unfit && !plain && f.End > 1; } }

        public double Behind
        {
            get { var f = feed; return behind + ((held || winding) && f != null && !f.Halted ? (DateTime.UtcNow - heldAt).TotalSeconds : 0); }
        }

        // The clock time at which the station sent this; delta = seconds from what is heard now.
        public DateTime TimeOf(double delta) { var f = feed; return (f == null ? DateTime.UtcNow : f.Came(f.Here + delta)).ToLocalTime(); }

        // Pause: the station goes on sending, and we go on keeping.
        public void Hold()
        {
            if (!playing) return;
            if (!Winds || !heard) { Stop(); return; }
            heldAt = DateTime.UtcNow;
            held = true; playing = false; loose = false;
            sound.Pause();
            ShowOutside();
        }

        public void Resume()
        {
            var f = feed;
            if (!held) return;
            if (f == null) { Play(Station); return; }
            behind = f.Halted ? f.End - f.Here : Behind;
            held = false; playing = true;
            f.Halted = false;
            if (loose) Reach(); else { opened = DateTime.UtcNow; sound.Resume(); }
            ShowOutside();
            wake.Set();
        }

        // The player begins at the place the feed was sent to.
        void Reach()
        {
            int mine = Interlocked.Increment(ref turn);
            broken = false; attempts = 0;
            opened = jumped = DateTime.UtcNow;
            nextTry = DateTime.MinValue;
            Action lost = () => { if (mine == turn) broken = true; };
            sound.About = Station.Url;
            sound.Open(feed.Address, true, 0, true, lost, lost);
        }

        // Goes so many seconds back or forward. Returns what was possible.
        public double Jump(double delta)
        {
            var f = feed;
            if (f == null || !Winds || !(playing || held)) return 0;
            double here = f.Here, far = Behind;
            if (far - delta < 1.5) delta = far;                     // all the way: live again
            double to = Math.Max(Math.Min(f.First + 2, here), Math.Min(Math.Max(here, f.End - 2), here + delta));
            if (Math.Abs(to - here) < 0.3) return 0;
            heldAt = DateTime.UtcNow;
            behind = delta == far ? 0 : Math.Max(0, far - (to - here));
            if (held) { sound.Stop(); loose = true; f.Go(to); }
            else { f.Go(to); Reach(); }
            if (songFrom == "ear" && song.Length > 0) NewSong("", "ear");       // recognized somewhere else
            wake.Set();
            return to - here;
        }

        // Back to the program on air, also out of a pause.
        public void GoLive()
        {
            var f = feed;
            if (f == null || f.Halted) { Play(Station); return; }
            Jump(Behind);
            if (held) { held = false; playing = true; behind = 0; if (loose) Reach(); else { opened = DateTime.UtcNow; sound.Resume(); } }
            ShowOutside();
        }

        // Silence while the tape is wound.
        public void StartWind()
        {
            if (winding || held) { winding = true; return; }
            heldAt = DateTime.UtcNow;
            winding = true;
            sound.Pause();
        }

        public double EndWind(double delta)
        {
            if (!winding) return 0;
            if (!held) behind = Behind;
            heldAt = held ? heldAt : DateTime.UtcNow;
            winding = false;
            double went = Jump(delta);
            if (went == 0 && !held) { opened = DateTime.UtcNow; sound.Resume(); }
            return went;
        }

        // Seconds from here to the beginning of this song (a negative number), or of the one before if this one has
        // only just begun. 0 = we were not there when it began.
        public double ToSongStart()
        {
            var f = feed;
            var s = Station;
            if (f == null || s == null || !Winds) return 0;
            double here = f.Here;
            if (f.Tells && KralNumber(s.Url) == 0)
            {
                for (int step = 0; step > -12; step--)
                {
                    double from;
                    var note = f.NoteAt(here, step, out from);
                    if (note == null || from <= f.First) return 0;
                    if (here - from > 4 && TitleOf(note, s).Length > 0) return from - here;
                }
                return 0;
            }
            // these stations tell it a little late, so begin a little earlier
            lock (log)
                for (int i = log.Count - 1; i > 0; i--)
                {
                    double from = log[i].When - 12;
                    if (here - from > 4 && log[i].Title.Length > 0) return from <= f.First ? 0 : from - here;
                }
            return 0;
        }

        static string TitleOf(byte[] note, Station s)
        {
            if (note == null) return "";
            var m = Regex.Match(Letters(note, s.Code), "StreamTitle='(.*?)';", RegexOptions.Singleline);
            string title = m.Success ? Clean(m.Groups[1].Value) : "";
            return IsName(title, s.Name) ? "" : title;
        }

        void WatchMemory(DateTime now)
        {
            var f = feed;
            if (f == null) return;
            double here = f.Here;
            if (held && !winding)
            {
                // the memory is full: keep what there is, the station may rest
                if (!f.Halted && f.Full(here)) { behind = Behind; f.Halted = true; }
                // nobody comes back soon: the player lets go of the speaker
                if (!loose && (now - heldAt).TotalSeconds > 60) { sound.Stop(); loose = true; f.Go(here); }
            }
            // after a hole in the program we are not as far behind as we thought
            else if (playing && !winding && behind > 0 && f.End > here) behind = Math.Min(behind, f.End - here);
        }
    }

    partial class Deck
    {
        double tapeUntil;                       // the cassette stays for a moment after a jump
        int tapeWay;

        void ShowTape(double way) { tapeWay = way < 0 ? -1 : 1; tapeUntil = clock.Elapsed.TotalSeconds + 1.1; radioTrack = null; }

        bool CanWindRadio()
        {
            if (radio.Winds && (radio.Playing || radio.Held)) return true;
            Say(T("CANNOT WIND|KEIN SPULEN MÖGLICH"));
            return false;
        }

        void JumpRadio(double seconds)
        {
            if (!CanWindRadio()) return;
            double went = radio.Jump(seconds);
            if (went != 0) ShowTape(went);
            else Say(seconds < 0 ? T("BEGINNING OF THE TAPE|ANFANG DER AUFNAHME") : T("LIVE"));
        }

        void RadioLive()
        {
            if (!radio.On) { Say(T("ONLY FOR RADIO|NUR BEIM RADIO")); return; }
            if (radio.Station == null || !(radio.Playing || radio.Held)) { TogglePlay(); return; }
            if (radio.Held) media.Send("hush");
            bool far = radio.Behind > 1.5;
            radio.GoLive();
            if (far) ShowTape(1); else Say("LIVE");
            radioTrack = null;
        }

        void SongFromStart()
        {
            if (!radio.On) { Say(T("ONLY FOR RADIO|NUR BEIM RADIO")); return; }
            if (!CanWindRadio()) return;
            double back = radio.ToSongStart();
            if (back == 0) { Notice(T("BEGINNING NOT RECORDED|ANFANG NICHT AUFGENOMMEN")); return; }
            JumpRadio(back);
        }

        // The keys are held: the tape runs, and the radio plays on when they are let go.
        void FollowRadioWind(double t, double dt, bool holding)
        {
            if (windDir != 0)
            {
                var track = Source_;
                if (!radio.On || !radio.Winds || track == null) { radio.EndWind(0); windDir = 0; return; }
                double held = t - windFrom, speed = RadioSpeed(held);
                if (holding) windPos = Math.Max(-Math.Max(0, track.Room - 2), Math.Min(track.Behind, windPos + windDir * speed * dt));
                else
                {
                    tapeWay = windDir;
                    windDir = 0;
                    if (radio.EndWind(windPos) != 0) tapeUntil = t + 0.8;
                    windPos = 0;
                    radioTrack = radio.Track();
                    return;
                }
                track.Behind -= windPos; track.Room += windPos;
            }
        }

        static double RadioSpeed(double held) { return held < 1.5 ? 10 : held < 3 ? 30 : held < 5 ? 80 : 160; }

        bool RadioBar(double x, double y)       // a click at the bottom of the display, in dots
        {
            var t = Source_;
            if (!radio.On || t == null || y < 53 || oel.BarTo <= oel.BarFrom) return false;
            if (x > oel.BarTo + 4) RadioLive();
            else
            {
                double all = t.Room + t.Behind, part = Math.Max(0, Math.Min(1, (x - oel.BarFrom) / (oel.BarTo - oel.BarFrom)));
                JumpRadio(part * all - t.Room);
            }
            return true;
        }

        MenuItem TapeMenu()
        {
            var menu = Item("Time machine|Zeitmaschine", radio.On && radio.Behind > 1.5, null);
            menu.Items.Add(Item("This song from the beginning (Q)|Diesen Song von vorn (Q)", false, SongFromStart));
            menu.Items.Add(Item("Back one minute|Eine Minute zurück", false, () => JumpRadio(-60)));
            menu.Items.Add(Item("Back five minutes|Fünf Minuten zurück", false, () => JumpRadio(-300)));
            menu.Items.Add(Item("As far back as possible|So weit wie möglich zurück", false, () => JumpRadio(-Feed.Memory)));
            menu.Items.Add(new Separator());
            menu.Items.Add(Item("Back to live (Backspace)|Zurück zu Live (Rücktaste)", false, RadioLive));
            menu.IsEnabled = radio.On && radio.Winds;
            return menu;
        }
    }

    public partial class Oel
    {
        // The bottom line of a live program: how far back we are, and how far back we could go.
        void LiveBar(Frame f)
        {
            var tr = f.Track;
            bool late = tr.Behind > 1.5;
            int x0;
            if (late)
            {
                string left = "-" + Clock(tr.Behind);
                ink = Hot; Rect(2, 60, 3, 1, 0.9f);
                Number(left.Substring(1), 8, 57, 0.95f);
                x0 = 8 + DigitWidth(left.Substring(1)) + 8;
            }
            else
            {
                ink = Hot;
                Pill(2, 58, 5, 5, 2, f.Blink ? 1f : 0.25f);
                ink = Silver;
                x0 = Label("LIVE", 11, 57, 0.95f) + 8;
            }
            string right = late ? "LIVE" : tr.Playing ? "ON AIR" : "PAUSE";
            ink = late ? Silver : Glow;
            LabelRight(right, 254, 57, late ? (f.Blink ? 0.85f : 0.45f) : 0.7f);
            int x1 = 254 - Pixel(right).W - 8;
            double all = tr.Room + tr.Behind;
            if (all < 10) { BarFrom = BarTo = 0; ink = Glow; return; }
            BarFrom = x0; BarTo = x1;
            int done = Math.Max(0, Math.Min(x1 - x0, (int)((x1 - x0) * tr.Room / all)));
            ink = Hot; Rect(x0 + done, 60, x1 - x0 - done, 1, 0.45f);       // waiting to be heard
            ink = Glow; Rect(x0, 59, done, 3, 0.7f); Rect(x0, 59, done, 1, 0.4f);
            ink = Silver;
            if (tr.Playing)
            {
                int glint = (int)(f.Time * 55 % Math.Max(90, done + 60));
                for (int i = 0; i < 9 && glint + i < done; i++) Rect(x0 + glint + i, 59, 1, 3, 0.35f + 0.6f * (float)Math.Sin((i + 1) * Math.PI / 10));
            }
            Pill(x0 + done - 3, 57, 7, 7, 3, 1f); Rect(x0 + done, 60, 1, 1, 0.2f);
            ink = Glow;
        }

        double tapeAngle, tapeRun;

        // A cassette while the radio is wound: the reels turn, the tape moves from one to the other.
        void TapeBox(Frame f)
        {
            var tr = f.Track;
            double all = Math.Max(1, tr.Room + tr.Behind), part = Math.Max(0, Math.Min(1, tr.Room / all));
            double fast = f.WindSpeed > 100 ? 26 : f.WindSpeed > 50 ? 19 : f.WindSpeed > 15 ? 13 : 9;
            tapeAngle += f.Wind * fast * f.Delta; tapeRun += f.Wind * fast * 9 * f.Delta;
            Rect(0, 0, W, H, 0f);
            // the shell with its label
            ink = Glow; Pill(62, 1, 132, 62, 5, 0.10f);
            ink = Silver; RoundFrame(62, 1, 132, 62, 5, 0.85f);
            foreach (int x in new[] { 66, 188 }) foreach (int y in new[] { 5, 57 }) Rect(x, y, 2, 2, 0.5f);
            ink = Silver; Pill(72, 5, 112, 10, 2, 0.75f);
            string name = tr.Source == "RADIO" ? tr.Title : tr.Source;
            name = (name.Length > 24 ? name.Substring(0, 24) : name).ToUpperInvariant();
            var label = Pixel(name);
            if (label.W < 108) { ink = Glow; for (int y = 0; y < label.H; y++) for (int x = 0; x < label.W; x++) if (label.Bits[y * label.W + x]) Set(128 - label.W / 2 + x, 7 + y, 0.06f); }
            ink = Hot; Rect(72, 17, 112, 1, 0.8f); ink = Glow; Rect(72, 19, 112, 1, 0.5f);
            // window, reels, tape
            Pill(74, 22, 108, 29, 8, 0f); ink = Silver; RoundFrame(74, 22, 108, 29, 8, 0.45f);
            for (int side = 0; side < 2; side++)
            {
                double cx = side == 0 ? 96 : 160, full = side == 0 ? 1 - part : part, r = Math.Sqrt(36 + full * 132);
                for (int y = 23; y < 50; y++)
                    for (int x = 75; x < 181; x++)
                    {
                        double dx = x - cx, dy = y - 36, d = Math.Sqrt(dx * dx + dy * dy);
                        if (d > r + 0.4 || d < 5.2) continue;
                        double gleam = Math.Cos(Math.Atan2(dy, dx) * 2 + tapeAngle * 0.5);
                        ink = Glow; Set(x, y, (float)(d > r - 0.8 ? 0.85 : 0.22 + 0.20 * Math.Max(0, gleam) + (((int)d & 1) == 0 ? 0.08 : 0)));
                    }
                ink = Silver;
                for (int k = 0; k < 40; k++) Set((int)Math.Round(cx + Math.Cos(k * Math.PI / 20) * 5), (int)Math.Round(36 + Math.Sin(k * Math.PI / 20) * 5), 0.95f);
                for (int k = 0; k < 6; k++) { double w = tapeAngle + k * Math.PI / 3; Line(cx + Math.Cos(w) * 4.4, 36 + Math.Sin(w) * 4.4, cx + Math.Cos(w) * 2.4, 36 + Math.Sin(w) * 2.4, 1f); }
            }
            // the tape below, over the heads
            ink = Glow; Polygon(new double[] { 88, 168, 174, 82 }, new double[] { 53, 53, 62, 62 }, 0.22f);
            ink = Silver; for (int x = 84; x < 172; x++) { int at = (int)Math.Floor(x - tapeRun); Set(x, 57, ((at % 9) + 9) % 9 < 4 ? 1f : 0.35f); }
            ink = Hot; Rect(125, 54, 6, 3, 0.9f);
            // how far back, and what time it was then
            bool live = tr.Behind < 1.5;
            ink = live ? Hot : Silver;
            var far = Text(live ? "LIVE" : "-" + Clock(tr.Behind), live || tr.Behind < 600 ? 15 : 13, true);
            Blit(far, 30 - far.W / 2, 8, 1f, 0, 61);
            var then = Text(f.TapeTime ?? "", 15, true);
            ink = Silver; Blit(then, 226 - then.W / 2, 8, 1f, 195, W);
            ink = Glow;
            LabelMiddle(live ? Lang.T("ON AIR") : Lang.T("BEHIND|VERSETZT"), 30, 29, 0.6f); LabelMiddle(Lang.T("TIME|UHRZEIT"), 226, 29, 0.6f);
            double run = f.Time * (f.WindSpeed > 50 ? 4 : 2.4);
            for (int side = -1; side <= 1; side += 2)
                for (int n = 0; n < 3; n++)
                {
                    double lit = (run - n * 0.28) % 1.0;
                    ink = lit < 0.3 ? Silver : Glow;
                    int place = f.Wind > 0 ? n : 2 - n;
                    Arrow(128 + side * 98 + (place - 1) * 11 + f.Wind * 3, 48, 7, f.Wind, (float)(0.15 + 0.85 * Math.Max(0, 1 - lit * 1.6)));
                }
            ink = Glow;
        }

        void LabelMiddle(string s, int x, int y, float v) { Label(s, x - Pixel(s).W / 2, y, v); }
    }
}
