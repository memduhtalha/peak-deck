// Cities at night: Istanbul, New York and Tokyo here, Paris, London and Berlin in Europe.cs.
// Every city is a wide panorama the camera glides along; "at" turns a place in the panorama into a
// column of the display.
using System;

namespace RetroDeck
{
    public partial class Oel
    {
        public static readonly string[] CityStyles = { "Istanbul", "New York", "Tokyo|Tokio", "Paris", "London", "Berlin", "World tour|Weltreise" };
        const int TourStop = 30;                    // seconds in each city of the world tour
        int tourCity = -1;
        double tourSince;

        void City(Analyzer a, double t)
        {
            int k = style % CityStyles.Length;
            bool tour = k == 6;
            if (tour)
            {
                k = (int)(t / TourStop) % 6;
                if (k != tourCity) { if (tourCity >= 0) Wipe(); tourCity = k; tourSince = t; }
            }
            else tourCity = -1;
            double glide = 0.5 - 0.5 * Math.Cos(t * 0.075);          // there and back in about 84 seconds
            if (k == 1) NewYork(a, t, glide * 140);
            else if (k == 2) Tokyo(a, t, glide * 124);
            else if (k == 3) Paris(a, t, glide * 124);
            else if (k == 4) London(a, t, glide * 134);
            else if (k == 5) Berlin(a, t, glide * 134);
            else Istanbul(a, t, glide * 130);
            ink = Glow;
            if (!tour || t - tourSince > 4) return;
            double come = Ease((t - tourSince - 0.4) / 0.5) * (1 - Ease((t - tourSince - 3.4) / 0.5));
            if (come <= 0.02) return;
            for (int i = 0; i < W * 21; i++) draw[i] *= (float)(1 - 0.88 * come * Math.Min(1, (21 - i / W) / 4.0));      // the sky steps back
            ChromeCenter(Text(Lang.T(CityStyles[k]).ToUpperInvariant(), 14, true), 3, come, (t - tourSince) * 130);
        }

        // ---------- tools ----------
        // A small picture from letters. Space: nothing, '.': black, '-', '+', '#': the current ink,
        // s S: silver, r R: hot, g G: the colour of the display.
        void Stamp(string[] rows, int x, int y, float v)
        {
            byte before = ink;
            for (int j = 0; j < rows.Length; j++)
                for (int i = 0; i < rows[j].Length; i++)
                {
                    char c = rows[j][i];
                    if (c == ' ') continue;
                    ink = c == 's' || c == 'S' ? Silver : c == 'r' || c == 'R' ? Hot : c == 'g' || c == 'G' ? Glow : before;
                    Set(x + i, y + j, v * (c == '.' ? 0f : c == '-' ? 0.26f : c == '+' || c == 's' || c == 'r' || c == 'g' ? 0.52f : 0.96f));
                }
            ink = before;
        }

        // A wall lit from below.
        void Wall(int x, int y, int w, int h, double top, double bottom)
        {
            for (int j = 0; j < h; j++) Rect(x, y + j, w, 1, (float)(top + (bottom - top) * j / Math.Max(1, h - 1)));
        }

        // A dome on its base line, with ribs and a bright edge.
        void Dome(double cx, int foot, double half, double tall, double v)
        {
            for (int j = 0; j <= (int)tall; j++)
            {
                double w = half * Math.Sqrt(Math.Max(0, 1 - j * j / (tall * tall + 0.5)));
                int l = (int)Math.Round(cx - w), r = (int)Math.Round(cx + w);
                for (int x = l; x <= r; x++)
                {
                    double u = w < 1 ? 0 : Math.Max(-1, Math.Min(1, (x - cx) / w));
                    double shade = 0.30 + 0.36 * Math.Max(0, 1 - Math.Abs(u + 0.35) * 1.3) - 0.12 * j / tall;
                    if (half > 9 && Math.Abs(Math.Sin(Math.Asin(u) * 5)) < 0.16) shade *= 0.6;
                    Set(x, foot - j, (float)(v * shade));
                }
                Set(l, foot - j, (float)(v * 0.85)); Set(r, foot - j, (float)(v * 0.55));
            }
        }

        // Houses in the distance. Their windows blink in turn with the beat, levels lift the roofs.
        void Houses(Analyzer a, double scroll, int seed, int ground, int cell, int low, int spread, float rim, float windows, double dance)
        {
            int first = (int)Math.Floor(scroll / cell);
            for (int k = first; k <= first + W / cell + 1; k++)
            {
                int h = Hash(k * 37 + seed * 811), bw = cell - h % 3, x = (int)Math.Floor(k * cell - scroll);
                int tall = low + h / 7 % Math.Max(1, spread) + (int)(a.Level[(k * 5 % 32 + 32) % 32] * dance);
                Rect(x, ground - tall, bw, tall, 0f);
                ink = Glow;
                Rect(x, ground - tall, bw, 1, rim); Rect(x, ground - tall, 1, tall, rim * 0.5f);
                for (int wy = ground - tall + 2; wy < ground - 1; wy += 2)
                    for (int wx = 2; wx < bw - 1; wx += 2)
                    {
                        int wh = Hash(k * 613 + wx * 71 + (ground - wy) * 37 + seed);
                        bool now = wh % 9 == Count % 9;
                        if (wh % 4 != 0 && !now) continue;
                        ink = wh % 5 == 0 ? Silver : Glow;
                        Set(x + wx, wy, (wh % 4 == 0 ? windows * (0.55f + wh % 3 * 0.2f) : 0.05f) + (now ? 0.45f * Kick : 0));
                    }
                ink = Glow;
            }
        }

