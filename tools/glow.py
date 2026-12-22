# Three housings of light and glass: basalt with embers, a beach in resin, a sunset in lacquer. No metal anywhere.
from looks import *
from lights import layer, save_light
from scipy.spatial import cKDTree
from scipy.ndimage import gaussian_filter1d
U, V = S.U, S.V
rgb3 = rgb                         # the same, where rgb is already the picture


def cells(size, seed, warp=0.0, rough=0.0, stretch=1.0):
    """Irregular cells: distance to the nearest border in dots, and a random number and a slope per cell."""
    g = np.random.default_rng(seed)
    w, h = W + 200, (H + 200) * stretch
    n = int(w * h / size ** 2)
    pts = np.column_stack([g.random(n) * w - 100, g.random(n) * h - 100 * stretch])
    x, y = X, Y
    if warp: x, y = x + warp * S.noise(size * 1.6, size * 1.6, seed + 1), y + warp * S.noise(size * 1.6, size * 1.6, seed + 2)
    if rough: x, y = x + rough * S.noise(9, 9, seed + 3), y + rough * S.noise(9, 9, seed + 4)
    q = np.column_stack([x.ravel(), y.ravel() * stretch])
    far, at = cKDTree(pts).query(q, k=3, workers=2)
    apart = lambda i: (far[:, i] ** 2 - far[:, 0] ** 2) / (2 * np.maximum(np.hypot(*(pts[at[:, i]] - pts[at[:, 0]]).T), 1e-3))
    edge = np.minimum(apart(1), apart(2)).reshape(X.shape).astype(np.float32)
    one, turn = at[:, 0], g.random(n) * 6.283          # lean: a slope of its own for every cell
    lean = (q[:, 0] - pts[one, 0]) * np.cos(turn[one]) + (q[:, 1] - pts[one, 1]) * np.sin(turn[one])
    return edge, g.random(n)[one].reshape(X.shape).astype(np.float32), lean.reshape(X.shape).astype(np.float32)


def bump(v, at, wide): return np.exp(-((v - at) / wide) ** 2)


def glass(colour, d, width, gloss=.8, deep=.45, gather=.9, blur=.8, tight=.09):
    """A bar of solid glass: a lamp on its upper side, and the light that went through gathers in the lower one."""
    nx, ny = normals(d, width, blur)
    v = ny + .25 * nx
    c = np.asarray(colour, np.float32)
    body = deep + gather * smooth(-.10, .70, v) * smooth(1.08, .72, v) + .5 * deep * smooth(-.1, -.8, v)
    lamp = gloss * bump(v, -.60, tight) + gloss * .12 * smooth(-.62, -.40, v) * smooth(.10, -.35, v)
    side = (gloss * .26 * bump(nx, -.60, .10) + gloss * .14 * bump(nx, .66, .08)) * (1 - np.abs(ny)) ** 2
    shine = gaussian_filter((lamp + side) * smooth(.4, 1.8, d), .5 * K) + gloss * .10 * bump(v, .86, .07)
    return c * body[..., None] + shine[..., None]


