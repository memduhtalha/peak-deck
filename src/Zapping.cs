// The pictures of a station change. Each has three parts: the old station goes, something that never
// stands still while we wait, and the moment the new one is on the air.
using System;
using System.Collections.Generic;
using System.Linq;

namespace RetroDeck
{
    public partial class Oel
    {
        public static readonly string[] TuneStyles = { "Take turns|Abwechselnd", "Stardust|Sternenstaub", "Hyperspace|Hyperraum", "Summit radio|Gipfelfunk", "Flap board|Fallblatt", "Record changer|Plattenwechsler", "Frequency band|Frequenzband" };
        int tuneTurn = Environment.TickCount & 3;       // which one comes next when they take turns
        double tuneRun;                                 // the way covered so far

        void TunerBox(Frame f)
        {
            double wait = f.TuneWait, locked = f.TuneLock;
            if (f.TuneTo != tuneName || wait < tuneWait - 0.05) { tuneName = f.TuneTo; tuneSnap = 0; tuneRun = 0; tuneTurn++; }
            tuneWait = wait;
            int kind = f.TuneStyle > 0 ? f.TuneStyle : 1 + tuneTurn % 5;
            if (kind == 6) { TuneBand(f, wait, locked); return; }
            Rect(0, 0, W, H, 0f);
            if (kind == 1) TuneDust(f, wait, locked);
            else if (kind == 2) TuneWarp(f, wait, locked);
            else if (kind == 3) TuneSummit(f, wait, locked);
            else if (kind == 4) TuneFlaps(f, wait, locked);
            else TuneRecords(f, wait, locked);
            TuneState(f, wait, locked);
            ink = Glow;
        }

        // What happens, and how long it already takes.
        void TuneState(Frame f, double wait, double locked)
        {
            ink = Glow;
            if (locked >= 0)
            {
                ink = Hot; if (locked > 0.7 || f.Blink) Ball(5, 4, 2.6, 1f);
                Clear(Pixel(Lang.T("ON THE AIR|AUF SENDUNG")), 12, 1); Label(Lang.T("ON THE AIR|AUF SENDUNG"), 12, 1, 1f);
                ink = Glow; var land = Pixel(Plain(f.TuneNote ?? "").ToUpperInvariant());
                Clear(land, 254 - land.W, 1); Blit(land, 254 - land.W, 1, 0.8f, 0, W);
                return;
            }
            string say = wait < 3 ? Lang.T("TUNING IN|SUCHE SIGNAL") : f.TuneFrom.Length > 0 && wait % 5 > 2.5 ? Lang.T("THE OLD STATION PLAYS ON|ALTER SENDER LÄUFT WEITER") : Lang.T("THE STATION IS SLOW|SENDER ANTWORTET LANGSAM");
            Clear(Pixel(say + "..."), 2, 1); Label(say + new string('.', (int)(wait * 4) % 4), 2, 1, 0.9f);
            if (wait >= 2) { ink = Silver; var s = Pixel((int)wait + " S"); Clear(s, 254 - s.W, 1); Blit(s, 254 - s.W, 1, 0.9f, 0, W); }
        }

        // Dark around the letters, so they can be read in front of anything.
        void Clear(Mask m, int x, int y) { Rect(x - 2, y - 1, m.W + 4, m.H + 2, 0f); }

        void Shade(Mask m, int x, int y, int left = 0, int right = W)
        {
            for (int j = 0; j < m.H; j++)
                for (int i = Math.Max(0, left - x); i < m.W && x + i < right; i++)
                    if (m.Bits[j * m.W + i]) Rect(x + i - 1, y + j - 1, 3, 3, 0f);
        }

        // The name we are waiting for, small at the foot.
        void TuneFoot(string name, double v)
        {
            if (v <= 0.02) return;
            name = Plain(name).ToUpperInvariant();
            while (name.Length > 8 && Pixel(name).W > 236) name = name.Substring(0, name.Length - 1);
            var m = Pixel(name);
            int x = (W - m.W) / 2;
            Clear(m, x, 56);
            ink = Silver; Blit(m, x, 56, (float)v, 0, W);
        }

