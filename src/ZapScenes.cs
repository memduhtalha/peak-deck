// Six short films about the way to another station, all set in the mountains of PEAK. Each one has three
// acts: the old name leaves, a ride that can go on for as long as the station needs, and the arrival.
using System;

namespace RetroDeck
{
    public partial class Oel
    {
        // ---------- what they share ----------
        const int NameWide = 218;                                   // leaves the mountains some room on both sides

        // A range without an end. light: how bright every column is, or the same everywhere.
        void Chain(Relief r, double scroll, int dy, double strength, double[] light = null)
        {
            byte before = ink;
            const int step = 224;                                   // the next piece begins low, in front of the end of the last one
            for (int n = (int)Math.Floor(scroll / step) - 1; n <= (int)Math.Floor((scroll + W) / step); n++)
            {
                int dx = (int)Math.Floor(n * step - scroll);
                for (int x = Math.Max(0, dx); x < Math.Min(W, dx + W); x++)
                {
                    double k = light == null ? strength : strength * light[x];
                    if (k < 0) continue;                              // this column stays as it is
                    for (int y = r.Top[x - dx]; y + dy < H && y < H; y++)
                    {
                        int i = y * W + x - dx;
                        ink = r.I[i]; Set(x, y + dy, (float)(r.V[i] * k));
                    }
                }
            }
            ink = before;
        }

        static int Crest(Relief r, double scroll, int x)
        {
            int best = H;
            for (int n = (int)Math.Floor(scroll / 224) - 1; n <= (int)Math.Floor((scroll + W) / 224); n++)
            {
                int i = x - (int)Math.Floor(n * 224 - scroll);
                if (i >= 0 && i < W) best = Math.Min(best, r.Top[i]);
            }
            return best;
        }

        // A red flag on its pole; open runs from 0 to 1.
        void Pennon(double x, double foot, int tall, double t, double open)
        {
            byte before = ink;
            int px = (int)Math.Round(x), top = (int)Math.Round(foot) - tall, wide = (int)(tall * 0.62 * open), high = Math.Max(3, tall * 2 / 5);
            ink = Silver; Rect(px, top, 1, tall, 1f);
            ink = Hot;
            for (int i = 1; i <= wide; i++) Rect(px + i, top + (int)Math.Round(Math.Sin(i * 0.65 - t * 12) * i * 0.11), 1, high, 0.78f + 0.22f * (float)Math.Cos(i * 0.65 - t * 12));
            ink = before;
        }

        // Through a cloud: k = 1 hides everything, softly enough for a dark room.
        void Mist(double k, double t)
        {
            if (k <= 0) return;
            var map = Earth.Grain;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    double n = World.Read(map, x * 0.07 + t * 26, y * 0.16 + t * 4), over = k * 1.7 - n * 0.7 - Bayer[(y & 3) * 4 + (x & 3)] / 22.0;
                    if (over <= 0) continue;
                    ink = n * 18 - 5 > Bayer[(x & 3) * 4 + (y & 3)] * 0.8 ? Silver : Glow; Set(x, y, (float)(0.10 + 0.46 * n * Math.Min(1, 0.5 + over)));
                }
            ink = Glow;
        }

        void Flakes(double run, double drop, int count, double streak, float v)
        {
            ink = Silver;
            for (int i = 0; i < count; i++)
            {
                int h = Hash(i * 37 + 11);
                double own = 0.6 + h % 7 * 0.12, x = Fraction(h % 991 / 991.0 - run * own / W) * (W + 20) - 10, y = Fraction(h / 11 % 613 / 613.0 + drop * own / H) * H;
                int far = 1 + (int)(streak * own);
                for (int q = 0; q < far; q++) Dot((int)x + q, (int)(y - q * 0.16), v * (1 - q / (float)far) * (0.4f + h % 5 * 0.15f));
            }
            ink = Glow;
        }

