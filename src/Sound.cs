// Our own sound: plays files and radio streams through the audio graph of Windows, with a ten band
// equalizer in between. One source at a time.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Windows.Foundation;
using Windows.Media;
using Windows.Media.Audio;
using Windows.Media.Core;
using Windows.Media.Devices;
using Windows.Media.MediaProperties;
using Windows.Media.Playback;
using Windows.Media.Render;
using Windows.Storage;

namespace RetroDeck
{
    public class Sound
    {
        public static readonly int[] Bands = { 32, 64, 125, 250, 500, 1000, 2000, 4000, 8000, 16000 };
        public const int MaxGain = 12;          // dB up or down

        public volatile string Command;         // a media key was pressed: toggle, next, prev
        public volatile bool Sounding;          // the source is open and its sound has begun

        readonly BlockingCollection<Action> jobs = new BlockingCollection<Action>();
        int turn, reopened;
        volatile bool running = true, wanted;   // wanted = should play, not pause
        AudioGraph graph;
        AudioDeviceOutputNode speaker;
        volatile AudioFileInputNode file;
        volatile MediaSourceAudioInputNode stream;
        MediaSource address;
        AudioFrameOutputNode ear;               // the same sound for the display, before the volume knob
        readonly float[] heard = new float[LoopbackCapture.Size * 2];
        int heardAt;
        long soundAt;                           // when the last tone came (a live stream has no position)
        readonly List<EqualizerEffectDefinition> equalizers = new List<EqualizerEffectDefinition>();
        double[] gains = new double[10];        // what the faders show, in dB
        double volume = 0.5;
        bool mute;
        int equalizing;
        string source;
        bool web;
        Action ended, failed;
        MediaPlayer badge;                      // plays nothing, it only gives us the media keys

        public Sound()
        {
            var t = new Thread(() => {
                foreach (var job in jobs.GetConsumingEnumerable())
                    try { job(); } catch (Exception ex) { Debug.WriteLine(ex); }
            });
            t.IsBackground = true;
            t.Start();
            // the headphones were plugged in: go on there
            MediaDevice.DefaultAudioRenderDeviceChanged += DeviceChanged;
        }

        void DeviceChanged(object sender, DefaultAudioRenderDeviceChangedEventArgs e)
        {
            if (e.Role == AudioDeviceRole.Default) Reopen();
        }

        public void Close()
        {
            MediaDevice.DefaultAudioRenderDeviceChanged -= DeviceChanged;
            running = wanted = false;
            Interlocked.Increment(ref turn);
            var done = new ManualResetEvent(false);
            jobs.Add(() => { Shut(); if (badge != null) badge.Dispose(); badge = null; done.Set(); });
            done.WaitOne(1500);
        }

        // Waits for a Windows Runtime call; gives up when told to.
        public static T Wait<T>(IAsyncOperation<T> operation, Func<bool> stop = null, int limit = 15000)
        {
            var watch = Stopwatch.StartNew();
            while (operation.Status == AsyncStatus.Started)
            {
                if (watch.ElapsedMilliseconds > limit || (stop != null && stop()))
                {
                    operation.Cancel();
                    throw new TimeoutException("Windows did not answer");
                }
                Thread.Sleep(4);
            }
            if (operation.Status != AsyncStatus.Completed) throw new InvalidOperationException("Windows audio call failed", operation.ErrorCode);
            return operation.GetResults();
        }

        // ---------- playing ----------
        // what: the path of a file, or the address of a stream. The answers come from another thread.
        public void Open(string what, bool isWeb, double from, bool play, Action whenEnded, Action whenFailed)
        {
            int mine = Interlocked.Increment(ref turn);
            Sounding = false;
            wanted = play;
            jobs.Add(() => {
                if (mine != turn) return;
                source = what; web = isWeb; ended = whenEnded; failed = whenFailed;
                Start(from, mine);
            });
        }

