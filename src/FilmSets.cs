// Scenery for the PEAK films: clouds, camps, forests, trains, towns, fireworks. And the shots that need
// the most of it. The other shots are in FilmShots.cs, projector and actors in Films.cs.
using System;

namespace RetroDeck
{
    public partial class Oel
    {
        // ---------- sky and speed ----------
        // Torn clouds that drift by, lit from above. thick: 0 a few shreds, 1 closed.
        void Clouds(double drift, int from, int to, double thick, float v)
        {
            var map = Earth.Grain;
            for (int y = Math.Max(0, from); y < Math.Min(H, to); y++)
            {
                double edge = Math.Min(1, Math.Min(y - from + 1, to - y) / 5.0);
                for (int x = 0; x < W; x++)
                {
                    double n = World.Read(map, (x + drift) * 0.16, y * 0.9 + from) * 0.62 + World.Read(map, (x + drift * 1.15) * 0.55, y * 2.1 + 90) * 0.38, k = (n - 1 + thick * 0.62) * 3.2 * edge;
                    if (k <= 0.05) continue;
                    double above = World.Read(map, (x + drift) * 0.16, (y - 2) * 0.9 + from) * 0.62 + World.Read(map, (x + drift * 1.15) * 0.55, (y - 2) * 2.1 + 90) * 0.38;
                    bool lit = n > above + 0.015;
                    if (k * 16 < Bayer[(y & 3) * 4 + (x & 3)] && !lit) continue;
                    ink = lit ? Silver : Glow;
                    Dot(x, y, (float)(v * Math.Min(1, 0.25 + k) * (lit ? 1 : 0.6)));
                }
            }
            ink = Glow;
        }

        // Everything rushes out of one point.
        void SpeedLines(double cx, double cy, double t, double speed, int count, float v)
        {
            ink = Silver;
            for (int i = 0; i < count; i++)
            {
                int h = Hash(i * 19 + 7); double w = h % 628 / 100.0, k = Fraction(h / 628 % 100 / 100.0 + t * speed), r0 = 18 + k * k * 150, r1 = r0 + 3 + k * 20;
                Line(cx + Math.Cos(w) * r0 * 1.5, cy + Math.Sin(w) * r0 * 0.7, cx + Math.Cos(w) * r1 * 1.5, cy + Math.Sin(w) * r1 * 0.7, (float)(v * (0.2 + 0.8 * k)));
            }
            ink = Glow;
        }

        // White air in front of the lens; k 0 to 1 and back.
        void Whiteout(double k, double t)
        {
            if (k <= 0) return;
            var map = Earth.Grain;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    double n = World.Read(map, x * 0.11 + t * 30, y * 0.2 + t * 4) * 0.8 + (Bayer[(y & 3) * 4 + (x & 3)] / 16.0) * 0.4;
                    if (n < k * 1.25) { ink = n < k * 0.8 ? Silver : Glow; Dot(x, y, (float)(0.35 + 0.45 * k)); }
                }
            ink = Glow;
        }

        // Lightning: how bright it is, some seconds after it struck.
        static double Strike(double s) { return s < 0 ? 0 : Math.Max(Math.Exp(-s * 7), s < 0.4 ? 0 : 0.6 * Math.Exp(-(s - 0.4) * 6)); }

        void Bolt(double x, int seed, float v)
        {
            ink = Silver;
            double y = 0;
            for (int i = 0; y < 44; i++)
            {
                int h = Hash(i * 7 + seed); double nx = x + h % 15 - 7, ny = y + 4 + h / 15 % 5;
                Line(x, y, nx, ny, v); Line(x + 1, y, nx + 1, ny, v * 0.6f);
                if (h % 4 == 0) Line(nx, ny, nx + (h % 2 == 0 ? 11 : -11), ny + 9, v * 0.55f);
                x = nx; y = ny;
            }
            ink = Glow;
        }

        // A soft ball of cloud.
        void Puff(double cx, double cy, double r, float v)
        {
            for (int y = (int)(cy - r * 0.6); y <= cy + r * 0.6; y++)
                for (int x = (int)(cx - r); x <= cx + r; x++)
                {
                    double dx = (x - cx) / r, dy = (y - cy) / (r * 0.6), d = dx * dx + dy * dy;
                    if (d > 1 || (1 - d) * 14 < Bayer[(y & 3) * 4 + (x & 3)]) continue;
                    ink = dy < -0.1 ? Silver : Glow; Dot(x, y, (float)(v * (1 - d * 0.5)));
                }
            ink = Glow;
        }

