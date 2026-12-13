// The stories of the PEAK films, shot by shot: a climb to the top, a run down the mountain, the flight
// of an eagle and a night drive over the pass. Projector, mountains and actors are in Films.cs.
using System;

namespace RetroDeck
{
    public partial class Oel
    {
        // ================= To the top =================
        Shot[] ToTheTop()
        {
            return new[] {
                new Shot(5.6, s => { Approach(s, 0.75, 1); FilmTitle(1, s); }),
                new Shot(4.6, TentShot), new Shot(5.4, StormShot), new Shot(7.0, IceShot),
                new Shot(4.2, LedgeShot), new Shot(5.2, RidgeShot), new Shot(7.0, FlagShot),
                new Shot(8.5, s => { Around(s, true, 0.35); FilmEnd(s - 3.4, 138, 10); }) };
        }

        // Low over the valleys, towards the summit.
        void Approach(double s, double angle, double day)
        {
            Far(angle + s * 0.03, 236 - s * 13);
            Heaven(s, angle + Math.PI - 0.17, 0.06 + s * 0.006, 0.9, 0.5f);
            Land(s, day, 56, 0);
        }

        // The whole mountain on the right, room for the title on the left.
        void Far(double angle, double far)
        {
            Circle(angle, far, Summit - far * 0.165, 36);
            camYaw -= 0.42;
        }

        // Round the summit and away from it, the flag on top.
        void Around(double s, bool man, double from)
        {
            double far = 24 + Ease(s / 8) * 50;
            Circle(from + s * 0.16, far, Summit + 1 + far * 0.05, 27);
            camYaw += 0.42 * Ease((s - 1.8) / 2.2);                 // makes room for the name
            Heaven(s, from + Math.PI + 0.95, 0.05, 0.95, 0.35f);
            Land(s, 1, 50, 94);
            SummitFlag(s, man);
        }

        void TentShot(double s)
        {
            Stars(s, 34, 60, 0.9f);
            ShootingStar((s - 1.2) / 0.9, 236, 4);
            Place(middle, 46 - (int)(s * 1.5), -2, 0.62, 99, 1);
            for (int x = 0; x < W; x++)
            {
                int top = 53 + (int)Math.Round(Math.Sin(x * 0.03 + 1) * 1.8 + Math.Sin(x * 0.11) * 0.7);
                for (int y = top; y < H; y++) { double lit = Math.Max(0, 1 - Math.Abs(x - 62) / 80.0); ink = lit * 16 > Bayer[(y & 3) * 4 + (x & 3)] ? Glow : Silver; Set(x, y, (float)(y == top ? 0.55 + 0.4 * lit : ((x + y) & 1) == 0 ? 0.16 + 0.4 * lit : 0.08 + 0.2 * lit)); }
            }
            // the tent glows from inside; somebody packs up in there
            double lamp = 0.62 + 0.10 * Math.Sin(s * 9) * Math.Sin(s * 5.3);
            ink = Glow;
            Polygon(new double[] { 28, 60, 94, 88, 34 }, new double[] { 54, 23, 54, 56, 56 }, (float)lamp);
            for (int y = 25; y < 55; y++) for (int x = 30; x < 93; x++) if (draw[y * W + x] == (float)lamp) Set(x, y, (float)(lamp * (0.55 + 0.75 * Math.Max(0, 1 - Math.Sqrt((x - 60) * (x - 60) + (y - 44) * (y - 44)) / 26))));
            if (s < 1.5) { ink = Glow; double lean = Math.Sin(s * 4) * 2; Bone(64 + lean, 54, 65 + lean, 45, 6, 0.10f); Ball(66 + lean, 40, 3, 0.10f); Bone(65 + lean, 45, 73, 42 + Math.Sin(s * 8) * 2, 2, 0.10f); }
            ink = Silver;
            Line(60, 22, 28, 54, 0.95f); Line(60, 22, 94, 54, 0.7f); Line(60, 22, 62, 55, 0.35f); Line(60, 22, 16, 54, 0.25f); Line(60, 22, 106, 54, 0.25f);
            ink = Hot; for (int i = 0; i < 7; i++) Rect(61 + i, 17 + (int)Math.Round(Math.Sin(i * 0.9 - s * 8) * 0.7), 1, 3, 0.95f);
            ink = Silver; Rect(60, 16, 1, 7, 0.9f);
            if (s > 1.4)                                              // out into the night with a head lamp
            {
                double x = 82 + (s - 1.4) * 33;
                HeadLamp(x + 5, 35, 0.12, 56);
                Walker(x, 55, 0.92, (s - 1.4) * 7.5, 0.10, 0, 0, 0, 0);
            }
            Pine(8, 58, 21, 0.75f); Pine(244, 59, 27, 0.75f); Pine(228, 58, 17, 0.6f);
            Blizzard(s, 26, 9, 9, 0.7f);
        }

        void HeadLamp(double x, double y, double lean, int reach)
        {
            ink = Silver;
            for (int i = 2; i < reach; i++)
                for (int j = (int)(-i * 0.22); j <= i * 0.22; j++)
                {
                    int px = (int)x + i, py = (int)(y + i * lean) + j;
                    if (((px + py) & 1) == 0) Dot(px, py, (float)(0.55 * (1 - i / (double)reach)));
                }
            ink = Glow;
        }

        // Step by step against the storm, two people on one rope.
        void StormShot(double s)
        {
            double shake = Math.Sin(s * 23) * 0.4, way = s * 17;
            Dusk(60, 0, 0.5);
            Place(middle, (int)(34 - s * 5), 10, 0.45, 99, 1);
            Func<double, double> slope = x => 50 - (x - 128) * 0.24 + Math.Sin((x + way) * 0.11) * 1.1 + Math.Sin((x + way) * 0.037) * 1.6 + shake;
            for (int x = 0; x < W; x++)
            {
                int top = (int)Math.Round(slope(x));
                for (int y = Math.Max(0, top); y < H; y++)
                {
                    double v = Math.Max(0.08, 0.62 - (y - top) * 0.035) * (0.65 + 0.6 * Rough((x + way) * 0.09 + (y - top) * 0.2, 6));
                    ink = v > 0.34 ? Silver : Glow; Set(x, y, (float)(y == top ? 0.95 : ((x + y + (int)way) & 1) == 0 ? v : v * 0.55));
                }
            }
            for (int i = 0; i < 16; i++)                              // the track they leave behind
            {
                double x = 141 - Fraction(way / 11) * 11 - i * 11;
                ink = Glow; if (x < 141) Bone(x, slope(x) + 1.5, x + 3, slope(x) + 1.5, 2, 0.10f);
            }
            double p = s * 5.6;
            ink = Silver;                                             // the rope sags between them
            for (int i = 0; i <= 50; i++) { double k = i / 50.0; Dot((int)(72 + 70 * k), (int)(slope(72) - 12 + (slope(142) - slope(72)) * k + Math.Sin(k * Math.PI) * (5 + Math.Sin(p))), 0.8f); }
            HeadLamp(150, slope(142) - 25, -0.10, 70);
            Walker(142, slope(142) + 1, 1.12, p, 0.42, 0, 0, 0, -0.24);
            Walker(70, slope(70) + 1, 0.98, p + 1.3, 0.40, 0, 0, 0, -0.24);
            Blizzard(s, 150, 190, 34, 0.9f); Blizzard(s * 1.3 + 4, 34, 260, 50, 1f);
            for (int b = 0; b < 3; b++)                               // gusts of drifting snow
            {
                double x0 = W + 60 - Fraction(s * 0.55 + b / 3.0) * 420;
                ink = Silver;
                for (int i = 0; i < 90; i++) for (int j = 0; j < 3; j++) { int x = (int)x0 + i; if (((x + j) & 1) == 0) Dot(x, (int)(slope(x) - 3 - b * 7 - j * 2 + Math.Sin(i * 0.1 + s * 5) * 2), (float)(0.5 * Math.Sin(i / 90.0 * Math.PI))); }
            }
        }

