// A station that does not answer: the directory often knows the same one under another address.
// PEAK tries those, and when one plays, the favorites and station keys get the new address.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;

namespace RetroDeck
{
    public partial class Radio
    {
        Station dead, trying;               // the one that is silent, and the address that is being tried for it
        volatile List<Station> others;      // null = still looking
        int tries, tunes, asked;            // tunes counts every choice; another one by hand ends the search

        // Same name, whatever the capitals, accents and punctuation.
        public static string NameKey(string name)
        {
            var letters = (name ?? "").ToLowerInvariant().Replace('ı', 'i').Normalize(NormalizationForm.FormD);
            return new string(letters.Where(c => char.IsLetterOrDigit(c) && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
        }

        void Rescue(Station silent)
        {
            if (silent == null) return;
            asked = tunes;
            if (trying != null && silent.Url == trying.Url) { trying = null; return; }       // on to the next one
            dead = silent; trying = null; others = null; tries = 0;
            ThreadPool.QueueUserWorkItem(x => { var found = Others(silent); if (dead == silent) others = found; });
        }

        // Up to three other addresses of the same station, the most used first. Asks the directory, so never on the main thread.
        public static List<Station> Others(Station silent)
        {
            var found = new List<Station>();
            string key = NameKey(silent.Name), land = silent.Code.Length == 2 ? "&countrycode=" + silent.Code : "";
            foreach (var name in new[] { silent.Name, key }.Distinct())
                try { found.AddRange(Ask("name=" + Uri.EscapeDataString(name) + land).Where(s => NameKey(s.Name) == key && s.Url != silent.Url)); }
                catch (Exception) { }
            return found.GroupBy(s => s.Url).Select(g => g.First()).OrderByDescending(s => s.Clicks).Take(3).ToList();
        }

        void WatchRescue()
        {
            if (dead == null) return;
            if (tunes != asked) { dead = trying = null; return; }
            if (trying != null)
            {
                if (heard && Station != null && Station.Url == trying.Url) { Adopt(); dead = trying = null; }
                return;
            }
            var list = others;
            if (list == null) return;
            if (tries >= list.Count) { dead = null; return; }
            trying = list[tries++];
            trying.Name = dead.Name;                        // the history and the lists keep the name one knows
            Message = "TRYING ANOTHER ADDRESS|ANDERE ADRESSE WIRD PROBIERT";
            var lost = dead;
            Play(trying);
            asked = tunes;
            dead = lost;
        }

        // It plays: whoever pointed to the silent address points to this one now.
        void Adopt()
        {
            bool changed = false;
            for (int i = 0; i < Favorites.Count; i++) if (Favorites[i].Url == dead.Url) { Favorites[i] = trying; changed = true; }
            for (int i = 0; i < Buttons.Length; i++) if (Buttons[i] != null && Buttons[i].Url == dead.Url) { Buttons[i] = trying; changed = true; }
            if (AlarmStation != null && AlarmStation.Url == dead.Url) { AlarmStation = trying; changed = true; }
            if (changed) Message = "NEW ADDRESS SAVED|NEUE ADRESSE GEMERKT";
            Save();
        }
    }
}
