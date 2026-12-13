// The eagle of the PEAK films also switches the radio on and off: three start and three end animations.
using System;

namespace RetroDeck
{
    public partial class Oel
    {
        // Sitting, feet on (x, y), looking to the right.
        void EagleSits(double x, double y, double k, double t)
        {
            ink = Glow; Bone(x - 4 * k, y - 4 * k, x - 8 * k, y + 2.5 * k, 3.4 * k, 0.5f);               // tail
            Bone(x - 2.5 * k, y - 5 * k, x + 1.5 * k, y - 12 * k, 7.5 * k, 0.62f);
            ink = Silver; Bone(x - 5.5 * k, y - 3 * k, x - 1.5 * k, y - 13 * k, 3.6 * k, 0.6f);          // folded wing
            for (int f = 0; f < 4; f++) Line(x - (5 - f * 1.2) * k, y - (2 + f) * k, x - (2 - f * 0.8) * k, y - 11 * k, f % 2 == 0 ? 0.95f : 0.35f);
            double look = Math.Sin(t * 2.2) > 0.6 ? 1 : 0;
            ink = Silver; Ball(x + 2.5 * k, y - 16 * k, 3.5 * k, 1f);
            ink = Hot; Bone(x + 5.5 * k, y - 16 * k + look, x + 8 * k, y - 14.4 * k + look, 1.7 * k, 1f);
            ink = Silver; Set((int)(x + 4 * k), (int)(y - 17 * k), 0.02f);
            ink = Hot; Bone(x - 1 * k, y - 2 * k, x - 1 * k, y, 1.4, 0.9f); Bone(x + 2 * k, y - 2 * k, x + 2.5 * k, y, 1.4, 0.9f);
            ink = Glow;
        }

        // Wings spread, seen from behind, or from the front with a beak.
        void EagleWide(double ex, double ey, double k, double bank, double flap, bool front)
        {
            double c = Math.Cos(bank) * k, n = Math.Sin(bank) * k;
            for (int q = -1; q <= 1; q += 2)
            {
                Func<double, double, double> wx = (a, b) => ex + (a * q * c - b * n), wy = (a, b) => ey + (a * q * n + b * c);
                double u1 = -flap * 13, u2 = -flap * 30 - 2;
                ink = Glow; Polygon(new[] { wx(2, -2), wx(18, u1 - 2), wx(43, u2), wx(38, u2 + 5), wx(19, u1 + 7), wx(2, 5) }, new[] { wy(2, -2), wy(18, u1 - 2), wy(43, u2), wy(38, u2 + 5), wy(19, u1 + 7), wy(2, 5) }, 0.45f);
                ink = Silver; Bone(wx(2, -2), wy(2, -2), wx(18, u1 - 2), wy(18, u1 - 2), 2 * k, 0.95f); Bone(wx(18, u1 - 2), wy(18, u1 - 2), wx(43, u2), wy(43, u2), 1.6 * k, 0.95f);
                if (k < 0.3) continue;
                for (int f = 0; f < 5; f++) Bone(wx(36, u2 + 1), wy(36, u2 + 1), wx(45 - f * 2, u2 - 3 + f * 2.6), wy(45 - f * 2, u2 - 3 + f * 2.6), 0.8 * k, 0.9f);
                for (int f = 0; f < 6; f++) Bone(wx(5 + f * 5, u1 * f / 4.0), wy(5 + f * 5, u1 * f / 4.0), wx(4 + f * 5, u1 * f / 4.0 + 6), wy(4 + f * 5, u1 * f / 4.0 + 6), 0.6 * k, 0.25f);
            }
            double lean = Math.Sin(bank) * 12 * k;
            ink = Silver; Polygon(new[] { ex - 2 * k, ex + 2 * k, ex + 7 * k - lean, ex - 7 * k - lean }, new[] { ey + 4 * k, ey + 4 * k, ey + 14 * k, ey + 14 * k }, front ? 0.35f : 0.7f);
            ink = Glow; Bone(ex, ey - 3 * k, ex - lean / 3, ey + 7 * k, 6 * k, 0.7f);
            ink = Silver; Ball(ex + lean / 4, ey - 5 * k, Math.Max(0.8, 3 * k), 1f);
            if (front && k > 0.4)
            {
                ink = Hot; Polygon(new[] { ex - 1.2 * k, ex + 1.2 * k, ex }, new[] { ey - 5 * k, ey - 5 * k, ey - 1.4 * k }, 1f);
                ink = Silver; Ball(ex - 1.7 * k, ey - 6 * k, Math.Max(0.5, 0.5 * k), 0.02f); Ball(ex + 1.7 * k, ey - 6 * k, Math.Max(0.5, 0.5 * k), 0.02f);
            }
            ink = Glow;
        }

