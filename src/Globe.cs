// The globe of the world trip: real coasts, and day and night where they are at this moment.
using System;
using System.IO;

namespace RetroDeck
{
    public partial class Oel
    {
        const double Rad = Math.PI / 180;
        const int GlobeX = 35, GlobeY = 32, GlobeR = 29;
        static byte[] earth;                    // 360 x 180 bits, see tools/earth.py

        static bool Land(double lat, double lon)
        {
            if (earth == null)
                using (var stream = typeof(Oel).Assembly.GetManifestResourceStream("earth.bin"))
                using (var copy = new MemoryStream()) { stream.CopyTo(copy); earth = copy.ToArray(); }
            int x = ((int)Math.Floor(lon + 180) % 360 + 360) % 360, y = Math.Max(0, Math.Min(179, (int)(90 - lat))), i = y * 360 + x;
            return (earth[i >> 3] >> (i & 7) & 1) != 0;
        }

        // Degrees between two places.
        public static double Apart(Stop a, Stop b)
        {
            return Math.Acos(Math.Max(-1, Math.Min(1, Math.Sin(a.Lat * Rad) * Math.Sin(b.Lat * Rad) + Math.Cos(a.Lat * Rad) * Math.Cos(b.Lat * Rad) * Math.Cos((a.Lon - b.Lon) * Rad)))) / Rad;
        }

        // A point on the shortest way from a to b.
        public static void Along(Stop a, Stop b, double part, out double lat, out double lon)
        {
            double d = Apart(a, b) * Rad;
            if (d < 0.001) { lat = b.Lat; lon = b.Lon; return; }
            double u = Math.Sin((1 - part) * d) / Math.Sin(d), v = Math.Sin(part * d) / Math.Sin(d);
            double x = u * Math.Cos(a.Lat * Rad) * Math.Cos(a.Lon * Rad) + v * Math.Cos(b.Lat * Rad) * Math.Cos(b.Lon * Rad);
            double y = u * Math.Cos(a.Lat * Rad) * Math.Sin(a.Lon * Rad) + v * Math.Cos(b.Lat * Rad) * Math.Sin(b.Lon * Rad);
            double z = u * Math.Sin(a.Lat * Rad) + v * Math.Sin(b.Lat * Rad);
            lat = Math.Atan2(z, Math.Sqrt(x * x + y * y)) / Rad; lon = Math.Atan2(y, x) / Rad;
        }

        // Where a place is on the display; false = on the far side.
        static bool OnGlobe(double lat, double lon, TripPicture p, double height, out double x, out double y)
        {
            double f = lat * Rad, l = (lon - p.Lon) * Rad, c = p.Lat * Rad, r = GlobeR * height;
            x = GlobeX + r * Math.Cos(f) * Math.Sin(l);
            y = GlobeY - r * (Math.Sin(f) * Math.Cos(c) - Math.Cos(f) * Math.Sin(c) * Math.Cos(l));
            return Math.Sin(f) * Math.Sin(c) + Math.Cos(f) * Math.Cos(c) * Math.Cos(l) > 0;
        }

        void Globe(TripPicture p, double t, bool own)
        {
            for (int i = 0; i < 34; i++)                    // the stars pass by behind it
            {
                double x = ((Hash(i * 7 + 1) % 80 - p.Lon * 80 / 360) % 80 + 80) % 80, y = Hash(i * 13 + 2) % 64;
                ink = Silver; DyeDot(x - 4, y, 0.25 + 0.3 * Math.Abs(Math.Sin(t * (0.5 + i % 4 * 0.3) + i)), 0xC8D4F0, own);
            }
            var now = DateTime.UtcNow;
            double tilt = -23.44 * Math.Cos(2 * Math.PI / 365 * (now.DayOfYear + 10)) * Rad, noon = (12 - now.TimeOfDay.TotalHours) * 15;      // where the sun stands
            double sc = Math.Sin(p.Lat * Rad), cc = Math.Cos(p.Lat * Rad), st = Math.Sin(tilt), ct = Math.Cos(tilt);
            for (int py = -GlobeR - 2; py <= GlobeR + 2; py++)
                for (int px = -GlobeR - 2; px <= GlobeR + 2; px++)
                {
                    double far = Math.Sqrt(px * px + py * py) / GlobeR;
                    if (far > 1)
                    {
                        if (far < 1.08) { ink = Glow; DyeDot(GlobeX + px, GlobeY + py, (1.08 - far) / 0.08 * 0.4, 0x5AA8FF, own); }        // the air around it
                        continue;
                    }
                    double x = px / (double)GlobeR, y = -py / (double)GlobeR, z = Math.Sqrt(1 - Math.Min(1, far * far));
                    double lat = Math.Asin(Math.Max(-1, Math.Min(1, z * sc + y * cc))), lon = p.Lon + Math.Atan2(x, z * cc - y * sc) / Rad, deg = lat / Rad;
                    int land = (Land(deg + 0.6, lon - 0.6) ? 1 : 0) + (Land(deg - 0.6, lon + 0.6) ? 1 : 0) + (Land(deg, lon) ? 1 : 0);
                    double light = Math.Max(0, Math.Min(1, (Math.Sin(lat) * st + Math.Cos(lat) * ct * Math.Cos((lon - noon) * Rad)) * 4 + 0.5));
                    double edge = 0.55 + 0.45 * z;
                    if (land >= 2)
                    {
                        bool ice = deg > 72 || deg < -62 || deg > 60 && lon > -55 && lon < -20;
                        bool sand = deg > 14 && deg < 32 && Turn(lon) > -16 && Turn(lon) < 60 || deg < -18 && deg > -31 && Turn(lon) > 118 && Turn(lon) < 145;
                        ink = Silver;
                        DyeDot(GlobeX + px, GlobeY + py, edge * (0.42 + 0.56 * light), light < 0.3 ? 0x8FA2CC : ice ? 0xF0F6FF : sand ? 0xE6C878 : 0x6CCB66, own);
                    }
                    else
                    {
                        ink = Glow;
                        double glint = light * Math.Pow(Math.Max(0, -x * 0.45 + y * 0.5 + z * 0.74), 24) * 0.5;          // the sun on the water
                        DyeDot(GlobeX + px, GlobeY + py, edge * (0.15 + 0.31 * light) + glint, 0x3C92FF, own);
                    }
                }
            ink = Glow;
        }

