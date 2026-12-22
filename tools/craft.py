# Three dark housings of craft and technology: charred wood in oiled oak, black lacquer with painted fireflies,
# fluted black glass with a neon tube. No metal anywhere.
# light(i), i = 0..2: only the extra light of a housing, (rgb, alpha), to be laid over the picture and faded in and out.
from functools import lru_cache
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter1d
from looks import *
from cloth import strip, flat, along, way_of, hash_
noise = S.noise
MINI = W < 1000


def bump(v, at, wide): return np.exp(-((v - at) / wide) ** 2)


def rim():                         # distance to the edge of the front, 0 where the frame ends
    return box(*F.BODY, 46) - 10.5 if MINI else box(*F.BODY, 178, 138, .055) - 17


def free():                        # where the front can be seen: not under frame, display, knob or keys
    m = cover(rim() - .5)
    if MINI: return m * (1 - cover(box(14, 8, 884, 281, 46) - 22))
    m = m * (1 - cover(box(*F.BEZEL, 64, None, .03) + 1)) * (1 - cover(disc(*F.KNOB, 96) + 4))
    for _, x, y, r in F.ROUND: m = m * (1 - cover(disc(x, y, r) + (2.2 if r < 14 else 3.8)))
    for _, a, b, q, s in F.PILLS: m = m * (1 - cover(box(a, b, q, s, (s - b) / 2) + 3.8))
    return m


def layer(light):                  # light on black as colour and alpha
    light = np.clip(light, 0, 1) * free()[..., None]
    a = light.max(axis=2)
    return light / np.maximum(a, 1e-4)[..., None], a


# ---------- charred wood, oiled oak ----------
@lru_cache(None)
def scales(seed=7):
    """Burnt wood breaks into blocks along the grain: distance to the next crack, and random numbers per block."""
    y = Y + 5.0 * noise(260, 50, seed) + 1.6 * noise(60, 22, seed + 1)
    x = X + 3.4 * noise(34, 26, seed + 2) + 1.1 * noise(8, 7, seed + 3) + .10 * Y
    g = np.random.default_rng(seed)
    rows = np.cumsum(np.concatenate([[-60], g.choice([8, 12, 16, 22, 29], 80, p=[.14, .20, .26, .24, .16]) * g.uniform(.9, 1.1, 80)]))
    i = np.clip(np.searchsorted(rows, y.ravel(), side='right') - 1, 0, len(rows) - 2).reshape(X.shape)
    up, low = y - rows[i], rows[i + 1] - y
    split = np.cumsum(np.concatenate([[-60], np.clip(g.lognormal(2.95, .32, 200), 11, 42)]))      # cracks across run through several rows
    keep = np.ones(len(split), bool)
    left, right, col = np.zeros_like(X), np.zeros_like(X), np.zeros_like(X)
    for r in range(i.min(), i.max() + 1):
        m = i == r
        tall = rows[r + 1] - rows[r]
        keep = np.where(g.random(len(split)) < .55, keep, g.random(len(split)) < np.clip(.95 - tall / 60, .4, .9))
        cuts = np.concatenate([[-90], split[keep] + g.normal(0, 1.0, keep.sum())])
        lean = x[m]
        c = np.clip(np.searchsorted(cuts, lean, side='right') - 1, 0, len(cuts) - 2)
        left[m], right[m], col[m] = lean - cuts[c], cuts[c + 1] - lean, c
    one = (i * 131 + col).astype(int)
    return np.minimum(up, low), np.minimum(left, right), one, y


