// The small things that make the scenes worth a second look: palms and road signs, an airship over the
// city, a lighthouse, a diver beside the whale, a wreck on the sea floor, planets on the way.
using System;

namespace RetroDeck
{
    public partial class Oel
    {
        void Glare(double x, double y, double size, float v)
        {
            for (int j = (int)-size - 1; j <= size + 1; j++)
                for (int i = (int)(-size * 1.6) - 1; i <= size * 1.6 + 1; i++)
                {
                    double r = Math.Sqrt(i * i / 2.5 + j * j);
                    if (r < size && ((i + j) & 1) == 0) Dot((int)x + i, (int)y + j, (float)(v * (1 - r / size)));
                }
        }

        // ---------- highway ----------
        void Palm(double x, double ground, double tall, double lean, double t, float v)
        {
            if (tall < 3) return;
            double tx = x, ty = ground;
            ink = Silver;
            for (int i = 0; i <= (int)tall; i++)
            {
                double k = i / tall; tx = x + (lean + Sway * 0.35) * k * k * tall * 0.22; ty = ground - i;
                Set((int)tx, (int)ty, v * (i % 3 == 0 ? 0.85f : 0.45f)); if (tall > 22) Set((int)tx + 1, (int)ty, v * 0.3f);
            }
            double r = tall * 0.42;
            for (int n = 0; n < 7; n++)
            {
                double an = -Math.PI * (0.02 + n * 0.16), wind = Math.Sin(t * 1.7 + n) * 0.06 + Sway * 0.10, lx = tx, ly = ty;
                for (int s = 1; s <= 5; s++)
                {
                    double q = s / 5.0, px = tx + Math.Cos(an + wind) * r * q, py = ty + Math.Sin(an + wind) * r * q * 0.75 + q * q * r * (0.66 - 0.26 * Kick);
                    ink = n % 2 == 0 ? Silver : Glow;
                    Line(lx, ly, px, py, v * (1 - (float)q * 0.25f)); ink = Glow; if (tall > 12) Line(lx, ly + 1, px, py + 1, v * 0.5f);
                    lx = px; ly = py;
                }
            }
            ink = Glow;
        }

        void RoadSide(double t, int horizon)
        {
            for (int i = 4; i >= 0; i--)
            {
                double z = Fraction(road * 0.5 + i / 5.0), k = z * z;
                for (int side = -1; side <= 1; side += 2) Palm(128 + side * (30 + k * 150), horizon + 1 + k * 26, 2 + k * 46, -side, t + i, (float)Math.Min(1, 0.25 + z));
            }
            // every now and then a gantry with a sign
            double far = Fraction(road * 0.09 + 0.45);
            if (far > 0.72)
            {
                double z = (far - 0.72) / 0.28, k = z * z * z, half = 8 + k * 118, tall = 3 + k * 46, ground = horizon + 1 + k * 34, top = ground - tall;
                ink = Silver;
                for (int side = -1; side <= 1; side += 2) Rect((int)(128 + side * half), (int)top, 1 + (int)(k * 3), (int)tall, (float)(0.3 + z * 0.5));
                Rect((int)(128 - half), (int)top, (int)(half * 2) + 1, 1 + (int)(k * 2), (float)(0.35 + z * 0.5));
                int w = (int)(half * 0.95), h = Math.Max(2, (int)(tall * 0.42));
                ink = Glow; Pill(128 - w / 2, (int)top - h / 3, w, h, Math.Min(3, h / 2), 0.20f + 0.35f * Kick);
                ink = Silver; RoundFrame(128 - w / 2, (int)top - h / 3, w, h, 3, (float)(0.5 + z * 0.4));
                if (w > 60 && h > 10) { LabelCenter("PEAK 12", (int)top - h / 3 + (h - 7) / 2, 1f); } else if (w > 19 && h > 6) Tiny("PEAK", 128 - 8, (int)top - h / 3 + (h - 5) / 2, 0.95f);
            }
            ink = Glow;
        }

        // ---------- city drive ----------
        void Plane(double t, int y)
        {
            double x = 290 - t * 9 % 420;
            ink = Silver;
            Rect((int)x, y, 9, 1, 0.75f); Set((int)x + 8, y - 1, 0.75f); Set((int)x + 4, y + 1, 0.6f); Set((int)x + 5, y + 1, 0.6f);
            for (int i = 0; i < 26; i++) Dot((int)x + 11 + i, y, 0.22f * (1 - i / 26f));
            if (Kick > 0.55f || t % 1.2 < 0.06) { ink = Hot; Set((int)x + 4, y + 1, 1f); Glare(x + 4, y + 1, 3, 0.6f); }
            ink = Glow;
        }

