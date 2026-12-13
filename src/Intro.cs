// What the display shows when the radio is switched on and off: small stories about the summit.
using System;
using System.Drawing;

namespace RetroDeck
{
    public partial class Oel
    {
        public const double IntroLength = 3.4, OutroLength = 3.6;
        public static readonly string[] IntroNames = { "Summit|Gipfel", "Sunrise|Sonnenaufgang", "Tuning dial|Senderskala", "Ignition|Zündung", "The climb|Der Aufstieg", "System check|Systemstart", "Eagle landing|Adlerlandung", "Cry of the eagle|Adlerruf", "Wings|Schwingen" };
        public static readonly string[] OutroNames = { "Sunset at the hut|Abend an der Hütte", "Drive home|Heimfahrt", "End of the tape|Band zu Ende", "Tube off|Röhre aus", "Snowfall|Schneefall", "Dial lights out|Skala aus", "The eagle flies home|Heimflug des Adlers", "Eye of the eagle|Adlerauge", "The feather|Die Feder" };

        static double Ease(double x) { x = Math.Max(0, Math.Min(1, x)); return x * x * (3 - 2 * x); }
        static double Part(double t, double from, double length) { return Math.Max(0, Math.Min(1, (t - from) / length)); }
        static double Wish(int i) { return 0.25 + 0.7 * Math.Abs(Math.Sin(i * 1.7 + 1)); }

        // the wordmark, one picture pixel per dot
        static Mask logoMask;
        static Mask Logo()
        {
            if (logoMask != null) return logoMask;
            using (var stream = typeof(Oel).Assembly.GetManifestResourceStream("logo-dots.png"))
            using (var bmp = new Bitmap(stream))
            {
                var m = new Mask { W = bmp.Width, H = bmp.Height, Bits = new bool[bmp.Width * bmp.Height] };
                for (int y = 0; y < m.H; y++)
                    for (int x = 0; x < m.W; x++) m.Bits[y * m.W + x] = bmp.GetPixel(x, y).R > 110;
                return logoMask = m;
            }
        }

        // What a friendly radio says at this hour.
        static string Farewell()
        {
            int h = DateTime.Now.Hour;
            return Lang.T(h >= 21 || h < 4 ? "GOOD NIGHT|GUTE NACHT" : h < 11 ? "HAVE A NICE DAY|SCHÖNEN TAG" : h < 17 ? "SEE YOU SOON|BIS BALD" : "GOOD EVENING|SCHÖNEN ABEND");
        }

        Mask FarewellText(int room)
        {
            for (int size = 20; size > 11; size -= 2) { var m = Text(Farewell(), size, true); if (m.W <= room) return m; }
            return Text(Farewell(), 11, true);
        }

        void Subtitle(double t, double from) { LabelCenter("DIGITAL MEDIA RECEIVER", 53, (float)Math.Max(0, Math.Min(0.8, (t - from) * 2))); }

        // Multiplies everything drawn so far.
        void Veil(double k) { if (k < 1) for (int i = 0; i < draw.Length; i++) draw[i] *= (float)Math.Max(0, k); }

        // ================= on =================
        void Intro(int style, double t)
        {
            if (style == 2) Sunrise(t);
            else if (style == 3) Dial(t);
            else if (style == 4) Ignition(t);
            else if (style == 5) Climb(t);
            else if (style == 6) SystemCheck(t);
            else if (style == 7) EagleLanding(t);
            else if (style == 8) EagleCry(t);
            else if (style == 9) EagleWings(t);
            else Gipfel(t);
        }

        // The sound itself draws the mountain: a trace runs across and leaves the ridge behind.
        void Gipfel(double t)
        {
            var logo = Logo();
            Dusk(52, 8, 0.8 * Ease((t - 1.0) / 0.8));
            if (t > 0.8) Stars(t, 30, (int)(Part(t, 0.8, 1) * 44), 0.8f);
            double run = Part(t, 0.1, 1.0) * (W + 10);
            double fill = Ease((t - 0.85) / 0.8);
            if (fill > 0)                       // snow and rock run down from the summit
            {
                Place(massif, 0, 0, 1, 4 + fill * 66, 0);
                for (int x = 0; x < W; x++)
                {
                    int y = 8 + (int)(fill * 60) + Hash(x * 5 + (int)(t * 40)) % 5;
                    if (fill < 1 && y > massif.Top[x]) { ink = Silver; Dot(x, y, 0.75f); }
                }
            }
            ink = Silver;
            float trace = (float)(1 - 0.75 * Part(t, 1.1, 0.5));
            for (int x = 0; x < run && x < W; x++)
            {
                int y = massif.Top[x], last = massif.Top[Math.Max(0, x - 1)];
                float v = trace * (float)Math.Max(0.45, 1 - (run - x) / 90);
                for (int j = Math.Min(y, last); j <= Math.Max(y, last); j++) Dot(x, j, v);
            }
            if (run < W)                        // the head of the trace
            {
                int hx = (int)run, hy = massif.Top[Math.Min(W - 1, hx)];
                for (int j = -5; j <= 5; j++) for (int i = -7; i <= 3; i++) { double r = Math.Sqrt(i * i / 2.0 + j * j); if (r < 5) Dot(hx + i, hy + j, (float)((1 - r / 5) * 0.8)); }
                ink = Glow;
                for (int x = hx; x < W; x += 3) Dot(x, 57, 0.35f);
            }
            // the beacon answers with a ring of light
            double ring = Part(t, 1.55, 0.7);
            if (ring > 0)
            {
                Beacon(74, massif.Top[74], ring < 1 ? 1 : 0.6 + 0.4 * Math.Sin(t * 5));
                if (ring < 1)
                {
                    ink = Hot;
                    for (int i = 0; i < 120; i++) { double an = i / 120.0 * Math.PI * 2; Dot((int)(74 + Math.Cos(an) * ring * 62), (int)(massif.Top[74] + Math.Sin(an) * ring * 34), (float)(0.9 * (1 - ring))); }
                }
            }
            double show = Ease((t - 1.7) / 0.5);
            if (show > 0)
            {
                int lx = 140, ly = 4 + (int)((1 - show) * 8);
                Clearing(logo, lx, ly, 2);
                Chrome(logo, lx, ly, show, 110 + (t - 2.0) * 210, 0, W);
                ink = Glow;
                int half = (int)(Ease((t - 2.2) / 0.5) * 52);
                if (half > 0) { Rect(138, 50, 114, 12, 0f); Rect(194 - half, 49, half * 2, 1, 0.8f); }
                var sub = Pixel("DIGITAL RECEIVER");
                Blit(sub, 194 - sub.W / 2, 53, (float)(0.8 * Ease((t - 2.4) / 0.4)), 0, W);
            }
            ink = Glow;
        }

