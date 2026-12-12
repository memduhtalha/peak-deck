// What the display shows when the radio is switched on and off.
using System;
using System.Drawing;

namespace RetroDeck
{
    public partial class Oel
    {
        public const double IntroLength = 2.6, OutroLength = 1.4;
        public static readonly string[] IntroNames = { "HELLO", "Scanner", "Equalizer", "Boot text|Boot-Text", "Rings|Ringe", "Chrome shine|Chromglanz" };
        public static readonly string[] OutroNames = { "SEE YOU", "Tube off|Röhre aus", "Falling equalizer|Equalizer fällt", "Shut down|Herunterfahren", "Dissolve|Auflösen" };

        static double Ease(double x) { x = Math.Max(0, Math.Min(1, x)); return x * x * (3 - 2 * x); }
        static double Wish(int i) { return 0.25 + 0.7 * Math.Abs(Math.Sin(i * 1.7 + 1)); }

        // 32 bars of LED segments
        void Columns(double[] level, float v)
        {
            for (int i = 0; i < 32; i++)
            {
                int segments = (int)(level[i] * 19);
                for (int k = 0; k < segments; k++)
                {
                    ink = k > 15 ? Hot : Glow;
                    Rect(i * 8 + 1, 61 - k * 3, 6, 2, v * (0.35f + 0.6f * k / 19));
                }
                ink = Silver;
                if (segments > 0) Rect(i * 8 + 1, 61 - segments * 3, 6, 1, v);
            }
            ink = Glow;
        }

        // the wordmark, one picture pixel per dot
        static Mask logoMask;
        static Mask Logo()
        {
            if (logoMask != null) return logoMask;
            using (var stream = typeof(Oel).Assembly.GetManifestResourceStream("logo-dots.png"))
            using (var bmp = new Bitmap(stream))
            {
                var m = new Mask { W = bmp.Width, H = bmp.Height, Bits = new bool[bmp.Width * bmp.Height] };
                for (int y = 0; y < m.H; y++)
                    for (int x = 0; x < m.W; x++) m.Bits[y * m.W + x] = bmp.GetPixel(x, y).R > 110;
                return logoMask = m;
            }
        }

        void Subtitle(double t, double from) { LabelCenter("DIGITAL MEDIA RECEIVER", 53, (float)Math.Max(0, Math.Min(0.8, (t - from) * 2))); }

        void Intro(int style, double t)
        {
            var logo = Logo();
            int lx = (W - logo.W) / 2;
            if (style == 2)             // scanner: a bright bar uncovers the name
            {
                int x = (int)(Math.Min(1, t / 1.3) * (W + 24)) - 4;
                Chrome(logo, lx, 5, 1, x - 8, 0, Math.Min(W, x));
                if (x < W + 18)
                    for (int k = 0; k < 18; k++) { ink = k < 3 ? Silver : Glow; Rect(x - k, 0, 1, H, k == 0 ? 1f : 0.6f / (k * 0.5f + 1)); }
                ink = Glow;
                Subtitle(t, 1.3);
            }
            else if (style == 3)        // equalizer climbs, then makes room for the name
            {
                var level = new double[32];
                double fade = 1 - Ease((t - 1.3) / 0.7) * 0.8;
                for (int i = 0; i < 32; i++)
                    level[i] = Wish(i) * Ease((t - Math.Abs(i - 15.5) * 0.03) / 0.8) * (1 + 0.12 * Math.Sin(t * 14 + i)) * fade;
                Columns(level, 1f);
                if (t > 1.2)
                {
                    double k = Ease((t - 1.2) / 0.5);
                    Pill(lx - 10, 2, logo.W + 20, 46, 12, 0f);
                    Chrome(logo, lx, 5, k, (t - 1.5) * 260, 0, W);
                }
            }
            else if (style == 4)        // typed boot messages
            {
                string[] lines = { "PEAK BIOS 2.0", "OEL 256 X 64", "AUDIO ENGINE", "PLAYER LINK", "READY" };
                for (int i = 0; i < lines.Length; i++)
                {
                    double begin = i * 0.4;
                    int chars = (int)((t - begin) * 46);
                    if (chars <= 0) continue;
                    ink = i == 0 || i == 4 ? Silver : Glow;
                    int end = Label(lines[i].Substring(0, Math.Min(lines[i].Length, chars)), 10, 5 + i * 12, 0.95f);
                    if (i > 0 && i < 4)
                    {
                        for (int x = end + 4; x < 200 && x < end + 4 + (chars - lines[i].Length) * 9; x += 4) Dot(x, 11 + i * 12, 0.35f);
                        ink = Silver;
                        if (chars > lines[i].Length + 12) Label("OK", 206, 5 + i * 12, 0.95f);
                    }
                    if (chars < lines[i].Length + 3 && (int)(t * 8) % 2 == 0) Rect(end + 2, 5 + i * 12, 4, 7, 1f);
                }
                ink = Glow;
            }
            else if (style == 5)        // rounded rings, the shape of the radio, fly outwards
            {
                for (int k = 0; k < 7; k++)
                {
                    double p = Ease((t - k * 0.13) / 0.8);
                    if (p <= 0 || p >= 1) continue;
                    int hw = 6 + (int)(p * 126), hh = 3 + (int)(p * 32);
                    ink = k % 3 == 1 ? Silver : Glow;
                    RoundFrame(128 - hw, 32 - hh, hw * 2, hh * 2, hh, (float)(1 - p * 0.6));
                }
                ink = Glow;
                if (t > 1.0)
                {
                    float flash = (float)Math.Max(0, 1 - (t - 1.0) * 3);
                    if (flash > 0) for (int y = 0; y < H; y++) for (int x = y % 2; x < W; x += 2) Dot(x, y, flash * 0.5f);
                    Chrome(logo, lx, 5, Ease((t - 1.0) / 0.3), (t - 1.5) * 300, 0, W);
                    Subtitle(t, 1.4);
                }
            }
            else if (style == 6)        // the logo lights up slowly, then a reflex runs across the chrome
            {
                double glow = Ease(t / 0.9);
                for (int y = 0; y < H; y++)                    // light behind it
                    for (int x = 20; x < 236; x++)
                    {
                        double r = Math.Sqrt((x - 128) * (x - 128) / 11.0 + (y - 26) * (y - 26)) / 33;
                        if (r < 1 && ((x + y) & 1) == 0) Dot(x, y, (float)(0.30 * glow * (1 - r) * (1 - r)));
                    }
                Chrome(logo, lx, 5, glow, lx - 40 + (t - 0.8) * 190, 0, W);
                int half = (int)(Ease((t - 0.9) / 0.8) * 92);
                ink = Glow;
                Rect(128 - half, 48, half * 2, 1, 0.8f);
                Subtitle(t, 1.5);
            }
            else                        // HELLO
            {
                int half = (int)(Ease(t / 0.8) * 120);
                RoundFrame(128 - Math.Max(4, half), 3, Math.Max(4, half) * 2, 58, 22, 0.8f);
                var m = Text("HELLO", 28, true);
                int shown = (int)(Ease((t - 0.35) / 0.8) * m.W), x = (W - m.W) / 2;
                Chrome(m, x, 7, 1, (t - 1.2) * 280, 0, x + shown);
                LabelCenter("PEAK  DIGITAL MEDIA RECEIVER", 46, (float)Math.Max(0, Math.Min(0.8, (t - 1.3) * 2)));
            }
        }

