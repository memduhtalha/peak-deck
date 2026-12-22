// The dot matrix display: a 256 x 64 brightness buffer, drawing tools and all scenes.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;

namespace RetroDeck
{
    public enum Scene { Spectrum, Meters, Scope, Highway, Dolphins, Warp, Cover, Clips, Cities, Films, Landscapes }
    public enum View { Info, Movie, Clock, List, Library, Eq, Alarm, Review, Lyrics, Phone, Weather, Help, World, Welcome }

    public class Mask { public int W, H; public bool[] Bits; public int[] Piece; }

    public partial class Oel
    {
        public const int W = 256, H = 64, Cell = 4;
        float[] draw = new float[W * H];
        readonly float[] shown = new float[W * H];
        readonly float[] previous = new float[W * H];
        public readonly int[] Pixels = new int[W * Cell * H * Cell];
        public readonly int[] Halo = new int[W * H];     // premultiplied, only lit dots glow
        // the rows of dots that changed since the window last took them over; none when DirtyTop > DirtyBottom
        public int DirtyTop = 0, DirtyBottom = H - 1;
        readonly Dictionary<string, Mask> texts = new Dictionary<string, Mask>();
        readonly Random random = new Random(7);
        readonly float[] starX = new float[220], starY = new float[220], starZ = new float[220];
        float[] cover;
        int coverId = -1;
        double wipe = 1, road;
        readonly int[] tint = new int[W * H];     // own colour of a dot (original clips), 0 = theme
        double clipStart;
        Clip playing;
        float needleL, needleR;

        public Oel()
        {
            for (int i = 0; i < starZ.Length; i++) NewStar(i, (float)random.NextDouble());
            SetTheme(Themes[0]);
            var grow = new System.Threading.Thread(() => { var ready = Earth; }) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal };      // the mountains, before somebody needs them
            grow.Start();
        }

        static int Mix(double off, double on, double v)
        {
            double k = Math.Min(1, v * 3);
            return (int)Math.Max(0, Math.Min(255, off * (1 - k) + Math.Max(off, on) * k));
        }

        // Call when the scene or view changes: the new picture wipes in.
        public void Wipe() { switching = -1; Array.Copy(shown, previous, shown.Length); Array.Copy(shownTone, previousTone, tone.Length); wipe = 0; wipeStyle = (wipeStyle + 1 + rnd.Next(6)) % 7; }

        // ---------- drawing tools ----------
        int clipLeft, clipTop, clipFoot = H;

        void Dot(int x, int y, float v)
        {
            if (x >= clipLeft && x < W && y >= clipTop && y < clipFoot && v > draw[y * W + x]) { draw[y * W + x] = v; tint[y * W + x] = 0; tone[y * W + x] = ink; }
        }

        void Set(int x, int y, float v)
        {
            if (x >= clipLeft && x < W && y >= clipTop && y < clipFoot) { draw[y * W + x] = v; tint[y * W + x] = 0; tone[y * W + x] = ink; }
        }

        void Rect(int x, int y, int w, int h, float v)
        {
            for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Set(i, j, v);
        }

