# The second shape: a flat car radio of the nineties, with smoked glass round the knob and keys lit from behind.
# python tools/looks.py din-black din-silver renders it; python tools/din.py writes what both share:
# assets/glass-din.png and assets/letters-din.png. The positions must match AllForms in src/Forms.cs.
import sys
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, gaussian_filter1d
import faceplate as F
import skins as S
import looks as L
X, Y, K, W, H = F.X, F.Y, F.K, F.W, F.H
cover, ramp, smooth, box, disc = F.cover, F.ramp, F.smooth, F.box, F.disc
C = lambda *v: np.array(v, np.float32)
BODY = (24, 34, 1216, 424)
KNOB = (152, 180)
GLASS = (236, 82, 1118, 300)
CREASE = 310
ROW = [('SRC', 52, 144), ('MENU', 152, 244), ('prev', 262, 380), ('play', 388, 536), ('next', 544, 662), ('VIS', 680, 814), ('DISP', 822, 956), ('LIST', 964, 1098)]
SIDE = [('heart', 180, 246), ('shuffle', 253, 317), ('repeat', 324, 388)]
KEYS = [(n, a, 330, b, 388, 11) for n, a, b in ROW] + [(n, 1138, a, 1196, b, 9) for n, a, b in SIDE] + [('min', 1138, 96, 1196, 124, 7), ('close', 1138, 130, 1196, 158, 7)]
SYMBOLS = ('prev', 'next', 'play', 'min', 'close', 'shuffle', 'repeat', 'heart')
LOOK = {
    'black': dict(body=C(.105, .108, .118), lower=C(.070, .072, .080), key=C(.072, .075, .083), knob=C(.115, .118, .128), gloss=.26, ink=None, print=.62),
    'silver': dict(body=C(.80, .80, .79), lower=C(.235, .24, .255), key=C(.075, .078, .086), knob=C(.80, .80, .79), gloss=.30, ink=None, print=.10),
}


def grain(seed, size=.7):          # the fine texture of moulded plastic
    g = gaussian_filter(np.random.default_rng(seed).normal(0, 1, (H * K, W * K)).astype(np.float32), size)
    return g / g.std()


def lit(colour, height, gloss, seed, rough=.10):    # a satin surface under a long softbox above
    nx, ny, nz = F.slope(height)
    g = grain(seed)
    ny = ny + g * .012
    soft = .62 + .55 * np.clip(-.72 * ny - .12 * nx + .30 * nz, -.5, 1.2)
    shine = np.exp(-((ny + .34 + .10 * nx) / .13) ** 2) + .45 * np.exp(-((ny + .60) / .10) ** 2)
    low = .18 * np.exp(-((ny - .62) / .12) ** 2)
    c = np.asarray(colour, np.float32)
    c = c if c.ndim == 3 else np.broadcast_to(c, X.shape + (3,))
    return c * (soft * (1 + g * rough * .35))[..., None] + (gloss * (shine + low))[..., None]


def edge(d, r):                    # height of a rounded edge of radius r
    t = np.clip(1 - np.clip(d, 0, r) / r, 0, 1)
    return np.sqrt(np.maximum(1 - t * t, 0)) * r


def keyshape(k): return box(k[1], k[2], k[3], k[4], k[5])


class Plate(F.Picture):
    def only_keys(self):
        near = np.zeros(X.shape, bool)
        for k in KEYS: near |= keyshape(k) > -9
        self.rgb[~near] = 0
        self.a[~near] = 0
        return self


def lettering():                   # the windows in the keys; the program lights them in the colour of the display
    m = np.zeros_like(X)
    for n, x0, y0, x1, y1, rad in KEYS:
        size = {'play': 1.45, 'prev': 1.12, 'next': 1.12, 'heart': 1.05, 'shuffle': 1.05, 'repeat': 1.05}.get(n, 1.1)
        m = np.maximum(m, F.symbol(n, (x0 + x1) / 2, (y0 + y1) / 2, size) if n in SYMBOLS else F.letters(n, (x0 + x1) / 2, (y0 + y1) / 2, 15, 1.2))
    return m