        // One feather, the quill at (x, y), turned by an angle.
        void Feather(double x, double y, double angle, double size, float v)
        {
            double c = Math.Cos(angle), n = Math.Sin(angle);
            for (double u = 0; u <= 1; u += 0.5 / size)
            {
                double bow = Math.Sin(u * 2.4) * size * 0.10, wide = u < 0.18 ? 0 : Math.Sin(Math.Pow((u - 0.18) / 0.82, 0.75) * Math.PI) * size * 0.115 + 0.4;
                for (double w = -wide; w <= wide * 0.75; w += 0.5)
                {
                    double a = u * size - Math.Abs(w) * 0.5, b = w + bow;
                    bool gap = (int)(u * size * 0.8 + Math.Abs(w) * 0.6 + 50) % 5 == 0 && Math.Abs(w) > wide * 0.4;
                    if (gap) continue;
                    ink = u > 0.68 || w > 0 ? Silver : Glow;
                    Set((int)Math.Round(x + a * c - b * n), (int)Math.Round(y + a * n + b * c), v * (w > 0 ? 0.85f : 0.6f));
                }
                ink = Silver; Set((int)Math.Round(x + u * size * c - bow * n), (int)Math.Round(y + u * size * n + bow * c), v);
            }
            ink = Glow;
        }

        void LogoRight(double t, double from)
        {
            double show = Ease((t - from) / 0.45);
            if (show <= 0) return;
            Dim(Logo(), 142, 5, 2, show);
            Chrome(Logo(), 142, 5, show, 112 + (t - from - 0.25) * 210, 0, W);
            var sub = Pixel("DIGITAL RECEIVER");
            float v = (float)(0.8 * Ease((t - from - 0.6) / 0.35));
            if (v > 0.25) { Dim(sub, 196 - sub.W / 2, 53, 1, v); ink = Glow; Blit(sub, 196 - sub.W / 2, 53, v, 0, W); }
        }

        // ================= on =================
        // It glides in, brakes with its wings and sits down on the summit.
        void EagleLanding(double t)
        {
            const double down = 1.55;
            int top = massif.Top[74] + 7;
            double day = Ease(t / 0.6);
            Dusk(64, 0, day); Stars(t, 22, 40, (float)(0.7 * day));
            Rays(32, 20, 12, t, (float)(0.5 * day)); SunDisc(32, 20, 11, (float)(0.95 * day), Hot);
            Place(massif, 0, 13, day, 99, 1);
            double k = Ease(t / down), land = Math.Max(0, t - down);
            if (t < down)
            {
                double near = 1.7 - 0.75 * k, x = -46 + k * 119, y = 30 - Math.Sin(k * Math.PI) * 14 * (1 - k) + (top - 3 - 30) * k * k + Math.Sin(k * Math.PI) * 7;
                double flap = t < 0.75 ? 0.12 + 0.1 * Math.Sin(t * 5) : Math.Sin((t - 0.75) * 15) * 0.55 + 0.45;      // gliding, then hard beats
                EagleSide(x, y, near, flap, t > 0.9);
            }
            else
            {
                if (land < 0.22) EagleSide(73, top - 3, 0.95, 0.9 - land * 1.5, true); else EagleSits(74, top + 6, 1.0, t);
                Burst(74, top + 6, land / 0.8, 20, 60, 3);
                double ring = land / 0.8;
                ink = Hot; if (ring < 1) for (int i = 0; i < 120; i++) { double an = i / 120.0 * Math.PI * 2; Dot((int)(74 + Math.Cos(an) * ring * 70), (int)(top + 2 + Math.Sin(an) * ring * 36), (float)(0.8 * (1 - ring))); }
            }
            LogoRight(t, 1.75);
        }

