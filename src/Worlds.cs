// More worlds for the display: whales, jellyfish and a school of fish; a hyperspace tunnel and a
// neon landscape; the song on vinyl, on cassette and on CD.
using System;

namespace RetroDeck
{
    public partial class Oel
    {
        public static readonly string[] SeaStyles = { "Dolphins|Delfine", "Whales|Wale", "Jellyfish|Quallen", "School of fish|Fischschwarm" };
        public static readonly string[] WarpStyles = { "Stars|Sterne", "Hyperspace|Hyperraum", "Neon grid|Neon-Gitter" };
        public static readonly string[] CoverStyles = { "Cover with meters|Cover mit Pegeln", "Vinyl|Schallplatte", "Cassette|Kassette", "CD" };

        Frame frame;                // what is being drawn, for scenes that show the song itself

        void Sea(Analyzer a, double t, float dt)
        {
            int k = style % SeaStyles.Length;
            if (k == 1) Whales(a, t);
            else if (k == 2) Jellyfish(a, t, dt);
            else if (k == 3) School(a, t, dt);
            else Dolphins(a, t);
        }

        void Space(Analyzer a, double t, float dt)
        {
            int k = style % WarpStyles.Length;
            if (k == 1) Hyperspace(a, t, dt);
            else if (k == 2) NeonGrid(a, t, dt);
            else Warp(a, dt);
        }

        void Sleeve(Analyzer a, double t, float dt)
        {
            int k = style % CoverStyles.Length;
            if (k == 1) Vinyl(a, t, dt);
            else if (k == 2) Cassette(a, t, dt);
            else if (k == 3) Disc(a, t, dt);
            else CoverScene(a, t);
        }

        // A value between fixed points: shapes given as a few numbers.
        static double Along(double[] at, double[] value, double s)
        {
            for (int i = 1; i < at.Length; i++)
                if (s <= at[i]) return value[i - 1] + (value[i] - value[i - 1]) * (s - at[i - 1]) / (at[i] - at[i - 1]);
            return value[value.Length - 1];
        }

        static double Fraction(double v) { return v - Math.Floor(v); }

        // ---------- under water ----------
        // Shafts of moonlight from above, the moving surface, and drifting plankton.
        void Water(Analyzer a, double t, double depth)
        {
            ink = Glow;
            for (int y = 3; y < H; y++)
                for (int x = y & 1; x < W; x += 2)
                {
                    double beam = Math.Sin((x + y * 0.75) * 0.045 + t * 0.16) * Math.Sin((x + y * 0.75) * 0.017 - t * 0.11 + 1);
                    double v = Math.Max(0, beam) * (1 - y / depth) * (0.34 + a.Energy * 0.4);
                    if (v > 0.03) Set(x, y, (float)v);
                }
            ink = Silver;
            for (int x = 0; x < W; x++)
            {
                double wave = Math.Sin(x * 0.07 + t * 1.3) + 0.6 * Math.Sin(x * 0.16 - t * 1.9);
                int y = 2 + (int)Math.Round(wave * (0.7 + Between(a.Level, x / 8.3) * 1.4));
                Dot(x, y, (float)(0.45 + 0.3 * Math.Max(0, wave)));
            }
            for (int i = 0; i < 46; i++)
            {
                int h = Hash(i * 31 + 5);
                double x = Fraction(h % 997 / 997.0 + t * (0.004 + h % 7 * 0.0012)) * W, y = 6 + Fraction(h / 7 % 613 / 613.0 - t * 0.012) * 56;
                Dot((int)(x + Math.Sin(t * 0.8 + i) * 2), (int)y, (float)(0.18 + 0.16 * Math.Sin(t * 2 + i) + (i % 4 == Count % 4 ? 0.55 * Kick : 0)));
            }
            ink = Glow;
        }

        // ---------- whales ----------
        static readonly double[] WhaleAt = { 0, 0.05, 0.14, 0.28, 0.44, 0.60, 0.64, 0.70, 0.82, 0.92, 1 };
        static readonly double[] WhaleTop = { 1, 3.6, 6, 8, 8.8, 7.6, 9, 5.6, 3.2, 1.8, 1.2 };
        static readonly double[] WhaleBottom = { 1.5, 5.4, 9, 10.8, 9.6, 6.6, 5.6, 4.4, 2.6, 1.6, 1.2 };