        // Night turns into day behind the middle summit; light walks down the slopes.
        void Sunrise(double t)
        {
            double day = Ease((t - 0.3) / 1.7), sy = 62 - day * 46;
            Stars(t, 40, 60, (float)(0.9 * (1 - day)));
            Dusk(56, 2, 0.35 + day * 0.65);
            // rays turn slowly around the sun
            if (day > 0.2)
                for (int y = 0; y < 56; y++)
                    for (int x = 0; x < W; x++)
                    {
                        double dx = x - 128, dy = (y - sy) * 1.5, an = Math.Atan2(dy, dx), r = Math.Sqrt(dx * dx + dy * dy);
                        double ray = Math.Sin(an * 16 + t * 0.9);
                        if (ray > 0.25 && ((x + y) & 1) == 0) { ink = Glow; Dot(x, y, (float)((day - 0.2) * 0.75 * Math.Max(0.1, 1 - r / 150) * ray)); }
                    }
            SunDisc(128, sy, 17, (float)(0.55 + 0.45 * day), Hot);
            Place(middle, 0, 0, 0.35 + 0.65 * day, 10 + Part(t, 1.0, 1.3) * 60, 0.22);
            Birds(t, 18, 20, (float)(0.9 * day));
            Forest(4, 58, (float)(0.2 + 0.55 * day), -1, -1);
            double show = Ease((t - 1.75) / 0.5);
            if (show <= 0) return;
            var logo = Logo();
            int lx = (W - logo.W) / 2;
            Clearing(logo, lx, 11, 2);
            Chrome(logo, lx, 11, show, lx - 30 + (t - 1.9) * 200, 0, W);
            ink = Glow;
        }

        // Searching for a station: noise, the needle swings, and there it is.
        void Dial(double t)
        {
            // where the needle stands: past the station, back, and locked
            double freq = t < 0.75 ? 88 + Ease(t / 0.75) * 15.5 : t < 1.25 ? 103.5 - Ease((t - 0.75) / 0.5) * 4.2 : 99.3 + Ease((t - 1.25) / 0.4) * 1.7;
            double near = Math.Max(0, 1 - Math.Abs(freq - 101) / 1.6), noise = t < 1.65 ? 1 - near * 0.8 : 1 - Part(t, 1.65, 0.3);
            double lamp = Ease(t / 0.35) * (t < 0.3 && (int)(t * 24) % 3 == 0 ? 0.4 : 1);
            for (int y = 44; y < H; y++) for (int x = 0; x < W; x++) if (((x + y) & 1) == 0) { ink = Glow; Set(x, y, (float)(lamp * 0.20 * (1 - Math.Abs(y - 54) / 12.0))); }
            for (int n = 0; n <= 200; n++)
            {
                int x = 8 + (int)(n * 1.2);
                bool full = n % 20 == 0, half = n % 10 == 0;
                if (!half && n % 4 != 0) continue;
                ink = full ? Silver : Glow;
                Rect(x, 45, 1, full ? 6 : half ? 4 : 2, (float)(lamp * (full ? 0.9 : 0.6)));
                if (full) { string s = (88 + n / 10).ToString(); ink = Silver; Tiny(s, x - s.Length * 2 + 1, 53, (float)(lamp * 0.85)); }
            }
            if (noise > 0)
            {
                // between two stations: snow, and a wave that does not want to settle
                for (int i = 0; i < 620 * noise; i++)
                {
                    int h = Hash(i * 17 + (int)(t * 50) * 811);
                    ink = h % 5 == 0 ? Silver : Glow;
                    Dot(h % W, h / 300 % 42, (float)(noise * 0.55 * (h / 11 % 100) / 100));
                }
                ink = Silver;
                double last = 22;
                for (int x = 0; x < W; x++)
                {
                    double y = 22 + (Rough(x * 0.3 + t * 60, 3) - 0.5) * 44 * noise * lamp + Math.Sin(x * 0.11 - t * 22) * 11 * near;
                    Line(x - 1, last, x, y, (float)(0.75 * noise)); last = y;
                }
            }
            double show = t < 1.65 ? near * 0.35 * ((int)(t * 30) % 2) : Ease((t - 1.65) / 0.3);
            if (show > 0.02)
            {
                var logo = Logo();
                int lx = (W - logo.W) / 2, shake = (int)((noise) * 6 * Math.Sin(t * 90));
                if (t > 1.65) Clearing(logo, lx + shake, 2, 2);
                Chrome(logo, lx + shake, 2, show, lx - 30 + (t - 1.8) * 220, 0, W);
            }
            if (t > 1.8)                        // both channels are there
            {
                ink = Hot; RoundFrame(206, 14, 43, 13, 5, (float)(0.9 * Ease((t - 1.8) / 0.2)));
                Label("STEREO", 210, 17, (float)Ease((t - 1.8) / 0.2));
                ink = Silver; Label("FM", 12, 10, 0.9f); ink = Glow; Label("101.0", 12, 20, 0.9f); Label("MHZ", 12, 30, 0.5f);
            }
            int nx = 8 + (int)Math.Round((freq - 88) * 12);
            ink = Hot;
            Rect(nx, 43, 1, 21, (float)lamp);
            for (int j = 44; j < H; j++) { Dot(nx - 1, j, (float)(lamp * 0.4)); Dot(nx + 1, j, (float)(lamp * 0.4)); }
            ink = Glow;
        }