        // A wall of ice. One blow after the other, then the axe breaks out.
        void IceShot(double s)
        {
            double fall = s < 3.5 ? 0 : s < 4.15 ? Math.Pow((s - 3.5) / 0.65, 2) * 46 : 46 - Ease((s - 5.0) / 2.2) * 24;
            double climbed = Math.Min(s, 3.5) * 13 - fall, swing = s > 3.5 ? Math.Sin((s - 3.5) * 2.6) * Math.Exp(-(s - 3.5) * 0.55) * 24 : 0;
            double jolt = s > 4.15 && s < 4.5 ? Math.Sin(s * 80) * 2.5 * (4.5 - s) / 0.35 : 0;
            Dusk(64, 0, 0.75);
            Place(range, 0, 26 + (int)(climbed * 0.10), 0.8, 99, 1);
            CloudSea(s, 57 + (int)(climbed * 0.08));
            Func<double, double> edge = y => 150 - (Rough((y - climbed) * 0.045 + 40, 14) - 0.5) * 18 - (Rough((y - climbed) * 0.2 + 90, 4) - 0.5) * 5;
            for (int y = 0; y < H; y++)
            {
                int from = (int)edge(y);
                for (int x = from; x < W; x++)
                {
                    double own = y - climbed, v = 0.12 + 0.62 * Math.Pow(Rough(x * 0.13 + Math.Sin(own * 0.05) * 2, 9), 1.6) + 0.35 * (Rough(x * 0.4 + own * 0.03, 21) - 0.5);
                    v *= 1 - (x - from) / 190.0;
                    if (Math.Abs(Rough(x * 0.05 + 7, 31) * 60 - Fraction(own / 60) * 60 + 8) < 1) v *= 0.3;
                    ink = v > 0.40 ? Silver : Glow;
                    Set(x, y, (float)Math.Max(0.03, x == from ? 0.95 : x == from + 1 ? 0.7 : v));
                }
            }
            for (int n = 0; n < 9; n++)                               // icicles under the bulges
            {
                double own = n * 19 + climbed, y0 = Fraction(own / 171) * 171 - 30; int x0 = (int)edge(y0 + 3) + 5 + n % 3 * 9;
                ink = Silver; for (int j = 0; j < 7 + n % 4 * 2; j++) { Set(x0, (int)y0 + j, 0.95f - j * 0.05f); if (j < 4) Set(x0 + 1, (int)y0 + j, 0.6f); }
            }
            double blow = s * 2.05, beat = Fraction(blow);
            bool loose = s > 3.5 && s < 5.0;
            double hang = swing < 0 ? swing * 0.3 : swing, x1 = 127 - Math.Abs(hang) + jolt, y1 = 40 + jolt + (loose ? 3 : Math.Sin(blow * Math.PI * 2) * 1.2);
            ink = Silver; for (int y = 0; y < y1 - 8; y++) Dot((int)(x1 + 4 + (136 - x1) * Math.Pow(1 - y / (y1 - 8), 2)), y, 0.85f);      // the rope from above
            double wall = edge(30), reach = beat < 0.55 ? Ease(beat / 0.55) : 1, left = (int)blow % 2 == 0 ? reach : 0, right = 1 - left;
            IceClimber(x1, y1, 1.15, loose ? -1 : left, right, wall, edge(y1 + 13), s);
            if (!loose && beat > 0.5) { Burst(wall, 18, (beat - 0.5) * 2, 13, 16, (int)blow); ink = Silver; if (beat < 0.6) Glare(wall, 18, 6, 0.9f); }
            if (s > 3.5 && s < 4.6) for (int i = 0; i < 26; i++)      // broken ice tumbles down with him
            { int h = Hash(i * 7); double k = (s - 3.5) * (0.8 + h % 5 * 0.15); ink = i % 3 == 0 ? Glow : Silver; Rect((int)(wall - 2 - h % 46 * k), (int)(14 + h % 20 + k * k * 52), 1 + h % 2, 1 + h % 2, 0.95f); }
            Blizzard(s, 20, 14, loose ? -60 : 22, 0.6f);
        }

        void IceClimber(double x, double y, double size, double left, double right, double wall, double foot, double s)
        {
            double sx = x + 1.5 * size, sy = y - 9 * size;
            bool loose = left < 0;
            for (int q = 0; q < 2; q++)
            {
                double high = q == 0 ? left : right, hx, hy;
                if (loose) { hx = sx + 8 * Math.Cos(s * 9 + q * 2.4); hy = sy - 5 + 6 * Math.Sin(s * 11 + q * 1.7); }
                else { hx = wall - 5 - (1 - high) * 1; hy = sy - 2 - high * 10; if (high > 0 && high < 1) hx -= Math.Sin(high * Math.PI) * 8; }
                double kx = x + (loose ? 4 + 3 * Math.Sin(s * 8 + q * 3) : 8) * size, ky = y + (q == 0 ? 1 : 4) * size, fx = loose ? x + (q == 0 ? 3 : 8) : foot - 1, fy = y + (q == 0 ? 8 : 12) * size;
                float v = q == 0 ? 0.40f : 0.95f;
                ink = Silver; Bone(x, y, kx, ky, 3 * size, v * 0.7f); Bone(kx, ky, fx, fy, 2.6 * size, v * 0.7f); Bone(fx - 1, fy, fx + 1.5, fy - 0.5, 2 * size, v);
                if (q == 1)
                {
                    ink = Glow; Bone(sx - 4 * size, sy + size, x - 3.6 * size, y - 2 * size, 5 * size, 0.6f);
                    ink = Hot; Bone(sx, sy, x, y, 5.4 * size, 0.9f);
                    ink = Silver; Ball(sx + 1.2, sy - 4.4 * size, 3.1 * size, 1f); Bone(sx + 2, sy - 4.2 * size, sx + 4 * size, sy - 4.6 * size, 1.6 * size, 0.04f);
                }
                double ex = (sx + hx) / 2 - 1, ey = (sy + hy) / 2 + 3;
                ink = Hot; Bone(sx, sy, ex, ey, 2.4 * size, v); Bone(ex, ey, hx, hy, 2.2 * size, v);
                ink = Silver; Bone(hx, hy, hx, hy, 2.4, v);            // the ice axe
                Line(hx - 1, hy + 5, hx + 2, hy - 5, v); Line(hx + 2, hy - 5, hx + 6, hy - 4, v); Dot((int)hx + 7, (int)hy - 3, v);
            }
            ink = Glow;
        }

        // Two gloves come over the edge, then the face with the summit in its goggles.
        void LedgeShot(double s)
        {
            Dusk(50, 0, 1);
            Rays(196, 26, 15, s, 0.6f);
            SunDisc(196, 26, 14, 0.95f, Hot);
            Place(range, 0, 18, 0.7, 99, 1);
            double rise = Ease((s - 1.5) / 0.9), slip = s > 0.95 && s < 1.15 ? 2 : 0;
            if (rise > 0) Face(120, 86 - rise * 52, s, (s - 2.4) / 1.1, false);
            for (int x = 0; x < W; x++)
            {
                int top = 48 + (int)Math.Round(Math.Sin(x * 0.045) * 1.5 + Rough(x * 0.15, 5) * 3);
                for (int y = top; y < H; y++) { double v = 0.95 - (y - top) * 0.07 - 0.35 * Rough(x * 0.12 + y * 0.3, 15); ink = y < top + 7 ? Silver : Glow; Set(x, y, (float)Math.Max(0.06, v)); }
            }
            Glove(62, 49 + (1 - Ease((s - 0.35) / 0.22)) * 24 + slip, false, s);
            Glove(176, 49 + (1 - Ease((s - 0.95) / 0.22)) * 24, true, s);
            Burst(62, 47, (s - 0.5) / 0.7, 15, 30, 3); Burst(178, 47, (s - 1.1) / 0.7, 15, 30, 4);
            Blizzard(s, 24, 30, 12, 0.7f);
        }

        void Glove(double x, double y, bool axe, double s)
        {
            if (y > 70) return;
            if (axe) { ink = Silver; Bone(x - 20, y - 17, x + 15, y + 4, 2, 0.9f); Bone(x - 20, y - 17, x - 30, y - 5, 2, 1f); Bone(x - 20, y - 17, x - 13, y - 21, 3, 0.8f); }
            ink = Hot;
            for (int f = 0; f < 4; f++) { Bone(x - 12 + f * 7.5, y - 5, x - 12 + f * 7.5, y + 5 - f % 3, 6.4, 0.85f); ink = Silver; Set((int)(x - 14 + f * 7.5), (int)y - 7, 1f); Rect((int)(x - 9 + f * 7.5), (int)y - 5, 1, 9, 0.08f); ink = Hot; }
            Bone(x + 17, y + 3, x + 14, y - 3, 5.5, 0.7f);
            Bone(x - 10, y - 6, x + 11, y - 6, 3, 1f);
            ink = Glow;
        }