        void Whale(double x, double y, double scale, double t, float v, int swim)
        {
            int length = (int)(112 * scale);
            Func<double, double> spine = s => y + Math.Sin(t * 1.5 - s * 3.4) * (0.4 + s * s * 7) * scale;
            // the far flipper first, then the body, then the near one
            ink = Silver;
            Flipper(x - swim * length * 0.27 + swim * 4 * scale, spine(0.27) + 5 * scale, scale * 0.8, t - 0.5, v * 0.22f, swim);
            for (int i = 0; i <= length; i++)
            {
                double s = i / (double)length, mid = spine(s);
                int px = (int)Math.Round(x - swim * i);
                if (px < 0 || px >= W) continue;
                int top = (int)Math.Round(mid - Along(WhaleAt, WhaleTop, s) * scale), bottom = (int)Math.Round(mid + Along(WhaleAt, WhaleBottom, s) * scale);
                double mouth = mid + (2.2 - s * 14) * scale;
                for (int py = top; py <= bottom; py++)
                {
                    double down = (py - top) / (double)Math.Max(1, bottom - top);
                    float shade = (float)(0.16 + 0.10 * (1 - down));
                    if (s < 0.50 && py > mouth && down > 0.42)             // the furrowed throat
                        shade = (py - (int)mouth) % 3 == 0 ? 0.16f : 0.78f - (float)s * 0.7f;
                    else if (down > 0.80) shade = 0.36f;
                    Set(px, py, shade * v);
                }
                ink = Silver;
                Set(px, top, (float)(0.95 - s * 0.35) * v);                // light from above on the back
                if (s > 0.02 && s < 0.19) Set(px, (int)Math.Round(mouth), 0.02f);
            }
            double ex = x - swim * length * 0.175, ey = spine(0.175) + 0.6 * scale;
            Set((int)ex, (int)ey, v); Set((int)ex + swim, (int)ey, 0.02f);
            // the fluke beats up and down
            double tail = spine(1), beat = Math.Cos(t * 1.5 - 3.4), tx = x - swim * length;
            Polygon(new[] { tx + swim * 3 * scale, tx - swim * 7 * scale, tx - swim * 17 * scale, tx - swim * 11 * scale, tx - swim * 15 * scale, tx - swim * 6 * scale },
                new[] { tail - 1.2 * scale, tail - (2 + beat * 5) * scale, tail - (4 + beat * 9) * scale, tail + (0.5 - beat * 2) * scale, tail + (5 - beat * 5) * scale, tail + (2.5 - beat) * scale }, 0.42f * v);
            Line(tx, tail - scale, tx - swim * 17 * scale, tail - (4 + beat * 9) * scale, 0.9f * v);
            Flipper(x - swim * length * 0.29, spine(0.29) + 7 * scale, scale, t, v, swim);
            ink = Glow;
        }

        void Flipper(double x, double y, double scale, double t, float v, int swim)
        {
            double swing = 0.95 + Math.Sin(t * 1.1) * 0.35, c = Math.Cos(swing) * -swim, s = Math.Sin(swing);
            Polygon(new[] { x + swim * 4 * scale, x + (c * 15 + swim * 1) * scale, x + c * 27 * scale, x + (c * 14 - swim * 5) * scale, x - swim * 5 * scale },
                new[] { y, y + s * 13 * scale, y + s * 24 * scale, y + s * 14 * scale, y - scale }, 0.5f * v);
            Line(x + swim * 4 * scale, y, x + c * 27 * scale, y + s * 24 * scale, 0.95f * v);
        }

        readonly double[] songAt = new double[4];       // rings of the whale's song
        int songNext;
        float songBass;

        void Whales(Analyzer a, double t)
        {
            Water(a, t, 66);
            double path = (t * 11 + 120) % 440, x = path - 10, y = 33 + Math.Sin(t * 0.35) * 3;
            // a small family far behind, going the other way
            double far = W + 60 - (t * 4) % 420;
            Whale(far, 19 + Math.Sin(t * 0.4) * 2, 0.30, t * 1.2, 0.42f, -1);
            Whale(far + 48, 24 + Math.Sin(t * 0.4 + 1) * 2, 0.22, t * 1.4 + 1, 0.34f, -1);
            // every beat she sings a ring into the water
            if (a.Bass > 0.62f && songBass <= 0.62f) { songAt[songNext] = t; songNext = (songNext + 1) % songAt.Length; }
            songBass = a.Bass;
            foreach (double at in songAt)
            {
                double age = t - at;
                if (age < 0 || age > 1.8) continue;
                ink = Glow;
                for (int i = -26; i <= 26; i++)
                {
                    double ang = i / 26.0 * 0.95, r = 8 + age * 62;
                    Dot((int)(x + Math.Cos(ang) * r), (int)(y + 2 + Math.Sin(ang) * r * 0.75), (float)(0.75 * (1 - age / 1.8)));
                }
            }
            Whale(x, y, 1, t, 1f, 1);
            Whale(x - 70, y + 15 + Math.Sin(t * 0.6) * 2, 0.42, t * 1.6 + 2, 0.8f, 1);          // her calf
            // bubbles from the blowhole
            ink = Silver;
            for (int i = 0; i < 9; i++)
            {
                double p = Fraction(Dance * 0.45 + i / 9.0), by = y - 9 - p * 26;
                if (by > 3) Dot((int)(x - 26 - p * 12 + Math.Sin(p * 14 + i) * 2), (int)by, (float)(0.85 - p * 0.6));
            }
            Diver(t);
            SeaFloor(a, t, 6);
        }

        // Dunes that breathe with the spectrum.
        void SeaFloor(Analyzer a, double t, double tall)
        {
            for (int x = 0; x < W; x++)
            {
                double h = 1.5 + Math.Sin(x * 0.045 + 1) * 1.2 + Between(a.Level, x / 8.3) * tall;
                int top = H - 1 - (int)h;
                ink = Glow;
                for (int y = top; y < H; y++) Set(x, y, ((x + y) & 1) == 0 ? 0.22f : 0.08f);
                Set(x, top, 0.7f);
            }
        }

        // ---------- jellyfish ----------
        readonly double[] jellyPulse = { 0, 0.4, 0.8, 0.2, 0.6, 0.1 };
        readonly double[] jellyRise = new double[6];