        void Line(double x0, double y0, double x1, double y1, float v)
        {
            int steps = (int)Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)) + 1;
            for (int i = 0; i <= steps; i++)
                Dot((int)Math.Round(x0 + (x1 - x0) * i / steps), (int)Math.Round(y0 + (y1 - y0) * i / steps), v);
        }

        void Polygon(double[] px, double[] py, float v)
        {
            double minY = double.MaxValue, maxY = double.MinValue;
            foreach (var y in py) { minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
            var cross = new List<double>();
            for (int y = Math.Max(0, (int)minY); y <= Math.Min(H - 1, (int)maxY); y++)
            {
                cross.Clear();
                double sy = y + 0.5;
                for (int i = 0, j = px.Length - 1; i < px.Length; j = i++)
                    if ((py[i] <= sy) != (py[j] <= sy))
                        cross.Add(px[i] + (sy - py[i]) / (py[j] - py[i]) * (px[j] - px[i]));
                cross.Sort();
                for (int k = 0; k + 1 < cross.Count; k += 2)
                    for (int x = (int)Math.Round(cross[k]); x < (int)Math.Round(cross[k + 1]); x++) Set(x, y, v);
            }
        }

        public Mask Text(string text, int size, bool bold)
        {
            string key = size + (bold ? "b" : "n") + text;
            Mask m;
            if (texts.TryGetValue(key, out m)) return m;
            using (var font = new Font("Tahoma", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
            using (var format = (StringFormat)StringFormat.GenericTypographic.Clone())
            {
                format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                int w;
                using (var probe = new Bitmap(1, 1))
                using (var g = Graphics.FromImage(probe))
                {
                    g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
                    w = Math.Max(1, Math.Min(3000, (int)Math.Ceiling(g.MeasureString(text, font, 4000, format).Width) + 2));
                }
                int h = size + 5;
                m = new Mask { W = w, H = h, Bits = new bool[w * h] };
                using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Black);
                    g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
                    g.DrawString(text, font, Brushes.White, 0, 0, format);
                    var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, bmp.PixelFormat);
                    var raw = new int[w * h];
                    Marshal.Copy(data.Scan0, raw, 0, raw.Length);
                    bmp.UnlockBits(data);
                    for (int i = 0; i < raw.Length; i++) m.Bits[i] = (raw[i] & 0xFF) > 110;
                }
            }
            if (texts.Count > 300) texts.Clear();
            texts[key] = m;
            return m;
        }

        void Blit(Mask m, int x, int y, float v, int left, int right)
        {
            for (int j = 0; j < m.H; j++)
                for (int i = Math.Max(0, left - x); i < m.W && x + i < right; i++)
                    if (m.Bits[j * m.W + i]) Set(x + i, y + j, v);
        }

        void Print(string s, int size, bool bold, int x, int y, float v) { Blit(Text(s, size, bold), x, y, v, 0, W); }

        void Center(string s, int size, bool bold, int y, float v)
        {
            var m = Text(s, size, bold);
            Blit(m, (W - m.W) / 2, y, v, 0, W);
        }

        void RightAlign(string s, int size, bool bold, int right, int y, float v)
        {
            var m = Text(s, size, bold);
            Blit(m, right - m.W, y, v, 0, W);
        }

        // Long text scrolls after a short pause, short text stands still.
        void Marquee(string s, int size, bool bold, int x, int y, int width, float v, double age)
        {
            var m = Text(s, size, bold);
            if (m.W <= width) { Blit(m, x, y, v, x, x + width); return; }
            int loop = m.W + 40;
            int offset = (int)(Math.Max(0, age - 1.8) * 30) % loop;
            Blit(m, x - offset, y, v, x, x + width);
            Blit(m, x - offset + loop, y, v, x, x + width);
        }

        // Times are drawn with a fixed 5x7 pixel font: small TrueType digits turn to mush on the dots.
        static readonly string[] Digits = {
            "01110100011001110101110011000101110", "00100011000010000100001000010001110", "01110100010000100010001000100011111",
            "11111000100010000010000011000101110", "00010001100101010010111110001000010", "11111100001111000001000011000101110",
            "00110010001000011110100011000101110", "11111000010001000100010000100001000", "01110100011000101110100011000101110",
            "01110100011000101111000010001001100" };

        static int DigitWidth(string s) { return s.Sum(c => c == ':' || c == ' ' ? 3 : 6) - 1; }

        void Number(string s, int x, int y, float v)
        {
            foreach (char c in s)
            {
                if (c >= '0' && c <= '9')
                    for (int i = 0; i < 35; i++) { if (Digits[c - '0'][i] == '1') Set(x + i % 5, y + i / 5, v); }
                else if (c == ':') { Rect(x, y + 1, 2, 2, v); Rect(x, y + 4, 2, 2, v); }
                else if (c == '-') Rect(x, y + 3, 4, 1, v);
                x += c == ':' || c == ' ' ? 3 : 6;
            }
        }

        static string Clock(double seconds)
        {
            var t = TimeSpan.FromSeconds(Math.Max(0, seconds));
            return t.TotalHours >= 1
                ? string.Format("{0}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds)
                : string.Format("{0}:{1:00}", t.Minutes, t.Seconds);
        }

        public void SetCover(byte[] bytes, int id)
        {
            if (id == coverId) return;
            coverId = id;
            cover = null;
            if (bytes == null) return;
            try
            {
                using (var stream = new MemoryStream(bytes))
                using (var source = new Bitmap(stream))
                using (var small = new Bitmap(64, 64))
                {
                    using (var g = Graphics.FromImage(small))
                    {
                        int side = Math.Min(source.Width, source.Height);
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.DrawImage(source, new Rectangle(0, 0, 64, 64),
                            new Rectangle((source.Width - side) / 2, (source.Height - side) / 2, side, side), GraphicsUnit.Pixel);
                    }
                    var gray = new float[64 * 64];
                    float lo = 1, hi = 0;
                    for (int y = 0; y < 64; y++)
                        for (int x = 0; x < 64; x++)
                        {
                            var c = small.GetPixel(x, y);
                            float v = (c.R * 0.3f + c.G * 0.59f + c.B * 0.11f) / 255f;
                            gray[y * 64 + x] = v;
                            lo = Math.Min(lo, v); hi = Math.Max(hi, v);
                        }
                    for (int i = 0; i < gray.Length; i++) gray[i] = (gray[i] - lo) / Math.Max(0.1f, hi - lo);
                    // a picture that is one flat tone almost everywhere is a player's placeholder
                    var sorted = (float[])gray.Clone();
                    Array.Sort(sorted);
                    float middle = sorted[sorted.Length / 2];
                    cover = gray.Count(q => Math.Abs(q - middle) < 0.06f) > gray.Length * 0.84 ? null : gray;
                    // the palette lifts dark dots, so press them down again
                    if (cover != null) for (int i = 0; i < gray.Length; i++) gray[i] = (float)Math.Pow(gray[i], 1.4);
                }
            }
            catch (Exception) { cover = null; }
        }

        // The panel has only a few brightness steps, so dither the picture (4 x 4 Bayer).
        static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        double coverSince = -10, now;
        int coverSeen = -1;

        void DrawCover(int x, int y, int size)
        {
            // a new cover turns around like a card
            if (coverSeen != coverId) { coverSeen = coverId; coverSince = now; }
            double turn = Math.Min(1, (now - coverSince) / 0.5);
            int wide = Math.Max(1, (int)Math.Round(size * Math.Sin(turn * Math.PI / 2))), from = (size - wide) / 2;
            ink = Silver;
            for (int j = 0; j < size; j++)
                for (int i = from; i < from + wide; i++)
                {
                    float v = cover[(j * 64 / size) * 64 + (i - from) * 64 / wide];
                    float step = (float)Math.Floor(v * 9 + (Bayer[(j & 3) * 4 + (i & 3)] + 0.5) / 16.0) / 9f;
                    Set(x + i, y + j, Math.Min(1, step));
                }
            ink = Glow;
        }

        // Original clips run at about 16 pictures per second. "Smooth" blends
        // neighbouring pictures so the display changes at the full 60 per second.
        void PlayClip(Frame f)
        {
            var clip = f.Clip;
            if (clip == null)
            {
                Center(Lang.T("NO CLIPS|KEINE CLIPS"), 16, true, 12, 1f);
                Center(Lang.T(f.ClipError ?? "Put .lkd files into the folder clips|Lege .lkd-Dateien in den Ordner clips"), 10, false, 36, 0.7f);
                return;
            }
            if (clip.Meter) { PlayMeter(f, clip); return; }
            if (clip != playing) { playing = clip; clipStart = f.Time; }
            double pos = (f.Time - clipStart) * f.ClipFps;
            int a = (int)pos % clip.Frames, b = (a + 1) % clip.Frames;
            int mix = f.Smooth ? (int)((pos - Math.Floor(pos)) * 256) : 0;
            var p = clip.Rgb[a];
            var q = clip.Rgb[b];
            bool own = f.OwnColors || clip.Colored;
            for (int i = 0; i < W * H; i++)
            {
                int c = p[i], d = q[i];
                int r = (((c >> 16) & 255) * (256 - mix) + ((d >> 16) & 255) * mix) >> 8;
                int g = (((c >> 8) & 255) * (256 - mix) + ((d >> 8) & 255) * mix) >> 8;
                int bl = ((c & 255) * (256 - mix) + (d & 255) * mix) >> 8;
                ClipDot(i, (r << 16) | (g << 8) | bl, own);
            }
        }

        void ClipDot(int i, int c, bool own)
        {
            int r = (c >> 16) & 255, g = (c >> 8) & 255, b = c & 255;
            draw[i] = Math.Min(1f, (r * 0.3f + g * 0.59f + b * 0.11f) / 235f);
            tint[i] = own && (r | g | b) > 12 ? c : 0;
        }

        // Level meter clips: the picture follows how loud each channel is. Song in the middle.
        void PlayMeter(Frame f, Clip clip)
        {
            int half = clip.Frames / 2, pw = clip.PanelWidth;
            bool own = f.OwnColors || clip.Colored;
            for (int side = 0; side < 2; side++)
            {
                float vu = side == 0 ? f.Audio.VuL : f.Audio.VuR;
                int level = (int)Math.Round(Math.Max(0, Math.Min(1, (vu - 0.3f) / 0.6f)) * (half - 1));
                var picture = clip.Rgb[side * half + level];
                int x0 = side == 0 ? 0 : W - pw;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < pw; x++) ClipDot(y * W + x0 + x, picture[y * pw + x], own);
            }
            int left = pw + 3, width = W - 2 * pw - 6;
            if (f.Track != null)
            {
                ink = Silver;
                Marquee(f.Track.Title, 11, true, left, 12, width, 1f, f.TrackAge);
                ink = Glow;
                Marquee(f.Track.Artist, 10, false, left, 28, width, 0.8f, f.TrackAge);
            }
            string time = DateTime.Now.ToString("HH':'mm");
            ink = Silver;
            Number(time, (W - DigitWidth(time)) / 2, 49, 0.7f);
            ink = Glow;
        }

        void Draw(Scene scene, Analyzer a, double t, float dt, int x, int y, int w, int h)
        {
            if (scene == Scene.Spectrum) Spectrum(a, x, y, w, h, dt);
            else if (scene == Scene.Meters) Meters(a, x, y, w, h, dt);
            else if (scene == Scene.Scope) Scope(a, x, y, w, h);
            else if (scene == Scene.Highway) Highway(a, t, dt);
            else if (scene == Scene.Dolphins) Sea(a, t, dt);
            else if (scene == Scene.Warp) Space(a, t, dt);
            else if (scene == Scene.Cities) City(a, t);
            else if (scene == Scene.Films) Film(a, t, dt);
            else if (scene == Scene.Landscapes) Landscape(a, t, dt);
            else Sleeve(a, t, dt);
        }

        static bool IsMeter(Scene s) { return s == Scene.Spectrum || s == Scene.Meters || s == Scene.Scope; }

        static readonly string[] ShuffleSign = { "000000010", "110001111", "001010010", "000100000", "001010010", "110001111", "000000010" };
        static readonly string[] RepeatSign = { "000001000", "011111100", "100001001", "100000001", "100100001", "001111110", "000100000" };

        void Info(Frame f)
        {
            var tr = f.Track;
            Label(tr.Source, 2, 0, 0.6f);
            ink = Silver;
            // play / pause symbol in the middle of the top line
            if (tr.Playing) for (int i = 0; i < 4; i++) Rect(125 + i, i, 1, 7 - i * 2, 0.95f);
            else { Rect(124, 0, 2, 7, 0.95f); Rect(128, 0, 2, 7, 0.95f); }
            if (tr.CanShuffle) { ink = tr.Shuffle ? Silver : Glow; Sign(ShuffleSign, 178, 0, tr.Shuffle ? 1f : 0.22f); }
            if (tr.CanRepeat) { ink = tr.Repeat > 0 ? Silver : Glow; Sign(RepeatSign, 194, 0, tr.Repeat > 0 ? 1f : 0.22f); if (tr.Repeat == 2) Tiny("1", 205, 1, 1f); }
            ink = Silver;
            string now = DateTime.Now.ToString("HH':'mm");
            Number(f.Blink ? now : now.Replace(':', ' '), 254 - DigitWidth(now), 0, 0.8f);

            const int x = 53;
            if (cover != null) { DrawCover(3, 10, 43); ink = Silver; RoundFrame(2, 9, 45, 45, 2, 0.3f + 0.6f * Kick); ink = Glow; }
            else Record(24.5, 31.5, 22, tr.Playing ? f.Time : 0, tr.Playing ? f.Audio.Bass : 0);
            // the name is built anew every now and then, see Letters.cs
            var show = Resident(f);
            string title = tr.Title.Length > 0 ? tr.Title : "UNKNOWN TITLE";
            clipLeft = x - 2;
            ink = Silver; NameLine(title, 13, true, x, 7, W - 2 - x, 1f, show, 0);
            ink = Glow; NameLine(tr.Artist, 11, false, x, 23, W - 2 - x, 0.85f, show, show.Way == ByEagle || show.Way == ByClimber ? 0 : 0.10);
            Worker(show, x, Math.Max(30, Math.Min(W - 2 - x, Math.Max(Text(title, 13, true).W, Text(tr.Artist, 11, false).W))), 8, 37);
            clipLeft = 0;

            if (!IsMeter(f.Scene)) style = f.MeterStyle;       // the small spectrum keeps its own style
            Draw(IsMeter(f.Scene) ? f.Scene : Scene.Spectrum, f.Audio, f.Time, f.Delta, x, 38, 254 - x, 16);
            ink = Silver;

            double pos = SteadyPosition(tr);
            if (tr.Length > 0)
            {
                string left = Clock(pos), right = "-" + Clock(tr.Length - pos);
                Number(left, 2, 57, 0.8f);
                Number(right, 254 - DigitWidth(right), 57, 0.8f);
                int x0 = DigitWidth(left) + 8, x1 = 248 - DigitWidth(right);
                BarFrom = x0; BarTo = x1;
                int done = Math.Max(0, Math.Min(x1 - x0, (int)((x1 - x0) * pos / tr.Length)));
                ink = Glow;
                Rect(x0, 60, x1 - x0, 1, 0.16f);
                Rect(x0, 59, done, 3, 0.8f); Rect(x0, 59, done, 1, 0.45f);
                ink = Silver;
                if (tr.Playing)         // a glint runs along the bar
                {
                    Glint(x0, done, f.Time);
                }
                Pill(x0 + done - 3, 57, 7, 7, 3, 1f); Rect(x0 + done, 60, 1, 1, 0.2f);
            }
            else if (tr.Live) LiveBar(f);
            else
            {
                BarFrom = BarTo = 0;
                ink = Hot;
                Pill(2, 58, 5, 5, 2, f.Blink ? 1f : 0.25f);
                ink = Silver;
                Label("LIVE", 11, 57, 0.95f);
                ink = Glow;
                LabelRight(tr.Playing ? "ON AIR" : "PAUSE", 254, 57, 0.7f);
            }
            ink = Glow;
        }

        // A glint runs along the filled part of a bar: always at the same pace, it does not jump when the bar grows.
        void Glint(int x0, int done, double time)
        {
            double round = time / 2.4 % 1;
            int at = (int)Math.Round(-12 + round * (done + 24));
            for (int i = 0; i < 9; i++)
            {
                int x = at + i;
                if (x >= 0 && x < done) Rect(x0 + x, 59, 1, 3, 0.35f + 0.6f * (float)Math.Sin((i + 1) * Math.PI / 10));
            }
        }

        // The player reports its place a little late now and then: the knob never twitches back for that.
        double barShown = -1;
        string barSong;

        double SteadyPosition(Track tr)
        {
            double pos = tr.Now();
            string song = tr.Title + "|" + tr.Artist;
            if (song != barSong || !tr.Playing || pos > barShown || barShown - pos > 2) barShown = pos;
            barSong = song;
            return barShown;
        }

        void Movie(Frame f)
        {
            if (f.Scene == Scene.Clips) PlayClip(f);
            else Draw(f.Scene, f.Audio, f.Time, f.Delta, 2, 2, 252, 60);
            if (f.RealSky && (f.Scene == Scene.Landscapes || f.Scene == Scene.Cities)) SkyOver(f.Outside, f.Time, f.OwnColors);
            ink = Glow;
            Titles(f, false);
        }

        // Queue: a header and four rows, the chosen one inverted.
        public const int ListTop = 12, ListRow = 13;

        // The dot font has no emojis or symbols; they would show as empty boxes.
        static string Plain(string text)
        {
            return new string(text.Where(c => !char.IsSurrogate(c) && !(c >= 0x2190 && c <= 0x2BFF)
                && !(c >= 0xE000 && c <= 0xF8FF) && c != 0xFE0F && c != 0x200D).ToArray()).Trim();
        }

        void QueueList(Frame f)
        {
            var q = f.Queue;
            ink = Silver;
            int end = Label(f.Search != null ? Lang.T("SEARCH|SUCHE") : Lang.T(f.Header ?? "QUEUE|WARTELISTE"), 2, 1, 0.95f);
            ink = Glow;
            if (f.Search != null) Print(f.Search + (f.SearchBlink && f.Blink ? "_" : ""), 10, false, end + 8, -2, 0.95f);
            bool auto = q != null && f.Selected < q.Entries.Count && q.Entries[f.Selected].Auto;
            string app = q != null && q.App != null ? q.App : q != null && q.Spotify ? "SPOTIFY" : "APPLE MUSIC";
            if (f.Search == null) Label(auto ? app + "  AUTOPLAY" : app, end + 10, 1, 0.55f);
            Rect(0, 10, W, 1, 0.4f);
            if (q == null || q.Entries.Count == 0)
            {
                ink = Silver;
                Center(q == null ? "" : Lang.T(q.Status), 12, true, 25, f.Blink ? 1f : 0.7f);
                ink = Glow;
                Center(f.Search != null ? Lang.T("ESC = end the search|ESC = Suche beenden") : Lang.T("ESC or right-click = back|ESC oder Rechtsklick = zurück"), 10, false, 46, 0.6f);
                return;
            }
            string count = (f.Selected + 1) + " / " + q.Entries.Count, find = Lang.T("F3 = SEARCH|F3 = SUCHEN");
            LabelRight(count, 254, 1, 0.7f);
            int left = 254 - Pixel(q.Entries.Count + " / " + q.Entries.Count).W - 12 - Pixel(find).W;
            if (f.Search == null && left > end + 20 + Pixel(auto ? app + "  AUTOPLAY" : app).W) { ink = Silver; Label(find, left, 1, 0.75f); ink = Glow; }
            bool more = q.Entries.Count > 4;
            int right = more ? W - 6 : W;
            for (int row = 0; row < 4; row++)
            {
                int i = f.FirstRow + row;
                if (i >= q.Entries.Count) break;
                var e = q.Entries[i];
                string title = Plain(e.Title), artist = Plain(e.Artist);
                if (title.Length == 0) title = Lang.T("(emoji name)|(Emoji-Name)");
                string line = artist.Length > 0 ? title + "  -  " + artist : title;
                int y = ListTop + row * ListRow;
                int edge = e.Star ? right - 14 : right;     // room for the star of a favorite
                string number = (i + 1).ToString();
                if (i == f.Selected)
                {
                    // a chrome bar with dark letters
                    ink = Silver;
                    for (int j = 0; j < ListRow; j++) { int s = Inset(j, ListRow, 5); Rect(s, y + j, right - 2 * s, 1, j < 6 ? 0.95f - j * 0.055f : 0.48f + (j - 6) * 0.05f); }
                    Cut(Pixel(number), 5, y + 3, 5, 24);
                    var text = Text(line, 10, true);
                    int width = edge - 30, loop = text.W + 40;
                    int offset = text.W <= width ? 0 : (int)(Math.Max(0, f.SelectedAge - 1.2) * 30) % loop;
                    Cut(text, 24 - offset, y - 1, 24, 24 + width);
                    if (e.Star) Star(right - 15, y + 3, 0f);
                    if (offset > 0) Cut(text, 24 - offset + loop, y - 1, 24, 24 + width);
                }
                else
                {
                    ink = Glow;
                    Label(number, 5, y + 3, 0.5f);
                    ink = Silver;
                    var text = Text(title, 10, false);
                    Blit(text, 24, y - 1, 0.72f, 24, edge - 4);
                    if (e.Star) Star(right - 15, y + 3, 0.9f);
                    ink = Glow;
                    if (artist.Length > 0) Blit(Text(artist, 10, false), 24 + text.W + 8, y - 1, 0.75f, 24, edge - 4);
                }
            }
            if (more)
            {
                int track = H - ListTop, size = Math.Max(6, track * 4 / q.Entries.Count), at = (track - size) * f.FirstRow / Math.Max(1, q.Entries.Count - 4);
                ink = Glow;
                Rect(W - 2, ListTop, 1, track, 0.16f);
                ink = Silver;
                Pill(W - 3, ListTop + Math.Min(track - size, at), 3, size, 1, 0.85f);
            }
            ink = Glow;
        }

        static readonly int[] StarRows = { 8, 8, 127, 62, 28, 54, 34 };

        void Star(int x, int y, float v)
        {
            for (int j = 0; j < 7; j++) for (int i = 0; i < 7; i++) if ((StarRows[j] >> i & 1) != 0) Set(x + i, y + j, v);
        }

        void Cut(Mask m, int x, int y, int left, int right)
        {
            for (int j = 0; j < m.H && j < ListRow; j++)
                for (int i = Math.Max(0, left - x); i < m.W && x + i < right; i++)
                    if (m.Bits[j * m.W + i] && y + j >= 0) Set(x + i, y + j, 0f);
        }

        void BigClock(Frame f)
        {
            var now = DateTime.Now;
            string time = now.ToString("HH':'mm");
            var m = Text(time, 42, true);
            double sweep = (now.Second % 10 + now.Millisecond / 1000.0) * 130 - 130;       // a reflex every ten seconds
            int x = (W - m.W) / 2;
            Chrome(m, x, -5, 1, sweep, 0, W);
            if (!f.Blink)
            {
                int colon = x + Text(time.Substring(0, 2), 42, true).W - 2, wide = Text(":", 42, true).W;
                for (int j = 0; j < 42; j++) for (int i = colon; i < colon + wide; i++) if (i >= 0 && i < W) draw[j * W + i] *= 0.25f;
            }
            NightSigns(f);
            if (f.Ringing)
            {
                ink = f.Blink ? Hot : Glow;
                LabelCenter(Lang.T("SPACE: OFF     Z: SNOOZE|LEERTASTE: AUS     Z: SCHLUMMERN"), 46, 1f);
                ink = Glow;
            }
            else Center(now.ToString(Lang.German ? "dddd, d. MMMM" : "dddd, d MMMM", Lang.Culture) + (f.Outside == null ? "" : "    " + Warm(f.Outside.Degrees, f.Fahrenheit)), 11, false, 42, 0.85f);
            double s = (now.Second + now.Millisecond / 1000.0) / 60;
            for (int i = 0; i < 60; i++)
            {
                bool on = i <= (int)(s * 60);
                ink = i == (int)(s * 60) ? Silver : Glow;
                int tall = i % 15 == 0 ? 5 : 3;
                Rect(9 + i * 4, 63 - tall, 3, tall, i == (int)(s * 60) ? 1f : on ? 0.7f : 0.1f);
            }
            ink = Glow;
            if (!f.Ringing) Titles(f, true);
        }

        // ---------- changes of picture ----------
        int wipeStyle;

        // When the change reaches a dot, 0..255: six ways to uncover the new picture.
        int Reach(int x, int y)
        {
            switch (wipeStyle)
            {
                case 1: return W - 1 - x;
                case 2: return Math.Abs(x * 2 - W + 1);                         // opens from the middle
                case 3: return W - 1 - Math.Abs(x * 2 - W + 1);                 // closes from the sides
                case 4: return (x + y / 2) % 32 * 8;                            // slanted blinds
                case 5: return Math.Min(255, (int)(Math.Sqrt((x - 128) * (x - 128) / 4.0 + (y - 32) * (y - 32)) * 3.5));    // circle
                case 6: return Math.Max(0, Math.Min(255, (H - y) * 6 - (H - middle.Top[x]) * 3 + 40));     // a mountain rises
                default: return x;
            }
        }

        void Arrow(double tip, int cy, int size, int direction, float v)
        {
            for (int j = -size; j <= size; j++)
                for (int i = 0; i < size - Math.Abs(j) + 1; i++) Dot((int)Math.Round(tip) - direction * size + direction * i, cy + j, v);
        }

        // Play, pause or skip pops up large in the middle and fades.
        void Symbol(string what, double k)
        {
            float v = (float)(1 - k * k);
            if (what == "next" || what == "prev")
            {
                int d = what == "next" ? 1 : -1;
                for (int n = 2; n >= 0; n--)            // three arrows fly across
                {
                    double x = 128 + d * (-120 + Ease(k) * 190 - n * 34);
                    ink = Glow;
                    Arrow(x + d * 3, 32, 19, d, 0f);             // a dark edge keeps them apart from the text
                    ink = n == 0 ? Silver : Glow;
                    Arrow(x, 32, 15, d, (1f - n * 0.25f) * v);
                }
            }
            else
            {
                int r = 13 + (int)(Ease(k * 2) * 8), s = r / 2;
                ink = Glow;
                Pill(128 - r, 32 - r, r * 2, r * 2, r, 0f);
                ink = Glow; RoundFrame(128 - r, 32 - r, r * 2, r * 2, r, v);
                ink = Silver;
                if (what == "play") Arrow(128 + s, 32, s, 1, v);
                else { Rect(128 - s + 1, 32 - s + 1, s / 2 + 1, s * 2 - 1, v); Rect(128 + s / 2 - 1, 32 - s + 1, s / 2 + 1, s * 2 - 1, v); }
            }
            ink = Glow;
        }

        // Winding: running arrows, the time flying by, and where in the song we are.
        void WindBox(Frame f)
        {
            var tr = f.Track;
            if (tr != null && tr.Live) { TapeBox(f); return; }
            if (tr == null || tr.Length <= 0) return;
            Rect(0, 0, W, H, 0f);
            ink = Silver;
            RoundFrame(16, 7, 224, 50, 16, 0.85f);
            var time = Text(Clock(tr.Now()), 22, true);
            Chrome(time, (W - time.W) / 2, 6, 1, -100, 0, W);
            double run = f.Time * (f.WindSpeed > 30 ? 5 : f.WindSpeed > 15 ? 3.5 : 2.2);
            for (int side = -1; side <= 1; side += 2)
                for (int n = 0; n < 3; n++)
                {
                    double lit = (run - n * 0.28) % 1.0; if (lit < 0) lit += 1;
                    ink = lit < 0.3 ? Silver : Glow;
                    int place = f.Wind > 0 ? n : 2 - n;
                    Arrow(128 + side * 72 + (place - 1) * 11 + f.Wind * 3, 24, 7, f.Wind, (float)(0.15 + 0.85 * Math.Max(0, 1 - lit * 1.6)));
                }
            ink = Glow;
            LabelCenter("X" + (int)f.WindSpeed, 35, 0.6f);
            int at = (int)(196 * tr.Now() / tr.Length);
            Rect(30, 48, 196, 1, 0.2f); Rect(30, 47, at, 3, 0.85f);
            ink = Silver;
            Pill(30 + at - 3, 45, 7, 7, 3, 1f);
            ink = Glow;
        }

        public volatile int BarFrom, BarTo;        // progress bar on the display, for clicking

        void Outline(int x, int y, int w, int h, float v)
        {
            Rect(x, y, w, 1, v); Rect(x, y + h - 1, w, 1, v); Rect(x, y, 1, h, v); Rect(x + w - 1, y, 1, h, v);
        }

        // ---------- one frame ----------
        public void Render(Frame f)
        {
            Array.Clear(draw, 0, draw.Length);
            Array.Clear(tint, 0, tint.Length);
            Array.Clear(tone, 0, tone.Length);
            ink = Glow;
            style = f.Style;
            frame = f;
            now = f.Time;
            paper = null;
            if (f.Menu == null) lastMenu = null;
            if (f.Boot < IntroLength) Intro(f.Intro, f.Boot);
            else if (f.Closing >= 0) Outro(f.Outro, f.Closing);
            else if (f.Menu != null) MenuScreen(f);
            else if (f.View == View.Clock) BigClock(f);
            else if (f.View == View.List || f.View == View.Library) QueueList(f);
            else if (f.View == View.Eq && f.Tone != null) ToneScreen(f);
            else if (f.View == View.Eq) EqScreen(f);
            else if (f.View == View.Alarm) AlarmScreen(f);
            else if (f.View == View.Review) ReviewScreen(f);
            else if (f.View == View.Lyrics) LyricScreen(f);
            else if (f.View == View.Phone) PhoneScreen(f);
            else if (f.View == View.Weather) WeatherScreen(f);
            else if (f.View == View.Help) HelpScreen(f);
            else if (f.View == View.World) TripScreen(f);
            else if (f.View == View.Welcome) WelcomeScreen(f);
            else if (f.Offline) OfflineScreen(f);
            else if (f.View == View.Movie) Movie(f);
            else if (f.Track != null) Info(f);
            else
            {
                ChromeCenter(Text("NO SIGNAL", 22, true), 4, f.Blink ? 1 : 0.6, (f.Time % 4) * 160 - 60);
                Center(Lang.T("Start some music anywhere|Starte irgendwo Musik"), 11, false, 31, 0.85f);
                Spectrum(f.Audio, 2, 48, 252, 15, f.Delta);
            }

            bool changed = Change(f);
            bool ready = f.Boot >= IntroLength && f.Closing < 0;
            if (ready && f.Menu == null && f.Flash != null && f.FlashAge < 0.6) Symbol(f.Flash, f.FlashAge / 0.6);
            if (ready && (f.Menu == null || f.TunePreview) && f.Tuning >= 0 && f.Closing < 0) TunerBox(f);
            else if (ready && f.Menu == null && f.Wind != 0) WindBox(f);
            if (f.Message != null && ready && (f.Loud || f.Menu != null || f.Tuning < 0 && f.Wind == 0))
            {
                double open = Math.Min(Ease(f.MessageAge / 0.16), Ease(f.MessageLeft / 0.14));
                int half = 16 + (int)(86 * open);
                ink = Glow;
                Pill(128 - half - 2, 14, half * 2 + 4, 36, 15, 0f);
                ink = Silver;
                RoundFrame(128 - half, 16, half * 2, 32, 14, 0.85f);
                if (open < 0.9) { }
                else if (f.Bar >= 0)
                {
                    Center(f.Message, 12, true, 17, 1f);
                    int lit = (int)Math.Round(f.Bar * 44);
                    for (int i = 0; i < 44; i++) { ink = i == lit - 1 ? Silver : i > 38 ? Hot : Glow; Rect(40 + i * 4, 36, 3, 6, i < lit ? (i == lit - 1 ? 1f : 0.45f + 0.5f * i / 44) : 0.09f); }
                }
                else if (Text(f.Message, 14, true).W <= 196) Center(f.Message, 14, true, 22, 1f);
                else if (Text(f.Message, 11, true).W <= 196) Center(f.Message, 11, true, 24, 1f);
                else Marquee(f.Message, 11, true, 30, 24, 196, 1f, f.MessageAge);
                ink = Glow;
            }

            // phosphor afterglow, then the wipe, then colour the dots
            // no afterglow for the list or clips: their pictures must stay sharp
            float keep = changed || f.Menu != null || f.View == View.List || f.View == View.Library || f.View == View.Eq || f.View == View.Alarm || f.View == View.Review || f.View == View.Lyrics || f.View == View.Phone || f.View == View.Weather || f.View == View.Help || f.View == View.World || f.View == View.Welcome || (f.Scene == Scene.Clips && f.View == View.Movie) ? 0f : (float)Math.Exp(-f.Delta * 24);
            if ((f.Menu == null || f.TunePreview) && f.Tuning >= 0) keep = f.TunePreview ? (float)Math.Pow(0.5, f.Delta / 0.025) : Math.Min(keep, (float)Math.Pow(0.5, f.Delta / 0.025));       // much moves here: only a short trail
            wipe = Math.Min(1, wipe + f.Delta / 0.35);
            int edgeX = (int)(wipe * (W + 4));
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    float v = draw[i], old = shown[i] * keep;
                    if (old > v) v = old; else shownTone[i] = tone[i];      // the afterglow keeps its ink
                    shown[i] = v;
                    byte colour = shownTone[i];
                    bool changing = false;
                    if (wipe < 1)
                    {
                        int reach = Reach(x, y);
                        changing = reach > edgeX - 4;
                        if (reach > edgeX) { v = previous[i]; colour = previousTone[i]; }
                        else if (changing) { v = 1f; colour = Silver; }
                    }
                    int c = (colour * H + y) * 256 + (int)(Math.Max(0, Math.Min(1, v)) * 255);
                    int shine = halo[c], own = changing ? 0 : tint[i];
                    if (own != 0) shine = ((int)(v * 255) << 24) | (((int)(((own >> 16) & 255) * v)) << 16) | (((int)(((own >> 8) & 255) * v)) << 8) | (int)((own & 255) * v);
                    if (own == Paper) shine = 0;
                    int row = y * Cell * W * Cell + x * Cell, full = palette[c], side = edge[c];
                    if (own != 0) { full = unchecked((int)0xFF000000) | own; side = own == Paper ? full : unchecked((int)0xFF000000) | ((own >> 1) & 0x7F7F7F); }
                    // most dots look like they did a moment ago: leave them alone
                    if (Pixels[row] == full && Pixels[row + 2] == side && Halo[i] == shine) continue;
                    Halo[i] = shine;
                    if (y < DirtyTop) DirtyTop = y;
                    if (y > DirtyBottom) DirtyBottom = y;
                    for (int j = 0; j < Cell - 1; j++)
                    {
                        int p = row + j * W * Cell;
                        Pixels[p] = full; Pixels[p + 1] = full; Pixels[p + 2] = side;
                    }
                }
            SmoothPaper(wipe >= 1);
        }

        // The code for the phone is one smooth area: the gaps between the dots would confuse the camera.
        const int Paper = 0xFEFEFE;
        bool[,] paper, papered;

        void SmoothPaper(bool still)
        {
            var want = still ? paper : null;
            if (want == papered && (want == null || DirtyBottom < DirtyTop)) return;
            papered = want;
            for (int y = 0; y < H * Cell; y++)
                for (int x = 0; x < H * Cell; x++)
                {
                    int i = y / Cell * W + PaperLeft + x / Cell;
                    if (x % Cell == Cell - 1 || y % Cell == Cell - 1) Pixels[y * W * Cell + PaperLeft * Cell + x] = unchecked((int)0xFF000000) | (want != null && tint[i] == Paper ? Paper : 0x010409);
                }
            DirtyTop = 0; DirtyBottom = H - 1;
        }

        // Fill the gaps between the dots once.
        public void ClearGaps()
        {
            for (int i = 0; i < Pixels.Length; i++) Pixels[i] = unchecked((int)0xFF010409);
            DirtyTop = 0; DirtyBottom = H - 1;
        }
    }

    public class Frame
    {
        public Track Track;
        public MenuPicture Menu;    // null = closed
        public ReviewPicture Review;
        public LyricPicture Words;
        public PhonePicture Phone;
        public TonePicture Tone;
        public WeatherPicture Weather;
        public int HelpPage;
        public TripPicture Trip;
        public int WelcomeAt;
        public bool Offline;            // the radio has no internet
        public string OfflineHint;
        public Report Outside;      // the weather, for the clock and the landscapes
        public bool Fahrenheit, RealSky;
        public double[] Eq;         // the equalizer screen: gains, chosen band, name, a remark
        public int EqAt;
        public bool EqOn;
        public string EqName, EqNote;
        public double SleepLeft = -1;       // sleep timer: seconds to go
        public bool AlarmOn, Ringing;
        public int AlarmTime, AlarmAt;      // minutes after midnight, the chosen field
        public string AlarmText, AlarmDays, AlarmWith, AlarmNote;
        public Analyzer Audio;
        public Scene Scene;
        public View View;
        public double Time, TrackAge, Boot, Closing = -1;
        public int Intro = 1, Outro = 1, Style, MeterStyle, Titles;
        public float Delta;
        public bool Blink;
        public string Message;
        public float Bar = -1;
        public double MessageAge = 1, MessageLeft = 1, FlashAge = 10;
        public string Flash;
        public int Wind;            // -1 rewinding, 1 winding forward
        public double WindSpeed;
        public double TuneWait, TuneLock = -1;
        public string TuneNote;
        public bool Loud;           // the volume is being changed: it is shown above all else
        public double Tuning = -1;  // radio: on the way from one station to the next, 0..1
        public string TuneFrom, TuneTo;
        public int TuneWay = 1, TuneStyle;     // the direction; which picture, 0 = they take turns
        public bool TunePreview;   // chosen in the menu: shown above it
        public string TapeTime;     // radio: when the station sent what is heard
        public Clip Clip;
        public QueueState Queue;
        public string Header;       // title of the list when it is not the queue
        public string Search;       // text typed into the queue search, null = not searching
        public bool SearchBlink;
        public int Selected, FirstRow;
        public double SelectedAge;
        public string ClipError;
        public double ClipFps = 16;
        public bool Smooth = true, OwnColors = true;
    }
}
