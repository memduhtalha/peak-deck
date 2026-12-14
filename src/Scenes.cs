// The animations: spectrum, VU meters, oscilloscope, road films, dolphins, warp, cover.
using System;
using System.Linq;

namespace RetroDeck
{
    public partial class Oel
    {
        public static readonly string[] SpectrumStyles = { "Bars|Balken", "Mirror|Spiegel", "Waterfall|Wasserfall", "Curve|Kurve", "Rain|Regen", "Fan|Fächer", "Circle|Kreis", "Sparks|Funken", "Wire waves|Drahtwellen", "Alps|Alpen" };
        public static readonly string[] ScopeStyles = { "Wave|Welle", "Stereo", "XY figure|XY-Figur" };
        int style;
        class Spark { public float X, Y, Vx, Vy, Life; }
        readonly Spark[] sparks = Enumerable.Range(0, 90).Select(i => new Spark()).ToArray();
        readonly float[] sparkPrev = new float[Analyzer.Bands];
        int sparkNext;
        double spin;
        readonly Random rnd = new Random(7);
        readonly float[] waterfall = new float[W * Analyzer.Bands];
        int waterHead;
        double waterTime;

        // Band values between two bands, for smooth curves.
        static float Between(float[] s, double pos)
        {
            int b = Math.Max(0, Math.Min(s.Length - 2, (int)pos));
            double f = Math.Max(0, Math.Min(1, pos - b));
            f = f * f * (3 - 2 * f);
            return (float)(s[b] * (1 - f) + s[b + 1] * f);
        }

        // ---------- spectrum ----------
        void Spectrum(Analyzer a, int x, int y, int w, int h, float dt)
        {
            int k = style % SpectrumStyles.Length;
            bool small = h < 30;
            int bar = Math.Max(2, (w + 4) / Analyzer.Bands);
            int x0 = x + (w + 1 - bar * Analyzer.Bands) / 2;
            if (k == 1) Mirror(a, x0, y, bar, h);
            else if (k == 2) Waterfall(a, x, y, w, h, dt);
            else if (k == 3 || (k == 8 && small)) Curve(a, x, y, w, h);
            else if (k == 4) Rain(a, x0, y, bar, h);
            else if (k == 5 && !small) Fan(a, x, y, w, h);
            else if (k == 6 && !small) Burst(a, dt);
            else if (k == 7) Sparks(a, x0, y, bar, h, dt);
            else if (k == 8) Ridges(a, dt);
            else if (k == 9 && !small) Alps(a, now, dt);
            else Bars(a, x0, y, bar, h);
        }

        // LED columns on a polished floor: red on top, silver caps, a mirror image below.
        void Bars(Analyzer a, int x0, int y, int bar, int h)
        {
            bool small = h < 30;
            int tall = small ? h : h * 4 / 5, floor = y + tall - 1;
            for (int b = 0; b < Analyzer.Bands; b++)
            {
                int top = (int)(a.Level[b] * (tall - 1)), p = (int)(a.Peak[b] * (tall - 1)), bx = x0 + b * bar;
                for (int j = 0; j <= Math.Max(0, top); j++)
                {
                    if (j % 3 == 2) continue;
                    ink = j > tall * 0.84 ? Hot : Glow;
                    float v = 0.34f + 0.58f * j / tall;
                    for (int i = 0; i < bar - 1; i++) Dot(bx + i, floor - j, v);
                    if (!small && j < h - tall - 2)
                        for (int i = 0; i < bar - 1; i++) Dot(bx + i, floor + 3 + j, 0.17f * (1 - j / (float)(h - tall)));
                }
                ink = Silver;
                if (p > 1) for (int i = 0; i < bar - 1; i++) Dot(bx + i, floor - p, 0.95f);
            }
            if (!small) { ink = Silver; for (int i = 0; i < W; i++) Set(i, floor + 1, 0.2f + 0.3f * (float)Math.Exp(-Math.Pow((i - 128) / 70.0, 2))); }
            ink = Glow;
        }

        void Mirror(Analyzer a, int x0, int y, int bar, int h)
        {
            int mid = y + h / 2 - 1, half = Math.Max(1, h / 2 - 1);
            for (int b = 0; b < Analyzer.Bands; b++)
            {
                // low tones in the middle, high tones outside
                int band = b < Analyzer.Bands / 2 ? Analyzer.Bands - 2 - b * 2 : (b - Analyzer.Bands / 2) * 2;
                float lv = Math.Max(a.Level[band], a.Level[band + 1]), pk = Math.Max(a.Peak[band], a.Peak[band + 1]);
                int top = (int)(lv * half), p = (int)(pk * half), bx = x0 + b * bar;
                for (int j = 0; j <= top; j++)
                {
                    if (j % 3 == 2) continue;
                    ink = j > half * 0.84 ? Hot : Glow;
                    float v = 0.92f - 0.5f * j / half;
                    for (int i = 0; i < bar - 1; i++) { Dot(bx + i, mid - j, v); Dot(bx + i, mid + 1 + j, v); }
                }
                ink = Silver;
                if (p > 1) for (int i = 0; i < bar - 1; i++) { Dot(bx + i, mid - p, 0.9f); Dot(bx + i, mid + 1 + p, 0.9f); }
            }
            ink = Glow;
        }

        // Time runs to the left, low tones at the bottom; loud spots turn silver, then red.
        void Waterfall(Analyzer a, int x, int y, int w, int h, float dt)
        {
            waterTime += dt;
            while (waterTime > 1 / 45.0)
            {
                waterTime -= 1 / 45.0;
                waterHead = (waterHead + 1) % W;
                Array.Copy(a.Level, 0, waterfall, waterHead * Analyzer.Bands, Analyzer.Bands);
            }
            for (int i = 0; i < w; i++)
            {
                int col = (waterHead - (w - 1 - i) + W * 2) % W * Analyzer.Bands;
                for (int j = 0; j < h; j++)
                {
                    double pos = (h - 1 - j) / (double)(h - 1) * (Analyzer.Bands - 1);
                    int b = Math.Min(Analyzer.Bands - 2, (int)pos);
                    float f = (float)(pos - b), lv = waterfall[col + b] * (1 - f) + waterfall[col + b + 1] * f;
                    lv = Math.Max(0, lv - 0.15f) / 0.85f;
                    if (lv < 0.03f) continue;
                    ink = lv > 0.86f ? Hot : lv > 0.66f ? Silver : Glow;
                    Dot(x + i, y + j, Math.Min(1f, lv * lv * 1.25f + 0.06f));
                }
            }
            ink = Silver;
            Rect(x + w - 1, y, 1, h, 0.5f);
            ink = Glow;
        }