        // What one sees from a summit: peaks out of a sea of clouds, all around.
        void Panorama(double s, double yaw, double sunTurn, float fog)
        {
            camX = World.Top; camY = World.Top; camH = Summit + 16; camYaw = yaw; camRow = 27;
            Heaven(s * 2, sunTurn, 0.03, 1, 0.3f);
            Clouds(s * 20 + yaw * 150, 1, 24, 0.5, 0.45f);
            Land(s * 2, 1, 42, fog);
        }

        // A rocket climbs and bursts. at: when it leaves the ground.
        void Firework(double s, double at, double x, double y, double size, byte colour)
        {
            double k = s - at;
            if (k < 0 || k > 2.1) return;
            if (k < 0.45)
            {
                ink = Silver;
                for (int i = 0; i < 9; i++) Dot((int)(x + (i & 1)), (int)(60 - (60 - y) * Ease(k / 0.45) + i), 0.9f - i * 0.1f);
                ink = Glow; return;
            }
            k -= 0.45;
            if (k < 0.09) { ink = Silver; Glare(x, y, 11, 1f); }
            double far = size * (1 - Math.Exp(-k * 4.2));
            for (int i = 0; i < 30; i++)
            {
                double w = i * Math.PI / 15, own = i % 3 == 0 ? 0.55 : i % 3 == 1 ? 0.8 : 1;
                for (int q = 0; q < 5; q++)
                {
                    double f = far * own * (1 - q * 0.09);
                    ink = q == 0 ? Silver : colour;
                    double shine = (1 - k / 1.65) * (1 - q * 0.17); if (k > 0.8 && Hash(i + (int)(s * 24)) % 3 == 0) shine *= 0.2;
                    Dot((int)Math.Round(x + Math.Cos(w) * f * 1.15), (int)Math.Round(y + Math.Sin(w) * f + k * k * 7), (float)shine);
                }
            }
            ink = Glow;
        }

        // ---------- camp ----------
        void SmallTent(double x, double y, double k, double s, int seed)
        {
            float lamp = (float)(0.50 + 0.12 * Math.Sin(s * 7 + seed) * Math.Sin(s * 4.1 + seed));
            ink = seed % 2 == 0 ? Glow : Hot;
            Polygon(new[] { x - 14 * k, x - 4 * k, x + 4 * k, x + 14 * k }, new[] { y, y - 12 * k, y - 13 * k, y }, lamp);
            ink = Silver; Line(x - 14 * k, y, x - 4 * k, y - 12 * k, 0.8f); Line(x - 4 * k, y - 12 * k, x + 4 * k, y - 13 * k, 0.9f); Line(x + 4 * k, y - 13 * k, x + 14 * k, y, 0.55f);
            Line(x + 4 * k, y - 13 * k, x + 1 * k, y, 0.3f); Line(x - 14 * k, y, x - 18 * k, y + 1, 0.3f); Line(x + 14 * k, y, x + 18 * k, y + 1, 0.3f);
            ink = Glow;
        }

        void Fire(double x, double y, double s)
        {
            ink = Hot; Glare(x, y - 3, 10 + Math.Sin(s * 17) * 1.5 + Kick * 3, 0.30f);
            for (int i = 0; i < 44; i++)
            {
                int h = Hash(i * 5 + 3); double k = Fraction(h % 97 / 97.0 + s * (1.6 + h % 3 * 0.4));
                ink = k < 0.4 ? Silver : Hot; Set((int)Math.Round(x + (h % 9 - 4) * (1 - k) * 0.8 + Math.Sin(k * 7 + i) * 0.8), (int)(y - 1 - k * 13), (float)(1 - k * 0.5));
            }
            for (int i = 0; i < 12; i++)                              // sparks
            {
                int h = Hash(i * 11 + 8); double k = Fraction(h % 89 / 89.0 + s * 0.8);
                ink = Hot; Dot((int)(x + (h % 7 - 3) + Math.Sin(k * 9 + i) * 4 + k * 12), (int)(y - 7 - k * 30), (float)(0.9 * (1 - k)));
            }
            ink = Silver; Bone(x - 5, y, x + 5, y - 1, 1.4, 0.35f); Bone(x - 4, y - 1, x + 4, y, 1.4, 0.45f);
            ink = Glow;
        }

