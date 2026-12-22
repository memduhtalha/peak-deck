// Looking back: the history, your own charts of songs, artists and stations, and the balance (U).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace RetroDeck
{
    // What the display needs to draw one page.
    public class ReviewPicture
    {
        public class Row { public string Mark, Title, Artist, Value; public int Trend; public double Share; public bool Now; }     // Trend: 2 = new, 1 = up, -1 = down, 0 = same, 9 = none
        public string[] Tabs;
        public string Period, Empty, Hint;
        public int Page, Selected, First;
        public List<Row> Rows;
        public double Age, MarkAge;         // since the page opened, since the mark moved
        public double[] Columns;            // the balance: hours
        public string[] Under;
        public int Today;                   // the column of now, -1 = none
        public string Total, Unit, Line, Best;
    }

    partial class Deck
    {
        Diary diary;
        bool InReview() { return settings.View == View.Review; }
        int reviewPage, reviewPeriod = 1, reviewAt, reviewFirst, reviewSeen = -1;
        string reviewOf;                    // the songs of only this artist
        double reviewSince, reviewMoved, reviewMade;
        View viewBeforeReview;
        ReviewPicture review;
        List<object> reviewItems = new List<object>();
        static readonly string[] ReviewTabs = { "LOG|VERLAUF", "SONGS", "ARTISTS|KÜNSTLER", "STATIONS|SENDER", "TOTAL|BILANZ" };
        static readonly string[] Periods = { "TODAY|HEUTE", "WEEK|WOCHE", "MONTH|MONAT", "ALL|IMMER" };
        static readonly string[] PeriodNames = { "Today|Heute", "The last 7 days|Die letzten 7 Tage", "The last 30 days|Die letzten 30 Tage", "Everything|Alles" };

        // ---------- listening along ----------
        double diaryAt;

        void FollowDiary(double t)
        {
            double since = t - diaryAt;
            if (diary == null || since < 0.25) return;
            diaryAt = t;
            if (!settings.Diary) { if (diary.Now != null) diary.Close(); return; }
            var track = Source_;
            Heard what = null;
            if (track != null && track.Playing)
            {
                if (radio.On)
                {
                    var s = radio.Station;
                    if (s != null && sound.Silence < 2)
                    {
                        bool named = track.Title.Length > 0 && track.Title != s.Name && track.Artist.Length > 0 && track.Artist != s.Name;       // a lonely text is mostly a slogan
                        what = new Heard { Kind = 'R', Where = s.Name, Title = named ? track.Title : "", Artist = named ? track.Artist : "", Extra = s.Url + " " + (s.Code.Length == 0 ? "-" : s.Code) + (s.Hls ? " hls" : "") };
                    }
                }
                else if (track.Title.Length > 0) what = new Heard { Kind = music.On ? 'M' : 'P', Where = music.On ? "MY MUSIC|EIGENE MUSIK" : track.Source, Title = track.Title, Artist = track.Artist };
            }
            diary.Follow(what, since, track == null ? 0 : track.Now(), track == null ? 0 : track.Length, radio.On ? radio.Behind : 0);
        }

        // A little praise for a song you keep coming back to.
        void SongCounted(Heard h)
        {
            if (!diary.Ready || settings.Stream || radio.On || menuOpen || resting) return;
            int n = diary.Plays(h);
            if (n == 10 || n == 25 || n == 50 || n % 100 == 0 && n > 0) Notice(T("PLAY NUMBER |ZUM ") + n + T("|. MAL"));
        }

        // ---------- the page ----------
        void ToggleReview(int page)
        {
            if (InReview() && (page < 0 || page == reviewPage)) { LeaveReview(); return; }
            if (!InReview())
            {
                CloseList();
                NotePage();
                settings.View = View.Review;
                reviewOf = null;
                oel.Wipe();
            }
            if (page >= 0) reviewPage = page;
            TurnReview(0);
        }

        // The pages that go back to what was shown before them: look back, words, phone, weather, help, world trip.
        bool OnPage { get { return settings.View >= View.Review; } }
        void NotePage() { if (!OnPage) viewBeforeReview = InEq() || InAlarm() ? View.Info : settings.View; }
        void LeaveReview() { if (!OnPage) return; settings.View = viewBeforeReview; oel.Wipe(); }

        void TurnReview(int step)
        {
            if (step != 0) reviewOf = null;
            reviewPage = (reviewPage + step + ReviewTabs.Length) % ReviewTabs.Length;
            reviewAt = reviewFirst = 0;
            reviewSince = reviewMoved = clock.Elapsed.TotalSeconds;
            reviewSeen = -1;
            Hurry();
        }

        void NextPeriod() { reviewPeriod = (reviewPeriod + 1) % Periods.Length; string of = reviewOf; TurnReview(0); reviewOf = of; }

        void MarkReview(int to)
        {
            int at = Math.Max(0, Math.Min(reviewItems.Count - 1, to));
            if (at == reviewAt) return;
            reviewAt = at;
            if (reviewAt < reviewFirst) reviewFirst = reviewAt;
            if (reviewAt > reviewFirst + 3) reviewFirst = reviewAt - 3;
            reviewMoved = clock.Elapsed.TotalSeconds;
            Hurry();
        }

        static string Lasted(double seconds)
        {
            if (seconds < 3600) return Math.Max(1, (int)Math.Round(seconds / 60)) + " MIN";
            double h = seconds / 3600;
            return h.ToString(h < 10 ? "0.0" : "0", Lang.Culture) + T(" H| STD");
        }

        static string Moment(DateTime when)
        {
            if (when.Date == DateTime.Today) return when.ToString("HH':'mm");
            if (when.Date > DateTime.Today.AddDays(-7)) return when.ToString("ddd", Lang.Culture).TrimEnd('.').ToUpperInvariant().Substring(0, 2) + " " + when.ToString("HH':'mm");
            return when.ToString(Lang.German ? "dd.MM." : "MM/dd", CultureInfo.InvariantCulture);
        }

        // Made again when something changed, and every few seconds for the running song.
        void MakeReview(double t)
        {
            if (review != null && reviewSeen == diary.Changes && t - reviewMade < 5) return;
            reviewSeen = diary.Changes;
            reviewMade = t;
            var p = new ReviewPicture { Tabs = ReviewTabs.Select(T).ToArray(), Rows = new List<ReviewPicture.Row>(), Today = -1 };
            reviewItems = new List<object>();
            p.Empty = !settings.Diary ? T("The history is switched off|Der Verlauf ist ausgeschaltet") : !diary.Ready ? T("Loading ...|Lade ...") : T("Nothing heard yet|Noch nichts gehört");
            p.Hint = !settings.Diary ? T("Menu, Music, Look back|Menü, Musik, Rückblick") : reviewPage == 3 ? T("The time with each station and app counts|Hier zählt die Zeit je Sender und App") : T("A song counts from 30 seconds on|Ein Song zählt ab 30 Sekunden");
            if (reviewPage == 0)
            {
                var now = diary.Now;
                foreach (var h in diary.Log(300))
                {
                    reviewItems.Add(h);
                    bool runs = now != null && h.When == now.When && h.Where == now.Where && h.Title == now.Title;
                    p.Rows.Add(new ReviewPicture.Row { Mark = runs ? T("NOW|JETZT") : Moment(h.When), Title = h.Title.Length > 0 ? h.Title : T(h.Where), Artist = h.Title.Length > 0 ? h.Artist : "", Value = h.Title.Length > 0 ? (h.Kind == 'R' ? Radio.Short(h.Where) : "") : Lasted(h.Seconds), Trend = 9, Now = runs });
                }
            }
            else if (reviewPage < 4)
            {
                var list = diary.Chart(reviewPage - 1, reviewPeriod, reviewPage == 1 ? reviewOf : null, 100);
                double best = list.Count == 0 ? 1 : list.Max(r => reviewPage == 3 ? r.Seconds : r.Plays);
                for (int i = 0; i < list.Count; i++)
                {
                    var r = list[i];
                    reviewItems.Add(r);
                    p.Rows.Add(new ReviewPicture.Row { Mark = (i + 1).ToString(), Title = T(r.Title), Artist = r.Artist, Value = reviewPage == 3 ? Lasted(r.Seconds) : r.Plays + "X", Share = (reviewPage == 3 ? r.Seconds : r.Plays) / best,
                        Trend = r.Before < 0 ? 9 : r.Before == 0 ? 2 : r.Before > i + 1 ? 1 : r.Before < i + 1 ? -1 : 0 });
                }
            }
            else Balance(p);
            if (reviewAt >= reviewItems.Count) { reviewAt = Math.Max(0, reviewItems.Count - 1); reviewFirst = Math.Max(0, reviewAt - 3); }
            review = p;
        }

        void Balance(ReviewPicture p)
        {
            var list = diary.Since(reviewPeriod);
            double total = list.Sum(h => h.Seconds);
            var today = DateTime.Today;
            int n = reviewPeriod == 0 ? 24 : reviewPeriod == 1 ? 7 : reviewPeriod == 2 ? 30 : 12;
            p.Columns = new double[n];
            p.Under = new string[n];
            var month = new DateTime(today.Year, today.Month, 1).AddMonths(-11);
            foreach (var h in list)
            {
                int i = reviewPeriod == 0 ? h.When.Hour : reviewPeriod == 3 ? (h.When.Year - month.Year) * 12 + h.When.Month - month.Month : (h.When.Date - Diary.From(reviewPeriod)).Days;
                if (i >= 0 && i < n) p.Columns[i] += h.Seconds / 3600;
            }
            for (int i = 0; i < n; i++)
                p.Under[i] = reviewPeriod == 0 ? (i % 6 == 0 ? i.ToString() : null) : reviewPeriod == 1 ? today.AddDays(i - 6).ToString("ddd", Lang.Culture).Substring(0, 1).ToUpperInvariant()
                    : reviewPeriod == 2 ? ((29 - i) % 7 == 0 ? today.AddDays(i - 29).Day.ToString() : null) : month.AddMonths(i).ToString("MMM", Lang.Culture).Substring(0, 1).ToUpperInvariant();
            p.Today = reviewPeriod == 0 ? DateTime.Now.Hour : n - 1;
            p.Total = ((int)(total / 3600)).ToString() + ":" + ((int)(total / 60) % 60).ToString("00");
            p.Unit = T("HOURS|STUNDEN");
            var songs = list.Where(h => h.Counts).ToList();
            p.Line = songs.Count + T(songs.Count == 1 ? " SONG" : " SONGS");
            var star = diary.Chart(1, reviewPeriod, null, 1); var place = diary.Chart(2, reviewPeriod, null, 1);
            var top = reviewPeriod == 1 ? diary.Chart(0, reviewPeriod, null, 1) : null;
            bool other = (int)(clock.Elapsed.TotalSeconds / 5) % 2 == 1;            // the week names both in turn
            if (top != null && top.Count > 0 && place.Count > 0) p.Best = other ? "TOP " + T("STATION|SENDER") + ": " + T(place[0].Title) : "TOP SONG: " + top[0].Title;
            else p.Best = star.Count > 0 ? T("MOST OFTEN: |AM MEISTEN: ") + star[0].Title : place.Count > 0 ? T("MOST OFTEN: |AM MEISTEN: ") + T(place[0].Title) : "";
            if (total < 30) p.Columns = null;
        }

        ReviewPicture ReviewNow(double t)
        {
            if (!InReview() || diary == null) return null;
            MakeReview(t);
            review.Page = reviewPage; review.Period = reviewPage == 0 ? null : T(Periods[reviewPeriod]);
            review.Selected = reviewAt; review.First = reviewFirst;
            review.Age = t - reviewSince; review.MarkAge = t - reviewMoved;
            return review;
        }

        // ---------- again, please ----------
        void PlayReview()
        {
            if (reviewAt >= reviewItems.Count) return;
            var ranked = reviewItems[reviewAt] as Ranked;
            if (ranked != null && reviewPage == 2) { reviewPage = 1; TurnReview(0); reviewOf = ranked.Title; return; }       // the songs of this artist
            var h = ranked != null ? ranked.Last : (Heard)reviewItems[reviewAt];
            if (h.Kind == 'R' && (h.Title.Length == 0 || reviewPage == 3)) { TuneAgain(h); return; }
            if (h.Title.Length == 0 || reviewPage == 3) { Say(T("ONLY A LIST|NUR ZUM ANSEHEN")); return; }
            // it was on the radio a moment ago: back to it
            if (h.Kind == 'R' && radio.On && radio.Station != null && radio.Station.Name == h.Where && h.Air != DateTime.MinValue)
            {
                double back = (DateTime.Now - h.Air).TotalSeconds - radio.Behind + 3;
                if (back > 0 && back < radio.Track().Room) { LeaveReview(); JumpRadio(-back); return; }
            }
            var song = music.SongLike(h.Title, h.Artist);
            if (song != null) { LeaveReview(); PlaySong(song); return; }
            if (h.Kind == 'M') { Say(T("NOT IN THE LIST ANY MORE|NICHT MEHR IN DER LISTE")); return; }
            OpenInPlayer(h);
        }

        void TuneAgain(Heard h)
        {
            var parts = h.Extra.Split(' ');
            if (parts[0].Length == 0 || !Radio.IsWeb(parts[0])) { Say(T("ADDRESS UNKNOWN|ADRESSE UNBEKANNT")); return; }
            var s = radio.Favorites.FirstOrDefault(f => f.Url == parts[0]) ?? new Station { Name = h.Where, Url = parts[0], Code = parts.Length > 1 && parts[1] != "-" ? parts[1] : "", Hls = parts.Contains("hls") };
            LeaveReview();
            Tune(s);
        }

        // The search of the music app the song came from; for the radio the one used last.
        void OpenInPlayer(Heard h)
        {
            var now = media.Current;
            bool apple = h.Where == "APPLE MUSIC" || h.Where != "SPOTIFY" && now != null && PlayerVolume.IsApple(now.AppId);
            if (!Opens(apple ? "music" : "spotify") && Opens(apple ? "spotify" : "music")) apple = !apple;       // only the other one is here
            SearchApp(apple, h.Title + " " + h.Artist);
        }

        static readonly string[] FindNames = { "The app that plays (else what is there)|Die App, die gerade spielt (sonst was da ist)", "Apple Music", "Spotify", "YouTube", "YouTube Music" };

        // F5: the song that plays now, in the search of the service chosen in the menu.
        void FindSong()
        {
            var track = Source_;
            if (track == null) { Say(T("NO MUSIC|KEINE MUSIK")); return; }
            string title = track.Title.Trim(), artist = track.Artist.Trim();
            if (radio.On)
            {
                string own = radio.Station == null ? "" : radio.Station.Name;
                if (title == own || artist == own || artist.Length == 0) title = "";        // a lonely text is mostly a slogan
            }
            if (title.Length == 0) { Say(T("NO SONG NAME|KEIN SONGNAME")); return; }
            // a web radio in another program: "Artist - Song" by "Some FM"
            if (title.Contains(" - ") && System.Text.RegularExpressions.Regex.IsMatch(artist, @"\b(FM|Radio|Radyo)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) artist = "";
            if (settings.FindIn >= 0) { SearchWith(settings.FindIn, title + " " + artist); return; }
            // the first time: where to search, from now on (the menu can change it later)
            string words = title + " " + artist;
            var menu = new System.Windows.Controls.ContextMenu { PlacementTarget = this, Placement = System.Windows.Controls.Primitives.PlacementMode.Center };
            MenuStyle.Apply(menu);
            menu.Items.Add(new System.Windows.Controls.MenuItem { Header = T("Where should F5 search? (later: menu, Music, This song)|Wo soll F5 suchen? (später änderbar: Menü, Musik, Dieser Song)"), IsEnabled = false });
            menu.Items.Add(new System.Windows.Controls.Separator());
            for (int i = 0; i < FindNames.Length; i++)
            {
                int n = i;
                menu.Items.Add(Item(FindNames[i], false, () => { settings.FindIn = n; settings.Save(); SearchWith(n, words); }));
            }
            menu.IsOpen = true;
        }

        void SearchWith(int where, string words)
        {
            if (where == 0)
            {
                // the app the song comes from; for the radio and my music an app that is here, else YouTube
                var now = media.Current;
                bool fromApp = !Own && now != null;
                if (fromApp && PlayerVolume.IsApple(now.AppId)) where = 1;
                else if (fromApp && now.AppId.IndexOf("Spotify", StringComparison.OrdinalIgnoreCase) >= 0) where = 2;
                else where = Opens("spotify") ? 2 : Opens("music") ? 1 : 3;
            }
            if (where == 1 || where == 2 && Opens("spotify")) { SearchApp(where == 1, words); return; }
            string page = where == 2 ? "https://open.spotify.com/search/" : where == 3 ? "https://www.youtube.com/results?search_query=" : "https://music.youtube.com/search?q=";
            try { Launch(page + Uri.EscapeDataString(words.Trim())); Say(where == 2 ? "SPOTIFY" : where == 3 ? "YOUTUBE" : "YOUTUBE MUSIC"); }
            catch (System.ComponentModel.Win32Exception) { Say(T("NO BROWSER FOUND|KEIN BROWSER GEFUNDEN")); }
        }

        public static Action<string> Launch = address => System.Diagnostics.Process.Start(address);

        void SearchApp(bool apple, string words)
        {
            string plain = words.Trim();
            words = Uri.EscapeDataString(plain);
            string missing = apple ? T("APPLE MUSIC IS MISSING|APPLE MUSIC FEHLT") : T("NO MUSIC APP FOUND|KEINE MUSIK-APP GEFUNDEN");
            if (!Opens(apple ? "music" : "spotify")) { Say(missing); return; }          // Windows would ask what to do
            if (apple) { Say("APPLE MUSIC"); library.ShowInApple(plain, () => Tell(T("APPLE MUSIC DOES NOT ANSWER|APPLE MUSIC ANTWORTET NICHT"))); return; }
            try { Launch("spotify:search:" + words); Say("SPOTIFY"); }
            catch (System.ComponentModel.Win32Exception) { Say(missing); }
        }

        [System.Runtime.InteropServices.DllImport("shlwapi.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern int AssocQueryString(int flags, int what, string scheme, string verb, System.Text.StringBuilder text, ref int length);

        // Is there an app for addresses of this kind?
        static bool Opens(string scheme)
        {
            int length = 512;
            return AssocQueryString(0x1000, 4, scheme, null, new System.Text.StringBuilder(length), ref length) == 0;      // only a protocol, the name of the app
        }

        bool ReviewKey(KeyEventArgs e)
        {
            if (!InReview() || Keyboard.Modifiers != ModifierKeys.None) return false;
            if (e.Key == Key.Left) TurnReview(-1);
            else if (e.Key == Key.Right) TurnReview(1);
            else if (e.Key == Key.Up) MarkReview(reviewAt - 1);
            else if (e.Key == Key.Down) MarkReview(reviewAt + 1);
            else if (e.Key == Key.PageUp) MarkReview(reviewAt - 4);
            else if (e.Key == Key.PageDown) MarkReview(reviewAt + 4);
            else if (e.Key == Key.End) MarkReview(reviewItems.Count - 1);
            else if (e.Key == Key.Tab) { if (reviewPage > 0) NextPeriod(); else TurnReview(1); }
            else if (e.Key == Key.Enter) { if (!e.IsRepeat) { if (reviewPage == 4) NextPeriod(); else PlayReview(); } }
            else if (e.Key == Key.Back && reviewOf != null || e.Key == Key.Escape && reviewOf != null) { reviewOf = null; reviewPage = 2; TurnReview(0); }
            else if (e.Key == Key.Escape || e.Key == Key.Back) LeaveReview();
            else return false;
            return true;
        }

        void ReviewMouse(double x, double y)
        {
            if (y < Oel.ListTop)
            {
                int tab = oel.ReviewTab(x);
                if (tab == ReviewTabs.Length) NextPeriod();
                else if (tab >= 0 && tab != reviewPage) TurnReview(tab - reviewPage);
                return;
            }
            if (reviewPage == 4) { NextPeriod(); return; }
            int row = (int)((y - Oel.ListTop) / Oel.ListRow);
            if (row > 3 || reviewFirst + row >= reviewItems.Count) return;
            bool same = reviewFirst + row == reviewAt;
            MarkReview(reviewFirst + row);
            if (same) PlayReview();                 // the first click marks, the second one plays
        }

        MenuItem ReviewMenu()
        {
            var menu = Item("Look back|Rückblick", false, null);
            string[] names = { "What I heard (U)|Was ich gehört habe (U)", "My song charts|Meine Song-Charts", "My artists|Meine Künstler", "My stations|Meine Sender", "My balance|Meine Bilanz" };
            for (int i = 0; i < names.Length; i++) { int n = i; menu.Items.Add(Item(names[i], InReview() && reviewPage == i, () => { if (!InReview() || reviewPage != n) ToggleReview(n); })); }
            var span = Item("Period of the charts|Zeitraum der Charts", false, null);
            for (int i = 0; i < PeriodNames.Length; i++) { int n = i; span.Items.Add(Pick(PeriodNames[i], reviewPeriod == i, () => { reviewPeriod = n; reviewSeen = -1; })); }
            menu.Items.Add(span);
            menu.Items.Add(new Separator());
            menu.Items.Add(Flip("Keep a history (only on this PC)|Verlauf führen (nur auf diesem PC)", settings.Diary, () => { settings.Diary = !settings.Diary; reviewSeen = -1; settings.Save(); }));
            var clear = Item("Delete the history|Verlauf löschen", false, null);
            clear.Items.Add(Item("No, keep it|Nein, behalten", false, () => { }));
            clear.Items.Add(Item("Yes, delete everything|Ja, alles löschen", false, () => { diary.Clear(); Notice(T("HISTORY DELETED|VERLAUF GELÖSCHT")); }));
            menu.Items.Add(clear);
            return menu;
        }
    }

    public partial class Oel
    {
        readonly int[] tabFrom = new int[6], tabTo = new int[6];

        // Which word of the head line is there: 0 to 4, 5 = the period, -1 = none.
        public int ReviewTab(double x) { for (int i = 0; i < 6; i++) if (x >= tabFrom[i] - 3 && x <= tabTo[i] + 3) return i; return -1; }

        void ReviewScreen(Frame f)
        {
            var p = f.Review;
            if (p == null) return;
            int at = 3, all = p.Tabs.Sum(s => Pixel(s).W), wide = p.Period == null ? 0 : Pixel(p.Period).W;
            int gap = Math.Min(10, (W - 6 - all - wide) / 5);
            for (int i = 0; i < p.Tabs.Length; i++)
            {
                var word = Pixel(p.Tabs[i]);
                tabFrom[i] = at; tabTo[i] = at + word.W;
                if (i == p.Page) { ink = Silver; Pill(at - 3, 0, word.W + 6, 9, 3, 0.9f); Cut(word, at, 1, 0, W); }
                else { ink = Glow; Blit(word, at, 1, 0.5f, 0, W); }
                at += word.W + gap;
            }
            tabFrom[5] = p.Period == null ? 999 : W - 2 - wide; tabTo[5] = W;
            if (p.Period != null) { ink = Hot; LabelRight(p.Period, W - 2, 1, 0.95f); }
            ink = Glow;
            Rect(0, 10, W, 1, 0.4f);
            if (p.Page == 4 && p.Columns != null) { BalancePage(f, p); return; }
            if (p.Rows.Count == 0)
            {
                ink = Silver; Center(p.Empty, 12, true, 20, 0.95f);
                ink = Glow; Center(p.Hint, 10, false, 40, 0.65f);
                return;
            }
            bool more = p.Rows.Count > 4;
            int right = more ? W - 6 : W, left = p.Page == 0 ? 54 : 32;
            for (int row = 0; row < 4; row++)
            {
                int i = p.First + row;
                if (i >= p.Rows.Count) break;
                var r = p.Rows[i];
                double come = Ease((p.Age - row * 0.05) / 0.3);         // the lines come in one after the other
                int y = ListTop + row * ListRow, slide = (int)((1 - come) * 50);
                var value = Pixel((r.Value ?? "").ToUpperInvariant());
                int limit = 70; string cut = r.Value ?? "";
                while (value.W > limit && cut.Length > 3) { cut = cut.Substring(0, cut.Length - 1).Trim(); value = Pixel(cut.ToUpperInvariant()); }
                int end = right - 5 - (cut.Length > 0 ? value.W + 6 : 0);
                string title = Plain(r.Title), artist = Plain(r.Artist ?? "");
                if (title.Length == 0) title = "...";
                if (i == p.Selected)
                {
                    ink = Silver;
                    for (int j = 0; j < ListRow; j++) { int s = Inset(j, ListRow, 5); Rect(s, y + j, right - 2 * s, 1, j < 6 ? 0.95f - j * 0.055f : 0.48f + (j - 6) * 0.05f); }
                    Cut(Pixel(r.Mark), 5, y + 3, 0, left - 2);
                    Trend(r.Trend, 22, y + 6, true);
                    var text = Text(artist.Length > 0 ? title + "  -  " + artist : title, 10, true);
                    int width = end - left, loop = text.W + 40, offset = text.W <= width ? 0 : (int)(Math.Max(0, p.MarkAge - 1.2) * 30) % loop;
                    Cut(text, left - offset, y - 1, left, left + width);
                    if (offset > 0) Cut(text, left - offset + loop, y - 1, left, left + width);
                    Cut(value, right - 5 - value.W, y + 3, 0, W);
                    continue;
                }
                if (r.Share > 0)
                {
                    int reach = (int)((right - left + 4) * r.Share * Ease((p.Age - 0.1 - row * 0.07) / 0.6));
                    ink = Glow; Rect(left - 4, y + 11, right - left + 4, 1, 0.07f); Rect(left - 4, y + 11, reach, 1, 0.55f);
                }
                ink = r.Now ? Hot : i == 0 && p.Page > 0 ? Hot : Glow;
                Label(r.Mark, 5, y + 3, (float)((r.Now || i == 0 && p.Page > 0 ? 1 : 0.55) * come));
                Trend(r.Trend, 22, y + 6, false);
                ink = Silver;
                var name = Text(title, 10, false);
                Blit(name, left + slide, y - 1, (float)(0.8 * come), left, end);
                ink = Glow;
                if (artist.Length > 0) Blit(Text(artist, 10, false), left + slide + name.W + 8, y - 1, (float)(0.75 * come), left, end);
                Blit(value, right - 5 - value.W, y + 3, (float)(0.75 * come), 0, W);
            }
            if (more)
            {
                int track = H - ListTop, size = Math.Max(6, track * 4 / p.Rows.Count), place = (track - size) * p.First / Math.Max(1, p.Rows.Count - 4);
                ink = Glow; Rect(W - 2, ListTop, 1, track, 0.16f);
                ink = Silver; Pill(W - 3, ListTop + Math.Min(track - size, place), 3, size, 1, 0.85f);
            }
            ink = Glow;
        }

        // Up, down, the same place, new.
        void Trend(int way, int x, int cy, bool dark)
        {
            if (way == 9) return;
            byte own = ink;
            float v = dark ? 0f : 0.9f;
            ink = way == 1 ? Silver : way == 2 ? Hot : Glow;
            if (way == 1) for (int j = 0; j < 3; j++) Rect(x + 2 - j, cy - 1 + j, 1 + 2 * j, 1, v);
            else if (way == -1) for (int j = 0; j < 3; j++) Rect(x + 2 - j, cy + 1 - j, 1 + 2 * j, 1, dark ? 0f : 0.6f);
            else if (way == 0) Rect(x + 1, cy, 3, 1, dark ? 0f : 0.45f);
            else { Rect(x + 2, cy - 2, 1, 5, v); Rect(x, cy, 5, 1, v); Set(x + 1, cy - 1, v); Set(x + 3, cy - 1, v); Set(x + 1, cy + 1, v); Set(x + 3, cy + 1, v); }
            ink = own;
        }

        void BalancePage(Frame f, ReviewPicture p)
        {
            var big = Text(p.Total, 24, true);
            Chrome(big, 5, 10, 1, p.Age * 200 - 60, 0, 110);
            ink = Glow;
            Label(p.Unit + "  " + p.Line, 5, 41, 0.8f);
            ink = Silver;
            string best = Plain(p.Best).ToUpperInvariant();
            var m = Pixel(best);
            int room = 246, loop = m.W + 40, offset = m.W <= room ? 0 : (int)(Math.Max(0, p.Age - 2) * 26) % loop;
            Blit(m, 5 - offset, 55, 0.9f, 5, 5 + room);
            if (offset > 0) Blit(m, 5 - offset + loop, 55, 0.9f, 5, 5 + room);
            int n = p.Columns.Length, from = 122, width = 130, step = width / n, thick = Math.Max(2, step - (n > 12 ? 1 : 3));
            from += (width - step * n) / 2;
            double top = Math.Max(0.02, p.Columns.Max());
            ink = Glow; Rect(from - 2, 43, step * n + 3, 1, 0.3f);
            for (int i = 0; i < n; i++)
            {
                int tall = p.Columns[i] <= 0 ? 0 : Math.Max(1, (int)Math.Round(28 * p.Columns[i] / top * Ease((p.Age - 0.1 - i * 0.5 / n) / 0.5)));
                int x = from + i * step;
                ink = i == p.Today ? Hot : Glow;
                for (int j = 0; j < tall; j++) Rect(x, 42 - j, thick, 1, 0.45f + 0.5f * j / 28);
                if (tall > 0) { ink = Silver; Rect(x, 42 - tall, thick, 1, 0.95f); }
                if (p.Under[i] == null) continue;
                var u = Pixel(p.Under[i]);
                ink = i == p.Today ? Hot : Glow;
                Blit(u, x + (thick - u.W) / 2, 46, 0.6f, 0, W);
            }
            ink = Glow;
        }
    }
}