        void StreetLamps(double way, double ground)
        {
            for (double x = 280 - way % 92; x > -40; x -= 92)
            {
                ink = Silver;
                Rect((int)x, 17, 1, (int)ground - 17, 0.4f); Line(x, 17, x + 9, 15, 0.45f); Rect((int)x + 8, 15, 5, 2, 0.65f + 0.35f * Kick);
                ink = Silver;
                for (int j = 1; j < ground - 16; j++) { double half = 1.5 + j * 0.30; for (int i = (int)-half; i <= half; i++) if (((i + j + (int)x) & 1) == 0 && (j & 1) == 0) Dot((int)x + 10 + i, 16 + j, (float)((0.13 + 0.20 * Kick) * (1 - j / 40.0))); }
            }
            ink = Glow;
        }

        // ---------- tunnel ----------
        void TunnelLife(double vx, double vy, double floor, double t)
        {
            // somebody comes the other way
            double z = t % 7.5 / 2.6;
            if (z < 1)
            {
                double k = z * z * z, x = vx + (44 - vx) * k * 1.25, y = vy + 1 + (floor - vy - 4) * k;
                ink = Silver;
                double gap = 1 + k * 20, size = 1.2 + k * 8;
                Glare(x - gap, y, size * 1.6, 0.8f); Glare(x + gap, y, size * 1.6, 0.8f);
                Pill((int)(x - gap - size / 3), (int)(y - size / 4), Math.Max(1, (int)(size * 0.7)), Math.Max(1, (int)(size * 0.5)), 1, 1f);
                Pill((int)(x + gap - size / 3), (int)(y - size / 4), Math.Max(1, (int)(size * 0.7)), Math.Max(1, (int)(size * 0.5)), 1, 1f);
            }
            // chevrons on the right wall
            for (int i = 0; i < 4; i++)
            {
                double q = Fraction(road * 0.8 + i / 4.0), k = q * q * q; int s = 1 + (int)(k * 7);
                ink = Hot; Arrow(vx + 9 + k * 118, (int)(vy - 2 + k * 2), s, 1, (float)(0.2 + q * 0.55 + (i == Count % 4 ? 0.5 * Kick : 0)));
            }
            ink = Glow;
        }

        // ---------- the city of the equalizer ----------
        void Searchlights(double t, int horizon)
        {
            ink = Glow;
            for (int n = 0; n < 2; n++)
            {
                double an = -Math.PI / 2 + Math.Sin(t * (0.5 + n * 0.17) + n * 2) * 0.75 + Sway * (n == 0 ? 0.16 : -0.16), x0 = n == 0 ? 52 : 178;
                for (int r = 4; r < 80; r++)
                {
                    int wide = 1 + r / 11;
                    for (int w = -wide; w <= wide; w++) { int x = (int)(x0 + Math.Cos(an) * r + w), y = (int)(horizon + Math.Sin(an) * r); if (y >= 0 && ((x + y) & 1) == 0) Dot(x, y, (0.24f + 0.26f * Kick) * (1 - r / 84f)); }
                }
            }
        }

        void Airship(double t)
        {
            double x = t * 7 % 350 - 48; int y = 9 + (int)Math.Round(Math.Sin(t * 0.6) * 1.5);
            for (int j = -5; j <= 5; j++)
            {
                int half = (int)(21 * Math.Sqrt(1 - j * j / 30.0));
                ink = j < -2 ? Silver : Glow; Rect((int)x - half, y + j, half * 2, 1, j < -2 ? 0.8f : 0.34f);
            }
            ink = Silver; Tiny("PEAK", (int)x - 8, y - 2, 0.55f + 0.45f * Kick);
            Rect((int)x - 5, y + 6, 10, 2, 0.55f); Line(x - 21, y, x - 27, y - 5, 0.8f); Line(x - 21, y, x - 27, y + 5, 0.8f); Line(x - 27, y - 5, x - 27, y + 5, 0.5f);
            if (t % 1 < 0.15) { ink = Hot; Set((int)x + 21, y, 1f); Set((int)x, y + 8, 1f); }
            ink = Glow;
        }

