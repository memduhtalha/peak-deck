// Three landscapes with depth: something far, something in the middle and something near, light from one
// side, and a few large things instead of many small ones. The music moves the dunes, glows inside the
// storm cloud and lights the windows of the castle.
using System;

namespace RetroDeck
{
    public partial class Oel
    {
        static double Checker(int x, int y, double low) { return ((x + y) & 1) == 0 ? 1 : low; }

        // ---------- desert: dunes at dusk, a caravan on the crest ----------
        const int DuneSky = 36;

        // A dune: a long gentle side and a short steep one, the crest sharp; two of them laid over each other.
        static double DuneShape(double u)
        {
            double s = u - Math.Floor(u);
            return s < 0.68 ? Math.Sin(s / 0.68 * Math.PI / 2) : Math.Cos((s - 0.68) / 0.32 * Math.PI / 2);
        }

        static double DuneHeight(double x, double freq, double seed) { return 0.58 * DuneShape(x * freq + seed) + 0.42 * DuneShape(x * freq * 0.53 + seed * 1.7 + 0.3); }

        readonly double[] duneLevel = new double[3];

        void Dunes(Analyzer a, double t, float dt)
        {
            const double sunX = 178;
            double sunY = 28 - landPower * 1.5, sunR = 12 + landPower * 1.5;
            // the sky glows towards the sun
            for (int y = 0; y < DuneSky + 6; y++)
                for (int x = 0; x < W; x++)
                {
                    double dx = (x - sunX) / 3.0, dy = (y - sunY - 4) * 1.6, near = Math.Max(0, 1 - Math.Sqrt(dx * dx + dy * dy) / 42);
                    double v = 0.03 + 0.18 * y / DuneSky + 0.22 * near * near;
                    ink = Glow; Set(x, y, (float)(v * Checker(x, y, 0.72)));
                }
            Stars(t, 12, 16, 0.32f);
            // the sun, white-hot above and red below, shimmering where it meets the heat of the sand
            ink = Hot; Glare(sunX, sunY, sunR + 11, 0.28f + 0.25f * Kick);
            for (int y = (int)(sunY - sunR); y <= sunY + sunR; y++)
            {
                double dy = y - sunY, half = Math.Sqrt(Math.Max(0, sunR * sunR - dy * dy)), part = (dy + sunR) / (2 * sunR);
                double shift = y > DuneSky - 9 ? Math.Sin(y * 1.9 + t * 7) * (0.6 + a.Energy * 1.8) : 0;
                for (int x = (int)(sunX - half + shift); x <= sunX + half + shift; x++) { ink = part < 0.3 ? Silver : Hot; Set(x, y, (float)(0.98 - part * 0.3)); }
            }
            // long thin clouds pass in front of it, lit from below where they are near the sun
            for (int k = 0; k < 4; k++)
            {
                int cy = new[] { 17, 22, 26, 31 }[k];
                double length = 60 + k * 22, from = (t * (1.2 + k * 0.4) + k * 97) % (W + length + 40) - length - 20;
                for (int x = (int)from; x < from + length; x++)
                {
                    if (x < 0 || x >= W) continue;
                    double edge = Math.Min(x - from, from + length - x) / 12.0, sun = Math.Max(0, 1 - Math.Abs(x - sunX) / 50.0);
                    int thick = edge > 1 && (x + k) % 7 != 0 ? 2 : 1;
                    for (int j = 0; j < thick; j++) { ink = Glow; Set(x, cy + j, (float)(0.06 + 0.04 * sun)); }
                    if (sun > 0.05) { ink = Hot; Set(x, cy + thick, (float)(0.25 + 0.55 * sun) * (float)Math.Min(1, edge)); }
                }
            }
            Birds(t % 40, -30, 10, 0.55f);
            // far away: table mountains, pale in the haze
            int[] mesaX = { 36, 100, 236 }, mesaHalf = { 22, 12, 18 }, mesaTall = { 9, 6, 11 };
            for (int m = 0; m < 3; m++)
                for (int x = mesaX[m] - mesaHalf[m] - 14; x <= mesaX[m] + mesaHalf[m] + 14; x++)
                {
                    if (x < 0 || x >= W) continue;
                    double off = Math.Abs(x - mesaX[m]) - mesaHalf[m], h = mesaTall[m] * (off < 0 ? 1 : Math.Max(0, 1 - off / (mesaTall[m] * 1.1))) + (Rough(x * 0.3, m + 3) - 0.5) * 1.5;
                    int top = DuneSky - (int)Math.Round(h);
                    for (int y = top; y < DuneSky + 4; y++) { ink = Glow; Set(x, y, (float)((x > mesaX[m] ? 0.16 : 0.11) * Checker(x, y, 0.8))); }
                }
            // three rows of dunes, the far ones slow, the near ones quicker, each breathing with its part of the sound
            double[] baseY = { 41, 49, 60 }, amp = { 6, 9, 11 }, freq = { 0.021, 0.015, 0.010 }, speed = { 1.0, 2.2, 4.5 };
            double[] level = { Between(a.Level, 13), Between(a.Level, 6), landPower };
            double ease = 1 - Math.Exp(-dt * 5);
            for (int layer = 0; layer < 3; layer++)
            {
                duneLevel[layer] += (level[layer] - duneLevel[layer]) * ease;
                double depth = 0.55 + 0.22 * layer, grow = 0.85 + 0.45 * duneLevel[layer];
                Func<double, double> surface = x => baseY[layer] - amp[layer] * grow * DuneHeight(x + t * speed[layer], freq[layer], layer * 3.1);
                Func<double, int> top = x => (int)Math.Round(surface(x));
                for (int x = 0; x < W; x++)
                {
                    int y0 = top(x);
                    double rise = surface(x + 1.5) - surface(x - 1.5);             // the sun is on the right: slopes that face it are lit
                    double lit = Math.Max(0, Math.Min(1, 0.45 + rise * 0.55));
                    for (int y = Math.Max(0, y0); y < H; y++)
                    {
                        // the light of the slope shows near the surface; deeper down the sand is all alike
                        double skin = Math.Exp(-(y - y0) / 5.0), ripple = layer == 2 && Math.Sin((y - y0) * 1.4 + x * 0.06 + t * 0.5) > 0.82 ? 0.08 : 0;
                        double v = (0.17 + (0.62 * Math.Pow(lit, 1.4) - 0.10) * skin + ripple) * depth * (1 - 0.25 * Math.Min(1, (y - y0) / 20.0));
                        ink = lit > 0.75 && y - y0 < 3 ? Hot : Glow;
                        Set(x, y, (float)(v * Checker(x, y, 0.62)));
                    }
                    if (y0 >= 0 && y0 < H) { ink = lit > 0.55 ? Silver : Glow; Set(x, y0, (float)((0.25 + 0.6 * lit) * depth)); }
                }
                if (layer == 1) Caravan(t, top);
                if (layer == 2)                                            // the wind blows sand off the crest on the beat
                    for (int i = 0; i < 36; i++)
                    {
                        double p = Fraction(t * 0.8 + i * 0.37); int x0 = Hash(i * 13 + Count * 7) % W;
                        double x = x0 + p * 20, y = top(x0) - p * 5 - Math.Sin(p * 3) * 2;
                        ink = Silver; Dot((int)x, (int)y, (float)((1 - p) * (0.15 + 0.65 * Kick)));
                    }
            }
            ink = Glow;
        }

