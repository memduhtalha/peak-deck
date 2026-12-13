// Landscapes made of music: the spectrum is the rock, the sea, the light in the sky or the towers of a
// castle. Every one has a sky, something that lives in it and something that happens on the beat.
using System;
using System.Linq;

namespace RetroDeck
{
    public partial class Oel
    {
        public static readonly string[] LandStyles = { "Round trip|Rundreise", "Alps|Alpen", "Volcano|Vulkan", "Desert|Wüste", "Stormy sea|Sturmsee", "Northern lights|Polarlicht", "Palm beach|Palmenstrand", "Waterfalls|Wasserfälle", "Moon base|Mondbasis", "Mount Fuji|Fuji", "Thunderstorm|Gewitter", "Dragon castle|Drachenburg" };
        const int LandStop = 24;                                    // seconds in each landscape of the round trip
        int landShown = -1;
        double landSince, landPower, landFlash = -9, landFork;
        bool landLoud;
        readonly float[][] land = Enumerable.Range(0, 3).Select(i => new float[W]).ToArray();

        // Rock, cloud and bark: noise painted once, so a scene can read it for every dot.
        static readonly float[] grain = Grain();
        static float[] Grain()
        {
            var g = new float[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) g[y * W + x] = (float)(Rough(x * 0.15 + y * 0.12, 17) * 0.6 + Rough(x * 0.07 - y * 0.16 + 40, 63) * 0.4);
            return g;
        }
        static float GrainAt(int x, int y) { return grain[(y & 63) * W + (x & 255)]; }

        void Landscape(Analyzer a, double t, float dt)
        {
            int k = style % LandStyles.Length, count = LandStyles.Length - 1;
            bool trip = k == 0;
            if (trip) k = (int)(t / LandStop) % count + 1;
            if (k != landShown)
            {
                if (trip && landShown > 0) Switch();
                landShown = k; landSince = t; landFlash = -9;
                foreach (var l in land) Array.Clear(l, 0, W);
            }
            landPower += (a.Bass - landPower) * (1 - Math.Exp(-dt * 7));
            bool loud = a.Bass > 0.60f && Kick > 0.5f;
            if (loud && !landLoud && t - landFlash > 1.1) { landFlash = t; landFork = Hash((int)(t * 10)) % 1000 / 1000.0; }
            landLoud = loud;
            if (k == 2) Volcano(a, t, dt);
            else if (k == 3) Desert(a, t, dt);
            else if (k == 4) StormySea(a, t, dt);
            else if (k == 5) NorthernLights(a, t, dt);
            else if (k == 6) PalmBeach(a, t, dt);
            else if (k == 7) Waterfalls(a, t, dt);
            else if (k == 8) MoonBase(a, t, dt);
            else if (k == 9) Fuji(a, t, dt);
            else if (k == 10) Thunder(a, t, dt);
            else if (k == 11) DragonCastle(a, t, dt);
            else Alps(a, t, dt);
            ink = Glow;
            if (!trip || t - landSince > 4) return;
            double come = Ease((t - landSince - 0.7) / 0.5) * (1 - Ease((t - landSince - 3.4) / 0.5));
            if (come <= 0.02) return;
            for (int i = 0; i < W * 21; i++) draw[i] *= (float)(1 - 0.88 * come * Math.Min(1, (21 - i / W) / 4.0));
            ChromeCenter(Text(Lang.T(LandStyles[k]).ToUpperInvariant(), 14, true), 3, come, (t - landSince) * 130);
        }

        // ---------- tools ----------
        // The level that belongs to a column: the bass at "mid", the high notes at both ends.
        static double Voice(Analyzer a, int x, double mid) { return Between(a.Level, Math.Abs(x - mid) / (x < mid ? Math.Max(1, mid) : W - mid) * 15); }

        static void Follow(float[] line, int x, double target, double ease) { line[x] += (float)((target - line[x]) * ease); }

        // One column of rock, lit by how steep it is. "snow" is the line above which it is white.
        void Cliff(float[] line, int x, int ground, double snow, double strength, double light0)
        {
            int top = Math.Max(1, ground - (int)line[x]);
            double slope = line[Math.Min(W - 1, x + 3)] - line[Math.Max(0, x - 3)], edge_ = snow + (GrainAt(x * 2, 9) - 0.5) * 16;
            for (int y = top; y < ground; y++)
            {
                double light = Math.Max(0.04, Math.Min(1, light0 - slope * 0.09 + (GrainAt(x, y) - 0.5) * 1.1));
                if (y < edge_) { ink = light > 0.28 ? Silver : Glow; Set(x, y, (float)((0.18 + 0.76 * light) * strength)); }
                else { ink = Glow; Set(x, y, (float)((0.07 + 0.55 * light) * (((x + y) & 1) == 0 ? 1 : 0.5) * (1 - 0.5 * (y - top) / Math.Max(8.0, ground - top)) * strength)); }
            }
        }

        // A ball of smoke or cloud, lit from above and, if something burns below, red from underneath.
        void Puff(double cx, double cy, double r, double v, double fire)
        {
            byte before = ink;
            for (int y = (int)(cy - r); y <= cy + r; y++)
                for (int x = (int)(cx - r * 1.3); x <= cx + r * 1.3; x++)
                {
                    double dx = (x - cx) / (r * 1.3), dy = (y - cy) / r, d = dx * dx + dy * dy + (GrainAt(x + (int)cx, y * 2) - 0.5) * 0.9;
                    if (d > 1) continue;
                    double lit = 0.5 - dy * 0.5 - dx * 0.2;
                    if (fire > 0.05 && dy > 0.15) { ink = Hot; Set(x, y, (float)(v * fire * (0.3 + dy * 0.8) * (((x + y) & 1) == 0 ? 1 : 0.45))); }
                    else { ink = Glow; Set(x, y, (float)(v * (0.10 + 0.55 * lit * (1 - d * 0.5)) * (((x + y) & 1) == 0 ? 1 : 0.55))); }
                }
            ink = before;
        }

        void Bolt(double x, double y0, double y1, int seed, float v)
        {
            byte before = ink;
            double lx = x;
            for (double y = y0; y < y1; y += 4)
            {
                double nx = lx + Hash(seed + (int)y * 7) % 11 - 5;
                ink = Silver; Line(lx, y, nx, Math.Min(y1, y + 4), v); Line(lx + 1, y, nx + 1, Math.Min(y1, y + 4), v * 0.6f);
                if (Hash(seed + (int)y * 13) % 4 == 0) { double bx = nx, side = Hash(seed + (int)y) % 2 * 2 - 1; for (int i = 0; i < 3; i++) { double ex = bx + side * (2 + Hash(seed + i + (int)y) % 4); Line(bx, y + 4 + i * 3, ex, y + 7 + i * 3, v * 0.55f); bx = ex; } }
                lx = nx;
            }
            ink = before;
        }

        // Copies what stands above a water line into the water, broken by ripples.
        void Reflect(int line, int rows, double t, double strength)
        {
            for (int j = 0; j < rows && line + j < H; j++)
            {
                int shift = (int)Math.Round(Math.Sin(j * 1.3 + t * 2.4) * (0.5 + j * 0.18) + Math.Sin(j * 0.5 - t * 1.3) * 0.8), from = line - 1 - j * 2;
                if (from < 0) break;
                for (int x = 0; x < W; x++)
                {
                    int s = from * W + Math.Max(0, Math.Min(W - 1, x + shift)), to = (line + j) * W + x;
                    draw[to] = draw[s] * (float)(strength * (1 - j / (double)(rows + 4))) * ((j & 1) == 0 ? 1f : 0.65f); tone[to] = tone[s]; tint[to] = 0;
                }
            }
        }

