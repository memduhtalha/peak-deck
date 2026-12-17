// How the radio feels: keys that sink in and glow, the click of a key, a knob with some weight.
using System;
using System.IO;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace RetroDeck
{
    // One key of the faceplate. The frame loop moves everything by calling Step.
    class KeyCap
    {
        readonly UIElement down;            // the same key, pressed
        readonly Rectangle shine, wave; // light in the gap, and a ring of light that runs outwards
        readonly ScaleTransform grow = new ScaleTransform(1, 1);
        double depth, light, ripple = 1, flashLeft;
        public bool Pressed, Hover;
        public bool Remote;             // held from the phone: no mouse button is down
        public double Rest;             // light when nobody touches the key
        public Action<double> Held;     // called every frame while the mouse holds the key, with the seconds so far
        public double PressedAt, UpFor;

        // Keys that do something else when held: a ring of light fills around them until it happens.
        Rectangle ring;
        double holdAfter, heldFor, perimeter, ringLight;

        public void HoldRing(Rectangle around, double after)
        {
            ring = around; holdAfter = after;
            double w = around.Width, h = around.Height, r = Math.Min(around.RadiusX, Math.Min(w, h) / 2);
            perimeter = 2 * (w - 2 * r) + 2 * (h - 2 * r) + 2 * Math.PI * r;
            ring.Opacity = 0;
        }

        void StepRing(double dt)
        {
            if (ring == null) return;
            heldFor = Pressed ? heldFor + dt : 0;
            double part = Math.Max(0, Math.Min(1, (heldFor - 0.12) / (holdAfter - 0.12)));
            if (Pressed && heldFor > 0.12)
            {
                ringLight = part >= 1 ? Math.Max(0, 1 - (heldFor - holdAfter) / 0.5) : 0.9;          // full: a short flash, then it fades
                double unit = ring.StrokeThickness <= 0 ? 1 : ring.StrokeThickness;
                ring.StrokeDashArray = new DoubleCollection { perimeter * part / unit, perimeter / unit + 1 };
            }
            else ringLight = Math.Max(0, ringLight - dt * 6);
            ring.Opacity = ringLight;
        }

        public KeyCap(UIElement down, Rectangle shine, Rectangle wave, double rest)
        {
            this.down = down; this.shine = shine; this.wave = wave;
            Rest = light = rest;
            down.Opacity = 0;
            shine.Opacity = rest;
            wave.Opacity = 0;
            wave.RenderTransformOrigin = new Point(0.5, 0.5);
            wave.RenderTransform = grow;
        }

        public void Ripple() { ripple = 0; }

        // The key moves by itself, for keyboard shortcuts.
        public void Flash() { flashLeft = 0.12; Ripple(); }

        public void Step(double dt)
        {
            StepRing(dt);
            flashLeft -= dt;
            bool sunk = Pressed || flashLeft > 0;
            // goes down fast and comes back a little slower, like a key with a spring
            Move(ref depth, sunk ? 1 : 0, sunk ? 70 : 16, dt, down);
            Move(ref light, Hover || sunk ? 1 : Rest, 14, dt, shine);
            if (ripple < 1)
            {
                ripple = Math.Min(1, ripple + dt / 0.42);
                double k = 1 - (1 - ripple) * (1 - ripple);
                grow.ScaleX = 1 + 0.30 * k * Math.Min(1, wave.Height / wave.Width);
                grow.ScaleY = 1 + 0.30 * k;
                wave.Opacity = 0.75 * (1 - ripple);
            }
        }

        // without a frame loop (test pictures)
        public void Jump() { depth = Pressed ? 1 : 0; light = Hover ? 1 : Rest; down.Opacity = depth; shine.Opacity = light; }

        static void Move(ref double value, double target, double speed, double dt, UIElement shown)
        {
            if (value == target) return;
            value += (target - value) * (1 - Math.Exp(-dt * speed));
            if (Math.Abs(value - target) < 0.01) value = target;
            shown.Opacity = value;
        }
    }

    // Short quiet clicks, made here so that no sound files are needed.
    static class Clicks
    {
        // quiet, normal, loud; normal stays audible above music
        static readonly double[] Loud = { 0.3, 0.65, 1.2 };
        static readonly SoundPlayer[] down = Set(0.024, 1500, 1), up = Set(0.016, 2300, 0.6), tick = Set(0.010, 2700, 0.5);
        public static bool On = true;
        public static int Level = 2;

        static SoundPlayer[] Set(double seconds, double pitch, double part) { return Array.ConvertAll(Loud, l => Make(seconds, pitch, l * part, 1)); }

        public static void Down() { Play(down); }
        public static void Up() { Play(up); }
        public static void Tick() { Play(tick); }

        static void Play(SoundPlayer[] sounds)
        {
            if (!On) return;
            try { sounds[Math.Max(1, Math.Min(3, Level)) - 1].Play(); }
            catch (Exception) { On = false; }       // no sound device: stay silent
        }

        static SoundPlayer Make(double seconds, double pitch, double loud, int seed)
        {
            const int rate = 44100;
            int count = (int)(rate * seconds * 2.5);
            var random = new Random(seed);
            var stream = new MemoryStream();
            var w = new BinaryWriter(stream);
            w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + count * 2); w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(count * 2);
            for (int i = 0; i < count; i++)
            {
                double t = i / (double)rate, fade = Math.Exp(-t / seconds * 4);
                double v = Math.Sin(2 * Math.PI * pitch * t) * 0.55 + Math.Sin(2 * Math.PI * pitch * 0.31 * t) * 0.6 + (random.NextDouble() - 0.5) * 0.7 * Math.Exp(-t / seconds * 12);
                w.Write((short)(Math.Max(-1, Math.Min(1, v * fade * loud)) * 32000));
            }
            stream.Position = 0;
            var player = new SoundPlayer(stream);
            player.Load();
            return player;
        }
    }
}
