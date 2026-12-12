// The head unit: faceplate, knob, buttons, menu, settings and the 60 fps loop.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Path = System.IO.Path;

namespace RetroDeck
{
    class Settings
    {
        public int Color, Size = 1, Clip, ClipFps = 16, Fps, Intro, Outro, Style;
        public int X = int.MinValue, Y = int.MinValue;       // where the window was, in screen pixels
        public bool Smooth = true, OwnColors = true, KnobPlayer = true, AllSound, Update = true;
        public Scene Scene = Scene.Spectrum;
        public View View = View.Info;
        public bool Auto, Top, Glow = true;
        public int Titles;          // 0 = briefly after a new song, 1 = always, 2 = never

        static string File
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.ini"); }
        }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                foreach (var line in System.IO.File.ReadAllLines(File))
                {
                    var p = line.Split('=');
                    if (p.Length != 2) continue;
                    int v;
                    if (!int.TryParse(p[1], out v)) continue;
                    if (p[0] == "color") s.Color = v;
                    if (p[0] == "size") s.Size = v;
                    if (p[0] == "scene") s.Scene = (Scene)(Math.Abs(v) % 8);
                    if (p[0] == "view") s.View = (View)(Math.Abs(v) % 3);
                    if (p[0] == "auto") s.Auto = v != 0;
                    if (p[0] == "top") s.Top = v != 0;
                    if (p[0] == "glow") s.Glow = v != 0;
                    if (p[0] == "titles") s.Titles = Math.Max(0, Math.Min(2, v));
                    if (p[0] == "fps") s.Fps = v;
                    if (p[0] == "style") s.Style = Math.Max(0, v);
                    if (p[0] == "intro") s.Intro = Math.Max(0, Math.Min(Oel.IntroNames.Length, v));
                    if (p[0] == "outro") s.Outro = Math.Max(0, Math.Min(Oel.OutroNames.Length, v));
                    if (p[0] == "clip") s.Clip = v;
                    if (p[0] == "clipfps") s.ClipFps = Math.Max(4, Math.Min(30, v));
                    if (p[0] == "smooth") s.Smooth = v != 0;
                    if (p[0] == "owncolors") s.OwnColors = v != 0;
                    if (p[0] == "knobplayer") s.KnobPlayer = v != 0;
                    if (p[0] == "allsound") s.AllSound = v != 0;
                    if (p[0] == "update") s.Update = v != 0;
                    if (p[0] == "x") s.X = v;
                    if (p[0] == "y") s.Y = v;
                }
            }
            catch (IOException) { }
            return s;
        }

        public void Save()
        {
            try
            {
                System.IO.File.WriteAllLines(File, new[] {
                    "color=" + Color, "size=" + Size, "scene=" + (int)Scene, "view=" + (View == View.List || View == View.Library ? 0 : (int)View),
                    "auto=" + (Auto ? 1 : 0), "top=" + (Top ? 1 : 0), "glow=" + (Glow ? 1 : 0), "titles=" + Titles, "clip=" + Clip, "clipfps=" + ClipFps, "fps=" + Fps, "style=" + Style, "intro=" + Intro, "outro=" + Outro,
                    "smooth=" + (Smooth ? 1 : 0), "owncolors=" + (OwnColors ? 1 : 0), "knobplayer=" + (KnobPlayer ? 1 : 0), "allsound=" + (AllSound ? 1 : 0), "update=" + (Update ? 1 : 0), "x=" + X, "y=" + Y });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    class Deck : Window
    {
        static readonly string[] SceneNames = { "Spektrum", "VU-Meter", "Oszilloskop", "Highway", "Delfine", "Warp", "Cover", "Original-Clips" };
        static readonly double[] Sizes = { 0.75, 1.0, 1.25, 1.5 };

        const double DeckW = 1240, DeckH = 476;      // includes room for the shadow; see tools/faceplate.py

        readonly Settings settings = Settings.Load();
        readonly Oel oel = new Oel();
        readonly Analyzer analyzer = new Analyzer();
        readonly LoopbackCapture capture = new LoopbackCapture();
        readonly MediaWatcher media = new MediaWatcher();
        readonly SystemVolume volume = new SystemVolume();
        readonly WriteableBitmap bitmap = new WriteableBitmap(Oel.W * Oel.Cell, Oel.H * Oel.Cell, 96, 96, PixelFormats.Bgra32, null);
        readonly WriteableBitmap halo = new WriteableBitmap(Oel.W, Oel.H, 96, 96, PixelFormats.Pbgra32, null);
        readonly ClipLibrary clips = new ClipLibrary();
        readonly MusicQueue queue = new MusicQueue();
        readonly Library library = new Library();
        int selected, firstRow;
        double selectedSince, clearAsked = -10;
        View viewBeforeList = View.Info;
        readonly PlayerVolume player = new PlayerVolume();
        readonly Updater updater = new Updater(AppDomain.CurrentDomain.BaseDirectory, Updater.Embedded(), Updater.Repository);
        bool updating, restartWanted;
        string installed;
        string mutedApp;            // player silenced by us: give it its sound back when we leave
        double escapeAt = -10;
        ContextMenu openMenu;
        public bool RestartWanted { get { return restartWanted; } }
        int playerChanges;
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Canvas deck = new Canvas { Width = DeckW, Height = DeckH };
        readonly SolidColorBrush light = new SolidColorBrush();
        readonly DropShadowEffect knobGlow = new DropShadowEffect { ShadowDepth = 0, BlurRadius = 18 };
        System.Windows.Controls.Image glow;
        TextBlock fpsText;
        BitmapSource faceDown;
        RotateTransform knobTurn, gripTurn;

        double last, nextFrame, sceneSince, messageUntil, volumeChecked, trackSince, closingAt = -1;
        float level = 0.5f, bar = -1;
        bool muted, showFps, demo;
        long stepTicks, callbacks;
        int introStyle = 1, outroStyle = 1, restart, preview;
        double bootAt, previewAt = -1;
        static readonly Random dice = new Random();
        string message, trackKey = "";
        int frames;
        double fpsFrom;
        public int TotalFrames;
        public string Failure;

        static System.Windows.Media.Color Rgb(int r, int g, int b)
        {
            return System.Windows.Media.Color.FromRgb((byte)r, (byte)g, (byte)b);
        }

        static LinearGradientBrush Gradient(params string[] colors)
        {
            var b = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            for (int i = 0; i < colors.Length; i++)
                b.GradientStops.Add(new GradientStop((System.Windows.Media.Color)ColorConverter.ConvertFromString(colors[i]),
                    i / (double)(colors.Length - 1)));
            return b;
        }

        static SolidColorBrush Solid(string c)
        {
            return new SolidColorBrush((System.Windows.Media.Color)ColorConverter.ConvertFromString(c));
        }

        T Put<T>(T element, double x, double y) where T : UIElement
        {
            Canvas.SetLeft(element, x);
            Canvas.SetTop(element, y);
            deck.Children.Add(element);
            return element;
        }

        TextBlock Label(string text, double x, double y, double size, Brush color, double width, bool bold)
        {
            var t = new TextBlock {
                Text = text, FontSize = size, Foreground = color, Width = width, TextAlignment = TextAlignment.Center,
                FontFamily = new FontFamily("Bahnschrift, Segoe UI"), FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                IsHitTestVisible = false };
            return Put(t, x, y);
        }

        static BitmapSource Picture(string name)
        {
            using (var stream = typeof(Deck).Assembly.GetManifestResourceStream(name))
                return BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        }

        System.Windows.Controls.Image PutPicture(ImageSource source, double x, double y, double w, double h)
        {
            var picture = new System.Windows.Controls.Image { Source = source, Width = w, Height = h, Stretch = Stretch.Fill, IsHitTestVisible = false };
            RenderOptions.SetBitmapScalingMode(picture, BitmapScalingMode.HighQuality);
            return Put(picture, x, y);
        }

        // The keys are part of the faceplate picture. Pressing one shows the same spot of a second
        // picture with all keys down; the gap around a key lights up under the mouse.
        void Key_(string tip, double cx, double cy, double halfW, double halfH, bool lit, Action action)
        {
            double gap = halfH < 14 ? 1.6 : 3.2, w = halfW + gap, h = halfH + gap;
            var cutOut = new CroppedBitmap(faceDown, new Int32Rect((int)((cx - w - 2) * 2), (int)((cy - h - 2) * 2), (int)((w + 2) * 4), (int)((h + 2) * 4)));
            double x = (int)((cx - w - 2) * 2) / 2.0, y = (int)((cy - h - 2) * 2) / 2.0;
            var down = PutPicture(cutOut, x, y, cutOut.PixelWidth / 2.0, cutOut.PixelHeight / 2.0);
            down.Clip = new RectangleGeometry(new Rect(cx - w - x, cy - h - y, w * 2, h * 2), h, h);
            down.Visibility = Visibility.Hidden;
            double line = halfH < 14 ? 1.4 : 2.2;
            var shine = Put(new Rectangle { Width = w * 2 - 1, Height = h * 2 - 1, RadiusX = h, RadiusY = h, Stroke = light, StrokeThickness = line,
                Opacity = lit ? 0.85 : 0, IsHitTestVisible = false }, cx - w + 0.5, cy - h + 0.5);
            var face = Put(new Rectangle { Width = w * 2, Height = h * 2, RadiusX = h, RadiusY = h, Fill = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = tip }, cx - w, cy - h);
            face.MouseEnter += (s, e) => shine.Opacity = 1;
            face.MouseLeave += (s, e) => { shine.Opacity = lit ? 0.85 : 0; down.Visibility = Visibility.Hidden; };
            face.MouseLeftButtonDown += (s, e) => { down.Visibility = Visibility.Visible; e.Handled = true; };
            face.MouseLeftButtonUp += (s, e) => { if (down.Visibility == Visibility.Visible) { down.Visibility = Visibility.Hidden; action(); } e.Handled = true; };
        }

        Ellipse Circle(double cx, double cy, double r, Brush fill)
        {
            return Put(new Ellipse { Width = r * 2, Height = r * 2, Fill = fill }, cx - r, cy - r);
        }

        void BuildFaceplate()
        {
            PutPicture(Picture("face.png"), 0, 0, DeckW, DeckH);
            faceDown = Picture("face-down.png");
            fpsText = Label("", 900, 62, 11, Solid("#8C919C"), 140, false);

            glow = new System.Windows.Controls.Image { Source = halo, Width = 768, Height = 192, Opacity = 0.6,
                Effect = new BlurEffect { Radius = 11, RenderingBias = RenderingBias.Performance }, IsHitTestVisible = false };
            var screen = new System.Windows.Controls.Image { Source = bitmap, Width = 768, Height = 192 };
            RenderOptions.SetBitmapScalingMode(screen, BitmapScalingMode.HighQuality);
            Put(screen, 306, 82);
            // in the list: one click plays the entry
            screen.MouseLeftButtonDown += (s, e) => {
                // a click on the progress bar jumps to that spot in the song
                var pos = e.GetPosition(screen);
                var playing = media.Current;
                if (settings.View == View.Info && playing != null && playing.Length > 0 && pos.Y / 3 >= 53 && oel.BarTo > oel.BarFrom)
                {
                    double fraction = Math.Max(0, Math.Min(1, (pos.X / 3 - oel.BarFrom) / (oel.BarTo - oel.BarFrom)));
                    media.Send("seekto:" + (fraction * playing.Length).ToString("0.0", CultureInfo.InvariantCulture));
                    Say("SPULEN");
                    e.Handled = true;
                    return;
                }
                if (!InList()) return;
                e.Handled = true;
                int row = ((int)(e.GetPosition(screen).Y / 3) - Oel.ListTop) / Oel.ListRow;
                if (row < 0 || row > 3 || firstRow + row >= ActiveList().Entries.Count) return;
                Select(firstRow + row - selected);
                if (InLib()) PlayLib(Keyboard.Modifiers == ModifierKeys.Shift); else PlaySelected();
            };
            screen.MouseWheel += (s, e) => {
                if (!InList()) return;
                Select(e.Delta > 0 ? -1 : 1);
                e.Handled = true;
            };
            // the glow lies on top so it bleeds into the gaps like a real panel
            Put(glow, 306, 82);
            PutPicture(Picture("glass.png"), 0, 0, DeckW, DeckH);

            BuildKnob(166, 184);
            Key_("Quelle wechseln (S)", 102, 312, 22, 22, false, () => { media.Send("source"); Say("SOURCE"); });
            Key_("Stumm (M)", 148, 349, 22, 22, false, ToggleMute);
            Key_("Animationen automatisch wechseln (A)", 203, 367, 22, 22, false, ToggleAuto);
            Key_("Warteliste von Apple Music oder Spotify (L)", 259, 358, 22, 22, false, ToggleList);

            Key_("Lauter", 1151, 119, 21, 21, false, () => Turn(0.04f));
            Key_("Leiser", 1154, 171, 21, 21, false, () => Turn(-0.04f));
            Key_("Ansicht: Info / Film / Uhr (D)", 1155, 223, 21, 21, false, NextView);
            Key_("Farbe (C)", 1154, 275, 21, 21, false, () => SetColor((settings.Color + 1) % Oel.Themes.Length, true));
            Key_("Alle Einstellungen (Rechtsklick)", 1151, 327, 21, 21, false, OpenMenu);

            Key_("Zurück: Anfang des Titels, ein zweites Mal voriger Titel (Pfeil links). Umschalt+Pfeil spult 10 s", 339, 367, 34, 19, false, () => Skip("prev"));
            Key_("Play / Pause (Leertaste)", 418, 367, 33, 33, true, TogglePlay);
            Key_("Nächster Titel (Pfeil rechts)", 497, 367, 34, 19, false, () => Skip("next"));
            for (int i = 0; i < 8; i++)
            {
                int n = i;
                Key_(SceneNames[i] + " (Taste " + (i + 1) + ", Stil wechseln: V)", 586 + i * 66, 363, 25, 25, false, () => PickScene((Scene)n));
            }

            Key_("Minimieren", 1101, 57, 9, 9, false, () => WindowState = WindowState.Minimized);
            Key_("Ausschalten (Esc)", 1131, 71, 9, 9, false, PowerOff);
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetCursorPos(out ScreenPoint point);
        struct ScreenPoint { public int X, Y; }
        bool knobHeld;
        int knobFrom;

        static bool ButtonDown()
        {
            int primary = GetSystemMetrics(23) != 0 ? 2 : 1;     // left-handed mice swap the buttons
            return (GetAsyncKeyState(primary) & 0x8000) != 0;
        }

        [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmFlush();
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window, out ScreenRect rect);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int cx, int cy, uint flags);
        struct ScreenRect { public int Left, Top, Right, Bottom; }
        volatile bool moving;        // while the window is dragged, the display draws less so the move stays smooth

        // WPF itself only ticks about 60-90 times per second. This thread follows the screen
        // (DwmFlush returns once per refresh) and asks the interface thread for a frame.
        volatile bool beating = true, beatPending;
        int skipped;

        void StartBeat()
        {
            var thread = new Thread(() => {
                var sync = Dispatcher;
                while (beating)
                {
                    DwmFlush();
                    if (beatPending) continue;
                    if (moving && (++skipped % 3) != 0) continue;
                    beatPending = true;
                    try { sync.BeginInvoke(new Action(() => { beatPending = false; if (beating) OnRender(null, EventArgs.Empty); }), System.Windows.Threading.DispatcherPriority.Render); }
                    catch (Exception) { return; }
                }
            });
            thread.IsBackground = true;
            thread.Start();
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(ScreenPoint point, uint flags);

        // Open where the radio was last; if that screen is gone, in the middle.
        void RememberPosition()
        {
            var probe = new ScreenPoint { X = settings.X + 300, Y = settings.Y + 60 };
            if (settings.X != int.MinValue && settings.Y != int.MinValue && MonitorFromPoint(probe, 0) != IntPtr.Zero)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                SourceInitialized += (s, e) => SetWindowPos(new System.Windows.Interop.WindowInteropHelper(this).Handle, IntPtr.Zero, settings.X, settings.Y, 0, 0, 0x0015);
            }
            Closing += (s, e) => {
                ScreenRect box;
                if (WindowState == WindowState.Normal && GetWindowRect(new System.Windows.Interop.WindowInteropHelper(this).Handle, out box)) { settings.X = box.Left; settings.Y = box.Top; }
            };
        }

        void BeginMove()
        {
            if (moving) return;
            var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            ScreenPoint start;
            ScreenRect box;
            if (!GetCursorPos(out start) || !GetWindowRect(handle, out box)) return;
            int dx = start.X - box.Left, dy = start.Y - box.Top;
            moving = true;
            var thread = new Thread(() => {
                int lastX = box.Left, lastY = box.Top;
                while (ButtonDown())
                {
                    ScreenPoint p;
                    if (GetCursorPos(out p) && (p.X - dx != lastX || p.Y - dy != lastY))
                    {
                        lastX = p.X - dx; lastY = p.Y - dy;
                        SetWindowPos(handle, IntPtr.Zero, lastX, lastY, 0, 0, 0x4000 | 0x0010 | 0x0004 | 0x0001);   // async, no size/z/focus
                    }
                    DwmFlush();
                }
                moving = false;
            });
            thread.IsBackground = true;
            thread.Start();
        }

        void BuildKnob(double cx, double cy)
        {
            // the ribs and the mark turn, the reflections stay where the light is
            var grip = PutPicture(Picture("grip.png"), cx - 100, cy - 100, 200, 200);
            gripTurn = new RotateTransform(0, 100, 100);
            grip.RenderTransform = gripTurn;
            var ring = Circle(cx, cy, 70, null);
            ring.Stroke = light;
            ring.StrokeThickness = 3;
            ring.Effect = knobGlow;
            ring.IsHitTestVisible = false;
            var mark = Put(new Ellipse { Width = 9, Height = 9, Fill = light, Stroke = Solid("#303238"), StrokeThickness = 1 }, cx - 4.5, cy - 51);
            knobTurn = new RotateTransform(0, 4.5, 51);
            mark.RenderTransform = knobTurn;
            var hand = Circle(cx, cy, 96, Brushes.Transparent);

            // drag up/down to change the volume; the mouse wheel works everywhere
            hand.Cursor = Cursors.SizeNS;
            hand.MouseLeftButtonDown += (s, e) => {
                ScreenPoint p;
                GetCursorPos(out p);
                knobFrom = p.Y;
                knobHeld = true;
                if (UsePlayer) player.Prepare(media.Current.AppId);     // wake the player before the first step
                e.Handled = true;
            };
        }

        // The music app can take the mouse away while we drag, so do not rely on mouse events:
        // follow the pointer once per frame for as long as the button is held.
        void FollowKnob()
        {
            if (!knobHeld) return;
            if (!ButtonDown()) { knobHeld = false; return; }
            ScreenPoint p;
            if (!GetCursorPos(out p) || Math.Abs(knobFrom - p.Y) < 3) return;
            Turn((knobFrom - p.Y) / 220f);
            knobFrom = p.Y;
        }

        public Deck(bool demoMode)
        {
            demo = demoMode;
            introStyle = settings.Intro > 0 ? settings.Intro : dice.Next(1, Oel.IntroNames.Length + 1);
            Title = "PEAK";
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanMinimize;
            SizeToContent = SizeToContent.WidthAndHeight;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            AllowsTransparency = true;                  // the window has the shape of the radio
            Background = Brushes.Transparent;
            BuildFaceplate();
            clips.Open(settings.Clip);
            Content = new Viewbox { Child = deck };
            SetColor(settings.Color, false);
            SetSize(settings.Size);
            Topmost = settings.Top;
            glow.Visibility = settings.Glow ? Visibility.Visible : Visibility.Hidden;
            oel.ClearGaps();

            // Move the window ourselves, on its own thread that follows the screen refresh
            // (DwmFlush), so it is smooth even at 180 Hz and while the display is busy drawing.
            MouseLeftButtonDown += (s, e) => { if (!e.Handled) BeginMove(); };
            MouseRightButtonUp += (s, e) => OpenMenu();
            MouseWheel += (s, e) => Turn(e.Delta > 0 ? 0.02f : -0.02f);
            KeyDown += OnKey;
            TextInput += OnText;
            Closed += (s, e) => {
                beating = false; capture.Stop(); queue.Stop(); library.Stop(); player.PutBack();
                Unmute();
                if (!demo) settings.Save();
            };
            if (!demo) RememberPosition();

            if (!demo)
            {
                capture.Start();
                queue.Start();
                library.Start();
                player.Start();
                media.Start();
                ReadVolume();
                StartBeat();
                updater.CleanUp();
                if (settings.Update) CheckForUpdate(false);
            }
        }

        public string Status()
        {
            return string.Format("audio samples: {0}; loudest: {5:0.000}; listening to: {6}; audio error: {1}; media error: {2}; song found: {3}; volume read: {4}; callbacks: {7}; draw ms per frame: {8:0.00}",
                capture.Samples, capture.Error ?? "none", media.Error ?? "none", media.Current != null, level >= 0,
                capture.Loudest, media.Current == null ? "-" : media.Current.Source, callbacks,
                TotalFrames == 0 ? 0 : stepTicks * 1000.0 / Stopwatch.Frequency / TotalFrames);
        }

        // ---------- actions ----------
        void Say(string text, float barValue = -1)
        {
            message = text;
            bar = barValue;
            messageUntil = clock.Elapsed.TotalSeconds + 1.4;
        }

        // In the background. By itself it only speaks up when there is something new.
        void CheckForUpdate(bool asked)
        {
            if (!updater.Configured) { if (asked) Notice("KEINE UPDATE-QUELLE"); return; }
            if (updating || installed != null) return;
            updating = true;
            if (asked) Notice("SUCHE UPDATE ...");
            var worker = new Thread(() =>
            {
                string tag = null;
                try
                {
                    tag = updater.NewerTag();
                    if (tag == null) { if (asked) Tell("PEAK IST AKTUELL"); }
                    else if (updater.IsCheckout) Tell(tag + " DA: GIT PULL");
                    else
                    {
                        Tell("LADE " + tag + " ...");
                        updater.Install(tag);
                        Dispatcher.BeginInvoke(new Action(() => { installed = tag; Notice(tag + " INSTALLIERT"); }));
                    }
                }
                catch (Exception ex)
                {
                    // no network is normal; a failed installation is worth a word
                    if (asked || tag != null) Tell("UPDATE-FEHLER");
                    Debug.WriteLine(ex);
                }
                Dispatcher.BeginInvoke(new Action(() => updating = false));
            });
            worker.IsBackground = true;
            worker.Start();
        }

        void Notice(string text)
        {
            Say(text);
            messageUntil += 2;
        }

        void Tell(string text) { Dispatcher.BeginInvoke(new Action(() => Notice(text))); }

        void ReadVolume()
        {
            float v = volume.Read(out muted);
            if (v >= 0) level = v;
            ShowKnob();
        }

        float turnShown;
        double turnUntil;
        bool Turning { get { return clock.Elapsed.TotalSeconds < turnUntil; } }

        bool UsePlayer { get { return settings.KnobPlayer && media.Current != null; } }

        void ShowKnob()
        {
            float shown = UsePlayer && player.Level >= 0 ? player.Level : level;
            // while the knob is being turned, show our own value: the player answers late
            if (Turning) shown = turnShown;
            knobTurn.Angle = gripTurn.Angle = -135 + 270 * shown;
        }

        // The knob turns the music app's own volume; without a player it turns Windows.
        void Turn(float change)
        {
            var track = media.Current;
            if (settings.KnobPlayer && track != null)
            {
                if (change > 0) Unmute();
                // show the new value at once; the player catches up in the background
                float from = Turning ? turnShown : (player.Level >= 0 ? player.Level : level);
                turnShown = Math.Max(0, Math.Min(1, from + change));
                turnUntil = clock.Elapsed.TotalSeconds + 1.0;
                knobTurn.Angle = gripTurn.Angle = -135 + 270 * turnShown;
                Say(track.Source + "  " + (int)Math.Round(turnShown * 100), turnShown);
                player.Add(track.AppId, change);
                return;
            }
            TurnWindows(change);
        }

        void TurnWindows(float change)
        {
            ReadVolume();
            level = Math.Max(0, Math.Min(1, level + change));
            volume.Set(level);
            if (muted && change > 0) { muted = false; volume.SetMute(false); }
            knobTurn.Angle = gripTurn.Angle = -135 + 270 * level;
            Say("WINDOWS  " + (int)Math.Round(level * 100), level);
        }

        void Unmute()
        {
            bool now;
            if (mutedApp != null) PlayerVolume.Mute(mutedApp, false, false, out now);
            mutedApp = null;
        }

        // MUTE silences the music, not the whole PC; only without a player it is Windows.
        void ToggleMute()
        {
            var track = media.Current;
            if (settings.KnobPlayer && track != null)
            {
                bool now;
                if (!PlayerVolume.Mute(track.AppId, true, false, out now)) { Say(track.Source + " NICHT ERREICHBAR"); return; }
                mutedApp = now ? track.AppId : null;
                Say(now ? "MUTE ON" : "MUTE OFF");
                return;
            }
            ReadVolume();
            muted = !muted;
            volume.SetMute(muted);
            Say(muted ? "MUTE ON" : "MUTE OFF");
        }

        void ShowClip(int index)
        {
            clips.Scan();
            clips.Open(index);
            settings.Clip = clips.Index;
            settings.Scene = Scene.Clips;
            settings.View = View.Movie;
            sceneSince = clock.Elapsed.TotalSeconds;
            oel.Wipe();
            Say(clips.CurrentName);
        }

        // ---------- search in the queue ----------
        bool searching;
        string search = "";
        List<int> map;          // position in the filtered list -> position in the real queue

        // The queue as shown: filtered by the search text, if there is one.
        QueueState Shown()
        {
            var all = queue.Current;
            if (search.Length == 0) { map = null; return all; }
            var result = new QueueState { Spotify = all.Spotify, Own = all.Own, Status = "KEINE TREFFER" };
            map = new List<int>();
            string[] words = search.ToLowerInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < all.Entries.Count; i++)
            {
                string hay = (all.Entries[i].Title + " " + all.Entries[i].Artist).ToLowerInvariant();
                if (words.All(w => hay.Contains(w))) { result.Entries.Add(all.Entries[i]); map.Add(i); }
            }
            return result;
        }

        void StartSearch()
        {
            if (InLib()) { search = ""; searching = true; Say("SUCHE"); return; }
            if (settings.View != View.List) ToggleLibrary();
            search = "";
            searching = true;
            Say("SUCHE");
        }

        void SearchChanged()
        {
            selected = firstRow = 0;
            selectedSince = clock.Elapsed.TotalSeconds;
        }

        // returns true when the key was taken by the search box
        bool SearchKey(KeyEventArgs e)
        {
            if (!searching) return false;
            if (e.Key == Key.Escape) { searching = false; search = ""; if (InLib()) library.Search(null); SearchChanged(); }
            else if (e.Key == Key.Enter && InLib()) { searching = false; library.Search(search); SearchChanged(); }
            else if (e.Key == Key.Enter) { if (Shown().Entries.Count > 0) PlaySelected(); else searching = false; }
            else if (e.Key == Key.Back) { if (search.Length > 0) { search = search.Substring(0, search.Length - 1); SearchChanged(); } }
            else if (e.Key == Key.Up) Select(-1);
            else if (e.Key == Key.Down) Select(1);
            else if (e.Key == Key.Space) { search += " "; SearchChanged(); }
            else return false;          // a letter: leave it unhandled, or no text arrives in OnText
            return true;
        }

        void OnText(object sender, TextCompositionEventArgs e)
        {
            if (!searching) return;
            foreach (char c in e.Text)
                if (!char.IsControl(c) && search.Length < 40) search += c;
            SearchChanged();
            e.Handled = true;
        }

        void ToggleLibrary()
        {
            if (InLib()) { settings.View = viewBeforeList; searching = false; search = ""; library.Search(null); }
            else
            {
                if (settings.View != View.List) viewBeforeList = settings.View;
                settings.View = View.Library;
                searching = false; search = "";
                selected = firstRow = 0;
                selectedSince = clock.Elapsed.TotalSeconds;
            }
            oel.Wipe();
        }

        void ToggleList()
        {
            if (InList()) { settings.View = viewBeforeList; searching = false; search = ""; if (InLib()) library.Search(null); }
            else
            {
                viewBeforeList = settings.View;
                settings.View = View.List;
                selected = firstRow = 0;
                selectedSince = clock.Elapsed.TotalSeconds;
            }
            oel.Wipe();
        }

        void Seek(int seconds)
        {
            var t = media.Current;
            if (t == null || t.Length <= 0) { Say("KEIN SPULEN MOEGLICH"); return; }
            media.Send("seek:" + seconds);
            Say(seconds > 0 ? "+" + seconds + " S" : seconds + " S");
        }

        void Skip(string command)
        {
            var t = media.Current;
            media.Send(command);
            if (t == null) return;
            bool enabled = command == "next" ? t.NextEnabled : t.PrevEnabled || (t.Length > 0 && t.Now() > 3);
            if (!enabled) Say(command == "next" ? "KEIN NAECHSTER TITEL" : "KEIN VORIGER TITEL");
        }

        // Show play/pause at once; the player confirms a moment later.
        bool guessPlaying;
        double guessUntil;

        void TogglePlay()
        {
            var t = media.Current;
            media.Send("toggle");
            if (t == null) return;
            guessPlaying = !t.Playing;
            guessUntil = clock.Elapsed.TotalSeconds + 1.2;
            ApplyGuess(t);
        }

        void ApplyGuess(Track t)
        {
            if (t.Playing == guessPlaying) return;
            t.Position = t.Now();
            t.Stamp = Stopwatch.GetTimestamp();
            t.Playing = guessPlaying;
        }

        void Select(int step)
        {
            int count = ActiveList().Entries.Count;
            if (count == 0) return;
            selected = Math.Max(0, Math.Min(count - 1, selected + step));
            if (selected < firstRow) firstRow = selected;
            if (selected > firstRow + 3) firstRow = selected - 3;
            selectedSince = clock.Elapsed.TotalSeconds;
        }

        bool InLib() { return settings.View == View.Library; }
        bool InList() { return settings.View == View.List || settings.View == View.Library; }
        QueueState ActiveList() { return InLib() ? library.Current : Shown(); }

        // Starts the chosen entry of the search / recently-played list in the player.
        void PlayLib(bool shuffle)
        {
            var list = library.Current;
            if (selected >= list.Entries.Count) return;
            var entry = list.Entries[selected] as LibraryEntry;
            if (entry == null) return;
            library.Play(entry, shuffle);
            Say((shuffle ? "SHUFFLE " : "START ") + entry.Title.ToUpperInvariant());
        }

        void PlaySelected()
        {
            if (InLib()) { PlayLib(false); return; }
            var shown = Shown();
            if (selected >= shown.Entries.Count) return;
            int original = map != null ? map[selected] : selected;
            if (shown.Spotify) queue.Play(shown.Entries[selected]);
            else media.Send("jump:" + original);
            Say("SPRINGE ZU " + (original + 1));
            selected = firstRow = 0;
            searching = false; search = "";
        }

        // Emptying the queue cannot be undone, so Del has to be pressed twice.
        void ClearQueue()
        {
            if (settings.View != View.List || queue.Current.Entries.Count == 0) return;
            if (queue.Current.Spotify) { Say("NUR IN SPOTIFY"); return; }
            if (queue.Current.Own == 0) { Say("AUTOPLAY BLEIBT"); return; }
            double now = clock.Elapsed.TotalSeconds;
            if (now - clearAsked < 3) { clearAsked = -10; queue.Clear(); Say("LISTE GELEERT"); }
            else { clearAsked = now; Say("NOCHMAL ENTF = LEEREN"); }
        }

        void PickScene(Scene s)
        {
            // pressing CLIPS again goes to the next clip
            if (s == Scene.Clips)
            {
                ShowClip(settings.Scene == Scene.Clips && settings.View == View.Movie ? clips.Index + 1 : clips.Index);
                return;
            }
            bool meter = s == Scene.Spectrum || s == Scene.Meters || s == Scene.Scope;
            // pressing a preset a second time switches a meter to full screen
            if (!meter) settings.View = View.Movie;
            else if (settings.Scene == s && settings.View == View.Info) settings.View = View.Movie;
            else settings.View = View.Info;
            settings.Scene = s;
            sceneSince = clock.Elapsed.TotalSeconds;
            oel.Wipe();
            Say(SceneNames[(int)s].ToUpperInvariant());
        }

        static int StyleCount(Scene scene)
        {
            return scene == Scene.Spectrum ? Oel.SpectrumStyles.Length : scene == Scene.Scope ? Oel.ScopeStyles.Length : scene == Scene.Highway ? Oel.RoadStyles.Length : 1;
        }

        void NextStyle()
        {
            int count = StyleCount(settings.Scene);
            if (count <= 1) { Say("KEIN STIL"); return; }
            SetStyle((settings.Style % count + 1) % count);
        }

        void SetStyle(int style)
        {
            settings.Style = style;
            oel.Wipe();
            var names = StyleNames();
            Say(names[style % names.Length].ToUpperInvariant());
        }

        string[] StyleNames()
        {
            return settings.Scene == Scene.Scope ? Oel.ScopeStyles : settings.Scene == Scene.Highway ? Oel.RoadStyles : Oel.SpectrumStyles;
        }

        void NextTitles()
        {
            settings.Titles = (settings.Titles + 1) % 3;
            Say(new[] { "TITEL KURZ", "TITEL IMMER", "TITEL AUS" }[settings.Titles]);
        }

        void NextView()
        {
            settings.View = (View)(((int)settings.View + 1) % 3);
            oel.Wipe();
            Say(new[] { "INFO", "FILM", "UHR", "LISTE" }[(int)settings.View]);
        }

        void ToggleAuto()
        {
            settings.Auto = !settings.Auto;
            sceneSince = clock.Elapsed.TotalSeconds;
            if (settings.Auto) settings.View = View.Movie;
            Say(settings.Auto ? "AUTO ON" : "AUTO OFF");
        }

        void SetColor(int index, bool announce)
        {
            settings.Color = Math.Abs(index) % Oel.Themes.Length;
            var theme = Oel.Themes[settings.Color];
            oel.SetTheme(theme);
            light.Color = knobGlow.Color = Rgb(theme.R, theme.G, theme.B);
            if (announce) Say(Oel.Themes[settings.Color].Name.ToUpperInvariant());
        }

        void SetSize(int index)
        {
            settings.Size = Math.Max(0, Math.Min(Sizes.Length - 1, index));
            var box = (Viewbox)Content;
            double max = (SystemParameters.WorkArea.Width - 20) / DeckW;
            double k = Math.Min(Sizes[settings.Size], max);
            box.Width = DeckW * k;
            box.Height = DeckH * k;
        }

        void PowerOff()
        {
            if (closingAt >= 0) return;
            outroStyle = settings.Outro > 0 ? settings.Outro : dice.Next(1, Oel.OutroNames.Length + 1);
            closingAt = clock.Elapsed.TotalSeconds;
        }

        MenuItem Item(string text, bool check, Action action)
        {
            var m = new MenuItem { Header = text, IsChecked = check };
            if (action != null) m.Click += (s, e) => action();
            return m;
        }

        void OpenMenu()
        {
            var menu = openMenu = new ContextMenu();
            MenuStyle.Apply(menu);
            var colors = Item("Farbe", false, null);
            for (int i = 0; i < Oel.Themes.Length; i++) { int n = i; colors.Items.Add(Item(Oel.Themes[i].Name, settings.Color == i, () => SetColor(n, true))); }
            var scenes = Item("Animation", false, null);
            for (int i = 0; i < SceneNames.Length; i++) { int n = i; scenes.Items.Add(Item(SceneNames[i], (int)settings.Scene == i, () => PickScene((Scene)n))); }
            var sizes = Item("Größe", false, null);
            for (int i = 0; i < Sizes.Length; i++) { int n = i; sizes.Items.Add(Item((int)(Sizes[i] * 100) + " %", settings.Size == i, () => SetSize(n))); }
            clips.Scan();
            var originals = Item("Original-Clips (" + clips.Files.Count + ")", false, null);
            for (int g = 0; g < ClipLibrary.Groups.Length; g++)
            {
                var group = Item(ClipLibrary.Groups[g], false, null);
                for (int i = 0; i < clips.Files.Count; i++)
                {
                    int n = i;
                    if (ClipLibrary.Group(clips.Files[i]) == g)
                        group.Items.Add(Item(ClipLibrary.Name(clips.Files[i]), settings.Scene == Scene.Clips && clips.Index == i, () => ShowClip(n)));
                }
                if (group.Items.Count > 0) originals.Items.Add(group);
            }
            if (clips.Files.Count == 0) originals.Items.Add(Item("Keine .lkd-Dateien im Ordner clips", false, null));
            originals.Items.Add(new Separator());
            var speed = Item("Tempo", false, null);
            foreach (int fps in new[] { 8, 12, 16, 20, 30 })
            {
                int n = fps;
                speed.Items.Add(Item(fps + " Bilder/s" + (fps == 16 ? " (Original)" : ""), settings.ClipFps == fps, () => settings.ClipFps = n));
            }
            originals.Items.Add(speed);
            originals.Items.Add(Item("Weiche Übergänge (60 fps)", settings.Smooth, () => settings.Smooth = !settings.Smooth));
            originals.Items.Add(Item("Originalfarben", settings.OwnColors, () => settings.OwnColors = !settings.OwnColors));
            menu.Items.Add(originals);
            menu.Items.Add(scenes);
            menu.Items.Add(colors);
            menu.Items.Add(sizes);
            menu.Items.Add(new Separator());
            var intros = Item("Start-Animation", false, null);
            intros.Items.Add(Item("Zufall", settings.Intro == 0, () => settings.Intro = 0));
            for (int i = 0; i < Oel.IntroNames.Length; i++) { int n = i + 1; intros.Items.Add(Item(Oel.IntroNames[i], settings.Intro == n, () => { settings.Intro = n; restart = n; })); }
            var outros = Item("End-Animation", false, null);
            outros.Items.Add(Item("Zufall", settings.Outro == 0, () => settings.Outro = 0));
            for (int i = 0; i < Oel.OutroNames.Length; i++) { int n = i + 1; outros.Items.Add(Item(Oel.OutroNames[i], settings.Outro == n, () => { settings.Outro = n; preview = n; })); }
            menu.Items.Add(intros);
            menu.Items.Add(outros);
            var styles = Item("Stil von Spektrum / Oszilloskop", false, null);
            var styleNames = StyleNames();
            for (int i = 0; i < styleNames.Length; i++) { int n = i; styles.Items.Add(Item(styleNames[i], settings.Style % styleNames.Length == i, () => SetStyle(n))); }
            menu.Items.Add(styles);
            var titles = Item("Titel in Filmen und Clips", false, null);
            string[] titleNames = { "Kurz bei neuem Lied", "Immer anzeigen", "Nie anzeigen" };
            for (int i = 0; i < 3; i++) { int n = i; titles.Items.Add(Item(titleNames[i], settings.Titles == i, () => settings.Titles = n)); }
            menu.Items.Add(titles);
            menu.Items.Add(Item("Animationen automatisch wechseln", settings.Auto, ToggleAuto));
            menu.Items.Add(Item("Leuchteffekt (Glow)", settings.Glow, ToggleGlow));
            menu.Items.Add(Item("Immer im Vordergrund", settings.Top, ToggleTop));
            menu.Items.Add(Item("Drehknopf regelt den Player (sonst Windows)", settings.KnobPlayer, () => { settings.KnobPlayer = !settings.KnobPlayer; ShowKnob(); }));
            menu.Items.Add(Item("Anzeigen reagieren auf allen PC-Ton", settings.AllSound, () => settings.AllSound = !settings.AllSound));
            menu.Items.Add(Item("Titel in der Warteliste suchen (Strg+F)", searching, StartSearch));
            menu.Items.Add(Item("Suche und zuletzt gespielt (P)", InLib(), ToggleLibrary));
            menu.Items.Add(Item("Warteliste anzeigen", settings.View == View.List, ToggleList));
            var rate = Item("Bildrate der Anzeige", false, null);
            foreach (int f in new[] { 60, 120, 180, 0 }) { int n = f; rate.Items.Add(Item(n == 0 ? "So schnell wie der Monitor" : n + " Bilder/s", settings.Fps == n, () => settings.Fps = n)); }
            menu.Items.Add(rate);
            menu.Items.Add(Item("Bildrate anzeigen", showFps, () => showFps = !showFps));
            menu.Items.Add(new Separator());
            if (installed != null) menu.Items.Add(Item("Neu starten mit " + installed, false, () => { restartWanted = true; PowerOff(); }));
            else menu.Items.Add(Item("Nach Updates suchen (Version " + updater.Current + ")", false, () => CheckForUpdate(true)));
            menu.Items.Add(Item("Updates automatisch installieren", settings.Update, () => settings.Update = !settings.Update));
            menu.Items.Add(new Separator());
            menu.Items.Add(Item("Ausschalten", false, PowerOff));
            menu.IsOpen = true;
        }

        void ToggleGlow()
        {
            settings.Glow = !settings.Glow;
            glow.Visibility = settings.Glow ? Visibility.Visible : Visibility.Hidden;
        }

        void ToggleTop()
        {
            settings.Top = !settings.Top;
            Topmost = settings.Top;
            Say(settings.Top ? "ON TOP" : "ON TOP OFF");
        }

        void OnKey(object sender, KeyEventArgs e)
        {
            if (searching) { if (SearchKey(e)) e.Handled = true; return; }
            if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) { StartSearch(); e.Handled = true; return; }
            if (e.Key == Key.F3 || (e.Key == Key.OemQuestion && InList())) { StartSearch(); e.Handled = true; return; }
            if (e.Key >= Key.D1 && e.Key <= Key.D8) PickScene((Scene)(e.Key - Key.D1));
            else if (e.Key >= Key.NumPad1 && e.Key <= Key.NumPad8) PickScene((Scene)(e.Key - Key.NumPad1));
            else if (e.Key == Key.L) ToggleList();
            else if (e.Key == Key.Enter && InLib()) PlayLib(Keyboard.Modifiers == ModifierKeys.Shift);
            else if (e.Key == Key.Enter && settings.View == View.List) PlaySelected();
            else if (e.Key == Key.P) ToggleLibrary();
            else if (e.Key == Key.Delete) ClearQueue();
            else if (e.Key == Key.Up && InList()) Select(-1);
            else if (e.Key == Key.Down && InList()) Select(1);
            else if (e.Key == Key.N) ShowClip(clips.Index + 1);
            else if (e.Key == Key.B) ShowClip(clips.Index - 1);
            else if (e.Key == Key.Space) TogglePlay();
            else if (e.Key == Key.Right) { if (Keyboard.Modifiers == ModifierKeys.Shift) Seek(10); else Skip("next"); }
            else if (e.Key == Key.Left) { if (Keyboard.Modifiers == ModifierKeys.Shift) Seek(-10); else Skip("prev"); }
            else if (e.Key == Key.Up) Turn(0.02f);
            else if (e.Key == Key.Down) Turn(-0.02f);
            else if (e.Key == Key.M) ToggleMute();
            else if (e.Key == Key.V) NextStyle();
            else if (e.Key == Key.S) { media.Send("source"); Say("SOURCE"); }
            else if (e.Key == Key.D) NextView();
            else if (e.Key == Key.C) SetColor((settings.Color + 1) % Oel.Themes.Length, true);
            else if (e.Key == Key.A) ToggleAuto();
            else if (e.Key == Key.G) ToggleGlow();
            else if (e.Key == Key.I) NextTitles();
            else if (e.Key == Key.T) ToggleTop();
            else if (e.Key == Key.F) showFps = !showFps;
            else if (e.Key == Key.OemPlus || e.Key == Key.Add) SetSize(settings.Size + 1);
            else if (e.Key == Key.OemMinus || e.Key == Key.Subtract) SetSize(settings.Size - 1);
            else if (e.Key == Key.Escape && InLib() && library.Query != null) { library.Search(null); search = ""; SearchChanged(); }
            else if (e.Key == Key.Escape)
            {
                // once is easy to hit by accident
                double now = clock.Elapsed.TotalSeconds;
                if (now - escapeAt < 2) PowerOff();
                else { escapeAt = now; Notice("ESC NOCHMAL = AUS"); }
            }
            e.Handled = true;
        }

        // ---------- the loop ----------
        void OnRender(object sender, EventArgs e)
        {
            double t = clock.Elapsed.TotalSeconds;
            // Draw at the chosen rate (0 = every frame the screen shows).
            double step = moving ? 1.0 / 60 : settings.Fps <= 0 ? 0 : 1.0 / settings.Fps;
            if (t < nextFrame - step * 0.07) return;
            nextFrame = Math.Max(nextFrame + step, t - step);
            callbacks++;
            long began = Stopwatch.GetTimestamp();
            try { Step(t); stepTicks += Stopwatch.GetTimestamp() - began; }
            catch (Exception ex)
            {
                Failure = ex.ToString();
                beating = false;
                MessageBox.Show(ex.Message, "PEAK");
                Close();
            }
        }

        void Step(double t)
        {
            double dt = Math.Min(0.1, t - last);
            last = t;
            capture.Everything = settings.AllSound;
            capture.App = media.Current == null ? null : media.Current.AppId;
            capture.Copy(analyzer.Left, analyzer.Right);
            analyzer.Update(capture.Rate, dt);

            FollowKnob();
            if (t - volumeChecked > 1) { volumeChecked = t; ReadVolume(); }
            if (player.Changes != playerChanges)
            {
                playerChanges = player.Changes;
                var playing = media.Current;
                if (player.Found && playing != null)
                {
                    if (!Turning) Say(playing.Source + "  " + (int)Math.Round(player.Level * 100), player.Level);
                    ShowKnob();
                }
                // Never turn the Windows volume instead: the knob would control something else from
                // one moment to the next.
                else if (playing != null) { turnUntil = 0; Say(playing.Source + " ANTWORTET NICHT"); ShowKnob(); }
            }

            // the list belongs to the player shown on the display (SRC switches)
            var source = media.Current;
            if (source != null && source.AppId.IndexOf("Spotify", StringComparison.OrdinalIgnoreCase) >= 0) queue.WantSpotify = true;
            else if (source != null && PlayerVolume.IsApple(source.AppId)) queue.WantSpotify = false;
            queue.Active = settings.View == View.List;
            library.Active = InLib();
            library.WantSpotify = queue.WantSpotify;
            var libMessage = library.Message;
            if (libMessage != null) { library.Message = null; Say(libMessage); }
            int count = ActiveList().Entries.Count;
            if (selected >= count) { selected = Math.Max(0, count - 1); firstRow = Math.Max(0, selected - 3); }
            var track = media.Current;
            if (track != null && t < guessUntil) ApplyGuess(track);
            string key = track == null ? "" : track.Title + "|" + track.Artist;
            if (key != trackKey) { trackKey = key; trackSince = t; }
            if (track != null) oel.SetCover(track.Cover, track.CoverId);
            else oel.SetCover(null, 0);

            if (settings.Auto && settings.View == View.Movie && t - sceneSince > 22)
            {
                sceneSince = t;
                if (settings.Scene == Scene.Clips) { clips.Open(clips.Index + 1); settings.Clip = clips.Index; }
                else settings.Scene = (Scene)(((int)settings.Scene + 1) % 7);
                oel.Wipe();
            }

            if (restart > 0) { introStyle = restart; bootAt = t; restart = 0; }
            if (preview > 0) { outroStyle = preview; previewAt = t; preview = 0; }
            Draw(new Frame {
                Track = track, Audio = analyzer, Scene = settings.Scene, View = settings.View, Time = t,
                Delta = (float)dt, TrackAge = t - trackSince, Boot = t - bootAt, Blink = (t % 1.0) < 0.6,
                Closing = closingAt >= 0 ? t - closingAt : (previewAt >= 0 && t - previewAt < Oel.OutroLength ? t - previewAt : -1), Intro = introStyle, Outro = outroStyle, Style = settings.Style, Titles = settings.Titles,
                Message = t < messageUntil ? message : null, Bar = bar,
                Clip = clips.Current, ClipError = clips.Error, ClipFps = settings.ClipFps,
                Smooth = settings.Smooth, OwnColors = settings.OwnColors,
                Queue = ActiveList(), Header = InLib() ? "ZULETZT" : null, Search = InLib() ? (searching ? search : library.Query) : (searching || search.Length > 0 ? search : null), SearchBlink = searching, Selected = selected, FirstRow = firstRow, SelectedAge = t - selectedSince });

            frames++;
            TotalFrames++;
            if (t - fpsFrom >= 1)
            {
                fpsText.Text = showFps ? string.Format("{0:0} fps", frames / (t - fpsFrom)) : "";
                frames = 0;
                fpsFrom = t;
            }
            if (closingAt >= 0 && t - closingAt > Oel.OutroLength) Close();
        }

        void Draw(Frame f)
        {
            oel.Render(f);
            bitmap.WritePixels(new Int32Rect(0, 0, bitmap.PixelWidth, bitmap.PixelHeight), oel.Pixels, bitmap.PixelWidth * 4, 0);
            halo.WritePixels(new Int32Rect(0, 0, Oel.W, Oel.H), oel.Halo, Oel.W * 4, 0);
        }

        // ---------- test pictures ----------
        public void SaveSnapshots(string folder)
        {
            Directory.CreateDirectory(folder);
            var track = new Track { Title = "Night Cruising (Long Highway Mix)", Artist = "Demo Artist", Source = "DEMO",
                Playing = false, Position = 83, Length = 241 };
            var shots = new List<Tuple<string, Scene, View, double, int>>();
            shots.Add(Tuple.Create("0-hello", Scene.Spectrum, View.Info, 2.0, 0));
            shots.Add(Tuple.Create("1-info", Scene.Spectrum, View.Info, 10.0, 0));
            for (int i = 1; i < 7; i++)
                shots.Add(Tuple.Create("2-" + (Scene)i, (Scene)i, View.Movie, 10.0, i % 6));
            shots.Add(Tuple.Create("3-clock", Scene.Spectrum, View.Clock, 10.0, 6));
            for (int i = 0; i < Math.Min(4, clips.Files.Count); i++)
                shots.Add(Tuple.Create("4-clip" + i, Scene.Clips, View.Movie, 10.0, 0));
            int shown = 0;
            var demoQueue = new QueueState();
            foreach (var name in new[] { "Night Cruising", "Neon Boulevard (Extended Highway Version)", "Midnight Drive", "Coastline", "Last Exit" })
                demoQueue.Entries.Add(new QueueEntry { Title = name, Artist = "Demo Artist" });
            shots.Add(Tuple.Create("5-list", Scene.Spectrum, View.List, 10.0, 0));
            shots.Add(Tuple.Create("6-search", Scene.Spectrum, View.List, 10.0, 0));
            shots.Add(Tuple.Create("7-library", Scene.Spectrum, View.Library, 10.0, 0));
            if (Environment.GetEnvironmentVariable("DECK_STYLES") == "1")
            {
                shots.Clear();
                for (int i = 0; i < Oel.SpectrumStyles.Length; i++) { shots.Add(Tuple.Create("s" + i + "-small", Scene.Spectrum, View.Info, 10.0, i)); shots.Add(Tuple.Create("s" + i + "-big", Scene.Spectrum, View.Movie, 10.0, i)); }
                for (int i = 0; i < Oel.ScopeStyles.Length; i++) shots.Add(Tuple.Create("c" + i + "-big", Scene.Scope, View.Movie, 10.0, i));
                shots.Add(Tuple.Create("v-big", Scene.Meters, View.Movie, 10.0, 0)); shots.Add(Tuple.Create("v-small", Scene.Meters, View.Info, 10.0, 0));
                for (int i = 0; i < Oel.RoadStyles.Length; i++) shots.Add(Tuple.Create("r" + i + "-big", Scene.Highway, View.Movie, 10.0, i));
            }
            if (Environment.GetEnvironmentVariable("DECK_ANIM") == "1")
            {
                shots.Clear();
                for (int i = 1; i <= Oel.IntroNames.Length; i++) foreach (double at in new[] { 0.5, 1.0, 1.6, 2.2 }) shots.Add(Tuple.Create("i" + i + "-" + at, Scene.Spectrum, View.Info, at, 0));
                for (int i = 1; i <= 5; i++) foreach (double at in new[] { 0.25, 0.55, 0.9, 1.2 }) shots.Add(Tuple.Create("o" + i + "-" + at, Scene.Spectrum, View.Info, at, 0));
            }
            foreach (var shot in shots)
            {
                SetColor(shot.Item5, false);
                if (shot.Item2 == Scene.Clips) clips.Open(new[] { 4, 45, 53, 59 }[shown++]);
                for (int n = 0; n < 90; n++)
                {
                    bool anim = shot.Item1[0] == 'i' || shot.Item1[0] == 'o';
                    double t = (anim ? 10 : shot.Item4) + n / 60.0;
                    double animTime = Math.Max(0, shot.Item4 - (89 - n) / 60.0);
                    double beat = Math.Pow(1 - (t * 2) % 1.0, 2);
                    for (int i = 0; i < LoopbackCapture.Size; i++)
                    {
                        double s = i / 48000.0 + t;
                        double v = 0.3 * beat * Math.Sin(2 * Math.PI * 62 * s), w = v;
                        for (int q = 0; q < 20; q++)
                        {
                            double loud = 0.11 * Math.Pow(0.86, q) * (0.45 + 0.55 * Math.Sin(q * 2.1 + t * 3)), wave = Math.Sin(2 * Math.PI * 95 * Math.Pow(1.27, q) * s + q);
                            v += loud * wave; w += loud * wave * (0.6 + 0.4 * Math.Sin(q * 1.3));
                        }
                        analyzer.Left[i] = (float)v;
                        analyzer.Right[i] = (float)w;
                    }
                    analyzer.Update(48000, 1.0 / 60);
                    Draw(new Frame { Track = track, Audio = analyzer, Scene = shot.Item2, View = shot.Item3,
                        Time = t, Delta = 1f / 60, TrackAge = shot.Item3 == View.Info ? 1 : 20, Clip = clips.Current, Queue = demoQueue, Header = shot.Item1 == "7-library" ? "ZULETZT" : null, Search = shot.Item1 == "6-search" ? "ni" : null, SearchBlink = true, Selected = 1, Boot = shot.Item1[0] == 'i' ? animTime : (shot.Item1 == "0-hello" ? 2.0 : 10), Blink = true, Style = shot.Item1[0] == 's' || shot.Item1[0] == 'c' || shot.Item1[0] == 'r' ? shot.Item5 : 0,
                        Intro = shot.Item1[0] == 'i' ? shot.Item1[1] - '0' : 1, Outro = shot.Item1[0] == 'o' ? shot.Item1[1] - '0' : 1,
                        Closing = shot.Item1[0] == 'o' ? animTime : -1 });
                }
                var root = (FrameworkElement)Content;
                var size = new Size(DeckW, DeckH);
                var box = (Viewbox)Content;
                box.Width = DeckW; box.Height = DeckH;
                root.Measure(size);
                root.Arrange(new Rect(size));
                root.UpdateLayout();
                var target = new RenderTargetBitmap((int)DeckW, (int)DeckH, 96, 96, PixelFormats.Pbgra32);
                target.Render(root);
                var png = new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(target));
                using (var file = System.IO.File.Create(Path.Combine(folder, shot.Item1 + ".png"))) png.Save(file);
            }
        }
    }

    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");
            // WPF draws at most 60 times per second unless told otherwise
            System.Windows.Media.Animation.Timeline.DesiredFrameRateProperty.OverrideMetadata(
                typeof(System.Windows.Media.Animation.Timeline), new FrameworkPropertyMetadata(240));
            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            // --snapshot <folder>: render test pictures without opening a window
            if (args.Length == 2 && args[0] == "--snapshot")
            {
                new Deck(true).SaveSnapshots(args[1]);
                return 0;
            }
            // one radio at a time: a second start brings the first one to the front
            bool first;
            var only = new Mutex(true, "PeakDeck.single", out first);
            if (!first && args.Length == 0) { ShowRunning(); return 0; }
            var deck = new Deck(false);
            // --selftest <report file>: run for 8 seconds and write what happened
            if (args.Length == 2 && args[0] == "--selftest")
            {
                var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
                var watch = Stopwatch.StartNew();
                timer.Tick += (s, e) => {
                    timer.Stop();
                    System.IO.File.WriteAllText(args[1], string.Format("frames: {0} in {1:0.0} s = {2:0.0} fps; {3}; failure: {4}",
                        deck.TotalFrames, watch.Elapsed.TotalSeconds, deck.TotalFrames / watch.Elapsed.TotalSeconds,
                        deck.Status(), deck.Failure ?? "none"));
                    deck.Close();
                };
                timer.Start();
            }
            app.Run(deck);
            if (first) only.ReleaseMutex();         // before the new version starts
            if (deck.RestartWanted) Process.Start(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PeakDeck.exe"));
            return 0;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window, int command);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);

        static void ShowRunning()
        {
            var me = Process.GetCurrentProcess();
            foreach (var other in Process.GetProcessesByName(me.ProcessName))
                if (other.Id != me.Id && other.MainWindowHandle != IntPtr.Zero)
                {
                    ShowWindow(other.MainWindowHandle, 9);          // restore if minimised
                    SetForegroundWindow(other.MainWindowHandle);
                    return;
                }
        }
    }
}