        void Gauge(double cx, double cy, double r, double value, double lamp, string[] marks)
        {
            for (int y = (int)(cy - r); y <= cy + r; y++)
                for (int x = (int)(cx - r); x <= cx + r; x++)
                {
                    double d = Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    if (d < r - 2 && ((x + y) & 1) == 0) { ink = Glow; Dot(x, y, (float)(lamp * 0.26 * d / r)); }
                    else if (d <= r && d > r - 1.1) { ink = Silver; Dot(x, y, (float)(lamp * (y < cy ? 0.95 : 0.5))); }
                }
            for (int i = 0; i <= 24; i++)
            {
                double an = (140 + i * 260 / 24.0) * Math.PI / 180, c = Math.Cos(an), s = Math.Sin(an), inner = r - (i % 4 == 0 ? 7 : 4.5);
                ink = i > 19 ? Hot : i % 4 == 0 ? Silver : Glow;
                Line(cx + c * inner, cy + s * inner, cx + c * (r - 3), cy + s * (r - 3), (float)(lamp * (i / 24.0 <= value ? 1 : 0.4)));
                if (i % 8 == 0) { string m = marks[i / 8]; ink = Silver; Tiny(m, (int)(cx + c * (r - 12)) - m.Length * 2 + 1, (int)(cy + s * (r - 12)) - 2, (float)(lamp * 0.75)); }
            }
            double at = (140 + value * 260) * Math.PI / 180;
            ink = Hot;
            Line(cx - Math.Cos(at) * 5, cy - Math.Sin(at) * 5, cx + Math.Cos(at) * (r - 5), cy + Math.Sin(at) * (r - 5), (float)lamp);
            Line(cx - Math.Cos(at) * 4 + 1, cy - Math.Sin(at) * 4, cx + Math.Cos(at) * (r - 9) + 1, cy + Math.Sin(at) * (r - 9), (float)(lamp * 0.8));
            ink = Silver; Pill((int)cx - 3, (int)cy - 3, 7, 7, 3, (float)(lamp * 0.9)); Set((int)cx, (int)cy, 0.1f);
        }

        static readonly string[][] Lamps = {
            new[] { "..###..", ".#...#.", "#..#..#", "#..#..#", "#.....#", ".#.#.#.", "..###.." },        // brake
            new[] { ".#...#.", "#######", "#.....#", "#.#.###", "#.....#", "#######", "......." },        // battery
            new[] { ".......", ".....##", "#..###.", "#######", ".####..", ".####.#", "......#" },        // oil
            new[] { "..##...", "..#.#..", "..#..#.", "..#.##.", "..##...", "###....", "###...." },        // music
            new[] { "#..##..", ".#.###.", "#..####", ".#.####", "#..####", ".#.###.", "#..##.." } };      // light

        // Both needles sweep to the end and back, the warning lamps go out one after the other.
        void Ignition(double t)
        {
            double lamp = t < 0.35 ? ((int)(t * 26) % 3 == 0 ? 0.25 : 0.6) * t / 0.35 : 1;
            double sweep = t < 1.0 ? Ease((t - 0.3) / 0.7) : 1 - Ease((t - 1.1) / 0.75), idle = Part(t, 1.8, 0.3) * (0.13 + 0.02 * Math.Sin(t * 31));
            double shiver = sweep > 0.97 ? Math.Sin(t * 120) * 0.008 : 0;
            Gauge(34, 33, 31, Math.Max(sweep + shiver, idle), lamp, new[] { "0", "3", "6", "9" });
            Gauge(221, 33, 31, Math.Max(sweep - shiver, idle * 0.2), lamp, new[] { "0", "80", "160", "240" });
            for (int i = 0; i < 5; i++)
            {
                double off = 1.15 + i * 0.13, v = t < 0.3 ? 0 : t < off ? 1 : Math.Max(0, 1 - (t - off) * 6);
                ink = i == 0 || i == 2 ? Hot : i == 4 ? Glow : Silver;
                if (v > 0) Sign(Lamps[i], 88 + i * 18, 28, (float)v);
            }
            if (t > 0.3 && t < 1.8)
            {
                ink = Silver; LabelCenter(Lang.T("CHECK|PRÜFUNG"), 9, (float)(0.8 * (1 - Part(t, 1.6, 0.2))));
                ink = Glow; Rect(88, 46, 80, 1, 0.2f); Rect(88, 45, (int)(Part(t, 0.3, 1.3) * 80), 3, (float)(0.85 * (1 - Part(t, 1.6, 0.2))));
            }
            double show = Ease((t - 1.8) / 0.4);
            if (show > 0)
            {
                var logo = Logo();
                int lx = 128 - logo.W / 2;
                // the wordmark is a little wider than the gap, so the gauges step back
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { double k = 1 - Math.Abs(x - 128) / 78.0; if (k > 0) draw[y * W + x] *= (float)(1 - show * Math.Min(1, k * 4)); }
                Clearing(logo, lx, 7, 2);
                Chrome(logo, lx, 7, show, lx - 30 + (t - 2.0) * 210, 0, W);
                ink = Glow; LabelCenter("DIGITAL RECEIVER", 53, (float)(0.8 * Ease((t - 2.1) / 0.4)));
            }
            ink = Glow;
        }

