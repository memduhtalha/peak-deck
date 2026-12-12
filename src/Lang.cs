// The radio speaks English or German. Both texts stand together in the code: "English|Deutsch".
using System.Globalization;

namespace RetroDeck
{
    static class Lang
    {
        public static bool German = true;

        // A text without the bar is the same in both languages.
        public static string T(string pair)
        {
            int bar = pair == null ? -1 : pair.IndexOf('|');
            return bar < 0 ? pair : German ? pair.Substring(bar + 1) : pair.Substring(0, bar);
        }

        public static CultureInfo Culture { get { return CultureInfo.GetCultureInfo(German ? "de-DE" : "en-GB"); } }
    }
}
