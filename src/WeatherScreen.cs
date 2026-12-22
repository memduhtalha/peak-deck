// The weather on the display: now, the next 24 hours and the week. All pictures are drawn and move.
using System;
using System.Globalization;
using System.Linq;

namespace RetroDeck
{
    public partial class Oel
    {
        static string Warm(double celsius, bool fahrenheit)
        {
            string s = Math.Round(fahrenheit ? celsius * 1.8 + 32 : celsius, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);
            return (s == "-0" ? "0" : s) + "°";
        }

        void WeatherScreen(Frame f)
        {
            var p = f.Weather;
            if (p == null) return;
            if (p.Typed != null) TypeTown(f, p);
            else if (p.Found != null) ChooseTown(p);
            else if (p.Report == null)
            {
                ink = Silver; Center((p.Big ?? "") + (p.Waiting ? new string('.', (int)(f.Time * 3) % 4) : ""), 14, true, 14, 0.95f);
                ink = Glow; if (p.Small != null) Center(Plain(p.Small), 10, false, 38, 0.7f);
            }
            else if (p.Page == 0) WeatherToday(f, p);
            else if (p.Page == 1) WeatherHours(f, p);
            else WeatherWeek(f, p);
            ink = Glow;
        }

        void TypeTown(Frame f, WeatherPicture p)
        {
            ink = Silver; LabelCenter(Lang.T("WEATHER: WHICH TOWN?|WETTER: WELCHER ORT?"), 4, 0.95f);
            RoundFrame(28, 17, 200, 24, 8, 0.8f);
            int x = 38;
            if (p.Typed.Length > 0) { var m = Text(p.Typed, 14, true); x = Math.Min(38, 214 - m.W); Blit(m, x, 19, 0.98f, 36, 218); x += m.W + 1; }
            if (f.Blink) Rect(x, 22, 2, 14, 0.9f);
            ink = Glow; Center(Lang.T("ENTER = search with open-meteo.com|ENTER = suchen bei open-meteo.com"), 10, false, 46, 0.7f);
        }

        void ChooseTown(WeatherPicture p)
        {
            ink = Silver; Label(Lang.T("WHICH ONE?|WELCHER DAVON?"), 2, 1, 0.95f);
            ink = Hot; LabelRight((p.Chosen + 1) + "/" + p.Found.Count + "  ENTER", 254, 1, 0.9f);
            ink = Glow; Rect(0, 10, W, 1, 0.4f);
            for (int row = 0; row < 4 && p.First + row < p.Found.Count; row++)
            {
                var one = p.Found[p.First + row];
                int y = ListTop + row * ListRow;
                bool chosen = p.First + row == p.Chosen;
                var name = Text(Plain(one.Name), 10, chosen); var where = Text(Plain(one.Where), 10, false);
                if (chosen)
                {
                    ink = Silver;
                    for (int j = 0; j < ListRow; j++) { int s = Inset(j, ListRow, 5); Rect(s, y + j, W - 2 * s, 1, j < 6 ? 0.95f - j * 0.055f : 0.48f + (j - 6) * 0.05f); }
                    Cut(name, 7, y - 1, 7, 250); Cut(where, 14 + name.W, y - 1, 7, 250);
                }
                else { ink = Glow; Blit(name, 7, y - 1, 0.95f, 7, 250); Blit(where, 14 + name.W, y - 1, 0.5f, 7, 250); }
            }
        }