        // ---------- volcano ----------
        void Volcano(Analyzer a, double t, float dt)
        {
            const int ground = 57, cx = 128;
            int top = 25 - (int)(landPower * 4);
            Dusk(54, 8, 0.5);
            Stars(t, 24, 34, 0.7f);
            for (int i = 25; i >= 0; i--)                                // the smoke drifts away with the wind
            {
                double p = Fraction(t * 0.055 + i / 26.0);
                Puff(cx + p * p * 120 + Math.Sin(p * 8 + i) * 5 * p, top - 3 - p * 22 + p * p * 8, 2.5 + p * 10, 0.95 * (1 - p), (1 - p * 1.6) * (0.3 + landPower));
            }
            for (int y = top; y < ground; y++)
            {
                double half = 8 + Math.Pow(y - top, 1.15) * 1.62;
                int from = (int)(cx - half + (GrainAt(y * 5, 20) - 0.5) * 5), to = (int)(cx + half + (GrainAt(y * 5, 50) - 0.5) * 5);
                for (int x = from; x <= to; x++)
                {
                    double u = (x - cx) / half, light = Math.Max(0, Math.Min(1, 0.50 - u * 0.55 + (GrainAt(x, y) - 0.5) * 1.3 - Math.Max(0, Math.Sin(u * 11 + y * 0.12)) * 0.25)), heat = Math.Max(0, 1 - (y - top) / (4 + landPower * 8));
                    if (heat > light * 0.8 && ((x + y) & 1) == 0) { ink = Hot; Set(x, y, (float)(0.35 + 0.6 * heat)); }
                    else { ink = light > 0.62 ? Silver : Glow; Set(x, y, (float)(0.05 + 0.62 * light)); }
                }
            }
            ink = Hot;
            for (int i = -8; i <= 8; i++) Rect(cx + i, top - 1 + (i * i < 30 ? 1 : 0), 1, 2, (float)(0.6 + 0.4 * Kick));
            double[] lean = { -0.95, -0.25, 0.42, 1.15 }, start = { -5, -2, 2, 5 };
            for (int s = 0; s < 4; s++)                                  // lava runs down; the louder, the further
                for (int y = top; y < ground; y++)
                {
                    double down = y - top, reach = 10 + Math.Max(landPower, a.Level[3 + s * 4]) * 30;
                    if (down > reach) break;
                    int x = (int)(cx + start[s] + down * lean[s] + Math.Sin(y * 0.34 + s * 2) * 2.2);
                    float v = (float)(0.62 + 0.38 * Math.Sin(y * 0.7 - Dance * 6 + s)) * (float)Math.Min(1, (reach - down) / 5 + 0.2);
                    Set(x, y, v); Set(x + 1, y, v * 0.75f);
                }
            for (int i = 0; i < 110; i++)                                // the fountain
            {
                double p = Fraction(Dance * 0.42 + Hash(i * 7) % 1000 / 1000.0), side = (Hash(i * 13) % 1000 / 500.0 - 1), up = (12 + Hash(i * 3) % 14) * (0.35 + landPower * 1.35);
                double x = cx + side * (4 + p * (12 + landPower * 34)), y = top - 4 * up * p * (1 - p) + p * p * 9;
                if (y >= ground) continue;
                ink = p < 0.35 ? Silver : Hot; float v = (float)((1 - p * 0.65) * (0.45 + landPower * 0.7));
                Dot((int)x, (int)y, v); if (i % 3 == 0) Dot((int)x, (int)y + 1, v * 0.7f);
            }
            double ease = 1 - Math.Exp(-dt * 16);
            for (int x = 0; x < W; x++)
            {
                double d = Math.Abs(x - cx) / 128.0;
                Follow(land[0], x, 3 + Between(a.Level, (1 - d) * 15) * 42 * Ease(d * 1.5 - 0.1) * (0.8 + 0.4 * GrainAt(x * 2, 33)) + GrainAt(x * 3, 5) * 4 + Calm(x, 5, 17) * Ease(d * 1.5 - 0.1) * (1 - Between(a.Level, (1 - d) * 15)), ease);
            }
            for (int x = 0; x < W; x++)
            {
                Cliff(land[0], x, ground, 0, 0.75, 0.30);
                double slope = land[0][Math.Min(W - 1, x + 2)] - land[0][Math.Max(0, x - 2)]; bool faces = x < cx ? slope < 0.4 : slope > -0.4;       // what looks at the fire is red
                int y = ground - (int)land[0][x];
                ink = faces ? Hot : Glow; Set(x, y, faces ? (float)(0.45 + 0.5 * landPower) : 0.5f); if (faces) Dot(x, y + 1, (float)(0.2 + 0.4 * landPower));
            }
            for (int y = ground; y < H; y++)                             // a lake of lava with floating crust
                for (int x = 0; x < W; x++)
                {
                    double v = Math.Sin(x * 0.10 + Math.Sin(y * 1.1 + t) * 1.6 + t * 0.6) * Math.Sin(x * 0.037 - t * 0.4 + y * 0.8) + (GrainAt(x + (int)(t * 5), y * 3) - 0.5) * 1.4;
                    ink = v > 0.75 ? Silver : Hot; Set(x, y, (float)Math.Max(0.07, 0.34 + v * 0.5 + 0.2 * Kick));
                }
            if (coldHot) for (int i = 0; i < tone.Length; i++) if (tone[i] != Silver) tone[i] = tone[i] == Hot ? Glow : Hot;        // lava is never blue
            ink = Glow;
        }

        // ---------- desert ----------
        static readonly int[] MesaAt = { 16, 52, 84, 128, 170, 203, 241 }, MesaHalf = { 16, 8, 12, 15, 7, 14, 10 };
        readonly double[] mesa = new double[7];

        void Desert(Analyzer a, double t, float dt)
        {
            const int ground = 50;
            Dusk(ground, 4, 0.95);
            Stars(t, 16, 20, 0.5f);
            SunDisc(128, 27 - a.Energy * 4, 19 + landPower * 3, 0.95f, Hot);
            Birds(t % 34, -30, 11, 0.85f);
            for (int x = 0; x < W; x++)
            {
                int top = 43 - (int)(Rough(x * 0.03 + 9, 14) * 10);
                for (int y = top; y < ground; y++) { ink = Glow; Set(x, y, y == top ? 0.4f : ((x + y) & 1) == 0 ? 0.16f : 0.05f); }
            }
            double ease = 1 - Math.Exp(-dt * 13);
            foreach (int m in new[] { 3, 2, 4, 1, 5, 0, 6 })       // table mountains, every one a part of the sound
            {
                double level = 0; int from = (int)(Math.Abs(m - 3) * 4.6);
                for (int b = from; b < from + 4; b++) level = Math.Max(level, a.Level[b]);
                mesa[m] += ((m == 3 ? 6 : 13 + Hash(m * 5) % 7) * (1 - level) + 5 + Math.Pow(level, 1.5) * (m == 3 ? 27 : m % 2 == 0 ? 46 : 38) - mesa[m]) * ease;
                int top = ground - (int)mesa[m], talus = ground - (int)(mesa[m] * 0.36);
                for (int y = top; y < ground; y++)
                {
                    int layer = (y - top) * 7 + m * 31; double half = MesaHalf[m] + (GrainAt(layer, m * 5) - 0.5) * 4 + (y > talus ? (y - talus) * 1.15 : 0);
                    int l = (int)(MesaAt[m] - half), r = (int)(MesaAt[m] + half);
                    for (int x = l; x <= r; x++)
                    {
                        double u = (x - MesaAt[m]) / half, groove = y < talus ? Math.Max(0, Math.Sin(x * 1.25 + m + GrainAt(x * 5, 3) * 5)) * 0.35 : 0, light = Math.Max(0.05, 0.62 - u * 0.42 - groove + (GrainAt(x, y) - 0.5) * 0.7);
                        if ((y - top) % 6 == 4 && y < talus) light *= 0.45;
                        ink = y < top + 2 ? Silver : Glow; Set(x, y, (float)Math.Min(0.95, (y < top + 2 ? 0.45 : 0.05) + light * 0.75));
                    }
                }
            }
            for (int y = ground; y < H; y++)                             // sand, rippled by the wind
                for (int x = 0; x < W; x++)
                {
                    double near = (y - ground) / 14.0, r = Math.Sin((y - ground) * (2.6 - near) + Math.Sin(x * 0.045 + y * 0.3) * 2.2 + x * 0.02);
                    ink = Glow; Set(x, y, (float)(0.07 + (r > 0.35 ? 0.30 + 0.18 * near : 0.04) + (Math.Abs(x - 128) < 26 - near * 9 ? 0.12 : 0)));
                }
            Train(t, 54);
            foreach (int c in new[] { 22, 206, 238 }) Cactus(c, 63, c == 206 ? 18 : 13);
            ink = Glow;
        }

        void Cactus(int x, int foot, int tall)
        {
            int nod = (int)Math.Round(Sway * 0.8);
            Action<int, int, int, int> limb = (lx, ly, w, h) => { ink = Glow; Rect(lx - 1, ly - 1, w + 2, h + 1, 0.02f); Rect(lx, ly, w, h, 0.55f); ink = Silver; Rect(lx, ly, 1, h, 1f); ink = Glow; Rect(lx + w - 1, ly, 1, h, 0.22f); };
            limb(x + nod, foot - tall, 4, tall / 2); limb(x, foot - tall / 2 - 1, 4, tall / 2 + 2);
            limb(x - 5, foot - tall + 4, 3, tall / 3); ink = Glow; Rect(x - 4, foot - tall + 3 + tall / 3, 4, 2, 0.8f);
            limb(x + 6, foot - tall + 2, 3, tall / 3); Rect(x + 4, foot - tall + 1 + tall / 3, 4, 2, 0.6f);
        }

        void Steam(double cx, double cy, double r, double v, int seed)
        {
            ink = Silver;
            for (int y = (int)(cy - r); y <= cy + r; y++) for (int x = (int)(cx - r * 1.2); x <= cx + r * 1.2; x++) { double dx = (x - cx) / (r * 1.2), dy = (y - cy) / r, d = dx * dx + dy * dy; if (d < 1 && Hash(x * 3 + y * 7 + seed) % 10 > d * 7) Dot(x, y, (float)(v * (0.8 - dy * 0.25))); }
            ink = Glow;
        }