        void Jellyfish(Analyzer a, double t, float dt)
        {
            Water(a, t, 74);
            Angler(t);
            double[] place = { 34, 222, 92, 170, 128, 62 }, size = { 0.42, 0.5, 0.62, 0.72, 1.0, 0.36 };
            foreach (int i in new[] { 5, 0, 1, 2, 3, 4 })
            {
                float level = a.Level[2 + i * 5];
                // the bell closes quickly and opens slowly; every stroke lifts it a little
                jellyPulse[i] = Fraction(jellyPulse[i] + dt * (0.32 + level * 0.5 + (i == 4 ? a.Bass * 0.4 : 0)));
                double p = jellyPulse[i], squeeze = p < 0.3 ? Math.Sin(p / 0.3 * Math.PI / 2) : Math.Cos((p - 0.3) / 0.7 * Math.PI / 2);
                jellyRise[i] += dt * ((p < 0.3 ? 9 : 1.5) * size[i] - 3.2 * size[i]);
                if (jellyRise[i] > 12) jellyRise[i] = 12; if (jellyRise[i] < -8) jellyRise[i] = -8;
                Jelly(place[i] + Math.Sin(t * 0.22 + i * 2) * 12, 27 + i % 3 * 5 - (i == 4 ? 4 : 0) - jellyRise[i], size[i], squeeze, t + i * 3, (float)(0.35 + size[i] * 0.6), level);
            }
            ink = Glow;
        }

        void Jelly(double x, double y, double scale, double squeeze, double t, float v, float level)
        {
            double wide = (21 - squeeze * 6) * scale, tall = (13 + squeeze * 4) * scale;
            // tentacles follow the bell with a delay
            for (int n = 0; n < 9; n++)
            {
                double off = (n - 4) / 4.0;
                bool arm = n % 2 == 0;
                int length = (int)((arm ? 25 : 35) * scale * (1 - Math.Abs(off) * 0.25));
                for (int j = 0; j < length; j++)
                {
                    double s = j / (double)length, sway = Math.Sin(j * 0.22 / scale - t * 2.4 + n) * (1 + s * 4) * scale;
                    float b = (float)((1 - s * 0.85) * v * (arm ? 0.85 : 0.5) * (0.7 + 0.5 * level));
                    ink = arm ? Silver : Glow;
                    int px = (int)Math.Round(x + off * wide * (0.82 - s * 0.35) + sway), py = (int)Math.Round(y + j);
                    if (arm || (j & 1) == 0) Dot(px, py, b);
                    if (arm && s < 0.45 && scale > 0.6) Dot(px + ((j / 2) & 1), py, b * 0.8f);       // frilled arms
                }
            }
            // the bell: thin glass, bright at the edge, with the rings inside
            for (int py = (int)(y - tall); py <= (int)y + 1; py++)
                for (int px = (int)(x - wide - 1); px <= (int)(x + wide + 1); px++)
                {
                    double dx = (px - x) / wide, dy = (py - y) / tall;
                    double r = dx * dx + dy * dy;
                    if (r > 1) continue;
                    double edge = Math.Pow(r, 3), light = Math.Max(0, 1 - Math.Sqrt((dx + 0.35) * (dx + 0.35) * 5 + (dy + 0.6) * (dy + 0.6) * 9));
                    double rib = Math.Abs(Math.Sin(dx / Math.Sqrt(Math.Max(0.05, 1 - dy * dy)) * 7)) > 0.93 ? 0.16 : 0;
                    ink = edge > 0.55 || light > 0.3 ? Silver : Glow;
                    Set(px, py, (float)((0.14 + edge * 0.75 + light * 0.9 + rib + level * 0.22) * v));
                }
            ink = Hot;                                     // the four rings
            if (scale > 0.55)
                for (int i = -1; i <= 1; i += 2)
                    for (int k = 0; k < 12; k++)
                    {
                        double ang = k / 12.0 * Math.PI * 2;
                        Set((int)Math.Round(x + i * wide * 0.28 + Math.Cos(ang) * 3.2 * scale), (int)Math.Round(y - tall * 0.42 + Math.Sin(ang) * 2.2 * scale), (0.55f + level * 0.45f) * v);
                    }
            ink = Silver;                                  // the scalloped rim
            for (double ang = -1; ang <= 1; ang += 0.5 / wide)
                Dot((int)Math.Round(x + ang * wide), (int)Math.Round(y + 1 + Math.Abs(Math.Sin(ang * 9)) * 1.6 * scale), 0.9f * v);
        }

        // ---------- school of fish ----------
        const int FishCount = 130;
        readonly double[] fishX = new double[FishCount], fishY = new double[FishCount], fishVx = new double[FishCount], fishVy = new double[FishCount];
        bool fishReady;
        double scare;