        // A line of little flags in the wind.
        void Pennants(double x0, double y0, double x1, double y1, double sag, double s)
        {
            int n = (int)(Math.Abs(x1 - x0) / 7);
            for (int i = 0; i <= n * 7; i++)
            {
                double k = i / (n * 7.0), x = x0 + (x1 - x0) * k, y = y0 + (y1 - y0) * k + Math.Sin(k * Math.PI) * (sag + Math.Sin(s * 6) * 0.8);
                ink = Silver; Dot((int)x, (int)y, 0.6f);
                if (i % 7 > 3) continue;
                ink = i / 7 % 3 == 0 ? Hot : i / 7 % 3 == 1 ? Silver : Glow;
                double wave = Math.Sin(s * 13 + i * 0.4) * 1.1;
                for (int j = 1; j < 5; j++) Set((int)(x + wave * j / 4), (int)y + j, 0.85f);
            }
            ink = Glow;
        }

        // The base camp before dawn. Head lamps are already on their way up.
        void TentShot(double s)
        {
            Stars(s * 2, 34, 70, 0.9f);
            Clouds(s * 34, 3, 22, 0.55, 0.45f);
            ShootingStar((s - 0.7) / 0.6, 250, 3);
            int dx = 108 - (int)(s * 7);
            Place(massif, dx, 2, 0.75, 99, 1);
            for (int i = 0; i < 11; i++)                              // a chain of lights climbs the face
            {
                double u = i * 0.075 + s * 0.07, x = dx + 26 + 47 * u + Math.Sin(u * 19) * 7 * (1 - u), y = 54 - 40 * u;
                if (u > 0.96) continue;
                ink = Silver; Set((int)x, (int)y, 1f); Glare(x + 2, y, 3.2, (float)(0.35 + 0.3 * Math.Abs(Math.Sin(s * 6 + i * 2))));
            }
            for (int x = 0; x < W; x++)
            {
                int top = 52 + (int)Math.Round(Math.Sin(x * 0.03 + 1) * 1.8 + Math.Sin(x * 0.11) * 0.7);
                for (int y = top; y < H; y++)
                {
                    double lit = Math.Max(0, 1 - Math.Abs(x - 62) / 70.0), warm = Math.Max(0, 1 - Math.Sqrt((x - 122) * (x - 122) + (y - 55) * (y - 55) * 9) / (32 + Math.Sin(s * 17) * 3)), grain = Rough(x * 0.3 + y * 0.9, 12);
                    int grid = Bayer[(y & 3) * 4 + (x & 3)];
                    ink = warm * 16 > grid ? Hot : lit * 16 > grid ? Glow : Silver;
                    Set(x, y, (float)(y == top ? 0.55 + 0.4 * Math.Max(lit, warm) : (((x + y) & 1) == 0 ? 0.16 + 0.4 * lit + 0.35 * warm : 0.07 + 0.2 * lit + 0.15 * warm) * (0.5 + grain)));
                }
            }
            SmallTent(164, 54, 0.8, s, 2); SmallTent(200, 55, 1, s, 3); SmallTent(236, 54, 0.75, s, 4);
            float lamp = (float)(0.62 + 0.10 * Math.Sin(s * 9) * Math.Sin(s * 5.3));      // the big tent glows from inside
            ink = Glow;
            Polygon(new double[] { 28, 60, 94, 88, 34 }, new double[] { 54, 23, 54, 56, 56 }, lamp);
            for (int y = 25; y < 55; y++)
                for (int x = 30; x < 93; x++)
                    if (draw[y * W + x] == lamp) Set(x, y, (float)(lamp * (0.55 + 0.75 * Math.Max(0, 1 - Math.Sqrt((x - 60) * (x - 60) + (y - 44) * (y - 44)) / 26)) * ((x - 60) % 11 == 0 ? 0.6 : 1)));
            double lean = Math.Sin(s * 7) * 3;                        // somebody packs up in there
            Bone(48 + lean, 54, 49 + lean, 45, 6, 0.10f); Ball(50 + lean, 40, 3, 0.10f); Bone(49 + lean, 45, 57 + lean, 42 + Math.Sin(s * 15) * 3, 2, 0.10f);
            ink = Silver;
            Line(60, 22, 28, 54, 0.95f); Line(60, 22, 94, 54, 0.7f); Line(60, 22, 62, 55, 0.35f); Line(60, 22, 16, 54, 0.25f); Line(60, 22, 106, 54, 0.25f);
            Polygon(new double[] { 63, 70, 78, 74 }, new double[] { 55, 38, 55, 55 }, 0.12f); Line(70, 38, 78, 55, 0.8f);      // its open door
            Pennants(60, 20, 150, 29, 7, s); ink = Silver; Rect(150, 28, 1, 26, 0.7f);
            Rect(60, 13, 1, 10, 0.9f); ink = Hot; for (int i = 0; i < 8; i++) Rect(61 + i, 14 + (int)Math.Round(Math.Sin(i * 0.9 - s * 14) * 0.9), 1, 4, 0.95f);
            ink = Silver; Bone(106, 55, 109, 47, 4, 0.5f); Ball(110, 44 + Math.Sin(s * 5) * 0.5, 2.2, 0.9f); ink = Hot; Bone(108, 50, 114, 51 + Math.Sin(s * 9), 1.6, 0.8f);      // warming his hands
            Fire(122, 55, s);
            for (int q = 0; q < 3; q++)                               // and off they go
            {
                double go = s - 0.7 - q * 0.55; if (go < 0) continue;
                double x = 74 + go * 66;
                if (q == 0) HeadLamp(x + 5, 35, 0.10, 60);
                Walker(x, 56 + q % 2, 0.95 - q * 0.04, go * 12.5 + q, 0.18, 0, 0, 0, 0);
            }
            Pine(6, 58, 25, 0.75f); Pine(17, 61, 17, 0.6f); Pine(250, 61, 29, 0.75f);
            Blizzard(s, 40, 40, 14, 0.7f);
        }

