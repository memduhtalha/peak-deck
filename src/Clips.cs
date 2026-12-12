// Original .lkd animations: "zLKD" + 16 bytes header + gzip( tar( one BMP strip ) ).
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace RetroDeck
{
    public class Clip
    {
        public int Frames;
        public int[][] Rgb;     // one 0xRRGGBB picture per frame, 256 x 64 (meters: PanelWidth x 64)
        public bool Meter;      // first half of the frames = left channel by level, second half = right
        public int PanelWidth;
        public bool Colored;    // false: only black, blue-green and white

        public static Clip Load(string path)
        {
            var file = File.ReadAllBytes(path);
            if (file.Length < 24 || Encoding.ASCII.GetString(file, 0, 4) != "zLKD") throw new InvalidDataException("Not an LKD file|Keine LKD-Datei");
            int frames = BitConverter.ToInt32(file, 16);
            var tar = new MemoryStream();
            using (var gzip = new GZipStream(new MemoryStream(file, 20, file.Length - 20), CompressionMode.Decompress))
            {
                var buffer = new byte[65536];
                int read;
                while ((read = gzip.Read(buffer, 0, buffer.Length)) > 0)
                {
                    tar.Write(buffer, 0, read);
                    if (tar.Length > 40000000) throw new InvalidDataException("File too large|Datei zu groß");
                }
            }
            var data = tar.ToArray();
            const int bmp = 512;    // the first tar member starts after its header block
            if (data.Length < bmp + 54 || data[bmp] != 'B' || data[bmp + 1] != 'M') throw new InvalidDataException("No picture in the file|Kein Bild in der Datei");
            int pixels = bmp + BitConverter.ToInt32(data, bmp + 10);
            int width = BitConverter.ToInt32(data, bmp + 18);
            int height = BitConverter.ToInt32(data, bmp + 22);
            int bits = BitConverter.ToInt16(data, bmp + 28);
            bool bottomUp = height > 0;
            height = Math.Abs(height);
            int stride = (width * 3 + 3) & ~3;
            if (bits != 24 || width < 16 || width > Oel.W || frames < 1 || frames > 1000 || height % frames != 0
                || height / frames < 8 || height / frames > 256 || (long)pixels + (long)stride * height > data.Length)
                throw new InvalidDataException("Unknown picture format|Unbekanntes Bildformat");

            // Sizes differ: 256x64, 256x48, 192x48, 128x33 and the narrow level meters.
            int fh = height / frames;
            var clip = new Clip { Frames = frames, Rgb = new int[frames][] };
            clip.Meter = width <= 96 && frames > 1 && frames % 2 == 0;
            int sw = width, sh = fh == 33 ? 32 : fh;    // drop the spare line, then 2x fits exactly
            int skip = 0, outW = Oel.W, outH = Oel.H, left = 0, top = 0;
            if (clip.Meter)
            {
                sh = Math.Min(fh, Oel.H);               // 1:1, cut the middle part
                skip = (fh - sh) / 2;
                outW = clip.PanelWidth = width;
                top = (Oel.H - sh) / 2;
            }
            double scale = clip.Meter ? 1 : Math.Min(Oel.W / (double)sw, Oel.H / (double)sh);
            int dw = (int)Math.Round(sw * scale), dh = (int)Math.Round(sh * scale);
            if (!clip.Meter) { left = (Oel.W - dw) / 2; top = (Oel.H - dh) / 2; }

            var source = new int[sw * sh];
            for (int f = 0; f < frames; f++)
            {
                for (int y = 0; y < sh; y++)
                {
                    int row = f * fh + skip + y;
                    int start = pixels + stride * (bottomUp ? height - 1 - row : row);
                    for (int x = 0; x < sw; x++)
                    {
                        int p = start + x * 3;
                        int b = data[p], g = data[p + 1], r = data[p + 2];
                        source[y * sw + x] = (r << 16) | (g << 8) | b;
                        if (r > g + 40 || b > g + 70) clip.Colored = true;
                    }
                }
                var picture = new int[outW * outH];
                for (int y = 0; y < dh; y++)
                    for (int x = 0; x < dw; x++)
                    {
                        // average 3 x 3 samples, so uneven scale factors do not shimmer
                        int r = 0, g = 0, b = 0;
                        for (int j = 0; j < 3; j++)
                            for (int i = 0; i < 3; i++)
                            {
                                int c = source[(int)((y + (j + 0.5) / 3) * sh / dh) * sw + (int)((x + (i + 0.5) / 3) * sw / dw)];
                                r += (c >> 16) & 255; g += (c >> 8) & 255; b += c & 255;
                            }
                        picture[(top + y) * outW + left + x] = ((r / 9) << 16) | ((g / 9) << 8) | (b / 9);
                    }
                clip.Rgb[f] = picture;
            }
            return clip;
        }
    }

    // The clips folder next to the program.
    public class ClipLibrary
    {
        public static readonly string[] Groups = { "Movies|Filme", "Backgrounds|Hintergründe", "Still pictures|Standbilder", "Level meters|Pegel-Animationen", "Color|Farbe" };
        public readonly string Folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "clips");
        public List<string> Files = new List<string>();
        public int Index;
        public Clip Current;
        public string Error;

        public ClipLibrary() { Scan(); }

        public void Scan()
        {
            Files = Directory.Exists(Folder)
                ? Directory.GetFiles(Folder, "*.lkd").OrderBy(f => Group(f)).ThenBy(f => Name(f).Length).ThenBy(f => Name(f)).ToList()
                : new List<string>();
        }

        public static int Group(string path)
        {
            string n = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            if (n.StartsWith("color_")) return 4;
            if (n.Contains("meter")) return 3;
            if (n.Contains("still")) return 2;
            if (n.Contains("bgv")) return 1;
            return 0;
        }

        public static string Name(string path)
        {
            return Path.GetFileNameWithoutExtension(path).Replace("alt_", "").Replace("color_", "").Replace("_", " ").ToUpperInvariant();
        }

        public string CurrentName { get { return Files.Count == 0 ? Lang.T("NO CLIPS|KEINE CLIPS") : Name(Files[Index]); } }

        public void Open(int index)
        {
            Current = null;
            Error = null;
            if (Files.Count == 0) return;
            Index = ((index % Files.Count) + Files.Count) % Files.Count;
            try { Current = Clip.Load(Files[Index]); }
            catch (Exception ex) { Error = ex.Message; }
        }
    }
}