        void Curve(Analyzer a, int x, int y, int w, int h)
        {
            int lastTop = -1;
            for (int i = 0; i < w; i++)
            {
                double pos = (i + 0.5) / w * (Analyzer.Bands - 1);
                int top = y + h - 1 - (int)(Between(a.Level, pos) * (h - 1));
                ink = Glow;
                for (int j = top + 1; j < y + h; j++)
                    if (((i + j) & 1) == 0) Dot(x + i, j, 0.12f + 0.62f * (1 - (j - top) / (float)h) * (y + h - top) / h);
                ink = Silver;
                for (int j = Math.Min(top, lastTop < 0 ? top : lastTop); j <= Math.Max(top, lastTop); j++) Dot(x + i, j, 0.95f);
                lastTop = top;
                ink = Hot;
                if (i % 3 == 0) { int p = (int)(Between(a.Peak, pos) * (h - 1)); if (p > 2) Dot(x + i, y + h - 1 - p, 0.8f); }
            }
            ink = Glow;
        }

        // Every band is a falling drop: silver head, fading tail.
        void Rain(Analyzer a, int x0, int y, int bar, int h)
        {
            for (int b = 0; b < Analyzer.Bands; b++)
            {
                int top = (int)(a.Level[b] * (h - 1)), bx = x0 + b * bar + 1, wide = Math.Max(1, bar - 4);
                ink = Glow;
                for (int j = 0; j < top; j++)
                    for (int i = 0; i < wide; i++)
                        if (((i + j) & 1) == 0 || j > top - 6) Dot(bx + i, y + h - 1 - j, 0.08f + 0.7f * (float)Math.Pow(j / (double)Math.Max(1, top), 2));
                ink = Silver;
                for (int i = 0; i < wide; i++) { Dot(bx + i, y + h - 1 - top, 1f); if (top > 2) Dot(bx + i, y + h - top, 0.8f); }
                ink = Hot;
                int p = (int)(a.Peak[b] * (h - 1));
                if (p > top + 1) for (int i = 0; i < wide; i++) Dot(bx + i, y + h - 1 - p, 0.75f);
            }
            ink = Glow;
        }

        // LED segments on a half circle, low tones in the middle.
        void Fan(Analyzer a, int x, int y, int w, int h)
        {
            double cx = x + w / 2.0, cy = y + h + 2;
            for (int py = y; py < y + h; py++)
                for (int px = x; px < x + w; px++)
                {
                    double dx = (px + 0.5 - cx) / 2.0, dy = cy - py - 0.5, r = Math.Sqrt(dx * dx + dy * dy);
                    if (r < 11 || r > 63) continue;
                    double turn = Math.Atan2(dy, dx) / Math.PI * 34;        // 34 rays
                    int ray = (int)turn;
                    double gap = (turn - ray) * r * Math.PI / 34;
                    int band = (int)(Math.Abs(ray - 16.5) * 1.88);
                    if (band >= Analyzer.Bands || gap < (r < 24 ? 0.4 : 0.7)) continue;
                    double k = (r - 13) / 47;
                    int step = (int)(r - 11) / 4;
                    if ((r - 11) % 4 > 2.9) continue;
                    if (r < 13) { ink = Silver; Set(px, py, 0.55f); }
                    else if (k <= a.Level[band]) { ink = k > 0.82 ? Hot : Glow; Set(px, py, 0.36f + 0.6f * (float)k); }
                    else if (step == (int)(a.Peak[band] * 47 + 2) / 4) { ink = Silver; Set(px, py, 0.9f); }
                    else { ink = k > 0.82 ? Hot : Glow; Set(px, py, 0.03f); }
                }
            ink = Glow;
        }

        // A turning ring like the volume knob: the cap shines, the rays follow the music.
        void Burst(Analyzer a, float dt)
        {
            spin += dt * (0.15 + a.Energy * 0.9);
            double core = 11 + a.Bass * 4;
            for (int py = 0; py < H; py++)
                for (int px = 0; px < W; px++)
                {
                    double dx = (px + 0.5 - 128) / 2.3, dy = py + 0.5 - 32, r = Math.Sqrt(dx * dx + dy * dy);
                    if (r > 55) continue;
                    double ang = Math.Atan2(dy, dx);
                    if (r < core)
                    {
                        // turned metal: the light stands still
                        ink = Silver;
                        double fan = Math.Pow(Math.Abs(Math.Cos(ang + 0.9)), 6);
                        Set(px, py, r > core - 1.2 ? 0.9f : (float)(0.10 + 0.55 * fan));
                        continue;
                    }
                    if (r < core + 2) continue;
                    double turn = (ang + spin) / (2 * Math.PI) * 56;
                    turn -= Math.Floor(turn / 56) * 56;
                    int ray = (int)turn;
                    if ((turn - ray) * r * 2 * Math.PI / 56 < 0.8) continue;
                    int band = ray < 28 ? ray : 55 - ray;
                    double k = (r - core - 2) / 36;
                    if (k <= a.Level[band] && (int)(r - core) % 3 != 1) { ink = k > 0.72 ? Hot : Glow; Set(px, py, (float)(0.95 - 0.55 * Math.Min(1, k))); }
                    else if (Math.Abs(k - a.Peak[band]) < 0.022 && a.Peak[band] > 0.06) { ink = Silver; Set(px, py, 0.9f); }
                }
            ink = Glow;
        }

        // Bars that throw sparks, which fall back under gravity.
        void Sparks(Analyzer a, int x0, int y, int bar, int h, float dt)
        {
            for (int b = 0; b < Analyzer.Bands; b++)
            {
                int top = (int)(a.Level[b] * (h - 2)), bx = x0 + b * bar;
                ink = Glow;
                for (int j = 0; j <= top; j += 2)
                    for (int i = 0; i < bar - 1; i++) Dot(bx + i, y + h - 1 - j, 0.28f + 0.55f * j / Math.Max(1, h));
                ink = Silver;
                for (int i = 0; i < bar - 1; i++) Dot(bx + i, y + h - 1 - top, 0.85f);
                if (a.Level[b] > sparkPrev[b] + 0.06f && a.Level[b] > 0.2f)
                    for (int n = 0; n < 3; n++)
                    {
                        var sp = sparks[sparkNext]; sparkNext = (sparkNext + 1) % sparks.Length;
                        sp.X = bx + bar / 2f; sp.Y = y + h - 1 - top; sp.Vx = (float)(rnd.NextDouble() - 0.5) * 46;
                        sp.Vy = -(16 + (float)rnd.NextDouble() * 46 * a.Level[b]); sp.Life = 1;
                    }
                sparkPrev[b] = a.Level[b];
            }
            foreach (var sp in sparks)
            {
                if (sp.Life <= 0) continue;
                sp.Vy += 90 * dt; sp.X += sp.Vx * dt; sp.Y += sp.Vy * dt; sp.Life -= dt * 0.9f;
                if (sp.Y >= y + h) { sp.Life = 0; continue; }
                if (sp.Y < y) continue;
                ink = sp.Life > 0.55f ? Silver : Hot;              // white hot, then glowing red
                Dot((int)sp.X, (int)sp.Y, Math.Min(1f, sp.Life + 0.25f));
                ink = Hot;
                Dot((int)(sp.X - sp.Vx * 0.025f), (int)(sp.Y - sp.Vy * 0.025f), sp.Life * 0.5f);
            }
            ink = Glow;
        }