        // Everything above the water line again, upside down and torn by waves.
        void Mirror(int water, double t, float strength)
        {
            for (int y = water; y < H; y++)
            {
                int d = y - water, from = water - 1 - (int)(d * 2.1);
                double deep = 1 - d / (double)(H - water + 5);
                for (int x = 0; x < W; x++)
                {
                    int sx = x + (int)Math.Round(Math.Sin(y * 1.9 + t * 2.1) * (0.4 + d * 0.16) + Math.Sin(x * 0.11 + y * 0.8 - t * 1.4) * 0.8);
                    float v = sx < 0 || sx >= W || from < 0 ? 0 : draw[from * W + sx];
                    ink = v > 0 ? tone[from * W + sx] : Glow;
                    double ripple = 0.62 + 0.38 * Math.Sin(y * 2.3 - t * 2.6 + x * 0.07);
                    v = (float)(v * strength * deep * ripple);
                    double glint = Math.Sin(x * 0.23 + y * 1.7 + t * 1.1) * Math.Sin(x * 0.071 - y * 0.9 - t * 0.7);
                    if (glint > 0.72) v = Math.Max(v, (float)(0.14 + 0.30 * (glint - 0.72) / 0.28 + 0.12 * Kick));
                    Set(x, y, v);
                }
            }
            ink = Glow;
            Rect(0, water, W, 1, 0.20f);
        }

        void Gull(double x, double y, double flap, float v)
        {
            int up = (int)Math.Round(Math.Sin(flap) * 1.6), cx = (int)x, cy = (int)y, bend = up > 0 ? 1 : 0;
            ink = Silver;
            Dot(cx, cy, v);
            for (int s = -1; s <= 1; s += 2) { Dot(cx + s, cy - bend, v * 0.9f); Dot(cx + s * 2, cy - up, v * 0.8f); Dot(cx + s * 3, cy - up + 1 - bend, v * 0.5f); }
            ink = Glow;
        }

        // Lights of cars running along a level road, both ways.
        void Traffic(int x0, int x1, int y, double t, double run)
        {
            for (int i = 0; i < 16; i++)
            {
                bool away = i % 2 == 0;
                int x = x0 + (int)(Fraction(Hash(i * 13 + 5) % 997 / 997.0 + (away ? 1 : -1) * t * run * (0.8 + i % 5 * 0.1)) * (x1 - x0));
                ink = away ? Hot : Silver;
                Set(x, y, 0.95f); Set(x + (away ? -1 : 1), y, 0.4f);
            }
            ink = Glow;
        }

        void Wake(int x, int y, int step, int count)
        {
            ink = Silver;
            for (int i = 0; i < count; i++) Dot(x + i * step, y + i % 2, 0.5f * (1 - i / (float)count));
        }

        // ---------- Istanbul ----------
        void Istanbul(Analyzer a, double t, double cam)
        {
            const int water = 50;
            Func<double, int> at = p => (int)Math.Round(p - cam);
            Stars(t, 24, 46, 0.75f);
            Moon((int)(206 - cam * 0.10), 12, 8, 0.95f);
            for (int x = 0; x < W; x++)                               // the hills with their houses
            {
                double p = x + cam * 0.6;
                int top = (int)(43 - 5 * Math.Sin(p * 0.021 + 0.4) - 2.5 * Math.Sin(p * 0.053) - 1.2 * Math.Sin(p * 0.31));
                for (int y = top; y < water; y++)
                {
                    int h = Hash((int)p * 7 + y * 131);
                    Set(x, y, y == top ? 0.22f : h % 11 == 0 ? 0.34f : h % 17 == Count % 17 ? 0.10f + 0.4f * Kick : 0.03f);
                }
            }
            Galata(at(172), water);
            Mosque(at(80), water, a);
            Bosporus(at, a, t, water);
            Mirror(water, t, 0.62f);
            MaidenTower((int)(206 - cam * 1.12), water + 3, t);
            Ferry((int)(t * 7.5 % 360) - 52, water + 5, t, a);
        }

        void Minaret(int x, int foot, int tall)
        {
            ink = Silver;
            int top = foot - tall;
            Wall(x, top + 8, 2, tall - 8, 0.50, 0.85);
            Rect(x, top + 2, 2, 6, 0.42f); Set(x, top, 0.7f); Set(x, top + 1, 0.6f);          // the pointed cap
            ink = Glow;
            foreach (int ring in new[] { 10, 18 })
                if (ring < tall - 4) { Rect(x - 1, top + ring, 4, 1, 0.95f); Rect(x - 1, top + ring + 1, 4, 1, 0.35f); }
        }

