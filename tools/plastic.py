# Resin, enamel and clear plastic: python tools/looks.py plastic [names]. No metal anywhere.
from looks import *
from scipy.ndimage import map_coordinates
from PIL import Image, ImageDraw
noise = S.noise
INNER = box(*F.BODY, 178, 138, 0.055) - 17


def mix(a, b, t):
    t = np.clip(t, 0, 1)[..., None] if np.ndim(t) else t
    return np.asarray(a, np.float32) * (1 - t) + np.asarray(b, np.float32) * t


def warp(field, dx, dy):           # the field, pushed about by dx, dy dots
    yy, xx = np.mgrid[0:H * K, 0:W * K].astype(np.float32)
    return map_coordinates(field, [yy + dy * K, xx + dx * K], order=1, mode='reflect')


def lamps():                       # the long lamp above is not equally bright everywhere
    u = (X - 620) / 600
    return .50 + .50 * np.exp(-((u + .52) / .34) ** 2) + .32 * np.exp(-((u - .62) / .22) ** 2)


def glossy(colour, nx, ny, gloss=.6, depth=.5, glow=None, soft=.05):
    """A polished bar: shade from above, a crisp lamp, and light leaving again below (glow: its colour)."""
    c = np.asarray(colour, np.float32)
    q = np.clip(.93 * ny + .36 * nx, -1, 1)
    shade = 1 + depth * ramp(q, [(-1, -.10), (-.6, .16), (-.2, .06), (.15, -.18), (.55, -.62), (.85, -.80), (1, -.95)])
    out = c * shade[..., None]
    if glow is not None: out = out + np.asarray(glow, np.float32) * (np.exp(-((q - .66) / .20) ** 2))[..., None]
    lamp = (1 - .7 * smooth(-.68, -.98, q)) * smooth(-.40 + soft, -.40 - soft, q) * lamps()
    rim = .07 * np.exp(-((q - .80) / .10) ** 2)
    return out + (lamp + rim)[..., None] * gloss


def dome(c, r, colour, gloss, glow=None, depth=.35):     # the top of the knob, a shallow polished cushion
    cx, cy = F.KNOB
    u, v = (X - cx) / 60, (Y - cy) / 60
    out = np.asarray(colour, np.float32) * (1 - depth * (.30 * v + .10 * u + .10) - .32 * np.exp(-np.maximum(c, 0) / 1.6))[..., None]
    if glow is not None: out = out + np.asarray(glow, np.float32) * (np.exp(-((r - 54) / 9) ** 2) * smooth(-.1, 1, v + .2 * u))[..., None]
    a, b = np.arctan2(u + .10, -v), np.hypot(u, v)                         # a long lamp, bent along the edge
    lamp = smooth(.70, .75, b) * smooth(.93, .88, b) * smooth(.95, .62, np.abs(a + .12)) + .16 * smooth(.98, .2, np.hypot(u + .12, v + .42))
    return out + lamp[..., None] * gloss


def cushion(c, t, arch, cx, half, colour, gloss, down, glow=None):     # a key of the same kind
    col = np.asarray(colour, np.float32)
    if down:
        v = ramp(t, [(-1, .50), (-.55, .70), (.2, .82), (1, .92)]) - .30 * np.exp(-np.maximum(c, 0) / 1.6)
        out = col * v[..., None]
        if glow is not None: out = out + np.asarray(glow, np.float32) * (.5 * smooth(.2, 1, t))[..., None]
        return out + (.16 * smooth(1.2, 2.4, c) * smooth(.55, .80, t))[..., None] * gloss
    v = ramp(arch, [(-1, 1.08), (-.3, 1.0), (.3, .94), (1.1, .78)]) - .28 * np.exp(-np.maximum(c, 0) / 1.3)
    out = col * v[..., None]
    if glow is not None: out = out + np.asarray(glow, np.float32) * smooth(.15, 1, arch)[..., None]
    k, wide = min(1, half / 24), half if half not in (21,) else (45 if cx < 700 else 57)
    lamp = smooth(1.6 * k, 3.0 * k, c) * smooth(-.50, -.64, arch) * smooth(1.02, .55, np.abs(X - cx) / wide) + .10 * smooth(.1, -.6, arch)
    return out + lamp[..., None] * gloss