        // "Peak": the music as a mountain range. Each line is a moment, the oldest are far away.
        const int RidgeCount = 11;
        readonly float[][] ridges = Enumerable.Range(0, RidgeCount + 1).Select(i => new float[Analyzer.Bands]).ToArray();
        double ridgeTime, skyTime;

        void Ridges(Analyzer a, float dt)
        {
            const double every = 0.11;
            ridgeTime += dt;
            while (ridgeTime > every)
            {
                ridgeTime -= every;
                var last = ridges[RidgeCount];
                for (int i = RidgeCount; i > 0; i--) ridges[i] = ridges[i - 1];
                ridges[0] = last;
                Array.Copy(a.Level, last, last.Length);
            }
            skyTime += dt;
            Stars(skyTime, 16, 34, 0.5f);
            for (int r = RidgeCount; r >= 0; r--)
            {
                double z = 1 - (r + ridgeTime / every) / (RidgeCount + 1);      // 1 = front
                if (z < 0) continue;
                double ground = 25 + 38 * Math.Pow(z, 1.35), wide = 72 + 62 * z, tall = 12 + 30 * z;
                var line = r == 0 ? a.Level : ridges[r];
                int before = -1;
                for (int px = Math.Max(0, (int)(128 - wide)); px < Math.Min(W, (int)(128 + wide)); px++)
                {
                    double u = (px + 0.5 - 128) / wide, edge = 1 - u * u;
                    // low tones form the summit; neighbours are averaged so it has slopes, not holes
                    double pos = 1.5 + Math.Abs(u) * (u < 0 ? 25 : 28);
                    float lv = (Between(line, pos - 1.5) + Between(line, pos) * 1.4f + Between(line, pos + 1.5) + Between(line, pos + 3)) / 4.4f;
                    lv = lv * (float)(1.15 - 0.35 * Math.Abs(u)) + 0.06f * (float)Math.Abs(Math.Sin(px * 0.21 + r * 1.7));
                    int top = (int)Math.Round(ground - lv * tall * edge);
                    int foot = Math.Min(H, (int)ground + 4);
                    for (int py = Math.Max(0, top); py < foot; py++) Set(px, py, 0f);
                    ink = lv * edge > 0.52 ? Silver : Glow;                     // snow on the summits
                    float v = (float)(0.08 + 0.80 * z * z) * (float)(0.25 + 0.75 * edge);
                    int from = before < 0 ? top : before;
                    for (int py = Math.Min(top, from); py <= Math.Max(top, from); py++) Dot(px, py, v);
                    before = top;
                }
            }
            ink = Glow;
        }

        // ---------- oscilloscope ----------
        void Graticule(int x, int y, int w, int h)
        {
            if (h < 30) return;
            int cx = x + w / 2, cy = y + h / 2;
            for (int i = cx % 21; i < W; i += 21) for (int j = y; j < y + h; j += 4) Dot(i, j, 0.07f);
            for (int j = cy - 20; j <= cy + 20; j += 10) for (int i = x; i < x + w; i += 4) Dot(i, j, 0.07f);
            for (int i = x; i < x + w; i += 2) Dot(i, cy, 0.14f);
        }

        // one sample per column, averaged so the line stays clean
        static float Wave(float[] s, int start, int i, int w)
        {
            int from = start + i * 1023 / w, n = Math.Max(1, 1023 / w + 2);
            float sum = 0;
            for (int k = 0; k < n; k++) sum += s[Math.Min(s.Length - 1, from + k)];
            return sum / n;
        }

        void Trace(float[] s, int start, float max, int x, double mid, int w, double half)
        {
            double last = mid;
            for (int i = 0; i < w; i++)
            {
                double v = mid - Wave(s, start, i, w) / max * half;
                ink = Glow;                                        // light under the curve
                int to = (int)Math.Round(v), dir = to < mid ? 1 : -1;
                int depth = Math.Abs((int)mid - to);
                for (int d = 1; d <= depth; d++) if (((i + d) & 1) == 0) Dot(x + i, to + dir * d, 0.42f * (1 - d / (float)(depth + 1)));
                ink = Silver;
                if (i > 0) Line(x + i - 1, last, x + i, v, 0.95f);
                last = v;
            }
            ink = Glow;
        }

        void Scope(Analyzer a, int x, int y, int w, int h)
        {
            int k = style % ScopeStyles.Length;
            int n = a.Left.Length, start = n - 1100;
            Graticule(x, y, w, h);
            if (k == 2)             // XY: left against right, a figure that shows the stereo picture
            {
                float peak = 0.05f;
                for (int i = n - 900; i < n; i++) peak = Math.Max(peak, Math.Max(Math.Abs(a.Left[i]), Math.Abs(a.Right[i])));
                double cx = x + w / 2.0, cy = y + h / 2.0, lx = 0, ly = 0;
                for (int i = n - 900; i < n; i++)
                {
                    double l = a.Left[i] / peak, r = a.Right[i] / peak;
                    double px = cx + (l - r) * 0.5 * h * 3.2, py = cy - (l + r) * 0.5 * (h / 2.0 - 1);
                    float age = (i - (n - 900)) / 900f;
                    ink = age > 0.8f ? Silver : Glow;
                    if (i > n - 900) Line(lx, ly, px, py, 0.15f + 0.8f * age);
                    lx = px; ly = py;
                }
                ink = Silver;
                if (h >= 30) { Tiny("L", x, y, 0.6f); Tiny("R", x + w - 4, y, 0.6f); }
                ink = Glow;
                return;
            }
            // Start at a rising zero crossing so the wave stands still.
            for (int i = n - 1100; i > n - 1900; i--)
                if (a.Left[i - 1] <= 0 && a.Left[i] > 0) { start = i; break; }
            float max = 0.08f, maxR = 0.08f;
            for (int i = start; i < start + 1024; i++) { max = Math.Max(max, Math.Abs(a.Left[i])); maxR = Math.Max(maxR, Math.Abs(a.Right[i])); }
            if (k == 1)             // stereo: left on top, right below
            {
                int inset = h >= 30 ? 8 : 0;
                Trace(a.Left, start, max, x + inset, y + h / 4.0, w - inset, h / 4 - 1);
                Trace(a.Right, start, maxR, x + inset, y + h * 3 / 4.0, w - inset, h / 4 - 1);
                ink = Silver;
                if (inset > 0) { Tiny("L", x, y + h / 4 - 2, 0.8f); Tiny("R", x, y + h * 3 / 4 - 2, 0.8f); }
                ink = Glow;
                return;
            }
            Trace(a.Left, start, max, x, y + h / 2.0, w, h / 2 - 1);
        }

        // ---------- VU meters ----------
        float velL, velR, peakHoldL, peakHoldR;
        double lampL, lampR;

