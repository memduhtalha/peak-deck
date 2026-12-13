// Housings with a shape of their own (Y): neon glass, a summit, an eagle and a skyline. Each one brings its
// own keys, its own volume control and its own movement to the music. The pictures and all positions come
// from assets/shape-<name>.zip, drawn by tools/shapes.py. The music, the display and the keys of the keyboard
// are the same as in the classic radio; the display only moves into the other housing.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace RetroDeck
{
    partial class Deck
    {
        public static readonly string[] ShapeNames = { "Classic|Klassisch", "Neon glass|Neon-Glas", "Summit|Gipfel", "Eagle|Adler", "Skyline" };
        static readonly string[] ShapeFiles = { null, "neon", "summit", "eagle", "skyline" };

        // A picture of a housing: where it lies, in units of its canvas.
        class ShapeLayer { public string Name; public double X, Y, W, H, AtX, AtY; public readonly Image Picture = new Image { Stretch = Stretch.Fill, IsHitTestVisible = false }; }

        class Shape_
        {
            public string File;
            public double W, H, ScreenX, ScreenY, ScreenW;
            public readonly Canvas Canvas = new Canvas();
            public readonly Dictionary<string, ShapeLayer> Layers = new Dictionary<string, ShapeLayer>();
            public readonly List<string[]> Notes = new List<string[]>();
            public int ScreenPlace;                     // the display comes here, among the parts
            public readonly Dictionary<string, KeyCap> Keys = new Dictionary<string, KeyCap>();
            public KeyCap Wheel;                        // the volume control
            public double Way = 220;                    // so far the mouse goes from silent to loud
            public Action<double, double, bool> Move;   // time, step, playing
            public bool Ready;                          // the pictures are there

            public static double Number(string s) { return double.Parse(s, CultureInfo.InvariantCulture); }
            public IEnumerable<double[]> All(string kind) { return Notes.Where(n => n[0] == kind).Select(n => n.Skip(1).Select(Number).ToArray()); }
            public double[] One(string kind) { return All(kind).First(); }
        }

        readonly Shape_[] shapes = new Shape_[ShapeFiles.Length];
        Shape_ worn;                    // the shape on the screen; null = the classic radio
        KeyCap[] classicKeys;
        double volumeShown, shapeTick;
        bool quiet;                     // muted
        static readonly Color Ice = Color.FromRgb(64, 224, 255), Rose = Color.FromRgb(255, 51, 173);

        static Color Between(Color a, Color b, double k)
        {
            k = Math.Max(0, Math.Min(1, k));
            return Color.FromRgb((byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k));
        }

        static Stream ShapeFile(string name) { return typeof(Deck).Assembly.GetManifestResourceStream("shape-" + name + ".zip"); }

        // ---------- building ----------
        Shape_ ShapeOf(int n)
        {
            if (n == 0) return null;
            if (shapes[n] != null) return shapes[n];
            var s = shapes[n] = new Shape_ { File = ShapeFiles[n] };
            using (var zip = new ZipArchive(ShapeFile(s.File), ZipArchiveMode.Read))
            using (var text = new StreamReader(zip.GetEntry("notes.txt").Open()))
                foreach (var line in text.ReadToEnd().Split('\n')) s.Notes.Add(line.Trim().Split(' '));
            var size = s.One("size"); s.W = s.Canvas.Width = size[0]; s.H = s.Canvas.Height = size[1];
            var screen = s.One("screen"); s.ScreenX = screen[0]; s.ScreenY = screen[1]; s.ScreenW = screen[2];
            foreach (var l in s.Notes.Where(l => l[0] == "layer"))
            {
                var layer = new ShapeLayer { Name = l[1], X = Shape_.Number(l[2]), Y = Shape_.Number(l[3]), W = Shape_.Number(l[4]), H = Shape_.Number(l[5]) };
                layer.AtX = layer.X; layer.AtY = layer.Y;
                RenderOptions.SetBitmapScalingMode(layer.Picture, BitmapScalingMode.HighQuality);
                s.Layers.Add(layer.Name, layer);
            }
            if (n == 1) BuildNeon(s); else if (n == 2) BuildSummit(s); else if (n == 3) BuildEagle(s); else BuildSkyline(s);
            foreach (var k in s.Notes.Where(k => k[0] == "key")) ShapeKey(s, k[1], Shape_.Number(k[2]), Shape_.Number(k[3]), Shape_.Number(k[4]), Shape_.Number(k[5]), (Color)ColorConverter.ConvertFromString("#" + k[6]));
            return s;
        }

        static T At<T>(Panel into, T element, double x, double y) where T : UIElement
        {
            Canvas.SetLeft(element, x); Canvas.SetTop(element, y);
            into.Children.Add(element);
            return element;
        }

        static void Wear(Shape_ s, Panel into, params string[] names)
        {
            foreach (var n in names) At(into, s.Layers[n].Picture, s.Layers[n].X, s.Layers[n].Y);
        }

        // The place for the display, and the glass in front of it.
        static void Window_(Shape_ s) { s.ScreenPlace = s.Canvas.Children.Count; Wear(s, s.Canvas, "glass"); }

        // A key of light: its sign is part of the housing. A frame lights up under the mouse, it fills when pressed.
        void ShapeKey(Shape_ s, string name, double cx, double cy, double w, double h, Color color)
        {
            var ink = new SolidColorBrush(color); ink.Freeze();
            Func<Brush, Brush, Rectangle> plate = (fill, stroke) => At(s.Canvas, new Rectangle { Width = w * 2, Height = h * 2, RadiusX = Math.Min(h, 12), RadiusY = Math.Min(h, 12), Fill = fill, Stroke = stroke, StrokeThickness = 1.6, IsHitTestVisible = false }, cx - w, cy - h);
            var full = new SolidColorBrush(Color.FromArgb(80, color.R, color.G, color.B)); full.Freeze();
            var down = plate(full, null); var shine = plate(null, ink); var wave = plate(null, ink);
            var key = new KeyCap(down, shine, wave, 0);
            var face = At(s.Canvas, new Rectangle { Width = w * 2, Height = h * 2, RadiusX = 12, RadiusY = 12, Fill = Brushes.Transparent, Cursor = Cursors.Hand }, cx - w, cy - h);
            s.Keys[name] = key;
            Listen(face, key, Job(name));
        }

        // The volume control of a shape: whatever is drawn there listens like the knob.
        void ShapeWheel(Shape_ s, FrameworkElement hand, UIElement down, Rectangle shine, Rectangle wave, double way)
        {
            s.Way = way;
            s.Wheel = new KeyCap(down, shine, wave, 0);
            keys.Add(s.Wheel);
            TurnHand(hand);
            hand.MouseEnter += (a, e) => s.Wheel.Hover = true;
            hand.MouseLeave += (a, e) => s.Wheel.Hover = false;
        }

        static Rectangle Mark(Shape_ s, double cx, double cy, double w, double h, double round, Brush fill, Brush stroke)
        {
            return At(s.Canvas, new Rectangle { Width = w * 2, Height = h * 2, RadiusX = round, RadiusY = round, Fill = fill, Stroke = stroke, StrokeThickness = 1.8, IsHitTestVisible = false }, cx - w, cy - h);
        }

        static Brush Halo(Color c, double middle)
        {
            var b = new RadialGradientBrush { GradientStops = { new GradientStop(Color.FromArgb((byte)(255 * middle), c.R, c.G, c.B), 0), new GradientStop(Color.FromArgb((byte)(90 * middle), c.R, c.G, c.B), 0.45), new GradientStop(Color.FromArgb(0, c.R, c.G, c.B), 1) } };
            b.Freeze();
            return b;
        }

        // A lamp: its glow and its bright middle. On and off only when it changes.
        class Lamp
        {
            readonly Ellipse halo, core; int shown = -1;
            public Lamp(Panel into, double x, double y, double r, Brush light, Brush middle)
            {
                halo = At(into, new Ellipse { Width = r * 7, Height = r * 7, Fill = light, IsHitTestVisible = false }, x - r * 3.5, y - r * 3.5);
                core = At(into, new Ellipse { Width = r * 2, Height = r * 2, Fill = middle, IsHitTestVisible = false }, x - r, y - r);
            }
            public void Set(double light)
            {
                int n = (int)Math.Round(Math.Max(0, Math.Min(1, light)) * 24);
                if (n == shown) return;
                shown = n; halo.Opacity = core.Opacity = n / 24.0;
            }
        }

        // Light that breathes in small steps: the window is only painted again when one can see it.
        static void Shine(UIElement part, double light)
        {
            light = Math.Round(Math.Max(0, Math.Min(1, light)) * 40) / 40;
            if (part.Opacity != light) part.Opacity = light;
        }

        static void Follow(ref double value, double target, double dt, double up, double down) { value += (target - value) * (1 - Math.Exp(-dt * (target > value ? up : down))); }

        // ---------- neon glass: a tube of light around black glass ----------
        void BuildNeon(Shape_ s)
        {
            Wear(s, s.Canvas, "base");
            Window_(s);
            Wear(s, s.Canvas, "light");
            // two sparks run around the tube
            var f = s.One("frame");
            double round = 2 * (f[2] + f[3]) - 8 * f[4] + 2 * Math.PI * f[4], thick = 3.2;
            var sparks = new Rectangle { Width = f[2] + thick, Height = f[3] + thick, RadiusX = f[4], RadiusY = f[4], Stroke = Brushes.White, StrokeThickness = thick, StrokeDashCap = PenLineCap.Round, IsHitTestVisible = false,
                StrokeDashArray = new DoubleCollection { 70 / thick, (round / 2 - 70) / thick } };
            At(s.Canvas, sparks, f[0] - thick / 2, f[1] - thick / 2);

            var w = s.One("wheel");
            double cx = w[0], cy = w[1];
            var dots = new Lamp[48];
            for (int i = 0; i < dots.Length; i++)
            {
                double a = -2.4 + i * 4.8 / 47; var c = Between(Ice, Rose, i / 47.0);
                var off = new SolidColorBrush(Color.FromArgb(48, c.R, c.G, c.B)); off.Freeze();
                At(s.Canvas, new Ellipse { Width = 6, Height = 6, Fill = off, IsHitTestVisible = false }, cx + Math.Sin(a) * w[3] - 3, cy - Math.Cos(a) * w[3] - 3);
                dots[i] = new Lamp(s.Canvas, cx + Math.Sin(a) * w[3], cy - Math.Cos(a) * w[3], 3, Halo(c, 0.5), new SolidColorBrush(Between(c, Colors.White, 0.35)));
            }
            var number = At(s.Canvas, new TextBlock { Width = 120, TextAlignment = TextAlignment.Center, FontFamily = new FontFamily("Bahnschrift, Segoe UI"), FontWeight = FontWeights.Bold, FontSize = 36, Foreground = Brushes.White, IsHitTestVisible = false }, cx - 60, cy - 30);
            var dim = new SolidColorBrush(Color.FromArgb(120, 0, 0, 0)); dim.Freeze();
            var down = Mark(s, cx, cy, 64, 64, 64, dim, null);
            var shine = Mark(s, cx, cy, 66, 66, 66, null, new SolidColorBrush(Ice)); var wave = Mark(s, cx, cy, 70, 70, 70, null, new SolidColorBrush(Ice));
            ShapeWheel(s, At(s.Canvas, new Ellipse { Width = 188, Height = 188, Fill = Brushes.Transparent, Cursor = Cursors.SizeNS }, cx - 94, cy - 94), down, shine, wave, 220);

            double at = 0, bass = 0; int shown = -1;
            var tube = s.Layers["light"].Picture;
            s.Move = (t, dt, playing) => {
                Follow(ref bass, playing ? analyzer.Bass : 0.25 + 0.15 * Math.Sin(t * 1.3), dt, 30, 7);
                Shine(tube, 0.55 + 0.45 * bass);
                at += dt * (playing ? 60 + 420 * analyzer.Energy : 45);
                double go = Math.Round(at % (round / 2) / thick, 1);
                if (sparks.StrokeDashOffset != -go) sparks.StrokeDashOffset = -go;
                Shine(sparks, playing ? 0.45 + 0.4 * bass : 0.3);
                for (int i = 0; i < dots.Length; i++) dots[i].Set(quiet ? 0 : volumeShown * 47 - i + 0.5);
                int n = quiet ? -2 : (int)Math.Round(volumeShown * 100);
                if (n != shown) { shown = n; number.Text = quiet ? "–" : n.ToString(); }
            };
        }

        // ---------- the summit: the volume climbs its ridge ----------
        void BuildSummit(Shape_ s)
        {
            Wear(s, s.Canvas, "base");
            Window_(s);
            Wear(s, s.Canvas, "light");
            var way = s.All("lamp").ToArray();
            var line = new PathFigure { StartPoint = new Point(way[0][0], way[0][1]), IsFilled = false };
            foreach (var p in way.Skip(1)) line.Segments.Add(new LineSegment(new Point(p[0], p[1]), true));
            var ridge = new PathGeometry { Figures = { line } }; ridge.Freeze();
            var lamps = way.Select((p, i) => new Lamp(s.Canvas, p[0], p[1], i == way.Length - 1 ? 6 : 3.6, Halo(Between(Ice, Colors.White, i / 60.0), 0.7), Brushes.White)).ToArray();
            var none = new Rectangle(); var wave = Mark(s, way.Last()[0], way.Last()[1], 12, 12, 12, null, Brushes.White);
            ShapeWheel(s, At(s.Canvas, new System.Windows.Shapes.Path { Data = ridge, Stroke = Brushes.Transparent, StrokeThickness = 38, Cursor = Cursors.SizeNS }, 0, 0), none, new Rectangle(), wave, way[0][1] - way.Last()[1]);

            var f = s.One("flag");
            var red = new LinearGradientBrush(Color.FromRgb(255, 84, 84), Color.FromRgb(214, 26, 44), 0); red.Freeze();
            var flag = At(s.Canvas, new Polygon { Fill = red, IsHitTestVisible = false }, 0, 0);
            double bass = 0, wind = 0, blow = 0, drawn = -1;
            var glowing = s.Layers["light"].Picture;
            s.Move = (t, dt, playing) => {
                Follow(ref bass, playing ? analyzer.Bass : 0.2 + 0.12 * Math.Sin(t * 1.1), dt, 30, 6);
                Shine(glowing, 0.45 + 0.55 * bass);
                double climbed = quiet ? -1 : volumeShown * (lamps.Length - 1);
                int top = (int)Math.Ceiling(climbed);
                for (int i = 0; i < lamps.Length; i++)
                    lamps[i].Set(quiet ? (i == 0 ? 0.3 + 0.3 * Math.Sin(t * 4) : 0) : i == top ? Math.Max(0.35, climbed - top + 1) * (playing ? 0.7 + 0.3 * analyzer.Beat : 1) : i < top ? (playing ? 0.62 + 0.38 * Math.Max(bass, 1 - Math.Abs((t * 14) % 44 - i) / 3) : 0.8) : 0);
                // the flag: the louder the music, the stronger the wind
                Follow(ref wind, playing ? 0.35 + 0.65 * Math.Min(1, analyzer.Energy * 1.6) : 0.16, dt, 3, 1);
                blow += dt * (2.2 + 7 * wind);
                if (t - drawn < 1 / 45.0 && t >= drawn) return;
                drawn = t;
                var upper = new List<Point>(); var lower = new List<Point>();
                const int n = 9;
                for (int i = 0; i <= n; i++)
                {
                    double k = i / (double)n, sag = (1 - wind) * 15 * k * k, sway = Math.Sin(blow - k * 5.2) * (1.5 + 3.6 * wind) * k, x = f[0] + f[2] * k * (0.80 + 0.20 * wind);
                    upper.Add(new Point(x, f[1] + sag + sway + f[3] * 0.40 * k)); lower.Add(new Point(x, f[1] + f[3] + sag + sway - f[3] * 0.40 * k));
                }
                lower.Reverse();
                var points = new PointCollection(upper.Concat(lower)); points.Freeze();
                flag.Points = points;
            };
        }

        // ---------- the eagle: feathers of light, and it beats its wings for a new song ----------
        void BuildEagle(Shape_ s)
        {
            var wings = new RotateTransform[2]; var stretch = new ScaleTransform[2];
            var names = new[] { "left", "right" };
            for (int i = 0; i < 2; i++)
            {
                var name = names[i];
                var joint = s.Notes.First(n => n[0] == "joint" && n[1] == name);
                double x = Shape_.Number(joint[2]), y = Shape_.Number(joint[3]);
                stretch[i] = new ScaleTransform(1, 1, x, y); wings[i] = new RotateTransform(0, x, y);
                var wing = new Canvas { IsHitTestVisible = false, RenderTransform = new TransformGroup { Children = { stretch[i], wings[i] } } };
                At(s.Canvas, wing, 0, 0);
                Wear(s, wing, new[] { name }.Concat(Enumerable.Range(0, 8).Select(k => name + k)).ToArray());
            }
            var tail = Enumerable.Range(0, 5).Select(k => "tail" + k).ToArray();
            Wear(s, s.Canvas, "tail"); Wear(s, s.Canvas, tail);
            Wear(s, s.Canvas, "base");
            Window_(s);
            Wear(s, s.Canvas, "claws");

            var eye = s.One("eye");
            var lid = new SolidColorBrush(Color.FromRgb(222, 226, 232)); lid.Freeze();
            var blink = At(s.Canvas, new Ellipse { Width = eye[2] * 2 + 2, Height = eye[2] * 2 + 2, Fill = lid, Opacity = 0, IsHitTestVisible = false }, eye[0] - eye[2] - 1, eye[1] - eye[2] - 2);
            var head = s.One("head"); double flapAt = -10;
            var pat = At(s.Canvas, new Ellipse { Width = head[2] * 2, Height = head[2] * 2, Fill = Brushes.Transparent, Cursor = Cursors.Hand }, head[0] - head[2], head[1] - head[2]);
            Tip(pat, "It beats its wings|Er schlägt mit den Flügeln");
            pat.MouseLeftButtonDown += (a, e) => { if (e.ClickCount < 2) flapAt = clock.Elapsed.TotalSeconds; };

            var w = s.One("wheel");
            var wave = Mark(s, w[0], w[1], w[2], w[3], 30, null, new SolidColorBrush(Ice));
            ShapeWheel(s, At(s.Canvas, new Rectangle { Width = w[2] * 2, Height = w[3] * 2, Fill = Brushes.Transparent, Cursor = Cursors.SizeNS }, w[0] - w[2], w[1] - w[3]), new Rectangle(), new Rectangle(), wave, 220);

            var level = new double[8]; string song = null; double blinkAt = -10, nextBlink = 3;
            s.Move = (t, dt, playing) => {
                // the feathers are the spectrum: the bass at the body, the highest notes at the tips
                for (int i = 0; i < 8; i++)
                {
                    double v = 0;
                    if (playing) { int from = (7 - i) * 4; for (int b = from; b < from + 4; b++) v = Math.Max(v, analyzer.Level[b]); v = v * v * 0.35 + v * 0.65; }
                    else v = 0.16 + 0.14 * Math.Sin(t * 1.2 - i * 0.55);
                    Follow(ref level[i], Math.Max(0.12, v), dt, 40, 8);
                    foreach (var n in names) Shine(s.Layers[n + i].Picture, level[i]);
                }
                for (int i = 0; i < 5; i++) Shine(s.Layers[tail[i]].Picture, quiet ? 0 : volumeShown * 5 - i);
                // a new song
                if (trackKey != song) { if (song != null && trackKey != "") flapAt = t; song = trackKey; }
                double age = t - flapAt, turn = 0, wide = 1;
                if (age < 1.9) { double k = Math.Sin(Math.PI * Math.Min(1, age / 1.9)); turn = Math.Sin(age / 1.9 * Math.PI * 6) * 11 * Math.Sqrt(k); wide = 1 - 0.05 * Math.Abs(Math.Sin(age / 1.9 * Math.PI * 6)) * k; }
                if (wings[0].Angle != turn) { wings[0].Angle = turn; wings[1].Angle = -turn; stretch[0].ScaleX = stretch[1].ScaleX = wide; }
                if (t > nextBlink) { blinkAt = t; nextBlink = t + 2.5 + dice.NextDouble() * 5; }
                double shut = t - blinkAt < 0.13 ? 1 : 0;
                if (blink.Opacity != shut) blink.Opacity = shut;
            };
        }

        // ---------- the skyline: every window is a light of the spectrum, the sun is the volume ----------
        void BuildSkyline(Shape_ s)
        {
            var sun = s.One("sun"); var rise = new TranslateTransform();
            var disc = new Canvas { RenderTransform = rise };
            At(s.Canvas, disc, 0, 0);
            Wear(s, disc, "sun");
            var none = new Rectangle();
            var wave = At(disc, new Rectangle { Width = sun[2] * 2, Height = sun[2] * 2, RadiusX = sun[2], RadiusY = sun[2], Stroke = Brushes.White, StrokeThickness = 2, IsHitTestVisible = false }, sun[0] - sun[2], sun[1] - sun[2]);
            ShapeWheel(s, At(disc, new Ellipse { Width = sun[2] * 2, Height = sun[2] * 2, Fill = Brushes.Transparent, Cursor = Cursors.SizeNS }, sun[0] - sun[2], sun[1] - sun[2]), none, new Rectangle(), wave, sun[3]);
            Wear(s, s.Canvas, "base", "lit", "top");
            Window_(s);
            var beacons = s.All("beacon").Select(b => new Lamp(s.Canvas, b[0], b[1], 4, Halo(Color.FromRgb(255, 40, 46), 0.9), new SolidColorBrush(Color.FromRgb(255, 92, 92)))).ToArray();
            var v = s.One("volume");
            var number = At(s.Canvas, new TextBlock { Width = 110, TextAlignment = TextAlignment.Center, FontFamily = new FontFamily("Bahnschrift, Segoe UI"), FontWeight = FontWeights.Bold, FontSize = 16, Foreground = Solid("#FFE9D8E4"), Background = Brushes.Transparent, Cursor = Cursors.SizeNS }, v[0] - 55, v[1] - 10);
            TurnHand(number);

            var towers = s.All("tower").ToArray();
            var rows = new int[towers.Length]; var peak = new double[towers.Length]; var level = new double[towers.Length];
            // the towers behind the display only count what stands out above it
            var hidden = towers.Select(w => w[0] > s.ScreenX - 40 && w[0] + w[1] < s.ScreenX + s.ScreenW + 40 ? Math.Ceiling((w[2] + w[3] * w[4] - s.ScreenY + 22) / w[4]) : 0).ToArray();
            for (int i = 0; i < rows.Length; i++) rows[i] = -1;
            ShapeLayer lit = s.Layers["lit"], top = s.Layers["top"];
            int shown = -1; bool sang = false; double cutX = -1, cutY = -1;
            s.Move = (t, dt, playing) => {
                bool changed = playing != sang || lit.AtX != cutX || lit.AtY != cutY;
                sang = playing; cutX = lit.AtX; cutY = lit.AtY;
                for (int i = 0; i < towers.Length; i++)
                {
                    double value;
                    if (playing) { double at = i * 31.0 / (towers.Length - 1); int b = (int)at; value = analyzer.Level[b] + (analyzer.Level[Math.Min(31, b + 1)] - analyzer.Level[b]) * (at - b); }
                    else value = 0.22 + 0.10 * Math.Sin(t * 0.5 + i * 1.9);         // the night without music: some are still up
                    Follow(ref level[i], value, dt, 45, 9);
                    int n = (int)Math.Round(hidden[i] + Math.Max(0, Math.Min(1, level[i])) * (towers[i][3] - hidden[i]));
                    if (n != rows[i]) { rows[i] = n; changed = true; }
                }
                if (changed)
                {
                    Geometry on = new StreamGeometry(), upper = new StreamGeometry();
                    using (var a = ((StreamGeometry)on).Open())
                    using (var b = ((StreamGeometry)upper).Open())
                        for (int i = 0; i < towers.Length; i++)
                        {
                            double foot = towers[i][2] + towers[i][3] * towers[i][4] - 4, high = foot - rows[i] * towers[i][4];
                            if (rows[i] == 0) continue;
                            Box(a, towers[i][0] - lit.AtX, high + (playing ? towers[i][4] : 0) - lit.AtY, towers[i][1], foot - high - (playing ? towers[i][4] : 0));
                            if (playing) Box(b, towers[i][0] - top.AtX, high - top.AtY, towers[i][1], towers[i][4]);
                        }
                    on.Freeze(); upper.Freeze();
                    lit.Picture.Clip = on; top.Picture.Clip = upper;
                }
                double up = Math.Round((1 - volumeShown) * sun[3] * 2) / 2;
                if (rise.Y != up) rise.Y = up;
                Shine(disc, quiet ? 0.35 : 1);
                for (int i = 0; i < beacons.Length; i++) beacons[i].Set(0.12 + 0.88 * Math.Pow(Math.Max(0, Math.Sin(t * 2.1 - i * 1.4)), 2));
                int now = quiet ? -2 : (int)Math.Round(volumeShown * 100);
                if (now != shown) { shown = now; number.Text = quiet ? T("MUTE|STUMM") : "VOL  " + now; }
            };
        }

        static void Box(StreamGeometryContext c, double x, double y, double w, double h)
        {
            if (h <= 0) return;
            c.BeginFigure(new Point(x, y), true, true);
            c.LineTo(new Point(x + w, y), false, false); c.LineTo(new Point(x + w, y + h), false, false); c.LineTo(new Point(x, y + h), false, false);
        }

        // ---------- wearing one ----------
        void MoveShape(double t, double dt, bool playing)
        {
            volumeShown = Math.Max(0, Math.Min(1, (gripTurn.Angle + 135) / 270));
            if (worn != null && !settings.Mini && worn.Ready) worn.Move(t, dt, playing);
        }

        // The keys that are moved from elsewhere (light of the play key, arrow keys ...) are those on the screen.
        void TakeKeys()
        {
            if (classicKeys == null) classicKeys = new[] { prevKey, playKey, nextKey, shuffleKey, repeatKey, pinKey, knobKey };
            var names = new[] { "prev", "play", "next", "shuffle", "repeat", "pin" };
            var k = new KeyCap[7];
            for (int i = 0; i < 7; i++)
            {
                k[i] = classicKeys[i];
                if (worn == null) continue;
                if (i == 6) k[i] = worn.Wheel; else if (worn.Keys.ContainsKey(names[i])) k[i] = worn.Keys[names[i]];
            }
            prevKey = k[0]; playKey = k[1]; nextKey = k[2]; shuffleKey = k[3]; repeatKey = k[4]; pinKey = k[5]; knobKey = k[6];
        }

        void SetShape(int n, bool announce)
        {
            if (closingAt >= 0 || WindowState != WindowState.Normal && !demo) return;
            n = (n % ShapeNames.Length + ShapeNames.Length) % ShapeNames.Length;
            if (n == settings.Shape && !settings.Mini) return;
            var before = new ScreenRect();
            bool stands = !demo && GetWindowRect(Handle, out before), fromMini = settings.Mini;
            NotePlace();
            settings.Shape = n; settings.Mini = false;
            ChangeClothes();
            if (stands && !fromMini)
            {
                // the new housing stands where the old one stood: same middle, and all of it on the screen
                ScreenRect box; GetWindowRect(Handle, out box);
                int w = box.Right - box.Left, h = box.Bottom - box.Top, mx = (before.Left + before.Right) / 2, my = (before.Top + before.Bottom) / 2;
                var work = WorkArea(mx, my);
                SetWindowPos(Handle, IntPtr.Zero, Math.Max(work.Left, Math.Min(work.Right - w, mx - w / 2)), Math.Max(work.Top, Math.Min(work.Bottom - h, my - h / 2)), 0, 0, 0x0015);
                NotePlace();
            }
            else if (stands) Place();
            StayOnTop();
            if (!demo) settings.Save();
            if (announce) Say(T(ShapeNames[n]).ToUpperInvariant());
        }

        // Everything the mouse was doing ends, the display moves over, the new housing comes up.
        void ChangeClothes()
        {
            knobHeld = resizing = false;
            foreach (var key in keys) key.Pressed = key.Hover = false;
            pillSeen = -10; pillLight = 0; pill.Opacity = 0; pill.IsHitTestVisible = false;
            Dress();
            if (!demo) { Stage.Opacity = 0; shownAt = -1; seenBefore = -1; }
            SetScale(Grown, false);
            Sharpen();
            UpdateLayout();
        }

        // The pictures in exactly the size they have on the screen.
        void SharpenShape(Shape_ s, double k, int mine)
        {
            Action work = () => {
                var done = new List<Tuple<ShapeLayer, BitmapSource, double, double>>();
                using (var zip = new ZipArchive(ShapeFile(s.File), ZipArchiveMode.Read))
                    foreach (var layer in s.Layers.Values)
                    {
                        if (mine != sharpTurn) return;
                        var bytes = new MemoryStream();
                        using (var part = zip.GetEntry(layer.Name + ".png").Open()) part.CopyTo(bytes);
                        bytes.Position = 0;
                        var plate = Plate.From(BitmapFrame.Create(bytes, BitmapCreateOptions.None, BitmapCacheOption.OnLoad));
                        int x = (int)Math.Floor(layer.X * k), y = (int)Math.Floor(layer.Y * k);
                        if (k < 2) plate = plate.Shrink(k / 2, (int)Math.Ceiling((layer.X + layer.W) * k) - x, (int)Math.Ceiling((layer.Y + layer.H) * k) - y, x - layer.X * k, y - layer.Y * k);
                        done.Add(Tuple.Create(layer, plate.Picture(), x / k, y / k));
                    }
                Action show = () => {
                    if (mine != sharpTurn) return;
                    foreach (var d in done) { Fit(d.Item1.Picture, d.Item2, k); d.Item1.AtX = d.Item3; d.Item1.AtY = d.Item4; Canvas.SetLeft(d.Item1.Picture, d.Item3); Canvas.SetTop(d.Item1.Picture, d.Item4); }
                    s.Ready = true;
                };
                if (demo) show(); else Dispatcher.BeginInvoke(show);
            };
            if (demo) work(); else System.Threading.ThreadPool.QueueUserWorkItem(x => work());
        }
    }
}
