// The menu for the station change; a choice is shown at once, above the menu.
using System;
using System.Windows.Controls;

namespace RetroDeck
{
    partial class Deck
    {
        const double ZapWait = 1.7;             // how long the example looks for its station
        double zapAt = -100;

        MenuItem ZapMenu()
        {
            var menu = Item("Station change|Senderwechsel", false, null);
            for (int i = 0; i < Oel.TuneStyles.Length; i++)
            {
                int n = i;
                menu.Items.Add(Pick(Oel.TuneStyles[n], settings.TuneStyle == n, () => { settings.TuneStyle = n; zapAt = clock.Elapsed.TotalSeconds; }));
            }
            return menu;
        }

        // The example, with the station that is playing if there is one.
        void ShowZap(Frame f, double t)
        {
            f.TuneStyle = settings.TuneStyle;
            double at = t - zapAt;
            if (at < 0 || at > ZapWait + 1.98) return;
            f.TunePreview = true;
            f.Tuning = 0.5;
            f.TuneWay = 1;
            f.TuneWait = Math.Min(at, ZapWait);
            f.TuneLock = at < ZapWait ? -1 : at - ZapWait;
            f.TuneFrom = "PEAK";
            f.TuneTo = radio.Station != null ? radio.Station.Name : "Radio PEAK";
            f.TuneNote = radio.Station != null ? radio.Station.Country : "";
        }
    }
}
