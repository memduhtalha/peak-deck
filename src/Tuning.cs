// The soft change of stations: the old one plays on until the new one is heard, then they cross. What the
// display shows meanwhile is in Zapping.cs and ZapScenes.cs.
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

        void Leave() { if (parting != null && !Park(parting)) parting.Close(); parting = null; }      // it stays fetched a while: switching back is at once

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
            var silent = Station;
            Message = "NO ANSWER, GOING BACK|KEINE ANTWORT, ZURÜCK";
            Play(back);
            returning = true;
            before = null;                      // if that fails too, there is nothing to go back to
            Save();
            Rescue(silent);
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
}
