// Crisp keys at every size: the pictures of the faceplate are shrunk here to exactly the pixels they
// cover on the screen. Left to Windows, they are stretched a second time and the lettering gets soft.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace RetroDeck
{
    // A picture as plain numbers: four bytes per dot, colours already multiplied with the strength.
    class Plate
    {
        public int W, H;
        public byte[] Data;

        public static Plate From(BitmapSource source)
        {
            var flat = new FormatConvertedBitmap(source, PixelFormats.Pbgra32, null, 0);
            var p = new Plate { W = flat.PixelWidth, H = flat.PixelHeight };
            p.Data = new byte[p.W * p.H * 4];
            flat.CopyPixels(p.Data, p.W * 4, 0);
            return p;
        }

        // A housing: its colours, and the outline all housings share (see tools/pack.py).
        public static Plate Housing(BitmapSource colours, BitmapSource outline)
        {
            var flat = new FormatConvertedBitmap(colours, PixelFormats.Bgr32, null, 0);
            var mask = new FormatConvertedBitmap(outline, PixelFormats.Gray8, null, 0);
            var p = new Plate { W = flat.PixelWidth, H = flat.PixelHeight };
            var data = p.Data = new byte[p.W * p.H * 4];
            var a = new byte[p.W * p.H];
            flat.CopyPixels(data, p.W * 4, 0);
            mask.CopyPixels(a, p.W, 0);
            int w = p.W;
            Parallel.For(0, p.H, y => {
                for (int i = y * w, at = i * 4, end = i + w; i < end; i++, at += 4)
                {
                    int s = a[i];
                    if (s < 255) for (int c = 0; c < 3; c++) data[at + c] = (byte)((data[at + c] * s + 127) / 255);
                    data[at + 3] = (byte)s;
                }
            });
            return p;
        }

        public BitmapSource Picture()
        {
            var b = BitmapSource.Create(W, H, 96, 96, PixelFormats.Pbgra32, null, Data, W * 4);
            b.Freeze();
            return b;
        }

        // For each new dot: which old ones count, and how much (Lanczos).
        static void Weights(int from, double scale, int to, out int[] start, out float[][] weight)
        {
            start = new int[to]; weight = new float[to][];
            double step = 1 / scale, reach = 3 * Math.Max(1, step);
            for (int i = 0; i < to; i++)
            {
                double middle = (i + 0.5) * step - 0.5, sum = 0;
                int a = Math.Max(0, (int)Math.Ceiling(middle - reach)), b = Math.Min(from - 1, (int)Math.Floor(middle + reach));
                if (b < a) a = b = Math.Max(0, Math.Min(from - 1, (int)middle));
                var w = new float[b - a + 1];
                for (int n = a; n <= b; n++)
                {
                    double x = (n - middle) / Math.Max(1, step) * Math.PI;
                    w[n - a] = (float)(Math.Abs(x) < 1e-6 ? 1 : 3 * Math.Sin(x) * Math.Sin(x / 3) / (x * x));
                    sum += w[n - a];
                }
                for (int n = 0; n < w.Length; n++) w[n] = (float)(w[n] / sum);
                start[i] = a; weight[i] = w;
            }
        }

        public Plate Shrink(double scale, int w, int h)
        {
            int[] sx, sy; float[][] wx, wy;
            Weights(W, scale, w, out sx, out wx);
            Weights(H, scale, h, out sy, out wy);
            var rows = new float[H][];
            Parallel.For(0, H, y => {
                var row = new float[w * 4];
                int line = y * W * 4;
                for (int x = 0; x < w; x++)
                {
                    float b = 0, g = 0, r = 0, a = 0;
                    var weight = wx[x];
                    for (int n = 0, at = line + sx[x] * 4; n < weight.Length; n++, at += 4) { float k = weight[n]; b += Data[at] * k; g += Data[at + 1] * k; r += Data[at + 2] * k; a += Data[at + 3] * k; }
                    row[x * 4] = b; row[x * 4 + 1] = g; row[x * 4 + 2] = r; row[x * 4 + 3] = a;
                }
                rows[y] = row;
            });
            var result = new Plate { W = w, H = h, Data = new byte[w * h * 4] };
            Parallel.For(0, h, y => {
                var sum = new float[w * 4];
                var weight = wy[y];
                for (int n = 0; n < weight.Length; n++) { float k = weight[n]; var row = rows[sy[y] + n]; for (int x = 0; x < sum.Length; x++) sum[x] += row[x] * k; }
                int line = y * w * 4;
                for (int x = 0; x < sum.Length; x += 4)
                {
                    float a = Math.Max(0, Math.Min(255, sum[x + 3]));
                    result.Data[line + x + 3] = (byte)(a + 0.5f);
                    for (int c = 0; c < 3; c++) result.Data[line + x + c] = (byte)(Math.Max(0, Math.Min(a, sum[x + c])) + 0.5f);
                }
            });
            return result;
        }
    }

    partial class Deck
    {
        // a pressed key: its piece of the second picture, in dots of the original (twice the size)
        class DownKey
        {
            public Image Picture; public Int32Rect Part; public Rect Shape; public double Radius, HoldAfter;
            public System.Windows.Shapes.Rectangle Shine, Wave, Face, Ring;
            public KeyCap Key;
        }

        Image glassPicture;
        DispatcherTimer sharpTimer;
        int sharpTurn;

        // Wait until the size stays.
        void SharpenSoon()
        {
            if (demo) { Sharpen(); return; }
            if (sharpTimer == null)
            {
                sharpTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(140) };
                sharpTimer.Tick += (s, e) => { sharpTimer.Stop(); Sharpen(); };
            }
            sharpTimer.Stop();
            sharpTimer.Start();
        }

        static string OutlineOf(Finish look) { return look.Sky ? "-sky" : AllForms[look.Shape].Ending; }        // with a window, see Sky.cs
        static Plate Housing(string file, string kind) { return Plate.Housing(Picture(file + ".jpg"), Picture("mask" + kind + ".png")); }

        void Sharpen()
        {
            int mine = ++sharpTurn;
            var from = PresentationSource.FromVisual(this);
            double k = Factor * (from != null && from.CompositionTarget != null ? from.CompositionTarget.TransformToDevice.M11 : 1);
            if (k > 1.9) k = 2;                     // the originals
            var look = Finishes[settings.Finish];
            int w = (int)Math.Ceiling(StageW * k), h = (int)Math.Ceiling(StageH * k);
            if (settings.Mini)
            {
                Action slim = () => {
                    var pictures = new BitmapSource[2];
                    for (int i = 0; i < 2; i++)
                    {
                        var plate = i == 1 ? Plate.From(Picture("mini-glass.png")) : settings.MiniKeys ? Housing("minikeys-" + look.File, "-minikeys") : Housing("mini-" + look.File, "-mini");
                        pictures[i] = (k < 2 ? plate.Shrink(k / 2, w, i == 0 ? h : (int)Math.Ceiling(MiniSlimH * k)) : plate).Picture();
                    }
                    Action wear = () => { if (mine == sharpTurn) { Fit(miniFace, pictures[0], k); Fit(miniGlass, pictures[1], k); } };
                    if (demo) wear(); else Dispatcher.BeginInvoke(wear);
                };
                if (demo) slim(); else ThreadPool.QueueUserWorkItem(x => { slim(); Tidy(mine); });
                return;
            }
            Action work = () => {
                var shape = AllForms[look.Shape];
                var names = new[] { look.File, look.File + "-down", "glass" + shape.Ending + ".png", "letters" + shape.Ending + ".png" };
                var plates = new Plate[names.Length];
                for (int i = 0; i < names.Length; i++)
                {
                    if (i == 3 && !look.Lit) continue;
                    plates[i] = i == 0 ? Housing(names[i], OutlineOf(look)) : i == 1 ? Housing(names[i], shape.Ending + "-down") : Plate.From(Picture(names[i]));
                    if (k < 2) plates[i] = plates[i].Shrink(k / 2, w, h);
                }
                var glows = new BitmapSource[lights.Length];         // see Live.cs
                if (look.Live && settings.Live)
                    for (int i = 0; i < (look.Sky ? 2 : 3); i++) { var plate = Plate.From(Picture(look.File + "-light" + i + ".png")); glows[i] = (k < 2 ? plate.Shrink(k / 2, w, h) : plate).Picture(); }
                var above = look.Sky ? new[] { Picture(look.File + "-disk0.jpg"), Picture(look.File + "-disk1.jpg") } : null;
                if (above != null) foreach (var disk in above) disk.Freeze();
                BitmapSource face = plates[0].Picture(), down = plates[1].Picture(), glass = plates[2].Picture();
                Action show = () => {
                    if (mine != sharpTurn) return;
                    TakeForm(shape);
                    Fit(facePicture, face, k); Fit(glassPicture, glass, k);
                    for (int i = 0; i < glows.Length; i++) if (glows[i] == null) lights[i].Source = null; else Fit(lights[i], glows[i], k);
                    livedAt = -1;
                    OpenSky(above);
                    foreach (var d in downPictures)
                    {
                        int x0 = (int)Math.Floor(d.Part.X / 2.0 * k), y0 = (int)Math.Floor(d.Part.Y / 2.0 * k);
                        int x1 = Math.Min(w, (int)Math.Ceiling((d.Part.X + d.Part.Width) / 2.0 * k)), y1 = Math.Min(h, (int)Math.Ceiling((d.Part.Y + d.Part.Height) / 2.0 * k));
                        Fit(d.Picture, new CroppedBitmap(down, new Int32Rect(x0, y0, x1 - x0, y1 - y0)), k);
                        Canvas.SetLeft(d.Picture, x0 / k); Canvas.SetTop(d.Picture, y0 / k);
                        d.Picture.Clip = new RectangleGeometry(new Rect(d.Shape.X - x0 / k, d.Shape.Y - y0 / k, d.Shape.Width, d.Shape.Height), d.Radius, d.Radius);
                    }
                    letterPlate = plates[3]; letterScale = k;
                    PaintLetters();
                };
                if (demo) show(); else Dispatcher.BeginInvoke(show);
            };
            if (demo) work(); else ThreadPool.QueueUserWorkItem(x => { work(); Tidy(mine); });
        }

        // The large originals are not needed any more: 100 MB and more that Windows would otherwise keep for minutes.
        void Tidy(int mine)
        {
            Thread.Sleep(1200);                     // the new pictures are on the radio by now
            if (mine != sharpTurn) return;          // the size changed again
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        // One dot of the picture is one dot of the screen.
        static void Fit(Image picture, BitmapSource source, double k)
        {
            picture.Source = source;
            picture.Width = source.PixelWidth / k;
            picture.Height = source.PixelHeight / k;
        }

        Plate letterPlate;
        double letterScale = 1;

        // The lit lettering of the dark housing, in the colour of the display.
        void PaintLetters()
        {
            letters.Visibility = Finishes[settings.Finish].Lit ? Visibility.Visible : Visibility.Hidden;
            var shape = letterPlate;
            if (!Finishes[settings.Finish].Lit || shape == null) return;
            var pixels = new byte[shape.Data.Length];
            var c = light.Color;
            for (int i = 0; i < pixels.Length; i += 4)
            {
                int a = shape.Data[i];
                if (a == 0) continue;
                // the letters themselves burn a little whiter than their glow
                int white = Math.Max(0, a - 150) * 110 / 105;
                pixels[i] = (byte)((c.B + (255 - c.B) * white / 255) * a / 255); pixels[i + 1] = (byte)((c.G + (255 - c.G) * white / 255) * a / 255);
                pixels[i + 2] = (byte)((c.R + (255 - c.R) * white / 255) * a / 255); pixels[i + 3] = (byte)a;
            }
            Fit(letters, new Plate { W = shape.W, H = shape.H, Data = pixels }.Picture(), letterScale);
        }
    }
}