def build(name, down=False):
    q = LOOK[name]
    p = Plate()
    u, v = (X - 620) / 596, (Y - 229) / 195
    d = box(*BODY, 30, None, .012)
    for dy, blur, s in ((5, 4, .42), (12, 11, .42)):
        m = F.shadow(d, dy, blur, s); p.put(np.zeros_like(m), m)
    # the frame it is mounted in: thin, dark, a little shiny
    p.put(lit(C(.030, .031, .034), edge(d, 7), .16, 3), cover(d))
    p.put(np.full_like(d, .004), cover(d - 7.5))
    # the front: the upper part leans back, the shelf with the keys leans forward
    f = d - 10
    crease = CREASE + 9 * u * u
    fold = np.where(Y < crease, -.10 * (Y - crease) - .00042 * (Y - crease) ** 2, .20 * (Y - crease))
    fold = -gaussian_filter(np.abs(fold), 3.2 * K)
    height = edge(f, 11) * 1.0 + fold * .55 - 9 * u * u
    c = q['body'] + (q['lower'] - q['body']) * smooth(crease + 1.5, crease + 4, Y)[..., None]
    top = lit(c, height, q['gloss'], 7)
    lamp = np.exp(-((u + .30) / .34) ** 2) * .5 + np.exp(-((u - .62) / .18) ** 2) * .28
    top = top * (.80 + .42 * lamp)[..., None]
    sweep = smooth(20, -26, Y - 168 - 30 * u * u + 22 * u) * ramp(Y, [(44, 1.0), (190, .25)])
    top = top + (sweep * (.050 if name == 'black' else .10) * smooth(crease + 2, crease - 2, Y))[..., None]
    if name == 'silver':           # painted, very fine metal flakes, only the upper part
        top = top + (S.flakes(12) * .035 * smooth(crease + 2, crease - 2, Y))[..., None]
    p.put(np.clip(top, 0, 1), cover(f))
    line = np.exp(-((Y - crease - 1.2) / 1.1) ** 2)
    p.dark(line * .55 * cover(f - 2))

    # slot for the disc, with its lips
    s = box(352, 56, 1030, 71, 7.5)
    p.light(np.clip(cover(s + 1.4) - cover(s), 0, 1) * (.10 if name == 'black' else .25) * smooth(60, 72, Y))
    p.dark(np.clip(cover(s + 1.6) - cover(s), 0, 1) * .5 * smooth(66, 56, Y))
    p.put(ramp(Y, [(56, .002), (64, .006), (67, .035), (71, .012)]), cover(s))
    p.put(np.full_like(X, .0), cover(box(358, 61.5, 1024, 65.5, 2)))
    write = lambda m, tone=None: p.put(np.full_like(m, q['print'] if tone is None else tone), m)
    write(F.letters('DIGITAL MEDIA RECEIVER', 236, 64, 9.5, 1.6, False))
    write(F.letters('HIGH POWER  50W x 4', 1122, 64, 9.5, 1.6, False))

    # smoked glass: follows the knob on its left
    hole = disc(*KNOB, 113)
    g = np.minimum(box(*GLASS, 26, 18, .010), -hole)
    g = gaussian_filter(g, .8)
    p.dark(np.clip(F.shadow(g + 3, 3, 4, .55), 0, 1) * (1 - cover(g)))
    p.put(np.full_like(g, .003), cover(g + 2.4))
    p.light(np.clip(cover(g + 3.6) - cover(g + 2.4), 0, 1) * (.09 if name == 'black' else .30) * smooth(150, 300, Y))
    nx, ny, _ = F.slope(edge(g, 5))
    rim = .012 + .42 * np.exp(-((ny + .62) / .16) ** 2) * (1 - cover(g - 5)) + .10 * np.exp(-((ny - .60) / .18) ** 2) * (1 - cover(g - 5))
    p.put(np.dstack([rim, rim * 1.02, rim * 1.08]), cover(g))
    logo = Image.open(F.ASSETS + '/logo.png').convert('RGBA'); lh = 21 * K
    logo = logo.resize((round(logo.width * lh / logo.height), lh), Image.LANCZOS)
    full = Image.new('RGBA', (W * K, H * K), (0, 0, 0, 0)); full.paste(logo, (62 * K, 50 * K)); full = np.asarray(full, np.float32) / 255
    p.put(full[..., :3] if name == 'black' else full[..., :3] * .12, full[..., 3])

    # knob: rubber ring with ribs, a cap with a shallow dish
    cx, cy = KNOB
    ang, r = np.arctan2(Y - cy, X - cx), np.hypot(X - cx, Y - cy)
    well = disc(cx, cy, 104)
    p.dark(np.clip(cover(well + 3) - cover(well), 0, 1) * .5)
    p.put(ramp((Y - cy) / 104, [(-1, .004), (.4, .016), (1, .05 if name == 'black' else .12)]), cover(well))
    k = disc(cx, cy, 94)
    p.dark(np.clip(F.shadow(k, 9, 7, .7), 0, 1) * cover(well))
    p.put(np.clip(lit(C(.075, .077, .083), edge(k, 13), .24, 21), 0, 1), cover(k))
    p.put(np.full_like(X, .006), cover(disc(cx, cy, 72)))
    e = disc(cx, cy, 66)
    dish = edge(e, 7) - 5.5 * smooth(0, 60, e - 6)
    cap = lit(q['knob'], dish, q['gloss'] * 1.1, 22)
    turned = np.interp(r * 4, np.arange(500), np.random.default_rng(5).normal(0, 1, 500)).astype(np.float32)
    fan = np.abs(np.cos(ang + .95)) ** 10 + .5 * np.abs(np.cos(ang - .5)) ** 18
    cap = cap * (.88 + (.55 if name == 'black' else .34) * fan + turned * .018)[..., None]
    p.put(np.clip(cap, 0, 1), cover(e))

    # keys: slightly raised, rounded, one next to the other in a common tray
    tray = np.maximum(box(44, 322, 252, 396, 17), np.maximum(box(254, 322, 670, 396, 17), np.maximum(box(672, 322, 1106, 396, 17), np.maximum(box(1131, 172, 1203, 396, 15), box(1131, 89, 1203, 165, 13)))))
    p.light(np.clip(cover(tray + 1.6) - cover(tray), 0, 1) * (.10 if name == 'black' else .22) * smooth(-.2, .6, F.slope(-tray)[1]))
    p.put(ramp(np.mod(Y - 322, 146) / 74, [(0, .002), (.8, .008), (1, .022)]), cover(tray))
    for n, x0, y0, x1, y1, rad in KEYS:
        kd = box(x0, y0, x1, y1, rad)
        cx, cy, hx, hy = (x0 + x1) / 2, (y0 + y1) / 2, (x1 - x0) / 2, (y1 - y0) / 2
        ty, tx = (Y - cy) / hy, (X - cx) / hx
        round_ = edge(kd, min(7, hy * .4)) + (3.6 - 3.6 * ty * ty) * (hy / 29) * (-.35 if down else 1) - .8 * tx * tx
        face = lit(q['key'], round_, q['gloss'] * (.35 if down else .85), 30)
        if down: face = face * ramp(ty, [(-1, .45), (0, .75), (1, 1.05)])[..., None]
        p.put(np.clip(face, 0, 1), cover(kd))
    p.put(np.full_like(X, .085), lettering())
    p.put(np.full_like(X, .70 if name == 'black' else .10), F.letters('VOL', *KNOB, 13, 1.2))
    return p