        void School(Analyzer a, double t, float dt)
        {
            Water(a, t, 70);
            Wreck(t);
            for (int i = 0; i < 22; i++)                   // seaweed, as tall as its band is loud
            {
                int h = Hash(i * 17 + 2), root = i * 12 + h % 7, tall = 5 + h % 5 + (int)(a.Level[(i * 3 + 2) % 32] * 17);
                for (int j = 0; j < tall; j++)
                {
                    double sway = (Math.Sin(t * 1.4 + i + j * 0.25) * 0.12 + Sway * 0.11) * j;
                    ink = Glow;
                    Set((int)Math.Round(root + sway), H - 1 - j, 0.28f + 0.3f * j / tall);
                    if (j % 3 == 1) Set((int)Math.Round(root + sway) + ((j / 3 & 1) == 0 ? 1 : -1), H - 1 - j, 0.35f);
                }
            }
            // a shark crosses now and then, the school opens for it
            double round = t % 17, sharkX = -50 + round * 42, sharkY = 31 + Math.Sin(t * 0.7) * 6;
            bool shark = sharkX < W + 60;
            scare = Math.Max(0, scare - dt * 1.6);
            if (a.Bass > 0.78f) scare = Math.Min(1, scare + dt * 7);
            double lx = 128 + Math.Sin(t * 0.43) * 82 + Math.Sin(t * 1.1) * 14, ly = 30 + Math.Sin(t * 0.71) * 13;
            if (!fishReady) { fishReady = true; for (int i = 0; i < FishCount; i++) { fishX[i] = lx + (rnd.NextDouble() - 0.5) * 70; fishY[i] = ly + (rnd.NextDouble() - 0.5) * 30; } }
            double step = Math.Min(dt, 0.05);
            for (int i = 0; i < FishCount; i++)
            {
                // each fish has its place in a turning cloud around the point they all follow
                int h = Hash(i * 53 + 9);
                double ang = h % 628 / 100.0 + t * (0.5 + h % 5 * 0.05), ring = Math.Sqrt(h / 7 % 1000 / 1000.0) * (1 + scare * 0.9);
                double gx = lx + Math.Cos(ang) * ring * 40 - fishX[i], gy = ly + Math.Sin(ang) * ring * 17 - fishY[i];
                double ax = gx * 5.5, ay = gy * 5.5;
                if (shark)
                {
                    double dx = fishX[i] - sharkX, dy = fishY[i] - sharkY, d = Math.Sqrt(dx * dx + dy * dy * 3) + 1;
                    if (d < 46) { ax += dx / d * (46 - d) * 26; ay += (dy >= 0 ? 1 : -1) * (46 - d) * 30; }
                }
                fishVx[i] += (ax - fishVx[i] * 2.6) * step; fishVy[i] += (ay - fishVy[i] * 3.0) * step;
                fishX[i] += fishVx[i] * step; fishY[i] = Math.Max(5, Math.Min(H - 5, fishY[i] + fishVy[i] * step));
                double speed = Math.Sqrt(fishVx[i] * fishVx[i] + fishVy[i] * fishVy[i]) + 0.01, cx = fishVx[i] / speed, cy = fishVy[i] / speed;
                // the flanks flash silver when a fish turns into the light
                float flash = (float)Math.Pow(Math.Abs(Math.Sin(Math.Atan2(cy, cx) * 1.5 + t * 1.3 + i * 0.05)), 5) + (i % 3 == Count % 3 ? 0.6f * Kick : 0);
                int size = 3 + h % 3;
                for (int k = 0; k < size; k++)
                {
                    ink = flash > 0.35 || k == 0 ? Silver : Glow;
                    float v = k == 0 ? 0.95f : 0.45f + flash * 0.5f;
                    int px = (int)Math.Round(fishX[i] - cx * k), py = (int)Math.Round(fishY[i] - cy * k);
                    Dot(px, py, v);
                    if (size > 3 && k > 0 && k < size - 1) Dot(px, py + 1, v * 0.6f);
                }
                double wag = Math.Sin(t * 14 + i);
                ink = Glow;
                Dot((int)Math.Round(fishX[i] - cx * size), (int)Math.Round(fishY[i] - cy * size + wag), 0.5f);
            }
            if (shark) Shark(sharkX, sharkY, t);
            ink = Glow;
        }

        static readonly double[] SharkAt = { 0, 0.08, 0.25, 0.36, 0.42, 0.50, 0.75, 0.93, 1 };
        static readonly double[] SharkTop = { 0.3, 2.4, 4.6, 5.2, 11.5, 5, 2.6, 1, 1 };
        static readonly double[] SharkBottom = { 0.6, 2.2, 4.4, 4.8, 4.6, 4.2, 2, 1, 1 };

        void Shark(double x, double y, double t)
        {
            const int length = 56;
            ink = Silver;
            Func<double, double> spine = s => y + Math.Sin(t * 4 - s * 4) * s * 2.6;
            for (int i = 0; i <= length; i++)
            {
                double s = i / (double)length, mid = spine(s);
                int px = (int)Math.Round(x - i), top = (int)Math.Round(mid - Along(SharkAt, SharkTop, s)), bottom = (int)Math.Round(mid + Along(SharkAt, SharkBottom, s));
                for (int py = top; py <= bottom; py++) Set(px, py, py > mid + 0.8 ? 0.72f : 0.2f);
                Set(px, top, 0.85f);
            }
            double tail = spine(1), tx = x - length;
            Polygon(new[] { tx + 3, tx - 9, tx - 4, tx - 7, tx + 1 }, new[] { tail - 1, tail - 11, tail, tail + 6, tail + 1.5 }, 0.5f);
            Polygon(new[] { x - 18, x - 29, x - 25 }, new[] { spine(0.35) + 3, spine(0.35) + 12, spine(0.45) + 3 }, 0.5f);      // fin
            for (int g = 0; g < 3; g++) Line(x - 12 - g * 2, spine(0.22) - 1, x - 13 - g * 2, spine(0.22) + 2, 1f);             // gills
            ink = Hot;
            Set((int)x - 5, (int)Math.Round(spine(0.1) - 0.6), 1f);
        }

        // ---------- hyperspace ----------
        double flight, flightTurn;