        // ---------- 1: the storm takes the old name with it, two climbers fight on, and in the morning sun the snow has written the new one ----------
        void TuneStorm(Frame f, double wait, double locked)
        {
            double s = wait + Math.Max(0, locked), calm = Ease(locked / 0.85), rage = (0.35 + 0.65 * Ease(s / 0.5)) * (1 - calm);
            tuneSum[0] += f.Delta * (26 + 370 * rage); tuneSum[1] += f.Delta * 38 * (1 - Ease((locked - 0.45) / 0.35)); tuneSum[2] += f.Delta * (13 + 45 * rage);
            double run = tuneSum[0], way = tuneSum[1], size = 1.0 - 0.34 * calm, since = Math.Max(0, s - 0.55), blow = since % 2.3, flash = s < 0.55 ? 0 : Strike(blow) * (1 - calm);
            Dusk(62, 0, 0.5 + 0.5 * calm);
            if (calm > 0)
            {
                double sy = 58 - 32 * Ease((locked - 0.05) / 1.2);
                Stars(s, 26, 26, (float)(0.7 * calm));
                Rays(205, sy, 15, s * 3, (float)(0.65 * calm)); SunDisc(205, sy, 14 + Kick * 1.5, 0.95f, Hot);
            }
            if (flash > 0.04) { ink = Glow; for (int y = 0; y < 56; y++) for (int x = 0; x < W; x++) if (flash * 13 > Bayer[(y & 3) * 4 + (x & 3)]) Dot(x, y, (float)(0.5 * flash)); }
            if (flash > 0.3) { int at = Hash((int)(since / 2.3) + 5); Bolt(30 + at % 190, at % 60, (float)flash); }
            Chain(massif, s * 7, 6, Math.Min(1, 0.42 + 0.5 * calm + 0.6 * flash));
            Clouds(run * 0.42, 0, 32, 0.66 - 0.34 * calm, (float)(0.42 - 0.12 * calm + 0.5 * flash));

            if (calm > 0.05) CloudSea(s * 4, 66 - (int)(13 * calm));      // fog in the valley

            // the slope they climb
            Func<double, double> slope = x => 57 + 5 * calm - (x - 128) * (0.11 - 0.05 * calm) + Math.Sin((x + way) * 0.11) * 1.1 + Math.Sin((x + way) * 0.037) * 1.6;
            for (int x = 0; x < W; x++)
            {
                int top = (int)Math.Round(slope(x));
                for (int y = Math.Max(0, top); y < H; y++)
                {
                    double v = Math.Max(0.08, 0.62 - (y - top) * 0.035) * (0.65 + 0.6 * Rough((x + way) * 0.09 + (y - top) * 0.2, 6));
                    ink = v > 0.34 ? Silver : Glow; Set(x, y, (float)(y == top ? 0.95 : ((x + y + (int)way) & 1) == 0 ? v : v * 0.55));
                }
            }
            double a = 186 + 12 * calm, b = a - 64 * size, p = way * 0.29;
            bool there = locked > 0.8;
            for (int i = 0; i < 18; i++) { double x = a - Fraction(way / 11) * 11 - i * 11; ink = Glow; if (x > -4 && x < a) Bone(x, slope(x) + 1.5, x + 3, slope(x) + 1.5, 2, 0.10f); }
            ink = Silver;
            for (int i = 0; i <= 44; i++) { double k = i / 44.0; Dot((int)(b + (a - b) * k), (int)(slope(b) - 12 * size + (slope(a) - slope(b)) * k + Math.Sin(k * Math.PI) * (4 + Math.Sin(p))), 0.8f); }
            if (calm < 0.9) HeadLamp(a + 8 * size, slope(a) - 22 * size, -0.06, (int)(64 * (1 - calm)));
            Walker(b, slope(b) + 1 - (there ? Math.Abs(Math.Sin(s * 9 + 1)) * 3 : 0), size * 0.94, there ? 0.2 : p + 1.3, there ? 0 : 0.40 * (1 - 0.6 * calm), there ? 1 : 0, 0, 0, there ? 0 : -0.1);
            if (there) { Pennon(a + 9, slope(a + 9) + 1, 19, s, Ease((locked - 0.85) / 0.3)); Burst(a + 9, slope(a + 9), (locked - 0.8) / 0.5, 14, 40, 5); }
            Walker(a, slope(a) + 1 - (there ? Math.Abs(Math.Sin(s * 9)) * 3 : 0), size, there ? 0.2 : p, there ? 0 : 0.42 * (1 - 0.6 * calm), there ? 1 : 0, 0, 0, there ? 0 : -0.1);

            Flakes(run, tuneSum[2], 70 + (int)(130 * (1 - calm)), 8 * rage, 0.9f);
            for (int g = 0; g < 3 && rage > 0.1; g++)                 // gusts of drifting snow
            {
                double x0 = W + 60 - Fraction(run / 420 + g / 3.0) * 420;
                ink = Silver;
                for (int i = 0; i < 90; i++) for (int j = 0; j < 3; j++) { int x = (int)x0 + i; if (((x + j) & 1) == 0) Dot(x, (int)(slope(x) - 3 - g * 7 - j * 2 + Math.Sin(i * 0.1 + s * 5) * 2), (float)(0.5 * rage * Math.Sin(i / 90.0 * Math.PI))); }
            }
            if (f.TuneWay < 0) Reverse();
            bool back = f.TuneWay < 0;

            if (s < 1.0 && f.TuneFrom.Length > 0)                     // the old name is blown away, dot by dot
            {
                var m = Wordmark(f.TuneFrom, NameWide, 27);
                int x0 = 128 - m.W / 2, y0 = 27 - m.H / 2;
                if (s < 0.5) Sign(m, x0, y0, 1 - Ease((s - 0.05) / 0.4), -99);
                for (int i = 0; i < m.Dots.Length; i++)
                {
                    int d = m.Dots[i]; double x = x0 + d % m.W, y = y0 + d / m.W, off = (back ? x : W - x) / W, k = s - 0.06 - 0.32 * off - 0.10 * Part(i);
                    if (k < 0) { ink = Silver; Dot((int)x, (int)y, m.V[d]); continue; }
                    if (k > 0.55) continue;
                    double far = 60 * k + 760 * k * k; x += back ? far : -far; y += Math.Sin(k * 9 + Part(i * 3) * 6) * 26 * k - 14 * k;
                    ink = Part(i * 7) > 0.8 ? Glow : Silver;
                    float v = (float)(1 - k / 0.55); Dot((int)x, (int)y, v); Dot((int)x + (back ? -1 : 1), (int)y, v * 0.6f);
                }
            }
            if (locked >= 0)                                          // and the flakes of the last gust stay where they belong
            {
                var m = Wordmark(f.TuneTo, NameWide, 27);
                int x0 = 128 - m.W / 2, y0 = 26 - m.H / 2;
                if (locked > 0.95) { Sign(m, x0, y0, 1, back ? W + 30 - (locked - 0.95) * 480 : (locked - 0.95) * 480 - 30); return; }
                const int P = Letters.Pad; double dark = Ease((locked - 0.12) / 0.5);
                for (int j = 0; j < m.H + 2 * P; j++) for (int i = 0; i < m.W + 2 * P; i++)
                { int x = x0 + i - P, y = y0 + j - P; if (m.Air[j * (m.W + 2 * P) + i] && x >= 0 && x < W && y >= 0 && y < H) draw[y * W + x] *= (float)(1 - dark); }
                ink = Silver;
                for (int i = 0; i < m.Dots.Length; i++)
                {
                    int d = m.Dots[i]; double x = x0 + d % m.W, y = y0 + d / m.W, off = (back ? W - x : x) / W, k = (locked - 0.04 - 0.34 * off - 0.10 * Part(i)) / 0.42;
                    if (k <= 0) continue;
                    if (k >= 1) { Dot((int)x, (int)y, (float)Math.Min(1, m.V[d] + Math.Max(0, 1 - (k - 1) * 2.5))); continue; }
                    double rest = (1 - k) * (1 - k); x += (back ? -1 : 1) * rest * 210; y += Math.Sin(k * 7 + Part(i * 3) * 6) * 16 * (1 - k) - 12 * rest;
                    Dot((int)x, (int)y, (float)(0.4 + 0.6 * k)); Dot((int)x + (back ? -1 : 1), (int)y, (float)(0.4 * (1 - k)));
                }
            }
            else TuneFoot(f.TuneTo, 0.9 * Ease((wait - 0.5) / 0.4));
        }

