// Cities at night, part two: Paris, London and Berlin. The tools are in Cities.cs.
using System;

namespace RetroDeck
{
    public partial class Oel
    {
        // ---------- Paris ----------
        void Paris(Analyzer a, double t, double cam)
        {
            const int water = 52;
            Func<double, int> at = p => (int)Math.Round(p - cam);
            Stars(t, 24, 44, 0.7f);
            Moon((int)(232 - cam * 0.08), 10, 7, 0.85f);
            int hx = (int)(60 - cam * 0.85);                          // the hill of Montmartre
            for (int x = 0; x < W; x++)
            {
                int top = (int)(46 - 15 * Math.Exp(-Math.Pow((x - hx) / 34.0, 2)));
                for (int y = top; y < water; y++)
                {
                    int h = Hash((x + (int)(cam * 0.85)) * 11 + y * 57);
                    Set(x, y, y == top ? 0.25f : h % 9 == 0 ? 0.40f : h % 13 == Count % 13 ? 0.08f + 0.4f * Kick : 0.03f);
                }
            }
            SacreCoeur(hx, 33);
            Mansards(cam, water);
            Windmill(at(118), water - 12);
            Eiffel(at(192), water - 1, t, a);
            Triomphe(at(286), water);
            Pont(at, water, t);
            Mirror(water, t, 0.6f);
            int bx = (int)(t * 8 % 350) - 62, by = water + 6;         // a river boat full of light
            ink = Silver;
            Polygon(new double[] { bx, bx + 58, bx + 52, bx + 4 }, new double[] { by, by, by + 4, by + 4 }, 0.22f); Rect(bx, by, 58, 1, 0.95f);
            Rect(bx + 5, by - 5, 44, 1, 0.8f);
            for (int i = 0; i < 22; i++) { ink = i % 5 == 0 ? Silver : Glow; Rect(bx + 5 + i * 2, by - 4, 1, 4, 0.3f + 0.7f * a.Level[i + 4]); }
            Wake(bx - 2, by + 3, -2, 12);
            ink = Glow;
        }

        void SacreCoeur(int cx, int foot)
        {
            ink = Silver;
            foreach (int side in new[] { -11, 11 }) { Wall(cx + side - 3, foot - 9, 7, 9, 0.6, 0.8); Dome(cx + side, foot - 9, 3, 6, 1.0); Set(cx + side, foot - 16, 0.8f); }
            Wall(cx - 5, foot - 13, 11, 13, 0.6, 0.85);
            Dome(cx, foot - 13, 5.4, 11, 1.1); Rect(cx - 1, foot - 26, 2, 2, 0.9f); Rect(cx, foot - 29, 1, 3, 0.8f);
            Wall(cx - 14, foot - 4, 29, 7, 0.65, 0.5);
            for (int i = -4; i <= 4; i += 4) Rect(cx + i - 1, foot - 2, 2, 4, 0.08f);
            ink = Glow; for (int i = -4; i <= 4; i += 2) Rect(cx + i, foot - 12, 1, 3, 0.4f + 0.6f * Kick);
        }

        void Mansards(double cam, int ground)
        {
            int first = (int)Math.Floor(cam / 23);
            for (int k = first; k <= first + W / 23 + 1; k++)
            {
                int h = Hash(k * 19 + 77), x = (int)Math.Floor(k * 23 - cam), tall = 8 + h % 4, y = ground - tall;
                Rect(x, y, 23, tall, 0f);
                ink = Silver;
                for (int j = 0; j < 4; j++) Rect(x + 3 - j * 3 / 4, y - 4 + j, 17 + j * 6 / 4, 1, 0.20f);
                Rect(x + 3, y - 4, 17, 1, 0.5f); Rect(x, y, 23, 1, 0.55f); Rect(x, y, 1, tall, 0.3f);
                Rect(x + 5 + h % 9, y - 7, 3, 3, 0.35f);
                ink = Glow;
                for (int wx = 3; wx < 21; wx += 4)
                {
                    float now = Hash(k * 5 + wx) % 5 == Count % 5 ? 0.6f * Kick : 0;
                    for (int wy = y + 2; wy < ground - 2; wy += 4) Rect(x + wx, wy, 2, 2, (Hash(k * 31 + wx * 3 + wy) % 2 == 0 ? 0.5f : 0.16f) + now);
                }
            }
        }

