// Volume of the music app itself: Apple Music and Spotify through their own sliders
// (UI Automation), everything else through that app's slider in the Windows volume mixer.
using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;

namespace RetroDeck
{
    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionManager2
    {
        [PreserveSig] int GetAudioSessionControl(IntPtr id, uint flags, IntPtr control);
        [PreserveSig] int GetSimpleAudioVolume(IntPtr id, uint flags, IntPtr volume);
        [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator sessions);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionEnumerator
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetSession(int index, [MarshalAs(UnmanagedType.IUnknown)] out object session);
    }

    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionControl2
    {
        [PreserveSig] int GetState(out int state);
        [PreserveSig] int GetDisplayName(IntPtr name);
        [PreserveSig] int SetDisplayName(IntPtr name, IntPtr ctx);
        [PreserveSig] int GetIconPath(IntPtr path);
        [PreserveSig] int SetIconPath(IntPtr path, IntPtr ctx);
        [PreserveSig] int GetGroupingParam(IntPtr param);
        [PreserveSig] int SetGroupingParam(IntPtr param, IntPtr ctx);
        [PreserveSig] int RegisterAudioSessionNotification(IntPtr n);
        [PreserveSig] int UnregisterAudioSessionNotification(IntPtr n);
        [PreserveSig] int GetSessionIdentifier(IntPtr id);
        [PreserveSig] int GetSessionInstanceIdentifier(IntPtr id);
        [PreserveSig] int GetProcessId(out uint pid);
    }

    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISimpleAudioVolume
    {
        [PreserveSig] int SetMasterVolume(float level, ref Guid ctx);
        [PreserveSig] int GetMasterVolume(out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid ctx);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }

    public class PlayerVolume
    {
        public volatile float Level = -1;       // last known volume of the player, 0..1
        public volatile int Changes;            // counts finished adjustments
        public volatile bool Found;             // false: the last adjustment did not reach the app
        readonly object gate = new object();
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        string app;
        float pending;
        bool waiting;
        AutomationElement window, slider, spotifySlider, scrubber;
        double seekTo = -1;
        IntPtr peeked;          // player window we brought up from the taskbar
        float spotifyValue = -1;
        int spotifyTurned;