        static readonly string[] CamelShape = {
            ".##.........",
            "###....##...",
            ".##...####..",
            ".##..######.",
            "..#########.",
            "..#########.",
            "...########."
        };

        // Four camels and their driver walk along the crest, dark against the sky, lit at the edge by the sun.
        void Caravan(double t, Func<double, int> top)
        {
            for (int c = 0; c < 4; c++)
            {
                double cx = W + 40 - (t * 4.5) % (W + 140) + c * 15;
                if (cx < -14 || cx > W + 2) continue;
                int foot = top(cx + 6) + 1, y0 = foot - CamelShape.Length - 3;
                for (int j = 0; j < CamelShape.Length; j++)
                    for (int i = 0; i < CamelShape[j].Length; i++)
                    {
                        if (CamelShape[j][i] != '#') continue;
                        bool edge = i + 1 >= CamelShape[j].Length || CamelShape[j][i + 1] != '#' || j == 0 || CamelShape[j - 1][i] != '#';
                        ink = edge ? Hot : Glow; Set((int)cx + i, y0 + j, edge ? 0.55f : 0.03f);
                    }
                int step = (int)(Dance * 4 + c) % 2;                       // the legs walk
                foreach (int lx in step == 0 ? new[] { 4, 6, 9, 11 } : new[] { 3, 7, 8, 10 })
                    for (int j = 0; j < 3; j++) { ink = Glow; Set((int)cx + lx - (lx > 7 ? 1 : 0), y0 + CamelShape.Length + j, 0.03f); }
                if (c == 0) { ink = Glow; Rect((int)cx - 4, y0 + 1, 2, 7, 0.03f); Set((int)cx - 4, y0, 0.03f); ink = Hot; Set((int)cx - 3, y0 + 1, 0.5f); }      // the driver walks in front
            }
        }