        void Windmill(int cx, int foot)
        {
            ink = Hot;
            for (int j = 0; j < 15; j++) { int w = 6 - j / 5; Rect(cx - w, foot - j, w * 2 + 1, 1, 0.42f); Set(cx - w, foot - j, 0.95f); Set(cx + w, foot - j, 0.6f); }
            for (int j = 0; j < 5; j++) Rect(cx - 4 + j, foot - 15 - j, 9 - j * 2, 1, 0.85f);
            ink = Glow; Rect(cx - 1, foot - 4, 3, 5, 0.9f); Rect(cx - 1, foot - 11, 2, 2, 0.9f);
            int hy = foot - 15;
            for (int s = 0; s < 4; s++)
            {
                double w = Dance * 0.7 + s * Math.PI / 2, c = Math.Cos(w), n = Math.Sin(w);
                ink = Silver; Line(cx, hy, cx + c * 15, hy + n * 15, 0.95f);
                ink = Hot;
                for (int i = 4; i <= 15; i++) for (int q = 1; q <= 3; q++) if (q == 3 || i % 3 == 0) Dot((int)Math.Round(cx + c * i - n * q), (int)Math.Round(hy + n * i + c * q), 0.75f);
            }
            ink = Silver; Rect(cx - 1, hy - 1, 3, 3, 1f);
            ink = Glow;
        }

        void Eiffel(int cx, int foot, double t, Analyzer a)
        {
            double turn = t * 0.8, reach = Math.Cos(turn);            // the light on top sweeps over the roofs
            ink = Silver;
            for (int side = -1; side <= 1; side += 2)
                for (int i = 4; i < 130; i++)
                {
                    double x = cx + side * reach * i, thick = 0.5 + i * 0.045 * Math.Abs(reach);
                    for (int j = (int)-thick; j <= thick; j++) if ((((int)x + j) & 1) == 0) Dot((int)x, 6 + j + (int)(side * Math.Sin(turn) * i * 0.03), (float)(0.40 * (1 - i / 130.0)));
                }
            Func<double, double> half = s => 0.9 + 17.5 * Math.Pow(1 - s, 2.9);
            ink = Glow;
            Lattice(cx, foot, 43, half, j => j < a.Energy * 60 ? 1f : 0.72f, 4);
            for (int j = 0; j < 9; j++)                               // the arch between the feet
            {
                int w = (int)(11.5 * Math.Sqrt(1 - j * j / 81.0)), y = foot - 1 - j;
                Rect(cx - w, y, w * 2 + 1, 1, 0f); Set(cx - w, y, 0.8f); Set(cx + w, y, 0.8f);
            }
            ink = Silver;
            Rect(cx - 11, foot - 12, 23, 2, 0.95f); Rect(cx - 6, foot - 21, 13, 2, 0.95f); Rect(cx - 2, foot - 43, 5, 2, 0.95f);
            Rect(cx, foot - 49, 1, 6, 0.9f);
            for (int i = 0; i < 26; i++)                              // on every beat its lamps sparkle
            {
                int h = Hash(i * 41 + (int)(t * 9) * 7), j = h % 42;
                double w = half(j / 43.0);
                Dot((int)(cx - w + h / 43 % 100 / 100.0 * w * 2), foot - 1 - j, 0.25f + 0.75f * Kick);
            }
            ink = Glow;
        }

        void Triomphe(int cx, int foot)
        {
            ink = Silver;
            Wall(cx - 17, foot - 28, 35, 28, 0.42, 0.85);
            Rect(cx - 18, foot - 29, 37, 2, 0.95f); Rect(cx - 18, foot - 21, 37, 1, 0.95f); Rect(cx - 17, foot - 20, 35, 1, 0.25f);
            for (int i = -15; i <= 15; i += 3) Rect(cx + i, foot - 26, 2, 3, 0.25f);
            for (int j = 0; j < 17; j++) { int w = j < 11 ? 5 : (int)(5 * Math.Sqrt(1 - Math.Pow((j - 11) / 6.0, 2))); Rect(cx - w, foot - 1 - j, w * 2 + 1, 1, 0.05f); }
            foreach (int s in new[] { -12, 12 }) { Rect(cx + s - 2, foot - 12, 5, 9, 0.35f); Rect(cx + s - 1, foot - 11, 3, 6, 0.95f); Rect(cx + s - 2, foot - 18, 5, 3, 0.35f); }
            ink = Hot; Rect(cx - 1, foot - 13, 1, 6, 0.75f); ink = Silver; Rect(cx, foot - 13, 1, 6, 0.9f);
            ink = Glow; Rect(cx + 1, foot - 13, 1, 6, 0.9f);
            Set(cx, foot - 1, 0.5f + 0.5f * Kick); Set(cx, foot - 2, Kick);
        }