        void Mosque(int cx, int foot, Analyzer a)
        {
            Minaret(cx - 47, foot, 35); Minaret(cx + 45, foot, 35);
            ink = Silver;                                             // a dome above half domes above the hall
            Dome(cx, foot - 22, 13, 12, 0.95);
            Rect(cx - 13, foot - 22, 27, 2, 0.55f);
            ink = Glow;
            for (int i = -12; i <= 12; i += 3) Rect(cx + i, foot - 22, 1, 2, 0.5f + 0.5f * a.Level[i + 12]);
            ink = Silver;
            Dome(cx - 16, foot - 15, 9, 7, 0.8); Dome(cx + 16, foot - 15, 9, 7, 0.8); Dome(cx, foot - 14, 15, 6, 0.9);
            Dome(cx - 27, foot - 12, 4, 4, 0.75); Dome(cx + 27, foot - 12, 4, 4, 0.75);
            Wall(cx - 31, foot - 13, 63, 13, 0.30, 0.72);
            Rect(cx - 31, foot - 13, 63, 1, 0.8f);
            ink = Glow;
            for (int i = -28; i <= 28; i += 4)                       // two rows of windows, the lower ones arched
            {
                float now = ((i + 28) / 4 + Count) % 4 == 0 ? Kick : 0;
                Rect(cx + i, foot - 10, 1, 2, 0.75f + 0.25f * now);
                Rect(cx + i - 1, foot - 5, 3, 5, 0.04f); Set(cx + i, foot - 6, 0.04f); Set(cx + i, foot - 2, 0.5f + 0.5f * now);
            }
            Rect(cx, foot - 38, 1, 4, 0.9f); Set(cx - 1, foot - 39, 0.9f); Set(cx + 1, foot - 39, 0.9f);      // the crescent
            Minaret(cx - 35, foot, 44); Minaret(cx + 33, foot, 44);
        }

        void Galata(int cx, int foot)
        {
            ink = Silver;
            Wall(cx - 6, foot - 21, 13, 21, 0.38, 0.75);
            Rect(cx - 6, foot - 21, 1, 21, 0.9f); Rect(cx + 4, foot - 21, 3, 21, 0.22f);
            for (int y = foot - 17; y < foot - 1; y += 5) for (int i = -3; i <= 3; i += 3) Rect(cx + i, y, 1, 2, 0.02f);
            Rect(cx - 7, foot - 23, 15, 2, 0.9f);
            ink = Glow;
            Rect(cx - 6, foot - 26, 13, 3, 0.35f);
            for (int i = -5; i <= 5; i += 2) Rect(cx + i, foot - 26, 1, 3, 0.95f);
            ink = Silver;
            for (int j = 0; j < 11; j++) { int w = (int)Math.Round(7 * (1 - j / 11.0)); Rect(cx - w, foot - 27 - j, w * 2 + 1, 1, 0.34f); Set(cx - w, foot - 27 - j, 0.75f); }
            Rect(cx, foot - 41, 1, 4, 0.8f);
            ink = Glow;
        }

        // The bridge over the Bosporus: every hanger is a meter.
        void Bosporus(Func<double, int> at, Analyzer a, double t, int water)
        {
            const int deck = 39, top = 8;
            const double left = 234, right = 346;
            Func<double, double> cable = p => p < left ? deck - 1 - (deck - 1 - top) * Math.Max(0, (p - 196) / (left - 196)) : p > right ? deck - 1 - (deck - 1 - top) * Math.Max(0, (410 - p) / (410 - right))
                : 34 - (34 - top) * Math.Pow((p - (left + right) / 2) / ((right - left) / 2), 2);
            for (int p = 200; p < 408; p += 4)
            {
                int x = at(p);
                if (x < 0 || x >= W) continue;
                float level = a.Level[Math.Abs(p - 290) / 4 % 32];
                for (int y = (int)cable(p); y < deck; y++)
                {
                    bool lit = deck - y <= 2 + level * 30;
                    ink = lit && deck - y > 22 ? Hot : Glow;
                    Set(x, y, lit ? 0.55f + 0.35f * Kick : 0.13f);
                }
            }
            ink = Silver;
            for (int p = 190; p < 412; p++) Line(at(p - 1), cable(p - 1), at(p), cable(p), (p + (int)(t * 12)) % 6 == 0 ? 1f : 0.6f);
            int x0 = at(186), x1 = at(420);
            Rect(x0, deck, x1 - x0, 2, 0.45f); Rect(x0, deck, x1 - x0, 1, 0.85f);
            Traffic(x0, x1, deck - 1, t, 0.05);
            foreach (double leg in new[] { left, right })
            {
                int x = at(leg);
                ink = Silver;
                Wall(x - 2, top - 2, 2, water - top + 2, 0.6, 0.9); Wall(x + 2, top - 2, 2, water - top + 2, 0.4, 0.6);
                foreach (int y in new[] { top, 20, 31 }) Rect(x - 2, y, 6, 2, 0.8f);
                ink = Hot;
                if (t * 0.8 % 1 < 0.5) { Set(x - 1, top - 4, 1f); Set(x + 2, top - 4, 1f); }
            }
            ink = Glow;
        }