        // ---------- 2: behind the eagle through the valleys; beyond the clouds it uncovers the new name in front of the sun ----------
        void TuneEagle(Frame f, double wait, double locked)
        {
            const double cut = 0.28;                                  // here we break through the clouds
            double s = wait + Math.Max(0, locked), side = f.TuneWay;
            if (locked < cut)
            {
                double haste = Ease(locked / cut);
                tuneSum[0] += f.Delta * (2.0 + 2.6 * Math.Exp(-s * 2.2) + 2.5 * haste);
                double q0 = tuneSum[0] + 1.5;
                Func<double, double> far = q => 100 + 20 * Math.Sin(q * 0.31 + 2) + 24 * Math.Sin(q * 0.9);
                Func<double, double> px = q => World.Top + Math.Cos(1.1 + q * 0.17) * far(q), py = q => World.Top + Math.Sin(1.1 + q * 0.17) * far(q);
                Func<double, double> turn = q => Math.Atan2(py(q + 0.6) - py(q), px(q + 0.6) - px(q));
                camX = px(q0); camY = py(q0);
                double floor = 0; for (int i = 0; i < 12; i++) floor += Ground(px(q0 + i * 0.12 - 0.4), py(q0 + i * 0.12 - 0.4)) / 12;
                camH = Math.Max(floor, Ground(camX, camY)) + 19 + 10 * haste; camYaw = turn(q0);
                double bend = Math.Atan2(Math.Sin(turn(q0 + 0.5) - turn(q0)), Math.Cos(turn(q0 + 0.5) - turn(q0))), bank = Math.Max(-0.6, Math.Min(0.6, bend * 2.6)) * side;
                camRow = 23 + Math.Sin(s * 5) * 1.2 + 12 * haste;
                Heaven(s, 1.1 + q0 * 0.17 + 2.2, 0.09, 0.9, 0.2f);
                Clouds(camYaw * 150 + s * 20, 1, 28, 0.5, 0.45f);
                Land(s * 2, 1, 34, 0);
                SpeedLines(128, 25, s, 1.9, 34, 0.4f);
                if (side < 0) Reverse();
                double hit = s / 0.62;                                // it flies right through the old name
                if (hit < 1 && f.TuneFrom.Length > 0) Grow(Wordmark(f.TuneFrom, NameWide, 27), 128, 30 - 6 * hit * hit, 1 + 6 * hit * hit * hit, 1 - Ease((hit - 0.45) / 0.55));
                double come = Ease(s / 0.6), up = haste * 26, flap = s % 2.2 < 1.3 || haste > 0 ? Math.Sin(s * 13) * 0.5 : 0.10;
                EagleWide(128 + bank * 46 + side * 70 * (1 - come), 40 + Math.Sin(s * 3.4) * 2 - 34 * (1 - come) - up, 2.1 - 1.1 * come - 0.35 * haste, bank - side * 0.5 * (1 - come), flap, false);
                Flakes(s * 200, s * 20, 40, 2, 0.5f);
                Mist(haste, s);
                if (locked < 0) TuneFoot(f.TuneTo, 0.9 * Ease((wait - 0.6) / 0.4));
                return;
            }
            double t = locked - cut;
            Dusk(64, 0, 1);
            Rays(128, 23, 24, s * 3, 0.6f); SunDisc(128, 23, 22 + Kick, 0.92f, Hot);
            Clouds(s * 60, 4, 46, 0.52, 0.5f);
            Chain(range, s * 14, 29, 0.85);
            CloudSea(s * 4, 55);
            var m = Wordmark(f.TuneTo, NameWide, 27);
            double ex = -62 + t * 560, beat = Flap(s, 17);
            int x0 = 128 - m.W / 2, y0 = 33 - m.H / 2;
            double shine = t > 0.75 ? (t - 0.75) * 460 - 30 : ex - 14;
            if (side > 0) Sign(m, x0, y0, 1, shine, 0, (int)Math.Max(0, ex)); else Sign(m, x0, y0, 1, W - shine, W - (int)Math.Max(0, ex));
            if (side < 0) Reverse();
            if (ex < W + 70) EagleSide(ex, 33 - Math.Sin(t * 4) * 9, 1.5, beat, false);
            else { double far = t - 0.6; EagleSide(268 - far * 46, 17 - far * 4, 0.42, Flap(s, 12), false); }
            if (side < 0) Reverse();
            Mist(1 - Ease(t / 0.30), s);
        }

        // ---------- 3: the signal becomes a ridge, lamps answer from summit to summit, until the beacon burns ----------
        readonly double[] zapLight = new double[W], zapTrace = new double[W];

        void TuneSummit(Frame f, double wait, double locked)
        {
            bool on = locked >= 0;
            double s = wait + Math.Max(0, locked);
            const int low = 7; const double lit = 0.42;               // when the beacon starts to burn
            if (!on) tuneSum[0] += f.Delta * (52 + 70 * Math.Exp(-s * 3));
            else
            {
                if (tuneSum[2] == 0) { tuneSum[1] = tuneSum[0]; tuneSum[2] = (Math.Floor((tuneSum[0] + 60) / 224) + 1) * 224; }      // the great summit comes next
                double rest = 1 - Math.Min(1, locked / 0.5);
                tuneSum[0] = tuneSum[2] + (tuneSum[1] - tuneSum[2]) * rest * rest * rest;
            }
            double scroll = tuneSum[0], grown = Ease((s - 0.30) / 0.40), still = Ease(locked / 0.5), head = Fraction(Math.Max(0, s - 0.3) * 0.95) * 350 - 30, burn = Math.Max(0, locked - lit);
            for (int x = 0; x < W; x++)
            {
                double behind = head - x, pulse = behind < 0 ? Math.Exp(behind / 5) : Math.Exp(-behind / 42);
                zapLight[x] = Math.Max(0.36 + 0.64 * pulse * (1 - still), Ease((burn * 620 - Math.Abs(x - 74)) / 60)) * grown;
                int top = Crest(massif, scroll, x) + low - 1;
                double level = f.Audio == null ? 0 : f.Audio.Level[(x * 5 / 40) % 32], noise = (Rough(x * 0.35 + Math.Floor(s * 30) * 17, 5) - 0.5) * (9 - 6 * grown) + Math.Sin(x * 0.85 + s * 31) * level * (7 - 3 * grown);
                zapTrace[x] = 33 + (top - 33) * grown - noise * (1 - still) * Ease(s / 0.25);
            }
            Dusk(64, 0, 0.35 + 0.5 * Ease(burn / 0.5)); Stars(s, 40, 60, 0.85f);
            Moon(24, 18, 7, 0.9f);
            ShootingStar((burn - 0.35) / 0.6, 246, 3);
            if (grown > 0.01) Chain(massif, scroll, low, 1, zapLight);

            for (int n = (int)Math.Floor(scroll * 1.7 / 13) - 2; n < (scroll * 1.7 + W) / 13 + 2 && grown > 0.3; n++)      // the wood in front of it
            {
                int h = Hash(n * 11 + 3), x = (int)Math.Floor(n * 13 + h % 9 - scroll * 1.7); if (h % 5 == 0) continue;
                Pine(x, 65, (int)((6 + h / 9 % 8) * grown), 0.55f);
            }

            // every summit has its lamp and answers when the signal passes
            double[] peaks = { 74, 118, 168, 214 };
            for (int n = (int)Math.Floor(scroll / 224) - 1; n <= (int)Math.Floor((scroll + W) / 224); n++)
                foreach (double at in peaks)
                {
                    double x = at + n * 224 - scroll, behind = head - x;
                    if (x < -30 || x > W + 30 || grown < 0.5) continue;
                    int foot = massif.Top[(int)at] + low, tall = at == 74 ? 6 : 5;
                    bool own = on && Math.Abs(x - 74) < 2 && at == 74;
                    double glow = behind > 0 && !on ? Math.Exp(-behind / 60) : 0;
                    ink = Silver; for (int j = 0; j < tall; j++) { int w = (tall - j) / 3; Dot((int)x - w, foot - j, 0.85f); Dot((int)x + w, foot - j, 0.85f); }
                    if (own && burn > 0) glow = 0.7 + 0.3 * Kick;
                    Beacon((int)x, foot - tall, Math.Max(0.25, glow));
                    if (behind > 0 && behind < 110 && !on)
                        for (int r = 0; r < 2; r++)
                        {
                            double far = behind * 0.34 - r * 7; if (far < 2) continue;
                            ink = r == 0 ? Hot : Glow;
                            for (double an = Math.PI * 1.08; an < Math.PI * 1.92; an += 0.5 / far) Dot((int)Math.Round(x + Math.Cos(an) * far * 1.5), (int)Math.Round(foot - tall + Math.Sin(an) * far), (float)(0.9 * (1 - behind / 110)));
                        }
                }

            // the trace, bright where the signal is
            double last = zapTrace[0];
            for (int x = 0; x < W; x++)
            {
                double behind = head - x, v = Math.Max(0.55 - 0.1 * grown, behind < 0 ? Math.Exp(behind / 4) : Math.Exp(-behind / 50)) * (1 - still * 0.4) * (grown > 0 ? 1 : Ease((s - 0.1) / 0.15)), y = zapTrace[x];
                ink = Silver;
                for (int j = (int)Math.Min(last, y); j <= (int)Math.Max(last, y); j++) Dot(x, j, (float)v);
                last = y;
            }
            if (!on && head > 0 && head < W) { ink = Silver; Glare(head, zapTrace[(int)head], 7, 0.9f); Ball(head, zapTrace[(int)head], 1.6, 1f); }
            if (burn > 0)                                             // the rings of the great beacon
                for (int r = 0; r < 4; r++)
                {
                    double far = (burn - r * 0.22) * 210; if (far <= 2 || far > 250) continue;
                    ink = r % 2 == 0 ? Hot : Glow;
                    for (double an = 0; an < Math.PI * 2; an += 0.7 / far) Dot((int)Math.Round(74 + Math.Cos(an) * far), (int)Math.Round(12 + Math.Sin(an) * far * 0.5), (float)(0.9 * (1 - far / 250) * (r == 0 ? 1 : 0.6)));
                }
            if (f.TuneWay < 0) Reverse();

            if (s < 0.42 && f.TuneFrom.Length > 0)                    // the old name falls together into one line
            {
                var old = Wordmark(f.TuneFrom, NameWide, 27);
                double k = Ease((s - 0.06) / 0.34); int x0 = 128 - old.W / 2, frame = (int)(s * 40);
                for (int i = 0; i < old.Dots.Length; i++)
                {
                    int d = old.Dots[i], row = d / old.W; double y = 33 + (row - old.H / 2.0) * (1 - k);
                    ink = Silver; Dot((int)(x0 + d % old.W + (Hash(row * 7 + frame) % 15 - 7) * k * 2.2), (int)Math.Round(y), (float)Math.Min(1, old.V[d] + k));
                }
            }
            if (burn > 0)
            {
                var m = Wordmark(f.TuneTo, NameWide, 27);
                bool small_ = m.W <= 158; double far = burn * 330;
                int x0 = small_ ? Math.Min(244 - m.W, 170 - m.W / 2 + 8) : 128 - m.W / 2, y0 = (small_ ? 30 : 40) - m.H / 2;
                int from = (int)(74 - far), to = (int)(74 + far); double shine = burn < 0.85 ? 74 + far : (burn - 0.85) * 460;
                if (f.TuneWay < 0) { x0 = W - x0 - m.W; from = (int)(W - 74 - far); to = (int)(W - 74 + far); shine = W - shine; }
                Sign(m, x0, y0, 1, shine, from, to);
            }
            if (!on) TuneFoot(f.TuneTo, 0.9 * Ease((wait - 0.5) / 0.4));
        }