# ---------- basalt, broken, with embers in the cracks ----------
class Lava(Look):
    en, de = 'Lava', 'Lava'
    ink, lines, grip, lip, seam, ring = (1.0, .73, .46), '#A29C97', .30, .10, .012, .03

    def __init__(self):
        self.big, self.tone, self.lean = cells(78, 5, 12, 1.8)
        self.near = np.clip(.5 + .5 * S.noise(90, 60, 11), 0, 1)
        spots = sum(a * np.exp(-((X - x) / w) ** 2 - ((Y - y) / h) ** 2) for x, y, w, h, a in
                    ((215, 60, 110, 70, 1.0), (55, 255, 70, 90, .75), (330, 415, 130, 40, .55), (690, 340, 150, 60, .8), (900, 400, 110, 50, .75), (1180, 250, 70, 110, .95), (560, 330, 80, 40, .3)))
        self.heat = np.clip(spots * (.85 + .30 * S.noise(48, 40, 13)), 0, 1.1)
        self.wide = .5 + 1.25 * self.heat * (.45 + self.near)
        self.crack = smooth(self.wide + .8, self.wide * .5, self.big)
        self.fire = self.crack * self.heat
        self.glow = gaussian_filter(self.fire, 9 * K)

    def front(self):
        big, heat, wide = self.big, self.heat, self.wide
        small, tone2, lean2 = cells(25, 9, 4, 1.2)
        # broken stone: every piece leans its own way; worn edges, pores, grain
        h = 4.2 * smooth(0, 6, big) + 1.3 * smooth(0, 2.2, small) * self.near + self.lean * .10 + lean2 * .13 + .50 * S.noise(20, 13, 14) + .36 * S.noise(6, 5, 15) + .30 * S.noise(1.6, 1.6, 16)
        nx, ny, _ = F.slope(gaussian_filter(h, .7))
        pores = np.clip(S.noise(3.6, 3.2, 17) - 2.0, 0, 1)
        t = (.150 + .05 * (self.tone - .5) + .03 * (tone2 - .5) + .012 * S.noise(1.5, 1.5, 18)) * (.50 + .85 * S.room(18)) - .150 * ny - .04 * nx
        t = np.clip(t, .012, 1) * (1 - .75 * np.clip(pores * 1.6, 0, 1)) * (1 - .75 * smooth(3.2, .3, big))
        rgb = t[..., None] * rgb3(1.03, 1.0, .985)
        core = smooth(wide * .8, 0, big) * smooth(.45, 1.0, heat)         # yellow only where a crack is wide and hot
        rgb = rgb * (1 - .9 * self.crack)[..., None]
        rgb = rgb + self.fire[..., None] * rgb3(.98, .25, .04) + (core * .6)[..., None] * rgb3(.15, .80, .30)
        lit = np.clip(1 + 1.6 * ny, .25, 2.2)
        return rgb + (gaussian_filter(self.fire, 2.2 * K) * .36 * lit)[..., None] * rgb3(1, .21, .035) + (self.glow * .34 * lit)[..., None] * rgb3(1, .19, .045)

    def light(self, i):            # a third of the embers flares up
        field = np.stack([S.noise(130, 110, 200 + k) for k in range(3)]) * 2.2
        part = (np.exp(field) / np.exp(field).sum(0))[i]
        fire = self.crack * self.heat ** .7 * part
        core = smooth(self.wide * 1.1, 0, self.big) * smooth(.25, .8, self.heat) * part
        return layer(fire[..., None] * rgb3(1.5, .62, .12) + core[..., None] * rgb3(.5, .75, .28)
                     + (gaussian_filter(fire, 3 * K) * .9)[..., None] * rgb3(1, .24, .04) + (gaussian_filter(fire, 11 * K) * 1.1)[..., None] * rgb3(1, .20, .045))

    def frame(self, d, width, part):
        nx, ny = normals(d, width)
        c = glass(rgb(.088, .066, .066), d, width, gloss=.80 if part != 'key' else .5, deep=.42, gather=.8)
        c = c + bump(ny + .25 * nx, .66, .20)[..., None] * rgb3(.20, .034, .010)                     # obsidian: black, but deep red where light shines through
        return c + (self.glow * (.55 + .35 * np.abs(ny)) * (.9 if part != 'key' else .5))[..., None] * rgb3(1, .24, .05)      # the embers mirrored in it

    def lip_(self, t): return full(rgb(1, .93, .88)) * ramp(t, [(0, .02), (.5, .05), (.93, .16), (1, .26)])[..., None]

    def top(self, c, ang, r):
        y = (Y - F.KNOB[1]) / 60
        t = .045 + .075 * smooth(.5, -1, y) + .006 * S.noise(1.5, 1.5, 21) + .13 * bump(y + .12 * ((X - F.KNOB[0]) / 60) ** 2, -.78, .10)
        return (t * (1 - .5 * np.exp(-np.maximum(c, 0) / 1.6)))[..., None] * rgb3(1.03, 1, .985)

    def cap(self, c, t, arch, cx, cy, half, name, down):
        v = ramp(t, [(-1, .012), (-.4, .025), (1, .07)]) if down else ramp(arch, [(-1, .30), (-.70, .19), (-.2, .095), (.3, .060), (1, .10)])
        cap = (v * (1 - .6 * np.exp(-np.maximum(c, 0) / 1.2)))[..., None] * rgb3(1.03, 1, .985)
        return cap + (smooth(.05, 1.05, t) ** 2)[..., None] * rgb3(.46, .10, .02) if down else cap       # pressed: embers shine in from below