        void WeatherToday(Frame f, WeatherPicture p)
        {
            var r = p.Report;
            PaintSky(r.Sky, r.Night, 46, 32, 1, f.Time, f.OwnColors, r.Wind);
            var big = Text(Warm(r.Degrees, f.Fahrenheit), 36, true);
            Chrome(big, 98, -4, 1, f.Time % 9 * 60 - 60, 96, W);
            int x = Math.Max(172, 98 + big.W + 6);
            string name = Plain(p.Town).ToUpperInvariant();
            while (name.Length > 3 && Pixel(name).W > 252 - x) name = name.Substring(0, name.Length - 1).Trim();
            ink = Silver; Label(name, x, 3, 0.95f);
            if (r.Days.Count > 0)
            {
                ink = Hot; Arrowhead(x + 3, 16, -1); Label(Warm(r.Days[0].High, f.Fahrenheit), x + 11, 14, 0.95f);
                ink = Glow; Arrowhead(x + 3, 26, 1); Label(Warm(r.Days[0].Low, f.Fahrenheit), x + 11, 25, 0.95f);
            }
            ink = Silver; Blit(Text(Lang.T(Report.Word(r.Code)), 13, true), 98, 34, 0.95f, 96, 244);
            if (p.RainIn >= 0) { ink = Hot; Label((r.Degrees < 1 ? Lang.T("SNOW IN |SCHNEE IN ") : Lang.T("RAIN IN |REGEN IN ")) + p.RainIn + " MIN", 99, 54, 1f); }
            else
            {
                ink = Glow;
                int at = Label(Lang.T("FEELS |GEFÜHLT ") + Warm(r.Feels, f.Fahrenheit), 99, 54, 0.8f);
                Label("WIND " + Math.Round(f.Fahrenheit ? r.Wind / 1.609 : r.Wind).ToString("0", CultureInfo.InvariantCulture) + (f.Fahrenheit ? " MPH" : " KM/H"), at + 9, 54, 0.8f);
            }
            for (int i = 0; i < 3; i++) { ink = i == 0 ? Silver : Glow; Rect(249, 37 + i * 5, 3, 3, i == 0 ? 1f : 0.3f); }       // three pages
        }

        void Arrowhead(int cx, int y, int way) { for (int i = 0; i < 4; i++) Rect(cx - i, way < 0 ? y + i : y + 3 - i, 2 * i + 1, 1, 0.95f); }

        void WeatherHours(Frame f, WeatherPicture p)
        {
            var h = p.Report.Hours;
            ink = Silver; Label(Lang.T("24 HOURS|24 STUNDEN"), 2, 1, 0.95f);
            if (p.Report.Days.Count > 0 && !p.Hidden)          // the times of the sun give the place away
            {
                var d = p.Report.Days[0];
                ink = Hot; LabelRight(Lang.T("SUN |SONNE ") + d.Rise.ToString("H:mm", CultureInfo.InvariantCulture) + " - " + d.Set.ToString("H:mm", CultureInfo.InvariantCulture), 254, 1, 0.9f);
            }
            ink = Glow; Rect(0, 10, W, 1, 0.4f);
            if (h.Count < 3) return;
            double low = h.Min(q => q.Degrees), high = h.Max(q => q.Degrees), span = Math.Max(4, high - low), middle = (low + high) / 2;
            Func<int, int> px = i => 12 + i * 232 / (h.Count - 1);
            Func<double, double> py = v => 33 - (v - middle) / span * 16;
            for (int i = 0; i < h.Count; i++)               // the chance of rain as columns, full where it really rains
            {
                int tall = (int)Math.Round(h[i].Chance / 100 * 16);
                for (int j = 0; j < tall; j++)
                    for (int k = -3; k <= 3; k++)
                        if ((j + k) % 2 == 0 || h[i].Rain >= 0.1) DyeDot(px(i) + k, 54 - j, 0.42, h[i].Sky == Sky.Snow ? 0xDCE8F4 : 0x4A9BFF, f.OwnColors);
                if (h[i].Time.Hour % 3 == 0) { string t = h[i].Time.Hour.ToString(CultureInfo.InvariantCulture); Tiny(t, px(i) - t.Length * 2 + 1, 58, 0.8f); Rect(px(i), 55, 1, 2, 0.6f); }
            }
            ink = Glow; Rect(6, 55, 244, 1, 0.3f);
            for (int i = 1; i < h.Count; i++)
            {
                ink = h[i].Night ? Glow : Hot;
                Line(px(i - 1), py(h[i - 1].Degrees), px(i), py(h[i].Degrees), 1f);
                Line(px(i - 1), py(h[i - 1].Degrees) + 1, px(i), py(h[i].Degrees) + 1, 0.6f);
            }
            ink = Silver;
            foreach (bool top in new[] { true, false })
            {
                int i = h.FindIndex(q => q.Degrees == (top ? high : low));
                var m = Pixel(Warm(h[i].Degrees, f.Fahrenheit));
                Ball(px(i), py(h[i].Degrees), 1.6, 1f);
                int x = Math.Max(1, Math.Min(W - 1 - m.W, px(i) - m.W / 2)), y = Math.Max(12, Math.Min(47, (int)py(h[i].Degrees) + (top ? -11 : 5)));
                for (int j = -1; j <= 7; j++) for (int k = -1; k <= m.W; k++) Set(x + k, y + j, 0);       // readable over the columns
                Blit(m, x, y, 1f, 0, W);
            }
        }

