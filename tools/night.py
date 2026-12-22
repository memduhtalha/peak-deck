# Dark housings of night and depth: black opal in ebony, a galaxy under glass. No metal anywhere.
# light(i), i = 0..2, gives light that may fade in and out over the front: (rgb, alpha), see save_light().
from looks import *
from glow import cells, bump
from PIL import Image
from scipy.ndimage import gaussian_filter1d, map_coordinates
BIG = W > 1000
U, V = S.U, S.V
INNER = box(*F.BODY, 178, 138, 0.055) - 17 if BIG else box(*F.BODY, 46) - 10.5


def mix(a, b, t):
    a, b = np.asarray(a, np.float32), np.asarray(b, np.float32)
    return a + (b - a) * np.clip(t, 0, 1)[..., None]


def grain(much, seed): return much * S.noise(1.2, 1.2, seed)[..., None]          # hides the steps of 8 bit in the dark


def layer(light):                  # light as a picture that can be laid over another one
    a = np.clip(light.max(axis=2), 0, 1)
    return np.clip(light / np.maximum(a, 1e-4)[..., None], 0, 1), a


def polish(strength, tone=(1, 1, 1)):      # ceiling and lamps in the polished surface, softer than on the lacquered ones
    return (strength * gaussian_filter(S.lacquer(), 1.2 * K))[..., None] * rgb(*tone)


def side(nx, ny, much):            # a lamp far to the left keeps the upright parts of a dark frame visible
    return (much * (bump(nx, -.58, .13) + .55 * bump(nx, .66, .10)) * (1 - np.abs(ny)) ** 2)[..., None]


def split(i):                      # the front in three soft parts, left to right, one for each light
    at = np.clip((X / W + .05 * S.noise(260, 200, 250)) * 3.4 - .7 - i, -1, 1)
    return .22 + .78 * np.cos(at * np.pi / 2) ** 2


def dome(c, t, arch, cx, half, down, gloss):
    """Light on a dark polished key: (shade to multiply, shine to add)."""
    rim = np.exp(-np.maximum(c, 0) / 1.3)
    if down: return ramp(t, [(-1, .25), (-.5, .42), (.3, .65), (1, .95)]) * (1 - .5 * rim), 0 * c
    shade = ramp(arch, [(-1, 1.7), (-.4, 1.25), (.2, .92), (.7, .90), (1.1, 1.25)]) * (1 - .45 * rim)
    window = smooth(-.96, -.78, arch) * smooth(-.16, -.30, arch) * ramp(t, [(-1, 1), (-.2, .30)]) * smooth(.4, 3.0, c)
    return shade, gloss * (window + .30 * bump(t, .86, .09) * smooth(.2, 2, c))


