// Housings that live: the stars of the galaxy twinkle, the fires of the opal change, the neon tube breathes, the
// fireflies light up. Each has three pictures of light (tools/night.py, tools/craft.py) that lie on the front and
// fade in and out slowly. Nothing moves while nobody sees the radio, and never faster than 15 times a second.
using System;
using System.Windows;
using System.Windows.Controls;

namespace RetroDeck
{
    partial class Deck
    {
        readonly Image[] lights = new Image[3];
        double livedAt = -1;

        static double Wave(double t, double seconds, double from) { return 0.5 + 0.5 * Math.Sin((t / seconds + from) * 2 * Math.PI); }

        // A firefly: dark for most of the time, up quickly, down slowly.
        static double Blink(double t, double seconds, double from)
        {
            double p = (t / seconds + from) % 1;
            return p < 0.12 ? p / 0.12 : p < 0.5 ? Math.Pow(1 - (p - 0.12) / 0.38, 2) : 0;
        }

        // How strong the three lights are now.
        static double[] LightsOf(string file, double t)
        {
            if (file == "galaxy") return new[] { Wave(t, 3.7, 0), Wave(t, 5.3, 0.4), Wave(t, 8, 0.2) };
            if (file == "opal") return new[] { Math.Pow(Wave(t, 9, 0), 2), Math.Pow(Wave(t, 9, 0.333), 2), Math.Pow(Wave(t, 9, 0.667), 2) };
            if (file == "neon") return new[] { 0.85 * Wave(t, 6, 0), 0.85 * Wave(t, 6, -0.18), 0.85 * Wave(t, 6, -0.36) };      // it runs along the tube
            return new[] { Blink(t, 4.3, 0), Blink(t, 5.1, 0.35), Blink(t, 6.1, 0.7) };
        }

        void FollowLights(double t)
        {
            if (settings.Mini || unseen || lights[0].Source == null || t - livedAt < 1 / 15.0) return;
            livedAt = t;
            var much = LightsOf(Finishes[settings.Finish].File, t);
            for (int i = 0; i < lights.Length; i++)
            {
                double now = Math.Round(much[i] * 100) / 100;               // steps nobody sees, and pictures nobody has to paint
                if (lights[i].Opacity != now) lights[i].Opacity = now;
            }
        }

        void ToggleLive()
        {
            settings.Live = !settings.Live;
            settings.Save();
            Sharpen();
            Say(settings.Live ? T("LIVE HOUSING ON|LIVE-GEHÄUSE AN") : T("LIVE HOUSING OFF|LIVE-GEHÄUSE AUS"));
        }
    }
}