        void Start(double from, int mine)
        {
            Shut();
            try
            {
                var settings = new AudioGraphSettings(AudioRenderCategory.Media);
                var format = AudioEncodingProperties.CreatePcm(48000, 2, 32);       // the equalizer knows nothing above 48 kHz
                format.Subtype = "Float";
                settings.EncodingProperties = format;
                var made = Wait(AudioGraph.CreateAsync(settings));
                if (made.Status != AudioGraphCreationStatus.Success) throw new InvalidOperationException("no audio graph: " + made.Status);
                graph = made.Graph;
                graph.UnrecoverableErrorOccurred += (s, e) => { if (mine == turn) Reopen(); };
                var output = Wait(graph.CreateDeviceOutputNodeAsync());
                if (output.Status != AudioDeviceNodeCreationStatus.Success) throw new InvalidOperationException("no speaker: " + output.Status);
                speaker = output.DeviceOutputNode;
                ApplyVolume();

                IAudioInputNode input;
                if (web)
                {
                    address = MediaSource.CreateFromUri(new Uri(source));
                    var opened = Wait(graph.CreateMediaSourceAudioInputNodeAsync(address), () => mine != turn);
                    if (opened.Status != MediaSourceAudioInputNodeCreationStatus.Success) throw new InvalidOperationException("stream: " + opened.Status);
                    stream = opened.Node;
                    stream.MediaSourceCompleted += (s, e) => { if (mine == turn) Call(ended); };
                    input = stream;
                }
                else
                {
                    var opened = Wait(graph.CreateFileInputNodeAsync(Wait(StorageFile.GetFileFromPathAsync(source))), () => mine != turn);
                    if (opened.Status != AudioFileNodeCreationStatus.Success) throw new InvalidOperationException("file: " + opened.Status);
                    var node = opened.FileInputNode;
                    if (from > 0 && from < node.Duration.TotalSeconds - 1) node.Seek(TimeSpan.FromSeconds(from));
                    node.FileCompleted += (s, e) => { if (mine == turn) Call(ended); };
                    file = node;
                    input = node;
                }
                for (int n = 0; n < 3; n++)
                {
                    var eq = new EqualizerEffectDefinition(graph);
                    for (int b = 0; b < 4; b++)
                    {
                        int band = n * 4 + b;
                        eq.Bands[b].FrequencyCenter = band < 10 ? Bands[band] : 1000;
                        eq.Bands[b].Bandwidth = 0.3;
                        eq.Bands[b].Gain = 1;
                    }
                    input.EffectDefinitions.Add(eq);
                    equalizers.Add(eq);
                }
                ApplyGains();
                input.AddOutgoingConnection(speaker);
                var listen = graph.CreateFrameOutputNode(format);
                input.AddOutgoingConnection(listen);
                ear = listen;
                graph.QuantumStarted += (g, e) => { if (ear == listen) Listen(listen); };
                if (mine != turn) { Shut(); return; }
                Interlocked.Exchange(ref soundAt, Stopwatch.GetTimestamp());
                if (wanted) graph.Start();
                playedTurn = mine;
                Sounding = true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
                Shut();
                if (mine == turn) { wanted = false; Call(failed); }
            }
        }

        static void Call(Action action) { if (action != null) action(); }

        void Shut()
        {
            Sounding = false;
            file = null; stream = null; speaker = null; ear = null;
            lock (heard) { Array.Clear(heard, 0, heard.Length); keptCount = 0; playedTurn = -1; played = hush = 0; begun = false; }
            equalizers.Clear();
            if (graph != null) try { graph.Stop(); graph.Dispose(); } catch (Exception) { }
            graph = null;
            if (address != null) try { address.Dispose(); } catch (Exception) { }
            address = null;
        }

        // The speaker is gone or another one was chosen.
        void Reopen()
        {
            int mine = turn;
            if (Interlocked.Exchange(ref reopened, 1) != 0) return;
            jobs.Add(() => {
                Thread.Sleep(400);              // Windows reports a change several times
                reopened = 0;
                if (mine != turn || graph == null || !running) return;
                double at = Position;
                if (web && Reopening != null) Reopening();
                Start(at, mine);
            });
        }

        public void Pause()
        {
            wanted = false;
            jobs.Add(() => {
                if (graph == null || wanted) return;
                if (speaker != null) { speaker.OutgoingGain = 0; Thread.Sleep(30); }      // without a crack
                graph.Stop();
                lock (heard) Array.Clear(heard, 0, heard.Length);
                ApplyVolume();
            });
        }

        public void Resume()
        {
            wanted = true;
            jobs.Add(() => { if (graph != null && wanted) { Interlocked.Exchange(ref soundAt, Stopwatch.GetTimestamp()); graph.Start(); } });
        }

        public void Stop()
        {
            wanted = false;
            int mine = Interlocked.Increment(ref turn);
            Sounding = false;
            jobs.Add(() => { if (mine == turn) Shut(); });
        }