        // ---------- thunderstorm: a dark anvil cloud against the last light, rain columns, a lonely farm ----------
        void Storm(Analyzer a, double t, float dt)
        {
            const int horizon = 47;
            double strike = Math.Max(0, 1 - (t - landFlash) / 0.6), inner = Kick;
            int innerAt = 50 + Hash(Count * 53) % 160;
            // the sky: dark above, a glowing strip low down where the storm has not arrived yet
            for (int y = 0; y < horizon + 2; y++)
                for (int x = 0; x < W; x++)
                {
                    double low = Math.Pow(y / (double)horizon, 5), warm = Math.Max(0, 1 - Math.Abs(x - 175) / 90.0) * low;
                    ink = Glow; Set(x, y, (float)((0.02 + 0.42 * low + 0.14 * warm + strike * 0.2) * Checker(x, y, 0.85)));
                }
            // the towers of the cloud grow with the music; on top they spread into an anvil
            double ease = 1 - Math.Exp(-dt * 6);
            Func<int, double> bell = x => Math.Exp(-Math.Pow((x - 128) / 75.0, 2));
            for (int x = 0; x < W; x++) Follow(land[0], x, Voice(a, x, 128) * 14, ease);
            Func<int, int> topOf = x => (int)Math.Round(31 - (5 + 20 * bell(x) + land[0][x] * bell(x)) - Rough(x * 0.08 + t * 0.03, 23) * 4);
            Func<int, int> bottomOf = x => (int)Math.Round(31 + Rough(x * 0.05 + t * 0.04, 41) * 4 + Math.Max(0, Math.Sin(x * 0.3 + t * 0.3)) * 1.5);
            Func<int, double> anvil = x => 3 + 5 * Math.Exp(-Math.Pow((x - 135) / 85.0, 2)) - (Math.Abs(x - 135) > 105 ? 99 : 0);
            for (int x = 8; x < W - 6; x++)
            {
                int top = topOf(x), bottom = bottomOf(x);
                double ends = Math.Min(1, Math.Min(x - 8, W - 6 - x) / 22.0), dx = x - innerAt, flicker = inner * Math.Exp(-dx * dx / 600.0);
                if (ends < 1) bottom = (int)(bottom - (1 - ends) * 12);
                for (int y = 2; y <= bottom; y++)
                {
                    bool tower = y >= top, roof = y <= anvil(x);
                    if (!tower && !roof) continue;
                    double edge = tower ? y - top : anvil(x) - y, g = GrainAt(x + (int)(t * 3), y * 2), g2 = GrainAt(x * 2 - (int)(t * 6), y + 11);
                    bool rim = tower && !roof && edge < 1.5 && bell(x) > 0.35;          // only the high tops catch the last light
                    double v = 0.03 + 0.06 * g + (rim ? 0.20 * bell(x) : 0) + (roof ? 0.04 * (4 - Math.Min(4, edge)) / 4 : 0) + flicker * 0.75 * g2 + strike * 0.4 * g;
                    if (bottom - y < 3) v *= 0.7;
                    ink = rim || v > 0.4 ? Silver : Glow; Set(x, y, (float)(Math.Min(0.95, v) * Checker(x, y, 0.75)));
                }
            }
            for (int i = 0; i < 9; i++)                                      // cauliflower domes on the towers
            {
                int px = 60 + i * 17 + (int)(Math.Sin(t * 0.2 + i) * 3); double r = 4 + Hash(i * 7) % 3 + land[0][px] * 0.25;
                Puff(px, topOf(px) + r * 0.6, r, 0.2 + strike * 0.4, 0);
            }
            // columns of rain under the cloud, dark against the light behind
            foreach (int c in new[] { 52, 96, 150, 196 })
            {
                double cx = c + Math.Sin(t * 0.15 + c) * 6;
                for (int y = bottomOf((int)cx) + 1; y < horizon + 2; y++)
                {
                    double slant = (y - 30) * 0.35;
                    for (int x = (int)(cx - 9 + slant); x <= cx + 9 + slant; x++)
                    {
                        if (x < 0 || x >= W) continue;
                        double fade = 1 - Math.Abs(x - cx - slant) / 9.0, streak = ((y * 3 + x * 7 - (int)(t * 70)) % 9 + 9) % 9 < 3 ? 1 : 0.4;
                        int at = y * W + x;
                        draw[at] = (float)(draw[at] * (1 - 0.6 * fade * streak) + 0.05 * fade * streak);
                    }
                }
            }
            // a strike reaches the ground on the loudest beats
            Func<int, int> hill = x => horizon - (int)(Rough(x * 0.025 + 5, 9) * 6);
            if (strike > 0.04)
            {
                double bx = 40 + landFork * 180;
                Bolt(bx, bottomOf((int)bx), hill((int)bx) + 2, (int)(landFork * 1000), (float)(0.45 + 0.55 * strike));
                ink = Silver; Glare(bx, hill((int)bx), 10, (float)strike);
            }
            // the land, black against the glow, its edge lit by it
            for (int x = 0; x < W; x++)
            {
                int top = hill(x);
                for (int y = top; y < H; y++) { ink = Glow; Set(x, y, (float)(0.05 * Checker(x, y, 0.5))); }
                ink = Glow; Set(x, top, (float)(0.28 + strike * 0.5));
            }
            Func<int, int> near = x => horizon + 6 - (int)(Rough(x * 0.03 + 1, 19) * 6);
            for (int x = 0; x < W; x++)
            {
                int top = near(x);
                for (int y = top; y < H; y++) { ink = Glow; Set(x, y, (float)(0.025 * Checker(x, y, 0.5))); }
                ink = Silver; Set(x, top, (float)(0.12 + strike * 0.6));
            }
            Tree(58, near(58), t, strike);
            Farm(190, near(190), t, strike);
            for (int i = 0; i < 70; i++)                                     // near drops, long and slanted
            {
                double p = Fraction(t * 2.6 + Hash(i * 5) % 1000 / 1000.0); int x0 = Hash(i * 11 + 3) % (W + 30);
                double x = x0 - p * 22, y = p * (H + 8) - 4;
                ink = Silver; Line(x, y, x - 2, y + 4, 0.30f + (float)strike * 0.3f);
            }
            ink = Glow;
        }