        // A steam engine with three carriages; it puffs on the beat.
        void Train(double t, int rail)
        {
            double pos = (t * 19) % 420 - 90;
            ink = Glow; for (int x = 0; x < W; x++) Set(x, rail + 1, (x % 4) < 2 ? 0.55f : 0.2f);
            for (int i = 0; i < 12; i++) { double p = Fraction(Dance * 0.5 + i / 12.0); Steam(pos + 23 - p * 52, rail - 12 - p * 11, 1.3 + p * 3.2, 0.95 * (1 - p), i); }
            for (int c = 0; c < 3; c++)
            {
                int cx = (int)pos - 22 - c * 21;
                ink = Glow; Rect(cx, rail - 7, 18, 6, 0.10f); ink = Silver; Rect(cx - 1, rail - 8, 20, 1, 0.75f); Rect(cx + 18, rail - 2, 3, 1, 0.5f);
                for (int i = 0; i < 4; i++) { ink = (i + c + Count) % 3 == 0 ? Silver : Glow; Rect(cx + 2 + i * 4, rail - 6, 2, 2, (i + c + Count) % 3 == 0 ? 1f : 0.6f); }
                ink = Silver; Rect(cx + 2, rail - 1, 3, 2, 0.65f); Rect(cx + 13, rail - 1, 3, 2, 0.65f);
            }
            int e = (int)pos;
            ink = Glow; Rect(e, rail - 10, 8, 9, 0.12f); Rect(e + 8, rail - 7, 18, 5, 0.22f);
            ink = Silver; Rect(e - 1, rail - 11, 10, 1, 0.9f); Rect(e + 8, rail - 7, 18, 1, 0.9f); Rect(e + 22, rail - 11, 3, 4, 0.8f); Rect(e + 14, rail - 9, 2, 2, 0.7f); Rect(e + 2, rail - 8, 4, 3, 0.95f);
            for (int i = 0; i < 4; i++) Rect(e + 2 + i * 6, rail - 2, 4, 3, ((int)(t * 9) + i) % 2 == 0 ? 0.8f : 0.5f);
            ink = Hot; Rect(e + 26, rail - 6, 1, 3, 1f); Glare(e + 30, rail - 4, 7, 0.5f + 0.4f * Kick); Set(e + 27, rail - 1, 0.9f); Set(e + 28, rail, 0.9f);
            ink = Glow;
        }

        // ---------- stormy sea ----------
        void StormySea(Analyzer a, double t, float dt)
        {
            double flash = Math.Max(0, 1 - (t - landFlash) / 0.45);
            for (int i = 0; i < 13; i++) Puff(Fraction(i / 13.0 + t * 0.006) * 320 - 32, 4 + Hash(i) % 6, 8 + Hash(i * 3) % 6, 0.55 + flash * 0.5, 0);
            if (flash > 0.05) Bolt(40 + landFork * 130, 10, 42, (int)(landFork * 1000), (float)flash);
            // the lighthouse stands on its rock, the beam sweeps once around
            const int lx = 218, lamp = 14;
            double turn = t * 1.1, reach = Math.Cos(turn), wide = 0.10 + 0.05 * Kick;
            for (int x = 0; x < W; x++)
            {
                double dx = x - lx; if (dx * reach <= 0) continue;
                double far = Math.Abs(dx), half = 1.5 + far * wide, mid = lamp + far * 0.05, v = Math.Abs(reach) * (0.75 - far / 420) * (0.6 + 0.4 * Kick);
                for (int y = (int)(mid - half); y <= mid + half; y++) if (((x + y) & 1) == 0) { ink = Silver; Dot(x, y, (float)(v * (1 - Math.Abs(y - mid) / (half + 1)))); }
            }
            for (int y = 18; y < 48; y++)
            {
                double half = 3.2 + (y - 18) * 0.075; bool band = (y - 18) / 6 % 2 == 0;
                for (int x = (int)(lx - half); x <= lx + half; x++) { double u = (x - lx) / half; ink = band ? Hot : Silver; Set(x, y, (float)((band ? 0.75 : 0.85) * (0.72 - u * 0.45))); }
            }
            ink = Silver; Rect(lx - 5, 17, 11, 1, 0.8f); Rect(lx - 2, 12, 5, 5, (float)(0.5 + 0.5 * Math.Abs(reach))); Rect(lx - 3, 11, 7, 1, 0.8f); Rect(lx - 1, 9, 3, 2, 0.7f); Glare(lx, lamp, 6 + Kick * 4, 0.7f);
            for (int x = lx - 24; x < lx + 25; x++)
            {
                double u = Math.Abs(x - lx) / 25.0; int top = 43 + (int)(u * u * 13 + GrainAt(x * 3, 8) * 5);
                for (int y = top; y < H; y++) { double v = (GrainAt(x, y) - 0.25) * 0.9; ink = y < top + 2 ? Silver : Glow; Set(x, y, (float)Math.Max(0.03, v)); }
            }
            double ease = 1 - Math.Exp(-dt * 12);
            for (int layer = 0; layer < 3; layer++)                      // three seas, one behind the other
            {
                double speed = 13 + layer * 12, size = 0.6 + layer * 0.28; int ground = 48 + layer * 7; var line = land[layer];
                for (int x = 0; x < W; x++)
                {
                    double w = x + t * speed * (layer == 1 ? -1 : 1), v = Between(a.Level, Math.Abs(Fraction(w / 250 + layer * 0.3) * 2 - 1) * 24);
                    Follow(line, x, 2 + (Math.Sin(w * 0.052 + layer) * 2.6 + Math.Sin(w * 0.117 + layer * 2) * 1.3) * size + v * 17 * size * (0.45 + 0.55 * Math.Abs(Math.Sin(w * 0.045 + layer * 1.7))), ease);
                }
                if (layer == 2) Ship(line, t, ground);
                for (int x = 0; x < W; x++)
                {
                    int top = ground - (int)line[x]; double slope = line[Math.Min(W - 1, x + 2)] - line[Math.Max(0, x - 2)], w = x + t * speed * (layer == 1 ? -1 : 1);
                    for (int y = top; y < (layer == 2 ? H : ground + 8) && y < H; y++)
                    {
                        double down = y - top, streak = Math.Sin(w * 0.13 + down * 0.9 + Math.Sin(w * 0.04) * 3);
                        ink = Glow; Set(x, y, (float)Math.Max(0.02, (0.10 + layer * 0.05 + (streak > 0.55 ? 0.24 : 0) + slope * 0.03 + flash * 0.15) * (1 - Math.Min(0.7, down / 26))));
                    }
                    ink = Silver; bool foam = line[x] > 6 + layer * 3; Set(x, top, foam ? 1f : 0.6f);
                    if (foam) { Set(x, top + 1, 0.55f); if (Hash(x * 3 + (int)(t * 14)) % 5 == 0) Dot(x, top - 1 - Hash(x + (int)(t * 14)) % 4, 0.7f); if (((x + top) & 1) == 0) Set(x, top + 2, 0.4f); }
                }
            }
            ink = Glow;
            for (int i = 0; i < 70; i++) { double p = Fraction(t * 1.5 + Hash(i * 3) % 1000 / 1000.0); int x = (int)(Hash(i * 7 + (int)(t * 1.5 + Hash(i * 3) % 1000 / 1000.0) * 5) % 290 - p * 22), y = (int)(p * 64); Dot(x, y, 0.34f); Dot(x - 1, y + 2, 0.34f); Dot(x, y + 1, 0.34f); }
        }

        void Ship(float[] sea, double t, int ground)
        {
            double x = 96 + Math.Sin(t * 0.13) * 46; int ix = (int)x;
            double y = ground - (sea[Math.Max(0, ix - 8)] + sea[ix] + sea[Math.Min(W - 1, ix + 8)]) / 3 + 1, tilt = -(sea[Math.Min(W - 1, ix + 10)] - sea[Math.Max(0, ix - 10)]) / 20 * 0.8, c = Math.Cos(tilt), s = Math.Sin(tilt);
            Func<double, double, double> px = (u, v) => x + u * c - v * s, py = (u, v) => y + u * s + v * c;
            Action<double[], double[], float> sheet = (u, v, b) => Polygon(u.Select((q, i) => px(q, v[i])).ToArray(), u.Select((q, i) => py(q, v[i])).ToArray(), b);
            ink = Glow; sheet(new double[] { -17, 19, 13, -13 }, new double[] { -5, -6, 2, 2 }, 0.30f);
            ink = Silver; Line(px(-18, -6), py(-18, -6), px(20, -7), py(20, -7), 0.95f); Line(px(19, -6), py(19, -6), px(28, -11), py(28, -11), 0.7f);
            ink = Hot; for (int i = -3; i <= 3; i++) Dot((int)px(i * 4, -3), (int)py(i * 4, -3), 0.9f);
            for (int m = 0; m < 3; m++)
            {
                double mx = -12 + m * 13, tall = m == 1 ? 33 : 27, swell = 1.5 + landPower * 2.5;
                ink = Glow; Line(px(mx, -6), py(mx, -6), px(mx, -tall), py(mx, -tall), 0.7f);
                for (int k = 0; k < 2; k++)
                {
                    double y0 = -8 - k * (tall - 9) / 2, y1 = y0 - (tall - 9) / 2 + 2.5, h = 4.4 - k * 1.1; ink = Glow; sheet(new[] { mx - h - 1.5, mx - h + swell - 1.5, mx - h - 1, mx + h + 1, mx + h + swell + 2, mx + h + 2 }, new[] { y0 + 1.5, (y0 + y1) / 2, y1 - 1.5, y1 - 1.5, (y0 + y1) / 2, y0 + 1.5 }, 0.03f);
                    ink = Silver; sheet(new[] { mx - h, mx - h + swell, mx - h + 1, mx + h - 1, mx + h + swell, mx + h }, new[] { y0, (y0 + y1) / 2, y1, y1, (y0 + y1) / 2, y0 }, k == 0 ? 0.75f : 0.92f); ink = Glow; Line(px(mx + 1, y0), py(mx + 1, y0), px(mx + 1 + swell * 0.6, (y0 + y1) / 2), py(mx + 1 + swell * 0.6, (y0 + y1) / 2), 0.3f);
                }
                ink = Hot; Line(px(mx, -tall), py(mx, -tall), px(mx + 5, -tall + 1 + Math.Sin(t * 9 + m)), py(mx + 5, -tall + 1 + Math.Sin(t * 9 + m)), 0.95f);
            }
            ink = Glow;
        }