        static double Part(int n) { return (Hash(n) & 4095) / 4095.0; }
        static double Spring(double x) { x = Math.Max(0, Math.Min(1, x)) - 1; return 1 + 2.4 * x * x * x + 1.4 * x * x; }       // a little too far, then back

        // ---------- 1: the old name falls to dust, a galaxy turns to the music, the dust becomes the new name ----------
        string dustName;
        int[] dustFrom, dustTo;

        static int[] Dust(Mask m)
        {
            var list = new List<int>();
            int x = 128 - m.W / 2, y = 35 - m.H / 2;
            for (int i = 0; i < m.Bits.Length; i++) if (m.Bits[i]) list.Add((y + i / m.W) * 1024 + x + i % m.W);
            return list.OrderBy(p => Hash(p)).ToArray();
        }

        void TuneDust(Frame f, double wait, double locked)
        {
            var to = TuneText(f.TuneTo);
            if (dustName != f.TuneFrom + "|" + f.TuneTo) { dustName = f.TuneFrom + "|" + f.TuneTo; dustTo = Dust(to); dustFrom = f.TuneFrom.Length > 0 ? Dust(TuneText(f.TuneFrom)) : new int[0]; }
            bool on = locked >= 0;
            int left = 128 - to.W / 2, top = 35 - to.H / 2, count = Math.Max(Math.Max(dustFrom.Length, dustTo.Length), 500) + 260;        // some dust stays behind the name
            double t = wait + Math.Max(0, locked), spin = f.TuneWay * (t * 1.5 + 1.2 * Ease(t / 1.2)), beat = Kick;
            if (!on || locked < 0.5) for (double a = 0; a < 2 * Math.PI; a += 0.05)       // the glowing core
            {
                double r = (5 + 3 * beat) * Math.Sqrt(Part((int)(a * 20) + (int)(t * 30) * 131)), k = Ease(wait / 0.8) * (on ? 1 - locked * 2 : 1);
                ink = Silver; Dot((int)(128 + Math.Cos(a) * r * 2.2), (int)(35 + Math.Sin(a) * r * 0.7), (float)k);
            }
            for (int i = 0; i < count; i++)
            {
                double h = Part(i), far = Part(i * 3 + 7), high = Part(i * 5 + 11);
                // two arms, the inner part turns faster
                double angle = (i & 1) * Math.PI + far * 3.6 * f.TuneWay + (h - 0.5) * (0.5 + 1.3 * high) + spin * (1.35 - 0.5 * far);
                double r = (7 + 112 * Math.Pow(far, 0.8)) * (1 + 0.12 * beat * (1 - far)), c = Math.Cos(angle), s = Math.Sin(angle);
                double x = 128 + c * r, y = 35 + s * r * 0.21 + c * r * 0.05 + (high - 0.5) * (3 + 9 * (1 - far));
                double v = (0.3 + 0.7 * h) * (0.7 + 0.3 * s);
                byte colour = far < 0.22 ? Silver : high > 0.93 ? Hot : Glow;
                double gone = Ease((t - high * 0.3) / 0.7);
                if (gone < 1)
                {
                    bool own = i < dustFrom.Length;
                    double sx = own ? dustFrom[i] % 1024 : x, sy = own ? dustFrom[i] / 1024 : y;
                    x = sx + (x - sx) * gone + Math.Sin(gone * Math.PI) * (h - 0.5) * 50; y = sy + (y - sy) * gone + Math.Sin(gone * Math.PI) * (high - 0.5) * 30;
                    v = own ? 0.9 + (v - 0.9) * gone : v * gone;
                    if (own && gone < 0.5) colour = Silver;
                }
                if (on)
                {
                    bool mine = i < dustTo.Length, stays = !mine && i >= count - 260;
                    double tx = mine ? dustTo[i] % 1024 : x, ty = mine ? dustTo[i] / 1024 : y;
                    double come = Ease((locked - 0.02 - 0.35 * (f.TuneWay > 0 ? tx : 256 - tx) / 256 - 0.12 * h) / 0.5);
                    x += (tx - x) * come; y += (ty - y) * come - Math.Sin(come * Math.PI) * (6 + 14 * (h - 0.3));
                    v = mine ? v + (1 - v) * come : stays ? v * (1 - 0.25 * come) : v * (1 - come);
                    if (mine && come > 0.6) colour = Silver;
                }
                ink = colour; Dot((int)Math.Round(x), (int)Math.Round(y), (float)v);
            }
            if (locked > 1) Shade(to, left, top);
            if (locked > 1) Chrome(to, left, top, 1, (int)((locked - 1) * 420) - 60, 0, W);
            if (!on) TuneFoot(f.TuneTo, 0.85 * Ease((wait - 0.5) / 0.4));
        }