        // Spring-loaded needle: quick, with a little overshoot, like a real moving coil.
        static void Spring(ref float pos, ref float vel, float target, float dt)
        {
            dt = Math.Min(dt, 0.03f);
            vel += ((target - pos) * 420f - vel * 24f) * dt;
            pos += vel * dt;
            if (pos < 0) { pos = 0; vel = 0; }
            if (pos > 1.08f) { pos = 1.08f; vel = -vel * 0.3f; }
        }

        void Meters(Analyzer a, int x, int y, int w, int h, float dt)
        {
            Spring(ref needleL, ref velL, Math.Min(1f, a.VuL * 1.05f), dt);
            Spring(ref needleR, ref velR, Math.Min(1f, a.VuR * 1.05f), dt);
            peakHoldL = Math.Max(a.VuL, peakHoldL - dt * 0.5f); peakHoldR = Math.Max(a.VuR, peakHoldR - dt * 0.5f);
            if (a.VuL > 0.9f) lampL = 0.5; if (a.VuR > 0.9f) lampR = 0.5;
            lampL -= dt; lampR -= dt;
            if (h < 30) { LedMeters(x, y, w); return; }
            ScaleBulbs(a);
            string[] marks = { "-20", "-10", "-5", "0", "+3" };
            double[] at = { 0, 0.3, 0.55, 0.75, 1 };
            for (int ch = 0; ch < 2; ch++)
            {
                float level = ch == 0 ? needleL : needleR, hold = ch == 0 ? peakHoldL : peakHoldR, vel = ch == 0 ? velL : velR;
                double cx = x + w / 4.0 + ch * w / 2.0, cy = y + h + 12, r = h - 2;
                const double first = -56, span = 112;
                // the scale: lit up to the needle, red zone at the end
                for (double ang = first; ang <= first + span; ang += 0.5)
                {
                    double sn = Math.Sin(ang * Math.PI / 180), c = Math.Cos(ang * Math.PI / 180), part = (ang - first) / span;
                    bool red = part > 0.75;
                    ink = red ? Hot : Glow;
                    float v = part <= level ? 0.95f : red ? 0.4f : 0.22f;
                    for (int d = 0; d < 3; d++) Dot((int)Math.Floor(cx + sn * (r - d)), (int)Math.Floor(cy - c * (r - d)), v);
                }
                for (int m = 0; m <= 20; m++)
                {
                    double ang = (first + span * m / 20) * Math.PI / 180, sn = Math.Sin(ang), c = Math.Cos(ang);
                    bool big = m == 0 || m == 6 || m == 11 || m == 15 || m == 20;
                    ink = m > 15 ? Hot : Silver;
                    Line(cx + sn * (r + 2), cy - c * (r + 2), cx + sn * (r + (big ? 6 : 3.4)), cy - c * (r + (big ? 6 : 3.4)), big ? 0.9f : 0.4f);
                }
                for (int m = 0; m < marks.Length; m++)
                {
                    double ang = (first + span * at[m]) * Math.PI / 180;
                    ink = m == 4 ? Hot : Silver;
                    int wide = marks[m].Length * 4 - 1;
                    Tiny(marks[m], (int)Math.Round(cx + Math.Sin(ang) * (r - 10)) - wide / 2, (int)Math.Round(cy - Math.Cos(ang) * (r - 9)) - 2, m == 4 ? 0.9f : 0.65f);
                }
                double pa = (first + span * Math.Min(1, hold)) * Math.PI / 180;
                ink = Hot;
                Line(cx + Math.Sin(pa) * (r + 1), cy - Math.Cos(pa) * (r + 1), cx + Math.Sin(pa) * (r + 5), cy - Math.Cos(pa) * (r + 5), 1f);
                // channel letter and PEAK lamp, below the scale
                ink = Silver;
                Label(ch == 0 ? "L" : "R", (int)cx - 44, y + h - 8, 0.9f);
                bool lit = (ch == 0 ? lampL : lampR) > 0;
                ink = Hot;
                int lx = (int)cx + 29;
                if (lit) Pill(lx, y + h - 10, 21, 9, 3, 1f); else RoundFrame(lx, y + h - 10, 21, 9, 3, 0.35f);
                Tiny("PEAK", lx + 3, y + h - 8, lit ? 0f : 0.45f);
                // the needle: a faint trail behind it, a chrome hub at its foot
                ink = Silver;
                for (int g = 3; g >= 1; g--)
                {
                    double ga = (first + span * (level - vel * 0.016 * g)) * Math.PI / 180;
                    Line(cx, cy, cx + Math.Sin(ga) * (r - 4), cy - Math.Cos(ga) * (r - 4), 0.22f / g);
                }
                double na = (first + span * level) * Math.PI / 180;
                Line(cx, cy, cx + Math.Sin(na) * (r + 1), cy - Math.Cos(na) * (r + 1), 1f);
                Line(cx + 1, cy, cx + 1 + Math.Sin(na) * (r - 6), cy - Math.Cos(na) * (r - 6), 0.55f);
                for (int j = 0; j < 7; j++)
                {
                    int half = (int)Math.Sqrt(Math.Max(0, 9 * 9 - (6.5 - j) * (6.5 - j) * 1.6));
                    Rect((int)cx - half, y + h - 5 + j, half * 2, 1, j == 0 ? 1f : 0.75f - j * 0.1f);
                }
            }
            ink = Glow;
        }

        // Small version: two LED bars with a falling peak segment, red at the end.
        void LedMeters(int x, int y, int w)
        {
            for (int ch = 0; ch < 2; ch++)
            {
                float level = ch == 0 ? needleL : needleR, hold = ch == 0 ? peakHoldL : peakHoldR;
                int row = y + ch * 6;
                ink = Silver;
                Tiny(ch == 0 ? "L" : "R", x + 1, row, 0.8f);
                int count = (w - 8) / 4, peak = Math.Min(count - 1, (int)(hold * count));
                for (int i = 0; i < count; i++)
                {
                    bool on = i < level * count;
                    ink = i > count * 0.8 ? Hot : Glow;
                    Rect(x + 8 + i * 4, row, 3, 5, on ? 0.4f + 0.55f * i / count : 0.06f);
                }
                ink = Silver;
                if (hold > 0.03f) Rect(x + 8 + peak * 4, row, 3, 5, 0.95f);
            }
            ink = Glow;
        }

        // ---------- road films ----------
        public static readonly string[] RoadStyles = { "Highway", "Skyline drive|Skyline-Fahrt", "Tunnel", "Equalizer city|Equalizer-Stadt" };
        double drive;

        static int Hash(int n)
        {
            unchecked
            {
                uint x = (uint)n * 2654435761u;
                x ^= x >> 15; x *= 2246822519u; x ^= x >> 13;
                return (int)(x & 0x7fffffff);
            }
        }

