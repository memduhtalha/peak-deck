# Housings of cloth and wood, none of them with metal: denim with leather, birch plywood, billiard cloth with mahogany.
from functools import lru_cache
from scipy.ndimage import gaussian_filter1d, map_coordinates
from scipy.signal import fftconvolve
from looks import *
noise, room = S.noise, S.room


def hash_(i, seed):                # one random number per whole number
    return np.random.default_rng(seed).random(4096).astype(np.float32)[np.mod(i, 4096).astype(int)]


def strip(way, total, across, seed, long_, thin):
    """Grain that runs along an edge: way 0..total, across in dots; long_ and thin: size of its features."""
    n, m = int(total * K), 160
    g = np.random.default_rng(seed).normal(0, 1, (m, n)).astype(np.float32)
    g = gaussian_filter1d(gaussian_filter1d(g, long_ * K, axis=1, mode='wrap'), thin * 2, axis=0, mode='wrap')
    g = (g - g.mean()) / g.std()
    return map_coordinates(g, [np.mod(across * 2 + 20, m), np.mod(way * K, n)], order=1, mode='grid-wrap').astype(np.float32)


def flat(d, width, edge, blur=0.8):   # a flat bar with rounded edges
    a = np.clip(np.minimum(d, width - d) / edge, 0, 1)
    nx, ny, _ = F.slope(gaussian_filter(np.sqrt(np.maximum(1 - (1 - a) ** 2, 0)) * edge * .8, blur))
    return nx, ny


def along(d, at):                  # like S.around, but every point is first led straight to the line at this distance
    cx, cy = W / 2, H / 2
    turn, far = np.linspace(-np.pi, np.pi, 3600), np.linspace(0, np.hypot(W, H) / 2, 2400)
    px, py = cx + np.cos(turn)[:, None] * far, cy + np.sin(turn)[:, None] * far
    inside = map_coordinates(d, [py * K, px * K], order=1, mode='constant', cval=-99) > at
    last = gaussian_filter1d(far[np.maximum(0, inside.shape[1] - 1 - np.argmax(inside[:, ::-1], axis=1))], 3, mode='wrap')
    way = np.concatenate([[0], np.cumsum(np.hypot(np.diff(cx + np.cos(turn) * last), np.diff(cy + np.sin(turn) * last)))])
    gy, gx = np.gradient(d, 1.0 / K)
    go = np.clip(at - d, -20, 20) / np.maximum(gx * gx + gy * gy, .25)
    return np.interp(np.arctan2(Y + go * gy - cy, X + go * gx - cx), turn, way).astype(np.float32), way[-1]


def way_of(d, at, part):           # the way along a ring or a long edge
    if part == 'knob' or part == 'top' or part == 'key':
        r = np.arctan2(Y - F.KNOB[1], X - F.KNOB[0])
        return (r + np.pi) * 85, 2 * np.pi * 85
    return along(d, at)


def stitches(pic, d, at, way, total, step, length, thick, colour, seed=5):
    """A row of stitches at distance at from the edge."""
    s = total / round(total / step)
    k, mid = np.floor(way / s), (np.mod(way / s, 1) - .5) * s
    off = d - at - mid * .10
    far = np.hypot(np.maximum(np.abs(mid) - length / 2 + thick, 0), off)
    thread = np.clip((thick - far) * K * .8 + .5, 0, 1)
    pit = np.clip(1.5 - np.hypot(np.abs(mid) - s / 2, d - at), 0, 1)
    under = np.exp(-(np.maximum(far - thick, 0) / 1.5) ** 2)
    pic = pic * (1 - .42 * under - .45 * pit * (1 - under))[..., None]
    _, ny, _ = F.slope(gaussian_filter(np.sqrt(np.maximum(thick ** 2 - np.minimum(far, thick) ** 2, 0)), .5))
    twist = .90 + .16 * np.sin((mid + off * 1.4) * 2 * np.pi / 2.1)
    tone = (.84 + .22 * hash_(k, seed)) * twist * (1 - .38 * ny)
    return pic * (1 - thread)[..., None] + (np.asarray(colour, np.float32) * tone[..., None]) * thread[..., None]


