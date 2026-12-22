// The menu on the display: eight categories with moving pictures, lists below them. The wheel, the
// arrow keys and the mouse all work; the knob stays the volume. The right-click menu of Windows is made from the same entries.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace RetroDeck
{
    // What the display needs to draw the menu.
    public class MenuPicture
    {
        public class Row { public string Text, Value, Hint; public int Kind; public bool On, Off; }      // Kind: see the constants; Off = cannot be used now
        public const int Plain = 0, Folder = 1, Switch = 2, Choice = 3, Dial = 4;
        public string[] Names;              // the categories
        public string State;                // what the marked category is set to
        public int Category;
        public string Path;                 // null = the first page
        public List<Row> Rows;
        public int Selected, First, Way;
        public double Age, OpenAge;         // since the mark moved, since the page opened
        public bool Editing;
    }

    partial class Deck
    {
        // ---------- kinds of entries ----------
        static readonly object Toggled = new object(), Chosen = new object();       // the menu stays open after these
        class Taste { public Action Show; }                                         // is shown as soon as it is marked
        class Dialled { public Func<string> Value; public Action<int> Step; }       // a value to turn

        MenuItem Flip(string text, bool check, Action action) { var m = Item(text, check, action); m.Tag = Toggled; return m; }
        MenuItem Pick(string text, bool check, Action action) { var m = Item(text, check, action); m.Tag = Chosen; return m; }
        MenuItem Try(string text, bool check, Action action, Action show) { var m = Item(text, check, action); m.Tag = new Taste { Show = show }; return m; }
        MenuItem Dial(string text, Func<string> value, Action<int> step)
        {
            var m = Item(T(text).Replace('|', ' ') + "  " + value(), false, () => step(1));
            m.Tag = new Dialled { Value = value, Step = step };
            return m;
        }

        // ---------- the state ----------
        bool menuOpen, menuEditing, tasted;
        List<MenuItem> menuTree = new List<MenuItem>();
        readonly List<int> menuPath = new List<int>();          // the folders we went into, empty = the first page
        readonly List<int> menuMarks = new List<int>();         // where the mark was in the pages above
        int menuAt, menuFirst, menuWay = 1;
        double menuMoved, menuPaged, menuUsed, tasteAt = -1;
        MenuItem tasteBack;                                     // what was chosen before we tasted others
        string menuSeen;
        List<MenuPicture.Row> menuRows;
        string menuTitle, menuState;

        static List<MenuItem> Entries(ItemsControl of) { return of.Items.OfType<MenuItem>().ToList(); }

        bool MenuRoot { get { return menuPath.Count == 0 && menuQuery == null; } }

        // ---------- typing in the open menu finds every entry with those letters ----------
        string menuQuery;
        readonly List<MenuItem> menuHits = new List<MenuItem>();
        readonly List<string> menuHitWhere = new List<string>();
        readonly List<List<int>> menuHitPath = new List<List<int>>();

        // letters and digits are for the search while the menu is open; they must not switch anything
        bool MenuTypingKey(KeyEventArgs e)
        {
            if (Keyboard.Modifiers != ModifierKeys.None && Keyboard.Modifiers != ModifierKeys.Shift) return false;
            var k = e.Key;
            return k >= Key.A && k <= Key.Z || k >= Key.D0 && k <= Key.D9 || k >= Key.NumPad0 && k <= Key.NumPad9 || k >= Key.Oem1 && k <= Key.OemBackslash || k == Key.Space && menuQuery != null;
        }

        void MenuType(string text)
        {
            foreach (char c in text) if (!char.IsControl(c) && (menuQuery ?? "").Length < 24) menuQuery = (menuQuery ?? "") + c;
            if (string.IsNullOrWhiteSpace(menuQuery)) { menuQuery = null; return; }
            Untaste();
            menuAt = 0; menuWay = 1; menuEditing = false;
            Clicks.Tick();
            FreshMenu();
            MenuPaged();
        }

        void LeaveMenuSearch()
        {
            menuQuery = null;
            menuAt = lastCategory; menuWay = -1;
            FreshMenu();
            MenuPaged();
        }

        void FindInMenu()
        {
            menuHits.Clear(); menuHitWhere.Clear(); menuHitPath.Clear();
            string q = Radio.Fold(menuQuery);
            var seen = new HashSet<string>();
            Action<List<MenuItem>, string, List<int>> walk = null;
            walk = (items, where, path) => {
                for (int i = 0; i < items.Count; i++)
                {
                    var m = items[i];
                    string name = Spoken(m);
                    var here = new List<int>(path) { i };
                    if (name.Length > 0 && Radio.Fold(name).Contains(q) && menuHits.Count < 40 && seen.Add(name))
                    { menuHits.Add(m); menuHitWhere.Add(where); menuHitPath.Add(here); }
                    if (m.HasItems) walk(Entries(m), name, here);
                }
            };
            walk(menuTree, null, new List<int>());
        }

        List<MenuItem> MenuPage()
        {
            if (menuQuery != null) return menuHits;
            var page = menuTree;
            foreach (int i in menuPath) page = i < page.Count ? Entries(page[i]) : new List<MenuItem>();
            return page;
        }

        string Around { get { return settings.View + "|" + reviewPage + "|" + settings.Scene + "|" + settings.Style + "|" + searching + "|" + settings.Mini; } }

        void MenuKey() { if (menuOpen) MenuBack(); else ShowMenu(); }

        void ShowMenu()
        {
            if (ringing || closingAt >= 0) return;
            if (searching) EndSearchForMenu();
            menuOpen = true;
            menuPath.Clear(); menuMarks.Clear();
            menuQuery = null;
            menuWay = 1;
            menuAt = CategoryHere();
            messageUntil = 0;
            FreshMenu();
            MenuPaged();
            Hurry();
        }

        int lastCategory;

        // The menu opens where it fits what is on the display; otherwise where it was left.
        int CategoryHere()
        {
            if (InTrip()) return 1;                                          // radio
            if (InEq()) return 3;                                            // sound
            if (InAlarm() || InWeather() || settings.View == View.Clock) return 6;      // time and weather
            if (settings.View == View.Movie) return 4;                       // animations
            if (InPhone()) return 7;                                         // system
            return lastCategory;
        }

        void EndSearchForMenu() { searching = false; search = ""; }

        void HideMenu()
        {
            if (!menuOpen) return;
            Untaste();
            menuOpen = menuEditing = false;
            menuQuery = null;
            menuTree = new List<MenuItem>();
            oel.Wipe();
        }

        void MenuPaged()
        {
            double t = clock.Elapsed.TotalSeconds;
            menuPaged = menuMoved = menuUsed = t;
            menuEditing = tasted = false;
            tasteAt = -1;
            tasteBack = MenuPage().FirstOrDefault(m => m.IsChecked && m.Tag is Taste);
            int count = MenuPage().Count;
            menuFirst = Math.Max(0, Math.Min(count - 4, menuAt - 1));
            menuSeen = Around;
        }

        // The entries again, with their new values.
        void FreshMenu()
        {
            menuTree = MenuTree();
            if (menuQuery != null) FindInMenu();
            var page = MenuPage();
            menuAt = Math.Max(0, Math.Min(page.Count - 1, menuAt));
            var names = new List<string>();
            var level = menuTree;
            foreach (int i in menuPath) { if (i >= level.Count) break; names.Add(Spoken(level[i])); level = Entries(level[i]); }
            menuTitle = names.Count == 0 ? null : string.Join(" / ", names.Skip(Math.Max(0, names.Count - 2)));
            menuRows = MenuRoot ? null : page.Select(RowOf).ToList();
            // a list in which only one thing can be chosen
            if (menuRows != null && page.Any(m => m.IsChecked) && page.All(m => !m.HasItems && m.Tag != Toggled && !(m.Tag is Dialled))) foreach (var r in menuRows) r.Kind = MenuPicture.Choice;
            menuState = MenuRoot ? MenuState(menuAt) : null;
            if (menuQuery != null)
            {
                menuTitle = T("SEARCH|SUCHE") + ": " + menuQuery + (page.Count == 0 ? "   " + T("NOTHING FOUND|NICHTS GEFUNDEN") : "");
                menuRows = page.Select((m, i) => { var r = RowOf(m); if (menuHitWhere[i] != null) r.Text = menuHitWhere[i] + ": " + r.Text; return r; }).ToList();
            }
        }

        static readonly Regex KeyHint = new Regex(@"^(.*?)\s*\(((?:Ctrl\+|Strg\+)?[A-Z]|Home|Pos1|Backspace|Rücktaste)\)(?:\s\s(.+))?$", RegexOptions.CultureInvariant);

        static string Spoken(MenuItem m) { return Parts(m)[0]; }

        // "Name (key)  value" in its three parts
        static string[] Parts(MenuItem m)
        {
            string s = (m.Header as string ?? "").Replace("__", "_");
            var k = KeyHint.Match(s);
            if (k.Success) return new[] { k.Groups[1].Value, k.Groups[2].Value, k.Groups[3].Success ? k.Groups[3].Value : null };
            int gap = s.LastIndexOf("  ", StringComparison.Ordinal);
            return gap > 0 ? new[] { s.Substring(0, gap).Trim(), null, s.Substring(gap + 2) } : new[] { s, null, null };
        }

        MenuPicture.Row RowOf(MenuItem m)
        {
            var parts = Parts(m);
            var row = new MenuPicture.Row { Text = parts[0], Hint = KeyShown(parts[1]), Value = parts[2], On = m.IsChecked, Off = !m.IsEnabled };
            var dial = m.Tag as Dialled;
            if (m.HasItems)
            {
                row.Kind = MenuPicture.Folder;
                var now = Entries(m).FirstOrDefault(c => c.IsChecked && c.Tag != Toggled);
                if (now != null) row.Value = Spoken(now);
            }
            else if (dial != null) { row.Kind = MenuPicture.Dial; row.Value = dial.Value(); }
            else if (m.Tag == Toggled) { row.Kind = MenuPicture.Switch; row.Hint = null; }
            else if (m.Tag == Chosen || m.Tag is Taste || m.IsChecked) row.Kind = MenuPicture.Choice;
            return row;
        }

        // ---------- moving ----------
        void MenuMove(int step)
        {
            var page = MenuPage();
            if (page.Count == 0) return;
            menuUsed = clock.Elapsed.TotalSeconds;
            Clicks.Tick();
            var dial = page[menuAt].Tag as Dialled;
            if (menuEditing && dial != null) { dial.Step(-step); messageUntil = 0; FreshMenu(); return; }
            MenuMark((menuAt + step + page.Count) % page.Count);
        }

        void MenuMark(int at)
        {
            var page = MenuPage();
            at = Math.Max(0, Math.Min(page.Count - 1, at));
            if (at == menuAt) return;
            menuAt = at;
            menuEditing = false;
            menuMoved = menuUsed = clock.Elapsed.TotalSeconds;
            if (MenuRoot) { lastCategory = at; menuState = MenuState(at); return; }
            if (menuAt < menuFirst) menuFirst = menuAt;
            if (menuAt > menuFirst + 3) menuFirst = menuAt - 3;
            tasteAt = page[menuAt].Tag is Taste ? menuMoved + 0.22 : -1;
        }

        void MenuEnter()
        {
            var page = MenuPage();
            if (menuAt >= page.Count) return;
            var item = page[menuAt];
            menuUsed = clock.Elapsed.TotalSeconds;
            Clicks.Down();
            if (!item.IsEnabled) { Say(T("NOT POSSIBLE NOW|GERADE NICHT MÖGLICH")); return; }
            if (menuQuery != null && item.HasItems)              // a folder found by the search: go there as if walked to it
            {
                var path = menuHitPath[menuAt];
                menuQuery = null;
                menuPath.Clear(); menuMarks.Clear();
                foreach (int i in path) { menuPath.Add(i); menuMarks.Add(i); }
                menuAt = Math.Max(0, Entries(item).FindIndex(m => m.IsChecked && (m.Tag == Chosen || m.Tag is Taste)));
                menuWay = 1;
                FreshMenu();
                MenuPaged();
                return;
            }
            if (item.HasItems)
            {
                menuMarks.Add(menuAt);
                menuPath.Add(menuAt);
                // begin at the entry that is chosen now
                menuAt = Math.Max(0, Entries(item).FindIndex(m => m.IsChecked && (m.Tag == Chosen || m.Tag is Taste)));
                menuWay = 1;
                FreshMenu();
                MenuPaged();
                return;
            }
            if (item.Tag is Dialled) { menuEditing = !menuEditing; return; }
            bool stay = item.Tag != null;
            if (!stay) HideMenu();
            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, item));
            if (!stay) return;
            messageUntil = 0;
            tasted = false; tasteAt = -1;
            FreshMenu();
            page = MenuPage();
            tasteBack = page.FirstOrDefault(m => m.IsChecked && m.Tag is Taste);
            menuSeen = Around;
        }

        void MenuBack()
        {
            if (menuEditing) { menuEditing = false; return; }
            if (menuQuery != null) { LeaveMenuSearch(); return; }
            if (MenuRoot) { HideMenu(); return; }
            Untaste();
            menuAt = menuMarks[menuMarks.Count - 1];
            menuMarks.RemoveAt(menuMarks.Count - 1);
            menuPath.RemoveAt(menuPath.Count - 1);
            menuWay = -1;
            FreshMenu();
            MenuPaged();
        }

        // The colour or the housing that was only marked goes away again.
        void Untaste()
        {
            if (tasted && tasteBack != null) ((Taste)tasteBack.Tag).Show();
            tasted = false; tasteAt = -1;
        }

        // Once per picture.
        void FollowMenu(double t)
        {
            if (!menuOpen) return;
            if (ringing || closingAt >= 0 || resting || Around != menuSeen || t - menuUsed > 60) { HideMenu(); return; }
            if (tasteAt < 0 || t < tasteAt) return;
            tasteAt = -1;
            var page = MenuPage();
            var taste = menuAt < page.Count ? page[menuAt].Tag as Taste : null;
            if (taste == null) return;
            tasted = true;
            taste.Show();
        }

        bool MenuKeys(KeyEventArgs e)
        {
            if (e.Key == Key.Apps || e.Key == Key.Tab) { if (menuOpen) HideMenu(); else ShowMenu(); return true; }
            if (!menuOpen || Keyboard.Modifiers != ModifierKeys.None) return false;
            var page = MenuPage();
            var dial = menuAt < page.Count ? page[menuAt].Tag as Dialled : null;
            bool root = MenuRoot;
            if (e.Key == Key.Up) MenuMove(-1);
            else if (e.Key == Key.Down) MenuMove(1);
            else if (e.Key == Key.Left) { if (root) MenuMove(-1); else if (dial != null) TurnDial(dial, -1); else if (!e.IsRepeat) MenuBack(); }
            else if (e.Key == Key.Right) { if (root) MenuMove(1); else if (dial != null) TurnDial(dial, 1); else if (!e.IsRepeat && menuAt < page.Count && page[menuAt].HasItems) MenuEnter(); }
            else if (e.Key == Key.Enter) { if (!e.IsRepeat) MenuEnter(); }
            else if (e.Key == Key.Back && menuQuery != null) { menuQuery = menuQuery.Substring(0, menuQuery.Length - 1); if (menuQuery.Length == 0) LeaveMenuSearch(); else { menuAt = 0; FreshMenu(); MenuPaged(); } }
            else if (e.Key == Key.Escape || e.Key == Key.Back) { if (!e.IsRepeat) MenuBack(); }
            else if (e.Key == Key.Home) MenuMark(0);
            else if (e.Key == Key.End) MenuMark(page.Count - 1);
            else if (e.Key == Key.PageUp) MenuMark(menuAt - 4);
            else if (e.Key == Key.PageDown) MenuMark(menuAt + 4);
            else return false;
            return true;
        }

        void TurnDial(Dialled dial, int step)
        {
            menuUsed = clock.Elapsed.TotalSeconds;
            Clicks.Tick();
            dial.Step(step);
            messageUntil = 0;
            FreshMenu();
        }

        // The mouse on the display, in dots.
        void MenuMouse(double x, double y, bool press)
        {
            var page = MenuPage();
            if (MenuRoot)
            {
                int n = (int)Math.Floor((x - Oel.MenuLeft + Oel.MenuStep / 2.0) / Oel.MenuStep);
                if (n < 0 || n > 7 || y < 8 || y > 46) { if (press && y > 46) MenuEnter(); return; }
                if (n != menuAt) MenuMark(n);
                if (press) MenuEnter();
                return;
            }
            if (y < Oel.ListTop) { if (press) MenuBack(); return; }
            int row = menuFirst + (int)((y - Oel.ListTop) / Oel.ListRow);
            if (row >= page.Count || row > menuFirst + 3) return;
            if (menuEditing && !press) return;
            MenuMark(row);
            if (!press) return;
            var dial = page[row].Tag as Dialled;
            if (dial != null && x > 120) TurnDial(dial, x > 215 ? 1 : x < 185 ? -1 : 0); else MenuEnter();
        }

        MenuPicture MenuNow(double t)
        {
            if (!menuOpen) return null;
            return new MenuPicture { Names = menuTree.Select(Spoken).ToArray(), Category = menuPath.Count > 0 ? menuPath[0] : MenuRoot ? menuAt : lastCategory, State = menuState, Path = menuTitle, Rows = menuRows,
                Selected = menuAt, First = menuFirst, Way = menuWay, Age = t - menuMoved, OpenAge = t - menuPaged, Editing = menuEditing };
        }

        string MenuState(int category)
        {
            string off = T("Off|Aus");
            if (--category < 0) return T("Words, stations, weather ...  Type to search|Liedtext, Sender, Wetter ...  Tippen = suchen");
            if (category == 0) return radio.On && radio.Station != null ? radio.Station.Name : off;
            var now = Source_;
            if (category == 1) return now != null && !radio.On && !string.IsNullOrEmpty(now.Title) ? now.Artist + " - " + now.Title : music.Count > 0 ? music.Count + " Songs" : T("No songs|Keine Songs");
            if (category == 2) return settings.EqOn ? "Equalizer: " + T(Equalizer.Names[settings.EqPreset]) : T("Equalizer off|Equalizer aus");
            if (category == 3) return T(SceneNames[(int)settings.Scene]);
            if (category == 4) return T(Finishes[settings.Finish].Name) + " + " + T(Oel.Themes[settings.Color].Name);
            if (category == 5) return AlarmWaits ? T("Alarm |Wecker ") + Alarm.Time(settings.AlarmTime) : DateTime.Now.ToString(Lang.German ? "dddd, d. MMMM" : "dddd, MMMM d", Lang.Culture);
            return "PEAK " + updater.Current;
        }

        // ---------- all the entries ----------
        List<MenuItem> MenuTree()
        {
            return new List<MenuItem> { QuickMenu(), RadioMenu(), MusicMenu(), SoundMenu(), SceneMenu(), DesignMenu(), TimeMenu(), SystemMenu() };
        }

        // What one looks for most, without knowing where it is or which key it has.
        MenuItem QuickMenu()
        {
            var menu = Item("Quick access|Schnellzugriff", false, null);
            menu.Items.Add(Item("Words of the song (Y)|Liedtext mitlesen (Y)", InLyrics(), ToggleLyrics));
            menu.Items.Add(Item("Find a station|Sender suchen", false, () => { if (!radio.On) RadioOn(false); StartSearch(); }));
            menu.Items.Add(Item("World trip|Weltreise", InTrip(), ToggleTrip));
            menu.Items.Add(Item("Weather|Wetter", settings.View == View.Weather, ToggleWeather));
            menu.Items.Add(Flip("Auto show: all animations (A)|Auto-Show: alle Animationen (A)", settings.Auto, ToggleAuto));
            menu.Items.Add(Item("Sound and equalizer|Klang und Equalizer", InEq(), () => { tonePage = false; if (!InEq()) ToggleEq(); }));
            menu.Items.Add(Item("Alarm clock|Wecker", InAlarm(), ToggleAlarmScreen));
            menu.Items.Add(SleepMenu());
            var now = SongNow();
            menu.Items.Add(Flip("Remember this song|Diesen Song merken", now != null && Likes.Any(l => l.Is(now.Artist, now.Title)), ToggleLike));
            menu.Items.Add(LikedMenu());
            menu.Items.Add(Item("Your week|Deine Woche", false, ShowWeek));
            menu.Items.Add(Item("Recently played|Zuletzt gespielt", false, ToggleLibrary));
            menu.Items.Add(Item("Look back: charts|Rückblick: deine Charts", false, () => ToggleReview(-1)));
            menu.Items.Add(Item("Connect a phone|Handy verbinden", InPhone(), TogglePhone));
            menu.Items.Add(Item("Mini mode (K)|Mini-Modus (K)", settings.Mini, ToggleMini));
            menu.Items.Add(Item("Help (F1)|Hilfe (F1)", InHelp(), ToggleHelp));
            return menu;
        }

        MenuItem SoundMenu()
        {
            var menu = Item("Sound|Klang", false, null);
            menu.Items.Add(Flip("Equalizer", settings.EqOn, SwitchEq));
            var presets = Item("Sound character|Klangbild", false, null);
            for (int i = 0; i < Equalizer.Names.Length; i++) { int n = i; presets.Items.Add(Pick(Equalizer.Names[i], settings.EqPreset == i, () => PickPreset(n))); }
            menu.Items.Add(presets);
            menu.Items.Add(Item("Set the faders (E)|Regler einstellen (E)", false, () => { tonePage = false; if (!InEq()) ToggleEq(); }));
            menu.Items.Add(new Separator());
            ToneMenu(menu);
            menu.Items.Add(Item("Show the sound page (E twice)|Klang-Seite zeigen (2 x E)", false, ShowTone));
            return menu;
        }

        MenuItem SceneMenu()
        {
            var menu = Item("Display|Anzeige", false, null);
            menu.Items.Add(Item("Standard: song and spectrum (Home)|Standard: Song und Spektrum (Pos1)", settings.View == View.Info && !settings.Auto && settings.Scene == Scene.Spectrum, GoHome));
            var scenes = Item("Visualizer|Animation", false, null);
            foreach (var scene in SceneOrder) { var s = scene; scenes.Items.Add(Item(SceneNames[(int)s], settings.Scene == s, () => PickScene(s))); }
            menu.Items.Add(scenes);
            var names = StyleNames();
            if (StyleCount(settings.Scene) > 1)
            {
                var styles = Item("Visualizer style|Stil der Animation", false, null);
                for (int i = 0; i < names.Length; i++) { int n = i; styles.Items.Add(Item(names[i], settings.Style % names.Length == i, () => SetStyle(n))); }
                menu.Items.Add(styles);
            }
            menu.Items.Add(Item("Auto show: all animations, changing with every song (A)|Auto-Show: alle Animationen, Wechsel bei jedem Song (A)", settings.Auto, ToggleAuto));
            var titles = Item("Show the song title|Songtitel einblenden", false, null);
            foreach (int i in Oel.TitleOrder) { int n = i; titles.Items.Add(Pick(Oel.TitleNames[i], settings.Titles == i, () => settings.Titles = n)); }
            menu.Items.Add(titles);
            var rest = Item("Films in pauses|Filme in Pausen", false, null);
            foreach (int m in new[] { 0, 1, 3, 10 }) { int n = m; rest.Items.Add(Pick(n == 0 ? "Off|Aus" : n == 1 ? "After 1 minute|Nach 1 Minute" : "After " + n + " minutes|Nach " + n + " Minuten", settings.Rest == n, () => { settings.Rest = n; settings.Save(); })); }
            menu.Items.Add(rest);
            menu.Items.Add(ClipMenu());
            return menu;
        }

        MenuItem ClipMenu()
        {
            clips.Scan();
            var originals = Item(T("Original clips|Original-Clips") + "  " + clips.Files.Count, false, null);
            for (int g = 0; g < ClipLibrary.Groups.Length; g++)
            {
                var group = Item(ClipLibrary.Groups[g], false, null);
                for (int i = 0; i < clips.Files.Count; i++)
                {
                    int n = i;
                    if (ClipLibrary.Group(clips.Files[i]) == g) group.Items.Add(Item(ClipLibrary.Name(clips.Files[i]), settings.Scene == Scene.Clips && clips.Index == i, () => ShowClip(n)));
                }
                if (group.Items.Count > 0) originals.Items.Add(group);
            }
            if (clips.Files.Count == 0) { var none = Item("No .lkd files in the folder clips|Keine .lkd-Dateien im Ordner clips", false, null); none.IsEnabled = false; originals.Items.Add(none); }
            originals.Items.Add(new Separator());
            var speed = Item("Speed|Tempo", false, null);
            foreach (int fps in new[] { 8, 12, 16, 20, 30 }) { int n = fps; speed.Items.Add(Pick(fps + " fps" + (fps == 16 ? " - Original" : ""), settings.ClipFps == fps, () => settings.ClipFps = n)); }
            originals.Items.Add(speed);
            originals.Items.Add(Flip("Smooth transitions|Weiche Übergänge", settings.Smooth, () => settings.Smooth = !settings.Smooth));
            originals.Items.Add(Flip("Original colors|Originalfarben", settings.OwnColors, () => settings.OwnColors = !settings.OwnColors));
            return originals;
        }

        static readonly int[] FinishOrder = { 0, 1, 4, 11, 15, 2, 3, 14, 12, 13, 6, 5, 7, 8, 9, 10 };     // metals, the rest, paints

        MenuItem DesignMenu()
        {
            var menu = Item("Design", false, null);
            var finish = Item("Housing|Gehäuse", false, null);
            foreach (int i in FinishOrder) { int n = i; finish.Items.Add(Try(Finishes[i].Name, settings.Finish == i, () => SetFinish(n, true), () => SetFinish(n, false))); }
            menu.Items.Add(finish);
            var colors = Item("Display color|Displayfarbe", false, null);
            for (int i = 0; i < Oel.Themes.Length; i++) { int n = i; colors.Items.Add(Try(Oel.Themes[i].Name, settings.Color == i, () => SetColor(n, true), () => SetColor(n, false))); }
            menu.Items.Add(colors);
            menu.Items.Add(Dial("Own color|Eigene Farbe", () => settings.Hue + "°", step => { settings.Hue = (settings.Hue + step * 5 + 360) % 360; SetColor(Oel.Own, false); }));
            menu.Items.Add(Dial("Strength of the color|Farbkraft", () => settings.Rich + " %", step => { settings.Rich = Math.Max(0, Math.Min(100, settings.Rich + step * 10)); SetColor(Oel.Own, false); }));
            menu.Items.Add(Flip("Glow (G)|Leuchteffekt (G)", settings.Glow, ToggleGlow));
            menu.Items.Add(Item("Undo the last change (Ctrl+Z)|Rückgängig machen (Strg+Z)", false, Undo));
            menu.Items.Add(new Separator());
            var intros = Item("Start animation|Start-Animation", false, null);
            intros.Items.Add(Pick("Random|Zufall", settings.Intro == 0, () => settings.Intro = 0));
            for (int i = 0; i < Oel.IntroNames.Length; i++) { int n = i + 1; intros.Items.Add(Item(Oel.IntroNames[i], settings.Intro == n, () => { settings.Intro = n; restart = n; })); }
            var outros = Item("Power-off animation|End-Animation", false, null);
            outros.Items.Add(Pick("Random|Zufall", settings.Outro == 0, () => settings.Outro = 0));
            for (int i = 0; i < Oel.OutroNames.Length; i++) { int n = i + 1; outros.Items.Add(Item(Oel.OutroNames[i], settings.Outro == n, () => { settings.Outro = n; preview = n; })); }
            menu.Items.Add(intros);
            menu.Items.Add(outros);
            menu.Items.Add(Flip("Play the power-off animation (else it closes at once)|End-Animation beim Ausschalten zeigen (sonst schließt es sofort)", settings.Farewell, () => settings.Farewell = !settings.Farewell));
            return menu;
        }

        MenuItem TimeMenu()
        {
            var menu = Item("Time and weather|Zeit und Wetter", false, null);
            menu.Items.Add(Item("Show the clock|Uhr anzeigen", settings.View == View.Clock, () => { settings.View = View.Clock; oel.Switch(); }));
            menu.Items.Add(WeatherMenu());
            menu.Items.Add(SleepMenu());
            menu.Items.Add(AlarmMenu());
            return menu;
        }

        MenuItem SystemMenu()
        {
            var menu = Item("System", false, null);
            var about = Item("About PEAK|Über PEAK", false, null);
            foreach (var line in new[] { "PEAK " + updater.Current, T("Made by memduhtalha|Gemacht von memduhtalha"), T("Code: MIT   Design: CC BY-NC-ND|Code: MIT   Gestaltung: CC BY-NC-ND"), T("The name PEAK and its logo are reserved|Name PEAK und Logo vorbehalten") }) { var info = Item(line, false, null); info.Tag = "stay"; about.Items.Add(info); }
            about.Items.Add(Item("Open the project page|Projektseite öffnen", false, () => { try { Launch("https://github.com/" + Updater.Repository); } catch (Exception) { } }));
            menu.Items.Add(about);
            var reset = Item("Reset all settings (press twice)|Alle Einstellungen zurücksetzen (2 x drücken)", false, ResetAll);
            reset.Tag = "stay";
            menu.Items.Add(reset);
            var window = Item("Window and size|Fenster und Größe", false, null);
            window.Items.Add(Item("Mini mode: only the display (K)|Mini-Modus: nur das Display (K)", settings.Mini, ToggleMini));
            window.Items.Add(Flip("Always on top (T)|Immer im Vordergrund (T)", OnTop, ToggleTop));
            window.Items.Add(Dial("Size|Größe", () => (int)Math.Round(Grown * 100) + " %", step => SetScale(Grown + step * 0.05, true)));
            window.Items.Add(Dial("Opacity|Deckkraft", () => settings.Opacity + " %", step => SetOpacity(Math.Max(30, Math.Min(100, settings.Opacity + step * 5)))));
            window.Items.Add(Flip("Shortcut on the desktop|Verknüpfung auf dem Desktop", HasLink(DesktopFolder), () => FlipLink(DesktopFolder)));
            menu.Items.Add(window);
            var habits = Item("Behavior|Verhalten", false, null);
            habits.Items.Add(FindMenu());
            habits.Items.Add(Flip("Keep painting when covered (Discord)|Bild läuft verdeckt weiter (Discord)", settings.Stream, () => { settings.Stream = !settings.Stream; settings.Save(); }));
            habits.Items.Add(Flip("Start with Windows|Mit Windows starten", HasLink(StartupFolder), () => FlipLink(StartupFolder)));
            habits.Items.Add(Flip("Knob turns only the player|Knopf regelt nur den Player", settings.KnobPlayer, () => { settings.KnobPlayer = !settings.KnobPlayer; ShowKnob(); }));
            habits.Items.Add(Flip("React to all PC sound|Auf allen PC-Ton reagieren", settings.AllSound, () => settings.AllSound = !settings.AllSound));
            habits.Items.Add(Flip("Use every letter as a key|Alle Buchstaben als Tasten", settings.AllKeys, () => Oel.AllKeys = settings.AllKeys = !settings.AllKeys));
            var clicks = Item("Key clicks|Klickgeräusche", false, null);
            string[] loud = { "Off|Aus", "Quiet|Leise", "Normal", "Loud|Laut" };
            for (int i = 0; i < 4; i++) { int n = i; clicks.Items.Add(Pick(loud[n], (settings.Click ? settings.ClickLevel : 0) == n, () => { Clicks.On = settings.Click = n > 0; if (n > 0) Clicks.Level = settings.ClickLevel = n; Clicks.Down(); })); }
            habits.Items.Add(clicks);
            menu.Items.Add(habits);
            menu.Items.Add(OutsideMenu());
            var phone = Item("Phone as remote control|Handy als Fernbedienung", false, null);
            phone.Items.Add(Item("Connect a phone (F2)|Handy verbinden (F2)", InPhone(), TogglePhone));
            phone.Items.Add(Flip("Allow phones|Handys erlauben", settings.Remote, () => SetRemote(!settings.Remote)));
            phone.Items.Add(Flip("Encrypted connection (the phone warns once)|Verschlüsselte Verbindung (das Handy warnt einmal)", settings.RemoteTls, () => { settings.RemoteTls = !settings.RemoteTls; if (settings.Remote) { SetRemote(true); if (!InPhone()) TogglePhone(); } else if (!demo) settings.Save(); }));
            phone.Items.Add(Item("New code, lock out all phones|Neuer Code, alle Handys trennen", false, () => { NewPhoneCode(); if (!InPhone()) TogglePhone(); }));
            menu.Items.Add(phone);
            var language = Item("Language / Sprache", false, null);
            language.Items.Add(Pick("English", !settings.German, () => SetLanguage(false)));
            language.Items.Add(Pick("Deutsch", settings.German, () => SetLanguage(true)));
            menu.Items.Add(language);
            var rate = Item("Frame rate|Bildrate", false, null);
            foreach (int f in new[] { 0, 60, 120, 180, -1 }) { int n = f; rate.Items.Add(Pick(n == 0 ? "Automatic|Automatisch" : n < 0 ? "Like the monitor|Wie der Monitor" : n + " fps", settings.Fps == n, () => settings.Fps = n)); }
            menu.Items.Add(rate);
            rate.Items.Add(Flip("Show the frame rate|Bildrate anzeigen", showFps, () => showFps = !showFps));
            menu.Items.Add(Item("Help: all keys (F1)|Hilfe: alle Tasten (F1)", InHelp(), ToggleHelp));
            menu.Items.Add(Item("What would you like to hear?|Was möchtest du hören?", InWelcome(), ShowWelcome));
            menu.Items.Add(Item("Report a problem (GitHub)|Problem melden (GitHub)", false, ReportProblem));
            menu.Items.Add(new Separator());
            var updates = Item("Updates", false, null);
            if (installed != null) updates.Items.Add(Item(T("Restart with |Neu starten mit ") + installed, false, () => { restartWanted = true; PowerOff(); }));
            else updates.Items.Add(Item("Check for updates|Nach Updates suchen", false, () => CheckForUpdate(true)));
            updates.Items.Add(Flip("Install updates automatically|Updates automatisch installieren", settings.Update, () => settings.Update = !settings.Update));
            menu.Items.Add(updates);
            menu.Items.Add(Item("Power off|Ausschalten", false, PowerOff));
            return menu;
        }

        // The quick menu at the mouse.
        void OpenMenu()
        {
            if (menuOpen) { MenuBack(); return; }
            var menu = openMenu = new ContextMenu();
            MenuStyle.Apply(menu);
            menu.Items.Add(Item("Menu on the display (Tab)|Menü auf dem Display (Tab)", false, ShowMenu));
            menu.Items.Add(Item("Help: all keys (F1)|Hilfe: alle Tasten (F1)", InHelp(), ToggleHelp));
            menu.Items.Add(new Separator());
            foreach (var part in MenuTree()) { part.IsChecked = false; menu.Items.Add(part); }
            menu.Items.Add(new Separator());
            menu.Items.Add(Item("Power off|Ausschalten", false, PowerOff));
            menu.IsOpen = true;
        }
    }

    public partial class Oel
    {
        static readonly string[][] MenuSigns =
        {
            new[] { "....#....", "....#....", "...###...", "#########", "..#####..", "..#####..", ".##...##.", ".#.....#." },
            new[] { "#.......#", "#.#...#.#", "#.#.o.#.#", "#.#...#.#", "#...#...#", "...#.#...", "...#.#...", "..#...#.." },
            new[] { "...######", "...######", "...#....#", "...#....#", "...#....#", ".###..###", "####.####", ".##...##." },
            new[] { ".#..#..#.", ".#.###.#.", ".#..#..#.", "###.#..#.", ".#..#..#.", ".#..#.###", ".#..#..#.", ".#..#..#." },
            new[] { "#########", "#.......#", "#...o...#", "#.o.o.o.#", "#.o.o.o.#", "#########", ".........", "..#####.." },
            new[] { "....#....", "....#....", "...###...", "..#####..", ".#######.", ".#.#####.", ".##.####.", "..#####.." },
            new[] { "..#####..", ".#.....#.", "#...#...#", "#...#...#", "#...ooo.#", "#.......#", ".#.....#.", "..#####.." },
            new[] { "...#.#...", ".#######.", ".##...##.", "##.....##", "##.....##", ".##...##.", ".#######.", "...#.#..." }
        };
        public const int MenuLeft = 19, MenuStep = 31;
        double markX = -1, barY = -1;
        MenuPicture lastMenu;

        void MenuScreen(Frame f)
        {
            var m = f.Menu;
            if (lastMenu == null) { markX = barY = -1; }
            lastMenu = m;
            if (m.Path == null) MenuHome(f, m); else MenuList(f, m);
        }

        void MenuHome(Frame f, MenuPicture m)
        {
            double open = Ease(m.OpenAge / 0.28), goal = MenuLeft + m.Category * MenuStep;
            markX = markX < 0 ? goal : markX + (goal - markX) * (1 - Math.Exp(-f.Delta * 20));
            ink = Silver; Label(Lang.T("MENU|MENÜ"), 2, 1, 0.95f);
            ink = Glow; LabelRight(DateTime.Now.ToString("HH':'mm"), 254, 1, 0.7f);
            Rect(0, 10, (int)(W * open), 1, 0.4f);
            // a light below the marked picture
            for (int x = -24; x <= 24; x++) { double v = 1 - Math.Abs(x) / 24.0; for (int y = 0; y < 26; y++) Set((int)Math.Round(markX) + x, 13 + y, (float)(0.16 * v * v * Math.Sin((y + 1) / 27.0 * Math.PI))); }
            ink = Silver; RoundFrame((int)Math.Round(markX) - 16, 12, 32, 28, 8, 0.8f);
            for (int i = 0; i < 8; i++)
            {
                double near = Math.Max(0, 1 - Math.Abs(markX - MenuLeft - i * MenuStep) / MenuStep), late = Ease((m.OpenAge - Math.Abs(i - m.Category) * 0.03) / 0.22);
                ink = near > 0.5 ? Silver : Glow;
                MenuIcon(i == 0 ? 7 : i - 1, MenuLeft + i * MenuStep, 26 + (1 - late) * 14, 8 + 2.6 * near, (float)(late * (0.5 + 0.5 * near)), near > 0.5 ? f.Time : 0, f);
            }
            double p = Ease(m.Age / 0.16);
            var name = Text(m.Names[m.Category], 13, true);
            ink = Silver; Blit(name, 128 - name.W / 2, 39 + (int)(3 * (1 - p)), (float)(0.4 + 0.6 * p), 0, W);
            string state = Plain(m.State ?? "");
            while (state.Length > 4 && Pixel(state.ToUpperInvariant()).W > 244) state = state.Substring(0, state.Length - 1);
            ink = Glow; LabelCenter(state.ToUpperInvariant(), 57, (float)(0.75 * p));
            ink = Glow;
        }

        void MenuList(Frame f, MenuPicture m)
        {
            double open = Ease(m.OpenAge / 0.18);
            int slide = (int)Math.Round((1 - open) * 46) * m.Way;
            ink = Silver;
            for (int y = 0; y < 8; y++) for (int x = 0; x < 9; x++) if (MenuSigns[m.Category][y][x] != '.') { ink = MenuSigns[m.Category][y][x] == 'o' ? Hot : Silver; Set(2 + x, 1 + y, 0.95f); }
            ink = Silver;
            string path = m.Path.ToUpperInvariant(), count = (m.Selected + 1) + " / " + m.Rows.Count;
            int room = 254 - Pixel(count).W - 22;
            while (path.Length > 4 && Pixel(path).W > room) path = path.Substring(0, path.Length - 1);
            Label(path, 15, 1, 0.95f);
            ink = Glow;
            LabelRight(count, 254, 1, 0.7f);
            Rect(0, 10, W, 1, 0.4f);
            bool more = m.Rows.Count > 4;
            int right = more ? W - 6 : W;
            double goal = ListTop + (m.Selected - m.First) * ListRow;
            barY = barY < 0 || m.OpenAge < 0.03 ? goal : barY + (goal - barY) * (1 - Math.Exp(-f.Delta * 32));
            int bar = (int)Math.Round(barY);
            for (int row = 0; row < 4; row++)
            {
                int i = m.First + row;
                if (i >= m.Rows.Count) break;
                var r = m.Rows[i];
                int y = ListTop + row * ListRow;
                bool marked = i == m.Selected;
                if (marked)
                {
                    ink = Silver;
                    for (int j = 0; j < ListRow; j++) { int s = Inset(j, ListRow, 5); Rect(s, bar + j, right - 2 * s, 1, r.Off ? 0.4f : j < 6 ? 0.95f - j * 0.055f : 0.48f + (j - 6) * 0.05f); }
                    y = bar;
                }
                int edge = MenuValue(f, m, r, right - 6, y, marked);
                string line = Plain(r.Text).Replace(" ", " \u200A");
                var text = Text(line, 10, marked);
                int from = 8 + slide, width = edge - from - 6;
                if (marked)
                {
                    int loop = text.W + 40, offset = text.W <= width ? 0 : (int)(Math.Max(0, m.Age - 1.0) * 30) % loop;
                    Cut(text, from - offset, y - 1, Math.Max(0, from), from + width);
                    if (offset > 0) Cut(text, from - offset + loop, y - 1, from, from + width);
                }
                else { ink = r.On && r.Kind == MenuPicture.Choice ? Silver : Glow; Blit(text, from, y - 1, (float)((r.Off ? 0.3 : ink == Silver ? 1 : 0.85) * (0.3 + 0.7 * open)), 0, from + width); }
            }
            if (more)
            {
                int track = H - ListTop, size = Math.Max(6, track * 4 / m.Rows.Count), at = (track - size) * m.First / Math.Max(1, m.Rows.Count - 4);
                ink = Glow; Rect(W - 2, ListTop, 1, track, 0.16f);
                ink = Silver; Pill(W - 3, ListTop + Math.Min(track - size, at), 3, size, 1, 0.85f);
            }
            ink = Glow;
        }

        // The right end of a line: its value, a switch, a tick. Returns where it begins.
        int MenuValue(Frame f, MenuPicture m, MenuPicture.Row r, int right, int y, bool marked)
        {
            int middle = y + 6;
            float strong = marked ? 0f : 0.9f;
            ink = marked ? Silver : Glow;
            if (r.Kind == MenuPicture.Switch)
            {
                // a little switch: the button lies right when it is on
                int x = right - 18;
                if (marked) { Pill(x, y + 2, 18, 9, 4, 0f); ink = r.On ? Glow : Silver; if (r.On) Pill(x + 1, y + 3, 16, 7, 3, 0.75f); else RoundFrame(x + 1, y + 3, 16, 7, 3, 0.45f); ink = Silver; Pill(r.On ? x + 10 : x + 2, y + 3, 7, 7, 3, r.On ? 1f : 0.7f); }
                else { if (r.On) Pill(x, y + 2, 18, 9, 4, 0.55f); else RoundFrame(x, y + 2, 18, 9, 4, 0.4f); ink = Silver; Pill(r.On ? x + 10 : x + 1, y + 3, 7, 7, 3, r.On ? 1f : 0.5f); }
                return x;
            }
            if (r.Kind == MenuPicture.Choice)
            {
                int x = right - 9;
                if (!r.On) { if (!marked) { RoundFrame(x, y + 2, 9, 9, 4, 0.3f); } else for (int k = 0; k < 24; k++) Set((int)Math.Round(x + 4 + Math.Cos(k * Math.PI / 12) * 4), (int)Math.Round(middle + Math.Sin(k * Math.PI / 12) * 4), 0.1f); return x; }
                ink = Silver;
                for (int k = 0; k < 4; k++) Rect(x + k, middle + k - 1, 1, 2, marked ? 0f : 1f);
                for (int k = 0; k < 6; k++) Rect(x + 3 + k, middle + 2 - k, 1, 2, marked ? 0f : 1f);
                return x;
            }
            if (r.Kind == MenuPicture.Dial)
            {
                var value = Pixel(r.Value.ToUpperInvariant());
                int x = right - 62;
                bool lit = m.Editing && marked;
                if (lit) { Pill(x - 1, y + 1, 64, 11, 5, 0f); ink = Hot; }
                float v = lit ? (f.Blink ? 1f : 0.6f) : strong;
                Wedge(x + 3, middle, -1, v); Wedge(right - 4, middle, 1, v);
                if (lit) { ink = Silver; Blit(value, x + 31 - value.W / 2, y + 3, 1f, 0, W); }
                else if (marked) Cut(value, x + 31 - value.W / 2, y + 3, 0, W);
                else { ink = Silver; Blit(value, x + 31 - value.W / 2, y + 3, 0.95f, 0, W); }
                return x;
            }
            int end = right;
            if (r.Kind == MenuPicture.Folder) { Wedge(right - 2, middle, 1, strong); end = right - 10; }
            string side = r.Value ?? (r.Kind == MenuPicture.Folder ? null : r.Hint);
            if (string.IsNullOrEmpty(side)) return end;
            side = Plain(side).ToUpperInvariant();
            while (side.Length > 3 && Pixel(side).W > 104) side = side.Substring(0, side.Length - 1);
            var mask = Pixel(side);
            if (marked) Cut(mask, end - mask.W, y + 3, 0, W); else Blit(mask, end - mask.W, y + 3, r.Value != null ? 0.7f : 0.4f, 0, W);
            return end - mask.W;
        }

        // An arrow head that can also be dark on the bright bar.
        void Wedge(int tip, int cy, int way, float v) { for (int i = 0; i < 4; i++) Rect(tip - way * i, cy - i, 1, 2 * i + 1, v); }

        // ---------- the pictures of the categories; time > 0: it moves ----------
        void MenuIcon(int n, double cx, double cy, double s, float v, double time, Frame f)
        {
            double u = s / 8;
            byte own = ink;
            if (n == 7)                     // a star
            {
                var px = new double[10]; var py = new double[10];
                for (int k = 0; k < 10; k++) { double r = (k % 2 == 0 ? 8.6 : 3.7) * u * (time > 0 ? 1 + 0.06 * Math.Sin(time * 5) : 1), a = k * Math.PI / 5 - Math.PI / 2; px[k] = cx + Math.Cos(a) * r; py[k] = cy + 0.5 + Math.Sin(a) * r; }
                Polygon(px, py, v);
            }
            else if (n == 0)                // a mast that sends
            {
                Line(cx, cy - 2 * u, cx - 4 * u, cy + 8 * u, v); Line(cx, cy - 2 * u, cx + 4 * u, cy + 8 * u, v); Line(cx - 2.4 * u, cy + 4 * u, cx + 2.4 * u, cy + 4 * u, v);
                for (int ring = 0; ring < 2; ring++)
                {
                    float w = time > 0 ? (float)(v * (0.35 + 0.65 * Math.Max(0, Math.Sin(time * 5 - ring * 1.3)))) : v;
                    double r = (4.2 + ring * 3.6) * u;
                    for (double a = -0.95; a <= 0.95; a += 0.8 / r) { Set((int)Math.Round(cx + Math.Cos(a) * r), (int)Math.Round(cy - 3 * u + Math.Sin(a) * r), w); Set((int)Math.Round(cx - Math.Cos(a) * r), (int)Math.Round(cy - 3 * u + Math.Sin(a) * r), w); }
                }
                ink = Hot; Ball(cx, cy - 3 * u, 1.7 * u, v); ink = own;
            }
            else if (n == 1)                // notes
            {
                double hop = time > 0 ? Math.Abs(Math.Sin(time * 4)) * 1.6 : 0; cy -= hop;
                Bone(cx - 3 * u, cy - 6 * u, cx - 3 * u, cy + 5 * u, 1.6 * u, v); Bone(cx + 6 * u, cy - 7.5 * u, cx + 6 * u, cy + 3.5 * u, 1.6 * u, v);
                Polygon(new[] { cx - 3.6 * u, cx + 6.6 * u, cx + 6.6 * u, cx - 3.6 * u }, new[] { cy - 6.5 * u, cy - 8.4 * u, cy - 5 * u, cy - 3 * u }, v);
                Ball(cx - 5 * u, cy + 5.4 * u, 2.8 * u, v); Ball(cx + 4 * u, cy + 4 * u, 2.8 * u, v);
            }
            else if (n == 2)                // three faders
                for (int k = -1; k <= 1; k++)
                {
                    double x = cx + k * 6 * u, at = time > 0 ? Math.Sin(time * 2.6 + k * 2.1) * 4 * u : k == 0 ? -3 * u : k * 2.4 * u + 1;
                    Rect((int)Math.Round(x), (int)Math.Round(cy - 7.5 * u), 1, (int)Math.Round(15 * u) + 1, v * 0.5f);
                    Pill((int)Math.Round(x - 2 * u), (int)Math.Round(cy + at - 1.4 * u), (int)Math.Round(4 * u) + 1, Math.Max(2, (int)Math.Round(2.8 * u)), 1, v);
                }
            else if (n == 3)                // a screen with a spectrum
            {
                int w = (int)Math.Round(9.5 * u), h = (int)Math.Round(6.5 * u), x0 = (int)Math.Round(cx), y0 = (int)Math.Round(cy - 1);
                RoundFrame(x0 - w, y0 - h, w * 2 + 1, h * 2 + 1, 2, v);
                ink = own == Silver ? Hot : own;
                for (int k = 0; k < 5; k++)
                {
                    int tall = (int)Math.Round((time > 0 ? 2 + (h * 2 - 6) * f.Audio.Level[2 + k * 6] + 2 * Math.Abs(Math.Sin(time * 3 + k * 1.9)) : 2 + (k * 7 % 5) * 1.4) * Math.Min(1, u));
                    Rect(x0 - w + 3 + (int)Math.Round(k * (w * 2 - 5) / 5.0), y0 + h - 1 - tall, Math.Max(1, (int)Math.Round(2 * u)), tall, v * 0.9f);
                }
                ink = own;
                Rect(x0 - 3, y0 + h + 2, 7, 1, v);
            }
            else if (n == 4)                // a drop of paint
            {
                double sway = time > 0 ? Math.Sin(time * 2.2) * 0.8 : 0;
                for (double y = -8; y <= 7.6; y += 0.45 / u) { double half = y < 1.8 ? 5.4 * Math.Pow((y + 8) / 9.8, 1.25) : Math.Sqrt(Math.Max(0, 33 - (y - 1.8) * (y - 1.8))); int x0 = (int)Math.Round(cx - half * u + sway * (y + 8) / 16), x1 = (int)Math.Round(cx + half * u + sway * (y + 8) / 16); Rect(x0, (int)Math.Round(cy + y * u), x1 - x0 + 1, 1, v * (time > 0 ? 0.55f + 0.4f * (float)Math.Abs(Math.Sin(time * 1.6 + y * 0.22)) : 0.8f)); }
                for (double a = 1.9; a < 2.9; a += 0.2) Set((int)Math.Round(cx + Math.Cos(a) * 3.4 * u), (int)Math.Round(cy + 2 * u + Math.Sin(a) * 3.4 * u), 0f);
            }
            else if (n == 5)                // a clock
            {
                double r = 7.6 * u;
                for (double a = 0; a < Math.PI * 2; a += 0.7 / r) Set((int)Math.Round(cx + Math.Cos(a) * r), (int)Math.Round(cy + Math.Sin(a) * r), v);
                double big = time > 0 ? time * 1.6 : 0.35, small = time > 0 ? time * 0.13 - 1.9 : -1.9;
                Bone(cx, cy, cx + Math.Sin(big) * 5.6 * u, cy - Math.Cos(big) * 5.6 * u, 1.1, v); Bone(cx, cy, cx + Math.Sin(small) * 3.7 * u, cy - Math.Cos(small) * 3.7 * u, 1.5, v);
                ink = Hot; Ball(cx, cy, 1.1, v); ink = own;
            }
            else                            // a wheel with teeth
            {
                double turn = time * 1.2;
                for (int y = (int)(-8.6 * u); y <= 8.6 * u; y++)
                    for (int x = (int)(-8.6 * u); x <= 8.6 * u; x++)
                    {
                        double r = Math.Sqrt(x * x + y * y) / u, a = Math.Atan2(y, x) + turn;
                        if (r > 2.6 && r < (Math.Cos(a * 8) > 0.05 ? 8.3 : 6.1)) Set((int)Math.Round(cx) + x, (int)Math.Round(cy) + y, v * (r > 5.6 || r < 3.7 ? 1f : 0.55f));
                    }
            }
        }
    }
}