        // Across a crevasse on a ladder. Better not look down.
        void LadderShot(double s)
        {
            double cam = s * 9 + 2, jolt = s > 2.0 && s < 2.5 ? Math.Sin(s * 70) * 1.6 * (2.5 - s) / 0.5 : 0;
            Dusk(40, 0, 0.9); Stars(s, 16, 26, 0.5f); Clouds(s * 46, 2, 24, 0.6, 0.5f);
            Place(massif, 60 - (int)(cam * 0.25), -14, 0.65, 99, 1);
            const int deck = 35;
            double left = 84 - cam, right = 214 - cam, at = 52 + s * 41 - cam, span = right - left;
            Func<double, double> sag = x => { double u = (x - left) / span; if (u <= 0 || u >= 1) return 0; double load = Math.Max(0, 1 - Math.Abs(x - at) / (span * 0.6)); return Math.Sin(u * Math.PI) * (2 + 4 * load) + jolt; };
            var wallL = new double[H]; var wallR = new double[H];
            for (int y = 0; y < H; y++) { wallL[y] = left + 6 - (Rough(y * 0.11, 61) - 0.2) * 22 + (y - deck) * 0.42; wallR[y] = right - 6 + (Rough(y * 0.12, 62) - 0.2) * 22 - (y - deck) * 0.42; }
            for (int x = 0; x < W; x++)
            {
                int top = deck + 1 - (int)(Rough((x + cam) * 0.06, 8) * 3);
                for (int y = top; y < H; y++)
                {
                    if (x < wallL[y] || x > wallR[y])
                    {
                        double depth = y - top, rim = x < wallL[y] ? wallL[y] - x : x - wallR[y];
                        if (depth < 4) { ink = Silver; Set(x, y, (float)(0.95 - depth * 0.12 - 0.2 * Rough((x + cam) * 0.05 + depth * 0.02, 22))); continue; }
                        double v = (0.62 - depth * 0.012) * (0.45 + 0.9 * Rough(depth * 0.33 + Math.Sin((x + cam) * 0.07) * 0.8, 24)) + (rim < 2 ? 0.45 : 0) + (rim < 7 ? 0.12 : 0);
                        ink = v > 0.62 ? Silver : Glow; Set(x, y, (float)Math.Max(0.05, Math.Min(1, v)));
                    }
                    else if (y >= deck)                                // the far wall, and the dark below
                    {
                        double depth = (y - deck) / 29.0, v = 0.34 * (1 - depth) * (0.3 + Rough((x + cam * 0.5) * 0.12 + y * 0.05, 25)) * (Math.Sin((x + cam * 0.5) * 0.35 + Rough(y * 0.1, 4) * 5) > 0 ? 1 : 0.45);
                        ink = Glow; Set(x, y, (float)v);
                    }
                }
            }
            for (int n = 0; n < 12; n++)                              // icicles and falling ice
            {
                int h = Hash(n * 13 + 2); double x = n < 6 ? left + 2 - n * 4 : right - 2 + (n - 6) * 4, k = Fraction(h % 83 / 83.0 + s * 0.9);
                ink = Silver; for (int j = 0; j < 4 + h % 8; j++) Set((int)x, deck + 4 + j, 0.95f - j * 0.07f);
                ink = n % 2 == 0 ? Silver : Glow; Rect((int)(left + 6 + h % 100 / 100.0 * (span - 12)), (int)(deck + k * k * 34), 1 + h % 2, 1 + h % 2, (float)(0.9 * (1 - k)));
            }
            for (int q = 0; q < 2; q++)                               // the ladder: two rails with rungs
            {
                ink = q == 0 ? Glow : Silver;
                for (double x = left - 14; x <= right + 14; x++) Set((int)x, (int)Math.Round(deck + sag(x) + q * 2), q == 0 ? 0.55f : 1f);
            }
            ink = Silver; for (double x = left - 12; x <= right + 12; x += 5) Rect((int)x, (int)Math.Round(deck + sag(x)), 1, 4, 0.75f);
            double step = s * 11, wait = at - 44;
            Walker(Math.Min(wait, left - 4), deck + 1, 0.95, wait < left - 4 ? step : 0, 0.06, wait < left - 4 ? 0 : 1, 0, 0, 0);
            double hand = deck + sag(at) - 15;
            ink = Hot;                                                // the rope they hold on to
            for (double x = left - 20; x <= right + 20; x++) { double u = Math.Min(1, Math.Abs(x - at) / Math.Max(1, x < at ? at - left + 20 : right + 20 - at)); Dot((int)x, (int)(hand - 4 * u + Math.Sin(u * Math.PI) * 6), 0.85f); }
            Walker(at, deck + 1 + sag(at), 1.12, step, 0.10 + jolt * 0.12, s > 1.95 && s < 2.6 ? 2 : 0, at + 8, hand - 1, 0);
            Blizzard(s, 46, 70, 26, 0.75f);
        }