        // ---------- northern lights ----------
        void NorthernLights(Analyzer a, double t, float dt)
        {
            const int shore = 46;
            Stars(t, 36, 64, 0.8f);
            double ease = 1 - Math.Exp(-dt * 9);
            for (int c = 0; c < 3; c++)                                  // curtains of light, the sound lets them grow
                for (int x = 0; x < W; x++)
                {
                    double u = x + Math.Sin(x * 0.021 + t * 0.23 + c * 2) * 22, level = Between(a.Level, Math.Abs(Fraction(u / 256 + c * 0.31 + t * 0.008) * 2 - 1) * 26);
                    Follow(land[c], x, 12 + level * (34 - c * 4), ease);
                    double foot = 34 - c * 6 + Math.Sin(x * 0.028 + t * 0.33 + c * 1.9) * 5 + Math.Sin(x * 0.071 - t * 0.5 + c) * 2, pleat = 0.5 + 0.3 * Math.Sin(x * 0.74 + Math.Sin(x * 0.05 + t * 0.4) * 6 + c) + 0.2 * Math.Sin(x * 0.19 - t * 0.7 + c * 2);
                    for (int y = (int)foot; y > foot - land[c][x] && y >= 0; y--)
                    {
                        double up = (foot - y) / land[c][x], v = Math.Pow(1 - up, 1.2) * (0.34 + 0.62 * pleat) * (0.55 + 0.6 * level) * (y == (int)foot ? 0.5 : 1);
                        if (up > 0.25 && v * 15 < Bayer[(y & 3) * 4 + (x & 3)] * 0.45) continue;
                        ink = up < 0.10 ? Silver : up > 0.60 ? Hot : Glow; Dot(x, y, (float)v);
                    }
                }
            ShootingStar(Fraction(t / 9) * 5 - 1, 230, 4);
            Place(range, 0, 13, 0.85, 99, 0);
            for (int x = 0; x < W; x++) { ink = Silver; Set(x, shore - 1, 0.5f); }
            for (int i = 0; i < 34; i++) { int x = Hash(i * 11) % W; if (x > 46 && x < 84) continue; Pine(x, shore, 5 + Hash(i) % 6, 0.45f); }
            Reflect(shore, 18, t, 0.62);
            for (int i = 0; i < 7; i++)                                  // cracks in the ice
            {
                double x = Hash(i * 17) % W, y = shore + 3 + i * 2.2; ink = Silver;
                for (int s = 0; s < 5; s++) { double nx = x + 4 + Hash(i * 5 + s) % 9, ny = y + (Hash(i * 7 + s) % 5 - 2) * 0.7; Line(x, y, nx, ny, 0.22f + 0.3f * Kick * (i % 2)); x = nx; y = ny; }
            }
            Hut(56, shore, 0.65 + 0.35 * Kick, t, 1);
            Fox(t);
            ink = Glow;
        }

        // A fox trots over the ice.
        void Fox(double t)
        {
            int x = (int)(t * 15 % 340) - 40, y = 58, s = (int)(t * 8) % 4;
            ink = Hot; Rect(x, y - 4, 8, 3, 0.85f); Rect(x + 7, y - 6, 4, 3, 1f); Set(x + 7, y - 7, 1f); Set(x + 10, y - 7, 1f); Set(x + 11, y - 4, 0.8f);
            Line(x - 1, y - 4, x - 6, y - 5 - (s & 1), 0.8f); Line(x - 1, y - 3, x - 6, y - 4 - (s & 1), 0.8f); ink = Silver; Set(x - 7, y - 5 - (s & 1), 1f); Set(x + 12, y - 4, 0.9f);
            ink = Hot; Rect(x + (s < 2 ? 0 : 1), y - 1, 1, 2, 0.8f); Rect(x + (s < 2 ? 2 : 1), y - 1, 1, 2, 0.6f); Rect(x + (s < 2 ? 6 : 5), y - 1, 1, 2, 0.6f); Rect(x + (s < 2 ? 7 : 8), y - 1, 1, 2, 0.8f);
        }

        // ---------- palm beach ----------
        void PalmBeach(Analyzer a, double t, float dt)
        {
            const int sea = 37;
            Dusk(sea, 2, 0.95);
            Stars(t, 12, 18, 0.45f);
            for (int i = 0; i < 6; i++) { double at = Fraction(i / 6.0 + t * 0.004) * 340 - 40; for (int j = 0; j < 3; j++) { int half = 8 + Hash(i * 3 + j) % 14; for (int x = -half; x <= half; x++) { ink = j == 2 ? Hot : Glow; Dot((int)at + x + j * 4, 8 + i % 3 * 6 + j, (float)((j == 2 ? 0.5 : 0.34) * (1 - Math.Abs(x) / (half + 1.0)))); } } }
            SunDisc(128, sea - 4 - a.Energy * 3, 20 + landPower * 3, 1f, Hot);
            for (int i = 0; i < 2; i++)
                for (int x = 0; x < 74; x++)
                {
                    int px = i == 0 ? x : W - 1 - x, top = sea - (int)(Math.Pow(1 - x / 74.0, 0.8) * (i == 0 ? 15 : 10) * (0.7 + Rough(x * 0.09, 50 + i) * 0.6));
                    for (int y = top; y < sea; y++) { ink = Glow; Set(px, y, y == top ? 0.6f : (float)(0.05 + 0.35 * Math.Max(0, GrainAt(px, y) - 0.3))); }
                }
            Birds(t % 28, -20, 12, 0.85f);
            double ease = 1 - Math.Exp(-dt * 14);
            for (int x = 0; x < W; x++) Follow(land[0], x, Voice(a, x, 128), ease);
            for (int y = sea; y < H; y++) for (int x = 0; x < W; x++) Set(x, y, 0.025f);
            for (int row = 0; row < 9; row++)                            // every line of the sea carries the sound towards the beach
            {
                double z = (row + Fraction(t * 0.35)) / 9, near = z * z, y0 = sea + 1 + near * 20;
                for (int x = 0; x < W; x++)
                {
                    double u = 128 + (x - 128) / (0.35 + near * 1.4), v = land[0][Math.Max(0, Math.Min(W - 1, (int)u))], wave = v * (1.5 + near * 10) * (0.5 + 0.5 * Math.Sin(x * 0.11 / (0.4 + near) + row * 2 + t * 1.4));
                    int y = (int)(y0 - wave); if (y < sea) y = sea;
                    bool sun = Math.Abs(x - 128 + Math.Sin(y * 2.1 + t * 3) * 4) < 15 + near * 16;
                    ink = sun ? Hot : Glow; Set(x, y, (float)((sun ? 0.75 : 0.30) + near * 0.25 + v * 0.35)); if (near > 0.3) { ink = Glow; Set(x, y + 1, 0.12f); }
                    if (v > 0.5 && near > 0.2 && wave > 4) { ink = Silver; Set(x, y, 0.95f); }
                }
            }
            Surfer(t, a);
            for (int x = 0; x < W; x++)                                  // the wet edge of the sand
            {
                int top = 60 - (int)Math.Round(Math.Sin(x * 0.024 + 1) * 1.6 + Math.Abs(x - 128) * 0.030 + Math.Sin(t * 0.9 + x * 0.03) * 0.8);
                ink = Silver; Set(x, top - 1, 0.75f); ink = Glow;
                for (int y = top; y < H; y++) Set(x, y, Hash(x * 7 + y * 131) % 5 == 0 ? 0.5f : 0.20f);
            }
            Palm(24, 63, 45, 1.5, t, 0.95f); Palm(50, 63, 31, 1.0, t + 2, 0.8f); Palm(8, 63, 30, -0.6, t + 4, 0.75f);
            Palm(234, 63, 47, -1.4, t + 1, 0.95f); Palm(208, 63, 29, -0.9, t + 3, 0.8f);
            ink = Glow;
        }

