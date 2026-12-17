// What happens to our own sound between the equalizer and the speaker: every song equally loud, more bass,
// a wider room, and a limiter that looks ahead so that nothing distorts.
using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Linq;

namespace RetroDeck
{
    // What the user wants; the same for all songs and stations.
    public class Shape
    {
        public volatile bool Even;              // equally loud
        public volatile int Bass, Space;        // 0 = off; space: 1 wide, 2 room, 3 headphones
        public bool Idle { get { return !Even && Bass == 0 && Space == 0; } }
    }

    // How loud songs and stations are, kept for the next time.
    public class Loudness
    {
        readonly ConcurrentDictionary<string, double> known = new ConcurrentDictionary<string, double>();
        readonly string file;
        volatile bool changed;

        public Loudness(string folder)
        {
            file = Path.Combine(folder, "loudness.txt");
            try
            {
                foreach (var line in File.ReadAllLines(file))
                {
                    int tab = line.IndexOf('\t');
                    double v;
                    if (tab > 0 && double.TryParse(line.Substring(0, tab), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v < 5 && v > -70) known[line.Substring(tab + 1)] = v;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public double Of(string what) { double v; return what != null && known.TryGetValue(what, out v) ? v : double.NaN; }

        public void Set(string what, double loud)
        {
            if (string.IsNullOrEmpty(what) || what.IndexOf('\n') >= 0 || what.IndexOf('\r') >= 0 || double.IsNaN(loud)) return;
            if (known.Count > 5000) known.Clear();
            known[what] = loud;
            changed = true;
        }

        public void Save()
        {
            if (!changed) return;
            changed = false;
            try { Safe.Write(file, known.Select(p => p.Value.ToString("0.0", CultureInfo.InvariantCulture) + "\t" + p.Key)); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    // Some stations send one side much louder, all the time (KRAL FM: 8 dB on the left). Music is never
    // that lopsided for half a minute, so a station that is gets both sides brought together, slowly.
    public class Balance
    {
        const int Rate = 48000;
        static readonly ConcurrentDictionary<string, double> known = new ConcurrentDictionary<string, double>();     // until PEAK closes
        readonly string name;
        double left, right, frames, fix, linL = 1, linR = 1;
        public double Fix { get { return fix; } }               // dB, more than 0: the left side was louder

        // a station heard before starts with the help it needed then
        public Balance(string name)
        {
            this.name = name ?? "";
            known.TryGetValue(this.name, out fix);
            linL = Math.Pow(10, -fix / 40); linR = Math.Pow(10, fix / 40);
        }

        public void Run(float[] data, int length)
        {
            double sl = 0, sr = 0;
            for (int i = 0; i + 1 < length; i += 2) { sl += data[i] * data[i]; sr += data[i + 1] * data[i + 1]; }
            double n = length / 2, forget = Math.Pow(0.5, n / Rate / 20);      // the last 20 seconds count most
            left = left * forget + sl; right = right * forget + sr; frames = frames * forget + n;
            double want = fix;
            if (frames > Rate * 4 && left > 1e-7 * frames && right > 1e-7 * frames)
            {
                double diff = 10 * Math.Log10(left / right);
                // a side that is nearly empty is no fault of the balance; small differences are the music
                want = Math.Abs(diff) > 20 || Math.Abs(diff) < (fix == 0 ? 2 : 1) ? 0 : Math.Max(-12, Math.Min(12, diff));
            }
            double was = fix;
            fix += Math.Max(-2 * n / Rate, Math.Min(2 * n / Rate, want - fix));         // two decibels per second
            if (fix != was) known[name] = fix;
            double toL = Math.Pow(10, -fix / 40), toR = Math.Pow(10, fix / 40);
            if (toL == linL && toR == linR && linL == 1) return;
            double stepL = (toL - linL) / Math.Max(1, n), stepR = (toR - linR) / Math.Max(1, n);
            for (int i = 0; i + 1 < length; i += 2)
            {
                linL += stepL; linR += stepR;
                data[i] = (float)(data[i] * linL); data[i + 1] = (float)(data[i + 1] * linR);
            }
            linL = toL; linR = toR;
        }
    }

    public class Shaper
    {
        const int Rate = 48000;
        public const double Target = -14;       // LUFS, what the streaming services use
        const double Ceiling = 0.89;            // -1 dB
        readonly Shape shape;

        // One filter of the second order.
        struct Filter
        {
            double b0, b1, b2, a1, a2, z1, z2;
            public Filter(double b0, double b1, double b2, double a1, double a2) { this.b0 = b0; this.b1 = b1; this.b2 = b2; this.a1 = a1; this.a2 = a2; z1 = z2 = 0; }

            public static Filter Low(double hz, double q)
            {
                double w = 2 * Math.PI * hz / Rate, c = Math.Cos(w), a = Math.Sin(w) / (2 * q), n = 1 + a;
                return new Filter((1 - c) / 2 / n, (1 - c) / n, (1 - c) / 2 / n, -2 * c / n, (1 - a) / n);
            }

            public static Filter High(double hz, double q)
            {
                double w = 2 * Math.PI * hz / Rate, c = Math.Cos(w), a = Math.Sin(w) / (2 * q), n = 1 + a;
                return new Filter((1 + c) / 2 / n, -(1 + c) / n, (1 + c) / 2 / n, -2 * c / n, (1 - a) / n);
            }

            public double Run(double x)
            {
                double y = b0 * x + z1;
                z1 = b1 * x - a1 * y + z2 + 1e-20;          // the tiny number keeps the processor fast in silence
                z2 = b2 * x - a2 * y;
                return y;
            }
        }

        public Shaper(Shape shape, double knownLoudness, bool endless)
        {
            this.shape = shape;
            forget = endless ? Math.Pow(0.5, 0.1 / 25) : 1;         // a station: the last half minute counts; a song: all of it
            known = !double.IsNaN(knownLoudness);
            gain = wishDb = known ? Wish(knownLoudness) : -3;
            if (!shape.Even) gain = 0;
            bass = BassOf(shape.Bass); wide = shape.Space == 1 ? 1 : shape.Space == 2 ? 0.5 : 0; room = shape.Space == 2 ? 1 : 0; cross = shape.Space == 3 ? 1 : 0;
            lin = Math.Pow(10, gain / 20);
        }

        // ---------- loudness as the ear hears it (ITU-R BS.1770, with both gates) ----------
        Filter kl1 = new Filter(1.53512485958697, -2.69169618940638, 1.19839281085285, -1.69065929318241, 0.73248077421585), kr1 = new Filter(1.53512485958697, -2.69169618940638, 1.19839281085285, -1.69065929318241, 0.73248077421585);
        Filter kl2 = new Filter(1, -2, 1, -1.99004745483398, 0.99007225036621), kr2 = new Filter(1, -2, 1, -1.99004745483398, 0.99007225036621);
        double sum;
        int inBlock, blocks;
        readonly double[] last = new double[4];
        readonly double[] bins = new double[160];           // how often each loudness came, in half decibels from -70
        readonly double forget;
        bool known;
        double wishDb, gain, lin;
        public double Loud = double.NaN;                    // the loudness of this song so far
        public double Seconds { get { return blocks * 0.1; } }
        public double Gain { get { return gain; } }

        static double Wish(double loud) { return Math.Max(-14, Math.Min(10, Target - loud)); }

        void Block()
        {
            last[blocks % 4] = sum / inBlock;
            blocks++;
            sum = 0; inBlock = 0;
            if (blocks < 4) return;
            double e = (last[0] + last[1] + last[2] + last[3]) / 4, db = e <= 1e-12 ? -120 : -0.691 + 10 * Math.Log10(e);
            if (db > -60)
            {
                if (forget < 1) for (int i = 0; i < bins.Length; i++) bins[i] *= forget;
                bins[Math.Max(0, Math.Min(bins.Length - 1, (int)((db + 70) * 2)))]++;
            }
            double loud = Mean(0);
            if (double.IsNaN(loud)) return;
            loud = Mean((int)((loud - 10 + 70) * 2));       // quiet passages do not count
            Loud = loud;
            if (blocks >= 8 && !known || blocks >= 60) wishDb = Wish(loud);
        }

        double Mean(int from)
        {
            double n = 0, e = 0;
            for (int i = Math.Max(0, from); i < bins.Length; i++) if (bins[i] > 0) { n += bins[i]; e += bins[i] * Math.Pow(10, ((i + 0.5) / 2 - 70 + 0.691) / 10); }
            return n < 1e-6 ? double.NaN : -0.691 + 10 * Math.Log10(e / n);
        }

        // ---------- bass and room ----------
        static double BassOf(int step) { return step == 0 ? 0 : step == 1 ? 0.6 : 1.35; }      // +4 and +7.5 dB in the depth

        double bass, wide, room, cross, punch;
        Filter lowL = Filter.Low(95, 0.6), lowR = Filter.Low(95, 0.6), overHigh = Filter.High(75, 0.7), overLow = Filter.Low(260, 0.7);
        Filter sideHigh = Filter.High(260, 0.6), crossL = Filter.Low(700, 0.5), crossR = Filter.Low(700, 0.5), wallL = Filter.Low(5200, 0.5), wallR = Filter.Low(5200, 0.5), wallHighL = Filter.High(220, 0.6), wallHighR = Filter.High(220, 0.6);
        const int Walls = 4096;
        readonly double[] wl = new double[Walls], wr = new double[Walls];
        int wallAt;
        static readonly int[] EchoL = { 331, 587, 941, 1427, 2053 }, EchoR = { 409, 673, 1069, 1523, 2207 };       // samples until the walls answer
        static readonly double[] EchoGain = { 0.30, 0.25, 0.20, 0.15, 0.11 };

        // ---------- limiter ----------
        const int Ahead = 240;                              // 5 ms
        readonly double[] dl = new double[Ahead], dr = new double[Ahead], smooth = new double[Ahead];
        readonly double[] lowest = new double[Ahead + 1];   // the smallest gains that are still to come, rising
        readonly long[] lowestAt = new long[Ahead + 1];
        int head, count, at;
        long now;
        double smoothSum = Ahead, release = 1;
        bool filled;
        public double Pressed = 1;                          // how far the limiter has to hold back, for the display

        // Left and right take turns in the array.
        public void Run(float[] data, int length)
        {
            if (!filled) { filled = true; for (int i = 0; i < Ahead; i++) smooth[i] = 1; }
            double bassTo = BassOf(shape.Bass), wideTo = shape.Space == 1 ? 1 : shape.Space == 2 ? 0.5 : 0, roomTo = shape.Space == 2 ? 1 : 0, crossTo = shape.Space == 3 ? 1 : 0;
            const double near = 0.002;                      // changes take some hundredths of a second, without a crack
            // the loudness moves slowly, only a new song may do it quickly
            double to = shape.Even ? wishDb : 0, seconds = length / 2 / (double)Rate, speed = !known && blocks < 50 ? 5 : to < gain ? 1.5 : 0.6;
            if (!shape.Even) speed = 20;
            gain += Math.Max(-speed * seconds, Math.Min(speed * seconds, to - gain));
            double linTo = Math.Pow(10, gain / 20), step = (linTo - lin) / Math.Max(1, length / 2), hold = 1;

            for (int i = 0; i + 1 < length; i += 2)
            {
                double l = data[i], r = data[i + 1];
                double a = kl2.Run(kl1.Run(l)), b = kr2.Run(kr1.Run(r));
                sum += a * a + b * b;
                if (++inBlock == Rate / 10) Block();
                lin += step;
                l *= lin; r *= lin;

                bass += (bassTo - bass) * near; wide += (wideTo - wide) * near; room += (roomTo - room) * near; cross += (crossTo - cross) * near;
                double bl = lowL.Run(l), br = lowR.Run(r);
                if (bass > 0.0005)
                {
                    double mid = (bl + br) * 0.5, big = Math.Abs(mid) * (1 + bass);
                    punch = big > punch ? punch + (big - punch) * 0.01 : punch * 0.99993;
                    double k = bass * (punch > 0.45 ? Math.Pow(0.45 / punch, 0.7) : 1);      // loud bass gets less, quiet bass more
                    // small speakers cannot play the lowest tones: their overtones let the ear hear them anyway
                    double over = overLow.Run(overHigh.Run(mid * Math.Abs(mid) / (punch + 0.02))) * bass * 0.5;
                    l += bl * k + over; r += br * k + over;
                }
                if (wide > 0.0005)
                {
                    double side = sideHigh.Run((l - r) * 0.5) * wide * 0.8;
                    l += side; r -= side;
                }
                // the walls always listen, so that the room is there at once
                wl[wallAt] = wallHighL.Run(wallL.Run(l)); wr[wallAt] = wallHighR.Run(wallR.Run(r));
                if (room > 0.0005)
                {
                    double el = 0, er = 0;
                    for (int n = 0; n < 5; n++)
                    {
                        int pl = (wallAt - EchoL[n] + Walls) % Walls, pr = (wallAt - EchoR[n] + Walls) % Walls;
                        bool over = (n & 1) == 0;           // every second echo comes from the other side
                        el += EchoGain[n] * (over ? wr[pl] : wl[pl]); er += EchoGain[n] * (over ? wl[pr] : wr[pr]);
                    }
                    l = (l + el * room) * (1 - 0.1 * room); r = (r + er * room) * (1 - 0.1 * room);
                }
                wallAt = (wallAt + 1) % Walls;
                // headphones: each ear also hears a little of the other speaker, duller and 0.3 ms later
                crossBuffer[crossAt] = crossL.Run(l); crossBuffer[crossAt + 1] = crossR.Run(r);
                if (cross > 0.0005)
                {
                    int old = (crossAt + 2) % crossBuffer.Length;
                    double fromL = crossBuffer[old], fromR = crossBuffer[old + 1], c = 0.42 * cross, n = 1 / (1 + 0.5 * c);
                    l = (l + fromR * c) * n; r = (r + fromL * c) * n;
                }
                crossAt = (crossAt + 2) % crossBuffer.Length;

                // the limiter: the smallest gain of the next 5 ms, reached softly
                double peak = Math.Max(Math.Abs(l), Math.Abs(r)), need = peak > Ceiling ? Ceiling / peak : 1;
                while (count > 0 && lowest[(head + count - 1) % lowest.Length] >= need) count--;
                int put = (head + count) % lowest.Length;
                lowest[put] = need; lowestAt[put] = now; count++;
                while (lowestAt[head] <= now - Ahead) { head = (head + 1) % lowest.Length; count--; }
                double least = lowest[head];
                release = least < release ? least : release + (least - release) * 0.00014;      // comes back in 0.15 s
                smoothSum += release - smooth[at]; smooth[at] = release;
                double g = Math.Min(1, smoothSum / Ahead);
                double ol = dl[at], or = dr[at];
                dl[at] = l; dr[at] = r;
                at = (at + 1) % Ahead;
                if (at == 0) { smoothSum = 0; for (int n = 0; n < Ahead; n++) smoothSum += smooth[n]; }        // no rounding errors pile up
                now++;
                if (g < hold) hold = g;
                data[i] = (float)Math.Max(-1, Math.Min(1, ol * g)); data[i + 1] = (float)Math.Max(-1, Math.Min(1, or * g));
            }
            Pressed = hold;
        }

        readonly double[] crossBuffer = new double[30];
        int crossAt;
    }
}