        void WeatherWeek(Frame f, WeatherPicture p)
        {
            var d = p.Report.Days;
            for (int i = 0; i < Math.Min(7, d.Count); i++)
            {
                int cx = 19 + i * 36;
                var m = Pixel(i == 0 ? Lang.T("TODAY|HEUTE") : d[i].Date.ToString("ddd", Lang.Culture).ToUpperInvariant().Trim('.'));
                ink = i == 0 ? Hot : Silver; Blit(m, cx - m.W / 2, 1, 0.95f, 0, W);
                PaintSky(d[i].Sky, false, cx, 25, 0.48, f.Time + i * 1.7, f.OwnColors, 8);
                m = Pixel(Warm(d[i].High, f.Fahrenheit)); ink = Silver; Blit(m, cx - m.W / 2 + 1, 43, 1f, 0, W);
                m = Pixel(Warm(d[i].Low, f.Fahrenheit)); ink = Glow; Blit(m, cx - m.W / 2 + 1, 54, 0.75f, 0, W);
                if (i > 0) { ink = Glow; for (int y = 2; y < 62; y += 3) Set(cx - 18, y, 0.25f); }
            }
        }

        // ---------- the sky, drawn ----------
        void DyeDot(double x, double y, double v, int rgb, bool own)
        {
            int cx = (int)Math.Round(x), cy = (int)Math.Round(y);
            if (cx < clipLeft || cy < clipTop || cx >= W || cy >= clipFoot || v <= 0.02) return;
            int i = cy * W + cx;
            v = Math.Min(1, v);
            draw[i] = (float)v; tone[i] = ink;
            tint[i] = own ? ((int)(((rgb >> 16) & 255) * v) << 16) | ((int)(((rgb >> 8) & 255) * v) << 8) | (int)((rgb & 255) * v) : 0;
        }

        // Around cx, cy; with s = 1 about 60 dots wide and high.
        void PaintSky(Sky sky, bool night, double cx, double cy, double s, double t, bool own, double wind)
        {
            bool large = s > 0.8, sunny = sky == Sky.Clear || sky == Sky.Fair;
            if (large && night && sky < Sky.Fog)
                for (int i = 0; i < (sunny ? 16 : 5); i++)
                {
                    ink = Silver;
                    DyeDot(cx - 44 + Hash(i * 7 + 3) % 88, cy - 31 + Hash(i * 13 + 5) % 40, 0.35 + 0.5 * Math.Abs(Math.Sin(t * (0.6 + i % 5 * 0.2) + i)), 0xDCE6FF, own);
                }
            double drift = Math.Sin(t * 0.5) * 2.5 * s;
            if (sunny)
            {
                double ox = sky == Sky.Fair ? cx + 9 * s : cx, oy = sky == Sky.Fair ? cy - 8 * s : cy, r = (sky == Sky.Fair ? 11 : 13) * s;
                if (night) PaintMoon(ox, oy, r, own); else PaintSun(ox, oy, r, t, own);
                if (sky == Sky.Fair) PaintCloud(cx - 6 * s + drift, cy + 8 * s, 0.85 * s, 1, night ? 0xA9B4C8 : 0xF2F5FA, own);
            }
            else if (sky == Sky.Cloudy)
            {
                PaintCloud(cx + 11 * s - drift * 1.4, cy - 9 * s, 0.75 * s, 0.55, 0x8C97A8, own);
                PaintCloud(cx - 4 * s + drift, cy + 4 * s, 1.05 * s, 1, night ? 0xA0AABC : 0xDDE3EC, own);
            }
            else if (sky == Sky.Fog) PaintFog(cx, cy, s, t, drift, own);
            else
            {
                PaintFall(sky, cx, cy, s, t, wind, own);
                double beat = t % 3.4;
                bool flash = sky == Sky.Storm && (beat < 0.09 || beat > 0.18 && beat < 0.32), dark = sky == Sky.Rain || sky == Sky.Storm;
                PaintCloud(cx + 10 * s - drift, cy - 15 * s, 0.7 * s, flash ? 0.9 : 0.5, dark ? 0x6C7688 : 0x98A2B2, own);
                PaintCloud(cx - 3 * s + drift, cy - 9 * s, s, flash ? 1.2 : 1, flash ? 0xFFFFFF : dark ? 0x9AA5B8 : 0xD4DBE6, own);
                if (flash) PaintBolt(cx + (Hash((int)(t / 3.4)) % 20 - 10) * s, cy - s, s, own);
            }
            ink = Glow;
        }