        void Ferry(double t, int water)
        {
            double x = 300 - t * 5 % 380; int y = water + 5;
            ink = Silver;
            Rect((int)x, y, 24, 1, 0.9f); Rect((int)x + 1, y + 1, 22, 1, 0.5f); Rect((int)x + 3, y + 2, 18, 1, 0.3f); Rect((int)x + 5, y - 3, 14, 3, 0.25f);
            for (int i = 0; i < 6; i++) Set((int)x + 6 + i * 2, y - 2, frame == null ? 1f : 0.3f + 0.7f * frame.Audio.Level[2 + i * 5]);
            Rect((int)x + 14, y - 5, 2, 2, 0.8f); ink = Hot; Set((int)x + 1, y - 1, 1f);
            ink = Glow; for (int i = 0; i < 16; i++) Dot((int)x + 25 + i, y + 2 + (i / 3 & 1), 0.5f * (1 - i / 16f));
        }

        // ---------- open sea ----------
        void Lighthouse(double t, int sea)
        {
            const int x = 22;
            // the beam sweeps round: wide when it looks at us, thin at the sides
            double turn = t * 1.15, c = Math.Cos(turn), s = Math.Sin(turn);
            ink = Silver;
            int side = c >= 0 ? 1 : -1;
            double reach = Math.Abs(c) * 230;
            for (int i = 3; i < reach; i++) { double half = 0.6 + i * 0.07; for (int j = (int)-half; j <= half; j++) if (((i + j) & 1) == 0) Dot(x + 1 + side * i, 20 + j, (float)((0.42 + 0.35 * Kick) * (1 - i / 232.0) * (0.35 + 0.65 * Math.Abs(c)))); }
            Glare(x + 1, 20, 2 + Kick * 5, 0.7f * Kick);
            if (s > 0.8) Glare(x + 1, 20, 5 + (s - 0.8) * 45, 0.9f);
            for (int y = 23; y < sea - 4; y++) { int half = 2 + (y - 23) / 9; ink = (y - 23) / 4 % 2 == 0 ? Hot : Silver; Rect(x - half + 1, y, half * 2, 1, 0.75f); ink = Glow; Set(x + half, y, 0.2f); }
            ink = Silver; Rect(x - 2, 22, 6, 1, 0.9f); Rect(x - 1, 18, 4, 4, 0.12f); Rect(x, 19, 2, 2, 1f); Rect(x - 1, 17, 4, 1, 0.8f); Set(x, 16, 0.8f); Set(x + 1, 16, 0.8f);
            for (int i = -18; i <= 20; i++) { int tall = (int)((1 - Math.Abs(i) / 21.0) * 7 + Hash(i + 50) % 2); for (int j = 0; j < tall; j++) { ink = j == tall - 1 ? Silver : Glow; Set(x + i, sea - j, j == tall - 1 ? 0.6f : ((i + j) & 1) == 0 ? 0.22f : 0.06f); } }
            ink = Glow;
        }

        void SailBoat(double t, int sea)
        {
            double x = 70 + t * 2.2 % 240, roll = Math.Sin(t * 1.1) * 0.08 + Sway * 0.09; int y = sea + (int)Math.Round(Math.Sin(t * 0.9));
            ink = Silver;
            Polygon(new[] { x - 8, x + 9, x + 6, x - 6 }, new double[] { y - 3, y - 3, y + 1, y + 1 }, 0.6f);
            double mx = x + roll * 22, my = y - 21;
            Line(x, y - 3, mx, my, 0.9f);
            Polygon(new[] { x + 1.5, mx + 1.5, x + 10 }, new double[] { y - 5, my + 1, y - 5 }, 0.8f); Polygon(new[] { x - 1, mx - 1, x - 8 }, new double[] { y - 5, my + 4, y - 5 }, 0.4f);
            ink = Hot; Set((int)mx, (int)my, (float)(0.6 + 0.4 * Math.Sin(t * 5))); ink = Glow;
        }

