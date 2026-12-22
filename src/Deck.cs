// The head unit: faceplate, knob, buttons, menu, settings and the 60 fps loop.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Path = System.IO.Path;
using Path_ = System.Windows.Shapes.Path;

namespace RetroDeck
{
    class Settings
    {
        public int Hue = 190, Rich = 70;                     // the colour the user mixed
        public int Color, Scale, Opacity = 100, Clip, ClipFps = 16, Fps, Intro, Outro;
        public readonly int[] Styles = new int[11];          // every animation remembers its own
        public int Style { get { return Styles[(int)Scene]; } set { Styles[(int)Scene] = value; } }
        public int X = int.MinValue, Y = int.MinValue;       // where the window was, in screen pixels
        public int MiniX = int.MinValue, MiniY = int.MinValue, MiniScale = 1000;
        public bool Mini, MiniTop = true, MiniKeys = true;                     // the mini mode has its own place, size and overlay
        public bool RemoteTls, Remote;                                    // the phone may control PEAK
        public string RemoteCode = "";                         // the secret part of its address
        public string Town = "";                               // latitude;longitude;name for the weather
        public bool RainAlert = true, RealSky = true, Fahrenheit;
        public bool Fresh;                                     // the very first start
        public bool Even = true;                               // every song and station equally loud
        public bool Stream;                                    // streamer view: painted also when covered, and nothing private on the display
        public bool Prewarm = true;                            // the stations heard next are fetched silently before
        public bool AdEscape = true, SongAlert = true;         // away from a marked ad break; a remembered song on a favorite
        public int Cross = 4, Bass, Space;
        public bool TripFill;                                  // world trip: cities not yet in the passport first
        public int FindIn = -1;                                // F5 searches in: -1 not chosen yet (the first F5 asks), 0 the app that plays, 1 Apple Music, 2 Spotify, 3 YouTube, 4 YouTube Music                     // seconds; steps of the bass and the room
        public bool Lyrics;                                    // ask lrclib.net for the words
        public int LyricShift;                                 // hundredths of a second, plus = earlier
        public bool Diary = true;                              // keep history.txt
        public bool Smooth = true, OwnColors = true, KnobPlayer = true, AllSound, Update = true, AllKeys;
        public int ClickLevel = 2, TuneStyle;
        public Scene Scene = Scene.Spectrum;
        public View View = View.Info;
        public bool ToClock, HotKeys = true, Week = true, Farewell = true;
        public int WeekShown;                   // the Monday of the last week that was looked at
        public int Finish;                                 // the housing, see Finishes
        public bool Auto, Top, Glow = true, Click = true, German = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de", Radio, Music, EqOn = true;
        public int EqPreset;
        public readonly double[] EqBands = new double[10];      // the curve the user made
        public int RadioVolume = 50;
        public int AlarmTime = 7 * 60, AlarmDays, AlarmWith, AlarmVolume = 55;      // minutes after midnight; with 0 = station, 1 = my music, 2 = tone
        public bool AlarmOn, AlarmWake = true;
        public int Rest = 3;       // minutes without music until the films start, 0 = never
        public int Titles;          // 0, 3, 4 = every 20, 45, 90 seconds, 5 = only for a new song, 1 = always, 2 = never