        // Looking down a twisting tube of light. Every lane of the wall belongs to a band.
        void Hyperspace(Analyzer a, double t, float dt)
        {
            flight += dt * (0.9 + a.Energy * 2.6 + a.Bass * a.Bass * 2.2);
            flightTurn += dt * (0.25 + a.Energy * 0.5);
            double vx = 128 + Math.Sin(t * 0.53) * 34, vy = 32 + Math.Sin(t * 0.81) * 9;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    double dx = (x + 0.5 - vx) * 0.5, dy = y + 0.5 - vy, r = Math.Sqrt(dx * dx + dy * dy);
                    if (r < 2.2) { ink = Silver; Set(x, y, 0.5f + 0.5f * a.Bass); continue; }
                    double depth = 26 / r, ang = Math.Atan2(dy, dx) / (Math.PI * 2) + 0.5;
                    double lane = Fraction(ang + flightTurn * 0.10 + Math.Sin(depth * 0.35 + t * 0.4) * 0.14) * 24;
                    int band = (int)lane % 24, ring = (int)Math.Floor(depth * 3.2 + flight * 1.4);
                    double across = Fraction(lane), along = Fraction(depth * 3.2 + flight * 1.4);
                    // the wires between the panels are always lit, the panels follow the music
                    double near = Math.Min(1, r / 34), wire = Math.Min(0.4, 0.9 / (r * 0.26 + 0.6)), hoop = Math.Min(0.4, (1 + near) * 83 / (r * r));
                    float v = 0;
                    byte with = Glow;
                    if (along < hoop) { v = (float)(0.10 + near * 0.8); with = ring % 4 == 0 ? Silver : Glow; }
                    else if (across < wire) v = (float)(0.10 + near * 0.28);
                    else
                    {
                        float level = a.Level[(band < 12 ? band : 23 - band) * 2 + 2];
                        int h = Hash(ring * 37 + band * 101);
                        if (h % 5 < 2 && across > 0.22 && along > 0.2 && along < 0.86)
                        {
                            v = (float)(level * level * (0.25 + near * 0.8));
                            with = h % 11 == 0 ? Hot : h % 7 == 0 ? Silver : Glow;
                        }
                    }
                    if (v < 0.04f) continue;
                    ink = with;
                    Set(x, y, Math.Min(1f, v));
                }
            // light racing past
            for (int i = 0; i < 26; i++)
            {
                int h = Hash(i * 71 + 3);
                double z = Fraction(flight * (0.35 + h % 5 * 0.06) + h % 100 / 100.0), k = z * z * z, k2 = Math.Pow(Math.Min(1, z + 0.05 + a.Energy * 0.05), 3), ang = h % 628 / 100.0 + flightTurn * 0.6;
                ink = Silver;
                Line(vx + Math.Cos(ang) * k * 190, vy + Math.Sin(ang) * k * 95, vx + Math.Cos(ang) * k2 * 190, vy + Math.Sin(ang) * k2 * 95, (float)(z * 0.95));
            }
            Glider(128 + Math.Sin(t * 0.7) * 26 + (vx - 128) * 0.3, 46 + Math.Sin(t * 1.1) * 4, 0.85, Math.Cos(t * 0.7) * 0.32, Math.Max(a.Bass * 0.5f, Kick));
            ink = Glow;
        }

        // ---------- neon grid ----------
        const int GridRows = 20, GridColumns = 15;      // columns to each side
        readonly float[,] terrain = new float[GridRows + 1, GridColumns + 1];
        double gridWay;

        // Flying low over a wire landscape; the spectrum raises the mountains on both sides.
        void NeonGrid(Analyzer a, double t, float dt)
        {
            const int horizon = 27;
            Stars(t, 26, 40, 0.7f);
            ShootingStar((t % 11) / 0.8, 246, 2);
            // a planet with a ring hangs over the horizon
            double px0 = 128 + Math.Sin(t * 0.07) * 20, py0 = 15, radius = 12 + a.Bass * 1.5;
            PlanetRing(px0, py0, radius, t, false);
            for (int y = (int)(py0 - radius); y <= py0 + radius; y++)
                for (int x = (int)(px0 - radius); x <= px0 + radius; x++)
                {
                    double dx = (x - px0) / radius, dy = (y - py0) / radius, r = dx * dx + dy * dy;
                    if (r > 1) continue;
                    double z = Math.Sqrt(1 - r), light = Math.Max(0, -dx * 0.55 - dy * 0.5 + z * 0.65);
                    bool stripe = ((int)Math.Floor((dy + dx * 0.25) * 6 + 20) & 1) == 0;
                    ink = light > 0.78 ? Silver : Glow;
                    Set(x, y, (float)(0.04 + light * (stripe ? 0.95 : 0.6)));
                }
            PlanetRing(px0, py0, radius, t, true);

            double before = gridWay;
            gridWay += gridWay == 0 ? GridRows + 1 : dt * (2.2 + a.Energy * 6);      // the first picture already has its mountains
            for (int n = (int)Math.Floor(before); n < (int)Math.Floor(gridWay); n++)
            {
                for (int r = 0; r < GridRows; r++) for (int c = 0; c <= GridColumns; c++) terrain[r, c] = terrain[r + 1, c];
                for (int c = 0; c <= GridColumns; c++)
                {
                    float rough = 0.55f + 0.45f * (Hash(n * 13 + c * 57) % 100) / 100f;
                    terrain[GridRows, c] = c < 2 ? 0 : Math.Min(1f, (c - 1) / 4f) * (0.16f + a.Level[Math.Min(31, (c - 2) * 2 + 1)] * 1.25f) * rough;
                }
            }
            double part = Fraction(gridWay);
            double[] lastX = null, lastY = null;
            for (int r = GridRows; r >= 0; r--)
            {
                double z = r + 1.15 - part;
                if (z < 0.55) break;
                int count = GridColumns * 2 + 1;
                var sx = new double[count];
                var sy = new double[count];
                float v = (float)Math.Min(1, (0.10 + 1.0 * Math.Pow(1 - z / (GridRows + 1.2), 2.6)) * (0.8 + 0.4 * Kick));
                for (int i = 0; i < count; i++)
                {
                    int c = i - GridColumns;
                    sx[i] = 128 + c * 46 / z;
                    sy[i] = horizon + (40 - terrain[r, Math.Abs(c)] * 105) / z;
                }
                // whatever lies behind this ridge disappears
                for (int i = 1; i < count; i++)
                    for (int x = Math.Max(0, (int)Math.Ceiling(sx[i - 1])); x <= Math.Min(W - 1, (int)sx[i]); x++)
                        for (int y = Math.Max(0, (int)Math.Round(sy[i - 1] + (sy[i] - sy[i - 1]) * (x - sx[i - 1]) / (sx[i] - sx[i - 1]))); y < H; y++) Set(x, y, 0f);
                for (int i = 1; i < count; i++)
                {
                    float high = terrain[r, Math.Abs(i - GridColumns)];
                    ink = high > 0.85f ? Hot : high > 0.5f ? Silver : Glow;
                    if (Math.Max(sx[i], sx[i - 1]) >= 0 && Math.Min(sx[i], sx[i - 1]) < W) Line(sx[i - 1], sy[i - 1], sx[i], sy[i], v);
                }
                if (lastX != null)
                    for (int i = 0; i < count; i++)
                    {
                        if (sx[i] < -60 || sx[i] > W + 60) continue;
                        int c = Math.Abs(i - GridColumns);
                        ink = c == 1 ? Silver : Glow;                 // the valley is a runway
                        Seam(lastX[i], lastY[i], sx[i], sy[i], v * (c == 1 ? 0.95f : 0.6f));
                    }
                lastX = sx; lastY = sy;
            }
            Glider(128 + Math.Sin(t * 0.6) * 16, 48 + Math.Sin(t * 1.3) * 2.5, 0.75, Math.Cos(t * 0.6) * 0.28, Math.Max(a.Bass * 0.5f, Kick));
            ink = Glow;
        }

