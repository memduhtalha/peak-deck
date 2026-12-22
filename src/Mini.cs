// The mini mode (K): only the display in a slim frame, for a corner of the screen. It stays on top, remembers
// its own place and size, and catches at the edges. The keys appear when the mouse is over it.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Path_ = System.Windows.Shapes.Path;

namespace RetroDeck
{
    partial class Deck
    {
        const double MiniW = 898, MiniSlimH = 306, MiniKeysH = 392, MiniX = 55, MiniY = 46;      // see tools/mini.py
        const double RowY = 314;                                            // the row of keys below the display
        double MiniH { get { return settings.MiniKeys ? MiniKeysH : MiniSlimH; } }
        const double MiniUnit = 0.5;                                        // 100 % is half as large as on the radio
        readonly Canvas small = new Canvas { Width = MiniW, Height = MiniSlimH };
        readonly Canvas row = new Canvas { Width = MiniW, Height = MiniKeysH };
        Ellipse muteLamp, likeLamp;
        double likeLooked = -10;
        bool likeShown;
        readonly Canvas pill = new Canvas { Width = 430, Height = 76, Opacity = 0 };
        Image miniFace, miniGlass;
        Path_ miniPlay;
        Point pillMouse;
        double pillSeen = -10, pillLight;
        int screenPlace = -1;               // where the display lies among the parts of the large radio
        bool miniDrawnPlaying;

        Canvas Stage { get { return settings.Mini ? small : deck; } }
        double StageW { get { return settings.Mini ? MiniW : DeckW; } }
        double StageH { get { return settings.Mini ? MiniH : DeckH; } }
        double Grown { get { return (settings.Mini ? settings.MiniScale : settings.Scale) / 1000.0; } }
        double Factor { get { return Grown * (settings.Mini ? MiniUnit : 1); } }
        bool OnTop { get { return settings.Mini ? settings.MiniTop : settings.Top; } }

        static Geometry Sign(string path) { var g = Geometry.Parse(path); g.Freeze(); return g; }
        static readonly Geometry PlaySign = Sign("M-9,-13 L14,0 L-9,13 Z"), PauseSign = Sign("M-10,-12 H-3 V12 H-10 Z M3,-12 H10 V12 H3 Z");

