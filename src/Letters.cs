// How the song name comes and goes: thirteen ways to build it out of dots, never the same twice in a row.
using System;

namespace RetroDeck
{
    public partial class Oel
    {
        const int Ways = 13, BySnow = 0, ByFlaps = 1, ByEagle = 2, ByDrop = 3, BySwarm = 4, ByTyping = 5, ByLaser = 6, ByWave = 7, ByRidge = 8, BySpread = 9, ByGlitch = 10, ByRain = 11, ByClimber = 12;
        static readonly double[] WayTime = { 1.8, 1.4, 1.6, 1.2, 1.1, 1.2, 1.1, 1.2, 1.1, 0.8, 0.8, 1.2, 2.4 };

        // One showing of the name: how far it is built (1 = complete), by which way, and since when it stands there.
        struct Showing { public double Since, Built; public int Way; public bool Leaving; }

        static int PickWay(Track tr, int turn) { return (Math.Abs(Hash((tr.Title + tr.Artist).Length * 31 + (tr.Title.Length > 0 ? tr.Title[0] : 7))) % Ways + turn * 5) % Ways; }

        // On screens that always show the name it leaves every now and then, and comes back another way.
        Showing Resident(Frame f)
        {
            double every = f.Titles == 1 ? 20 : TitleEvery[f.Titles], age = Math.Max(0, f.TrackAge);
            var s = new Showing { Since = age, Built = 1 };
            int turn = 0;
            if (every > 0 && f.Track.Playing) { turn = (int)(age / every); s.Since = age - turn * every; }
            s.Way = PickWay(f.Track, turn);
            if (f.Titles == 2) { s.Way = BySpread; s.Built = age / 0.4; return s; }
            s.Built = s.Since / WayTime[s.Way];
            if (every > 0 && f.Track.Playing && every - s.Since < 0.8) { s.Leaving = true; s.Built = (every - s.Since) / 0.8; s.Way = PickWay(f.Track, turn + 2); if (s.Way == ByClimber) s.Way = ByDrop; }
            return s;
        }

        // ---------- one line of text ----------
        // Long text scrolls after a pause. span: the width over which the change travels.
        void NameLine(string text, int size, bool bold, int x, int y, int width, float v, Showing s, double late)
        {
            var m = Text(text, size, bold);
            double built = s.Leaving ? s.Built : s.Built - late;
            int span = Math.Max(30, Math.Min(width, m.W));
            if (m.W <= width) { Build(m, x, y, x, x + width, x, span, built, s.Way, s.Leaving, v); return; }
            int loop = m.W + 40, offset = (int)(Math.Max(0, s.Since - 2.2) * 30) % loop;
            Build(m, x - offset, y, x, x + width, x, span, built, s.Way, s.Leaving, v);
            Build(m, x - offset + loop, y, x, x + width, x, span, built, s.Way, s.Leaving, v);
        }

        static double Clip(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }

        static double Bounce(double q)
        {
            if (q < 0.5) return q * q * 4;
            if (q < 0.8) { q = (q - 0.65) / 0.15; return 1 - 0.22 * (1 - q * q); }
            q = (q - 0.9) / 0.1; return 1 - 0.06 * (1 - q * q);
        }

        // Letters are found by the empty columns between them.
        static int[] Pieces(Mask m)
        {
            if (m.Piece != null) return m.Piece;
            var first = new int[m.W];
            int from = 0; bool gap = true;
            for (int i = 0; i < m.W; i++)
            {
                bool any = false;
                for (int j = 0; j < m.H && !any; j++) any = m.Bits[j * m.W + i];
                if (any && gap) from = i;
                gap = !any; first[i] = any ? from : i;
            }
            return m.Piece = first;
        }