        // ---------- 4: from the sign of one station to the next, by cable car ----------
        void Cabin(double x, double y, double tilt, byte colour, double lift)
        {
            const int wide = 36, high = 21;
            ink = Silver; Ball(x - 4, y + 4 * lift - 1, 2, 1f); Ball(x + 4, y - 4 * lift - 1, 2, 1f);
            Bone(x - 4, y + 4 * lift, x + 4, y - 4 * lift, 1.4, 0.8f);
            Bone(x, y, x + tilt * 9, y + 9, 2, 0.75f);
            for (int j = 0; j < high; j++)
            {
                int inset = Inset(j, high, 6), from = (int)Math.Round(x + tilt * (9 + j) - wide / 2.0);
                for (int i = inset; i < wide - inset; i++)
                {
                    double v; bool edge = i == inset || i == wide - inset - 1;
                    if (j == 0) { ink = Silver; v = 0.95; }
                    else if (j >= 4 && j <= 10 && i > 2 && i < wide - 3)
                    {
                        int pane = (i - 3) % 10;
                        if (pane == 9) { ink = colour; v = 0.8; }
                        else { ink = Glow; v = (i + j) % 13 < 2 ? 0.55 : 0.10; if ((i == 8 || i == 18 || i == 17 || i == 27 || i == 28) && j > 6) { ink = Silver; v = j < 9 ? 0.95 : 0.4; } }
                    }
                    else if (j == 13) { ink = Silver; v = 0.9; }
                    else { ink = colour; v = j < 4 ? 1 : j > 17 ? 0.42 : 0.86 - Math.Abs(i - wide * 0.4) * 0.016; }
                    if (edge && j > 0) v *= 0.7;
                    Set(from + i, (int)Math.Round(y) + 9 + j, (float)v);
                }
                if (j > 5 && j < 19) { ink = Silver; Set(from - 2, (int)y + 9 + j, 0.9f); Set(from - 4, (int)y + 9 + j, 0.55f); if (j == 17) { Set(from - 3, (int)y + 9 + j, 0.8f); Set(from - 1, (int)y + 9 + j, 0.8f); } }      // skis on the rack
            }
            ink = Glow;
        }

        // The board of a station: names on falling flaps, snow on top.
        const string FlapSigns = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

        static string[] FlapLines(string name)
        {
            name = Plain(name).ToUpperInvariant();
            int cut = -1;
            for (int i = name.IndexOf(' '); i > 0; i = name.IndexOf(' ', i + 1)) if (cut < 0 || Math.Abs(i * 2 - name.Length) < Math.Abs(cut * 2 - name.Length)) cut = i;
            if (name.Length <= (cut < 0 ? 17 : 15)) return new[] { name };
            if (cut < 0) cut = 17;
            string first = name.Substring(0, cut).Trim(), rest = name.Substring(cut).Trim();
            return new[] { first.Length > 17 ? first.Substring(0, 16) + "." : first, rest.Length > 17 ? rest.Substring(0, 16) + "." : rest };
        }

        // wide and half: the size of one sign; p = how far the upper half has fallen
        void Flap(int x, int wide, int middle, int half, char old, char next, double p, double sweep)
        {
            int size = (int)Math.Min(wide * 1.12, half * 1.55);
            Mask a = Text(old.ToString(), size, true), b = Text(next.ToString(), size, true);
            for (int j = -half; j < half; j++)
            {
                bool moving = false, first; double from = j;
                if (j < 0) { first = p < 0.5 && -j <= half * (1 - 2 * p); if (first) { from = j / (1 - 2 * p); moving = p > 0; } }
                else { first = !(p >= 0.5 && j < half * (2 * p - 1)); if (!first) { from = j / (2 * p - 1); moving = p < 1; } }
                var m = first ? a : b;
                int row = (int)Math.Floor(from + size * 0.62), edge = j == -half || j == half - 1 ? 1 : 0, at = x + (wide - m.W + 2) / 2;
                ink = Glow; Rect(x + edge, middle + j, wide - 1 - 2 * edge, 1, j == 0 ? 0.02f : moving ? 0.36f : j < 0 ? 0.20f : 0.12f);
                ink = Silver;
                float v = 0.42f + 0.58f * Shine(Math.Max(0, Math.Min(1, (from + size * 0.36) / (size * 0.72))));
                if (row >= 0 && row < m.H) for (int i = 0; i < m.W; i++) if (m.Bits[row * m.W + i] && at + i >= x && at + i < x + wide) Set(at + i, middle + j, (float)Math.Min(1, (j == 0 ? 0.5 : moving ? 0.8 : 1) * (v + 0.9 * Math.Max(0, 1 - Math.Abs(at + i - sweep + j * 0.5) / 9))));
            }
        }