        // A lone tree; its crown leans with the gusts and the beat.
        void Tree(int x, int foot, double t, double flash)
        {
            double lean = 2.5 + Math.Sin(t * 1.3) * 1.5 + Sway;
            ink = Glow; for (int j = 0; j < 9; j++) { double off = lean * j * j / 81.0; Rect((int)(x + off), foot - j, 2, 1, 0.03f); }
            double cx = x + lean + 1, cy = foot - 15;
            for (int j = -7; j <= 6; j++)
                for (int i = -9; i <= 9; i++)
                {
                    double bend = lean * (1 - (j + 7) / 14.0) * 0.6, dx = (i - bend) / 9.0, dy = j / 7.0, d = dx * dx + dy * dy + (GrainAt(i * 4 + 20, j * 4) - 0.5) * 0.8;
                    if (d > 1) continue;
                    bool rim = d > 0.72 && j < 0;
                    ink = rim ? Silver : Glow; Set((int)(cx + i), (int)(cy + j), rim ? (float)(0.18 + flash * 0.6) : 0.03f);
                }
        }

        void Farm(int x, int foot, double t, double flash)
        {
            ink = Glow; Rect(x, foot - 8, 26, 9, 0.03f);
            for (int j = 0; j < 9; j++)                                      // the roof, its edge lit by the lightning
            {
                int l = x - 2 + j * 2, r = x + 28 - j * 2; if (l > r) break;
                ink = Glow; Rect(l, foot - 9 - j, r - l + 1, 1, 0.03f);
                ink = Silver; Set(l, foot - 9 - j, (float)(0.22 + flash * 0.6)); Set(r, foot - 9 - j, (float)(0.10 + flash * 0.4));
            }
            ink = Glow; Rect(x + 20, foot - 18, 3, 6, 0.03f);
            for (int i = 0; i < 10; i++) { double p = Fraction(t * 0.35 + i / 10.0); ink = Glow; Dot((int)(x + 21 + p * 14 + Math.Sin(p * 6 + t) * 1.5), (int)(foot - 19 - p * 9), (float)(0.22 * (1 - p))); }
            float warm = 0.75f + 0.2f * (float)Math.Sin(t * 9 + Math.Sin(t * 23)) + 0.1f * Kick;     // a fire inside
            ink = Hot; Rect(x + 5, foot - 6, 2, 2, warm); Rect(x + 15, foot - 5, 4, 5, warm * 0.9f); Glare(x + 17, foot - 1, 7, 0.2f);
            for (int i = 0; i < 6; i++) { ink = Glow; Rect(x + 26 + i * 6, foot - 4, 1, 4, 0.08f); }
            ink = Glow; Rect(x + 26, foot - 3, 32, 1, 0.08f);
        }