        // ---------- 2: through the stars, the new name comes out of the far end ----------
        // A picture of letters in any size, its middle at cx, cy.
        void Scaled(Mask m, double cx, double cy, double size, float v)
        {
            double w = m.W * size / 2, h = m.H * size / 2;
            for (int y = (int)Math.Max(0, cy - h); y < Math.Min(H, cy + h); y++)
                for (int x = (int)Math.Max(0, cx - w); x < Math.Min(W, cx + w); x++)
                {
                    int i = (int)((x + 0.5 - cx + w) / size), j = (int)((y + 0.5 - cy + h) / size);
                    if (i >= 0 && j >= 0 && i < m.W && j < m.H && m.Bits[j * m.W + i]) Set(x, y, v);
                }
        }

        void TuneWarp(Frame f, double wait, double locked)
        {
            bool on = locked >= 0;
            double full = 0.22 + 0.75 * Ease(wait / 1.3) + 0.12 * Math.Sin(wait * 2.1), speed = on ? 0.05 + (full - 0.05) * (1 - Ease(locked / 0.7)) : full;
            tuneRun += speed * f.Delta;
            double t = wait + Math.Max(0, locked);
            for (int i = 0; i < 230; i++)
            {
                double way = Part(i * 3 + 1) + tuneRun * 1.3, z = 1 - (way - Math.Floor(way)), angle = Part(i * 7 + (int)Math.Floor(way) * 911) * 2 * Math.PI, lane = 5 + 13 * Part(i * 11 + 5);
                double near = lane / Math.Max(0.02, z), past = lane / (z + 0.03 + speed * 0.16), c = Math.Cos(angle) * 1.9, s = Math.Sin(angle) * 0.8;
                if (Math.Abs(c * past) > 130 && Math.Abs(s * past) > 34) continue;
                near = Math.Min(near, 170);
                ink = i % 9 == 0 ? Hot : i % 5 < 2 ? Silver : Glow;
                Line(128 + c * past, 34 + s * past, 128 + c * near, 34 + s * near, (float)(0.15 + 0.85 * Math.Pow(1 - z, 0.8)));
            }
            // gates of light, broken like a radar ring
            for (int k = 0; k < 4; k++)
            {
                double way = k / 4.0 + tuneRun * 0.75, z = 1 - (way - Math.Floor(way)), r = 7 / Math.Max(0.03, z), v = 0.75 * (1 - z) * (on ? 1 - Ease(locked / 0.35) : Ease(wait / 0.5));
                if (r > 150 || v < 0.03) continue;
                ink = Glow;
                for (double a = 0; a < Math.PI * 2; a += 0.6 / r) if (((int)(a * 6 / Math.PI + t * 2.5 * (k % 2 * 2 - 1) + 24) & 3) != 0) Dot((int)Math.Round(128 + Math.Cos(a) * r * 1.9), (int)Math.Round(34 + Math.Sin(a) * r * 0.8), (float)v);
            }
            double gone = t / 0.5;          // also when the new station answers at once
            if (gone < 1 && f.TuneFrom.Length > 0) { ink = Silver; Scaled(TuneText(f.TuneFrom), 128, 34, 1 + 7 * gone * gone * gone, (float)(1 - gone * gone)); }
            if (!on) { TuneFoot(f.TuneTo, 0.85 * Ease((wait - 0.5) / 0.4)); return; }
            var to = TuneText(f.TuneTo);
            if (locked < 0.55) { ink = Silver; Scaled(to, 128, 34, Math.Max(0.04, Spring(locked / 0.55)), (float)Math.Min(1, 0.4 + locked * 2)); }
            else { Shade(to, 128 - to.W / 2, 34 - to.H / 2); Chrome(to, 128 - to.W / 2, 34 - to.H / 2, 1, (int)((locked - 0.55) * 330) - 40, 0, W); }
            if (locked < 0.6)
            {
                double r = 4 + locked * 150; ink = Silver;
                for (double a = 0; a < Math.PI * 2; a += 0.5 / r) if (((int)(a * 40 / r * 4) & 3) != 3) Dot((int)Math.Round(128 + Math.Cos(a) * r * 1.9), (int)Math.Round(34 + Math.Sin(a) * r * 0.8), (float)(0.8 * (1 - locked / 0.6)));
            }
        }