# ---------- black opal in ebony ----------
class Opal(Look):
    en, de = 'Black Opal', 'Schwarzer Opal'
    ink, lines, grip, lip, seam, ring = (.93, .90, .84), '#8E96A0', .34, .10, .012, .03
    fire = [(0, (.10, .08, .62)), (.22, (.03, .24, .88)), (.42, (.00, .58, .72)), (.58, (.04, .72, .34)), (.72, (.55, .70, .10)), (.84, (.98, .46, .06)), (1.05, (.90, .11, .08))]

    def __init__(self):
        self.where = np.clip(.52 + .55 * S.bent(S.noise(150, 80, 201), 24, 202), 0, 1)      # veins of fire in black stone
        self.hue = .44 + .17 * S.noise(210, 120, 203) + .05 * S.noise(60, 40, 204)
        self.sheets = [cells(*a) for a in ((30, 211, 13, 1.6, 1.5), (15, 221, 7, 1.0, 1.7), (52, 231, 20, 2.2, 1.3))]
        streak = gaussian_filter1d(S.noise(6, 1.4, 205), 40 * K, axis=1); streak /= streak.std()
        pore = gaussian_filter1d((np.random.default_rng(206).random((H * K, W * K)) > .9975).astype(np.float32), 7 * K, axis=1)
        self.wood = 1 + .22 * streak - np.clip(pore * 14, 0, .6)

    def flash(self, turn, seed=0):
        """What lights up when the stone is held at this angle (0..1)."""
        out = np.zeros(X.shape + (3,), np.float32)
        for (edge, one, lean), size, much, deep in zip(self.sheets, (30, 15, 52), (1.0, .62, .75), (.6, .4, 5)):
            r1, r2, r3 = [np.mod(one * q, 1) for q in (977.13, 1731.7, 389.9)]
            off = np.abs(np.mod(r1 + .10 * lean / size - turn + .5, 1) - .5)
            shine = np.exp(-(off / .085) ** 2) * (.45 + .55 * r3)
            band = .80 + .20 * np.sin(lean * (1.3 + 1.6 * r2) + .8 * S.noise(14, 14, 240))         # fine parallel sheets inside a grain
            tone = np.clip(self.hue + .42 * (r2 - .5) + .30 * lean / size, 0, 1.05)
            c = S.colours(tone, self.fire) * (shine * band * smooth(0, 1.4, edge) * smooth(.20, .75, self.where))[..., None]
            out += much * np.dstack([gaussian_filter(c[..., i], deep * K) for i in range(3)])
        return out

    def stone(self):
        haze = rgb(.012, .022, .045) * (.5 + 1.2 * self.where)[..., None] + rgb(.010, .010, .013)      # blue light in the depth
        return haze + .74 * self.flash(.12) + .24 * self.flash(.32)

    def front(self):
        self.body = self.stone() if not hasattr(self, 'body') else self.body
        return self.body * (.72 + .5 * S.room(20))[..., None] + polish(.075, (.92, .97, 1)) + grain(.0025, 207)

    def light(self, i): return layer(1.05 * self.flash((.47, .66, .86)[i]) * (.45 + .55 * split((1, 2, 0)[i]))[..., None])

    def frame(self, d, width, part):       # ebony, oiled and rubbed
        nx, ny = normals(d, width, 1.0)
        return satin(rgb(.072, .056, .049) * self.wood[..., None], nx, ny, gloss=.42 if part != 'key' else .28, tight=.14, depth=.60) + side(nx, ny, .13) + bump(ny, -.35, .30)[..., None] * rgb(.045, .036, .031)

    def lip_(self, t): return full(rgb(.95, .95, 1)) * ramp(t, [(0, .02), (.5, .05), (.93, .15), (1, .24)])[..., None]

    def top(self, c, ang, r):      # a cabochon of the same stone
        self.body = self.stone() if not hasattr(self, 'body') else self.body
        u, v = (X - F.KNOB[0]) / 60, (Y - F.KNOB[1]) / 60
        calm = .35 + .65 * smooth(14, 30, r)                  # quiet behind the lettering
        pic = (self.body * 1.15) * calm[..., None] * (1.05 - .35 * r / 60)[..., None]
        window = smooth(0, .05, -.42 + .30 * u * u - v) * smooth(2, 9, c) * ramp(v, [(-1, 1), (-.3, .25)])
        return pic * (1 - .7 * np.exp(-np.maximum(c, 0) / 2))[..., None] + (.17 * window + .06 * bump(r, 53, 3) * np.clip(np.sin(ang), 0, 1) ** 2)[..., None]

    def cap(self, c, t, arch, cx, cy, half, name, down):
        s, shine = dome(c, t, arch, cx, half, down, .15)
        cap = rgb(.046, .040, .038) * (s * (.75 + .25 * self.wood))[..., None] + shine[..., None]
        if down: cap = cap + (smooth(-.1, 1.05, t) ** 2)[..., None] * rgb(.02, .20, .22)
        return cap


# ---------- a galaxy under dark glass ----------
def swirl(seed, wide):             # rough clouds without a seam; wide: the largest ones, in dots of the 2048 x 2048 field
    g, out = np.random.default_rng(seed), 0
    while wide >= 1:
        f = zoomed(g.normal(0, 1, (512, 512)).astype(np.float32), wide / 4) if wide >= 8 else gaussian_filter(g.normal(0, 1, (2048, 2048)).astype(np.float32), wide, mode='wrap')
        out = out + f / f.std() * wide ** .75
        wide /= 2
    return out / out.std()


def zoomed(f, wide):
    f = gaussian_filter(f, wide, mode='wrap')
    at = np.arange(2048) / 4
    lo, part = at.astype(int), (at % 1).astype(np.float32)
    f = f[lo] * (1 - part[:, None]) + f[(lo + 1) % 512] * part[:, None]
    return f[:, lo] * (1 - part) + f[:, (lo + 1) % 512] * part