class Charred(Look):
    en, de = 'Charred Wood', 'Verkohltes Holz'
    ink, lines, grip, lip, seam, ring, under = rgb(.90, .80, .64), '#B98A55', .35, .12, .012, .03, .35

    def front(self):
        a, b, one, y = scales()
        r1, r2, r3 = hash_(one, 1), hash_(one, 2), hash_(one, 3)
        deep = .45 + .75 * hash_(one // 131, 4)                         # some cracks along the grain are only fine
        cut = .9 + 1.0 * hash_(one, 5)
        pillow = 2.3 * smooth(0, 5.5, a / deep) + 3.4 * np.sqrt(np.clip(b / cut / 7, 0, 1))
        ridge = gaussian_filter1d(np.sin(y * 2.1 + 1.2 * noise(300, 9, 21)) + .8 * noise(60, 1.6, 22), 5 * K, axis=1)
        h = pillow + .20 * ridge + (r1 - .5) * .16 * a + .10 * noise(3, 1.6, 23)
        nx, ny, _ = F.slope(gaussian_filter(h, .7))
        ny, nx = ny + (r2 - .5) * .22, nx + (r3 - .5) * .22             # every block glimmers for itself
        crack = np.maximum(smooth(1.1 * deep, .1, a), smooth(.85 * cut, .1, b))
        room = .45 + .75 * S.room(24)
        base = (.052 + .020 * (r1 - .5)) * (1 - .8 * ny)
        sheen = .21 * bump(ny + .25 * nx, -.36, .20) + .05 * bump(ny, -.10, .22)
        silk = 1 + .16 * gaussian_filter1d(noise(4, 1.0, 24), 8 * K, axis=1) * 2
        t = (base + sheen * silk * (.6 + .7 * r3)) * room * (1 - .92 * crack) * (1 - .35 * smooth(3.2, .4, np.minimum(a, b)))
        warm = np.clip(noise(120, 40, 25) * .5 + .2, 0, 1)[..., None]
        return t[..., None] * (rgb(.97, 1.0, 1.07) * (1 - warm) + rgb(1.10, .99, .90) * warm)

    def oak(self, d, width, part):
        way, total = way_of(d, width / 2, part)
        ring = strip(way + 0, total, d * .55, 31, 60, 2.4)
        fine, pore = strip(way, total, d, 32, 24, .4), strip(way, total, d, 33, 3.2, .35)
        v = .54 + .13 * ring + .08 * fine - .15 * np.clip(pore - .9, 0, 1.4)
        return S.colours(v, [(0, (.050, .026, .014)), (.3, (.140, .078, .042)), (.55, (.300, .180, .098)), (.8, (.45, .295, .170)), (1.1, (.60, .42, .26))])

    def frame(self, d, width, part):
        if part in ('key', 'top'): return self.clay(d, width)
        nx, ny = flat(d, width, {'knob': 12}.get(part, 5.5), 1.0)
        pic = self.oak(d, width, part)
        inside = d / width if part != 'window' else 1 - d / width       # singed on the side that touches the fire
        burn = smooth(.50, 1.0, inside + .045 * noise(16, 9, 34)) if part != 'knob' else smooth(.6, 1, inside)
        pic = pic * (1 - burn[..., None] * rgb(.80, .88, .93))
        return satin(pic, nx, ny, gloss=.15, tight=.20, depth=.55)

    def clay(self, d, width): return satin(rgb(.050, .048, .047), *normals(d, width), gloss=.26, tight=.18, depth=.6)

    def lip_(self, t): return full(rgb(1, .82, .62)) * ramp(t, [(0, .015), (.5, .04), (.93, .15), (1, .22)])[..., None]

    def top(self, c, ang, r):         # turned across the grain: the rings of a branch, burnt and brushed
        cx, cy = F.KNOB
        x, y = X - cx - 7, Y - cy + 5
        q = np.hypot(x, y * 1.05) + 1.3 * noise(40, 40, 35) + .5 * noise(9, 9, 36)
        saw = np.mod(q / 5.4 + .5 * np.sin(q / 17), 1)
        h = 1.1 * smooth(0, .75, saw) * smooth(1, .86, saw)
        a = np.arctan2(y, x)
        split = np.zeros_like(X)
        for at, far, wide in ((.6, 60, 1.6), (2.35, 48, 1.1), (3.9, 60, 1.3), (5.2, 40, .9)):
            off = np.abs(np.angle(np.exp(1j * (a - at - .05 * np.sin(q / 7))))) * q
            split = np.maximum(split, smooth(wide * np.clip(q / far, .1, 1) + .4, .1, off) * smooth(17, 24, q) * smooth(far + 6, far - 8, q))
        nx, ny, _ = F.slope(gaussian_filter(h - split, .6))
        t = (.060 - .10 * ny - .03 * nx + .10 * bump(ny + .2 * nx, -.34, .16)) * (1.05 - .35 * (Y - cy) / 60) * (1 - .85 * split) * (1 + .06 * noise(1.6, 1.6, 37))
        calm = smooth(17, 23, np.hypot(X - cx, (Y - cy) * 1.7))          # quiet behind the lettering
        t = t * calm + .045 * (1 - calm)
        return (t * (1 - .5 * np.exp(-np.maximum(c, 0) / 1.6)))[..., None] * rgb(1.04, 1, .96)

    def cap(self, c, t, arch, cx, cy, half, name, down):    # unglazed black stoneware
        v = ramp(t, [(-1, .12), (-.5, .30), (.2, .62), (1, 1.25)]) if down else ramp(arch, [(-1, 2.5), (-.7, 1.75), (-.2, 1.15), (.4, .95), (1, .80)])
        v = v * (1 - .45 * np.exp(-np.maximum(c, 0) / 1.3)) * (1 + .045 * noise(1.5, 1.5, 38))
        return full(rgb(.068, .065, .063)) * v[..., None]


# ---------- black lacquer, painted ----------
def brush(lines, up=2):
    """Tapering strokes: points of a curve and width; returns coverage and, for the shade, which part is wet paint."""
    m = Image.new('L', (W * K * up, H * K * up), 0)
    p = ImageDraw.Draw(m)
    s = K * up
    for pts, wide in lines:
        t = np.linspace(0, 1, 60)[:, None]
        q = pts[0] * (1 - t) ** 3 + 3 * pts[1] * t * (1 - t) ** 2 + 3 * pts[2] * t * t * (1 - t) + pts[3] * t ** 3
        go = np.gradient(q, axis=0); go /= np.maximum(np.hypot(*go.T), 1e-6)[:, None]
        n = np.column_stack([-go[:, 1], go[:, 0]])
        w = wide * (np.clip(t * 5 + .35, 0, 1) * (1 - t ** 2.2) + .05) / 2
        p.polygon([tuple(v) for v in np.concatenate([q + n * w, (q - n * w)[::-1]]) * s], fill=255)
    return np.asarray(m.resize((W * K, H * K), Image.BOX), np.float32) / 255


class Fireflies(Look):
    en, de = 'Fireflies', 'Glühwürmchen'
    ink, lines, grip, lip, seam, ring, under = rgb(.93, .86, .74), '#B2402A', .30, .16, .010, .03, .5
    red, glow = rgb(.52, .060, .024), rgb(.86, .92, .34)
    # x, y, direction, size, group
    flies = ((71, 118, -.5, 1.0, 0), (80, 252, -1.9, .8, 1), (57, 303, -.9, 1.0, 2), (262, 326, -.4, .8, 0), (556, 331, .25, .9, 1), (356, 407, .1, .8, 2), (786, 329, -.5, .85, 2),
             (1182, 166, -2.4, 1.0, 1), (1146, 222, -1.0, .9, 0), (1190, 306, -2.0, 1.0, 2), (1012, 405, -.2, .8, 0))

    @lru_cache(None)
    def paint(self):
        g = np.random.default_rng(12)
        back, near = [], []
        if MINI: self.flies = ((168, 287, -.5, .8, 0), (420, 284, .3, .8, 1), (603, 343, .1, .75, 2), (806, 287, -.4, .8, 1))
        def tuft(x, y, n, tall, lean, spread, into, wide):
            for _ in range(n):
                a, h = lean + g.normal(0, spread), tall * g.uniform(.45, 1.05)
                foot = np.array([x + g.normal(0, 9), y])
                tip = foot + np.array([np.sin(a), -np.cos(a)]) * h
                hang = np.array([np.sign(a + 1e-3) * h * g.uniform(.05, .28), h * g.uniform(.0, .20)])
                into.append(((foot, foot + np.array([np.sin(a * .3), -np.cos(a * .3)]) * h * .4, foot + (tip - foot) * .8 + np.array([0, -h * .06]), tip + hang), wide * g.uniform(.6, 1.15)))
        low = F.BODY[3] + 6
        for x, n, tall, lean in ((44, 8, 85, .35), (850, 9, 90, -.4)) if MINI else ((60, 9, 210, -.12), (108, 9, 190, .10), (232, 4, 105, .75), (1172, 11, 330, -.10), (1125, 9, 220, -.16), (1062, 5, 120, -.75)):
            tuft(x, low, n, tall, lean, .16, near, 2.5)
            tuft(x + 12, low, n, tall * 1.05, lean, .24, back, 1.9)
        hair = []                                                     # plumes of silver grass
        for foot, mid, tip, long_, side in () if MINI else (((1170, low), (1172, 300), (1160, 128), 28, -1), ((1150, low), (1168, 330), (1180, 212), 24, 1), ((1120, low), (1130, 350), (1143, 262), 22, 1),
                                            ((92, low), (70, 330), (66, 236), 21, -1), ((130, low), (112, 350), (88, 286), 21, -1)):
            foot, mid, tip = (np.array(v, float) for v in (foot, mid, tip))
            tip2 = tip + np.array([side * long_ * .45, long_ * .25])
            curve = lambda t: foot * (1 - t) ** 3 + 3 * mid * t * (1 - t) ** 2 + 3 * tip * t * t * (1 - t) + tip2 * t ** 3
            hair.append(((foot, mid, tip, tip2), 1.5))
            for k in range(64):
                t = .60 + .40 * k / 63
                p0, go = curve(t), curve(min(t + .01, 1.0)) - curve(t - .01)
                a = np.arctan2(go[1], go[0]) + (1 if k % 2 else -1) * g.uniform(.12, .42)
                h = long_ * (.55 + .75 * np.sin(np.pi * min(1, (k + 8) / 66))) * g.uniform(.7, 1.1)
                p1 = p0 + np.array([np.cos(a), np.sin(a)]) * h * .5
                hair.append(((p0, p0 + (p1 - p0) * .6, p1, p1 + np.array([side * h * .32, h * .22])), .95))
        return brush(back), brush(near), brush(hair)

    def fly(self):
        """Painted beetles: body, collar, and the lamp at the tail."""
        body, neck, tail = np.zeros_like(X), np.zeros_like(X), np.zeros_like(X)
        for x, y, a, s, _ in self.flies:
            u, v = (X - x) * np.cos(a) + (Y - y) * np.sin(a), -(X - x) * np.sin(a) + (Y - y) * np.cos(a)
            egg = lambda at, l, w: cover((1 - np.hypot((u - at * s) / (l * s), v / (w * s))) * w * s)
            wing = egg(0, 6.0, 2.9)
            body = np.maximum(body, wing * (1 - .75 * cover(.35 - np.abs(v)) * (u < 3 * s)))
            for side in (-1, 1): body = np.maximum(body, cover(.32 - np.abs(v - side * (.5 * s + .35 * (u - 6 * s)))) * (u > 6 * s) * (u < 11 * s))
            neck, tail = np.maximum(neck, egg(5.2, 1.7, 2.2)), np.maximum(tail, egg(-5.4, 2.0, 2.1))
        return body, neck, tail

    def front(self):
        t = S.room(26)
        rgb_ = full(rgb(.0125, .0095, .0085)) * (.6 + .8 * t)[..., None] + (.040 * gaussian_filter(S.lacquer(), 5 * K))[..., None] * rgb(1, .95, .90)
        if MINI and F.BODY[3] < 300: return rgb_       # only a slim frame: no room for a picture
        back, near, hair = self.paint()
        body, neck, tail = self.fly()
        far = np.clip((F.BODY[3] - Y) / (330 if not MINI else 120), 0, 1)                    # thinner paint towards the tips
        worn = .86 + .16 * noise(26, 26, 41) + .10 * noise(2.2, 2.2, 42)
        pic = rgb_ * (1 - back * .8)[..., None] + (back * .8 * worn * (.7 + .5 * t))[..., None] * rgb(.135, .030, .018)
        _, ny, _ = F.slope(gaussian_filter(near * 1.6, .7))
        shade = worn * (.62 + .55 * t) * (1 - .55 * ny)
        pic = pic * (1 - near)[..., None] + (near * shade)[..., None] * (self.red * (1 - .45 * far)[..., None])
        ash = hair * (.75 + .25 * worn) * (.55 + .6 * t)
        pic = pic * (1 - hair * .9)[..., None] + (ash * .9)[..., None] * rgb(.46, .37, .28)
        pic = pic * (1 - .55 * gaussian_filter(body, 3) * (1 - body))[..., None]
        for m, c in ((body, rgb(.30, .22, .15)), (neck, rgb(.46, .075, .035)), (tail, rgb(.72, .74, .42))):
            _, ny, _ = F.slope(gaussian_filter(m * 1.8, .8))
            pic = pic * (1 - m)[..., None] + (m * (1 - .9 * ny))[..., None] * c
        return pic + self.shine(None, .19)

    def shine(self, group, much):      # the light of the beetles, also on the grass around them
        lamp, halo = np.zeros_like(X), np.zeros_like(X)
        for x, y, a, s, g in self.flies:
            if group is not None and g != group: continue
            r = np.hypot(X - x + 6 * s * np.cos(a), Y - y + 6 * s * np.sin(a)) / s
            lamp += np.exp(-(r / 2.5) ** 2)
            halo += .40 * np.exp(-(r / 6.5) ** 2) + .23 * np.exp(-(r / 17) ** 1.5) + .08 * np.exp(-r / 28)
        grass = .20 * self.paint()[0] + .75 * self.paint()[1] + .9 * self.paint()[2]
        return much * (lamp[..., None] * rgb(1, .98, .66) + halo[..., None] * self.glow * (.62 + 1.1 * grass)[..., None])

    def light(self, i): return layer(self.shine(i, 1.0))

    def cinnabar(self, d, width, part):   # dark translucent lacquer over red: the red shows where it lies thin
        nx, ny = normals(d, width)
        v = ny + .2 * nx
        thin = .30 + .50 * bump(v, -.42, .30) + .75 * bump(v, .62, .24) + .05 * noise(60, 40, 43)
        shine = .46 * bump(v, -.60, .085) + .05 * bump(v, .88, .07) + .10 * bump(np.abs(nx), .74, .10) * (1 - np.abs(ny)) + .05 * smooth(-.62, -.4, v) * smooth(.1, -.35, v)
        shine = gaussian_filter(shine * smooth(.4, 1.8, d), .4 * K)
        return self.red * rgb(.80, .74, .74) * thin[..., None] + rgb(.010, .005, .004) + shine[..., None] * rgb(1, .93, .90)

    def frame(self, d, width, part):
        if part in ('body', 'top'): return self.cinnabar(d, width, part)
        c = satin(rgb(.024, .017, .015), *normals(d, width), gloss=.42 if part != 'key' else .30, tight=.10, depth=.5)
        if part == 'window':
            line = np.clip(1.0 - np.abs(d - width * .72) * 1.3, 0, 1)[..., None]       # one drawn line
            c = c * (1 - line) + self.red * .9 * line
        return c

    def lip_(self, t): return full(rgb(1, .80, .70)) * ramp(t, [(0, .02), (.5, .05), (.93, .17), (1, .26)])[..., None]

    def top(self, c, ang, r):
        x, y = (X - F.KNOB[0]) / 60, (Y - F.KNOB[1]) / 60
        far = np.clip(r / 60, 0, 1)
        thin = .40 + .10 * smooth(-1, 1, -y) + .75 * far ** 7 * smooth(-.9, .7, y) + .03 * noise(50, 50, 47)
        base = full(self.red * .80) * thin[..., None] + rgb(.008, .004, .004)
        dome = 1.0 - .45 * np.exp(-np.maximum(c, 0) / 1.8)
        lamp = smooth(.88, .83, np.hypot(x, y)) * smooth(-.44, -.50, y - .22 * x * x) * ramp(y, [(-.9, .11), (-.45, .03)])
        return base * dome[..., None] + lamp[..., None]

    def cap(self, c, t, arch, cx, cy, half, name, down):
        q = ((X - cx) / half) ** 2
        v = ramp(t, [(-1, .4), (0, .8), (1, 1.6)]) if down else ramp(arch, [(-1, 2.6), (-.5, 1.6), (.2, 1.1), (1, 1.5)])
        v = v * (1 - .5 * np.exp(-np.maximum(c, 0) / 1.3))
        lamp = smooth(1.2, 2.4, c) * smooth(-.30, -.38, t - .10 * np.minimum(q, 1.4)) * ramp(t, [(-1, .15), (-.35, .045)])
        base = self.red * .36 if name == 'play' else rgb(.030, .021, .018)
        return base * (v * (.75 if name == 'play' else 1))[..., None] + (lamp * (.25 if down else 1))[..., None]


# ---------- fluted black glass, neon ----------
class Neon(Look):
    en, de = 'Neon Glass', 'Neonglas'
    ink, lines, grip, lip, seam, ring, under = rgb(.91, .89, 1.0), '#8A7CC4', .28, .12, .010, .03, .5
    tone, pale, at = rgb(.47, .30, 1.0), rgb(.90, .86, 1.0), 5.6 if not MINI else 5.9      # argon: lavender, nearly white in the middle

    def __init__(self):
        d = rim()
        self.d = d
        # three tubes, one after the other round the edge
        px, py = X, Y
        if MINI: parts, self.caps = [px < W * .34, (px >= W * .34) & (px < W * .67), px >= W * .67], np.zeros_like(X)
        else:
            low = py > 250
            parts = [(px < 330) & ~(low & (px > 252)), low & (px > 252) & (px < 968), (px > 968) & (py > 106)]
            end = lambda v, half: cover(half - np.abs(v))
            gy, gx = np.gradient(d, 1.0 / K)
            at = np.argmin(np.abs(d - self.at) + 9 * np.abs(py - 104) + 999 * (px < 1100))          # the upper end on the right, cut square
            up = (px - px.flat[at]) * -gy.flat[at] + (py - py.flat[at]) * gx.flat[at]
            up = up if gx.flat[at] > 0 else -up
            near = np.hypot(px - px.flat[at], py - py.flat[at]) < 70
            parts[2] = (px > 968) & (py > 80) & ((up > 0) | ~near)
            self.caps = np.maximum(np.maximum(end(px - 252, 9), end(px - 968, 9)) * low, end(up, 8) * near)   # black sleeves over their ends
        self.parts = [p.astype(np.float32) * (1 - self.caps) for p in parts]
        line = np.abs(d - self.at)
        self.line = line
        self.glows = []
        for p in self.parts:
            src = p * smooth(2.4, 1.2, line)
            self.glows.append(sum(a * gaussian_filter(src, s * K) * s for s, a in ((3.5, .40), (12, .42), (34, .30), (80, .16))))
        # the shade the front gets at its edge must not dim the tube
        deep, soft, fade, less = (8, 1.4, 3.5, .1) if MINI else (12, 2, 5, .25)
        _, ny, _ = F.slope(gaussian_filter(np.minimum(d, deep), soft))
        self.even = 1 / np.clip(1 + np.exp(-np.maximum(d, 0) / fade) * (.9 * ny - less), .35, 2)[..., None]
        self.all = sum(self.glows)
        gy, gx = np.gradient(gaussian_filter(np.log(self.all + .004), 2 * K))
        n = np.maximum(np.hypot(gx, gy), 1e-5)
        self.to = gx / n, gy / n                    # where the light comes from

    def flutes(self):                 # upright half rounds pressed into the glass, a smooth border around them
        p = 11.0
        f = np.mod(X / p, 1) * 2 - 1
        flat_ = smooth(10.5, 13, self.d)
        return f * flat_, flat_

    def surface(self, glow):          # what the glass sends back of this light
        f, on = self.flutes()
        toward = self.to[0] * .62
        spot = bump(f, toward, .20) * 1.15 + .16 * smooth(-.9, .9, f * np.sign(self.to[0]))
        smooth_ = .30 + .55 * np.exp(-np.maximum(self.line - 2.4, 0) / 2.2)
        k = glow * (spot * on + smooth_ * (1 - on))
        return k[..., None] * self.tone * rgb(1, .92, .95) + (np.clip(k - .22, 0, 1) * .6)[..., None] * (self.pale - self.tone)

    def tube(self, part, much):       # the gas is brightest in the middle of the tube
        core = smooth(2.3, 1.7, self.line) * part
        heart = np.exp(-(self.line / 1.0) ** 2) * part
        return much * (core[..., None] * self.tone * .92 + heart[..., None] * (self.pale - self.tone * .85))

    def front(self):
        f, on = self.flutes()
        t = S.room(20)
        lamp = S.lacquer()
        ribs = (.012 + .085 * bump(f, -.42, .13) * (.25 + gaussian_filter(lamp, 9 * K)) + .020 * bump(f, .60, .12)) * (.5 + .8 * t)
        v = on * ribs * (1 - .7 * smooth(.86, 1, np.abs(f))) + (1 - on) * (.012 + .05 * lamp)
        v = v * (1 - .75 * smooth(4.4, 2.6, self.line))                              # the groove the tube lies in
        pic = v[..., None] * rgb(1, .98, 1.03)
        for part, glow in zip(self.parts, self.glows):
            pic = pic + self.surface(glow) * .26 + self.tube(part, .40) * self.even
        side = (self.d - self.at) / 3.2                                              # the sleeves
        sleeve = self.caps * cover(3.2 - self.line)
        pic = pic * (1 - sleeve)[..., None] + (sleeve * (.016 + .22 * bump(side, -.45, .20) + .05 * bump(side, .6, .2)))[..., None]
        glass_ = smooth(2.5, 1.9, self.line) * np.clip(sum(self.parts), 0, 1)
        return pic + (.22 * glass_ * bump(self.d - self.at, -1.1, .42) * (.4 + .6 * t))[..., None]      # lamp mirrored on the tube itself

    def light(self, i): return layer(self.surface(self.glows[i]) * .50 + self.tube(self.parts[i], .62))

    def frame(self, d, width, part):  # solid smoked glass, polished
        nx, ny = normals(d, width)
        v = ny + .25 * nx
        gloss = {'key': .34, 'body': .55, 'window': .50}.get(part, .5)
        c = rgb(.030, .027, .030) * (.55 + .5 * smooth(0, .8, v))[..., None]
        gloss = gloss * gaussian_filter(smooth(.4, 1.8, d), .5 * K)                  # no light on the very last dot of the edge
        c = c + (gloss * bump(v, -.60, .09) + .07 * gloss * smooth(-.62, -.4, v) * smooth(.1, -.35, v) + .20 * gloss * bump(v, .86, .07) + .22 * gloss * bump(np.abs(nx), .72, .10) * (1 - np.abs(ny)))[..., None]
        facing = np.clip(nx * self.to[0] + ny * self.to[1], 0, 1)
        k = self.all * {'body': .20, 'key': .60}.get(part, .15 if MINI else .62) * (1.5 * bump(facing, .74, .13) + .22 * facing)
        return c + k[..., None] * self.tone + (np.clip(k - .3, 0, 1) * .5)[..., None] * (self.pale - self.tone)

    def lip_(self, t): return full(rgb(1, .90, .92)) * ramp(t, [(0, .02), (.5, .04), (.93, .15), (1, .24)])[..., None]

    def top(self, c, ang, r):
        x, y = (X - F.KNOB[0]) / 60, (Y - F.KNOB[1]) / 60
        far = np.hypot(x, y)
        t = .020 + .012 * y + smooth(.90, .85, far) * smooth(-.42, -.47, y - .20 * x * x) * ramp(y, [(-.9, .16), (-.45, .035)])
        pic = full(rgb(1, .98, 1.02)) * (t * (1 - .5 * np.exp(-np.maximum(c, 0) / 1.6)))[..., None]
        arc = bump(far, .86, .022) * smooth(.75, 0, np.abs(np.angle(np.exp(1j * (ang - 2.75)))) / 1.4)     # the tube, small, in the polished edge
        return pic + (arc * .42)[..., None] * self.tone

    def cap(self, c, t, arch, cx, cy, half, name, down):
        q = ((X - cx) / half) ** 2
        v = ramp(t, [(-1, .008), (0, .016), (1, .045)]) if down else ramp(arch, [(-1, .075), (-.5, .045), (.2, .026), (1, .040)])
        lamp = smooth(1.2, 2.2, c) * smooth(-.30, -.37, t - .10 * np.minimum(q, 1.4)) * ramp(t, [(-1, .16), (-.35, .045)])
        pic = full(rgb(1, .97, 1.0)) * ((v + lamp * (.2 if down else 1)) * (1 - .5 * np.exp(-np.maximum(c, 0) / 1.2)))[..., None]
        k = (smooth(-.1, 1.05, t) ** 2) * (.34 if down else .06)          # pressed: lit from below
        return pic + k[..., None] * self.tone


def save_light(look, name):
    for i in range(3):
        c, a = look.light(i)
        Image.fromarray((np.dstack([np.clip(c, 0, 1), np.clip(a, 0, 1)]) * 255 + .5).astype(np.uint8), 'RGBA').save(F.RENDERS + '/%s-light%d.png' % (name, i), optimize=True)


LOOKS = {'charred': Charred, 'fireflies': Fireflies, 'neon': Neon}