        void Pont(Func<double, int> at, int water, double t)
        {
            int x0 = at(316), x1 = at(390), y = water - 8;
            ink = Silver;
            Wall(x0, y, x1 - x0, 8, 0.65, 0.45); Rect(x0 - 4, y - 1, x1 - x0 + 4, 1, 0.95f);
            for (int p = 329; p < 400; p += 24) for (int i = -9; i <= 9; i++) { int tall = (int)(6 * Math.Sqrt(1 - i * i / 90.0)); Rect(at(p) + i, water - tall, 1, tall, 0.03f); }
            Traffic(x0, x1, y - 2, t, 0.10);
            for (int p = 318; p < 392; p += 12)
            {
                int x = at(p);
                ink = Silver; Rect(x, y - 7, 1, 6, 0.5f);
                ink = Glow; Set(x, y - 8, 1f); Dot(x - 1, y - 8, 0.3f + 0.5f * Kick); Dot(x + 1, y - 8, 0.3f + 0.5f * Kick);
            }
        }

        // ---------- London ----------
        static readonly string[] Bus = { " RRRRRRRRRRRRRRRRRR ", "RSSRSSRSSRSSRSSRSSRR", "RSSRSSRSSRSSRSSRSSRR", "RRRRRRRRRRRRRRRRRRRR", "RSSRSSRSSRSSRSSR.SSR", "RSSRSSRSSRSSRSSR.SSR", "RrrrrrrrrrrrrrrrrrrS", " r.-.rrrrrrrrr.-.rr ", "   -           -    " };

        void London(Analyzer a, double t, double cam)
        {
            const int water = 53;
            Func<double, int> at = p => (int)Math.Round(p - cam);
            Stars(t, 20, 24, 0.45f);
            Moon((int)(210 - cam * 0.08), 10, 7, 0.7f);
            Houses(a, cam * 0.55, 21, water, 12, 7, 8, 0.15f, 0.24f, 2);
            Shard((int)(262 - cam * 0.8), water, a);
            Gherkin((int)(234 - cam * 0.8), water);
            LondonEye(at(40), 26, 21, water, t, a);
            Parliament(at(96), at(168), water, a);
            BigBen(at(177), water);
            TowerBridge(at, water, t, a);
            int road = water - 1;                                     // the embankment with its lamps
            ink = Silver; Rect(0, road, at(262), 1, 0.7f);
            for (int p = 4; p < 262; p += 26) { ink = Silver; Rect(at(p), road - 9, 1, 9, 0.45f); ink = Glow; Rect(at(p) - 1, road - 10, 3, 1, 0.9f); }
            Stamp(Bus, at(t * 13 % 310 - 30), road - 9, 1f);
            Mirror(water, t, 0.6f);
            for (int i = 0; i < 46; i++)                              // a thin rain
            {
                int h = Hash(i * 23 + 9);
                double fall = Fraction(h % 811 / 811.0 + t * (0.9 + h % 5 * 0.1));
                int x = (int)(h / 3 % 953 / 953.0 * (W + 20) - fall * 12), y = (int)(fall * 62);
                Dot(x, y, 0.26f); Dot(x, y + 1, 0.22f); Dot(x - 1, y + 3, 0.16f);
            }
        }