        void Surfer(double t, Analyzer a)
        {
            double x = 128 + Math.Sin(t * 0.31) * 62; int dir = Math.Cos(t * 0.31) > 0 ? 1 : -1, ix = (int)x, y = 54 - (int)(land[0][ix] * 5 + Math.Sin(t * 1.4) * 1.5);
            ink = Silver; Line(ix - 8, y + 1, ix + 8, y - dir, 1f); Line(ix - 7, y + 2, ix + 6, y + 1, 0.5f);
            Line(ix - 2, y, ix - 1, y - 4, 0.9f); Line(ix + 3, y, ix + 1, y - 4, 0.9f); Rect(ix - 1, y - 8, 3, 4, 0.9f); Line(ix - 5, y - 6 - Sway, ix + 6, y - 7 + Sway, 0.9f); ink = Hot; Rect(ix - 1, y - 11, 3, 3, 1f);
            ink = Silver; for (int i = 0; i < 10; i++) Dot(ix - dir * (9 + i), y + 1 - (int)(Math.Abs(Math.Sin(t * 8 + i * 2)) * i * 0.6), 0.8f - i * 0.06f);
        }

        // ---------- waterfalls ----------
        static readonly int[] FallAt = { 20, 47, 76, 102, 128, 154, 181, 209, 236 };

        void Waterfalls(Analyzer a, double t, float dt)
        {
            const int pool = 53;
            Stars(t, 12, 26, 0.7f);
            Moon(196, 9, 7, 0.9f);
            double ease = 1 - Math.Exp(-dt * 11);
            for (int i = 0; i < 9; i++) Follow(land[1], i, Math.Max(a.Level[Math.Min(31, Math.Abs(i - 4) * 4)], a.Level[Math.Min(31, Math.Abs(i - 4) * 4 + 2)]), ease);
            for (int x = 0; x < W; x++)
            {
                int top = 17 + (int)(Math.Abs(x - 128) * -0.045 + Rough(x * 0.05, 91) * 9);
                for (int y = top; y < pool; y++)                         // basalt columns in steps
                {
                    double column = Math.Sin(x * 1.05 + GrainAt(x * 3, 12) * 3), light = 0.24 + column * 0.15 + (GrainAt(x, y) - 0.5) * 0.75 - (y - top) * 0.004; bool step = (y + Hash(x / 5) % 9) % 11 == 0;
                    ink = y < top + 2 || (step && light > 0.35) ? Silver : Glow; Set(x, y, (float)Math.Max(0.02, y < top + 2 ? 0.6 : (step ? light * 1.1 : light) * 0.55));
                }
                land[0][x] = top;
            }
            for (int i = 0; i < 30; i++) { int x = Hash(i * 19) % W; bool free = true; foreach (int f in FallAt) if (Math.Abs(x - f) < 8) free = false; if (free) Pine(x, (int)land[0][x] + 1, 5 + Hash(i * 3) % 6, 0.5f); }
            for (int i = 0; i < 9; i++)                                  // nine falls, as wide and white as their part of the sound
            {
                double v = land[1][i], half = 1.0 + Math.Pow(v, 1.4) * 12; int lip = (int)land[0][FallAt[i]] + 1;
                for (int y = lip; y < pool; y++)
                {
                    double spread = half * (0.75 + 0.45 * (y - lip) / (pool - lip)) + Math.Sin(y * 0.4 + i) * 0.6;
                    for (int x = (int)(FallAt[i] - spread); x <= FallAt[i] + spread; x++)
                    {
                        int h = Hash(x * 17 + i); double thread = Math.Sin((y - lip) * 0.34 - Dance * (7 + h % 4) + h % 628 * 0.01), side = Math.Abs(x - FallAt[i]) / (spread + 0.5);
                        ink = thread > -0.45 ? Silver : Glow; Set(x, y, (float)((0.62 + 0.34 * thread + 0.15 * v) * (1 - side * 0.45) * (0.75 + 0.25 * Math.Min(1, (y - lip) / 6.0))));
                    }
                }
                for (int s = 0; s < 5; s++)                              // spray
                {
                    double p = Fraction(Dance * 0.7 + s / 9.0 + i * 0.13), dx = (Hash(s * 5 + i) % 100 / 50.0 - 1) * (half + 7 * p); ink = Silver;
                    Dot((int)(FallAt[i] + dx), (int)(pool - Math.Sin(p * Math.PI) * (3 + v * 9)), (float)((0.35 + v * 0.6) * (1 - p)));
                }
            }
            Reflect(pool, 11, t, 0.42);
            for (int i = 0; i < 9; i++)                                  // rings run outwards from every fall
                for (int r = 0; r < 3; r++)
                {
                    double p = Fraction(t * 0.55 + r / 3.0 + i * 0.21), rx = 5 + p * 20, ry = rx * 0.22; ink = Silver;
                    for (int s = 0; s < 34; s++) { double w = s / 34.0 * Math.PI * 2; int y = (int)(pool + 2 + Math.Sin(w) * ry); if (y >= pool) Dot((int)(FallAt[i] + Math.Cos(w) * rx), y, (float)((1 - p) * (0.25 + land[1][i] * 0.7))); }
                }
            for (int x = 0; x < W; x++) if (((x + (int)(t * 8)) & 1) == 0) { ink = Silver; Dot(x, pool - 1 - Hash(x / 2 + (int)(t * 6)) % 2, 0.22f); }
            double go = t * 7 % 330 - 36; int bx = (int)go, by = 59 + (int)Math.Round(Math.Sin(t * 1.2) * 0.7);       // a canoe with a lantern
            ink = Silver; Line(bx - 11, by - 3, bx - 8, by, 0.9f); Rect(bx - 8, by, 17, 1, 0.9f); Line(bx + 8, by, bx + 11, by - 3, 0.9f); ink = Glow; Rect(bx - 8, by - 1, 17, 1, 0.35f); Rect(bx - 7, by + 1, 15, 1, 0.25f);
            ink = Silver; Rect(bx - 3, by - 6, 3, 5, 0.8f); Rect(bx - 3, by - 8, 2, 2, 1f); Line(bx, by - 5, bx + 4 + (int)(Sway * 2), by + 3, 0.7f);
            ink = Hot; Rect(bx + 9, by - 6, 2, 2, 1f); Glare(bx + 10, by - 5, 4, 0.4f + 0.4f * Kick); ink = Glow;
        }

        // ---------- moon base ----------
        void MoonBase(Analyzer a, double t, float dt)
        {
            const int ground = 50;
            Stars(t, 46, 110, 0.85f);
            const int ex = 196, ey = 15; const double er = 14;           // the earth rises
            ink = Glow; Glare(ex, ey, er + 5 + Kick * 4, 0.45f);
            for (int y = -14; y <= 14; y++)
                for (int x = -14; x <= 14; x++)
                {
                    double d = Math.Sqrt(x * x + y * y) / er; if (d > 1) continue;
                    double day = Math.Max(0.02, Math.Min(1, 0.75 - x / er * 0.75 - y / er * 0.2)), z = Math.Sqrt(1 - d * d), u = Math.Atan2(x / er, z) * 22 + t * 1.6, g = Rough(u * 0.10 + 30, 5) * 0.5 + Rough(y * 0.14 + u * 0.05, 21) * 0.5, cloud = Rough(u * 0.16 + y * 0.10 + t * 0.03, 77);
                    if (cloud > 0.58) { ink = Silver; Set(ex + x, ey + y, (float)(day * 0.95)); } else if (g > 0.55) { ink = Hot; Set(ex + x, ey + y, (float)(day * 0.7)); } else { ink = Glow; Set(ex + x, ey + y, (float)(day * 0.8)); }
                }
            Rocket(t);
            double ease = 1 - Math.Exp(-dt * 16);
            for (int x = 0; x < W; x++) Follow(land[0], x, 4 + Voice(a, x, 84) * 31 * (0.78 + 0.44 * GrainAt(x * 2, 40)) + GrainAt(x * 3, 21) * 4 + Calm(x, 8, 22) * (1 - Voice(a, x, 84)), ease);
            for (int x = 0; x < W; x++)                                  // no air: hard light, black shadows
            {
                int top = ground - (int)land[0][x]; double slope = land[0][Math.Min(W - 1, x + 3)] - land[0][Math.Max(0, x - 3)];
                for (int y = top; y < ground; y++) { double light = 0.42 + slope * 0.10 + (GrainAt(x, y) - 0.5) * 1.1; bool lit = light > 0.34; ink = lit ? Silver : Glow; Set(x, y, lit ? (float)Math.Min(0.92, 0.12 + light * 0.75) : 0.04f); }
                ink = Silver; Set(x, top, slope > -1 ? 0.9f : 0.35f);
            }
            for (int y = ground; y < H; y++) for (int x = 0; x < W; x++) { ink = Silver; Set(x, y, (float)(0.20 + (GrainAt(x * 2, y * 3) - 0.5) * 0.35 + (y - ground) * 0.008)); }
            int[] cx = { 14, 58, 108, 176, 236, 206 }, cy = { 55, 60, 54, 60, 55, 53 }, cr = { 9, 13, 7, 12, 10, 5 };
            for (int i = 0; i < 6; i++)
                for (int y = -4; y <= 4; y++) for (int x = -cr[i]; x <= cr[i]; x++) { double d = Math.Sqrt(x * x / (double)(cr[i] * cr[i]) + y * y / (cr[i] * cr[i] * 0.09)); if (d > 1) continue; Set(cx[i] + x, cy[i] + y, d > 0.8 ? (y > 0 || x > 2 ? 0.85f : 0.4f) : x > 0 ? 0.28f : 0.03f); }
            // domes with lamps, joined by tunnels
            ink = Silver; Rect(126, 52, 56, 2, 0.55f); ink = Glow; Rect(126, 54, 56, 1, 0.2f);
            Bubble(128, 55, 11, 0); Bubble(153, 55, 15, 3); Bubble(180, 55, 9, 7);
            ink = Silver; Line(153, 40, 153, 34, 0.8f); ink = Hot; Set(153, 33, 0.3f + 0.7f * Kick); Glare(153, 33, 4, 0.8f * Kick);
            double sweep = t * 0.5; ink = Silver; Line(113, 54, 113, 47, 0.7f); for (int i = -4; i <= 4; i++) Dot(113 + (int)(i * Math.Cos(sweep)) + (int)(Math.Sin(sweep) * 2), 45 + i * i / 6, 0.9f);       // the dish listens
            Rover(t);
            int jump = (int)(Math.Abs(Math.Sin(Dance * 1.6)) * 5); int mx = 34;      // an astronaut jumps beside the flag
            ink = Silver; Rect(mx, 49 - jump, 4, 4, 1f); ink = Glow; Rect(mx + 2, 50 - jump, 2, 2, 0.35f); ink = Silver; Rect(mx, 53 - jump, 4, 4, 0.85f); Rect(mx - 1, 53 - jump, 1, 3, 0.6f); Rect(mx, 57 - jump, 1, 2, 0.85f); Rect(mx + 3, 57 - jump, 1, 2, 0.85f);
            ink = Glow; Rect(mx - 1, 59, 6, 1, 0.08f); ink = Silver; Rect(46, 44, 1, 15, 0.9f); ink = Hot; Rect(47, 44, 9, 5, 0.9f); ink = Silver; Rect(49, 46, 2, 1, 1f); Rect(52, 45, 2, 1, 1f); ink = Glow;
        }

