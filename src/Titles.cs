// The song title over the scenes: a card with cover and meters for a new song, then a line that comes
// back every now and then, each time with another movement. And the beat, for everything that dances.
using System;

namespace RetroDeck
{
    public partial class Oel
    {
        // ---------- the beat ----------
        float Kick { get { return frame == null ? 0 : frame.Audio.Beat; } }            // 1 on the beat, then fading
        double Sway { get { return frame == null ? 0 : frame.Audio.Sway; } }           // left, right, left ... with every beat
        double Dance { get { return frame == null ? now : frame.Audio.Dance; } }       // a clock that runs faster for lively music
        int Count { get { return frame == null ? 0 : frame.Audio.Beats; } }

        // ---------- when ----------
        public static readonly string[] TitleNames = { "Every 45 seconds|Alle 45 Sekunden", "Always|Immer anzeigen", "Never|Nie anzeigen", "Every 20 seconds|Alle 20 Sekunden", "Every 90 seconds|Alle 90 Sekunden", "Only for a new song|Nur bei neuem Song" };
        public static readonly int[] TitleOrder = { 3, 0, 4, 5, 1, 2 };
        static readonly double[] TitleEvery = { 45, 0, 0, 20, 90, 0 };
        const double CardTime = 7;

        // at = seconds into this showing, turn = the how many-th one for this song
        public static bool TitleDue(double age, int mode, out double at, out int turn)
        {
            at = age; turn = 0;
            if (mode == 2) return false;
            if (age < CardTime) return age >= 0;
            double every = TitleEvery[mode], rest = age - CardTime;
            if (every <= 0) return false;
            turn = 1 + (int)(rest / every);
            at = rest % every - (every - CardTime);
            return at >= 0;
        }

        void Titles(Frame f, bool clock)
        {
            var tr = f.Track;
            if (tr == null || tr.Title.Length == 0) return;
            bool tells = !clock && (f.Scene == Scene.Cover && f.Style % CoverStyles.Length != 0);       // the picture already names the song
            bool meter = !clock && f.Scene == Scene.Clips && f.Clip != null && f.Clip.Meter;
            if (tells) return;
            if (f.Titles == 1 && !clock)
            {
                Rect(0, 0, W, 15, 0f);
                ink = Silver; Rect(0, 14, W, 1, 0.3f + 0.5f * Kick);
                Banner(tr, -1, f.TrackAge);
            }
            else if (meter) return;
            double at; int turn;
            if (!TitleDue(f.TrackAge, f.Titles, out at, out turn) || (turn > 0 && !tr.Playing)) return;
            if (clock) Card(f, at, turn, 42, 15);
            else if (turn == 0) Card(f, at, turn, H - 30, 30);
            else Card(f, at, turn, turn % 2 == 1 ? H - 15 : 0, 15);
        }

        // ---------- the card ----------
        readonly float[] cardV = new float[W * 30], underV = new float[W * 30];
        readonly byte[] cardInk = new byte[W * 30], underInk = new byte[W * 30];
        readonly int[] underTint = new int[W * 30];

