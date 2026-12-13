// PEAK's own world: the summit. Mountains carved from noise, a low red sun, pines, a hut with a
// light in the window. Used by the power on / off animations and by the spectrum style "Alps".
using System;

namespace RetroDeck
{
    public partial class Oel
    {
        // ---------- rock ----------
        // Rough noise, 0..1
        static double Rough(double x, int seed)
        {
            double sum = 0, part = 0.52;
            for (int o = 0; o < 5; o++)
            {
                int i = (int)Math.Floor(x);
                double f = x - i, a = Hash(i * 7 + seed * 131 + o * 977) % 1000 / 1000.0, b = Hash((i + 1) * 7 + seed * 131 + o * 977) % 1000 / 1000.0;
                sum += (a + (b - a) * f) * part;
                part *= 0.5; x = x * 2.03 + 5.7;
            }
            return sum;
        }

        // A painted mountain range: brightness and ink of every dot, and where its outline runs.
        class Relief
        {
            public readonly float[] V = new float[W * H];
            public readonly byte[] I = new byte[W * H];
            public readonly int[] Top = new int[W];
        }

        static Relief Carve(double[] at, double[] high, double[] wide, int ground, int seed, int snow)
        {
            var r = new Relief();
            for (int x = 0; x < W; x++)
            {
                int own = 0; double best = -1;
                for (int p = 0; p < at.Length; p++)
                {
                    double d = Math.Abs(x - at[p]) / wide[p], h = high[p] * Math.Pow(Math.Max(0, 1 - d), 1.22);
                    h += (Rough(x * 0.10, seed + p) - 0.5) * high[p] * 0.34 * Math.Min(1, d * 5) * Math.Min(1, (1 - Math.Min(1, d)) * 4);
                    if (h > best) { best = h; own = p; }
                }
                int top = Math.Max(0, ground - (int)Math.Round(Math.Max(0, best))), summit = ground - (int)high[own];
                r.Top[x] = top;
                double line = snow + (Rough(x * 0.22, seed + 40) - 0.5) * 17;
                for (int y = top; y < ground; y++)
                {
                    // the light comes from the left; a crooked ridge runs down from every summit
                    double ridge = at[own] + (Rough(y * 0.15, seed + 9 + own) - 0.5) * wide[own] * 0.55 * Math.Min(1, (y - summit) / 12.0);
                    double light = (x < ridge ? 0.66 : 0.14) + (Rough(x * 0.13 + (x < ridge ? y : -y) * 0.11, seed + 3) - 0.5) * 0.75;
                    light = Math.Max(0, Math.Min(1, light));
                    int i = y * W + x;
                    if (y < line) { r.I[i] = light > 0.30 ? Silver : Glow; r.V[i] = (float)(0.20 + 0.75 * light); }
                    else { r.I[i] = Glow; r.V[i] = (float)((0.07 + 0.50 * light) * (1 - 0.55 * (y - line) / Math.Max(1, ground - line)) * (((x + y) & 1) == 0 ? 1 : 0.55)); }
                    if (y == top) { r.I[i] = Silver; r.V[i] = x < at[own] ? 0.95f : 0.55f; }
                }
            }
            return r;
        }

        static readonly Relief massif = Carve(new double[] { 74, 34, 118, 168, 214, 252 }, new double[] { 47, 27, 29, 18, 24, 17 }, new double[] { 62, 52, 48, 50, 52, 44 }, 58, 5, 27);
        static readonly Relief middle = Carve(new double[] { 128, 78, 182, 30, 226 }, new double[] { 44, 28, 30, 19, 21 }, new double[] { 66, 50, 52, 50, 50 }, 58, 12, 28);
        static readonly Relief range = Carve(new double[] { 22, 62, 104, 152, 196, 236 }, new double[] { 15, 11, 7, 7, 12, 16 }, new double[] { 34, 30, 30, 30, 32, 36 }, 33, 23, 24);

