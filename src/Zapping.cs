// The pictures of a station change: which one it is, what they all say, and the small name at the foot.
// The pictures themselves are in ZapScenes.cs, their lettering in Lettering.cs.
using System;

namespace RetroDeck
{
    public partial class Oel
    {
        public static readonly string[] TuneStyles = { "Take turns|Abwechselnd", "Snowstorm|Schneesturm", "Flight of the eagle|Adlerflug", "Summit radio|Gipfelfunk", "Cable car|Seilbahn", "Mountain tunnel|Bergtunnel", "Frequency band|Frequenzband" };
        int tuneTurn = Environment.TickCount & 3;       // which one comes next when they take turns
        string tuneName;
        double tuneWait;
        readonly double[] tuneSum = new double[3];      // ways covered so far, every picture uses them for itself

        void TunerBox(Frame f)
        {
            double wait = f.TuneWait, locked = f.TuneLock;
            if (f.TuneTo != tuneName || wait < tuneWait - 0.05) { tuneName = f.TuneTo; Array.Clear(tuneSum, 0, 3); tuneTurn++; }
            tuneWait = wait;
            int kind = f.TuneStyle > 0 ? f.TuneStyle : 1 + tuneTurn % 6;
            Rect(0, 0, W, H, 0f);
            ink = Glow; sound = f.Audio;
            if (kind == 1) TuneStorm(f, wait, locked);
            else if (kind == 2) TuneEagle(f, wait, locked);
            else if (kind == 3) TuneSummit(f, wait, locked);
            else if (kind == 4) TuneCable(f, wait, locked);
            else if (kind == 5) TunePass(f, wait, locked);
            else TuneBand(f, wait, locked);
            TuneState(f, wait, locked);
            ink = Glow;
        }

        // What happens, and how long it already takes.
        void TuneState(Frame f, double wait, double locked)
        {
            ink = Glow;
            if (locked >= 0)
            {
                ink = Hot; if (locked > 0.7 || f.Blink) Ball(5, 4, 2.6, 1f);
                Clear(Pixel(Lang.T("ON THE AIR|AUF SENDUNG")), 12, 1); Label(Lang.T("ON THE AIR|AUF SENDUNG"), 12, 1, 1f);
                ink = Glow; var land = Pixel(Plain(f.TuneNote ?? "").ToUpperInvariant());
                Clear(land, 254 - land.W, 1); Blit(land, 254 - land.W, 1, 0.8f, 0, W);
                return;
            }
            string say = wait < 3 ? Lang.T("TUNING IN|SUCHE SIGNAL") : f.TuneFrom.Length > 0 && wait % 5 > 2.5 ? Lang.T("THE OLD STATION PLAYS ON|ALTER SENDER LÄUFT WEITER") : Lang.T("THE STATION IS SLOW|SENDER ANTWORTET LANGSAM");
            Clear(Pixel(say + "..."), 2, 1); Label(say + new string('.', (int)(wait * 4) % 4), 2, 1, 0.9f);
            if (wait >= 2) { ink = Silver; var s = Pixel((int)wait + " S"); Clear(s, 254 - s.W, 1); Blit(s, 254 - s.W, 1, 0.9f, 0, W); }
        }

        // Dark around the letters, so they can be read in front of anything.
        void Clear(Mask m, int x, int y) { Rect(x - 2, y - 1, m.W + 4, m.H + 2, 0f); }

        // The name we are waiting for, small at the foot.
        void TuneFoot(string name, double v)
        {
            if (v <= 0.02) return;
            name = Plain(name).ToUpperInvariant();
            while (name.Length > 8 && Pixel(name).W > 236) name = name.Substring(0, name.Length - 1);
            var m = Pixel(name);
            int x = (W - m.W) / 2;
            Clear(m, x, 56);
            ink = Silver; Blit(m, x, 56, (float)v, 0, W);
        }

        static double Part(int n) { return (Hash(n) & 4095) / 4095.0; }
    }
}
