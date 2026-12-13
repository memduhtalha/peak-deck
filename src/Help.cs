// Help on the display (F1): which key does what, six small pages.
using System;
using System.Windows.Input;

namespace RetroDeck
{
    partial class Deck
    {
        int helpPage;

        bool InHelp() { return settings.View == View.Help; }

        void ToggleHelp()
        {
            if (InHelp()) { LeaveReview(); return; }
            CloseList();
            if (!InReview() && !InLyrics() && !InPhone() && !InWeather()) viewBeforeReview = InEq() || InAlarm() ? View.Info : settings.View;
            settings.View = View.Help;
            helpPage = radio.On ? 2 : 0;
            oel.Wipe();
        }

        void TurnHelp(int step) { helpPage = (helpPage + step + Oel.HelpPages.Length) % Oel.HelpPages.Length; oel.Switch(); }

        bool HelpKey(KeyEventArgs e)
        {
            if (!InHelp() || Keyboard.Modifiers != ModifierKeys.None) return false;
            if (e.Key == Key.Left || e.Key == Key.Up) TurnHelp(-1);
            else if (e.Key == Key.Right || e.Key == Key.Down) TurnHelp(1);
            else if (e.Key == Key.Escape || e.Key == Key.Enter) LeaveReview();
            else return false;                  // the others do what they say
            return true;
        }
    }

    public partial class Oel
    {
        // Title, then key and meaning. "LR" and "UD" are the arrows.
        public static readonly string[][] HelpPages =
        {
            new[] { "PLAY|ABSPIELEN", "SPACE|LEER", "Play, pause|Start, Pause", "LR", "Back, next|Zurück, weiter", "UD", "Volume|Lautstärke", "M", "Mute|Stumm",
                "S", "Source|Quelle wechseln", "X", "Shuffle|Zufall", "R", "Repeat|Wiederholen", "L", "List|Liste" },
            new[] { "SONGS", "F5", "In Apple Music|In Apple Music", "Y", "Words|Liedtext", "U", "Look back|Rückblick", "P", "Recent|Zuletzt gespielt",
                "F3", "Search|Suchen", "O", "My folder|Eigener Ordner", "I", "Show the title|Titel einblenden", "H", "Name this song|Song erkennen" },
            new[] { "RADIO", "F", "Keep the station|Sender merken", "L", "Stations|Sender", "Q", "Song from start|Song von vorn", "BACK|RÜCK", "Live again|Zurück zu Live",
                "LR", "Hold = wind|Halten = spulen", "F3", "Find a station|Sender suchen", "H", "Name this song|Song erkennen", "S", "Source|Quelle wechseln" },
            new[] { "PICTURE|ANZEIGE", "1-9", "Visualizers|Animationen", "0", "Films|Filme", "J", "Landscapes|Landschaften", "V", "Next style|Nächster Stil",
                "D", "Info, film, clock|Info, Film, Uhr", "A", "Changes itself|Wechselt selbst", "C", "Colour|Farbe", "G", "Glow|Leuchten" },
            new[] { "SOUND AND TIME|KLANG UND ZEIT", "E", "Equalizer", "E E", "Sound page|Klang-Seite", "F4", "Weather|Wetter", "W", "Alarm clock|Wecker",
                "Z", "Sleep timer|Sleep-Timer" },
            new[] { "WINDOW|FENSTER", "TAB", "Menu|Menü", "K", "Mini mode|Mini-Modus", "T", "Always on top|Immer vorne", "+ -", "Size|Größe",
                "F2", "Phone remote|Handy verbinden", "HOME|POS1", "Standard", "ESC", "Twice = off|Zweimal = aus", "F1", "This help|Diese Hilfe" }
        };

        void HelpScreen(Frame f)
        {
            var page = HelpPages[f.HelpPage];
            ink = Silver; Label(Lang.T("HELP|HILFE"), 2, 1, 0.95f);
            ink = Hot; LabelCenter(Lang.T(page[0]), 1, 1f);
            ink = Glow; LabelRight((f.HelpPage + 1) + "/" + HelpPages.Length, 246, 1, 0.8f); Wedge(253, 4, 1, 0.8f);
            Rect(0, 10, W, 1, 0.4f);
            for (int i = 0; i + 2 < page.Length; i += 2)
            {
                int n = i / 2, x = n < 4 ? 2 : 130, y = 12 + n % 4 * 13;
                int wide = HelpCap(Lang.T(page[i + 1]), x, y + 1);
                ink = Glow; Blit(Text(Lang.T(page[i + 2]), 10, false), x + Math.Max(24, wide) + 5, y - 1, 0.95f, x, x + 126);
            }
            ink = Glow;
        }

        // One key of the keyboard; the width comes back.
        int HelpCap(string name, int x, int y)
        {
            bool sides = name == "LR", arrows = sides || name == "UD";
            var m = arrows ? null : Pixel(name);
            int wide = arrows ? 24 : Math.Max(14, m.W + 8);
            ink = Silver; RoundFrame(x, y, wide, 11, 3, 0.75f);
            if (sides) { Wedge(x + 5, y + 5, -1, 1f); Wedge(x + 18, y + 5, 1, 1f); }
            else if (arrows) { Arrowhead(x + 7, y + 3, -1); Arrowhead(x + 16, y + 4, 1); }
            else Blit(m, x + (wide - m.W + 1) / 2, y + 2, 1f, 0, W);
            return wide;
        }
    }
}