# ---------- a beach from above, cast in clear resin ----------
class Ocean(Look):
    en, de = 'Ocean', 'Ozean'
    ink, lines, grip, lip, seam, ring = (.035, .15, .22), '#DFF3F2', .5, .30, .10, .06

    def out(self): return X - (262 + .55 * (Y - 224) + 26 * S.noise(150, 90, 31) + 7 * S.noise(46, 34, 32))       # out to sea: grows to the right

    def front(self):
        s = self.out()
        sand = .62 + .10 * S.noise(1.4, 1.4, 33) + .07 * S.noise(90, 34, 34) + .05 * bump(np.sin(s / 7.5 + 1.3 * S.noise(70, 50, 40)), 1, .6) + .05 * S.noise(3.5, 3, 35)
        sand = S.colours(sand, [(0, (.60, .47, .34)), (.5, (.83, .71, .55)), (1.1, (.97, .90, .78))])
        wet = smooth(-46, -30, s + 9 * S.noise(60, 50, 36)) * .55 + smooth(-16, -2, s) * .45
        sand = sand * (1 - wet[..., None] * rgb3(.22, .27, .32))
        deep = np.clip(s / 900 + .045 * S.noise(190, 90, 37) + .02 * S.noise(50, 30, 38), 0, 1.1)
        sea = S.colours(deep, [(0, (.62, .87, .82)), (.10, (.32, .77, .76)), (.28, (.07, .58, .65)), (.55, (.02, .36, .52)), (.85, (.012, .19, .37)), (1.1, (.008, .12, .27))])
        ripple = cells(34, 41, 13, 0, 1.3)[0]
        sea = sea * (1 + .16 * np.exp(-ripple / 2.2) * smooth(.55, .05, deep) + .05 * S.noise(30, 9, 39))[..., None]
        clear = smooth(0, 60, s)
        rgb = sand * (1 - clear)[..., None] + sea * clear[..., None]
        foam, milk = self.foam(s)
        rgb = rgb + (.30 * milk * smooth(.9, .2, deep))[..., None] * (rgb3(.86, .98, .97) - rgb)
        under = gaussian_filter(np.roll(foam, (5 * K, 2 * K), (0, 1)), 1.8 * K)       # its shadow on the ground
        rgb = rgb * (1 - .36 * under * (1 - foam))[..., None]
        _, hy, _ = F.slope(gaussian_filter(foam * 1.8, 1.0))
        white = np.clip(.95 - .16 * hy - .10 * np.clip(S.noise(2.6, 2.6, 95) - .9, 0, 1.5) + .012 * S.noise(24, 18, 96), 0, 1)[..., None] * rgb3(.985, 1, 1)
        rgb = rgb * (1 - foam)[..., None] + white * foam[..., None]
        return rgb * (.88 + .20 * (S.room(16) - .4))[..., None] + (.13 * S.lacquer())[..., None]

    def foam(self, s, push=0):     # push: how far the waves have come in
        # foam: a closed edge towards the beach, lace with round holes behind it, milky water below
        web1, web2 = gaussian_filter(cells(20, 51, 8, .8)[0], 1.7 * K) - .9, gaussian_filter(cells(9, 52, 3.5, .6)[0], .9 * K) - .45
        foam, milk = np.zeros_like(X), np.zeros_like(X)
        for at, long_, much, seed in ((0, 62, 1.0, 1), (190, 70, .85, 2), (470, 74, .62, 3), (742, 70, .40, 4)):
            q = s + push * (1 if at == 0 else 1.6) - at - (0 if at == 0 else 22 * S.noise(130, 80, 60 + seed) + 5 * S.noise(30, 26, 80 + seed))
            here = np.clip(.85 + .28 * S.noise(110, 70, 70 + seed), .3, 1.1)
            back = np.maximum(q, 0) / (long_ * here)
            crest = smooth(-1.2, 1.2, q) * smooth(7 * here * much + 3, 1, q + 2.5 * S.noise(12, 10, 90 + seed))
            lace = np.maximum(smooth(.9, -.4, web1 - 4.4 * np.exp(-back * 1.7) + .5 * back), smooth(.8, -.3, web2 - 2.7 * np.exp(-back * 3.0)))
            lace = lace * smooth(-1.2, 1.2, q) * smooth(1.25, .35, back)
            foam = np.maximum(foam, np.maximum(crest, lace) * min(1, much + .1))
            milk = np.maximum(milk, smooth(-2, 3, q) * np.exp(-back * 1.7) * much)
        return foam, milk

    def light(self, i):            # the wave runs up the beach, one step further with every picture
        s, push = self.out(), 13 * (i + 1)
        foam, milk = self.foam(s, push)
        film = smooth(0, 5, s + push) * smooth(75, 20, s)                     # thin water over the sand and over the old edge
        net = np.exp(-cells(30, 141 + i, 13, 0, 1.3)[0] / 1.5) * smooth(20, 70, s) * smooth(760, 300, s)       # sunlight on the ground
        a = film * .80
        c = S.colours(np.clip((s + push) / 110, 0, 1), [(0, (.66, .84, .78)), (.4, (.52, .84, .80)), (1, (.32, .77, .76))]) * a[..., None]
        def over(tone, much):
            nonlocal c, a
            c, a = c * (1 - much)[..., None] + much[..., None] * tone, a + much - a * much
        over(rgb3(.80, 1, .97), .42 * net)
        over(rgb3(.97, .995, 1), foam * .96)
        return c / np.maximum(a, 1e-4)[..., None], a

    def frame(self, d, width, part):       # frosted sea glass: milky, the light stays inside
        nx, ny = normals(d, width, 1.2)
        v = ny + .2 * nx
        c = S.colours(.5 + .5 * v, [(0, (.80, .87, .875)), (.25, (.925, .96, .96)), (.5, (.845, .905, .905)), (.75, (.70, .825, .835)), (.90, (.66, .835, .85)), (1, (.48, .65, .68))])
        return c + (.09 * bump(v, -.55, .14))[..., None]

    def lip_(self, t): return full(rgb(.62, .86, .88)) * ramp(t, [(0, .12), (.5, .28), (.93, .66), (1, .85)])[..., None]

    def top(self, c, ang, r):
        y = (Y - F.KNOB[1]) / 60
        dish = .985 - .11 * smooth(1, -1, y) - .22 * np.exp(-np.maximum(c, 0) / 1.6)
        return full(rgb(.965, .945, .905)) * dish[..., None]

    def cap(self, c, t, arch, cx, cy, half, name, down):
        v = ramp(t, [(-1, .64), (0, .78), (1, .90)]) if down else ramp(arch, [(-1, 1.06), (-.3, 1.0), (1, .87)])
        return full(rgb(.975, .955, .915)) * (v - .20 * np.exp(-np.maximum(c, 0) / 1.3))[..., None]