        static double Turn(double lon) { return (lon % 360 + 540) % 360 - 180; }

        void TripScreen(Frame f)
        {
            var p = f.Trip;
            if (p == null) return;
            bool own = f.OwnColors;
            Globe(p, f.Time, own);
            double x, y;
            var now = DateTime.UtcNow;
            foreach (var s in Deck.AllStops)                // the cities, at night they are lit
                if (OnGlobe(s.Lat, s.Lon, p, 1, out x, out y)) { ink = Hot; DyeDot(x, y, 0.8, 0xFFB648, own); }
            if (!p.Spinning && p.Plane && !p.Landed && p.From != null) Flight(p, own);
            if (p.Landed && OnGlobe(p.To.Lat, p.To.Lon, p, 1, out x, out y))
            {
                ink = Hot;
                double ring = f.Time % 1.4 / 1.4;
                if (ring < 0.6) for (int i = 0; i < 40; i++) DyeDot(x + Math.Cos(i * Math.PI / 20) * ring * 8, y + Math.Sin(i * Math.PI / 20) * ring * 8, 1 - ring, 0xFF5040, own);
                for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) DyeDot(x + i, y + j, 1, i == 0 && j == 0 ? 0xFFFFFF : 0xFF5040, own);
            }
            const int left = 74;
            if (p.Spinning || p.Rolling)
            {
                ink = Silver; Label(Lang.T("WORLD TRIP|WELTREISE"), left, 3, 0.95f);
                ink = Glow; LabelRight(Lang.T("PASSPORT |PASS ") + p.Stamps + "/" + p.Total, 253, 3, 0.8f);
                ink = Silver;
                float bright = p.Rolling ? (float)(0.35 + 0.6 * p.Roll * p.Roll) : 0.35f;       // it gets clearer as it slows down
                Blit(Text(Lang.T(p.To.Land), 18, true), left, 17, bright, left, W);
                if (p.Rolling) { ink = Glow; Label(Lang.T("WHERE WILL IT STOP?|WO HÄLT SIE AN?"), left, 53, 0.9f); }
                else { ink = f.Blink ? Hot : Glow; Label(Lang.T("ENTER OR CLICK = STOP|ENTER ODER KLICK = ANHALTEN"), left, 53, 1f); }
                ink = Glow;
                return;
            }
            string city = Lang.T(p.To.City), land = Lang.T(p.To.Land);
            if (!p.Landed)
            {
                ink = Glow; Label(Lang.T(p.Plane ? "ON THE WAY TO|UNTERWEGS NACH" : "WHERE WILL IT STOP?|WO HÄLT SIE AN?"), left, 3, 0.9f);
                if (p.Plane) { ink = Silver; Blit(Text(city, 20, true), left, 15, 0.95f, left, W); ink = Glow; Blit(Text(land, 11, false), left, 41, 0.8f, left, W); }
                else { ink = Silver; for (int i = 0; i < 3; i++) Rect(left + i * 9, 30, 4, 4, (int)(f.Time * 5) % 3 == i ? 1f : 0.3f); }
                ink = Glow;
                return;
            }
            var time = p.To.Clock();
            ink = Glow; Label(land.ToUpperInvariant(), left, 3, 0.9f);
            ink = Hot; LabelRight(time.ToString("HH:mm", CultureOf.Plain), 253, 3, 1f);
            if (time.Date != DateTime.Today) { ink = Glow; LabelRight(Lang.T(time.Date > DateTime.Today ? "TOMORROW|MORGEN" : "YESTERDAY|GESTERN"), 219, 3, 0.7f); }
            int end = 253;
            if (p.Report != null)
            {
                var m = Pixel(Warm(p.Report.Degrees, f.Fahrenheit));
                ink = Silver; Blit(m, 254 - m.W, 21, 0.95f, 0, W);
                PaintSky(p.Report.Sky, p.Report.Night, 220, 24, 0.36, f.Time, own, p.Report.Wind);
                end = 208;
            }
            ink = Silver;
            var name = Text(city, 18, true);
            if (name.W > end - left) name = Text(city, 13, true);
            Reveal(name, left, name.H > 20 ? 10 : 13, p.LandedFor, end);
            ink = Glow; Rect(left, 35, 180, 1, 0.35f);
            if (p.Station != null)
            {
                int from = left;
                if (p.Star) { ink = Hot; Label("*", left, 41, 1f); from += 8; }
                ink = Silver; Marquee(Plain(p.Station), 11, true, from, 35, 253 - from, 0.95f, p.LandedFor);
            }
            // the keys stay in sight: at the start, while there is no song and now and then
            bool hint = p.Song == null || p.LandedFor < 7 || p.LandedFor % 45 > 40;
            if (hint) { ink = Hot; Marquee(Lang.T("▲▼ station   ◀▶ city   Enter = spin|▲▼ Sender   ◀▶ Stadt   Enter = drehen"), 10, false, left, 49, 253 - left, 0.8f, 0); }
            else if (p.Song != null) { ink = Glow; Marquee(Plain(p.Song), 10, false, left, 49, 253 - left, 0.85f, p.LandedFor); }
            if (p.NewStamp && p.LandedFor < 3.4) Stamp(p, own);
            ink = Glow;
        }