# ---------- denim, natural leather ----------
@lru_cache(None)
def denim(warm=0):
    p = 2.0
    x, y = X + .55 * noise(46, 90, 201), Y + .55 * noise(90, 40, 202)
    i, j = np.floor(x / p), np.floor(y / p)
    fx, fy = x / p - i, y / p - j
    k = np.mod(i + j, 4)
    weft = k == 0                                                    # every fourth crossing shows the white weft
    long_ = np.mod(y / p + i, 4)                                     # 1..4 along the blue thread that lies on top
    hump = np.sin(np.clip((long_ - 1) / 3, 0, 1) * np.pi)
    slub = gaussian_filter1d(noise(2.6, 26, 203), 14, axis=0); slub /= slub.std()
    dye = .53 + .20 * (hash_(i, 204) - .5) + .085 * slub + .035 * noise(120, 70, 205)
    blue_ = dye * (.70 + .36 * hump) * (1 - .30 * (2 * fx - 1) ** 2)
    pale = (.62 + .12 * hash_(j, 206)) * (1 - .45 * (2 * fy - 1) ** 2) * (1 - .35 * (2 * fx - 1) ** 2)
    a = S.colours(blue_, [(0, (.014, .022, .048)), (.3, (.050, .082, .160)), (.55, (.120, .182, .305)), (.8, (.27, .36, .50)), (1.1, (.56, .64, .74))])
    b = np.array([.60, .66, .74], np.float32) * pale[..., None]
    m = gaussian_filter(weft.astype(np.float32), .6)[..., None]
    fuzz = noise(1.2, 1.2, 207)
    return a * (1 - m) + b * m + (.010 * fuzz)[..., None]


@lru_cache(None)
def hide():                        # fine grain of vegetable-tanned leather, about 1
    a, b = noise(3.6, 3.0, 211), noise(1.8, 1.8, 212)
    h = .55 * np.minimum(np.abs(a), .6) + .16 * b
    nx, ny, _ = F.slope(gaussian_filter(h, .9))
    pore = np.clip(noise(1.5, 1.5, 214) - 1.5, 0, 1)
    return 1 - .30 * ny - .12 * nx + .045 * noise(60, 40, 213) - .16 * pore


V_ = (Y - F.BODY[1]) / (F.BODY[3] - F.BODY[1])                       # 0 top, 1 bottom of the housing


