// The radio without internet: a screen that says so, and the way to the music on this PC.
using System;
using System.Windows.Input;

namespace RetroDeck
{
    partial class Deck
    {
        double offlineSince = -1;

        // Shown when the radio wants to play and nothing is left to be heard, not as long as the memory still plays.
        bool InOffline() { return offlineSince >= 0 && clock.Elapsed.TotalSeconds - offlineSince > 0.7; }

        void FollowOffline(double t)
        {
            bool now = radio.On && radio.Playing && radio.Quiet && Network.Offline && !ringing && !resting && !InTrip() && (settings.View == View.Info || settings.View == View.Movie);
            if (!now) offlineSince = -1; else if (offlineSince < 0) offlineSince = t;
        }

        // Enter or a click: my own music needs no internet.
        bool LeaveOffline()
        {
            if (!InOffline() || menuOpen || music.Count == 0) return false;
            offlineSince = -1;
            MusicOn(true);
            return true;
        }
    }

    public partial class Oel
    {
        void OfflineScreen(Frame f)
        {
            double t = f.Time;
            const int cx = 31, top = 17;
            // the mast
            ink = Silver;
            Line(cx, top + 2, cx - 9, 61, 0.8f); Line(cx, top + 2, cx + 9, 61, 0.8f);
            for (int i = 0; i < 4; i++)
            {
                double y0 = 28 + i * 9, y1 = Math.Min(61, y0 + 9), a = (y0 - top) / 44 * 9, b = (y1 - top) / 44 * 9;
                Line(cx - a, y0, cx + b, y1, 0.4f); Line(cx + a, y0, cx - b, y1, 0.4f);
            }
            ink = Hot; Pill(cx - 2, top - 2, 5, 5, 2, f.Blink ? 1f : 0.35f);
            // its waves run out and break off
            ink = Glow;
            for (int ring = 0; ring < 3; ring++)
            {
                double r = 9 + ring * 7, live = Math.Max(0, Math.Sin((t * 0.55 - ring * 0.16) * Math.PI * 2));
                for (double w = -0.75; w <= 0.75; w += 0.9 / r)
                {
                    if (Math.Abs(Math.Sin(w * 9 + ring * 2.1)) < 0.18 + ring * 0.26) continue;          // the gaps
                    float v = (float)(0.14 + 0.6 * live * (1 - ring * 0.22));
                    int dx = (int)Math.Round(Math.Cos(w) * r), y = (int)Math.Round(top + Math.Sin(w) * r);
                    if (y >= 0) { Rect(cx + dx, y, 1, 1, v); Rect(cx - dx, y, 1, 1, v); }
                }
            }
            const int x = 72;
            ink = Silver; Marquee(Lang.T("NO INTERNET|KEIN INTERNET"), 16, true, x, 1, W - x - 2, 1f, 0);
            ink = Glow; Marquee(Lang.T("It goes on by itself|Es geht von selbst weiter"), 11, false, x, 21, W - x - 2, 0.85f, 0);
            // a light that looks for the connection
            double at = (Math.Sin(t * 1.7) + 1) / 2 * 29;
            for (int i = 0; i < 30; i++) { ink = Math.Abs(i - at) < 0.8 ? Silver : Glow; Rect(x + i * 6, 42, 4, 3, (float)(0.13 + 0.85 * Math.Exp(-Math.Pow((i - at) / 1.7, 2)))); }
            ink = Glow;
            if (f.OfflineHint != null) Label(f.OfflineHint, x, 54, 0.75f);
        }
    }
}