        // ---------- dragon castle: a castle on a rock under a huge moon, its windows lit by the music ----------
        void Citadel(Analyzer a, double t, float dt)
        {
            const int mx = 66, my = 18, mr = 13;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++) { ink = Glow; Set(x, y, (float)((0.02 + 0.10 * y / 48.0) * Checker(x, y, 0.6))); }
            Stars(t, 36, 46, 0.6f);
            ink = Silver; Glare(mx, my, mr + 10 + Kick * 3 + landPower * 6, (float)(0.22 + 0.3 * landPower));
            for (int y = -mr; y <= mr; y++)
                for (int x = -mr; x <= mr; x++)
                {
                    if (x * x + y * y > mr * mr) continue;
                    double g = GrainAt(x * 2 + 90, y * 2 + 30), shade = (x + y) / (double)mr * 0.08;
                    ink = Silver; Set(mx + x, my + y, (float)(0.62 + (g - 0.5) * 0.45 - shade));
                }
            // clouds drift past the moon; where they cross it their edges shine
            for (int k = 0; k < 3; k++)
            {
                int cy = new[] { 12, 20, 27 }[k];
                double length = 50 + k * 18, from = (t * (2 + k * 0.7) + k * 120) % (W + length + 60) - length - 30;
                for (int x = (int)from; x < from + length; x++)
                {
                    if (x < 0 || x >= W) continue;
                    double edge = Math.Min(x - from, from + length - x) / 10.0, moon = Math.Max(0, 1 - Math.Abs(x - mx) / 30.0);
                    int thick = edge > 1 ? 2 + (x + k) % 2 : 1;
                    for (int j = 0; j < thick; j++) { ink = Glow; Set(x, cy + j, 0.05f); }
                    if (moon > 0) { ink = Silver; Set(x, cy - 1, (float)(0.5 * moon * Math.Min(1, edge))); }
                }
            }
            // two ranges of mountains, the far one pale
            for (int x = 0; x < W; x++)
            {
                int far = 40 - (int)(Rough(x * 0.03 + 11, 5) * 16), mid = 48 - (int)(Rough(x * 0.045 + 3, 8) * 12);
                for (int y = far; y < mid; y++) { ink = Glow; Set(x, y, (float)(0.09 * Checker(x, y, 0.7))); }
                for (int y = mid; y < H; y++) { ink = Glow; Set(x, y, (float)(0.045 * Checker(x, y, 0.6))); }
                ink = Silver; Set(x, far, 0.18f); Set(x, mid, 0.12f);
            }
            for (int y = 45; y < 52; y++)                                    // mist in the valley
                for (int x = 0; x < W; x++) { double m = GrainAt(x + (int)(t * 3), y * 3) - 0.45; if (m > 0) { ink = Silver; Dot(x, y, (float)(m * 0.35 * Checker(x, y, 0))); } }
            // the dragon circles the castle: behind it on one side of the circle, before it on the other
            double turn = t * 0.33, depth = Math.Sin(turn), wx = 150 + Math.Cos(turn) * 118, wy = 16 + depth * 5 + Math.Sin(t * 1.1) * 2;
            int dir = Math.Sin(turn) > 0 ? -1 : 1;
            double size = 1.0 + 0.5 * (depth + 1) / 2;
            if (depth < 0) Wyrm(wx, wy, size, dir, t);
            Rock();
            Beams(a, t);
            Castle(a, t);
            Embers(a, t);
            if (depth >= 0) Wyrm(wx, wy, size, dir, t);
            for (int y = 57; y < H; y++)                                     // fog at the foot of the rock
                for (int x = 0; x < W; x++) { double m = GrainAt(x - (int)(t * 5), y * 4) - 0.4; if (m > 0) { ink = Silver; Dot(x, y, (float)(m * 0.4 * Checker(x, y, 0))); } }
            ink = Glow;
        }

        // The rock the castle stands on, and a smaller one across the gorge, joined by a bridge.
        void Rock()
        {
            for (int x = 112; x < 236; x++)
            {
                double u = (x - 112) / 124.0, top = u < 0.25 ? 64 - u / 0.25 * 26 : u > 0.85 ? 38 + (u - 0.85) / 0.15 * 26 : 38;
                top += (Rough(x * 0.2, 71) - 0.5) * 3;
                for (int y = (int)top; y < H; y++)
                {
                    double g = GrainAt(x * 2, y * 2), left = Math.Max(0, 1 - (x - 112) / 30.0);
                    ink = g > 0.62 ? Silver : Glow; Set(x, y, (float)((0.06 + 0.24 * Math.Max(0, g - 0.3) + 0.16 * left) * Checker(x, y, 0.7)));
                }
            }
            for (int x = 28; x < 86; x++)
            {
                double u = (x - 28) / 58.0, top = 64 - Math.Sin(u * Math.PI) * 22 + (Rough(x * 0.25, 33) - 0.5) * 3;
                for (int y = (int)top; y < H; y++) { double g = GrainAt(x * 2 + 50, y * 2); ink = Glow; Set(x, y, (float)((0.05 + 0.14 * Math.Max(0, g - 0.35)) * Checker(x, y, 0.7))); }
            }
            for (int x = 70; x < 132; x++)                                   // the bridge and its arches
            {
                ink = Silver; Set(x, 41, 0.45f); ink = Glow; Set(x, 42, 0.08f); Set(x, 43, 0.06f);
                int arch = (x - 70) % 15; double sag = Math.Sin(arch / 15.0 * Math.PI) * 5;
                for (int y = 44; y < 44 + 14 - sag; y++) if (arch < 2 || y < 46) { ink = Glow; Set(x, y, arch < 2 ? 0.07f : 0.05f); }
            }
        }

