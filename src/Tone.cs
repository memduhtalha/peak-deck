// The second page of the equalizer (E twice): equally loud, crossfade, bass and room.
using System;
using System.Globalization;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;

namespace RetroDeck
{
    public class TonePicture
    {
        public string[] Names, Values;
        public bool[] On;
        public int At;
        public string Note;
        public bool Warn;
    }

    partial class Deck
    {
        static readonly string[] BassNames = { "Off|Aus", "Light|Leicht", "Strong|Kräftig" };
        static readonly string[] SpaceNames = { "Off|Aus", "Wide|Breit", "Room|Raum", "Headphones|Kopfhörer" };
        static readonly int[] CrossTimes = { 0, 2, 4, 6, 8, 12 };
        bool tonePage;
        int toneAt;

        void ApplyTone() { sound.Reshape(settings.Even, settings.Bass, settings.Space); music.Cross = settings.Cross; }

        // E: the faders, then this page, then back.
        void EqButton() { if (InEq() && !tonePage) { tonePage = true; eqDrag = false; oel.Switch(); } else { tonePage = false; ToggleEq(); } }

        void ShowTone() { if (!InEq()) ToggleEq(); tonePage = true; }

        TonePicture ToneNow()
        {
            if (!InEq() || !tonePage) return null;
            var p = new TonePicture { At = toneAt };
            p.Names = new[] { T("Same loudness|Gleiche Lautstärke"), T("Songs blend|Songs überblenden"), "Bass", T("Space|Raumklang") };
            p.Values = new[] { settings.Even ? T("On|An") : T("Off|Aus"), settings.Cross == 0 ? T("Off|Aus") : settings.Cross + " s", T(BassNames[settings.Bass]), T(SpaceNames[settings.Space]) };
            p.On = new[] { settings.Even, settings.Cross > 0, settings.Bass > 0, settings.Space > 0 };
            p.Warn = !Own;
            if (p.Warn) p.Note = T("ONLY RADIO AND MY MUSIC|NUR RADIO UND EIGENE MUSIK");
            else if (settings.Even) { double db = Math.Round(sound.Lifted); p.Note = db == 0 ? "0 DB" : (db > 0 ? "+" : "-") + Math.Abs(db).ToString("0", CultureInfo.InvariantCulture) + " DB"; }
            return p;
        }

        void ChangeTone(int row, int step, bool round)
        {
            Func<int, int, int> next = (v, count) => round ? (v + step + count) % count : Math.Max(0, Math.Min(count - 1, v + step));
            if (row == 0) settings.Even = round ? !settings.Even : step > 0;
            else if (row == 1)
            {
                int i = Array.FindIndex(CrossTimes, c => c >= settings.Cross);
                settings.Cross = CrossTimes[next(i < 0 ? CrossTimes.Length - 1 : i, CrossTimes.Length)];
            }
            else if (row == 2) settings.Bass = next(settings.Bass, BassNames.Length);
            else settings.Space = next(settings.Space, SpaceNames.Length);
            ApplyTone();
            settings.Save();
        }

        bool ToneKey(KeyEventArgs e)
        {
            if (e.Key == Key.Up) toneAt = (toneAt + 3) % 4;
            else if (e.Key == Key.Down) toneAt = (toneAt + 1) % 4;
            else if (e.Key == Key.Left) ChangeTone(toneAt, -1, false);
            else if (e.Key == Key.Right) ChangeTone(toneAt, 1, false);
            else if (e.Key == Key.Enter) { if (!e.IsRepeat) ChangeTone(toneAt, 1, true); }
            else if (e.Key == Key.Tab) { tonePage = false; oel.Switch(); }
            else if (e.Key == Key.Escape) { tonePage = false; ToggleEq(); }
            else return false;
            return true;
        }

        void ToneMouse(double x, double y)
        {
            int row = (int)((y - Oel.ListTop) / Oel.ListRow);
            if (y < Oel.ListTop) { tonePage = false; oel.Switch(); return; }
            if (row > 3) return;
            toneAt = row;
            if (x > 128) ChangeTone(row, x < 168 ? -1 : 1, x >= 168);
        }

        void ToneMenu(MenuItem menu)
        {
            menu.Items.Add(Flip("Same loudness for everything|Alles gleich laut", settings.Even, () => ChangeTone(0, 1, true)));
            var blend = Item("Songs blend into each other|Songs überblenden", false, null);
            foreach (int c in CrossTimes) { int n = c; blend.Items.Add(Pick(n == 0 ? "Off|Aus" : n + " seconds|" + n + " Sekunden", settings.Cross == n, () => { settings.Cross = n; ApplyTone(); })); }
            menu.Items.Add(blend);
            var bass = Item("Bass", false, null);
            for (int i = 0; i < BassNames.Length; i++) { int n = i; bass.Items.Add(Pick(BassNames[n], settings.Bass == n, () => { settings.Bass = n; ApplyTone(); })); }
            menu.Items.Add(bass);
            var space = Item("Space|Raumklang", false, null);
            for (int i = 0; i < SpaceNames.Length; i++) { int n = i; space.Items.Add(Pick(SpaceNames[n], settings.Space == n, () => { settings.Space = n; ApplyTone(); })); }
            menu.Items.Add(space);
        }
    }

    public partial class Oel
    {
        void ToneScreen(Frame f)
        {
            var p = f.Tone;
            ink = Silver; Label(Lang.T("SOUND|KLANG"), 2, 1, 0.95f);
            if (p.Note != null) { ink = p.Warn ? Hot : Glow; LabelRight(p.Note, 254, 1, 0.9f); }
            ink = Glow; Rect(0, 10, W, 1, 0.4f);
            for (int i = 0; i < p.Names.Length; i++)
            {
                int y = ListTop + i * ListRow;
                if (i == p.At)
                {
                    ink = Silver;
                    for (int j = 0; j < ListRow; j++) { int s = Inset(j, ListRow, 5); Rect(s, y + j, W - 2 * s, 1, j < 6 ? 0.95f - j * 0.055f : 0.48f + (j - 6) * 0.05f); }
                    Cut(Text(p.Names[i], 10, true), 7, y - 1, 7, 150);
                    var v = Text(p.Values[i], 10, true);
                    Cut(v, 202 - v.W / 2, y - 1, 150, 250);
                    Wedge(152, y + 6, -1, 0f); Wedge(250, y + 6, 1, 0f);
                }
                else
                {
                    ink = Glow; Blit(Text(p.Names[i], 10, false), 7, y - 1, 0.75f, 0, 150);
                    var v = Text(p.Values[i], 10, false);
                    ink = p.On[i] ? Hot : Glow; Blit(v, 202 - v.W / 2, y - 1, p.On[i] ? 1f : 0.45f, 150, 250);
                }
            }
            ink = Glow;
        }
    }
}