# ---------- marbled resin of the thirties: honey and butterscotch, trimmed in garnet ----------
class Amber(Look):
    en, de = 'Amber resin', 'Bernsteinharz'
    lines, ink, grip, lip, seam = '#5A1E0A', (.98, .90, .72), .8, .15, .05
    warm = rgb(1, .84, .72)
    honey = [(0, (.50, .18, .012)), (.25, (.70, .335, .03)), (.5, (.845, .51, .10)), (.75, (.92, .685, .25)), (1, (.955, .82, .46)), (1.1, (.965, .865, .57))]

    def __init__(self):
        def two(seed, x, y): return .8 * noise(x, y, seed) + .3 * noise(x * .45, y * .45, seed + 1)
        a, b = two(561, 182, 119), two(563, 182, 119)                          # poured, stirred once, stirred again
        c, d = warp(noise(119, 77, 565), 40 * a, 28 * b), warp(noise(119, 77, 566), 40 * b, -28 * a)
        f, g = warp(noise(147, 63, 567), 50 * c, 40 * d), warp(noise(210, 28, 568), 50 * c, 40 * d)
        p = .5 * f + .12 * g
        fold = np.mod(p, 1); milk = fold ** 1.4 * smooth(1, .80, fold)         # cream drawn through clear honey: one side soft, one sharp
        deep = gaussian_filter(np.roll(milk, (18, 30), (0, 1)), 7 * K)         # and again, further down
        fold = np.mod(p * 1.9 + .5 * c, 1); fine = fold ** 5 * smooth(1, .85, fold)
        m = smooth(-1.1, 1.1, c)
        self.v = .34 + .62 * milk * (.35 + .65 * m) + .34 * deep + .20 * fine * m + .05 * d - .16 * smooth(.2, 1.6, -f) * (1 - milk)
        self.red = mix(rgb(.235, .022, .024), rgb(.36, .034, .030), .5 + .35 * np.clip(gaussian_filter(c, 2), -1, 1))

    def front(self):
        light = .80 + .34 * (S.room(20) - .5)
        thick = 1 - .16 * np.exp(-np.maximum(INNER, 0) / 26)
        c = S.colours(self.v, self.honey) * (light * thick)[..., None]
        c = c + rgb(.12, .055, .01) * smooth(.25, 1.0, S.V)[..., None] * .8      # light gathers low in the block
        return c + (.13 * S.lacquer())[..., None] * rgb(1, .97, .88)

    def frame(self, d, width, part):
        return glossy(self.red, *normals(d, width), gloss=self.warm * .44, depth=.55, glow=rgb(.17, .022, .010))

    def top(self, c, ang, r):
        return dome(c, r, self.red * 1.05, self.warm * .38, rgb(.20, .030, .012), .5)

    def cap(self, c, t, arch, cx, cy, half, name, down):
        return cushion(c, t, arch, cx, half, self.red, self.warm * .34, down, rgb(.13, .018, .010))


# ---------- kitchen enamel of the fifties: mint, ivory, one coral key ----------
class Mint(Look):
    en, de = 'Mint enamel', 'Mint-Emaille'
    lines, ink, grip, lip, seam = '#3E6F62', 'dark', .7, .25, .10
    mint, ivory, coral = rgb(.560, .755, .680), rgb(.935, .885, .775), rgb(.83, .27, .20)

    def front(self):
        peel = gaussian_filter(noise(10, 9, 301), 1)                          # fired glass is never quite flat
        nx, ny, _ = F.slope(peel * .10)
        light = .93 + .34 * (S.room(24) - .6)
        for y in (353, 367, 381):                                             # three beads pressed into the sheet, as on old refrigerators
            e = (Y - y) / 2.1
            light = light - .19 * e * np.exp(.5 - e * e) * smooth(6, 14, INNER)
        c = full(self.mint) * (light - .10 * ny)[..., None]
        c = mix(c, c * rgb(.62, .80, .80), .55 * np.exp(-np.maximum(INNER, 0) / 7))
        lac = warp(S.lacquer(), .5 * peel, .4 * peel)
        return c + (.17 * lac)[..., None]

    def frame(self, d, width, part):
        return glossy(self.ivory, *normals(d, width), gloss=.30, depth=.55, glow=rgb(.05, .035, .015))

    def top(self, c, ang, r):
        return dome(c, r, self.mint, .28)

    def cap(self, c, t, arch, cx, cy, half, name, down):
        hot = name in ('play', 'close')
        self.ink = (1, .95, .86) if hot else 'dark'
        return cushion(c, t, arch, cx, half, self.coral if hot else self.ivory, .30 if hot else .16, down)