        void Stars(double t, int height, int count, float strength)
        {
            byte before = ink;
            ink = Silver;
            for (int i = 0; i < count; i++)
                Dot(Hash(i * 3 + 1) % W, Hash(i * 5 + 2) % height, strength * (0.15f + 0.7f * (float)Math.Abs(Math.Sin(t * (0.8 + Hash(i) % 5 * 0.3) + i)) + ((i + Count) % 3 == 0 ? 0.6f * Kick : 0)));
            ink = before;
        }

        void Moon(int cx, int cy, int r, float v)
        {
            byte before = ink;
            ink = Silver;
            Glare(cx, cy, r + 2 + Kick * 5, v * (0.16f + 0.4f * Kick));
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                    if (x * x + y * y <= r * r + r / 2 && (x - r / 2) * (x - r / 2) + (y + r / 3) * (y + r / 3) > r * r * 0.72)
                        Dot(cx + x, cy + y, v * (0.65f + 0.35f * (r - x) / (2f * r)));
            ink = before;
        }

        void Highway(Analyzer a, double t, float dt)
        {
            int k = style % RoadStyles.Length;
            if (k == 1) SkylineDrive(a, t, dt);
            else if (k == 2) Tunnel(a, t, dt);
            else if (k == 3) EqCity(a, t, dt);
            else Outrun(a, t, dt);
        }

        // Night drive into the sunset: striped sun, skyline at both sides, a chrome car with red lights.
        void Outrun(Analyzer a, double t, float dt)
        {
            const int horizon = 33;
            for (int y = 2; y < horizon; y += 2) for (int x = (y / 2) % 2; x < W; x += 2) Set(x, y, 0.16f * (float)(y * y) / (horizon * horizon));
            Stars(t, 16, 34, 0.7f);
            double sr = 24.5 + a.Bass * 2 + Kick * 2.5;
            for (int y = Math.Max(0, (int)(horizon + 3 - sr)); y < horizon; y++)
            {
                int below = y - (horizon - 17);
                if (below >= 0 && below % 4 < 1 + below / 8) continue;
                double dy = y - horizon - 3;
                int half = (int)Math.Sqrt(Math.Max(0, sr * sr - dy * dy));
                ink = Glow;
                Rect(128 - half, y, half * 2, 1, 0.95f - 0.5f * (y - (horizon + 3 - (float)sr)) / (float)sr);
            }
            Place(range, 0, 0, 0.75, 99, 1);
            Birds(t % 34, 6, 12, 0.7f);
            // the skyline leaves the sun free; its roofs bob with the music
            for (int i = 0; i < 27; i++)
            {
                int h = Hash(i * 7 + 3), bx = i * 10 - 4, bw = 8 + h % 3;
                double side = Math.Min(1, Math.Max(0, Math.Abs(bx + 4 - 128) - 26) / 60.0);
                int height = (int)((5 + h / 5 % 12) * side + a.Level[i % 32] * 5 * side);
                if (height < 2) continue;
                Rect(bx, horizon - height, bw, height, 0f);
                ink = Silver; Rect(bx, horizon - height, bw, 1, 0.4f); ink = Glow;
                for (int wy = horizon - height + 2; wy < horizon - 1; wy += 2)
                    for (int wx = bx + 1; wx < bx + bw - 1; wx += 2)
                        if (Hash(i * 97 + (wx - bx) * 13 + (horizon - wy) * 7) % 4 == 0) Set(wx, wy, 0.6f);
            }
            Rect(0, horizon, W, H, 0f);
            road += dt * (0.4 + a.Energy * 1.8);
            for (int i = 0; i < 9; i++)
            {
                double z = (road + i / 9.0) % 1.0;
                int y = horizon + 1 + (int)(z * z * (H - horizon - 1));
                for (int x = 0; x < W; x++) Dot(x, y, (float)(0.05 + z * 0.4));
            }
            for (int i = -14; i <= 14; i++) if (Math.Abs(i) > 1) Line(128 + i * 5, horizon, 128 + i * 46, H - 1, 0.13f);
            Polygon(new double[] { 124, 132, 206, 50 }, new double[] { horizon, horizon, H, H }, 0f);
            ink = Silver;
            Rect(0, horizon, W, 1, 0.75f);
            Line(123, horizon, 50, H - 1, 0.85f); Line(132, horizon, 206, H - 1, 0.85f);
            // red kerb stripes running along both edges
            ink = Hot;
            for (int i = 0; i < 5; i++)
            {
                double z = (road * 2 + i / 5.0) % 1.0, z2 = Math.Min(1, z + 0.09);
                for (int side = -1; side <= 1; side += 2)
                    for (int d = 0; d < 2; d++)
                        Line(128 + side * (5 + z * z * 74 + d * z * 3), horizon + z * z * (H - horizon), 128 + side * (5 + z2 * z2 * 74 + d * z2 * 3), horizon + z2 * z2 * (H - horizon), 1f);
            }
            ink = Silver;
            for (int i = 0; i < 4; i++)
            {
                double z = (road + i / 4.0) % 1.0, z2 = Math.Min(1, z + 0.09);
                Line(128, horizon + z * z * (H - horizon), 128, horizon + z2 * z2 * (H - horizon), (float)(0.3 + z * 0.65));
            }
            RoadSide(t, horizon);
            // the car from behind
            CarBehind(128 + (int)Math.Round(Math.Sin(t * 0.8) * 12), 42 + (Kick > 0.5f ? 1 : 0), a.Bass > 0.6f);
        }

        void CarBehind(int cx, int cy, bool brake)
        {
            ink = Silver;
            Polygon(new double[] { cx - 9, cx + 10, cx + 15, cx - 14 }, new double[] { cy, cy, cy + 7, cy + 7 }, 0.75f);
            Polygon(new double[] { cx - 7, cx + 8, cx + 11, cx - 10 }, new double[] { cy + 2, cy + 2, cy + 6, cy + 6 }, 0.03f);
            Line(cx - 2, cy + 5, cx + 3, cy + 2, 0.35f);                                   // reflex in the window
            Pill(cx - 19, cy + 7, 39, 9, 3, 0.42f);
            Rect(cx - 17, cy + 7, 35, 1, 1f); Rect(cx - 18, cy + 8, 37, 1, 0.75f);
            Rect(cx - 18, cy + 13, 37, 1, 0.12f);
            Rect(cx - 5, cy + 10, 11, 3, 0.85f); Rect(cx - 3, cy + 11, 7, 1, 0.1f);
            Rect(cx - 17, cy + 16, 7, 3, 0.16f); Rect(cx + 11, cy + 16, 7, 3, 0.16f);
            ink = Hot;
            Rect(cx - 17, cy + 10, 10, 2, brake ? 1f : 0.75f); Rect(cx + 8, cy + 10, 10, 2, brake ? 1f : 0.75f);
            if (brake) for (int i = 0; i < 12; i++) { Dot(cx - 18 + i, cy + 19, 0.45f); Dot(cx + 7 + i, cy + 19, 0.45f); Dot(cx - 20, cy + 10 + i % 2, 0.5f); Dot(cx + 20, cy + 10 + i % 2, 0.5f); }
            ink = Glow;
        }