        // age: how long the signs have been turning; they go from the old name to the next one.
        void Board(double mid, double top, string name, string next, double age, int way, double t, double sweep)
        {
            string[] from = FlapLines(name), to = FlapLines(next);
            int rows = Math.Max(from.Length, to.Length), columns = 8;
            foreach (var line in from) columns = Math.Max(columns, line.Length);
            foreach (var line in to) columns = Math.Max(columns, line.Length);
            int pitch = Math.Min(19, 196 / columns), half = rows == 2 ? 8 : 12, wide = pitch * columns + 9, high = rows * (2 * half + 1) + 7, x0 = (int)Math.Round(mid - wide / 2.0), y0 = (int)Math.Round(top + 2 + (40 - high) / 2.0);
            if (x0 > W || x0 + wide < 0 || y0 > H + 4) return;
            ink = Glow; Rect(x0 + 10, y0 + high, 3, 30, 0.45f); Rect(x0 + wide - 13, y0 + high, 3, 30, 0.28f);      // posts
            ink = Silver; Rect(x0 + 10, y0 + high, 1, 30, 0.8f); Rect(x0 + wide - 13, y0 + high, 1, 30, 0.5f);
            Pill(x0, y0, wide, high, 4, 0.55f); Pill(x0 + 1, y0 + 1, wide - 2, high - 2, 3, 0.02f); RoundFrame(x0, y0, wide, high, 4, 0.95f);
            for (int i = 0; i < wide - 4; i++)                       // snow lies on it, ice hangs from it
            {
                int deep = 1 + (int)(Rough(i * 0.16 + wide, 12) * 4); Rect(x0 + 2 + i, y0 - deep + 1, 1, deep, 1f);
                int ice = Hash(i / 3 + wide) % 5 == 0 ? Hash(i / 3 + 9) % 5 + 2 - Math.Abs(i % 3 - 1) * 3 : 0; if (ice > 0) Rect(x0 + 2 + i, y0 + high, 1, ice, 0.8f);
            }
            ink = Hot; for (int q = 0; q < 2; q++) { int lx = q == 0 ? x0 + 2 : x0 + wide - 4; float v = age > 0.9 || (int)(t * 5) % 2 == q ? 1f : 0.25f; Rect(lx, y0 + 2, 2, 2, v); Rect(lx, y0 + high - 4, 2, 2, v); }
            for (int row = 0; row < rows; row++)
                for (int k = 0; k < columns; k++)
                {
                    char old = FlapAt(from, rows, row, k, columns), last = FlapAt(to, rows, row, k, columns);
                    double order = (way > 0 ? k : columns - 1 - k) / (double)columns, at = Math.Max(0, Math.Min(5, (age - order * 0.34 - row * 0.08) * 15));
                    int step = (int)at, seed = k * 131 + row * 3571; if (old == ' ' && last == ' ') step = 5;
                    Func<int, char> sign = n => n <= 0 ? old : n >= 5 ? last : FlapSigns[Hash(seed + n) % FlapSigns.Length];
                    Flap(x0 + 5 + k * pitch, pitch, y0 + 4 + half + row * (2 * half + 1), half, sign(step), sign(step + 1), step >= 5 ? 0 : at - step, sweep);
                }
            ink = Glow;
        }

        static char FlapAt(string[] lines, int rows, int row, int column, int columns)
        {
            if (lines.Length < rows && row > 0) return ' ';
            int i = column - (columns - lines[row].Length) / 2;
            return i < 0 || i >= lines[row].Length ? ' ' : lines[row][i];
        }