        // ---------- under water ----------
        void Diver(double t)
        {
            double x = 196 + Math.Sin(t * 0.23) * 34, y = 45 + Math.Sin(t * 0.5) * 5, kick = Math.Sin(Dance * 5);
            int d = Math.Cos(t * 0.23) >= 0 ? 1 : -1;
            ink = Silver;
            for (int i = 4; i < 34; i++) { double half = 0.5 + i * 0.16; for (int j = (int)-half; j <= half; j++) if (((i + j) & 1) == 0) Dot((int)(x + d * (4 + i)), (int)(y + j + i * 0.12), (float)(0.55 * (1 - i / 34.0))); }
            Rect((int)x + (d > 0 ? 2 : -4), (int)y - 1, 3, 3, 1f);                           // head
            Line(x - d * 6, y + 1, x + d * 2, y, 0.9f); Line(x - d * 5, y + 2, x + d, y + 1, 0.6f);
            ink = Hot; Line(x - d * 4, y - 1, x, y - 1, 1f); ink = Silver;                    // bottle
            Line(x - d * 6, y + 1, x - d * 11, y + 1 + kick * 2, 0.8f); Line(x - d * 6, y + 2, x - d * 11, y + 2 - kick * 2, 0.5f);
            for (int i = 0; i < 6; i++) { double p = Fraction(Dance * 0.5 + i / 6.0); Dot((int)(x + d * 3 + Math.Sin(p * 9 + i) * 2), (int)(y - 3 - p * 30), (float)(0.9 * (1 - p))); }
            ink = Glow;
        }

        // Deep down somebody carries a lantern.
        void Angler(double t)
        {
            double x = 300 - t * 6 % 350, y = 54 + Math.Sin(t * 0.6) * 3, bite = Math.Max(Kick, Math.Sin(t * 0.9));
            ink = Glow;
            for (int j = -5; j <= 5; j++) for (int i = -8; i <= 9; i++) { double r = i * i / 72.0 + j * j / 25.0; if (r > 1 || (i < -2 && Math.Abs(j - 1) < (-i - 2) * 0.5 * bite)) continue; Set((int)x + i, (int)y + j, r > 0.75 ? 0.55f : ((i + j) & 1) == 0 ? 0.16f : 0.04f); }
            Polygon(new[] { x + 8, x + 15, x + 15 }, new[] { y, y - 4 + Math.Sin(t * 6), y + 4 + Math.Sin(t * 6) }, 0.4f);
            ink = Silver; for (int i = 0; i < 4; i++) Set((int)x - 8 + i * 2, (int)(y + 1 - i * 0.5 * bite), 0.9f);      // teeth
            Set((int)x - 3, (int)y - 2, 1f);
            double lx = x - 11 + Math.Sin(t * 2) * 1.5, ly = y - 8 + Math.Cos(t * 2);
            ink = Glow; Line(x - 2, y - 5, lx + 3, ly - 3, 0.6f); Line(lx + 3, ly - 3, lx, ly, 0.6f);
            ink = Silver; Glare(lx, ly, 4.5 + Kick * 5, 0.75f); Rect((int)lx, (int)ly, 2, 2, 1f);
            ink = Glow;
        }

        void Wreck(double t)
        {
            // half a ship, lying on its side, with fish going in and out
            ink = Glow;
            double[] px = { 176, 184, 226, 240, 232, 190 }, py = { 44, 50, 52, 45, 63, 63 };
            Polygon(px, py, 0.10f);
            ink = Silver; Line(176, 44, 184, 50, 0.6f); Line(184, 50, 226, 52, 0.6f); Line(226, 52, 240, 45, 0.6f); Line(240, 45, 232, 63, 0.4f); Line(176, 44, 190, 63, 0.4f);
            ink = Glow; for (int i = 0; i < 3; i++) Line(182 + i * 2, 53 + i * 3, 234 - i, 55 + i * 3, 0.28f);
            ink = Silver; Line(204, 51, 197, 26, 0.65f); Line(193, 33, 206, 30, 0.5f); Line(218, 52, 215, 36, 0.5f);
            ink = Glow; for (int i = 0; i < 5; i++) Line(197 + i * 3, 31 - i, 196 + i * 4, 31 + i * 4 + Math.Sin(t + i), 0.22f);          // torn rigging
            for (int i = 0; i < 4; i++) { int x = 194 + i * 10; ink = Silver; RoundFrame(x - 1, 56, 4, 4, 2, 0.55f); ink = Glow; if (i == Count % 4) Rect(x, 57, 2, 2, Kick); }
            // a crab that likes the bass
            double cx = 150 + Math.Sin(t * 0.31) * 18; int up = frame != null && Kick > 0.4f ? 2 : 0;
            ink = Hot; Rect((int)cx - 2, 60, 6, 2, 0.9f); Set((int)cx - 4, 59 - up, 1f); Set((int)cx - 3, 60 - up / 2, 0.8f); Set((int)cx + 5, 59 - up, 1f); Set((int)cx + 4, 60 - up / 2, 0.8f);
            for (int i = 0; i < 3; i++) { Set((int)cx - 3 + i * 3, 62 + ((int)(t * 8) + i) % 2, 0.7f); }
            ink = Glow;
        }