        void PaintFog(double cx, double cy, double s, double t, double drift, bool own)
        {
            PaintCloud(cx + drift, cy - 11 * s, 0.9 * s, 0.7, 0xB4BCC8, own);
            ink = Silver;
            for (int k = 0; k < 4; k++)
                for (int x = (int)(-28 * s); x <= 28 * s; x++)
                {
                    double gone = Math.Sin(x * 0.16 / s + t * (k % 2 == 0 ? 0.9 : -0.7) + k * 2);
                    if (gone > -0.45) DyeDot(cx + x, cy + (3 + k * 6) * s + Math.Sin(x * 0.12 / s + t + k) * 0.8 * s, (0.5 + 0.3 * gone) * (1 - Math.Abs(x) / (34 * s)) + 0.1, 0xC4CCD8, own);
                }
        }

        void PaintFall(Sky sky, double cx, double cy, double s, double t, double wind, bool own)
        {
            bool large = s > 0.8, snow = sky == Sky.Snow, thin = sky == Sky.Drizzle;
            double lean = Math.Max(0.05, Math.Min(0.7, wind / 45)), top = cy - 2 * s, floor = cy + 29 * s;
            int drops = (thin ? 9 : snow ? 16 : 20) / (large ? 1 : 2), tall = large ? thin ? 3 : 6 : thin ? 2 : 4;
            for (int i = 0; i < drops; i++)
            {
                double u = t * (snow ? 0.28 + i % 4 * 0.05 : thin ? 0.8 : 1.5 + i % 3 * 0.2) + i * 0.618034;
                int round = (int)Math.Floor(u); u -= round;
                double y = top + u * (floor - top), x = cx - 24 * s + Hash(i * 31 + round * 17) % 1000 / 1000.0 * 44 * s + lean * (y - top) * 0.5;
                if (snow)
                {
                    ink = Silver;
                    x += Math.Sin(t * 1.6 + i) * 3 * s;
                    DyeDot(x, y, 1, 0xF4F8FF, own);
                    if (large && i % 2 == 0) for (int k = 0; k < 4; k++) DyeDot(x + (k == 0 ? -1 : k == 1 ? 1 : 0), y + (k == 2 ? -1 : k == 3 ? 1 : 0), 0.5, 0xF4F8FF, own);
                }
                else
                {
                    ink = Glow;
                    for (int j = 0; j < tall; j++) DyeDot(x - lean * 0.5 * j, y - j, 1 - j * 0.14, 0x59A9FF, own);
                    if (large && u > 0.92) { DyeDot(x - 2, floor - 1, 0.7, 0x8CC4FF, own); DyeDot(x + 2, floor - 1, 0.7, 0x8CC4FF, own); }
                }
            }
        }

        void PaintBolt(double x, double y, double s, bool own)
        {
            ink = Hot;
            for (int leg = 0; leg < 4; leg++)
            {
                double nx = x + (leg % 2 == 0 ? -5 : 4) * s, ny = y + 7 * s;
                for (int q = 0; q <= 8; q++) for (int wide = 0; wide < (s > 0.8 ? 2 : 1); wide++) DyeDot(x + (nx - x) * q / 8 + wide, y + (ny - y) * q / 8, 1, 0xFFE66B, own);
                x = nx; y = ny;
            }
        }

        void PaintSun(double cx, double cy, double r, double t, bool own)
        {
            ink = Hot;
            for (int k = 0; k < 12; k++)                    // the rays turn and breathe
            {
                double a = k * Math.PI / 6 + t * 0.25, from = r * 1.25, to = from + r * ((k % 2 == 0 ? 0.6 : 0.38) + Math.Sin(t * 2.2 + k * 1.3) * 0.1);
                for (double q = from; q <= to; q += 0.5)
                {
                    double v = 1 - (q - from) / (to - from) * 0.45;
                    DyeDot(cx + Math.Cos(a) * q, cy + Math.Sin(a) * q, v, 0xFFB52E, own);
                    if (r > 9 && k % 2 == 0 && q < from + 4) DyeDot(cx + Math.Cos(a + 0.06) * q, cy + Math.Sin(a + 0.06) * q, v * 0.8, 0xFFB52E, own);
                }
            }
            int reach = (int)r + 1;
            for (int y = -reach; y <= reach; y++)
                for (int x = -reach; x <= reach; x++)
                {
                    double d = (x * x + y * y) / (r * r);
                    if (d > 1) continue;
                    double far = Math.Sqrt((x + r * 0.3) * (x + r * 0.3) + (y + r * 0.35) * (y + r * 0.35)) / r;      // from the bright spot
                    int g = (int)(232 - 78 * Math.Min(1, far * 0.75)), b = (int)Math.Max(20, 150 - 150 * far);
                    DyeDot(cx + x, cy + y, 1 - 0.18 * d, 0xFF0000 | g << 8 | b, own);
                }
        }