        // The last metres along the crest, small in front of a huge sun.
        void RidgeShot(double s)
        {
            Dusk(64, 0, 1);
            double sy = 33 - s * 1.2;
            Rays(172, sy, 27, s, 0.55f);
            SunDisc(172, sy, 26 + Kick, 0.9f, Hot);
            CloudSea(s, 54);
            Func<double, double> crest = x => x < 172 ? 60 - Math.Pow(Math.Max(0, x) / 172, 1.5) * 24 + (Rough(x * 0.09, 33) - 0.5) * 5 * Math.Min(1, (172 - x) / 20) : 36 + (x - 172) * 0.62 + (Rough(x * 0.12, 34) - 0.5) * 7 * Math.Min(1, (x - 172) / 12);
            for (int x = 0; x < W; x++)
            {
                int top = (int)Math.Round(crest(x));
                for (int y = top; y < H; y++) { ink = y == top ? Silver : Glow; Set(x, y, y == top ? 0.9f : (float)(0.03 + (x < 172 ? 0.24 : 0.05) * Math.Max(0, Rough(x * 0.1 + (y - top) * 0.25, 8) - 0.45) * 2)); }
            }
            for (int i = 0; i < 70; i++)                              // the wind tears snow off the crest
            {
                int h = Hash(i * 11 + 1); double k = Fraction(h % 97 / 97.0 + s * 0.7), x = 60 + h % 112 + k * 46;
                ink = Silver; Dot((int)x, (int)(crest(60 + h % 112) - k * 9 - Math.Sin(k * 8 + i) * 1.5), (float)(0.7 * (1 - k)));
            }
            double way = Math.Min(1, s / 4.5), at = 72 + 99 * way;
            Walker(at, crest(at) + 1, 0.62, way < 1 ? s * 6.5 : 0, 0.22 * (1 - Ease((s - 4.4) / 0.3)), way < 1 ? 0 : 1, 0, 0, -0.2 * (way < 1 ? 1 : 0));
            if (s > 1.2) { double b = 72 + 99 * Math.Min(1, (s - 1.2) / 4.5) - 10; Walker(b, crest(b) + 1, 0.58, s * 6.5 + 1, 0.22, 0, 0, 0, -0.2); }
            Birds(s + 4, 0, 10, 0.7f);
        }

        // The flag goes up.
        void FlagShot(double s)
        {
            double hit = s > 1.15 && s < 1.5 ? Math.Sin(s * 90) * 2 * (1.5 - s) / 0.35 : 0;
            Dusk(64, 0, 1);
            Rays(40, 30, 13, s, 0.6f);
            SunDisc(40, 30, 12 + Kick * 1.5, 0.95f, Hot);
            Place(range, 0, 24, 0.75, 99, 1);
            CloudSea(s, 56);
            for (int x = 20; x < 238; x++)
            {
                int top = (int)Math.Round(51 + hit + Math.Pow(Math.Abs(x - 122) / 100.0, 1.8) * 14 + (Rough(x * 0.13, 51) - 0.5) * 3);
                for (int y = top; y < H; y++) { double v = 0.9 - (y - top) * 0.05 - 0.42 * Ease((x - 120 - (y - top) * 1.4 + Rough(y * 0.4, 53) * 26) / 34) - 0.4 * (Rough(x * 0.1 + y * 0.22, 52) - 0.4); ink = v > 0.3 ? Silver : Glow; Set(x, y, (float)Math.Max(0.08, y == top ? 1 : v)); }
            }
            // he lifts the pole, rams it into the snow, the cloth unrolls
            double lift = s < 0.95 ? Ease(s / 0.6) * 9 : 9 * (1 - Ease((s - 0.95) / 0.2)), open = Ease((s - 1.6) / 1.1), up = s > 3.4 ? 1 : 0;
            int px = 126, foot = (int)(52 - lift + hit);
            ink = Silver; Rect(px, foot - 51, 2, 52, 0.95f); Rect(px - 1, foot - 52, 4, 2, 1f);
            if (open > 0) Banner(px + 2, foot - 49, 66, 27, s, open);
            else { ink = Hot; Bone(px + 3, foot - 47, px + 3, foot - 26, 4, 0.85f); }
            double hop = up > 0 ? Math.Abs(Math.Sin((s - 3.4) * 6)) * 3.5 : 0;
            Walker(110, 52 + hit - hop, 1.22, up > 0 ? 0.2 : 0, 0.06, up > 0 ? 1 : 2, px, foot - 22, 0);
            if (s > 2.2) { double x = 18 + Math.Min(1, (s - 2.2) / 1.9) * 60, h = s > 4.1 ? Math.Abs(Math.Sin((s - 4.1) * 6 + 1)) * 3 : 0; Walker(x, 52 + Math.Pow(Math.Abs(x - 122) / 100.0, 1.8) * 14 - h, 1.1, s > 4.1 ? 0.2 : s * 7, s > 4.1 ? 0 : 0.2, s > 4.1 ? 1 : 0, 0, 0, s > 4.1 ? 0 : -0.15); }
            Burst(px, 51, (s - 1.12) / 0.9, 22, 70, 9);
            Blizzard(s, 22, 34, 8, 0.6f);
        }

        // ================= Downhill =================
        Shot[] Downhill()
        {
            return new[] {
                new Shot(5.6, s => { Far(2.2 + s * 0.05, 200 - s * 10); Heaven(s, 2.2 + Math.PI - 0.17, 0.10, 0.8, 0.2f); Land(s, 1, 56, 0); Helicopter(-30 + s * 38, 55 - s * 4.5, 0.5, s); FilmTitle(2, s); }),
                new Shot(4.6, DropShot),
                new Shot(2.8, s => { Dusk(64, 0, 0.9); Rays(210, 14, 11, s, 0.5f); SunDisc(210, 14, 10, 0.95f, Hot); Place(middle, 0, 8, 0.5, 99, 1); Face(128 - s * 2, 33 + Math.Sin(s * 2) * 1, s, (s - 0.5) / 1.3, s > 1.4); Blizzard(s, 40, 60, 14, 0.8f); }),
                new Shot(6.0, s => CarveShot(s, false)), new Shot(6.4, DiveShot), new Shot(4.8, JumpShot),
                new Shot(5.8, s => CarveShot(s, true)), new Shot(7.0, StopShot) };
        }

        void Helicopter(double x, double y, double k, double s)
        {
            ink = Silver;
            Bone(x - 26 * k, y - 3 * k, x - 4 * k, y - 1 * k, 3 * k, 0.6f);                              // tail
            Bone(x - 27 * k, y - 8 * k, x - 25 * k, y - 1 * k, 2 * k, 0.8f);
            double tail = s * 31; Line(x - 27 * k - Math.Cos(tail) * 5 * k, y - 5 * k - Math.Sin(tail) * 5 * k, x - 27 * k + Math.Cos(tail) * 5 * k, y - 5 * k + Math.Sin(tail) * 5 * k, 0.6f);
            for (int j = (int)(-8 * k); j <= 8 * k; j++) { double w = 14 * k * Math.Sqrt(Math.Max(0, 1 - j * j / (66 * k * k))); for (int i = (int)-w; i <= w; i++) { ink = j < -1 && i > 3 * k ? Glow : Hot; Set((int)x + i, (int)y + j, ink == Glow ? 0.75f : 0.85f - 0.03f * (j + 8)); } }
            ink = Silver;
            Rect((int)(x - 12 * k), (int)(y + 2 * k), (int)(22 * k), Math.Max(1, (int)(2 * k)), 1f);
            Rect((int)(x - 13 * k), (int)(y + 12 * k), (int)(28 * k), 1, 0.9f); Line(x - 6 * k, y + 7 * k, x - 8 * k, y + 12 * k, 0.8f); Line(x + 6 * k, y + 7 * k, x + 8 * k, y + 12 * k, 0.8f);
            Rect((int)x - 1, (int)(y - 12 * k), 2, (int)(4 * k) + 1, 0.8f);
            double turn = Math.Cos(s * 23) * 36 * k;
            Line(x - turn, y - 12 * k, x + turn, y - 12 * k, 1f);
            for (int i = (int)(-36 * k); i <= 36 * k; i += 2) Dot((int)x + i, (int)(y - 12 * k), 0.4f);
            ink = Hot; if (s % 0.8 < 0.3) Set((int)(x - 26 * k), (int)(y - 9 * k), 1f);
            ink = Glow;
        }

        // Out of the helicopter onto the crest.
        void DropShot(double s)
        {
            Dusk(64, 0, 0.9);
            Place(massif, 120, 8, 0.55, 99, 1); Place(range, 0, 26, 0.7, 99, 1);
            for (int x = 0; x < W; x++)
            {
                int top = (int)Math.Round(54 - 4 * Math.Exp(-Math.Pow((x - 130) / 60.0, 2)) + Math.Max(0, x - 170) * 0.14);
                for (int y = top; y < H; y++) { ink = y < top + 5 ? Silver : Glow; Set(x, y, (float)Math.Max(0.08, 0.95 - (y - top) * 0.09)); }
            }
            double bob = Math.Sin(s * 3) * 1.3, hx = 118 - Math.Max(0, s - 3.1) * 40, hy = 17 + bob - Math.Max(0, s - 3.1) * 8;
            Helicopter(hx, hy, 1, s);
            double air = s < 1.3 ? 0 : Math.Min(1, (s - 1.3) / 0.6), y0 = 32 + bob + (49 - 32 - bob) * air * air, go = Math.Max(0, s - 2.7);
            double x1 = 132 + (s < 1.3 ? 0 : 8 * air) + go * go * 42;
            if (s > 0.5) Skier(x1, y0 + Math.Max(0, x1 - 170) * 0.14 - (s < 1.3 ? 3 : 0), 1, go > 0 ? 0.15 : -0.05, s < 1.3 ? 0.9 : Math.Max(0, 0.9 - Math.Abs(s - 2.0) * 1.2) + (go > 0 ? 0.6 : 0), 0);
            Burst(x1, 51, (s - 1.88) / 0.8, 20, 50, 2);
            ink = Silver;                                             // the rotor blows the snow away
            for (int i = 0; i < 90; i++) { int h = Hash(i * 5 + 2); double k = Fraction(h % 89 / 89.0 + s * 1.3); int way = h % 2 == 0 ? 1 : -1; Dot((int)(hx + way * (10 + k * 110)), (int)(51 - Math.Sin(k * 3) * (4 + h % 12)), (float)(0.8 * (1 - k) * (s < 3.6 ? 1 : 0.3))); }
        }