        void Bubble(int cx, int foot, int r, int seed)
        {
            for (int y = 0; y <= r; y++)
            {
                double half = Math.Sqrt(r * r + 0.5 - y * y);
                for (int x = (int)-half; x <= half; x++)
                {
                    double u = half < 1 ? 0 : x / half; bool rim = Math.Abs(u) > 0.88 || y >= r - 1, rib = y % 5 == 4 || Math.Abs(Math.Sin(Math.Asin(Math.Max(-1, Math.Min(1, u))) * 3)) < 0.14, lamp = !rib && Hash(seed + (int)(Math.Asin(Math.Max(-1, Math.Min(1, u))) * 3 + 9) * 7 + y / 5 * 3) % 3 == 0;
                    ink = rim || rib ? Silver : lamp ? Hot : Glow; Set(cx + x, foot - y, rim ? 0.95f : rib ? 0.5f : lamp ? 0.5f + 0.5f * Kick : 0.24f);
                }
            }
            ink = Silver; Rect(cx - r - 1, foot, r * 2 + 3, 1, 0.75f);
        }

        void Rover(double t)
        {
            double go = Math.Sin(t * 0.16), x = 150 + go * 92; int dir = Math.Cos(t * 0.16) > 0 ? 1 : -1, ix = (int)x, y = 61 - (int)(Math.Abs(Math.Sin(t * 5)) * 0.9);
            ink = Glow; Rect(ix - 8, y - 5, 17, 3, 0.35f); ink = Silver; Rect(ix - 8, y - 6, 17, 1, 0.95f); Rect(ix - 3, y - 10, 7, 1, 0.8f); Rect(ix - 3 + (dir > 0 ? 6 : 0), y - 10, 1, 4, 0.8f); Rect(ix - 1, y - 9, 3, 3, 0.9f);
            for (int i = -1; i <= 1; i++) { ink = Glow; Rect(ix + i * 6 - 1, y - 3, 4, 4, 0.06f); ink = Silver; RoundFrame(ix + i * 6 - 2, y - 3, 5, 5, 1, 0.75f); }
            ink = Silver; for (int i = 0; i < 34; i++) for (int j = 0; j <= i / 5; j++) if (((i + j) & 1) == 0) Dot(ix + dir * (10 + i), y - 5 + j, 0.6f * (1 - i / 34f));
            for (int i = 0; i < 8; i++) { double p = Fraction(t * 1.6 + i / 8.0); Dot((int)(ix - dir * (8 + p * 14)), (int)(y + 1 - Math.Sin(p * Math.PI) * 5), (float)(0.6 * (1 - p))); }
        }

        void Rocket(double t)
        {
            double k = (t % 22 - 3) / 8; if (k < 0 || k > 1) return;
            int x = 24 + (int)(k * k * 26), y = (int)(46 - k * k * 66);
            for (int i = 0; i < 30; i++) { double p = Fraction(t * 2.2 + i / 30.0); ink = p < 0.3 ? Silver : Hot; Dot(x + 2 + (int)((Hash(i) % 7 - 3) * p), y + 12 + (int)(p * 18), (float)(1 - p)); }
            ink = Silver; Rect(x + 1, y, 3, 2, 1f); Rect(x, y + 2, 5, 9, 0.9f); ink = Glow; Rect(x + 3, y + 2, 2, 9, 0.4f); ink = Hot; Rect(x + 1, y + 4, 2, 2, 1f); Rect(x - 1, y + 8, 1, 4, 0.9f); Rect(x + 5, y + 8, 1, 4, 0.9f);
        }

        // ---------- Mount Fuji ----------
        void Fuji(Analyzer a, double t, float dt)
        {
            const int lake = 49, cx = 116;
            Dusk(lake, 4, 0.8);
            Stars(t, 10, 14, 0.4f);
            SunDisc(172, 19 - a.Energy * 3, 13 + landPower * 2.5, 1f, Hot);
            double top = 12 - landPower * 4;
            for (int y = (int)top; y < lake; y++)
            {
                double down = y - top, half = 8 + Math.Pow(down, 1.28) * 1.02;
                for (int x = (int)(cx - half); x <= cx + half; x++)
                {
                    double u = (x - cx) / half, gully = Math.Sin(u * 15 + Math.Sin(u * 4) * 2), light = Math.Max(0.03, 0.50 - u * 0.55 + gully * 0.20 + (GrainAt(x, y) - 0.5) * 0.4), snow = 11 + 6 * Math.Abs(gully) + GrainAt(x * 3, 7) * 5;
                    if (down < snow) { ink = light > 0.26 ? Silver : Glow; Set(x, y, (float)Math.Min(1, 0.26 + 0.78 * light)); } else { ink = Glow; Set(x, y, (float)((0.07 + 0.5 * light) * (((x + y) & 1) == 0 ? 1 : 0.6) * (1 - down / 60))); }
                }
            }
            for (int b = 0; b < 3; b++)                                  // bands of mist
            {
                double bx = Fraction(t * (0.006 + b * 0.003) + b * 0.37) * 380 - 60; int y = 29 + b * 5;
                for (int j = 0; j < 3; j++) for (int i = -38 + j * 8; i < 38 - Math.Abs(j - 1) * 7; i++) if (((i + j) & 1) == 0 || j == 1) { ink = Silver; Set((int)bx + i + j * 3, y + j, (float)(0.42 * (1 - Math.Abs(i) / 44.0))); }
            }
            double ease = 1 - Math.Exp(-dt * 16);
            for (int x = 0; x < W; x++) Follow(land[0], x, 2 + Between(a.Level, (1 - Math.Abs(x - cx) / 140.0) * 14) * 25 * Ease(Math.Abs(x - cx) / 95.0 + 0.12) * (0.8 + 0.4 * GrainAt(x * 2, 12)) + GrainAt(x * 4, 3) * 2 + Calm(x, 12, 13) * Ease(Math.Abs(x - cx) / 95.0 + 0.12), ease);
            for (int x = 0; x < W; x++)                                  // the woods on the shore are the spectrum
            {
                int y0 = lake - (int)land[0][x];
                for (int y = y0; y < lake; y++) { ink = Glow; Set(x, y, y == y0 ? 0.75f : (float)(0.04 + 0.36 * Math.Max(0, GrainAt(x * 2, y * 2) - 0.35))); }
                if (x % 3 == 0) { ink = Glow; Set(x, y0 - 1, 0.5f); }
            }
            Pagoda(36, lake, a);
            Reflect(lake, 15, t, 0.55);
            Torii(214, 57);
            // a branch in blossom; the petals fall faster when the music is lively
            ink = Glow; double lx = 256, ly = 2;
            for (int i = 1; i < 12; i++) { double nx = 256 - i * 8, ny = 2 + i * 0.7 + Math.Sin(i * 1.3) * 1.6 + Sway * i * 0.10; Line(lx, ly, nx, ny, 0.65f); if (i < 7) Line(lx, ly + 1, nx, ny + 1, 0.4f); lx = nx; ly = ny; for (int f = 0; f < 4; f++) { int bx = (int)nx + Hash(i * 5 + f) % 11 - 5, by = (int)ny + Hash(i * 9 + f) % 8 - 3; ink = Hot; Rect(bx - 1, by, 3, 1, 0.9f); Rect(bx, by - 1, 1, 3, 0.9f); ink = Silver; Set(bx, by, 1f); ink = Glow; } }
            for (int i = 0; i < 34; i++)
            {
                double p = Fraction(Dance * 0.10 + Hash(i * 23) % 1000 / 1000.0), x = 262 - Hash(i * 3) % 190 - p * 92 + Math.Sin(p * 13 + i) * 5, y = p * 62;
                ink = i % 4 == 0 ? Silver : Hot; Set((int)x, (int)y, 0.95f); if (Math.Sin(p * 30 + i) > 0) Set((int)x + 1, (int)y, 0.7f);
            }
            ink = Glow;
        }

