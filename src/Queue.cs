// The queue of Apple Music or Spotify, read through Windows UI Automation (the accessibility
// interface). While the radio shows the list, the queue panel is open inside that app.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Windows.Automation;

namespace RetroDeck
{
    public class QueueEntry { public string Title = "", Artist = ""; public bool Auto, Star; public AutomationElement PlayButton; }

    public class QueueState
    {
        public List<QueueEntry> Entries = new List<QueueEntry>();
        public string Status;       // shown when there are no entries
        public int Own;             // entries queued by the user (only these can be cleared)
        public bool Spotify;
        public string App;          // name beside the header when it is not one of the two music apps
    }

    public class MusicQueue
    {
        public volatile bool Active;                    // set by the radio while the list is visible
        public volatile QueueState Current = new QueueState { Status = "LOADING ...|LADE ..." };
        public volatile bool WantSpotify;               // which app the list shows
        volatile bool clearRequested, running = true;
        volatile AutomationElement playRequested;
        bool spotify;
        Thread thread;
        AutomationElement window;
        bool openedByUs;

        public void Start()
        {
            thread = new Thread(Run);
            thread.IsBackground = true;
            thread.Start();
        }

        public void Clear() { clearRequested = true; }

        // Spotify rows have their own play button.
        public void Play(QueueEntry entry) { playRequested = entry.PlayButton; }

        // Closes the panel again before the radio quits.
        public void Halt() { running = false; }

        public void Stop(int patience)
        {
            running = false;
            if (thread != null) thread.Join(Math.Max(0, patience));
        }

        public volatile bool Resting;

        void Run()
        {
            while (running)
            {
                if (Resting && Active && !clearRequested && playRequested == null) { Thread.Sleep(200); continue; }       // nobody sees the list
                try
                {
                    if (Active && spotify != WantSpotify)
                    {
                        Close();
                        spotify = WantSpotify;
                        window = null;
                        Current = new QueueState { Status = "LOADING ...|LADE ...", Spotify = spotify };
                    }
                    if (Active) { if (spotify) ReadSpotify(); else Read(); }
                    else { Close(); Current = new QueueState { Status = "LOADING ...|LADE ...", Spotify = WantSpotify }; spotify = WantSpotify; }
                }
                catch (Exception)
                {
                    window = null;
                    Current = new QueueState { Status = (spotify ? "SPOTIFY" : "APPLE MUSIC") + Lang.T(" DOES NOT ANSWER| ANTWORTET NICHT"), Spotify = spotify };
                }
                for (int i = 0; i < 10 && running && !clearRequested && playRequested == null; i++)
                {
                    Thread.Sleep(100);
                    if (Active && Current.Status == "LOADING ...|LADE ...") break;
                }
            }
            try { Close(); }
            catch (Exception) { }
        }