        public void Seek(double seconds)
        {
            int mine = turn;
            jobs.Add(() => {
                var node = file;
                if (node == null || mine != turn) return;
                node.Seek(TimeSpan.FromSeconds(Math.Max(0, Math.Min(node.Duration.TotalSeconds - 0.3, seconds))));
            });
        }

        // ---------- how far a stream was played: we count the tones ourselves ----------
        public Action Reopening;                // a stream begins again because of another speaker; asked before it is closed
        long played, hush;                      // samples; hush = silence that may be a hole in the stream
        bool begun;
        volatile int playedTurn = -1;

        // Seconds of sound since the stream was opened.
        public double Played
        {
            get { lock (heard) return playedTurn != turn ? 0 : (played + (hush <= Rate * 2 ? hush : 0)) / (Rate * 2.0); }
        }

        void Count(int samples, bool tone)      // called with heard locked
        {
            if (!tone) { if (begun) hush += samples; return; }
            if (hush <= Rate * 2) played += hush;
            hush = 0; begun = true;
            played += samples;
        }

        // For how many seconds nothing at all has come out of the source.
        public double Silence { get { return (Stopwatch.GetTimestamp() - Interlocked.Read(ref soundAt)) / (double)Stopwatch.Frequency; } }

        // Seconds, or -1 when nothing is open.
        public double Position
        {
            get
            {
                try
                {
                    var f = file;
                    if (f != null) return f.Position.TotalSeconds;
                    var s = stream;
                    if (s != null) return s.Position.TotalSeconds;
                }
                catch (Exception) { }           // closed at this very moment
                return -1;
            }
        }

        public double Length
        {
            get { try { var f = file; return f == null ? 0 : f.Duration.TotalSeconds; } catch (Exception) { return 0; } }
        }

        // ---------- the last seconds, for the song recognition: mono, 16 kHz ----------
        const int KeepRate = 16000, KeepMost = KeepRate * 12;
        readonly short[] kept = new short[KeepMost];
        int keptAt, keptCount, keepStep;
        float keepSum;

        void Keep(float sample)                 // called with heard locked
        {
            keepSum += sample;
            if (++keepStep < 6) return;         // three moments of two channels
            kept[keptAt] = (short)(Math.Max(-1, Math.Min(1, keepSum / 6)) * 32000);
            keptAt = (keptAt + 1) % KeepMost;
            if (keptCount < KeepMost) keptCount++;
            keepStep = 0; keepSum = 0;
        }

        // The last seconds as a .wav file, or null when there is not that much yet.
        public byte[] Record(int seconds)
        {
            int count = seconds * KeepRate;
            var data = new System.IO.MemoryStream();
            var w = new System.IO.BinaryWriter(data);
            w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + count * 2); w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(KeepRate); w.Write(KeepRate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(count * 2);
            lock (heard)
            {
                if (keptCount < count) return null;
                for (int i = 0; i < count; i++) w.Write(kept[(keptAt - count + i + KeepMost) % KeepMost]);
            }
            return data.ToArray();
        }

