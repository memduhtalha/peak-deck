// The weather (F4): keys, mouse, menu and the word before it rains.
using System;
using System.Collections.Generic;
using System.Windows.Controls;
using System.Windows.Input;

namespace RetroDeck
{
    public class WeatherPicture
    {
        public Report Report;
        public string Town, Big, Small;
        public int Page, RainIn = -1;
        public bool Waiting, Hidden;            // streamer view: no town, no sunrise
        public string Typed;                    // not null = the town is being typed
        public List<Town> Found;
        public int Chosen, First;
    }

    partial class Deck
    {
        readonly Weather weather = new Weather();
        Town town;
        int weatherPage, townAt, townFirst;
        string townText;                        // not null = typing
        bool townPicking;
        double weatherAt = -100, rainTold = -100000;

        bool InWeather() { return settings.View == View.Weather; }
        bool TownBusy { get { return InWeather() && (townText != null || townPicking); } }

        void ToggleWeather()
        {
            if (InWeather()) { LeaveReview(); return; }
            CloseList();
            NotePage();
            settings.View = View.Weather;
            weatherPage = 0; townPicking = false;
            townText = town == null ? "" : null;
            oel.Wipe();
        }

        void ChangeTown() { if (!InWeather()) ToggleWeather(); townText = ""; townPicking = false; }

        void LoadWeather() { town = Town.Parse(settings.Town); weather.Go(town); weatherAt = -100; }

        void FollowWeather(double t)
        {
            if (t - weatherAt < 1) return;
            weatherAt = t;
            if (!InWeather()) { townText = null; townPicking = false; }
            weather.Follow();
            var r = weather.Now;
            if (r == null || !settings.RainAlert || settings.Stream || InWeather() || ringing || t - rainTold < 3 * 3600) return;
            int minutes = r.RainIn(DateTime.UtcNow);
            if (minutes < 0) return;
            rainTold = t;
            Say((r.Degrees < 1 ? T("SNOW IN |SCHNEE IN ") : T("RAIN IN |REGEN IN ")) + minutes + " MIN");
        }

        WeatherPicture WeatherNow()
        {
            if (!InWeather()) return null;
            var p = new WeatherPicture { Page = weatherPage, Typed = townText };
            if (settings.Stream && (townText != null || townPicking || town == null))
            {
                p.Typed = null;
                p.Big = T("Hidden|Verborgen"); p.Small = T("To choose the town, turn the streamer view off|Ort wählen: erst Streamer-Ansicht ausschalten");
                return p;
            }
            if (townText != null) return p;
            if (townPicking)
            {
                var found = weather.Found;
                if (found == null) { p.Big = T("Looking|Suche"); p.Waiting = true; }
                else if (found.Count == 0)
                {
                    p.Big = weather.NoFinder ? T("No answer|Keine Antwort") : T("Town not found|Ort nicht gefunden");
                    p.Small = T("ENTER = type again|ENTER = neu eingeben");
                }
                else { p.Found = found; p.Chosen = townAt; p.First = townFirst; }
                return p;
            }
            if (town == null) { p.Typed = townText = ""; return p; }
            p.Hidden = settings.Stream;
            p.Town = settings.Stream ? T("Weather|Wetter") : town.Name;
            p.Report = weather.Now;
            if (p.Report != null) p.RainIn = p.Report.RainIn(DateTime.UtcNow);
            else
            {
                p.Waiting = !weather.Failed;
                p.Big = weather.Failed ? T("No answer|Keine Antwort") : T("Asking for the weather|Hole das Wetter");
                p.Small = settings.Stream ? "" : town.Name;
            }
            return p;
        }