        void TuneCable(Frame f, double wait, double locked)
        {
            bool on = locked >= 0, back = f.TuneWay < 0;
            double s = wait + Math.Max(0, locked), rest = 1 - Math.Min(1, locked / 0.72);
            const double rise = 0.14;
            if (!on) tuneSum[0] += f.Delta * 215 * Ease((s + 0.08) / 0.55);
            else
            {
                if (tuneSum[2] == 0) { tuneSum[1] = tuneSum[0]; tuneSum[2] = tuneSum[0] + 290; }
                tuneSum[0] = tuneSum[2] + (tuneSum[1] - tuneSum[2]) * rest * rest;
            }
            double d = tuneSum[0], left = on ? tuneSum[2] - d : 9999, ride = Ease(s / 0.7) * (on ? 1 - Ease(locked / 0.72) : 1), cab = 24 + 74 * ride;
            Func<double, double> cable = x => 19 - (x - 64) * rise;

            Dusk(64, 0, 1); Stars(s, 24, 24, 0.5f);
            double sunX = 214 - 64 * Ease(locked / 0.8), sunY = 20 - 7 * Ease(locked / 0.8);      // at the summit it stands right behind the board
            Rays(sunX, sunY, 14, s * 3, 0.6f); SunDisc(sunX, sunY, 13 + Kick * 1.5, 0.95f, Hot);
            Clouds(d * 0.25, 2, 30, 0.5, 0.4f);
            Chain(massif, d * 0.16, 10 + (int)Math.Min(8, d * 0.01), 0.8);
            Chain(range, d * 0.30, 25 + (int)Math.Min(6, d * 0.01), 0.7);
            CloudSea(d * 0.06, 58);
            // the other cabin comes down
            double other = 330 - (d * 1.9 + 120) % 900;
            ink = Glow; for (int x = 0; x < W; x++) Dot(x, (int)Math.Round(cable(x) - 7), 0.42f);
            if (other > -30 && other < W + 30) { double y = cable(other) - 7; ink = Silver; Line(other, y, other, y + 4, 0.7f); Pill((int)other - 8, (int)y + 4, 17, 9, 3, 0.75f); ink = Glow; Rect((int)other - 6, (int)y + 6, 13, 3, 0.12f); ink = Glow; Rect((int)other - 8, (int)y + 10, 17, 2, 0.9f); }

            // snow and firs under the cable
            Func<double, double> ground = x => cable(x) + 39 + (Rough((x + d) * 0.028, 41) - 0.5) * 11 + Math.Sin((x + d) * 0.12) * 0.8;
            for (int n = (int)Math.Floor(d / 17) - 1; n < (d + W) / 17 + 1; n++) { int h = Hash(n * 13 + 3); double x = n * 17 + h % 11 - d; if (h % 4 > 0) Pine((int)x, (int)ground(x) + 1, 7 + h / 16 % 8, 0.62f); }
            for (int x = 0; x < W; x++)
            {
                int top = (int)Math.Round(ground(x));
                for (int y = Math.Max(0, top); y < H; y++)
                {
                    double v = Math.Max(0.07, 0.60 - (y - top) * 0.045) * (0.6 + 0.7 * Rough((x + d) * 0.11 + (y - top) * 0.22, 6));
                    ink = v > 0.34 ? Silver : Glow; Set(x, y, (float)(y == top ? 0.95 : ((x + y + (int)d) & 1) == 0 ? v : v * 0.5));
                }
            }
            double shake = 0;
            for (int n = (int)Math.Floor(d / 210); n <= (int)Math.Floor((d + W + 40) / 210); n++)      // the towers
            {
                double x = n * 210 + 175 - d; if (on && n * 210 + 175 > tuneSum[2] - 10) continue;
                double y = cable(x), foot = ground(x) + 3;
                double near = Math.Abs(x - cab); if (near < 40) shake = Math.Sin((cab - x) * 0.35) * (1 - near / 40) * 0.16;
                ink = Silver; Line(x - 2, y - 3, x - 6, foot, 0.8f); Line(x + 2, y - 3, x + 6, foot, 0.5f);
                for (int j = 0; j < 5; j++) { double q = j / 5.0; Line(x - 2 - 4 * q, y - 3 + (foot - y) * q, x + 2 + 4 * q, y - 3 + (foot - y) * (q + 0.2), 0.45f); }
                Bone(x - 10, y - 8 + 10 * rise, x + 10, y - 8 - 10 * rise, 2, 0.9f); for (int q = -1; q <= 1; q += 2) Ball(x + q * 8, y - 2 - q * 8 * rise, 1.6, 1f);
                Beacon((int)x, (int)y - 11, 0.5 + 0.5 * Kick);
            }
            ink = Silver; for (int x = 0; x < W; x++) Dot(x, (int)Math.Round(cable(x)), 0.85f);

            // the platforms of the two stations
            for (int q = 0; q < 2; q++)
            {
                double at = q == 0 ? -d : left; if (at < -300 || at > W) continue;
                double lift = -at * rise; int y = (int)Math.Round(54 + lift);
                for (int x = (int)Math.Max(0, at + 42); x < Math.Min(W, at + 290); x++)
                {
                    Rect(x, y, 1, H - y, 0.03f);
                    ink = Silver; Set(x, y, 1f); Set(x, y + 1, 0.55f); ink = ((x - (int)at) / 5 & 1) == 0 ? Hot : Silver; Set(x, y + 3, 0.8f); Set(x, y + 4, 0.45f);
                    ink = Glow; if (((x + y) & 1) == 0) for (int j = y + 6; j < H; j += 2) Set(x, j, 0.12f);
                }
            }
            double swing = Math.Sin(s * 3.1) * 0.05 + Sway * 0.05 + shake - 0.10 * Ease(s / 0.3) * (1 - Ease((s - 0.3) / 0.5)) + (on ? Math.Sin(locked * 9) * 0.16 * Ease((locked - 0.3) / 0.3) * Math.Exp(-Math.Max(0, locked - 0.5) * 3) : 0);
            if (back) Reverse();
            if (s < 1.2) { double x = 151 - d; Board(back ? W - x : x, 8 + d * rise, f.TuneFrom.Length > 0 ? f.TuneFrom : "PEAK", "", s - 0.22, f.TuneWay, s, -99); }
            if (on) { double x = 151 + left; Board(back ? W - x : x, 8 - left * rise, "", f.TuneTo, locked - 0.30, f.TuneWay, s, back ? W + 40 - (locked - 0.95) * 420 : (locked - 0.95) * 420 - 40); }
            if (back) Reverse();
            Cabin(cab, cable(cab), swing, Hot, rise);
            Flakes(d * 0.8, s * 26, 60, 3 * ride, 0.7f);
            if (back) Reverse();
            if (ride > 0.15 || on)                                    // how high we are; PEAK itself is 4800 metres high
            {
                double high = 1200 + 3000 * (1 - Math.Exp(-d / 1100)); if (on) high += (4800 - high) * Ease(locked / 0.7);
                double show = Ease((s - 0.45) / 0.3) * (on ? 1 - Ease((locked - 0.35) / 0.3) : 1);
                if (show > 0.1)
                {
                    var m = Pixel(((int)(high / 10) * 10 + " M").Replace('0', 'O')); int x = (int)(back ? W - cab - 26 - m.W : cab + 26), y = (int)cable(cab) + 17;
                    Clear(m, x, y); ink = Silver; Blit(m, x, y, (float)show, 0, W);
                }
            }
            if (!on) TuneFoot(f.TuneTo, 0.9 * Ease((wait - 0.5) / 0.4));
        }

        // ---------- 5: no reception in the tunnel; on the other side of the mountain the new station is waiting ----------
        float[] zapDraw; byte[] zapTone;