        // ---------- 3: over the mountains at night, behind the summit with the new mast the sun comes up ----------
        // 1 on a peak, 0 in the valley; peaks at every multiple of step
        static double Ridge(double p, double step) { double s = p / step - Math.Round(p / step); return 1 - Math.Pow(Math.Abs(s) * 2, 0.85); }

        void Mast(double x, double foot, int high, double t, double waves)
        {
            int cx = (int)Math.Round(x), y = (int)Math.Round(foot);
            if (cx < -60 || cx > W + 60) return;
            ink = Silver;
            for (int j = 0; j < high; j++) { float v = 0.9f; int wide = (high - j) / 4; Dot(cx - wide, y - j, v); Dot(cx + wide, y - j, v); if (j % 3 == 0) Rect(cx - wide, y - j, 2 * wide + 1, 1, 0.6f); }
            ink = Hot; Ball(cx, y - high, 1.5, (t * 1.6) % 1 < 0.6 ? 1f : 0.35f);
            if (waves <= 0) return;
            for (int k = 0; k < 3; k++)
            {
                double r = (t * 22 + k * 12) % 36, v = waves * (1 - r / 36);
                ink = k == 0 ? Silver : Glow;
                if (r > 2) for (double a = Math.PI * 1.1; a < Math.PI * 1.9; a += 0.5 / r) Dot((int)Math.Round(cx + Math.Cos(a) * r * 1.5), (int)Math.Round(y - high + Math.Sin(a) * r), (float)v);
            }
        }