        // Two eyes open in the dark; its cry draws the name.
        void EagleCry(double t)
        {
            double light = Ease((t - 0.55) / 0.5), cry = Math.Sin(Part(t, 1.15, 1.1) * Math.PI), cx = 50, cy = 29 - cry * 3;
            if (light > 0)
            {
                Dusk(64, 0, 0.9 * light); Place(middle, 60, 8, 0.45 * light, 99, 1);
                EagleHeadAt(cx, cy, cry, t, false);
                Veil(light);
            }
            if (light < 1)
            {
                double open = Ease((t - 0.12) / 0.2) * (t > 0.42 && t < 0.5 ? 0.2 : 1);          // one blink
                for (int y = -5; y <= 5; y++) for (int x = -5; x <= 5; x++) if (x * x + y * y < 20 && Math.Abs(y) <= open * 4.6) { bool pupil = x > -2 && x < 4 && y * y + (x - 1) * (x - 1) < 5; ink = Hot; Set((int)cx + 6 + x, (int)cy - 4 + y, pupil ? 0.02f : 1f); }
            }
            double front = (t - 1.25) * 190;                          // rings of sound, the name behind the first one
            if (front > 0)
            {
                double mx = cx + 40, my = cy + 6;
                var logo = Logo();
                int edge_ = (int)Math.Min(W, mx + front);
                if (edge_ > 142) { Dim(logo, 142, 5, 2, 1, edge_); Chrome(logo, 142, 5, 1, edge_ < W ? edge_ : 112 + (t - 2.2) * 210, 0, edge_); }
                ink = Silver;
                for (int r = 0; r < 5; r++)
                {
                    double far = front - r * 17; if (far < 6 || far > 190 || t - r * 0.09 > 2.4) continue;
                    for (int i = -70; i <= 70; i++) Dot((int)(mx + Math.Cos(i * 0.011) * far), (int)(my + Math.Sin(i * 0.011) * far), (float)(0.85 * (1 - r * 0.17) * (1 - far / 220)));
                }
                var sub = Pixel("DIGITAL RECEIVER"); ink = Glow; if (t > 2.45) Blit(sub, 196 - sub.W / 2, 53, (float)(0.8 * Ease((t - 2.3) / 0.4)), 0, W);
            }
            ink = Glow;
        }

        // Out of the rising sun straight at us, over our heads, and one feather stays behind.
        void EagleWings(double t)
        {
            double up = Ease(t / 1.1), gone = Ease((t - 1.75) / 0.5);
            Dusk(64, 0, up);
            double sy = 72 - up * 42;
            Rays(128, sy, 27, t, (float)(0.6 * up * (1 - 0.5 * gone))); SunDisc(128, sy, 26, (float)(0.95 - 0.72 * gone), Hot);
            Place(range, 0, 30, 0.7 * Ease(t / 0.4), 99, 1);
            CloudSea(t, 57);
            double near = Part(t, 0.25, 1.55);
            if (t > 0.25 && t < 2.1)
            {
                double k = 0.10 + 0.55 * near + 3.6 * Math.Pow(near, 5), y = 40 - near * 8 - Math.Pow(Math.Max(0, t - 1.65) / 0.45, 1.5) * 110;
                EagleWide(128 + Math.Sin(t * 3) * 5 * (1 - near), y, k, Math.Sin(t * 2.4) * 0.16 * (1 - near), Math.Sin(t * 7.5) * 0.5, true);
            }
            double show = Ease((t - 2.05) / 0.35);
            if (show > 0.2)
            {
                int x = (W - Logo().W) / 2;
                Dim(Logo(), x, 6, 2, show); Chrome(Logo(), x, 6, show, x - 20 + (t - 2.2) * 190, 0, W);
                double f = t - 1.9, sway = Math.Sin(f * 4.2);
                Feather(206 + sway * 12, 6 + f * 24, 0.6 + Math.Cos(f * 4.2) * 0.7, 22, 1f);
                var sub = Pixel("DIGITAL RECEIVER"); float v = (float)(0.85 * Ease((t - 2.4) / 0.4)); if (v > 0.25) { Dim(sub, 128 - sub.W / 2, 53, 1, v); ink = Glow; Blit(sub, 128 - sub.W / 2, 53, v, 0, W); }
            }
            ink = Glow;
        }