        void TunePass(Frame f, double wait, double locked)
        {
            const double enter = 0.72, cut = 0.34;
            double s = wait + Math.Max(0, locked);
            bool back = f.TuneWay < 0;
            if (locked < cut)
            {
                double k = s / enter, z = 1 + 17 * k * k * k;
                if (k < 1)                                            // the mountain in front of us, with its small dark gate
                {
                    Dusk(40, 0, 0.8); Stars(s, 30, 40, 0.8f); Moon(40, 14, 8, 0.95f);
                    Clouds(s * 40, 2, 26, 0.5, 0.35f);
                    Place(middle, 0, -10, 0.95, 99, 1);
                    for (int y = 37; y < H; y++)
                    {
                        double near = (y - 36.0) / (H - 36), half = 7 + near * 116;
                        for (int x = 0; x < W; x++)
                        {
                            double off = Math.Abs(x - 128) / half;
                            if (off > 1) { ink = Rough(x * 0.2 + y, 5) > 0.5 ? Silver : Glow; Set(x, y, (float)((0.10 + 0.25 * near) * (0.5 + Rough(x * 0.13 + y * 0.7, 9)))); }
                            else { ink = Silver; Set(x, y, off > 0.93 ? 0.85f : off < 0.03 + 0.02 * near && Fraction(1 / (near + 0.12) + s * 6) < 0.5 ? 0.9f : 0.05f + 0.07f * (float)Math.Max(0, 1 - off)); }
                        }
                    }
                    for (double an = Math.PI; an <= Math.PI * 2; an += 0.06) { ink = Silver; double x = 128 + Math.Cos(an) * 10.5, y = 33 + Math.Sin(an) * 10; Rect((int)Math.Round(x), (int)Math.Round(y), 1, 1, 0.95f); }
                    ink = Silver; Rect(117, 33, 1, 5, 0.9f); Rect(138, 33, 1, 5, 0.9f);
                    ink = Hot; Rect(114, 30, 2, 2, 1f); Rect(140, 30, 2, 2, 1f);
                    if (zapDraw == null) { zapDraw = new float[W * H]; zapTone = new byte[W * H]; }
                    Array.Copy(draw, zapDraw, draw.Length); Array.Copy(tone, zapTone, tone.Length);
                    Array.Clear(draw, 0, draw.Length);
                }
                ink = Glow;
                tuneSum[0] += f.Delta;
                Tunnel(f.Audio, s * 1.6, f.Delta * (float)(2.6 + 2.5 * Ease(locked / cut)));
                SpeedLines(128, 30, s, 2.2, 30, 0.4f);
                if (k < 1)
                    for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                    {
                        double u = 128 + (x - 128) / z, v = 35 + (y - 35) / z, a = (u - 128) / 10, b = (v - 33) / 9.5;
                        if (v < 38 && (b < 0 ? a * a + b * b < 1 : Math.Abs(a) < 1)) continue;
                        int i = (int)Math.Min(H - 1, Math.Max(0, v)) * W + (int)Math.Min(W - 1, Math.Max(0, u));
                        draw[y * W + x] = zapDraw[i]; tone[y * W + x] = zapTone[i]; tint[y * W + x] = 0;
                    }
                if (locked >= 0)                                      // light at the end: the gate opens in front of the car
                {
                    double q = locked / cut, w = 3 + 150 * q * q * q, up = 2 + 44 * q * q * q, floor = 33 + 34 * q * q * q; ink = Silver;
                    for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                    {
                        double a = Math.Abs(x - 128) / w, b = (y - 31) / up, r = b < 0 ? Math.Sqrt(a * a + b * b) : a; if (y > floor) r += (y - floor) / 5;
                        if (r < 1) Set(x, y, 0.72f); else { double glow = (1 - (r - 1) / 1.3) * (0.35 + q * 0.65); if (glow * 16 > Bayer[(y & 3) * 4 + (x & 3)]) Dot(x, y, (float)(0.15 + 0.5 * glow)); }
                    }
                }
                CarBehind(128 + (int)Math.Round(Math.Sin(s * 1.9) * 11), 37 + (Kick > 0.5f ? 1 : 0), locked >= 0);
                if (back) Reverse();
                if (k < 1 && f.TuneFrom.Length > 0)                   // the old name stays outside, on the sign over the road
                {
                    var m = Wordmark(f.TuneFrom, 150, 15);
                    double wide = (m.W / 2 + 6) * z, high = (m.H / 2 + 4) * z, mid = 35 - 16 * z; int x0 = (int)(128 - wide), y0 = (int)(mid - high), w = (int)(wide * 2), h = (int)(high * 2);
                    if (mid + high > 0)
                    {
                        ink = Silver; foreach (double post in new[] { -0.8, 0.8 }) Bone(128 + post * wide, mid + high, 128 + post * wide, Math.Min(H + 4, 38 + 3 * z), Math.Max(1, 1.6 * z), 0.5f);
                        ink = Glow; Pill(x0, y0, w, h, (int)(3 * z), 0.16f); ink = Silver; for (int i = 0; i < Math.Max(1, z * 0.8); i++) RoundFrame(x0 + i, y0 + i, w - 2 * i, h - 2 * i, (int)(3 * z), 0.85f);
                        Grow(m, 128, mid, z, 1);
                    }
                }
                if (locked < 0 && wait > 0.5) TuneFoot(f.TuneTo, 0.9 * Ease((wait - 0.7) / 0.4));
                return;
            }
            double t = locked - cut, go = 1 - Math.Pow(1 - Math.Min(1, t / 0.95), 3), car = -44 + 116 * go;
            Stars(s * 2, 40, 60, 0.9f); ShootingStar((t - 0.7) / 0.5, 236, 4);
            Northern(f.Audio, s, 1);
            Chain(middle, 96 + t * 4, 2, 0.75);
            for (int i = 0; i < 190; i++)                             // the town in the valley plays it already
            {
                int h = Hash(i * 7 + 5), x = 112 + h % 144, y = 53 + (int)(h / 144 % 100 / 100.0 * 10);
                ink = i % 7 == 0 ? Hot : i % 3 == 0 ? Silver : Glow; Set(x, y, 0.35f + 0.4f * (float)Math.Abs(Math.Sin(s * 0.8 + i)) + (i % 5 == Count % 5 ? 0.3f * Kick : 0));
            }
            for (int x = 0; x < 160; x++)
            {
                int top = (int)(55 + Math.Pow(Math.Max(0, x - 112) / 46.0, 2.2) * 10 + (Rough(x * 0.2, 3) - 0.5) * 1.6);
                for (int y = top; y < H; y++) { ink = y == top ? Silver : Glow; Set(x, y, y == top ? 0.9f : 0.03f + 0.10f * (float)Rough(x * 0.2 + y * 0.4, 5)); }
            }
            for (int x = 0; x < 23; x++) for (int y = 36; y < 55; y++) { ink = Glow; Set(x, y, ((x + y) & 1) == 0 ? 0.015f * x : 0); }      // the dark inside
            Coupe((int)Math.Round(car), 46 - (Kick > 0.45f ? 1 : 0), car * 0.22);
            ink = Silver;                                             // snow from the tyres
            for (int i = 0; i < 60 && go < 0.99; i++) { int h = Hash(i * 7 + 2); double q = Fraction(h % 71 / 71.0 + s * 4.5); Dot((int)(car - 18 - q * 50 * (1 - go)), (int)(56 - Math.Sin(q * 3) * (2 + h % 7)), (float)(0.8 * (1 - q) * (1 - go))); }
            for (int x = 0; x < 34; x++)                              // the rock it came out of
            {
                int top = (int)(13 + x * 0.75 + (Rough(x * 0.3, 13) - 0.5) * 9), foot = x < 24 ? 36 : 36 + (x - 24) * 2;
                for (int y = Math.Max(0, top); y < foot; y++) { double v = 0.75 - (y - top) * 0.04 - 0.5 * Rough(x * 0.25 + y * 0.3, 9); ink = y < top + 5 && v > 0.3 ? Silver : Glow; Set(x, y, (float)(y == top ? 0.9 : Math.Max(0.07, ((x + y) & 1) == 0 ? v : v * 0.5))); }
                if (x < 25) { ink = Silver; Set(x, 36, 0.95f); Set(x, 37, 0.5f); }
            }
            ink = Silver; Rect(23, 36, 2, 20, 0.9f); ink = Hot; Rect(20, 39, 2, 2, 1f);
            Pennon(106, 56, 17, s, 1);
            if (back) Reverse();
            var m2 = Wordmark(f.TuneTo, NameWide, 27);
            int mx = 128 - m2.W / 2, my = 26 - m2.H / 2; if (m2.W < 170) mx = back ? 100 - m2.W / 2 : 156 - m2.W / 2;
            double beam = t < 0.8 ? -40 + t * 420 : (t - 0.8) * 420 - 30;      // the head lamps find it
            Sign(m2, mx, my, Ease((t - 0.10) / 0.35), back ? W - beam : beam);
            double white2 = 1 - Ease(t / 0.28);
            if (white2 > 0) { ink = Silver; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if (white2 * 17 > Bayer[(y & 3) * 4 + (x & 3)]) Dot(x, y, (float)(0.15 + 0.5 * white2)); }
        }

