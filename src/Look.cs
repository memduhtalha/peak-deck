// The look of the display: its three inks, the colour themes, the pixel fonts and chrome lettering.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RetroDeck
{
    // A theme runs from one colour at the top of the display to another at the bottom.
    public class Theme
    {
        public string Name;
        public int Top, Bottom, Hot, Flow;         // Flow: 1 northern lights, 2 rainbow, 3 with the beat
        public Theme(string name, int top, int bottom, int hot) { Name = name; Top = top; Bottom = bottom; Hot = hot; }
        static int Half(int a, int b, int shift) { return (((a >> shift) & 255) + ((b >> shift) & 255)) / 2; }
        public byte R { get { return (byte)Half(Top, Bottom, 16); } }
        public byte G { get { return (byte)Half(Top, Bottom, 8); } }
        public byte B { get { return (byte)Half(Top, Bottom, 0); } }
    }

    public partial class Oel
    {
        public static readonly Theme[] Themes = {
            new Theme("Ice blue|Eisblau", 0x6ED8FF, 0x3F9BFF, 0xFF4438),
            new Theme("Amber|Bernstein", 0xFFC24A, 0xFF8A1C, 0xFF3A24),
            new Theme("Emerald|Smaragd", 0x7CFFB0, 0x1FD98A, 0xFF4438),
            new Theme("Ruby|Rubin", 0xFF6A5C, 0xFF2442, 0xFFC040),
            new Theme("Violet|Violett", 0xD49BFF, 0x8A6CFF, 0xFF4FA0),
            new Theme("Chrome|Chrom", 0xDCE6F2, 0x8FA3BC, 0xFF4438),
            new Theme("Lagoon|Laguna", 0x5CF5E0, 0x1FA8D8, 0xFF5A48),
            new Theme("Sunset", 0xFFD060, 0xFF3D86, 0xFF3030),
            new Theme("Neon pink|Neonpink", 0xFF8CE0, 0xFF1F9C, 0x4FE8FF),
            new Theme("Toxic green|Giftgrün", 0xDCFF3C, 0x46E600, 0xFF4FD0),
            new Theme("Gold", 0xFFEBA8, 0xE0A01C, 0xFF4438),
            new Theme("Fire|Feuer", 0xFFE24A, 0xFF2A10, 0x4FB4FF),
            new Theme("Vaporwave", 0x6FF2FF, 0xFF5FD2, 0xFFE45C),
            new Theme("Northern lights|Polarlicht", 0x6CFFB4, 0x5C8CFF, 0xFF5AA8) { Flow = 1 },
            new Theme("Rainbow|Regenbogen", 0xFF8C5C, 0xC8FF4A, 0x5C9CFF) { Flow = 2 },
            new Theme("Dance floor (with the beat)|Tanzfläche (im Takt)", 0x6ED8FF, 0x5C6CFF, 0xFF9C4A) { Flow = 3 },
            new Theme("Warm white (bulb)|Warmweiß (Glühlampe)", 0xFFF0D0, 0xFFC27A, 0xFF4438),
            new Theme("Polar white|Polarweiß", 0xF4FAFF, 0xBFD8FF, 0x3FA0FF),
            new Theme("Deep sea|Tiefsee", 0x3FA8FF, 0x2440FF, 0x40FFC8),
            new Theme("Mint", 0xC8FFE4, 0x5CE8C0, 0xFF6A8C),
            new Theme("Lavender|Lavendel", 0xEAD6FF, 0xB08CF8, 0xFFB45C),
            new Theme("Coral|Koralle", 0xFFB49C, 0xFF6A6A, 0x4FE0E8),
            new Theme("Copper glow|Kupferglut", 0xFFB27C, 0xE0603C, 0x6CD8FF),
            new Theme("Cherry blossom|Kirschblüte", 0xFFDCE8, 0xFF90B8, 0x8CFFB0),
            new Theme("Lemon and lime|Zitrone und Limette", 0xFFF45C, 0x8CF03C, 0xFF5C3C),
            new Theme("Cyberpunk", 0xFFF03C, 0xFF2C9C, 0x3CF0FF),
            new Theme("Slow color change|Langsamer Farbwechsel", 0x6ED8FF, 0x8A6CFF, 0xFF9C4A) { Flow = 4 },
            new Theme("Lava", 0xFFB03C, 0xE01C10, 0xFFE87C) { Flow = 5 },
            new Theme("My own color|Eigene Farbe", 0x6ED8FF, 0x3F9BFF, 0xFF4438) };
        public static int Own { get { return Themes.Length - 1; } }

        // The colour the user mixed: lighter at the top, a little further round the circle at the bottom.
        public static void Mix(int hue, double rich)
        {
            Themes[Own].Top = Hue(hue, rich * 0.72, 1);
            Themes[Own].Bottom = Hue(hue + 14, Math.Min(1, rich * 1.05), 1);
            Themes[Own].Hot = Hue(hue + 175, 0.75, 1);
        }

        static readonly double[] lift = Enumerable.Range(0, 256).Select(i => Math.Pow(i / 255.0, 0.65)).ToArray();

        // Every dot is written with one of three inks: the theme colour, silver like the faceplate, or hot.
        const byte Glow = 0, Silver = 1, Hot = 2;
        byte ink = Glow;
        readonly byte[] tone = new byte[W * H], shownTone = new byte[W * H], previousTone = new byte[W * H];
        readonly int[] palette = new int[3 * H * 256], edge = new int[3 * H * 256], halo = new int[3 * H * 256];

        bool coldHot;               // the signal colour of the theme is blue
        public void SetTheme(Theme theme)
        {
            coldHot = (theme.Hot & 255) > (theme.Hot >> 16);
            for (int n = 0; n < 3; n++)
                for (int y = 0; y < H; y++)
                {
                    int from = n == Glow ? theme.Top : n == Silver ? 0xF2F6FC : theme.Hot, to = n == Glow ? theme.Bottom : n == Silver ? 0xC6D0DE : theme.Hot;
                    double k = y / (H - 1.0);
                    double r = Blend(from, to, 16, k), g = Blend(from, to, 8, k), b = Blend(from, to, 0, k);
                    double tr = Blend(theme.Top, theme.Bottom, 16, k), tg = Blend(theme.Top, theme.Bottom, 8, k), tb = Blend(theme.Top, theme.Bottom, 0, k);
                    for (int i = 0; i < 256; i++)
                    {
                        double v = lift[i];
                        int at = (n * H + y) * 256 + i;
                        halo[at] = ((int)(v * 255) << 24) | ((int)(r * v) << 16) | ((int)(g * v) << 8) | (int)(b * v);
                        double hot = Math.Max(0, v - 0.75) / 0.25 * 0.28;          // the brightest dots turn a little white
                        int cr = Mix(tr * 0.028 + 5, r * v + (255 - r) * hot, v);    // dark dots: black glass with a trace of the theme
                        int cg = Mix(tg * 0.028 + 6, g * v + (255 - g) * hot, v);
                        int cb = Mix(tb * 0.028 + 9, b * v + (255 - b) * hot, v);
                        palette[at] = unchecked((int)0xFF000000) | (cr << 16) | (cg << 8) | cb;
                        edge[at] = unchecked((int)0xFF000000) | ((cr * 2 / 3) << 16) | ((cg * 2 / 3) << 8) | (cb * 2 / 3);
                    }
                }
        }

        static double Blend(int a, int b, int shift, double k)
        {
            return ((a >> shift) & 255) * (1 - k) + ((b >> shift) & 255) * k;
        }

        // ---------- pixel fonts ----------
        // Small TrueType letters turn to mush on the dots, so headers use a hand-set 5 x 7 font.
        static readonly Dictionary<char, string> Font7 = new Dictionary<char, string> {
            {'A',"0E11111F111111"},{'B',"1E11111E11111E"},{'C',"0E11101010110E"},{'D',"1E11111111111E"},{'E',"1F10101E10101F"},{'F',"1F10101E101010"},
            {'G',"0E11101711110F"},{'H',"1111111F111111"},{'I',"0E04040404040E"},{'J',"0702020202120C"},{'K',"11121418141211"},{'L',"1010101010101F"},
            {'M',"111B1515111111"},{'N',"11191915131311"},{'O',"0E11111111110E"},{'P',"1E11111E101010"},{'Q',"0E11111115120D"},{'R',"1E11111E141211"},
            {'S',"0F10100E01011E"},{'T',"1F040404040404"},{'U',"1111111111110E"},{'V',"11111111110A04"},{'W',"11111115151B11"},{'X',"11110A040A1111"},
            {'Y',"11110A04040404"},{'Z',"1F01020408101F"},{'Ä',"0A000E111F1111"},{'Ö',"0A000E1111110E"},{'Ü',"0A00111111110E"},{'Ç',"0E1110110E040C"},{'Ş',"0F100E011E040C"},{'Ğ',"0E000F1013110F"},{'İ',"04000E0404040E"},
            {'0',"0E11131519110E"},{'1',"040C040404040E"},{'2',"0E11010204081F"},{'3',"1F02040201110E"},{'4',"02060A121F0202"},{'5',"1F101E0101110E"},
            {'6',"0608101E11110E"},{'7',"1F010204080808"},{'8',"0E11110E11110E"},{'9',"0E11110F01020C"},{'.',"0000000000000C"},{',',"00000000000408"},
            {'-',"0000000E000000"},{'+',"0004041F040400"},{'/',"01010204081010"},{':',"00040000000400"},{'*',"00150E1F0E1500"},{'(',"02040808080402"},
            {')',"08040202020408"},{'!',"04040404040004"},{'?',"0E110102040004"},{'&',"0C12140815120D"},{'\'',"04040800000000"},{'_',"0000000000001F"},{'%',"18190204081303"},{'=',"00001F001F0000"},{'°',"06090906000000"} };

        static readonly Dictionary<char, string> Font5 = new Dictionary<char, string> {
            {'0',"75557"},{'1',"26227"},{'2',"71747"},{'3',"71717"},{'4',"55711"},{'5',"74717"},{'6',"74757"},{'7',"71111"},{'8',"75757"},{'9',"75717"},
            {'+',"02720"},{'-',"00700"},{'A',"75755"},{'E',"74647"},{'K',"55655"},{'L',"44447"},{'P',"75744"},{'R',"65655"},{'U',"55557"},{'V',"55552"} };

        static char Known(char c)
        {
            c = c == 'ı' ? 'I' : char.ToUpperInvariant(c);
            if (c == ' ' || Font7.ContainsKey(c)) return c;
            foreach (char part in c.ToString().Normalize(NormalizationForm.FormD)) if (Font7.ContainsKey(part)) return part;   // Ç -> C
            return ' ';
        }

        Mask Pixel(string text)
        {
            text = text.Replace("ß", "SS");
            Mask m;
            string key = "7|" + text;
            if (texts.TryGetValue(key, out m)) return m;
            var columns = new List<int>();          // each column: 7 bits, top row lowest
            foreach (char raw in text)
            {
                char c = Known(raw);
                if (c == ' ') { columns.Add(0); columns.Add(0); columns.Add(0); continue; }
                var glyph = new int[5];
                for (int y = 0; y < 7; y++)
                {
                    int row = Convert.ToInt32(Font7[c].Substring(y * 2, 2), 16);
                    for (int x = 0; x < 5; x++) if (((row >> (4 - x)) & 1) != 0) glyph[x] |= 1 << y;
                }
                int a = 0, b = 4;
                while (a < b && glyph[a] == 0) a++;
                while (b > a && glyph[b] == 0) b--;
                for (int x = a; x <= b; x++) columns.Add(glyph[x]);
                columns.Add(0);
            }
            m = new Mask { W = Math.Max(1, columns.Count - 1), H = 7 };
            m.Bits = new bool[m.W * 7];
            for (int x = 0; x < m.W && x < columns.Count; x++) for (int y = 0; y < 7; y++) m.Bits[y * m.W + x] = ((columns[x] >> y) & 1) != 0;
            texts[key] = m;
            return m;
        }

        int Label(string s, int x, int y, float v) { var m = Pixel(s); Blit(m, x, y, v, 0, W); return x + m.W; }
        void LabelCenter(string s, int y, float v) { if (v <= 0) return; var m = Pixel(s); Blit(m, (W - m.W) / 2, y, v, 0, W); }
        void LabelRight(string s, int right, int y, float v) { var m = Pixel(s); Blit(m, right - m.W, y, v, 0, W); }

        // 3 x 5 figures for scales
        void Tiny(string s, int x, int y, float v)
        {
            foreach (char c in s)
            {
                string glyph;
                if (Font5.TryGetValue(c, out glyph))
                    for (int j = 0; j < 5; j++) for (int i = 0; i < 3; i++) if ((((glyph[j] - '0') >> (2 - i)) & 1) != 0) Set(x + i, y + j, v);
                x += 4;
            }
        }

        // ---------- chrome lettering ----------
        static float Shine(double k)        // the faceplate logo: bright sky, dark horizon, floor
        {
            if (k < 0.46) return (float)(0.95 - 0.5 * (k / 0.46));
            if (k < 0.54) return 0.2f;
            return (float)(0.36 + 0.5 * (k - 0.54) / 0.46);
        }

        // Letters in silver; a light reflex can run across them (sweep = its position in dots).
        void Chrome(Mask m, int x, int y, double strength, double sweep, int left, int right)
        {
            int first = m.H, last = 0;
            for (int i = 0; i < m.Bits.Length; i++) if (m.Bits[i]) { first = Math.Min(first, i / m.W); last = i / m.W; }
            byte before = ink;
            ink = Silver;
            for (int j = first; j <= last; j++)
            {
                float v = Shine((j - first) / (double)Math.Max(1, last - first));
                for (int i = Math.Max(0, left - x); i < m.W && x + i < right; i++)
                {
                    if (!m.Bits[j * m.W + i]) continue;
                    double off = Math.Abs(x + i - sweep - (last - j) * 0.5);
                    Set(x + i, y + j, (float)Math.Min(1, strength * (v + Math.Max(0, 1 - off / 7) * 0.9)));
                }
            }
            ink = before;
        }

        void ChromeCenter(Mask m, int y, double strength, double sweep) { Chrome(m, (W - m.W) / 2, y, strength, sweep, 0, W); }

        // ---------- rounded shapes, like the radio itself ----------
        static int Inset(int row, int h, int r)
        {
            int d = Math.Min(row, h - 1 - row);
            if (d >= r) return 0;
            double q = r - d - 0.5;
            return (int)Math.Round(r - Math.Sqrt(Math.Max(0, r * r - q * q)));
        }

        void Pill(int x, int y, int w, int h, int r, float v)
        {
            for (int j = 0; j < h; j++) { int s = Inset(j, h, r); Rect(x + s, y + j, w - 2 * s, 1, v); }
        }

        void RoundFrame(int x, int y, int w, int h, int r, float v)
        {
            r = Math.Max(0, Math.Min(r, Math.Min(w, h) / 2));
            for (int j = 0; j < h; j++)
            {
                int s = Inset(j, h, r), next = j == 0 || j == h - 1 ? w / 2 : Math.Max(s + 1, Inset(j < h / 2 ? j - 1 : j + 1, h, r));
                for (int i = s; i < next; i++) { Dot(x + i, y + j, v); Dot(x + w - 1 - i, y + j, v); }
            }
        }
    }
}