        // ================= off =================
        void Goodbye(double t, double from, double till, int cx, int cy, int room)
        {
            double say = Math.Min(Ease((t - from) / 0.45), 1 - Ease((t - till) / 0.35));
            if (say < 0.2) return;
            var m = FarewellText(room);
            int x = cx - m.W / 2, y = cy - m.H / 2;
            Dim(m, x, y, 2, say); Chrome(m, x, y, say, x - 20 + (t - from - 0.3) * 170, 0, W);
        }

        // Away into the last light.
        void EagleLeaves(double t)
        {
            double down = Ease(t / 2.7), night = Ease((t - 1.2) / 1.4);
            Dusk(60, 0, 1 - 0.75 * night); Stars(t, 46, (int)(night * 70), 0.9f);
            double sx = 78, sy = 26 + down * 42;
            Rays(sx, sy, 22, t, (float)(0.55 * (1 - night))); SunDisc(sx, sy, 21, 1f, Hot);
            Place(range, 0, 26, 0.9 - 0.45 * night, 99, 1);
            double away = Part(t, 0, 2.7), k = 0.06 + 1.45 * Math.Pow(1 - away, 2.2), x = 150 - Ease(away) * 70, y = 42 - Math.Sin(away * Math.PI * 0.6) * 22;
            if (t < 2.9) EagleWide(x, y, k, -0.35 * Math.Sin(away * Math.PI), t < 0.9 ? Math.Sin(t * 9) * 0.5 : t < 1.7 ? 0.1 : Math.Sin(t * 8) * 0.4, false);
            Goodbye(t, 1.45, 2.95, 190, 24, 120);
            Veil(1 - Ease((t - 2.9) / 0.5));
        }

        // The whole evening in its eye; then the lid comes down.
        void EagleEye(double t)
        {
            const double cx = 66, cy = 32;
            double shut = t < 1.0 ? 0 : t < 1.22 ? Math.Sin((t - 1.0) / 0.22 * Math.PI) : Ease((t - 2.55) / 0.45), wake = Ease(t / 0.35);
            double pupil = 15 - 3.5 * Ease((t - 0.2) / 0.5) + Math.Sin(t * 3) * 0.4;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    double dx = x - cx, dy = y - cy, r = Math.Sqrt(dx * dx + dy * dy), an = Math.Atan2(dy, dx);
                    double lid = 27 * (1 - shut * 1.02), upper = -lid * Math.Sqrt(Math.Max(0, 1 - dx * dx / 1150)) + Math.Max(0, 6 + dx * 0.16) * (1 - shut), lower = lid * 0.92 * Math.Sqrt(Math.Max(0, 1 - dx * dx / 1150));
                    bool open = Math.Abs(dx) < 33.5 && dy > upper && dy < lower && shut < 0.97;
                    if (open && r < 27)
                    {
                        if (r < pupil)                                // what it sees: the summit and the last sun
                        {
                            double px = dx / pupil, ridge = 3 + Math.Abs(px + 0.15) * 13 - 4 + Rough(x * 0.3, 12) * 3, sun = Math.Sqrt((dx - 5) * (dx - 5) + (dy + 1 - t * 1.6) * (dy + 1 - t * 1.6));
                            if (dy > ridge) { ink = px < -0.15 ? Silver : Glow; Set(x, y, (float)(px < -0.15 ? 0.6 : 0.28)); }
                            else if (sun < 4) { ink = Hot; Set(x, y, 1f); }
                            else { ink = Glow; Set(x, y, (float)(0.05 + 0.22 * Math.Max(0, (dy + pupil) / pupil / 2))); }
                        }
                        else
                        {
                            double fibre = 0.5 + 0.5 * Math.Sin(an * 37 + Math.Sin(r * 0.5) * 2), v = (0.45 + 0.5 * fibre) * (1 - Math.Max(0, r - 22) / 7);
                            ink = Hot; Set(x, y, (float)(r < pupil + 1.3 ? 0.25 : v));
                        }
                        double gx = dx + 8, gy = dy + 9;
                        if (gx * gx / 12 + gy * gy / 5 < 1) { ink = Silver; Set(x, y, 1f); }
                    }
                    else                                              // feathers around it
                    {
                        double row = r * 0.42 - Math.Sin(an * 3) * 0.6, tuft = Math.Sin(an * (9 + Math.Floor(row) * 2.2) + Math.Floor(row) * 1.7 + Math.Sin(t) * 0.2), part = row - Math.Floor(row);
                        double v = (0.16 + 0.42 * Math.Max(0, 1 - part - 0.35 * tuft)) * Math.Max(0, 1 - Math.Max(0, r - 34) / 84);
                        if (!open && r < 30) v = 0.14 + 0.22 * (0.5 + 0.5 * Math.Sin(dy * 1.3 + dx * 0.05)) * (1 - r / 60);
                        if (Math.Abs(dx) < 34 && (Math.Abs(dy - upper) < 1.6 || (Math.Abs(dy - lower) < 1.0))) v = dy < (upper + lower) / 2 ? 0.95 : 0.6;
                        ink = v > 0.34 ? Silver : Glow; Set(x, y, (float)v);
                    }
                }
            ink = Silver; for (int i = 0; i < 4; i++) Bone(cx - 30, cy - 27 + i + shut * 4, cx + 36, cy - 19 + i + shut * 4, 2, i < 3 ? 0.10f : 0.8f);           // the stern brow
            Veil(wake);
            Goodbye(t, 1.25, 3.0, 186, 32, 126);
            Veil(1 - Ease((t - 2.95) / 0.4));
            ink = Glow;
        }