        // Side view: three layers of buildings glide by, the car drives along the road below.
        void SkylineDrive(Analyzer a, double t, float dt)
        {
            const int ground = 49;
            drive += dt * (14 + a.Energy * 46);
            Stars(t, 26, 44, 0.8f);
            Moon(214, 12, 9, 0.95f);
            Plane(t, 8);
            for (int layer = 0; layer < 3; layer++)
            {
                int cell = 22 - layer * 4;
                double scroll = drive * (0.2 + layer * 0.35);
                int first = (int)Math.Floor(scroll / cell);
                float rim = 0.12f + layer * 0.2f;
                for (int k = first; k <= first + W / cell + 2; k++)
                {
                    int h = Hash(k * 31 + layer * 977), bw = cell - 2 - h % 4;
                    int height = 18 - layer * 3 + h / 7 % 11 + (layer == 2 ? (int)(a.Level[((k % 32) + 32) % 32] * 7) : 0);
                    int x = (int)Math.Floor(k * cell - scroll);
                    Rect(x, ground - height, bw, height, 0f);
                    ink = layer == 2 ? Silver : Glow;
                    Rect(x, ground - height, bw, 1, rim);
                    Rect(x, ground - height, 1, height, rim * 0.6f);
                    ink = Glow;
                    if (h % 5 == 0)
                    {
                        Rect(x + bw / 2, ground - height - 4, 1, 4, rim);
                        if (layer == 2 && (int)(t * 1.5 + h) % 2 == 0) { ink = Hot; Set(x + bw / 2, ground - height - 5, 1f); ink = Glow; }
                    }
                    for (int wy = ground - height + 3; wy < ground - 2; wy += 3)
                        for (int wx = 2; wx < bw - 2; wx += 3)
                        {
                            int wh = Hash(k * 613 + wx * 71 + (ground - wy) * 37 + layer);
                            if (wh % 3 == 0 || (wh % 11 == 0 && Math.Sin(t * 2.5 + wh) > 0.5) || wh % 7 == Count % 7) Rect(x + wx, wy, layer == 2 ? 2 : 1, 1, (wh % 3 == 0 ? 0.14f + layer * 0.28f : 0.08f) + (wh % 7 == Count % 7 ? 0.5f * Kick : 0));
                        }
                }
            }
            Rect(0, ground, W, H, 0f);
            ink = Silver;
            Rect(0, ground, W, 1, 0.6f);
            for (int x = -(int)(drive * 1.6 % 14); x < W; x += 14) Rect(x, ground + 2, 1, 4, 0.35f);
            Rect(0, ground + 2, W, 1, 0.3f);
            for (int x = -(int)(drive * 3.2 % 36); x < W; x += 36) Rect(x, 60, 18, 1, 0.7f);
            StreetLamps(drive * 1.6, ground + 2);
            ink = Glow;
            Coupe(92, 48 - (Kick > 0.45f ? 1 : 0), drive * 0.9);      // bouncing on the bass
        }

        // A low chrome coupe from the side, its lamps on.
        void Coupe(int cx, int cy, double turn)
        {
            for (int i = 0; i < 64; i++)                           // headlight beam
                for (int j = -i / 9 - 1; j <= i / 7 + 1; j++) if (((i + j) & 1) == 0) { ink = Silver; Dot(cx + 30 + i, cy + 4 + j, 0.42f * (1 - i / 64f)); }
            ink = Silver;
            double[] bx = { cx - 29, cx - 28, cx - 20, cx - 10, cx + 5, cx + 14, cx + 27, cx + 30, cx + 29, cx - 29 };
            double[] by = { cy + 8, cy + 2, cy, cy - 6, cy - 6, cy, cy + 2, cy + 5, cy + 8, cy + 8 };
            Polygon(bx, by, 0.42f);
            for (int i = 0; i < 8; i++) Line(bx[i], by[i], bx[i + 1], by[i + 1], 0.9f);
            Rect(cx - 26, cy + 4, 53, 1, 0.95f); Rect(cx - 27, cy + 7, 55, 1, 0.2f);
            Polygon(new double[] { cx - 16, cx - 9, cx - 4, cx - 4 }, new double[] { cy, cy - 4, cy - 4, cy }, 0.04f);
            Polygon(new double[] { cx - 2, cx + 4, cx + 10, cx - 2 }, new double[] { cy - 4, cy - 4, cy, cy }, 0.04f);
            Rect(cx + 28, cy + 4, 3, 2, 1f);
            ink = Hot;
            Rect(cx - 30, cy + 3, 2, 3, 1f); Dot(cx - 32, cy + 4, 0.5f); Dot(cx - 34, cy + 4, 0.25f);
            ink = Silver;
            for (int w = -1; w <= 1; w += 2)
            {
                double wx = cx + w * 17.5, wy = cy + 8.5;
                for (int j = -5; j <= 5; j++) for (int i = -5; i <= 5; i++)
                {
                    double r = Math.Sqrt(i * i + j * j);
                    if (r <= 5.2) Set((int)(wx + i), (int)(wy + j), r > 4.1 ? 0.12f : r > 3 ? 0.9f : (Math.Sin(Math.Atan2(j, i) * 5 - turn) > 0.1 ? 0.75f : 0.1f));
                }
            }
            ink = Glow;
        }

