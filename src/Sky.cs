// The galaxy behind the window of its housing: it turns slowly, its colours drift between blue and rose, and now and
// then a shooting star passes. The housing in front has a hole where the front was (tools/night.py, tools/lights.py).
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace RetroDeck
{
    partial class Deck
    {
        const double DiskReach = 830, DiskTurn = 150;      // half its width; seconds for one turn
        static readonly Point DiskMiddle = new Point(DeckW * 0.535, DeckH * 0.675);       // these numbers and the tilt below: see Galaxy in tools/night.py
        readonly Canvas sky = new Canvas { Width = DeckW, Height = DeckH, IsHitTestVisible = false, Visibility = Visibility.Hidden };
        readonly Image[] disks = new Image[2];
        readonly RotateTransform diskTurn = new RotateTransform();
        readonly Comet[] comets = new Comet[2];
        readonly Random skyDice = new Random();
        double skyAt = -1, cometAt = -1, diskAngle = 0;

        class Comet
        {
            public Canvas Body;
            public readonly ScaleTransform Size = new ScaleTransform();
            public readonly RotateTransform Turn = new RotateTransform();
            public readonly TranslateTransform Way = new TranslateTransform();
            public double From = -1, Lasts, X, Y, Dx, Dy;
        }

        void BuildSky()
        {
            sky.Clip = Geometry.Parse("M1206,224 1207,262 1206,301 1196,339 1174,372 1138,400 1081,415 1010,416 955,417 911,418 874,419 843,419 816,420 792,420 771,420 751,420 733,420 717,420 702,421 687,421 673,421 659,421 646,421 633,421 620,420 607,421 594,421 581,421 567,421 553,421 538,421 523,420 507,420 489,420 469,420 448,420 424,420 397,419 366,419 329,418 285,417 230,416 167,412 120,394 84,368 58,336 41,300 34,262 33,224 34,186 41,148 58,112 84,80 120,54 167,36 230,32 285,31 329,30 366,29 397,29 424,28 448,28 469,28 489,28 507,28 523,28 538,27 553,27 567,27 581,27 594,27 607,27 620,27 633,27 646,27 659,27 673,27 687,27 702,27 717,28 733,28 751,28 771,28 792,28 816,28 843,29 874,29 911,30 955,31 1010,32 1081,33 1138,48 1174,76 1196,109 1206,147 1207,186 Z");
            sky.Background = Solid("#020208");
            for (int i = 0; i < disks.Length; i++)
            {
                var disk = disks[i] = new Image { Width = DiskReach * 2, Height = DiskReach * 2, Stretch = Stretch.Fill, RenderTransformOrigin = new Point(0.5, 0.5) };
                RenderOptions.SetBitmapScalingMode(disk, BitmapScalingMode.LowQuality);         // the graphics card turns it
                disk.RenderTransform = new TransformGroup { Children = { diskTurn, new ScaleTransform(1, 0.5), new RotateTransform(9) } };
                Canvas.SetLeft(disk, DiskMiddle.X - DiskReach); Canvas.SetTop(disk, DiskMiddle.Y - DiskReach);
                sky.Children.Add(disk);
            }
            for (int i = 0; i < comets.Length; i++)
            {
                var c = comets[i] = new Comet { Body = new Canvas { Opacity = 0 } };
                var tail = new Rectangle { Width = 150, Height = 2.6, RadiusX = 1.3, RadiusY = 1.3, Fill = new LinearGradientBrush(Color.FromArgb(0, 150, 180, 255), Color.FromRgb(240, 246, 255), 0) };
                Canvas.SetLeft(tail, -150); Canvas.SetTop(tail, -1.3);
                var head = new Ellipse { Width = 18, Height = 18, Fill = new RadialGradientBrush { GradientStops = { new GradientStop(Colors.White, 0), new GradientStop(Color.FromArgb(150, 200, 220, 255), 0.22), new GradientStop(Color.FromArgb(0, 160, 190, 255), 1) } } };
                Canvas.SetLeft(head, -9); Canvas.SetTop(head, -9);
                c.Body.Children.Add(tail); c.Body.Children.Add(head);
                c.Body.RenderTransform = new TransformGroup { Children = { c.Size, c.Turn, c.Way } };
                sky.Children.Add(c.Body);
            }
            deck.Children.Insert(0, sky);
        }

        // The pictures of the disk are only in memory while this housing is on.
        void OpenSky(BitmapSource[] pictures)
        {
            for (int i = 0; i < disks.Length; i++) disks[i].Source = pictures == null ? null : pictures[i];
            sky.Visibility = pictures == null ? Visibility.Hidden : Visibility.Visible;
            if (!settings.Live) { disks[1].Opacity = 0; foreach (var c in comets) { c.From = -1; c.Body.Opacity = 0; } }
        }

        void FollowSky(double t)
        {
            if (sky.Visibility != Visibility.Visible || settings.Mini || unseen || !settings.Live || t - skyAt < 1 / 31.0) return;
            double dt = skyAt < 0 ? 0 : Math.Min(0.1, t - skyAt);
            skyAt = t;
            diskAngle = (diskAngle + dt * 360 / DiskTurn) % 360;
            diskTurn.Angle = -diskAngle;                    // the arms trail behind
            disks[1].Opacity = 0.8 * Soft(Wave(t, 44, 0.75));
            if (cometAt < 0) cometAt = t + 2;
            if (t > cometAt)
            {
                cometAt = t + (skyDice.Next(5) == 0 ? 0.5 : 4 + 6 * skyDice.NextDouble());      // sometimes two, one after the other
                var free = Array.Find(comets, c => c.From < 0);
                if (free != null) FlyComet(free, t);
            }
            foreach (var c in comets)
            {
                if (c.From < 0) continue;
                double p = (t - c.From) / c.Lasts;
                if (p >= 1) { c.From = -1; c.Body.Opacity = 0; continue; }
                c.Way.X = c.X + c.Dx * p; c.Way.Y = c.Y + c.Dy * p;
                c.Body.Opacity = Math.Min(1, p / 0.15) * Math.Min(1, (1 - p) / 0.45);
            }
        }

        // It flies where the window is not covered: above the keys, above the knob or down the right side.
        void FlyComet(Comet c, double t)
        {
            Func<double, double, double> any = (a, b) => a + (b - a) * skyDice.NextDouble();
            int where = skyDice.Next(10);
            double slope, length;
            if (where < 6) { c.X = any(210, 660); c.Y = any(319, 326); slope = any(1.5, 4); length = any(360, 480); }        // between display and keys
            else if (where < 8) { c.X = any(80, 120); c.Y = any(44, 58); slope = any(4, 9); length = any(170, 200); }         // above the knob
            else { c.X = any(1140, 1165); c.Y = any(90, 130); slope = any(76, 86); length = any(230, 280); }
            c.Dx = length * Math.Cos(slope * Math.PI / 180); c.Dy = length * Math.Sin(slope * Math.PI / 180);
            c.From = t; c.Lasts = any(1.0, 1.6);
            c.Size.ScaleX = c.Size.ScaleY = any(0.95, 1.4);
            c.Turn.Angle = slope;
        }
    }
}