        // It crosses the moon and loses a feather. Where that comes to rest, the light goes out.
        void EagleFeather(double t)
        {
            const double rest = 2.75;
            Stars(t, 44, 70, 0.9f);
            ink = Silver;
            for (int y = 0; y < 50; y++) for (int x = 34; x < 92; x++)
            {
                double dx = x - 62, dy = y - 25, r = Math.Sqrt(dx * dx + dy * dy);
                if (r > 21) { if (r < 27 && ((x + y) & 1) == 0) Dot(x, y, (float)(0.35 * (1 - (r - 21) / 6))); continue; }
                Set(x, y, (float)(Rough(x * 0.08 + 3, 41) + Rough(y * 0.10 + x * 0.02, 42) > 1.05 ? 0.42 : 0.72));
            }
            Place(range, 0, 24, 0.55, 99, 1);
            Func<double, double> snow = x => 56 - Math.Sin(x * 0.018 + 0.6) * 3 + Math.Sin(x * 0.06) * 0.8;
            for (int x = 0; x < W; x++) for (int y = (int)snow(x); y < H; y++) { double d = y - snow(x); ink = d < 4 ? Silver : Glow; Set(x, y, (float)Math.Max(0.06, (d < 1 ? 0.9 : 0.62) - d * 0.07)); }
            Pine(14, 60, 20, 0.6f); Pine(242, 58, 24, 0.6f); Pine(228, 58, 14, 0.5f);
            if (t < 1.35) EagleSide(-34 + t * 235, 24 - t * 7, 1.25, Math.Sin(t * 10 + 0.5) * 0.8 + 0.1, false);
            double f = t - 0.42, fx = 66, fy;
            if (f > 0)
            {
                double p = Math.Min(1, f / (rest - 0.42)), sway = Math.Sin(p * Math.PI * 3.5) * 22 * (1 - p * 0.55);
                fx = 74 + sway + p * 10; fy = 24 + p * (snow(fx) - 26);
                double lie = Ease((p - 0.88) / 0.12);
                Feather(fx - 9, fy, (Math.Cos(p * Math.PI * 3.5) * 0.75 + 0.15) * (1 - lie), 25, 1f);
            }
            Goodbye(t, 1.3, 2.95, 178, 24, 120);
            double dark = t - rest;
            if (dark > 0)                                             // the dark spreads from the feather
            {
                Burst(84, 54, dark / 0.5, 7, 14, 5);
                double r0 = dark * 420;
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    double r = Math.Sqrt((x - 84) * (x - 84) + (y - 54) * (y - 54) * 2.2);
                    if (r < r0) draw[y * W + x] *= (float)Math.Max(0, 1 - (r0 - r) / 50); else if (r < r0 + 3) { ink = Silver; Dot(x, y, 0.5f); }
                }
                Feather(75, snow(84) - 2, 0, 25, (float)(1 - Ease((dark - 0.35) / 0.35)));
            }
            ink = Glow;
        }
    }
}