        // First person through a lit tunnel: rounded arches rush at you, lamps on the ceiling.
        void Tunnel(Analyzer a, double t, float dt)
        {
            road += dt * (0.35 + a.Energy * 1.4);
            double vx = 128 + Math.Sin(t * 0.6) * 16, vy = 30 + Math.Cos(t * 0.45) * 3;
            const int rings = 9;
            for (int i = 0; i < rings; i++)
            {
                double z = (road + i / (double)rings) % 1.0, k = z * z * z;
                double hw = 7 + k * 190, hh = 3.5 + k * 62;
                double cx = 128 + (vx - 128) * (1 - k), cy = 32 + (vy - 32) * (1 - k);
                float v = (float)(0.08 + 0.85 * z) * (0.40f + 0.50f * a.Level[(i * 3) % 32] + 0.35f * Kick);
                double lx = 0, ly = 0;
                int steps = 26 + (int)(hw * 0.6), thick = 1 + (int)(k * 3);
                for (int d = 0; d < thick; d++)
                    for (int s = 0; s <= steps; s++)
                    {
                        // a wide, rounded arch with a flat floor
                        double ang = Math.PI * (1.0 + s / (double)steps), c = Math.Cos(ang), sn = Math.Sin(ang);
                        double px = cx + Math.Sign(c) * Math.Pow(Math.Abs(c), 0.55) * (hw + d), py = cy + hh * 0.55 + sn * Math.Pow(Math.Abs(sn), -0.25) * (hh * 1.5 + d);
                        if (sn > -0.02) py = cy + hh * 0.55;
                        if (s > 0) Line(lx, ly, px, py, v * (d == 0 ? 1f : 0.5f));
                        lx = px; ly = py;
                    }
                ink = Silver;
                double lamp = cy + hh * 0.55 - hh * 1.5;
                int lw = 1 + (int)(k * 13);
                Rect((int)(cx - lw), (int)lamp + 1, lw * 2 + 1, 1 + (int)(k * 2), (float)((0.35 + 0.65 * z) * (0.65 + 0.35 * Kick)));
                ink = Glow;
            }
            // floor: silver edges, lane dashes
            double floor = 32 + 0.55 * 65;
            ink = Silver;
            Line(vx - 5, vy + 2, 128 - 130, floor, 0.5f); Line(vx + 5, vy + 2, 128 + 130, floor, 0.5f);
            for (int i = 0; i < 6; i++)
            {
                double z = (road * 1.5 + i / 6.0) % 1.0, z2 = Math.Min(1, z + 0.08), k = z * z, k2 = z2 * z2;
                for (int d = 0; d <= (int)(k * 2); d++)
                    Line(vx + (128 - vx) * k + d, vy + 2 + (floor - vy - 2) * k, vx + (128 - vx) * k2 + d, vy + 2 + (floor - vy - 2) * k2, (float)(0.3 + 0.7 * z));
            }
            TunnelLife(vx, vy, floor, t);
            // tail lights of the car ahead
            ink = Hot;
            double far = 0.10 + 0.05 * Math.Sin(t * 0.5);
            int ty = (int)(vy + 2 + (floor - vy) * far), tx = (int)(vx + (128 - vx) * far);
            Rect(tx - 5, ty, 3, 2, a.Bass > 0.6f ? 1f : 0.65f); Rect(tx + 3, ty, 3, 2, a.Bass > 0.6f ? 1f : 0.65f);
            ink = Glow;
        }

        // The spectrum as a city: every band is a skyscraper whose lit floors follow the level,
        // mirrored in the water below.
        void EqCity(Analyzer a, double t, float dt)
        {
            const int horizon = 44;
            Stars(t, 20, 34, 0.7f);
            Moon(226, 10, 7, 0.95f);
            Searchlights(t, horizon);
            Airship(t);
            for (int b = 0; b < 32; b++)
            {
                int x = b * 8, height = 4 + Hash(b) % 5 + (int)(a.Level[b] * 32);
                Rect(x, horizon - height, 7, height, 0f);
                ink = Silver;
                Rect(x, horizon - height, 7, 1, 0.8f);
                ink = Glow;
                Rect(x, horizon - height, 1, height, 0.3f);
                Rect(x + 6, horizon - height, 1, height, 0.16f);
                for (int wy = horizon - 2; wy > horizon - height + 1; wy -= 2)
                    for (int wx = x + 2; wx < x + 6; wx += 2)
                    {
                        int h = Hash(b * 131 + (wx - x) * 17 + (horizon - wy) * 5);
                        Set(wx, wy, h % 4 == 0 ? 0.12f : 0.35f + 0.55f * (horizon - wy) / 38f);
                    }
                int peak = 4 + Hash(b) % 5 + (int)(a.Peak[b] * 32);
                ink = Hot;
                if (peak > height + 1) Rect(x + 2, horizon - peak - 1, 3, 1, 0.9f);
                else if (a.Level[b] > 0.5f && ((int)(t * 4) + b) % 2 == 0) Set(x + 3, horizon - height - 2, 1f);
                ink = Glow;
                // reflection with ripples
                for (int dy = 2; dy < H - horizon; dy++)
                {
                    if (dy > height) break;
                    int shift = (int)Math.Round(Math.Sin(t * 3 + dy * 0.9 + b * 0.4) * (0.4 + dy * 0.09));
                    if ((dy & 1) == 0) Rect(x + 1 + shift, horizon + dy, 5, 1, 0.30f * (1 - dy / 22f));
                }
            }
            ink = Silver;
            for (int dy = 2; dy < H - horizon; dy += 2)            // moonlight on the water
            {
                int half = 2 + (int)(2 * Math.Abs(Math.Sin(t * 2 + dy)));
                for (int i = -half; i <= half; i++) Dot(226 + i + (int)(Math.Sin(t * 2.4 + dy) * 1.5), horizon + dy, 0.5f);
            }
            Rect(0, horizon, W, 1, 0.65f);
            Ferry(t, horizon);
            ink = Glow;
        }

        // ---------- dolphins ----------
        static readonly double[] DolphinX = { 25, 20, 17, 12, 6, 1, -4, -7, -8, -14, -20, -27, -24, -28, -19, -9, 0, 0, -3, 4, 11, 17, 21 };
        static readonly double[] DolphinY = { 1, 0, -3, -6, -7.5, -7.5, -12, -12, -6, -3.5, -1.5, -6, 0, 5, 1.5, 3.5, 5, 8, 11, 8, 4.5, 3.5, 2.5 };
        static readonly double[] BellyX = { 23, 17, 10, 0, -9, -18, -9, 0, 11, 17 };
        static readonly double[] BellyY = { 1.5, 1.2, 1.5, 2.2, 2, 0.8, 3.5, 5, 4.5, 3.5 };

        void Shape(double[] sx, double[] sy, double x, double y, double angle, double scale, float v)
        {
            var px = new double[sx.Length];
            var py = new double[sx.Length];
            double c = Math.Cos(angle), s = Math.Sin(angle);
            for (int i = 0; i < px.Length; i++)
            {
                px[i] = x + (sx[i] * c - sy[i] * s) * scale;
                py[i] = y + (sx[i] * s + sy[i] * c) * scale;
            }
            Polygon(px, py, v);
        }

        void Dolphin(double x, double y, double angle, float v, double scale)
        {
            ink = Silver;
            Shape(DolphinX, DolphinY, x, y, angle, scale, v * 0.2f);
            Shape(BellyX, BellyY, x, y, angle, scale, v);                  // light belly
            double c = Math.Cos(angle), s = Math.Sin(angle);
            Line(x + (-6 * c + 5.5 * s) * scale, y + (-6 * s - 5.5 * c) * scale, x + (12 * c + 5 * s) * scale, y + (12 * s - 5 * c) * scale, v);   // wet back
            Set((int)(x + (15 * c + 1 * s) * scale), (int)(y + (15 * s - 1 * c) * scale), 0f);
            ink = Glow;
        }