        // The bars of the equalizer become steps; somebody climbs them and plants a flag.
        void Climb(double t)
        {
            Dusk(54, 6, 0.8 * Ease((t - 0.2) / 0.8));
            Stars(t, 26, 36, (float)(0.8 * Ease((t - 0.2) / 0.6)));
            double rock = Ease((t - 1.75) / 0.5);
            for (int b = 0; b < 32; b++)
            {
                int x = b * 8, top = 64;
                for (int i = 0; i < 8; i++) top = Math.Min(top, massif.Top[x + i]);
                double up = Ease((t - Math.Abs(b - 9) * 0.018) / 0.55) * (1 + 0.10 * Math.Sin(t * 13 + b) * (1 - Part(t, 0.5, 0.3)));
                int height = (int)((H - top) * up);
                if (rock < 1)
                    for (int k = 0; k < height; k += 3) { ink = k > 42 ? Hot : Glow; Rect(x + 1, 62 - k, 6, 2, (float)((0.28 + 0.6 * k / 50) * (1 - rock))); }
                ink = Silver;
                if (height > 0 && rock < 1) Rect(x + 1, 63 - height, 6, 1, (float)(1 - rock));
            }
            if (rock > 0) Place(massif, 0, 0, rock, 99, 1);
            // up the left side, step by step
            double way = Part(t, 0.55, 1.15);
            int cx = 6 + (int)(way * 67), stair = 64;
            if (t > 0.45)
            {
                for (int i = 0; i < 8; i++) stair = Math.Min(stair, massif.Top[Math.Min(W - 1, cx / 8 * 8 + i)]);
                double part = (cx % 8) / 8.0;
                int hop = way < 1 ? (int)(Math.Sin(part * Math.PI) * 2) : 0, foot = way < 1 ? stair - hop : massif.Top[74];
                Climber(way < 1 ? cx : 69, foot, way * 34, way >= 1);
                if (way >= 1) Flag(74, massif.Top[74], t, Ease((t - 1.75) / 0.3));
                else { ink = Silver; for (int i = 2; i < 13; i++) for (int j = -i / 4; j <= i / 4; j++) if (((i + j) & 1) == 0) Dot(cx + 2 + i, foot - 6 + j, (float)(0.5 * (1 - i / 13.0))); }
            }
            double show = Ease((t - 2.0) / 0.45);
            if (show > 0)
            {
                var logo = Logo();
                int lx = 142 + (int)((1 - show) * 24);
                Clearing(logo, lx, 6, 2);
                Chrome(logo, lx, 6, show, 112 + (t - 2.2) * 210, 0, W);
                ink = Glow;
                var sub = Pixel("DIGITAL RECEIVER");
                Rect(140, 51, 110, 11, 0f);
                Blit(sub, 196 - sub.W / 2, 53, (float)(0.8 * Ease((t - 2.4) / 0.4)), 0, W);
            }
            ink = Glow;
        }

        // Typed messages on the left, while a wire mountain is measured on the right.
        void SystemCheck(double t)
        {
            string[] lines = { "PEAK SYSTEM", Lang.T("DISPLAY|ANZEIGE"), Lang.T("SOUND|KLANG"), Lang.T("RADIO LINK|FUNK"), Lang.T("SUMMIT REACHED|GIPFEL ERREICHT") };
            for (int i = 0; i < lines.Length; i++)
            {
                double begin = 0.1 + i * 0.5;
                int chars = (int)((t - begin) * 44);
                if (chars <= 0) continue;
                ink = i == 0 || i == 4 ? Silver : Glow;
                int y = 4 + i * 12, end = Label(lines[i].Substring(0, Math.Min(lines[i].Length, chars)), 6, y, 0.95f);
                if (i > 0 && i < 4)
                {
                    double work = Part(t, begin + 0.15, 0.4);
                    // each check has its own little picture
                    for (int k = 0; k < 14; k++)
                    {
                        bool on = k / 14.0 < work;
                        ink = k > 11 ? Hot : Glow;
                        int tall = i == 1 ? 5 : i == 2 ? 1 + (int)(5 * Math.Abs(Math.Sin(k * 1.3 + t * 9 * (work < 1 ? 1 : 0)))) : 1 + k * 6 / 14;
                        Rect(62 + k * 3, y + 6 - tall, 2, tall, on ? 0.85f : 0.12f);
                    }
                    if (work >= 1) { ink = Silver; Label("OK", 108, y, 1f); }
                }
                if (chars < lines[i].Length + 4 && (int)(t * 8) % 2 == 0) { ink = Silver; Rect(end + 2, y, 4, 7, 1f); }
            }
            // the wire mountain turns while it grows
            double grow = Ease((t - 0.4) / 1.7), turn = t * 0.45;
            const int n = 15;
            var px = new double[n, n]; var py = new double[n, n]; var hh = new double[n, n];
            for (int r = 0; r < n; r++)
                for (int c = 0; c < n; c++)
                {
                    double x = (c - 7) / 7.0, z = (r - 7) / 7.0, d = Math.Sqrt(x * x + z * z);
                    double h = Math.Max(0, 1 - d * 1.15) * (0.80 + 0.5 * (Rough(c * 0.7 + r * 1.9, 5) - 0.3)) + Math.Max(0, 0.36 - Math.Abs(x - 0.6) - Math.Abs(z + 0.2)) * 0.9;
                    hh[r, c] = h * grow;
                    double rx = x * Math.Cos(turn) - z * Math.Sin(turn), rz = x * Math.Sin(turn) + z * Math.Cos(turn), far = 2.9 + rz;
                    px[r, c] = 190 + rx * 152 / far; py[r, c] = 51 + (rz * 10) * 3 / far * 0.9 - hh[r, c] * 152 / far * 0.92;
                }
            for (int r = 0; r < n; r++)
                for (int c = 0; c < n; c++)
                {
                    if ((r * n + c) > t * 190) continue;
                    float v = (float)(0.22 + hh[r, c] * 0.9);
                    ink = hh[r, c] > 0.5 ? Silver : Glow;
                    if (c + 1 < n) Line(px[r, c], py[r, c], px[r, c + 1], py[r, c + 1], v);
                    if (r + 1 < n) Line(px[r, c], py[r, c], px[r + 1, c], py[r + 1, c], v * 0.8f);
                }
            if (t > 2.1)
            {
                Beacon((int)px[7, 7], (int)py[7, 7] - 1, 0.6 + 0.4 * Math.Sin(t * 12));
                ink = Silver; Line(px[7, 7] + 4, py[7, 7] - 2, px[7, 7] + 14, py[7, 7] - 6, 0.7f); Tiny("4800", (int)px[7, 7] + 17, Math.Max(0, (int)py[7, 7] - 9), 0.9f);
            }
            ink = Glow;
        }

