// The lettering of PEAK for any name: heavy, leaning forward, in chrome, with the cuts of the wordmark at its foot.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;
using System.Runtime.InteropServices;

namespace RetroDeck
{
    public partial class Oel
    {
        class Letters
        {
            public const int Pad = 3;
            public int W, H;
            public float[] V;                           // how bright a dot is, 0 = no letter
            public bool[] Air;                          // letters and the dark around them, Pad dots wider on every side
            public int[] Dots;                          // all dots of the letters (y * W + x), shuffled
        }

        readonly Dictionary<string, Letters> cast = new Dictionary<string, Letters>();
        static string heavy;

        static string Heavy
        {
            get
            {
                if (heavy == null)
                    using (var all = new InstalledFontCollection())
                    {
                        var names = new HashSet<string>(all.Families.Select(q => q.Name));
                        heavy = new[] { "Segoe UI Black", "Arial Black" }.FirstOrDefault(names.Contains) ?? "Tahoma";
                    }
                return heavy;
            }
        }

        // One line of text as dots: drawn much larger, leaning, then reduced.
        static bool[] Slant(string text, int size, out int wide, out int high)
        {
            const int K = 5;
            const float lean = 0.24f;
            using (var font = new Font(Heavy, size * K, Heavy == "Tahoma" ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
            using (var format = (StringFormat)StringFormat.GenericTypographic.Clone())
            {
                format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
                float long_;
                using (var probe = new Bitmap(1, 1)) using (var g = Graphics.FromImage(probe)) long_ = g.MeasureString(text, font, 30000, format).Width;
                high = size * 3 / 2; wide = Math.Min(1200, (int)(long_ / K + high * lean) + 4);
                var bits = new bool[wide * high];
                using (var bmp = new Bitmap(wide * K, high * K, PixelFormat.Format32bppArgb))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Black);
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    g.Transform = new Matrix(1, 0, -lean, 1, high * K * lean, 0);
                    g.DrawString(text, font, Brushes.White, K, 0, format);
                    var data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, bmp.PixelFormat);
                    var raw = new int[bmp.Width * bmp.Height];
                    Marshal.Copy(data.Scan0, raw, 0, raw.Length);
                    bmp.UnlockBits(data);
                    for (int y = 0; y < high; y++)
                        for (int x = 0; x < wide; x++)
                        {
                            int sum = 0;
                            for (int j = 0; j < K; j++) for (int i = 0; i < K; i++) sum += raw[(y * K + j) * wide * K + x * K + i] & 0xFF;
                            bits[y * wide + x] = sum > 107 * K * K;
                        }
                }
                return bits;
            }
        }