        // A line from a far ridge to a nearer one, hidden where the nearer one covers it.
        void Seam(double x0, double y0, double x1, double y1, float v) { if (y1 >= y0) Line(x0, y0, x1, y1, v); }

        void PlanetRing(double x, double y, double radius, double t, bool front)
        {
            ink = Silver;
            for (int i = 0; i < 160; i++)
            {
                double ang = i / 160.0 * Math.PI * 2, s = Math.Sin(ang);
                if (s > 0 != front) continue;
                for (int d = 0; d < 2; d++)
                {
                    double r = radius * (1.62 + d * 0.28), px = Math.Cos(ang) * r, py = s * r * 0.24;
                    Dot((int)Math.Round(x + px * 0.97 + py * 0.25), (int)Math.Round(y - px * 0.22 + py), (float)((front ? 0.85 : 0.35) - d * 0.25));
                }
            }
        }

        // ---------- the song as a thing: vinyl, cassette, CD ----------
        double discTurn, discSpeed;

        // Motors need a moment to start and to stop.
        void Motor(float dt, double full)
        {
            bool on = frame == null || frame.Track == null || frame.Track.Playing;
            discSpeed += ((on ? full : 0) - discSpeed) * (1 - Math.Exp(-dt * (on ? 2.5 : 1.6)));
            discTurn += discSpeed * dt;
        }

        double Progress()
        {
            var tr = frame == null ? null : frame.Track;
            return tr == null || tr.Length <= 0 ? 0.3 : Math.Max(0, Math.Min(1, tr.Now() / tr.Length));
        }

        static int CoverDot(double x, double y) { return Math.Max(0, Math.Min(63, (int)y)) * 64 + Math.Max(0, Math.Min(63, (int)x)); }

        // Title, artist, a small spectrum and the time, right of the disc.
        void SongPanel(Analyzer a, int x, int right)
        {
            var tr = frame == null ? null : frame.Track;
            double age = frame == null ? 0 : frame.TrackAge;
            int wide = right - x;
            ink = Silver;
            Marquee(tr == null || tr.Title.Length == 0 ? "PEAK" : tr.Title, 14, true, x, 3, wide, 1f, age);
            ink = Glow;
            if (tr != null) Marquee(tr.Artist, 11, false, x, 21, wide, 0.85f, age);
            int bars = wide / 5;
            for (int b = 0; b < bars; b++)
            {
                double at = b * 31.0 / bars;
                int tall = (int)Math.Round(Between(a.Level, at) * 14), peak = (int)Math.Round(Between(a.Peak, at) * 14);
                for (int j = 0; j < 14; j += 2) { ink = j > 10 ? Hot : Glow; Rect(x + b * 5, 52 - j, 4, 1, j < tall ? 0.45f + j * 0.04f : 0.07f); }
                ink = Silver;
                if (peak > 1) Rect(x + b * 5, 52 - peak, 4, 1, 0.9f);
            }
            if (tr == null) return;
            ink = Silver;
            string now = Clock(tr.Now());
            Number(now, x, 57, 0.8f);
            int from = x + DigitWidth(now) + 6;
            if (tr.Length > 0)
            {
                string all = Clock(tr.Length);
                int to = right - DigitWidth(all) - 6, done = (int)((to - from) * Progress());
                Number(all, right - DigitWidth(all), 57, 0.5f);
                ink = Glow;
                Rect(from, 60, to - from, 1, 0.18f); Rect(from, 60, done, 1, 0.85f);
                ink = Silver;
                Rect(from + done - 1, 59, 3, 3, 1f);
            }
            else { ink = Hot; LabelRight("LIVE", right, 57, 0.9f); }
            ink = Glow;
        }