        void MaidenTower(int x, int y, double t)
        {
            ink = Silver;
            Rect(x - 12, y + 1, 25, 2, 0.30f); Rect(x - 9, y, 19, 1, 0.5f);
            Wall(x - 8, y - 5, 10, 5, 0.45, 0.8); Rect(x - 8, y - 6, 10, 1, 0.9f);
            Wall(x + 2, y - 13, 6, 13, 0.5, 0.9); Rect(x + 1, y - 14, 8, 1, 0.95f);
            Rect(x + 3, y - 17, 4, 3, 0.2f); Dome(x + 4.5, y - 18, 2, 2, 0.9); Rect(x + 4, y - 23, 1, 3, 0.7f);
            ink = Glow;
            for (int i = 0; i < 3; i++) Rect(x - 6 + i * 3, y - 4, 1, 2, 0.95f);
            Rect(x + 4, y - 10, 2, 2, 0.95f);
            double turn = Math.Sin(t * 0.9);                          // the lamp looks round
            if (turn <= 0) return;
            Rect(x + 4, y - 16, 2, 1, 1f);
            for (int i = 0; i < 26; i++) { float v = (float)(turn * 0.4 * (1 - i / 26.0)); Dot(x + 8 + i, y - 16 + i / 9, v); Dot(x + 1 - i, y - 16 + i / 9, v); }
        }

        void Ferry(int x, int y, double t, Analyzer a)
        {
            y += (int)Math.Round(Math.Sin(t * 1.2) * 0.6);
            ink = Silver;
            for (int i = 0; i < 14; i++)                              // smoke drifts back from the funnel
            {
                double age = Fraction(t * 0.22 + i / 14.0), px = x + 20 - age * 34, py = y - 15 - age * 11 + Math.Sin(age * 9 + i) * 1.2;
                Dot((int)px, (int)py, (float)(0.5 * (1 - age))); Dot((int)px + 1, (int)py, (float)(0.36 * (1 - age))); Dot((int)px, (int)py - 1, (float)(0.30 * (1 - age)));
            }
            Polygon(new double[] { x, x + 50, x + 45, x + 5 }, new double[] { y - 2, y - 2, y + 4, y + 4 }, 0.20f);
            Rect(x, y - 2, 50, 1, 0.95f);
            Rect(x + 4, y - 6, 41, 4, 0.75f); Rect(x + 8, y - 10, 32, 4, 0.85f); Rect(x + 8, y - 11, 33, 1, 1f); Rect(x + 4, y - 7, 42, 1, 1f);
            Rect(x + 31, y - 13, 7, 2, 0.8f); Rect(x + 32, y - 13, 5, 1, 0.1f);
            ink = Glow;
            for (int i = 0; i < 12; i++) Rect(x + 6 + i * 3, y - 5, 2, 2, 0.25f + 0.75f * a.Level[i * 2]);
            for (int i = 0; i < 10; i++) Rect(x + 10 + i * 3, y - 9, 2, 2, 0.25f + 0.75f * a.Level[i * 2 + 5]);
            ink = Hot;
            Rect(x + 19, y - 16, 5, 5, 0.85f); ink = Silver; Rect(x + 19, y - 17, 5, 1, 0.2f); Rect(x + 19, y - 14, 5, 1, 0.9f);
            Wake(x - 2, y + 3, -2, 14);
            for (int i = 0; i < 5; i++)                               // gulls want their simit
                Gull(x + 2 + i * 9 + Math.Sin(t * 0.7 + i * 2) * 8, y - 21 - i % 3 * 4 + Math.Sin(t * 1.1 + i * 1.7) * 3, t * 7 + i * 2, 0.85f);
        }

        // ---------- New York ----------
        static readonly string[] Lady = { "    G    ", "   GGG   ", "    S    ", "    S    ", "    S s  ", "    SsSs ", "    SSS  ", "     SSs ", "     SSs ", "    SSSss", "    SSSsS", "    SSsSS", "    SSsS ", "    SsSS ", "    SsSS ", "   SSsSS ", "   SsSsS ", "   SsSsS ", "   SsSsSs" };
        static readonly string[] Taxi = { "   SS   ", "  ####  ", " #.##.# ", "########", "#S####R#", " .-  .- " };

        void NewYork(Analyzer a, double t, double cam)
        {
            const int water = 51;
            Func<double, int> at = p => (int)Math.Round(p - cam);
            Stars(t, 22, 40, 0.7f);
            Moon((int)(64 - cam * 0.06), 10, 7, 0.85f);
            Plane(t, 6);
            Houses(a, cam * 0.55, 3, water, 11, 12, 15, 0.16f, 0.22f, 2);
            // the towers everybody knows, between blocks whose windows climb with the music
            int[] place = { 62, 76, 91, 128, 143, 157, 198, 235, 250, 264, 282 }, wide = { 12, 13, 14, 13, 12, 13, 12, 13, 12, 15, 14 }, high = { 18, 25, 21, 27, 22, 30, 24, 28, 21, 26, 19 };
            for (int i = 0; i < place.Length; i++) Block(at(place[i]), water, wide[i], high[i], a, i);
            WorldTrade(at(116), water);
            Empire(at(184), water, a);
            Chrysler(at(222), water, a);
            Liberty(at(26), water);
            Brooklyn(at, a, t, water);
            Mirror(water, t, 0.55f);
            ink = Silver;                                             // a tug pulls along
            int x = 270 - (int)(t * 6 % 320), y = water + 6;
            Polygon(new double[] { x, x + 22, x + 20, x + 3 }, new double[] { y, y, y + 4, y + 4 }, 0.24f); Rect(x, y, 22, 1, 0.9f);
            Rect(x + 6, y - 4, 9, 4, 0.7f); Rect(x + 9, y - 7, 2, 3, 0.4f); ink = Glow; Rect(x + 7, y - 3, 2, 2, 1f); Rect(x + 11, y - 3, 2, 2, 1f);
            ink = Hot; Set(x + 1, y - 1, 1f);
            Wake(x + 24, y + 3, 2, 10);
            ink = Glow;
        }