        // ---------- downhill: between the trees ----------
        void SkiTips(double s, double carve)
        {
            for (int q = -1; q <= 1; q += 2)
            {
                double x = 128 + q * 17 + carve * 0.4, tip = x + carve - q * 4, y = 40 + Math.Sin(s * 29 + q) * 1.1;
                ink = Hot; Polygon(new[] { x - 7, x + 7, tip + 3, tip, tip - 3 }, new[] { 64.0, 64.0, y + 2, y - 2, y + 2 }, 0.9f);
                ink = Silver; Line(x - 7, 64, tip - 3, y + 2, 1f); Line(x + 7, 64, tip + 3, y + 2, 0.6f); Line(x, 64, tip, y + 3, 1f); Rect((int)tip - 1, (int)y - 3, 3, 2, 1f);
                for (int i = 0; i < 26; i++) { int h = Hash(i * 3 + q + (int)(s * 30) * 7); Dot((int)(tip + q * (2 + h % 22) - carve * 0.5), (int)(y + 6 - h / 22 % 12), 0.8f - h % 22 * 0.03f); }      // snow off the edges
            }
            ink = Glow;
        }

        void ForestRun(double s)
        {
            double way = s * 46, sway = Math.Sin((way + 5) * 0.07) * 13, turn = Math.Cos((way + 5) * 0.07), hop = s > 2.35 && s < 3.05 ? Math.Sin((s - 2.35) / 0.7 * Math.PI) : 0, row = 21 + hop * 9 + Math.Sin(s * 23) * 0.6;
            Dusk((int)row + 8, 0, 0.9); Rays(196 - turn * 24, 12, 10, s * 2, 0.45f); SunDisc(196 - turn * 24, 12, 9, 0.95f, Hot);
            Place(range, (int)(-turn * 22), (int)row - 30, 0.8, 99, 1);
            var map = Earth.Grain;
            for (int y = (int)row; y < H; y++)
            {
                double z = 110 / (y - row + 1.2), air = Math.Max(0.15, 1 - z / 90), track = Math.Sin((z + way) * 0.07) * 13;
                for (int x = 0; x < W; x++)
                {
                    double wx = (x - 128) * z / 110 * 1.6 + sway, n = World.Read(map, wx * 1.1 + 200, (z + way) * 0.8) * 0.55 + World.Read(map, wx * 4.5 + 40, (z + way) * 3.1) * 0.45, v = (0.12 + 0.95 * n) * air;
                    if (Math.Abs(wx - track) < 0.5 || Math.Abs(wx - 1.8 - track) < 0.5) v *= 0.35;      // tracks of those ahead
                    ink = n > 0.45 ? Silver : Glow; Set(x, y, (float)(((x + y) & 1) == 0 ? v : v * 0.6));
                }
            }
            const double gap = 2.6;
            int first = (int)Math.Floor(way / gap);
            bool rival = false;
            for (int i = 32; i >= 0; i--)
            {
                double z = (first + i) * gap - way + 1.2;
                if (z < 1.2) continue;
                if (!rival && z < 13) { rival = true; Rival(s, 128 + (Math.Sin((13 + way) * 0.07) * 13 - sway) * 5.2, row + 11, Math.Cos((13 + way) * 0.07) * 4); }
                int hh = Hash(first + i + 900); double side = hh % 2 == 0 ? 1 : -1, wx2 = Math.Sin((first + i) * gap * 0.07) * 13 + side * (3.6 + hh / 2 % 100 * 0.24), k = 110 / z, sx = 128 + (wx2 - sway) * k / 1.6, foot = row + k + 1;
                if (sx < -60 || sx > W + 60) continue;
                int tall = (int)Math.Min(84, 5.2 * k * (0.8 + hh / 200 % 5 * 0.1));
                if (tall < 3) continue;
                Pine((int)sx, (int)foot, tall, (float)Math.Max(0.25, 0.95 - z / 85));
                if (tall > 14) { ink = Silver; for (int b = 0; b < 4; b++) { int by = (int)foot - tall + 3 + b * tall / 5, half = b * tall / 22 + 1; Rect((int)sx - half, by, half, 1 + tall / 40, 0.85f); } }      // snow lies on the boughs
            }
            SpeedLines(128, row, s, 2.6, 60, 0.75f);
            SkiTips(s, turn * 15);
            if (s > 3.05) Burst(128, 58, (s - 3.05) / 0.5, 34, 90, 12);
        }

