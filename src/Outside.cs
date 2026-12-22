// PEAK from outside its window: the sign beside the clock, keys that work everywhere,
// the look at the week on its first day, and the way to report a problem.
using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace RetroDeck
{
    partial class Deck
    {
        Forms.NotifyIcon tray;
        EventWaitHandle showMe;                 // a second start of the program rings here
        public const string ShowSignal = "PeakDeck.show";

        // Ctrl+Alt+Shift and: space, left, right, M, P
        static readonly uint[] EverywhereKeys = { 0x20, 0x25, 0x27, 0x4D, 0x50 };

        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr window, int id);

        void StartOutside()
        {
            tray = new Forms.NotifyIcon { Text = "PEAK", Visible = true };
            try { tray.Icon = System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location); }
            catch (ArgumentException) { tray.Icon = System.Drawing.SystemIcons.Application; }
            tray.ContextMenuStrip = new Forms.ContextMenuStrip();
            tray.ContextMenuStrip.Items.Add("PEAK");                    // an empty menu would not open
            tray.ContextMenuStrip.Opening += (s, e) => { e.Cancel = false; FillTray(tray.ContextMenuStrip); };
            tray.MouseClick += (s, e) => { if (e.Button == Forms.MouseButtons.Left) ShowOrHide(); };

            StateChanged += (s, e) => { if (settings.ToClock && WindowState == WindowState.Minimized) Hide(); };
            SourceInitialized += (s, e) => { HwndSource.FromHwnd(Handle).AddHook(HotKey); RegisterKeys(); };
            Closed += (s, e) => { tray.Visible = false; tray.Dispose(); FreeKeys(); if (showMe != null) showMe.Close(); };

            showMe = new EventWaitHandle(false, EventResetMode.AutoReset, ShowSignal);
            ThreadPool.RegisterWaitForSingleObject(showMe, (x, late) => Dispatcher.BeginInvoke(new Action(ComeBack)), null, -1, false);
        }

        void ComeBack()
        {
            if (!IsVisible) Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            Hurry();
        }

        void ShowOrHide()
        {
            if (IsVisible && WindowState != WindowState.Minimized) Hide(); else ComeBack();
        }

        void FillTray(Forms.ContextMenuStrip menu)
        {
            menu.Items.Clear();
            Func<string, Action, Forms.ToolStripMenuItem> item = (text, action) => new Forms.ToolStripMenuItem(T(text).Replace("&", "&&"), null, (s, e) => action());
            menu.Items.Add(item(IsVisible && WindowState != WindowState.Minimized ? "Hide PEAK|PEAK ausblenden" : "Show PEAK|PEAK zeigen", ShowOrHide));
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(item("Play / pause|Play / Pause", TogglePlay));
            menu.Items.Add(item("Next|Weiter", () => Skip("next")));
            menu.Items.Add(item("Previous|Zurück", () => Skip("prev")));
            var song = SongNow();
            if (song != null) menu.Items.Add(item(Likes.Any(l => l.Is(song.Artist, song.Title)) ? "Forget this song|Song vergessen" : "Remember this song|Song merken", LikeFromOutside));
            var stations = item("Stations|Sender", () => { });
            for (int i = 0; i < radio.Buttons.Length; i++)
            {
                int n = i;
                if (radio.Buttons[i] != null) stations.DropDownItems.Add(item((i + 1) + "   " + radio.Buttons[i].Name.Replace('|', ' '), () => TuneButton(n)));
            }
            if (stations.DropDownItems.Count > 0 && radio.Favorites.Count > 0) stations.DropDownItems.Add(new Forms.ToolStripSeparator());
            foreach (var one in radio.Mine().Take(15))
            {
                var s = one;
                stations.DropDownItems.Add(item(s.Name.Replace('|', ' '), () => { if (!radio.On) RadioOn(false); radio.Remember(true); Tune(s); }));
            }
            if (stations.DropDownItems.Count > 0) menu.Items.Add(stations);
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(item("Switch off|Ausschalten", () => PowerOff(true)));
        }

        // With the window away nobody reads the display: Windows says it instead.
        void LikeFromOutside()
        {
            var song = SongNow();
            ToggleLike();
            if (IsVisible && WindowState != WindowState.Minimized) return;
            tray.BalloonTipTitle = song == null ? T("No song to keep|Kein Song zum Merken") : Likes.Any(l => l.Is(song.Artist, song.Title)) ? T("Song kept|Song gemerkt") : T("Song forgotten|Song entfernt");
            tray.BalloonTipText = song == null ? "PEAK" : (song.Artist.Length > 0 ? song.Artist + " - " : "") + song.Title;
            tray.ShowBalloonTip(3000);
        }

        void RegisterKeys()
        {
            if (!settings.HotKeys || demo || Handle == IntPtr.Zero) return;
            // Alt 1, Ctrl 2, Shift 4, no repeating 0x4000. A key another program has taken stays theirs.
            for (int i = 0; i < EverywhereKeys.Length; i++) RegisterHotKey(Handle, 100 + i, 0x4007, EverywhereKeys[i]);
        }

        void FreeKeys()
        {
            if (Handle == IntPtr.Zero) return;
            for (int i = 0; i < EverywhereKeys.Length; i++) UnregisterHotKey(Handle, 100 + i);
        }

        IntPtr HotKey(IntPtr window, int message, IntPtr w, IntPtr l, ref bool handled)
        {
            if (message != 0x312) return IntPtr.Zero;
            int id = w.ToInt32() - 100;
            if (id < 0 || id >= EverywhereKeys.Length) return IntPtr.Zero;
            handled = true;
            Everywhere(id);
            return IntPtr.Zero;
        }

        void Everywhere(int id)
        {
            Hurry();
            if (id == 0) TogglePlay();
            else if (id == 1) Skip("prev");
            else if (id == 2) Skip("next");
            else if (id == 3) LikeFromOutside();
            else ShowOrHide();
        }

        MenuItem OutsideMenu()
        {
            var menu = Item("Beside the clock and keys|Neben der Uhr und Tasten", false, null);
            menu.Items.Add(Flip("Minimizing hides PEAK beside the clock|Minimieren versteckt PEAK neben der Uhr", settings.ToClock, () => { settings.ToClock = !settings.ToClock; settings.Save(); }));
            menu.Items.Add(Flip("Keys that work everywhere|Tasten, die überall gehen", settings.HotKeys, () => { settings.HotKeys = !settings.HotKeys; if (settings.HotKeys) RegisterKeys(); else FreeKeys(); settings.Save(); }));
            var keys = Item("Which keys: Ctrl+Alt+Shift and ...|Welche: Strg+Alt+Umschalt und ...", false, null);
            string[] names = { "Space: play / pause|Leertaste: Play / Pause", "Left: previous|Links: zurück", "Right: next|Rechts: weiter", "M: remember the song|M: Song merken", "P: show or hide PEAK|P: PEAK zeigen oder verstecken" };
            for (int i = 0; i < names.Length; i++) { int n = i; keys.Items.Add(Item(names[i], false, () => Everywhere(n))); }
            menu.Items.Add(keys);
            return menu;
        }

        // ---------- your week ----------
        bool weekLooked;
        double weekUntil, weekMoved;

        void ShowWeek()
        {
            if (diary == null) return;
            reviewPeriod = 1;
            if (InReview()) { reviewPage = 4; TurnReview(0); }
            else ToggleReview(4);
        }

        // Once in a new week, a little after the start: the last seven days, for a moment.
        void FollowWeek(double t)
        {
            if (weekUntil > 0 && t > weekUntil)
            {
                weekUntil = 0;
                if (InReview() && reviewPage == 4 && reviewMoved == weekMoved) LeaveReview();       // nobody touched it
            }
            if (weekLooked || settings.Stream || demo || diary == null || !diary.Ready || t - bootAt < Oel.IntroLength + 4 || ringing || menuOpen || closingAt >= 0 || settings.View != View.Info) return;
            weekLooked = true;
            var today = DateTime.Today;
            var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
            int week = monday.Year * 10000 + monday.Month * 100 + monday.Day;
            if (!settings.Week || settings.WeekShown >= week || diary.Since(1).Sum(h => h.Seconds) < 1800) return;
            settings.WeekShown = week;
            settings.Save();
            ShowWeek();
            Notice(T("YOUR WEEK|DEINE WOCHE"));
            weekUntil = t + 25;
            weekMoved = reviewMoved;
        }

        // ---------- report a problem ----------
        // The form opens in the browser; nothing is sent until the person presses the button there.
        static void ReportProblem()
        {
            string version = "?", build = "?";
            try { version = Regex.Replace(File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "VERSION")), "[^0-9.]", ""); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                if (key != null) build = key.GetValue("CurrentBuild") as string ?? "?";
            string body = T("What happened?|Was ist passiert?") + "\n\n\n" + T("What did you expect?|Was hättest du erwartet?") + "\n\n\n---\nPEAK " + version + ", Windows build " + build;
            try { Launch("https://github.com/memduhtalha/peak-deck/issues/new?body=" + Uri.EscapeDataString(body)); }
            catch (System.ComponentModel.Win32Exception) { }
        }
    }
}