        // Draws the text at (x, y), built to the part k. Only between left and right.
        void Build(Mask m, int x, int y, int left, int right, int start, int span, double k, int way, bool leaving, float v)
        {
            if (k <= 0) return;
            if (k >= 1) { Blit(m, x, y, v, left, right); return; }
            byte colour = ink;
            var first = Pieces(m);
            double t = now;
            int seed = (int)(t * 18);
            for (int i = Math.Max(0, left - x); i < m.W && x + i < right; i++)
            {
                int X = x + i;
                double u = (X - start) / (double)span, letter = (x + first[i] - start) / (double)span;
                if (way == ByFlaps)
                {
                    double q = Clip(k * 2.1 - letter * 1.1);
                    if (q <= 0) continue;
                    int other = i, flip = (int)(q * 5);
                    if (flip < 4) other = (first[i] * 7 + flip * 53 + 11) % m.W + i - first[i];      // some other letter first
                    double lid = Math.Abs(Math.Cos(q * 5 * Math.PI)), mid = m.H / 2.0;
                    if (other >= m.W) continue;
                    for (int j = 0; j < m.H; j++)
                    {
                        int sj = (int)Math.Round((j - mid) / Math.Max(0.12, lid) + mid);
                        if (sj >= 0 && sj < m.H && m.Bits[sj * m.W + other]) Set(X, y + j, v * (float)(flip < 4 ? 0.55 + 0.3 * lid : 0.7 + 0.3 * lid));
                    }
                    continue;
                }
                for (int j = 0; j < m.H; j++)
                {
                    if (!m.Bits[j * m.W + i]) continue;
                    double px = X, py = y + j, b = v, h = Hash(i * 31 + j * 977) % 100 / 100.0, q;
                    byte c = colour;
                    switch (way)
                    {
                        case BySnow:
                            q = Clip(k * 2.3 - h * 0.95 - u * 0.35); if (q <= 0) continue;
                            if (leaving) py += (1 - q) * (1 - q) * 26; else { py -= (1 - q) * (py + 5); px += Math.Sin(q * 7 + h * 6) * 6 * (1 - q); }
                            if (q < 1) c = Silver; if (leaving) b *= q; break;
                        case ByEagle:
                        case ByClimber:
                        {
                            double pos = Walk(k, leaving, start, span), behind = pos - 4 - X;
                            if (leaving ? X < pos : behind < 0) continue;
                            if (way == ByClimber) { double up = Clip(behind / 16); py += (1 - Bounce(up)) * m.H; if (py > y + m.H - 1) continue; }
                            else if (!leaving && behind < 14) { py += Math.Sin(behind * 0.9 + t * 20) * (1 - behind / 14) * 3; c = Silver; }
                            break;
                        }
                        case ByDrop:
                            q = Clip(k * 2 - letter); if (q <= 0) continue;
                            if (leaving) { py += (1 - q) * (1 - q) * 34; b *= q; } else py -= (1 - Bounce(q)) * 26; break;
                        case BySwarm:
                        {
                            q = Ease(Clip(k * 1.35 - h * 0.35)); double turn = h * 44 + (1 - q) * 3.4, far = (1 - q) * 90;
                            px += Math.Cos(turn) * far; py += Math.Sin(turn) * far * 0.35; b *= 0.25 + 0.75 * q; break;
                        }
                        case ByTyping: if (leaving ? letter > k : letter > k * 1.04) continue; break;
                        case ByLaser:
                            if (leaving ? u < 1 - k : u > k) continue;
                            if (!leaving && k - u < 0.14) { c = Hot; if (k - u < 0.04) b = 1; } break;
                        case ByWave: q = Clip(k * 1.8 - u * 0.8); py += Math.Sin((1 - q) * 8) * (1 - q) * 15; b *= q; break;
                        case ByRidge:
                            py += (1 - Ease(k)) * m.H * 1.1; if (py >= y + m.H - 1 - RidgeAt(X, k)) continue; break;
                        case BySpread: { double mid = start + span / 2.0; px = mid + (X - mid) * Ease(k); b *= k; break; }
                        case ByGlitch:
                        {
                            int r = Hash(j / 2 * 91 + seed * 13); if (r % 100 / 100.0 > k * 1.5) continue;
                            px += (r / 100 % 61 - 30) * (1 - k) * (1 - k); if (r % 3 == 0 && k < 0.8) c = Hot; break;
                        }
                        default:                                      // rain: every column fills behind its own drop
                            q = Clip(k * 1.9 - Hash(X / 2) % 100 / 110.0); if (leaving ? j < (1 - q) * m.H : j > q * m.H) continue;
                            if (!leaving && q < 1 && j > q * m.H - 2) { c = Silver; b = 1; } break;
                    }
                    int qx = (int)Math.Round(px);
                    if (qx < left || qx >= right) continue;
                    ink = c; Set(qx, (int)Math.Round(py), (float)b);
                }
            }
            ink = colour;
        }