        void Outro(int style, double t)
        {
            var bye = Text("SEE YOU", 28, true);
            if (style == 2)             // tube: squeezed to a line, then a dot
            {
                ink = Silver;
                if (t < 0.6)
                {
                    ChromeCenter(bye, 15, 1, t * 400);
                    int cut = (int)(Ease(t / 0.55) * 31);
                    Rect(0, 0, W, cut, 0f);
                    Rect(0, H - cut, W, cut, 0f);
                    if (cut > 28) Rect(0, 31, W, 2, 1f);
                }
                else if (t < 1.05)
                {
                    int half = (int)((1 - Ease((t - 0.6) / 0.45)) * 128);
                    Rect(128 - half, 31, half * 2, 2, 1f);
                }
                else if (t < 1.3) Pill(125, 29, 6, 6, 3, (float)(1 - (t - 1.05) / 0.25));
                ink = Glow;
            }
            else if (style == 3)        // equalizer sinks
            {
                var level = new double[32];
                for (int i = 0; i < 32; i++) level[i] = Wish(i) * (1 - Ease((t - (31 - i) * 0.012) / 0.9));
                Columns(level, 0.9f);
                if (t > 0.2)
                {
                    Pill((W - bye.W) / 2 - 10, 14, bye.W + 20, 36, 10, 0f);
                    ChromeCenter(bye, 15, Math.Max(0, 1 - Math.Max(0, t - 0.9) * 3), (t - 0.2) * 400);
                }
            }
            else if (style == 4)        // progress bar runs out
            {
                ink = Silver;
                LabelCenter("SHUTTING DOWN", 14, 1f);
                RoundFrame(26, 30, 204, 14, 7, 0.8f);
                int left = (int)((1 - Math.Min(1, t / 1.2)) * 196);
                ink = Glow;
                if (left > 6) Pill(30, 34, left, 6, 3, 0.9f);
                if (t > 1.15) Rect(0, 0, W, H, 0f);
            }
            else if (style == 5)        // dissolves dot by dot
            {
                ChromeCenter(bye, 15, 1, t * 300);
                double p = Math.Min(1, t / 1.2);
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                        if ((((x * 73856093) ^ (y * 19349663)) & 255) / 255.0 < p) draw[y * W + x] = 0f;
            }
            else                        // SEE YOU, curtain closing
            {
                RoundFrame(8, 3, 240, 58, 22, 0.8f);
                ChromeCenter(bye, 15, 1, t * 420);
                int cut = (int)(Ease((t - 0.55) / 0.45) * 32);
                Rect(0, 0, W, cut, 0f);
                Rect(0, H - cut, W, cut, 0f);
                ink = Silver;
                if (cut > 0 && cut < 32) { Rect(0, cut, W, 1, 0.6f); Rect(0, H - 1 - cut, W, 1, 0.6f); }
                ink = Glow;
            }
        }
    }
}
