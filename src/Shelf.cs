// What one keeps: six station keys below the display like on a real car radio, and a heart that
// remembers the song that plays. The remembered songs are in liked.txt beside the program.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace RetroDeck
{
    partial class Deck
    {
        class Liked
        {
            public string When = "", Artist = "", Title = "", Where = "";
            public string Line() { return string.Join("\t", new[] { When, Artist, Title, Where }); }
            public bool Is(string artist, string title) { return Diary.Same(Artist) == Diary.Same(artist) && Diary.Same(Title) == Diary.Same(title); }
        }

        List<Liked> liked;
        Canvas keep;                            // the six keys and the heart
        readonly Rectangle[] stationKeys = new Rectangle[6];
        readonly TextBlock[] stationDigits = new TextBlock[6];
        Rectangle heartKey;
        TextBlock heartSign;

        string LikedFile { get { return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "liked.txt"); } }

        List<Liked> Likes
        {
            get
            {
                if (liked != null) return liked;
                liked = new List<Liked>();
                try
                {
                    if (!demo && File.Exists(LikedFile))
                        foreach (var p in File.ReadAllLines(LikedFile, Encoding.UTF8).Select(l => l.Split('\t')))
                            if (p.Length >= 4 && p[2].Length > 0) liked.Add(new Liked { When = p[0], Artist = p[1], Title = p[2], Where = p[3] });
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                return liked;
            }
        }

        void SaveLikes()
        {
            if (demo) return;
            try { Safe.Write(LikedFile, Likes.Select(l => l.Line()).ToList()); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        // The song that plays, or null: news, a slogan or only the name of the station is none.
        Liked SongNow()
        {
            var t = Source_;
            if (t == null || string.IsNullOrEmpty(t.Title)) return null;
            Func<string, string> clean = s => (s ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
            string where = music.On ? "MY MUSIC|EIGENE MUSIK" : t.Source;
            if (radio.On)
            {
                var s = radio.Station;
                if (s == null || t.Title == s.Name || string.IsNullOrEmpty(t.Artist) || t.Artist == s.Name) return null;
                where = s.Name;
            }
            return new Liked { Artist = clean(t.Artist), Title = clean(t.Title), Where = clean(where) };
        }

        void ToggleLike()
        {
            var now = SongNow();
            if (now == null) { Say(T("NO SONG TO KEEP|KEIN SONG ZUM MERKEN")); return; }
            if (Likes.RemoveAll(l => l.Is(now.Artist, now.Title)) > 0) Say(T("SONG FORGOTTEN|SONG ENTFERNT"));
            else
            {
                now.When = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                Likes.Insert(0, now);
                Say(T("SONG KEPT|SONG GEMERKT"));
            }
            SaveLikes();
        }

        // Only now does anything leave the PC: artist and title, to the page that was picked.
        static void SearchOn(string page, Liked song)
        {
            try { Process.Start(page + Uri.EscapeDataString((song.Artist + " " + song.Title).Trim())); }
            catch (System.ComponentModel.Win32Exception) { }
        }

        MenuItem LikedMenu()
        {
            var menu = Item(T("Remembered songs|Gemerkte Songs") + "  " + Likes.Count, false, null);
            var now = SongNow();
            menu.Items.Add(Flip("Remember this song|Diesen Song merken", now != null && Likes.Any(l => l.Is(now.Artist, now.Title)), ToggleLike));
            if (Likes.Count > 0) menu.Items.Add(new Separator());
            foreach (var one in Likes.Take(40))
            {
                var song = one;
                string name = (song.Artist.Length > 0 ? song.Artist + " - " : "") + song.Title;
                var item = Item(name.Replace('|', ' ').Replace("_", "__"), false, null);
                item.Items.Add(Item("Open in Apple Music|In Apple Music öffnen", false, () => SearchOn("https://music.apple.com/search?term=", song)));
                item.Items.Add(Item("Open in Spotify|In Spotify öffnen", false, () => SearchOn("https://open.spotify.com/search/", song)));
                item.Items.Add(Item("Search on YouTube|Auf YouTube suchen", false, () => SearchOn("https://www.youtube.com/results?search_query=", song)));
                item.Items.Add(Item("Remove from the list|Aus der Liste entfernen", false, () => { Likes.Remove(song); SaveLikes(); Say(T("SONG FORGOTTEN|SONG ENTFERNT")); }));
                menu.Items.Add(item);
            }
            return menu;
        }

        // ---------- the six station keys ----------
        void TuneButton(int n)
        {
            var station = radio.Buttons[n];
            if (station == null) { Say(T("KEY |TASTE ") + (n + 1) + T(" IS FREE| IST FREI")); return; }
            if (!radio.On) RadioOn(false);
            radio.Remember(true);
            Tune(station);
        }

        void StoreButton(int n)
        {
            if (!radio.On || radio.Station == null) { Say(T("ONLY FOR RADIO|NUR BEIM RADIO")); return; }
            radio.Buttons[n] = radio.Station;
            radio.Save();
            Say(T("SAVED ON KEY |AUF TASTE ") + (n + 1) + T("| GESPEICHERT"));
        }

        MenuItem ButtonMenu()
        {
            var menu = Item("Station keys 1-6|Sendertasten 1-6", false, null);
            var put = Item("Put this station on ...|Diesen Sender legen auf ...", false, null);
            for (int i = 0; i < radio.Buttons.Length; i++)
            {
                int n = i;
                var s = radio.Buttons[i];
                string name = s == null ? T("free|frei") : s.Name.Replace('|', ' ').Replace("_", "__");
                menu.Items.Add(Item((n + 1) + "   " + name, radio.On && s != null && radio.Station != null && radio.Station.Url == s.Url, () => TuneButton(n)));
                put.Items.Add(Item(T("Key |Taste ") + (n + 1) + "   (" + name + ")", false, () => StoreButton(n)));
            }
            menu.Items.Add(new Separator());
            menu.Items.Add(put);
            return menu;
        }

        // ---------- below the display ----------
        Rectangle SmallKey(double x, double width, out TextBlock sign, Action click, Action hold)
        {
            var face = new Rectangle { Width = width, Height = 20, RadiusX = 6, RadiusY = 6, Fill = Solid(BackColor), Stroke = Solid("#70FFFFFF"), StrokeThickness = 1, Cursor = Cursors.Hand };
            var text = new TextBlock { FontSize = 12, Foreground = Solid("#E8EDF4"), FontFamily = new FontFamily("Bahnschrift, Segoe UI Symbol"), Width = width, TextAlignment = TextAlignment.Center, IsHitTestVisible = false };
            Canvas.SetLeft(face, x); Canvas.SetLeft(text, x); Canvas.SetTop(text, 2.5);
            keep.Children.Add(face); keep.Children.Add(text);
            bool down = false;
            DispatcherTimer wait = null;
            if (hold != null)
            {
                wait = new DispatcherTimer { Interval = TimeSpan.FromSeconds(0.8) };
                wait.Tick += (s, e) => { wait.Stop(); if (!down) return; down = false; hold(); };
            }
            face.MouseLeftButtonDown += (s, e) => { e.Handled = true; down = true; Clicks.Down(); if (wait != null) wait.Start(); };
            face.MouseLeftButtonUp += (s, e) => { e.Handled = true; if (wait != null) wait.Stop(); if (!down) return; down = false; Clicks.Up(); click(); };
            face.MouseLeave += (s, e) => { if (wait != null) wait.Stop(); down = false; };
            sign = text;
            return face;
        }

        void BuildShelf()
        {
            keep = new Canvas();
            for (int i = 0; i < stationKeys.Length; i++)
            {
                int n = i;
                TextBlock digit;
                stationKeys[i] = SmallKey(102 + i * 34, 30, out digit, () => TuneButton(n), () => StoreButton(n));
                digit.Text = (i + 1).ToString();
                stationDigits[i] = digit;
                Tip(stationKeys[i], "Station key. Hold = put this station here|Sendertaste. Halten = diesen Sender hier speichern");
            }
            heartKey = SmallKey(470, 34, out heartSign, ToggleLike, null);
            Tip(heartKey, "Remember this song|Diesen Song merken");
        }

        double shelfAt;

        // Called with every picture, like the key that leads back; looking a few times a second is enough.
        void FollowShelf()
        {
            double t = clock.Elapsed.TotalSeconds;
            if (keep != null && t - shelfAt < 0.2) return;
            shelfAt = t;
            if (keep == null) BuildShelf();
            if (keep.Parent != deck) { Canvas.SetLeft(keep, 314); Canvas.SetTop(keep, 80.5 + ScreenH); deck.Children.Add(keep); }
            bool room = !settings.Mini && !ringing && closingAt < 0;             // the mini radio has no room for them
            var keys = room && radio.On ? Visibility.Visible : Visibility.Hidden;
            for (int i = 0; i < stationKeys.Length; i++)
            {
                var s = radio.Buttons[i];
                stationKeys[i].Visibility = stationDigits[i].Visibility = keys;
                bool here = s != null && radio.Station != null && radio.Station.Url == s.Url;
                var fill = here ? Solid("#66FF5A4E") : Solid(BackColor);
                if (!Equals(stationKeys[i].Tag, here)) { stationKeys[i].Tag = here; stationKeys[i].Fill = fill; }
                double seen = s == null ? 0.45 : 1;
                if (stationDigits[i].Opacity != seen) stationDigits[i].Opacity = seen;
            }
            var song = room ? SongNow() : null;
            var heart = song != null ? Visibility.Visible : Visibility.Hidden;
            heartKey.Visibility = heartSign.Visibility = heart;
            if (song == null) return;
            bool kept = Likes.Any(l => l.Is(song.Artist, song.Title));
            string sign = kept ? "♥" : "♡";
            if (heartSign.Text != sign) { heartSign.Text = sign; heartSign.Foreground = Solid(kept ? "#FFFF5A4E" : "#FFE8EDF4"); }
        }
    }
}