        void TuneSummit(Frame f, double wait, double locked)
        {
            bool on = locked >= 0;
            double snap = on ? Ease(locked / 0.8) : 0, t = wait + Math.Max(0, locked), day = on ? Ease((locked - 0.35) / 0.8) : 0;
            tuneRun += f.TuneWay * (on ? 150 * (snap - tuneSnap) : (95 + 35 * Math.Sin(wait * 1.6) + 190 * Math.Exp(-wait * 3)) * f.Delta);
            tuneSnap = snap;
            double main = 128 + f.TuneWay * 200 * (1 - snap), peak = 43;
            // stars, then the sun
            for (int i = 0; i < 90; i++)
            {
                double x = ((Part(i) * W - tuneRun * 0.06) % W + W) % W; ink = i % 4 == 0 ? Silver : Glow;
                Dot((int)x, 9 + (int)(Part(i * 3) * 36), (float)((0.25 + 0.5 * Math.Abs(Math.Sin(t * (1 + i % 5 * 0.4) + i))) * (1 - day)));
            }
            if (day > 0)
            {
                double sy = 58 - 13 * day;
                ink = Hot;
                for (int y = 9; y < 60; y++) for (int x = 0; x < W; x++)         // the glow of the morning, with thin clouds in it
                {
                    double dx = (x - main) * 0.36, dy = y - sy, r = Math.Sqrt(dx * dx + dy * dy), cloud = Math.Sin(y * 1.15 + Math.Sin(x * 0.035 + y * 0.4 + t * 0.5) * 1.6);
                    double v = day * Math.Pow(Math.Max(0, 1 - r / 50), 1.4) * (0.62 + 0.26 * cloud);
                    if (v > 0.03) Dot(x, y, (float)v);
                }
                Ball(main, sy, 15 * day, 1f);
            }
            // two ranges, the near one has snow and masts
            var near = new double[W + 1];
            for (int x = 0; x < W; x++)
            {
                double p = x + tuneRun * 0.4 + 900, high = (6 + 15 * Ridge(p, 61) + 5 * Ridge(p, 23)) * (1 - 0.3 * day);
                int y0 = (int)(62 - high);
                for (int y = y0; y < H; y++) { ink = Glow; Set(x, y, y == y0 ? 0.5f : 0.12f); }
            }
            for (int x = 0; x <= W; x++)
            {
                double p = x + tuneRun, high = (1 + 23 * Ridge(p, 128) + 5 * Ridge(p + 37, 43) * Math.Min(1, Math.Abs(p / 128 - Math.Round(p / 128)) * 5) + 0.9 * Math.Sin(p * 0.8)) * (1 - 0.6 * day), d = Math.Abs(x - main);
                if (on) high = Math.Max(high, (64 - peak) - d * 0.45 - 2.2 * Math.Abs(Math.Sin(d * 0.3)) * Math.Min(1, d / 8));
                near[x] = 64 - high;
            }
            for (int x = 0; x < W; x++)
            {
                int top = (int)Math.Round(near[x]); bool lit = near[x + 1] < near[x] == f.TuneWay > 0;
                double snow = Math.Max(0, 54 - near[x]) * 0.6 + (Hash((int)Math.Floor(x + tuneRun)) & 1);
                for (int y = top; y < H; y++)
                {
                    bool white = y - top < snow;
                    ink = y == top || white ? Silver : Glow;
                    Set(x, y, y == top ? 0.95f : white ? (lit ? 0.8f : 0.4f) : (float)((lit ? 0.42 : 0.16) * (1 - (y - top) / 40.0)));
                }
            }
            for (int k = (int)Math.Floor(tuneRun / 128) - 1; k <= (int)Math.Floor((tuneRun + W) / 128) + 1; k++)
            {
                double x = k * 128 - tuneRun;
                if (x > 0 && x < W && snap < 0.5 && (!on || Math.Abs(x - main) > 40)) Mast(x, near[(int)x], 8, t + k * 0.37, 0.75 * (1 - snap * 2));
            }
            if (on) Mast(main, peak, 8, t, 1 - 0.5 * day);

            // the old name stays behind, the new one stands in the sky as stars until it is found
            double gone = Ease(t / 0.5);
            if (gone < 1 && f.TuneFrom.Length > 0) { ink = Glow; var old = TuneText(f.TuneFrom); Blit(old, (int)(128 - old.W / 2 - f.TuneWay * gone * 230), 9, (float)(1 - gone), 0, W); }
            var to = TuneText(f.TuneTo);
            int left = 128 - to.W / 2;
            if (on) Shade(to, left, 9);
            double edge = f.TuneWay > 0 ? (locked - 0.25) * 520 : W - (locked - 0.25) * 520;
            for (int j = 0; j < to.H; j++) for (int i = 0; i < to.W; i++)
            {
                if (!to.Bits[j * to.W + i]) continue;
                int n = Hash(j * 997 + i); bool here = on && (f.TuneWay > 0 ? left + i < edge : left + i > edge);
                if (here) { ink = Silver; Set(left + i, 9 + j, 1f); continue; }
                double v = Ease((t - 0.25 - 0.4 * Part(n)) / 0.4) * (0.22 + 0.5 * Math.Pow(Math.Abs(Math.Sin(t * 2.2 + n % 64)), 2));
                ink = n % 3 == 0 ? Silver : Glow; if (v > 0.03) Set(left + i, 9 + j, (float)v);
            }
            if (locked > 0.8) Chrome(to, left, 9, 1, (int)((locked - 0.8) * 330) - 40, 0, W);
        }

        // ---------- 4: the board of an old airport ----------
        const string FlapSigns = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

        static string[] FlapLines(string name)
        {
            name = Plain(name).ToUpperInvariant();
            if (name.Length <= 16) return new[] { name };
            int cut = name.LastIndexOf(' ', 16);
            if (cut < 1) cut = 16;
            string first = name.Substring(0, cut).Trim(), rest = name.Substring(cut).Trim();
            return new[] { first, rest.Length > 16 ? rest.Substring(0, 15) + "." : rest };
        }

        static char FlapAt(string[] lines, int rows, int row, int column, int columns)
        {
            if (lines.Length < rows) { if (row > 0) return ' '; }
            int i = column - (columns - lines[row].Length) / 2;
            return i < 0 || i >= lines[row].Length ? ' ' : lines[row][i];
        }