        void Vinyl(Analyzer a, double t, float dt)
        {
            Motor(dt, 3.5);                                 // 33 turns a minute
            const double cx = 52, cy = 32, radius = 31, label = 12.5;
            for (int y = 0; y < H; y++)
                for (int x = (int)(cx - radius); x <= cx + radius; x++)
                {
                    double dx = x + 0.5 - cx, dy = y + 0.5 - cy, r = Math.Sqrt(dx * dx + dy * dy);
                    if (r > radius) continue;
                    double ang = Math.Atan2(dy, dx);
                    ink = Silver;
                    if (r > radius - 1.1) { Set(x, y, 0.6f + 0.4f * Kick); continue; }
                    if (r < 1.2) { Set(x, y, 1f); continue; }
                    if (r < label)
                    {
                        // the cover is printed on the label and turns with it
                        double c = Math.Cos(-discTurn), s = Math.Sin(-discTurn), u = (dx * c - dy * s) / label, w = (dx * s + dy * c) / label;
                        if (r > label - 1) { ink = Glow; Set(x, y, 0.95f); }
                        else if (cover != null) Set(x, y, Math.Max(0.06f, cover[CoverDot(32 + u * 31, 32 + w * 31)]));
                        else { ink = Glow; bool mark = w < -0.25 && w > -0.6 || Math.Abs(u) > 0.35 && Math.Abs(w) < 0.12; if (mark) ink = Silver; Set(x, y, mark ? 0.95f : 0.5f + a.Bass * 0.25f); }
                        continue;
                    }
                    // grooves: a song ends at every wider gap; two fans of light and a scratch that turns
                    bool gap = Math.Abs(r - 18) < 0.5 || Math.Abs(r - 24.5) < 0.5;
                    double fan = Math.Pow(Math.Abs(Math.Cos(ang - 0.75 - 0.07 * Math.Sin(discTurn * 2))), 10), dust = Math.Pow(Math.Max(0, Math.Cos(ang - discTurn)), 120) * 0.35;
                    float band = a.Level[(int)((r - label) / (radius - label) * 20)];
                    if (gap) { Set(x, y, 0.03f); continue; }
                    Set(x, y, (float)(((int)r % 2 == 0 ? 0.13 + band * 0.12 : 0.04) + fan * ((int)r % 2 == 0 ? 0.75 : 0.5) + dust));
                }
            // the arm moves inwards while the song plays, and lifts when it is paused
            double lift = Math.Min(1, discSpeed / 3.5), reach = 29 - Progress() * 14, at = 0.16, hx = cx + Math.Cos(at) * reach + (1 - lift) * 9, hy = cy + Math.Sin(at) * reach - (1 - lift) * 3;
            const double pivotX = 98, pivotY = 10;
            ink = Silver;
            for (int y = -7; y <= 7; y++) for (int x = -7; x <= 7; x++)
            {
                double r = Math.Sqrt(x * x + y * y);
                if (r <= 7.2) Set((int)pivotX + x, (int)pivotY + y, r > 6 ? 0.75f : r > 3.2 ? 0.12f : 0.6f - y * 0.1f);
            }
            double elbowX = pivotX - 3, elbowY = 44;
            for (int d = 0; d < 2; d++) { Line(pivotX + d, pivotY + 2, elbowX + d, elbowY, d == 0 ? 1f : 0.45f); Line(elbowX, elbowY + d, hx, hy + d, d == 0 ? 1f : 0.45f); }
            Rect((int)hx - 3, (int)hy - 1, 5, 4, 0.9f); Rect((int)hx - 2, (int)hy, 3, 1, 0.15f);
            if (lift > 0.6) { ink = Hot; Set((int)hx - 2, (int)hy + 3, 0.6f + a.Bass * 0.4f); }
            SongPanel(a, 114, 252);
        }

