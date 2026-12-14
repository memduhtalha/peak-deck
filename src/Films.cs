// PEAK films: short stories around the summit, told in shots like a real film. This file holds the
// projector, the mountains in three dimensions and the actors; the stories are in FilmShots.cs.
using System;

namespace RetroDeck
{
    public partial class Oel
    {
        public static readonly string[] FilmStyles = { "All films|Alle Filme", "To the top|Gipfelsturm", "Downhill|Abfahrt", "Flight of the eagle|Adlerflug", "Mountain pass|Passstraße" };

        class Shot
        {
            public readonly double Long;
            public readonly Action<double> Play;        // gets the seconds since the cut
            public Shot(double seconds, Action<double> play) { Long = seconds; Play = play; }
        }

        // ---------- the projector ----------
        Shot[][] reels;
        int filmStyle = -1, filmNo;
        double filmFrom, filmLast = -9;
        Analyzer sound;
        float filmStep;
        public int FilmsDone;                           // the automatic show waits for the end of a film

        void Film(Analyzer a, double t, float dt)
        {
            if (reels == null) reels = new[] { ToTheTop(), Downhill(), Eagle(), Pass() };
            int wanted = style % FilmStyles.Length;
            if (t - filmLast > 0.5 || t < filmLast || wanted != filmStyle) { filmFrom = t; filmStyle = wanted; filmNo = Math.Max(0, wanted - 1); }
            filmLast = t; sound = a; filmStep = dt;
            double s = t - filmFrom;
            int n = 0;
            var reel = reels[filmNo];
            while (n < reel.Length && s >= reel[n].Long) s -= reel[n++].Long;
            if (n == reel.Length)
            {
                FilmsDone++;
                if (wanted == 0) filmNo = (filmNo + 1) % reels.Length;
                reel = reels[filmNo]; filmFrom = t; s = 0; n = 0;
            }
            ink = Glow;
            reel[n].Play(s);
            bool last = n == reel.Length - 1;
            double open = Math.Min(1, s / (n == 0 ? 0.9 : 0.16)), shut = Math.Min(1, (reel[n].Long - s) / (last ? 0.9 : 0.12));
            float lamp = (float)Math.Min(open, shut);
            if (lamp < 1) for (int i = 0; i < draw.Length; i++) draw[i] *= lamp;
            ink = Glow;
        }

        // The name of the film over its first shot.
        void FilmTitle(int film, double s)
        {
            double show = Math.Min(Ease((s - 0.8) / 0.5), 1 - Ease((s - 4.1) / 0.5));
            if (show < 0.2) return;
            string name = Lang.T(FilmStyles[film]).ToUpperInvariant();
            var m = Text(name, 18, true);
            for (int size = 16; m.W > 146 && size > 9; size--) m = Text(name, size, true);
            var sub = Pixel(Lang.T("A PEAK FILM|EIN PEAK-FILM"));
            Dim(m, 12, 16, 2, show); Dim(sub, 13, 7, 1, show);
            Chrome(m, 12, 16, show, (s - 1.2) * 150, 0, W);
            ink = Glow; Blit(sub, 13, 7, (float)show * 0.9f, 0, W);
        }

        // Darkens the picture around letters; k = 1 makes it black there.
        void Dim(Mask m, int x, int y, int wide, double k) { Dim(m, x, y, wide, k, W); }

        void Dim(Mask m, int x, int y, int wide, double k, int right)
        {
            for (int j = -wide; j < m.H + wide; j++)
                for (int i = -wide; i < m.W + wide; i++)
                {
                    if (x + i < 0 || x + i >= right || y + j < 0 || y + j >= H) continue;
                    bool near = false;
                    for (int b = Math.Max(0, j - wide); b <= Math.Min(m.H - 1, j + wide) && !near; b++)
                        for (int a = Math.Max(0, i - wide); a <= Math.Min(m.W - 1, i + wide) && !near; a++) near = m.Bits[b * m.W + a];
                    if (near) draw[(y + j) * W + x + i] *= (float)(1 - k);
                }
        }