        // ================= off =================
        void Outro(int style, double t)
        {
            if (style == 2) DriveHome(t);
            else if (style == 3) TapeEnd(t);
            else if (style == 4) TubeOff(t);
            else if (style == 5) Snowfall(t);
            else if (style == 6) DialOff(t);
            else if (style == 7) EagleLeaves(t);
            else if (style == 8) EagleEye(t);
            else if (style == 9) EagleFeather(t);
            else HutEvening(t);
            ink = Glow;
        }

        // The sun goes down, somebody is still up in the hut, then the window goes dark too.
        void HutEvening(double t)
        {
            double down = Ease(t / 1.5), night = Ease((t - 0.7) / 1.0);
            Dusk(56, 4, 1 - night * 0.75);
            Stars(t, 44, (int)(night * 70), 0.95f);
            SunDisc(196, 20 + down * 46, 15, 1f, Hot);
            Place(massif, 0, 0, 1 - 0.62 * night, 14 + (1 - down) * 52, 0.45);
            if (t < 1.2) Birds(t * 1.6, 150, 12, (float)(0.9 * (1 - Part(t, 0.7, 0.5))));
            ShootingStar(Part(t, 1.75, 0.55), 246, 3);
            double lamp = Ease((t - 0.55) / 0.15) * (t < 2.75 ? 1 : 0) * (0.9 + 0.1 * Math.Sin(t * 17));
            Forest(3, 58, (float)(0.55 - 0.33 * night), 112, 141);
            Hut(118, 59, lamp, t, 1 - 0.55 * night);
            double say = Math.Min(Ease((t - 1.2) / 0.5), 1 - Ease((t - 2.85) / 0.35));
            if (say > 0)
            {
                var m = FarewellText(122);
                int x = 250 - m.W, y = 25 - m.H / 2;
                Clearing(m, x, y, 2);
                Chrome(m, x, y, say, x - 20 + (t - 1.5) * 170, 0, W);
            }
            double last = t < 2.9 ? 0.45 + 0.55 * Math.Max(0, Math.Sin(t * 5)) : 1 - Part(t, 3.2, 0.2);
            Veil(1 - Ease((t - 2.85) / 0.4));
            Beacon(74, massif.Top[74], last);       // the lamp on the summit is the last one
        }

        void TailCar(double cx, double ground, double s, float red, float body)
        {
            ink = Silver;
            Polygon(new[] { cx - 9 * s, cx + 9 * s, cx + 14 * s, cx - 14 * s }, new[] { ground - 17 * s, ground - 17 * s, ground - 10 * s, ground - 10 * s }, 0.75f * body);
            if (s > 0.35) Polygon(new[] { cx - 7 * s, cx + 7 * s, cx + 10 * s, cx - 10 * s }, new[] { ground - 15 * s, ground - 15 * s, ground - 11 * s, ground - 11 * s }, 0.04f);
            Rect((int)(cx - 18 * s), (int)(ground - 10 * s), (int)Math.Max(1, 36 * s), (int)Math.Max(1, 8 * s), 0.35f * body);
            Rect((int)(cx - 17 * s), (int)(ground - 10 * s), (int)Math.Max(1, 34 * s), 1, body);
            if (s > 0.5) { Rect((int)(cx - 5 * s), (int)(ground - 6 * s), (int)(10 * s), 2, 0.85f * body); Rect((int)(cx - 16 * s), (int)(ground - 2 * s), (int)(6 * s), (int)(2 * s) + 1, 0.15f); Rect((int)(cx + 10 * s), (int)(ground - 2 * s), (int)(6 * s), (int)(2 * s) + 1, 0.15f); }
            ink = Hot;
            int w = Math.Max(1, (int)(9 * s)), h = Math.Max(1, (int)(2.4 * s));
            int lx = (int)(cx - 17 * s), rx = (int)(cx + 17 * s) - w, ly = (int)(ground - 7.5 * s);
            Rect(lx, ly, w, h, red); Rect(rx + (s < 0.2 ? 2 : 0), ly, w, h, red);
            for (int n = 0; n < 2; n++)             // glare, and its trail on the wet road
            {
                int gx = n == 0 ? lx + w / 2 : rx + w / 2;
                for (int j = -3; j <= 3; j++) for (int i = -5; i <= 5; i++) if (((i + j) & 1) == 0) Dot(gx + i, ly + j, red * 0.4f * (float)Math.Max(0, 1 - Math.Sqrt(i * i / 2.5 + j * j) / 3.4));
                for (int j = 1; j < 12 * s + 2; j++) Dot(gx + (int)(Math.Sin(j * 1.9) * 1.3), (int)ground + j, red * 0.5f * (float)(1 - j / (12 * s + 2)));
            }
        }

