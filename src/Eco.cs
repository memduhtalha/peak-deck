// Nobody sees the radio: another window covers it, the PC is locked, the monitor is off, it is on another desktop.
// Then nothing is painted. The music, the alarm clock and the phone go on as always.
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;

namespace RetroDeck
{
    partial class Deck
    {
        volatile bool unseen;
        bool locked, screenOff;
        double seenAt;
        IntPtr powerNews;

        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(ScreenPoint p);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr window, uint which);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] static extern int WindowStyleOf(IntPtr window, int index);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr window, int what, out int value, int size);
        [DllImport("user32.dll")] static extern IntPtr RegisterPowerSettingNotification(IntPtr window, ref Guid what, int flags);
        [DllImport("user32.dll")] static extern bool UnregisterPowerSettingNotification(IntPtr news);

        void StartEco()
        {
            SessionSwitchEventHandler change = (s, e) => {
                if (e.Reason == SessionSwitchReason.SessionLock) Dispatcher.BeginInvoke(new Action(() => locked = true));
                if (e.Reason == SessionSwitchReason.SessionUnlock) Dispatcher.BeginInvoke(new Action(() => locked = false));
            };
            SystemEvents.SessionSwitch += change;
            SourceInitialized += (s, e) => {
                var monitor = new Guid("6fe69556-704a-47a0-8f24-c28d936fda47");         // the state of the monitor
                powerNews = RegisterPowerSettingNotification(Handle, ref monitor, 0);
                HwndSource.FromHwnd(Handle).AddHook(Power);
            };
            Closed += (s, e) => { SystemEvents.SessionSwitch -= change; if (powerNews != IntPtr.Zero) UnregisterPowerSettingNotification(powerNews); };
        }

        IntPtr Power(IntPtr window, int message, IntPtr w, IntPtr l, ref bool handled)
        {
            // 16 bytes name, 4 bytes length, then the state: 0 = off
            if (message == 0x218 && w.ToInt64() == 0x8013 && l != IntPtr.Zero && Marshal.ReadInt32(l) == 0x6fe69556) screenOff = Marshal.ReadInt32(l, 20) == 0;
            return IntPtr.Zero;
        }

        void FollowEco(double t)
        {
            if (t - seenAt < (unseen ? 0.2 : 1)) return;
            seenAt = t;
            bool before = unseen;
            unseen = !demo && !ringing && closingAt < 0 && t - bootAt > Oel.IntroLength && !IsMouseOver && !moving && !remote.Connected
                && (locked || screenOff || !IsVisible || WindowState == WindowState.Minimized || Covered());
            if (before && !unseen) Hurry();
        }

        // For those who share the window: the picture never stands still, and the town, the phone code and personal notes stay hidden.
        void ToggleStream()
        {
            settings.Stream = !settings.Stream;
            settings.Save();
            Say(settings.Stream ? T("STREAMER VIEW ON|STREAMER-ANSICHT AN") : T("STREAMER VIEW OFF|STREAMER-ANSICHT AUS"));
        }

        // Looks at 15 spots of the radio. See-through windows do not count as a cover.
        bool Covered()
        {
            var mine = Handle;
            ScreenRect box;
            int away;
            if (mine == IntPtr.Zero || !GetWindowRect(mine, out box)) return false;
            if (DwmGetWindowAttribute(mine, 14, out away, 4) == 0 && away != 0) return true;       // another desktop
            if (OnTop || settings.Stream) return false;
            int w = box.Right - box.Left, h = box.Bottom - box.Top;
            for (int y = 1; y <= 3; y++)
                for (int x = 1; x <= 5; x++)
                {
                    var p = new ScreenPoint { X = box.Left + w * x / 6, Y = box.Top + h * y / 4 };
                    if (MonitorFromPoint(p, 0) == IntPtr.Zero) continue;                // beyond the edge of the screen
                    var top = GetAncestor(WindowFromPoint(p), 2);
                    if (top == IntPtr.Zero || top == mine || (WindowStyleOf(top, -20) & 0x80000) != 0) return false;
                }
            return true;
        }
    }
}