        void LondonEye(int cx, int cy, int r, int foot, double t, Analyzer a)
        {
            ink = Silver;
            Line(cx, cy, cx - 12, foot - 1, 0.7f); Line(cx, cy, cx + 12, foot - 1, 0.7f);
            double turn = t * 0.10;
            ink = Glow;
            for (int i = 0; i < 16; i++) { double w = turn + i * Math.PI / 8; Line(cx, cy, cx + Math.Cos(w) * (r - 1), cy + Math.Sin(w) * (r - 1), 0.10f + 0.45f * a.Level[i * 2]); }
            for (int i = 0; i < 180; i++)
            {
                double c = Math.Cos(i * Math.PI / 90), s = Math.Sin(i * Math.PI / 90);
                Dot((int)Math.Round(cx + c * r), (int)Math.Round(cy + s * r), 0.75f + 0.25f * Kick); Dot((int)Math.Round(cx + c * (r - 3)), (int)Math.Round(cy + s * (r - 3)), 0.25f);
            }
            for (int i = 0; i < 20; i++)                              // the cabins
            {
                double w = turn + i * Math.PI / 10;
                bool now = i % 4 == Count % 4;
                ink = now ? Hot : Silver;
                Rect((int)Math.Round(cx + Math.Cos(w) * (r + 2)) - 1, (int)Math.Round(cy + Math.Sin(w) * (r + 2)), 3, 2, 0.75f + (now ? 0.25f * Kick : 0));
            }
            ink = Silver; Rect(cx - 1, cy - 1, 3, 3, 1f);
            ink = Glow;
        }

        void Parliament(int x0, int x1, int foot, Analyzer a)
        {
            ink = Silver;
            Wall(x0, foot - 17, x1 - x0, 17, 0.28, 0.62); Rect(x0, foot - 17, x1 - x0, 1, 0.9f);
            for (int i = 0; i * 6 < x1 - x0; i++)
            {
                int x = x0 + i * 6;
                ink = Silver; Rect(x, foot - 20, 1, 20, 0.80f); Set(x, foot - 21, 0.5f);
                ink = Glow;
                for (int s = 0; s < 3; s++) Rect(x + 2, foot - 15 + s * 5, 3, 3, (2 - s) * 0.3f < a.Level[i * 2 % 32] ? 0.95f : 0.22f);
            }
            ink = Silver;                                             // the broad tower at the far end and a spire in the middle
            Wall(x0 - 7, foot - 33, 13, 33, 0.4, 0.75); foreach (int i in new[] { -7, 5 }) { Rect(x0 + i, foot - 37, 1, 37, 0.95f); Set(x0 + i, foot - 38, 0.6f); }
            for (int s = 0; s < 3; s++) Rect(x0 - 4, foot - 30 + s * 9, 7, 6, 0.12f);
            Rect(x0 - 1, foot - 42, 1, 9, 0.6f);
            int m = (x0 + x1) / 2; for (int j = 0; j < 14; j++) { int w = Math.Max(0, 3 - j / 4); Rect(m - w, foot - 18 - j, w * 2 + 1, 1, 0.55f); }
            ink = Glow;
        }

        void BigBen(int cx, int foot)
        {
            ink = Silver;
            Wall(cx - 5, foot - 31, 11, 31, 0.42, 0.78);
            Rect(cx - 5, foot - 31, 1, 31, 0.95f); Rect(cx + 5, foot - 31, 1, 31, 0.4f);
            for (int i = -3; i <= 3; i += 2) Rect(cx + i, foot - 29, 1, 28, 0.15f);
            Rect(cx - 7, foot - 43, 15, 13, 0.30f); Rect(cx - 7, foot - 43, 15, 1, 0.95f); Rect(cx - 7, foot - 31, 15, 1, 0.95f); Rect(cx - 7, foot - 43, 1, 13, 0.8f); Rect(cx + 7, foot - 43, 1, 13, 0.6f);
            int cy = foot - 37;                                       // the clock tells the time
            ink = Glow;
            for (int j = -5; j <= 5; j++) for (int i = -5; i <= 5; i++) if (i * i + j * j <= 28) Set(cx + i, cy + j, i * i + j * j > 19 ? 1f : 0.85f);
            var n = DateTime.Now;
            double hour = (n.Hour % 12 + n.Minute / 60.0) * Math.PI / 6, minute = n.Minute * Math.PI / 30;
            for (int i = 0; i <= 4; i++) Set((int)Math.Round(cx + Math.Sin(minute) * i), (int)Math.Round(cy - Math.Cos(minute) * i), 0f);
            for (int i = 0; i <= 2; i++) Set((int)Math.Round(cx + Math.Sin(hour) * i), (int)Math.Round(cy - Math.Cos(hour) * i), 0f);
            ink = Silver;
            for (int j = 0; j < 7; j++) { int w = 6 - j; Rect(cx - w, foot - 44 - j, w * 2 + 1, 1, 0.35f); Set(cx - w, foot - 44 - j, 0.9f); }
            Rect(cx, 0, 1, 4, 0.9f);
            ink = Glow; Rect(cx - 1, foot - 46, 3, 1, 0.5f + 0.5f * Kick);
        }

