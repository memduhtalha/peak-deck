// Search and "recently played" for Apple Music and Spotify. Works like the queue list: a
// background thread drives the app through UI Automation, the radio only shows the result.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Automation;

namespace RetroDeck
{
    public class LibraryEntry : QueueEntry
    {
        public string Source = "";      // where it was found: shelf, pinned, suggest (Apple), grid, result (Spotify)
        public string Key = "";         // name or id to find the element again
    }

    public class Library
    {
        public volatile bool Active;
        public volatile bool WantSpotify;
        public volatile QueueState Current = new QueueState { Status = "LOADING ...|LADE ..." };
        public volatile string Query;       // null = recently played
        public volatile string Error;       // last problem, for diagnosis
        public volatile string Message;     // what the last start did, shown briefly
        volatile string pendingQuery;
        volatile bool searchRequested, running = true;
        volatile LibraryEntry startEntry;
        volatile bool startShuffle;
        bool spotify;
        DateTime loaded = DateTime.MinValue;
        string loadedFor = "";
        Thread thread;

        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr window, uint message, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr parent, EnumProc callback, IntPtr l);
        delegate bool EnumProc(IntPtr window, IntPtr l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr window, System.Text.StringBuilder name, int max);

        public void Start()
        {
            thread = new Thread(Run);
            thread.IsBackground = true;
            thread.Start();
        }

        public void Halt() { running = false; }
        public void Stop(int patience) { running = false; if (thread != null) thread.Join(Math.Max(0, patience)); }

        // text null or empty = back to "recently played"
        public void Search(string text)
        {
            pendingQuery = string.IsNullOrWhiteSpace(text) ? null : text.Trim();
            searchRequested = true;
        }

