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
            double f = lat * Rad, l = (lon - p.Lon) * Rad, c = p.Lat * Rad, r = GlobeR * height * p.Zoom;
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
            double big = GlobeR * p.Zoom;
            int reach = (int)Math.Ceiling(big) + 2;
            for (int py = -reach; py <= reach; py++)
                for (int px = -reach; px <= reach; px++)
                {
                    double far = Math.Sqrt(px * px + py * py) / big;
                    if (far > 1)
                    {
                        if (far < 1.08) { ink = Glow; DyeDot(GlobeX + px, GlobeY + py, (1.08 - far) / 0.08 * 0.4, 0x5AA8FF, own); }        // the air around it
                        continue;
                    }
                    double x = px / big, y = -py / big, z = Math.Sqrt(1 - Math.Min(1, far * far));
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

        static double Eased(double k) { k = Math.Max(0, Math.Min(1, k)); return k * k * (3 - 2 * k); }

        void TripScreen(Frame f)
        {
            var p = f.Trip;
            if (p == null) return;
            bool own = f.OwnColors;
            Globe(p, f.Time, own);
            double x, y;
            Trail(p, own);
            foreach (var s in Deck.AllStops)                // the cities; those in the passport glow brighter
                if (OnGlobe(s.Lat, s.Lon, p, 1, out x, out y))
                {
                    bool been = p.Stamped != null && p.Stamped.Contains(s.City);
                    ink = Hot; DyeDot(x, y, been ? 0.95 : 0.5, been ? 0xFFB648 : 0xC09060, own);
                }
            if (!p.Spinning && p.Plane && !p.Landed && p.From != null) Flight(p, f.Time, own);
            if (p.Landed && OnGlobe(p.To.Lat, p.To.Lon, p, 1, out x, out y))
            {
                ink = Hot;
                double ring = f.Time % 1.4 / 1.4;
                if (ring < 0.6) for (int i = 0; i < 40; i++) DyeDot(x + Math.Cos(i * Math.PI / 20) * ring * 8, y + Math.Sin(i * Math.PI / 20) * ring * 8, 1 - ring, 0xFF5040, own);
                // a new song or station goes out from the city in waves
                bool station = p.StationFor <= p.SongFor;
                double wave = station ? p.StationFor : p.SongFor;
                if (p.LandedFor > 0.6)
                    for (int k = 0; k < 3; k++)
                    {
                        double age = wave - k * 0.22;
                        if (age < 0 || age > 1.1) continue;
                        double r = 3 + age * 12;
                        for (int i = 0; i < 56; i++) DyeDot(x + Math.Cos(i * Math.PI / 28) * r, y + Math.Sin(i * Math.PI / 28) * r * 0.8, (1 - age / 1.1) * 0.8, station ? 0xFF5040 : 0xFFD060, own);
                    }
                for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) DyeDot(x + i, y + j, 1, i == 0 && j == 0 ? 0xFFFFFF : 0xFF5040, own);
            }
            const int left = 74;
            // a new state: the panel opens from its middle line like a shutter
            double open = p.Rolling ? 1 : Eased(p.StateFor / 0.35);
            if (open < 1) { clipLeft = left - 3; clipTop = (int)(32 - 33 * open); clipFoot = (int)Math.Ceiling(32 + 33 * open); }
            Panel(f, p, left);
            clipLeft = 0; clipTop = 0; clipFoot = H;
            if (open < 1)
            {
                ink = Hot;
                Rect(left - 3, Math.Max(0, (int)(32 - 33 * open)), W - left + 2, 1, 0.7f);
                Rect(left - 3, Math.Min(H - 1, (int)Math.Ceiling(32 + 33 * open)), W - left + 2, 1, 0.7f);
            }
            if (p.Landed && p.NewStamp && p.LandedFor < 3.4) Stamp(p, own);
            ink = Glow;
        }

        // Where the trip went: thin golden ways between the last places, the older the fainter.
        void Trail(TripPicture p, bool own)
        {
            var t = p.Trail;
            if (t == null || t.Length < 2) return;
            ink = Hot;
            for (int n = 0; n + 1 < t.Length; n++)
            {
                double v = 0.14 + 0.3 * (n + 1) / (t.Length - 1), lat, lon, x, y;
                int steps = (int)Math.Max(12, Apart(t[n], t[n + 1]) * 1.2);
                for (int i = 0; i <= steps; i++)
                {
                    if (i % 3 != 0) continue;
                    Along(t[n], t[n + 1], i / (double)steps, out lat, out lon);
                    if (OnGlobe(lat, lon, p, 1 + 0.06 * Math.Sin(i * Math.PI / steps), out x, out y)) DyeDot(x, y, v, 0xFFD060, own);
                }
            }
        }

        void Panel(Frame f, TripPicture p, int left)
        {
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
                if (p.Plane && p.From != null) Route(f, p, left, city, land);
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
                PaintSky(p.Report.Sky, p.Report.Night, 220, 24, 0.36, f.Time, f.OwnColors, p.Report.Wind);
                end = 208;
            }
            ink = Silver;
            var name = Text(city, 18, true);
            if (name.W > end - left) name = Text(city, 13, true);
            Reveal(name, left, name.H > 20 ? 10 : 13, p.LandedFor, end);
            ink = Glow; Rect(left, 35, 180, 1, 0.35f);
            int top = clipTop, foot = clipFoot;
            if (p.Station != null)
            {
                int from = left, right = 253;
                if (p.Star) { ink = Hot; Label("*", left, 41, 1f); from += 8; }
                if (p.StationCount > 1)                     // which one of how many
                {
                    var c = Pixel(p.StationAt + "/" + p.StationCount);
                    ink = Glow; Blit(c, 254 - c.W, 40, 0.6f, 0, W);
                    right = 254 - c.W - 5;
                }
                // ▲ brings the one before from above, ▼ the next one from below
                double k = p.StationBefore != null ? Eased(p.StationFor / 0.4) : 1;
                clipTop = Math.Max(top, 36); clipFoot = Math.Min(foot, 48);
                ink = Silver;
                if (k < 1) Marquee(Plain(p.StationBefore), 11, true, from, 35 - (int)Math.Round(k * 12) * p.StationWay, right - from, (float)(0.95 * (1 - k)), 0);
                Marquee(Plain(p.Station), 11, true, from, 35 + (int)Math.Round((1 - k) * 12) * p.StationWay, right - from, 0.95f, p.StationFor);
                clipTop = top; clipFoot = foot;
            }
            // the keys stay in sight: at the start, while there is no song and now and then
            bool hint = p.Song == null || p.LandedFor < 7 || p.LandedFor % 45 > 40;
            if (hint) { ink = Hot; Marquee(Lang.T("▲▼ station   ◀▶ city   Enter = spin|▲▼ Sender   ◀▶ Stadt   Enter = drehen"), 10, false, left, 49, 253 - left, 0.8f, 0); }
            else
            {
                // a new song rolls up from below, bright at first
                double k = Eased(p.SongFor / 0.5);
                clipTop = Math.Max(top, 48); clipFoot = Math.Min(foot, H);
                ink = Glow;
                if (k < 1 && !string.IsNullOrEmpty(p.SongBefore)) Marquee(Plain(p.SongBefore), 10, false, left, 49 - (int)Math.Round(k * 14), 253 - left, (float)(0.85 * (1 - k)), 0);
                Marquee(Plain(p.Song), 10, false, left, 49 + (int)Math.Round((1 - k) * 14), 253 - left, (float)(0.85 + 0.15 * Math.Max(0, 1 - p.SongFor)), p.SongFor);
                clipTop = top; clipFoot = foot;
            }
            ink = Glow;
        }

        // On the way: where to, how far, and a small plane along the line from here to there.
        void Route(Frame f, TripPicture p, int left, string city, string land)
        {
            ink = Silver;
            var name = Text(city, 18, true);
            if (name.W > 253 - left) name = Text(city, 13, true);
            Reveal(name, left, 12, p.StateFor, W);
            double km = Apart(p.From, p.To) * 111.2;
            double hours = Math.Round((p.To.Clock() - p.From.Clock()).TotalHours * 2) / 2;
            string far = km.ToString("#,0", System.Globalization.CultureInfo.GetCultureInfo("de-DE")) + " km" + (hours == 0 ? "" : "   " + (hours > 0 ? "+" : "") + hours.ToString("0.#", CultureOf.Plain) + " h");
            ink = Glow; Blit(Text(land + "   " + far, 10, false), left, 34, 0.8f, left, W);
            double way = p.Way * p.Way * (3 - 2 * p.Way);
            int a = Label(p.From.Code, left, 54, 0.8f) + 5, b = 253 - Pixel(p.To.Code).W - 5;
            LabelRight(p.To.Code, 253, 54, 0.8f);
            int at = a + (int)Math.Round((b - a) * way);
            for (int i = a; i <= b; i++) if (i < at ? i % 2 == 0 : i % 4 == 0) { ink = i < at ? Silver : Glow; Set(i, 57, i < at ? 0.8f : 0.4f); }
            ink = Silver;                                                   // the little plane, nose to the right
            foreach (var d in new[] { 0, 1, 2, 3, 4, 5 }) Set(at - 3 + d, 57, 1f);
            Set(at, 55, 1f); Set(at, 56, 1f); Set(at, 58, 1f); Set(at, 59, 1f); Set(at - 1, 54, 1f); Set(at - 1, 60, 1f);
            Set(at - 3, 56, 1f); Set(at - 3, 58, 1f);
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

        void Flight(TripPicture p, double t, bool own)
        {
            double way = p.Way * p.Way * (3 - 2 * p.Way), lat, lon, x, y;
            Func<double, double> high = part => 1 + 0.16 * Math.Sin(part * Math.PI);
            // the way still to go: faint dashes
            ink = Hot;
            for (int i = 0; i <= 90; i++)
            {
                double part = i / 90.0;
                if (part < way || i % 4 > 1) continue;
                Along(p.From, p.To, part, out lat, out lon);
                if (OnGlobe(lat, lon, p, high(part), out x, out y)) DyeDot(x, y, 0.32, 0xFFD060, own);
            }
            // the contrail: bright behind the plane, fading towards home
            ink = Silver;
            for (int i = 0; i <= 120; i++)
            {
                double part = way * i / 120;
                Along(p.From, p.To, part, out lat, out lon);
                if (OnGlobe(lat, lon, p, high(part), out x, out y)) DyeDot(x, y, 0.3 + 0.7 * Math.Pow(i / 120.0, 1.6), 0xE8F0FF, own);
            }
            double ax, ay, bx, by, sx, sy;
            Along(p.From, p.To, way, out lat, out lon);
            OnGlobe(lat, lon, p, high(way), out ax, out ay);
            bool ground = OnGlobe(lat, lon, p, 1, out sx, out sy);
            double next = way < 0.99 ? way + 0.01 : way - 0.01, plat, plon;
            Along(p.From, p.To, next, out plat, out plon);
            OnGlobe(plat, plon, p, high(next), out bx, out by);
            double dx = (bx - ax) * (way < 0.99 ? 1 : -1), dy = (by - ay) * (way < 0.99 ? 1 : -1), d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 0.001) { dx = 1; dy = 0; } else { dx /= d; dy /= d; }
            double size = 0.7 + 0.5 * Math.Sin(way * Math.PI);           // it climbs and comes nearer, then goes down again
            if (ground && way > 0.03 && way < 0.97) Plane(sx + 1.5 * size, sy + 2.5 * size, dx, dy, size * 0.9, 0.05, 0x000000, own);       // its shadow on the land
            Plane(ax, ay, dx, dy, size, 1, 0xFFFFFF, own);
            if (t * 1.6 % 1 < 0.25) { ink = Hot; DyeDot(ax + (-dx * 2 - dy * 5.5) * size, ay + (-dy * 2 + dx * 5.5) * size, 1, 0xFF3030, own); }        // the light on a wing
            ink = Glow;
        }

        // A plane seen from above: body, swept wings, tail. dx, dy = where the nose points.
        void Plane(double x, double y, double dx, double dy, double s, double v, int rgb, bool own)
        {
            ink = Silver;
            Action<double, double, double, double> line = (u0, w0, u1, w1) => {
                int n = (int)(Math.Max(Math.Abs(u1 - u0), Math.Abs(w1 - w0)) * s * 2.5) + 1;
                for (int k = 0; k <= n; k++)
                {
                    double u = u0 + (u1 - u0) * k / n, w = w0 + (w1 - w0) * k / n;
                    DyeDot(x + (dx * u - dy * w) * s, y + (dy * u + dx * w) * s, v, rgb, own);
                }
            };
            line(-4.5, 0, 5, 0);
            for (double k = 0; k <= 1; k += 0.2) { line(1.4 - 1.9 * k, 0, -2, 5.5); line(1.4 - 1.9 * k, 0, -2, -5.5); }
            line(-3.2, 0, -5, 2.4); line(-3.2, 0, -5, -2.4);
        }
    }

    static class CultureOf { public static readonly System.Globalization.CultureInfo Plain = System.Globalization.CultureInfo.InvariantCulture; }
}
