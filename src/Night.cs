// Sleep timer and alarm clock: the logic, the tone, the screen and the keys.
using System;
using System.Threading;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace RetroDeck
{
    static class Alarm
    {
        public static readonly string[] Days = { "Every day|Jeden Tag", "Mon - Fri|Mo - Fr", "Sat + Sun|Sa + So", "Once|Einmal" };
        public const int Once = 3;

        // The next time it rings, always later than now.
        public static DateTime Next(DateTime now, int minutes, int days)
        {
            var at = now.Date.AddMinutes(minutes);
            for (int i = 0; i < 9; i++, at = at.AddDays(1))
            {
                bool weekend = at.DayOfWeek == DayOfWeek.Saturday || at.DayOfWeek == DayOfWeek.Sunday;
                if (at > now && !(days == 1 && weekend) && !(days == 2 && !weekend)) break;
            }
            return at;
        }

        public static string Time(int minutes) { return (minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00"); }

        // ---------- a tone of our own: it needs no network ----------
        static SoundPlayer tone;

        public static void Tone(bool on, double loud = 1)
        {
            try
            {
                if (on) { if (tone == null) { tone = Make(loud); tone.PlayLooping(); } }
                else if (tone != null) { tone.Stop(); tone.Dispose(); tone = null; }
            }
            catch (Exception) { tone = null; }          // no sound device
        }

        public static bool Toning { get { return tone != null; } }

        // two soft strokes of a bell, then a rest
        static SoundPlayer Make(double loud)
        {
            const int rate = 44100;
            int count = (int)(rate * 1.8);
            var stream = new MemoryStream();
            var w = new BinaryWriter(stream);
            w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + count * 2); w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(count * 2);
            for (int i = 0; i < count; i++)
            {
                double t = i / (double)rate, v = 0;
                foreach (double start in new[] { 0.0, 0.28 })
                {
                    double s = t - start, pitch = start == 0 ? 880 : 1174.7;
                    if (s < 0) continue;
                    v += Math.Min(1, s / 0.004) * Math.Exp(-s * 5) * (Math.Sin(2 * Math.PI * pitch * s) + 0.35 * Math.Sin(2 * Math.PI * pitch * 2.76 * s) * Math.Exp(-s * 8));
                }
                w.Write((short)(Math.Max(-1, Math.Min(1, v * 0.5 * loud)) * 32000));
            }
            stream.Position = 0;
            var player = new SoundPlayer(stream);
            player.Load();
            return player;
        }

        // ---------- Windows: wake from standby, and stay awake while it rings ----------
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWaitableTimer(IntPtr security, bool manual, string name);
        [DllImport("kernel32.dll")] static extern bool SetWaitableTimer(IntPtr timer, ref long due, int period, IntPtr routine, IntPtr arg, bool resume);
        [DllImport("kernel32.dll")] static extern bool CancelWaitableTimer(IntPtr timer);
        [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint state);
        static IntPtr timer;

        [DllImport("powrprof.dll")] static extern uint PowerGetActiveScheme(IntPtr root, out IntPtr scheme);
        [DllImport("powrprof.dll")] static extern uint PowerReadACValueIndex(IntPtr root, IntPtr scheme, ref Guid group, ref Guid setting, out uint value);
        [DllImport("powrprof.dll")] static extern uint PowerReadDCValueIndex(IntPtr root, IntPtr scheme, ref Guid group, ref Guid setting, out uint value);
        [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr memory);

        // Windows can forbid programs to wake the PC (power options, "allow wake timers").
        public static bool WakeBlocked()
        {
            IntPtr scheme;
            if (PowerGetActiveScheme(IntPtr.Zero, out scheme) != 0) return false;
            try
            {
                Guid sleep = new Guid("238C9FA8-0AAD-41ED-83F4-97BE242C8F20"), timers = new Guid("BD3B718A-0680-4D9D-8AB2-E1D2B4AC806D");
                uint value;
                bool battery = System.Windows.SystemParameters.PowerLineStatus == System.Windows.PowerLineStatus.Offline;
                uint error = battery ? PowerReadDCValueIndex(IntPtr.Zero, scheme, ref sleep, ref timers, out value) : PowerReadACValueIndex(IntPtr.Zero, scheme, ref sleep, ref timers, out value);
                return error == 0 && value != 1;        // 0 = none, 2 = only those of Windows itself
            }
            finally { LocalFree(scheme); }
        }

        public static bool WakePc(DateTime? at)
        {
            if (timer == IntPtr.Zero) timer = CreateWaitableTimer(IntPtr.Zero, true, null);
            if (at == null) return CancelWaitableTimer(timer);
            long due = at.Value.ToUniversalTime().ToFileTimeUtc();
            return SetWaitableTimer(timer, ref due, 0, IntPtr.Zero, IntPtr.Zero, true);
        }

        public static void StayAwakeDark() { SetThreadExecutionState(0x80000001); }         // the PC, not the screen
        public static void StayAwake(bool on) { SetThreadExecutionState(on ? 0x80000003 : 0x80000000); }
    }

    partial class Deck
    {
        const double FadeOut = 30, FadeIn = 30;         // seconds
        static readonly int[] SleepSteps = { 15, 30, 45, 60, 90, 120 };
        static readonly int[] Loudness = { 25, 40, 55, 70, 85, 100 };

        System.Windows.Controls.Image screenPicture;
        System.Windows.Threading.DispatcherTimer nightWatch;
        bool asleep;                    // the display is dimmed and shows the clock
        View viewBeforeSleep;

        // ---------- sleep timer ----------
        double sleepAt = -1;            // when it goes off, on our own clock
        int sleepStep = -1;
        double quietUntil = -1;         // a moment after the end the volumes go back to what they were
        double volumeBefore = -1;
        string dimmedApp;

        double SleepLeft { get { return sleepAt < 0 ? -1 : Math.Max(0, sleepAt - clock.Elapsed.TotalSeconds); } }

        void SetSleep(int minutes)
        {
            sleepAt = minutes <= 0 ? -1 : clock.Elapsed.TotalSeconds + minutes * 60;
            sleepStep = Array.IndexOf(SleepSteps, minutes);
            if (!ringing) Loud();
            Say(minutes <= 0 ? T("SLEEP TIMER OFF|SLEEP-TIMER AUS") : T("OFF IN |AUS IN ") + minutes + " MIN");
        }

        // Z: the next step; while the music is already fading, a little more time.
        void NextSleep()
        {
            if (sleepAt >= 0 && SleepLeft <= FadeOut) { SetSleep(15); return; }
            SetSleep(sleepStep + 1 < SleepSteps.Length ? SleepSteps[sleepStep + 1] : 0);
        }

        // how loud the music is meant to be right now, 0..1 of the usual
        void Dim(double part)
        {
            sound.Fade = part;
            if (Own || Source_ == null) return;
            dimmedApp = Source_.AppId;
            player.Dim(dimmedApp, part);
        }

        void Loud()
        {
            quietUntil = -1;
            sound.Fade = 1;
            if (volumeBefore >= 0) { sound.Volume = volumeBefore; volumeBefore = -1; }
            if (dimmedApp != null) player.Dim(dimmedApp, 1);
            dimmedApp = null;
        }

        void StopMusic()
        {
            if (radio.On) { if (radio.Playing || radio.Held) radio.Stop(); radioTrack = null; }
            else if (music.On) { if (music.Playing) music.Toggle(); musicTrack = null; }
            else media.Send("hush");
        }

        void FallAsleep()
        {
            sleepAt = -1; sleepStep = -1;
            StopMusic();
            quietUntil = clock.Elapsed.TotalSeconds + 2.5;
            if (AlarmWaits) Doze(true);         // somebody has to ring in the morning
            else PowerOff(true);
        }

        // The clock, with little light.
        void Doze(bool on)
        {
            if (asleep == on) return;
            asleep = on;
            screenPicture.Opacity = on ? 0.35 : 1;
            glow.Opacity = on ? 0.15 : 0.6;
            if (on)
            {
                CloseList();
                viewBeforeSleep = InEq() || InAlarm() ? viewBeforeList : settings.View;
                settings.View = View.Clock;
            }
            else settings.View = viewBeforeSleep;
            oel.Wipe();
        }

        // ---------- alarm clock ----------
        DateTime alarmAt = DateTime.MaxValue;   // the next time, including a snooze
        bool snoozing, ringing, alarmHeard;
        double ringSince, ringTried;            // since when it rings; when the sound was last fine or started anew
        double wakeTried;
        View viewBeforeRing;
        int alarmField, typed = -1;             // the chosen field; the first digit typed
        double closeAsked = -10;
        bool wakeTold;

        bool AlarmWaits { get { return settings.AlarmOn || snoozing; } }
        bool InAlarm() { return settings.View == View.Alarm; }

        void StartNight()
        {
            PlanAlarm();
            // its own clock: the display may stand still while the monitor is off or the window is down
            nightWatch = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(250) };
            nightWatch.Tick += (s, e) => WatchNight();
            nightWatch.Start();
            PreviewKeyDown += (s, e) => Doze(false);
            PreviewMouseDown += (s, e) => Doze(false);
        }

        void EndNight()
        {
            if (nightWatch != null) nightWatch.Stop();
            Alarm.Tone(false);
            Alarm.WakePc(null);
            Alarm.StayAwake(false);
            if (asleep) settings.View = viewBeforeSleep;
            if (volumeBefore >= 0) sound.Volume = volumeBefore;
            if (dimmedApp != null) player.DimNow(dimmedApp, 1);
        }

        void PlanAlarm()
        {
            snoozing = false;
            alarmAt = settings.AlarmOn ? Alarm.Next(DateTime.Now, settings.AlarmTime, settings.AlarmDays) : DateTime.MaxValue;
            PlanWake();
        }

        // a little earlier, so that the network is back in time
        void PlanWake()
        {
            if (AlarmWaits && settings.AlarmWake) Alarm.WakePc(alarmAt.AddSeconds(-110)); else Alarm.WakePc(null);
            // said once, and only when somebody sets the alarm, not at every start
            if (AlarmWaits && settings.AlarmWake && !wakeTold && clock.Elapsed.TotalSeconds > 10 && Alarm.WakeBlocked())
            {
                wakeTold = true;
                Notice(T("WINDOWS FORBIDS WAKING THE PC: LEAVE IT ON, OR ALLOW WAKE TIMERS IN THE POWER OPTIONS|WINDOWS VERBIETET DAS AUFWECKEN: PC ANLASSEN ODER IN DEN ENERGIEOPTIONEN ZEITGEBER ZUR AKTIVIERUNG ZULASSEN"));
            }
        }

        void WatchNight()
        {
            if (closingAt >= 0)
            {
                // the sound says goodbye together with the picture
                if (Own) sound.Fade = Math.Min(sound.Fade, Math.Max(0, 1 - (clock.Elapsed.TotalSeconds - closingAt) / (Oel.OutroLength - 0.4)));
                return;
            }
            if (radio.On) radio.Watch();
            double t = clock.Elapsed.TotalSeconds;
            WarmUp(t);
            if (sleepAt >= 0)
            {
                if (t >= sleepAt) FallAsleep();
                else if (sleepAt - t < FadeOut) Dim((sleepAt - t) / FadeOut);
            }
            if (quietUntil >= 0 && t > quietUntil) Loud();

            var now = DateTime.Now;
            if (AlarmWaits && now >= alarmAt)
            {
                bool late = (now - alarmAt).TotalMinutes > 30;      // the PC was asleep or the clock was changed
                if (!snoozing && settings.AlarmDays == Alarm.Once) { settings.AlarmOn = false; settings.Save(); }
                PlanAlarm();
                if (late) Notice(T("ALARM MISSED|WECKER VERPASST")); else Ring();
            }
            // the clock of the PC was put back
            else if (settings.AlarmOn && !snoozing && Alarm.Next(now, settings.AlarmTime, settings.AlarmDays) < alarmAt) PlanAlarm();
            if (ringing) FollowRing(t);
        }

        Station AlarmStation { get { return radio.AlarmStation ?? (radio.Favorites.Count > 0 ? radio.Favorites[0] : radio.Station); } }

        // ---------- 90 seconds before: does the station of the alarm send? ----------
        double checkSince = -1, sparesAsked;
        string checkUrl;
        volatile List<Station> spares;          // other addresses of a station that is silent
        Station alarmSpare;                     // the one of them that plays; only for this morning, nothing is saved

        // The stations to fetch ahead for the alarm, or null when it is not due soon.
        List<Station> AlarmCheck(double t)
        {
            bool due = AlarmWaits && !ringing && settings.AlarmWith == 0 && AlarmStation != null && alarmAt != DateTime.MaxValue && (alarmAt - DateTime.Now).TotalSeconds < 90;
            if (!due)
            {
                if (checkSince >= 0 && !ringing) Alarm.StayAwake(false);
                checkSince = -1;
                return null;
            }
            var s = AlarmStation;
            if (checkSince < 0 || checkUrl != s.Url)
            {
                checkSince = t; checkUrl = s.Url; sparesAsked = -99;
                spares = null; alarmSpare = null;
                Alarm.StayAwakeDark();          // the PC woke up for this and must not doze off again
            }
            var fetch = new List<Station> { s };
            if (radio.Fetched(s.Url) != 0) { alarmSpare = null; return fetch; }
            if (t - checkSince < 20) return fetch;
            var found = spares;
            if (found == null || found.Count == 0)
            {
                if (t - sparesAsked > 15)
                {
                    sparesAsked = t;
                    ThreadPool.QueueUserWorkItem(x => { var o = Radio.Others(s); if (checkUrl == s.Url) spares = o; });
                }
                return fetch;
            }
            fetch.AddRange(found);
            alarmSpare = found.FirstOrDefault(o => radio.Fetched(o.Url) == 1);
            return fetch;
        }

        void Ring()
        {
            if (ringing) return;
            Doze(false);
            sleepAt = -1; sleepStep = -1;
            Loud();
            Alarm.StayAwake(true);
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            CloseList();
            viewBeforeRing = InAlarm() || InEq() ? viewBeforeList : settings.View;
            // an alarm nobody hears is none
            ReadVolume();
            if (muted) { muted = false; volume.SetMute(false); }
            if (level < 0.25f) { level = 0.25f; volume.Set(level); }
            sound.Mute = false;
            volumeBefore = sound.Volume;
            sound.Volume = settings.AlarmVolume / 100.0;
            sound.Fade = 0.15;
            ringing = true;
            alarmHeard = false;
            ringSince = ringTried = clock.Elapsed.TotalSeconds;
            Wake();
            settings.View = View.Clock;
            oel.Wipe();
            ShowKnob();
        }

        // Starts what the alarm plays.
        void Wake()
        {
            wakeTried = clock.Elapsed.TotalSeconds;
            if (settings.AlarmWith == 0 && AlarmStation != null) { radio.Remember(radio.IsFavorite(AlarmStation)); Tune(alarmSpare ?? AlarmStation); }
            else if (settings.AlarmWith == 1 && music.Count > 0) MusicOn(true);
            else { StopMusic(); Alarm.Tone(true, settings.AlarmVolume / 100.0); }
            CloseList();
        }

        void FollowRing(double t)
        {
            bool onlyTone = settings.AlarmWith == 2 || (settings.AlarmWith == 0 ? AlarmStation == null : music.Count == 0);
            sound.Fade = Math.Min(1, 0.15 + 0.85 * (t - ringSince) / FadeIn);
            if (!onlyTone)
            {
                // somebody is up and has switched to another player
                if (alarmHeard && !Own) { ringing = false; Alarm.Tone(false); Alarm.StayAwake(false); quietUntil = t; return; }
                if (Own && sound.Sounding && sound.Silence < 5) { alarmHeard = true; ringTried = t; if (Alarm.Toning) Alarm.Tone(false); }
                // no network yet, or the station is gone: ring anyway and keep trying
                else if (t - ringTried > 12)
                {
                    Alarm.Tone(true, settings.AlarmVolume / 100.0);
                    if (t - wakeTried > 25) { alarmSpare = null; Wake(); settings.View = View.Clock; }
                }
            }
            if (t - ringSince > 3600) StopRing();               // nobody there
        }

        void StopRing()
        {
            if (!ringing) return;
            EndRing();
            settings.View = viewBeforeRing;
            oel.Wipe();
            Say(T("GOOD MORNING|GUTEN MORGEN"));
        }

        void EndRing()
        {
            ringing = false;
            Alarm.Tone(false);
            Alarm.StayAwake(false);
            if (Own) StopMusic();
            quietUntil = clock.Elapsed.TotalSeconds + 1;
        }

        void Snooze()
        {
            if (!ringing) return;
            EndRing();
            snoozing = true;
            alarmAt = DateTime.Now.AddMinutes(10);
            PlanWake();
            settings.View = viewBeforeRing;
            Doze(true);
            Say(T("10 MORE MINUTES|NOCH 10 MINUTEN"));
        }

        bool RingKey(Key key)
        {
            if (!ringing) return false;
            if (key == Key.Space || key == Key.Enter || key == Key.Escape) StopRing();
            else if (key == Key.Z || key == Key.M) Snooze();
            else return false;
            return true;
        }

        // ---------- setting the alarm ----------
        void ToggleAlarmScreen()
        {
            if (InAlarm()) settings.View = viewBeforeList;
            else
            {
                CloseList(); LeaveReview();
                if (!InEq()) viewBeforeList = settings.View;
                settings.View = View.Alarm;
                alarmField = 0;
            }
            typed = -1;
            oel.Wipe();
        }

        void SwitchAlarm()
        {
            settings.AlarmOn = !AlarmWaits;
            AlarmChanged();
            if (!InAlarm()) Say(settings.AlarmOn ? T("ALARM |WECKER ") + Alarm.Time(settings.AlarmTime) : T("ALARM OFF|WECKER AUS"));
        }

        void AlarmChanged() { PlanAlarm(); settings.Save(); }

        void SetAlarmTime(int minutes)
        {
            settings.AlarmTime = (minutes % 1440 + 1440) % 1440;
            settings.AlarmOn = true;
            AlarmChanged();
        }

        void ChangeAlarm(int field, int step)
        {
            alarmField = field;
            typed = -1;
            int time = settings.AlarmTime;
            if (field == 0) SetAlarmTime(time + Math.Sign(step) * 60);
            else if (field == 1)
            {
                // steps of five go to 5, 10, 15 ...
                int minute = time % 60, next = Math.Abs(step) == 5 ? (step > 0 ? minute / 5 * 5 + 5 : (minute + 4) / 5 * 5 - 5) : minute + step;
                SetAlarmTime(time - minute + (next + 60) % 60);
            }
            else if (field == 2) { settings.AlarmDays = (settings.AlarmDays + Math.Sign(step) + 4) % 4; AlarmChanged(); }
            else
            {
                var all = AlarmStations();
                int count = all.Count + 2, at = settings.AlarmWith > 0 ? all.Count + settings.AlarmWith - 1 : all.Count == 0 ? 1 : all.FindIndex(s => s.Url == AlarmStation.Url);
                WakeWith((at + Math.Sign(step) + count) % count, all);
            }
        }

        List<Station> AlarmStations()
        {
            var all = radio.Favorites.ToList();
            foreach (var s in new[] { radio.Station, radio.AlarmStation }) if (s != null && all.All(x => x.Url != s.Url)) all.Add(s);
            return all;
        }

        // choice: one of the stations, then my music, then the tone
        void WakeWith(int choice, List<Station> all)
        {
            settings.AlarmWith = choice < all.Count ? 0 : choice - all.Count + 1;
            if (choice < all.Count) { radio.AlarmStation = all[choice]; radio.Save(); }
            AlarmChanged();
        }

        string AlarmWithName()
        {
            if (settings.AlarmWith == 1) return music.Count > 0 ? T("My music|Eigene Musik") : T("Tone (my music is empty)|Weckton (keine eigene Musik)");
            if (settings.AlarmWith == 2) return T("Tone|Weckton");
            return AlarmStation == null ? T("Tone (no station yet)|Weckton (noch kein Sender)") : AlarmStation.Name;
        }

        // 0 7 3 0: hours first, then minutes
        void TypeAlarm(int digit)
        {
            int hours = settings.AlarmTime / 60, minute = settings.AlarmTime % 60;
            if (alarmField > 1) { alarmField = 0; typed = -1; }
            if (alarmField == 0)
            {
                if (typed >= 0) { hours = Math.Min(23, typed * 10 + digit); typed = -1; alarmField = 1; }
                else { hours = digit; if (digit > 2) alarmField = 1; else typed = digit; }
            }
            else if (typed >= 0) { minute = typed * 10 + digit; typed = -1; }
            else { minute = digit; if (digit < 6) typed = digit; }
            SetAlarmTime(hours * 60 + minute);
        }

        bool AlarmKey(KeyEventArgs e)
        {
            if (!InAlarm() || Keyboard.Modifiers != ModifierKeys.None) return false;
            if (e.Key == Key.Left || e.Key == Key.Right || e.Key == Key.Tab) { alarmField = (alarmField + (e.Key == Key.Left ? 3 : 1)) % 4; typed = -1; }
            else if (e.Key == Key.Up) ChangeAlarm(alarmField, 1);
            else if (e.Key == Key.Down) ChangeAlarm(alarmField, -1);
            else if (e.Key >= Key.D0 && e.Key <= Key.D9) TypeAlarm(e.Key - Key.D0);
            else if (e.Key >= Key.NumPad0 && e.Key <= Key.NumPad9) TypeAlarm(e.Key - Key.NumPad0);
            else if (e.Key == Key.Enter) SwitchAlarm();
            else if (e.Key == Key.Escape) ToggleAlarmScreen();
            else return false;
            return true;
        }

        void AlarmMouse(double x, double y)
        {
            if (y < 11) { if (x > 200) SwitchAlarm(); return; }
            int field = Oel.AlarmField(x, y);
            ChangeAlarm(field, field > 1 ? 1 : (y < 38 ? 1 : -1) * (field == 1 ? 5 : 1));
        }

        static string Remaining(TimeSpan left)
        {
            int minutes = (int)Math.Ceiling(left.TotalMinutes);
            if (minutes >= 2880) return "IN " + minutes / 1440 + T(" DAYS| TAGEN");
            return "IN " + (minutes >= 60 ? minutes / 60 + T(" H | STD ") : "") + minutes % 60 + " MIN";
        }

        void FillNight(Frame f)
        {
            f.SleepLeft = SleepLeft;
            f.Ringing = ringing;
            f.AlarmOn = AlarmWaits;
            f.AlarmText = AlarmWaits && (alarmAt - DateTime.Now).TotalHours < 24 ? alarmAt.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture) : null;
            if (!InAlarm()) return;
            f.AlarmTime = settings.AlarmTime;
            f.AlarmAt = alarmField;
            f.AlarmDays = Alarm.Days[settings.AlarmDays];
            f.AlarmWith = AlarmWithName();
            f.AlarmNote = AlarmWaits ? (snoozing ? T("SNOOZE |SCHLUMMERN ") : "") + Remaining(alarmAt - DateTime.Now) : T("ENTER: SWITCH ON|ENTER: EINSCHALTEN");
        }

        MenuItem SleepMenu()
        {
            var menu = Item("Sleep timer (Z)|Sleep-Timer (Z)", sleepAt >= 0, null);
            menu.Items.Add(Pick("Off|Aus", sleepAt < 0, () => SetSleep(0)));
            foreach (int m in SleepSteps) { int n = m; menu.Items.Add(Pick(n + T(" minutes| Minuten"), sleepAt >= 0 && sleepStep >= 0 && SleepSteps[sleepStep] == n, () => SetSleep(n))); }
            return menu;
        }

        MenuItem AlarmMenu()
        {
            var menu = Item("Alarm clock|Wecker", AlarmWaits, null);
            menu.Items.Add(Item("Set the alarm (W)|Wecker stellen (W)", InAlarm(), () => { if (!InAlarm()) ToggleAlarmScreen(); }));
            menu.Items.Add(Flip(T("Alarm at |Wecken um ") + Alarm.Time(settings.AlarmTime), AlarmWaits, SwitchAlarm));
            menu.Items.Add(new Separator());
            var days = Item("Days|Tage", false, null);
            for (int i = 0; i < Alarm.Days.Length; i++) { int n = i; days.Items.Add(Pick(Alarm.Days[i], settings.AlarmDays == i, () => { settings.AlarmDays = n; AlarmChanged(); })); }
            menu.Items.Add(days);
            var with = Item("Wake me with|Wecken mit", false, null);
            var all = AlarmStations();
            for (int i = 0; i < all.Count; i++) { int n = i; with.Items.Add(Pick(all[i].Name.Replace('|', ' ').Replace("_", "__"), settings.AlarmWith == 0 && AlarmStation.Url == all[i].Url, () => WakeWith(n, all))); }
            if (all.Count > 0) with.Items.Add(new Separator());
            with.Items.Add(Pick("My music|Eigene Musik", settings.AlarmWith == 1, () => WakeWith(all.Count, all)));
            with.Items.Add(Pick("Tone|Weckton", settings.AlarmWith == 2, () => WakeWith(all.Count + 1, all)));
            menu.Items.Add(with);
            var loud = Item("Volume|Lautstärke", false, null);
            foreach (int v in Loudness) { int n = v; loud.Items.Add(Pick(n + " %", settings.AlarmVolume == n, () => { settings.AlarmVolume = n; settings.Save(); })); }
            menu.Items.Add(loud);
            menu.Items.Add(Flip("Wake the PC from standby|PC aus dem Standby wecken", settings.AlarmWake, () => { settings.AlarmWake = !settings.AlarmWake; PlanWake(); settings.Save(); }));
            return menu;
        }
    }

    public partial class Oel
    {
        static readonly string[] MoonSign = { "0011100", "0111000", "1110000", "1110000", "1111001", "0111111", "0011110" };
        static readonly string[] BellSign = { "0001000", "0011100", "0111110", "0111110", "0111110", "1111111", "0001000" };

        void Sign(string[] rows, int x, int y, float v)
        {
            for (int j = 0; j < rows.Length; j++) for (int i = 0; i < rows[j].Length; i++) if (rows[j][i] == '1' || rows[j][i] == '#') Set(x + i, y + j, v);
        }

        // hours, minutes, days, what it plays
        public static int AlarmField(double x, double y) { return x < 60 ? 0 : x < 121 ? 1 : y < 37 ? 2 : 3; }

        // sleep timer and alarm in the corners of the clock
        void NightSigns(Frame f)
        {
            if (f.SleepLeft >= 0)
            {
                ink = Hot; Sign(MoonSign, 3, 3, 1f);
                ink = Glow; Label(f.SleepLeft < 60 ? (int)Math.Ceiling(f.SleepLeft) + " S" : (int)Math.Ceiling(f.SleepLeft / 60) + " MIN", 13, 3, 0.95f);
            }
            if (f.AlarmOn)
            {
                int wide = f.AlarmText == null ? 0 : Pixel(f.AlarmText).W + 3;
                ink = Hot; Sign(BellSign, 246 - wide, 3, 1f);
                ink = Glow; if (f.AlarmText != null) LabelRight(f.AlarmText, 254, 3, 0.95f);
            }
            ink = Glow;
        }

        void AlarmScreen(Frame f)
        {
            ink = Silver;
            Label(Lang.T("ALARM|WECKER"), 2, 1, 0.95f);
            ink = Glow;
            LabelCenter(f.AlarmNote, 1, f.AlarmOn ? 1f : 0.5f);
            ink = f.AlarmOn ? Hot : Glow;
            LabelRight(f.AlarmOn ? Lang.T("ON|AN") : Lang.T("OFF|AUS"), 254, 1, f.AlarmOn ? 1f : 0.45f);
            ink = Glow;
            Rect(0, 10, W, 1, 0.4f);

            float lit = f.AlarmOn ? 1f : 0.55f;
            for (int part = 0; part < 2; part++)
            {
                var m = Text((part == 0 ? f.AlarmTime / 60 : f.AlarmTime % 60).ToString("00"), 36, true);
                int cx = part == 0 ? 31 : 88;
                bool chosen = f.AlarmAt == part;
                if (chosen) Chrome(m, cx - m.W / 2, 15, lit, (f.Time % 3) * 120 - 40, 0, W);
                else Blit(m, cx - m.W / 2, 15, 0.75f * lit, 0, W);
                if (!chosen) continue;
                ink = Hot;
                for (int i = 0; i < 3; i++) { Rect(cx - i, 14 + i, 1 + 2 * i, 1, 1f); Rect(cx - i, 62 - i, 1 + 2 * i, 1, 1f); }
                ink = Glow;
            }
            Rect(58, 32, 3, 3, f.Blink ? lit : 0.3f); Rect(58, 44, 3, 3, f.Blink ? lit : 0.3f);

            for (int row = 0; row < 2; row++)
            {
                int y = row == 0 ? 13 : 39;
                bool chosen = f.AlarmAt == 2 + row;
                ink = chosen ? Hot : Glow;
                Rect(122, y + 1, 2, 22, chosen ? 1f : 0.25f);
                Label(row == 0 ? Lang.T("DAYS|TAGE") : Lang.T("WAKE WITH|WECKEN MIT"), 129, y + 1, chosen ? 1f : 0.55f);
                ink = chosen ? Silver : Glow;
                Marquee(row == 0 ? Lang.T(f.AlarmDays) : f.AlarmWith, 11, chosen, 129, y + 9, 125, 0.95f * Math.Max(0.7f, lit), f.Time % 60);
            }
            ink = Glow;
        }
    }
}