        // line: above it the sun still reaches the slopes, below it is dusk
        void Place(Relief r, int dx, int dy, double strength, double line, double dusk)
        {
            byte before = ink;
            for (int x = 0; x < W; x++)
            {
                int from = x - dx;
                if (from < 0 || from >= W) continue;
                for (int y = r.Top[from]; y < H; y++)
                {
                    int i = y * W + from;
                    if (y + dy >= H) break;
                    double k = y < line ? 1 : Math.Max(dusk, 1 - (y - line) / 9);
                    ink = r.I[i];
                    Set(x, y + dy, (float)(r.V[i] * strength * k));
                }
            }
            ink = before;
        }

        // ---------- things that stand around ----------
        void SunDisc(double cx, double cy, double r, float v, byte colour)
        {
            byte before = ink;
            ink = colour;
            for (int y = (int)(cy - r); y <= cy + r; y++)
            {
                double dy = y - cy, part = (dy + r) / (2 * r);
                if (part > 0.48 && (int)((part - 0.48) * r * 2) % 4 < part * 2.2 - 0.4) continue;
                int half = (int)Math.Sqrt(Math.Max(0, r * r - dy * dy));
                for (int x = (int)cx - half; x <= (int)cx + half; x++) Dot(x, y, v * (float)(1 - part * 0.35));
            }
            ink = before;
        }

        void Dusk(int horizon, int from, double strength)
        {
            if (strength <= 0) return;
            for (int y = from; y < horizon; y++)
                for (int x = 0; x < W; x++)
                {
                    double v = strength * (y - from) / (horizon - from);
                    if (v * 16 > Bayer[(y & 3) * 4 + (x & 3)]) Dot(x, y, (float)(0.10 + v * 0.16));
                }
        }

        void Pine(int root, int ground, int tall, float rim)
        {
            byte before = ink;
            for (int j = 0; j < tall; j++)
            {
                int half = j < tall - 2 ? (j % 3) + j / 4 : 0, y = ground - tall + j;
                int x = root + (int)Math.Round(Sway * 1.4 * Math.Max(0, 1 - j / (tall * 0.7)));         // the tips nod with the beat
                ink = Glow;
                for (int i = -half; i <= half; i++) Set(x + i, y, ((i + j) & 1) == 0 ? rim * 0.28f : 0.02f);
                Set(x - half, y, rim); if (j % 3 == 0) { ink = Silver; Set(x - half, y, rim); }
            }
            ink = before;
        }

        // A dark foreground of rolling ground and trees; leaves a clearing for the hut.
        void Forest(int seed, int level, float rim, int gapFrom, int gapTo)
        {
            for (int x = 0; x < W; x++)
            {
                int top = level - (int)Math.Round(Math.Sin(x * 0.035 + seed) * 1.6 + Math.Sin(x * 0.011 + seed * 2) * 1.5);
                for (int y = top; y < H; y++) Set(x, y, 0f);
                ink = Glow; Set(x, top, rim * 0.6f);
                if ((x & 1) == 0) Set(x, top + 2, rim * 0.2f);
            }
            for (int x = 1; x < W; x += 5 + Hash(x + seed) % 6)
            {
                if (x > gapFrom && x < gapTo) continue;
                Pine(x, level + 2 - (int)Math.Round(Math.Sin(x * 0.035 + seed) * 1.6), 7 + Hash(x * 3 + seed) % 8, rim);
            }
            ink = Glow;
        }