        void Block(int x, int ground, int w, int tall, Analyzer a, int seed)
        {
            Rect(x, ground - tall, w, tall, 0f);
            ink = Silver;
            Rect(x, ground - tall, w, 1, 0.55f); Rect(x, ground - tall, 1, tall, 0.35f);
            if (seed % 3 == 0) { Rect(x + 3, ground - tall - 3, 4, 3, 0.18f); Rect(x + 3, ground - tall - 4, 4, 1, 0.4f); }
            else if (seed % 3 == 1) Rect(x + w / 2, ground - tall - 5, 1, 5, 0.4f);
            for (int wx = 2; wx < w - 2; wx += 3)
            {
                float level = a.Level[(seed * 5 + wx) % 32];
                for (int wy = 3; wy < tall - 1; wy += 3)
                {
                    bool lit = tall - wy <= level * tall * 1.05;
                    ink = lit && wy < 6 ? Hot : Glow;
                    Rect(x + wx, ground - tall + wy, 2, 2, lit ? 0.85f : Hash(seed * 97 + wx * 13 + wy) % 4 == 0 ? 0.34f : 0.07f);
                }
            }
            ink = Glow;
        }

        void WorldTrade(int cx, int foot)
        {
            ink = Silver;
            for (int j = 0; j < 39; j++)
            {
                int w = 6 - j / 13, y = foot - 1 - j, fold = (int)(w * (1 - 2 * j / 39.0));       // the facets meet along a slanting edge
                Rect(cx - w, y, w * 2 + 1, 1, 0.10f);
                Rect(cx - w, y, Math.Max(1, w + fold), 1, 0.30f + 0.12f * (y % 2));
                Set(cx + fold, y, 0.95f); Set(cx - w, y, 0.75f); Set(cx + w, y, 0.4f);
            }
            Rect(cx, foot - 49, 1, 10, 0.75f); Rect(cx - 1, foot - 41, 3, 2, 0.9f);
            ink = Hot; Set(cx, foot - 50, 0.35f + 0.65f * Kick);
            ink = Glow;
        }

        void Empire(int cx, int foot, Analyzer a)
        {
            int[] step = { 11, 8, 6, 4 }, up = { 8, 14, 31, 35 };
            int from = 0;
            for (int s = 0; s < 4; s++)
            {
                for (int j = from; j < up[s]; j++)
                {
                    int y = foot - 1 - j;
                    ink = Silver;
                    Rect(cx - step[s], y, step[s] * 2 + 1, 1, 0.12f);
                    Set(cx - step[s], y, 0.75f); Set(cx + step[s], y, 0.45f);
                    ink = Glow;
                    for (int i = -step[s] + 2; i <= step[s] - 2; i += 2) if (j % 3 != 2) Set(cx + i, y, j < a.Level[Math.Abs(i) * 2 + 1] * 40 ? 0.78f : 0.18f);
                }
                ink = Silver; Rect(cx - step[s], foot - 1 - up[s], step[s] * 2 + 1, 1, 0.9f);
                from = up[s];
            }
            ink = Glow;                                               // the crown glows with the bass
            Rect(cx - 3, foot - 40, 7, 4, 0.5f + 0.5f * Kick); Rect(cx - 2, foot - 42, 5, 2, 0.6f + 0.4f * Kick); Rect(cx - 1, foot - 44, 3, 2, 0.8f);
            ink = Silver; Rect(cx, foot - 50, 1, 6, 0.9f);
            ink = Glow;
        }

        void Chrysler(int cx, int foot, Analyzer a)
        {
            ink = Silver;
            Rect(cx - 6, foot - 26, 13, 26, 0.10f); Rect(cx - 6, foot - 26, 1, 26, 0.7f); Rect(cx + 6, foot - 26, 1, 26, 0.4f);
            ink = Glow;
            for (int i = -4; i <= 4; i += 2) for (int j = 1; j < 25; j++) if (j % 3 != 0) Set(cx + i, foot - j, j < a.Level[(i + 4) * 3 + 4] * 30 ? 0.75f : 0.2f);
            for (int s = 0; s < 4; s++)                               // the sunburst of arches
            {
                double half = 6.5 - s * 1.5;
                int foot2 = (int)(foot - 26 - s * 3.2);
                ink = Silver;
                for (int j = 0; j < 6; j++)
                {
                    double w = half * Math.Sqrt(Math.Max(0, 1 - j * j / 30.0));
                    int l = (int)Math.Round(cx - w), r = (int)Math.Round(cx + w);
                    Rect(l, foot2 - j, r - l, 1, 0.14f); Set(l, foot2 - j, 1f); Set(r, foot2 - j, 0.8f);
                }
                ink = Glow;
                for (int i = -1; i <= 1; i++) if (Math.Abs(i) * 3 < half - 1) Set(cx + i * 3, foot2 - 1, 0.6f + 0.4f * Kick);
            }
            ink = Silver; Line(cx, foot - 49, cx, foot - 39, 0.95f);
            ink = Glow;
        }