        void Shard(int cx, int foot, Analyzer a)
        {
            for (int j = 0; j < 46; j++)
            {
                double w = 8 * (1 - j / 48.0);
                int y = foot - 1 - j;
                ink = Glow; for (int x = (int)(cx - w); x <= cx + w; x++) Set(x, y, j % 3 == 0 ? 0.30f : j < a.Energy * 55 ? 0.35f : 0.10f);
                ink = Silver; Set((int)Math.Round(cx - w), y, 0.8f); Set((int)Math.Round(cx + w), y, 0.4f); Set((int)(cx + w * 0.2), y, 0.35f);
            }
            ink = Glow;
        }

        void Gherkin(int cx, int foot)
        {
            for (int j = 0; j < 33; j++)
            {
                double s = j / 33.0, w = 7.5 * Math.Sqrt(Math.Max(0, 1 - Math.Pow(Math.Max(0, s - 0.28) / 0.74, 2))) * (0.86 + 0.14 * Math.Min(1, s / 0.28));
                int l = (int)Math.Round(cx - w), r = (int)Math.Round(cx + w), y = foot - 1 - j;
                ink = Glow;
                for (int x = l; x <= r; x++)
                {
                    double u = Math.Asin(Math.Max(-1, Math.Min(1, (x - cx) / Math.Max(0.5, w)))) * 3;
                    bool band = Math.Abs(Math.Sin(u + j * 0.32)) < 0.3 || Math.Abs(Math.Sin(u - j * 0.32)) < 0.3;
                    Set(x, y, band ? 0.45f + 0.3f * Kick : 0.10f);
                }
                ink = Silver; Set(l, y, 0.7f); Set(r, y, 0.4f);
            }
            ink = Glow;
        }

        void TowerBridge(Func<double, int> at, int water, double t, Analyzer a)
        {
            const int deck = 42, walk = 20;
            int l = at(304), r = at(352);
            for (int i = 0; i <= 34; i++)                             // chains down to both banks
            {
                int y = (int)(22 + (deck - 22) * (1 - Math.Pow(1 - i / 34.0, 1.9)));
                foreach (int x in new[] { l - 5 - i, r + 5 + i })
                {
                    ink = Glow; if (i % 3 == 0) for (int yy = y; yy < deck; yy++) Set(x, yy, 0.25f + 0.5f * a.Level[i / 2]);
                    ink = Silver; Set(x, y, 0.95f); Set(x, y + 1, 0.5f);
                }
            }
            Rect(l - 46, deck, 46, 2, 0.75f); Rect(r, deck, 46, 2, 0.75f);
            ink = Glow; for (int i = 0; i < 46; i += 4) { Set(l - 46 + i, deck + 1, 1f); Set(r + i, deck + 1, 1f); }
            ink = Silver;                                             // the walkways high above
            Rect(l, walk, r - l, 1, 0.95f); Rect(l, walk + 3, r - l, 1, 0.95f); for (int x = l; x < r; x += 3) Line(x, walk + 3, x + 3, walk, 0.45f);
            double open = Ease((Math.Sin(t * 0.22) - 0.2) / 0.5);     // the road opens for a while, then closes
            int half = (r - l) / 2 - 5;
            for (int i = 0; i <= half; i++)
            {
                int dx = (int)Math.Round(Math.Cos(open * 1.05) * i), dy = (int)Math.Round(Math.Sin(open * 1.05) * i);
                ink = i % 4 == 0 ? Glow : Silver;
                Rect(l + 5 + dx, deck - dy, 1, 1, 0.95f); Set(l + 5 + dx, deck + 1 - dy, 0.5f); Set(r - 5 - dx, deck - dy, 0.95f); Set(r - 5 - dx, deck + 1 - dy, 0.5f);
            }
            foreach (int cx in new[] { l, r })
            {
                ink = Silver;
                Rect(cx - 7, water - 6, 15, 6, 0.4f); Rect(cx - 7, water - 6, 15, 1, 0.85f);
                Wall(cx - 5, 15, 11, water - 21, 0.45, 0.8); Rect(cx - 5, 15, 1, water - 21, 0.95f); Rect(cx + 5, 15, 1, water - 21, 0.5f);
                foreach (int y in new[] { 15, 24, 33 }) Rect(cx - 5, y, 11, 1, 0.95f);
                ink = Glow; for (int s = 0; s < 3; s++) for (int i = -3; i <= 3; i += 3) Rect(cx + i, 17 + s * 9, 1, 5, 0.5f + (s == Count % 3 ? 0.5f * Kick : 0));
                ink = Silver;
                for (int j = 0; j < 9; j++) { int w = 4 - j / 2; Rect(cx - w, 14 - j, w * 2 + 1, 1, 0.35f); Set(cx - w, 14 - j, 0.9f); }
                Rect(cx - 5, 9, 1, 6, 0.9f); Rect(cx + 5, 9, 1, 6, 0.9f); Rect(cx, 1, 1, 5, 0.8f);
                Rect(cx - 2, deck - 4, 5, 6, 0.05f);
            }
            if (open > 0.6) { ink = Hot; Set(l + 7, deck - 4, 1f); Set(r - 7, deck - 4, 1f); }
            ink = Glow;
        }