        // Towers and walls of different heights; the side facing the moon is lit; every window is a part of the sound.
        void Castle(Analyzer a, double t)
        {
            // left, right, top of the wall, height of the roof (0 = battlements)
            int[,] parts = { { 138, 215, 34, 0 }, { 146, 156, 22, 7 }, { 158, 170, 27, 5 }, { 170, 184, 9, 11 }, { 186, 195, 17, 8 }, { 200, 208, 26, 0 } };
            int window = 0;
            for (int p = 0; p < parts.GetLength(0); p++)
            {
                int l = parts[p, 0], r = parts[p, 1], top = parts[p, 2], roof = parts[p, 3];
                for (int x = l; x <= r; x++)
                    for (int y = top; y < 40; y++)
                    {
                        bool lit = x == l, seam = (y - top) % 4 == 3 || (x + (y - top) / 4 * 3) % 6 == 0;
                        ink = lit ? Silver : Glow; Set(x, y, lit ? 0.24f : x == l + 1 ? 0.13f : seam ? 0.05f : 0.10f);
                    }
                if (roof == 0) { ink = Silver; for (int x = l; x <= r; x++) { Set(x, top, 0.38f); if ((x - l) % 3 == 0) Set(x, top - 1, 0.38f); } }
                else
                {
                    double mid = (l + r) / 2.0, half = (r - l) / 2.0 + 1.5;
                    for (int j = 0; j < roof; j++)
                    {
                        double w = half * (1 - j / (double)roof);
                        for (int x = (int)Math.Round(mid - w); x <= mid + w; x++) { ink = Hot; Set(x, top - 1 - j, x < mid - w * 0.3 ? 0.55f : 0.22f); }
                    }
                    if (p == 3)                                            // a banner on the keep
                    {
                        int fy = top - roof - 5; ink = Silver; Rect((int)mid, fy, 1, 5, 0.6f);
                        ink = Hot; for (int i = 1; i < 7; i++) Rect((int)mid + i, fy + (int)Math.Round(Math.Sin(i * 0.9 - t * 7) * 0.8), 1, 2, 0.85f);
                    }
                }
                for (int y = top + 3; y < 37; y += 5)                       // the windows
                    for (int x = l + 3; x < r - 1; x += 5)
                    {
                        double level = Math.Min(1, a.Level[(window * 7) % 30] * 1.3);
                        ink = Hot; Rect(x, y, 1, 2, (float)(0.18 + 0.8 * level));
                        if (level > 0.75) { ink = Hot; Glare(x, y + 1, 3, (float)(level - 0.6)); }
                        window++;
                    }
            }
            // the gate glows on the beat
            ink = Hot; Rect(175, 34, 4, 6, 0.3f + 0.6f * Kick); ink = Glow; Rect(174, 33, 6, 1, 0.1f);
        }

        // Two lights on the keep sweep the sky with the music.
        void Beams(Analyzer a, double t)
        {
            for (int b = 0; b < 2; b++)
            {
                double angle = -Math.PI / 2 + (b == 0 ? -0.5 : 0.5) + Math.Sin(t * 0.7 + b * 2) * 0.35 + Sway * 0.08, v = 0.10 + 0.35 * a.Energy + 0.2 * Kick;
                int sx = b == 0 ? 172 : 190, sy = b == 0 ? 2 : 10;
                for (int r = 3; r < 70; r++)
                {
                    double half = 1 + r * 0.09, cx = sx + Math.Cos(angle) * r, cy = sy + 8 + Math.Sin(angle) * r;
                    for (double s = -half; s <= half; s += 1)
                    {
                        int x = (int)(cx - Math.Sin(angle) * s), y = (int)(cy + Math.Cos(angle) * s);
                        if (((x + y) & 1) == 0) { ink = Silver; Dot(x, y, (float)(v * (1 - r / 70.0) * (1 - Math.Abs(s) / (half + 1)))); }
                    }
                }
            }
        }

        // Sparks rise from the towers, as many and as fast as their part of the sound.
        void Embers(Analyzer a, double t)
        {
            int[] from = { 151, 164, 177, 190, 204 };
            for (int i = 0; i < 60; i++)
            {
                int tower = i % from.Length; double level = Math.Min(1, a.Level[(tower * 6 + 2) % 30] * 1.4);
                if (level < 0.15) continue;
                double p = Fraction(t * (0.5 + level) + Hash(i * 17) % 1000 / 1000.0), x = from[tower] + (Hash(i * 5) % 9 - 4) + Math.Sin(p * 6 + i) * 2, y = 28 - p * 30 * (0.6 + level);
                ink = p < 0.25 ? Silver : Hot; Dot((int)x, (int)y, (float)((1 - p) * level));
            }
        }

        // ---------- the sky of the storm at sea: a dark band of cloud, lit from within ----------
        void SeaCloud(double t, double flash, Analyzer a)
        {
            for (int x = 0; x < W; x++)
            {
                int bottom = (int)(11 + Rough(x * 0.03 + t * 0.05, 61) * 6 + Math.Max(0, Math.Sin(x * 0.3 + t * 0.6)) * 1.5);
                double voice = Voice(a, x, 128);
                for (int y = 0; y <= bottom; y++)
                {
                    double g = 0.6 * GrainAt(x / 2 + (int)(t * 3), y) + 0.4 * GrainAt(x + (int)(t * 6), y * 2), v = 0.05 + 0.18 * g * g + voice * 0.2 * g + flash * 0.45 * g;
                    if (bottom - y < 2) v *= 0.6;
                    ink = v > 0.4 ? Silver : Glow; Set(x, y, (float)(Math.Min(0.95, v) * Checker(x, y, 0.7)));
                }
                ink = Silver; Set(x, bottom + 1, (float)(0.08 + 0.2 * voice + flash * 0.4));
            }
        }