        void Liberty(int cx, int foot)
        {
            ink = Silver;
            Wall(cx - 12, foot - 4, 25, 4, 0.35, 0.6); Rect(cx - 12, foot - 4, 25, 1, 0.8f);
            Wall(cx - 6, foot - 8, 13, 4, 0.4, 0.7); Wall(cx - 4, foot - 16, 9, 8, 0.45, 0.8); Rect(cx - 5, foot - 17, 11, 1, 0.95f);
            Rect(cx - 1, foot - 13, 3, 4, 0.1f);
            Stamp(Lady, cx - 5, foot - 36, 1f);
            ink = Glow;
            Glare(cx - 1, foot - 35, 5 + Kick * 4, 0.35f + 0.5f * Kick);
        }

        void Brooklyn(Func<double, int> at, Analyzer a, double t, int water)
        {
            const int deck = 40, top = 12;
            const double one = 318, two = 452;
            Func<double, double> cable = p => p < one ? deck - (deck - top) * Math.Pow(Math.Max(0, (p - 262) / (one - 262)), 1.25) : 35 - (35 - top) * Math.Pow((p - (one + two) / 2) / ((two - one) / 2), 2);
            ink = Silver;
            for (int i = 1; i < 11; i++)                              // the fan of stays
            {
                float v = 0.17f + 0.35f * a.Level[i * 2] + 0.15f * Kick;
                Line(at(one), top + 2, at(one - i * 4.6), deck, v);
                Line(at(one), top + 2, at(one + i * 5.4), deck, v);
            }
            ink = Glow;
            for (int p = 268; p < 400; p += 5) { int x = at(p); for (int y = (int)cable(p); y < deck; y++) Dot(x, y, 0.20f + 0.4f * a.Level[(p - 268) / 5 % 32]); }
            ink = Silver;
            for (int p = 262; p < 400; p++) Line(at(p - 1), cable(p - 1), at(p), cable(p), 0.75f);
            ink = Glow;
            for (int p = 266; p < 400; p += 8) Set(at(p), (int)cable(p) - 1, 0.5f + (((p - 266) / 8 + Count) % 3 == 0 ? 0.5f * Kick : 0));
            int x0 = at(236), x1 = at(402), cx = at(one);
            ink = Silver;
            Rect(x0, deck, x1 - x0, 1, 0.9f); Rect(x0, deck + 1, x1 - x0, 2, 0.3f);
            for (int p = 238; p < 400; p += 4) Line(at(p), deck + 3, at(p + 2), deck + 1, 0.4f);
            for (int i = 0; i < 4; i++)                               // yellow cabs over the bridge
            {
                ink = Glow;
                Stamp(Taxi, at(236 + (int)(Fraction(t * 0.055 + i * 0.27) * 160)), deck - 6, 0.95f);
            }
            ink = Silver;                                             // the stone tower with its two pointed arches
            Wall(cx - 10, top, 21, water - top, 0.40, 0.72);
            for (int y = top + 2; y < water; y += 3) Rect(cx - 10, y, 21, 1, 0.30f);
            Rect(cx - 11, top - 1, 23, 2, 0.95f); Rect(cx - 10, top, 1, water - top, 0.9f);
            foreach (int side in new[] { -5, 5 })
                for (int y = top + 5; y < deck; y++) { int w = Math.Min(2, (y - top - 5) / 2); Rect(cx + side - w, y, w * 2 + 1, 1, 0.02f); }
            Rect(cx - 12, deck, 25, 1, 0.95f);
            ink = Glow;
        }

        // ---------- Tokyo ----------
        static readonly string[][] Signs = {
            new[] { "#####", "#   #", "#   #", "#####", "#   #", "#   #", "#####" },                             // sun
            new[] { "   #   ", "#######", "  ###  ", " # # # ", "#  #  #", " ##### ", "   #   " },                // origin
            new[] { "   #   ", "#  #  #", "#  #  #", "#  #  #", "#  #  #", "#######" },                            // mountain
            new[] { "   #   ", "#######", "#  #  #", "#######", "   #   ", "   #   ", "   #   " },                // middle
            new[] { "#######", "#  #  #", "#  #  #", "#######", "#  #  #", "#  #  #", "#######" },                // field
            new[] { "   #   ", "   #   ", "#######", "   #   ", "  # #  ", " #   # ", "#     #" } };               // great