        // ---------- 6: along the dial; every station is a hill of light, and the one we look for is a real mountain ----------
        void TuneBand(Frame f, double wait, double locked)
        {
            bool on = locked >= 0, back = f.TuneWay < 0;
            const int dial = 51, lift = -4;
            double s = wait + Math.Max(0, locked), still = Ease(locked / 0.5), rest = 1 - Math.Min(1, locked / 0.55);
            if (!on) tuneSum[0] += f.Delta * (120 + 55 * Math.Sin(wait * 1.7) + 260 * Math.Exp(-wait * 2.5));
            else
            {
                if (tuneSum[2] == 0) { tuneSum[1] = tuneSum[0]; tuneSum[2] = (Math.Floor((tuneSum[0] + 60) / 224) + 1) * 224; }      // the great summit stops under the needle
                tuneSum[0] = tuneSum[2] + (tuneSum[1] - tuneSum[2]) * rest * rest * rest;
            }
            double scroll = tuneSum[0], rock = (locked - 0.38) * 400;
            Dusk(dial, 0, 0.45 + 0.55 * still); Stars(s, 30, 34, (float)(0.3 + 0.5 * still));
            if (locked > 0.46) { double sy = 42 - 22 * Ease((locked - 0.46) / 0.8); Rays(128, sy, 19, s * 3, (float)(0.65 * still)); SunDisc(128, sy, 18 + Kick * 1.5, 0.95f, Hot); }
            int frame = (int)(s * 50);                                // between two stations there is snow in the air
            for (int i = 0; i < 420 * (1 - still); i++) { int h = Hash(i * 17 + frame * 811); ink = h % 5 == 0 ? Silver : Glow; Dot(h % W, 9 + h / 300 % 38, (float)(0.5 * (h / 11 % 100) / 100)); }
            for (int c = 0; c < W / 4; c++)                           // the hills, in bars of light
            {
                int x = c * 4; if (Math.Abs(x + 1 - 128) < rock) continue;
                double level = f.Audio == null ? 0 : f.Audio.Level[c / 2 % Analyzer.Bands], music = 0.62 + 0.55 * level;
                int tall = (int)((dial - Crest(middle, scroll, x + 1) - lift) * (music + (1 - music) * still) * Ease((s + 0.05) / 0.3));
                for (int j = 1; j < tall; j += 2) { bool tip = j + 2 >= tall; ink = tip ? Silver : Glow; Rect(x, dial - j - 1, 3, 1, tip ? 0.95f : 0.26f + 0.5f * j / 44); }
            }
            if (rock > 0) { for (int x = 0; x < W; x++) zapLight[x] = Math.Abs(x - 128) < rock ? 1 : -1; Chain(middle, scroll, lift, 1, zapLight); }

            for (int y = dial; y < H; y++) for (int x = 0; x < W; x++) { ink = Glow; Set(x, y, ((x + y) & 1) == 0 ? (float)(0.26 * (1 - Math.Abs(y - 58) / 9.0)) : 0); }
            ink = Silver; Rect(0, dial, W, 1, 0.8f);
            for (int n = (int)Math.Floor(scroll / 5.6); n <= (scroll + W) / 5.6 + 1; n++)
            {
                bool full = n % 10 == 0;
                ink = full ? Silver : Glow; Rect((int)Math.Round(n * 5.6 - scroll), dial + 1, 1, full ? 5 : n % 5 == 0 ? 4 : 2, full ? 0.95f : 0.65f);
            }
            int needle = 128 + (on ? 0 : (int)Math.Round(Math.Sin(wait * 11) * 1.3));
            ink = Hot;
            for (int y = on && locked > 0.38 ? dial - 3 : 11; y < H; y++)
            {
                Set(needle, y, 1f);
                for (int d = 1; d < 6; d++) if (d == 1 || ((y + d) & 1) == 0) { Dot(needle - d, y, 0.55f - d * 0.09f); Dot(needle + d, y, 0.55f - d * 0.09f); }
            }
            if (on && locked > 0.38) Beacon(128, middle.Top[128] + lift - 1, 0.6 + 0.4 * Kick);
            if (on && locked < 0.9)
                for (int r = 0; r < 2; r++)
                {
                    double far = (locked - r * 0.14) * 230; if (far < 3) continue;
                    ink = r == 0 ? Hot : Glow;
                    for (double an = Math.PI; an < Math.PI * 2; an += 0.6 / far) Dot((int)Math.Round(128 + Math.Cos(an) * far), (int)Math.Round(dial + Math.Sin(an) * far * 0.6), (float)(0.85 * (1 - locked / 0.9)));
                }
            if (back) Reverse();
            for (int n = (int)Math.Floor(scroll / 56) - 1; n <= (scroll + W) / 56 + 1; n++)      // 88 to 108, round and round
            {
                int x = (int)Math.Round(n * 56 - scroll), mhz = (((back ? -n : n) % 20) + 20) % 20 + 88;
                string say = mhz.ToString(); ink = Silver; Tiny(say, (back ? W - 1 - x : x) - say.Length * 2 + 1, dial + 7, 0.9f);
            }

            double gone = Ease(s / 0.4), come = Ease((s - 0.12) / 0.45);
            if (gone < 1 && f.TuneFrom.Length > 0) { var old = Wordmark(f.TuneFrom, NameWide, 27); Sign(old, (int)(128 - old.W / 2 - f.TuneWay * gone * 240), 29 - old.H / 2, 1 - gone * 0.6, -99); }
            var m = Wordmark(f.TuneTo, NameWide, 27);
            int x0 = (int)Math.Round(128 - m.W / 2.0 + f.TuneWay * (1 - come) * 240), y0 = 29 - m.H / 2;
            double torn = on ? 13 * (1 - Ease(locked / 0.4)) : 2.5 + 7 * Math.Pow(Math.Abs(Math.Sin(wait * 1.9)), 3), clear = on ? 1 : 0.62 + 0.2 * Math.Sin(wait * 5);
            if (torn < 0.5) { Sign(m, x0, y0, 1, (locked - 0.45) * 400 - 20); return; }
            int bent = 0;                                             // a weak picture: rows slip, dots are missing
            const int P = Letters.Pad;
            for (int j = 0; j < m.H + 2 * P; j++)
            {
                int h = Hash(j / 3 + frame / 2 * 97);
                if (j % 3 == 0) bent = h % 100 < 45 ? (int)Math.Round((h / 100 % 200 / 100.0 - 1) * torn) : 0;
                double line = clear * (Math.Abs((wait * 26) % 40 - j) < 2 ? 1.6 : 1);
                for (int i = 0; i < m.W + 2 * P; i++)
                {
                    int x = x0 + i - P + bent, y = y0 + j - P, a = i - P, b = j - P;
                    if (x < 0 || x >= W || !m.Air[j * (m.W + 2 * P) + i]) continue;
                    draw[y * W + x] *= 0.15f;
                    if (a >= 0 && b >= 0 && a < m.W && b < m.H && m.V[b * m.W + a] > 0 && Hash(y * 977 + x * 31 + frame) % 100 >= (on ? 4 : 14)) { ink = Silver; Dot(x, y, (float)Math.Min(1, line * (0.25 + 0.75 * m.V[b * m.W + a]))); }
                }
            }
            ink = Glow;
        }
    }
}