        // The last trip of the day: the car leaves for the mountains and its lights get small.
        void DriveHome(double t)
        {
            const int horizon = 33;
            double going = Part(t, 0.25, 2.1), far = Math.Pow(going, 1.7), scale = 1.05 / (1 + far * 12), night = Ease((t - 0.6) / 1.6);
            Dusk(horizon, 2, 0.9 - 0.55 * night);
            Stars(t, 24, 50, (float)(0.4 + 0.5 * night));
            Moon(222, 11, 7, 0.95f);
            Place(range, 0, 0, 1 - 0.35 * night, 99, 1);
            Rect(0, horizon, W, H, 0f);
            ink = Glow; Rect(0, horizon, W, 1, 0.5f);
            double way = t * 1.5 - t * t * 0.17;
            for (int i = 0; i < 9; i++)                             // fields to the left and right
            {
                double z = Fraction(way + i / 9.0); int y = horizon + 1 + (int)(z * z * 30);
                for (int x = 0; x < W; x += 2) Dot(x + (y & 1), y, (float)(0.05 + z * 0.26));
            }
            Polygon(new double[] { 125, 131, 214, 42 }, new double[] { horizon, horizon, H, H }, 0f);
            ink = Silver; Line(125, horizon, 42, H - 1, 0.7f); Line(131, horizon, 214, H - 1, 0.7f);
            for (int i = 0; i < 5; i++)
            {
                double z = Fraction(way * 1.2 + i / 5.0), z2 = Math.Min(1, z + 0.08);
                Line(128, horizon + z * z * 31, 128, horizon + z2 * z2 * 31, (float)(0.2 + z * 0.7));
            }
            for (int i = 0; i < 6; i++)                             // posts with reflectors
            {
                double z = Fraction(way + i / 6.0), k = z * z; int tall = (int)(1 + k * 13), y = horizon + (int)(k * 31);
                for (int side = -1; side <= 1; side += 2)
                {
                    int x = 128 + side * (int)(7 + k * 104);
                    ink = Silver; Rect(x, y - tall, 1 + (int)(k * 2), tall, (float)(0.25 + z * 0.6));
                    ink = Hot; Rect(x, y - tall + 1, 1 + (int)(k * 2), 1 + (int)(k * 2), (float)(0.4 + z * 0.6));
                }
            }
            double blink = t > 2.2 && t < 2.75 ? ((int)((t - 2.2) / 0.14) % 2 == 0 ? 1 : 0.25) : 0.85;       // a last greeting
            if (t < 2.95) TailCar(128 + Math.Sin(t * 2) * 3 * scale, horizon + 1 + 25 * scale, scale, (float)(blink * (1 - Part(t, 2.8, 0.15))), (float)(1 - 0.5 * night));
            double say = Math.Min(Ease((t - 1.3) / 0.5), 1 - Ease((t - 3.0) / 0.35));
            if (say > 0) { var m = FarewellText(170); int x = 128 - m.W / 2, y = 13 - m.H / 2; Clearing(m, x, y, 2); Chrome(m, x, y, say, x - 20 + (t - 1.5) * 170, 0, W); }
            Veil(1 - Ease((t - 2.9) / 0.45));
        }

        // The tape runs out: the reels slow down, the key jumps up, the cassette slides out.
        void TapeEnd(double t)
        {
            double stop = 1.35, turn = t < stop ? t * 7 - t * t * 2.2 : stop * 7 - stop * stop * 2.2;
            double clunk = t > stop && t < stop + 0.12 ? 1 : 0, eject = Ease((t - 1.95) / 0.75);
            int y0 = 2 + (int)clunk - (int)(eject * 70);
            const int x0 = 66, w = 124, h = 59;
            // the slot it came from, lit from inside
            ink = Glow;
            for (int y = 0; y < H; y++) for (int x = 52; x < 204; x++) if (((x + y) & 1) == 0) Dot(x, y, (float)(0.17 * (1 - Math.Abs(x - 128) / 78.0) * (1 - Part(t, 2.7, 0.5))));
            ink = Silver;
            Pill(x0, y0, w, h, 5, 0.14f); RoundFrame(x0, y0, w, h, 5, 0.9f);
            foreach (int sx in new[] { x0 + 4, x0 + w - 6 }) foreach (int sy in new[] { y0 + 4, y0 + h - 6 }) Rect(sx, sy, 2, 2, 0.7f);
            Pill(x0 + 10, y0 + 5, w - 20, 37, 3, 0.82f);
            ink = Glow; Rect(x0 + 10, y0 + 18, w - 20, 2, 0.95f); Rect(x0 + 10, y0 + 38, w - 20, 2, 0.95f);
            var name = Pixel(Farewell());
            for (int j = 0; j < name.H; j++) for (int i = 0; i < name.W; i++) if (name.Bits[j * name.W + i]) Set(128 - name.W / 2 + i, y0 + 9 + j, 0f);
            ink = Glow; Rect(x0 + 16, y0 + 17, (int)((w - 32) * Part(t, 0.1, 0.6)), 1, 0.5f);
            ink = Silver;
            Pill(x0 + 18, y0 + 21, w - 36, 16, 7, 0.02f); RoundFrame(x0 + 18, y0 + 21, w - 36, 16, 7, 0.5f);
            double gone = Part(t, 0, stop), cy = y0 + 29;           // everything ends up on the right reel
            double left = Math.Sqrt(60 + 180 * (1 - gone)), right = Math.Sqrt(60 + 620 * (0.7 + 0.3 * gone));
            for (int y = y0 + 22; y < y0 + 36; y++)
                for (int x = x0 + 21; x < x0 + w - 21; x++)
                {
                    double dl = Math.Sqrt((x - x0 - 32) * (x - x0 - 32) + (y - cy) * (y - cy)), dr = Math.Sqrt((x - x0 - w + 32) * (x - x0 - w + 32) + (y - cy) * (y - cy)), d = Math.Min(dl, dr);
                    if (d < 6.2 || (dl >= left && dr >= right)) continue;
                    ink = Glow; Set(x, y, (int)d % 2 == 0 ? 0.45f : 0.25f);
                }
            Reel(x0 + 32, cy, turn * 1.8); Reel(x0 + w - 32, cy, turn);
            ink = Silver;
            Line(x0 + 24, y0 + 47, x0 + w - 24, y0 + 47, 0.7f); Line(x0 + 24, y0 + 47, x0 + 19, y0 + h - 1, 0.6f); Line(x0 + w - 24, y0 + 47, x0 + w - 19, y0 + h - 1, 0.6f);
            foreach (int hx in new[] { 34, 48, w - 51, w - 37 }) Rect(x0 + hx, y0 + 51, 3, 3, 0.6f);
            // keys on the left, counter on the right
            ink = Silver;
            for (int k = 0; k < 3; k++)
            {
                bool pressed = k == 1 && t < stop;
                int ky = 14 + k * 14 + (pressed ? 1 : 0);
                RoundFrame(12, ky, 30, 11, 4, pressed ? 1f : 0.45f);
                if (k == 0) { Arrow(22, ky + 5, 3, -1, 0.6f); Arrow(28, ky + 5, 3, -1, 0.6f); }
                else if (k == 1) { ink = pressed ? Hot : Silver; Arrow(30, ky + 5, 4, 1, pressed ? 1f : 0.5f); ink = Silver; }
                else Rect(24, ky + 3, 5, 5, t > stop && t < stop + 0.4 ? 1f : 0.6f);
            }
            int count = Math.Min(999, 940 + (int)(gone * 59.9));
            for (int k = 0; k < 3; k++) { Rect(213 + k * 10, 25, 9, 13, 0.16f); Number(count.ToString()[k].ToString(), 215 + k * 10, 28, 1f); }
            ink = Glow; Label("TAPE", 216, 14, 0.6f); ink = Hot; if (t > stop && (int)(t * 6) % 2 == 0) Label("END", 219, 44, 1f);
            Veil(1 - Ease((t - 2.75) / 0.5));
        }

