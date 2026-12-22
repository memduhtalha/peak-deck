// The phone as a remote control: the page with the code on the display (F2), what the phone may do and what it sees.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RetroDeck
{
    public class PhonePicture
    {
        public bool[,] Code;
        public string Title, Line, Where, Hint;
        public string[] Keys;
        public bool There;
    }

    partial class Radio
    {
        // For the phone: the same stations as in the list, without touching the list on the display.
        public List<Station> Look(string text)
        {
            string query = string.IsNullOrWhiteSpace(text) ? null : text.Trim(), place = Place;
            var found = query == null ? Favorites.ToList() : new List<Station>();
            foreach (var part in query == null ? new[] { place.StartsWith("tag:") ? "tag=" + Uri.EscapeDataString(place.Substring(4)) : "countrycode=" + place } : Filters(query))
            {
                List<Station> more;
                try { more = Ask(part); } catch (Exception) { if (found.Count == 0) throw; break; }
                foreach (var s in more) if (found.Count < 80 && !found.Any(f => f.Url == s.Url || Fold(f.Name) == Fold(s.Name))) found.Add(s);
            }
            return found;
        }
    }

    partial class Deck
    {
        public static string PhoneShown;                // for pictures: another address than the real one
        readonly Remote remote = new Remote();
        readonly object offerGate = new object();
        readonly Dictionary<string, object> offers = new Dictionary<string, object>();      // what the phone can choose from; it only ever tells the number
        int offerNo;
        bool phoneThere;
        double phoneTold = -1, phoneDrawn = -1;
        int phonePicture;
        string phoneCodeOf;
        bool[,] phoneCode;
        int phoneCover = -1;

        bool InPhone() { return settings.View == View.Phone; }

        void TogglePhone()
        {
            if (InPhone()) { LeaveReview(); return; }
            CloseList();
            NotePage();
            settings.View = View.Phone;
            if (!remote.On) SetRemote(true);
            oel.Wipe();
        }

        void SetRemote(bool on)
        {
            settings.Remote = on;
            if (on)
            {
                if (!Remote.IsSecret(settings.RemoteCode)) settings.RemoteCode = Remote.NewSecret();
                remote.Lists = PhoneList;
                remote.Secure = settings.RemoteTls;
                remote.Start(settings.RemoteCode);
            }
            else { remote.Stop(); if (InPhone()) LeaveReview(); }
            if (!demo) settings.Save();
            if (!InPhone()) Say(on ? T("PHONE REMOTE ON|HANDY-STEUERUNG AN") : T("PHONE REMOTE OFF|HANDY-STEUERUNG AUS"));
        }

        // A new code locks out every phone that knew the old one.
        void NewPhoneCode()
        {
            settings.RemoteCode = Remote.NewSecret();
            SetRemote(true);
        }

        bool PhoneKey(KeyEventArgs e)
        {
            if (!InPhone() || Keyboard.Modifiers != ModifierKeys.None) return false;
            if (e.Key == Key.Enter) { if (!e.IsRepeat) LeaveReview(); }
            else if (e.Key == Key.Escape) LeaveReview();
            else if (e.Key == Key.Delete) SetRemote(false);
            else return false;
            return true;
        }

        PhonePicture PhoneNow()
        {
            if (!InPhone()) return null;
            string address = PhoneShown ?? remote.Address;
            var p = new PhonePicture { There = phoneThere };
            if (settings.Stream)
            {
                p.Title = T("Hidden|Verborgen");
                p.Line = T("To see the code, turn the streamer view off|Code zeigen: erst Streamer-Ansicht ausschalten");
                return p;
            }
            if (address == null)
            {
                p.Title = T("Phone remote|Handy-Steuerung");
                p.Line = remote.Problem == null ? T("One moment ...|Einen Moment ...") : T(remote.Problem);
                return p;
            }
            string full = (settings.RemoteTls ? "HTTPS://" : "HTTP://") + address.ToUpperInvariant();
            if (phoneCodeOf != full) { phoneCodeOf = full; phoneCode = Qr.Make(full); }
            int cut = address.IndexOf('/');
            p.Code = phoneCode;
            p.Title = phoneThere ? T("Phone connected|Handy verbunden") : T("Scan with phone|Mit Handy scannen");
            double turn = clock.Elapsed.TotalSeconds % (settings.RemoteTls ? 12 : 8);
            p.Line = phoneThere || turn < 4 ? T("Only in the same Wi-Fi|Nur im selben WLAN") : turn < 8 ? T("Windows asks? Allow it|Windows fragt? Zulassen") : T("Phone warns? Open anyway|Warnung? Trotzdem öffnen");
            p.Where = address.Substring(0, cut + 1);
            p.Keys = new[] { address.Substring(cut + 1) };
            p.Hint = T("ENTER = DONE   DEL = OFF|ENTER = FERTIG   ENTF = AUS");
            return p;
        }

        float LoudNow()
        {
            if (Turning) return turnShown;
            return UsePlayer && Own ? (float)sound.Volume : UsePlayer && player.Level >= 0 ? player.Level : level;
        }

        // Called for every picture.
        void FollowRemote(double t)
        {
            if (!remote.On) { phoneThere = false; return; }
            string command;
            for (int i = 0; i < 20 && remote.Commands.TryDequeue(out command); i++) Obey(command);
            bool there = remote.Connected;
            if (there != phoneThere)
            {
                phoneThere = there;
                if (there)
                {
                    if (!settings.Stream) Say(T("PHONE CONNECTED|HANDY VERBUNDEN"));
                    if (InPhone()) LeaveReview();
                }
            }
            if (!there) return;
            if (t - phoneTold > 0.2) { phoneTold = t; remote.State = PhoneState(); }
            if (remote.Watched && t - phoneDrawn > 0.08) { phoneDrawn = t; PhotoForPhone(); }
            remote.Dev = DevMirror;
            if (DevMirror && remote.WindowWatched && t - windowDrawn > 0.12) { windowDrawn = t; WindowForPhone(); }
        }

        // ---------- the window mirror: the whole radio on the phone, and touches on it as clicks ----------
        // Only where a file dev.txt lies beside the program: for testing from the sofa, not for everybody.
        static readonly bool DevMirror = File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dev.txt"));
        double windowDrawn;
        System.Windows.UIElement windowTarget;
        KeyCap windowKey;
        bool windowKnob, windowKnobMoved;
        double windowKnobFrom;

        void WindowForPhone()
        {
            var root = Content as System.Windows.FrameworkElement;
            if (root == null || root.ActualWidth < 10 || root.ActualHeight < 10) return;
            double k = Math.Min(1, 1400 / root.ActualWidth);
            var shot = new RenderTargetBitmap((int)(root.ActualWidth * k), (int)(root.ActualHeight * k), 96 * k, 96 * k, PixelFormats.Pbgra32);
            shot.Render(root);
            shot.Freeze();
            ThreadPool.QueueUserWorkItem(_ => {
                try
                {
                    var flat = new FormatConvertedBitmap(shot, PixelFormats.Bgr24, null, 0);       // the corners outside the housing turn black
                    var jpg = new JpegBitmapEncoder { QualityLevel = 80 };
                    jpg.Frames.Add(BitmapFrame.Create(flat));
                    using (var m = new MemoryStream()) { jpg.Save(m); remote.ShowWindow(m.ToArray()); }
                }
                catch (Exception) { }
            });
        }

        // "0.4512 0.3301": where on the picture, as parts of its width and height
        bool WindowSpot(string with, out System.Windows.Point spot)
        {
            spot = new System.Windows.Point();
            var p = with.Split(' ');
            double fx, fy;
            var root = Content as System.Windows.FrameworkElement;
            if (p.Length != 2 || root == null || !double.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out fx) || !double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out fy)) return false;
            fx = Math.Max(0, Math.Min(1, fx)); fy = Math.Max(0, Math.Min(1, fy));
            spot = root.TranslatePoint(new System.Windows.Point(fx * root.ActualWidth, fy * root.ActualHeight), Stage);
            return true;
        }

        void WindowTouch(string what, string with)
        {
            System.Windows.Point p;
            if (!WindowSpot(with, out p)) return;
            if (what == "wdown")
            {
                var hit = Stage.InputHitTest(p) as System.Windows.DependencyObject;
                if (hit == knobHand) { windowKnob = true; windowKnobMoved = false; windowKnobFrom = p.Y; knobKey.Pressed = true; Clicks.Down(); return; }
                windowTarget = RaiseMouse(hit, System.Windows.UIElement.MouseLeftButtonDownEvent, p);
                KeyCap key;
                if (windowTarget != null && faceKeys.TryGetValue(windowTarget, out key)) { windowKey = key; key.Remote = true; }
                return;
            }
            if (what == "wmove")
            {
                if (windowKnob)
                {
                    if (Math.Abs(windowKnobFrom - p.Y) < (windowKnobMoved ? 2 : 4)) return;
                    windowKnobMoved = true; knobKey.Pressed = false;
                    Turn((float)((windowKnobFrom - p.Y) / 160));
                    windowKnobFrom = p.Y;
                    return;
                }
                remoteSpot = p;
                try { ScreenMove(Stage.TranslatePoint(p, screenPicture)); } finally { remoteSpot = null; }
                return;
            }
            if (windowKnob)
            {
                windowKnob = knobKey.Pressed = false;
                if (!windowKnobMoved) { knobKey.Ripple(); Clicks.Up(); ToggleMute(); }
                return;
            }
            if (windowTarget != null) RaiseMouse(windowTarget, System.Windows.UIElement.MouseLeftButtonUpEvent, p);
            if (windowKey != null) { windowKey.Remote = false; windowKey = null; }
            windowTarget = null;
        }

        // The click goes to the element under the finger and up through its parents, as a real one would.
        System.Windows.UIElement RaiseMouse(System.Windows.DependencyObject from, System.Windows.RoutedEvent kind, System.Windows.Point p)
        {
            remoteSpot = p;
            try
            {
                for (var d = from; d != null; d = VisualTreeHelper.GetParent(d))
                {
                    var u = d as System.Windows.UIElement;
                    if (u != null)
                    {
                        var args = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = kind };
                        try { u.RaiseEvent(args); } catch (InvalidOperationException) { }
                        if (args.Handled) return u;
                    }
                    if (d == Stage) break;
                }
                return from as System.Windows.UIElement;
            }
            finally { remoteSpot = null; }
        }

        void WindowKey(string name)
        {
            Key key;
            if (!new[] { "Up", "Down", "Left", "Right", "Enter", "Escape", "Back", "Tab", "Space" }.Contains(name) || !Enum.TryParse(name, out key)) return;
            var source = System.Windows.PresentationSource.FromVisual(this);
            if (source == null) return;
            var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, Environment.TickCount, key) { RoutedEvent = Keyboard.KeyDownEvent };
            OnKey(this, args);
        }

        // The picture on the display, one colour for every dot.
        void PhotoForPhone()
        {
            var dots = new int[Oel.W * Oel.H];
            int sum = 17;
            for (int y = 0, i = 0; y < Oel.H; y++)
                for (int x = 0, row = y * Oel.Cell * Oel.W * Oel.Cell; x < Oel.W; x++, i++) { int c = dots[i] = oel.Pixels[row + x * Oel.Cell]; sum = unchecked(sum * 31 + c); }
            if (sum == phonePicture) return;
            phonePicture = sum;
            ThreadPool.QueueUserWorkItem(_ => {
                var picture = BitmapSource.Create(Oel.W, Oel.H, 96, 96, PixelFormats.Bgr32, null, dots, Oel.W * 4);
                picture.Freeze();
                var png = new PngBitmapEncoder { Interlace = PngInterlaceOption.Off };
                png.Frames.Add(BitmapFrame.Create(picture));
                using (var m = new MemoryStream()) { png.Save(m); remote.Show(m.ToArray()); }
            });
        }

        string PhoneState()
        {
            var t = Source_;
            var s = new Dictionary<string, object>();
            s["de"] = settings.German;
            if (DevMirror) s["dev"] = 1;
            s["source"] = radio.On ? "radio" : music.On ? "music" : "player";
            s["name"] = radio.On ? (radio.Station == null ? "" : radio.Station.Name) : t == null ? "" : t.Source;
            s["title"] = t == null ? "" : t.Title;
            s["artist"] = t == null ? "" : t.Artist;
            s["playing"] = t != null && t.Playing;
            s["at"] = t == null ? 0 : Math.Round(t.Now(), 1);
            s["length"] = t == null ? 0 : Math.Round(t.Length, 1);
            s["behind"] = t == null ? 0 : Math.Round(t.Behind);
            s["room"] = t == null ? 0 : Math.Round(t.Room);
            s["tape"] = radio.On && radio.Winds && (radio.Playing || radio.Held);
            s["volume"] = (int)Math.Round(LoudNow() * 100);
            s["favorite"] = radio.On && radio.IsFavorite(radio.Station);
            s["sleep"] = SleepLeft < 0 ? 0 : (int)Math.Ceiling(SleepLeft / 60);
            s["ringing"] = ringing;
            s["shuffle"] = t != null && t.Shuffle; s["canshuffle"] = t != null && t.CanShuffle;
            s["repeat"] = t == null ? 0 : t.Repeat; s["canrepeat"] = t != null && t.CanRepeat;
            s["songs"] = music.Count;
            s["buttons"] = radio.Buttons.Select(b => b == null ? "" : b.Name.Replace('|', ' ')).ToArray();
            s["on"] = radio.On && radio.Station != null ? Array.FindIndex(radio.Buttons, b => b != null && b.Url == radio.Station.Url) : -1;
            var song = SongNow();
            s["song"] = song != null;
            s["liked"] = song != null && Likes.Any(l => l.Is(song.Artist, song.Title));
            var cover = t == null ? null : t.Cover;
            s["cover"] = cover == null ? 0 : t.CoverId;
            if (cover == null || t.CoverId != phoneCover || remote.Cover == null) { remote.Cover = cover; phoneCover = cover == null ? -1 : t.CoverId; }
            return new JavaScriptSerializer().Serialize(s);
        }

        // On a thread of the server: stations ("r"), my own songs ("m") or the remembered ones ("l").
        string PhoneList(string kind, string words)
        {
            var rows = new List<object>();
            if (kind == "l")
                Dispatcher.Invoke(new Action(() => { foreach (var l in Likes.Take(200)) rows.Add(new { id = "", title = l.Title, sub = l.Artist, star = false }); }));
            else if (kind == "m")
                foreach (var s in music.Look(words, 200)) rows.Add(new { id = Offer(s), title = s.Title, sub = s.Artist, star = false });
            else
                foreach (var s in radio.Look(words)) rows.Add(new { id = Offer(s), title = s.Name, sub = s.Country, star = radio.IsFavorite(s) });
            return new JavaScriptSerializer { MaxJsonLength = 2000000 }.Serialize(new { rows = rows });
        }

        string Offer(object what)
        {
            lock (offerGate)
            {
                if (offers.Count > 5000) offers.Clear();
                string id = (++offerNo).ToString(CultureInfo.InvariantCulture);
                offers[id] = what;
                return id;
            }
        }

        void Obey(string command)
        {
            int space = command.IndexOf(' ');
            string what = space < 0 ? command : command.Substring(0, space), with = space < 0 ? "" : command.Substring(space + 1);
            double n;
            bool number = double.TryParse(with, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out n) && !double.IsNaN(n) && Math.Abs(n) < 1e6;
            var t = Source_;
            switch (what)
            {
                case "toggle": TogglePlay(); break;
                case "next": case "prev": Skip(what); break;
                case "mute": ToggleMute(); break;
                case "volume":
                    if (!number) break;
                    bool open = menuOpen; menuOpen = false;         // with the menu open the knob would turn pages
                    try { Turn((float)(Math.Max(0, Math.Min(100, n)) / 100 - LoudNow())); } finally { menuOpen = open; }
                    break;
                case "seek": if (number && !radio.On && t != null && t.Length > 0) Send("seekto:" + Math.Max(0, Math.Min(t.Length, n)).ToString("0.0", CultureInfo.InvariantCulture)); break;
                case "jump": if (number) Seek((int)Math.Max(-3600, Math.Min(3600, n))); break;
                case "live": if (radio.On) RadioLive(); break;
                case "source":
                    if (with == "radio") RadioOn(true);
                    else if (with == "music") { if (music.Count > 0) MusicOn(true); else Say(T("NO SONGS YET|NOCH KEINE SONGS")); }
                    else if (with == "player") { if (radio.On) { RadioOff(); media.Send("wake"); } else if (music.On) { MusicOff(); media.Send("wake"); } }
                    break;
                case "play":
                    object chosen;
                    lock (offerGate) offers.TryGetValue(with, out chosen);
                    if (chosen is Station) Tune((Station)chosen); else if (chosen is Song) PlaySong((Song)chosen);
                    break;
                case "favorite": if (radio.On && radio.Station != null) Say(radio.ToggleFavorite(radio.Station) ? T("FAVORITE ADDED|SENDER GEMERKT") : T("FAVORITE REMOVED|SENDER ENTFERNT")); break;
                case "sleep": if (number && n >= 0 && n <= 240) SetSleep((int)n); break;
                case "shuffle": ToggleShuffle(); break;
                case "repeat": NextRepeat(); break;
                case "scene": NextScene(); break;
                case "view": NextView(); break;
                case "words": ToggleLyrics(); break;
                case "like": ToggleLike(); break;
                case "button": case "store":
                    if (number && n >= 0 && n < radio.Buttons.Length) { if (what == "store") StoreButton((int)n); else TuneButton((int)n); }
                    break;
                case "eagle": settings.Scene = Scene.Films; settings.View = View.Movie; oel.Switch(); break;
                case "wdown": case "wmove": case "wup": if (DevMirror) WindowTouch(what, with); break;
                case "wkey": if (DevMirror) WindowKey(with); break;
            }
        }
    }

    public partial class Oel
    {
        const int PaperLeft = 12;

        void PhoneScreen(Frame f)
        {
            var p = f.Phone;
            if (p == null) return;
            if (p.Code == null)
            {
                ink = Silver; Center(p.Title, 14, true, 14, 0.95f);
                ink = Glow; Center(p.Line, 10, false, 38, 0.7f);
                return;
            }
            // dark on white, two dots for every field and a wide white edge, so that every camera can read it
            const int left = PaperLeft;
            paper = p.Code;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < H; x++)
                {
                    int i = y * W + left + x, cy = (y - 7) / 2, cx = (x - 7) / 2;
                    bool dark = x >= 7 && y >= 7 && cx < Qr.Size && cy < Qr.Size && p.Code[cy, cx];
                    draw[i] = dark ? 0 : 1; tint[i] = dark ? 0 : Paper; tone[i] = Silver;
                }
            ink = p.There ? Hot : Silver;
            Blit(Text(p.Title, 14, true), 84, 1, 0.98f, 84, W);
            ink = Glow;
            Blit(Text(p.Line, 10, false), 84, 18, 0.75f, 84, W);
            ink = Silver;
            Label(p.Where, 84, 34, 0.9f);
            Label(p.Keys[0], 84, 43, 0.9f);
            ink = Hot;
            Label(p.Hint, 84, 56, 0.8f);
            ink = Glow;
        }
    }
}