        // ---------- Berlin ----------
        static readonly string[] Quadriga = { "          S         ", "          SS        ", "         sSS        ", "  S  S   SSs  S  S  ", " SS SS  sSSs SS SS  ", "SSsSSs sSSSS SSsSSs ", " SSSSSSSSSSSSSSSSSS ", " S S S S ss S S S S " };

        void Berlin(Analyzer a, double t, double cam)
        {
            const int water = 52;
            Func<double, int> at = p => (int)Math.Round(p - cam);
            Stars(t, 24, 40, 0.65f);
            for (int b = 0; b < 4; b++)                               // club night: beams swing with the beat
            {
                double from = 60 + b * 95 - cam * 0.7, lean = Math.Sin(Dance * 0.45 + b * 1.7) * 0.55 + Sway * 0.10;
                for (int i = 0; i < 56; i++)
                {
                    double x = from + Math.Sin(lean) * i, thick = 0.6 + i * 0.07;
                    for (int j = (int)-thick; j <= thick; j++) if ((((int)(x + j) + i) & 1) == 0) Dot((int)(x + j), 50 - i, (float)((0.20 + 0.34 * Kick) * (1 - i / 62.0)));
                }
            }
            Houses(a, cam * 0.55, 33, water, 13, 7, 8, 0.15f, 0.25f, 2);
            TvTower(at(54), water, t, a);
            Reichstag(at(124), water, t, a);
            Gate(at(214), water, a);
            Oberbaum(at, water, t, a);
            ink = Silver; Rect(0, water - 1, at(266), 1, 0.6f);
            Mirror(water, t, 0.6f);
        }

        void TvTower(int cx, int foot, double t, Analyzer a)
        {
            ink = Silver;
            for (int j = 0; j < 32; j++)
            {
                double w = 1 + 2.6 * Math.Pow(1 - j / 32.0, 3);
                int x0 = (int)Math.Round(cx - w), x1 = (int)Math.Round(cx + w), y = foot - 1 - j;
                Rect(x0, y, x1 - x0, 1, 0.6f); Set(x0, y, 0.95f); Set(x1, y, 0.35f);
            }
            int cy = foot - 34;
            for (int j = -6; j <= 6; j++)
                for (int i = -6; i <= 6; i++)
                {
                    double d = Math.Sqrt(i * i + j * j);
                    if (d > 6.4) continue;
                    double shade = 0.35 + 0.5 * Math.Max(0, 1 - Math.Sqrt((i + 2) * (i + 2) + (j + 2) * (j + 2)) / 6);
                    Set(cx + i, cy + j, d > 5.5 ? 0.85f : (float)((i + j + 20) % 3 == 0 ? shade * 0.7 : shade));
                }
            ink = Glow;                                               // a band of windows turns round the ball
            for (int i = -5; i <= 5; i++) Set(cx + i, cy + 1, 0.4f + 0.6f * (float)Math.Max(0, Math.Sin(i * 0.9 + t * 2)));
            for (int i = -4; i <= 4; i++) Set(cx + i, cy + 3, 0.4f + 0.6f * a.Level[(i + 4) * 3]);
            for (int y = 0; y < cy - 6; y++) { ink = y / 2 % 2 == 0 ? Hot : Silver; Set(cx, y, 0.9f); if (y > 5) Set(cx + 1, y, 0.45f); }
            ink = Hot; if (t % 1.4 < 0.7) { Set(cx - 1, cy - 7, 1f); Set(cx + 2, cy - 7, 1f); }
            ink = Glow;
        }