        // While a town is typed or chosen, all keys belong to it.
        bool TownKey(KeyEventArgs e)
        {
            if (townText != null)
            {
                if (e.Key == Key.Escape) { townText = null; if (town == null) LeaveReview(); }
                else if (e.Key == Key.Enter) { if (townText.Trim().Length > 1) FindTown(); }
                else if (e.Key == Key.Back) { if (townText.Length > 0) townText = townText.Substring(0, townText.Length - 1); }
                else if (e.Key == Key.Space) { if (townText.Length > 0 && townText.Length < 40) townText += " "; }
                else if (e.Key == Key.F4) ToggleWeather();
                else return false;              // a letter: it arrives in OnText
                return true;
            }
            var found = weather.Found;
            if (e.Key == Key.Escape) { townPicking = false; if (town == null) LeaveReview(); }
            else if (e.Key == Key.F4) ToggleWeather();
            else if (e.Key == Key.Up) PickTown(townAt - 1);
            else if (e.Key == Key.Down) PickTown(townAt + 1);
            else if (e.Key == Key.Back || e.Key == Key.Enter && found != null && found.Count == 0) { townPicking = false; townText = ""; }
            else if (e.Key == Key.Enter) { if (!e.IsRepeat) TakeTown(); }
            return true;
        }

        void FindTown()
        {
            weather.Find(townText.Trim(), settings.German);
            townText = null; townPicking = true; townAt = townFirst = 0;
        }

        void PickTown(int at)
        {
            var found = weather.Found;
            if (found == null || found.Count == 0) return;
            townAt = Math.Max(0, Math.Min(found.Count - 1, at));
            if (townAt < townFirst) townFirst = townAt;
            if (townAt > townFirst + 3) townFirst = townAt - 3;
        }

        void TakeTown()
        {
            var found = weather.Found;
            if (found == null || townAt >= found.Count) return;
            settings.Town = found[townAt].Line();
            settings.Save();
            townPicking = false; weatherPage = 0; rainTold = -100000;
            LoadWeather();
            oel.Switch();
        }

        void ForgetTown()
        {
            settings.Town = "";
            settings.Save();
            LoadWeather();
            if (InWeather()) LeaveReview();
        }

        void TurnWeather(int step) { weatherPage = (weatherPage + step + 3) % 3; oel.Switch(); }

        bool WeatherKey(KeyEventArgs e)
        {
            if (!InWeather() || Keyboard.Modifiers != ModifierKeys.None) return false;
            if (e.Key == Key.Left || e.Key == Key.Up) TurnWeather(-1);
            else if (e.Key == Key.Right || e.Key == Key.Down || e.Key == Key.Tab) TurnWeather(1);
            else if (e.Key == Key.Enter) { if (!e.IsRepeat) ChangeTown(); }
            else if (e.Key == Key.Escape) LeaveReview();
            else return false;
            return true;
        }

        void WeatherMouse(double x, double y)
        {
            if (townText != null) return;
            if (!townPicking) { TurnWeather(x < 60 ? -1 : 1); return; }
            var found = weather.Found;
            if (found == null) return;
            if (found.Count == 0) { townPicking = false; townText = ""; return; }
            int row = (int)((y - Oel.ListTop) / Oel.ListRow);
            if (y < Oel.ListTop || row > 3 || townFirst + row >= found.Count) return;
            townAt = townFirst + row;
            TakeTown();
        }

        void WeatherWheel(int step)
        {
            if (townPicking) PickTown(townAt + step);
            else if (townText == null) TurnWeather(step);
        }

        MenuItem WeatherMenu()
        {
            var menu = Item("Weather|Wetter", false, null);
            menu.Items.Add(Item("Show the weather (F4)|Wetter zeigen (F4)", InWeather(), ToggleWeather));
            string now = town == null || settings.Stream ? "" : ": " + town.Name.Replace('|', ' ').Replace("_", "__");
            menu.Items.Add(Item("Choose the town" + now + "|Ort wählen" + now, false, ChangeTown));
            menu.Items.Add(Flip("Tell me before it rains|Vor Regen Bescheid sagen", settings.RainAlert, () => settings.RainAlert = !settings.RainAlert));
            menu.Items.Add(Flip("Real rain and snow in landscapes and cities|Echter Regen und Schnee in Landschaften und Städten", settings.RealSky, () => settings.RealSky = !settings.RealSky));
            menu.Items.Add(Pick("Celsius", !settings.Fahrenheit, () => settings.Fahrenheit = false));
            menu.Items.Add(Pick("Fahrenheit", settings.Fahrenheit, () => settings.Fahrenheit = true));
            if (town != null) menu.Items.Add(Item("Forget the town|Ort vergessen", false, ForgetTown));
            return menu;
        }
    }
}
