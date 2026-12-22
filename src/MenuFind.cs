// Typing in the open menu: every word may stand anywhere, in the name, in the folder around it or among the
// words people use for it ("autostart" finds "Start with Windows"). Small typing errors are forgiven.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace RetroDeck
{
    partial class Deck
    {
        // What the bottom line says about an entry, and the other words it is found by.
        class About { public string Text, Words; public bool Loose; }        // Loose: a folder of stations, songs or films
        static readonly DependencyProperty AboutProperty = DependencyProperty.RegisterAttached("About", typeof(About), typeof(Deck));
        static About AboutOf(MenuItem m) { return (About)m.GetValue(AboutProperty); }

        MenuItem Note(MenuItem m, string text, string words = null)
        {
            m.SetValue(AboutProperty, new About { Text = text, Words = words });
            return m;
        }

        MenuItem Loose(MenuItem m) { var a = AboutOf(m) ?? new About(); a.Loose = true; m.SetValue(AboutProperty, a); return m; }

        // Small letters, no accents; ae and ä are the same.
        static string Plainly(string text)
        {
            return Radio.Fold((text ?? "").ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue"));
        }

        static readonly char[] Between = " -/:,.()&+|°%".ToCharArray();
        static string[] WordsOf(string text) { return Plainly(text).Split(Between, StringSplitOptions.RemoveEmptyEntries); }

        // How well one typed word fits; 0 = not at all.
        static int Fits(string word, string name, string[] nameWords, string[] others, string[] around, bool forgive)
        {
            if (nameWords.Length > 0 && nameWords[0] == word) return 104;
            if (name.StartsWith(word, StringComparison.Ordinal)) return 100;
            if (nameWords.Any(w => w.StartsWith(word, StringComparison.Ordinal))) return 90;
            if (others.Any(w => w == word)) return 88;
            if (others.Any(w => w.StartsWith(word, StringComparison.Ordinal))) return 80;
            if (word.Length > 2 && nameWords.Any(w => w.Contains(word))) return 60;
            if (around.Any(w => w.StartsWith(word, StringComparison.Ordinal))) return 40;
            if (word.Length > 3 && around.Any(w => w.Contains(word))) return 30;
            if (!forgive || word.Length < 4) return 0;
            int most = word.Length < 8 ? 1 : 2;
            return nameWords.Concat(others).Any(w => Near(word, w, most)) ? 15 : 0;
        }

        // Is the word a beginning of the other one, with at most so many letters wrong, missing, too many or swapped?
        static bool Near(string word, string of, int most)
        {
            if (of.Length < word.Length - most) return false;
            int n = word.Length, m = Math.Min(of.Length, n + most);
            var d = new int[n + 1, m + 1];
            for (int i = 0; i <= n; i++) d[i, 0] = i;
            for (int j = 0; j <= m; j++) d[0, j] = j;
            for (int i = 1; i <= n; i++)
                for (int j = 1; j <= m; j++)
                {
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (word[i - 1] == of[j - 1] ? 0 : 1));
                    if (i > 1 && j > 1 && word[i - 1] == of[j - 2] && word[i - 2] == of[j - 1]) d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + 1);
                }
            for (int j = Math.Max(0, n - most); j <= m; j++) if (d[n, j] <= most) return true;
            return false;
        }

        class Hit { public MenuItem Item; public string Text, Where, Key; public List<int> Path; public int Points; }

        // The settings come first in the walk: what is there twice is shown with the place where it lives.
        static readonly int[] WalkOrder = { 6, 1, 2, 3, 4, 5, 0 };

        void FindInMenu()
        {
            menuHits.Clear(); menuHitWhere.Clear(); menuHitPath.Clear(); menuHitText.Clear();
            var words = WordsOf(menuQuery);
            if (words.Length == 0) return;
            var found = LookFor(words, false);
            if (found.Count == 0) found = LookFor(words, true);
            var seen = new HashSet<string>();
            foreach (var h in found.OrderByDescending(h => h.Points))         // keeps the order among equals
            {
                if (menuHits.Count >= 40) break;
                if (!seen.Add(h.Key)) continue;
                menuHits.Add(h.Item); menuHitWhere.Add(h.Where); menuHitPath.Add(h.Path); menuHitText.Add(h.Text);
            }
        }

        List<Hit> LookFor(string[] words, bool forgive)
        {
            var found = new List<Hit>();
            string off = T("Off|Aus"), any = T("Random|Zufall"), copy = T("Settings: |Einstellungen: ");
            Action<List<MenuItem>, List<string>, List<int>, bool> walk = null;
            walk = (items, where, path, loose) => {
                foreach (int i in path.Count == 0 && items.Count == WalkOrder.Length ? WalkOrder : Enumerable.Range(0, items.Count))
                {
                    var m = items[i];
                    var about = AboutOf(m);
                    string name = Spoken(m);
                    if (name.Length == 0) continue;
                    bool choice = m.Tag == Chosen || m.Tag is Taste;           // one of several values: its folder says what it is
                    var here = new List<int>(path) { i };
                    string plain = Plainly(name);
                    var nameWords = WordsOf(name);
                    var others = about == null || about.Words == null ? new string[0] : WordsOf(about.Words);
                    var around = where.SelectMany(WordsOf).ToArray();
                    int worst = int.MaxValue, all = 0, own = 0;
                    foreach (var w in words)
                    {
                        int fit = Fits(w, plain, nameWords, others, around, forgive);
                        worst = Math.Min(worst, fit); all += fit;
                        if (fit > 40 || fit == 15) own++;
                    }
                    if (worst > 0 && own > 0 && !(choice && (name == off || name == any)))
                    {
                        int points = worst * 4 + all / words.Length + (plain == string.Join(" ", words) ? 60 : 0) - (loose ? 130 : choice ? 70 : 0) - (here[0] == 6 ? 6 : where.Any(x => x.StartsWith(copy, StringComparison.Ordinal)) ? 8 : 0);      // what one does comes before what one sets
                        found.Add(new Hit { Item = m, Points = points, Path = here, Text = choice && where.Count > 0 ? where[where.Count - 1] + ": " + name : name,
                            Where = string.Join(" / ", where), Key = (choice || loose ? string.Join("/", where.Skip(Math.Max(0, where.Count - 1))) + "/" : "") + name });
                    }
                    if (m.HasItems) walk(Entries(m), new List<string>(where) { name }, here, loose || about != null && about.Loose);
                }
            };
            walk(menuTree, new List<string>(), new List<int>(), false);
            return found;
        }
    }
}