        // An old television: the mountain scene trembles, collapses to a line, then to a star.
        void TubeOff(double t)
        {
            if (t < 1.75)
            {
                Dusk(56, 4, 0.9); Stars(t, 30, 40, 0.8f); SunDisc(206, 24, 12, 1f, Hot);
                Place(massif, 0, 0, 1, 99, 1); Forest(3, 59, 0.5f, -1, -1);
                var m = FarewellText(150); int mx = 128 - m.W / 2, my = 24 - m.H / 2;
                Clearing(m, mx, my, 2); Chrome(m, mx, my, 1, mx - 30 + t * 190, 0, W);
                double bad = Part(t, 0.75, 0.6);
                var copy = (float[])draw.Clone(); var inks = (byte[])tone.Clone();
                double squeeze = Ease((t - 1.25) / 0.45), tall = Math.Max(0.5, 32 * (1 - squeeze));
                for (int y = 0; y < H; y++)
                {
                    // lines tear sideways, a bright bar rolls through
                    int shift = bad > 0 ? (int)((Rough(y * 0.35 + (int)(t * 30) * 3.1, 9) - 0.5) * 46 * bad * bad) : 0, from = (int)(32 + (y - 31.5) * 32 / tall);
                    double roll = bad * Math.Max(0, 1 - Math.Abs((y + t * 120) % 80 - 40) / 9);
                    for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x;
                        if (from < 0 || from >= H) { draw[i] = 0; continue; }
                        int j = from * W + (x + shift + W) % W;
                        int h = Hash(i * 3 + (int)(t * 60) * 7919);
                        double snow = h % 100 < 34 * bad ? h / 100 % 100 / 100.0 : 0;
                        draw[i] = (float)Math.Min(1, copy[j] * (1 - bad * 0.45) + snow * 0.75 + roll * 0.4 + squeeze * 0.5);
                        tone[i] = squeeze > 0.3 || snow > copy[j] ? Silver : inks[j];
                    }
                }
                return;
            }
            double k = Part(t, 1.75, 0.45);
            ink = Silver;
            int half = (int)(128 * (1 - Ease(k)));
            for (int x = 128 - half; x <= 127 + half; x++)
            {
                double v = 1 - Math.Abs(x - 127.5) / (half + 1.0) * 0.7;
                Rect(x, 31, 1, 2, (float)v); Dot(x, 30, (float)(v * 0.45)); Dot(x, 33, (float)(v * 0.45)); if (k < 0.5) { Dot(x, 29, (float)(v * 0.2)); Dot(x, 34, (float)(v * 0.2)); }
            }
            double glow = t < 2.2 ? k : 1 - Ease((t - 2.2) / 1.0);       // the dot shines like a star, its light hangs on the glass
            for (int y = 0; y < H; y++)
                for (int x = 70; x < 186; x++)
                {
                    double dx = x - 127.5, dy = y - 31.5, r = Math.Sqrt(dx * dx / 2.2 + dy * dy), cross = Math.Max(0, 1 - Math.Abs(dy) * 1.2) * Math.Max(0, 1 - Math.Abs(dx) / (48 * glow + 1)) + Math.Max(0, 1 - Math.Abs(dx) * 1.2) * Math.Max(0, 1 - Math.Abs(dy) / (26 * glow + 1));
                    double v = Math.Max(0, 1 - r / (1.5 + 3.2 * glow)) + cross * 0.8;
                    ink = Silver; if (v * glow > 0.03) Dot(x, y, (float)Math.Min(1, v * glow * 1.3));
                    double ring = t > 2.15 ? Math.Max(0, 1 - Math.Abs(r - (t - 2.15) * 46) / 2.2) * (1 - Part(t, 2.15, 0.8)) : 0;
                    ink = Glow; if (ring > 0.05 && ((x + y) & 1) == 0) Dot(x, y, (float)ring);
                }
            if (t > 2.35)                               // the mountain stays on the eye for a moment
            {
                ink = Glow; float ghost = (float)(0.5 * Part(t, 2.35, 0.2) * (1 - Part(t, 2.7, 0.7)));
                for (int x = 0; x < W; x += 2) Dot(x, massif.Top[x], ghost);
            }
        }