        void Pagoda(int cx, int foot, Analyzer a)
        {
            for (int f = 0; f < 4; f++)
            {
                int y = foot - f * 7, half = 9 - f * 2; float lamp = 0.35f + 0.65f * a.Level[f * 5 + 1];
                ink = Glow; Rect(cx - half + 3, y - 5, half * 2 - 5, 5, 0.08f); ink = Hot; for (int x = cx - half + 4; x < cx + half - 3; x += 3) Rect(x, y - 4, 2, 3, lamp);
                ink = Silver; Rect(cx - half, y - 6, half * 2 + 1, 1, 0.95f); Set(cx - half - 1, y - 7, 0.95f); Set(cx + half + 1, y - 7, 0.95f); ink = Glow; Rect(cx - half + 2, y - 7, half * 2 - 3, 1, 0.6f);
            }
            ink = Silver; Rect(cx, foot - 35, 1, 6, 0.95f); Rect(cx - 1, foot - 32, 3, 1, 0.8f);
        }

        void Torii(int cx, int foot)
        {
            ink = Hot; float v = 0.80f + 0.2f * Kick;
            for (int s = -1; s <= 1; s += 2) { Rect(cx + s * 12 - 1, foot - 22, 3, 22, v); for (int j = 0; j < 5; j++) if (j % 2 == 0) Rect(cx + s * 12 - 1 + (int)(Math.Sin(now * 3 + j) * 1.4), foot + 1 + j, 3, 1, 0.4f); }
            Rect(cx - 16, foot - 18, 33, 2, v); Rect(cx - 19, foot - 25, 39, 2, v); Rect(cx - 1, foot - 23, 3, 5, v); Set(cx - 20, foot - 26, v); Set(cx + 20, foot - 26, v);
            ink = Silver; Rect(cx - 20, foot - 27, 41, 1, 0.95f); Set(cx - 21, foot - 28, 0.95f); Set(cx + 21, foot - 28, 0.95f); ink = Glow;
        }

        // ---------- thunderstorm ----------
        void Thunder(Analyzer a, double t, float dt)
        {
            const int ground = 54;
            double flash = Math.Max(0, 1 - (t - landFlash) / 0.5);
            for (int y = 26; y < ground; y++) for (int x = 0; x < W; x++) { double v = (y - 26) / 28.0 * 0.6 + flash * 0.35; if (v * 16 > Bayer[(y & 3) * 4 + (x & 3)]) { ink = Glow; Dot(x, y, (float)(0.10 + v * 0.22)); } }
            for (int x = 0; x < W; x++)
            {
                int top = ground - 2 - (int)(Rough(x * 0.035 + 3, 37) * 9); ink = Glow;
                for (int y = top; y < ground; y++) Set(x, y, y == top ? 0.45f : 0.05f);
            }
            double ease = 1 - Math.Exp(-dt * 13), wind = t * 9;
            for (int x = 0; x < W; x++)                                  // the clouds are the spectrum, hanging from the sky
            {
                double bulge = Math.Abs(Math.Sin((x + wind) * 0.075)) * 4 + Math.Abs(Math.Sin((x + wind * 1.4) * 0.19)) * 2.4;
                Follow(land[0], x, 9 + bulge + Voice(a, x, 120) * 23, ease);
            }
            if (flash > 0.04) { double bx = 24 + landFork * 200; Bolt(bx, land[0][(int)bx] - 2, ground, (int)(landFork * 1000), (float)(0.35 + 0.65 * flash)); ink = Silver; Glare(bx, ground - 1, 9, (float)flash); }
            for (int x = 0; x < W; x++)
            {
                int foot = (int)land[0][x]; double slope = land[0][Math.Min(W - 1, x + 3)] - land[0][Math.Max(0, x - 3)];
                for (int y = 0; y <= foot && y < H; y++)
                {
                    double g = GrainAt(x + (int)wind, y * 2 + 7), low = y / (double)Math.Max(1, foot), v = 0.05 + 0.40 * Math.Max(0, g - 0.25) + low * low * 0.30 + slope * 0.025 + flash * (0.25 + 0.5 * g);
                    ink = v > 0.42 ? Silver : Glow; Set(x, y, (float)(Math.Max(0.03, Math.Min(0.95, v)) * (((x + y) & 1) == 0 ? 1 : 0.62)));
                }
                ink = Silver; Set(x, foot, 0.62f);
            }
            double tx = 196 + Math.Sin(t * 0.21) * 34;                   // the tornado
            int hang = (int)land[0][(int)tx];
            for (int y = hang; y < ground + 1; y++)
            {
                double k = (y - hang) / (double)Math.Max(1, ground - hang), half = 1.2 + (1 - k) * (1 - k) * 12 + landPower * 2, mid = tx + Math.Sin(y * 0.16 - t * 3) * 3.5 * k;
                for (int x = (int)(mid - half); x <= mid + half; x++) { double s = Math.Sin((x - mid) / half * 2.2 + y * 0.85 - t * 15); ink = s > 0.35 ? Silver : Glow; Set(x, y, (float)(0.22 + 0.42 * Math.Max(0, s) + flash * 0.25)); }
            }
            ink = Silver; for (int i = 0; i < 30; i++) { double w = t * 6 + i * 2.1, r = 4 + Hash(i) % 13; Dot((int)(tx + Math.Cos(w) * r), (int)(ground - 1 - Hash(i * 3) % 9 + Math.Sin(w) * 2), 0.7f); }
            for (int y = ground; y < H; y++)                             // fields bend in the gusts
                for (int x = 0; x < W; x++) { double stalk = Math.Sin(x * 0.9 + Math.Sin(x * 0.05 - t * 3) * 2.5 + y * 0.8); ink = Glow; Set(x, y, (float)(0.07 + (stalk > 0.1 ? 0.28 : 0) * (1 + 0.6 * Math.Sin(x * 0.04 - t * 3)) + flash * 0.2)); }
            Barn(44, ground + 1, t, flash);
            ink = Glow;
            for (int i = 0; i < 90; i++) { double seed = Hash(i * 3) % 1000 / 1000.0, p = Fraction(t * 1.8 + seed); int x = (int)(Hash(i * 7 + (int)(t * 1.8 + seed) * 5) % 290 - p * 16), from = 18, y = from + (int)(p * 46); Dot(x, y, 0.36f); Dot(x, y + 1, 0.36f); Dot(x - 1, y + 2, 0.36f); }
        }

        void Barn(int x, int foot, double t, double flash)
        {
            float lit = (float)(0.10 + flash * 0.4);
            ink = Glow; Rect(x, foot - 10, 24, 10, lit); for (int i = 2; i < 24; i += 3) Rect(x + i, foot - 10, 1, 10, lit * 0.3f);
            ink = Silver; for (int j = 0; j < 7; j++) { Rect(x + 10 - j * 2, foot - 17 + j, 4 + j * 4, 1, j == 0 ? 0.9f : 0.30f + (float)flash * 0.4f); Set(x + 10 - j * 2, foot - 17 + j, 0.9f); Set(x + 13 + j * 2, foot - 17 + j, 0.7f); }
            ink = Hot; Rect(x + 4, foot - 7, 4, 4, 0.7f + 0.3f * Kick); Rect(x + 16, foot - 7, 4, 4, 0.7f + 0.3f * Kick); ink = Silver; RoundFrame(x + 10, foot - 7, 4, 7, 0, 0.5f);
            int wx = x - 14, wy = foot - 25;                             // the wind wheel races
            ink = Silver; Line(wx - 4, foot, wx, wy, 0.7f); Line(wx + 4, foot, wx, wy, 0.7f); Line(wx - 3, foot - 8, wx + 3, foot - 8, 0.5f); Line(wx - 2, foot - 16, wx + 2, foot - 16, 0.5f);
            for (int i = 0; i < 8; i++) { double w = Dance * 5 + i * Math.PI / 4; Line(wx + Math.Cos(w) * 2, wy + Math.Sin(w) * 2, wx + Math.Cos(w) * 8, wy + Math.Sin(w) * 8, i % 2 == 0 ? 1f : 0.65f); }
        }

        // ---------- dragon castle ----------
        static readonly int[] TowerAt = { 62, 78, 94, 111, 129, 147, 163, 179, 195 }, TowerHalf = { 5, 4, 6, 5, 8, 5, 6, 4, 5 };
        readonly double[] tower = new double[9];