        static string File
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.ini"); }
        }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                foreach (var line in Safe.Read(File))
                {
                    var p = line.Split('=');
                    if (p.Length != 2) continue;
                    int v;
                    if (p[0] == "town") s.Town = p[1];
                    if (p[0] == "remotecode" && RetroDeck.Remote.IsSecret(p[1])) s.RemoteCode = p[1];
                    if (!int.TryParse(p[1], out v) || v == int.MinValue) continue;
                    if (p[0] == "remote") s.Remote = v != 0;
                    if (p[0] == "remotetls") s.RemoteTls = v != 0;
                    if (p[0] == "color") s.Color = v;
                    if (p[0] == "size" && s.Scale == 0) s.Scale = v == 0 ? 750 : v == 2 ? 1250 : v == 3 ? 1500 : 1000;      // up to 1.0.0
                    if (p[0] == "scale") s.Scale = v;
                    if (p[0] == "hue") s.Hue = (v % 360 + 360) % 360;
                    if (p[0] == "rich") s.Rich = Math.Max(0, Math.Min(100, v));
                    if (p[0] == "opacity") s.Opacity = Math.Max(30, Math.Min(100, v));
                    if (p[0] == "dark" && v != 0) s.Finish = 1;        // up to 1.2.0
                    if (p[0] == "finish") s.Finish = Math.Max(0, Math.Min(Deck.Finishes.Length - 1, v));
                    if (p[0] == "english") s.German = v == 0;
                    if (p[0] == "radio") s.Radio = v != 0;
                    if (p[0] == "music") s.Music = v != 0;
                    if (p[0] == "eq") s.EqOn = v != 0;
                    if (p[0] == "eqpreset") s.EqPreset = Math.Max(0, Math.Min(Equalizer.Mine, v));
                    for (int i = 0; i < 10; i++) if (p[0] == "eq" + Sound.Bands[i]) s.EqBands[i] = Math.Max(-Sound.MaxGain, Math.Min(Sound.MaxGain, v));
                    if (p[0] == "radiovolume") s.RadioVolume = Math.Max(0, Math.Min(100, v));
                    if (p[0] == "alarm") s.AlarmOn = v != 0;
                    if (p[0] == "alarmtime") s.AlarmTime = Math.Max(0, Math.Min(1439, v));
                    if (p[0] == "alarmdays") s.AlarmDays = Math.Max(0, Math.Min(3, v));
                    if (p[0] == "alarmwith") s.AlarmWith = Math.Max(0, Math.Min(2, v));
                    if (p[0] == "alarmvolume") s.AlarmVolume = Math.Max(10, Math.Min(100, v));
                    if (p[0] == "alarmwake") s.AlarmWake = v != 0;
                    if (p[0] == "click") s.Click = v != 0;
                    if (p[0] == "tunestyle") s.TuneStyle = Math.Max(0, Math.Min(Oel.TuneStyles.Length - 1, v));
                    if (p[0] == "clicklevel") s.ClickLevel = Math.Max(1, Math.Min(3, v));
                    if (p[0] == "scene") s.Scene = (Scene)(Math.Abs(v) % 11);
                    if (p[0] == "view") s.View = (View)(Math.Abs(v) % 3);
                    if (p[0] == "auto") s.Auto = v != 0;
                    if (p[0] == "top") s.Top = v != 0;
                    if (p[0] == "glow") s.Glow = v != 0;
                    if (p[0] == "titles") s.Titles = Math.Max(0, Math.Min(5, v));
                    if (p[0] == "rest") s.Rest = Math.Max(0, Math.Min(60, v));
                    if (p[0] == "fps") s.Fps = v;
                    if (p[0] == "style") s.Styles[0] = s.Styles[2] = s.Styles[3] = Math.Max(0, v);       // up to 1.0.0
                    for (int i = 0; i < s.Styles.Length; i++) if (p[0] == "style" + i) s.Styles[i] = Math.Max(0, v);
                    if (p[0] == "intro") s.Intro = Math.Max(0, Math.Min(Oel.IntroNames.Length, v));
                    if (p[0] == "outro") s.Outro = Math.Max(0, Math.Min(Oel.OutroNames.Length, v));
                    if (p[0] == "clip") s.Clip = v;
                    if (p[0] == "clipfps") s.ClipFps = Math.Max(4, Math.Min(30, v));
                    if (p[0] == "smooth") s.Smooth = v != 0;
                    if (p[0] == "rainalert") s.RainAlert = v != 0;
                    if (p[0] == "realsky") s.RealSky = v != 0;
                    if (p[0] == "fahrenheit") s.Fahrenheit = v != 0;
                    if (p[0] == "even") s.Even = v != 0;
                    if (p[0] == "prewarm") s.Prewarm = v != 0;
                    if (p[0] == "stream") s.Stream = v != 0;
                    if (p[0] == "tripfill") s.TripFill = v != 0;
                    if (p[0] == "adescape") s.AdEscape = v != 0;
                    if (p[0] == "songalert") s.SongAlert = v != 0;
                    if (p[0] == "findwith") s.FindIn = Math.Max(-1, Math.Min(4, v));          // "findin" was set without asking: not read any more
                    if (p[0] == "cross") s.Cross = Math.Max(0, Math.Min(12, v));
                    if (p[0] == "bass") s.Bass = Math.Max(0, Math.Min(2, v));
                    if (p[0] == "space") s.Space = Math.Max(0, Math.Min(3, v));
                    if (p[0] == "lyrics") s.Lyrics = v != 0;
                    if (p[0] == "lyricshift") s.LyricShift = Math.Max(-500, Math.Min(500, v));
                    if (p[0] == "diary") s.Diary = v != 0;
                    if (p[0] == "owncolors") s.OwnColors = v != 0;
                    if (p[0] == "knobplayer") s.KnobPlayer = v != 0;
                    if (p[0] == "allkeys") s.AllKeys = v != 0;
                    if (p[0] == "allsound") s.AllSound = v != 0;
                    if (p[0] == "update") s.Update = v != 0;
                    if (p[0] == "toclock") s.ToClock = v != 0;
                    if (p[0] == "endshow") s.Farewell = v != 0;          // the old "farewell" was off by mistake: not read any more
                    if (p[0] == "hotkeys") s.HotKeys = v != 0;
                    if (p[0] == "week") s.Week = v != 0;
                    if (p[0] == "weekshown") s.WeekShown = v;
                    if (p[0] == "mini") s.Mini = v != 0;
                    if (p[0] == "minitop") s.MiniTop = v != 0;
                    if (p[0] == "minikeys") s.MiniKeys = v != 0;
                    if (p[0] == "miniscale") s.MiniScale = Math.Max(500, Math.Min(2000, v));
                    if (p[0] == "minix") s.MiniX = v;
                    if (p[0] == "miniy") s.MiniY = v;
                    if (p[0] == "x") s.X = v;
                    if (p[0] == "y") s.Y = v;
                }
            }
            catch (FileNotFoundException) { s.Fresh = true; }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            if (s.Scale <= 0) s.Scale = 1000;
            return s;
        }

        public bool Forgotten;              // reset: nothing is written any more, the next start begins fresh
        public void Forget() { Forgotten = true; try { System.IO.File.Delete(File); } catch (Exception) { } }

        public bool Save()
        {
            if (Forgotten) return true;
            try { Safe.Write(File, Lines()); return true; }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return false;
        }

        public string Text() { return string.Join("\n", Lines()); }

        string[] Lines()
        {
                return new[] {
                    "color=" + Color, "hue=" + Hue, "rich=" + Rich, "scale=" + Scale, "opacity=" + Opacity, "click=" + (Click ? 1 : 0), "clicklevel=" + ClickLevel, "tunestyle=" + TuneStyle, "english=" + (German ? 0 : 1), "finish=" + Finish, "radio=" + (Radio ? 1 : 0), "radiovolume=" + RadioVolume, "music=" + (Music ? 1 : 0), "eq=" + (EqOn ? 1 : 0), "eqpreset=" + EqPreset, string.Join(Environment.NewLine, EqBands.Select((v, i) => "eq" + Sound.Bands[i] + "=" + (int)v)), "scene=" + (int)Scene, "view=" + ((int)View > 2 ? 0 : (int)View),
                    "alarm=" + (AlarmOn ? 1 : 0), "alarmtime=" + AlarmTime, "alarmdays=" + AlarmDays, "alarmwith=" + AlarmWith, "alarmvolume=" + AlarmVolume, "alarmwake=" + (AlarmWake ? 1 : 0),
                    "auto=" + (Auto ? 1 : 0), "top=" + (Top ? 1 : 0), "glow=" + (Glow ? 1 : 0), "titles=" + Titles, "rest=" + Rest, "clip=" + Clip, "clipfps=" + ClipFps, "fps=" + Fps, string.Join(Environment.NewLine, Styles.Select((v, i) => "style" + i + "=" + v)), "intro=" + Intro, "outro=" + Outro,
                    "allkeys=" + (AllKeys ? 1 : 0), "toclock=" + (ToClock ? 1 : 0), "endshow=" + (Farewell ? 1 : 0), "hotkeys=" + (HotKeys ? 1 : 0), "week=" + (Week ? 1 : 0), "weekshown=" + WeekShown, "diary=" + (Diary ? 1 : 0), "remote=" + (Remote ? 1 : 0), "remotetls=" + (RemoteTls ? 1 : 0), "remotecode=" + RemoteCode, "town=" + Town, "rainalert=" + (RainAlert ? 1 : 0), "realsky=" + (RealSky ? 1 : 0), "fahrenheit=" + (Fahrenheit ? 1 : 0), "even=" + (Even ? 1 : 0), "prewarm=" + (Prewarm ? 1 : 0), "stream=" + (Stream ? 1 : 0), "adescape=" + (AdEscape ? 1 : 0), "songalert=" + (SongAlert ? 1 : 0), "findwith=" + FindIn, "tripfill=" + (TripFill ? 1 : 0), "cross=" + Cross, "bass=" + Bass, "space=" + Space, "lyrics=" + (Lyrics ? 1 : 0), "lyricshift=" + LyricShift, "smooth=" + (Smooth ? 1 : 0), "owncolors=" + (OwnColors ? 1 : 0), "knobplayer=" + (KnobPlayer ? 1 : 0), "allsound=" + (AllSound ? 1 : 0), "update=" + (Update ? 1 : 0), "x=" + X, "y=" + Y,
                    "mini=" + (Mini ? 1 : 0), "minitop=" + (MiniTop ? 1 : 0), "minikeys=" + (MiniKeys ? 1 : 0), "miniscale=" + MiniScale, "minix=" + MiniX, "miniy=" + MiniY };
        }
    }

    partial class Deck : Window
    {
        static readonly string[] SceneNames = { "Spectrum|Spektrum", "VU meter|VU-Meter", "Oscilloscope|Oszilloskop", "Highway", "Dolphins|Delfine", "Warp", "Cover", "Original clips|Original-Clips", "Cities|Städte", "PEAK films|PEAK-Filme", "Landscapes|Landschaften" };
        // The order in the menu and for VIS: the clips come last. The numbers stay as they are in the settings.
        static readonly Scene[] SceneOrder = { Scene.Spectrum, Scene.Meters, Scene.Scope, Scene.Landscapes, Scene.Highway, Scene.Dolphins, Scene.Warp, Scene.Cover, Scene.Cities, Scene.Films, Scene.Clips };
        static readonly double[] Sizes = { 0.5, 0.75, 1.0, 1.25, 1.5 };

        const double DeckW = 1240, DeckH = 476;      // includes room for the shadow; see tools/faceplate.py

        const double Dot = 788.0 / Oel.W, ScreenW = Oel.W * Dot, ScreenH = Oel.H * Dot;      // the display on the faceplate

        readonly Settings settings = Settings.Load();
        readonly Oel oel = new Oel();
        readonly Analyzer analyzer = new Analyzer();
        readonly LoopbackCapture capture = new LoopbackCapture();
        readonly MediaWatcher media = new MediaWatcher();
        readonly SystemVolume volume = new SystemVolume();
        readonly WriteableBitmap bitmap = new WriteableBitmap(Oel.W * Oel.Cell, Oel.H * Oel.Cell, 96, 96, PixelFormats.Bgra32, null);
        readonly WriteableBitmap halo = new WriteableBitmap(Oel.HazeW, Oel.HazeH, 96, 96, PixelFormats.Pbgra32, null);
        readonly ClipLibrary clips = new ClipLibrary();
        readonly MusicQueue queue = new MusicQueue();
        readonly Library library = new Library();
        int selected, firstRow;
        double selectedSince, clearAsked = -10, peekedAt;
        View viewBeforeList = View.Info;
        readonly PlayerVolume player = new PlayerVolume();
        readonly Radio radio;
        Track radioTrack;

        // The song on the display: from the music app, or from our own radio.
        Track Source_ { get { return radio.On ? radioTrack ?? (radioTrack = radio.Track()) : music.On ? musicTrack ?? (musicTrack = music.Track()) : media.Current; } }

        void Send(string command)
        {
            if (radio.On) return;
            if (!music.On) { media.Send(command); return; }
            var t = Source_;
            if (command.StartsWith("seek:")) music.SeekTo(t.Now() + double.Parse(command.Substring(5), CultureInfo.InvariantCulture));
            else if (command.StartsWith("seekto:")) music.SeekTo(double.Parse(command.Substring(7), CultureInfo.InvariantCulture));
        }

        void Find(string text) { if (radio.On) radio.Search(text); else if (music.On) music.Find(text); else library.Search(text); }

        // ---------- internet radio ----------
        void SwitchSource()
        {
            if (radio.On) { RadioOff(); media.Send("first"); Say("SOURCE"); }
            else if (music.On) { MusicOff(); RadioOn(true); }
            else if (media.AtEnd) { if (music.Count > 0) MusicOn(true); else RadioOn(true); }
            else { media.Send("source"); Say("SOURCE"); }
        }

        void RadioOn(bool play)
        {
            if (radio.On) return;
            CloseList();
            MusicOff();
            radio.On = settings.Radio = true;
            radioTrack = null;
            radio.Search(null);
            Say("RADIO");
            if (radio.Station == null) ToggleLibrary();         // nothing to play yet: show the stations
            else if (play) Tune(radio.Station);
        }

        void RadioOff()
        {
            if (!radio.On) return;
            CloseList();
            radio.On = settings.Radio = false;
            radio.Stop();
        }

        void CloseList() { if (InLib()) ToggleLibrary(); else if (InList()) ToggleList(); }

        void Tune(Station station)
        {
            if (station == null) { Say(T("NO STATIONS|KEINE SENDER")); return; }
            if (!radio.On) RadioOn(false);
            if (!radio.Playing) media.Send("hush");             // two players at once are noise
            radio.Play(station);
            radio.Save();
            flash = null;
            radioTrack = null;
        }

        // The station marked in the list, otherwise the one on air.
        void ToggleFavorite()
        {
            if (!radio.On) { Say(T("ONLY FOR RADIO|NUR BEIM RADIO")); return; }
            var entry = InLib() && selected < radio.List.Entries.Count ? radio.List.Entries[selected] as StationEntry : null;
            var station = entry != null ? entry.Station : radio.Station;
            if (station == null) return;
            Say(radio.ToggleFavorite(station) ? T("FAVORITE ADDED|SENDER GEMERKT") : T("FAVORITE REMOVED|SENDER ENTFERNT"));
        }

        void Preset(int number)
        {
            if (number < radio.Buttons.Length) { TuneButton(number); return; }
            var mine = radio.Mine();
            if (number < mine.Count) { radio.Remember(true); Tune(mine[number]); }
            else Say(T("NO FAVORITE |KEIN FAVORIT ") + (number + 1));
        }

        MenuItem RadioMenu()
        {
            var menu = Item("Radio", radio.On, null);
            menu.Items.Add(Flip("Listen to the radio|Radio hören", radio.On, () => { if (radio.On) { RadioOff(); media.Send("wake"); } else RadioOn(true); }));
            menu.Items.Add(Item("World trip: turn the globe (F6)|Weltreise: Kugel drehen (F6)", InTrip(), ToggleTrip));
            menu.Items.Add(Flip("World trip: new cities first, to fill the passport|Weltreise: neue Städte zuerst, Pass füllen", settings.TripFill, () => { settings.TripFill = !settings.TripFill; settings.Save(); }));
            menu.Items.Add(Flip("Keep this station (F)|Diesen Sender merken (F)", radio.On && radio.IsFavorite(radio.Station), ToggleFavorite));
            menu.Items.Add(Flip("Fetch the next stations ahead (switching at once, fewer ads at the start)|Nächste Sender vorwärmen (sofort umschalten, weniger Werbung beim Einschalten)", settings.Prewarm, () => { settings.Prewarm = !settings.Prewarm; settings.Save(); }));
            menu.Items.Add(Flip("Flee ad breaks the station marks: a near station meanwhile, then back|Werbepausen ausweichen, die der Sender kennzeichnet: solange ein Nachbarsender, dann zurück", settings.AdEscape, () => { settings.AdEscape = !settings.AdEscape; settings.Save(); }));
            menu.Items.Add(Flip("Tell me when a remembered song plays on one of my stations (F7 = go there)|Melden, wenn ein gemerkter Song auf einem meiner Sender läuft (F7 = hin)", settings.SongAlert, () => { settings.SongAlert = !settings.SongAlert; settings.Save(); }));
            if (SongFound() != null) { var found = SongFound(); menu.Items.Add(Item(T("Go to your song on|Hin zu deinem Song auf") + " " + found.Name.Replace("_", "__") + " (F7)", false, GoToSong)); }
            var mine = Item("My stations|Meine Sender", false, null);
            var heard = radio.Mine();
            for (int i = 0; i < Math.Min(40, heard.Count); i++)
            {
                var s = heard[i];
                mine.Items.Add(Item(s.Name.Replace('|', ' ').Replace("_", "__"), radio.On && radio.Station != null && radio.Station.Url == s.Url, () => { radio.Remember(true); Tune(s); }));
            }
            if (radio.Favorites.Count > 0) menu.Items.Add(mine);
            menu.Items.Add(ButtonMenu());
            Action<string, string, MenuItem> add = (place, name, to) => to.Items.Add(Item(name, radio.Place == place, () => {
                if (!radio.On) RadioOn(false);
                radio.Choose(place);
                radio.Save();
                if (!InLib()) ToggleLibrary();
            }));
            var lands = Item("Stations by country|Sender nach Land", false, null);
            foreach (var code in Radio.Places) add(code, Radio.PlaceName(code), lands);
            var kinds = Item("Stations by genre|Sender nach Musikrichtung", false, null);
            foreach (var genre in Radio.Genres) add("tag:" + genre, genre == "classical" ? "Classical|Klassik" : genre == "news" ? "News|Nachrichten" : CultureInfo.InvariantCulture.TextInfo.ToTitleCase(genre), kinds);
            menu.Items.Add(lands);
            menu.Items.Add(kinds);
            menu.Items.Add(new Separator());
            menu.Items.Add(ZapMenu());
            menu.Items.Add(TapeMenu());
            return menu;
        }
        readonly Updater updater = new Updater(AppDomain.CurrentDomain.BaseDirectory, Updater.Embedded(), Updater.Repository);
        bool updating, restartWanted;
        string installed;
        string mutedApp;            // player silenced by us: give it its sound back when we leave
        ContextMenu openMenu;
        public bool RestartWanted { get { return restartWanted; } }
        int playerChanges;
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Canvas deck = new Canvas { Width = DeckW, Height = DeckH };
        readonly SolidColorBrush light = new SolidColorBrush();
        System.Windows.Controls.Image glow;
        TextBlock fpsText;
        BitmapSource faceDown;
        System.Windows.Controls.Image facePicture, letters, gripPicture;
        readonly List<DownKey> downPictures = new List<DownKey>();
        RotateTransform knobTurn, gripTurn;

        double last, nextFrame, sceneSince, messageUntil, volumeChecked, trackSince, closingAt = -1;
        float level = 0.5f, bar = -1;
        bool muted, showFps, demo;
        long stepTicks, callbacks;
        int introStyle = 1, outroStyle = 1, restart, preview;
        double bootAt, previewAt = -1, messageSince, flashAt = -10;
        string flash;               // symbol that pops up on the display: play, pause, next, prev
        static readonly Random dice = new Random();
        string message, trackKey = "";
        int frames;
        double fpsFrom;
        public int TotalFrames;
        public string Failure;

        static System.Windows.Media.Color Rgb(int r, int g, int b)
        {
            return System.Windows.Media.Color.FromRgb((byte)r, (byte)g, (byte)b);
        }

        static System.Windows.Media.Color Color_(int a, int r, int g, int b) { return System.Windows.Media.Color.FromArgb((byte)a, (byte)r, (byte)g, (byte)b); }

        static LinearGradientBrush Gradient(params string[] colors)
        {
            var b = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            for (int i = 0; i < colors.Length; i++)
                b.GradientStops.Add(new GradientStop((System.Windows.Media.Color)ColorConverter.ConvertFromString(colors[i]),
                    i / (double)(colors.Length - 1)));
            return b;
        }

        static SolidColorBrush Solid(string c)
        {
            return new SolidColorBrush((System.Windows.Media.Color)ColorConverter.ConvertFromString(c));
        }

        T Put<T>(T element, double x, double y) where T : UIElement
        {
            Canvas.SetLeft(element, x);
            Canvas.SetTop(element, y);
            deck.Children.Add(element);
            return element;
        }

        TextBlock Label(string text, double x, double y, double size, Brush color, double width, bool bold)
        {
            var t = new TextBlock {
                Text = text, FontSize = size, Foreground = color, Width = width, TextAlignment = TextAlignment.Center,
                FontFamily = new FontFamily("Bahnschrift, Segoe UI"), FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                IsHitTestVisible = false };
            return Put(t, x, y);
        }

        static BitmapSource Picture(string name)
        {
            using (var stream = typeof(Deck).Assembly.GetManifestResourceStream(name))
                return BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        }

        System.Windows.Controls.Image PutPicture(ImageSource source, double x, double y, double w, double h)
        {
            var picture = new System.Windows.Controls.Image { Source = source, Width = w, Height = h, Stretch = Stretch.Fill, IsHitTestVisible = false };
            RenderOptions.SetBitmapScalingMode(picture, BitmapScalingMode.HighQuality);
            return Put(picture, x, y);
        }

        // The keys are part of the faceplate picture. Pressing one shows the same spot of a second
        // picture with all keys down; the gap around a key lights up under the mouse.
        KeyCap Key_(string tip, double cx, double cy, double halfW, double halfH, bool lit, Action action)
        {
            double gap = halfH < 14 ? 1.6 : 3.2, w = halfW + gap, h = halfH + gap;
            var part = new Int32Rect((int)((cx - w - 2) * 2), (int)((cy - h - 2) * 2), (int)((w + 2) * 4), (int)((h + 2) * 4));
            var cutOut = new CroppedBitmap(faceDown, part);
            double x = (int)((cx - w - 2) * 2) / 2.0, y = (int)((cy - h - 2) * 2) / 2.0;
            var down = PutPicture(cutOut, x, y, cutOut.PixelWidth / 2.0, cutOut.PixelHeight / 2.0);
            downPictures.Add(new DownKey { Picture = down, Part = part, Shape = new Rect(cx - w, cy - h, w * 2, h * 2) });
            down.Clip = new RectangleGeometry(new Rect(cx - w - x, cy - h - y, w * 2, h * 2), h, h);
            double line = halfH < 14 ? 1.4 : 2.2;
            var shine = Put(new Rectangle { Width = w * 2 - 1, Height = h * 2 - 1, RadiusX = h, RadiusY = h, Stroke = light, StrokeThickness = line, IsHitTestVisible = false }, cx - w + 0.5, cy - h + 0.5);
            var wave = Put(new Rectangle { Width = w * 2, Height = h * 2, RadiusX = h, RadiusY = h, Stroke = light, StrokeThickness = line, IsHitTestVisible = false }, cx - w, cy - h);
            double more = halfH < 14 ? 3.5 : 0;         // the small keys are easier to hit than they look
            var face = Put(new Rectangle { Width = (w + more) * 2, Height = (h + more) * 2, RadiusX = h + more, RadiusY = h + more, Fill = Brushes.Transparent, Cursor = Cursors.Hand }, cx - w - more, cy - h - more);
            Tip(face, tip);
            var key = new KeyCap(down, shine, wave, lit ? 0.85 : 0);
            faceKeys[face] = key;
            key.HoldRing(Put(new Rectangle { Width = w * 2 + 2, Height = h * 2 + 2, RadiusX = h + 1, RadiusY = h + 1, Stroke = light, StrokeThickness = line * 1.5, IsHitTestVisible = false, Opacity = 0 }, cx - w - 1, cy - h - 1), tip.Contains("Hold") ? 0.5 : 9999);
            keys.Add(key);
            face.MouseEnter += (s, e) => { key.Hover = true; if (demo) key.Jump(); };
            face.MouseLeave += (s, e) => { key.Hover = key.Pressed = false; if (demo) key.Jump(); };
            face.MouseLeftButtonDown += (s, e) => { key.Pressed = true; key.PressedAt = clock.Elapsed.TotalSeconds; Clicks.Down(); if (demo) key.Jump(); e.Handled = true; };
            face.MouseLeftButtonUp += (s, e) => { if (key.Pressed) { key.Pressed = false; key.Ripple(); Clicks.Up(); if (demo) key.Jump(); action(); } e.Handled = true; };
            return key;
        }

        readonly List<KeyCap> keys = new List<KeyCap>();
        readonly Dictionary<UIElement, KeyCap> faceKeys = new Dictionary<UIElement, KeyCap>();
        Ellipse knobHand;
        Point? remoteSpot;              // a touch from the phone: where it is, in place of the mouse

        Point At(MouseEventArgs e, UIElement to) { return remoteSpot.HasValue ? Stage.TranslatePoint(remoteSpot.Value, to) : e.GetPosition(to); }
        readonly List<Tuple<FrameworkElement, string>> tips = new List<Tuple<FrameworkElement, string>>();

        // No hints at the mouse. What a key does when held is told once on the display, the first time it is pressed.
        void Tip(FrameworkElement element, string pair)
        {
            tips.Add(Tuple.Create(element, pair));
            element.PreviewMouseLeftButtonUp += (s, e) => {
                if (!toldHold.Add(element)) return;
                string text = T(pair);
                int at = Math.Max(text.IndexOf("Hold", StringComparison.Ordinal), text.IndexOf("Halten", StringComparison.Ordinal));
                if (at < 0) return;
                string hold = text.Substring(at).Split('.', '(')[0].Trim().TrimEnd(',');
                var later = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1.4) };     // after what the key itself shows
                later.Tick += (a, b) => { later.Stop(); Say(hold.ToUpperInvariant()); messageUntil += 1.5; };
                later.Start();
            };
        }
        readonly HashSet<FrameworkElement> toldHold = new HashSet<FrameworkElement>();

        void SetLanguage(bool german)
        {
            settings.German = Lang.German = german;
            Thread.CurrentThread.CurrentUICulture = Lang.Culture;
            Say(german ? "DEUTSCH" : "ENGLISH");
        }

        KeyCap playKey, prevKey, nextKey, pinKey, shuffleKey, repeatKey, heartKey;
        KeyCap visKey, knobKey;
        bool kept;                  // the LIST key was held: it kept the station instead
        bool styled;                // the VIS key was held: it changed the style instead
        Ellipse knobRing, ringHaze;
        double ringBlur = 18;
        const double RingReach = 102;

        // The light around the ring, a little deeper in colour than the ring. A shadow effect of Windows looks the same
        // and is painted anew for every picture.
        Brush RingHaze(double blur)
        {
            double soft = blur * RingSoft;
            var brush = new RadialGradientBrush();
            for (double r = 34; r <= RingReach; r += 2)
            {
                double much = Until((r - 67) / soft) - Until((r - 70) / soft);
                brush.GradientStops.Add(new GradientStop(Color_((int)Math.Round(255 * much), (int)(light.Color.ScR * 240), (int)(light.Color.ScG * 240), (int)(light.Color.ScB * 255)), r / RingReach));
            }
            brush.Freeze();
            return brush;
        }
        const double RingSoft = 0.335;

        // how much of a bell lies below x
        static double Until(double x) { return 1 / (1 + Math.Exp(-1.5976 * x - 0.07056 * x * x * x)); }

        // Moves everything that moves by itself: keys, knob, the light of the ring.
        void Animate(double t, double dt)
        {
            foreach (var key in keys)
            {
                // released outside the window: no event comes, so look at the button itself. Wait a
                // moment, or a quick click would be dropped before its event arrives.
                if (!key.Pressed || ButtonDown() || key.Remote) key.UpFor = 0;
                else if ((key.UpFor += dt) > 0.25) key.Pressed = false;
                if (key.Pressed && key.Held != null) key.Held(t - key.PressedAt);
                key.Step(dt);
            }
            double gap = knobTarget - gripTurn.Angle;
            if (gap != 0) knobTurn.Angle = gripTurn.Angle = Math.Abs(gap) < 0.05 ? knobTarget : gripTurn.Angle + gap * (1 - Math.Exp(-dt * 18));
            // a click for every notch of the knob
            int notch = (int)Math.Round(gripTurn.Angle / 9);
            if (notch != knobNotch) { knobNotch = notch; if (Turning) Clicks.Tick(); }

            var track = Source_;
            bool playing = track != null && track.Playing;
            playKey.Rest = playing ? 0.55 + 0.4 * analyzer.Bass : 0.30 + 0.25 * Math.Sin(t * 2.6);
            heartKey.Rest = SongLiked(t) ? 0.85 : 0;
            bool silent = (Own && UsePlayer ? sound.Mute : mutedApp != null) || (muted && !UsePlayer);
            knobRing.Opacity = silent ? 0.15 + 0.15 * Math.Sin(t * 4) : 1;        // muted: the ring breathes faintly
            FollowPill(t, dt, playing, silent);
            pinKey.Rest = settings.Top ? 0.95 : 0;
            var modes = radio.On ? null : track;
            shuffleKey.Rest = modes != null && modes.Shuffle ? 0.95 : 0;
            repeatKey.Rest = modes != null && modes.Repeat > 0 ? 0.95 : 0;
            double blur = settings.Glow ? Math.Round(12 + 16 * (playing ? analyzer.Bass : 0.2)) : 12;
            if (blur != ringBlur) { ringBlur = blur; ringHaze.Fill = RingHaze(blur); }
            ringHaze.Opacity = knobRing.Opacity;

            // the radio comes up when it is switched on and sinks back when it goes off
            if (shownAt < 0) shownAt = t;
            double seen = Math.Min(1, (t - shownAt) / 0.45);
            if (closingAt >= 0) seen = Math.Min(seen, (Oel.OutroLength - (t - closingAt)) / 0.22);
            seen = Math.Max(0, seen);
            if (seen != seenBefore)
            {
                seenBefore = seen;
                double k = 1 - (1 - seen) * (1 - seen);
                Stage.Opacity = k;
                Stage.RenderTransform = seen >= 1 ? Transform.Identity : new ScaleTransform(0.95 + 0.05 * k, 0.95 + 0.05 * k, StageW / 2, StageH / 2);
            }
        }
        double knobTarget, shownAt = -1, seenBefore = -1;
        int knobNotch;

        void PointKnob(float value)
        {
            knobTarget = -135 + 270 * value;
            if (demo) knobTurn.Angle = gripTurn.Angle = knobTarget;
        }

        // ---------- winding: hold the skip keys like on a real deck ----------
        int windDir;                // -1, 0, 1
        bool wound;                 // the key was held long enough, so letting go must not skip
        double windPos, windFrom, windSent, windShownUntil;
        string windTrack;
        int arrowKey;               // keyboard: the arrow being held

        double WindSpeed(double t)
        {
            double held = t - windFrom;
            return held < 1.5 ? 10 : held < 3.5 ? 20 : 40;      // seconds of the song per second
        }

        void Wind(int direction, double seconds)
        {
            if (seconds < 0.42) return;
            double t = clock.Elapsed.TotalSeconds;
            var track = Source_;
            if (!wound)
            {
                wound = true;
                if (radio.On)
                {
                    if (!CanWindRadio()) return;
                    windDir = direction; windFrom = t; windPos = 0;
                    radio.StartWind();
                    return;
                }
                if (track == null || track.Length <= 0) { Say(T("CANNOT WIND|KEIN SPULEN MÖGLICH")); return; }
                windDir = direction; windFrom = t; windSent = t; windPos = track.Now(); windTrack = trackKey;
            }
        }

        void FollowWind(double t, double dt)
        {
            if (arrowKey != 0)
            {
                bool held = (GetAsyncKeyState(arrowKey) & 0x8000) != 0 && IsActive;
                int direction = arrowKey == 0x27 ? 1 : -1;
                if (held) Wind(direction, t - arrowSince);
                else { arrowKey = 0; if (!wound) SkipKey(direction); }
            }
            bool holding = arrowKey != 0 || prevKey.Pressed || nextKey.Pressed;
            if (radio.On) { FollowRadioWind(t, dt, holding); if (!holding) wound = false; return; }
            if (windDir != 0)
            {
                var track = Source_;
                if (track == null || track.Length <= 0 || trackKey != windTrack) windDir = 0;      // another song began
                else
                {
                    if (holding) windPos = Math.Max(0, Math.Min(track.Length - 1, windPos + windDir * WindSpeed(t) * dt));
                    // you hear short bits of the song on the way; the player must keep up
                    bool done = !holding;
                    if (done || (t - windSent > 0.45 && media.Idle))
                    {
                        windSent = t;
                        Send("seekto:" + windPos.ToString("0.0", CultureInfo.InvariantCulture));
                    }
                    if (done) { windDir = 0; windShownUntil = t + 1.2; }
                }
            }
            // until the player reports the new position, show ours
            if ((windDir != 0 || t < windShownUntil) && Source_ != null && trackKey == windTrack)
            {
                var track = Source_;
                if (windDir == 0 && track.Playing) windPos += dt;
                track.Position = windPos;
                track.Stamp = Stopwatch.GetTimestamp();
            }
            if (!holding) wound = false;
        }
        double arrowSince;

        void SkipKey(int direction)
        {
            (direction > 0 ? nextKey : prevKey).Flash();
            Clicks.Down();
            Skip(direction > 0 ? "next" : "prev");
        }

        // ---------- size: pull at the lower right corner ----------
        bool resizing;
        Path_ cornerLines, cornerLip;
        Brush cornerRest = Solid("#50555F");
        ScreenPoint pullFrom;
        double pullScale;

        void BuildCorner()
        {
            var lines = cornerLines = new Path_ { Stroke = cornerRest, StrokeThickness = 1.8, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, IsHitTestVisible = false,
                Data = Geometry.Parse("M1163,362 L1147,380 M1165,371 L1156,381 M1159,354 L1138,378") };
            var lip = cornerLip = new Path_ { Stroke = Solid("#C8FFFFFF"), StrokeThickness = 1.2, IsHitTestVisible = false, Data = lines.Data };
            Put(lip, 1, 1.4);
            Put(lines, 0, 0);
            var hand = Put(new Ellipse { Width = 76, Height = 60, Fill = Brushes.Transparent, Cursor = Cursors.SizeNWSE }, 1122, 352);
            Tip(hand, "Drag to resize (double-click = 100 %)|Größe ziehen (Doppelklick = 100 %)");
            hand.MouseEnter += (s, e) => lines.Stroke = light;
            hand.MouseLeave += (s, e) => { if (!resizing) lines.Stroke = cornerRest; };
            hand.MouseLeftButtonDown += (s, e) => {
                e.Handled = true;
                if (e.ClickCount == 2) { resizing = false; SetScale(1, true); return; }
                GetCursorPos(out pullFrom);
                pullScale = settings.Scale / 1000.0;
                resizing = true;
            };
        }

        void FollowCorner()
        {
            if (!resizing) return;
            ScreenPoint p;
            if (!GetCursorPos(out p)) return;
            if (ButtonDown())
            {
                var source = PresentationSource.FromVisual(this);
                double dpi = source == null ? 1 : source.CompositionTarget.TransformFromDevice.M11;
                double k = pullScale + ((p.X - pullFrom.X) * DeckW + (p.Y - pullFrom.Y) * DeckH) * dpi / (DeckW * DeckW + DeckH * DeckH);
                if (Math.Abs(k - 1) < 0.012) k = 1;             // a light catch at the original size
                if (Math.Abs(k * 1000 - settings.Scale) >= 1) SetScale(k, true);
            }
            else { resizing = false; cornerLines.Stroke = cornerRest; }
        }

        Ellipse Circle(double cx, double cy, double r, Brush fill)
        {
            return Put(new Ellipse { Width = r * 2, Height = r * 2, Fill = fill }, cx - r, cy - r);
        }

        Point menuSpot;

        void BuildFaceplate()
        {
            facePicture = PutPicture(Picture("face.png"), 0, 0, DeckW, DeckH);
            faceDown = Picture("face-down.png");
            fpsText = Label("", 900, 62, 11, Solid("#8C919C"), 140, false);

            glow = new System.Windows.Controls.Image { Source = halo, Width = Oel.HazeW * Dot, Height = Oel.HazeH * Dot, Opacity = 0.6,
                Margin = new Thickness(-Oel.HazeEdge * Dot, -Oel.HazeEdge * Dot, 0, 0), IsHitTestVisible = false };
            var screen = screenPicture = new System.Windows.Controls.Image { Source = bitmap, Width = ScreenW, Height = ScreenH };
            RenderOptions.SetBitmapScalingMode(screen, BitmapScalingMode.HighQuality);
            Put(screen, 306, 79.5);
            // in the list: one click plays the entry
            screen.MouseLeftButtonDown += (s, e) => {
                if (ringing) { e.Handled = true; Snooze(); return; }
                if (TakeBar(At(e, screen))) { e.Handled = true; return; }
                if (LeaveOffline()) { e.Handled = true; return; }
                if (menuOpen) { e.Handled = true; var spot = At(e, screen); MenuMouse(spot.X / Dot, spot.Y / Dot, true); return; }
                // a click on the progress bar jumps to that spot in the song
                var pos = At(e, screen);
                var playing = Source_;
                if (settings.View == View.Info && playing != null && playing.Length > 0 && pos.Y / Dot >= 53 && oel.BarTo > oel.BarFrom)
                {
                    double fraction = Math.Max(0, Math.Min(1, (pos.X / Dot - oel.BarFrom) / (oel.BarTo - oel.BarFrom)));
                    Send("seekto:" + (fraction * playing.Length).ToString("0.0", CultureInfo.InvariantCulture));
                    Say(T("SEEK|SPULEN"));
                    e.Handled = true;
                    return;
                }
                if (settings.View == View.Info && RadioBar(pos.X / Dot, pos.Y / Dot)) { e.Handled = true; return; }
                if (settings.View == View.Info && playing != null && !radio.On && pos.Y / Dot < 9 && pos.X / Dot > 174 && pos.X / Dot < 212) { e.Handled = true; if (pos.X / Dot < 191) ToggleShuffle(); else NextRepeat(); return; }
                if (InPhone()) { e.Handled = true; LeaveReview(); return; }
                if (InTrip()) { e.Handled = true; screen.CaptureMouse(); TripPress(pos.X / Dot); return; }
                if (InWelcome()) { e.Handled = true; WelcomeMouse(pos.X / Dot, true); return; }
                if (InHelp()) { e.Handled = true; TurnHelp(pos.X / Dot < 60 ? -1 : 1); return; }
                if (InWeather()) { e.Handled = true; WeatherMouse(pos.X / Dot, pos.Y / Dot); return; }
                if (InLyrics()) { e.Handled = true; LyricMouse(pos.X / Dot, pos.Y / Dot); return; }
                if (InReview()) { e.Handled = true; ReviewMouse(pos.X / Dot, pos.Y / Dot); return; }
                if (InAlarm()) { e.Handled = true; AlarmMouse(pos.X / Dot, pos.Y / Dot); return; }
                if (InEq() && tonePage) { e.Handled = true; ToneMouse(pos.X / Dot, pos.Y / Dot); return; }
                if (InEq()) { e.Handled = true; screen.CaptureMouse(); EqMouse(pos.X / Dot, pos.Y / Dot, true); return; }
                if (!InList()) return;
                e.Handled = true;
                int row = ((int)(At(e, screen).Y / Dot) - Oel.ListTop) / Oel.ListRow;
                if (row < 0 || row > 3 || firstRow + row >= ActiveList().Entries.Count) return;
                Select(firstRow + row - selected);
                if (InLib()) PlayLib(Keyboard.Modifiers == ModifierKeys.Shift); else PlaySelected();
            };
            screen.PreviewMouseLeftButtonDown += (s, e) => { if (woken) e.Handled = true; };        // what lies under the film was not meant
            screen.MouseMove += (s, e) => ScreenMove(At(e, screen));
            screen.MouseLeftButtonUp += (s, e) => { eqDrag = barDrag = false; screen.ReleaseMouseCapture(); if (InTrip()) TripLetGo(); else tripDrag = false; };
            screen.MouseWheel += (s, e) => ScreenWheel(At(e, screen), e);
            screen.MouseRightButtonUp += (s, e) => { if (CanBack) { e.Handled = true; Clicks.Down(); GoBack(); } };
            // the glow lies on top so it bleeds into the gaps like a real panel
            Put(glow, 306, 79.5);
            glassPicture = PutPicture(Picture("glass.png"), 0, 0, DeckW, DeckH);

            BuildKnob(166, 184);
            Key_("Switch source: Apple Music, Spotify, my music, radio (S)|Quelle wechseln: Apple Music, Spotify, eigene Musik, Radio (S)", 136, 337, 26, 26, false, SwitchSource);
            Key_("Menu (Tab). Right-click = quick menu. F1 = help|Menü (Tab). Rechtsklick = Schnellmenü. F1 = Hilfe", 212, 367, 26, 26, false, MenuKey);

            prevKey = Key_("Back: start of the track, again for the previous one (left arrow). Hold = rewind, also live radio|Zurück: Anfang des Titels, ein zweites Mal voriger Titel (Pfeil links). Halten = zurückspulen, auch beim Radio", 339, 367, 34, 19, false, () => { if (!wound) Skip("prev"); });
            playKey = Key_("Play / pause (space)|Play / Pause (Leertaste)", 418, 367, 33, 33, true, TogglePlay);
            nextKey = Key_("Next track (right arrow). Hold = fast forward|Nächster Titel (Pfeil rechts). Halten = vorspulen", 497, 367, 34, 19, false, () => { if (!wound) Skip("next"); });
            shuffleKey = Key_("Shuffle (X)|Zufällige Reihenfolge (X)", 272, 367, 17, 17, false, ToggleShuffle);
            repeatKey = Key_("Repeat: all, this song, off (R)|Wiederholen: alle, diesen Song, aus (R)", 564, 367, 17, 17, false, NextRepeat);
            heartKey = Key_("Remember this song (it lights up when it is remembered)|Diesen Song merken (leuchtet, wenn er gemerkt ist)", 610, 367, 17, 17, false, ToggleLike);
            prevKey.Held = seconds => Wind(-1, seconds);
            nextKey.Held = seconds => Wind(1, seconds);
            visKey = Key_("Next visualizer (1-8). Hold = other style (V)|Nächste Animation (1-8). Halten = anderer Stil (V)", 683, 365, 41, 20, false, () => { if (!styled) NextScene(); styled = false; });
            visKey.Held = seconds => { if (seconds > 0.5 && !styled) { styled = true; NextStyle(); } };
            bool toAlarm = false;
            var viewKey = Key_("Display: info / movie / clock (D). Hold = alarm clock (W)|Ansicht: Info / Film / Uhr (D). Halten = Wecker (W)", 780, 365, 41, 20, false, () => { if (!toAlarm) NextView(); toAlarm = false; });
            viewKey.Held = seconds => { if (seconds > 0.5 && !toAlarm) { toAlarm = true; ToggleAlarmScreen(); } };
            Key_("Search for a song (Ctrl+F)|Song suchen (Strg+F)", 877, 365, 41, 20, false, () => { if (InLib()) ToggleLibrary(); else StartSearch(); });
            var listKey = Key_("Queue, my songs or the stations (L). Hold = shuffle, or keep the station|Warteliste, eigene Songs oder Sender (L). Halten = Zufall oder Sender merken", 974, 365, 41, 20, false, () => { if (!kept) ToggleList(); kept = false; });
            listKey.Held = seconds => { if (Own && seconds > 0.5 && !kept) { kept = true; if (radio.On) ToggleFavorite(); else ToggleShuffle(); } };
            bool nextPreset = false;
            var eqKey = Key_("Equalizer (E). Hold = next preset|Equalizer (E). Halten = nächste Voreinstellung", 1071, 365, 41, 20, false, () => { if (!nextPreset) EqButton(); nextPreset = false; });
            eqKey.Held = seconds => { if (seconds > 0.5 && !nextPreset) { nextPreset = true; PickPreset(settings.EqPreset + 1); } };

            Key_("Minimize|Minimieren", 1127, 61, 9, 9, false, () => WindowState = WindowState.Minimized);
            Key_("Power off (Esc)|Ausschalten (Esc)", 1151, 79, 9, 9, false, PowerOff);
            pinKey = Key_("Overlay: always on top (T)|Overlay: immer im Vordergrund (T)", 1169, 103, 9, 9, false, ToggleTop);
            BuildCorner();
            letters = PutPicture(null, 0, 0, DeckW, DeckH);
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetCursorPos(out ScreenPoint point);
        struct ScreenPoint { public int X, Y; }
        bool knobHeld, knobMoved;
        int knobFrom;

        static bool ButtonDown()
        {
            int primary = GetSystemMetrics(23) != 0 ? 2 : 1;     // left-handed mice swap the buttons
            return (GetAsyncKeyState(primary) & 0x8000) != 0;
        }

        [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmFlush();
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window, out ScreenRect rect);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int cx, int cy, uint flags);
        struct ScreenRect { public int Left, Top, Right, Bottom; }
        volatile bool moving;        // while the window is dragged, the display draws less so the move stays smooth

        // WPF itself only ticks about 60-90 times per second. This thread follows the screen
        // (DwmFlush returns once per refresh) and asks the interface thread for a frame.
        volatile bool beating = true, beatPending;
        int skipped;
        volatile bool lively;        // the hand is at the radio: every picture counts
        double screenRate = 60;      // pictures per second the screen shows

        // Automatic: about 60 pictures a second (every second one at 120 Hz, every fourth at 240 Hz), all of them
        // while the hand is at the radio. The dots move in whole steps, so nobody sees a difference.
        int Every { get { return settings.Fps != 0 || lively ? 1 : Math.Max(1, (int)(screenRate / 60 + 0.35)); } }

        void StartBeat()
        {
            var thread = new Thread(() => {
                var sync = Dispatcher;
                long before = Stopwatch.GetTimestamp();
                int turn = 0;
                while (beating)
                {
                    if (unseen) Thread.Sleep(50);
                    else if (DwmFlush() != 0) Thread.Sleep(8);       // the monitor is off
                    long at = Stopwatch.GetTimestamp();
                    double gap = (at - before) / (double)Stopwatch.Frequency;
                    before = at;
                    if (gap > 0.002 && gap < 0.05) screenRate += (1 / gap - screenRate) * 0.02;
                    if (++turn < Every) continue;
                    turn = 0;
                    if (beatPending || clock.Elapsed.TotalSeconds < nextFrame - 0.002) continue;
                    if (moving && (++skipped % 3) != 0) continue;
                    beatPending = true;
                    try { sync.BeginInvoke(new Action(() => { beatPending = false; if (beating) OnRender(null, EventArgs.Empty); }), System.Windows.Threading.DispatcherPriority.Render); }
                    catch (Exception) { return; }
                }
            });
            thread.IsBackground = true;
            thread.Start();
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(ScreenPoint point, uint flags);

        // Open where the radio was last; if that screen is gone, in the middle.
        void RememberPosition()
        {
            var probe = new ScreenPoint { X = settings.X + 300, Y = settings.Y + 60 };
            if (settings.Mini)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Loaded += (s, e) => Place();
            }
            else if (settings.X != int.MinValue && settings.Y != int.MinValue && MonitorFromPoint(probe, 0) != IntPtr.Zero)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                SourceInitialized += (s, e) => SetWindowPos(new System.Windows.Interop.WindowInteropHelper(this).Handle, IntPtr.Zero, settings.X, settings.Y, 0, 0, 0x0015);
            }
            Closing += (s, e) => NotePlace();
        }

        void BeginMove()
        {
            if (moving) return;
            var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            ScreenPoint start;
            ScreenRect box;
            if (!GetCursorPos(out start) || !GetWindowRect(handle, out box)) return;
            int dx = start.X - box.Left, dy = start.Y - box.Top;
            moving = true;
            bool catches = settings.Mini;
            int wide = box.Right - box.Left, high = box.Bottom - box.Top;
            var thread = new Thread(() => {
                int lastX = box.Left, lastY = box.Top;
                while (ButtonDown())
                {
                    ScreenPoint p;
                    int x = lastX, y = lastY;
                    if (GetCursorPos(out p)) { x = p.X - dx; y = p.Y - dy; }
                    if (catches) { ScreenRect n; if (GetWindowRect(handle, out n)) { wide = n.Right - n.Left; high = n.Bottom - n.Top; } Catch(ref x, ref y, wide, high); }
                    if (x != lastX || y != lastY)
                    {
                        lastX = x; lastY = y;
                        SetWindowPos(handle, IntPtr.Zero, lastX, lastY, 0, 0, 0x4000 | 0x0010 | 0x0004 | 0x0001);   // async, no size/z/focus
                    }
                    DwmFlush();
                }
                moving = false;
            });
            thread.IsBackground = true;
            thread.Start();
        }

        void BuildKnob(double cx, double cy)
        {
            // the ribs and the mark turn, the reflections stay where the light is
            var grip = gripPicture = PutPicture(Picture("grip.png"), cx - 100, cy - 100, 200, 200);
            gripTurn = new RotateTransform(0, 100, 100);
            grip.RenderTransform = gripTurn;
            ringHaze = Circle(cx, cy, RingReach, null);
            ringHaze.IsHitTestVisible = false;
            var ring = knobRing = Circle(cx, cy, 70, null);
            ring.Stroke = light;
            ring.StrokeThickness = 3;
            ring.IsHitTestVisible = false;
            var mark = Put(new Ellipse { Width = 9, Height = 9, Fill = light, Stroke = Solid("#303238"), StrokeThickness = 1 }, cx - 4.5, cy - 51);
            knobTurn = new RotateTransform(0, 4.5, 51);
            mark.RenderTransform = knobTurn;
            // pressed, the cap goes a little darker and a ring of light runs outwards
            var shade = Circle(cx, cy, 65, new RadialGradientBrush { GradientStops = { new GradientStop(Color_(40, 0, 0, 0), 0), new GradientStop(Color_(70, 0, 0, 0), 0.8), new GradientStop(Color_(150, 0, 0, 0), 1) } });
            shade.IsHitTestVisible = false;
            var edge = Put(new Rectangle { Width = 132, Height = 132, RadiusX = 66, RadiusY = 66, Stroke = light, StrokeThickness = 2, IsHitTestVisible = false }, cx - 66, cy - 66);
            var wave = Put(new Rectangle { Width = 150, Height = 150, RadiusX = 75, RadiusY = 75, Stroke = light, StrokeThickness = 3, IsHitTestVisible = false }, cx - 75, cy - 75);
            knobKey = new KeyCap(shade, edge, wave, 0);
            keys.Add(knobKey);
            var hand = knobHand = Circle(cx, cy, 96, Brushes.Transparent);
            Tip(hand, "Drag or mouse wheel = volume, press = mute (M)|Ziehen oder Mausrad = Lautstärke, Drücken = stumm (M)");

            // drag up/down to change the volume; the mouse wheel works everywhere
            hand.Cursor = Cursors.SizeNS;
            hand.MouseLeftButtonDown += (s, e) => {
                ScreenPoint p;
                GetCursorPos(out p);
                knobFrom = p.Y;
                knobHeld = true;
                knobMoved = false;
                knobKey.Pressed = true;
                Clicks.Down();
                e.Handled = true;
            };
        }

        // The music app can take the mouse away while we drag, so do not rely on mouse events:
        // follow the pointer once per frame for as long as the button is held.
        void FollowKnob()
        {
            if (!knobHeld) return;
            if (!ButtonDown())
            {
                knobHeld = knobKey.Pressed = false;
                if (!knobMoved) { knobKey.Ripple(); Clicks.Up(); ToggleMute(); }        // pressed, not turned
                return;
            }
            ScreenPoint p;
            // a press must not turn by accident: the first step needs a little more way
            if (!GetCursorPos(out p) || Math.Abs(knobFrom - p.Y) < (knobMoved ? 3 : 5)) return;
            knobMoved = true;
            knobKey.Pressed = false;
            Turn((knobFrom - p.Y) / 220f);
            knobFrom = p.Y;
        }

        public Deck(bool demoMode)
        {
            demo = demoMode;
            radio = new Radio(AppDomain.CurrentDomain.BaseDirectory, sound);
            if (!settings.Auto) settings.View = View.Info;          // the radio starts with the song and the spectrum
            music = new Jukebox(AppDomain.CurrentDomain.BaseDirectory, sound);
            if (!demo)
            {
                diary = new Diary(AppDomain.CurrentDomain.BaseDirectory); diary.Counted = SongCounted;
                radio.Listened = () => !diary.Ready ? null : diary.Since(3).Where(h => h.Kind == 'R').GroupBy(h => h.Where).ToDictionary(g => g.Key, g => g.Sum(h => h.Seconds));
            }
            sound.Volume = settings.RadioVolume / 100.0;
            ApplyEq(); ApplyTone(); LoadWeather();
            Lang.German = settings.German;
            Thread.CurrentThread.CurrentUICulture = Lang.Culture;
            introStyle = settings.Intro > 0 ? settings.Intro : dice.Next(1, Oel.IntroNames.Length + 1);
            Title = "PEAK";
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanMinimize;
            SizeToContent = SizeToContent.WidthAndHeight;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            AllowsTransparency = true;                  // the window has the shape of the radio
            Background = Brushes.Transparent;
            BuildFaceplate();
            clips.Open(settings.Clip);
            BuildMini();
            Content = new Viewbox { Child = deck, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            if (demo) settings.Mini = Environment.GetEnvironmentVariable("DECK_MINI") == "1";
            Dress();
            SourceInitialized += (s, e) => Sharpen();
            SetFinish(settings.Finish, false);
            SetColor(settings.Color, false);
            SetScale(Grown, false);
            Opacity = settings.Opacity / 100.0;
            Clicks.On = settings.Click && !demo; Clicks.Level = settings.ClickLevel;
            if (!demo) Stage.Opacity = 0;               // Animate brings it up
            glow.Visibility = settings.Glow ? Visibility.Visible : Visibility.Hidden;
            oel.ClearGaps();

            // Move the window ourselves, on its own thread that follows the screen refresh
            // (DwmFlush), so it is smooth even at 180 Hz and while the display is busy drawing.
            MouseLeftButtonDown += (s, e) => { if (!e.Handled) BeginMove(); };
            MouseRightButtonUp += (s, e) => OpenMenu();
            MouseWheel += (s, e) => WheelVolume(e);
            MouseDown += (s, e) => { if (e.ChangedButton == MouseButton.XButton1) { e.Handled = true; GoBack(); } };
            KeyDown += OnKey;
            PreviewKeyDown += (s, e) => StopRest();
            PreviewMouseWheel += (s, e) => StopRest();
            PreviewMouseDown += (s, e) => woken = StopRest();
            TextInput += OnText;
            Closed += (s, e) => {
                EndNight();
                remote.Stop();
                if (diary != null) diary.Close();
                beating = false;
                // all of them stop at the same time; one after the other took up to five seconds
                capture.Stop(); queue.Halt(); library.Halt();
                var leaving = Stopwatch.StartNew();
                player.PutBack(); settings.RadioVolume = (int)Math.Round(sound.Volume * 100); radio.Close(); music.Close(); sound.Close();
                queue.Stop(1800 - (int)leaving.ElapsedMilliseconds); library.Stop(1800 - (int)leaving.ElapsedMilliseconds);
                Unmute();
                if (!demo) settings.Save();
            };
            DpiChanged += (s, e) => NewDpi();
            if (!demo) { RememberPosition(); StartEco(); StartOutside(); }
            if (!demo && settings.Remote && RetroDeck.Remote.IsSecret(settings.RemoteCode)) { remote.Lists = PhoneList; remote.Secure = settings.RemoteTls; remote.Start(settings.RemoteCode); }

            if (!demo)
            {
                capture.Start();
                queue.Start();
                library.Start();
                player.Start();
                MediaWatcher.Scrub = player.Seek;
                media.Start();
                radio.Start();
                music.Start();
                ListenForDrops();
                if (settings.Radio) RadioOn(false);
                else if (settings.Music) MusicOn(false);
                ReadVolume();
                StartNight();
                PreviewKeyDown += (a, b) => Hurry(); PreviewMouseDown += (a, b) => Hurry(); PreviewMouseWheel += (a, b) => Hurry(); MouseEnter += (a, b) => Hurry(); StateChanged += (a, b) => Hurry();
                StartBeat();
                updater.CleanUp();
            }
        }

        public string Status()
        {
            return string.Format("audio samples: {0}; loudest: {5:0.000}; listening to: {6}; audio error: {1}; media error: {2}; song found: {3}; volume read: {4}; callbacks: {7}; draw ms per frame: {8:0.00}",
                capture.Samples, capture.Error ?? "none", media.Error ?? "none", media.Current != null, level >= 0,
                capture.Loudest, Source_ == null ? "-" : Source_.Source, callbacks,
                TotalFrames == 0 ? 0 : stepTicks * 1000.0 / Stopwatch.Frequency / TotalFrames);
        }

        // ---------- actions ----------
        void Say(string text, float barValue = -1)
        {
            if (clock.Elapsed.TotalSeconds >= messageUntil) messageSince = clock.Elapsed.TotalSeconds;
            message = text;
            bar = barValue;
            messageUntil = clock.Elapsed.TotalSeconds + 1.4;
        }

        // In the background. By itself it only speaks up when there is something new.
        double updateAt;                // looked at the start, then once a day; without a network again after an hour

        // Without a speaker the music waits. The user hears why, and it goes on when there is one.
        double speakerAt = -99;
        bool speakerTold;

        void FollowSpeaker(double t)
        {
            if (!sound.NoSpeaker) { speakerTold = false; return; }
            if (!speakerTold) { speakerTold = true; speakerAt = t; Notice(T("NO SPEAKER FOUND: PEAK WAITS FOR ONE|KEIN LAUTSPRECHER: PEAK WARTET DARAUF")); }
            if (t - speakerAt > 5) { speakerAt = t; sound.TryAgain(); }
        }

        void CheckForUpdate(bool asked)
        {
            updateAt = clock.Elapsed.TotalSeconds + 86400;
            if (!updater.Configured) { if (asked) Notice(T("NO UPDATE SOURCE|KEINE UPDATE-QUELLE")); return; }
            if (updating || installed != null) return;
            updating = true;
            if (asked) Notice(T("CHECKING ...|SUCHE UPDATE ..."));
            var worker = new Thread(() =>
            {
                string tag = null;
                try
                {
                    tag = updater.NewerTag();
                    if (tag == null) { if (asked) Tell(T("PEAK IS UP TO DATE|PEAK IST AKTUELL")); }
                    else if (updater.IsCheckout) Tell(tag + T(" IS OUT: GIT PULL| DA: GIT PULL"));
                    else
                    {
                        Tell(T("LOADING |LADE ") + tag + " ...");
                        updater.Install(tag);
                        Dispatcher.BeginInvoke(new Action(() => { installed = tag; Notice(tag + T(" INSTALLED| INSTALLIERT")); }));
                    }
                }
                catch (Exception ex)
                {
                    // no network is normal; a failed installation is worth a word
                    if (tag == null) Dispatcher.BeginInvoke(new Action(() => updateAt = clock.Elapsed.TotalSeconds + 3600));
                    if (tag != null && ex is UnauthorizedAccessException) Tell(T("UPDATE: THIS FOLDER IS LOCKED, PLEASE MOVE PEAK|UPDATE: ORDNER GESPERRT, BITTE PEAK VERSCHIEBEN"));
                    else if (asked || tag != null) Tell(T("UPDATE FAILED|UPDATE-FEHLER"));
                    Debug.WriteLine(ex);
                }
                Dispatcher.BeginInvoke(new Action(() => updating = false));
            });
            worker.IsBackground = true;
            worker.Start();
        }

        void Notice(string text)
        {
            Say(text);
            messageUntil += 2;
        }

        void Tell(string text) { Dispatcher.BeginInvoke(new Action(() => Notice(text))); }

        void ReadVolume()
        {
            float v = volume.Read(out muted);
            if (v >= 0) level = v;
            ShowKnob();
        }

        double loudUntil;           // the volume is shown until then, whatever else is on the display
        float turnShown;
        double turnUntil;
        bool Turning { get { return clock.Elapsed.TotalSeconds < turnUntil; } }

        bool UsePlayer { get { return settings.KnobPlayer && Source_ != null; } }

        void ShowKnob()
        {
            float shown = UsePlayer && Own ? (float)sound.Volume : UsePlayer && player.Level >= 0 ? player.Level : level;
            // while the knob is being turned, show our own value: the player answers late
            if (Turning) shown = turnShown;
            PointKnob(shown);
        }

        // The knob turns the music app's own volume; without a player it turns Windows.
        void Turn(float change)
        {
            loudUntil = clock.Elapsed.TotalSeconds + 1.4;
            var track = Source_;
            if (settings.KnobPlayer && track != null)
            {
                if (change > 0) Unmute();
                if (Own)
                {
                    sound.Volume += change;
                    if (change > 0) sound.Mute = false;
                    turnShown = (float)sound.Volume;
                    turnUntil = clock.Elapsed.TotalSeconds + 1.0;
                    PointKnob(turnShown);
                    Say((radio.On ? "RADIO  " : T("MY MUSIC  |EIGENE MUSIK  ")) + (int)Math.Round(turnShown * 100), turnShown);
                    return;
                }
                // show the new value at once; the player catches up in the background
                float from = Turning ? turnShown : (player.Level >= 0 ? player.Level : level);
                turnShown = Math.Max(0, Math.Min(1, from + change));
                turnUntil = clock.Elapsed.TotalSeconds + 1.0;
                PointKnob(turnShown);
                Say(track.Source + "  " + (int)Math.Round(turnShown * 100), turnShown);
                player.Add(track.AppId, change);
                return;
            }
            TurnWindows(change);
        }

        void TurnWindows(float change)
        {
            ReadVolume();
            level = Math.Max(0, Math.Min(1, level + change));
            volume.Set(level);
            if (muted && change > 0) { muted = false; volume.SetMute(false); }
            PointKnob(level);
            Say("WINDOWS  " + (int)Math.Round(level * 100), level);
        }

        void Unmute()
        {
            bool now;
            if (mutedApp != null) PlayerVolume.Mute(mutedApp, false, false, out now);
            mutedApp = null;
        }

        // MUTE silences the music, not the whole PC; only without a player it is Windows.
        void ToggleMute()
        {
            if (ringing) { Snooze(); return; }
            loudUntil = clock.Elapsed.TotalSeconds + 1.4;
            var track = Source_;
            if (settings.KnobPlayer && track != null)
            {
                bool now;
                if (Own) { sound.Mute = !sound.Mute; Say(sound.Mute ? "MUTE ON" : "MUTE OFF"); return; }
                if (!PlayerVolume.Mute(track.AppId, true, false, out now)) { Say(track.Source + T(" NOT FOUND| NICHT ERREICHBAR")); return; }
                mutedApp = now ? track.AppId : null;
                Say(now ? "MUTE ON" : "MUTE OFF");
                return;
            }
            ReadVolume();
            muted = !muted;
            volume.SetMute(muted);
            Say(muted ? "MUTE ON" : "MUTE OFF");
        }

        void ShowClip(int index)
        {
            clips.Scan();
            clips.Open(index);
            settings.Clip = clips.Index;
            settings.Scene = Scene.Clips;
            settings.View = View.Movie;
            sceneSince = clock.Elapsed.TotalSeconds;
            oel.Wipe();
            Say(clips.CurrentName);
        }

        // ---------- search in the queue ----------
        bool searching;
        string search = "";
        List<int> map;          // position in the filtered list -> position in the real queue

        // The queue as shown: filtered by the search text, if there is one.
        QueueState Shown()
        {
            var all = queue.Current;
            if (search.Length == 0) { map = null; return all; }
            var result = new QueueState { Spotify = all.Spotify, Own = all.Own, Status = "NO RESULTS|KEINE TREFFER" };
            map = new List<int>();
            string[] words = search.ToLowerInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < all.Entries.Count; i++)
            {
                string hay = (all.Entries[i].Title + " " + all.Entries[i].Artist).ToLowerInvariant();
                if (words.All(w => hay.Contains(w))) { result.Entries.Add(all.Entries[i]); map.Add(i); }
            }
            return result;
        }

        void StartSearch()
        {
            if (InLib()) { search = ""; searching = true; Say(T("SEARCH|SUCHE")); return; }
            if (settings.View != View.List) ToggleLibrary();
            search = "";
            searching = true;
            Say(T("SEARCH|SUCHE"));
        }

        void SearchChanged()
        {
            if (music.On && searching) Find(search);            // our own list answers while you type
            selected = firstRow = 0;
            selectedSince = clock.Elapsed.TotalSeconds;
        }

        // returns true when the key was taken by the search box
        bool SearchKey(KeyEventArgs e)
        {
            if (!searching) return false;
            if (e.Key == Key.Escape) { searching = false; search = ""; if (InLib()) Find(null); SearchChanged(); }
            else if (e.Key == Key.Enter && InLib()) { searching = false; Find(search); SearchChanged(); }
            else if (e.Key == Key.Enter) { if (Shown().Entries.Count > 0) PlaySelected(); else searching = false; }
            else if (e.Key == Key.Back) { if (search.Length > 0) { search = search.Substring(0, search.Length - 1); SearchChanged(); } }
            else if (e.Key == Key.Up) Select(-1);
            else if (e.Key == Key.Down) Select(1);
            else if (e.Key == Key.Space) { search += " "; SearchChanged(); }
            else return false;          // a letter: leave it unhandled, or no text arrives in OnText
            return true;
        }

        void OnText(object sender, TextCompositionEventArgs e)
        {
            if (menuOpen) { MenuType(e.Text); e.Handled = true; return; }
            if (townText != null && InWeather() && !menuOpen)
            {
                foreach (char c in e.Text) if (!char.IsControl(c) && townText.Length < 40) townText += c;
                e.Handled = true;
                return;
            }
            if (!searching) return;
            foreach (char c in e.Text)
                if (!char.IsControl(c) && search.Length < 40) search += c;
            SearchChanged();
            e.Handled = true;
        }

        void ToggleLibrary()
        {
            if (InLib()) { settings.View = viewBeforeList; searching = false; search = ""; Find(null); }
            else
            {
                if ((int)settings.View < 3) viewBeforeList = settings.View;
                settings.View = View.Library;
                searching = false; search = "";
                selected = firstRow = 0;
                if (music.On) Select(music.Row());
                selectedSince = clock.Elapsed.TotalSeconds;
            }
            oel.Wipe();
        }

        void ToggleList()
        {
            if (Own) { ToggleLibrary(); return; }
            if (InList()) { settings.View = viewBeforeList; searching = false; search = ""; if (InLib()) Find(null); }
            else
            {
                if ((int)settings.View < 3) viewBeforeList = settings.View;
                settings.View = View.List;
                selected = firstRow = 0;
                selectedSince = clock.Elapsed.TotalSeconds;
            }
            oel.Wipe();
        }

        void Seek(int seconds)
        {
            if (radio.On) { JumpRadio(seconds); return; }
            var t = Source_;
            if (t == null || t.Length <= 0) { Say(T("CANNOT WIND|KEIN SPULEN MÖGLICH")); return; }
            Send("seek:" + seconds);
            Say(seconds > 0 ? "+" + seconds + " S" : seconds + " S");
        }

        void Skip(string command)
        {
            if (radio.On)
            {
                var station = radio.Neighbour(command == "next" ? 1 : -1);
                tuneWay = command == "next" ? 1 : -1;
                Tune(station);
                return;
            }
            if (music.On)
            {
                if (music.Count == 0) OpenFolder();
                else if (music.Skip(command == "next" ? 1 : -1)) Pop(command);
                else Say(T("NO NEXT TRACK|KEIN NÄCHSTER TITEL"));
                return;
            }
            var t = Source_;
            Send(command);
            if (t == null) return;
            bool enabled = command == "next" ? t.NextEnabled : t.PrevEnabled || (t.Length > 0 && t.Now() > 3);
            if (!enabled) Say(command == "next" ? T("NO NEXT TRACK|KEIN NÄCHSTER TITEL") : T("NO PREVIOUS TRACK|KEIN VORIGER TITEL"));
            else Pop(command);
        }

        int tuneWay = 1;

        void Pop(string symbol) { flash = symbol; flashAt = clock.Elapsed.TotalSeconds; }

        // Show play/pause at once; the player confirms a moment later.
        bool guessPlaying;
        double guessUntil;

        void TogglePlay()
        {
            if (ringing) { StopRing(); return; }
            if (radio.On)
            {
                if (radio.Station == null) { if (!InLib()) ToggleLibrary(); return; }
                if (radio.Playing) radio.Hold(); else if (radio.Held) { media.Send("hush"); radio.Resume(); } else Tune(radio.Station);
                radioTrack = null;
                Pop(radio.Playing ? "play" : "pause");
                return;
            }
            if (music.On)
            {
                if (music.Count == 0) { OpenFolder(); return; }
                if (!music.Playing) media.Send("hush");
                music.Toggle();
                musicTrack = null;
                Pop(music.Playing ? "play" : "pause");
                return;
            }
            var t = Source_;
            Send("toggle");
            if (t == null) return;
            guessPlaying = !t.Playing;
            Pop(guessPlaying ? "play" : "pause");
            guessUntil = clock.Elapsed.TotalSeconds + 1.2;
            ApplyGuess(t);
        }

        void ApplyGuess(Track t)
        {
            if (t.Playing == guessPlaying) return;
            t.Position = t.Now();
            t.Stamp = Stopwatch.GetTimestamp();
            t.Playing = guessPlaying;
        }

        void Select(int step)
        {
            int count = ActiveList().Entries.Count;
            if (count == 0) return;
            selected = Math.Max(0, Math.Min(count - 1, selected + step));
            if (selected < firstRow) firstRow = selected;
            if (selected > firstRow + 3) firstRow = selected - 3;
            selectedSince = clock.Elapsed.TotalSeconds;
        }

        string ListQuery { get { return radio.On ? radio.Query : music.On ? music.Query : library.Query; } }

        bool InLib() { return settings.View == View.Library; }
        bool InList() { return settings.View == View.List || settings.View == View.Library; }
        QueueState ActiveList() { return radio.On ? radio.List : music.On && InLib() ? music.List : InLib() ? library.Current : Shown(); }

        // Starts the chosen entry of the search / recently-played list in the player.
        void PlayLib(bool shuffle)
        {
            if (radio.On)
            {
                if (selected < radio.List.Entries.Count) { radio.Remember(false); Tune(((StationEntry)radio.List.Entries[selected]).Station); ToggleLibrary(); }
                return;
            }
            if (music.On)
            {
                if (selected < music.List.Entries.Count) { PlaySong(((SongEntry)music.List.Entries[selected]).Song); ToggleLibrary(); }
                return;
            }
            var list = library.Current;
            if (selected >= list.Entries.Count) return;
            var entry = list.Entries[selected] as LibraryEntry;
            if (entry == null) return;
            library.Play(entry, shuffle);
            Say((shuffle ? "SHUFFLE " : "START ") + entry.Title.ToUpperInvariant());
        }

        void PlaySelected()
        {
            if (InLib()) { PlayLib(false); return; }
            var shown = Shown();
            if (selected >= shown.Entries.Count) return;
            int original = map != null ? map[selected] : selected;
            if (shown.Spotify) queue.Play(shown.Entries[selected]);
            else Send("jump:" + original);
            Say(T("JUMP TO |SPRINGE ZU ") + (original + 1));
            selected = firstRow = 0;
            searching = false; search = "";
        }

        // Emptying the queue cannot be undone, so Del has to be pressed twice.
        void ClearQueue()
        {
            if (radio.On && InLib()) { if (selected < radio.List.Entries.Count && radio.List.Entries[selected].Star) ToggleFavorite(); return; }
            if (music.On && InLib()) { if (selected < music.List.Entries.Count) { music.Remove(((SongEntry)music.List.Entries[selected]).Song); Say(T("OUT OF THE LIST|AUS DER LISTE")); } return; }
            if (settings.View != View.List || queue.Current.Entries.Count == 0) return;
            if (queue.Current.Spotify) { Say(T("ONLY IN SPOTIFY|NUR IN SPOTIFY")); return; }
            if (queue.Current.Own == 0) { Say(T("AUTOPLAY STAYS|AUTOPLAY BLEIBT")); return; }
            double now = clock.Elapsed.TotalSeconds;
            if (now - clearAsked < 3) { clearAsked = -10; queue.Clear(); Say(T("QUEUE CLEARED|LISTE GELEERT")); }
            else { clearAsked = now; Say(T("DEL AGAIN = CLEAR|NOCHMAL ENTF = LEEREN")); }
        }

        void NextScene()
        {
            var next = SceneOrder[(Array.IndexOf(SceneOrder, settings.Scene) + 1) % SceneOrder.Length];
            if (next == Scene.Clips) { clips.Scan(); if (clips.Files.Count == 0) next = Scene.Spectrum; }
            PickScene(next);
        }

        void PickScene(Scene s)
        {
            // pressing CLIPS again goes to the next clip
            if (s == Scene.Clips)
            {
                ShowClip(settings.Scene == Scene.Clips && settings.View == View.Movie ? clips.Index + 1 : clips.Index);
                return;
            }
            bool meter = s == Scene.Spectrum || s == Scene.Meters || s == Scene.Scope;
            // pressing a preset a second time switches a meter to full screen
            if (!meter) settings.View = View.Movie;
            else if (settings.Scene == s && settings.View == View.Info) settings.View = View.Movie;
            else settings.View = View.Info;
            settings.Scene = s;
            sceneSince = clock.Elapsed.TotalSeconds;
            oel.Switch();
            Say(T(SceneNames[(int)s]).ToUpperInvariant());
        }

        static int StyleCount(Scene scene)
        {
            return scene == Scene.Spectrum ? Oel.SpectrumStyles.Length : scene == Scene.Scope ? Oel.ScopeStyles.Length : scene == Scene.Highway ? Oel.RoadStyles.Length
                : scene == Scene.Dolphins ? Oel.SeaStyles.Length : scene == Scene.Warp ? Oel.WarpStyles.Length : scene == Scene.Cover ? Oel.CoverStyles.Length : scene == Scene.Cities ? Oel.CityStyles.Length : scene == Scene.Films ? Oel.FilmStyles.Length : scene == Scene.Landscapes ? Oel.LandStyles.Length : 1;
        }

        void NextStyle()
        {
            int count = StyleCount(settings.Scene);
            if (count <= 1) { Say(T("NO STYLES|KEIN STIL")); return; }
            SetStyle((settings.Style % count + 1) % count);
        }

        void SetStyle(int style)
        {
            settings.Style = style;
            oel.Wipe();
            var names = StyleNames();
            Say(T(names[style % names.Length]).ToUpperInvariant());
        }

        string[] StyleNames()
        {
            return settings.Scene == Scene.Scope ? Oel.ScopeStyles : settings.Scene == Scene.Highway ? Oel.RoadStyles
                : settings.Scene == Scene.Dolphins ? Oel.SeaStyles : settings.Scene == Scene.Warp ? Oel.WarpStyles : settings.Scene == Scene.Cover ? Oel.CoverStyles : settings.Scene == Scene.Cities ? Oel.CityStyles : settings.Scene == Scene.Films ? Oel.FilmStyles : settings.Scene == Scene.Landscapes ? Oel.LandStyles : Oel.SpectrumStyles;
        }

        void NextTitles()
        {
            settings.Titles = Oel.TitleOrder[(Array.IndexOf(Oel.TitleOrder, settings.Titles) + 1) % Oel.TitleOrder.Length];
            Say(new[] { T("TITLE EVERY 20 S|TITEL ALLE 20 S"), T("TITLE ALWAYS|TITEL IMMER"), T("TITLE OFF|TITEL AUS"), T("TITLE EVERY 45 S|TITEL ALLE 45 S"), T("TITLE EVERY 90 S|TITEL ALLE 90 S"), T("TITLE: NEW SONG|TITEL: NEUER SONG") }[settings.Titles]);
        }

        void NextView()
        {
            // info, film, the words of the song, clock
            if (settings.View == View.Movie && Source_ != null) { ToggleLyrics(); Say(T("WORDS|LIEDTEXT")); return; }
            settings.View = InLyrics() ? View.Clock : InEq() || InAlarm() || OnPage ? View.Info : (View)(((int)settings.View + 1) % 3);
            oel.Switch();
            Say(new[] { "INFO", T("MOVIE|FILM"), T("CLOCK|UHR"), T("QUEUE|LISTE") }[(int)settings.View]);
        }

        int filmsSeen;                  // a film runs to its end before the show goes on

        // Every setting back to the start; favorites, remembered songs, passport and history stay.
        double resetAsked = -10;
        void ResetAll()
        {
            double t = clock.Elapsed.TotalSeconds;
            if (t - resetAsked > 5) { resetAsked = t; Notice(T("AGAIN = ALL SETTINGS BACK TO THE START|NOCHMAL = ALLE EINSTELLUNGEN ZURÜCK")); return; }
            settings.Forget();
            restartWanted = true;
            HideMenu();
            PowerOff(true);
        }

        // Is the song that plays now among the remembered ones? Asked twice a second.
        double likedLooked = -10;
        bool likedNow;
        bool SongLiked(double t)
        {
            if (t - likedLooked < 0.5) return likedNow;
            likedLooked = t;
            var song = SongNow();
            likedNow = song != null && Likes.Any(l => l.Is(song.Artist, song.Title));
            return likedNow;
        }

        void ToggleAuto()
        {
            filmsSeen = oel.FilmsDone;
            settings.Auto = !settings.Auto;
            sceneSince = clock.Elapsed.TotalSeconds;
            if (settings.Auto) { tour = null; NextInTour(sceneSince); }
            Say(settings.Auto ? T("AUTO SHOW: ALL ANIMATIONS|AUTO-SHOW: ALLE ANIMATIONEN") : T("AUTO SHOW OFF|AUTO-SHOW AUS"));
        }

        // The auto show goes through every animation in every style, mixed, each once before any comes again.
        List<Tuple<View, Scene, int>> tour;
        int tourAt;
        string tourSong;

        void NextInTour(double t)
        {
            if (tour == null || tourAt >= tour.Count)
            {
                var all = new List<Tuple<View, Scene, int>> { Tuple.Create(View.Info, Scene.Spectrum, 0), Tuple.Create(View.Clock, Scene.Spectrum, 0), Tuple.Create(View.Movie, Scene.Meters, 0) };
                Action<Scene, int, int> add = (scene, from, count) => { for (int i = from; i < count; i++) all.Add(Tuple.Create(View.Movie, scene, i)); };
                add(Scene.Spectrum, 0, Oel.SpectrumStyles.Length); add(Scene.Scope, 0, Oel.ScopeStyles.Length);
                add(Scene.Landscapes, 1, Oel.LandStyles.Length); add(Scene.Highway, 0, Oel.RoadStyles.Length); add(Scene.Dolphins, 0, Oel.SeaStyles.Length);
                add(Scene.Warp, 0, Oel.WarpStyles.Length); add(Scene.Cover, 0, Oel.CoverStyles.Length); add(Scene.Cities, 0, Oel.CityStyles.Length - 1); add(Scene.Films, 1, Oel.FilmStyles.Length);
                var mixed = all.OrderBy(x => dice.Next()).ToList();
                for (int i = 1; i < mixed.Count; i++)               // never the same animation twice in a row
                    if (mixed[i].Item2 == mixed[i - 1].Item2) { int j = mixed.FindIndex(i + 1, x => x.Item2 != mixed[i - 1].Item2); if (j > 0) { var k = mixed[i]; mixed[i] = mixed[j]; mixed[j] = k; } }
                tour = mixed; tourAt = 0;
            }
            var next = tour[tourAt++];
            settings.View = next.Item1;
            settings.Scene = next.Item2;
            settings.Style = next.Item3;
            sceneSince = t; filmsSeen = oel.FilmsDone;
            oel.Switch();
        }

        // The housings. Lit: the keys shine in the colour of the display. Grip: how strong the ribs of the
        // knob are. Lines: the three lines in the corner, on a light or a dark front.
        public class Finish { public string Name, File, Lines; public bool Lit; public double Grip, Lip; }
        public static readonly Finish[] Finishes = {
            new Finish { Name = "Silver|Silber", File = "face", Grip = 1, Lip = 1, Lines = "#50555F" },
            new Finish { Name = "Smoked chrome|Rauchchrom", File = "dark", Grip = 0.4, Lip = 0.15, Lines = "#8A919E", Lit = true },
            new Finish { Name = "Carbon", File = "carbon", Grip = 0.45, Lip = 0.12, Lines = "#8A919E", Lit = true },
            new Finish { Name = "Walnut|Walnussholz", File = "walnut", Grip = 1, Lip = 0.15, Lines = "#E2CFA8" },
            new Finish { Name = "Brushed gold|Gebürstetes Gold", File = "gold", Grip = 1, Lip = 0.6, Lines = "#5C3C0C" },
            new Finish { Name = "Piano black|Klavierlack", File = "piano", Grip = 1, Lip = 0.12, Lines = "#B4BAC4" },
            new Finish { Name = "Mother of pearl|Perlmutt", File = "pearl", Grip = 1, Lip = 1, Lines = "#8A5A50" },
            new Finish { Name = "Red metallic|Rot metallic", File = "red", Grip = 1, Lip = 0.2, Lines = "#F0D8D8" },
            new Finish { Name = "Midnight blue|Mitternachtsblau", File = "blue", Grip = 1, Lip = 0.2, Lines = "#D3DDF2" },
            new Finish { Name = "Racing green|Racing-Grün", File = "green", Grip = 1, Lip = 0.15, Lines = "#E2D8B8" },
            new Finish { Name = "Chameleon paint|Chamäleon-Lack", File = "chameleon", Grip = 1, Lip = 0.15, Lines = "#E8E2F4" },
            new Finish { Name = "Copper|Kupfer", File = "copper", Grip = 1, Lip = 0.6, Lines = "#4A1E10" },
            new Finish { Name = "White marble|Weißer Marmor", File = "marble", Grip = 1, Lip = 1, Lines = "#8A6A34" },
            new Finish { Name = "Black marble|Schwarzer Marmor", File = "nero", Grip = 1, Lip = 0.12, Lines = "#D8B468" },
            new Finish { Name = "Leather|Leder", File = "leather", Grip = 1, Lip = 0.15, Lines = "#F0DDB8" },
            new Finish { Name = "Damascus steel|Damaststahl", File = "damascus", Grip = 0.45, Lip = 0.15, Lines = "#B4BAC4", Lit = true } };

        void SetFinish(int n, bool announce)
        {
            settings.Finish = n;
            var look = Finishes[n];
            gripPicture.Opacity = look.Grip;
            cornerLip.Opacity = look.Lip;
            cornerRest = Solid(look.Lines);
            cornerLines.Stroke = cornerRest;
            if (!look.Lit) letters.Visibility = Visibility.Hidden;
            Sharpen();
            if (announce) Say(T(look.Name).ToUpperInvariant());
        }

        double flowAt, flowLetters;

        // Some colours move: the display follows at once, the lit lettering twice a second.
        void FlowColor(double t)
        {
            var theme = Oel.Themes[settings.Color];
            if (theme.Flow == 0 || t - flowAt < 0.07) return;
            flowAt = t;
            theme = oel.Moment(theme, t, analyzer);
            oel.SetTheme(theme);
            light.Color = Rgb(theme.R, theme.G, theme.B);
            ringHaze.Fill = RingHaze(ringBlur);
            if (Finishes[settings.Finish].Lit && t - flowLetters > 0.5) { flowLetters = t; PaintLetters(); }
        }

        void SetColor(int index, bool announce)
        {
            settings.Color = Math.Abs(index) % Oel.Themes.Length;
            Oel.Mix(settings.Hue, settings.Rich / 100.0);
            var theme = Oel.Themes[settings.Color];
            oel.SetTheme(theme);
            light.Color = Rgb(theme.R, theme.G, theme.B);
            ringHaze.Fill = RingHaze(ringBlur);
            PaintLetters();
            if (announce) Say(T(Oel.Themes[settings.Color].Name).ToUpperInvariant());
        }

        // factor 1 = original size
        void SetScale(double k, bool announce)
        {
            double max = Math.Min((SystemParameters.WorkArea.Width - 10) / StageW, SystemParameters.WorkArea.Height / StageH);
            ScreenRect before = new ScreenRect();
            bool docked = settings.Mini && IsVisible && !demo && GetWindowRect(Handle, out before);
            if (settings.Mini) settings.MiniScale = (int)Math.Round(Math.Max(0.5, Math.Min(Math.Min(2, max / MiniUnit), k)) * 1000);
            else settings.Scale = (int)Math.Round(Math.Max(0.35, Math.Min(max, k)) * 1000);
            k = Grown;
            var box = (Viewbox)Content;
            box.Width = StageW * Factor;
            box.Height = StageH * Factor;
            if (docked) KeepDocked(before);
            SharpenSoon();
            if (announce) Say(T("SIZE  |GRÖSSE  ") + (int)Math.Round(k * 100) + " %");
        }

        void SetOpacity(int percent)
        {
            settings.Opacity = percent;
            Opacity = percent / 100.0;
            Say(T("OPACITY  |DECKKRAFT  ") + percent + " %");
        }

        // Other programs that also want to be on top (games, Discord) may slip in front: go back up.
        void StayOnTop()
        {
            if (!OnTop || WindowState == WindowState.Minimized || (openMenu != null && openMenu.IsOpen)) return;
            SetWindowPos(new System.Windows.Interop.WindowInteropHelper(this).Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x13);    // topmost, without taking the focus
        }

        // The standard screen: what is playing, and the spectrum.
        void GoHome()
        {
            settings.Auto = false;
            if (settings.View == View.Info && settings.Scene == Scene.Spectrum) return;
            settings.View = View.Info;
            settings.Scene = Scene.Spectrum;
            settings.Save();
            oel.Wipe();
        }

        void PowerOff() { PowerOff(false); }

        void PowerOff(bool sure)
        {
            if (closingAt >= 0)
            {
                // pressed again: no more waiting
                double t = clock.Elapsed.TotalSeconds;
                if (t - closingAt > 0.4) closingAt = Math.Min(closingAt, t - Oel.OutroLength + 0.22);
                return;
            }
            if (AlarmWaits && !sure && !restartWanted && clock.Elapsed.TotalSeconds - closeAsked > 4)
            {
                // a radio that is off cannot wake anybody
                closeAsked = clock.Elapsed.TotalSeconds;
                Notice(T("NO ALARM THEN! AGAIN = OFF|OHNE WECKER! NOCHMAL = AUS"));
                return;
            }
            if (!settings.Farewell) { Close(); return; }          // once is enough
            outroStyle = settings.Outro > 0 ? settings.Outro : dice.Next(1, Oel.OutroNames.Length + 1);
            closingAt = clock.Elapsed.TotalSeconds;
        }

        static string T(string pair) { return Lang.T(pair); }

        MenuItem Item(string text, bool check, Action action)
        {
            var m = new MenuItem { Header = T(text), IsChecked = check };
            if (action != null) m.Click += (s, e) => action();
            return m;
        }

        void ToggleGlow()
        {
            settings.Glow = !settings.Glow;
            glow.Visibility = settings.Glow ? Visibility.Visible : Visibility.Hidden;
            oel.DirtyTop = 0; oel.DirtyBottom = Oel.H - 1;         // it was not kept up to date while it was off
        }

        void ToggleTop()
        {
            if (settings.Mini) settings.MiniTop = !settings.MiniTop; else settings.Top = !settings.Top;
            Topmost = OnTop;
            StayOnTop();
            Say(OnTop ? T("OVERLAY ON|OVERLAY AN") : T("OVERLAY OFF|OVERLAY AUS"));
        }

        void OnKey(object sender, KeyEventArgs e)
        {
            if (RingKey(e.Key)) { e.Handled = true; return; }
            if (searching) { if (SearchKey(e)) e.Handled = true; return; }
            if (e.Key == Key.Z && Keyboard.Modifiers == ModifierKeys.Control) { Undo(); e.Handled = true; return; }
            if (TownBusy && !menuOpen) { if (TownKey(e)) e.Handled = true; return; }
            if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) { StartSearch(); e.Handled = true; return; }
            if (e.Key == Key.F3 || (e.Key == Key.OemQuestion && InList())) { StartSearch(); e.Handled = true; return; }
            if (menuOpen && MenuKeys(e)) { e.Handled = true; return; }
            if (menuOpen && MenuTypingKey(e)) return;              // the letter comes as text: the menu search
            if (EqKey(e) || AlarmKey(e) || ReviewKey(e) || LyricKey(e) || PhoneKey(e) || WeatherKey(e) || HelpKey(e) || TripKey(e) || WelcomeKey(e) || MenuKeys(e)) { e.Handled = true; return; }
            if (!Allowed(e.Key)) { Notice(T("EVERYTHING IS IN THE MENU: TAB|ALLES STEHT IM MENÜ: TAB")); e.Handled = true; return; }
            if (e.Key >= Key.D1 && e.Key <= Key.D6 && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift)) { StoreButton(e.Key - Key.D1); e.Handled = true; return; }
            if (e.Key >= Key.D1 && e.Key <= Key.D9 && Keyboard.Modifiers == ModifierKeys.Control) Preset(e.Key - Key.D1);
            else if (e.Key >= Key.D1 && e.Key <= Key.D9) PickScene((Scene)(e.Key - Key.D1));
            else if (e.Key == Key.D0 || e.Key == Key.NumPad0) PickScene(Scene.Films);
            else if (e.Key >= Key.NumPad1 && e.Key <= Key.NumPad9) PickScene((Scene)(e.Key - Key.NumPad1));
            else if (e.Key == Key.J) PickScene(Scene.Landscapes);
            else if (e.Key == Key.L) ToggleList();
            else if (e.Key == Key.Enter && LeaveOffline()) { }
            else if (e.Key == Key.Enter && InLib()) PlayLib(Keyboard.Modifiers == ModifierKeys.Shift);
            else if (e.Key == Key.Enter && settings.View == View.List) PlaySelected();
            else if (e.Key == Key.P) ToggleLibrary();
            else if (e.Key == Key.O) OpenFolder();
            else if (e.Key == Key.E) EqButton();
            else if (e.Key == Key.Home) GoHome();
            else if (e.Key == Key.Back && radio.On) RadioLive();
            else if (e.Key == Key.Q && radio.On) SongFromStart();
            else if (e.Key == Key.W) ToggleAlarmScreen();
            else if (e.Key == Key.Z) NextSleep();
            else if (e.Key == Key.X) ToggleShuffle();
            else if (e.Key == Key.R) NextRepeat();
            else if (e.Key == Key.Delete) ClearQueue();
            else if (e.Key == Key.Up && InList()) Select(-1);
            else if (e.Key == Key.Down && InList()) Select(1);
            else if (e.Key == Key.N) ShowClip(clips.Index + 1);
            else if (e.Key == Key.B) ShowClip(clips.Index - 1);
            else if (e.Key == Key.Space) { if (!e.IsRepeat) { playKey.Flash(); Clicks.Down(); TogglePlay(); } }
            else if (e.Key == Key.Right) { if (Keyboard.Modifiers == ModifierKeys.Shift) Seek(10); else if (!e.IsRepeat) { arrowKey = 0x27; arrowSince = clock.Elapsed.TotalSeconds; } }
            else if (e.Key == Key.Left) { if (Keyboard.Modifiers == ModifierKeys.Shift) Seek(-10); else if (!e.IsRepeat) { arrowKey = 0x25; arrowSince = clock.Elapsed.TotalSeconds; } }
            else if (e.Key == Key.Up) Turn(0.02f);
            else if (e.Key == Key.Down) Turn(-0.02f);
            else if (e.Key == Key.M) ToggleMute();
            else if (e.Key == Key.V) NextStyle();
            else if (e.Key == Key.S) SwitchSource();
            else if (e.Key == Key.U) ToggleReview(-1);
            else if (e.Key == Key.Y) ToggleLyrics();
            else if (e.Key == Key.F1) ToggleHelp();
            else if (e.Key == Key.F2) TogglePhone();
            else if (e.Key == Key.F6) ToggleTrip();
            else if (e.Key == Key.F7) { if (!e.IsRepeat) GoToSong(); }
            else if (e.Key == Key.F4) ToggleWeather();
            else if (e.Key == Key.F5) { if (!e.IsRepeat) FindSong(); }
            else if (e.Key == Key.D) NextView();
            else if (e.Key == Key.C) SetColor((settings.Color + 1) % Oel.Themes.Length, true);
            else if (e.Key == Key.A) ToggleAuto();
            else if (e.Key == Key.G) ToggleGlow();
            else if (e.Key == Key.I) NextTitles();
            else if (e.Key == Key.T) ToggleTop();
            else if (e.Key == Key.K && !e.IsRepeat) ToggleMini();
            else if (e.Key == Key.F) ToggleFavorite();
            else if (e.Key == Key.OemPlus || e.Key == Key.Add) SetScale(Grown + 0.05, true);
            else if (e.Key == Key.OemMinus || e.Key == Key.Subtract) SetScale(Grown - 0.05, true);
            else if (e.Key == Key.Escape && InLib() && ListQuery != null) { Find(null); search = ""; SearchChanged(); }
            else if (e.Key == Key.Escape)
            {
                PowerOff();
            }
            e.Handled = true;
        }

        // ---------- films while nothing plays ----------
        double quietFrom;               // since when there is no music and no hand on the radio
        bool woken;                     // this click ended a film
        bool resting;                   // a film covers the display; the settings stay as they are

        void FollowRest(double t)
        {
            var track = Source_;
            bool busy = (track != null && track.Playing) || analyzer.Energy > 0.03 || ringing || asleep || sleepAt >= 0 || closingAt >= 0 || previewAt >= 0 && t - previewAt < Oel.OutroLength || t - bootAt < Oel.IntroLength
                || searching || menuOpen || (openMenu != null && openMenu.IsOpen) || WindowState == WindowState.Minimized || (settings.View != View.Info && settings.View != View.Movie);
            if (busy || settings.Rest == 0) { StopRest(); return; }
            if (resting || t - quietFrom < settings.Rest * 60) return;
            resting = true;
            oel.Switch();
        }

        // Music, a key or the mouse: the display is back at once.
        bool StopRest()
        {
            double t = clock.Elapsed.TotalSeconds;
            quietFrom = t;
            if (!resting) return false;
            resting = false;
            sceneSince = t; filmsSeen = oel.FilmsDone;
            oel.Wipe();
            return true;
        }

        // ---------- the loop ----------
        double busyUntil;               // the last reason to draw as fast as possible, and a moment more

        // Without music and without a hand on the radio nobody needs 180 pictures a second.
        double Pause(double t)
        {
            var track = Source_;
            bool ending = closingAt >= 0 || previewAt >= 0 && t - previewAt < Oel.OutroLength;
            if (unseen && !ending) return 0.1;
            if (ending || (track != null && track.Playing) || !analyzer.Silent || analyzer.Energy > 0.01 || IsMouseOver || Turning || windDir != 0 || resizing || ringing || menuOpen
                || t < messageUntil || t - bootAt < Oel.IntroLength + 1 || t - flashAt < 1 || radio.On && radio.Tuning >= 0 || t - zapAt < ZapWait + 2) busyUntil = t + 2;
            return t < busyUntil ? 0 : settings.View == View.Movie && !resting ? 1.0 / 60 : 1.0 / 30;       // nothing plays: the half is enough
        }

        // A key, the mouse, the window comes back: do not wait for the next slow picture.
        void Hurry() { busyUntil = clock.Elapsed.TotalSeconds + 2; nextFrame = 0; }

        void OnRender(object sender, EventArgs e)
        {
            double t = clock.Elapsed.TotalSeconds;
            // Draw at the chosen rate (0 = every frame the screen shows).
            double step = Math.Max(moving ? 1.0 / 60 : settings.Fps <= 0 ? 0 : 1.0 / settings.Fps, Pause(t));
            if (t < nextFrame - step * 0.07) return;
            nextFrame = Math.Max(nextFrame + step, t - step);
            callbacks++;
            lively = IsMouseOver || Turning || menuOpen || windDir != 0 || resizing || closingAt >= 0 || t - bootAt < Oel.IntroLength;
            long began = Stopwatch.GetTimestamp();
            try { Step(t); stepTicks += Stopwatch.GetTimestamp() - began; }
            catch (Exception ex)
            {
                if (!Survive(ex, true)) GiveUp(ex);
            }
        }

        void Step(double t)
        {
            double dt = Math.Min(0.1, t - last);
            last = t;
            if (radio.On) radioTrack = radio.Track();
            if (music.On) musicTrack = music.Track();
            var news = radio.Message ?? music.Message;
            if (news != null) { radio.Message = music.Message = null; Notice(T(news)); }
            var pressed = sound.Command;            // media keys of the keyboard
            if (pressed != null) { sound.Command = null; if (Own) { if (pressed == "toggle") TogglePlay(); else Skip(pressed); } }
            capture.Everything = settings.AllSound;
            bool direct = Own && !settings.AllSound;        // our own sound needs no detour through Windows
            capture.App = direct || Source_ == null ? null : Source_.AppId;
            queue.Resting = unseen;
            FollowSpeaker(t);
            if (settings.Update && t > updateAt) CheckForUpdate(false);
            if (direct) sound.Copy(analyzer.Left, analyzer.Right); else capture.Copy(analyzer.Left, analyzer.Right);
            analyzer.Update(direct ? Sound.Rate : capture.Rate, dt);

            FollowKnob();
            FollowCorner();
            if (t - volumeChecked > 1) { volumeChecked = t; ReadVolume(); StayOnTop(); }
            if (player.Changes != playerChanges)
            {
                playerChanges = player.Changes;
                var playing = Source_;
                if (Own) { }
                else if (player.Found && playing != null)
                {
                    if (!Turning) Say(playing.Source + "  " + (int)Math.Round(player.Level * 100), player.Level);
                    ShowKnob();
                }
                // Never turn the Windows volume instead: the knob would control something else from
                // one moment to the next.
                else if (playing != null) { turnUntil = 0; Say(playing.Source + T(" NO ANSWER| ANTWORTET NICHT")); ShowKnob(); }
            }

            // the list belongs to the player shown on the display (SRC switches)
            var source = media.Current;
            if (source != null && source.AppId.IndexOf("Spotify", StringComparison.OrdinalIgnoreCase) >= 0) queue.WantSpotify = true;
            else if (source != null && PlayerVolume.IsApple(source.AppId)) queue.WantSpotify = false;
            queue.Active = settings.View == View.List && !Own;
            library.Active = InLib() && !Own;
            library.WantSpotify = queue.WantSpotify;
            var libMessage = library.Message;
            if (libMessage != null) { library.Message = null; Say(libMessage); }
            int count = ActiveList().Entries.Count;
            if (selected >= count) { selected = Math.Max(0, count - 1); firstRow = Math.Max(0, selected - 3); }
            var track = Source_;
            if (track != null && t < guessUntil) ApplyGuess(track);
            string key = track == null ? "" : track.Title + "|" + track.Artist;
            if (key != trackKey) { trackKey = key; trackSince = t; }
            Animate(t, dt);
            FollowWind(t, dt);
            FollowMenu(t);
            FollowDiary(t);
            FollowWeather(t);
            FollowTrip(t);
            KeepSettings(t);
            FollowWelcome(t);
            FollowLooks();
            FollowWeek(t);
            if (ringing && !IsVisible) ComeBack();
            Oel.AllKeys = settings.AllKeys;
            FollowEco(t);
            track = Source_;
            if (track != null) oel.SetCover(track.Cover, track.CoverId);
            else oel.SetCover(null, 0);

            FollowRest(t);
            // the auto show: every 20 seconds and with every new song (a film runs to its end, at most a minute and a half)
            if (!resting && settings.Auto && (settings.View == View.Movie || settings.View == View.Info || settings.View == View.Clock))
            {
                bool film = settings.View == View.Movie && settings.Scene == Scene.Films;
                bool newSong = tourSong != null && trackKey != tourSong && t - sceneSince > 8;
                if (film ? oel.FilmsDone != filmsSeen || t - sceneSince > 90 : t - sceneSince > 20 || newSong)
                {
                    if (settings.View == View.Movie && settings.Scene == Scene.Clips) { sceneSince = t; clips.Open(clips.Index + 1); settings.Clip = clips.Index; }
                    else NextInTour(t);
                }
                tourSong = trackKey;
            }

            if (restart > 0) { introStyle = restart; bootAt = t; restart = 0; }
            if (preview > 0) { outroStyle = preview; previewAt = t; preview = 0; }
            if (radio.On && InLib() && !unseen && t - peekedAt > 0.5)
            {
                peekedAt = t;
                var rows = radio.List.Entries;
                radio.Peek(rows.Skip(firstRow).Take(6).OfType<StationEntry>().ToList());
            }
            var picture = new Frame {
                Track = track, Audio = analyzer, Scene = settings.Scene, View = settings.View, Time = t,
                Delta = (float)dt, TrackAge = t - trackSince, Boot = t - bootAt, Blink = (t % 1.0) < 0.6,
                Closing = closingAt >= 0 ? t - closingAt : (previewAt >= 0 && t - previewAt < Oel.OutroLength ? t - previewAt : -1), Intro = introStyle, Outro = outroStyle, Style = settings.Style, MeterStyle = settings.Styles[0], Titles = settings.Auto && settings.Titles == 0 ? 1 : settings.Titles,        // the automatic show always says what is playing
                Message = t < messageUntil ? message : null, Bar = bar, MessageAge = t - messageSince, MessageLeft = messageUntil - t,
                Flash = flash, FlashAge = t - flashAt, Wind = windDir != 0 ? windDir : radio.On && t < tapeUntil ? tapeWay : 0, WindSpeed = windDir == 0 ? 20 : radio.On ? RadioSpeed(t - windFrom) : WindSpeed(t),
                TapeTime = radio.On && (windDir != 0 || t < tapeUntil) ? radio.TimeOf(windDir == 0 ? 0 : windPos).ToString("HH':'mm") : null,
                Tuning = radio.On && (settings.View == View.Info || settings.View == View.Movie) && !resting ? radio.Tuning : -1, TuneFrom = radio.LeavingName, TuneTo = radio.Station == null ? "" : radio.Station.Name, TuneWay = tuneWay, TuneWait = radio.TuneWait, TuneLock = radio.TuneLock, TuneNote = radio.Station == null ? "" : radio.Station.Country, Loud = t < loudUntil,
                Menu = MenuNow(t), Review = ReviewNow(t), Words = LyricsNow(t), Phone = PhoneNow(), Tone = ToneNow(), Weather = WeatherNow(), HelpPage = helpPage, Trip = TripNow(t), WelcomeAt = welcomeAt, Outside = weather.Now, Fahrenheit = settings.Fahrenheit, RealSky = settings.RealSky,
                Clip = clips.Current, ClipError = clips.Error, ClipFps = settings.ClipFps,
                Smooth = settings.Smooth, OwnColors = settings.OwnColors,
                Eq = Curve(), EqAt = eqAt, EqOn = settings.EqOn, EqName = Equalizer.Names[settings.EqPreset], EqNote = Own ? null : "ONLY FOR MY MUSIC AND RADIO|NUR FÜR EIGENE MUSIK UND RADIO",
                Queue = ActiveList(), Header = radio.On ? "STATIONS|SENDER" : music.On ? "MY MUSIC|EIGENE MUSIK" : InLib() ? "RECENT|ZULETZT" : null, Search = InLib() ? (searching ? search : ListQuery) : (searching || search.Length > 0 ? search : null), SearchBlink = searching, Selected = selected, FirstRow = firstRow, SelectedAge = t - selectedSince };
            FollowOffline(t);
            if (InOffline()) { picture.Offline = true; picture.Tuning = -1; picture.OfflineHint = music.Count > 0 ? T("ENTER OR CLICK = MY MUSIC|ENTER ODER KLICK = EIGENE MUSIK") : null; }
            if (resting) { picture.Scene = Scene.Films; picture.View = View.Movie; picture.Style = 0; picture.Titles = 2; }
            FillNight(picture);
            ShowZap(picture, t);
            FlowColor(t);
            if (WindowState != WindowState.Minimized || closingAt >= 0 || remote.Watched) Draw(picture);
            FollowRemote(t);

            frames++;
            TotalFrames++;
            if (t - fpsFrom >= 1)
            {
                fpsText.Text = showFps ? string.Format("{0:0} fps", frames / (t - fpsFrom)) : "";
                frames = 0;
                fpsFrom = t;
            }
            if (closingAt >= 0 && t - closingAt > Oel.OutroLength) Close();
        }

        void Draw(Frame f)
        {
            if (unseen) return;                                       // see Eco.cs
            oel.Render(f);
            int top = oel.DirtyTop, rows = oel.DirtyBottom - top + 1, wide = bitmap.PixelWidth;
            if (rows <= 0) return;                                    // the very same picture
            bitmap.WritePixels(new Int32Rect(0, top * Oel.Cell, wide, rows * Oel.Cell), oel.Pixels, wide * 4, top * Oel.Cell * wide);
            if (settings.Glow)
            {
                oel.Spread(top, oel.DirtyBottom);
                halo.WritePixels(new Int32Rect(0, top, Oel.HazeW, rows + 2 * Oel.HazeEdge), oel.Haze, Oel.HazeW * 4, top * Oel.HazeW);
            }
            oel.DirtyTop = Oel.H; oel.DirtyBottom = -1;
        }

        // ---------- test pictures ----------
        // Film strips for the pictures on the project page: DECK_GIF = "scene:first-last:frames", every frame a PNG of the bare display.
        void SaveStrip(string folder, string spec)
        {
            var p = spec.Split(':');
            var scene = (Scene)Enum.Parse(typeof(Scene), p[0]);
            int from = int.Parse(p[1].Split('-')[0]), to = int.Parse(p[1].Split('-').Last()), frames = int.Parse(p[2]);
            var track = new Track { Title = "Night Cruising", Artist = "Demo Artist", Source = "DEMO", Playing = true, Position = 83, Length = 241 };
            SetColor(int.Parse(Environment.GetEnvironmentVariable("DECK_COLOR") ?? "1"), false);
            int number = 0;
            for (int style = from; style <= to; style++)
                for (int n = 0; n < 60 + frames * 5; n++)
                {
                    double t = 10 + style * 3 + n / 60.0, beat = Math.Pow(1 - (t * 2) % 1.0, 2);
                    for (int i = 0; i < LoopbackCapture.Size; i++)
                    {
                        double s = i / 48000.0 + t, v = 0.3 * beat * Math.Sin(2 * Math.PI * 62 * s), w = v;
                        for (int q = 0; q < 20; q++) { double loud = 0.11 * Math.Pow(0.86, q) * (0.45 + 0.55 * Math.Sin(q * 2.1 + t * 3)), wave = Math.Sin(2 * Math.PI * 95 * Math.Pow(1.27, q) * s + q); v += loud * wave; w += loud * wave * (0.6 + 0.4 * Math.Sin(q * 1.3)); }
                        analyzer.Left[i] = (float)v; analyzer.Right[i] = (float)w;
                    }
                    analyzer.Update(48000, 1.0 / 60);
                    Draw(new Frame { Track = track, Audio = analyzer, Scene = scene, View = View.Movie, Time = t, Delta = 1f / 60, TrackAge = 20, Style = style, Boot = 10, Blink = true, Intro = 1, Outro = 1, Closing = -1, Queue = new QueueState(), Eq = Equalizer.Presets[0], EqName = Equalizer.Names[0], SleepLeft = -1, AlarmAt = 0, AlarmDays = Alarm.Days[1] });
                    if (n < 60 || (n - 60) % 5 != 0) continue;
                    int w2 = Oel.W * 2, h2 = Oel.H * 2, wide = Oel.W * Oel.Cell;
                    var dots = new int[w2 * h2];
                    for (int y = 0; y < h2; y++)
                        for (int x = 0; x < w2; x++)
                        {
                            int r = 0, g = 0, b = 0;
                            for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) { int c = oel.Pixels[(y * 2 + j) * wide + x * 2 + i]; r += (c >> 16) & 255; g += (c >> 8) & 255; b += c & 255; }
                            dots[y * w2 + x] = (r / 4) << 16 | (g / 4) << 8 | b / 4;
                        }
                    var picture = BitmapSource.Create(w2, h2, 96, 96, PixelFormats.Bgr32, null, dots, w2 * 4);
                    var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(picture));
                    using (var file = System.IO.File.Create(Path.Combine(folder, (number++).ToString("0000") + ".png"))) png.Save(file);
                }
        }

        public void SaveSnapshots(string folder)
        {
            Directory.CreateDirectory(folder);
            if (Environment.GetEnvironmentVariable("DECK_GIF") != null) { SaveStrip(folder, Environment.GetEnvironmentVariable("DECK_GIF")); return; }
            double size_ = double.Parse(Environment.GetEnvironmentVariable("DECK_SCALE") ?? "1", CultureInfo.InvariantCulture);
            string finish = Environment.GetEnvironmentVariable("DECK_DARK");
            SetScale(size_, false);
            SetFinish(int.Parse(finish ?? "0"), false);
            var track = new Track { Title = "Night Cruising (Long Highway Mix)", Artist = "Demo Artist", Source = "DEMO",
                Playing = Environment.GetEnvironmentVariable("DECK_TITLES") == "1", Position = 83, Length = 241, Shuffle = true, CanShuffle = true, CanRepeat = true, Repeat = 2 };
            var shots = new List<Tuple<string, Scene, View, double, int>>();
            shots.Add(Tuple.Create("0-hello", Scene.Spectrum, View.Info, 2.0, 0));
            shots.Add(Tuple.Create("1-info", Scene.Spectrum, View.Info, 10.0, 0));
            for (int i = 1; i < 7; i++)
                shots.Add(Tuple.Create("2-" + (Scene)i, (Scene)i, View.Movie, 10.0, i % 6));
            shots.Add(Tuple.Create("3-clock", Scene.Spectrum, View.Clock, 10.0, 6));
            for (int i = 0; i < Math.Min(4, clips.Files.Count); i++)
                shots.Add(Tuple.Create("4-clip" + i, Scene.Clips, View.Movie, 10.0, 0));
            int shown = 0;
            var demoQueue = new QueueState();
            foreach (var name in new[] { "Night Cruising", "Neon Boulevard (Extended Highway Version)", "Midnight Drive", "Coastline", "Last Exit" })
                demoQueue.Entries.Add(new QueueEntry { Title = name, Artist = "Demo Artist" });
            shots.Add(Tuple.Create("5-list", Scene.Spectrum, View.List, 10.0, 0));
            shots.Add(Tuple.Create("6-search", Scene.Spectrum, View.List, 10.0, 0));
            shots.Add(Tuple.Create("7-library", Scene.Spectrum, View.Library, 10.0, 0));
            shots.Add(Tuple.Create("8-eq", Scene.Spectrum, View.Eq, 10.0, 0));
            shots.Add(Tuple.Create("9-alarm", Scene.Spectrum, View.Alarm, 10.0, 0));
            shots.Add(Tuple.Create("9-night", Scene.Spectrum, View.Clock, 10.0, 0));
            shots.Add(Tuple.Create("9-ring", Scene.Spectrum, View.Clock, 10.0, 0));
            if (Environment.GetEnvironmentVariable("DECK_STYLES") == "1")
            {
                shots.Clear();
                for (int i = 0; i < Oel.SpectrumStyles.Length; i++) { shots.Add(Tuple.Create("s" + i + "-small", Scene.Spectrum, View.Info, 10.0, i)); shots.Add(Tuple.Create("s" + i + "-big", Scene.Spectrum, View.Movie, 10.0, i)); }
                for (int i = 0; i < Oel.ScopeStyles.Length; i++) shots.Add(Tuple.Create("c" + i + "-big", Scene.Scope, View.Movie, 10.0, i));
                shots.Add(Tuple.Create("v-big", Scene.Meters, View.Movie, 10.0, 0)); shots.Add(Tuple.Create("v-small", Scene.Meters, View.Info, 10.0, 0));
                for (int i = 0; i < 4; i++) { shots.Add(Tuple.Create("rd" + i, Scene.Dolphins, View.Movie, 10.0, i)); if (i < 3) shots.Add(Tuple.Create("rw" + i, Scene.Warp, View.Movie, 10.0, i)); shots.Add(Tuple.Create("rx" + i, Scene.Cover, View.Movie, 10.0, i)); }
                for (int i = 0; i < Oel.RoadStyles.Length; i++) shots.Add(Tuple.Create("r" + i + "-big", Scene.Highway, View.Movie, 10.0, i));
            }
            if (Environment.GetEnvironmentVariable("DECK_CITIES") == "1")
            {
                shots.Clear();
                for (int i = 0; i < 6; i++) shots.Add(Tuple.Create("y" + i, Scene.Cities, View.Movie, 10.0, i));
            }
            if (Environment.GetEnvironmentVariable("DECK_LANDS") == "1")
            {
                shots.Clear();
                var only = (Environment.GetEnvironmentVariable("DECK_LANDSET") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();
                for (int i = 1; i < Oel.LandStyles.Length; i++)
                    if (only.Count == 0) shots.Add(Tuple.Create("l" + i, Scene.Landscapes, View.Movie, 10.0, i));
                    else if (only.Contains(i)) foreach (double at in new[] { 10.0, 12.6, 15.3 }) shots.Add(Tuple.Create("l" + i + "-" + at, Scene.Landscapes, View.Movie, at, i));
            }
            if (Environment.GetEnvironmentVariable("DECK_TITLES") == "1")
            {
                shots.Clear();
                for (int i = 0; i < Oel.Themes.Length; i++) shots.Add(Tuple.Create("k" + i, Scene.Highway, View.Movie, 10.0, i));
                foreach (double at in new[] { 0.3, 3.0, 6.7, 45.4, 48.0, 51.7, 90.3, 135.3, 180.3, 225.3 }) shots.Add(Tuple.Create("t" + at, (Scene)(3 + (int)at % 4), View.Movie, at, 0));
                shots.Add(Tuple.Create("t47", Scene.Spectrum, View.Clock, 47.0, 0));
            }
            if (Environment.GetEnvironmentVariable("DECK_ANIM") == "1")
            {
                shots.Clear();
                for (int i = 1; i <= Oel.IntroNames.Length; i++) foreach (double at in new[] { 0.4, 0.9, 1.4, 1.9, 3.0 }) shots.Add(Tuple.Create("i" + i + "-" + at, Scene.Spectrum, View.Info, at, 0));
                for (int i = 1; i <= Oel.OutroNames.Length; i++) foreach (double at in new[] { 0.3, 1.0, 1.6, 2.2, 2.9 }) shots.Add(Tuple.Create("o" + i + "-" + at, Scene.Spectrum, View.Info, at, 0));
            }
            var pick = Environment.GetEnvironmentVariable("DECK_ONLY");          // just these pictures, e.g. "1-info,2-Highway"
            if (pick != null) shots = shots.Where(x => pick.Split(',').Contains(x.Item1)).ToList();
            foreach (var shot in shots)
            {
                SetColor(shot.Item1[0] == 'l' ? int.Parse(Environment.GetEnvironmentVariable("DECK_COLOR") ?? "1") : shot.Item5, false);
                if (shot.Item2 == Scene.Clips) clips.Open(new[] { 4, 45, 53, 59 }[shown++]);
                for (int n = 0; n < 90; n++)
                {
                    bool anim = shot.Item1[0] == 'i' || shot.Item1[0] == 'o';
                    double t = (anim ? 10 : shot.Item4) + n / 60.0;
                    double animTime = Math.Max(0, shot.Item4 - (89 - n) / 60.0);
                    double beat = Math.Pow(1 - (t * 2) % 1.0, 2);
                    for (int i = 0; i < LoopbackCapture.Size; i++)
                    {
                        double s = i / 48000.0 + t;
                        double v = 0.3 * beat * Math.Sin(2 * Math.PI * 62 * s), w = v;
                        for (int q = 0; q < 20; q++)
                        {
                            double loud = 0.11 * Math.Pow(0.86, q) * (0.45 + 0.55 * Math.Sin(q * 2.1 + t * 3)), wave = Math.Sin(2 * Math.PI * 95 * Math.Pow(1.27, q) * s + q);
                            v += loud * wave; w += loud * wave * (0.6 + 0.4 * Math.Sin(q * 1.3));
                        }
                        analyzer.Left[i] = (float)v;
                        analyzer.Right[i] = (float)w;
                    }
                    analyzer.Update(48000, 1.0 / 60);
                    Draw(new Frame { Track = track, Audio = analyzer, Scene = shot.Item2, View = shot.Item3,
                        Time = t, Delta = 1f / 60, TrackAge = shot.Item1[0] == 't' ? shot.Item4 - (89 - n) / 60.0 : Environment.GetEnvironmentVariable("DECK_AGE") != null ? double.Parse(Environment.GetEnvironmentVariable("DECK_AGE"), CultureInfo.InvariantCulture) : shot.Item3 == View.Info ? 1 : 20, Clip = clips.Current, Queue = demoQueue, SleepLeft = shot.Item1 == "9-night" ? 1380 : -1, AlarmOn = shot.Item1[0] == '9', Ringing = shot.Item1 == "9-ring", AlarmText = "06:45", AlarmTime = 405, AlarmAt = 0, AlarmDays = Alarm.Days[1], AlarmWith = "Demo FM", AlarmNote = Remaining(TimeSpan.FromMinutes(452)),
                        Eq = Equalizer.Presets[2], EqAt = 6, EqOn = true, EqName = Equalizer.Names[2], Header = shot.Item1 == "7-library" ? "RECENT|ZULETZT" : null, Search = shot.Item1 == "6-search" ? "ni" : null, SearchBlink = true, Selected = 1, Boot = shot.Item1[0] == 'i' ? animTime : (shot.Item1 == "0-hello" ? 3.0 : 10), Blink = true, Style = shot.Item1[0] == 's' || shot.Item1[0] == 'c' || shot.Item1[0] == 'r' || shot.Item1[0] == 'y' || shot.Item1[0] == 'l' ? shot.Item5 : 0,
                        Intro = shot.Item1[0] == 'i' ? shot.Item1[1] - '0' : 1, Outro = shot.Item1[0] == 'o' ? shot.Item1[1] - '0' : 1,
                        Closing = shot.Item1[0] == 'o' ? animTime : -1 });
                }
                var root = (FrameworkElement)Content;
                var size = new Size(Math.Ceiling(StageW * Factor), Math.Ceiling(StageH * Factor));
                var box = (Viewbox)Content;
                box.Width = StageW * Factor; box.Height = StageH * Factor;
                if (Environment.GetEnvironmentVariable("DECK_PILL") == "1") pill.Opacity = 1;
                root.Measure(size);
                root.Arrange(new Rect(size));
                root.UpdateLayout();
                var target = new RenderTargetBitmap((int)size.Width, (int)size.Height, 96, 96, PixelFormats.Pbgra32);
                target.Render(root);
                var png = new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(target));
                using (var file = System.IO.File.Create(Path.Combine(folder, shot.Item1 + ".png"))) png.Save(file);
            }
        }
    }

    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            // sharp on every monitor, also when each has its own scaling (see assets/peak.manifest)
            AppContext.SetSwitch("Switch.System.Windows.DoNotScaleForDpiChanges", false);
            // WPF draws at most 60 times per second unless told otherwise
            System.Windows.Media.Animation.Timeline.DesiredFrameRateProperty.OverrideMetadata(
                typeof(System.Windows.Media.Animation.Timeline), new FrameworkPropertyMetadata(240));
            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            // --snapshot <folder>: render test pictures without opening a window
            if (args.Length == 2 && args[0] == "--snapshot")
            {
                new Deck(true).SaveSnapshots(args[1]);
                return 0;
            }
            AppDomain.CurrentDomain.UnhandledException += (s, e) => { var ex = e.ExceptionObject as Exception; if (ex != null) Safe.Note(ex, "end"); };
            // one radio at a time: a second start brings the first one to the front
            bool first;
            var only = new Mutex(true, "PeakDeck.single", out first);
            if (!first && args.Length == 0) { ShowRunning(); return 0; }
            var deck = new Deck(false);
            app.DispatcherUnhandledException += (s, e) => { e.Handled = true; if (!deck.Survive(e.Exception, false)) deck.GiveUp(e.Exception); };
            // --selftest <report file>: run for 8 seconds and write what happened
            if (args.Length == 2 && args[0] == "--selftest")
            {
                var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
                var watch = Stopwatch.StartNew();
                timer.Tick += (s, e) => {
                    timer.Stop();
                    System.IO.File.WriteAllText(args[1], string.Format("frames: {0} in {1:0.0} s = {2:0.0} fps; {3}; failure: {4}",
                        deck.TotalFrames, watch.Elapsed.TotalSeconds, deck.TotalFrames / watch.Elapsed.TotalSeconds,
                        deck.Status(), deck.Failure ?? "none"));
                    deck.Close();
                };
                timer.Start();
            }
            app.Run(deck);
            if (first) only.ReleaseMutex();
            only.Dispose();                         // the new one must not find a radio that is on its way out
            if (deck.RestartWanted) Process.Start(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PeakDeck.exe"));
            return 0;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window, int command);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);

        static void ShowRunning()
        {
            EventWaitHandle ring;           // it may be hidden beside the clock
            if (EventWaitHandle.TryOpenExisting(Deck.ShowSignal, out ring)) { using (ring) ring.Set(); }
            var me = Process.GetCurrentProcess();
            foreach (var other in Process.GetProcessesByName(me.ProcessName))
                if (other.Id != me.Id && other.MainWindowHandle != IntPtr.Zero)
                {
                    ShowWindow(other.MainWindowHandle, 9);          // restore if minimised
                    SetForegroundWindow(other.MainWindowHandle);
                    return;
                }
        }
    }
}