class Denim(Look):
    under = .3
    en, de = 'Denim', 'Jeansstoff'
    lines = '#D08A4A'
    grip, lip = .65, .15
    ink, knob_ink = rgb(.13, .055, .022), rgb(.93, .88, .78)
    tan, saddle, thread = rgb(.70, .495, .325), rgb(.43, .235, .125), rgb(.90, .56, .26)

    def front(self):
        d = box(*F.BODY, 178, 138, 0.055) - 17
        way, total = along(d, 7)
        light = .60 + .60 * room(30) + .14 * np.exp(-((V_ - .30) / .5) ** 2) - .10 * smooth(.3, 1, V_)
        rope = strip(way + d * 1.2, total, d * .2, 221, 3.2, 3)       # the hem is worn where it lies double
        worn = smooth(14.5, 12, d) * (.18 + .15 * rope) - .22 * np.exp(-((d - 14.8) / 1.5) ** 2)
        c = denim() * (light + worn)[..., None] + (np.clip(worn, 0, 1) * .10)[..., None]
        if W > 1000:
            for at in (4.4, 10.2): c = stitches(c, d, at, way, total, 9.6, 7.9, .95, self.thread, int(at))
        return c * (1 - .30 * np.exp(-np.maximum(d, 0) / 5) * smooth(.5, .9, V_))[..., None]

    def frame(self, d, width, part):    # a strap of saddle leather, matt, with dark cut edges
        nx, ny = flat(d, width, {'body': 6, 'window': 5.5, 'knob': 12}.get(part, 4), 1.1)
        if part == 'key': return satin(self.tan * hide()[..., None], *normals(d, width), gloss=.05, tight=.35, depth=.45)
        pic = full(self.saddle) * (hide() ** 1.25)[..., None]
        if part == 'window' and W > 1000:
            way, total = along(d, 7.2)
            pic = stitches(pic, d, 7.2, way, total, 9.6, 7.6, 1.05, self.thread, 11)
        pic = satin(pic, nx, ny, gloss=.075, tight=.34, depth=.42)
        burnt = np.exp(-np.minimum(np.maximum(d, 0), np.abs(width - d)) / 1.3) if part != 'knob' else np.exp(-np.maximum(d, 0) / 1.5)
        return pic * (1 - .45 * burnt)[..., None]

    def lip_(self, t): return full(rgb(1, .78, .56)) * ramp(t, [(0, .02), (.5, .07), (.93, .26), (1, .36)])[..., None]

    def top(self, c, ang, r):       # a button covered with the same cloth
        dome = 1.02 - .30 * (Y - F.KNOB[1]) / 60 - .42 * smooth(44, 62, r) * (.4 + .6 * smooth(-40, 50, Y - F.KNOB[1]))
        pic = denim() * dome[..., None]
        pic = stitches(pic, 60 - r, 10, (ang + np.pi) * 50, 2 * np.pi * 50, 8.6, 7.0, 1.05, self.thread, 9)
        return pic * (1 - .35 * np.exp(-np.maximum(c, 0) / 1.6))[..., None]

    def cap(self, c, t, arch, cx, cy, half, name, down):
        v = ramp(t, [(-1, .60), (-.4, .78), (1, .92)]) if down else ramp(arch, [(-1, 1.22), (-.4, 1.10), (.3, 1.0), (1, .80)])
        v = v - .30 * np.exp(-np.maximum(c, 0) / 1.4)
        if half > 14: v = v - .16 * np.exp(-((c - 3.2) / .8) ** 2) + .07 * np.exp(-((c - 4.6) / .8) ** 2)     # creased line along the edge
        return self.tan * rgb(1.10, 1.14, 1.18) * (hide() ** .75 * v)[..., None]


# ---------- birch plywood ----------
@lru_cache(None)
def birch():
    heart = 210 + 40 * np.sin(X / 330 + 1.0)
    f = np.sqrt(((Y - heart) / 26) ** 2 + ((X - 860) / 250) ** 2 + .5) + .40 * noise(520, 70, 301) + .07 * noise(200, 12, 302)
    saw = np.mod(f * .95, 1)
    ring = saw ** 3 * smooth(1, .88, saw)
    fine = gaussian_filter1d(np.random.default_rng(303).normal(0, 1, X.shape).astype(np.float32), 26 * K, axis=1); fine /= fine.std()
    dash = gaussian_filter1d((np.random.default_rng(304).random((H * K, W * K)) > .9988).astype(np.float32), 2.6 * K, axis=1)
    dash = np.clip(gaussian_filter1d(dash, .6, axis=0) * 15, 0, 1)
    silk = noise(26, 120, 305) * .5 + noise(60, 200, 306) * .5        # shimmer across the grain
    v = .80 - .21 * ring + .026 * fine - .17 * dash + .035 * silk
    return S.colours(v, [(0, (.34, .19, .09)), (.35, (.60, .40, .23)), (.6, (.79, .615, .425)), (.8, (.895, .755, .580)), (1.05, (.97, .87, .73))])