        // wide and half: the size of one sign; p = how far the upper half has fallen
        void Flap(int x, int wide, int middle, int half, char old, char next, double p, float bright)
        {
            int size = (int)Math.Min(wide * 0.98, half * 1.5);
            Mask a = Text(old.ToString(), size, true), b = Text(next.ToString(), size, true);
            for (int j = -half; j < half; j++)
            {
                bool moving = false, first; double from = j;
                if (j < 0) { first = p < 0.5 && -j <= half * (1 - 2 * p); if (first) { from = j / (1 - 2 * p); moving = p > 0; } }
                else { first = !(p >= 0.5 && j < half * (2 * p - 1)); if (!first) { from = j / (2 * p - 1); moving = p < 1; } }
                var m = first ? a : b;
                int row = (int)Math.Floor(from + size * 0.62), side = j == -half || j == half - 1 ? 1 : 0, at = x + (wide - m.W + 2) / 2;
                ink = Glow; Rect(x + side, middle + j, wide - 2 * side, 1, j == 0 ? 0f : moving ? 0.34f : j < 0 ? 0.17f : 0.11f);
                ink = Silver;
                if (row >= 0 && row < m.H) for (int i = 0; i < m.W; i++) if (m.Bits[row * m.W + i] && at + i >= x && at + i < x + wide) Set(at + i, middle + j, j == 0 ? bright * 0.4f : moving ? bright * 0.8f : bright);
            }
        }

        void TuneFlaps(Frame f, double wait, double locked)
        {
            bool on = locked >= 0;
            string[] from = FlapLines(f.TuneFrom), to = FlapLines(f.TuneTo);
            int rows = Math.Max(from.Length, to.Length), columns = Math.Max(9, Math.Max(from.Max(s => s.Length), to.Max(s => s.Length)));
            if (((columns - to[0].Length) & 1) != 0 && columns < 16) columns++;         // then the name stands in the middle
            int pitch = W / columns, edge = (W - pitch * columns) / 2, tall = rows == 2 ? 10 : columns <= 12 ? 18 : 15;
            for (int row = 0; row < rows; row++)
                for (int k = 0; k < columns; k++)
                {
                    double order = (f.TuneWay > 0 ? k : columns - 1 - k) * 16.0 / columns;
                    double begun = Math.Max(0, wait - order * 0.025 - row * 0.1), lag = order * 0.5 + row * 1.3;
                    double at = 8 * begun + 3 * (Math.Sin(2.4 * begun - lag) - Math.Sin(-lag)), end = Math.Ceiling(at) + 3 + order * 0.45 + row * 2;
                    end = Math.Floor(end);
                    bool still = on && at + locked * 15 >= end;
                    if (on) at = Math.Min(end, at + locked * 15);
                    int step = (int)Math.Floor(at), seed = k * 131 + row * 3571;
                    char last = FlapAt(to, rows, row, k, columns);
                    Func<int, char> sign = n => n <= 0 ? FlapAt(from, rows, row, k, columns) : on && n >= end ? last : FlapSigns[Hash(seed + n) % FlapSigns.Length];
                    float bright = still ? 1f : on ? 0.75f : 0.6f;
                    Flap(edge + k * pitch, pitch - 1, rows == 1 ? 34 : 22 + row * 21, tall, sign(step), sign(step + 1), still ? 0 : at - step, bright);
                }
            if (on && locked > 0.9)         // a light runs over the finished board
            {
                double beam = f.TuneWay > 0 ? (locked - 0.9) * 420 - 30 : 286 - (locked - 0.9) * 420;
                ink = Silver;
                for (int y = 11; y < 55; y++) for (int x = (int)Math.Max(0, beam - 14); x < Math.Min(W, beam + 14); x++)
                    { int i = y * W + x; double k = 1 - Math.Abs(x - beam - (34 - y) * 0.4) / 12; if (draw[i] > 0.05f && k > 0) draw[i] = (float)Math.Min(1, draw[i] + 0.3 * k); }
            }
            if (!on) TuneFoot(f.TuneTo, 0.85 * Ease((wait - 0.5) / 0.4));
        }