        void FilmEnd(double s, int x, int y)
        {
            double show = Ease(s / 0.7);
            if (show <= 0.02) return;
            var m = Logo();
            Dim(m, x, y, 2, show);
            Chrome(m, x, y, show, x - 20 + (s - 0.4) * 130, 0, W);
        }

        // ---------- mountains in three dimensions ----------
        // A map of heights that repeats at its borders, with one great summit in the middle.
        class World
        {
            public const int N = 512, Top = N / 2;
            public const float Lake = 11;
            public readonly float[] High = new float[N * N], Light = new float[N * N], Grain = new float[N * N];

            static double Noise(double x, double y, int period, int seed)
            {
                int i = (int)Math.Floor(x), j = (int)Math.Floor(y);
                double f = x - i, g = y - j;
                f = f * f * (3 - 2 * f); g = g * g * (3 - 2 * g);
                Func<int, int, double> at = (p, q) => (Hash((p % period) * 7919 + (q % period) * 104729 + seed * 1301) & 1023) / 1023.0;
                double a = at(i, j), b = at(i + 1, j), c = at(i, j + 1), d = at(i + 1, j + 1);
                return (a + (b - a) * f) * (1 - g) + (c + (d - c) * f) * g;
            }

            public World()
            {
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        double ridge = 0, part = 0.5;
                        for (int o = 0, p = 8; o < 4; o++, p *= 2)
                        {
                            double n = 1 - Math.Abs(Noise(x * p / (double)N, y * p / (double)N, p, o) * 2 - 1);
                            ridge += n * n * part; part *= 0.40;
                        }
                        double dx = x - Top, dy = y - Top, far = Math.Sqrt(dx * dx + dy * dy), turn = Math.Atan2(dy, dx);
                        double wide = 128 * (1 + 0.20 * Math.Cos(3 * turn + 1) + 0.10 * Math.Cos(5 * turn)), cone = Math.Pow(Math.Max(0, 1 - far / wide), 1.75);
                        double h = (2 + 66 * ridge) * (1 - 0.85 * cone) + 112 * cone + (ridge - 0.45) * 44 * Math.Min(1, far / 22) * Math.Min(1, cone * 4);
                        // gullies between the spurs that run down from the summit; nothing is higher than the summit
                        double bent = turn * 3.5 + 1.1 * Math.Sin(far * 0.055 + turn) + (ridge - 0.45) * 0.9, gully = Math.Abs(Math.Cos(bent));
                        h -= gully * 17 * Math.Min(1, far / 30) * Math.Min(1, cone * 5);
                        h = Math.Min(h, Math.Max(70, 114 - far * 0.75));
                        High[y * N + x] = (float)Math.Max(Lake, h);
                        Grain[y * N + x] = (float)Noise(x / 4.0, y / 4.0, N / 4, 77);
                    }
                for (int y = 0; y < N; y++)                            // the sun stands low in the west
                    for (int x = 0; x < N; x++)
                    {
                        double gx = High[y * N + (x + 1) % N] - High[y * N + (x + N - 1) % N], gy = High[(y + 1) % N * N + x] - High[(y + N - 1) % N * N + x];
                        Light[y * N + x] = (float)(0.46 + 0.44 * (gx * 0.28 + gy * 0.15) / Math.Sqrt(1 + (gx * 0.28 + gy * 0.15) * (gx * 0.28 + gy * 0.15)));
                    }
            }

            public static float Read(float[] map, double x, double y)
            {
                int i = (int)Math.Floor(x), j = (int)Math.Floor(y);
                float f = (float)(x - i), g = (float)(y - j);
                int a = i & (N - 1), b = (i + 1) & (N - 1), c = (j & (N - 1)) * N, d = ((j + 1) & (N - 1)) * N;
                return (map[c + a] * (1 - f) + map[c + b] * f) * (1 - g) + (map[d + a] * (1 - f) + map[d + b] * f) * g;
            }
        }

        static readonly Lazy<World> world = new Lazy<World>(() => new World());      // made once, also when two ask at the same time
        static World Earth { get { return world.Value; } }
        static double Ground(double x, double y) { return World.Read(Earth.High, x, y); }
        static double Summit { get { return Ground(World.Top, World.Top); } }