        // Down the slope with a plume of snow behind; hunted: an avalanche follows.
        void CarveShot(double s, bool hunted)
        {
            double way = s * (hunted ? 118 : 92), quake = hunted ? Math.Sin(s * 47) * 1.1 : 0;
            Dusk(64, 0, 0.85);
            Place(middle, (int)(30 - s * 6), (int)(-4 - s * 1.5 + quake * 0.5), 0.6, 99, 1);
            Func<double, double> slope = x => 30 + x * 0.135 + Math.Sin((x + way) * 0.045) * 2.2 + Math.Sin((x + way) * 0.019) * 2.5 + quake;
            for (int n = 0; n < 9; n++)                               // trees far down the slope
            {
                double x = Fraction(n / 9.0 + Hash(n) % 50 / 900.0 - way * 0.55 / 330) * 330 - 30;
                if (x > -14 && x < W + 14) Pine((int)x, (int)slope(x) + 1, 11 + n % 3 * 4, 0.55f);
            }
            for (int x = 0; x < W; x++)
            {
                int top = (int)Math.Round(slope(x));
                for (int y = top; y < H; y++)
                {
                    double v = 0.80 - (y - top) * 0.022 - 0.5 * Rough((x + way) * 0.06 + (y - top) * 0.15, 7);
                    ink = v > 0.30 ? Silver : Glow; Set(x, y, (float)(y == top ? 1 : Math.Max(0.07, ((x + y + (int)way) & 1) == 0 ? v : v * 0.6)));
                }
            }
            double turn = Math.Sin(s * 2.6), at = hunted ? 168 + Math.Sin(s * 1.1) * 14 : 138 + turn * 10, deep = hunted ? 0.95 : 0.55 + 0.4 * Math.Abs(turn);
            double lean = Math.Atan(0.135 + Math.Cos((at + way) * 0.045) * 0.09), hop = Math.Max(0, Math.Sin(s * 1.9 + 1) - 0.80) * 44, y0 = slope(at) - hop;
            ink = Silver;
            for (int i = 0; i < 130; i++)                             // the plume
            {
                int h = Hash(i * 17 + 3); double k = Fraction(h % 101 / 101.0 + s * 2.3), far = k * (54 + 24 * Math.Abs(turn));
                if (hop < 1.5) Dot((int)(at - 8 - far), (int)(slope(at - 8 - far) - Math.Sin(k * 2.6) * (4 + h % 13) * (0.7 + 0.6 * Math.Abs(turn))), (float)(0.95 * (1 - k)));
            }
            if (hunted) Avalanche(s, slope);
            Skier(at, y0 - 2, 1.15, lean + turn * 0.10, deep, turn * 2);
            for (int n = 0; n < 2; n++)                               // trees rush by close to the camera
            {
                double x = W + 60 - Fraction(way / 620 + n * 0.5) * 620;
                if (x > -30 && x < W + 30) Pine((int)x, H + 4, 48, 0.85f);
            }
            Blizzard(s, 40, hunted ? 240 : 190, -24, 0.8f);
        }

        void Avalanche(double s, Func<double, double> slope)
        {
            double front = 18 + s * 21 - Math.Max(0, s - 4.2) * 46;
            for (int n = 0; n < 30; n++)
            {
                int h = Hash(n * 23 + 5);
                double x = front - h % 100 * 1.35 + Math.Sin(s * 3 + n) * 5, r = 8 + h % 9 + Math.Sin(s * 4 + n * 2) * 2, y = slope(x) - r * 0.4 - h / 100 % 15 - Math.Max(0, front - x) * 0.13;
                for (int j = (int)-r; j <= r; j++)
                    for (int i = (int)-r; i <= r; i++)
                    {
                        double d = (i * i + j * j) / (r * r);
                        if (d > 1) continue;
                        double v = 0.20 + 0.75 * Math.Max(0, 1 - ((i + r * 0.35) * (i + r * 0.35) + (j + r * 0.5) * (j + r * 0.5)) / (r * r));
                        ink = v > 0.42 ? Silver : Glow; Set((int)x + i, (int)y + j, (float)(d > 0.82 && ((i + j) & 1) == 0 ? v * 0.4 : v));
                    }
            }
            ink = Silver;
            for (int i = 0; i < 80; i++) { int h = Hash(i * 3 + (int)(s * 20) * 5); Dot((int)(front + 4 + h % 34), (int)(slope(front + h % 34) - h / 40 % 28), 0.8f); }
            for (int i = 0; i < 9; i++) { int h = Hash(i * 9 + 4); double k = Fraction(h % 50 / 50.0 + s * 1.5), x = front + 2 + k * 30; ink = Silver; Ball(x, slope(x) - Math.Abs(Math.Sin(k * 9)) * 9 * (1 - k) - 2, 1.5 + h % 3, 0.95f); }
            ink = Glow;
        }

        // What the skier sees: the valley rushes up.
        void DiveShot(double s)
        {
            double far = 10 + s * 13 + s * s * 1.6, an = 2.2 + Math.Sin(s * 1.1) * 0.10;
            camX = World.Top + Math.Cos(an) * far; camY = World.Top + Math.Sin(an) * far;
            double ahead = 0; for (int i = 0; i < 5; i++) ahead = Math.Max(ahead, Ground(camX + Math.Cos(an) * i * 2.5, camY + Math.Sin(an) * i * 2.5));
            camH = ahead + 3.2 + Math.Abs(Math.Sin(s * 5)) * 0.5; camYaw = an + Math.Cos(s * 1.1) * 0.16; camRow = 12 + Math.Sin(s * 9) * 0.8;
            Heaven(s, an + 0.35, 0.06, 0.8, 0);
            Land(s, 1, 34, 0);
            ink = Silver;
            for (int i = 0; i < 80; i++)                              // speed: snow flies past on all sides
            {
                int h = Hash(i * 19 + 7); double w = h % 628 / 100.0, k = Fraction(h / 628 % 100 / 100.0 + s * 1.7), r0 = 16 + k * k * 150, r1 = r0 + 2 + k * 13;
                Line(128 + Math.Cos(w) * r0 * 1.5, 24 + Math.Sin(w) * r0 * 0.7, 128 + Math.Cos(w) * r1 * 1.5, 24 + Math.Sin(w) * r1 * 0.7, (float)(0.15 + 0.6 * k));
            }
            double carve = Math.Cos(s * 1.1) * 12;
            for (int q = -1; q <= 1; q += 2)                          // the tips of the skis
            {
                double x = 128 + q * 17 + carve * 0.4, tip = x + carve - q * 4, y = 40 + Math.Sin(s * 17 + q) * 0.8;
                ink = Hot; Polygon(new[] { x - 7, x + 7, tip + 3, tip, tip - 3 }, new[] { 64.0, 64.0, y + 2, y - 2, y + 2 }, 0.9f);
                ink = Silver; Line(x - 7, 64, tip - 3, y + 2, 1f); Line(x + 7, 64, tip + 3, y + 2, 0.6f); Line(x, 64, tip, y + 3, 1f); Rect((int)tip - 1, (int)y - 3, 3, 2, 1f);
            }
            ink = Glow;
        }