        // ---------- 5: the record changer looks for the right record ----------
        void TuneRecords(Frame f, double wait, double locked)
        {
            bool on = locked >= 0;
            int way = f.TuneWay;
            double u = wait * 1.9, whole = Math.Floor(u), run = 58 * (whole + Ease((u - whole) * 1.35)), land = on ? Ease(locked / 0.6) : 0;
            for (int k = -6; k < 60; k++)
            {
                double x = 24.5 + way * (k * 58 - run - 60 * land);
                if (x < -30 || x > W + 30) continue;
                double near = Math.Exp(-(x - 140.5) * (x - 140.5) / 1800), r = 16 + 5 * near;
                if (k == 0 && wait < 0.4) r = 16 + 6 * (1 - wait / 0.4);
                Record(x, 33 + 60 * land * land + (1 - near) * 1.5, r, x / (r * 3.5), k % 3 == 0 ? Kick : 0.2 * (k % 3));
            }
            if (!on)
            {
                // the gripper looks at each one
                double down = 10 + 2.5 * Math.Sin((u - whole) * Math.PI); ink = Hot;
                for (int d = 0; d < 4; d++) Rect(140 - 3 + d, (int)down + d, 7 - 2 * d, 1, 1f);
                double gone = wait / 0.35;
                if (gone < 1 && f.TuneFrom.Length > 0) { ink = Silver; var old = TuneText(f.TuneFrom, 186); int l = 64 + (int)(old.W * (way > 0 ? gone : 0)), r = 64 + (int)(old.W * (way > 0 ? 1 : 1 - gone)); Shade(old, 64, 22, l, r); Blit(old, 64, 22, 1f, l, r); }
                TuneFoot(f.TuneTo, 0.85 * Ease((wait - 0.5) / 0.4));
                return;
            }
            // the right one rolls in, the arm comes down, the name is played from it
            double px = (way > 0 ? 290 : -40) + (24.5 - (way > 0 ? 290 : -40)) * Ease(locked / 0.5) - way * 5 * Math.Sin(Math.PI * Math.Max(0, Math.Min(1, (locked - 0.42) / 0.25))), turn = px / 77 + Math.Max(0, locked - 0.6);
            Record(px, 33, 22, turn, Kick);
            double arm = Ease((locked - 0.45) / 0.3), seen = Ease((locked - 0.4) / 0.15);
            double ax = 58, ay = 13, ex = 60 + (39 - 60) * arm, ey = 47 + (44 - 47) * arm - 5 * Math.Sin(arm * Math.PI);
            ink = Silver;
            if (seen > 0) { Ball(ax, ay, 2.6, (float)seen); Line(ax, ay, ex + 4, ey - 8, (float)seen); Line(ax + 1, ay, ex + 5, ey - 8, (float)(0.6 * seen)); Line(ex + 4, ey - 8, ex, ey, (float)seen); ink = Hot; Rect((int)ex - 1, (int)ey - 1, 3, 3, (float)seen); }
            double told = (locked - 0.7) / 0.45;
            if (told <= 0) return;
            var to = TuneText(f.TuneTo, 186);
            int cut = 66 + (int)(to.W * Math.Min(1, told));
            Chrome(to, 66, 14, 1, told < 1 ? cut : 66 + (locked - 1.15) * 330, 66, cut);
            if (told < 1) { ink = Hot; Rect(cut, 14, 1, to.H, 1f); for (int i = 0; i < 9; i++) Dot(cut + (int)(Part(i + (int)(locked * 60) * 17) * 12), 14 + (int)(Part(i * 3 + (int)(locked * 60) * 23) * to.H), 0.8f); }
            for (int x = 66; x < 66 + (int)(186 * Math.Min(1, told)); x++)      // the groove
            {
                double v = f.Audio.Level[(x - 66) / 6 % Analyzer.Bands] * 7 * Math.Sin(x * 1.1 - locked * 30);
                ink = Math.Abs(v) > 4 ? Silver : Glow; for (int y = (int)Math.Min(0, v); y <= Math.Max(0, v); y++) Dot(x, 47 + y, 0.75f);
            }
        }
    }
}
