// Windows audio: loopback capture for the visualizers and the system volume.
// The captured samples stay in memory and are never stored or sent.
using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace RetroDeck
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class MMDeviceEnumeratorClass { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int flow, int mask, IntPtr devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr args, [MarshalAs(UnmanagedType.IUnknown)] out object obj);
        [PreserveSig] int OpenPropertyStore(int access, IntPtr store);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }

    [ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioClient
    {
        [PreserveSig] int Initialize(int shareMode, uint flags, long duration, long period, IntPtr format, IntPtr session);
        [PreserveSig] int GetBufferSize(out uint frames);
        [PreserveSig] int GetStreamLatency(out long latency);
        [PreserveSig] int GetCurrentPadding(out uint frames);
        [PreserveSig] int IsFormatSupported(int mode, IntPtr format, IntPtr closest);
        [PreserveSig] int GetMixFormat(out IntPtr format);
        [PreserveSig] int GetDevicePeriod(out long def, out long min);
        [PreserveSig] int Start();
        [PreserveSig] int Stop();
        [PreserveSig] int Reset();
        [PreserveSig] int SetEventHandle(IntPtr handle);
        [PreserveSig] int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
    }

    [ComImport, Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioCaptureClient
    {
        [PreserveSig] int GetBuffer(out IntPtr data, out uint frames, out uint flags, out ulong devPos, out ulong qpcPos);
        [PreserveSig] int ReleaseBuffer(uint frames);
        [PreserveSig] int GetNextPacketSize(out uint frames);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr n);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr n);
        [PreserveSig] int GetChannelCount(out uint count);
        [PreserveSig] int SetMasterVolumeLevel(float db, ref Guid ctx);
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid ctx);
        [PreserveSig] int GetMasterVolumeLevel(out float db);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        [PreserveSig] int SetChannelVolumeLevel(uint ch, float db, ref Guid ctx);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint ch, float level, ref Guid ctx);
        [PreserveSig] int GetChannelVolumeLevel(uint ch, out float db);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint ch, out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid ctx);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }

    static class Devices
    {
        public static IMMDevice Default()
        {
            var e = (IMMDeviceEnumerator)new MMDeviceEnumeratorClass();
            IMMDevice d;
            Marshal.ThrowExceptionForHR(e.GetDefaultAudioEndpoint(0, 1, out d));
            return d;
        }

        public static object Activate(IMMDevice d, Type type)
        {
            Guid iid = type.GUID;
            object o;
            Marshal.ThrowExceptionForHR(d.Activate(ref iid, 23, IntPtr.Zero, out o));
            return o;
        }
    }

    public class SystemVolume
    {
        IAudioEndpointVolume endpoint;
        Guid ctx = Guid.Empty;

        IAudioEndpointVolume Get()
        {
            return (IAudioEndpointVolume)Devices.Activate(Devices.Default(), typeof(IAudioEndpointVolume));
        }

        // Returns 0..1, or -1 if there is no output device. Re-opens so a device switch is picked up.
        public float Read(out bool muted)
        {
            muted = false;
            try
            {
                endpoint = Get();
                float v;
                endpoint.GetMasterVolumeLevelScalar(out v);
                endpoint.GetMute(out muted);
                return v;
            }
            catch (Exception) { endpoint = null; return -1; }
        }

        public void Set(float level)
        {
            try
            {
                if (endpoint == null) endpoint = Get();
                endpoint.SetMasterVolumeLevelScalar(Math.Max(0f, Math.Min(1f, level)), ref ctx);
            }
            catch (Exception) { endpoint = null; }
        }

        public void SetMute(bool mute)
        {
            try
            {
                if (endpoint == null) endpoint = Get();
                endpoint.SetMute(mute, ref ctx);
            }
            catch (Exception) { endpoint = null; }
        }
    }

    public class LoopbackCapture
    {
        public const int Size = 2048;
        readonly float[] left = new float[Size];
        readonly float[] right = new float[Size];
        int head;
        readonly object gate = new object();
        volatile bool running = true;
        long lastData;
        public volatile string Error;
        public long Samples;
        public int Rate = 48000;
        public volatile string App;         // listen to this player only
        public volatile bool Everything;    // or to all sound of the PC
        volatile int target;                // process being captured, -1 = whole PC
        public float Loudest;               // highest sample seen (self test)

        int Wanted()
        {
            return Everything ? -1 : ProcessAudio.Find(App);
        }

        public void Start()
        {
            var t = new Thread(Run);
            t.IsBackground = true;
            t.SetApartmentState(ApartmentState.MTA);
            t.Start();
        }

        public void Stop() { running = false; }

        // Newest samples, oldest first. Silence if nothing arrived lately.
        public void Copy(float[] l, float[] r)
        {
            lock (gate)
            {
                bool silent = Environment.TickCount - lastData > 250;
                for (int i = 0; i < Size; i++)
                {
                    int k = (head + i) % Size;
                    l[i] = silent ? 0 : left[k];
                    r[i] = silent ? 0 : right[k];
                }
            }
        }

        void Run()
        {
            while (running)
            {
                try { Session(); Error = null; }
                catch (Exception ex) { Error = ex.Message; }
                if (running) Thread.Sleep(500);
            }
        }

        void Session()
        {
            target = Wanted();
            if (target == 0) return;            // no player: stay silent
            IAudioClient client;
            string id = null;
            IntPtr format;
            if (target < 0)
            {
                IMMDevice device = Devices.Default();
                device.GetId(out id);
                client = (IAudioClient)Devices.Activate(device, typeof(IAudioClient));
                Marshal.ThrowExceptionForHR(client.GetMixFormat(out format));
            }
            else
            {
                // a single program has no mix format of its own: ask for 48 kHz stereo float
                client = ProcessAudio.Open(target);
                format = Marshal.AllocCoTaskMem(18);
                Marshal.WriteInt16(format, 0, 3);
                Marshal.WriteInt16(format, 2, 2);
                Marshal.WriteInt32(format, 4, 48000);
                Marshal.WriteInt32(format, 8, 384000);
                Marshal.WriteInt16(format, 12, 8);
                Marshal.WriteInt16(format, 14, 32);
                Marshal.WriteInt16(format, 16, 0);
            }
            int channels = Marshal.ReadInt16(format, 2);
            Rate = Marshal.ReadInt32(format, 4);
            int block = Marshal.ReadInt16(format, 12);
            int bits = Marshal.ReadInt16(format, 14);
            // 0x20000 = AUDCLNT_STREAMFLAGS_LOOPBACK, buffer of 200 ms
            Marshal.ThrowExceptionForHR(client.Initialize(0, 0x00020000, 2000000, 0, format, IntPtr.Zero));
            Marshal.FreeCoTaskMem(format);
            Guid iid = typeof(IAudioCaptureClient).GUID;
            object service;
            Marshal.ThrowExceptionForHR(client.GetService(ref iid, out service));
            var capture = (IAudioCaptureClient)service;
            Marshal.ThrowExceptionForHR(client.Start());

            var floats = new float[0];
            var shorts = new short[0];
            int checkedAt = Environment.TickCount;
            while (running)
            {
                Thread.Sleep(5);
                uint packet;
                Marshal.ThrowExceptionForHR(capture.GetNextPacketSize(out packet));
                while (packet > 0)
                {
                    IntPtr data; uint frames, flags; ulong a, b;
                    Marshal.ThrowExceptionForHR(capture.GetBuffer(out data, out frames, out flags, out a, out b));
                    int n = (int)frames * channels;
                    bool silent = (flags & 2) != 0;
                    if (bits == 32)
                    {
                        if (floats.Length < n) floats = new float[n];
                        if (!silent) Marshal.Copy(data, floats, 0, n);
                    }
                    else if (bits == 16)
                    {
                        if (shorts.Length < n) shorts = new short[n];
                        if (!silent) Marshal.Copy(data, shorts, 0, n);
                    }
                    else throw new NotSupportedException("audio format " + bits + " bit, block " + block);
                    lock (gate)
                    {
                        for (int i = 0; i < frames; i++)
                        {
                            int p = i * channels, q = channels > 1 ? p + 1 : p;
                            float l = 0, r = 0;
                            if (!silent)
                            {
                                l = bits == 32 ? floats[p] : shorts[p] / 32768f;
                                r = bits == 32 ? floats[q] : shorts[q] / 32768f;
                            }
                            Loudest = Math.Max(Loudest, Math.Abs(l));
                            left[head] = l;
                            right[head] = r;
                            head = (head + 1) % Size;
                        }
                        lastData = Environment.TickCount;
                        Samples += frames;
                    }
                    capture.ReleaseBuffer(frames);
                    Marshal.ThrowExceptionForHR(capture.GetNextPacketSize(out packet));
                }
                if (Environment.TickCount - checkedAt > 1000)
                {
                    checkedAt = Environment.TickCount;
                    if (Wanted() != target) break;      // other player, or it was closed
                    if (target < 0)
                    {
                        string now;
                        Devices.Default().GetId(out now);
                        if (now != id) break;           // the user switched speakers/headphones
                    }
                }
            }
            client.Stop();
        }
    }

    // Turns raw samples into smoothed band levels, VU levels and a bass value.
    public class Analyzer
    {
        public const int Bands = 32;
        public readonly float[] Level = new float[Bands];
        public readonly float[] Peak = new float[Bands];
        readonly float[] hold = new float[Bands];
        public readonly float[] Left = new float[LoopbackCapture.Size];
        public readonly float[] Right = new float[LoopbackCapture.Size];
        readonly double[] re = new double[LoopbackCapture.Size];
        readonly double[] im = new double[LoopbackCapture.Size];
        public float VuL, VuR, Bass, Energy;
        // the beat: 1 when it hits, then fading; how many so far; a pendulum that swings with it
        public float Beat;
        public int Beats;
        public double Sway, Dance;
        readonly double[] calm = new double[Bands];
        double usual, sinceBeat = 9, lastRise;
        double gain = 0.05;
        readonly double[] raw = new double[Bands];
        readonly int[] from = new int[Bands], to = new int[Bands];
        int rateBefore;
        static readonly double[] window = Window();
        public bool Silent;             // not a single sound in the samples

        static double[] Window()
        {
            var w = new double[LoopbackCapture.Size];
            for (int i = 0; i < w.Length; i++) w[i] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (w.Length - 1));
            return w;
        }

        public void Update(int rate, double dt)
        {
            int n = LoopbackCapture.Size;
            if (rate != rateBefore)
            {
                rateBefore = rate;
                for (int b = 0; b < Bands; b++)
                {
                    double f0 = 40 * Math.Pow(400, b / (double)Bands), f1 = 40 * Math.Pow(400, (b + 1) / (double)Bands);
                    from[b] = Math.Max(1, (int)(f0 * n / rate));
                    to[b] = Math.Min(n / 2 - 1, Math.Max(from[b] + 1, (int)(f1 * n / rate)));
                }
            }
            Silent = true;
            for (int i = 0; i < n && Silent; i++) Silent = Left[i] == 0 && Right[i] == 0;
            if (Silent) Array.Clear(raw, 0, Bands);
            else
            {
                for (int i = 0; i < n; i++) { re[i] = (Left[i] + Right[i]) * 0.5 * window[i]; im[i] = 0; }
                Fft(re, im);
            }
            double max = 0;
            for (int b = 0; b < Bands && !Silent; b++)
            {
                int i0 = from[b], i1 = to[b];
                double m = 0;
                for (int i = i0; i < i1; i++) m = Math.Max(m, Math.Sqrt(re[i] * re[i] + im[i] * im[i]));
                raw[b] = m / (n / 4) * (1 + b * 0.12);   // lift the highs a little
                max = Math.Max(max, raw[b]);
            }
            // Automatic gain, so quiet and loud songs both fill the display.
            gain = Math.Max(Math.Max(max, gain * Math.Pow(0.75, dt)), 0.02);
            float sum = 0;
            double rise = 0;
            for (int b = 0; b < Bands; b++)
            {
                double v = raw[b] <= 0 ? 0 : 1 + 20 * Math.Log10(raw[b] / gain) / 36.0;
                float t = (float)Math.Max(0, Math.Min(1, v));
                rise += Math.Max(0, t - calm[b]) * (b < 5 ? 1 : 0.25);       // what suddenly gets louder, mostly the drum
                calm[b] += (t - calm[b]) * (1 - Math.Exp(-dt * 7));
                Level[b] = t > Level[b] ? Level[b] + (t - Level[b]) * (float)Math.Min(1, dt * 35)
                                        : Math.Max(t, Level[b] - (float)(dt * 1.8));
                if (Level[b] >= Peak[b]) { Peak[b] = Level[b]; hold[b] = 0.45f; }
                else if ((hold[b] -= (float)dt) <= 0) Peak[b] = Math.Max(0, Peak[b] - (float)(dt * 0.9));
                sum += Level[b];
            }
            Energy = sum / Bands;
            Bass = (Level[0] + Level[1] + Level[2] + Level[3] + Level[4]) / 5;
            VuL = Vu(VuL, Left, dt);
            VuR = Vu(VuR, Right, dt);
            FindBeat(rise / 11.75, dt);
        }

        void FindBeat(double rise, double dt)
        {
            sinceBeat += dt;
            Beat *= (float)Math.Exp(-dt * 6.5);
            if (rise > usual * 1.7 + 0.035 && rise >= lastRise && sinceBeat > 0.26) { Beats++; Beat = 1; sinceBeat = 0; }
            usual += (rise - usual) * (1 - Math.Exp(-dt * 0.8));
            lastRise = rise;
            Sway += ((sinceBeat > 1.3 ? 0 : Beats % 2 == 0 ? 1 : -1) - Sway) * (1 - Math.Exp(-dt * 7));
            Dance += dt * (0.5 + Energy * 1.6);
        }

        static float Vu(float old, float[] s, double dt)
        {
            double sum = 0;
            for (int i = s.Length - 1024; i < s.Length; i++) sum += s[i] * s[i];
            double rms = Math.Sqrt(sum / 1024);
            double t = rms <= 0.00001 ? 0 : Math.Max(0, Math.Min(1, 1 + 20 * Math.Log10(rms) / 45.0));
            return (float)(old + (t - old) * Math.Min(1, dt * 11));
        }

        static void Fft(double[] re, double[] im)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j) { double t = re[i]; re[i] = re[j]; re[j] = t; t = im[i]; im[i] = im[j]; im[j] = t; }
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                double a = -2 * Math.PI / len, wr = Math.Cos(a), wi = Math.Sin(a);
                for (int i = 0; i < n; i += len)
                {
                    double cr = 1, ci = 0;
                    for (int k = 0; k < len / 2; k++)
                    {
                        int p = i + k, q = p + len / 2;
                        double tr = re[q] * cr - im[q] * ci, ti = re[q] * ci + im[q] * cr;
                        re[q] = re[p] - tr; im[q] = im[p] - ti;
                        re[p] += tr; im[p] += ti;
                        double nr = cr * wr - ci * wi;
                        ci = cr * wi + ci * wr;
                        cr = nr;
                    }
                }
            }
        }
    }
}