        static AutomationElement ById(AutomationElement root, string id)
        {
            return root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, id));
        }

        static AutomationElement Named(AutomationElement root, ControlType type, params string[] names)
        {
            foreach (var name in names)
            {
                var found = root.FindFirst(TreeScope.Descendants, new AndCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, type),
                    new PropertyCondition(AutomationElement.NameProperty, name)));
                if (found != null) return found;
            }
            return null;
        }

        TogglePattern Toggle()
        {
            if (window == null)
            {
                var process = Process.GetProcessesByName(spotify ? "Spotify" : "AppleMusic").FirstOrDefault(p => p.MainWindowHandle != IntPtr.Zero);
                if (process == null) return null;
                window = AutomationElement.FromHandle(process.MainWindowHandle);
            }
            if (spotify) SpotifyWords.Listen(window);
            var button = spotify ? Named(window, ControlType.Button, SpotifyWords.Now.Queue) : ById(window, "PlayQueueToggleButton");
            return button == null ? null : (TogglePattern)button.GetCurrentPattern(TogglePattern.Pattern);
        }

        // The app's window handle, for the guard that keeps it in the background.
        WindowGuard Guard()
        {
            IntPtr handle = IntPtr.Zero;
            try { if (window != null) handle = new IntPtr(window.Current.NativeWindowHandle); }
            catch (Exception) { }
            return new WindowGuard(handle);
        }

        void Close()
        {
            if (!openedByUs) return;
            openedByUs = false;
            var toggle = Toggle();
            if (toggle != null && toggle.Current.ToggleState == ToggleState.On)
            {
                var guard = Guard();
                toggle.Toggle();
                guard.Finish(300);
            }
        }

        void Read()
        {
            var toggle = Toggle();
            if (toggle == null) { window = null; Current = new QueueState { Status = "APPLE MUSIC IS NOT OPEN|APPLE MUSIC IST NICHT OFFEN" }; return; }
            if (toggle.Current.ToggleState != ToggleState.On)
            {
                var guard = Guard();
                toggle.Toggle();
                openedByUs = true;
                guard.Finish(700);
            }

            if (clearRequested)
            {
                clearRequested = false;
                var button = window.FindFirst(TreeScope.Descendants, new AndCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                    new OrCondition(new PropertyCondition(AutomationElement.NameProperty, "Löschen"),
                                    new PropertyCondition(AutomationElement.NameProperty, "Clear"))));
                object invoke;
                if (button != null && button.TryGetCurrentPattern(InvokePattern.Pattern, out invoke))
                {
                    var guard = Guard();
                    ((InvokePattern)invoke).Invoke();
                    guard.Finish(600);
                }
            }

            var state = new QueueState();
            // Two lists: what you queued yourself plays first, then the AutoPlay suggestions.
            ReadList(state, "PlayQueueListView", false);
            state.Own = state.Entries.Count;
            ReadList(state, "PlayQueueListViewAutoplay", true);
            if (state.Entries.Count == 0) state.Status = "THE QUEUE IS EMPTY|WARTELISTE IST LEER";
            Current = state;
        }

        void ReadList(QueueState state, string id, bool auto)
        {
            var list = ById(window, id);
            if (list == null) return;
            var items = list.FindAll(TreeScope.Children,
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem));
            foreach (AutomationElement item in items)
            {
                if (state.Entries.Count >= 99) break;
                var texts = item.FindAll(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text));
                var names = new List<string>();
                foreach (AutomationElement t in texts)
                    if (!string.IsNullOrWhiteSpace(t.Current.Name)) names.Add(t.Current.Name.Trim());
                var entry = Parse(item.Current.Name, names);
                entry.Auto = auto;
                state.Entries.Add(entry);
            }
        }

        void ReadSpotify()
        {
            var toggle = Toggle();
            if (toggle == null && window != null && Library.Foreign(window)) { window = null; Current = new QueueState { Status = Library.OnlyTwo, Spotify = true }; return; }
            if (toggle == null) { window = null; Current = new QueueState { Status = "SPOTIFY IS NOT OPEN|SPOTIFY IST NICHT OFFEN", Spotify = true }; return; }

            var play = playRequested;
            playRequested = null;
            if (play != null)
            {
                var guard = Guard();
                ((InvokePattern)play.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
                guard.Finish(700);
            }

            var words = SpotifyWords.Now;
            var pane = Named(window, ControlType.Pane, words.Queue);
            if (pane == null && toggle.Current.ToggleState != ToggleState.On)
            {
                var guard = Guard();
                toggle.Toggle();
                openedByUs = true;
                guard.Finish(150);
                for (int i = 0; i < 12 && pane == null && Active; i++)
                {
                    Thread.Sleep(250);
                    pane = Named(window, ControlType.Pane, words.Queue);
                }
            }
            if (pane == null) { Current = new QueueState { Status = "OPEN THE SPOTIFY WINDOW ONCE|SPOTIFY FENSTER KURZ ÖFFNEN", Spotify = true }; return; }

            var state = new QueueState { Spotify = true };
            var grids = pane.FindAll(TreeScope.Descendants,
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.DataGrid));
            foreach (AutomationElement grid in grids)
            {
                string heading = grid.Current.Name ?? "";
                if (words.NowPlaying.Contains(heading)) continue;
                bool own = heading.IndexOf("Warteschlange", StringComparison.OrdinalIgnoreCase) >= 0
                        || heading.IndexOf("in queue", StringComparison.OrdinalIgnoreCase) >= 0 || words.NextInQueue.Contains(heading);
                var rows = grid.FindAll(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TreeItem));
                foreach (AutomationElement row in rows)
                {
                    if (state.Entries.Count >= 50) break;
                    var entry = new QueueEntry { Title = (row.Current.Name ?? "").Trim() };
                    var links = row.FindAll(TreeScope.Descendants,
                        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Hyperlink));
                    var artists = new List<string>();
                    foreach (AutomationElement link in links)
                        if (!string.IsNullOrWhiteSpace(link.Current.Name) && artists.Count < 3) artists.Add(link.Current.Name);
                    entry.Artist = string.Join(", ", artists);
                    var buttons = row.FindAll(TreeScope.Descendants,
                        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button));
                    foreach (AutomationElement b in buttons)
                        if (IsPlayButton(b.Current.Name ?? "")) { entry.PlayButton = b; break; }
                    state.Entries.Add(entry);
                    if (own) state.Own++;
                }
            }
            if (state.Entries.Count == 0) state.Status = "THE QUEUE IS EMPTY|WARTELISTE IST LEER";
            Current = state;
        }

        // German: "<title> von <artists> abspielen", English: "Play <title> by <artists>"
        public static bool IsPlayButton(string name)
        {
            return name.EndsWith(" abspielen") || name.EndsWith(" wiedergeben")
                || (name.StartsWith("Play ") && name.Contains(" by ")) || SpotifyWords.Now.PlayName(name) != null;
        }

        // An entry has the texts: title, "Artist — Album", duration.
        public static QueueEntry Parse(string name, List<string> texts)
        {
            var entry = new QueueEntry { Title = (name ?? "").Trim() };
            if (texts.Count >= 2)
            {
                entry.Title = texts[0];
                int dash = texts[1].IndexOf(" — ", StringComparison.Ordinal);
                entry.Artist = dash > 0 ? texts[1].Substring(0, dash) : texts[1];
            }
            return entry;
        }
    }
}