        const double Lens = 150;
        double camX, camY, camH, camYaw, camRow;        // where the camera stands, looks, and the row of the horizon

        // Places the camera at an angle and a distance from the summit, looking at it.
        void Circle(double angle, double far, double height, double row)
        {
            camX = World.Top + Math.Cos(angle) * far; camY = World.Top + Math.Sin(angle) * far;
            camH = Math.Max(height, Ground(camX, camY) + 5); camYaw = angle + Math.PI; camRow = row;
        }

        bool Project(double x, double y, double h, out double sx, out double sy, out double size)
        {
            double dx = x - camX, dy = y - camY, c = Math.Cos(camYaw), s = Math.Sin(camYaw), z = dx * c + dy * s;
            sx = sy = size = 0;
            if (z < 2) return false;
            size = Lens / z; sx = 128 + (-dx * s + dy * c) * size; sy = camRow + (camH - h) * size;
            return true;
        }

        // Stars, dusk and the sun in the direction the camera looks.
        void Heaven(double t, double sunTurn, double sunHigh, double dusk, float stars)
        {
            if (dusk > 0) Dusk((int)camRow + 14, 0, dusk);
            if (stars > 0)
            {
                ink = Silver;
                for (int i = 0; i < 90; i++)
                {
                    int x = (int)((Hash(i * 3 + 1) % 1024 - camYaw * Lens) % 1024 + 2048) % 1024, y = Hash(i * 5 + 2) % 34;
                    Dot(x, y, stars * (0.2f + 0.7f * (float)Math.Abs(Math.Sin(t * (0.8 + i % 5 * 0.3) + i))));
                }
            }
            double off = Math.Atan2(Math.Sin(sunTurn - camYaw), Math.Cos(sunTurn - camYaw));
            if (Math.Abs(off) > 1 || sunHigh < -0.2) return;
            double cx = 128 + Math.Tan(off) * Lens, cy = camRow - sunHigh * Lens;
            Rays(cx, cy, 13, t * 2, 0.5f);
            SunDisc(cx, cy, 12 + Kick * 1.5, 0.95f, Hot);
        }

        void Rays(double cx, double cy, double from, double t, float v)
        {
            ink = Glow;
            for (int y = 0; y < H; y++)
                for (int x = (y & 1); x < W; x += 2)
                {
                    double dx = x - cx, dy = (y - cy) * 1.2, far = Math.Sqrt(dx * dx + dy * dy);
                    if (far < from || far > 130) continue;
                    double beam = Math.Sin(Math.Atan2(dy, dx) * 14 + t * 0.35);
                    if (beam > 0.1) Dot(x, y, (float)(v * beam * (1 - far / 130) * (0.55 + 0.6 * Kick)));
                }
        }