        // The bars crumble to snow. It covers the ground, the hut and the letters.
        void Snowfall(double t)
        {
            Dusk(58, 10, 0.55); Stars(t, 22, 34, 0.6f);
            var m = FarewellText(176);
            int mx = 128 - m.W / 2, my = 22 - m.H / 2;
            double say = Ease((t - 0.75) / 0.5), lie = Part(t, 0.7, 2.2);
            for (int x = 0; x < W; x++)                 // snow on the ground
            {
                int deep = 2 + (int)(lie * (5 + Math.Sin(x * 0.05) * 2 + Rough(x * 0.2, 6) * 3));
                for (int j = 0; j < deep; j++) { ink = j > deep - 3 ? Silver : Glow; Set(x, H - 1 - j, j == deep - 1 ? 0.9f : 0.45f); }
            }
            Forest(3, 61, 0.4f, 26, 250); Hut(32, 59, 0.9 * (t < 3.0 ? 1 : 0), t, 0.9);
            for (int b = 0; b < 32; b++)                // what is left of the music
            {
                double fall = Ease((t - 0.15 - Hash(b) % 60 / 100.0) / 0.8);
                int segments = (int)(Wish(b) * 18 * (1 - fall));
                for (int k = 0; k < segments; k++) { ink = k > 14 ? Hot : Glow; Rect(b * 8 + 1, 61 - k * 3, 6, 2, 0.3f + 0.6f * k / 18); }
                ink = Silver; if (segments > 0) Rect(b * 8 + 1, 61 - segments * 3, 6, 1, 1f);
            }
            if (say > 0)
            {
                Clearing(m, mx, my, 1);
                Chrome(m, mx, my, say, mx - 30 + (t - 1.0) * 170, 0, W);
                ink = Silver;                           // little caps of snow on top of the letters
                for (int i = 0; i < m.W; i++)
                    for (int j = 0; j < m.H; j++)
                        if (m.Bits[j * m.W + i])
                        {
                            int cap = (int)(lie * (1.6 + Hash(i) % 2));
                            for (int c = 1; c <= cap; c++) Set(mx + i, my + j - c, 0.95f);
                            break;
                        }
            }
            for (int i = 0; i < 230; i++)
            {
                int h = Hash(i * 29 + 4);
                double start = h % 100 / 100.0 * 0.9 + 0.1, speed = 17 + h / 100 % 22, age = t - start;
                if (age < 0) continue;
                double y = -4 + (h / 3000 % 40) * (age < 0.1 ? 0 : 1) + age * speed, x = h / 70 % W + Math.Sin(age * 2.1 + i) * 4 - age * 5;
                if (y > 56) y = (y - 56) % 60 - 2;
                ink = h % 4 == 0 ? Silver : Glow;
                Dot((int)x & 255, (int)y, h % 4 == 0 ? 0.95f : 0.6f); if (h % 9 == 0) Dot(((int)x + 1) & 255, (int)y, 0.6f);
            }
            Veil(1 - Ease((t - 2.9) / 0.5));
        }

        // The needle runs home and the lamps behind the dial go out one by one.
        void DialOff(double t)
        {
            double pos = 1 - Ease((t - 0.35) / 1.5), freq = 88 + pos * 15.6;
            string[] towns = { "KARS", "BERN", "WIEN", "PEAK", "ROMA", "PARIS", "BERLIN" };
            for (int lamp = 0; lamp < 7; lamp++)
            {
                double off = 2.75 - lamp * 0.17, v = t < off ? 1 : t < off + 0.10 ? 0.25 + 0.75 * ((int)(t * 50) % 2) : Math.Max(0, 0.3 - (t - off - 0.1) * 2);
                int cx = 20 + lamp * 36;
                for (int y = 12; y < 58; y++)
                    for (int x = cx - 22; x <= cx + 22; x++)
                    {
                        double r = Math.Sqrt((x - cx) * (x - cx) / 1.3 + (y - 35) * (y - 35) * 0.8) / 20;
                        if (r < 1 && ((x + y) & 1) == 0) { ink = Glow; Dot(x, y, (float)(v * 0.42 * (1 - r))); }
                    }
                ink = lamp == 3 ? Silver : Glow;
                var name = Pixel(towns[lamp]);
                Blit(name, cx - name.W / 2, lamp % 2 == 0 ? 16 : 25, (float)(v * 0.95), 0, W);
                for (int n = 0; n < 15; n++) { int x = cx - 18 + (int)(n * 2.4); ink = n % 5 == 0 ? Silver : Glow; Rect(x, 36, 1, n % 5 == 0 ? 7 : 3, (float)(v * 0.85)); }
                ink = Silver; string f = (88 + lamp * 3).ToString(); Tiny(f, cx - f.Length * 2, 46, (float)(v * 0.8));
            }
            double frame = 1 - Ease((t - 2.7) / 0.4);
            ink = Silver; RoundFrame(0, 8, W, 48, 14, (float)(0.85 * frame));
            // the music fades in a thin line below the scale
            ink = Glow;
            for (int x = 14; x < 242; x++) Dot(x, 53 + (int)Math.Round(Math.Sin(x * 0.2 - t * 14) * Math.Sin(x * 0.037 + t * 3) * 2.4 * pos), (float)(0.7 * frame));
            int nx = 14 + (int)((freq - 88) / 18.0 * 228);
            double red = t < 3.0 ? 1 : 1 - Part(t, 3.0, 0.4);
            ink = Hot;
            Rect(nx, 10, 1, 44, (float)red); for (int y = 10; y < 54; y++) { Dot(nx + 1, y, (float)(red * 0.5)); Dot(nx - 1, y, (float)(red * 0.35)); }
            double say = Math.Min(Ease((t - 1.5) / 0.4), 1 - Ease((t - 3.1) / 0.3));
            if (say > 0) { var m = FarewellText(170); int x = 134 - m.W / 2, y = 32 - m.H / 2; Clearing(m, x, y, 3); Chrome(m, x, y, say, x - 20 + (t - 1.7) * 170, 0, W); }
        }
    }
}
