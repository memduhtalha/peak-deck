// Keeps the music apps in the background while the radio operates them. Spotify and Apple Music
// like to jump to the front (or out of the taskbar) when something is clicked inside them.
// A guard notes the window state first, and afterwards undoes any jump: the window goes back
// to the taskbar if it was minimised, and the keyboard focus returns to the window the user was in.
using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace RetroDeck
{
    public class WindowGuard
    {
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr window);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window, int command);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr window);
        [DllImport("user32.dll")] static extern bool AttachThreadInput(uint from, uint to, bool attach);
        [DllImport("user32.dll")] static extern bool PeekMessage(out Message message, IntPtr window, uint min, uint max, uint remove);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr window, int index);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr window, int index, int value);
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr window, int colorKey, byte alpha, int flags);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, uint id);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr process, int flags, StringBuilder name, ref int size);
        [StructLayout(LayoutKind.Sequential)]
        struct Message { public IntPtr Window; public uint Id; public IntPtr W, L; public uint Time; public int X, Y; }
        const int ExStyle = -20, Layered = 0x80000, ClickThrough = 0x20;

        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int w, int h, uint flags);
        bool woke;
        readonly IntPtr app, previous;
        readonly bool wasMinimised;
        readonly int style;

        // app = the music app's main window (may be zero if unknown)
        public WindowGuard(IntPtr app)
        {
            this.app = app;
            previous = GetForegroundWindow();
            wasMinimised = app != IntPtr.Zero && IsIconic(app);
            if (wasMinimised)
            {
                // if it pops up anyway, nobody can see it
                style = GetWindowLong(app, ExStyle);
                SetWindowLong(app, ExStyle, style | Layered | ClickThrough);
                SetLayeredWindowAttributes(app, 0, 0, 2);
            }
        }

        // Chromium only builds its page while the window is not minimised: restore it behind
        // everything (it is invisible thanks to the constructor); Finish() minimises it again.
        public void Wake()
        {
            if (!wasMinimised || woke) return;
            woke = true;
            ShowWindow(app, 4);
            SetWindowPos(app, (IntPtr)1, 0, 0, 0, 0, 0x13);
        }

        static string PathOf(IntPtr window)
        {
            uint id;
            GetWindowThreadProcessId(window, out id);
            if (id == 0) return "";
            IntPtr h = OpenProcess(0x1000, false, id);
            if (h == IntPtr.Zero) return "";
            var sb = new StringBuilder(520);
            int n = 520;
            QueryFullProcessImageName(h, 0, sb, ref n);
            CloseHandle(h);
            return sb.ToString();
        }

        // Watch for a while: Chromium and WinUI react a little after the click.
        public void Finish(int milliseconds)
        {
            string appPath = app != IntPtr.Zero ? PathOf(app) : "";
            string previousPath = previous != IntPtr.Zero ? PathOf(previous) : "";
            bool canReturn = previous != IntPtr.Zero && previousPath.Length > 0 && !string.Equals(previousPath, appPath, StringComparison.OrdinalIgnoreCase);
            for (int t = 0; t < milliseconds; t += 20)
            {
                if (canReturn)
                {
                    var now = GetForegroundWindow();
                    if (now != previous && now != IntPtr.Zero && string.Equals(PathOf(now), appPath, StringComparison.OrdinalIgnoreCase) && IsWindow(previous))
                    {
                        Message unused;
                        PeekMessage(out unused, IntPtr.Zero, 0, 0, 0);     // gives this thread a message queue
                        uint ignored, me = GetCurrentThreadId(), owner = GetWindowThreadProcessId(now, out ignored);
                        AttachThreadInput(me, owner, true);
                        BringWindowToTop(previous);
                        SetForegroundWindow(previous);
                        AttachThreadInput(me, owner, false);
                    }
                }
                if (wasMinimised && !woke && !IsIconic(app)) ShowWindow(app, 7);     // minimise without focus
                Thread.Sleep(20);
            }
            if (wasMinimised)
            {
                if (!IsIconic(app)) { ShowWindow(app, 7); Thread.Sleep(350); }
                SetLayeredWindowAttributes(app, 0, 255, 2);
                SetWindowLong(app, ExStyle, style);
            }
        }
    }
}