        void Cassette(Analyzer a, double t, float dt)
        {
            Motor(dt, 2.4);
            const int x0 = 3, y0 = 1, w = 98, h = 62;
            ink = Silver;
            Pill(x0, y0, w, h, 5, 0.13f);
            RoundFrame(x0, y0, w, h, 5, 0.6f + 0.4f * Kick);
            foreach (int sx in new[] { x0 + 4, x0 + w - 6 }) foreach (int sy in new[] { y0 + 4, y0 + h - 6 }) { Rect(sx, sy, 2, 2, 0.75f); Set(sx + 1, sy, 0.2f); }
            // the paper label with two stripes in the colour of the display
            Pill(x0 + 9, y0 + 5, w - 18, 38, 3, 0.80f);
            Cut(Pixel("PEAK C-60"), x0 + 22, y0 + 7, 0, W);
            Cut(Pixel("A"), x0 + 13, y0 + 7, 0, W);
            ink = Glow;
            Rect(x0 + 9, y0 + 16, w - 18, 2, 0.95f); Rect(x0 + 9, y0 + 19, w - 18, 1, 0.75f);
            Rect(x0 + 9, y0 + 37, w - 18, 2, 0.95f);
            // the window: the tape wanders from the left reel to the right one
            const int wy = y0 + 22, wh = 14;
            ink = Silver;
            Pill(x0 + 16, wy - 1, w - 32, wh + 2, 7, 0.02f);
            RoundFrame(x0 + 16, wy - 1, w - 32, wh + 2, 7, 0.5f);
            double p = Progress(), full = 23, empty = 8;
            double left = Math.Sqrt(full * full * (1 - p) + empty * empty * p), right = Math.Sqrt(full * full * p + empty * empty * (1 - p));
            double cy = wy + wh / 2.0;
            for (int y = wy; y < wy + wh; y++)
                for (int x = x0 + 18; x < x0 + w - 18; x++)
                {
                    if (Inset(y - wy + 1, wh + 2, 7) > Math.Min(x - x0 - 17, x0 + w - 18 - x)) continue;
                    double dl = Math.Sqrt((x + 0.5 - (x0 + 27)) * (x + 0.5 - (x0 + 27)) + (y + 0.5 - cy) * (y + 0.5 - cy)), dr = Math.Sqrt((x + 0.5 - (x0 + w - 27)) * (x + 0.5 - (x0 + w - 27)) + (y + 0.5 - cy) * (y + 0.5 - cy));
                    bool onLeft = dl < left, onRight = dr < right;
                    double r = dl < dr ? dl : dr;
                    if (r < 6.2) continue;
                    ink = Glow;
                    if (onLeft || onRight) Set(x, y, (int)r % 2 == 0 ? 0.42f : 0.26f);
                }
            Reel(x0 + 27, cy, discTurn * full / left);
            Reel(x0 + w - 27, cy, discTurn * full / right);
            // the foot with its holes, and the tape passing the head
            ink = Silver;
            Polygon(new double[] { x0 + 17, x0 + w - 17, x0 + w - 13, x0 + 13 }, new double[] { y0 + 48, y0 + 48, y0 + h - 1, y0 + h - 1 }, 0.24f);
            Line(x0 + 17, y0 + 48, x0 + w - 17, y0 + 48, 0.7f); Line(x0 + 17, y0 + 48, x0 + 13, y0 + h - 1, 0.6f); Line(x0 + w - 17, y0 + 48, x0 + w - 13, y0 + h - 1, 0.6f);
            foreach (int hx in new[] { 24, 36, w - 39, w - 27 }) Rect(x0 + hx, y0 + 54, 3, 3, 0.02f);
            for (int x = x0 + 41; x < x0 + w - 41; x++)
            {
                ink = Hot;
                int wave = (int)Math.Round(Wave(a.Left, 0, (x - x0 - 41) * 12, W) * 3);
                Set(x, y0 + 55 + Math.Max(-3, Math.Min(3, wave)), 0.95f);
            }
            SongPanel(a, 112, 252);
        }

        void Reel(double cx, double cy, double turn)
        {
            ink = Silver;
            for (int y = -6; y <= 6; y++) for (int x = -6; x <= 6; x++)
            {
                double r = Math.Sqrt(x * x + y * y), ang = Math.Atan2(y, x) + turn;
                if (r > 6.3) continue;
                bool tooth = Math.Cos(ang * 6) > 0.35;
                Set((int)Math.Round(cx + x), (int)Math.Round(cy - 0.5 + y), r > 4.9 ? 1f : r > 2.6 && tooth ? 0.9f : 0.04f);
            }
        }

        void Disc(Analyzer a, double t, float dt)
        {
            Motor(dt, 1.6);
            const double cx = 48, cy = 32, radius = 31.4;
            double c = Math.Cos(-discTurn), s = Math.Sin(-discTurn);
            for (int y = 0; y < H; y++)
                for (int x = (int)(cx - radius); x <= cx + radius; x++)
                {
                    double dx = x + 0.5 - cx, dy = y + 0.5 - cy, r = Math.Sqrt(dx * dx + dy * dy);
                    if (r > radius) continue;
                    double ang = Math.Atan2(dy, dx);
                    if (r < 3.6) continue;                                          // the hole
                    ink = Silver;
                    if (r > radius - 1 || r < 4.6 || Math.Abs(r - 9.5) < 0.5) { Set(x, y, 0.65f + 0.35f * Kick); continue; }
                    if (r < 9.5) { Set(x, y, 0.16f + (float)Math.Pow(Math.Abs(Math.Cos(ang - 0.6)), 6) * 0.5f); continue; }
                    // the light splits into colours: three wedges next to each other, standing still
                    double spread = 0.10 + 0.04 * a.Bass, w0 = ang + 0.15 * Math.Sin(t * 0.6);
                    double white = Math.Pow(Math.Abs(Math.Cos(w0 - 0.70)), 60), blue = Math.Pow(Math.Abs(Math.Cos(w0 - 0.70 - spread * 2.4)), 70), red = Math.Pow(Math.Abs(Math.Cos(w0 - 0.70 + spread * 2.4)), 70);
                    double u = dx * c - dy * s, v = dx * s + dy * c;
                    double print = cover != null ? cover[CoverDot(32 + u, 32 + v)] * 0.85 : 0.18 + 0.12 * Math.Cos(r * 2.1) + (Math.Abs(v) < 3 && u > 11 && u < 27 ? 0.5 : 0);
                    double best = Math.Max(white, Math.Max(blue, red));
                    ink = best < 0.25 || best == white ? Silver : best == blue ? Glow : Hot;
                    Set(x, y, (float)Math.Min(1, Math.Max(0.05, print * (1 - best * 0.8) + best)));
                }
            // the laser reads from the inside to the outside
            double at = 10 + Progress() * 20;
            ink = Hot;
            if (discSpeed > 0.5) { int lx = (int)Math.Round(cx + at), ly = (int)cy; Set(lx, ly, 1f); Set(lx + 1, ly, 0.6f); Set(lx - 1, ly, 0.6f); Set(lx, ly + 1, 0.6f); Set(lx, ly - 1, 0.6f); }
            SongPanel(a, 94, 252);
        }
    }
}