class Birch(Look):
    en, de = 'Birch Plywood', 'Birkensperrholz'
    lines = '#1F5A60'
    grip, lip = .55, .2
    ink, knob_ink = rgb(.96, .91, .80), 'dark'
    key = rgb(.035, .215, .230)

    def front(self):
        d = box(*F.BODY, 178, 138, 0.055) - 17
        low = 1 - .30 * np.exp(-np.maximum(d, 0) / 4) * smooth(.5, .9, V_)
        return birch() * low[..., None] * (.60 + .48 * room(20) + .05 * smooth(.9, .1, V_))[..., None] + (.045 * S.lacquer())[..., None]

    def plies(self, d, width, part):
        n = 5
        way, total = way_of(d, width / 2, part)
        u = d / width * n
        i, f = np.floor(u), u - np.floor(u)
        dark = np.mod(i, 2) == 1
        end = strip(way, total, d, 311, .55, .6); lng = strip(way, total, d, 312, 22, .5)
        a = rgb(.90, .75, .56) * (1 + .05 * lng)[..., None]
        b = rgb(.47, .285, .155) * (1 + .15 * end)[..., None]
        m = np.where(dark, 1, 0).astype(np.float32)
        m = gaussian_filter(m, .5)[..., None]
        glue = np.exp(-(np.minimum(f, 1 - f) * width / n / .42) ** 2)
        return (a * (1 - m) + b * m) * (1 - .30 * glue)[..., None]

    def frame(self, d, width, part):
        if part in ('key', 'knob'): return satin(self.key * (1.25 if part == 'key' else 1.1), *normals(d, width), gloss=.20, tight=.2, depth=.75)
        if part == 'top': return satin(rgb(.85, .69, .50), *normals(d, width), gloss=.14, depth=.5)
        nx, ny = flat(d, width, 5)
        return satin(self.plies(d, width, part), nx, ny, gloss=.12, tight=.2, depth=.50)

    def top(self, c, ang, r):       # turned from the solid, slightly hollow
        dish = 1.0 - .20 * smooth(-60, 60, F.KNOB[1] - Y) - .25 * np.exp(-np.maximum(c, 0) / 1.6)
        return birch() * rgb(1.0, .97, .93) * dish[..., None]

    def cap(self, c, t, arch, cx, cy, half, name, down):
        v = ramp(t, [(-1, .50), (-.3, .72), (1, .98)]) if down else ramp(arch, [(-1, 1.75), (-.45, 1.25), (.2, 1.0), (1, .74)])
        v = v - .35 * np.exp(-np.maximum(c, 0) / 1.3)
        shine = (.05 if down else .13) * np.exp(-((t + .74) / .16) ** 2) * np.exp(-((X - cx) / (half * 1.6)) ** 4)
        return full(self.key) * (v * (1 + .03 * noise(1.5, 1.5, 321)))[..., None] + shine[..., None]


# ---------- billiard cloth, mahogany ----------
@lru_cache(None)
def baize():
    r = np.random.default_rng(401)
    f = np.full(X.shape, -9, np.float32)
    for n in range(13):              # short fibres in all directions, lying on each other
        a = np.pi * (n + r.random() * .6) / 13
        q = np.arange(-9, 10); qx, qy = np.meshgrid(q, q)
        ker = np.exp(-((qx * np.sin(a) - qy * np.cos(a)) / .6) ** 2 - ((qx * np.cos(a) + qy * np.sin(a)) / 3.6) ** 2)
        g = fftconvolve(r.normal(0, 1, X.shape).astype(np.float32), ker.astype(np.float32), mode='same')
        f = np.maximum(f, g / g.std())
    f = (f - f.mean()) / f.std()
    nap = gaussian_filter1d(noise(40, 5, 402), 40, axis=1); nap /= nap.std()
    f = f - gaussian_filter(f, 9)
    return 1 + .085 * f + .018 * noise(5, 4, 403) + .022 * nap