        void Tokyo(Analyzer a, double t, double cam)
        {
            const int rail = 49;
            Func<double, int> at = p => (int)Math.Round(p - cam);
            Stars(t, 20, 30, 0.5f);
            // the red sun behind Mount Fuji
            double sx = 112 - cam * 0.22, r = 17 + Kick * 1.5, fx = sx + 4;
            ink = Hot;
            for (int y = 0; y < 34; y++)
                for (int x = (int)(sx - r); x <= sx + r; x++)
                    if ((x - sx) * (x - sx) + (y - 19) * (y - 19) <= r * r && (y < 19 || (y - 19) % 4 != 3)) Set(x, y, (float)(0.62 - 0.2 * y / 34.0));
            for (int x = 0; x < W; x++)
            {
                double d = Math.Abs(x - fx), top = 15 + Math.Max(0, d - 6) * 0.62 - Math.Max(0, d - 30) * 0.16, snow = 27 + (Rough(x * 0.35, 5) - 0.5) * 11;
                for (int y = (int)top; y < rail; y++)
                {
                    bool white = y < snow;
                    ink = white ? Silver : Glow;
                    Set(x, y, white ? (x < fx ? 0.82f : 0.45f) : y == (int)top ? 0.35f : (x + y) % 2 == 0 ? 0.10f : 0.04f);
                }
            }
            Houses(a, cam * 0.6, 9, rail, 9, 6, 9, 0.16f, 0.26f, 3);
            Skytree(at(350), rail, t);
            TokyoTower(at(158), rail, a);
            Pagoda(at(30), rail);
            NeonHouses(at, rail, a);
            // the viaduct with the bullet train, and the street below
            Rect(0, rail, W, H - rail, 0f);
            ink = Silver; Rect(0, rail, W, 1, 0.8f); Rect(0, rail + 1, W, 2, 0.28f);
            for (int p = -20; p < 420; p += 30) { int x = (int)(p - cam * 1.25); Rect(x, rail + 3, 4, 8, 0.3f); Rect(x, rail + 3, 1, 8, 0.6f); }
            BulletTrain(t, rail, a);
            for (int i = 0; i < 26; i++)                              // people with umbrellas cross the street
            {
                int h = Hash(i * 7 + 3), way = h % 2 == 0 ? 1 : -1;
                int x = (int)(Fraction(h % 991 / 991.0 + way * t * (0.010 + h % 5 * 0.003)) * (W + 20)) - 10, y = 57 + h % 3;
                ink = i % 5 == 0 ? Hot : i % 3 == 0 ? Silver : Glow;
                if (i % 3 != 1) { Rect(x - 1, y - 1, 5, 1, 0.75f); Rect(x, y - 2, 3, 1, 0.75f); }
                ink = Silver; Set(x + 1, y, 0.8f); Rect(x + 1, y + 1, 1, 2, 0.5f); Set(x + (int)(t * 5 + i) % 2 * 2, y + 3, 0.45f);
            }
            for (int i = 0; i < 34; i++)                              // cherry blossom on the wind
            {
                int h = Hash(i * 29 + 8);
                double fall = Fraction(h % 613 / 613.0 + t * (0.035 + h % 7 * 0.004)), x = Fraction(h / 5 % 997 / 997.0 + t * 0.018 + fall * 0.12) * (W + 10) + Math.Sin(t * 1.6 + i) * 4;
                ink = i % 3 == 0 ? Silver : Hot;
                Dot((int)x, (int)(fall * 62), 0.7f); if (Math.Sin(t * 4 + i * 2) > 0) Dot((int)x + 1, (int)(fall * 62), 0.4f);
            }
            ink = Glow;
        }

        void Pagoda(int cx, int foot)
        {
            ink = Silver;
            Rect(cx, 0, 1, 8, 0.85f); for (int y = 1; y < 7; y += 2) Rect(cx - 1, y, 3, 1, 0.6f);
            for (int s = 0; s < 5; s++)
            {
                int y = 8 + s * 8, half = 9 + s * 2;
                ink = Hot; Wall(cx - half + 5, y + 3, (half - 5) * 2 + 1, 5, 0.35, 0.7);
                ink = Glow; for (int i = -half + 7; i <= half - 7; i += 3) Rect(cx + i, y + 4, 1, 3, 0.6f + (s == 4 - Count % 5 ? 0.4f * Kick : 0));
                ink = Silver;                                         // the roof turns up at its ends
                for (int x = -half; x <= half; x++)
                {
                    double u = Math.Abs(x) / (double)half;
                    int curl = u > 0.8 ? (int)((u - 0.8) * 12) : 0, up = y + (int)(u * 2.6) - curl;
                    for (int yy = up; yy <= y + 3 - curl; yy++) Set(cx + x, yy, yy == up ? 0.9f : 0.25f);
                }
            }
            ink = Glow;
        }

        // Towers of open steel: their half width runs along a curve, with crossed braces inside.
        void Lattice(double cx, int foot, int tall, Func<double, double> half, Func<int, float> light, int bay)
        {
            for (int j = 0; j < tall; j++)
            {
                double w = half(j / (double)tall), next = half(Math.Min(1, (j + 1) / (double)tall)), k = j % bay / (double)bay;
                float v = light(j);
                int y = foot - 1 - j;
                if (w > 1.6)
                {
                    for (int x = (int)(cx - w); x <= cx + w; x++) Set(x, y, 0.03f);
                    Dot((int)Math.Round(cx - w + 2 * w * k), y, v * 0.5f); Dot((int)Math.Round(cx + w - 2 * w * k), y, v * 0.5f);
                }
                int wide = Math.Max(1, (int)Math.Round(w - next));
                Rect((int)Math.Round(cx - w), y, wide, 1, v); Rect((int)Math.Round(cx + w) - wide + 1, y, wide, 1, v * 0.8f);
            }
        }

