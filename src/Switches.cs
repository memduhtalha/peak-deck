// The big changes between two screens (DISP, VIS, presets, the automatic show): an avalanche, the wings
// of the eagle, a strip of film, a skier who cuts the picture in two ...
using System;

namespace RetroDeck
{
    public partial class Oel
    {
        const int Switches = 11;
        static readonly double[] SwitchTime = { 0.95, 0.95, 0.65, 0.75, 0.6, 0.9, 0.6, 0.55, 0.8, 1.05, 0.9 };
        readonly int[] previousTint = new int[W * H], nextTint = new int[W * H];
        readonly float[] nextV = new float[W * H];
        readonly byte[] nextInk = new byte[W * H];
        int switching = -1, switches;
        readonly int[] switchedAt = new int[Switches];
        double switchK;

        // The new picture arrives with a show.
        public void Switch() { int n; do n = rnd.Next(Switches); while (switchedAt[n] > 0 && switches - switchedAt[n] < 5); Switch(n); }        // not one of the last five

        public void Switch(int kind)
        {
            Array.Copy(shown, previous, shown.Length); Array.Copy(shownTone, previousTone, tone.Length); Array.Copy(tint, previousTint, tint.Length);
            switchedAt[kind] = ++switches; switching = kind; switchK = 0; wipe = 1;
        }

        void Old(int to, int x, int y, float f)
        {
            if (x < 0 || x >= W || y < 0 || y >= H) { draw[to] = 0; return; }
            int i = y * W + x; draw[to] = previous[i] * f; tone[to] = previousTone[i]; tint[to] = previousTint[i];
        }

        void New(int to, int x, int y, float f)
        {
            if (x < 0 || x >= W || y < 0 || y >= H) { draw[to] = 0; return; }
            int i = y * W + x; draw[to] = nextV[i] * f; tone[to] = nextInk[i]; tint[to] = nextTint[i];
        }

        void Paint(int to, byte colour, double v) { draw[to] = (float)v; tone[to] = colour; tint[to] = 0; }

