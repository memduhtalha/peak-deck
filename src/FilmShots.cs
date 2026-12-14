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
                new Shot(3.8, TentShot), new Shot(4.4, StormShot), new Shot(4.6, LadderShot), new Shot(6.4, IceShot),
                new Shot(3.6, LedgeShot), new Shot(4.4, RidgeShot), new Shot(6.4, FlagShot),
                new Shot(8.3, s => { Around(s, true, 0.35); FilmEnd(s - 3.2, 138, 10); }) };
        }

        // Low over the valleys, towards the summit.
        void Approach(double s, double angle, double day)
        {
            Far(angle + s * 0.06, 250 - s * 25);
            Heaven(s, angle + Math.PI - 0.17, 0.06 + s * 0.006, 0.9, 0.5f);
            Clouds(s * 30, 1, 30, 0.45, 0.4f);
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
            Circle(from + s * 0.27, far, Summit + 1 + far * 0.05, 27);
            camYaw += 0.42 * Ease((s - 1.8) / 2.2);                 // makes room for the name
            Heaven(s, from + Math.PI + 0.95, 0.05, 0.95, 0.35f);
            Clouds(s * 30, 2, 24, 0.45, 0.4f);
            Land(s * 2, 1, 44, 50);
            SummitFlag(s, man);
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
            double shake = Math.Sin(s * 31) * 0.6, way = s * 36, flash = Math.Max(Strike(s - 1.15), Strike(s - 3.1));
            Dusk(60, 0, 0.5);
            if (flash > 0.04) { ink = Glow; for (int y = 0; y < 50; y++) for (int x = 0; x < W; x++) if (flash * 13 > Bayer[(y & 3) * 4 + (x & 3)]) Dot(x, y, (float)(0.5 * flash)); }
            if (flash > 0.3) Bolt(s < 2 ? 56 : 206, s < 2 ? 3 : 8, (float)flash);
            Place(massif, (int)(60 - s * 11), 6, 0.45 + 0.6 * flash, 99, 1);
            Clouds(-s * 130, 0, 30, 0.62, (float)(0.35 + 0.6 * flash));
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
            double p = s * 10.5, slip = s > 2.2 && s < 3.4 ? Math.Sin((s - 2.2) / 1.2 * Math.PI) * 13 : 0;      // the second one slips, the rope holds
            ink = Silver;                                             // the rope sags between them
            for (int i = 0; i <= 50; i++) { double k = i / 50.0; Dot((int)(72 - slip + (70 + slip) * k), (int)(slope(72 - slip) - 12 + (slope(142) - slope(72 - slip)) * k + Math.Sin(k * Math.PI) * Math.Max(0.5, 5 - slip * 0.5 + Math.Sin(p))), 0.8f); }
            HeadLamp(150, slope(142) - 25, -0.10, 70);
            Walker(142, slope(142) + 1, 1.12, slip > 3 ? 1.2 : p, 0.42 + slip * 0.02, 0, 0, 0, -0.24);
            if (slip > 1) Burst(66 - slip, slope(66), Fraction(s * 2.4), 15, 40, 14);
            Walker(70 - slip, slope(70 - slip) + 1, 0.98, p + 1.3, 0.40 + slip * 0.05, slip > 4 ? 2 : 0, 84 - slip, slope(84) - 14, -0.24);
            Blizzard(s, 170, 330, 52, 0.9f); Blizzard(s * 1.3 + 4, 40, 420, 80, 1f);
            for (int b = 0; b < 3; b++)                               // gusts of drifting snow
            {
                double x0 = W + 60 - Fraction(s * 1.1 + b / 3.0) * 420;
                ink = Silver;
                for (int i = 0; i < 90; i++) for (int j = 0; j < 3; j++) { int x = (int)x0 + i; if (((x + j) & 1) == 0) Dot(x, (int)(slope(x) - 3 - b * 7 - j * 2 + Math.Sin(i * 0.1 + s * 5) * 2), (float)(0.5 * Math.Sin(i / 90.0 * Math.PI))); }
            }
        }

        // A wall of ice. One blow after the other, then the axe breaks out.
        void IceShot(double s)
        {
            double fall = s < 2.9 ? 0 : s < 3.4 ? Math.Pow((s - 2.9) / 0.5, 2) * 62 : 62 - Ease((s - 4.1) / 2.3) * 60;
            double climbed = Math.Min(s, 2.9) * 26 - fall, swing = s > 2.9 ? Math.Sin((s - 2.9) * 3.4) * Math.Exp(-(s - 2.9) * 0.7) * 30 : 0;
            double jolt = s > 3.4 && s < 3.75 ? Math.Sin(s * 80) * 3.2 * (3.75 - s) / 0.35 : 0;
            Dusk(64, 0, 0.75);
            Clouds(s * 38, 2, 30, 0.55, 0.45f);
            Place(massif, -46, 4 + (int)(climbed * 0.12), 0.75, 99, 1);
            Place(range, 0, 26 + (int)(climbed * 0.2), 0.8, 99, 1);
            CloudSea(s * 3, 55 + (int)(climbed * 0.16));
            Birds(s * 3.4, -30, 16 + climbed * 0.15, 0.8f);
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
            double blow = s * 3.5, beat = Fraction(blow);
            bool loose = s > 2.9 && s < 4.1;
            double hang = swing < 0 ? swing * 0.3 : swing, x1 = 127 - Math.Abs(hang) + jolt, y1 = 40 + jolt + (loose ? 3 : Math.Sin(blow * Math.PI * 2) * 1.2);
            ink = Silver; for (int y = 0; y < y1 - 8; y++) Dot((int)(x1 + 4 + (136 - x1) * Math.Pow(1 - y / (y1 - 8), 2)), y, 0.85f);      // the rope from above
            double wall = edge(30), reach = beat < 0.55 ? Ease(beat / 0.55) : 1, left = (int)blow % 2 == 0 ? reach : 0, right = 1 - left;
            IceClimber(x1, y1, 1.15, loose ? -1 : left, right, wall, edge(y1 + 13), s);
            if (!loose && beat > 0.5) { Burst(wall, 18, (beat - 0.5) * 2, 13, 16, (int)blow); ink = Silver; if (beat < 0.6) Glare(wall, 18, 6, 0.9f); }
            if (s > 2.9 && s < 3.9) for (int i = 0; i < 44; i++)      // broken ice tumbles down with him
            { int h = Hash(i * 7); double k = (s - 2.9) * (1.1 + h % 5 * 0.2); ink = i % 3 == 0 ? Glow : Silver; Rect((int)(wall - 2 - h % 46 * k), (int)(14 + h % 20 + k * k * 52), 1 + h % 2, 1 + h % 2, 0.95f); }
            ink = Silver;                                             // loose snow pours down the wall
            for (int i = 0; i < 150; i++)
            {
                int h = Hash(i * 23 + 9), lane = i % 3; double k = Fraction(h % 101 / 101.0 + s * (1.3 + h % 4 * 0.15)), y = k * 78 - 8, gush = 0.35 + 0.65 * Math.Max(0, Math.Sin(s * 2.1 + lane * 2));
                Dot((int)(168 + lane * 31 + (h / 101 % 9 - 4) * (0.6 + k) + Math.Sin(y * 0.2 + lane) * 3), (int)y, (float)(0.9 * gush));
            }
            Blizzard(s, 36, 24, loose ? -110 : 44, 0.6f);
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
            Clouds(s * 44, 2, 30, 0.6, 0.5f);
            Place(massif, -56 - (int)(s * 5), 2, 0.6, 99, 1); Place(range, -(int)(s * 8), 20, 0.75, 99, 1);
            Birds(s * 3.2, 40, 9, 0.8f);
            double rise = Ease((s - 1.0) / 0.5), slip = s > 0.5 && s < 0.7 ? 3 : 0;
            if (rise > 0) Face(120 + Math.Sin(s * 4) * 1.5, 86 - rise * 52 + Math.Sin(s * 8) * 0.8, s * 2, (s - 1.7) / 0.8, false);
            for (int x = 0; x < W; x++)
            {
                int top = 48 + (int)Math.Round(Math.Sin(x * 0.045) * 1.5 + Rough(x * 0.15, 5) * 3);
                for (int y = top; y < H; y++) { double v = 0.95 - (y - top) * 0.07 - 0.35 * Rough(x * 0.12 + y * 0.3, 15); ink = y < top + 7 ? Silver : Glow; Set(x, y, (float)Math.Max(0.06, v)); }
            }
            Glove(62, 49 + (1 - Ease((s - 0.15) / 0.13)) * 24 + slip, false, s);
            Glove(176, 49 + (1 - Ease((s - 0.55) / 0.13)) * 24, true, s);
            Burst(62, 47, (s - 0.22) / 0.6, 22, 60, 3); Burst(178, 47, (s - 0.62) / 0.6, 22, 60, 4); Burst(120, 47, (s - 1.0) / 0.7, 30, 70, 5);
            Blizzard(s, 46, 90, 20, 0.7f);
        }

        void Glove(double x, double y, bool axe, double s)
        {
            if (y > 70) return;
            if (axe) { ink = Silver; Bone(x - 20, y - 17, x + 15, y + 4, 2, 0.9f); Bone(x - 20, y - 17, x - 30, y - 5, 2, 1f); Bone(x - 20, y - 17, x - 13, y - 21, 3, 0.8f); }
            ink = Glow; Bone(x - 13, y - 9, x + 13, y - 9, 5, 0.5f); ink = Silver; Bone(x - 13, y - 11, x + 13, y - 11, 1.5, 0.8f);      // the cuff behind the edge
            ink = Hot; Bone(x - 11, y - 4, x + 12, y - 4, 7, 0.55f);
            for (int f = 0; f < 4; f++)                               // four fingers, rounded by the light
            {
                double fx = x - 11.5 + f * 7.6, tip = y + 5 - Math.Abs(f - 1.3) * 1.6;
                ink = Hot; Bone(fx, y - 4, fx, tip, 6.8, 0.48f); Bone(fx - 1, y - 4, fx - 1, tip - 1, 3.4, 0.80f); Bone(fx - 1.5, y - 5, fx - 1.5, tip - 3, 1, 1f);
                Rect((int)(fx + 3), (int)y - 2, 1, (int)(tip - y + 3), 0.10f);
                ink = Silver; Rect((int)fx - 2, (int)tip, 4, 2, 0.6f); Rect((int)fx - 2, (int)y - 4, 4, 1, 0.75f);
            }
            ink = Hot; Bone(x + 17, y + 3, x + 14, y - 4, 5.5, 0.6f); Bone(x + 16, y + 2, x + 14, y - 3, 2, 0.95f);
            ink = Glow;
        }

        // The last metres along the crest, small in front of a huge sun.
        void RidgeShot(double s)
        {
            Dusk(64, 0, 1);
            double sy = 35 - s * 2.6;
            Rays(172, sy, 27, s * 3, 0.55f);
            SunDisc(172, sy, 26 + Kick, 0.9f, Hot);
            Clouds(s * 62, 4, 44, 0.62, 0.55f);
            Place(range, (int)(-s * 5), 24, 0.6, 99, 1);
            CloudSea(s * 4, 52);
            Func<double, double> crest = x => x < 172 ? 60 - Math.Pow(Math.Max(0, x) / 172, 1.5) * 24 + (Rough(x * 0.09, 33) - 0.5) * 5 * Math.Min(1, (172 - x) / 20) : 36 + (x - 172) * 0.62 + (Rough(x * 0.12, 34) - 0.5) * 7 * Math.Min(1, (x - 172) / 12);
            for (int x = 0; x < W; x++)
            {
                int top = (int)Math.Round(crest(x));
                for (int y = top; y < H; y++) { ink = y == top ? Silver : Glow; Set(x, y, y == top ? 0.9f : (float)(0.03 + (x < 172 ? 0.24 : 0.05) * Math.Max(0, Rough(x * 0.1 + (y - top) * 0.25, 8) - 0.45) * 2)); }
            }
            for (int i = 0; i < 170; i++)                             // the wind tears snow off the crest
            {
                int h = Hash(i * 11 + 1); double k = Fraction(h % 97 / 97.0 + s * 1.7), x = 60 + h % 112 + k * 70;
                ink = Silver; Dot((int)x, (int)(crest(60 + h % 112) - k * 9 - Math.Sin(k * 8 + i) * 1.5), (float)(0.7 * (1 - k)));
            }
            double way = Math.Min(1, s / 2.9), at = 72 + 99 * way;
            for (int q = 3; q >= 1; q--)                              // the whole rope team
            {
                double own = Math.Min(1.0 - q * 0.11, (s - q * 0.42) / 2.9), b = 72 + 99 * own; bool here = own >= 1.0 - q * 0.11;
                Walker(b, crest(b) + 1 - (here ? Math.Abs(Math.Sin(s * 9 + q)) * 2 : 0), 0.58, here ? 0.2 : s * 12 + q, here ? 0 : 0.26, here ? 1 : 0, 0, 0, -0.2);
            }
            Walker(at, crest(at) + 1 - (way < 1 ? 0 : Math.Abs(Math.Sin(s * 9)) * 2.5), 0.64, way < 1 ? s * 12 : 0, 0.26 * (1 - Ease((s - 2.8) / 0.2)), way < 1 ? 0 : 1, 0, 0, -0.2 * (way < 1 ? 1 : 0));
            Birds(s * 3 + 2, 0, 10, 0.8f);
            Blizzard(s, 50, 150, 16, 0.6f);
        }

        // The flag goes up.
        void FlagShot(double s)
        {
            double hit = s > 0.75 && s < 1.1 ? Math.Sin(s * 90) * 2.5 * (1.1 - s) / 0.35 : 0;
            Panorama(s, 0.85 + s * 0.07, 0.62, 46);                    // the whole world turns around them
            for (int x = 20; x < 238; x++)
            {
                int top = (int)Math.Round(51 + hit + Math.Pow(Math.Abs(x - 122) / 100.0, 1.8) * 14 + (Rough(x * 0.13, 51) - 0.5) * 3);
                for (int y = top; y < H; y++) { double v = 0.9 - (y - top) * 0.05 - 0.42 * Ease((x - 120 - (y - top) * 1.4 + Rough(y * 0.4, 53) * 26) / 34) - 0.4 * (Rough(x * 0.1 + y * 0.22, 52) - 0.4); ink = v > 0.3 ? Silver : Glow; Set(x, y, (float)Math.Max(0.08, y == top ? 1 : v)); }
            }
            // he lifts the pole, rams it into the snow, the cloth unrolls
            double lift = s < 0.62 ? Ease(s / 0.4) * 11 : 11 * (1 - Ease((s - 0.62) / 0.12)), open = Ease((s - 0.95) / 0.6), up = s > 1.9 ? 1 : 0;
            int px = 126, foot = (int)(52 - lift + hit);
            ink = Silver; Rect(px, foot - 51, 2, 52, 0.95f); Rect(px - 1, foot - 52, 4, 2, 1f);
            if (open > 0) Banner(px + 2, foot - 49, 66, 27, s * 1.6, open);
            else { ink = Hot; Bone(px + 3, foot - 47, px + 3, foot - 26, 4, 0.85f); }
            double hop = up > 0 ? Math.Abs(Math.Sin((s - 1.9) * 9.5)) * 5 : 0;
            Walker(110, 52 + hit - hop, 1.22, up > 0 ? 0.2 : 0, 0.06, up > 0 ? 1 : 2, px, foot - 22, 0);
            for (int q = 0; q < 2; q++)                               // the others run up and cheer too
            {
                double go = s - 1.3 - q * 0.5; if (go < 0) continue;
                double run = Math.Min(1, go / 1.05), x = 14 + run * (70 - q * 26), h = run >= 1 ? Math.Abs(Math.Sin(go * 9 + q)) * 4 : 0;
                Walker(x, 52 + Math.Pow(Math.Abs(x - 122) / 100.0, 1.8) * 14 - h, 1.1 - q * 0.06, run >= 1 ? 0.2 : s * 13, run >= 1 ? 0 : 0.3, run >= 1 ? 1 : 0, 0, 0, run >= 1 ? 0 : -0.15);
            }
            for (int i = 0; i < 150 && s > 2.1; i++)                  // confetti, why not
            {
                int h = Hash(i * 17 + 5); double k = (s - 2.1) * (0.5 + h % 5 * 0.12), a = -0.35 - h % 100 / 45.0, f = 30 + h / 100 % 34;
                ink = i % 3 == 0 ? Hot : i % 3 == 1 ? Silver : Glow;
                k = 4 * Fraction(k / 4); Rect((int)(112 + Math.Cos(a) * f * (1 - Math.Exp(-k * 2.2)) * 2.4), (int)(30 + Math.Sin(a) * f * (1 - Math.Exp(-k * 2.2)) * 1.1 + k * k * 4), Math.Sin(s * 14 + i) > 0 ? 2 : 1, 1, 0.95f);
            }
            Burst(px, 51, (s - 0.72) / 0.7, 30, 110, 9);
            Blizzard(s, 34, 110, 14, 0.6f);
        }

        // ================= Downhill =================
        Shot[] Downhill()
        {
            return new[] {
                new Shot(5.6, s => { Far(2.2 + s * 0.08, 215 - s * 21); Heaven(s, 2.2 + Math.PI - 0.17, 0.10, 0.8, 0.2f); Clouds(s * 34, 1, 28, 0.45, 0.4f); Land(s, 1, 56, 0); Helicopter(-40 + s * 70, 53 - Ease(s / 4) * 34 + Math.Sin(s * 5), 0.45 + s * 0.06, s); FilmTitle(2, s); }),
                new Shot(3.8, DropShot),
                new Shot(2.0, s => { Dusk(64, 0, 0.9); Rays(210, 14, 11, s * 3, 0.5f); SunDisc(210, 14, 10, 0.95f, Hot); Clouds(s * 90, 2, 34, 0.55, 0.45f); Place(middle, -(int)(s * 14), 8, 0.6, 99, 1); Face(128 - s * 4, 33 + Math.Sin(s * 5) * 1.5, s * 2, (s - 0.25) / 0.7, s > 1.0); Blizzard(s, 80, 190, 30, 0.8f); }),
                new Shot(5.4, s => CarveShot(s, false)), new Shot(4.6, ForestRun), new Shot(5.6, DiveShot), new Shot(4.2, JumpShot),
                new Shot(5.6, s => CarveShot(s, true)), new Shot(6.2, StopShot) };
        }

        void Helicopter(double x, double y, double k, double s)
        {
            ink = Silver;
            Bone(x - 26 * k, y - 3 * k, x - 4 * k, y - 1 * k, 3 * k, 0.6f);                              // tail
            Bone(x - 27 * k, y - 8 * k, x - 25 * k, y - 1 * k, 2 * k, 0.8f);
            double tail = s * 31; Line(x - 27 * k - Math.Cos(tail) * 5 * k, y - 5 * k - Math.Sin(tail) * 5 * k, x - 27 * k + Math.Cos(tail) * 5 * k, y - 5 * k + Math.Sin(tail) * 5 * k, 0.6f);
            for (int j = (int)(-8 * k); j <= 8 * k; j++) { double w = 14 * k * Math.Sqrt(Math.Max(0, 1 - j * j / (66 * k * k))); for (int i = (int)-w; i <= w; i++) { ink = j < -1 && i > 3 * k ? Glow : Hot; Set((int)x + i, (int)y + j, ink == Glow ? (Math.Abs(i - 8 * k) < 0.6 ? 0.1f : 0.85f) : j == (int)(3 * k) ? 0.3f : 0.95f - 0.045f * (j + 8)); } }
            if (k > 0.7)                                              // the open door, the pilot
            {
                ink = Silver; Rect((int)x - 9, (int)y - 5, 10, 8, 0.75f); Rect((int)x - 8, (int)y - 4, 8, 7, 0.06f); Ball(x + 7, y - 3, 1.8, 0.9f);
                ink = Hot; Rect((int)x + 5, (int)y - 1, 4, 2, 0.8f);
            }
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
            Panorama(s, 2.6 + s * 0.16, 3.1, 40);
            for (int x = 0; x < W; x++)
            {
                int top = (int)Math.Round(54 - 4 * Math.Exp(-Math.Pow((x - 130) / 60.0, 2)) + Math.Max(0, x - 170) * 0.14 + (Rough(x * 0.12, 15) - 0.5) * 2);
                for (int y = top; y < H; y++) { double v = 1 - (y - top) * 0.06 - 0.5 * Rough(x * 0.1 + y * 0.3, 16); ink = v > 0.36 ? Silver : Glow; Set(x, y, (float)Math.Max(0.08, v)); }
            }
            double bob = Math.Sin(s * 5) * 1.3, away = Math.Max(0, s - 2.3), hx = 118 - 190 * Math.Pow(1 - Ease(s / 0.7), 2) - away * away * 95, hy = 17 + bob - away * away * 11;
            Helicopter(hx, hy, 1, s);
            for (int q = 1; q >= 0; q--)                              // two of them, one after the other
            {
                double own = s - 0.75 - q * 0.6; if (own < -0.3) continue;
                double air = Math.Max(0, Math.Min(1, own / 0.42)), go = Math.Max(0, own - 0.75), x1 = 128 + 10 * air + go * go * 100, y0 = 30 + bob + (49 - 30 - bob) * air * air;
                coat = q == 0 ? Hot : Glow;
                Skier(x1, y0 + Math.Max(0, x1 - 170) * 0.14, 1, own <= 0 ? -0.1 : go > 0 ? 0.2 : Math.Sin(air * 3) * 0.25, go > 0 ? 0.9 : Math.Max(0.2, 0.9 - Math.Abs(own - 0.5) * 1.6), go > 0 ? Math.Sin(own * 16) * 3 : 0);
                Burst(x1, 51, (own - 0.4) / 0.6, 26, 70, 2 + q);
                ink = Silver;
                for (int i = 0; i < 40 && go > 0; i++) { int h = Hash(i * 7 + q); double k = Fraction(h % 61 / 61.0 + s * 4); Dot((int)(x1 - 12 - k * 34), (int)(50 - Math.Sin(k * 3) * (3 + h % 9)), (float)(1 - k)); }
            }
            coat = Hot;
            ink = Silver;                                             // the rotor blows the snow away
            for (int i = 0; i < 190; i++) { int h = Hash(i * 5 + 2); double k = Fraction(h % 89 / 89.0 + s * 2.8); int way = h % 2 == 0 ? 1 : -1; Dot((int)(hx + way * (10 + k * 110)), (int)(51 - Math.Sin(k * 3) * (4 + h % 12)), (float)(0.8 * (1 - k) * Math.Max(0, 1 - away))); }
        }

        // Down the slope with a plume of snow behind; hunted: an avalanche follows.
        void CarveShot(double s, bool hunted)
        {
            double way = s * (hunted ? 226 : 182), quake = hunted ? Math.Sin(s * 47) * 1.5 : 0;
            Dusk(64, 0, 0.85);
            Rays(46, 12, 10, s * 2, 0.45f); SunDisc(46, 12, 9, 0.95f, Hot); Clouds(way * 0.12, 1, 26, 0.4, 0.35f);
            Place(massif, (int)(70 - s * 9), (int)(-6 - s * 1.5 + quake * 0.5), 0.55, 99, 1); Place(middle, (int)(20 - s * 18), (int)(6 - s * 1.5 + quake * 0.5), 0.65, 99, 1);
            TownLights(120, W, 50, 63, 46, s, 5);
            Func<double, double> slope = x => 30 + x * 0.135 + Math.Sin((x + way) * 0.045) * 2.2 + Math.Sin((x + way) * 0.019) * 2.5 + quake;
            for (int n = 0; n < 20; n++)                              // trees far down the slope
            {
                double x = Fraction(n / 20.0 + Hash(n) % 50 / 1100.0 - way * (0.5 + n % 2 * 0.2) / 330) * 330 - 30;
                if (x > -14 && x < W + 14) Pine((int)x, (int)slope(x) + 1, 8 + n % 2 * 5 + Hash(n + 9) % 7, 0.4f + n % 2 * 0.25f);
            }
            for (int x = 0; x < W; x++)
            {
                int top = (int)Math.Round(slope(x));
                for (int y = top; y < H; y++)
                {
                    double v = 0.86 - (y - top) * 0.018 - 0.5 * Rough((x + way) * 0.06 + (y - top) * 0.15, 7) - (Math.Abs(Fraction((x + way) / 190 + (y - top) * 0.02) - 0.5) < 0.06 ? 0.3 : 0);
                    ink = v > 0.30 ? Silver : Glow; Set(x, y, (float)(y == top ? 1 : Math.Max(0.07, ((x + y + (int)way) & 1) == 0 ? v : v * 0.6)));
                }
            }
            double turn = Math.Sin(s * 4.6), at = hunted ? 172 + Math.Sin(s * 2.1) * 16 : 160 + turn * 14, deep = hunted ? 0.95 : 0.55 + 0.4 * Math.Abs(turn);
            double lean = Math.Atan(0.135 + Math.Cos((at + way) * 0.045) * 0.09), hop = Math.Max(0, Math.Sin(s * 3.1 + 1) - 0.62) * 46, y0 = slope(at) - hop;
            ink = Silver;
            for (int i = 0; i < 240; i++)                             // the plume
            {
                int h = Hash(i * 17 + 3); double k = Fraction(h % 101 / 101.0 + s * 3.6), far = k * (74 + 34 * Math.Abs(turn));
                if (hop < 1.5) Dot((int)(at - 8 - far), (int)(slope(at - 8 - far) - Math.Sin(k * 2.6) * (4 + h % 13) * (0.7 + 0.6 * Math.Abs(turn))), (float)(0.95 * (1 - k)));
            }
            if (hunted) Avalanche(s, slope);
            else                                                      // the other one will not be beaten
            {
                double own = Math.Sin(s * 4.1 + 2), x = 62 + s * 7 + own * 12, up = Math.Max(0, Math.Sin(s * 3.1 + 0.2) - 0.62) * 40;
                coat = Glow; Skier(x, slope(x) - 2 - up, 0.95, Math.Atan(0.135) + own * 0.12 - up * 0.012, 0.6 + 0.3 * Math.Abs(own), own * 3); coat = Hot;
                ink = Silver;
                for (int i = 0; i < 70 && up < 1; i++) { int h = Hash(i * 13 + 1); double k = Fraction(h % 97 / 97.0 + s * 3.4); Dot((int)(x - 8 - k * 48), (int)(slope(x - 8 - k * 48) - Math.Sin(k * 2.6) * (3 + h % 9)), (float)(0.9 * (1 - k))); }
            }
            ink = Silver;
            for (int i = 0; i < 5 && hop > 2; i++) Line(at - 20 - i * 5, y0 - 12 + i * 4, at - 38 - i * 7, y0 - 14 + i * 4, 0.6f);
            Skier(at, y0 - 2, 1.15, lean + turn * 0.14 - hop * 0.015, hop > 2 ? 1 : deep, turn * 3);
            for (int n = 0; n < 3; n++)                               // trees rush by close to the camera
            {
                double x = W + 60 - Fraction(way * 1.7 / 1000 + n / 3.0 + n * 0.07) * 1000;
                for (int g = 2; g >= 0; g--) if (x > -50 && x < W + 30) Pine((int)x + g * 5, H + 5, 50 + n * 6, 0.85f - g * 0.3f);      // blurred by the speed
            }
            Blizzard(s, 50, hunted ? 420 : 340, -34, 0.6f);
        }

        void Avalanche(double s, Func<double, double> slope)
        {
            double front = 14 + s * 27 + Math.Sin(s * 5) * 4 - Math.Max(0, s - 4.5) * 70;
            for (int n = 0; n < 46; n++)
            {
                int h = Hash(n * 23 + 5);
                double x = front - h % 100 * 1.45 + Math.Sin(s * 7 + n) * 6, r = 5 + h % 11 + Math.Sin(s * 9 + n * 2) * 2.4, y = slope(x) - r * 0.4 - h / 100 % 15 - Math.Max(0, front - x) * 0.13;
                for (int j = (int)-r; j <= r; j++)
                    for (int i = (int)-r; i <= r; i++)
                    {
                        double d = (i * i + j * j) / (r * r);
                        if (d > 1) continue;
                        double v = 0.20 + 0.75 * Math.Max(0, 1 - ((i + r * 0.35) * (i + r * 0.35) + (j + r * 0.5) * (j + r * 0.5)) / (r * r));
                        ink = v > 0.42 ? Silver : Glow; Set((int)x + i, (int)y + j, (float)(d > 0.82 && ((i + j) & 1) == 0 ? v * 0.4 : v));
                    }
            }
            for (int i = 0; i < 4; i++)                               // it takes whole trees along
            {
                double k = Fraction(s * 1.1 + i / 4.0), w = s * 9 + i * 2, c = Math.Cos(w), n = Math.Sin(w), x = front - 20 + k * 44, y = slope(x) - Math.Sin(k * Math.PI) * 26 - 3;
                ink = Glow; Bone(x - c * 8, y - n * 8, x + c * 8, y + n * 8, 1.6, 0.9f);
                for (int b = -2; b < 3; b++) Bone(x + c * b * 3, y + n * b * 3, x + c * b * 3 - n * (5 - b), y + n * b * 3 + c * (5 - b), 1, 0.7f);
            }
            ink = Silver;
            for (int i = 0; i < 160; i++) { int h = Hash(i * 3 + (int)(s * 30) * 5); Dot((int)(front + 4 + h % 34), (int)(slope(front + h % 34) - h / 40 % 28), 0.8f); }
            for (int i = 0; i < 16; i++) { int h = Hash(i * 9 + 4); double k = Fraction(h % 50 / 50.0 + s * 2.6), x = front + 2 + k * 30; ink = Silver; Ball(x, slope(x) - Math.Abs(Math.Sin(k * 9)) * 9 * (1 - k) - 2, 1.5 + h % 3, 0.95f); }
            ink = Glow;
        }

        // What the skier sees: the valley rushes up.
        void DiveShot(double s)
        {
            double far = 8 + s * 20 + s * s * 2.4, an = 2.2 + Math.Sin(s * 1.9) * 0.10;
            camX = World.Top + Math.Cos(an) * far; camY = World.Top + Math.Sin(an) * far;
            double ahead = 0; for (int i = 0; i < 5; i++) ahead = Math.Max(ahead, Ground(camX + Math.Cos(an) * i * 2.5, camY + Math.Sin(an) * i * 2.5));
            camH = ahead + 3.2 + Math.Abs(Math.Sin(s * 5)) * 0.5; camYaw = an + Math.Cos(s * 1.9) * 0.22; camRow = 12 + Math.Sin(s * 19) * 1.2;
            Heaven(s, an + 0.35, 0.06, 0.8, 0);
            Land(s, 1, 34, 0);
            SpeedLines(128, 20, s, 2.6, 110, 0.75f);
            SkiTips(s, Math.Cos(s * 1.9) * 15);
        }

        // Two somersaults in front of the moon.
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
            Clouds(s * 40, 8, 40, 0.5, 0.45f);
            Place(middle, -60 - (int)(s * 6), 12, 0.5, 99, 1); Place(range, -(int)(s * 12), 26, 0.75, 99, 1);
            TownLights(70, 250, 55, 63, 80, s, 9); Hut(150, 60, 0.9, s, 0.9); Hut(206, 61, 0.8, s + 1, 0.8); Hut(96, 61, 0.7, s + 2, 0.7);
            ink = Silver; Line(W, 12, 60, 50, 0.45f);                 // the cable car goes home
            for (int q = 0; q < 2; q++) { double u = Fraction(s * 0.16 + q * 0.5), x = W - u * 196, y = 12 + u * 38; ink = Silver; Rect((int)x, (int)y, 1, 4, 0.8f); Rect((int)x - 5, (int)y + 4, 11, 7, 0.7f); ink = Hot; Rect((int)x - 4, (int)y + 5, 4, 3, 1f); Rect((int)x + 1, (int)y + 5, 4, 3, 1f); }
            for (int i = 0; i < 24; i++) Pine(i * 12 + Hash(i) % 7 - 4, 67, 8 + Hash(i * 3) % 11, 0.65f);
            for (int x = 0; x < 52; x++)                              // the kicker, built of blocks of snow
            {
                int top = x < 34 ? 49 - x / 17 : (int)(47 - (x - 34) * (x - 34) * 0.036);
                for (int y = top; y < H; y++) { double v = 0.9 - (y - top) * 0.035 - ((y - top) % 6 == 5 || (x + (y - top) / 6 % 2 * 5) % 11 == 0 ? 0.35 : 0) - (x > 47 ? 0.3 : 0); ink = v > 0.5 ? Silver : Glow; Set(x, y, (float)(y == top ? 1 : Math.Max(0.1, v))); }
            }
            double k = s < 0.45 ? 0 : (s - 0.45) / 3.4, x0 = 34 + k * 196, y0 = 41 - Math.Sin(Math.Min(1, k * 1.06) * Math.PI) * 27 + k * 10, roll = -Ease((k - 0.08) / 0.72) * Math.PI * 4;
            if (s < 0.45) { x0 = -30 + s / 0.45 * 64; y0 = 46; }
            for (int g = 3; g >= 1; g--)                              // fading images mark the arc
            {
                double q = k - g * 0.055; if (q < 0.04) continue;
                ink = Silver; for (int i = 0; i < 14; i++) { int h = Hash(i + g * 31); Dot((int)(34 + q * 196 + h % 17 - 8), (int)(41 - Math.Sin(Math.Min(1, q * 1.06) * Math.PI) * 24 + q * 10 + h / 17 % 13 - 2), 0.75f / g); }
            }
            Skier(x0, y0, 1.15, roll - 0.2, k > 0.1 && k < 0.75 ? 1.1 : 0.75, Math.Sin(s * 9) * 2);
            Burst(48, 40, (s - 0.4) / 0.7, 26, 90, 5); Burst(x0, 60, (s - 3.75) / 0.45, 24, 70, 6);
            Blizzard(s, 40, 120, 20, 0.6f);
        }

        // Sideways into the stop: the snow flies into the lens, and the summit comes out behind it.
        void StopShot(double s)
        {
            Dusk(64, 0, 1);
            Rays(34, 9, 8, s, 0.5f);
            Place(range, 0, 22, 0.7, 99, 1); Place(massif, -40, 0, 0.95, 99, 1);
            Beacon(34, massif.Top[74] - 1, 0.4 + 0.6 * Kick);
            Clouds(s * 26, 2, 26, 0.45, 0.4f); Hut(228, 53, 0.9, s, 1);
            ink = Silver; Rect(63, 33, 2, 22, 0.8f); Rect(168, 33, 2, 22, 0.8f); Pennants(64, 34, 168, 34, 3, s);
            for (int x = 0; x < W; x++)
                for (int y = 53 + (int)(Math.Sin(x * 0.02) * 2); y < H; y++) { ink = y < 57 ? Silver : Glow; Set(x, y, (float)Math.Max(0.1, 0.95 - (y - 52) * 0.08)); }
            double k = Ease(s / 0.8), x0 = -30 + k * 232;
            for (int q = 0; q < 7; q++) Walker(72 + q * 14, 55 - Math.Abs(Math.Sin(s * 8 + q * 1.3)) * 4, 0.52 + q % 3 * 0.05, 0.2, 0, 1, 0, 0, 0);      // everybody came to see it
            Skier(x0, 53, 1.3, s < 0.8 ? -0.35 : -0.35 * (1 - Ease((s - 0.8) / 0.2)), s < 0.8 ? 0.95 : 0.95 - 0.75 * Ease((s - 1.6) / 0.3), s > 1.9 ? -7 * Math.Abs(Math.Sin(s * 6)) : 0);
            double wall = s < 0.55 ? 0 : s < 1.05 ? Ease((s - 0.55) / 0.35) : 1 - Ease((s - 1.15) / 0.8);
            if (wall > 0)
            {
                ink = Silver;
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    double near = Rough(x * 0.05 + y * 0.021 + 3, 61) * 0.55 + (Hash(x * 91 + y * 7) & 255) / 255.0 * 0.5 + (s > 1.05 ? 0 : Math.Abs(x - x0) / 420);
                    if (near < wall * 1.12) Set(x, (y + (int)(Math.Max(0, s - 1.15) * 22)) % H, 0.72f + (Hash(x + y * 300) & 63) / 230f);
                }
            }
            Firework(s, 2.0, 196, 16, 17, Hot); Firework(s, 2.7, 230, 22, 14, Glow); Firework(s, 3.5, 204, 12, 18, Glow); Firework(s, 4.2, 234, 18, 15, Hot);
            FilmEnd(s - 2.1, 66, 1);
            Blizzard(s, 44, 20, 26, 0.7f);
        }

        // ================= Flight of the eagle =================
        Shot[] Eagle()
        {
            return new[] {
                new Shot(5.6, s => { Approach(s, 5.3, 1); CloudSea(s * 4, 58); EagleSide(-60 + s * 62, 50 - s * 5, 0.4 + s * 0.05, Flap(s, 11), false); FilmTitle(3, s); }),
                new Shot(3.0, EagleHead), new Shot(3.4, EagleSun), new Shot(9.0, EagleChase), new Shot(3.6, EagleDive), new Shot(5.4, EagleLake), new Shot(9.0, EagleHome) };
        }

        void EagleHead(double s)
        {
            // the land rushes by behind it
            camX = World.Top + 70; camY = World.Top - 70 + s * 46; camYaw = 2.5; camRow = 22; camH = Math.Max(62, Ground(camX, camY) + 14);
            Heaven(s * 2, 2.1, 0.07, 0.9, 0); Clouds(s * 90, 1, 26, 0.5, 0.4f); Land(s, 0.75, 50, 0);
            double cry = Math.Max(0, Math.Sin(Part(s, 1.25, 1.0) * Math.PI)), cx = 108 + Math.Sin(s * 2.6) * 3, cy = 29 - cry * 4 + Math.Sin(s * 7) * 1.2;
            EagleHeadAt(cx, cy, cry, s * 2, s > 0.7 && s < 0.8);
            if (cry > 0.2) for (int r = 0; r < 4; r++) { double far = 12 + r * 14 + s * 110 % 14; ink = Silver; for (int i = -16; i <= 16; i++) Dot((int)(cx + 40 + Math.Cos(i * 0.028) * far), (int)(cy + 6 + Math.Sin(i * 0.028) * far), (float)(cry * 0.8 * (1 - far / 80))); }
            Blizzard(s, 70, 300, 20, 0.7f);
        }

        void EagleHeadAt(double cx, double cy, double cry, double s, bool wink)
        {
            // neck and breast: rows of feathers in the wind
            for (int y = 8; y < H; y++)
                for (int x = Math.Max(0, (int)cx - 68); x < Math.Min(W, cx + 62); x++)
                {
                    double dx = x - cx, dy = y - cy, head = Math.Sqrt(dx * dx + dy * dy * 1.15), back = cx - 19 - Math.Max(0, y - 30) * 1.05, front = cx + 15 + Math.Max(0, y - 40) * 0.85;
                    if (head > 21 && !(y > cy && x > back && x < front)) continue;
                    // feathers lie over each other like shingles, small on the head and large on the breast
                    double fh = y < cy + 8 ? 3.4 : 5.6, fw = fh * 1.5, yy = (y + dx * 0.25 + 40) / fh, line = Math.Floor(yy), u = (x + Math.Sin(y * 0.4 + s * 6) * 0.8) / fw + (((int)line & 1) == 0 ? 0 : 0.5), fx = Fraction(u) - 0.5, tip = yy - line + fx * fx * 2.2;
                    double v = 0.30 + 0.55 * Math.Min(1, tip) - (tip > 1 ? 0.55 : 0) - (Math.Abs(fx) < 0.07 ? 0.10 : 0) + 0.28 * Math.Max(0, 1 - (dx + 8) * (dx + 8) / 500 - (dy + 12) * (dy + 12) / 400) - (dx > 6 && dy > 8 ? 0.12 : 0);
                    if (y > 46 + Math.Sin(x * 0.7) * 2) { ink = Glow; v *= 0.9; } else ink = Silver;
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
            ink = Hot; if (!wink) Ball(cx + 6, cy - 4, 4.2, 1f); ink = Silver;
            if (wink) Bone(cx + 2, cy - 4, cx + 10, cy - 4, 2, 0.5f); else { Ball(cx + 7, cy - 4, 2, 0.02f); Set((int)cx + 6, (int)cy - 6, 1f); }
            Bone(cx - 1, cy - 10, cx + 14, cy - 7, 2.4, 0.15f);      // the stern brow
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
                for (int f = 0; f < 5; f++) Line(ex + (5 - f * 3) * k, ey, tx + (2 - f * 2.4) * k, ty + up * f * 1.6 * k, v * (f % 2 == 0 ? 1.4f : 0.6f));       // quills
                if (k < 0.8) continue;
                for (int f = 0; f < 5; f++) Line(x + (4 - f * 3.2) * k, y - up * 1.5 * k, ex + (4 - f * 3.6) * k, ey + up * 1.2 * k, v * (f % 2 == 0 ? 1.25f : 0.4f));
                for (int f = 0; f < 5; f++)                           // the spread fingers of the wing
                {
                    double fx = tx + (3 - f * 1.9) * k, w = (up >= 0 ? -1 : 1) * (Math.PI / 2 + 0.27 * (f - 1));
                    Bone(fx, ty, fx + Math.Cos(w) * 5 * k, ty + Math.Sin(w) * (6 - f * 0.6) * k * (0.3 + 0.7 * Math.Abs(up)), 0.9 * k, v * 1.5f);
                }
            }
            ink = Glow; Polygon(new[] { x - 10 * k, x - 21 * k, x - 22 * k, x - 20 * k, x - 9 * k }, new[] { y - 1.5 * k, y - 4 * k, y, y + 3.5 * k, y + 2 * k }, 0.5f);
            ink = Silver; Line(x - 10 * k, y - 1.5 * k, x - 21 * k, y - 4 * k, 0.9f);
            ink = Glow; Bone(x - 9 * k, y, x + 8 * k, y - 0.5 * k, 5 * k, 0.6f);
            ink = Silver; Bone(x - 8 * k, y - 2 * k, x + 8 * k, y - 2.5 * k, 1, 0.9f);
            Ball(x + 12 * k, y - 2 * k, 3.2 * k, 1f);
            ink = Hot; Bone(x + 15 * k, y - 2 * k, x + 17.5 * k, y - 0.6 * k, 1.5 * k, 1f);
            if (k >= 0.8)                                             // eye, feathered breast and tail
            {
                ink = Silver; Bone(x + 8 * k, y - 1.5 * k, x + 11 * k, y - 2 * k, 4 * k, 0.8f); Set((int)(x + 13 * k), (int)(y - 3 * k), 0.03f);
                for (int f = 0; f < 5; f++) Line(x + (6 - f * 3.4) * k, y + 0.5 * k, x + (4 - f * 3.4) * k, y + 2.2 * k, 0.6f);
                for (int f = 0; f < 4; f++) Line(x - 11 * k, y, x - 22 * k, y + (f * 2.3 - 3.6) * k, f % 2 == 0 ? 0.8f : 0.25f);
            }
            if (claws) { ink = Hot; Bone(x - 1 * k, y + 2 * k, x + 3 * k, y + 9 * k, 1.5, 0.9f); Bone(x + 3 * k, y + 2 * k, x + 7 * k, y + 9 * k, 1.5, 0.9f); }
            ink = Glow;
        }

        static double Flap(double s, double speed) { return Math.Sin(s * speed) * 0.85 + 0.15; }

        void EagleSun(double s)
        {
            Dusk(64, 0, 1);
            Rays(128, 34, 29, s, 0.5f);
            SunDisc(128, 34, 28 + Kick, 0.85f, Hot);
            Clouds(s * 60, 10, 50, 0.55, 0.6f);
            Place(range, -(int)(s * 8), 30, 0.75, 99, 1);
            CloudSea(s * 4, 56);
            for (int i = 0; i < 13; i++) { int h = Hash(i * 9 + 4); double go = Math.Max(0, s - 0.5); Gull(110 + i * 11 + go * (60 + h % 50), 30 + h % 15 - go * (h / 50 % 24), s * 22 + i, 0.9f); }      // the small ones had better leave
            EagleSide(-46 + s * 104, 38 - Math.Sin(s * 1.3) * 13 - Math.Sin(s * 11 + 1.2) * 2, 1.5, Flap(s, 11), false);
            Clouds(s * 210 + 300, 46, 64, 0.5, 0.8f);
        }

        // Behind the eagle through the valleys, around the summit.
        void EagleChase(double s)
        {
            double real = s; s *= 2.0;                                // twice the pace
            double an = 1.1 + s * 0.17;
            Func<double, double> px = q => World.Top + Math.Cos(1.1 + q * 0.17) * (112 - q * 2.4 + Math.Sin(q * 0.9) * 26), py = q => World.Top + Math.Sin(1.1 + q * 0.17) * (112 - q * 2.4 + Math.Sin(q * 0.9) * 26);
            Func<double, double> way = q => Math.Atan2(py(q + 0.6) - py(q), px(q + 0.6) - px(q));
            camX = px(s); camY = py(s);
            double floor = 0; for (int i = 0; i < 12; i++) floor += Ground(px(s + i * 0.12 - 0.4), py(s + i * 0.12 - 0.4)) / 12;
            camH = Math.Max(floor, Ground(camX, camY)) + 12; camYaw = way(s);
            double turn = Math.Atan2(Math.Sin(way(s + 0.5) - way(s)), Math.Cos(way(s + 0.5) - way(s))), bank = Math.Max(-0.6, Math.Min(0.6, turn * 2.6));
            camRow = 25 + Math.Sin(real * 5) * 1.2;
            Heaven(s, an + 2.2, 0.08, 0.85, 0.15f);
            Clouds(camYaw * 150 + s * 10, 1, 28, 0.5, 0.45f);
            Land(s, 1, 50, 0);
            SpeedLines(128, 26, real, 1.7, 40, 0.45f);
            double ex = 128 + bank * 46, ey = 40 + Math.Sin(s * 1.7) * 2, flap = real % 2.2 < 1.3 ? Math.Sin(real * 13) * 0.5 : 0.10;      // some beats, then gliding
            EagleWide(ex, ey, 1, bank, flap, false);
            Whiteout(Math.Sin(Part(real, 4.2, 0.9) * Math.PI) * 0.95, real);      // straight through a cloud
        }

        // Low over the lake: one grab, one fish.
        void EagleLake(double s)
        {
            const int water = 46;
            Dusk(water, 0, 1);
            SunDisc(206, 30, 12, 0.9f, Hot);
            Clouds(s * 34, 1, 24, 0.5, 0.5f);
            Place(massif, -(int)(s * 3), -10, 0.85, 99, 1);
            for (int i = 0; i < 26; i++) Pine(i * 11 + Hash(i) % 8 - 4, water, 4 + Hash(i * 3) % 7, 0.5f);      // the wood on the far shore
            Hut(226, water - 1, 0.9, s, 1);
            double bob = Math.Sin(s * 4) * 0.8; bool seen = s > 2.2;  // an angler, and he will not believe his eyes
            ink = Silver; Polygon(new[] { 168.0, 198, 193, 173 }, new[] { 42 + bob, 42 + bob, 46, 46 }, 0.6f); Line(168, 42 + bob, 198, 42 + bob, 1f);
            ink = Hot; Bone(183, 42 + bob, 183, 36 + bob, 3.6, 0.85f);
            ink = Silver; Ball(seen ? 183 : 184, 33 + bob - (seen && s < 3.6 ? Math.Abs(Math.Sin(s * 14)) * 2 : 0), 2, 1f);
            if (!seen) Line(184, 38 + bob, 168, 29 + bob + Math.Sin(s * 5), 0.8f);
            else { ink = Hot; Line(183, 37 + bob, 178, 30 + bob + Math.Sin(s * 20), 0.9f); Line(183, 37 + bob, 189, 30 + bob - Math.Sin(s * 20), 0.9f); }
            Rect(0, water, W, H - water, 0f);
            double x = -46 + s * 66, dive = Ease(s / 1.8) * (1 - Ease((s - 2.4) / 1.5)), y = 12 + dive * 30;
            bool got = s > 2.15;
            EagleSide(x, y, 1, s > 0.9 && s < 2.2 ? 0.6 + Math.Sin(s * 9) * 0.1 : Flap(s, 13), s > 1.2);
            Mirror(water, s * 2.4, 0.8f);
            ink = Silver;
            double hit = -46 + 2.1 * 66 + 4;                         // where the claws meet the water
            if (s > 1.7 && s < 2.6) for (int i = 0; i < 90; i++) Dot((int)(x - i * 0.9), 52 - Hash(i + (int)(s * 30)) % 5, (float)(0.95 * (1 - i / 90.0)));
            Burst(hit, 52, (s - 2.05) / 0.9, 36, 170, 6); Burst(hit + 14, 53, (s - 2.15) / 0.8, 24, 90, 7);
            if (s > 2.1) for (int r = 0; r < 5; r++) { double far = (s - 2.1 - r * 0.22) * 34; if (far > 0 && far < 60) for (int i = 0; i < 90; i++) Dot((int)(hit + Math.Cos(i * 0.07) * far * 1.5), (int)(54 + Math.Sin(i * 0.07) * far * 0.28), (float)(0.8 * (1 - far / 60))); }
            if (dive > 0.9 || got) EagleSide(x, y, 1, s < 2.2 ? 0.6 + Math.Sin(s * 9) * 0.1 : Flap(s, 13), true);
            if (got)
            {
                double wag = Math.Sin(s * 40) * 2.2;
                ink = Silver; Bone(x + 1, y + 11, x + 9, y + 11 + wag * 0.3, 3.6, 0.95f); Line(x + 1, y + 11, x - 3, y + 9 + wag, 1f); Line(x + 1, y + 11, x - 3, y + 13 + wag, 1f);
                ink = Hot; Set((int)x + 9, (int)y + 10, 1f);
                ink = Silver; for (int i = 0; i < 7; i++) { double k = Fraction(s * 1.6 + i / 7.0); Dot((int)(x + 2 - k * 14), (int)(y + 13 + k * k * 24), (float)(0.8 * (1 - k))); }
            }
            for (int i = 0; i < 34; i++)                              // reeds close to the camera
            {
                int h = Hash(i * 5 + 3), x1 = i < 17 ? i * 3 - 4 : 256 - (i - 17) * 3; double bend = Math.Sin(s * 3.4 + i * 0.5) * 2.5 + h % 5 - 2, tall = 10 + h % 17;
                ink = Glow; Line(x1, 64, x1 + bend, 64 - tall, 0.55f);
                if (h % 3 == 0) { ink = Silver; Bone(x1 + bend, 64 - tall, x1 + bend, 61 - tall, 1.6, 0.6f); }
            }
            ink = Glow;
        }

        // Once around the flag, then it lands on the pole.
        void EagleHome(double s)
        {
            double far = 27 + Ease(s / 8.5) * 24;
            Circle(5.2 + s * 0.2, far, Summit + 1.5 + far * 0.05, 29);
            camYaw += 0.42 * Ease((s - 3.2) / 2.2);
            Heaven(s, 5.2 + Math.PI + 0.95, 0.06, 0.95, 0.2f);
            Clouds(s * 30, 2, 24, 0.45, 0.4f);
            Land(s * 2, 1, 44, 50);
            double sx, sy, size, k = Ease(s / 4.6), w = 1.0 + s * 3.1, r = 22 * (1 - k);
            double ex = World.Top + Math.Cos(w) * r, ey = World.Top + Math.Sin(w) * r, eh = Summit + 5.8 + (1 - k) * 5;
            bool behind = Project(ex, ey, eh, out sx, out sy, out size) && Math.Cos(w - camYaw) > 0;
            if (!behind) SummitFlag(s, false);
            if (s < 4.6) EagleSide(sx, sy, Math.Max(0.5, size * 0.15), Flap(s, 13), false);
            if (behind) SummitFlag(s, false);
            if (s >= 4.6) { Project(World.Top, World.Top, Summit + 5.0, out sx, out sy, out size); ink = Silver; Rect((int)sx - 1, (int)sy - 5, 3, 5, 0.9f); Rect((int)sx, (int)sy - 7, 2, 2, 1f); ink = Hot; Set((int)sx + 2, (int)sy - 6, 1f); ink = Glow; Line(sx - 2, sy - 1, sx - 3, sy + 2, 0.7f); }
            FilmEnd(s - 5.2, 138, 10);
        }

        // ================= Mountain pass =================
        Shot[] Pass()
        {
            return new[] {
                new Shot(5.6, s => { Far(1.5 - s * 0.06, 235 - s * 23); Heaven(s, 0, -1, 0.35, 0.95f); Moon(40, 46, 7, 0.95f); Clouds(s * 30, 2, 34, 0.5, 0.35f); Land(s, 0.7, 56, 0); TownLights(0, 110, 56, 63, 60, s, 3); FilmTitle(4, s); }),
                new Shot(5.0, CliffShot), new Shot(6.0, DriverShot), new Shot(3.4, BridgeShot), new Shot(5.6, HairpinShot),
                new Shot(3.0, s => { Tunnel(sound, s * 1.6, filmStep * 3.4f); SpeedLines(128, 30, s, 2.4, 40, 0.5f); double white = Ease((s - 2.3) / 0.6); if (white > 0) { ink = Silver; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { double r = Math.Sqrt((x - 128) * (x - 128) / 4.0 + (y - 30) * (y - 30)); if (r < white * 78) Set(x, y, (float)Math.Min(1, 0.4 + white * 0.6)); } } }),
                new Shot(9.5, ViewShot) };
        }

        // Along the abyss.
        void CliffShot(double s)
        {
            const int road_ = 51;
            double way = s * 205;
            Stars(s, 36, 50, 0.8f); Moon(52, 11, 7, 0.95f); Clouds(s * 40, 2, 28, 0.55, 0.4f);
            Place(massif, (int)(80 - s * 12), -4, 0.62, 99, 1); Place(middle, (int)(-40 - s * 20), 8, 0.5, 99, 1);
            TownLights(0, W, 40, 50, 50, s, 21);
            Express(way * 0.2, 31, 60 + s * 44, 0.42f);
            for (int x = 0; x < W; x++) for (int y = 45; y < road_; y++) { ink = Glow; Dot(x, y, ((x + y) & 1) == 0 ? 0.10f : 0.02f); }
            for (int n = 0; n < 12; n++) Pine((int)(Fraction(n / 12.0 + Hash(n) % 40 / 700.0 - way * 0.45 / 330) * 330 - 30), 47, 10 + Hash(n + 5) % 10, 0.5f);
            ink = Silver;                                             // the crash barrier
            Rect(0, 44, W, 1, 0.75f); Rect(0, 45, W, 2, 0.35f);
            for (double x = -Fraction(way / 26) * 26; x < W; x += 26) { ink = Silver; Rect((int)x, 44, 2, 7, 0.55f); ink = Hot; Rect((int)x, 45, 2, 1, 0.9f); }
            Rect(0, road_, W, H - road_, 0.03f); ink = Silver; Rect(0, road_, W, 1, 0.5f); Rect(0, 62, W, 1, 0.4f);
            for (double x = -Fraction(way * 1.15 / 34) * 34; x < W; x += 34) Rect((int)x, 57, 16, 1, 0.7f);
            double come = Fraction((s - 0.9) / 1.9), ox = W + 90 - come * 900;      // traffic the other way
            if (s > 0.9 && ox > -80)
            {
                ink = Silver; Glare(ox - 30, 52, 9, 1f); for (int i = 0; i < 46; i++) Dot((int)ox - 32 - i, 52 + i % 3, 0.7f * (1 - i / 46f));
                Polygon(new[] { ox - 28, ox - 16, ox - 6, ox + 14, ox + 24, ox + 28, ox + 28, ox - 28 }, new[] { 50.0, 49, 44, 44, 49, 50, 55, 55 }, 0.35f); Line(ox - 28, 50, ox + 28, 50, 0.9f);
                ink = Hot; for (int i = 0; i < 40; i++) Dot((int)ox + 28 + i, 51 + i % 2, 0.9f * (1 - i / 40f));
            }
            ink = Silver;                                             // snow off the tyres
            for (int i = 0; i < 60; i++) { int h = Hash(i * 7 + 2); double k = Fraction(h % 71 / 71.0 + s * 4.5); Dot((int)(92 - k * 70), (int)(59 - Math.Sin(k * 3) * (2 + h % 8)), (float)(0.8 * (1 - k))); }
            Coupe(118 + (int)(Math.Sin(s * 1.9) * 16), 49 - (Kick > 0.45f ? 1 : 0), way * 0.2);
            double post = W + 40 - Fraction(way * 1.5 / 330) * 330;   // street lamps
            ink = Silver; Rect((int)post, 8, 2, 56, 0.3f); Rect((int)post - 12, 8, 14, 1, 0.5f); Glare(post - 11, 10, 7, 0.8f);
            for (int n = 0; n < 2; n++)                               // rocks and snow banks close to the camera
            {
                double x0 = W + 90 - Fraction(way * 2.1 / 1100 + n * 0.55) * 1100;
                for (int i = 0; i < 64; i++)
                {
                    int x = (int)x0 + i; if (x < 0 || x >= W) continue;
                    int top = (int)(64 - Math.Sin(i / 64.0 * Math.PI) * (n == 1 ? 40 : 17) * (0.7 + 0.5 * Rough(i * 0.12 + n * 9, 13)));
                    for (int y = Math.Max(0, top); y < H; y++) { ink = y < top + 4 ? Silver : Glow; Set(x, y, y < top + 2 ? 0.8f : y < top + 4 ? 0.4f : (float)(0.16 * Rough(x * 0.2 + y * 0.3, 9))); }
                }
            }
            Blizzard(s, 60, 320, 24, 0.6f);
        }

        // Behind the wheel. The radio in the dashboard is ours.
        void DriverShot(double s)
        {
            const int sky = 17, dash = 41;
            Func<double, double> bend = q => Math.Sin(q * 0.62) * 1.25 + Math.Sin(q * 0.31 + 1) * 0.6;
            double way = s * 3.9, now_ = bend(way);
            Stars(s, sky, 30, 0.8f);
            Clouds(now_ * 40 + s * 14, 0, 15, 0.55, 0.35f);
            Place(middle, (int)(-now_ * 26), -36, 0.7, 99, 1); Place(range, (int)(-now_ * 34), -13, 0.6, 99, 1);
            Rect(0, sky, W, H - sky, 0f);
            for (int y = sky; y < dash; y++)
            {
                double k = (y - sky + 0.6) / (dash - sky), z = 1 / k, dist = way + z * 0.22, mid = 128 + (bend(dist) - now_) * z * 7 - now_ * 4, half = 5 + k * 92;
                double beam = Math.Max(0, 1 - z / 13) * 0.6;
                for (int x = 0; x < W; x++)
                {
                    double off = (x - mid) / half; bool far = Fraction(dist * 2.1) < 0.5;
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
                double z = 1 + (i + 1 - Fraction(way * 2.2)) * 1.35, k = 1 / z; if (k > 1 || k < 0.05) continue;
                double mid = 128 + (bend(way + z * 0.22) - now_) * z * 7 - now_ * 4, y = sky + k * (dash - sky);
                for (int q = -1; q <= 1; q += 2) { int x = (int)(mid + q * (5 + k * 102)), tall = (int)(2 + k * 30); ink = Silver; Rect(x, (int)y - tall, 1 + (int)(k * 3), tall, (float)(0.35 + k * 0.6)); ink = Hot; Rect(x, (int)y - tall + 1, 1 + (int)(k * 3), 1 + (int)(k * 7), (float)(0.5 + k * 0.5)); }
            }
            for (int i = 9; i >= 0; i--)                              // the wood behind the poles
            {
                int h = Hash(((int)Math.Floor(way * 1.3) + i) * 3 + 1); double z = 1.1 + (i + 1 - Fraction(way * 1.3)) * 1.5, k = 1 / z; if (k > 0.9) continue;
                double mid = 128 + (bend(way + z * 0.22) - now_) * z * 7 - now_ * 4, y = sky + k * (dash - sky), x = mid + (h % 2 == 0 ? 1 : -1) * (16 + k * (135 + h % 50));
                if (x > -40 && x < W + 40) Pine((int)x, (int)y + 1, (int)(3 + k * 44), (float)(0.25 + k * 0.7));
            }
            double meet = Fraction((s - 0.8) / 2.1) / 0.62;           // somebody comes towards us
            if (s > 0.8 && meet < 1)
            {
                double k = 0.06 + meet * meet * meet * 1.3, z = 1 / k, mid = 128 + (bend(way + z * 0.22) - now_) * z * 7 - now_ * 4, x = mid - (5 + k * 92) * 0.5, y = sky + k * (dash - sky) - k * 7, w = 1 + k * 15;
                ink = Glow; Pill((int)(x - w * 1.5), (int)(y - w * 0.9), (int)(w * 3), (int)Math.Max(1, w * 1.1), 2, 0.25f);
                ink = Silver; Glare(x - w, y, 2 + k * 13, 1f); Glare(x + w, y, 2 + k * 13, 1f);
            }
            ink = Silver;                                             // snow in the head lamps
            for (int i = 0; i < 110; i++) { int h = Hash(i * 19 + 7); double w = h % 628 / 100.0, k = Fraction(h / 628 % 100 / 100.0 + s * 2.2), r = 6 + k * k * 170; int x = (int)(128 - now_ * 14 + Math.Cos(w) * r), y = (int)(sky + 4 + Math.Sin(w) * r * 0.45); if (y < dash) Dot(x, y, (float)(0.2 + 0.7 * k)); }
            double swipe = Math.Abs(Math.Sin(s * 3.6)) * 1.9 + 0.6;   // wipers, and a mirror with somebody behind us
            ink = Silver; for (int q = 0; q < 2; q++) Line(86 + q * 84, dash + 1, 86 + q * 84 - Math.Cos(swipe) * 62, dash + 1 - Math.Sin(swipe) * 34, 0.5f);
            Pill(112, 0, 40, 9, 3, 0.45f); Pill(113, 1, 38, 7, 2, 0.04f); Glare(128 + now_ * 4, 4, 3, 0.9f); Glare(134 + now_ * 4, 4, 3, 0.9f);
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
            Stars(s * 2, 40, 60, 0.9f); ShootingStar((s - 1.6) / 0.5, 70, 3); ShootingStar((s - 3.9) / 0.5, 250, 2);
            Clouds(s * 46, 2, 26, 0.5, 0.35f);
            Place(massif, 84, 4, 0.3, 99, 1); Place(middle, 0, -6, 0.55, 99, 1);
            for (int i = 0; i < 46; i++) { int h = Hash(i * 29 + 3); double y = 34 + h % 26, half = 20 + (y - 20) * 2.6, x = 128 + (h / 36 % 200 / 100.0 - 1) * half; Pine((int)x, (int)y, 4 + (int)(y / 12), 0.22f); }      // wooded slopes
            for (int x = 0; x < W; x++) for (int y = 50; y < H; y++) if (draw[y * W + x] < 0.03f) { ink = Glow; Set(x, y, ((x + y) & 1) == 0 ? 0.10f : 0.03f); }
            double all = 0; for (int i = 1; i < BendX.Length; i++) all += Math.Abs(BendX[i] - BendX[i - 1]) * 0.5 + 14;
            double went = Ease(s / 5.2) * all * 1.02, sum = 0, cx = 0, cy = 0, way = 1;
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
            for (int q = 0; q < 5; q++)                               // others on their way, up and down
            {
                double part = Fraction(q / 5.0 + s * (q % 2 == 0 ? 0.07 : -0.07)) * (BendX.Length - 1); int i = Math.Min(BendX.Length - 2, (int)part);
                double u = part - i, x = BendX[i] + (BendX[i + 1] - BendX[i]) * u, y = BendY[i] + (BendY[i + 1] - BendY[i]) * u, d = Math.Sign(BendX[i + 1] - BendX[i]) * (q % 2 == 0 ? 1 : -1);
                ink = Silver; for (int j = 0; j < 9; j++) Dot((int)(x + d * j), (int)y - 1, 0.8f - j * 0.08f); ink = Hot; Dot((int)(x - d), (int)y - 1, 0.9f);
            }
            ink = Silver; Line(22, 44, 126, 13, 0.4f);                // a cable car to the top
            for (int q = 0; q < 3; q++) { double u = Fraction(s * 0.14 + q / 3.0), x = 22 + 104 * u, y = 44 - 31 * u; ink = Silver; Rect((int)x - 2, (int)y + 2, 5, 4, 0.8f); ink = Hot; Rect((int)x - 1, (int)y + 3, 3, 1, 1f); }
            double near = 0.4 + cy / 64.0;
            ink = Silver; Ball(cx, cy - 1, 1 + near, 1f);
            for (int i = 2; i < 34 * near; i++) for (int j = (int)(-i * 0.2); j <= i * 0.2; j++) if (((i + j) & 1) == 0) Dot((int)(cx + way * i), (int)cy - 1 + j, (float)(0.8 * (1 - i / (34 * near))));
            Hut(204, 52, 0.7 + 0.3 * Kick, s, 0.8); Hut(16, 44, 0.7, s + 2, 0.6); Hut(226, 59, 0.9, s + 1, 0.9); Hut(184, 60, 0.8, s + 3, 0.8);
            TownLights(150, W, 54, 63, 60, s, 31);
            ink = Silver; Rect(246, 42, 5, 18, 0.35f); Polygon(new[] { 244.0, 249, 253 }, new[] { 42.0, 33, 42 }, 0.7f); ink = Hot; Rect(248, 46, 1, 3, 1f);      // the church
            Beacon(129, 11, 0.3 + 0.7 * Kick);
            for (int i = 0; i < 9; i++) Pine(6 + i * 31, 67, 9 + Hash(i) % 8, 0.6f);
        }

        // Northern lights, moved by the music.
        void Northern(Analyzer a, double s, double strength)
        {
            for (int b = 0; b < 3; b++)
                for (int x = 0; x < W; x++)
                {
                    double foot = 21 + b * 4 + Math.Sin(x * 0.022 + s * 1.1 + b * 2) * 8 + Math.Sin(x * 0.06 - s * 1.7) * 3, tall = 9 + 15 * a.Level[(x / 9 + b * 7) % 32] + 5 * Math.Sin(x * 0.11 + s);
                    for (int y = (int)(foot - tall); y < foot; y++) { double v = (y - foot + tall) / tall; ink = b == 1 ? Hot : Glow; if (((x + y) & 1) == 0 || b == 0) Dot(x, y, (float)(strength * v * v * (b == 1 ? 0.28 : 0.45) * (0.55 + 0.45 * Math.Sin(x * 0.35 + b)))); }
                }
            ink = Glow;
        }

        // Up there: the engine is off, the radio plays, the valley glows and the sky dances.
        void ViewShot(double s)
        {
            Stars(s * 2, 40, 70, 0.9f); ShootingStar((s - 0.8) / 0.5, 190, 3); ShootingStar((s - 2.2) / 0.5, 250, 8);
            Northern(sound, s, 1);
            Place(range, 0, 18, 0.85, 99, 1);
            double[] when = { 1.0, 1.9, 2.8, 3.3, 5.0, 6.1, 7.0 }, where = { 150, 206, 172, 236, 124, 244, 122 }, high = { 18, 13, 24, 20, 13, 44, 18 };
            for (int i = 0; i < when.Length; i++) Firework(s, when[i], where[i], high[i], i < 4 ? 17 : 11, i % 2 == 0 ? Hot : Glow);      // the town celebrates
            for (int i = 0; i < 240; i++)                             // the lights of the town far below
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
            double nod = Kick * 1.2;                                  // two friends sit on the bonnet, then they dance
            for (int q = 0; q < 2 && s > 2.4; q++) { double own = s * 7.5 + q * 1.6; Walker(90 + q * 12 + Math.Sin(own * 0.5) * 2, 55 - Math.Abs(Math.Sin(own)) * 3 - nod, 0.62, 0.2, Math.Sin(own * 0.5 + q) * 0.25, 1, 0, 0, 0); }
            for (int q = 0; q < 2 && s <= 2.4; q++)
            {
                double x = 76 + q * 10, y = 44;
                ink = Silver; Bone(x, y, x + 5, y + 1, 2.6, 0.6f); Bone(x + 5, y + 1, x + 6, y + 8, 2.2, 0.6f);
                ink = q == 0 ? Hot : Glow; Bone(x, y, x + 0.5, y - 7, 4.4, 0.85f);
                ink = Silver; Ball(x + 1 + nod * 0.5, y - 11 + nod, 2.7, 1f);
                if (q == 1) { ink = Glow; double up = Ease((s - 0.9) / 0.2); Bone(x + 1, y - 6, x + 6, y - 5 - up * 7, 1.8, 0.85f); }
            }
            string[] note = { "  ##", "  # ", "  # ", "### ", "### " };
            for (int i = 0; i < 7; i++) { double k = Fraction(s * 0.6 + i / 7.0); ink = i % 2 == 0 ? Silver : Hot; Stamp(note, (int)(44 + Math.Sin(k * 7 + i) * 5 + i * 3), (int)(34 - k * 32), (float)(Math.Sin(k * Math.PI) * 0.9)); }
            ink = Silver; Rect(118, 34, 1, 24, 0.9f); ink = Hot;      // the flag stands here too
            for (int i = 1; i < 13; i++) Rect(118 + i, 34 + (int)Math.Round(Math.Sin(i * 0.6 - s * 13) * i / 9.0), 1, 7, 0.75f + 0.2f * (float)Math.Cos(i * 0.6 - s * 13));
            ink = Glow;
            if (s > 4.2) { double show = Ease((s - 4.2) / 0.7); var m = Logo(); int lx = 138, ly = 8; Clearing(m, lx, ly, 2); Chrome(m, lx, ly, show, 110 + (s - 4.5) * 130, 0, W); }
        }
    }
}
