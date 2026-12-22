// The very first start: what would you like to hear?
using System;
using System.Windows.Input;

namespace RetroDeck
{
    partial class Deck
    {
        int welcomeAt;
        double welcomeSince, hintAt = -1;

        bool InWelcome() { return settings.View == View.Welcome; }

        void ShowWelcome()
        {
            CloseList();
            NotePage();
            settings.View = View.Welcome;
            welcomeAt = 0;
            welcomeSince = clock.Elapsed.TotalSeconds;
            oel.Wipe();
        }

        void FollowWelcome(double t)
        {
            if (settings.Fresh && t - bootAt > Oel.IntroLength + 0.3)
            {
                settings.Fresh = false;
                if (!settings.Save()) Notice(T("PLEASE MOVE PEAK TO ANOTHER FOLDER, THIS ONE IS LOCKED|BITTE VERSCHIEBE PEAK IN EINEN ANDEREN ORDNER, DIESER IST GESPERRT"));
                else if (AppDomain.CurrentDomain.BaseDirectory.IndexOf(".zip", StringComparison.OrdinalIgnoreCase) >= 0 || AppDomain.CurrentDomain.BaseDirectory.StartsWith(System.IO.Path.GetTempPath(), StringComparison.OrdinalIgnoreCase)) Notice(T("PLEASE UNPACK THE ZIP FILE FIRST|BITTE ERST DIE ZIP-DATEI ENTPACKEN"));
                ShowWelcome();
            }
            if (hintAt < 0 || t < hintAt || menuOpen || searching) return;
            hintAt = -1;
            Notice(T("F1 = HELP,  TAB = MENU|F1 = HILFE,  TAB = MENÜ"));
        }

        bool WelcomeKey(KeyEventArgs e)
        {
            if (!InWelcome() || Keyboard.Modifiers != ModifierKeys.None) return false;
            if (e.Key == Key.Left) { welcomeAt = (welcomeAt + 2) % 3; Clicks.Tick(); }
            else if (e.Key == Key.Right) { welcomeAt = (welcomeAt + 1) % 3; Clicks.Tick(); }
            else if (e.Key == Key.Enter || e.Key == Key.Space) { if (!e.IsRepeat) TakeWelcome(welcomeAt); }
            else if (e.Key == Key.L) { SetLanguage(!settings.German); messageUntil = 0; }
            else if (e.Key == Key.Escape) EndWelcome();
            else return false;
            return true;
        }

        void WelcomeMouse(double x, bool take)
        {
            welcomeAt = Math.Max(0, Math.Min(2, (int)(x / (Oel.W / 3.0))));
            if (take) TakeWelcome(welcomeAt);
        }

        void EndWelcome() { LeaveReview(); hintAt = clock.Elapsed.TotalSeconds + 4; }

        void TakeWelcome(int what)
        {
            Clicks.Down();
            EndWelcome();
            if (what == 0) { if (!radio.On) RadioOn(radio.Station != null); else if (!radio.Playing) TogglePlay(); hintAt += 20; }
            else if (what == 1) { MusicOn(true); if (music.Count == 0) OpenFolder(); }
            else { RadioOff(); MusicOff(); Notice(T("JUST PRESS PLAY THERE, PEAK SHOWS IT|DRÜCK DORT AUF PLAY, PEAK ZEIGT ES AN")); hintAt += 6; }
        }
    }

    public partial class Oel
    {
        void PlaySign(int cx, int cy, float v)
        {
            ink = Silver; RoundFrame(cx - 9, cy - 9, 19, 19, 9, v);
            ink = Hot; for (int x = 0; x < 8; x++) Rect(cx - 2 + x, cy - 4 + (x + 1) / 2, 1, 9 - (x + 1) / 2 * 2, v);
        }

        void WelcomeScreen(Frame f)
        {
            ink = Silver; Center(Lang.T("What would you like to hear?|Was möchtest du hören?"), 12, true, -1, 0.98f);
            ink = Glow; LabelRight(Lang.German ? "L = EN" : "L = DE", 253, 2, 0.6f);
            string[] names = { "RADIO", "MY MUSIC|EIGENE MUSIK", "SPOTIFY & CO." }, notes = { "Thousands of stations, free|Tausende Sender, kostenlos", "Songs from your PC|Songs von deinem PC", "Spotify, Apple Music, YouTube ...|Spotify, Apple Music, YouTube ..." };
            for (int i = 0; i < 3; i++)
            {
                double cx = W * (i + 0.5) / 3;
                bool on = i == f.WelcomeAt;
                if (on) { ink = Silver; RoundFrame((int)cx - 41, 14, 82, 36, 6, 0.8f); }
                if (i < 2) MenuIcon(i, cx, 26, on ? 9 : 7.5, on ? 1f : 0.45f, on ? f.Time : 0, f);
                else PlaySign((int)cx, 26, on ? 1f : 0.45f);
                ink = on ? Silver : Glow;
                var name = Pixel(Lang.T(names[i]));
                Blit(name, (int)cx - name.W / 2, 40, on ? 1f : 0.6f, 0, W);
            }
            ink = Glow; Center(Lang.T(notes[f.WelcomeAt]), 10, false, 49, 0.85f);
            ink = Glow;
        }
    }
}