        void Dolphins(Analyzer a, double t)
        {
            const int sea = 47;
            for (int y = 20; y < sea; y += 2) for (int x = (y / 2) % 2; x < W; x += 2) Set(x, y, 0.12f * (y - 20) / (sea - 20));
            Stars(t, 34, 46, 0.8f);
            Moon(214, 13, 10, 1f);
            ShootingStar((t % 13) / 0.9, 190, 4);
            Lighthouse(t, sea + 2);
            SailBoat(t, sea + 1);
            for (int d = 0; d < 3; d++)
            {
                double period = 4.4, phase = ((t + d * 1.47) % period) / period;
                if (phase > 0.68) continue;
                double k = phase / 0.68;
                double x0 = -24 + d * 66, span = 150;
                double x = x0 + k * span, height = 42 - d * 6 + a.Bass * 5;
                double y = 62 - Math.Sin(k * Math.PI) * height;
                double slope = Math.Atan2(-Math.Cos(k * Math.PI) * Math.PI * height, span);
                Dolphin(x, y, slope, 1f - d * 0.2f, 1.25 - d * 0.2);
                // splashes where the dolphin leaves and re-enters the water
                double since = k < 0.4 ? k - 0.08 : k - 0.80, sx = k < 0.4 ? x0 + 14 : x0 + span - 14;
                if (since >= 0 && since < 0.2)
                {
                    ink = Silver;
                    for (int i = -7; i <= 7; i++)
                        for (int n = 0; n < 2; n++)
                            Dot((int)(sx + i * (since * (34 + n * 22) + 0.6)), (int)(sea + 4 - since * (150 - Math.Abs(i) * 12 - n * 40) + since * since * 620), 0.95f - (float)since * 3);
                    ink = Glow;
                }
            }
            // four layers of waves, louder music = higher waves; the crests catch the moonlight
            for (int layer = 0; layer < 4; layer++)
                for (int x = 0; x < W; x++)
                {
                    double amp = 1 + Between(a.Level, x / 8.3) * (1.5 + layer * 0.8);
                    double wave = Math.Sin(x * (0.085 - layer * 0.012) + t * (1.2 + layer * 0.45) + layer * 2) + 0.4 * Math.Sin(x * 0.19 - t * 1.7 + layer);
                    int y = sea + 1 + layer * 4 + (int)Math.Round(wave * amp);
                    for (int j = y; j < H; j++) Set(x, j, j - y < 5 ? (0.14f + layer * 0.05f) * (1 - (j - y) / 5f) * (((x + j) & 1) == 0 ? 1 : 0.3f) : 0f);
                    Set(x, y, 0.35f + layer * 0.18f);
                    double shimmer = Math.Abs(x - 214 - Math.Sin(t * 2 + layer * 2) * 4);
                    if (wave < -0.95 || (shimmer < 7 + layer * 4 && ((x + layer + (int)(t * 6)) % 4) < 2)) { ink = Silver; Set(x, y, 0.8f); ink = Glow; }
                }
        }

        // ---------- warp ----------
        void NewStar(int i, float z)
        {
            starX[i] = (float)(random.NextDouble() * 2 - 1);
            starY[i] = (float)(random.NextDouble() * 2 - 1);
            starZ[i] = z;
        }

        void Warp(Analyzer a, float dt)
        {
            float speed = 0.10f + a.Energy * 0.5f + a.Bass * a.Bass * 0.9f;
            for (int i = 0; i < starZ.Length; i++)
            {
                starZ[i] -= dt * speed;
                if (starZ[i] <= 0.05f) { NewStar(i, 1f); continue; }
                double x = 128 + starX[i] / starZ[i] * 52, y = 32 + starY[i] / starZ[i] * 16;
                if (x < 0 || x >= W || y < 0 || y >= H) { NewStar(i, 1f); continue; }
                // the streak grows with the speed: silver head, coloured tail
                float back = starZ[i] + 0.01f + speed * 0.11f, v = Math.Min(1f, 1.25f - starZ[i]);
                double bx = 128 + starX[i] / back * 52, by = 32 + starY[i] / back * 16;
                ink = i % 9 == 0 ? Hot : Glow;
                Line(bx, by, x, y, v * 0.55f);
                ink = Silver;
                Line((bx + x * 3) / 4, (by + y * 3) / 4, x, y, v);
                if (starZ[i] < 0.28f) Dot((int)x, (int)y + 1, v);
            }
            PassingPlanet(now);
            // a soft glow in the distance that breathes with the bass
            double r0 = 4 + a.Bass * 10;
            for (int y = 18; y < 46; y++)
                for (int x = 96; x < 160; x++)
                {
                    double r = Math.Sqrt((x - 128) * (x - 128) / 5.0 + (y - 32) * (y - 32));
                    if (r < r0 && ((x + y) & 1) == 0) { ink = r < r0 * 0.35 ? Silver : Glow; Dot(x, y, (float)((1 - r / r0) * (0.35 + 0.6 * a.Bass))); }
                }
            ink = Glow;
        }

        // ---------- cover ----------
        // Shown when the player sends no picture: a record with a light reflex going round.
        void Record(double cx, double cy, double radius, double t, double beat)
        {
            byte before = ink;
            double label = radius * 0.36, hole = Math.Max(1.4, radius * 0.06);
            for (int y = (int)(cy - radius); y <= cy + radius; y++)
                for (int x = (int)(cx - radius); x <= cx + radius; x++)
                {
                    double px = x + 0.5 - cx, py = y + 0.5 - cy, r = Math.Sqrt(px * px + py * py);
                    if (r > radius) continue;
                    double ang = Math.Atan2(py, px);
                    if (r > radius - 1.2) { ink = Silver; Set(x, y, 0.75f); continue; }
                    if (r < hole) { Set(x, y, 0f); continue; }
                    if (r < label)
                    {
                        ink = Glow;                                         // the label turns
                        double turn = ang - t * 3.5;
                        bool mark = Math.Cos(turn) > 0.55 && r > label * 0.45 && r < label * 0.85;
                        if (mark) ink = Silver;
                        Set(x, y, r > label - 1 ? 0.95f : mark ? 0.95f : (float)(0.5 + beat * 0.3));
                        continue;
                    }
                    ink = Silver;                                           // grooves, light in two fans
                    double fan = Math.Pow(Math.Abs(Math.Cos(ang - 0.75 - 0.10 * Math.Sin(t * 3.5))), 9);
                    Set(x, y, (float)(((int)r % 2 == 0 ? 0.16 : 0.04) + fan * ((int)r % 2 == 0 ? 0.7 : 0.45)));
                }
            ink = before;
        }

        void CoverScene(Analyzer a, double t)
        {
            for (int b = 0; b < 21; b++)
            {
                int len = (int)(a.Level[b] * 84), peak = (int)(a.Peak[b] * 84), y = H - 3 - b * 3;
                for (int i = 0; i < len; i++)
                    if (i % 4 != 3) { ink = i > 70 ? Hot : Glow; Rect(90 - i, y, 1, 2, 0.3f + i / 120f); Rect(165 + i, y, 1, 2, 0.3f + i / 120f); }
                ink = Silver;
                if (peak > 2) { Rect(90 - peak, y, 2, 2, 0.9f); Rect(164 + peak, y, 2, 2, 0.9f); }
            }
            if (cover != null)
            {
                DrawCover(97, 1, 62);
                ink = Silver;
                RoundFrame(95, 0, 66, 64, 4, 0.4f + 0.6f * Kick);
            }
            else Record(128, 32, 31, t, a.Bass);
            ink = Glow;
        }
    }
}