        void DragonCastle(Analyzer a, double t, float dt)
        {
            Stars(t, 40, 60, 0.75f);
            const int mx = 128, my = 22, mr = 21;                        // a huge moon behind it all
            ink = Glow; Glare(mx, my, mr + 7 + Kick * 5, 0.4f);
            for (int y = -mr; y <= mr; y++) for (int x = -mr; x <= mr; x++) if (x * x + y * y <= mr * mr) { double g = GrainAt(x + 90, y + 30); ink = g > 0.5 ? Silver : Glow; Set(mx + x, my + y, (float)(0.30 + (g - 0.35) * 0.9)); }
            for (int x = 0; x < W; x++) { int top = 50 - (int)(Rough(x * 0.04 + 2, 55) * 15); for (int y = top; y < H; y++) { ink = Glow; Set(x, y, y == top ? 0.35f : ((x + y) & 1) == 0 ? 0.10f : 0.03f); } }
            double ease = 1 - Math.Exp(-dt * 12);
            foreach (int i in new[] { 4, 3, 5, 2, 6, 1, 7, 0, 8 })       // the towers grow with their part of the sound
            {
                int d = Math.Abs(i - 4); double level = Math.Max(a.Level[d * 5], a.Level[d * 5 + 2]); tower[i] += (8 + (4 - d) * 1.6 + level * 18 - tower[i]) * ease;
                Tower(TowerAt[i], 50, TowerHalf[i], (int)tower[i], i, level, t);
            }
            ink = Glow; for (int x = 56; x < 202; x++) { int top = 44 + ((x / 3) % 2); for (int y = top; y < 54; y++) Set(x, y, y == top ? 0.8f : (y % 3 == 0 || (x + y / 3 * 3) % 7 == 0) ? 0.10f : 0.26f); }
            ink = Silver; for (int x = 56; x < 202; x++) if ((x / 3) % 2 == 0) Set(x, 44, 0.9f);
            ink = Glow; Pill(122, 46, 14, 12, 5, 0.02f); ink = Hot; for (int i = 0; i < 3; i++) Rect(125 + i * 3, 48, 1, 6, 0.55f); Glare(129, 52, 8, 0.35f + 0.5f * Kick);
            for (int x = 0; x < W; x++)                                  // the rock it stands on
            {
                double u = Math.Abs(x - 129) / 92.0; int top = u < 0.78 ? 53 : (int)(53 + (u - 0.78) * 34 + GrainAt(x * 3, 2) * 4);
                for (int y = Math.Max(0, top); y < H; y++) { double light = 0.35 - (x - 129) * 0.002 + (GrainAt(x, y) - 0.5) * 1.2; ink = y == top ? Silver : Glow; Set(x, y, (float)Math.Max(0.03, y == top ? 0.55 : light * 0.6)); }
            }
            for (int s = 0; s < 2; s++) { int bx = s == 0 ? 113 : 146; ink = Hot; for (int i = 0; i < 14; i++) { double p = Fraction(t * 1.7 + i / 14.0); Dot(bx + (int)((Hash(i + s) % 5 - 2) * (1 - p)), 56 - (int)(p * (5 + Kick * 3)), (float)(1 - p * 0.6)); } ink = Silver; Rect(bx - 2, 57, 5, 1, 0.8f); }
            Dragon(a, t);
            ink = Glow;
        }

        void Tower(int cx, int foot, int half, int tall, int seed, double level, double t)
        {
            int top = foot - tall, roof = half * 2 + 3;
            for (int y = top; y < foot; y++)
                for (int x = -half; x <= half; x++) { double u = x / (double)half; bool seam = (y - top) % 4 == 3 || (x + (y - top) / 4 * 3 + 40) % 6 == 0; ink = u < -0.7 ? Silver : Glow; Set(cx + x, y, (float)((0.40 - u * 0.24) * (seam ? 0.45 : 1) + (u < -0.7 ? 0.25 : 0))); }
            ink = Silver; for (int x = -half - 1; x <= half + 1; x++) { Set(cx + x, top, 0.8f); if (((x + half + 1) & 1) == 0) Set(cx + x, top - 1, 0.8f); }
            for (int j = 0; j < roof; j++) { double w = (half + 1) * (1 - j / (double)roof); for (int x = (int)-w; x <= w; x++) { ink = Hot; Set(cx + x, top - 2 - j, (float)(x < -w * 0.4 ? 0.85 : x < w * 0.3 ? 0.55 : 0.28)); } }
            int flag = top - 2 - roof; ink = Silver; Rect(cx, flag - 4, 1, 5, 0.9f); ink = Hot; for (int i = 1; i < 6; i++) Rect(cx + i, flag - 4 + (int)Math.Round(Math.Sin(i * 0.9 - t * 8 + seed) * 0.7), 1, 2, 0.95f);
            for (int y = top + 3, n = 0; y < foot - 7; y += 6, n++) { ink = Silver; Rect(cx - 1, y, half > 5 ? 3 : 2, 3, (n + seed + Count) % 3 == 0 ? 1f : 0.35f + 0.5f * (float)level); }
        }

        void Dragon(Analyzer a, double t)
        {
            double lap = t / 15.0 % 2; int dir = lap < 1 ? 1 : -1; double p = lap % 1, hx = dir > 0 ? -40 + p * 370 : 296 - p * 370, flap = Math.Sin(Dance * 5.5);
            Func<double, double> air = x => 17 + Math.Sin(x * 0.024) * 8 - flap * 1.6;
            double bx = hx - dir * 17, by = air(bx);                     // the shoulders
            for (int y = 0; y < 54; y++)                                 // what is behind him steps back
                for (int x = Math.Max(0, (int)hx - 62); x < Math.Min(W, (int)hx + 62); x++) { double u = (x - hx + dir * 22) / 44, v = (y - by) / 19, d = u * u + v * v; if (d < 1) draw[y * W + x] *= (float)(0.16 + 0.84 * Ease(d * 1.3 - 0.35)); }
            for (int far = 1; far >= 0; far--)                           // wings: three fingers with skin between them
            {
                double lift = -flap * 17 - 4 + far * 3, s = far == 1 ? 0.8 : 1, ox = bx + far * dir * 4;
                double[] wx = { ox, ox - dir * 8 * s, ox - dir * 25 * s, ox - dir * 21 * s, ox - dir * 27 * s, ox - dir * 17 * s, ox - dir * 17 * s, ox - dir * 7 * s }, wy = { by, by + lift * 0.9 * s, by + lift * 1.05 * s + 2, by + lift * 0.55 * s + 2, by + lift * 0.35 * s + 5, by + lift * 0.2 * s + 3, by + 5, by + 3 };
                ink = far == 1 ? Glow : Hot; Polygon(wx, wy, far == 1 ? 0.18f : 0.48f); ink = Silver; float v = far == 1 ? 0.4f : 0.95f;
                Line(wx[0], wy[0], wx[1], wy[1], v); Line(wx[1], wy[1], wx[2], wy[2], v); Line(wx[1], wy[1], wx[4], wy[4], v * 0.6f); Line(wx[1], wy[1], wx[6], wy[6], v * 0.5f);
                if (far == 0) break;
                for (int i = 0; i < 62; i++)                             // body from nose to tail
                {
                    double x = hx - dir * i, y = air(x) + (i > 26 ? Math.Sin(i * 0.15 - t * 4) * (i - 26) * 0.07 : 0), r = i < 12 ? 1.4 : i < 28 ? 1.4 + Math.Sin((i - 12) / 16.0 * Math.PI) * 2.4 : Math.Max(0.3, 1.6 - (i - 28) * 0.045);
                    for (int j = (int)-r; j <= r; j++) { ink = j < 0 ? Silver : Glow; Set((int)x, (int)(y + j), j < 0 ? 0.9f : 0.45f); }
                    if (i % 4 == 0 && i > 5 && i < 50) { ink = Hot; Set((int)x, (int)(y - r) - 1, 0.95f); }
                }
                double tailX = hx - dir * 62, tailY = air(tailX) + Math.Sin(62 * 0.15 - t * 4) * 2.5; ink = Hot; Line(tailX, tailY, tailX - dir * 4, tailY - 3, 0.9f); Line(tailX, tailY, tailX - dir * 4, tailY + 2, 0.9f);
            }
            double hy = air(hx); ink = Silver; Rect((int)hx - 2, (int)hy - 2, 6, 4, 0.95f); Rect((int)hx + (dir > 0 ? 3 : -5), (int)hy - 1, 5, 2, 0.95f); Line(hx - dir * 1, hy - 2, hx - dir * 6, hy - 5, 0.9f); ink = Hot; Set((int)hx + dir, (int)hy - 1, 1f);
            double breath = Math.Max(0, landPower - 0.28) * 1.5;         // fire on the bass
            if (breath > 0.04)
                for (int i = 0; i < 120; i++)
                {
                    double q = Fraction(t * 2.6 + Hash(i * 7) % 1000 / 1000.0), side = Hash(i * 11) % 1000 / 500.0 - 1, far = q * (14 + Math.Min(1, breath) * 42);
                    ink = q < 0.35 ? Silver : Hot; float v = (float)((1 - q * 0.7) * Math.Min(1, 0.45 + breath)); int x = (int)(hx + dir * (8 + far)), y = (int)(hy + 1 + far * 0.18 + side * far * 0.17);
                    Dot(x, y, v); Dot(x + dir, y, v * 0.7f);
                }
            ink = Glow;
        }
    }
}