        // Somebody races ahead, seen from behind.
        void Rival(double s, double x, double y, double tilt)
        {
            ink = Silver; Bone(x - 3, y + 4, x - 2, y, 1.6, 0.6f); Bone(x + 3, y + 4, x + 2, y, 1.6, 0.6f); Rect((int)x - 4, (int)y + 4, 3, 2, 1f); Rect((int)x + 2, (int)y + 4, 3, 2, 1f);
            ink = Glow; Bone(x, y, x + tilt * 0.5, y - 6, 5, 1f);
            ink = Silver; Ball(x + tilt, y - 10, 2.3, 1f); Line(x + tilt, y - 5, x + 7, y - 2, 0.8f); Line(x + tilt, y - 5, x - 7, y - 2, 0.8f);
            for (int f = 0; f < 34; f++) { int h = Hash(f + (int)(s * 30) * 9); Dot((int)(x - tilt * 2 + h % 21 - 10), (int)(y + 6 - h / 21 % 9), 0.85f); }
            ink = Glow;
        }

        // ---------- the eagle dives ----------
        void EagleFold(double x, double y, double k, double roll)
        {
            double c = Math.Cos(roll), n = Math.Sin(roll);
            Func<double, double, double> px = (a, b) => x + (a * c - b * n) * k, py = (a, b) => y + (a * n + b * c) * k;
            for (int w = -1; w <= 1; w += 2)                          // wrists far out, the tips swept back
            {
                double[] ax = { 2, 9, 18, 21, 19, 13, 9, 3 }, ay = { -6, -9, -6, 2, 20, 9, 6, 7 }; var qx = new double[8]; var qy = new double[8];
                for (int f = 0; f < 8; f++) { qx[f] = px(ax[f] * w, ay[f]); qy[f] = py(ax[f] * w, ay[f]); }
                ink = Glow; Polygon(qx, qy, 0.5f);
                ink = Silver;
                Bone(qx[0], qy[0], qx[1], qy[1], 2.2 * k, 1f); Bone(qx[1], qy[1], qx[2], qy[2], 2 * k, 1f); Bone(qx[2], qy[2], qx[3], qy[3], 1.6 * k, 1f); Line(qx[3], qy[3], qx[4], qy[4], 1f);
                for (int f = 0; f < 4; f++) Line(px((18 - f * 3.4) * w, -3), py((18 - f * 3.4) * w, -3), px((17.5 - f * 4) * w, 14 - f * 3), py((17.5 - f * 4) * w, 14 - f * 3), 0.75f);
            }
            ink = Silver; Polygon(new[] { px(-2, 9), px(2, 9), px(3, 20), px(-3, 20) }, new[] { py(-2, 9), py(2, 9), py(3, 20), py(-3, 20) }, 0.6f);
            ink = Glow; Bone(px(0, -4), py(0, -4), px(0, 10), py(0, 10), 4.4 * k, 0.6f); for (int f = 0; f < 4; f++) Line(px(-2, f * 3), py(-2, f * 3), px(2, f * 3), py(2, f * 3), 1f);
            ink = Silver; Ball(px(0, -8), py(0, -8), 3.2 * k, 1f);
            ink = Glow;
        }