class Galaxy(Look):
    en, de = 'Galaxy', 'Galaxie'
    ink, lines, grip, lip, seam, ring = (.93, .92, .96), '#9A96C8', .34, .10, .012, .03

    def __init__(self):
        cx, cy, lean, flat = W * .535, H * .675, np.radians(9), .50       # its middle lies behind the lower edge of the display
        x, y = X - cx, Y - cy
        u, v = x * np.cos(lean) + y * np.sin(lean), (y * np.cos(lean) - x * np.sin(lean)) / flat
        r, th = np.hypot(u, v) + 1, np.arctan2(v, u)
        wind = np.log(r) / np.tan(np.radians(19))                          # the arms are logarithmic spirals
        across, along = np.mod(th - wind, 2 * np.pi) * 2048 / (2 * np.pi), np.log(r) * 1150
        pick = lambda f: map_coordinates(f, [np.mod(along, 2048), across], order=1, mode='grid-wrap').astype(np.float32)
        rough, fine, lanes = pick(swirl(501, 90)), pick(swirl(502, 26)), pick(swirl(503, 60))
        p = 2 * (th - wind) + 2.5 + .40 * rough + .16 * fine + .20 * S.noise(70, 40, 505) + .10 * S.noise(22, 14, 506)
        arm = np.exp(-2.1 * (1 - np.cos(p))) + .34 * np.exp(-3.5 * (1 - np.cos(p + 2.6 + .5 * lanes)))        # two great arms and weaker ones between
        far = np.exp(-(r / 700) ** 3) * (1 - .55 * np.exp(-r / 90)) * (1 + .5 * smooth(200, 480, r) + .5 * smooth(150, 520, x))
        puff = S.noise(9, 6, 507) + .6 * S.noise(3.5, 2.5, 508)
        cloud = np.clip(1 + .30 * fine + .24 * rough + .10 * puff, .1, 2.4)
        self.arms = arm * far * cloud
        disc_ = np.exp(-r / 250) * (.75 + .12 * fine)
        core = 1 / (1 + (np.hypot(u, v * flat * 1.35) / 46) ** 2.1)
        # dust: along the inner side of every arm, and in feathers across it
        lane = np.exp(-9 * (1 - np.cos(p - .95))) * np.clip(1.0 + .50 * lanes + .22 * puff, 0, 2.4) + .55 * np.clip(lanes + .35 * fine + .25 * puff - .75, 0, 2) * np.exp(-1.2 * (1 - np.cos(p - .5)))
        dust = 1.75 * lane * smooth(30, 120, r) * np.exp(-(r / 720) ** 3)
        self.clear = np.exp(-dust[..., None] * rgb(.80, 1.02, 1.28))
        blue = mix(rgb(.34, .30, .66), rgb(.13, .30, .74), np.clip(.5 + .4 * rough, 0, 1))
        self.glow_arms = blue * self.arms[..., None] + (disc_)[..., None] * rgb(.30, .20, .24)
        self.glow_core = core[..., None] * rgb(1.45, 1.02, .60) + np.exp(-r / 130)[..., None] * rgb(.42, .24, .13)
        nest = np.clip(pick(swirl(504, 9)) - 1.9, 0, 1.6) * np.clip(arm - .25, 0, 1) * far * smooth(90, 200, r)       # rose clouds where stars are born
        self.rose = gaussian_filter(nest, 1.0 * K)[..., None] * rgb(.62, .16, .34)
        self.crowd = np.clip(.9 * self.arms + .8 * core + .10, 0, 1.3) * self.clear[..., 1]

    def stars(self, seed, count, power, top, spread=.35):
        """Fine points of many sizes; spread: how many stand in front of the galaxy, evenly over the sky."""
        g, out = np.random.default_rng(seed), np.zeros(X.shape + (3,), np.float32)
        y, x = g.integers(0, H * K, count * 6), g.integers(0, W * K, count * 6)
        keep = g.random(count * 6) < spread * .5 + (1 - spread) * self.crowd[y, x]
        y, x = y[keep][:count], x[keep][:count]
        size = np.minimum((1 - g.random(len(x))) ** (-1 / power) * .10, top)                   # many faint ones, few bright ones
        warm = g.random(len(x))[:, None]
        colour = np.where(warm < .62, rgb(.76, .86, 1), np.where(warm < .84, rgb(1, .95, .87), rgb(1, .74, .52)))
        for lo, hi, wide, gain in ((0, .22, .60, 1.9), (.22, .55, .82, 4.0), (.55, 9, 1.15, 9.5)):
            m = (size >= lo) & (size < hi)
            dot = np.zeros_like(out); np.add.at(dot, (y[m], x[m]), colour[m] * size[m, None])
            out += gain * gaussian_filter(dot, (wide, wide, 0))
            if lo > .5: out += 6 * gaussian_filter(dot, (4.2, 4.2, 0)) + 25 * gaussian_filter(dot, (11, 11, 0))
        return out

    def front(self):
        deep = mix(rgb(.008, .010, .026), rgb(.018, .013, .040), .5 + .4 * S.noise(320, 200, 307))
        body = (.60 * self.glow_arms + .62 * self.glow_core) * self.clear + .55 * self.rose
        body = body / (1 + .55 * body.max(axis=2))[..., None]              # as on film: bright parts never burn out
        return deep + body + self.stars(311, 26000, 2.0, .42, .15) + self.stars(312, 260, 1.15, 1.0, .8) + polish(.060, (.90, .92, 1)) + grain(.0025, 308)

    def light(self, i):
        if i < 2: return layer(2.2 * self.stars(321 + i, 420, 1.1, 1.4, .7) + 1.8 * self.stars(331 + i, 900, 1.6, .5, .2))
        soft = np.dstack([gaussian_filter((self.glow_arms * 1.1 + .55 * self.glow_core)[..., k] * self.clear[..., k], 2.5 * K) for k in range(3)])
        return layer(.95 * soft + .70 * self.rose)

    def frame(self, d, width, part):       # black glass, violet where light shines through
        nx, ny = normals(d, width)
        c = satin(rgb(.042, .040, .062), nx, ny, gloss=.46 if part != 'key' else .30, tight=.11, depth=.60)
        return c + side(nx, ny, .13) * rgb(.9, .92, 1.1) + bump(ny + .2 * nx, .64, .17)[..., None] * rgb(.060, .040, .150)

    def lip_(self, t): return full(rgb(.88, .88, 1)) * ramp(t, [(0, .02), (.5, .05), (.93, .16), (1, .26)])[..., None]

    def top(self, c, ang, r):      # deep black glass: a window mirrored above, a breath of violet below
        u, v = (X - F.KNOB[0]) / 60, (Y - F.KNOB[1]) / 60
        pic = rgb(.013, .012, .022) + (smooth(-.1, 1.1, v) * smooth(20, 58, r))[..., None] * rgb(.045, .030, .115)
        window = smooth(0, .05, -.40 + .30 * u * u - v) * smooth(2, 9, c) * ramp(v, [(-1, 1), (-.3, .22)])
        return pic * (1 - .7 * np.exp(-np.maximum(c, 0) / 2))[..., None] + (.17 * window + .10 * bump(r, 54, 2.2) * np.clip(np.sin(ang), 0, 1) ** 3)[..., None] * rgb(.92, .92, 1.05)

    def cap(self, c, t, arch, cx, cy, half, name, down):
        s, shine = dome(c, t, arch, cx, half, down, .16)
        cap = rgb(.022, .021, .036) * s[..., None] + shine[..., None] * rgb(.92, .92, 1.05)
        if down: cap = cap + (smooth(-.1, 1.05, t) ** 2)[..., None] * rgb(.13, .09, .34)
        return cap