        // ---------- palm beach: a sun in layers and palms as dark silhouettes ----------
        void BeachSun(double cx, double cy, double r, double t)
        {
            ink = Hot; Glare(cx, cy, r + 14, 0.28f + 0.25f * Kick);
            for (int y = (int)(cy - r); y <= cy + r; y++)
            {
                double dy = y - cy, half = Math.Sqrt(Math.Max(0, r * r - dy * dy)), part = (dy + r) / (2 * r);
                if (part > 0.55 && ((int)((part - 0.55) * r * 2.2) % 3 == 0)) continue;          // the old sun of the beach films, cut by lines
                for (int x = (int)(cx - half); x <= cx + half; x++) { ink = part < 0.28 ? Silver : Hot; Set(x, y, (float)(0.98 - part * 0.3)); }
            }
            for (int k = 0; k < 3; k++)                                       // thin clouds in front of it
            {
                int cyk = (int)cy - 8 + k * 5; double length = 70 + k * 20, from = (t * (1.5 + k * 0.5) + k * 90) % (W + length + 40) - length - 20;
                for (int x = (int)from; x < from + length; x++) { if (x < 0 || x >= W) continue; double near = Math.Max(0, 1 - Math.Abs(x - cx) / 45.0); ink = Glow; Set(x, cyk, 0.07f); if (near > 0) { ink = Hot; Set(x, cyk + 1, (float)(0.6 * near)); } }
            }
        }

        void BeachPalm(double x, int ground, double tall, double lean, double t)
        {
            double tx = x, ty = ground;
            for (int i = 0; i <= (int)tall; i++)                              // the trunk, thick below, in rings
            {
                double k = i / tall; tx = x + (lean + Sway * 0.3) * k * k * tall * 0.24; ty = ground - i;
                int w = k < 0.3 ? 3 : 2;
                for (int j = 0; j < w; j++) { ink = Glow; Set((int)tx + j, (int)ty, i % 3 == 0 ? 0.10f : 0.03f); }
                ink = Hot; Set((int)tx + w, (int)ty, 0.30f);
            }
            double r = tall * 0.5;
            for (int n = 0; n < 8; n++)                                       // fronds: a rib with leaflets on both sides
            {
                double an = -Math.PI * (0.04 + n * 0.135), wind = Math.Sin(t * 1.6 + n) * 0.07 + Sway * 0.10;
                double px0 = tx, py0 = ty;
                for (int s = 1; s <= 12; s++)
                {
                    double q = s / 12.0, px = tx + Math.Cos(an + wind) * r * q, py = ty + Math.Sin(an + wind) * r * q * 0.7 + q * q * r * (0.62 - 0.25 * Kick);
                    double nx = -(py - py0), ny = px - px0, len = Math.Sqrt(nx * nx + ny * ny) + 1e-6, leaf = (1 - q) * 4.5 + 1;
                    nx /= len; ny /= len;
                    ink = Glow; Line(px0, py0, px, py, 0.03f);
                    Line(px, py, px + nx * leaf + (px - px0) * 0.6, py + ny * leaf + (py - py0) * 0.6, 0.03f);
                    Line(px, py, px - nx * leaf + (px - px0) * 0.6, py - ny * leaf + (py - py0) * 0.6, 0.03f);
                    ink = Hot; Dot((int)(px - nx * leaf), (int)(py - ny * leaf), 0.22f);
                    px0 = px; py0 = py;
                }
            }
            ink = Glow;
        }

        // ---------- moon base: rough hills in hard light, a dish that sends to the beat ----------
        void MoonHills(Analyzer a, double t, int ground, double ease)
        {
            for (int x = 0; x < W; x++) Follow(land[0], x, Voice(a, x, 84) * 6, ease);
            for (int layer = 0; layer < 2; layer++)
                for (int x = 0; x < W; x++)
                {
                    Func<int, double> h = xx => layer == 0 ? 14 + Rough(xx * 0.02, 91) * 22 + Rough(xx * 0.08, 92) * 5 : 4 + Rough(xx * 0.035, 93) * 12 + Rough(xx * 0.12, 94) * 3 + land[0][Math.Max(0, Math.Min(W - 1, xx))];
                    int top = ground - (int)h(x); double slope = h(x + 2) - h(x - 2);          // the sun stands on the left
                    for (int y = Math.Max(0, top); y < ground; y++)
                    {
                        double g = GrainAt(x * 2 + layer * 40, y * 2), lit = Math.Max(0, Math.Min(1, 0.45 + slope * 0.18)), skin = Math.Exp(-(y - top) / 4.0);
                        double v = 0.07 + (lit * lit * 0.55 - 0.04) * skin + (g - 0.5) * 0.10 + (g > 0.72 ? 0.06 : 0);          // rocks catch the light here and there
                        if (layer == 0) v *= 0.6;
                        ink = v > 0.35 ? Silver : Glow; Set(x, y, (float)Math.Max(0.02, v));
                    }
                    if (top >= 0) { ink = Silver; Set(x, top, (float)((layer == 0 ? 0.35 : 0.7) * Math.Max(0.15, Math.Min(1, 0.45 + slope * 0.18)))); }
                }
        }

