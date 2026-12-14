// The soft change of stations: the old one plays on until the new one is heard, then they cross. On the
// display the band runs by until the new station is found.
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
                if (part > 2.2) return -1;
                part = Math.Min(1, part);
                return at + (1 - at) * part * part * (3 - 2 * part);
            }
        }

        // Seconds until the new station was heard, or until now; and since then, -1 = not yet.
        public double TuneWait { get { return tunedAt == DateTime.MinValue ? 0 : ((tonedAt == DateTime.MinValue ? DateTime.UtcNow : tonedAt) - tunedAt).TotalSeconds; } }
        public double TuneLock { get { return tonedAt == DateTime.MinValue ? -1 : (DateTime.UtcNow - tonedAt).TotalSeconds; } }

        public string LeavingName { get { var b = before; return b == null ? "" : b.Name; } }
    }

    public partial class Oel
    {
        string tuneName;
        double tunePos, tuneWait, tuneSnap;

        // The band runs past the needle until the new station is heard; then its peak glides in and locks.
        void TunerBox(Frame f)
        {
            double wait = f.TuneWait, locked = f.TuneLock;
            bool on = locked >= 0;
            int way = f.TuneWay;
            if (f.TuneTo != tuneName || wait < tuneWait - 0.05) { tuneName = f.TuneTo; tuneSnap = 0; }
            tuneWait = wait;
            double snap = on ? Ease(locked / 0.85) : 0;
            tunePos += way * (on ? 150 * (snap - tuneSnap) : (120 + 55 * Math.Sin(wait * 1.7) + 260 * Math.Exp(-wait * 2.5)) * f.Delta);
            tuneSnap = snap;
            var dice = new Random((int)(f.Time * 24));
            Rect(0, 0, W, H, 0f);

            // static in the air
            ink = Glow;
            for (int i = 0; i < 150 * (1 - snap); i++) Set(dice.Next(W), 9 + dice.Next(27), (float)(0.08 + 0.3 * dice.NextDouble()));

            // what happens, and how long it already takes
            if (on)
            {
                ink = Hot; if (locked > 0.7 || f.Blink) Ball(5, 4, 2.6, 1f);
                Label(Lang.T("ON THE AIR|AUF SENDUNG"), 12, 1, 1f);
                ink = Glow; LabelRight(Plain(f.TuneNote ?? "").ToUpperInvariant(), 254, 1, 0.8f);
            }
            else
            {
                string say = wait < 3 ? Lang.T("TUNING IN|SUCHE SIGNAL") : f.TuneFrom.Length > 0 && wait % 5 > 2.5 ? Lang.T("THE OLD STATION PLAYS ON|ALTER SENDER LÄUFT WEITER") : Lang.T("THE STATION IS SLOW|SENDER ANTWORTET LANGSAM");
                ink = Glow; Label(say + new string('.', (int)(wait * 4) % 4), 2, 1, 0.9f);
                if (wait >= 2) { ink = Silver; LabelRight((int)wait + " S", 254, 1, 0.9f); }
            }

            // the old name flies out, the new one comes in torn like a weak picture
            double gone = Ease(wait / 0.35), come = Ease((wait - 0.1) / 0.45);
            if (gone < 1 && f.TuneFrom.Length > 0) { ink = Glow; var from = TuneText(f.TuneFrom); Blit(from, (int)(128 - from.W / 2 - way * gone * 230), 9, (float)(1 - gone), 0, W); }
            var to = TuneText(f.TuneTo);
            int left = (int)Math.Round(128 - to.W / 2.0 + way * (1 - come) * 230);
            double torn = on ? 12 * (1 - Ease(locked / 0.4)) : 2.5 + 6 * Math.Pow(Math.Abs(Math.Sin(wait * 1.9)), 3);
            if (torn < 0.5) Chrome(to, left, 9, 1, (int)(locked * 330) - 130, 0, W);
            else
            {
                ink = Silver;
                int bent = 0;
                double clear = on ? 0.95 : 0.5 + 0.2 * Math.Sin(wait * 5);
                for (int j = 0; j < to.H; j++)
                {
                    if (j % 3 == 0) bent = dice.NextDouble() < 0.45 ? (int)Math.Round((dice.NextDouble() * 2 - 1) * torn) : 0;
                    double line = clear * (Math.Abs((wait * 26) % 34 - j) < 2 ? 1.6 : 1);          // a bright line runs down
                    for (int i = 0; i < to.W; i++) if (to.Bits[j * to.W + i] && dice.Next(100) >= (on ? 4 : 16)) Set(left + i + bent, 9 + j, (float)Math.Min(1, line));
                }
            }

            // the band: noise and stations, and the one we want
            double main = 128 + way * 150 * (1 - snap), shake = on ? 0 : Math.Sin(wait * 11) * 1.3;
            for (int x = 0; x < W; x++)
            {
                double place = x + tunePos, high = 2.5 + 1.6 * Math.Sin(place * 0.21) + 1.4 * Math.Sin(place * 0.083 + f.Time * 3) + dice.NextDouble() * 2;
                for (int k = (int)Math.Floor(place / 46); k <= (int)Math.Floor(place / 46) + 1; k++)
                {
                    double d = place - k * 46;
                    high = Math.Max(high, (6 + ((k * 7919) & 7) * 1.5) * Math.Exp(-d * d / 7) * (0.8 + 0.2 * Math.Sin(f.Time * 8 + k * 2)));
                }
                high *= 1 - 0.6 * snap;
                bool mine = on && Math.Abs(x - main) < 30;
                if (mine) high = Math.Max(high, 22 * Math.Exp(-(x - main) * (x - main) / 130) * (0.7 + 0.3 * f.Audio.Level[(int)(Math.Abs(x - main) / 2) % Analyzer.Bands]));
                int tall = (int)Math.Round(Math.Max(1, Math.Min(22, high)));
                for (int j = 0; j < tall; j++) { ink = mine && tall > 5 ? Silver : j == tall - 1 && tall > 4 ? Silver : Glow; Set(x, 61 - j, (float)(0.3 + 0.6 * j / tall)); }
                ink = Glow; Set(x, 62, 0.45f);
                if (((int)Math.Floor(place) % 8 + 8) % 8 == 0) Set(x, 63, 0.8f);
            }
            int needle = 128 + (int)Math.Round(shake);
            if (snap < 0.6) for (int d = 1; d < 7; d++) { ink = Hot; float v = (float)(0.28 * (1 - d / 7.0)); for (int y = 40; y < 62; y++) { Set(needle - d, y, v); Set(needle + 1 + d, y, v); } }
            ink = Hot; Rect(needle, 38, 2, 24, 1f); Polygon(new double[] { needle - 5, needle + 7, needle + 1 }, new double[] { 35, 35, 40 }, 1f);

            // found: a ring of light runs out
            if (on && locked < 0.7)
            {
                double r = 8 + locked * 210; ink = Silver;
                for (double a = 0; a < Math.PI * 2; a += 0.9 / r) Set((int)Math.Round(129 + Math.Cos(a) * r), (int)Math.Round(40 + Math.Sin(a) * r * 0.6), (float)(0.9 * (1 - locked / 0.7)));
            }
            ink = Glow;
        }

        // As large as it fits.
        Mask TuneText(string name)
        {
            name = Plain(name);
            foreach (int size in new[] { 20, 17, 14, 12 }) { var m = Text(name, size, true); if (m.W <= 248) return m; }
            while (name.Length > 8 && Text(name + " ...", 12, true).W > 248) name = name.Substring(0, name.Length - 1);
            return Text(name + " ...", 12, true);
        }
    }
}