def glass(p):
    g = np.minimum(box(*GLASS, 26, 18, .010), -disc(*KNOB, 113))
    a = np.zeros_like(X)
    curve = 150 + 46 * ((X - 236) / 882) ** 2 - 74 * ((X - 236) / 882)
    a += .085 * smooth(0, 2.4, curve - Y) * ramp(Y, [(90, 1.0), (160, .35)])
    s = X + .55 * (Y - 90)
    a += .035 * smooth(0, 4, s - 930) * smooth(0, 4, 1010 - s)
    p.put(np.dstack([np.full_like(X, .90), np.full_like(X, .95), np.ones_like(X)]), np.clip(a, 0, 1) * cover(g - 3))


class Black(L.Look):               # the frame of the mini mode in the same plastic
    kind = 'black'
    en, de = 'Car radio, black', 'Autoradio, schwarz'
    lines, grip, lip, seam, under = '#8A8F98', .55, .1, .006, .4
    ink = (.80, .86, .93)
    own = property(lambda self: LOOK[self.kind])

    def picture(self, down): return build(self.kind, down)

    def front(self):
        t = (.86 + .45 * (S.room(16) - .5) + .012 * grain(7))[..., None]
        return self.own['body'] * t + .02 * (S.room(20) - .4)[..., None]

    def frame(self, d, width, part):
        tone = {'body': C(.045, .047, .052), 'window': C(.022, .023, .026)}.get(part, C(.012, .012, .014))
        return L.satin(tone, *L.normals(d, width), gloss=.16)

    def cap(self, c, t, arch, cx, cy, half, name, down):
        v = ramp(arch, [(-1, 1.5), (-.5, 1.1), (.2, .95), (1, .75)]) - .35 * np.exp(-np.maximum(c, 0) / 1.3)
        return self.own['key'] * v[..., None] + (.10 * np.exp(-((t + .78) / .12) ** 2) * smooth(0, 2, c))[..., None]


class Silver(Black):
    kind = 'silver'
    en, de = 'Car radio, silver', 'Autoradio, silber'
    lines, lip = '#5A5E66', .2


LOOKS = {'din-black': Black, 'din-silver': Silver}

if __name__ == '__main__':
    p = F.Picture(); glass(p); p.save('glass-din.png')
    m = lettering()
    glow = np.clip(gaussian_filter(m, 5 * K) * .50 + gaussian_filter(m, 1.6 * K) * .26, 0, 1)
    Image.fromarray((np.clip(m + (1 - m) * glow, 0, 1) * 255 + .5).astype(np.uint8)).save(F.ASSETS + '/letters-din.png', optimize=True)