        static double Walk(double k, bool leaving, int start, int span) { return start - 12 + (leaving ? 1 - k : k) * (span + 34); }

        static double RidgeAt(int x, double k) { return (Math.Abs((x * 0.37) % 9 - 4.5) + Math.Abs((x * 0.11) % 5 - 2.5) * 1.6) * Math.Sin(Clip(k) * Math.PI) * 0.8; }

        // Whoever does the work: the eagle, the climber, the beam, the ridge. Once for all lines, from top to foot.
        void Worker(Showing s, int start, int span, int top, int foot)
        {
            double k = s.Built;
            if (k <= 0 || k >= 1) return;
            byte before = ink;
            double pos = Walk(k, s.Leaving, start, span);
            if (s.Way == ByEagle) EagleSide(pos + 6, (top + foot) / 2.0, (foot - top) / 52.0, Flap(now, 13), true);
            else if (s.Way == ByClimber)
            {
                Walker(pos + 3, foot, 0.52, pos * 0.22, 0.25, k > 0.9 ? 1 : 0, 0, 0, 0);
                ink = Silver; for (int i = 1; i < 12; i++) Dot((int)pos - i, (int)(foot - 4 + Math.Sin(i * 0.5) * 1.5), 0.6f);       // the rope the letters hang on
            }
            else if (s.Way == ByLaser)
            {
                int x = start + (int)((s.Leaving ? 1 - k : k) * span);
                ink = Hot; Rect(x, top, 1, foot - top, 1f);
                for (int n = 0; n < 9; n++) { int h = Hash(n * 17 + (int)(now * 30)); ink = n % 3 == 0 ? Silver : Hot; Dot(x - h % 11, top + h / 11 % Math.Max(1, foot - top), 0.9f); }
            }
            else if (s.Way == ByTyping && !s.Leaving) { ink = Silver; Rect(start + (int)(k * 1.04 * span) + 2, top + 3, 5, Math.Max(4, (foot - top) / 2 - 3), 0.95f); }
            else if (s.Way == ByRidge)
            {
                ink = Silver;
                for (int x = start; x < start + span; x++) Set(x, (int)(foot - 1 - RidgeAt(x, k)), 0.85f);
            }
            else if (s.Way == ByRain && !s.Leaving)
            {
                for (int x = start & ~1; x < start + span; x += 2)
                {
                    double q = k * 1.9 - Hash(x / 2) % 100 / 110.0; if (q <= 0 || q >= 1) continue;
                    ink = Glow; for (int j = 0; j < 6; j++) Dot(x, (int)(top - 6 + q * (foot - top + 6)) - j, 0.8f - j * 0.13f);
                }
            }
            ink = before;
        }

        // Title and artist in one line, each in its own ink.
        void NameStrip(Track track, int y, Showing s)
        {
            var title = Text(track.Title, 11, true);
            var artist = Text(track.Artist, 11, false);
            int gap = track.Artist.Length > 0 ? 10 : 0, all = title.W + gap + (gap > 0 ? artist.W : 0), room = W - 12;
            int loop = all + 40, offset = all <= room ? 0 : (int)(Math.Max(0, s.Since - 2.2) * 30) % loop, span = Math.Min(room, all);
            for (int copy = 0; copy < (all <= room ? 1 : 2); copy++)
            {
                int x = 6 - offset + copy * loop;
                ink = Silver; Build(title, x, y, 6, W - 6, 6, span, s.Built, s.Way, s.Leaving, 1f);
                ink = Glow; if (gap > 0) Build(artist, x + title.W + gap, y, 6, W - 6, 6, span, s.Built, s.Way, s.Leaving, 0.8f);
            }
            Worker(s, 6, span, y + 1, y + 15);
            ink = Glow;
        }
    }
}
