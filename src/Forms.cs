// The shapes of the radio. All have the same parts on the same stage; a shape only says where they are.
// The pictures come from tools/faceplate.py (the first one) and tools/din.py (the car radio).
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace RetroDeck
{
    partial class Deck
    {
        class Form
        {
            public string Ending;               // of the pictures all housings of this shape share: glass-din.png, mask-din.png
            public Point Screen, Knob;
            public Rect Pull;                   // the corner to drag for the size
            public Transform Lines;             // where its three strokes are
            public Point Fps;
            public double[,] Keys;              // middle, half width, half height, radius of the corners, gap; in the order of BuildFaceplate()
        }

        static double[,] Box(params double[] k)     // left, top, right, bottom, radius
        {
            var all = new double[k.Length / 5, 6];
            for (int i = 0; i < k.Length / 5; i++)
            {
                all[i, 0] = (k[i * 5] + k[i * 5 + 2]) / 2; all[i, 1] = (k[i * 5 + 1] + k[i * 5 + 3]) / 2;
                all[i, 2] = (k[i * 5 + 2] - k[i * 5]) / 2; all[i, 3] = (k[i * 5 + 3] - k[i * 5 + 1]) / 2;
                all[i, 4] = k[i * 5 + 4]; all[i, 5] = 2;
            }
            return all;
        }

        static double[,] Pill(params double[] k)    // middle, half width, half height
        {
            var all = new double[k.Length / 4, 6];
            for (int i = 0; i < k.Length / 4; i++)
            {
                for (int n = 0; n < 4; n++) all[i, n] = k[i * 4 + n];
                all[i, 4] = all[i, 3]; all[i, 5] = all[i, 3] < 14 ? 1.6 : 3.2;
            }
            return all;
        }

        static readonly Form[] AllForms = {
            new Form { Ending = "", Screen = new Point(306, 79.5), Knob = new Point(166, 184), Pull = new Rect(1122, 352, 76, 60), Lines = Transform.Identity, Fps = new Point(900, 62),
                Keys = Pill(136, 337, 26, 26,  212, 367, 26, 26,  276, 367, 20, 20,  355, 367, 45, 21,  452, 367, 35, 35,  549, 367, 45, 21,  628, 367, 20, 20,  680, 367, 20, 20,
                            779, 367, 57, 21,  905, 367, 57, 21,  1031, 367, 57, 21,  1127, 61, 9, 9,  1151, 79, 9, 9) },
            new Form { Ending = "-din", Screen = new Point(290, 92.5), Knob = new Point(152, 180), Pull = new Rect(1182, 396, 44, 30), Lines = new MatrixTransform(0.6, 0, 0, 0.6, 506.5, 185), Fps = new Point(900, 303),
                Keys = Box(52, 330, 144, 388, 11,  152, 330, 244, 388, 11,  1138, 253, 1196, 317, 9,  262, 330, 380, 388, 11,  388, 330, 536, 388, 11,  544, 330, 662, 388, 11,
                           1138, 324, 1196, 388, 9,  1138, 180, 1196, 246, 9,  680, 330, 814, 388, 11,  822, 330, 956, 388, 11,  964, 330, 1098, 388, 11,  1138, 96, 1196, 124, 7,  1138, 130, 1196, 158, 7) } };

        Form form = AllForms[0];                   // the one that is on the screen now
        readonly List<UIElement> knobParts = new List<UIElement>();
        Ellipse cornerHand;

        static void Shape_(Rectangle r, double cx, double cy, double w, double h, double radius)
        {
            r.Width = w * 2; r.Height = h * 2; r.RadiusX = r.RadiusY = radius;
            Canvas.SetLeft(r, cx - w); Canvas.SetTop(r, cy - h);
        }

        // Puts everything where this shape has it. The pictures of the pressed keys are cut anew by Sharpen().
        void TakeForm(Form to)
        {
            if (form == to) return;
            double dx = to.Knob.X - form.Knob.X, dy = to.Knob.Y - form.Knob.Y;
            foreach (var part in knobParts) { Canvas.SetLeft(part, Canvas.GetLeft(part) + dx); Canvas.SetTop(part, Canvas.GetTop(part) + dy); }
            form = to;
            for (int i = 0; i < downPictures.Count; i++) LayKey(downPictures[i], to.Keys, i);
            if (!settings.Mini) foreach (var part in new UIElement[] { screenPicture, glow }) { Canvas.SetLeft(part, to.Screen.X); Canvas.SetTop(part, to.Screen.Y); }
            cornerLines.RenderTransform = cornerLip.RenderTransform = to.Lines;
            cornerHand.Width = to.Pull.Width; cornerHand.Height = to.Pull.Height;
            Canvas.SetLeft(cornerHand, to.Pull.X); Canvas.SetTop(cornerHand, to.Pull.Y);
            Canvas.SetLeft(fpsText, to.Fps.X); Canvas.SetTop(fpsText, to.Fps.Y);
        }

        static void LayKey(DownKey d, double[,] k, int i)
        {
            double cx = k[i, 0], cy = k[i, 1], gap = k[i, 5], w = k[i, 2] + gap, h = k[i, 3] + gap, r = k[i, 4] + gap;
            d.Part = new Int32Rect((int)((cx - w - 2) * 2), (int)((cy - h - 2) * 2), (int)((w + 2) * 4), (int)((h + 2) * 4));
            d.Shape = new Rect(cx - w, cy - h, w * 2, h * 2);
            d.Radius = r;
            double more = k[i, 3] < 14 ? 3.5 : 0;       // the small keys are easier to hit than they look
            Shape_(d.Shine, cx, cy, w - 0.5, h - 0.5, r);
            Shape_(d.Wave, cx, cy, w, h, r);
            Shape_(d.Face, cx, cy, w + more, h + more, r + more);
            Shape_(d.Ring, cx, cy, w + 1, h + 1, r + 1);
            d.Key.HoldRing(d.Ring, d.HoldAfter);
        }
    }
}