        // ---------- space ----------
        void PassingPlanet(double t)
        {
            double z = t % 15 / 9.0; int turn = (int)(t / 15);
            if (z >= 1) return;
            double k = z * z * z, an = Hash(turn * 7 + 3) % 628 / 100.0, r = 0.6 + k * 30 * (1 + Kick * 0.07), x = 128 + Math.Cos(an) * (6 + k * 170), y = 32 + Math.Sin(an) * (3 + k * 62);
            bool ringed = turn % 2 == 0;
            if (ringed) PlanetRing(x, y, r, t, false);
            for (int j = (int)(y - r); j <= y + r; j++)
                for (int i = (int)(x - r); i <= x + r; i++)
                {
                    double dx = (i - x) / r, dy = (j - y) / r, d = dx * dx + dy * dy;
                    if (d > 1) continue;
                    double light = Math.Max(0, -dx * 0.6 - dy * 0.5 + Math.Sqrt(1 - d) * 0.55), land = Rough((dx + t * 0.06) * 2.4 + 9, 61 + turn) + Rough(dy * 3 + dx, 67 + turn) - 0.95;
                    ink = light > 0.75 ? Silver : land > 0 && !ringed ? Hot : Glow;
                    Set(i, j, (float)(0.03 + light * (ringed && ((int)((dy + 1) * 5) & 1) == 0 ? 0.65 : 0.95)));
                }
            if (ringed) PlanetRing(x, y, r, t, true);
            ink = Glow;
        }

        // Our ship from behind.
        void Glider(double x, double y, double s, double bank, float power)
        {
            double c = Math.Cos(bank), n = Math.Sin(bank);
            Func<double, double, double> px = (a, b) => x + (a * c - b * n) * s, py = (a, b) => y + (a * n + b * c) * s;
            ink = Glow;
            Polygon(new[] { px(-19, 4), px(-3, -2), px(3, -2), px(19, 4), px(5, 4), px(-5, 4) }, new[] { py(-19, 4), py(-3, -2), py(3, -2), py(19, 4), py(5, 4), py(-5, 4) }, 0.20f);
            for (int j = -8; j <= 7; j++) for (int i = -23; i <= 23; i++) if (Math.Abs(i) < 24 - Math.Abs(j - 2) * 2.2) Set((int)px(i, j), (int)py(i, j), 0.03f);
            ink = Silver;
            Line(px(-19, 4), py(-19, 4), px(-3, -2), py(-3, -2), 0.95f); Line(px(3, -2), py(3, -2), px(19, 4), py(19, 4), 0.95f); Line(px(-19, 4), py(-19, 4), px(19, 4), py(19, 4), 0.45f);
            Polygon(new[] { px(-3, -2), px(0, -6), px(3, -2) }, new[] { py(-3, -2), py(0, -6), py(3, -2) }, 0.85f);
            Line(px(-19, 4), py(-19, 4), px(-20, -1), py(-20, -1), 0.8f); Line(px(19, 4), py(19, 4), px(20, -1), py(20, -1), 0.8f);
            for (int side = -1; side <= 1; side += 2)
            {
                double ex = px(side * 6, 2), ey = py(side * 6, 2);
                ink = Hot; Glare(ex, ey, 3 + power * 5, 0.8f); Pill((int)Math.Round(ex) - 2, (int)Math.Round(ey) - 1, 5, 3, 1, 1f);
                ink = Silver; Rect((int)Math.Round(ex) - 1, (int)Math.Round(ey), 3, 1, 0.6f + power * 0.4f);
            }
            ink = Glow;
        }

        // ---------- meters ----------
        // The bulbs behind the two scales, a little brighter on every beat.
        void ScaleBulbs(Analyzer a)
        {
            ink = Glow;
            for (int n = 0; n < 2; n++)
            {
                double cx = n == 0 ? 64 : 192, power = 0.20 + 0.28 * (n == 0 ? a.VuL : a.VuR);
                for (int y = 12; y < H; y++)
                    for (int x = (int)cx - 60; x < cx + 60; x++)
                    {
                        double r = Math.Sqrt((x - cx) * (x - cx) / 2.4 + (y - 66) * (y - 66)) / 52;
                        if (r < 1 && ((x + y) & 1) == 0) Dot(x, y, (float)(power * (1 - r)));
                    }
            }
        }
    }
}