        void Hut(int x, int y, double lamp, double t, double dim)
        {
            byte before = ink;
            ink = Glow; Rect(x, y - 6, 15, 7, 0.05f);
            Rect(x, y - 4, 1, 5, (float)(0.5 * dim)); Rect(x + 14, y - 4, 1, 5, (float)(0.25 * dim));
            for (int j = 0; j < 3; j++) Rect(x + 1, y - 3 + j * 2, 13, 1, (float)(0.16 * dim));       // logs
            ink = Silver;                                                                               // snow on the roof
            for (int j = 0; j < 5; j++) { Rect(x + 6 - j * 2, y - 9 + j, 1 + j * 4 - (j == 4 ? 1 : 0), 1, (float)((j < 2 ? 0.95 : 0.65) * dim)); }
            ink = Glow; Rect(x + 11, y - 11, 2, 4, (float)(0.5 * dim));                                  // chimney
            if (lamp > 0)
            {
                ink = Silver;
                Rect(x + 3, y - 4, 3, 3, (float)lamp); Set(x + 4, y - 4, (float)lamp * 0.3f); Set(x + 4, y - 2, (float)lamp * 0.3f);
                for (int j = 1; j < 4; j++) for (int i = -j; i <= j + 2; i++) if (((i + j) & 1) == 0) Dot(x + 3 + i, y + j, (float)(lamp * 0.45 / j));       // light on the snow
                for (int i = 0; i < 7; i++)                                                             // smoke
                {
                    double p = Fraction(t * 0.4 + i / 7.0);
                    Dot((int)(x + 12 + Math.Sin(p * 6 + t) * 2 * p + p * 7), (int)(y - 12 - p * 11), (float)(0.55 * lamp * (1 - p)));
                }
            }
            ink = Glow; Rect(x + 9, y - 4, 3, 5, (float)(0.30 * dim));                                   // door
            ink = before;
        }

        // The red lamp on the highest rock, PEAK's signature.
        void Beacon(int x, int y, double on)
        {
            if (on <= 0.02) return;
            byte before = ink;
            ink = Hot;
            for (int j = -4; j <= 4; j++) for (int i = -6; i <= 6; i++) { double r = Math.Sqrt(i * i / 2.0 + j * j); if (r < 4.2 && ((i + j) & 1) == 0) Dot(x + i, y + j, (float)(on * 0.55 * (1 - r / 4.2))); }
            Rect(x, y - 1, 2, 2, (float)on);
            ink = before;
        }

        void Climber(int x, int y, double step, bool flag)
        {
            ink = Silver;
            int s = (int)step & 1;
            Set(x, y - 6, 1f); Set(x + 1, y - 6, 1f);                                                    // head
            Rect(x, y - 5, 2, 3, 0.9f);
            ink = Hot; Rect(x - 1, y - 5, 1, 2, 0.9f);                                                   // rucksack
            ink = Silver;
            Set(x - s, y - 2, 0.9f); Set(x - s, y - 1, 0.9f); Set(x + 1 + s, y - 2, 0.9f); Set(x + 1 + s, y - 1, 0.9f);
            if (flag) { Set(x + 2, y - 6, 0.9f); Set(x + 2, y - 5, 0.9f); } else Set(x + 2, y - 4, 0.9f);
            ink = Glow;
        }

        void Flag(int x, int y, double t, double up)
        {
            int tall = (int)(up * 9);
            ink = Silver; Rect(x, y - tall, 1, tall, 1f);
            if (up < 0.9) { ink = Glow; return; }
            ink = Hot;
            for (int i = 1; i < 9; i++) Rect(x + i, y - 9 + (int)Math.Round(Math.Sin(i * 0.8 - t * 9) * 0.8 * i / 8), 1, 4, 1f);
            ink = Glow;
        }

        void Birds(double t, double x, double y, float v)
        {
            ink = Silver;
            for (int n = 0; n < 5; n++)
            {
                int bx = (int)(x + t * 13 - n * 7), by = (int)(y + (n % 2 == 0 ? n : -n) * 1.2 + Math.Sin(t * 1.4 + n) * 1.2 - Kick * 2), flap = (int)Math.Round(Math.Sin(Dance * 13 + n * 1.7));
                Dot(bx, by, v); Dot(bx - 1, by - flap, v); Dot(bx + 1, by - flap, v); Dot(bx - 2, by - flap, v * 0.6f); Dot(bx + 2, by - flap, v * 0.6f);
            }
            ink = Glow;
        }

