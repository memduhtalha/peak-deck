// The soft change of stations: the old one plays on until the new one is heard, then they cross. On the
// display a tuner scale glides from one name to the other.
using System;

namespace RetroDeck
{
    public partial class Radio
    {
        const double Patience = 10;             // seconds; after that we stay with the old station
        Station before;                         // what played until now
        Feed parting;                           // ... and where its sound comes from
        bool returning;                         // nothing to see then, the sound does not change
        DateTime tunedAt, tonedAt;              // the change began; the new station was heard

        void Leave() { if (parting != null) parting.Close(); parting = null; }

        void WatchTuning(DateTime now)
        {
            if (tunedAt == DateTime.MinValue) return;
            if (tonedAt == DateTime.MinValue && sound.Sounding && !sound.Waiting) tonedAt = now;
            if (tonedAt != DateTime.MinValue) { if ((now - tonedAt).TotalSeconds > 4) { Leave(); before = null; tunedAt = DateTime.MinValue; } }
            else if (before != null && sound.Carrying && (now - tunedAt).TotalSeconds > Patience) GiveUp();
        }

        // The new station does not answer: back to the one that is still playing.
        void GiveUp()
        {
            var back = before;
            Message = "NO ANSWER, GOING BACK|KEINE ANTWORT, ZURÜCK";
            Play(back);
            returning = true;
            before = null;                      // if that fails too, there is nothing to go back to
            Save();
        }

        // 0 = at the old station, 1 = at the new one, -1 = nothing to show.
        public double Tuning
        {
            get
            {
                if (!playing || returning || tunedAt == DateTime.MinValue) return -1;
                var now = DateTime.UtcNow;
                double wait = ((tonedAt == DateTime.MinValue ? now : tonedAt) - tunedAt).TotalSeconds, at = 0.7 * (1 - Math.Exp(-wait * 1.5));
                if (tonedAt == DateTime.MinValue) return at;
                double part = (now - tonedAt).TotalSeconds / 0.9;
                if (part > 1.7) return -1;
                part = Math.Min(1, part);
                return at + (1 - at) * part * part * (3 - 2 * part);
            }
        }

        public string LeavingName { get { var b = before; return b == null ? "" : b.Name; } }
    }

    public partial class Oel
    {
        // The scale moves below a fixed needle, as on a car radio with a wheel.
        void TunerBox(Frame f)
        {
            double p = f.Tuning;
            Rect(0, 0, W, H, 0f);
            var from = Text(f.TuneFrom, 20, true);
            var to = Text(f.TuneTo, 20, true);
            int apart = Math.Max(190, (from.W + to.W) / 2 + 50);
            double shake = p < 0.999 ? Math.Sin(f.Time * 9) * 1.2 * p : 0, at = p * apart + shake;
            int way = f.TuneWay;
            // noise between the stations, clear on them
            double noise = Math.Sin(Math.Min(1, p) * Math.PI);
            var dice = new Random((int)(f.Time * 30));
            ink = Glow;
            for (int i = 0; i < 260 * noise; i++) Set(dice.Next(W), 4 + dice.Next(34), (float)(0.12 + 0.35 * dice.NextDouble()));
            // the names
            ink = Silver;
            Name(from, 128 - way * at, 1 - p * 0.85, f.Time);
            Name(to, 128 + way * (apart - at), 0.35 + 0.65 * p, f.Time);
            // the scale
            ink = Glow; Rect(0, 40, W, 1, 0.5f); Rect(0, 61, W, 1, 0.5f);
            for (int x = 0; x < W; x++)
            {
                double edge = Math.Min(1, Math.Min(x, W - 1 - x) / 46.0 + 0.12);
                int place = (int)Math.Floor(x - 128 + way * at);
                int mark = ((place % 40) + 40) % 40;
                if (mark % 8 != 0) continue;
                int tall = mark == 0 ? 15 : mark % 8 == 0 ? 7 : 0;
                ink = mark == 0 ? Silver : Glow;
                for (int y = 0; y < tall; y++) Set(x, 43 + y, (float)(edge * (mark == 0 ? 0.9 : 0.65)));
            }
            // a light on the scale where each station is
            Beacon(128 - way * at, 0.55 * (1 - p)); Beacon(128 + way * (apart - at), 0.35 + 0.65 * p);
            // the needle, with its light
            for (int d = 1; d < 10; d++) { float v = (float)(0.34 * (1 - d / 10.0) * (p > 0.999 ? 1.3 : 0.8)); ink = Hot; for (int y = 41; y < 61; y++) { Set(128 - d, y, v); Set(129 + d, y, v); } }
            ink = Hot; Rect(128, 36, 2, 26, 1f); Polygon(new double[] { 123, 135, 129 }, new double[] { 33, 33, 38 }, 1f);
            ink = Glow;
        }

        void Name(Mask m, double x, double strength, double time)
        {
            int left = (int)Math.Round(x - m.W / 2.0);
            if (left > W || left + m.W < 0) return;
            Blit(m, left, 9, (float)strength, 0, W);
        }

        void Beacon(double x, double v)
        {
            ink = Glow;
            int at = (int)Math.Round(x);
            for (int d = -3; d <= 3; d++) Rect(at + d, 56 - (3 - Math.Abs(d)) / 2, 1, 3 + (3 - Math.Abs(d)) / 2, (float)v);
        }
    }
}
