// Spotify names its buttons in the language of the user. PEAK finds them by name, so it looks the names up
// in the translations that lie beside the Spotify program on this PC. English and German are known without them.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Automation;

namespace RetroDeck
{
    public class SpotifyWords
    {
        public string Language;
        public string[] Queue, NowPlaying, NextInQueue, Library, Pinned, SearchBox, Play;
        Regex[] plays;                      // "Play {0}" first, then "Play {0} by {1}"
        public string[] ShuffleOn = new string[0], ShuffleOff = new string[0];

        static SpotifyWords Make(string language, Dictionary<string, string> t)
        {
            Func<string[], string[]> all = keys => keys.Select(k => { string v; return t.TryGetValue(k, out v) ? v : null; }).Where(v => !string.IsNullOrWhiteSpace(v)).Distinct().ToArray();
            var w = new SpotifyWords { Language = language,
                Queue = all(new[] { "playback-control.queue", "web-player.pip-mini-player.settings.queue" }),
                NowPlaying = all(new[] { "queue.now-playing" }), NextInQueue = all(new[] { "queue.next-in-queue" }),
                Library = all(new[] { "web-player.your-library-x.your-library", "navbar.your-library" }),
                Pinned = all(new[] { "web-player.your-library-x.pinned" }), SearchBox = all(new[] { "search.search-for-label" }),
                Play = all(new[] { "playback-control.play", "play" }) };
            w.plays = all(new[] { "playlist.a11y.play" }).Concat(all(new[] { "tracklist.a11y.play" })).Where(p => p.Contains("{0}")).Select(Pattern).ToArray();
            return w;
        }

        static Regex Pattern(string words)
        {
            // spaces of every kind count the same: French writes a narrow one before the colon
            string p = Regex.Replace(Regex.Escape(words).Replace("\\{0}", "(?<a>.+)").Replace("\\{1}", "(?<b>.+)"), @"(\\?\s)+", "\\s+");
            return new Regex("^" + p + "$", RegexOptions.Singleline | RegexOptions.CultureInvariant);
        }

        // What a play button plays, or null when it is none.
        public string PlayName(string name)
        {
            foreach (var p in plays) { var m = p.Match(name); if (m.Success) return m.Groups["a"].Value.Trim(); }
            return null;
        }

        public static readonly SpotifyWords English = Make("en", new Dictionary<string, string> {
            { "playback-control.queue", "Queue" }, { "queue.now-playing", "Now playing" }, { "queue.next-in-queue", "Next in queue" }, { "navbar.your-library", "Your Library" },
            { "web-player.your-library-x.pinned", "Pinned" }, { "search.search-for-label", "What do you want to play?" }, { "play", "Play" }, { "playlist.a11y.play", "Play {0}" }, { "tracklist.a11y.play", "Play {0} by {1}" } });
        public static readonly SpotifyWords German = Make("de", new Dictionary<string, string> {
            { "playback-control.queue", "Warteschlange" }, { "queue.now-playing", "Aktueller Titel" }, { "queue.next-in-queue", "Nächster Titel in der Warteschlange" }, { "navbar.your-library", "Bibliothek" },
            { "web-player.your-library-x.pinned", "Angeheftet" }, { "search.search-for-label", "Was möchtest du wiedergeben?" }, { "play", "Play" }, { "playlist.a11y.play", "{0} wiedergeben" }, { "tracklist.a11y.play", "{0} von {1} abspielen" } });

        public static volatile SpotifyWords Now = English;
        static List<SpotifyWords> learned;
        static DateTime missedAt = DateTime.MinValue;
        public static string Folder;            // tests: where the translations are
        static readonly object gate = new object();

        // Which language does this window speak? Decided by the button that opens the queue. False = no language fits (or the page is not built yet).
        public static bool Listen(AutomationElement window)
        {
            var names = new HashSet<string>();
            foreach (AutomationElement b in window.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button)))
                names.Add((b.Current.Name ?? "").Trim());
            if (Now.Queue.Any(names.Contains)) return true;
            foreach (var w in new[] { English, German }) if (w.Queue.Any(names.Contains)) { Now = w; return true; }
            if (names.Count < 8) return false;
            lock (gate)
            {
                if (learned == null && (DateTime.UtcNow - missedAt).TotalMinutes > 5)
                {
                    try { learned = Learn(Folder ?? Beside(window)); } catch (Exception) { learned = null; }
                    if (learned == null || learned.Count == 0) { learned = null; missedAt = DateTime.UtcNow; }
                }
                if (learned == null) return false;
                // two languages can share the word for the queue: the one with more of its words in the window is it
                var best = learned.Where(w => w.Queue.Any(names.Contains)).OrderByDescending(w => names.Count(n => w.Play.Contains(n) || w.PlayName(n) != null)).FirstOrDefault();
                if (best == null) return false;
                Now = best;
                return true;
            }
        }

        static string Beside(AutomationElement window)
        {
            using (var p = Process.GetProcessById(window.Current.ProcessId)) return Path.Combine(Path.GetDirectoryName(p.MainModule.FileName), "Apps");
        }

        static readonly HashSet<string> Needed = new HashSet<string> { "playback-control.queue", "web-player.pip-mini-player.settings.queue", "queue.now-playing", "queue.next-in-queue", "web-player.your-library-x.your-library",
            "navbar.your-library", "web-player.your-library-x.pinned", "search.search-for-label", "playback-control.play", "play", "playlist.a11y.play", "tracklist.a11y.play" };
        static readonly Regex Pair = new Regex("\"([a-z0-9.\\-]+)\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"", RegexOptions.Compiled);

        public static List<SpotifyWords> Learn(string folder)
        {
            var found = new List<SpotifyWords>();
            using (var file = new FileStream(Path.Combine(folder, "xpui.spa"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var zip = new ZipArchive(file, ZipArchiveMode.Read))
                foreach (var entry in zip.Entries.Where(e => e.FullName.StartsWith("i18n/") && e.FullName.EndsWith(".json") && !e.FullName.Contains("__") && e.Length < 5000000))
                {
                    string text;
                    using (var reader = new StreamReader(entry.Open(), Encoding.UTF8)) text = reader.ReadToEnd();
                    var words = new Dictionary<string, string>();
                    foreach (Match m in Pair.Matches(text)) if (Needed.Contains(m.Groups[1].Value) && !words.ContainsKey(m.Groups[1].Value)) words[m.Groups[1].Value] = Plain(m.Groups[2].Value);
                    var w = Make(Path.GetFileNameWithoutExtension(entry.FullName), words);
                    if (w.Queue.Length > 0 && w.plays.Length > 0) found.Add(w);
                }
            return found;
        }

        static string Plain(string s)
        {
            return Regex.Replace(s, @"\\(u([0-9a-fA-F]{4})|.)", m => m.Groups[2].Success ? ((char)int.Parse(m.Groups[2].Value, NumberStyles.HexNumber)).ToString() : m.Groups[1].Value == "n" ? "\n" : m.Groups[1].Value == "t" ? "\t" : m.Groups[1].Value);
        }
    }
}