        void DishWaves(int x, int y, double t)
        {
            for (int k = 0; k < 3; k++)
            {
                double age = Fraction(t * 0.8 + k / 3.0), r = 3 + age * 26, v = (1 - age) * (0.25 + 0.6 * Kick);
                for (int i = -8; i <= 8; i++) { double an = -Math.PI / 2 - 0.5 + i * 0.06; ink = Silver; Dot((int)(x + Math.Cos(an) * r), (int)(y + Math.Sin(an) * r * 0.8), (float)v); }
            }
        }

        // A dragon seen from the side, dark against the sky with a moonlit edge; its wings beat, it breathes fire on the bass.
        void Wyrm(double x, double y, double s, int dir, double t)
        {
            double flap = Math.Sin(Dance * 5.0);
            Action<int> wing = far => {
                double lift = (-flap * 14 - 3) * s * (far == 1 ? 0.8 : 1), sx = x - dir * (9 + far * 3) * s, sy = y;
                double[] px = { sx, sx - dir * 3 * s, sx - dir * 17 * s, sx - dir * 14 * s, sx - dir * 9 * s, sx - dir * 5 * s };
                double[] py = { sy, sy + lift, sy + lift * 0.75 + 3 * s, sy + lift * 0.3 + 4 * s, sy + 4 * s, sy + 2 * s };
                ink = Hot; Polygon(px, py, far == 1 ? 0.14f : 0.30f);
                ink = Silver; float v = far == 1 ? 0.30f : 0.65f;
                Line(px[0], py[0], px[1], py[1], v); Line(px[1], py[1], px[2], py[2], v); Line(px[1], py[1], px[3], py[3], v * 0.6f); Line(px[1], py[1], px[4], py[4], v * 0.5f);
            };
            wing(1);
            for (int i = 0; i <= 44; i++)                                    // from the head to the tip of the tail
            {
                double u = i / 44.0, bx = x - dir * u * 36 * s, by = y + Math.Sin(u * 5 - t * 3) * 2.2 * s * u - (u < 0.18 ? (0.18 - u) * 10 * s : 0);
                double r = (u < 0.14 ? 1.1 : u < 0.5 ? 1.1 + Math.Sin((u - 0.14) / 0.36 * Math.PI) * 2.3 : Math.Max(0.3, 2.0 - (u - 0.5) * 3.6)) * s;
                for (int j = (int)Math.Floor(-r); j <= r; j++) { bool rim = j == (int)Math.Floor(-r); ink = rim ? Silver : Hot; Set((int)bx, (int)(by + j), rim ? 0.7f : (float)(0.75 - 0.45 * (j + r) / (2 * r + 1))); }
                if (i % 5 == 0 && u > 0.15 && u < 0.8) { ink = Silver; Set((int)bx, (int)(by - r) - 1, 0.55f); }
            }
            double hx = x + dir * 2 * s, hy = y - 1.8 * s;
            ink = Hot; Rect((int)Math.Min(hx, hx + dir * 4 * s), (int)hy - 1, (int)(4 * s) + 1, 3, 0.7f);
            ink = Silver; Line(hx - dir * 1, hy - 2, hx - dir * 5 * s, hy - 4 * s, 0.7f); Set((int)hx + dir, (int)hy - 1, 1f);
            wing(0);
            double tx = x - dir * 36 * s, ty = y + Math.Sin(5 - t * 3) * 2.2 * s;
            ink = Hot; Line(tx, ty, tx - dir * 3, ty - 2, 0.7f); Line(tx, ty, tx - dir * 3, ty + 2, 0.7f);
            double burst = Math.Max(0, 1 - (t - landFlash) / 0.7), breath = Math.Max(Math.Max(0, landPower - 0.22) * 1.8, burst * 1.3);      // a long flame on every strong beat
            if (breath > 0.04)
                for (int i = 0; i < 110; i++)
                {
                    double q = Fraction(t * 2.6 + Hash(i * 7) % 1000 / 1000.0), side = Hash(i * 11) % 1000 / 500.0 - 1, far = q * (12 + Math.Min(1, breath) * 36) * s;
                    ink = q < 0.3 ? Silver : Hot; float v = (float)((1 - q * 0.7) * Math.Min(1, 0.45 + breath));
                    int px = (int)(hx + dir * (5 * s + far)), py = (int)(hy + 1 + far * 0.25 + side * far * 0.16);
                    Dot(px, py, v); Dot(px + dir, py, v * 0.7f);
                }
        }
    }
}
