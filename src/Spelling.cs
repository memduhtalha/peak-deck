// Turkish stations often send their titles without Turkish letters ("AGLA GOZUM"). Apple's public music
// search knows the right spelling ("Ağla Gözüm"); each word is only changed into itself with its letters.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace RetroDeck
{
    public static class Spelling
    {
        static readonly Dictionary<string, Tuple<string, string>> known = new Dictionary<string, Tuple<string, string>>();
        static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

        // "Artist - Title". cover is filled with the picture of exactly this song when there was none.
        public static string Turkish(string song, ref string cover)
        {
            int cut = song.IndexOf(" - ", StringComparison.Ordinal);
            if (cut <= 0) return song;
            bool spelled = song.Any(c => c > 127);
            if (spelled && cover != null) return song;
            Tuple<string, string> answer;
            if (!known.TryGetValue(song, out answer))
            {
                string artist = song.Substring(0, cut), title = song.Substring(cut + 3);
                try
                {
                    var found = Search(artist + " " + title);
                    if (found.Count == 0) found = Search(artist);
                    var hit = found.FirstOrDefault(f => Same(f.Item1, artist) && Same(f.Item2, title));
                    var exact = hit != null ? new List<Tuple<string, string, string>> { hit } : found;
                    string better = spelled ? song : Words(artist, exact.Select(f => f.Item1).Concat(found.Select(f => f.Item2))) + " - " + Words(title, exact.Select(f => f.Item2).Concat(found.Select(f => f.Item2 + " " + f.Item1)));
                    answer = Tuple.Create(better, hit == null ? null : hit.Item3);
                }
                catch (Exception) { return song; }          // no network: leave it as it is
                if (known.Count > 300) known.Clear();
                known[song] = answer;
            }
            if (cover == null) cover = answer.Item2;
            return answer.Item1;
        }

        static List<Tuple<string, string, string>> Search(string words)
        {
            var json = Radio.Json(Encoding.UTF8.GetString(Radio.Fetch("https://itunes.apple.com/search?country=TR&media=music&entity=song&limit=12&term=" + Uri.EscapeDataString(words), 600000, 4000)));
            var result = new List<Tuple<string, string, string>>();
            object all;
            if (json.TryGetValue("results", out all))
                foreach (var entry in ((System.Collections.IEnumerable)all).OfType<Dictionary<string, object>>())
                {
                    Func<string, string> text = key => { object v; return entry.TryGetValue(key, out v) && v != null ? v.ToString() : ""; };
                    result.Add(Tuple.Create(text("artistName"), text("trackName"), text("artworkUrl100").Replace("100x100", "400x400")));
                }
            return result;
        }

        static string Bare(string text) { return Regex.Replace(Radio.Fold(Regex.Replace(text, @"[(\[].*", "")), "[^a-z0-9]", ""); }

        static bool Same(string a, string b) { return Bare(a).Length > 0 && Bare(a) == Bare(b); }

        // Every word takes the spelling the results give it. Many of them were typed without Turkish letters
        // too, so a few with them count more.
        public static string Words(string text, IEnumerable<string> sources)
        {
            var votes = new Dictionary<string, Dictionary<string, int>>();
            foreach (var source in sources)
                foreach (Match m in Regex.Matches(source, @"\w+"))
                {
                    string plain = Radio.Fold(m.Value);
                    Dictionary<string, int> forms;
                    if (!votes.TryGetValue(plain, out forms)) votes[plain] = forms = new Dictionary<string, int>();
                    int n;
                    forms.TryGetValue(m.Value, out n);
                    forms[m.Value] = n + 1;
                }
            return Regex.Replace(text, @"\w+", m => {
                Dictionary<string, int> forms;
                string word = m.Value;
                if (!votes.TryGetValue(Radio.Fold(word), out forms)) return word;
                var right = forms.Where(f => f.Key.Any(c => c > 127)).ToList();
                if (right.Count == 0 || right.Sum(f => f.Value) * 5 < forms.Sum(f => f.Value)) return word;
                string best = right.OrderByDescending(f => f.Value).First().Key;
                if (word.Length > 1 && !word.Any(char.IsLower)) return best.ToUpper(Tr);
                if (best.Length > 1 && !best.Any(char.IsLower)) best = best.Substring(0, 1) + best.Substring(1).ToLower(Tr);
                return char.IsUpper(word[0]) ? char.ToUpper(best[0], Tr) + best.Substring(1) : best.ToLower(Tr);
            });
        }
    }
}