        void PaintMoon(double cx, double cy, double r, bool own)
        {
            ink = Silver;
            int reach = (int)r + 1;
            for (int y = -reach; y <= reach; y++)
                for (int x = -reach; x <= reach; x++)
                {
                    if (x * x + y * y > r * r) continue;
                    double ex = x - r * 0.48, ey = y + r * 0.22;
                    bool lit = ex * ex + ey * ey > r * r * 0.78;
                    bool crater = (x + r * 0.6) * (x + r * 0.6) + (y - r * 0.15) * (y - r * 0.15) < r * r * 0.03 || (x + r * 0.2) * (x + r * 0.2) + (y - r * 0.72) * (y - r * 0.72) < r * r * 0.02;
                    DyeDot(cx + x, cy + y, lit ? crater ? 0.65 : 0.95 : 0.09, 0xF5EFD2, own);
                }
        }

        static readonly double[][] CloudHeads = { new[] { -13.0, 2, 7 }, new[] { -4.0, -4, 10 }, new[] { 8.0, -1, 8 }, new[] { 16.0, 3, 5.5 } };

        // Round heads, a flat foot, light from above.
        void PaintCloud(double cx, double cy, double s, double v, int rgb, bool own)
        {
            ink = Silver;
            int left = (int)Math.Round(cx), up = (int)Math.Round(cy);
            double foot = 8 * s;
            for (int y = (int)(-15 * s); y <= foot; y++)
                for (int x = (int)(-22 * s); x <= 23 * s; x++)
                {
                    double best = -1;
                    foreach (var p in CloudHeads)
                    {
                        double dx = (x - p[0] * s) / (p[2] * s), dy = (y - p[1] * s) / (p[2] * s), d = dx * dx + dy * dy;
                        if (d <= 1) best = Math.Max(best, 0.62 - 0.38 * dy + 0.12 * Math.Sqrt(1 - d));
                    }
                    if (best < 0 && y > 2 * s && x > -15 * s && x < 17 * s) best = 0.45;
                    if (best >= 0) DyeDot(left + x, up + y, Math.Max(0.14, Math.Min(1, best * (1 - 0.35 * Math.Max(0, y) / foot))) * v, rgb, own);
                }
        }

        // It rains outside: then it rains in the landscapes and cities too.
        void SkyOver(Report r, double t, bool own)
        {
            if (r == null || r.Sky < Sky.Drizzle) return;
            bool snow = r.Sky == Sky.Snow;
            double lean = Math.Max(0.1, Math.Min(0.9, r.Wind / 40));
            int count = snow ? 60 : r.Sky == Sky.Drizzle ? 24 : 55;
            for (int i = 0; i < count; i++)
            {
                int near = i % 3;
                double u = t * (snow ? 0.12 + near * 0.05 : 1.1 + near * 0.35) + i * 0.618034;
                int round = (int)Math.Floor(u); u -= round;
                double y = u * 70 - 4, x = Hash(i * 29 + round * 11) % 300 - 36 + lean * y * 0.5 + (snow ? Math.Sin(t * 1.3 + i) * 4 : 0);
                if (snow) { ink = Silver; DyeDot(x, y, 0.5 + near * 0.22, 0xF4F8FF, own); if (near == 2) DyeDot(x + 1, y, 0.5, 0xF4F8FF, own); }
                else { ink = Glow; for (int j = 0; j < 3 + near * 2; j++) DyeDot(x - lean * 0.5 * j, y - j, 0.35 + near * 0.15 - j * 0.04, 0x7DB8F0, own); }
            }
            ink = Glow;
        }
    }
}