        void BuildMini()
        {
            miniFace = Small(null, 0, 0); miniGlass = Small(null, 0, 0);
            Canvas.SetLeft(pill, MiniX + (ScreenW - pill.Width) / 2);
            Canvas.SetTop(pill, MiniY + ScreenH * 0.61 - pill.Height / 2);
            pill.Children.Add(new Rectangle { Width = pill.Width, Height = pill.Height, RadiusX = 38, RadiusY = 38, Fill = Solid("#E60A0C11"), Stroke = Solid("#50FFFFFF"), StrokeThickness = 2 });
            MiniKey(50, "Back (left arrow)|Zurück (Pfeil links)", Sign("M12,-11 L-5,0 L12,11 Z M-12,-11 H-7 V11 H-12 Z"), () => Skip("prev"));
            miniPlay = MiniKey(130, "Play / pause (space)|Play / Pause (Leertaste)", PlaySign, TogglePlay);
            MiniKey(210, "Next track (right arrow)|Nächster Titel (Pfeil rechts)", Sign("M-12,-11 L5,0 L-12,11 Z M7,-11 H12 V11 H7 Z"), () => Skip("next"));
            pill.Children.Add(new Rectangle { Width = 2, Height = 36, Fill = Solid("#40FFFFFF"), IsHitTestVisible = false });
            Canvas.SetLeft(pill.Children[pill.Children.Count - 1], 260); Canvas.SetTop(pill.Children[pill.Children.Count - 1], 20);
            MiniKey(310, "Back to the large radio (K or double-click)|Zurück zum großen Radio (K oder Doppelklick)", Sign("M-14,-11 H14 V11 H-14 Z M-10,-7 V7 H10 V-7 Z M-6,-3 H6 V3 H-6 Z"), ToggleMini);
            MiniKey(380, "Power off|Ausschalten", Sign("M-10,-8 L-8,-10 L0,-2 L8,-10 L10,-8 L2,0 L10,8 L8,10 L0,2 L-8,10 L-10,8 L-2,0 Z"), PowerOff);
            pill.IsHitTestVisible = false;
            small.Children.Add(pill);

            // the row below the display: the pictures of the keys are in the frame, here they are only felt
            RowKey("Source (S)|Quelle (S)", 104, 20, false, SwitchSource);
            RowKey("Back (left arrow)|Zurück (Pfeil links)", 214, 21, true, () => Skip("prev"));
            RowKey("Play / pause (space)|Play / Pause (Leertaste)", 292, 27, true, TogglePlay);
            RowKey("Next track (right arrow)|Nächster Titel (Pfeil rechts)", 370, 21, true, () => Skip("next"));
            RowKey("Mute (M)|Stumm (M)", 470, 20, false, ToggleMute);
            RowKey("Remember this song|Diesen Song merken", 556, 21, true, () => { ToggleLike(); likeLooked = -10; });
            RowKey("Slim: only the display (double-click)|Schlank: nur das Display (Doppelklick)", 640, 20, false, ToggleMiniKeys);
            RowKey("Back to the large radio (K)|Zurück zum großen Radio (K)", 742, 20, false, ToggleMini);
            RowKey("Power off|Ausschalten", 836, 16, true, PowerOff);
            muteLamp = Lamp(470); likeLamp = Lamp(556);
            small.Children.Add(row);

            MouseMove += (s, e) => { var p = e.GetPosition(this); if (settings.Mini && p != pillMouse) { pillMouse = p; pillSeen = clock.Elapsed.TotalSeconds; } };
            MouseLeave += (s, e) => pillSeen = -10;
            PreviewMouseWheel += (s, e) => { if (Keyboard.Modifiers == ModifierKeys.Control) { SetScale(Grown + (e.Delta > 0 ? 0.05 : -0.05), true); e.Handled = true; } };
            // a double click: the large radio becomes small, the small one changes its form
            MouseLeftButtonDown += (s, e) => { if (!e.Handled && e.ClickCount == 2) { e.Handled = true; if (settings.Mini) ToggleMiniKeys(); else ToggleMini(); } };
        }

        Image Small(ImageSource source, double x, double y)
        {
            var picture = new Image { Source = source, Stretch = Stretch.Fill, IsHitTestVisible = false };
            RenderOptions.SetBitmapScalingMode(picture, BitmapScalingMode.HighQuality);
            Canvas.SetLeft(picture, x); Canvas.SetTop(picture, y);
            small.Children.Add(picture);
            return picture;
        }

        Path_ MiniKey(double x, string tip, Geometry sign, Action action)
        {
            var look = new Path_ { Data = sign, Fill = Solid("#E8EDF4"), IsHitTestVisible = false };
            Canvas.SetLeft(look, x); Canvas.SetTop(look, 38);
            var face = new Ellipse { Width = 68, Height = 68, Fill = Brushes.Transparent, Cursor = Cursors.Hand };
            Canvas.SetLeft(face, x - 34); Canvas.SetTop(face, 4);
            bool down = false;
            Tip(face, tip);
            face.MouseEnter += (s, e) => { look.Fill = light; face.Fill = Solid("#28FFFFFF"); };
            face.MouseLeave += (s, e) => { down = false; look.Fill = Solid("#E8EDF4"); face.Fill = Brushes.Transparent; };
            face.MouseLeftButtonDown += (s, e) => { down = true; Clicks.Down(); face.Fill = Solid("#50FFFFFF"); e.Handled = true; };
            face.MouseLeftButtonUp += (s, e) => { e.Handled = true; if (!down) return; down = false; Clicks.Up(); face.Fill = Solid("#28FFFFFF"); action(); };
            pill.Children.Add(face); pill.Children.Add(look);
            return look;
        }

        void RowKey(string tip, double cx, double half, bool round, Action action)
        {
            double w = round ? half * 2 : half * 4.4 + 2;
            var face = new Rectangle { Width = w, Height = half * 2, RadiusX = half, RadiusY = half, Fill = Brushes.Transparent, Cursor = Cursors.Hand };
            Canvas.SetLeft(face, cx - w / 2); Canvas.SetTop(face, RowY - half);
            bool down = false;
            Tip(face, tip);
            face.MouseEnter += (s, e) => face.Fill = Solid("#22FFFFFF");
            face.MouseLeave += (s, e) => { down = false; face.Fill = Brushes.Transparent; };
            face.MouseLeftButtonDown += (s, e) => { down = true; Clicks.Down(); face.Fill = Solid("#40000000"); e.Handled = true; };
            face.MouseLeftButtonUp += (s, e) => { e.Handled = true; if (!down) return; down = false; Clicks.Up(); face.Fill = Solid("#22FFFFFF"); action(); };
            row.Children.Add(face);
        }