        void Reichstag(int cx, int foot, double t, Analyzer a)
        {
            for (int j = 0; j <= 14; j++)                             // the glass dome with its ramps
            {
                double w = 11.5 * Math.Sqrt(Math.Max(0, 1 - j * j / 230.0));
                int y = foot - 20 - j, l = (int)Math.Round(cx - w), r = (int)Math.Round(cx + w);
                for (int x = l; x <= r; x++)
                {
                    double u = Math.Max(-1, Math.Min(1, (x - cx) / w));
                    bool ramp = Fraction((j + u * 2.2) / 4.6 - t * 0.25) < 0.26;
                    ink = ramp ? Glow : Silver;
                    Set(x, y, ramp ? 0.65f + 0.35f * Kick : Math.Abs(Math.Sin(Math.Asin(u) * 6)) < 0.22 ? 0.40f : 0.08f);
                }
                ink = Silver; Set(l, y, 0.95f); Set(r, y, 0.7f);
            }
            ink = Silver;
            Wall(cx - 34, foot - 17, 69, 17, 0.30, 0.65); Rect(cx - 34, foot - 18, 69, 1, 0.9f); Rect(cx - 13, foot - 20, 27, 2, 0.7f);
            foreach (int s in new[] { -34, 27 }) { Wall(cx + s, foot - 23, 8, 23, 0.45, 0.8); Rect(cx + s, foot - 24, 8, 1, 0.95f); Rect(cx + s, foot - 27, 2, 3, 0.7f); Rect(cx + s + 6, foot - 27, 2, 3, 0.7f); }
            ink = Glow;
            for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) { int x = cx + s * (13 + i * 4) - 1; Rect(x, foot - 14, 2, 4, 0.25f + 0.75f * a.Level[i * 3]); Rect(x, foot - 7, 2, 5, 0.25f + 0.75f * a.Level[i * 3 + 1]); }
            ink = Silver;                                             // the portico
            for (int j = 0; j < 6; j++) Rect(cx - 11 + j * 2, foot - 15 - j, 23 - j * 4, 1, 0.75f);
            Rect(cx - 10, foot - 14, 21, 1, 0.95f); Rect(cx - 10, foot - 13, 21, 13, 0.08f);
            for (int i = -10; i <= 10; i += 4) Rect(cx + i, foot - 13, 2, 13, 0.9f);
            Rect(cx - 12, foot - 2, 25, 2, 0.6f);
            ink = Glow;
        }

        void Gate(int cx, int foot, Analyzer a)
        {
            ink = Silver;
            Rect(cx - 25, foot - 30, 51, 4, 0.55f); Rect(cx - 25, foot - 30, 51, 1, 0.95f); Rect(cx - 9, foot - 34, 19, 4, 0.6f); Rect(cx - 10, foot - 34, 21, 1, 0.95f);
            Rect(cx - 27, foot - 26, 55, 3, 0.8f); Rect(cx - 27, foot - 25, 55, 1, 0.35f);
            Rect(cx - 25, foot - 23, 51, 23, 0.04f);
            for (int i = 0; i < 6; i++)                               // light climbs between the columns
            {
                int x = cx - 25 + i * 9 + (i > 2 ? 2 : 0), up = i < 5 ? (int)(a.Level[i * 5 + 1] * 22) : 0;
                ink = Glow;
                for (int j = 0; j < up; j++) Rect(x + 4, foot - 2 - j, i == 2 ? 7 : 5, 1, 0.62f * (1 - j / 26f));
                ink = Silver; Wall(x, foot - 23, 4, 23, 0.55, 0.95); Rect(x + 3, foot - 23, 1, 23, 0.35f); Rect(x - 1, foot - 23, 6, 1, 0.95f); Rect(x - 1, foot - 2, 6, 2, 0.9f);
            }
            foreach (int s in new[] { -36, 29 }) { Wall(cx + s, foot - 14, 8, 14, 0.4, 0.75); for (int j = 0; j < 4; j++) Rect(cx + s - 1 + j, foot - 15 - j, 10 - j * 2, 1, 0.8f); Rect(cx + s + 2, foot - 10, 1, 10, 0.1f); Rect(cx + s + 5, foot - 10, 1, 10, 0.1f); }
            Stamp(Quadriga, cx - 10, foot - 42, 1f);
            ink = Glow;
        }