        void Card(Frame f, double at, int turn, int top, int tall)
        {
            int from = top * W, size = tall * W;
            Array.Copy(draw, from, underV, 0, size); Array.Copy(tone, from, underInk, 0, size); Array.Copy(tint, from, underTint, 0, size);
            Array.Clear(draw, from, size); Array.Clear(tone, from, size);
            if (tall == 30) BigCard(f, at, top);
            else
            {
                ink = Silver; Rect(0, top == 0 ? 14 : top, W, 1, 0.35f + 0.6f * Kick);
                Banner(f.Track, top == 0 ? -1 : top, at);
            }
            Array.Copy(draw, from, cardV, 0, size); Array.Copy(tone, from, cardInk, 0, size);
            Array.Copy(underV, 0, draw, from, size); Array.Copy(underInk, 0, tone, from, size);
            ink = Glow;

            // six movements; it never leaves the way it came
            bool leaving = at > CardTime - 0.7;
            double k = Math.Max(0, Math.Min(1, leaving ? (CardTime - at) / 0.6 : at / 0.75));
            int way = (Math.Abs((f.Track.Title + f.Track.Artist).Length) + turn + (leaving ? 2 : 0)) % 6, down = top == 0 ? -1 : 1;
            double p = Ease(k);
            for (int y = 0; y < tall; y++)
                for (int x = 0; x < W; x++)
                {
                    int sx = x, sy = y;
                    bool spark = false;
                    if (k < 1)
                        switch (way)
                        {
                            case 0: sy = y - down * (int)Math.Round((1 - p) * tall); break;                                  // slides in from the edge
                            case 1: sx = x - (int)Math.Round((1 - p) * W * ((y & 1) == 0 ? 1 : -1)); break;                  // two halves from both sides
                            case 2: { double off = Math.Abs(x - 127.5) - p * 130; if (off > 0) continue; spark = off > -3; break; }        // opens from the middle
                            case 3: sy = y - down * (int)Math.Round((1 - Ease(Math.Max(0, Math.Min(1, k * 2 - x / (double)W)))) * tall); break;        // a wave
                            case 4: sy = (int)Math.Round((y - tall / 2.0) / Math.Max(0.04, p) + tall / 2.0); break;         // unfolds
                            default: if (Hash(x / 2 + y / 2 * 977) % 1000 >= p * 1000) continue; spark = Hash(x / 2 + y / 2 * 977) % 1000 > p * 1000 - 90; break;      // out of dots
                        }
                    if (sx < 0 || sx >= W || sy < 0 || sy >= tall) continue;
                    int to = from + y * W + x, of = sy * W + sx;
                    draw[to] = spark ? 0.9f : cardV[of]; tone[to] = spark ? Silver : cardInk[of]; tint[to] = 0;
                }
        }

        void BigCard(Frame f, double at, int top)
        {
            ink = Silver; Rect(0, top, W, 1, 0.4f + 0.6f * Kick);
            int x = 6;
            if (cover != null) { DrawCover(3, top + 3, 25); x = 33; }
            ink = Silver; Marquee(f.Track.Title, 14, true, x, top, 226 - x, 1f, at);
            ink = Glow; Marquee(f.Track.Artist, 11, false, x, top + 15, 226 - x, 0.85f, at);
            for (int b = 0; b < 6; b++)
            {
                int lit = (int)Math.Round(f.Audio.Level[1 + b * 5] * 8);
                for (int j = 0; j < 8; j++) { ink = j > 6 ? Hot : Glow; Rect(230 + b * 4, top + 26 - j * 3, 3, 2, j < lit ? 0.5f + j * 0.06f : 0.08f); }
            }
            ink = Glow;
        }

        // ---------- colours that move ----------
        double flowHue;

        static int Hue(double h, double s, double v)
        {
            h = Fraction(h / 360) * 6;
            int part = (int)h; double f = h - part, p = v * (1 - s), q = v * (1 - s * f), u = v * (1 - s * (1 - f));
            double r = part == 0 || part == 5 ? v : part == 1 ? q : part == 4 ? u : p, g = part == 0 ? u : part == 1 || part == 2 ? v : part == 3 ? q : p, b = part == 2 ? u : part == 3 || part == 4 ? v : part == 5 ? q : p;
            return (int)(r * 255) << 16 | (int)(g * 255) << 8 | (int)(b * 255);
        }

        // The theme as it looks at this moment.
        public Theme Moment(Theme theme, double t, Analyzer a)
        {
            if (theme.Flow == 1) return new Theme(theme.Name, Hue(148 + 34 * Math.Sin(t * 0.23), 0.62, 1), Hue(205 + 78 * Math.Sin(t * 0.14 + 1), 0.72, 1), 0xFF5AA8);
            if (theme.Flow == 2) return new Theme(theme.Name, Hue(t * 10, 0.62, 1), Hue(t * 10 + 60, 0.78, 1), Hue(t * 10 + 200, 0.7, 1));
            flowHue += (200 + t * 2 + a.Beats * 17 - flowHue) * (flowHue == 0 ? 1 : 0.3);
            return new Theme(theme.Name, Hue(flowHue, 0.58, 1), Hue(flowHue + 42, 0.80, 1), Hue(flowHue + 170, 0.72, 1));
        }
    }
}