        // ---------- what the display hears ----------
        [ComImport, Guid("5B0D3235-4DBA-4D44-865E-8F1D0E4FD04D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMemory { void GetBuffer(out IntPtr data, out uint size); }

        float[] part = new float[0];

        void Listen(AudioFrameOutputNode node)
        {
            try
            {
                using (var frame = node.GetFrame())
                using (var buffer = frame.LockBuffer(AudioBufferAccessMode.Read))
                using (var memory = buffer.CreateReference())
                {
                    IntPtr data;
                    uint size;
                    ((IMemory)memory).GetBuffer(out data, out size);
                    int count = (int)Math.Min(size, buffer.Length) / 4;
                    if (count == 0) return;
                    if (part.Length < count) part = new float[count];
                    Marshal.Copy(data, part, 0, count);
                    bool tone = false;
                    lock (heard)
                    {
                        for (int i = 0; i < count; i++)
                        {
                            Keep(part[i]);
                            heard[heardAt] = part[i];
                            heardAt = (heardAt + 1) % heard.Length;
                            if (part[i] != 0) tone = true;
                        }
                        Count(count, tone);
                    }
                    if (tone) Interlocked.Exchange(ref soundAt, Stopwatch.GetTimestamp());
                }
            }
            catch (Exception) { }               // the graph was closed at this moment
        }

        public const int Rate = 48000;

        public void Copy(float[] left, float[] right)
        {
            lock (heard)
                for (int i = 0; i < left.Length; i++)
                {
                    int at = (heardAt + i * 2) % heard.Length;
                    left[i] = heard[at];
                    right[i] = heard[at + 1];
                }
        }

        // ---------- volume ----------
        public double Volume
        {
            get { return volume; }
            set { volume = Math.Max(0, Math.Min(1, value)); jobs.Add(ApplyVolume); }
        }

        public bool Mute { get { return mute; } set { mute = value; jobs.Add(ApplyVolume); } }

        // 0..1: the sleep timer lets the music sink, the alarm lets it rise; the knob stays where it is
        double fade = 1;
        public double Fade { get { return fade; } set { if (fade == value) return; fade = value; jobs.Add(ApplyVolume); } }

        // the ear hears loudness in steps, so the lower half of the knob needs finer ones
        void ApplyVolume() { if (speaker != null) speaker.OutgoingGain = mute ? 0 : volume * volume * fade * fade; }

        // ---------- equalizer ----------
        public void Equalize(double[] decibel)
        {
            gains = (double[])decibel.Clone();
            if (Interlocked.Exchange(ref equalizing, 1) == 0) jobs.Add(() => { equalizing = 0; ApplyGains(); });
        }

        // How much a band also lifts its neighbours (measured: the stronger the lift, the wider it
        // reaches). Solve takes that out again, so that the sound follows the faders.
        static double Spill(double gain, int away)
        {
            if (away == 0) return gain;
            double near = gain > 0 ? 0.10 + 0.025 * gain : 0.08;
            return gain * (away == 1 ? near : away == 2 ? 0.75 * near * near : 0.5 * near * near * near);
        }

        public static double[] Solve(double[] wish)
        {
            var g = (double[])wish.Clone();
            for (int round = 0; round < 40; round++)
            {
                var next = new double[10];
                for (int i = 0; i < 10; i++)
                {
                    double heard = 0;
                    for (int j = Math.Max(0, i - 3); j <= Math.Min(9, i + 3); j++) heard += Spill(g[j], Math.Abs(i - j));
                    next[i] = Math.Max(-17.9, Math.Min(17.9, g[i] + 0.6 * (wish[i] - heard)));
                }
                g = next;
            }
            return g;
        }

        void ApplyGains()
        {
            if (equalizers.Count < 3) return;
            var g = Solve(gains);
            for (int i = 0; i < 10; i++) equalizers[i / 4].Bands[i % 4].Gain = Math.Pow(10, g[i] / 20);
            // make room for what is lifted, or loud songs would distort
            double room = Math.Pow(10, -0.7 * Math.Max(0, gains.Max()) / 20);
            var f = file;
            var s = stream;
            if (f != null) f.OutgoingGain = room;
            if (s != null) s.OutgoingGain = room;
        }

        // ---------- Windows ----------
        // Windows shows the song at its volume control and sends us the media keys.
        public void Show(bool on, string title, string artist, bool playing)
        {
            jobs.Add(() => {
                if (!running) return;
                if (badge == null)
                {
                    if (!on) return;
                    badge = new MediaPlayer();
                    badge.CommandManager.IsEnabled = false;
                    var k = badge.SystemMediaTransportControls;
                    k.IsPlayEnabled = k.IsPauseEnabled = k.IsNextEnabled = k.IsPreviousEnabled = true;
                    k.ButtonPressed += (s, e) => {
                        if (e.Button == SystemMediaTransportControlsButton.Next) Command = "next";
                        else if (e.Button == SystemMediaTransportControlsButton.Previous) Command = "prev";
                        else if (e.Button == SystemMediaTransportControlsButton.Play && !wanted || e.Button == SystemMediaTransportControlsButton.Pause && wanted) Command = "toggle";
                    };
                }
                var keys = badge.SystemMediaTransportControls;
                keys.IsEnabled = on;
                if (!on) return;
                keys.PlaybackStatus = playing ? MediaPlaybackStatus.Playing : MediaPlaybackStatus.Paused;
                var show = keys.DisplayUpdater;
                show.Type = MediaPlaybackType.Music;
                show.MusicProperties.Title = title;
                show.MusicProperties.Artist = artist;
                show.Update();
            });
        }
    }
}