        void Oberbaum(Func<double, int> at, int water, double t, Analyzer a)
        {
            const int road = 41, rail = 31;
            int x0 = at(266), x1 = at(392);
            ink = Silver;
            Wall(x0, road, x1 - x0, water - road, 0.6, 0.4); Rect(x0, road, x1 - x0, 1, 0.95f);
            for (int p = 280; p < 392; p += 22) for (int i = -8; i <= 8; i++) { int tall = (int)(8 * Math.Sqrt(1 - i * i / 72.0)); Rect(at(p) + i, water - tall, 1, tall, 0.03f); }
            Rect(x0, rail, x1 - x0, 2, 0.75f); Rect(x0, rail, x1 - x0, 1, 1f); Rect(x0, rail + 2, x1 - x0, road - rail - 2, 0.05f);
            for (int p = 268, i = 0; p < 392; p += 7, i++)            // the arcade under the railway
            {
                int x = at(p), up = 1 + (int)(a.Level[i * 2 % 32] * 7);
                ink = Silver; Rect(x, rail + 2, 2, road - rail - 2, 0.7f); Set(x - 1, rail + 2, 0.6f); Set(x + 2, rail + 2, 0.6f);
                ink = Glow; Rect(x + 3, road - up, 3, up, 0.7f);
            }
            int from = (int)(112 + Fraction(t / 14) * 330);           // the underground train runs over the river
            for (int i = 0; i < 96; i++)
            {
                int p = from + i, x = at(p);
                if (p < 266 || p >= 392 || i % 32 == 31) continue;
                ink = Glow; Rect(x, rail - 8, 1, 7, 0.85f); Set(x, rail - 8, 1f);
                if (i % 8 < 3) Set(x, rail - 1, 0.3f);
                if (i % 32 > 2 && i % 32 < 28 && i % 5 != 0) { ink = Silver; Rect(x, rail - 6, 1, 3, 0.95f); }
            }
            int hall = at(258);                                       // the station it comes from
            ink = Silver;
            Wall(hall - 11, rail - 6, 22, water - rail + 6, 0.35, 0.6); Rect(hall - 11, rail - 6, 1, water - rail + 6, 0.9f);
            for (int i = -11; i <= 10; i++) { int up = (int)Math.Round(8 * Math.Sqrt(1 - i * i / 124.0)); Rect(hall + i, rail - 6 - up, 1, up, i % 3 == 0 ? 0.42f : 0.14f); Set(hall + i, rail - 7 - up, 0.95f); }
            ink = Glow;
            for (int i = -8; i <= 7; i += 3) { Rect(hall + i, rail - 3, 2, 5, 0.75f); Rect(hall + i, road - 4, 2, 4, 0.35f + 0.4f * Kick); }
            foreach (int p in new[] { 313, 345 })                     // two brick towers with pointed caps
            {
                int cx = at(p);
                ink = Silver;
                Wall(cx - 5, 17, 11, water - 17, 0.5, 0.8); Rect(cx - 5, 17, 1, water - 17, 0.95f); Rect(cx + 5, 17, 1, water - 17, 0.45f);
                for (int y = 20; y < water; y += 4) Rect(cx - 4, y, 9, 1, 0.35f);
                Rect(cx - 6, 16, 13, 2, 0.95f); for (int i = -6; i <= 6; i += 3) Set(cx + i, 15, 0.9f);
                for (int j = 0; j < 12; j++) { int w = (int)Math.Round(5 * (1 - j / 12.0)); Rect(cx - w, 14 - j, w * 2 + 1, 1, 0.35f); Set(cx - w, 14 - j, 0.9f); }
                ink = Glow; Rect(cx - 1, 22, 3, 4, 0.6f + 0.4f * Kick); Rect(cx - 1, 35, 3, 4, 0.6f + 0.4f * Kick);
            }
            ink = Glow;
        }
    }
}