        // A new city: the stamp comes down on the globe.
        void Stamp(TripPicture p, bool own)
        {
            double age = p.LandedFor, size = age < 0.22 ? 2.4 - 1.4 * age / 0.22 : 1, fade = age > 2.8 ? Math.Max(0, 1 - (age - 2.8) / 0.6) : 1;
            double r = 19 * size;
            ink = Hot;
            for (int i = 0; i < 90; i++)
            {
                double a = i * Math.PI / 45;
                DyeDot(GlobeX + Math.Cos(a) * r, GlobeY + Math.Sin(a) * r, 0.95 * fade, 0xFF4A3A, own);
                if (i % 2 == 0) DyeDot(GlobeX + Math.Cos(a) * (r - 2.5 * size), GlobeY + Math.Sin(a) * (r - 2.5 * size), 0.7 * fade, 0xFF4A3A, own);
            }
            if (size > 1.05) return;
            var word = Text(Lang.T("NEW|NEU"), 11, true);
            var count = Pixel(p.Stamps + "/" + p.Total);
            Clearing(word, GlobeX - word.W / 2, GlobeY - word.H + 1, 1);
            Blit(word, GlobeX - word.W / 2, GlobeY - word.H + 1, (float)fade, 0, W);
            Blit(count, GlobeX - count.W / 2, GlobeY + 3, (float)(0.9 * fade), 0, W);
        }

        // The name of the city comes up dot by dot from the left.
        void Reveal(Mask m, int x, int y, double age, int right) { Blit(m, x, y, 0.98f, x, Math.Min(right, x + (int)(age * 160))); }

        void Flight(TripPicture p, bool own)
        {
            double way = p.Way * p.Way * (3 - 2 * p.Way), lat, lon, x, y, ax = 0, ay = 0, bx = 0, by = 0;
            ink = Hot;
            for (int i = 0; i <= 60; i++)
            {
                double part = i / 60.0;
                Along(p.From, p.To, part, out lat, out lon);
                if (OnGlobe(lat, lon, p, 1 + 0.12 * Math.Sin(part * Math.PI), out x, out y) && (part <= way ? i % 2 == 0 : i % 5 == 0)) DyeDot(x, y, part <= way ? 0.9 : 0.4, 0xFFD060, own);
            }
            Along(p.From, p.To, way, out lat, out lon); OnGlobe(lat, lon, p, 1 + 0.12 * Math.Sin(way * Math.PI), out ax, out ay);
            Along(p.From, p.To, Math.Min(1, way + 0.02), out lat, out lon); OnGlobe(lat, lon, p, 1 + 0.12 * Math.Sin(way * Math.PI), out bx, out by);
            double dx = bx - ax, dy = by - ay, d = Math.Max(0.001, Math.Sqrt(dx * dx + dy * dy));
            dx /= d; dy /= d;
            ink = Silver;
            for (double s = -4; s <= 4; s += 0.5) DyeDot(ax + dx * s, ay + dy * s, 1, 0xFFFFFF, own);                       // body, wings, tail
            for (double s = -4; s <= 4; s += 0.5) DyeDot(ax - dy * s - dx * Math.Abs(s) * 0.5, ay + dx * s - dy * Math.Abs(s) * 0.5, 1, 0xFFFFFF, own);
            for (double s = -2; s <= 2; s += 0.5) DyeDot(ax - dx * 4 - dy * s, ay - dy * 4 + dx * s, 1, 0xFFFFFF, own);
            ink = Glow;
        }
    }

    static class CultureOf { public static readonly System.Globalization.CultureInfo Plain = System.Globalization.CultureInfo.InvariantCulture; }
}