        // a small light above a key: muted, remembered
        Ellipse Lamp(double cx)
        {
            var lamp = new Ellipse { Width = 7, Height = 7, Fill = light, Opacity = 0, IsHitTestVisible = false };
            Canvas.SetLeft(lamp, cx - 3.5); Canvas.SetTop(lamp, RowY - 33);
            row.Children.Add(lamp);
            return lamp;
        }

        // The other form of the small radio: with the row of keys, or only the display.
        void ToggleMiniKeys()
        {
            if (!settings.Mini || closingAt >= 0 || WindowState != WindowState.Normal) return;
            ScreenRect before;
            bool known = GetWindowRect(Handle, out before);
            settings.MiniKeys = !settings.MiniKeys;
            pillSeen = -10; pillLight = 0; pill.Opacity = 0; pill.IsHitTestVisible = false;
            Dress();
            SetScale(Grown, false);
            Sharpen();
            if (known) KeepDocked(before);
            settings.Save();
            Say(settings.MiniKeys ? T("WITH KEYS|MIT TASTEN") : T("SLIM|SCHLANK"));
        }

        // The keys come with the mouse and go when it rests. Lists and settings need the whole display.
        void FollowPill(double t, double dt, bool playing, bool silent)
        {
            if (!settings.Mini) return;
            if (settings.MiniKeys)
            {
                muteLamp.Opacity = silent ? 0.95 : 0;
                if (t - likeLooked > 0.5) { likeLooked = t; var song = SongNow(); likeShown = song != null && Likes.Any(l => l.Is(song.Artist, song.Title)); }
                likeLamp.Opacity = likeShown ? 0.95 : 0;
                if (pill.Opacity != 0) { pill.Opacity = 0; pill.IsHitTestVisible = false; }
                return;
            }
            bool wanted = t - pillSeen < 1.8 && !ringing && (settings.View == View.Info || settings.View == View.Movie || settings.View == View.Clock);
            pillLight = wanted ? Math.Min(1, pillLight + dt / 0.12) : Math.Max(0, pillLight - dt / 0.25);
            if (pill.Opacity != pillLight) { pill.Opacity = pillLight; pill.IsHitTestVisible = pillLight > 0.5; }
            if (playing != miniDrawnPlaying) { miniDrawnPlaying = playing; miniPlay.Data = playing ? PauseSign : PlaySign; }
        }

        // The display moves into the other frame.
        void Dress()
        {
            if (screenPlace < 0) screenPlace = deck.Children.IndexOf(screenPicture);
            var from = settings.Mini ? deck : small;
            if (from.Children.Contains(screenPicture))
            {
                from.Children.Remove(screenPicture); from.Children.Remove(glow);
                int at = settings.Mini ? 1 : screenPlace;
                Stage.Children.Insert(at, screenPicture); Stage.Children.Insert(at + 1, glow);
                foreach (var part in new UIElement[] { screenPicture, glow }) { Canvas.SetLeft(part, settings.Mini ? MiniX : form.Screen.X); Canvas.SetTop(part, settings.Mini ? MiniY : form.Screen.Y); }
            }
            small.Height = MiniH;
            row.Visibility = settings.Mini && settings.MiniKeys ? Visibility.Visible : Visibility.Collapsed;
            ((Viewbox)Content).Child = Stage;
            Topmost = OnTop;
        }

        void ToggleMini()
        {
            if (closingAt >= 0 || WindowState != WindowState.Normal) return;
            NotePlace();
            settings.Mini = !settings.Mini;
            knobHeld = resizing = false;
            foreach (var key in keys) key.Pressed = key.Hover = false;
            pillSeen = -10; pillLight = 0; pill.Opacity = 0; pill.IsHitTestVisible = false;
            Stage.Opacity = 0; shownAt = -1; seenBefore = -1;       // it comes up like when it is switched on
            Dress();
            SetScale(Grown, false);
            Sharpen();
            UpdateLayout();
            Place();
            StayOnTop();
            settings.Save();
            Say(settings.Mini ? T("MINI  (K = LARGE)|MINI  (K = GROSS)") : T("LARGE|GROSS"));
        }