        void EagleDive(double s)
        {
            double k = Math.Min(1, s / 3.0), fall = k * k, an = 4.4, far = 96 + s * 20;
            camX = World.Top + Math.Cos(an) * far; camY = World.Top + Math.Sin(an) * far;
            camH = Math.Max(150 - 128 * fall, Ground(camX, camY) + 8); camYaw = an + Math.Sin(s * 2.1) * 0.22; camRow = -16 + 42 * Ease((s - 1.7) / 1.5);
            Heaven(s, an + 0.3, 0.10, 0.85, 0);
            Land(s, 1, 52, 0);
            for (int i = 0; i < 4 && s < 2.2; i++) { double q = Fraction(s * 1.5 + i / 4.0); Puff(128 + (i % 2 == 0 ? -1 : 1) * (30 + q * q * 170), 34 + (i - 1.5) * 10 * (1 + q * 3), 5 + q * q * 34, (float)(1.5 * q * (1 - q))); }
            SpeedLines(128, 26, s, 1.6 + k, 50 + (int)(60 * k), 0.8f);
            double x = 128 + Math.Sin(s * 2.1) * 20;
            if (s < 2.9) EagleFold(x, 34 + Math.Sin(s * 31) * 0.7, 1.15, Math.Sin(s * 3.2) * 0.5); else EagleWide(x, 36, 1.15, Math.Sin(s * 2) * 0.25, 0.5 - (s - 2.9) * 0.8, false);
        }