        // The app for Windows opens its "music:" links but does not search for what they say. So the words are
        // typed into its own search box, and the app comes to the front, because one wants to see it.
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window, int command);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")] static extern void keybd_event(byte key, byte scan, int flags, IntPtr extra);

        public void ShowInApple(string words, Action failed)
        {
            var work = new Thread(() => {
                try { if (TypeIntoApple(words)) return; }
                catch (Exception ex) { Error = ex.GetBaseException().Message; }
                failed();
            });
            work.IsBackground = true;
            work.Start();
        }

        static bool TypeIntoApple(string words)
        {
            var handle = WindowOf("AppleMusic");
            bool fresh = handle == IntPtr.Zero;
            if (fresh)
            {
                Process.Start("music:");
                if (!Wait(() => WindowOf("AppleMusic") != IntPtr.Zero, 15000)) return false;
                handle = WindowOf("AppleMusic");
            }
            if (IsIconic(handle)) ShowWindow(handle, 9);
            SetForegroundWindow(handle);
            AutomationElement box = null;
            if (!Wait(() => (box = AppleSearchBox(AutomationElement.FromHandle(handle))) != null, fresh ? 15000 : 4000)) return false;
            box.SetFocus();
            ((ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern)).SetValue(words);
            Wait(() => ById(AutomationElement.FromHandle(handle), "SuggestionsList") != null, 2500);
            Thread.Sleep(300);
            // Enter shows the whole result page; never into another window
            if (GetForegroundWindow() == handle) { keybd_event(0x0D, 0, 0, IntPtr.Zero); keybd_event(0x0D, 0, 2, IntPtr.Zero); }
            return true;
        }

        public void Play(LibraryEntry entry, bool shuffle) { startShuffle = shuffle; startEntry = entry; }

        void Run()
        {
            bool was = false;
            absent = false;
            while (running)
            {
                try
                {
                    // Looked up when the list is opened, not again and again: that would wake the app and take its page away.
                    bool opened = Active && !was;
                    was = Active;
                    if (Active && spotify != WantSpotify)
                    {
                        spotify = WantSpotify;
                        Query = null; pendingQuery = null; searchRequested = false;
                        Current = new QueueState { Status = "LOADING ...|LADE ...", Spotify = spotify };
                        loaded = DateTime.MinValue;
                    }
                    if (Active)
                    {
                        var entry = startEntry;
                        if (entry != null) { startEntry = null; Begin(entry, startShuffle); }
                        else if (searchRequested)
                        {
                            searchRequested = false;
                            Query = pendingQuery;
                            Current = new QueueState { Status = "LOADING ...|LADE ...", Spotify = spotify };
                            Load();
                        }
                        else if ((opened || absent) && (DateTime.UtcNow - loaded).TotalSeconds > 25 && Query == null) Load();
                        else if (loaded == DateTime.MinValue) Load();
                    }
                }
                catch (Exception ex)
                {
                    Error = ex.GetBaseException().Message;
                    Current = new QueueState { Status = (spotify ? "SPOTIFY" : "APPLE MUSIC") + Lang.T(" DOES NOT ANSWER| ANTWORTET NICHT"), Spotify = spotify };
                    loaded = DateTime.UtcNow;
                }
                for (int i = 0; i < 5 && running && !searchRequested && startEntry == null; i++) Thread.Sleep(100);
            }
        }

        // ---------- helpers ----------
        static AutomationElement ById(AutomationElement root, string id)
        {
            return root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, id));
        }

        static AutomationElement ByName(AutomationElement root, string name, ControlType type)
        {
            return root.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.NameProperty, name),
                new PropertyCondition(AutomationElement.ControlTypeProperty, type)));
        }

        static void Press(AutomationElement element)
        {
            object pattern;
            if (element.TryGetCurrentPattern(InvokePattern.Pattern, out pattern)) ((InvokePattern)pattern).Invoke();
            else if (element.TryGetCurrentPattern(SelectionItemPattern.Pattern, out pattern)) ((SelectionItemPattern)pattern).Select();
            else if (element.TryGetCurrentPattern(TogglePattern.Pattern, out pattern)) ((TogglePattern)pattern).Toggle();
            else throw new InvalidOperationException("not clickable");
        }

        static IntPtr WindowOf(string process)
        {
            var found = Process.GetProcessesByName(process).FirstOrDefault(p => p.MainWindowHandle != IntPtr.Zero);
            return found == null ? IntPtr.Zero : found.MainWindowHandle;
        }

        static bool Wait(Func<bool> done, int milliseconds)
        {
            for (int t = 0; t < milliseconds; t += 40)
            {
                try { if (done()) return true; } catch (Exception) { }
                Thread.Sleep(40);
            }
            return false;
        }

        bool absent;                        // the app was not running: look again now and then, that disturbs nobody

        public const string OnlyTwo = "THE SPOTIFY LIST DOES NOT KNOW THIS LANGUAGE OF SPOTIFY|DIE SPOTIFY-LISTE KENNT DIESE SPOTIFY-SPRACHE NICHT";

        // Spotify is there with all its buttons, but none has a name we know: it speaks another language.
        public static bool Foreign(AutomationElement root)
        {
            if (SpotifyWords.Listen(root)) return false;
            int named = 0;
            foreach (AutomationElement b in root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button)))
            {
                string name = (b.Current.Name ?? "").Trim();
                if (name.Length == 0) continue;
                named++;
            }
            return named >= 8;          // fewer: the page is not built yet
        }

        void Load()
        {
            var list = new QueueState { Spotify = spotify };
            var handle = WindowOf(spotify ? "Spotify" : "AppleMusic");
            absent = handle == IntPtr.Zero;
            if (absent) { list.Status = (spotify ? "SPOTIFY" : "APPLE MUSIC") + Lang.T(" IS NOT RUNNING| NICHT GESTARTET"); Current = list; loaded = DateTime.UtcNow; return; }
            var guard = new WindowGuard(handle);
            bool foreign = false;
            try
            {
                guard.Wake();                   // a minimised app builds no page
                Thread.Sleep(300);
                var root = AutomationElement.FromHandle(handle);
                if (spotify) SpotifyLoad(root, handle, list); else AppleLoad(root, list);
                foreign = spotify && list.Entries.Count == 0 && Foreign(root);
            }
            finally { guard.Finish(250); }
            if (list.Entries.Count == 0 && foreign) list.Status = OnlyTwo;
            else if (list.Entries.Count == 0) list.Status = Query == null ? "NOTHING FOUND|NICHTS GEFUNDEN" : "NO RESULTS|KEINE TREFFER";
            Current = list;
            loaded = DateTime.UtcNow;
        }

        void Begin(LibraryEntry entry, bool shuffle)
        {
            var handle = WindowOf(spotify ? "Spotify" : "AppleMusic");
            if (handle == IntPtr.Zero) return;
            var guard = new WindowGuard(handle);
            try
            {
                guard.Wake();                   // a minimised app builds no page
                Thread.Sleep(300);
                var root = AutomationElement.FromHandle(handle);
                bool ok = spotify ? SpotifyStart(root, handle, entry, shuffle) : AppleStart(root, entry, shuffle);
                Message = ok ? (shuffle ? "SHUFFLE  " : "START  ") + entry.Title : Lang.T("CANNOT START IT|NICHT STARTBAR");
            }
            catch (Exception ex) { Message = Lang.T("CANNOT START IT|NICHT STARTBAR"); Error = ex.GetBaseException().Message; }
            finally { guard.Finish(500); }
        }

        // ---------- Apple Music ----------
        static readonly Regex AppleSuggestion = new Regex(@"^(.*?) (Titel|Album|Künstler:in|Playlist|Song|Artist|Single|EP|Sender|Station|Radiosender|Podcast)(?: \S (.*))?$", RegexOptions.Singleline);

        void AppleLoad(AutomationElement root, QueueState list)
        {
            if (Query == null)
            {
                var home = ById(root, "Sidebar_Home");
                if (home != null) Press(home);
                Thread.Sleep(900);
                var seen = new HashSet<string>();
                // the shelf with what was played lately
                var shelves = root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem));
                AutomationElement shelf = null;
                foreach (AutomationElement item in shelves)
                {
                    string n = item.Current.Name;
                    if (n.IndexOf("Zuletzt", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Recently", StringComparison.OrdinalIgnoreCase) >= 0) { shelf = item; if (item.Current.ClassName.Contains("ListViewItem")) break; }
                }
                if (shelf != null)
                    foreach (AutomationElement item in shelf.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem)))
                    {
                        var title = ById(item, "TitleTextBlock"); var sub = ById(item, "SubtitleTextBlock");
                        string name = item.Current.Name;
                        if (title == null || name.Length == 0 || !seen.Add("s" + name)) continue;
                        list.Entries.Add(new LibraryEntry { Title = title.Current.Name, Artist = sub == null ? "" : sub.Current.Name, Source = "shelf", Key = name });
                    }
                // playlists pinned in the sidebar
                foreach (AutomationElement item in root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem)))
                {
                    string id = item.Current.AutomationId;
                    if (id.IndexOf("ePlaylist", StringComparison.Ordinal) < 0 || !seen.Add("p" + id)) continue;
                    list.Entries.Add(new LibraryEntry { Title = item.Current.Name.Trim(), Artist = "Playlist", Source = "pinned", Key = id });
                }
                return;
            }
            var box = AppleSearchBox(root);
            if (box == null) return;
            // the suggestions only open while the box has the focus (the guard hands it back)
            box.SetFocus();
            ((ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern)).SetValue(Query);
            Wait(() => ById(root, "SuggestionsList") != null, 3000);
            Thread.Sleep(900);
            var popup = ById(root, "SuggestionsList");
            if (popup == null) return;
            foreach (AutomationElement item in popup.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem)))
            {
                string name = item.Current.Name;
                var m = AppleSuggestion.Match(name);
                if (!m.Success) continue;
                list.Entries.Add(new LibraryEntry { Title = m.Groups[1].Value, Artist = m.Groups[2].Value + (m.Groups[3].Success && m.Groups[3].Value.Length > 0 ? "  -  " + m.Groups[3].Value : ""), Source = "suggest", Key = name });
            }
        }

        static AutomationElement AppleSearchBox(AutomationElement root)
        {
            var box = ById(root, "TextBox");
            if (box == null)
            {
                var button = ById(root, "Search_Button");
                if (button != null) Press(button);
                Wait(() => ById(root, "TextBox") != null, 1500);
                box = ById(root, "TextBox");
            }
            return box;
        }

        bool AppleStart(AutomationElement root, LibraryEntry entry, bool shuffle)
        {
            AutomationElement target = null;
            if (entry.Source == "shelf")
            {
                var home = ById(root, "Sidebar_Home");
                if (home != null) Press(home);
                Wait(() => FindItem(root, entry.Key) != null, 3000);
                target = FindItem(root, entry.Key);
            }
            else if (entry.Source == "pinned") target = ById(root, entry.Key);
            else
            {
                var box = AppleSearchBox(root);
                if (box == null) return false;
                box.SetFocus();
                ((ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern)).SetValue(Query ?? entry.Title);
                Wait(() => FindItem(root, entry.Key) != null, 3000);
                target = FindItem(root, entry.Key);
            }
            if (target == null) return false;
            Press(target);
            // the album / playlist page has its own buttons
            string id = shuffle ? "ShuffleButtonElement" : "PlayButtonElement";
            if (!Wait(() => ById(root, id) != null && ById(root, id).Current.IsEnabled, 4000)) return false;
            Thread.Sleep(250);
            Press(ById(root, id));
            return true;
        }

        static AutomationElement FindItem(AutomationElement root, string name)
        {
            return ByName(root, name, ControlType.ListItem);
        }

        // ---------- Spotify ----------
        static string PlayName(string name)
        {
            if (name.EndsWith(" wiedergeben", StringComparison.Ordinal)) return name.Substring(0, name.Length - 12);
            if (name.StartsWith("Play ", StringComparison.Ordinal)) return name.Substring(5);
            return SpotifyWords.Now.PlayName(name);
        }

        static AutomationElement SpotifySearchBox(AutomationElement root)
        {
            foreach (AutomationElement box in root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ComboBox)))
            {
                string n = box.Current.Name;
                if (n.IndexOf("wiedergeben", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("play", StringComparison.OrdinalIgnoreCase) >= 0 || SpotifyWords.Now.SearchBox.Contains(n)) return box;
            }
            return null;
        }

        static void PressEnter(IntPtr window)
        {
            IntPtr widget = IntPtr.Zero;
            EnumChildWindows(window, delegate(IntPtr child, IntPtr l)
            {
                var sb = new System.Text.StringBuilder(100);
                GetClassName(child, sb, 100);
                if (sb.ToString() == "Chrome_RenderWidgetHostHWND") widget = child;
                return true;
            }, IntPtr.Zero);
            if (widget == IntPtr.Zero) return;
            PostMessage(widget, 0x100, (IntPtr)0x0D, (IntPtr)0x1C0001);
            PostMessage(widget, 0x101, (IntPtr)0x0D, unchecked((IntPtr)(int)0xC01C0001));
        }

        static bool IsLibraryGrid(string name) { return name == "Bibliothek" || name == "Your Library" || SpotifyWords.Now.Library.Contains(name); }

        void SpotifyLoad(AutomationElement root, IntPtr handle, QueueState list)
        {
            var areas = new List<AutomationElement>();
            SpotifyWords.Listen(root);
            string[] pinned = SpotifyWords.Now.Pinned, playWords = SpotifyWords.Now.Play;
            Func<bool, List<AutomationElement>> grids = library =>
            {
                var found = new List<AutomationElement>();
                foreach (AutomationElement g in root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.DataGrid)))
                    if (IsLibraryGrid(g.Current.Name) == library) found.Add(g);
                return found;
            };
            if (Query != null)
            {
                var box = SpotifySearchBox(root);
                if (box == null) return;
                box.SetFocus();
                ((ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern)).SetValue(Query);
                Thread.Sleep(500);
                PressEnter(handle);
                // the results page is the grids that are not the library on the left
                if (!Wait(() => grids(false).Any(g => g.Current.Name == "Search results" || g.Current.Name == "Suchergebnisse"), 6000)) return;
                Thread.Sleep(700);
                areas = grids(false);
            }
            else
            {
                Wait(() => grids(true).Count > 0, 6000);
                areas = grids(true);
            }
            var seen = new HashSet<string>();
            foreach (var area in areas)
            {
                string before = "";
                foreach (AutomationElement b in area.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button)))
                {
                    string name = b.Current.Name, title = PlayName(name);
                    if (title == null) { if (name != "Play" && !playWords.Contains(name)) before = name; continue; }
                    if (title.Length == 0 || !seen.Add(title)) continue;
                    if (Query != null && b.Current.IsOffscreen) continue;
                    string sub = before.StartsWith(title, StringComparison.Ordinal) ? before.Substring(title.Length).Trim() : "";
                    foreach (var word in pinned) if (sub.StartsWith(word, StringComparison.Ordinal)) sub = sub.Substring(word.Length).Trim();
                    list.Entries.Add(new LibraryEntry { Title = title, Artist = sub, Source = Query == null ? "grid" : "result", Key = title });
                    if (list.Entries.Count >= 20) return;
                }
            }
        }

        // Spotify names its buttons in its own language: "X wiedergeben" or "Play X by Y".
        static AutomationElement PlayButton(AutomationElement root, string title)
        {
            var german = ByName(root, title + " wiedergeben", ControlType.Button);
            if (german != null) return german;
            foreach (AutomationElement b in root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button)))
                if (PlayName(b.Current.Name ?? "") == title) return b;
            return null;
        }

        bool SpotifyStart(AutomationElement root, IntPtr handle, LibraryEntry entry, bool shuffle)
        {
            AutomationElement play = null;
            if (Query != null && entry.Source == "result") play = PlayButton(root, entry.Key);
            else if (Query == null) play = PlayButton(root, entry.Key);
            if (play == null && Query != null)
            {
                // the page may have changed since: search again
                var box = SpotifySearchBox(root);
                if (box != null)
                {
                    box.SetFocus();
                    ((ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern)).SetValue(Query);
                    Thread.Sleep(500);
                    PressEnter(handle);
                    Wait(() => PlayButton(root, entry.Key) != null, 5000);
                    play = PlayButton(root, entry.Key);
                }
            }
            if (play == null) return false;
            Press(play);
            // after the new list starts, put shuffle the way it was asked for
            Thread.Sleep(1300);
            foreach (AutomationElement b in root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button)))
            {
                string n = b.Current.Name;
                if (n.IndexOf("huffle", StringComparison.OrdinalIgnoreCase) < 0 && n.IndexOf("Zufall", StringComparison.OrdinalIgnoreCase) < 0) continue;
                bool isOn = n.EndsWith("deaktivieren", StringComparison.Ordinal) || n.StartsWith("Disable", StringComparison.Ordinal) || n.IndexOf("Disable shuffle", StringComparison.OrdinalIgnoreCase) >= 0;
                bool canTurnOn = n.EndsWith("aktivieren", StringComparison.Ordinal) && !isOn || n.StartsWith("Enable", StringComparison.Ordinal);
                if (shuffle && !isOn && canTurnOn) Press(b);
                else if (!shuffle && isOn) Press(b);
                break;
            }
            return true;
        }
    }
}