        // ---------- where it stands ----------
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct Monitor { public int Size; public ScreenRect All, Work; public uint Flags; }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr monitor, ref Monitor info);

        static ScreenRect WorkArea(int x, int y)
        {
            var info = new Monitor { Size = System.Runtime.InteropServices.Marshal.SizeOf(typeof(Monitor)) };
            GetMonitorInfo(MonitorFromPoint(new ScreenPoint { X = x, Y = y }, 2), ref info);
            return info.Work;
        }

        IntPtr Handle { get { return new System.Windows.Interop.WindowInteropHelper(this).Handle; } }

        void NotePlace()
        {
            ScreenRect box;
            if (WindowState != WindowState.Normal || !GetWindowRect(Handle, out box)) return;
            if (settings.Mini) { settings.MiniX = box.Left; settings.MiniY = box.Top; } else { settings.X = box.Left; settings.Y = box.Top; }
        }

        // Back to its own place; the mini radio starts in the lower right corner and never hangs over an edge.
        void Place()
        {
            ScreenRect box;
            if (!GetWindowRect(Handle, out box)) return;
            int w = box.Right - box.Left, h = box.Bottom - box.Top, x = settings.Mini ? settings.MiniX : settings.X, y = settings.Mini ? settings.MiniY : settings.Y;
            bool known = x != int.MinValue && y != int.MinValue && MonitorFromPoint(new ScreenPoint { X = x + w / 2, Y = y + h / 2 }, 0) != IntPtr.Zero;
            var work = known ? WorkArea(x + w / 2, y + h / 2) : WorkArea(box.Left + w / 2, box.Top + h / 2);
            if (!known && settings.Mini) { x = work.Right - w; y = work.Bottom - h; }
            else if (!known) { x = (work.Left + work.Right - w) / 2; y = (work.Top + work.Bottom - h) / 2; }
            if (settings.Mini) { x = Math.Max(work.Left, Math.Min(work.Right - w, x)); y = Math.Max(work.Top, Math.Min(work.Bottom - h, y)); }
            SetWindowPos(Handle, IntPtr.Zero, x, y, 0, 0, 0x0015);
        }

        // On a monitor with another scaling the radio gets new pictures, made for its dots.
        void NewDpi()
        {
            SharpenSoon();
            if (settings.Mini && !moving && !demo) Dispatcher.BeginInvoke(new Action(() => { if (settings.Mini && !moving) { NotePlace(); Place(); } }), System.Windows.Threading.DispatcherPriority.Background);
        }

        // A new size: the side that touches the edge of the screen stays there.
        void KeepDocked(ScreenRect before)
        {
            ScreenRect box;
            UpdateLayout();
            if (!GetWindowRect(Handle, out box)) return;
            var work = WorkArea((before.Left + before.Right) / 2, (before.Top + before.Bottom) / 2);
            int w = box.Right - box.Left, h = box.Bottom - box.Top;
            int x = Math.Abs(before.Right - work.Right) < 4 ? work.Right - w : before.Left, y = Math.Abs(before.Bottom - work.Bottom) < 4 ? work.Bottom - h : before.Top;
            SetWindowPos(Handle, IntPtr.Zero, Math.Max(work.Left, Math.Min(work.Right - w, x)), Math.Max(work.Top, Math.Min(work.Bottom - h, y)), 0, 0, 0x0015);
        }

        // While it is dragged, the mini radio catches at the edges of the screen.
        static void Catch(ref int x, ref int y, int w, int h)
        {
            const int reach = 18;
            var work = WorkArea(x + w / 2, y + h / 2);
            if (Math.Abs(x - work.Left) < reach) x = work.Left; else if (Math.Abs(x + w - work.Right) < reach) x = work.Right - w;
            if (Math.Abs(y - work.Top) < reach) y = work.Top; else if (Math.Abs(y + h - work.Bottom) < reach) y = work.Bottom - h;
        }
    }
}