# ---------- clear violet plastic of the late nineties, the works showing through ----------
class Grape(Look):
    en, de = 'Clear violet', 'Violett transparent'
    lines, grip, lip, seam = '#B9A6E8', .8, .2, .12
    ink, knob_ink = (.13, .07, .24), (.97, .95, 1)
    ice, violet = rgb(.885, .875, .915), rgb(.335, .215, .56)

    def works(self):               # the circuit board and its parts, seen from the front
        q = K * 1
        im = Image.new('RGB', (W * K, H * K), (30, 74, 58)); d = ImageDraw.Draw(im)
        g = np.random.default_rng(401)
        def P(*v): return [c * q for c in v]
        for n in range(46):        # bundles of traces, with 45 degree turns
            x, y = g.uniform(20, 1200), g.uniform(20, 420); s = g.choice([-1, 1]); m = int(g.integers(2, 6)); L1, L2, dg = g.uniform(30, 120), g.uniform(30, 150), g.uniform(12, 40)
            for i in range(m):
                o = i * 5
                d.line(P(x, y + o, x + L1 + o * .4 * s, y + o, x + L1 + dg + o * .4 * s, y + o + dg * s, x + L1 + dg + L2, y + o + dg * s), fill=(62, 118, 88), width=int(1.6 * q), joint='curve')
                for ex, ey in ((x, y + o), (x + L1 + dg + L2, y + o + dg * s)): d.ellipse(P(ex - 1.9, ey - 1.9, ex + 1.9, ey + 1.9), fill=(196, 178, 120))
        def chip(x, y, w, h, side='v'):
            for i in range(int((h if side == 'v' else w) / 6)):
                o = 4 + i * 6
                d.rectangle(P(x - 5, y + o, x + w + 5, y + o + 2.6) if side == 'v' else P(x + o, y - 5, x + o + 2.6, y + h + 5), fill=(232, 232, 236))
            d.rectangle(P(x, y, x + w, y + h), fill=(20, 20, 24)); d.line(P(x + 1, y + 1, x + w - 1, y + 1), fill=(90, 90, 98), width=q)
            d.ellipse(P(x + 4, y + h - 9, x + 9, y + h - 4), fill=(70, 70, 76))
        def can(x, y, r):          # electrolytic capacitor from above
            d.ellipse(P(x - r, y - r, x + r, y + r), fill=(28, 40, 92)); d.ellipse(P(x - r + 3, y - r + 3, x + r - 3, y + r - 3), fill=(206, 208, 216))
            for a in (0, 1): d.line(P(x - (r - 5) * (1 - a), y - (r - 5) * a, x + (r - 5) * (1 - a), y + (r - 5) * a), fill=(130, 132, 142), width=int(1.4 * q))
        def coil(x, y, r):
            for a in np.arange(0, 6.28, .21): d.line(P(x + r * .42 * np.cos(a), y + r * .42 * np.sin(a), x + r * np.cos(a + .1), y + r * np.sin(a + .1)), fill=(236, 146, 70), width=int(2.6 * q))
        def small(x, y, c, v=False):
            w, h = (5, 9) if v else (9, 5)
            d.rectangle(P(x - w, y - h, x + w, y + h), fill=(228, 228, 232)); d.rectangle(P(x - w * (1 if v else .55), y - h * (.55 if v else 1), x + w * (1 if v else .55), y + h * (.55 if v else 1)), fill=c)
        flat = np.asarray(im, np.int16)
        self.parts(chip, can, coil, small, d, P, q)
        high = (np.abs(np.asarray(im, np.int16) - flat).sum(-1) > 6) * 255
        a = np.asarray(im, np.float32) / 255
        tall = np.asarray(high, np.float32) / 255
        lying = np.roll(np.roll(gaussian_filter(tall, 2.2 * K), 5 * K, 0), 2 * K, 1) * (1 - tall)     # parts stand up and throw a shadow
        a = a * (1 - .75 * lying)[..., None]
        for x, y in ((1178, 104), (62, 226), (1166, 356), (104, 330 + 52)):     # moulded posts for the screws, part of the shell
            r_, up = np.hypot(X - x, Y - y), (Y - y) / 11
            a = mix(a, a * .35 + .40, cover(11 - r_) * .8); a = mix(a, a + .28 * -up[..., None], cover(11 - r_) * cover(r_ - 8.6))
            a = mix(a, rgb(.10, .10, .12), cover(6 - r_)); a = mix(a, rgb(.62, .62, .68), cover(4.6 - r_))
            a = mix(a, rgb(.08, .08, .10), cover(4 - r_) * np.maximum(cover(.8 - np.abs(X - x + .4 * (Y - y))), cover(.8 - np.abs(Y - y - .4 * (X - x)))))
        return a

    def parts(self, chip, can, coil, small, d, P, q):
        d.rectangle(P(262, 319, 700, 341), fill=(70, 70, 78))                       # flat cable below the display
        for i in range(8): d.line(P(262, 321 + i * 2.6, 700, 321 + i * 2.6), fill=(160, 160, 168) if i else (190, 60, 56), width=int(1.5 * q))
        for x in (250, 700): d.rectangle(P(x, 317, x + 12, 343), fill=(222, 218, 204)); d.rectangle(P(x + 3, 320, x + 9, 340), fill=(120, 116, 104))
        chip(1142, 214, 40, 70); coil(1163, 140, 25); can(1162, 316, 17); can(1124, 336, 11)
        chip(760, 318, 90, 18, 'h'); chip(930, 318, 60, 18, 'h'); can(1060, 326, 10)
        can(72, 268, 19); can(262, 60, 14); chip(196, 296, 46, 26, 'h'); coil(92, 98, 20); chip(150, 48, 70, 22, 'h')
        for x, y, v in ((60, 160, 1), (60, 190, 1), (170, 318, 0), (110, 392, 0), (150, 384, 0), (1192, 170, 1), (1194, 300, 1), (1110, 392, 0), (1140, 380, 0), (880, 326, 0), (1020, 326, 0)): small(x, y, (150, 110, 70) if v else (30, 30, 34), v)

    def front(self):
        w = self.works()
        near = gaussian_filter(w, (.5 * K, .5 * K, 0)); far = gaussian_filter(w, (5 * K, 5 * K, 0))
        w = near * .78 + far * .22
        lum = w.mean(-1, keepdims=True)
        w = np.clip(w * .75 + lum * .25, 0, 1)
        light = .66 + .62 * (S.room(18) - .35)
        c = (w * rgb(.73, .54, .95) * .90 + rgb(.140, .070, .215)) * light[..., None]
        c = c + rgb(.17, .11, .30) * (.8 * np.exp(-np.maximum(INNER, 0) / 8))[..., None]           # the cut edge gathers light
        return c + (.16 * S.lacquer())[..., None] * rgb(.95, .93, 1)

    def frame(self, d, width, part):
        return glossy(self.ice, *normals(d, width), gloss=.12, depth=.34, glow=rgb(.03, .0, .09), soft=.14)

    def top(self, c, ang, r):
        return dome(c, r, self.violet, .42, rgb(.16, .10, .30), .5)

    def cap(self, c, t, arch, cx, cy, half, name, down):
        if name == 'play':
            self.ink = (.97, .95, 1)
            return cushion(c, t, arch, cx, half, self.violet, .36, down, rgb(.12, .08, .24))
        self.ink = (.13, .07, .24)
        return cushion(c, t, arch, cx, half, self.ice, .16, down, rgb(-.01, -.03, .04))


LOOKS = {'amber': Amber, 'mint': Mint, 'grape': Grape}