        // Slow motion: a somersault in front of the moon.
        void JumpShot(double s)
        {
            Stars(s * 0.5, 50, 60, 0.9f);
            ink = Silver;
            for (int y = 2; y < 58; y++) for (int x = 104; x < 162; x++)
            {
                double dx = x - 133, dy = y - 29, r = Math.Sqrt(dx * dx + dy * dy);
                if (r > 27) { if (r < 32 && ((x + y) & 1) == 0) Dot(x, y, (float)(0.30 * (1 - (r - 27) / 5) + 0.2 * Kick)); continue; }
                double spot = Rough(x * 0.07 + 3, 41) + Rough(y * 0.09 + x * 0.02, 42);
                Set(x, y, (float)((spot > 1.05 ? 0.40 : 0.66) * (0.8 + 0.2 * (1 - r / 27))));
            }
            Place(range, 0, 26, 0.65, 99, 1);
            for (int i = 0; i < 20; i++) Pine(i * 14 + Hash(i) % 7 - 4, 66, 8 + Hash(i * 3) % 9, 0.6f);
            ink = Silver; Polygon(new double[] { 0, 0, 34, 50, 46 }, new double[] { 64, 49, 47, 38, 64 }, 0.55f); Line(0, 49, 34, 47, 1f); Line(34, 47, 50, 38, 1f);
            double k = s / 4.8, x0 = 34 + k * 196, y0 = 41 - Math.Sin(Math.Min(1, k * 1.06) * Math.PI) * 24 + k * 10, roll = -Ease((k - 0.12) / 0.70) * Math.PI * 2;
            for (int g = 3; g >= 1; g--)                              // fading images mark the arc
            {
                double q = k - g * 0.055; if (q < 0.04) continue;
                ink = Silver; for (int i = 0; i < 14; i++) { int h = Hash(i + g * 31); Dot((int)(34 + q * 196 + h % 17 - 8), (int)(41 - Math.Sin(Math.Min(1, q * 1.06) * Math.PI) * 24 + q * 10 + h / 17 % 13 - 2), 0.75f / g); }
            }
            Skier(x0, y0, 1.15, roll - 0.2, 0.75, Math.Sin(s * 3) * 2);
            Burst(48, 40, s / 0.9, 16, 40, 5);
        }

        // Sideways into the stop: the snow flies into the lens, and the summit comes out behind it.
        void StopShot(double s)
        {
            Dusk(64, 0, 1);
            Rays(34, 9, 8, s, 0.5f);
            Place(range, 0, 22, 0.7, 99, 1); Place(massif, -40, 0, 0.95, 99, 1);
            Beacon(34, massif.Top[74] - 1, 0.4 + 0.6 * Kick);
            for (int x = 0; x < W; x++)
                for (int y = 53 + (int)(Math.Sin(x * 0.02) * 2); y < H; y++) { ink = y < 57 ? Silver : Glow; Set(x, y, (float)Math.Max(0.1, 0.95 - (y - 52) * 0.08)); }
            double k = Ease(s / 1.15), x0 = -30 + k * 232;
            Skier(x0, 53, 1.3, s < 1.15 ? -0.28 : -0.28 * (1 - Ease((s - 1.15) / 0.3)), s < 1.15 ? 0.9 : 0.9 - 0.7 * Ease((s - 2.4) / 0.4), s > 3 ? -5 * Math.Abs(Math.Sin(s * 3)) : 0);
            double wall = s < 0.75 ? 0 : s < 1.5 ? Ease((s - 0.75) / 0.55) : 1 - Ease((s - 1.8) / 1.3);
            if (wall > 0)
            {
                ink = Silver;
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    double near = Rough(x * 0.05 + y * 0.021 + 3, 61) * 0.55 + (Hash(x * 91 + y * 7) & 255) / 255.0 * 0.5 + (s > 1.5 ? 0 : Math.Abs(x - x0) / 420);
                    if (near < wall * 1.12) Set(x, (y + (int)(Math.Max(0, s - 1.8) * 9)) % H, 0.72f + (Hash(x + y * 300) & 63) / 230f);
                }
            }
            FilmEnd(s - 2.9, 80, 5);
            Blizzard(s, 30, 8, 12, 0.7f);
        }

        // ================= Flight of the eagle =================
        Shot[] Eagle()
        {
            return new[] {
                new Shot(5.6, s => { Approach(s, 5.3, 1); CloudSea(s, 58); FilmTitle(3, s); }),
                new Shot(4.2, EagleHead), new Shot(5.0, EagleSun), new Shot(9.0, EagleChase), new Shot(6.2, EagleLake), new Shot(9.0, EagleHome) };
        }

        void EagleHead(double s)
        {
            Dusk(64, 0, 0.9);
            Place(middle, 60 - (int)(s * 3), 6, 0.45, 99, 1);
            double cry = Math.Max(0, Math.Sin(Part(s, 1.9, 1.2) * Math.PI)), cx = 108, cy = 28 - cry * 3;
            // neck and breast: rows of feathers in the wind
            for (int y = 8; y < H; y++)
                for (int x = 40; x < 170; x++)
                {
                    double dx = x - cx, dy = y - cy, head = Math.Sqrt(dx * dx + dy * dy * 1.15), back = cx - 19 - Math.Max(0, y - 30) * 1.05, front = cx + 15 + Math.Max(0, y - 40) * 0.85;
                    if (head > 21 && !(y > cy && x > back && x < front)) continue;
                    double row = (x + Math.Sin(y * 0.5 + s * 6) * 0.9) * 0.55 + (y % 5) * 0.8, v = 0.42 + 0.34 * Math.Sin(row) * (y % 5 == 0 ? 0.2 : 1) + 0.25 * Math.Max(0, 1 - (dx + 8) * (dx + 8) / 500 - (dy + 12) * (dy + 12) / 400);
                    if (y > 46 + Math.Sin(x * 0.7) * 2) { ink = Glow; v *= 0.8; } else ink = Silver;
                    Set(x, y, (float)Math.Max(0.06, Math.Min(1, v)));
                }
            ink = Silver;
            for (int i = 0; i < 7; i++) Line(cx - 17 - i, cy + 2 + i * 5, cx - 25 - i * 2 - Math.Sin(s * 7 + i) * 2, cy + 5 + i * 5.2, 0.75f);
            double drop = cry * 8;                                    // the beak, open for the cry
            ink = Glow;
            Polygon(new[] { cx + 15, cx + 34, cx + 43, cx + 42, cx + 36, cx + 16 }, new[] { cy - 7, cy - 6, cy + 2, cy + 11, cy + 5, cy + 5 }, 0.95f);
            Polygon(new[] { cx + 14, cx + 33, cx + 32, cx + 14 }, new[] { cy + 6, cy + 6 + drop, cy + 9 + drop, cy + 10 }, 0.6f);
            if (cry > 0.1) { ink = Hot; Polygon(new[] { cx + 15, cx + 30, cx + 28, cx + 15 }, new[] { cy + 5, cy + 5, cy + 5 + drop, cy + 7 }, 0.7f); }
            ink = Silver; Line(cx + 16, cy - 7, cx + 34, cy - 6, 1f); Line(cx + 34, cy - 6, cx + 43, cy + 2, 1f); Bone(cx + 23, cy - 2, cx + 26, cy - 2, 1.5, 0.05f);
            bool wink = s > 1.2 && s < 1.32;
            ink = Hot; if (!wink) Ball(cx + 6, cy - 4, 4.2, 1f); ink = Silver;
            if (wink) Bone(cx + 2, cy - 4, cx + 10, cy - 4, 2, 0.5f); else { Ball(cx + 7, cy - 4, 2, 0.02f); Set((int)cx + 6, (int)cy - 6, 1f); }
            Bone(cx - 1, cy - 10, cx + 14, cy - 7, 2.4, 0.15f);      // the stern brow
            if (cry > 0.2) for (int r = 0; r < 4; r++) { double far = 12 + r * 14 + s * 60 % 14; ink = Silver; for (int i = -16; i <= 16; i++) Dot((int)(cx + 40 + Math.Cos(i * 0.028) * far), (int)(cy + 6 + Math.Sin(i * 0.028) * far), (float)(cry * 0.8 * (1 - far / 80))); }
            Blizzard(s, 30, 70, 10, 0.7f);
        }

        // From the side. flap: -1 wings down, 1 wings up.
        void EagleSide(double x, double y, double k, double flap, bool claws)
        {
            for (int q = 1; q >= 0; q--)                              // the far wing first
            {
                double up = flap - q * 0.16, ex = x - 4 * k, ey = y - up * 11 * k, tx = x - 13 * k, ty = y - up * 25 * k - (1 - Math.Abs(up)) * 2 * k;
                ink = q == 1 ? Glow : Silver;
                float v = q == 1 ? 0.38f : 0.62f;
                Polygon(new[] { x + 7 * k, ex + 8 * k, tx + 3 * k, tx - 4 * k, ex - 9 * k, x - 7 * k }, new[] { y - 1 * k, ey - 1 * k, ty, ty + up * 2 * k, ey + up * 1 * k, y + 1 * k }, v * 0.6f);
                Bone(x + 6 * k, y - k, ex + 8 * k, ey - k, 1.6 * k, v * 1.5f); Bone(ex + 8 * k, ey - k, tx + 3 * k, ty, 1.3 * k, v * 1.5f);
                for (int f = 0; f < 5; f++) Line(ex + (5 - f * 3) * k, ey, tx + (2 - f * 2.4) * k, ty + up * f * 1.6 * k, v * 1.3f);       // quills
            }
            ink = Glow; Polygon(new[] { x - 10 * k, x - 21 * k, x - 22 * k, x - 20 * k, x - 9 * k }, new[] { y - 1.5 * k, y - 4 * k, y, y + 3.5 * k, y + 2 * k }, 0.5f);
            ink = Silver; Line(x - 10 * k, y - 1.5 * k, x - 21 * k, y - 4 * k, 0.9f);
            ink = Glow; Bone(x - 9 * k, y, x + 8 * k, y - 0.5 * k, 5 * k, 0.6f);
            ink = Silver; Bone(x - 8 * k, y - 2 * k, x + 8 * k, y - 2.5 * k, 1, 0.9f);
            Ball(x + 12 * k, y - 2 * k, 3.2 * k, 1f);
            ink = Hot; Bone(x + 15 * k, y - 2 * k, x + 17.5 * k, y - 0.6 * k, 1.5 * k, 1f);
            if (claws) { ink = Hot; Bone(x - 1 * k, y + 2 * k, x + 3 * k, y + 9 * k, 1.5, 0.9f); Bone(x + 3 * k, y + 2 * k, x + 7 * k, y + 9 * k, 1.5, 0.9f); }
            ink = Glow;
        }