        // Draws the land column by column, from near to far; only what rises above the nearer land is seen.
        void Land(double t, double day, double snow, float fog)
        {
            var w = Earth;
            double c = Math.Cos(camYaw), s = Math.Sin(camYaw);
            for (int col = 0; col < W; col++)
            {
                double side = (col - 128) / Lens, vx = c - s * side, vy = s + c * side, seen = 0;
                int low = H;
                for (double z = 2.5; z < 330 && low > 0; z += 0.5 + z * 0.014)
                {
                    double x = camX + vx * z, y = camY + vy * z, h = World.Read(w.High, x, y);
                    bool foggy = h < fog + (fog > 0 ? Math.Sin(x * 0.09 + t * 0.4) * Math.Sin(y * 0.11 - t * 0.3) * 1.5 : 0);
                    if (foggy) h = fog;
                    int row = (int)Math.Round(camRow + (camH - h) * Lens / z);
                    if (row >= low) continue;
                    if (row < 0) row = 0;
                    float light = World.Read(w.Light, x, y), grain = World.Read(w.Grain, x, y), fineGrain = z < 130 ? World.Read(w.Grain, x * 3.1 + 50, y * 3.1) : 0.5f;
                    double air = 1 - 0.72 * z / 330, v;
                    bool fine = false;
                    if (foggy)
                    {
                        double puff = World.Read(w.Grain, x * 0.35 + t * 0.5, y * 0.35);
                        ink = puff > 0.52 ? Silver : Glow; v = 0.16 + 0.55 * puff * puff + 0.10 * Kick * puff; fine = puff < 0.6;
                    }
                    else if (h <= World.Lake + 0.05)
                    {
                        double glint = Math.Sin(x * 0.9 + t * 2.2) * Math.Sin(y * 1.3 - t * 1.6);
                        ink = Glow; v = 0.07 + (glint > 0.6 ? 0.5 * (glint - 0.6) / 0.4 + 0.2 * Kick : 0);
                    }
                    else if (h > snow + (grain - 0.5) * 26) { ink = light > 0.22 ? Silver : Glow; v = (0.04 + 0.98 * light) * (0.62 + 0.62 * fineGrain); }
                    else if (h < 24 + grain * 8) { ink = Glow; v = 0.05 + 0.26 * light * grain; fine = true; }       // woods
                    else { ink = Glow; v = 0.09 + 0.52 * light * (0.7 + 0.6 * grain); fine = true; }
                    v *= air * day;
                    bool crest = z - seen > 5 + z * 0.06 && seen > 0;
                    for (int r = row; r < low; r++) Set(col, r, (float)(fine && ((col + r) & 1) == 1 ? v * 0.45 : v));
                    if (crest && z > 12) Set(col, row, (float)Math.Min(1, Math.Max(v * 1.3, 0.34 * air * day)));
                    low = row; seen = z;
                }
                Beyond(w, t, col, camYaw + Math.Atan(side), vx, vy, low, day, fog);
            }
            ink = Glow;
        }

        // What lies farther away than the map is drawn: the last peaks on the horizon and the land or the clouds before them.
        void Beyond(World w, double t, int col, double turn, double vx, double vy, int low, double day, float fog)
        {
            int line = (int)Math.Ceiling(camRow), top = line - (int)Math.Max(1, (Rough(turn * 8 + 60, 91) - 0.28) * 19);
            double plain = fog > 0 ? fog : 24;
            if (camH < plain + 6) return;
            for (int r = Math.Max(0, top); r < Math.Min(low, line); r++)
            {
                double light = Rough(turn * 30 + (r - top) * 0.5, 92);
                ink = r == top || (r < top + 3 && light > 0.6) ? Silver : Glow;
                Set(col, r, (float)(day * (r == top ? 0.5 : ((col + r) & 1) == 0 ? 0.10 + 0.42 * light : 0.03 + 0.14 * light)));
            }
            for (int r = Math.Max(0, line); r < low; r++)
            {
                double z = Math.Min(4000, (camH - plain) * Lens / (r - camRow + 0.3)), x = camX + vx * z, y = camY + vy * z, v;
                if (fog > 0) { double near = Math.Min(1, 130 / z), puff = 0.42 + (World.Read(w.Grain, x * 0.12 + t * 0.5, y * 0.12) - 0.42) * near + (World.Read(w.Grain, x * 0.012 + t * 0.1, y * 0.03) - 0.45) * 1.1 * (1 - near); ink = puff > 0.58 ? Silver : Glow; v = 0.08 + 0.55 * puff * puff + 0.05 * Kick; if (puff < 0.6 && ((col + r) & 1) == 1) v *= 0.4; }
                else { ink = Glow; v = 0.05 + 0.30 * World.Read(w.Grain, x * 0.14, y * 0.14) * World.Read(w.Grain, x * 0.6, y * 0.6); if (((col + r) & 1) == 1) v *= 0.45; }
                Set(col, r, (float)(v * day));
            }
        }