        void ShootingStar(double k, double x, double y)
        {
            if (k <= 0 || k >= 1) return;
            ink = Silver;
            for (int i = 0; i < 22; i++) Dot((int)(x - k * 62 + i), (int)(y + (k * 62 - i) * 0.36), (float)((1 - i / 22.0) * Math.Sin(k * Math.PI)));
            ink = Glow;
        }

        // Puts darkness around letters, so they stay readable in front of a picture.
        void Clearing(Mask m, int x, int y, int wide)
        {
            for (int j = 0; j < m.H; j++)
                for (int i = 0; i < m.W; i++)
                    if (m.Bits[j * m.W + i]) for (int b = -wide; b <= wide; b++) for (int a = -wide; a <= wide; a++) Set(x + i + a, y + j + b, 0f);
        }

        // ---------- spectrum style: the Alps ----------
        readonly float[] alpine = new float[W];

        // What stands there while no music plays; every note takes its place.
        static double Calm(int x, int seed, double tall) { double v = Rough(x * 0.034, seed + 200); return Math.Max(0, v - 0.22) * tall * 1.5; }

        // The music lifts the rock: three ranges, the nearest one is the live spectrum with snow on it.
        void Alps(Analyzer a, double t, float dt)
        {
            const int ground = 60;
            Dusk(50, 6, 0.9);
            Stars(t, 26, 40, 0.75f);
            SunDisc(188, 25 - a.Energy * 3, 13 + a.Bass * 2, 0.95f, Hot);
            Birds(t % 30, -20, 13, 0.8f);
            for (int x = 0; x < W; x++)                                 // haze on the far range
            {
                int top = 37 - (int)(Rough(x * 0.045 + t * 0.02, 71) * 16);
                for (int y = top; y < ground; y++) { ink = Glow; Set(x, y, y == top ? 0.42f : ((x + y) & 1) == 0 ? 0.13f : 0.03f); }
            }
            double ease = 1 - Math.Exp(-dt * 16);
            for (int x = 0; x < W; x++)
            {
                // the loud bass stands in the middle, the high notes on both sides
                double band = Math.Abs(x - 100) / (x < 100 ? 100.0 : 156.0) * 15;
                double target = 7 + Between(a.Level, band) * 46 * (0.82 + 0.36 * Rough(x * 0.16, 31)) + Rough(x * 0.2, 8) * 5 + Calm(x, 3, 30) * (1 - Between(a.Level, band));
                alpine[x] += (float)((target - alpine[x]) * ease);
            }
            for (int x = 0; x < W; x++)
            {
                int top = Math.Max(3, ground - (int)alpine[x]);
                double slope = alpine[Math.Min(W - 1, x + 3)] - alpine[Math.Max(0, x - 3)], snow = 37 + (Rough(x * 0.24, 44) - 0.5) * 13;
                for (int y = top; y < ground; y++)
                {
                    double light = Math.Max(0.04, Math.Min(1, 0.40 - slope * 0.09 + (Rough(x * 0.15 + y * 0.12, 17) - 0.5) * 0.7));
                    if (y < snow) { ink = light > 0.28 ? Silver : Glow; Set(x, y, (float)(0.18 + 0.76 * light)); }
                    else { ink = Glow; Set(x, y, (float)((0.08 + 0.55 * light) * (((x + y) & 1) == 0 ? 1 : 0.5) * (1 - 0.5 * (y - snow) / 24))); }
                }
                ink = Silver; Set(x, top, 0.9f);
            }
            int best = 100;
            for (int x = 60; x < 150; x++) if (alpine[x] > alpine[best]) best = x;
            Beacon(best, ground - (int)alpine[best] - 1, 0.35 + a.Bass * 0.65);
            Forest(3, 59, 0.62f, 205, 232);
            Hut(210, 60, 0.6 + 0.4 * Kick, t, 1);
        }
    }
}