        // Mixes the picture that was and the one just drawn. True while the change goes on.
        bool Change(Frame f)
        {
            if (switching < 0) return false;
            switchK += f.Delta / SwitchTime[switching];
            if (switchK >= 1) { switching = -1; return false; }
            double k = switchK, e = Ease(k), t = f.Time;
            Array.Copy(draw, nextV, draw.Length); Array.Copy(tone, nextInk, tone.Length); Array.Copy(tint, nextTint, tint.Length);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    switch (switching)
                    {
                        case 0:                                       // the avalanche buries the old picture
                        {
                            double front = k * 128 - 30 + Math.Sin(x * 0.09 + k * 5) * 5 + Math.Sin(x * 0.23 - k * 9) * 3 - Math.Abs(x - 128) * 0.12, d = front - y;
                            if (d < 0) Old(i, x, y, d > -10 ? 0.7f : 1f);
                            else if (d > 34 || (d > 20 && Hash(x * 13 + y * 7) % 100 < (d - 20) * 7)) New(i, x, y, 1);
                            else Paint(i, Silver, ((x + y) & 1) == 0 ? 0.6 : 0.35);
                            break;
                        }
                        case 1: { double edge_ = -70 + e * 400 - (y - 32) * 0.5; if (x < edge_ - 30) New(i, x, y, (float)Math.Min(1, (edge_ - 30 - x) / 22 + 0.35)); else Old(i, x, y, 1); break; }     // behind the eagle
                        case 2:                                       // one picture further on the film
                        {
                            double pull = e + Math.Sin(k * Math.PI * 6) * 0.015 * (1 - k); int s = (int)Math.Round(pull * (H + 14)), sy = y + s;
                            if (sy < H) Old(i, x, sy, 1); else if (sy >= H + 14) New(i, x, sy - H - 14, 1);
                            else { int r = sy - H; bool hole = r > 3 && r < 10 && x % 14 > 3 && x % 14 < 11; Paint(i, Silver, hole ? 0.9 : r == 0 || r == 13 ? 0.5 : 0.10); }
                            break;
                        }
                        case 3:                                       // small boards turn over, corner to corner
                        {
                            int bx = x / 16, by = y / 16; double q = Clip(k * 2.3 - (bx + by * 1.5) / 20.5 * 1.3), w = Math.Cos(q * Math.PI), m = bx * 16 + 7.5, sx = m + (x - m) / Math.Max(0.06, Math.Abs(w));
                            if (sx < bx * 16 - 0.5 || sx > bx * 16 + 15.5) { draw[i] = 0; break; }
                            float lit = (float)(0.45 + 0.55 * Math.Abs(w)); if (w > 0) Old(i, (int)Math.Round(sx), y, lit); else New(i, (int)Math.Round(sx), y, lit); break;
                        }
                        case 4:                                       // a cube turns
                        {
                            double edge_ = W * (1 - e);
                            if (x < edge_) { double u = x / edge_, high = 1 - 0.35 * e * (1 - u); Old(i, (int)(u * W), (int)Math.Round(32 + (y - 31.5) / high - 0.5), (float)(1 - 0.75 * e)); }
                            else { double u = (x - edge_) / (W - edge_), high = 1 - 0.35 * (1 - e) * u; New(i, (int)(u * W), (int)Math.Round(32 + (y - 31.5) / high - 0.5), (float)(0.25 + 0.75 * e)); if (x < edge_ + 1) Paint(i, Silver, 0.8); }
                            break;
                        }
                        case 5: New(i, x, y, (float)Math.Min(1, 0.15 + k * 1.2)); break;        // breaks; the splinters come below
                        case 6:                                       // between two stations
                        {
                            double noise = Hash(x * 131 + y * 7919 + (int)(k * 14) * 104729) % 100 / 100.0, storm = Math.Sin(k * Math.PI);
                            int shift = (int)((Hash(y / 3 + (int)(k * 16) * 71) % 41 - 20) * storm), roll = (int)(k * 3 * H) % H;
                            if (noise < storm * 0.75) Paint(i, noise * 100 % 3 < 1 ? Silver : Glow, noise * 1.1 / Math.Max(0.4, storm)); else if (k < 0.5) Old(i, x + shift, (y + roll) % H, 1); else New(i, x + shift, y, 1);
                            break;
                        }
                        case 7:                                       // straight into the picture
                        {
                            double z = 1 + e * e * 7, sx = 128 + (x - 127.5) / z, sy = 32 + (y - 31.5) / z, z2 = 0.35 + 0.65 * e, nx = 128 + (x - 127.5) / z2, ny = 32 + (y - 31.5) / z2;
                            if (Hash(x * 7 + y * 613) % 100 < e * 130 - 15) New(i, (int)Math.Floor(nx), (int)Math.Floor(ny), 1); else Old(i, (int)Math.Floor(sx), (int)Math.Floor(sy), (float)(1 - 0.5 * e));
                            break;
                        }
                        case 8:                                       // the bars of the spectrum pull it down
                        {
                            int b = x / 8; double own = 0.55 + Hash(b * 7 + 3) % 45 / 100.0, down = Math.Pow(k / own, 1.8) * 70;
                            if (y < down) New(i, x, y, 1); else if (y < down + 2 && k < own) Paint(i, x % 8 == 7 ? Glow : Hot, x % 8 == 7 ? 0 : 1); else Old(i, x, (int)(y - down), 1);
                            break;
                        }
                        case 9:                                       // cut in two along the track of the skier
                        {
                            double line = 4 + x * 0.215, head = Clip(k / 0.55) * 300 - 20, open = Math.Pow(Clip((k - 0.45) / 0.55), 1.7) * 66;
                            if (y < line - open) Old(i, x, (int)(y + open), 1); else if (y > line + open) Old(i, x, (int)(y - open), 1); else New(i, x, y, 1);
                            if (x < head && Math.Abs(Math.Abs(y - line) - open) < 1) Paint(i, Silver, 1);
                            break;
                        }
                        default:                                      // the sun rises and brings the day
                        {
                            double dx = x - 127.5, dy = (y - 70) * 1.05, r = Math.Sqrt(dx * dx + dy * dy), R = e * 168, beam = Math.Sin(Math.Atan2(dy, dx) * 22);
                            if (r < R - 9) New(i, x, y, 1); else if (r < R) Paint(i, Hot, r > R - 2 ? 1 : (y & 3) == 0 ? 0.2 : 0.85);
                            else if (r < R + 40 * k + 10 && beam > 0.2 && ((x + y) & 1) == 0) Paint(i, Glow, 0.8 * (1 - (r - R) / (40 * k + 10))); else Old(i, x, y, 1);
                            break;
                        }
                    }
                }
            if (switching == 0)
                for (int n = 0; n < 64; n++)                          // it rolls in clouds, the front ones last
                {
                    int h = Hash(n * 23 + 5); double deep = 24.0 * (63 - n) / 63, x = Fraction(n * 0.618) * (W + 10) - 5 + h % 9, r = 8 + h % 6 + Math.Sin(k * 14 + n) * 1.5, y = k * 128 - 34 - deep + Math.Sin(x * 0.09 + k * 5) * 5 - Math.Abs(x - 128) * 0.12 + h / 23 % 7;
                    for (int j = (int)-r; j <= r; j++) for (int i = (int)-r; i <= r; i++)
                    {
                        double d = (i * i + j * j) / (r * r); if (d > 1) continue;
                        double v = 0.22 + 0.76 * Math.Max(0, 1 - ((i + r * 0.35) * (i + r * 0.35) + (j + r * 0.5) * (j + r * 0.5)) / (r * r * 1.3));
                        ink = v > 0.42 ? Silver : Glow; Set((int)x + i, (int)y + j, (float)v);
                    }
                }
            if (switching == 0) { ink = Silver; for (int n = 0; n < 70; n++) { int h = Hash(n * 29 + 3); double x = h % W, y = k * 128 - 34 + h / W % 24 + Math.Sin(n + k * 9) * 5; Rect((int)x, (int)y, 1 + n % 2, 1 + n % 2, 0.95f); } }
            else if (switching == 1) EagleSide(-70 + e * 400 - 6, 36 - Math.Sin(k * Math.PI) * 6, 2.5, Math.Sin(k * 15 + 1) * 0.75, false);
            else if (switching == 5)
                for (int n = 0; n < 128; n++)
                {
                    int bx = n % 16, by = n / 16, h = Hash(n * 41 + 9); double from = Math.Sqrt((bx - 7.5) * (bx - 7.5) + (by - 3.5) * (by - 3.5) * 2) * 0.022, q = Math.Max(0, k - from);
                    double vx = (bx - 7.5) * 16 + h % 41 - 20, dx = vx * q * 0.9, dy = -34 * q + 190 * q * q + h / 41 % 13 * q, w = Math.Cos(q * (5 + h % 7));
                    for (int j = 0; j < 8; j++) for (int i = 0; i < 16; i++)
                    {
                        if (i + j < (h % 5) * (q > 0 ? 1 : 0)) continue;
                        int X = (int)Math.Round(bx * 16 + 8 + (i - 8) * w + dx), Y = (int)Math.Round(by * 8 + j + dy); if (X < 0 || X >= W || Y < 0 || Y >= H) continue;
                        Old(Y * W + X, bx * 16 + i, by * 8 + j, (float)(0.5 + 0.5 * Math.Abs(w))); if (q > 0 && (j == 0 || i == 0)) Paint(Y * W + X, Silver, 0.45);
                    }
                }
            else if (switching == 9 && k < 0.62)
            {
                double x = Clip(k / 0.55) * 300 - 20, y = 4 + x * 0.215;
                ink = Silver; for (int n = 0; n < 60; n++) { int h = Hash(n * 17 + (int)(t * 40)); double far = h % 100 * 0.5; Dot((int)(x - 8 - far), (int)(y - 8 - far * 0.215 - h / 100 % 15 * Math.Sin(far * 0.06)), 1f); }
                Skier(x, y - 2, 1.1, 0.21, 0.8, Math.Sin(k * 20) * 2);
            }
            ink = Glow;
            return true;
        }
    }
}