        IntPtr spotifyWindow;
        int peekedStyle;        // its window style before we made it invisible

        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window, int command);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr window, int index);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr window, int index, int value);
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr window, int colorKey, byte alpha, int flags);
        [DllImport("user32.dll")] static extern bool GetLayeredWindowAttributes(IntPtr window, out int colorKey, out byte alpha, out int flags);
        const int ExStyle = -20, Layered = 0x80000, ClickThrough = 0x20;

        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr window);
        [DllImport("user32.dll")] static extern bool AttachThreadInput(uint from, uint to, bool attach);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] static extern bool PeekMessage(out Message message, IntPtr window, uint min, uint max, uint remove);
        [StructLayout(LayoutKind.Sequential)]
        struct Message { public IntPtr Window; public uint Id; public IntPtr W, L; public uint Time; public int X, Y; }
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);

        // Spotify takes the keyboard focus when its slider is set, with any of its windows.
        // Hand it back to the window the user was in, watching a moment for a late grab.
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, uint id);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr process, int flags, System.Text.StringBuilder name, ref int size);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr window);

        static bool IsPlayerWindow(IntPtr window)
        {
            uint id;
            GetWindowThreadProcessId(window, out id);
            if (id == 0) return false;
            IntPtr h = OpenProcess(0x1000, false, id);
            if (h == IntPtr.Zero) return false;
            var sb = new System.Text.StringBuilder(520);
            int n = 520;
            bool ok = QueryFullProcessImageName(h, 0, sb, ref n);
            CloseHandle(h);
            return ok && (sb.ToString().EndsWith("Spotify.exe", StringComparison.OrdinalIgnoreCase) || sb.ToString().EndsWith("AppleMusic.exe", StringComparison.OrdinalIgnoreCase));
        }

        static void KeepFocus(IntPtr previous)
        {
            if (previous == IntPtr.Zero || IsPlayerWindow(previous)) return;
            int stable = 0;
            for (int i = 0; i < 12 && stable < 2; i++)
            {
                var now = GetForegroundWindow();
                if (now != previous && IsPlayerWindow(now))
                {
                    // AttachThreadInput only works if this thread has a message queue.
                    Message unused;
                    PeekMessage(out unused, IntPtr.Zero, 0, 0, 0);
                    uint ignored, me = GetCurrentThreadId(), owner = GetWindowThreadProcessId(now, out ignored);
                    AttachThreadInput(me, owner, true);
                    BringWindowToTop(previous);
                    SetForegroundWindow(previous);
                    AttachThreadInput(me, owner, false);
                    stable = 0;
                }
                else stable++;
                Thread.Sleep(10);
            }
        }

        // Fully transparent and ignoring the mouse: nothing of the window can be seen or hit.
        static void Hide(IntPtr window)
        {
            SetWindowLong(window, ExStyle, GetWindowLong(window, ExStyle) | Layered | ClickThrough);
            SetLayeredWindowAttributes(window, 0, 0, 2);
        }

        static void Unhide(IntPtr window, int style)
        {
            SetLayeredWindowAttributes(window, 0, 255, 2);
            SetWindowLong(window, ExStyle, style);
        }

        // If the radio was killed while Spotify was invisible, make it visible again.
        static void Repair()
        {
            foreach (var p in Process.GetProcessesByName("Spotify").Concat(Process.GetProcessesByName("AppleMusic")))
            {
                var window = p.MainWindowHandle;
                if (window == IntPtr.Zero) continue;
                int style = GetWindowLong(window, ExStyle), key, flags;
                byte alpha;
                if ((style & Layered) != 0 && GetLayeredWindowAttributes(window, out key, out alpha, out flags) && alpha == 0)
                    Unhide(window, style & ~(Layered | ClickThrough));
            }
        }
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int cx, int cy, uint flags);

        public void Start()
        {
            Repair();
            var t = new Thread(Run);
            t.IsBackground = true;
            t.Start();
        }

        // Apple Music tells Windows that it cannot be wound, but the time line in its window can be moved.
        public void Seek(double seconds)
        {
            lock (gate) { seekTo = seconds; waiting = true; }
            wake.Set();
        }

        // Gets the player ready (window restored, slider found) before the first real step.
        public void Prepare(string appId) { Add(appId, 0); }

        // appId as Windows names the player, change in steps of 0..1
        public void Add(string appId, float change)
        {
            lock (gate)
            {
                if (app != appId) pending = 0;
                app = appId;
                pending += change;
                waiting = true;
            }
            wake.Set();
        }

        void Run()
        {
            while (true)
            {
                // put Spotify back into the taskbar once the knob rests
                if (!wake.WaitOne(peeked == IntPtr.Zero ? Timeout.Infinite : 2500)) { PutBack(); continue; }
                string id;
                float change;
                double seek;
                lock (gate)
                {
                    if (!waiting) continue;
                    id = app; change = pending; seek = seekTo;
                    pending = 0; waiting = false; seekTo = -1;
                }
                bool volume = id != null && (seek < 0 || change != 0);         // winding alone shows no volume
                try
                {
                    if (seek >= 0) Wound = AppleSeek(seek);
                    if (volume) Found = Apply(id, change);
                }
                catch (Exception) { window = slider = spotifySlider = scrubber = null; if (volume) Found = false; }
                if (volume) Changes++;
            }
        }

        public bool Apply(string id, float change)
        {
            if (IsApple(id)) return Apple(change);
            if (id.IndexOf("Spotify", StringComparison.OrdinalIgnoreCase) >= 0 && Spotify(change)) return true;
            return Mixer(id, change);
        }

        public void PutBack()
        {
            if (peeked == IntPtr.Zero) return;
            ShowWindow(peeked, 7);      // minimise without taking the focus
            Thread.Sleep(350);          // let the minimise animation finish while still invisible
            Unhide(peeked, peekedStyle);
            peeked = IntPtr.Zero;
        }

        // Neither player can be operated while minimised (Apple Music does not even have a volume
        // slider then, Spotify ignores changes). So the window is made invisible first, restored
        // without focus behind everything, and minimised again once the knob rests.
        bool Peek(IntPtr handle)
        {
            if (!IsIconic(handle)) return false;
            if (peeked != IntPtr.Zero && peeked != handle) PutBack();
            peekedStyle = GetWindowLong(handle, ExStyle);
            Hide(handle);
            ShowWindow(handle, 4);                                  // restore, not activated
            SetWindowPos(handle, (IntPtr)1, 0, 0, 0, 0, 0x13);      // to the very back
            peeked = handle;
            return true;
        }

        static AutomationElement FindSpotifySlider(IntPtr handle)
        {
            var root = AutomationElement.FromHandle(handle);
            return root.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Slider),
                new OrCondition(new PropertyCondition(AutomationElement.NameProperty, "Lautstärke ändern"),
                                new PropertyCondition(AutomationElement.NameProperty, "Change volume"))));
        }

        bool Spotify(float change)
        {
            // looking the window up is slow (many Spotify processes): remember it
            if (spotifyWindow == IntPtr.Zero || !IsWindow(spotifyWindow))
            {
                var process = Process.GetProcessesByName("Spotify").FirstOrDefault(p => p.MainWindowHandle != IntPtr.Zero);
                if (process == null) return false;
                spotifyWindow = process.MainWindowHandle;
                spotifySlider = null;
            }
            var handle = spotifyWindow;
            var before = GetForegroundWindow();
            if (Peek(handle))
            {
                // as soon as the slider is there, go on (it used to be a fixed 700 ms wait)
                spotifySlider = null;
                spotifyValue = -1;      // freshly restored: what Spotify reports now is right
                for (int i = 0; i < 40 && spotifySlider == null; i++)
                {
                    Thread.Sleep(30);
                    try { spotifySlider = FindSpotifySlider(handle); } catch (Exception) { }
                }
            }
            for (int attempt = 0; attempt < 2; attempt++)
            {
                try
                {
                    if (spotifySlider == null)
                    {
                        spotifySlider = FindSpotifySlider(handle);
                        if (spotifySlider == null) return false;
                    }
                    var range = (RangeValuePattern)spotifySlider.GetCurrentPattern(RangeValuePattern.Pattern);
                    // Spotify reports changes late, above all while we hold it invisible, so
                    // count on from our own value during that time.
                    float from = spotifyValue >= 0 && (peeked != IntPtr.Zero || Environment.TickCount - spotifyTurned < 1500)
                        ? spotifyValue : (float)range.Current.Value;
                    float value = Math.Max(0, Math.Min(1, from + change));
                    if (change != 0) range.SetValue(value);
                    spotifyValue = Level = value;
                    spotifyTurned = Environment.TickCount;
                    KeepFocus(before);
                    return true;
                }
                catch (Exception) { spotifySlider = null; }
            }
            return false;
        }

        public static bool IsApple(string id) { return id.IndexOf("AppleMusic", StringComparison.OrdinalIgnoreCase) >= 0; }

        static AutomationElement ById(AutomationElement root, string id)
        {
            return root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, id));
        }

        // A slider that has just appeared may still be moving to the real value.
        static void Settle(AutomationElement found)
        {
            var range = (RangeValuePattern)found.GetCurrentPattern(RangeValuePattern.Pattern);
            double last = range.Current.Value;
            for (int i = 0; i < 6; i++)
            {
                Thread.Sleep(80);
                double now = range.Current.Value;
                if (now == last) return;
                last = now;
            }
        }

        bool Apple(float change)
        {
            var process = Process.GetProcessesByName("AppleMusic").FirstOrDefault(p => p.MainWindowHandle != IntPtr.Zero);
            if (process == null) return false;
            var handle = process.MainWindowHandle;
            var before = GetForegroundWindow();
            if (Peek(handle))
            {
                slider = null;
                Thread.Sleep(250);          // the page is laid out again after restoring
            }
            for (int attempt = 0; attempt < 2; attempt++)
            {
                try
                {
                    if (slider == null)
                    {
                        window = AutomationElement.FromHandle(handle);
                        slider = ById(window, "VolumeSlider");
                        if (slider == null)
                        {
                            // the slider only exists once the volume flyout was opened
                            var button = ById(window, "VolumeButton");
                            if (button == null) return false;
                            ((InvokePattern)button.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
                            for (int i = 0; i < 25 && slider == null; i++)
                            {
                                Thread.Sleep(30);
                                slider = ById(window, "VolumeSlider");
                            }
                            if (slider == null) continue;     // the press closed an open flyout: press again
                        }
                        Settle(slider);
                    }
                    var range = (RangeValuePattern)slider.GetCurrentPattern(RangeValuePattern.Pattern);
                    float value = (float)Math.Max(0, Math.Min(1, range.Current.Value + change));
                    if (change != 0) range.SetValue(value);
                    Level = value;
                    KeepFocus(before);
                    return true;
                }
                catch (Exception) { slider = null; }    // flyout closed or app restarted: look again
            }
            return false;
        }

        public volatile bool Wound;

        bool AppleSeek(double target)
        {
            var process = Process.GetProcessesByName("AppleMusic").FirstOrDefault(p => p.MainWindowHandle != IntPtr.Zero);
            if (process == null) return false;
            var handle = process.MainWindowHandle;
            var before = GetForegroundWindow();
            if (Peek(handle)) { scrubber = null; Thread.Sleep(250); }
            for (int attempt = 0; attempt < 2; attempt++)
            {
                try
                {
                    if (scrubber == null) { scrubber = ById(AutomationElement.FromHandle(handle), "LCDScrubber"); if (scrubber == null) return false; }
                    var range = (RangeValuePattern)scrubber.GetCurrentPattern(RangeValuePattern.Pattern);
                    range.SetValue(Math.Max(range.Current.Minimum, Math.Min(range.Current.Maximum - 1, target)));
                    KeepFocus(before);
                    return true;
                }
                catch (Exception) { scrubber = null; }
            }
            return false;
        }

        // Silences only the player, through its slider in the Windows volume mixer.
        // toggle = true flips the current state. Returns false if the player has no sound session.
        public static bool Mute(string id, bool toggle, bool mute, out bool now)
        {
            now = false;
            try
            {
                System.Collections.Generic.Dictionary<uint, string> names;
                System.Collections.Generic.Dictionary<uint, uint> parents;
                var wanted = ProcessAudio.Processes(id, out names, out parents);
                var manager = (IAudioSessionManager2)Devices.Activate(Devices.Default(), typeof(IAudioSessionManager2));
                IAudioSessionEnumerator sessions;
                Marshal.ThrowExceptionForHR(manager.GetSessionEnumerator(out sessions));
                int count;
                sessions.GetCount(out count);
                var mine = new System.Collections.Generic.List<ISimpleAudioVolume>();
                for (int i = 0; i < count; i++)
                {
                    object session;
                    if (sessions.GetSession(i, out session) != 0) continue;
                    uint pid;
                    ((IAudioSessionControl2)session).GetProcessId(out pid);
                    if (wanted.Contains((int)pid)) mine.Add((ISimpleAudioVolume)session);
                }
                if (mine.Count == 0) return false;
                if (toggle)
                {
                    mute = true;
                    foreach (var volume in mine) { bool on; volume.GetMute(out on); if (on) mute = false; }
                }
                Guid ctx = Guid.Empty;
                foreach (var volume in mine) volume.SetMute(mute, ref ctx);
                now = mute;
                return true;
            }
            catch (Exception) { return false; }
        }

        // Lets the player sink to a part of its loudness in the Windows volume mixer and, with 1,
        // brings it back to exactly where it was.
        readonly System.Collections.Generic.Dictionary<string, float> before = new System.Collections.Generic.Dictionary<string, float>();
        readonly object dimming = new object();
        int dims;

        public void Dim(string id, double part)
        {
            int mine = Interlocked.Increment(ref dims);
            ThreadPool.QueueUserWorkItem(x => { lock (dimming) if (mine == dims) DimNow(id, part); });
        }

        public void DimNow(string id, double part)
        {
            lock (dimming)
            try
            {
                System.Collections.Generic.Dictionary<uint, string> names;
                System.Collections.Generic.Dictionary<uint, uint> parents;
                var wanted = ProcessAudio.Processes(id, out names, out parents);
                var manager = (IAudioSessionManager2)Devices.Activate(Devices.Default(), typeof(IAudioSessionManager2));
                IAudioSessionEnumerator sessions;
                Marshal.ThrowExceptionForHR(manager.GetSessionEnumerator(out sessions));
                int count;
                sessions.GetCount(out count);
                var seen = new System.Collections.Generic.Dictionary<uint, int>();
                Guid ctx = Guid.Empty;
                for (int i = 0; i < count; i++)
                {
                    object session;
                    if (sessions.GetSession(i, out session) != 0) continue;
                    uint pid;
                    ((IAudioSessionControl2)session).GetProcessId(out pid);
                    if (!wanted.Contains((int)pid)) continue;
                    int nth;
                    seen.TryGetValue(pid, out nth);
                    seen[pid] = nth + 1;
                    var volume = (ISimpleAudioVolume)session;
                    string key = pid + "/" + nth;
                    float full;
                    if (!before.TryGetValue(key, out full))
                    {
                        if (part >= 1) continue;
                        volume.GetMasterVolume(out full);
                        before[key] = full;
                    }
                    volume.SetMasterVolume((float)(full * Math.Max(0, Math.Min(1, part))), ref ctx);
                }
                if (part >= 1) before.Clear();
            }
            catch (Exception) { }
        }

        bool Mixer(string id, float change)
        {
            // "Spotify.exe", "Brave" or "Publisher.App_hash!Name"
            string wanted = id.Split('!', '\\').Last();
            if (wanted.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) wanted = wanted.Substring(0, wanted.Length - 4);

            var manager = (IAudioSessionManager2)Devices.Activate(Devices.Default(), typeof(IAudioSessionManager2));
            IAudioSessionEnumerator sessions;
            Marshal.ThrowExceptionForHR(manager.GetSessionEnumerator(out sessions));
            int count;
            sessions.GetCount(out count);
            bool found = false;
            Guid ctx = Guid.Empty;
            for (int i = 0; i < count; i++)
            {
                object session;
                if (sessions.GetSession(i, out session) != 0) continue;
                uint pid;
                ((IAudioSessionControl2)session).GetProcessId(out pid);
                if (pid == 0) continue;
                string name;
                try { name = Process.GetProcessById((int)pid).ProcessName; }
                catch (ArgumentException) { continue; }
                bool match = name.Equals(wanted, StringComparison.OrdinalIgnoreCase)
                    || (name.Length > 3 && id.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0);
                if (!match) continue;
                var volume = (ISimpleAudioVolume)session;
                float value;
                volume.GetMasterVolume(out value);
                value = Math.Max(0, Math.Min(1, value + change));
                if (change != 0) volume.SetMasterVolume(value, ref ctx);
                Level = value;
                found = true;
            }
            return found;
        }
    }
}
