// The equalizer: its presets and the screen with ten faders.
using System;

namespace RetroDeck
{
    static class Equalizer
    {
        public static readonly string[] Names = { "Flat|Neutral", "Bass", "Rock", "Pop", "Dance", "Hip hop|Hip-Hop", "Classical|Klassik", "Voice|Stimme", "Night|Nacht", "My own|Eigene" };
        public const int Mine = 9;

        // dB at 32, 64, 125, 250, 500, 1k, 2k, 4k, 8k, 16k
        public static readonly double[][] Presets = {
            new double[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            new double[] { 7, 7, 5, 3, 1, 0, 0, 0, 0, 0 },
            new double[] { 5, 4, 3, 1, -1, -1, 1, 3, 4, 5 },
            new double[] { -1, 0, 2, 3, 4, 4, 3, 1, 0, -1 },
            new double[] { 6, 7, 4, 0, -1, -2, 0, 2, 4, 4 },
            new double[] { 6, 6, 3, 2, -1, -1, 1, 0, 2, 3 },
            new double[] { 4, 3, 2, 1, 0, 0, 0, 2, 3, 4 },
            new double[] { -6, -5, -2, 1, 4, 5, 5, 3, 1, -2 },
            new double[] { -6, -4, -1, 0, 2, 3, 3, 2, 0, -2 } };
    }

    public partial class Oel
    {
        public const int EqTop = 12;
        const int EqZero = 33, EqPitch = 23, EqFirst = 30;      // middle line, distance and place of the faders
        const double EqStep = 1.5;                              // dots for one dB
        static readonly string[] EqLabels = { "32", "64", "125", "250", "500", "1K", "2K", "4K", "8K", "16K" };

        public static int EqBand(double x) { return Math.Max(0, Math.Min(9, (int)Math.Round((x - EqFirst) / EqPitch))); }
        public static double EqGain(double y) { return (EqZero - y) / EqStep; }

        readonly double[] eqShown = new double[10];

        void EqScreen(Frame f)
        {
            var a = f.Audio;
            ink = Silver;
            Label("EQUALIZER", 2, 1, 0.95f);
            ink = Glow;
            LabelCenter(Lang.T(f.EqName ?? "").ToUpperInvariant(), 1, f.EqOn ? 1f : 0.4f);
            int half = Pixel(Lang.T(f.EqName ?? "").ToUpperInvariant()).W / 2 + 6;
            // arrows beside the name: click there for another preset
            for (int i = 0; i < 4; i++) for (int j = -i; j <= i; j++) { Set(128 - half - 4 + i, 4 + j, 0.7f); Set(128 + half + 4 - i, 4 + j, 0.7f); }
            ink = f.EqOn ? Hot : Glow;
            LabelRight(f.EqOn ? Lang.T("ON|AN") : Lang.T("OFF|AUS"), 254, 1, f.EqOn ? 1f : 0.45f);
            ink = Glow;
            Rect(0, 10, W, 1, 0.4f);

            Tiny("+12", 1, EqZero - 20, 0.5f); Tiny("0", 9, EqZero - 2, 0.5f); Tiny("-12", 1, EqZero + 16, 0.5f);
            for (int x = 16; x < W; x += 3) Set(x, EqZero, 0.22f);
            var y = new double[10];
            for (int b = 0; b < 10; b++)
            {
                double wish = f.EqOn && f.Eq != null ? f.Eq[b] : 0;
                eqShown[b] += (wish - eqShown[b]) * (1 - Math.Exp(-f.Delta * 22));
                y[b] = EqZero - eqShown[b] * EqStep;
            }
            // the music behind the faders
            for (int b = 0; b < 10; b++)
            {
                int tall = (int)(Between(a.Level, 1 + b * 3.3) * 38);
                for (int j = 0; j < tall; j += 2) for (int i = -8; i <= 8; i += 2) Set(EqFirst + b * EqPitch + i, 52 - j, 0.17f);
            }
            // the curve through all faders
            double lastY = y[0];
            for (int x = EqFirst; x <= EqFirst + 9 * EqPitch; x++)
            {
                double at = (x - EqFirst) / (double)EqPitch;
                int b = Math.Min(8, (int)at);
                double k = at - b;
                k = k * k * (3 - 2 * k);
                double now = y[b] * (1 - k) + y[b + 1] * k;
                Line(x - 1, lastY, x, now, 0.42f);
                lastY = now;
            }
            for (int b = 0; b < 10; b++)
            {
                int x = EqFirst + b * EqPitch, cap = (int)Math.Round(y[b]);
                bool chosen = b == f.EqAt;
                ink = Silver;
                Rect(x - 1, EqTop + 2, 3, 40, 0f);
                Rect(x, EqTop + 2, 1, 40, 0.28f);
                ink = Glow;
                for (int j = Math.Min(cap, EqZero); j <= Math.Max(cap, EqZero); j++) Rect(x - 1, j, 3, 1, 0.9f);
                ink = Silver;
                Pill(x - 6, cap - 2, 13, 5, 2, 0f);
                Pill(x - 5, cap - 1, 11, 3, 1, chosen ? 1f : 0.62f);
                ink = chosen ? Hot : Glow;
                Rect(x - 2, cap, 5, 1, chosen ? 1f : 0.1f);
                ink = chosen ? Silver : Glow;
                string text = EqLabels[b];
                if (chosen && f.Eq != null && f.EqOn) { int g = (int)f.Eq[b]; text = (g > 0 ? "+" : g < 0 ? "-" : "") + Math.Abs(g); }
                Tiny(text, x - text.Length * 2 + 1, 58, chosen ? 1f : 0.65f);
            }
            ink = Glow;
            if (f.EqNote != null) { Rect(0, 56, W, 8, 0f); LabelCenter(Lang.T(f.EqNote), 57, f.Blink ? 0.95f : 0.7f); }
        }
    }
}
