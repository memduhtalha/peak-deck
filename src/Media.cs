// Song data from the Windows media controls, polled on a background thread.
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Windows.Foundation;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace RetroDeck
{
    public class Track
    {
        public string Title = "", Artist = "", Source = "", AppId = "";
        public bool Playing, PrevEnabled = true, NextEnabled = true, Shuffle, CanShuffle, CanRepeat;
        public int Repeat;          // 0 = off, 1 = all, 2 = this song
        public double Position, Length;
        public long Stamp = Stopwatch.GetTimestamp();
        public byte[] Cover;
        public int CoverId;
        public bool Live;           // internet radio: no length, but a memory
        public double Behind, Room; // seconds behind the program on air, seconds we could go back from here

        public double Now()
        {
            double p = Position;
            if (Playing) p += (Stopwatch.GetTimestamp() - Stamp) / (double)Stopwatch.Frequency;
            return Length > 0 ? Math.Max(0, Math.Min(Length, p)) : Math.Max(0, p);
        }
    }

    public class MediaWatcher
    {
        public static Action<double> Scrub;     // Apple Music: its own time line instead (see PlayerVolume)
        public volatile Track Current;
        public volatile string Error;
        public volatile string Log;         // what the last command did, for diagnosis
        readonly BlockingCollection<string> commands = new BlockingCollection<string>();
        readonly AutoResetEvent pollNow = new AutoResetEvent(false);
        volatile GlobalSystemMediaTransportControlsSessionManager shared;
        string chosen;          // null = whatever Windows calls the current player
        string coverKey = "";
        byte[] cover;
        int coverId, coverTries;

        // Wait for a Windows Runtime call without needing the full Windows SDK.
        static T Wait<T>(IAsyncOperation<T> operation)
        {
            var watch = Stopwatch.StartNew();
            while (operation.Status == AsyncStatus.Started)
            {
                if (watch.ElapsedMilliseconds > 1500) throw new TimeoutException("Windows media controls did not answer");
                Thread.Sleep(5);
            }
            if (operation.Status != AsyncStatus.Completed) throw new InvalidOperationException("Windows media call failed");
            return operation.GetResults();
        }

        public void Start()
        {
            var t = new Thread(Run);
            t.IsBackground = true;
            t.Start();
            // commands run on their own thread: they must not wait for a slow poll
            var c = new Thread(Commander);
            c.IsBackground = true;
            c.Start();
        }

        void Commander()
        {
            foreach (var command in commands.GetConsumingEnumerable())
            {
                try
                {
                    var m = shared;
                    if (m != null) Execute(m, command);
                }
                catch (Exception) { }
                Interlocked.Decrement(ref pending);
                pollNow.Set();          // look at the result right away
            }
        }

        // "toggle", "next", "prev", "source" or "jump:N"
        public void Send(string command) { Interlocked.Increment(ref pending); commands.Add(command); }
        public bool Idle { get { return pending == 0; } }       // all commands are through
        int pending;

        readonly object seekLock = new object();
        string seekKey;             // the song we jumped in, null = the player's own report counts
        double seekPos;
        DateTimeOffset seekAsked;
        long seekStamp;

        void Run()
        {
            GlobalSystemMediaTransportControlsSessionManager manager = null;
            while (true)
            {
                try
                {
                    if (manager == null)
                        manager = Wait(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
                    shared = manager;
                    pollNow.WaitOne(250);
                    Poll(manager);
                    Error = null;
                }
                catch (Exception ex)
                {
                    Error = ex.GetBaseException().Message;
                    manager = null;
                    shared = null;
                    Current = null;
                    Thread.Sleep(1000);
                }
            }
        }

        GlobalSystemMediaTransportControlsSession Session(GlobalSystemMediaTransportControlsSessionManager m)
        {
            if (chosen != null)
            {
                var s = m.GetSessions().FirstOrDefault(x => x.SourceAppUserModelId == chosen);
                if (s != null) return s;
                chosen = null;
            }
            // our own internet radio is also a session: it is not a source here
            var current = m.GetCurrentSession();
            return current == null || !Own(current) ? current : Sessions(m).FirstOrDefault();
        }

        static bool Own(GlobalSystemMediaTransportControlsSession s) { return s.SourceAppUserModelId.Equals(Radio.Own, StringComparison.OrdinalIgnoreCase); }

        static System.Collections.Generic.List<GlobalSystemMediaTransportControlsSession> Sessions(GlobalSystemMediaTransportControlsSessionManager m)
        {
            return m.GetSessions().Where(s => !Own(s)).ToList();
        }

        // Is the shown player the last one? Then the next source is the radio.
        public volatile bool AtEnd = true;
        volatile string hushed;         // the player we paused for the radio

        static bool Plays(GlobalSystemMediaTransportControlsSession s)
        {
            return s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
        }

        void Execute(GlobalSystemMediaTransportControlsSessionManager m, string command)
        {
            var s = Session(m);
            // "jump:3" = skip forward to the 4th entry of Apple Music's queue
            if (command.StartsWith("jump:"))
            {
                var apple = m.GetSessions().FirstOrDefault(x => x.SourceAppUserModelId.IndexOf("AppleMusic", StringComparison.OrdinalIgnoreCase) >= 0);
                if (apple == null) return;
                chosen = apple.SourceAppUserModelId;
                int steps = int.Parse(command.Substring(5)) + 1;
                // Apple Music may bring itself to the front when the song changes
                var window = Process.GetProcessesByName("AppleMusic").Select(p => p.MainWindowHandle).FirstOrDefault(h => h != IntPtr.Zero);
                var guard = new WindowGuard(window);
                for (int i = 0; i < steps; i++)
                {
                    Wait(apple.TrySkipNextAsync());
                    Thread.Sleep(250);
                }
                guard.Finish(600);
                return;
            }
            if (command == "hush")
            {
                if (s != null && Plays(s)) { hushed = s.SourceAppUserModelId; Wait(s.TryPauseAsync()); }
                return;
            }
            if (command == "first" || command == "wake")
            {
                var all = Sessions(m);
                if (command == "first") chosen = all.Count == 0 ? null : all[0].SourceAppUserModelId;
                var paused = all.FirstOrDefault(x => x.SourceAppUserModelId == hushed);
                hushed = null;
                if (paused != null && !Plays(paused)) { chosen = paused.SourceAppUserModelId; Wait(paused.TryPlayAsync()); }
                return;
            }
            if (command == "source")
            {
                var all = Sessions(m);
                if (all.Count == 0) return;
                int i = s == null ? -1 : all.FindIndex(x => x.SourceAppUserModelId == s.SourceAppUserModelId);
                chosen = all[(i + 1) % all.Count].SourceAppUserModelId;
            }
            else if (s != null)
            {
                bool ok = false;
                var controls = s.GetPlaybackInfo().Controls;
                var shown = Current;
                if (command == "toggle") ok = Wait(s.TryTogglePlayPauseAsync());
                else if (command.StartsWith("shuffle:")) ok = Wait(s.TryChangeShuffleActiveAsync(command == "shuffle:1"));
                else if (command.StartsWith("repeat:"))
                    ok = Wait(s.TryChangeAutoRepeatModeAsync(command == "repeat:1" ? Windows.Media.MediaPlaybackAutoRepeatMode.List : command == "repeat:2" ? Windows.Media.MediaPlaybackAutoRepeatMode.Track : Windows.Media.MediaPlaybackAutoRepeatMode.None));
                else if (command == "next") ok = Wait(s.TrySkipNextAsync());
                else if (command == "prev")
                {
                    // like a normal player: late in the song, "back" goes to its start first
                    if (shown != null && shown.Length > 0 && shown.Now() > 3 && controls.IsPlaybackPositionEnabled)
                        ok = Wait(s.TryChangePlaybackPositionAsync(0));
                    else ok = Wait(s.TrySkipPreviousAsync());
                }
                else if (command.StartsWith("seek:") || command.StartsWith("seekto:"))
                {
                    if (shown != null && shown.Length > 0)
                    {
                        double target = command.StartsWith("seekto:")
                            ? double.Parse(command.Substring(7), System.Globalization.CultureInfo.InvariantCulture)
                            : shown.Now() + double.Parse(command.Substring(5), System.Globalization.CultureInfo.InvariantCulture);
                        target = Math.Max(0, Math.Min(shown.Length - 1, target));
                        var asked = DateTimeOffset.Now;
                        var scrub = Scrub;
                        if (!controls.IsPlaybackPositionEnabled && PlayerVolume.IsApple(s.SourceAppUserModelId) && scrub != null) { scrub(target); ok = true; }
                        else ok = Wait(s.TryChangePlaybackPositionAsync((long)(target * 10000000)));
                        if (ok) lock (seekLock) { seekPos = target; seekAsked = asked; seekStamp = Stopwatch.GetTimestamp(); seekKey = shown.AppId + "|" + shown.Title + "|" + shown.Artist; }
                    }
                }
                Log = command + ": accepted=" + ok + ", previous enabled=" + controls.IsPreviousEnabled + ", next enabled=" + controls.IsNextEnabled + ", app=" + ShortName(s.SourceAppUserModelId);
            }
        }

        public static string ShortName(string id)
        {
            // Store apps end in "!App", so name the two music apps directly.
            if (id.IndexOf("AppleMusic", StringComparison.OrdinalIgnoreCase) >= 0) return "APPLE MUSIC";
            if (id.IndexOf("Spotify", StringComparison.OrdinalIgnoreCase) >= 0) return "SPOTIFY";
            string n = id.Split('!', '\\').Last();
            if (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) n = n.Substring(0, n.Length - 4);
            n = n.Split('.').Last();
            return n.Length > 14 ? n.Substring(0, 14).ToUpperInvariant() : n.ToUpperInvariant();
        }

        void Poll(GlobalSystemMediaTransportControlsSessionManager m)
        {
            var s = Session(m);
            var order = Sessions(m);
            AtEnd = s == null || order.Count == 0 || order[order.Count - 1].SourceAppUserModelId == s.SourceAppUserModelId;
            if (s == null) { Current = null; return; }
            var props = Wait(s.TryGetMediaPropertiesAsync());
            var line = s.GetTimelineProperties();
            var t = new Track();
            t.Title = props.Title ?? "";
            t.Artist = props.Artist ?? "";
            t.AppId = s.SourceAppUserModelId;
            t.Source = ShortName(s.SourceAppUserModelId);
            var info = s.GetPlaybackInfo();
            t.Playing = info.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            t.PrevEnabled = info.Controls.IsPreviousEnabled;
            t.NextEnabled = info.Controls.IsNextEnabled;
            t.CanShuffle = info.Controls.IsShuffleEnabled;
            t.CanRepeat = info.Controls.IsRepeatEnabled;
            t.Shuffle = info.IsShuffleActive == true;
            var again = info.AutoRepeatMode;
            t.Repeat = again == Windows.Media.MediaPlaybackAutoRepeatMode.List ? 1 : again == Windows.Media.MediaPlaybackAutoRepeatMode.Track ? 2 : 0;
            t.Length = Math.Max(0, line.EndTime.TotalSeconds);
            t.Position = line.Position.TotalSeconds;
            if (t.Playing && t.Length > 0)
            {
                double age = (DateTimeOffset.Now - line.LastUpdatedTime).TotalSeconds;
                if (age > 0 && age < 36000) t.Position += age;
            }
            // Many players report their position only every few seconds. After a jump, go on
            // from where we jumped to until they report something newer.
            lock (seekLock)
            {
                if (seekKey != null && (seekKey != t.AppId + "|" + t.Title + "|" + t.Artist || line.LastUpdatedTime > seekAsked)) seekKey = null;
                if (seekKey != null)
                {
                    long stamp = Stopwatch.GetTimestamp();
                    if (t.Playing) seekPos += (stamp - seekStamp) / (double)Stopwatch.Frequency;
                    seekStamp = stamp;
                    t.Position = seekPos;
                }
            }

            string key = t.Title + "|" + t.Artist;
            if (key != coverKey) { coverKey = key; cover = null; coverTries = 0; coverId++; }
            // Some players deliver the picture a moment after the title.
            // Apple Music hands out a grey placeholder first and the real cover a moment later:
            // look again a few times during the first seconds of a song.
            if (coverTries < 40) coverTries++;
            if (props.Thumbnail != null && coverTries < 40 && (cover == null || coverTries % 4 == 0))
            {
                try
                {
                    using (var stream = Wait(props.Thumbnail.OpenReadAsync()))
                    using (var reader = new DataReader(stream.GetInputStreamAt(0)))
                    {
                        uint size = (uint)Math.Min(stream.Size, 8000000UL);
                        Wait<uint>(reader.LoadAsync(size));
                        if (size > 0)
                        {
                            var bytes = new byte[size];
                            reader.ReadBytes(bytes);
                            if (cover == null || !bytes.SequenceEqual(cover)) { cover = bytes; coverId++; }
                        }
                    }
                }
                catch (Exception) { }
            }
            t.Cover = cover;
            t.CoverId = coverId;
            Current = t;
        }
    }
}