        static double Flap(double s, double speed) { return Math.Sin(s * speed) * 0.85 + 0.15; }

        void EagleSun(double s)
        {
            Dusk(64, 0, 1);
            Rays(128, 34, 29, s, 0.5f);
            SunDisc(128, 34, 28 + Kick, 0.85f, Hot);
            Place(range, 0, 30, 0.6, 99, 1);
            CloudSea(s, 58);
            EagleSide(-40 + s * 64, 38 - Math.Sin(s * 0.7) * 10 - Math.Sin(s * 6.2 + 1.2) * 2, 1.15, Flap(s, 6.2), false);
        }

        // Behind the eagle through the valleys, around the summit.
        void EagleChase(double s)
        {
            double an = 1.1 + s * 0.17, far = 118 - s * 4 + Math.Sin(s * 0.9) * 26;
            Func<double, double> px = q => World.Top + Math.Cos(1.1 + q * 0.17) * (118 - q * 4 + Math.Sin(q * 0.9) * 26), py = q => World.Top + Math.Sin(1.1 + q * 0.17) * (118 - q * 4 + Math.Sin(q * 0.9) * 26);
            Func<double, double> way = q => Math.Atan2(py(q + 0.6) - py(q), px(q + 0.6) - px(q));
            camX = px(s); camY = py(s);
            double floor = 0; for (int i = 0; i < 12; i++) floor += Ground(px(s + i * 0.12 - 0.4), py(s + i * 0.12 - 0.4)) / 12;
            camH = Math.Max(floor, Ground(camX, camY)) + 15; camYaw = way(s);
            double turn = Math.Atan2(Math.Sin(way(s + 0.5) - way(s)), Math.Cos(way(s + 0.5) - way(s))), bank = Math.Max(-0.6, Math.Min(0.6, turn * 2.6));
            camRow = 25;
            Heaven(s, an + 2.2, 0.08, 0.85, 0.15f);
            Land(s, 1, 50, 0);
            double ex = 128 + bank * 46, ey = 40 + Math.Sin(s * 1.7) * 2, flap = s % 3.2 < 1.7 ? Math.Sin(s * 7.5) * 0.45 : 0.10;      // some beats, then gliding
            double c = Math.Cos(bank), n = Math.Sin(bank);
            for (int q = -1; q <= 1; q += 2)
            {
                Func<double, double, double> wx = (a, b) => ex + (a * q * c - b * n), wy = (a, b) => ey + (a * q * n + b * c);
                double u1 = -flap * 13, u2 = -flap * 30 - 2;
                ink = Glow; Polygon(new[] { wx(2, -2), wx(18, u1 - 2), wx(43, u2), wx(38, u2 + 5), wx(19, u1 + 7), wx(2, 5) }, new[] { wy(2, -2), wy(18, u1 - 2), wy(43, u2), wy(38, u2 + 5), wy(19, u1 + 7), wy(2, 5) }, 0.45f);
                ink = Silver; Bone(wx(2, -2), wy(2, -2), wx(18, u1 - 2), wy(18, u1 - 2), 2, 0.95f); Bone(wx(18, u1 - 2), wy(18, u1 - 2), wx(43, u2), wy(43, u2), 1.6, 0.95f);
                for (int f = 0; f < 5; f++) Line(wx(36, u2 + 1), wy(36, u2 + 1), wx(45 - f * 2, u2 - 3 + f * 2.6), wy(45 - f * 2, u2 - 3 + f * 2.6), 0.9f);
                for (int f = 0; f < 6; f++) Line(wx(5 + f * 5, u1 * f / 4.0), wy(5 + f * 5, u1 * f / 4.0), wx(4 + f * 5, u1 * f / 4.0 + 6), wy(4 + f * 5, u1 * f / 4.0 + 6), 0.25f);
            }
            ink = Silver; Polygon(new[] { ex - 2, ex + 2, ex + 7 - n * 12, ex - 7 - n * 12 }, new[] { ey + 4, ey + 4, ey + 14, ey + 14 }, 0.7f);
            ink = Glow; Bone(ex, ey - 3, ex - n * 4, ey + 7, 6, 0.7f);
            ink = Silver; Ball(ex + n * 3, ey - 5, 3, 1f);
            ink = Glow;
        }

        // Low over the lake: one grab, one fish.
        void EagleLake(double s)
        {
            const int water = 46;
            Dusk(water, 0, 1);
            SunDisc(206, 30, 12, 0.9f, Hot);
            Place(massif, 0, -10, 0.85, 99, 1);
            Rect(0, water, W, H - water, 0f);
            double x = -36 + s * 50, dive = Ease(s / 2.2) * (1 - Ease((s - 3.0) / 2.2)), y = 14 + dive * 28;
            bool got = s > 2.75;
            EagleSide(x, y, 1, s > 1.2 && s < 2.8 ? 0.55 + Math.Sin(s * 4) * 0.1 : Flap(s, 7), s > 1.6);
            Mirror(water, s, 0.75f);
            ink = Silver;
            double hit = -36 + 2.7 * 50 + 4;                         // where the claws meet the water
            if (s > 2.2 && s < 3.2) for (int i = 0; i < 50; i++) Dot((int)(x - i * 1.6), 52 + Hash(i) % 3, (float)(0.95 * (1 - i / 50.0)));
            Burst(hit, 52, (s - 2.65) / 1.1, 24, 80, 6);
            if (s > 2.7) for (int r = 0; r < 3; r++) { double far = (s - 2.7 - r * 0.35) * 22; if (far > 0 && far < 60) for (int i = 0; i < 90; i++) Dot((int)(hit + Math.Cos(i * 0.07) * far * 1.5), (int)(54 + Math.Sin(i * 0.07) * far * 0.28), (float)(0.8 * (1 - far / 60))); }
            if (dive > 0.9 || got) EagleSide(x, y, 1, s < 2.8 ? 0.55 + Math.Sin(s * 4) * 0.1 : Flap(s, 7), true);
            if (got)
            {
                double wag = Math.Sin(s * 22) * 1.5;
                ink = Silver; Bone(x + 1, y + 11, x + 9, y + 11 + wag * 0.3, 3.6, 0.95f); Line(x + 1, y + 11, x - 3, y + 9 + wag, 1f); Line(x + 1, y + 11, x - 3, y + 13 + wag, 1f);
                ink = Hot; Set((int)x + 9, (int)y + 10, 1f);
                ink = Silver; for (int i = 0; i < 7; i++) { double k = Fraction(s * 1.6 + i / 7.0); Dot((int)(x + 2 - k * 14), (int)(y + 13 + k * k * 24), (float)(0.8 * (1 - k))); }
            }
            ink = Glow;
        }

        // Once around the flag, then it lands on the pole.
        void EagleHome(double s)
        {
            double far = 27 + Ease(s / 8.5) * 24;
            Circle(5.2 + s * 0.08, far, Summit + 1.5 + far * 0.05, 29);
            camYaw += 0.42 * Ease((s - 3.2) / 2.2);
            Heaven(s, 5.2 + Math.PI + 0.48, 0.06, 0.95, 0.2f);
            Land(s, 1, 50, 94);
            double sx, sy, size, k = Ease(s / 4.6), w = 1.0 + s * 1.5, r = 20 * (1 - k);
            double ex = World.Top + Math.Cos(w) * r, ey = World.Top + Math.Sin(w) * r, eh = Summit + 5.8 + (1 - k) * 5;
            bool behind = Project(ex, ey, eh, out sx, out sy, out size) && Math.Cos(w - camYaw) > 0;
            if (!behind) SummitFlag(s, false);
            if (s < 4.6) EagleSide(sx, sy, Math.Max(0.35, size * 0.13), Flap(s, 8), false);
            if (behind) SummitFlag(s, false);
            if (s >= 4.6) { Project(World.Top, World.Top, Summit + 5.0, out sx, out sy, out size); ink = Silver; Rect((int)sx - 1, (int)sy - 5, 3, 5, 0.9f); Rect((int)sx, (int)sy - 7, 2, 2, 1f); ink = Hot; Set((int)sx + 2, (int)sy - 6, 1f); ink = Glow; Line(sx - 2, sy - 1, sx - 3, sy + 2, 0.7f); }
            FilmEnd(s - 5.2, 138, 10);
        }