        static Letters Cast(string[] lines, int size)
        {
            int w, h, top = 999, foot = 0, all = 0;
            var big = Slant("H", size, out w, out h);              // how tall a capital letter is
            for (int i = 0; i < big.Length; i++) if (big[i]) { top = Math.Min(top, i / w); foot = i / w; }
            int tall = foot - top + 1, pitch = tall + Math.Max(4, size / 4), cuts = tall >= 18 ? 3 : tall >= 15 ? 2 : 0;
            var parts = new List<bool[]>(); var wide = new List<int>();
            foreach (var line in lines) { parts.Add(Slant(line, size, out w, out h)); wide.Add(w); all = Math.Max(all, w); }
            all += 4;
            int high = h + pitch * (lines.Length - 1);
            var v = new float[all * high];
            for (int n = 0; n < lines.Length; n++)
                for (int y = 0; y < h; y++)
                {
                    int up = foot - y;                              // the cuts: gaps of one row above the foot
                    if (cuts > 0 && up > 0 && up < cuts * 3 && up % 3 == 1) continue;
                    double k = Math.Max(0, Math.Min(1, (y - top) / (double)(tall - 1)));
                    float shine = tall >= 20 ? Shine(k) : tall >= 15 ? 0.30f + 0.70f * Shine(k) : 0.52f + 0.48f * Shine(k);
                    int from = (all - wide[n]) / 2 + (lines.Length - 1 - 2 * n) * pitch / 8;      // the second line keeps the lean
                    for (int x = 0; x < wide[n]; x++) if (parts[n][y * wide[n] + x] && from + x >= 0 && from + x < all) v[(n * pitch + y) * all + from + x] = shine;
                }
            // only as large as the letters are
            int x0 = all, x1 = 0, y0 = high, y1 = 0;
            for (int i = 0; i < v.Length; i++) if (v[i] > 0) { x0 = Math.Min(x0, i % all); x1 = Math.Max(x1, i % all); y0 = Math.Min(y0, i / all); y1 = Math.Max(y1, i / all); }
            if (x1 < x0) { x0 = x1 = y0 = y1 = 0; }
            var m = new Letters { W = x1 - x0 + 1, H = y1 - y0 + 1 };
            m.V = new float[m.W * m.H];
            var dots = new List<int>();
            for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++) { float q = v[(y + y0) * all + x + x0]; m.V[y * m.W + x] = q; if (q > 0) dots.Add(y * m.W + x); }
            m.Dots = dots.OrderBy(q => Hash(q)).ToArray();
            const int P = Letters.Pad;
            int aw = m.W + 2 * P;
            m.Air = new bool[aw * (m.H + 2 * P)];
            foreach (int d in dots)
                for (int b = -P; b <= P; b++) for (int a = -P; a <= P; a++) if (a * a + b * b <= 7) m.Air[(d / m.W + P + b) * aw + d % m.W + P + a] = true;
            return m;
        }

        // The name as large as the room allows, on two lines if that makes it larger.
        Letters Wordmark(string name, int room, int high)
        {
            name = Plain(name ?? "").Trim();
            if (name.Length == 0) name = "peak";
            string key = room + "/" + high + "/" + name;
            Letters best;
            if (cast.TryGetValue(key, out best)) return best;
            int size = 0;
            var ways = new List<string[]> { new[] { name } };
            int cut = -1;
            for (int i = name.IndexOf(' '); i > 0; i = name.IndexOf(' ', i + 1)) if (cut < 0 || Math.Abs(i * 2 - name.Length) < Math.Abs(cut * 2 - name.Length)) cut = i;
            if (cut > 0) ways.Add(new[] { name.Substring(0, cut).Trim(), name.Substring(cut).Trim() });
            foreach (var lines in ways)
            {
                if (lines.Length == 2 && size >= 17) break;
                var m = Cast(lines, 36);
                int own = 36;
                while (own > 11 && (m.W > room || m.H > high))
                {
                    own = Math.Max(11, Math.Min(own - 1, (int)(own * Math.Min(room / (double)m.W, high / (double)m.H) + 0.6)));
                    m = Cast(lines, own);
                }
                if (m.W <= room && m.H <= high && own > size) { best = m; size = own; }
            }
            if (size < 21 && room < W - 20 && room > W / 2 + 50) best = Wordmark(name, W - 12, high);      // long names get the whole width
            for (int long_ = Math.Min(name.Length - 1, 44); best == null; long_--)
            {
                var m = Cast(new[] { name.Substring(0, long_).Trim() + "..." }, 12);
                if (m.W <= room || long_ < 5) best = m;
            }
            if (cast.Count > 30) cast.Clear();
            cast[key] = best;
            return best;
        }

        // The name over a picture; a light runs across it (sweep = where it is). Only between left and right.
        void Sign(Letters m, int x, int y, double k, double sweep, int left = 0, int right = W)
        {
            if (k <= 0.02) return;
            k = Math.Min(1, k);
            const int P = Letters.Pad;
            byte before = ink;
            left = Math.Max(0, left); right = Math.Min(W, right);
            for (int j = -P; j < m.H + P; j++)
            {
                if (y + j < 0 || y + j >= H) continue;
                for (int i = Math.Max(-P, left - x); i < m.W + P && x + i < right; i++)
                    if (m.Air[(j + P) * (m.W + 2 * P) + i + P]) draw[(y + j) * W + x + i] *= (float)(1 - k);
            }
            ink = Silver;
            for (int j = 0; j < m.H; j++)
                for (int i = Math.Max(0, left - x); i < m.W && x + i < right; i++)
                {
                    float v = m.V[j * m.W + i];
                    if (v <= 0) continue;
                    double off = Math.Abs(x + i - sweep - (m.H - j) * 0.5);
                    Dot(x + i, y + j, (float)Math.Min(1, k * (v + Math.Max(0, 1 - off / 8) * 0.9)));
                }
            ink = before;
        }

        // The name in any size, its middle at (cx, cy).
        void Grow(Letters m, double cx, double cy, double size, double k)
        {
            if (k <= 0.02) return;
            const int P = Letters.Pad;
            double w = (m.W + 2 * P) * size / 2, h = (m.H + 2 * P) * size / 2;
            byte before = ink;
            ink = Silver;
            for (int y = (int)Math.Max(0, cy - h); y < Math.Min(H, cy + h); y++)
                for (int x = (int)Math.Max(0, cx - w); x < Math.Min(W, cx + w); x++)
                {
                    int i = (int)((x + 0.5 - cx + w) / size), j = (int)((y + 0.5 - cy + h) / size);
                    if (i < 0 || j < 0 || i >= m.W + 2 * P || j >= m.H + 2 * P || !m.Air[j * (m.W + 2 * P) + i]) continue;
                    draw[y * W + x] *= (float)(1 - k);
                    i -= P; j -= P;
                    if (i >= 0 && j >= 0 && i < m.W && j < m.H && m.V[j * m.W + i] > 0) Dot(x, y, (float)(k * m.V[j * m.W + i]));
                }
            ink = before;
        }

        // Turns the whole picture round, left for right.
        void Reverse()
        {
            for (int y = 0; y < H; y++) { Array.Reverse(draw, y * W, W); Array.Reverse(tone, y * W, W); Array.Reverse(tint, y * W, W); }
        }
    }
}