        // The flag and its owner on the summit, seen from the air.
        void SummitFlag(double t, bool man)
        {
            double sx, sy, size;
            if (!Project(World.Top, World.Top, Summit, out sx, out sy, out size)) return;
            double tall = Math.Max(3, 5.0 * size);
            int x = (int)sx, y = (int)sy, top = (int)(sy - tall), wide = Math.Max(3, (int)(3.6 * size)), high = Math.Max(2, (int)(2.1 * size));
            ink = Silver; Rect(x, top, size > 4 ? 2 : 1, (int)tall, 1f);
            ink = Hot;
            for (int i = 1; i <= wide; i++) Rect(x + i, top + (int)Math.Round(Math.Sin(i * 5.0 / wide - t * 8) * 0.25 * high * i / wide), 1, high, 0.75f + 0.25f * (float)Math.Cos(i * 5.0 / wide - t * 8));
            if (man) { if (size > 2.2) Walker(sx - 1.6 * size, sy + 0.5, size * 0.10, 0.3, 0, 1, 0, 0, 0); else { ink = Silver; Rect(x - 3, y - 3, 1, 3, 1f); } }
            ink = Glow;
        }

        // ---------- the actors ----------
        // A thick line that covers what lies behind it.
        void Bone(double x0, double y0, double x1, double y1, double wide, float v)
        {
            double long_ = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)), r = Math.Max(0.5, wide / 2);
            int steps = (int)(long_ * 1.5) + 1;
            for (int i = 0; i <= steps; i++)
            {
                double x = x0 + (x1 - x0) * i / steps, y = y0 + (y1 - y0) * i / steps;
                if (wide <= 1.3) { Set((int)Math.Round(x), (int)Math.Round(y), v); continue; }
                for (int q = (int)Math.Ceiling(y - r); q <= y + r; q++) for (int p = (int)Math.Ceiling(x - r); p <= x + r; p++) if ((p - x) * (p - x) + (q - y) * (q - y) <= r * r + 0.1) Set(p, q, v);
            }
        }

        void Ball(double cx, double cy, double r, float v)
        {
            for (int y = (int)Math.Ceiling(cy - r); y <= cy + r; y++) for (int x = (int)Math.Ceiling(cx - r); x <= cx + r; x++)
                { double dx = (x - cx) / r, dy = (y - cy) / r; if (dx * dx + dy * dy <= 1.05) Set(x, y, v * (float)(0.72 + 0.28 * Math.Max(-1, -(dx + dy)))); }
        }

        // A mountaineer, feet on (x, y), about 25 dots tall at size 1, looking to the right.
        // arms: 0 walking with a stick, 1 both up in the air, 2 both hands at (tx, ty).
        void Walker(double x, double y, double size, double step, double lean, int arms, double tx, double ty, double slope)
        {
            double leg = 5.6 * size, low = -99;
            var foot = new double[8];
            for (int q = 0; q < 2; q++)
            {
                double p = step + q * Math.PI, thigh = Math.Sin(p) * 0.55 + lean * 0.3, shin = thigh - Math.Max(0, Math.Cos(p)) * 0.95;
                if (arms != 0 && step < 0.5) { thigh = q == 0 ? 0.22 : -0.22; shin = thigh * 0.6; }
                double kx = Math.Sin(thigh) * leg, ky = Math.Cos(thigh) * leg, fx = kx + Math.Sin(shin) * leg, fy = ky + Math.Cos(shin) * leg;
                foot[q * 4] = kx; foot[q * 4 + 1] = ky; foot[q * 4 + 2] = fx; foot[q * 4 + 3] = fy;
                low = Math.Max(low, fy + fx * slope);
            }
            double hx = x, hy = y - low, sx = hx + Math.Sin(lean) * 8.5 * size, sy = hy - Math.Cos(lean) * 8.5 * size, w = Math.Max(1, 2.5 * size);
            for (int q = 1; q >= 0; q--)
            {
                ink = Silver;
                float v = q == 1 ? 0.30f : 0.62f;
                double kx = hx + foot[q * 4], ky = hy + foot[q * 4 + 1], fx = hx + foot[q * 4 + 2], fy = hy + foot[q * 4 + 3];
                Bone(hx, hy, kx, ky, w * 1.15, v); Bone(kx, ky, fx, fy, w, v);
                Bone(fx - 0.4 * size, fy, fx + 2.2 * size, fy, Math.Max(1, 1.8 * size), q == 1 ? 0.4f : 0.95f);
                if (q == 0) break;
                Arm(sx, sy, size, arms, step + Math.PI, tx, ty, 0.35f, false);
                ink = Glow;                                           // the pack sits between the arms
                double bx = -Math.Cos(lean) * 3.6 * size, by = -Math.Sin(lean) * 3.6 * size;
                Bone(sx + bx, sy + by + 0.5 * size, hx + bx * 0.95, hy + by - 1.5 * size, 5.2 * size, 0.62f);
                ink = Silver; if (size > 0.7) Bone(sx + bx * 1.3 - size, sy + by - 2.2 * size, sx + bx * 0.5, sy + by - 2.2 * size, 2 * size, 0.85f);
                ink = Hot; Bone(sx, sy + 0.5 * size, hx, hy, 5 * size, 0.85f);
            }
            double ax = sx + Math.Sin(lean) * 3.8 * size + 0.5 * size, ay = sy - 3.8 * size;
            ink = Silver; Ball(ax, ay, Math.Max(1, 2.9 * size), 0.95f);
            if (size > 0.7) { Bone(ax + 0.6 * size, ay, ax + 2.6 * size, ay + 0.2 * size, Math.Max(1, 1.5 * size), 0.04f); ink = Glow; Set((int)(ax + 2 * size), (int)ay, 1f); }
            Arm(sx, sy, size, arms, step, tx, ty, 0.95f, true);
            ink = Glow;
        }

        void Arm(double sx, double sy, double size, int arms, double step, double tx, double ty, float v, bool near)
        {
            double arm = 4.6 * size, w = Math.Max(1, 2.1 * size), up, fore;
            if (arms == 2)                                            // bend the elbow so that the hand reaches its place
            {
                double dx = tx - sx, dy = ty - sy, far = Math.Min(arm * 1.98, Math.Sqrt(dx * dx + dy * dy)), way = Math.Atan2(dx, dy), bend = Math.Acos(Math.Max(0, Math.Min(1, far / (2 * arm))));
                up = way - bend; fore = way + bend;
            }
            else if (arms == 1) { up = (near ? 2.5 : -2.5) + Math.Sin(step * 3) * 0.1; fore = near ? 2.9 : -2.9; }
            else { up = -Math.Sin(step) * 0.6 + 0.3; fore = up + 0.9; }
            double ex = sx + Math.Sin(up) * arm, ey = sy + Math.Cos(up) * arm, hx = ex + Math.Sin(fore) * arm, hy = ey + Math.Cos(fore) * arm;
            ink = Hot; Bone(sx, sy, ex, ey, w, v); Bone(ex, ey, hx, hy, w, v);
            ink = Silver; Bone(hx, hy, hx, hy, w * 1.1, v);
            if (arms == 0 && size > 0.4) Bone(hx, hy - size, hx + 1.5 * size, hy + 9 * size, 1, v * 0.7f);       // walking stick
        }

        byte coat = Hot;                                              // the colour of the jacket

        // A skier; turn rolls the whole figure around its middle.
        void Skier(double x, double y, double size, double turn, double deep, double swing)
        {
            double c = Math.Cos(turn), s = Math.Sin(turn);
            Func<double, double, double> px = (a, b) => x + (a * c - b * s) * size, py = (a, b) => y + (a * s + b * c) * size;
            Action<double, double, double, double, double, float> bone = (a, b, d, e, w, v) => Bone(px(a, b), py(a, b), px(d, e), py(d, e), Math.Max(1, w * size), v);
            double hip = -6 + deep * 2.5, neck = hip - 6.5 + deep * 2;
            ink = Silver;
            bone(-12, 1.5, 11, 1.5, 1.3, 0.75f); bone(11, 1.5, 13.5, -0.3, 1.2, 0.9f);
            bone(-11, 3, 12, 3, 1.3, 1f); bone(12, 3, 14.5, 1, 1.2, 1f);
            bone(-2, hip, 3.4, -2.6, 2.8, 0.45f); bone(3.4, -2.6, 0, 2, 2.4, 0.45f);
            bone(-2.5, hip, 3, -2, 3, 0.75f); bone(3, -2, -0.5, 2.4, 2.6, 0.95f);
            ink = coat; bone(-2, hip, 2.5 + deep, neck, 5, 0.9f);
            bone(2.5 + deep, neck + 0.5, 6 + deep, neck + 4, 2.2, 1f); bone(6 + deep, neck + 4, 9 + deep, neck + 2 + swing, 2, 1f);
            ink = Silver; bone(9 + deep, neck + 2 + swing, -6, neck + 7 + swing * 2, 1, 0.8f);
            Ball(px(4.2 + deep, neck - 3.4), py(4.2 + deep, neck - 3.4), Math.Max(1.2, 3 * size), 1f);
            ink = Glow; bone(5 + deep, neck - 3.6, 7 + deep, neck - 3.2, 1.6, 1f);
            ink = Glow;
        }

        // A face close to the camera: hood, helmet, scarf, and the world mirrored in the goggles.
        void Face(double cx, double cy, double t, double shine, bool slope)
        {
            ink = Glow;
            for (double an = 0; an < Math.PI * 2; an += 0.02)         // fur around the hood
            {
                double r = 33 + 3 * Rough(an * 9 + t * 0.7, 3);
                Line(cx + Math.Cos(an) * 27, cy + Math.Sin(an) * 27, cx + Math.Cos(an) * r, cy + Math.Sin(an) * r, 0.18f + 0.4f * (float)Rough(an * 14, 8));
            }
            for (int y = (int)cy - 28; y <= cy + 34; y++)
                for (int x = (int)cx - 28; x <= cx + 28; x++)
                {
                    double dx = (x - cx) / 28, dy = (y - cy) / 28, r = dx * dx + dy * dy;
                    if (r > 1) continue;
                    if (dy < -0.12) { ink = Silver; Set(x, y, (float)(0.22 + 0.5 * Math.Max(0, 1 - ((dx + 0.35) * (dx + 0.35) + (dy + 0.7) * (dy + 0.7)) * 1.7))); if (Math.Abs(dx) < 0.07) { ink = Hot; Set(x, y, 0.9f); } }
                    else if (dy > 0.42) { ink = (int)((dy - 0.42) * 16 + dx * dx * 2) % 2 == 0 ? Hot : Glow; Set(x, y, ink == Hot ? 0.8f : 0.35f); }      // scarf
                    else { ink = Silver; Set(x, y, (float)(0.30 + 0.12 * (1 - Math.Abs(dx)))); }
                }
            int gx = (int)cx - 24, gy = (int)cy - 10, gw = 49, gh = 20;
            ink = Hot; Rect(gx - 4, gy + 6, gw + 8, 5, 0.55f);
            ink = Silver; Pill(gx - 1, gy - 1, gw + 2, gh + 2, 9, 0.95f);
            Pill(gx + 1, gy + 1, gw - 2, gh - 2, 8, 0.02f);
            for (int j = 2; j < gh - 2; j++)
            {
                int inset = Inset(j - 1, gh - 2, 8) + 2;
                for (int i = inset; i < gw - inset; i++)
                {
                    double u = (i - gw / 2.0) / gw, peak = 5 + Math.Abs(u + 0.08) * 26 + Rough(i * 0.4, 12) * 3;
                    if (slope) peak = 6 + (u + 0.5) * 11 + Rough(i * 0.3 + t * 6, 12) * 2;
                    double sun = Math.Sqrt(Math.Pow(i - gw * 0.72, 2) + Math.Pow(j - 6, 2));
                    if (j > peak) { ink = Silver; Set(gx + i, gy + j, (float)(0.75 - (j - peak) * 0.05 - (u > -0.08 && !slope ? 0.4 : 0))); }
                    else if (sun < 3.6) { ink = Hot; Set(gx + i, gy + j, 1f); }
                    else { ink = Glow; Set(gx + i, gy + j, (float)(0.16 + 0.34 * j / gh)); }
                    double gleam = Math.Abs(i - j * -0.6 - shine * (gw + 30) + 10);
                    if (gleam < 4) { ink = Silver; Set(gx + i, gy + j, (float)(1 - gleam * 0.12)); }
                }
            }
            for (int i = 0; i < 16; i++)                              // breath in the cold air
            {
                double p = Fraction(t * 0.45 + i / 48.0);
                if (p > 0.6) continue;
                ink = Silver; Dot((int)(cx + 14 + p * 60 + Hash(i) % 9), (int)(cy + 17 - p * 8 + Hash(i * 3) % 7), (float)(0.5 * (1 - p / 0.6)));
            }
            ink = Glow;
        }

        // A large flag with the logo, waving in the wind; open runs from 0 to 1.
        Mask small;
        void Banner(int x, int y, int wide, int high, double t, double open)
        {
            if (small == null)                                        // the logo at half its size
            {
                var m = Logo();
                small = new Mask { W = m.W / 2, H = m.H / 2 };
                small.Bits = new bool[small.W * small.H];
                for (int j = 0; j < small.H; j++) for (int i = 0; i < small.W; i++)
                {
                    int n = 0; for (int b = 0; b < 2; b++) for (int a = 0; a < 2; a++) if (m.Bits[(j * 2 + b) * m.W + i * 2 + a]) n++;
                    small.Bits[j * small.W + i] = n >= 2;
                }
            }
            int shown = (int)(wide * open), lx = (wide - small.W) / 2, ly = (high - small.H) / 2;
            for (int i = 0; i < shown; i++)
            {
                double p = i * 0.17 - t * 7.5, swing = Math.Min(1, i / 16.0) * (2.2 + sound.Bass * 1.4) + (1 - open) * 4;
                int dy = (int)Math.Round(Math.Sin(p) * swing + (1 - open) * i * 0.5);
                float shade = (float)(0.66 + 0.26 * Math.Cos(p));
                for (int j = 0; j < high; j++)
                {
                    int a = i - lx, b = j - ly;
                    bool white = a >= 0 && b >= 0 && a < small.W && b < small.H && small.Bits[b * small.W + a];
                    ink = white ? Silver : Hot;
                    Set(x + i, y + j + dy, white ? 1f : shade * (j == 0 || j == high - 1 ? 1.1f : 0.8f));
                }
            }
            ink = Glow;
        }

        // ---------- weather ----------
        void Blizzard(double t, int count, double speed, double fall, float v)
        {
            ink = Silver;
            for (int i = 0; i < count; i++)
            {
                int h = Hash(i * 37 + 11);
                double own = 0.6 + h % 7 * 0.12, x = Fraction(h % 991 / 991.0 - t * speed * own / W) * (W + 20) - 10, y = Fraction(h / 11 % 613 / 613.0 + t * fall * own / H) * H;
                int long_ = 1 + (int)(Math.Abs(speed) / 45 * own);
                for (int q = 0; q < long_; q++) Dot((int)x + q, (int)(y - q * fall / Math.Max(20, Math.Abs(speed))), v * (1 - q / (float)long_) * (0.4f + h % 5 * 0.15f));
            }
            ink = Glow;
        }

        // Snow thrown up from one spot: k runs from 0 to 1.
        void Burst(double x, double y, double k, double size, int count, int seed)
        {
            if (k <= 0 || k >= 1) return;
            ink = Silver;
            for (int i = 0; i < count; i++)
            {
                int h = Hash(i * 13 + seed * 71);
                double an = -Math.PI * (0.08 + h % 100 / 119.0), far = size * (0.35 + h / 100 % 100 / 150.0) * Math.Sqrt(k);
                Dot((int)(x + Math.Cos(an) * far * 1.5), (int)(y + Math.Sin(an) * far + k * k * size * 0.9), (float)(1 - k));
            }
            ink = Glow;
        }

        void CloudSea(double t, int level)
        {
            for (int x = 0; x < W; x++)
                for (int y = level - 5; y < H; y++)
                {
                    double top = level + Math.Sin(x * 0.05 + t * 0.35) * 2 + Math.Sin(x * 0.13 - t * 0.5) * 1.3;
                    if (y < top) continue;
                    double v = 0.42 - (y - top) * 0.035 + 0.12 * Math.Sin(x * 0.09 + y * 0.8 + t * 0.4);
                    ink = y < top + 2 ? Silver : Glow;
                    Set(x, y, (float)Math.Max(0.04, ((x + y) & 1) == 0 ? v : v * 0.6));
                }
            ink = Glow;
        }
    }
}