        // ================= Mountain pass =================
        Shot[] Pass()
        {
            return new[] {
                new Shot(5.6, s => { Far(1.5 - s * 0.03, 220 - s * 12); Heaven(s, 0, -1, 0.35, 0.95f); Moon(40, 46, 7, 0.95f); Land(s, 0.62, 56, 0); FilmTitle(4, s); }),
                new Shot(6.0, CliffShot), new Shot(7.0, DriverShot), new Shot(6.4, HairpinShot),
                new Shot(3.6, s => { Tunnel(sound, s, filmStep * 1.6f); double white = Ease((s - 2.6) / 0.9); if (white > 0) { ink = Silver; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { double r = Math.Sqrt((x - 128) * (x - 128) / 4.0 + (y - 30) * (y - 30)); if (r < white * 78) Set(x, y, (float)Math.Min(1, 0.4 + white * 0.6)); } } }),
                new Shot(9.5, ViewShot) };
        }

        // Along the abyss.
        void CliffShot(double s)
        {
            const int road_ = 51;
            double way = s * 74;
            Stars(s, 36, 50, 0.8f); Moon(52, 11, 7, 0.95f);
            Place(middle, (int)(40 - s * 7), 0, 0.62, 99, 1); Place(range, (int)(20 - s * 10), 22, 0.5, 99, 1);
            for (int x = 0; x < W; x++) for (int y = 45; y < road_; y++) { ink = Glow; Dot(x, y, ((x + y) & 1) == 0 ? 0.10f : 0.02f); }
            ink = Silver;                                             // the crash barrier
            Rect(0, 44, W, 1, 0.75f); Rect(0, 45, W, 2, 0.35f);
            for (double x = -Fraction(way / 26) * 26; x < W; x += 26) { ink = Silver; Rect((int)x, 44, 2, 7, 0.55f); ink = Hot; Rect((int)x, 45, 2, 1, 0.9f); }
            Rect(0, road_, W, H - road_, 0.03f); ink = Silver; Rect(0, road_, W, 1, 0.5f); Rect(0, 62, W, 1, 0.4f);
            for (double x = -Fraction(way * 1.15 / 34) * 34; x < W; x += 34) Rect((int)x, 57, 16, 1, 0.7f);
            Coupe(112 + (int)(Math.Sin(s * 0.8) * 10), 49 - (Kick > 0.45f ? 1 : 0), way * 0.25);
            for (int n = 0; n < 3; n++)                               // rocks and snow banks close to the camera
            {
                double x0 = W + 90 - Fraction(way * 2.1 / 640 + n / 3.0) * 640;
                for (int i = 0; i < 64; i++)
                {
                    int x = (int)x0 + i; if (x < 0 || x >= W) continue;
                    int top = (int)(64 - Math.Sin(i / 64.0 * Math.PI) * (n == 1 ? 40 : 17) * (0.7 + 0.5 * Rough(i * 0.12 + n * 9, 13)));
                    for (int y = Math.Max(0, top); y < H; y++) { ink = y < top + 4 ? Silver : Glow; Set(x, y, y < top + 2 ? 0.8f : y < top + 4 ? 0.4f : (float)(0.16 * Rough(x * 0.2 + y * 0.3, 9))); }
                }
            }
            Blizzard(s, 30, 90, 14, 0.6f);
        }

        // Behind the wheel. The radio in the dashboard is ours.
        void DriverShot(double s)
        {
            const int sky = 17, dash = 41;
            Func<double, double> bend = q => Math.Sin(q * 0.9) * 1.1 + Math.Sin(q * 0.43 + 1) * 0.6;
            double way = s * 1.9, now_ = bend(way);
            Stars(s, sky, 30, 0.8f);
            Place(range, (int)(-now_ * 26), -12, 0.6, 99, 1);
            Rect(0, sky, W, H - sky, 0f);
            for (int y = sky; y < dash; y++)
            {
                double k = (y - sky + 0.6) / (dash - sky), z = 1 / k, dist = way + z * 0.22, mid = 128 + (bend(dist) - now_) * z * 7 - now_ * 4, half = 5 + k * 92;
                double beam = Math.Max(0, 1 - z / 13) * 0.6;
                for (int x = 0; x < W; x++)
                {
                    double off = (x - mid) / half; bool far = Fraction(dist * 3.4) < 0.5;
                    if (Math.Abs(off) < 1)
                    {
                        ink = Silver;
                        double v = beam * 0.30 * (1 - Math.Abs(off) * 0.6);
                        if (Math.Abs(off) < 0.035 + 0.01 * z / 6 && far) v = 0.30 + beam; else if (Math.Abs(off) > 0.93) v = 0.35 + beam;
                        Set(x, y, (float)(((x + y) & 1) == 0 || v > 0.3 ? v : v * 0.4));
                    }
                    else { ink = Glow; Set(x, y, (float)((far ? 0.16 : 0.08) + beam * 0.5 * Math.Max(0, 1.8 - Math.Abs(off)))); }
                }
            }
            for (int i = 7; i >= 0; i--)                              // snow poles at both sides
            {
                double z = 1 + (i + 1 - Fraction(way * 4)) * 1.35, k = 1 / z; if (k > 1 || k < 0.05) continue;
                double mid = 128 + (bend(way + z * 0.22) - now_) * z * 7 - now_ * 4, y = sky + k * (dash - sky);
                for (int q = -1; q <= 1; q += 2) { int x = (int)(mid + q * (5 + k * 102)), tall = (int)(2 + k * 30); ink = Silver; Rect(x, (int)y - tall, 1 + (int)(k * 3), tall, (float)(0.35 + k * 0.6)); ink = Hot; Rect(x, (int)y - tall + 1, 1 + (int)(k * 3), 1 + (int)(k * 7), (float)(0.5 + k * 0.5)); }
            }
            ink = Silver;                                             // snow in the head lamps
            for (int i = 0; i < 46; i++) { int h = Hash(i * 19 + 7); double w = h % 628 / 100.0, k = Fraction(h / 628 % 100 / 100.0 + s * 0.9), r = 6 + k * k * 170; int x = (int)(128 - now_ * 14 + Math.Cos(w) * r), y = (int)(sky + 4 + Math.Sin(w) * r * 0.45); if (y < dash) Dot(x, y, (float)(0.2 + 0.7 * k)); }
            // the dashboard
            for (int x = 0; x < W; x++)
            {
                int top = dash + (int)(Math.Pow(Math.Abs(x - 128) / 128.0, 4) * 5);
                Rect(x, top, 1, H - top, 0.02f); ink = Silver; Set(x, top, 0.55f); Set(x, top + 1, 0.18f);
            }
            ink = Silver; Line(0, 30, 26, 0, 0.5f); Line(W - 1, 30, W - 27, 0, 0.5f);
            for (int y = 0; y < 31; y++) { Rect(0, y, Math.Max(0, 26 - y * 26 / 30), 1, 0.02f); int w = Math.Max(0, 26 - y * 26 / 30); Rect(W - w, y, w, 1, 0.02f); }
            Line(0, 30, 26, 0, 0.6f); Line(W - 1, 30, W - 27, 0, 0.6f);
            PocketPeak(138, 45, s);
            for (int g = 0; g < 2; g++)                               // two dials behind the wheel
            {
                double gx = 48 + g * 34, gy = 55, value = g == 0 ? 0.35 + 0.4 * sound.Energy + 0.1 * Kick : 0.5 + 0.1 * Math.Sin(s), w = Math.PI * (0.85 + value * 1.3);
                ink = Silver; for (int i = 0; i < 60; i++) Dot((int)Math.Round(gx + Math.Cos(i * 0.105) * 9), (int)Math.Round(gy + Math.Sin(i * 0.105) * 9), 0.6f);
                ink = Glow; for (int i = 0; i < 9; i++) { double q = Math.PI * (0.85 + i / 8.0 * 1.3); Dot((int)Math.Round(gx + Math.Cos(q) * 7), (int)Math.Round(gy + Math.Sin(q) * 7), 0.9f); }
                ink = Hot; Line(gx, gy, gx + Math.Cos(w) * 7, gy + Math.Sin(w) * 7, 1f);
            }
            double steer = -now_ * 0.5;                               // wheel and gloves
            for (double q = 0; q < Math.PI * 2; q += 0.008)
            {
                double x = 65 + Math.Cos(q) * 43, y = 78 + Math.Sin(q) * 37;
                if (y < H) { ink = Silver; Set((int)x, (int)y, 0.95f); Set((int)x, (int)y + 1, 0.5f); Set((int)x, (int)y + 2, 0.25f); Set((int)x, (int)y + 3, 0.1f); }
            }
            foreach (double q in new[] { Math.PI * 1.22 + steer, Math.PI * 1.78 + steer }) { double x = 65 + Math.Cos(q) * 43, y = 78 + Math.Sin(q) * 37 + 2; ink = Hot; Bone(x - 3, y + 1, x + 3, y, 6.5, 0.8f); ink = Silver; for (int f = -1; f <= 1; f++) Set((int)(x + f * 3), (int)y - 3, 1f); ink = Glow; Bone(x, y + 5, x + (x < 65 ? -6 : 6), H + 4, 7, 0.35f); }
            ink = Glow;
        }