        void TokyoTower(int cx, int foot, Analyzer a)
        {
            Func<double, double> half = s => 1 + 14 * Math.Pow(1 - s, 2.4);
            ink = Hot;
            Lattice(cx, foot, 44, half, j => j < a.Bass * 50 ? 1f : 0.62f, 4);
            ink = Silver;
            Rect(cx - 6, foot - 18, 13, 3, 0.9f); Rect(cx - 2, foot - 32, 5, 2, 0.95f); Rect(cx, foot - 49, 1, 6, 0.9f);
            foreach (int y in new[] { 10, 25, 38 }) { int w = (int)half(y / 44.0); Rect(cx - w, foot - y, w * 2 + 1, 1, 0.75f); }
            ink = Glow; Rect(cx - 5, foot - 17, 11, 1, 0.5f + 0.5f * Kick);
        }

        void Skytree(int cx, int foot, double t)
        {
            ink = Glow;
            Lattice(cx, foot, 34, s => 1.6 + 4.6 * Math.Pow(1 - s, 1.3), j => 0.5f + 0.5f * (float)Math.Max(0, Math.Sin(j * 0.35 - t * 3)), 5);
            ink = Silver;
            Rect(cx - 4, foot - 33, 9, 3, 0.85f); Rect(cx - 5, foot - 33, 11, 1, 1f); Rect(cx - 3, foot - 39, 7, 2, 0.85f); Rect(cx - 1, foot - 37, 3, 4, 0.5f);
            Rect(cx, foot - 49, 1, 10, 0.8f);
            ink = Hot; if (t % 1.2 < 0.5) Set(cx, foot - 49, 1f);
            ink = Glow;
        }

        void NeonHouses(Func<double, int> at, int foot, Analyzer a)
        {
            int[] place = { 192, 214, 241, 262, 291, 312 }, wide = { 21, 26, 20, 28, 20, 18 }, high = { 33, 40, 28, 37, 43, 30 };
            for (int i = 0; i < 6; i++)
            {
                int x = at(place[i]), w = wide[i], h = high[i], y = foot - h;
                Rect(x, y, w, h, 0f);
                ink = Silver; Rect(x, y, w, 1, 0.5f); Rect(x, y, 1, h, 0.35f);
                bool screen = i % 2 == 1;
                if (screen)                                           // a screen with the spectrum
                {
                    RoundFrame(x + 3, y + 4, w - 6, 14, 1, 0.8f);
                    for (int b = 0; b < (w - 10) / 2; b++) { int l = 1 + (int)(a.Level[b * 2 + i] * 9); for (int j = 0; j < l; j++) { ink = j > 6 ? Hot : Glow; Set(x + 5 + b * 2, y + 15 - j, 0.95f); } }
                }
                else                                                  // signs from top to bottom
                    for (int s = 0; s < (h - 4) / 9; s++)
                    {
                        bool on = (s + Count + i) % 3 == 0;
                        ink = (s + i / 2) % 2 == 0 ? Hot : Glow;
                        Rect(x + 3, y + 3 + s * 9, 9, 9, on ? 0.20f : 0.05f);
                        var sign = Signs[(i * 2 + s) % 6];
                        Stamp(sign, x + 4 + (7 - sign[0].Length) / 2, y + 4 + s * 9, on ? 1f : 0.62f);
                    }
                ink = Glow;
                for (int wy = y + (screen ? 21 : 4); wy < foot - 1; wy += 3) for (int wx = screen ? 3 : 14; wx < w - 2; wx += 3) Rect(x + wx, wy, 2, 1, Hash(i * 91 + wx * 7 + wy) % 3 == 0 ? 0.58f : 0.13f);
            }
        }

        void BulletTrain(double t, int rail, Analyzer a)
        {
            const int length = 250;
            int x = (int)(330 - t % 11 * 92), y = rail - 8;           // one train every eleven seconds
            if (x + length < 0) return;
            for (int i = Math.Max(0, -x); i < length && x + i < W; i++)
            {
                int top = (int)Math.Round(y + 6 - 6 * Math.Sqrt(Math.Min(1, i / 26.0)));
                ink = Silver;
                for (int yy = top; yy < rail; yy++) Set(x + i, yy, yy == top ? 1f : yy > y + 5 ? 0.35f : 0.78f);
                if (i <= 22) continue;
                if (i % 42 < 2) { Rect(x + i, y + 1, 1, 6, 0.15f); continue; }
                ink = Glow; Set(x + i, y + 5, 0.9f);
                if (i % 4 < 2) Set(x + i, y + 3, 0.25f + 0.75f * a.Level[i / 8 % 32]);
            }
            ink = Silver;
            Rect(x + 12, y + 2, 7, 2, 0.05f); Rect(x + 1, y + 6, 2, 1, 1f);
            for (int i = 0; i < 46; i++) for (int j = -i / 12; j <= i / 12; j++) if (((i + j) & 1) == 0) Dot(x - i, y + 6 + j, 0.5f * (1 - i / 46f));
            ink = Glow;
        }
    }
}