@lru_cache(None)
def mahogany(part, width):
    d = box(14, 8, 884, 281 if part == 'window' else F.BODY[3], 46) if W < 1000 else {'body': lambda: box(*F.BODY, 178, 138, 0.055), 'window': lambda: box(*F.BEZEL, 64, None, 0.03), 'knob': lambda: disc(*F.KNOB, 96)}[part]()
    way, total = way_of(d, width / 2, part)
    v = .50 + .13 * strip(way, total, d, 411, 40, .9) + .07 * strip(way, total, d, 412, 14, .45) + .06 * strip(way, total, d * .2, 413, 12, 4)
    pore = strip(way, total, d, 414, 5, .35)
    v = v - .16 * np.clip(pore - 1.3, 0, 1)
    return S.colours(v, [(0, (.070, .020, .012)), (.3, (.170, .054, .030)), (.55, (.320, .115, .060)), (.8, (.45, .195, .110)), (1.1, (.60, .33, .20))]), way, total


class Baize(Look):
    under = .35
    en, de = 'Billiard Cloth', 'Billardtuch'
    lines = '#E6D8B4'
    grip, lip = .7, .2
    bone = rgb(.925, .865, .735)

    def front(self):
        t = (.46 + .52 * room(34) + .16 * np.exp(-((V_ - .25) / .45) ** 2) - .10 * smooth(.45, 1, V_)) * baize()
        return S.colours(t, [(0, (.0, .020, .013)), (.3, (.004, .080, .050)), (.6, (.010, .185, .108)), (.9, (.040, .325, .190)), (1.1, (.11, .45, .29))])

    def frame(self, d, width, part):
        nx, ny = flat(d, width, 5.5 if part != 'knob' else 11)
        if part in ('key', 'top'): return satin(rgb(.17, .055, .032), *normals(d, width), gloss=.45, tight=.12, depth=.6)
        pic, way, total = mahogany(part, width)
        if part == 'body' and W > 1000:          # the marks of the table, let into the wood
            s = total / round(total / 118)
            m = (np.mod(way / s + .28, 1) - .5) * s
            mark = np.clip((1 - np.abs(m) / 6.2 - np.abs(d - 8.5) / 3.5) * 5, 0, 1)
            rim = np.clip((1.22 - np.abs(m) / 6.2 - np.abs(d - 8.5) / 3.5) * 5, 0, 1)
            pic = pic * (1 - .6 * rim)[..., None] * (1 - mark)[..., None] + self.bone * mark[..., None]
        if part == 'window' and W > 1000:
            line = np.clip(1.15 - np.abs(d - 9.6) * 1.5, 0, 1)[..., None]
            pic = pic * (1 - line) + self.bone * .82 * line
        return satin(pic, nx, ny, gloss=.34, tight=.09, depth=.50)

    def top(self, c, ang, r):
        x, y = (X - F.KNOB[0]) / 60, (Y - F.KNOB[1]) / 60
        dome = 1.02 - .17 * y - .20 * np.clip(r / 60, 0, 1) ** 4 - .30 * np.exp(-np.maximum(c, 0) / 1.8)
        lamp = smooth(.86, .82, np.hypot(x, y)) * smooth(-.36, -.40, y - .22 * x * x) * ramp(y, [(-.9, .55), (-.4, .16)])
        return self.bone * dome[..., None] + (lamp * .5)[..., None]

    def cap(self, c, t, arch, cx, cy, half, name, down):
        eight = name == 'play'
        self.ink = rgb(.95, .90, .78) if eight else 'dark'           # one black ball among the ivory ones
        base = rgb(.022, .020, .020) if eight else self.bone
        v = ramp(t, [(-1, .62), (-.4, .78), (1, .94)]) if down else ramp(arch, [(-1, 1.06), (0, 1.0), (.5, .92), (1, .74)])
        v = v - .30 * np.exp(-np.maximum(c, 0) / 1.5)
        q = ((X - cx) / half) ** 2
        lamp = smooth(1.5, 2.6, c) * smooth(-.24, -.32, t - .10 * np.minimum(q, 1.4)) * ramp(t, [(-1, 1), (-.3, .35)])
        return base * v[..., None] + (lamp * ((.08 if down else .30) if eight else (.05 if down else .22)))[..., None]


LOOKS = {'denim': Denim, 'birch': Birch, 'baize': Baize}