def mask():                        # the front without frame, display, knob and keys, and in their shadow less light
    if not BIG:
        g = box(14, 8, 884, 281, 46) - 23
        return cover(INNER) * (1 - cover(g + 1))
    m = cover(INNER) * smooth(0, 5, INNER)
    b, k = box(*F.BEZEL, 64, None, .03), disc(*F.KNOB, 96)
    m = m * (1 - np.clip(F.shadow(b + 2, 6, 7, .75), 0, 1)) * (1 - np.clip(F.shadow(k, 14, 9, .62, 3), 0, 1)) * (1 - cover(b + 2.6)) * (1 - cover(k + 5.4))
    for d, half in [(disc(a, b, q), q) for _, a, b, q in F.ROUND] + [(box(a, b, q, s, (s - b) / 2), (s - b) / 2) for _, a, b, q, s in F.PILLS]:
        gap = 1.6 if half < 14 else 3.2
        m = m * (1 - np.clip(F.shadow(d + gap, 3, 3.5, .45), 0, 1)) * (1 - cover(d + gap + 1.9))
    return m


def save_light(look, name):
    m, g = mask(), np.random.default_rng(1)
    for i in range(3):
        c, a = look.light(i)
        a = a * m * 255                # rounded by chance: no steps in soft light
        a = np.floor(a + g.random(a.shape)) * (a > 1.2)
        c = np.where(a[..., None] < 90, np.round(c * 31) / 31, np.round(c * 85) / 85) * (a > 0)[..., None]       # weak light needs no fine colours
        Image.fromarray(np.dstack([c * 255 + .5, np.clip(a, 0, 255)]).astype(np.uint8), 'RGBA').save(F.RENDERS + '/%s-light%d.png' % (name, i), optimize=True)


LOOKS = {'opal': Opal, 'galaxy': Galaxy}