        // ---------- the pass ----------
        // A viaduct in the distance and the night express on it.
        void Express(double scroll, int deck, double head, float v)
        {
            for (int x = 0; x < W; x++)
            {
                double u = Fraction((x + scroll) / 22) * 22, arch = Math.Sqrt(Math.Max(0, 1 - (u - 11) * (u - 11) / 72)) * 9;
                for (int y = deck; y < deck + 16; y++) if (y < deck + 3 || Math.Abs(u - 11) > 8.5 || y < deck + 12 - arch) { ink = Glow; Set(x, y, (float)(v * (y == deck ? 1 : u < 4 ? 0.55 : 0.32))); }
            }
            for (int c = 0; c < 7; c++)
            {
                int x0 = (int)(head - c * 27);
                for (int i = 0; i < 25; i++)
                    for (int j = 0; j < 6; j++)
                    {
                        if (c == 0 && i > 20 && j < i - 20) continue;
                        bool pane = (j == 2 || j == 3) && i % 6 > 2; ink = pane && c % 3 == 1 ? Hot : pane ? Glow : Silver;
                        Set(x0 + i, deck - 6 + j, pane ? 1f : j == 0 ? 0.6f : 0.22f);
                    }
            }
            ink = Silver; for (int i = 0; i < 40; i++) for (int j = -i / 8; j <= i / 8; j++) if (((i + j) & 1) == 0) Dot((int)head + 25 + i, deck - 3 + j, 0.6f * (1 - i / 40f));
            ink = Glow;
        }

        void TownLights(int x0, int x1, int y0, int y1, int count, double s, int seed)
        {
            for (int i = 0; i < count; i++)
            {
                int h = Hash(i * 7 + seed), x = x0 + h % Math.Max(1, x1 - x0), y = y0 + (int)(h / 331 % 100 / 100.0 * (y1 - y0));
                ink = i % 7 == 0 ? Hot : i % 3 == 0 ? Silver : Glow; Dot(x, y, 0.4f + 0.4f * (float)Math.Abs(Math.Sin(s * 1.6 + i)) + (i % 5 == Count % 5 ? 0.3f * Kick : 0));
            }
            ink = Glow;
        }

        // Over the gorge on a suspension bridge, the moon in the river.
        void BridgeShot(double s)
        {
            const int deck = 42; const double gap = 210; double way = s * 150;
            Stars(s, 34, 50, 0.9f); Moon(196 - (int)(s * 4), 15, 12, 0.95f); Clouds(s * 40, 4, 26, 0.62, 0.5f);
            Place(middle, (int)(60 - s * 10), -2, 0.7, 99, 1); Place(massif, (int)(-70 - s * 16), 6, 0.6, 99, 1);
            Rect(0, 47, W, H - 47, 0f);
            for (int y = 47; y < H; y++)                              // water far below
                for (int x = 0; x < W; x++)
                {
                    double shine = Math.Max(0, 1 - Math.Abs(x - 196 + s * 4) / (6 + (y - 47) * 1.1)), g = Math.Sin((x + way * 0.45) * 0.21 + y * 1.9) * Math.Sin((x + way * 0.45) * 0.083 - y * 1.3 + s * 5);
                    ink = shine > 0.1 ? Silver : Glow; if (g > 0.35 - shine * 0.7) Dot(x, y, (float)(0.14 + 0.2 * g + 0.75 * shine));
                }
            for (int x = 0; x < W; x++)                               // cables and hangers
            {
                double u = Fraction((x + way) / gap) * 2 - 1; int y = (int)(deck - 4 - 34 * u * u), mark = (int)Math.Floor(x + way);
                ink = Silver; Dot(x, y, 0.95f); Dot(x, y + 1, 0.5f);
                if (mark % 9 == 0) for (int j = y; j < deck; j++) Dot(x, j, 0.42f);
                Rect(x, deck, 1, 1, 0.9f); ink = Glow; Rect(x, deck + 1, 1, 3, mark % 6 < 3 ? 0.35f : 0.12f);
            }
            Coupe(112 + (int)(Math.Sin(s * 1.9) * 10), deck - 12 - (Kick > 0.45f ? 1 : 0), way * 0.2);
            for (double x = -Fraction(way / gap) * gap; x < W + 12; x += gap)
            {
                ink = Silver; Rect((int)x - 4, 2, 3, 62, 0.5f); Rect((int)x + 3, 2, 3, 62, 0.28f); for (int j = 8; j < 40; j += 10) Rect((int)x - 2, j, 5, 2, 0.6f);
                Rect((int)x - 6, 1, 14, 2, 1f); ink = Hot; Glare(x + 1, 2, 4 + Kick * 3, 0.9f);
            }
            Blizzard(s, 36, 160, 12, 0.6f);
        }
    }
}