        // The radio itself, thirty dots high and playing.
        void PocketPeak(int x, int y, double s)
        {
            ink = Silver;
            Pill(x, y, 104, 18, 8, 0.50f); RoundFrame(x, y, 104, 18, 8, 1f);
            for (int i = 0; i < 100; i++) Set(x + 2 + i, y + 2, 0.75f);
            Ball(x + 11, y + 8.5, 6, 0.8f); ink = Glow;
            for (int i = 0; i < 26; i++) Dot((int)Math.Round(x + 11 + Math.Cos(i * 0.24) * 4), (int)Math.Round(y + 8.5 + Math.Sin(i * 0.24) * 4), 1f);
            Pill(x + 21, y + 2, 78, 14, 4, 0.02f);
            for (int b = 0; b < 25; b++) { int l = 1 + (int)(sound.Level[b] * 9); for (int j = 0; j < l; j++) { ink = j > 7 ? Hot : Glow; Rect(x + 24 + b * 3, y + 13 - j, 2, 1, 0.55f + 0.05f * j); } }
            ink = Glow;
        }

        // Hairpin bends up to the top; one light climbs.
        static readonly double[] BendX = { -8, 150, 226, 60, 34, 186, 206, 78, 60, 166, 178, 112, 106, 140, 132 };
        static readonly double[] BendY = { 60, 58, 53, 49, 45, 41, 37, 33.5, 30, 27, 24, 21.5, 18.5, 15.5, 12 };

        void HairpinShot(double s)
        {
            Stars(s, 40, 60, 0.9f); ShootingStar((s - 3.6) / 0.8, 70, 3);
            Place(middle, 0, -6, 0.34, 99, 1);
            for (int x = 0; x < W; x++) for (int y = 50; y < H; y++) if (draw[y * W + x] < 0.03f) { ink = Glow; Set(x, y, ((x + y) & 1) == 0 ? 0.10f : 0.03f); }
            double all = 0; for (int i = 1; i < BendX.Length; i++) all += Math.Abs(BendX[i] - BendX[i - 1]) * 0.5 + 14;
            double went = Ease(s / 6.6) * all * 1.02, sum = 0, cx = 0, cy = 0, way = 1;
            for (int i = 1; i < BendX.Length; i++)
            {
                double part = Math.Abs(BendX[i] - BendX[i - 1]) * 0.5 + 14, k = Math.Max(0, Math.Min(1, (went - sum) / part)), w = i < 6 ? 2 : 1.3;
                ink = Silver; Bone(BendX[i - 1], BendY[i - 1], BendX[i], BendY[i], w, 0.28f);
                for (int q = 0; q < 10; q++) { double u = q / 10.0; ink = Glow; Set((int)(BendX[i - 1] + (BendX[i] - BendX[i - 1]) * u), (int)(BendY[i - 1] + (BendY[i] - BendY[i - 1]) * u) - 1, (q + i + Count) % 4 == 0 ? 0.4f + 0.6f * Kick : 0.35f); }
                if (k > 0)
                {
                    double ex = BendX[i - 1] + (BendX[i] - BendX[i - 1]) * k, ey = BendY[i - 1] + (BendY[i] - BendY[i - 1]) * k;
                    ink = Hot; Line(BendX[i - 1], BendY[i - 1], ex, ey, 0.75f);               // its tail lights draw the road
                    cx = ex; cy = ey; way = Math.Sign(BendX[i] - BendX[i - 1]);
                }
                sum += part;
            }
            double near = 0.4 + cy / 64.0;
            ink = Silver; Ball(cx, cy - 1, 1 + near, 1f);
            for (int i = 2; i < 34 * near; i++) for (int j = (int)(-i * 0.2); j <= i * 0.2; j++) if (((i + j) & 1) == 0) Dot((int)(cx + way * i), (int)cy - 1 + j, (float)(0.8 * (1 - i / (34 * near))));
            Hut(204, 52, 0.7 + 0.3 * Kick, s, 0.8); Hut(16, 44, 0.7, s + 2, 0.6);
            Beacon(129, 11, 0.3 + 0.7 * Kick);
            for (int i = 0; i < 9; i++) Pine(6 + i * 31, 67, 9 + Hash(i) % 8, 0.6f);
        }

        // Up there: the engine is off, the radio plays, the valley glows and the sky dances.
        void ViewShot(double s)
        {
            Stars(s, 40, 70, 0.9f);
            for (int b = 0; b < 3; b++)                               // northern lights, moved by the music
                for (int x = 0; x < W; x++)
                {
                    double foot = 21 + b * 4 + Math.Sin(x * 0.022 + s * 0.35 + b * 2) * 8 + Math.Sin(x * 0.06 - s * 0.5) * 3, tall = 9 + 15 * sound.Level[(x / 9 + b * 7) % 32] + 5 * Math.Sin(x * 0.11 + s);
                    for (int y = (int)(foot - tall); y < foot; y++) { double v = (y - foot + tall) / tall; ink = b == 1 ? Hot : Glow; if (((x + y) & 1) == 0 || b == 0) Dot(x, y, (float)(v * v * (b == 1 ? 0.28 : 0.45) * (0.55 + 0.45 * Math.Sin(x * 0.35 + b)))); }
                }
            Place(range, 0, 18, 0.7, 99, 1);
            for (int i = 0; i < 150; i++)                             // the lights of the town far below
            {
                int h = Hash(i * 7 + 5), x = 118 + h % 138, y = 52 + (int)(h / 138 % 100 / 100.0 * 11);
                ink = i % 7 == 0 ? Hot : i % 3 == 0 ? Silver : Glow; Set(x, y, 0.35f + 0.4f * (float)Math.Abs(Math.Sin(s * 0.8 + i)) + (i % 5 == Count % 5 ? 0.3f * Kick : 0));
            }
            for (int x = 0; x < 152; x++)
            {
                int top = (int)(54 + Math.Pow(Math.Max(0, x - 108) / 44.0, 2.2) * 10 + (Rough(x * 0.2, 3) - 0.5) * 2);
                for (int y = top; y < H; y++) { ink = y == top ? Silver : Glow; Set(x, y, y == top ? 0.85f : 0.10f * (float)Rough(x * 0.2 + y * 0.4, 5)); }
            }
            Coupe(56, 46, 0);
            double nod = Kick * 1.2;                                  // two friends sit on the bonnet
            for (int q = 0; q < 2; q++)
            {
                double x = 76 + q * 10, y = 44;
                ink = Silver; Bone(x, y, x + 5, y + 1, 2.6, 0.6f); Bone(x + 5, y + 1, x + 6, y + 8, 2.2, 0.6f);
                ink = q == 0 ? Hot : Glow; Bone(x, y, x + 0.5, y - 7, 4.4, 0.85f);
                ink = Silver; Ball(x + 1 + nod * 0.5, y - 11 + nod, 2.7, 1f);
                if (q == 1) { ink = Glow; double up = s > 3 && s < 6 ? Ease((s - 3) / 0.5) : 0; Bone(x + 1, y - 6, x + 6, y - 5 - up * 7, 1.8, 0.85f); }
            }
            string[] note = { "  ##", "  # ", "  # ", "### ", "### " };
            for (int i = 0; i < 4; i++) { double k = Fraction(s * 0.28 + i / 4.0); ink = i % 2 == 0 ? Silver : Hot; Stamp(note, (int)(44 + Math.Sin(k * 7 + i) * 5 + i * 3), (int)(34 - k * 32), (float)(Math.Sin(k * Math.PI) * 0.9)); }
            ink = Silver; Rect(108, 34, 1, 22, 0.9f); ink = Hot;      // the flag stands here too
            for (int i = 1; i < 13; i++) Rect(108 + i, 34 + (int)Math.Round(Math.Sin(i * 0.6 - s * 7) * i / 9.0), 1, 7, 0.75f + 0.2f * (float)Math.Cos(i * 0.6 - s * 7));
            ink = Glow;
            if (s > 4.2) { double show = Ease((s - 4.2) / 0.7); var m = Logo(); int lx = 138, ly = 8; Clearing(m, lx, ly, 2); Chrome(m, lx, ly, show, 110 + (s - 4.5) * 130, 0, W); }
        }
    }
}