# ---------- the evening sky under varnish ----------
class Sunset(Look):
    en, de = 'Sunset', 'Abendrot'
    ink, lines, grip, lip, seam, ring = (1, .95, .91), '#5A1F3A', .28, .12, .02, .03
    sky = [(0, (.14, .055, .27)), (.22, (.33, .085, .40)), (.45, (.68, .15, .38)), (.66, (.90, .32, .27)), (.84, (.97, .53, .23)), (1.05, (.99, .74, .40))]

    def way(self): return .5 + .47 * U + .13 * V

    def front(self):
        t = S.room(14)
        c = S.colours(self.way(), self.sky)
        bits = S.flakes(83)
        cloud = gaussian_filter1d(S.noise(90, 11, 85) + .6 * S.noise(60, 5, 86), 40 * K, axis=1); cloud /= cloud.std()
        c = c * (1 + .016 * cloud)[..., None]
        rgb = c * (.74 + .42 * (t - .3))[..., None]
        return rgb + (bits * .13 * np.clip(t, .2, 1))[..., None] * (.35 + .8 * c) + (.13 * S.lacquer())[..., None] * rgb3(1, .95, .93)

    def light(self, i):            # the last light wanders over the clouds and glitters in the varnish
        w, at = self.way(), (.20, .52, .84)[i]
        cloud = gaussian_filter1d(S.noise(110, 13, 285 + i) + .7 * S.noise(70, 6, 288 + i), 40 * K, axis=1); cloud /= cloud.std()
        band = bump(w + .035 * cloud, at, .17)
        warm = S.colours(np.clip(w + .16, 0, 1.05), self.sky) * 1.15 + rgb3(.10, .05, .02)
        bits = np.clip(S.flakes(383 + i) - 1.9, 0, 1.5)
        a = np.clip(band * (.55 + .11 * cloud), 0, .8) + np.clip(bits * .55 * bump(w, at, .30), 0, .6)
        return np.clip(warm + (bits * .4)[..., None], 0, 1), np.clip(a, 0, 1)

    def frame(self, d, width, part):
        if part in ('key', 'top', 'knob'): return glass(rgb(.17, .055, .14), d, width, gloss=.62, deep=.5, gather=1.2)
        c = S.colours(self.way() * .84, self.sky)      # clear glass, dyed like the sky behind it
        return glass(c ** 1.6 * .66 + rgb3(.02, .005, .02), d, width, gloss=.80, deep=.70, gather=.75, tight=.08)

    def lip_(self, t): return S.colours(self.way(), self.sky) * ramp(t, [(0, .06), (.5, .16), (.93, .45), (1, .65)])[..., None]

    def top(self, c, ang, r):
        y = (Y - F.KNOB[1]) / 60
        t = .75 + .5 * smooth(.6, -1, y) + .8 * bump(y + .10 * ((X - F.KNOB[0]) / 60) ** 2, -.80, .13)
        return full(rgb(.14, .055, .12)) * (t * (1 - .5 * np.exp(-np.maximum(c, 0) / 1.6)))[..., None]

    def cap(self, c, t, arch, cx, cy, half, name, down):
        v = ramp(t, [(-1, .3), (0, .55), (1, 1)]) if down else ramp(arch, [(-1, 2.2), (-.6, 1.4), (0, .95), (.4, .85), (1, 1.2)])
        cap = full(rgb(.14, .055, .12)) * (v * (1 - .5 * np.exp(-np.maximum(c, 0) / 1.2)))[..., None]
        return cap + (smooth(.05, 1.05, t) ** 2)[..., None] * (S.colours(self.way(), self.sky) * .30 + rgb3(.10, .01, .05)) if down else cap      # pressed: the sky shines in from below


LOOKS = {'lava': Lava, 'ocean': Ocean, 'sunset': Sunset}
