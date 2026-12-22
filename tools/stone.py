# Porcelain, jade and terrazzo: python tools/looks.py stone [names]
# No metal anywhere: frames, knob and rims are cobalt glaze, dark wood or cream ceramic.
from looks import *
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter1d, map_coordinates
from scipy.spatial import cKDTree
BIG = W > 1000                     # the mini frames have no room for painting
INNER = box(*F.BODY, 178, 138, 0.055) - 17 if BIG else box(*F.BODY, 46) - 10.5


def mix(a, b, t):
    a, b = np.asarray(a, np.float32), np.asarray(b, np.float32)
    return a + (b - a) * np.clip(t, 0, 1)[..., None]


def calm(pic, much):              # the frame lights up the border of the front; stone and glaze need less of that
    if not BIG: return pic
    ny = F.slope(gaussian_filter(np.minimum(INNER, 12), 2))[1]
    edge = np.exp(-np.maximum(INNER, 0) / 5)
    full_ = 1 + edge * (.9 * ny - .25)
    return pic * ((1 + (full_ - 1) * (1 - much)) / np.maximum(full_, .2))[..., None]


def wavy(picture, by, size, seed): # a mirror image on a surface that was made by hand
    yy, xx = np.mgrid[0:H * K, 0:W * K].astype(np.float32)
    return map_coordinates(picture, [yy + by * K * S.noise(size, size * .7, seed), xx + by * K * S.noise(size, size, seed + 1)], order=1, mode='nearest')


def glaze(colour, d, nx, ny, gloss, along=None):
    """A glazed bar: deep colour, one crisp lamp above, a faint one of the floor below."""
    c = np.asarray(colour, np.float32)
    shade = .80 - .42 * np.clip(ny, -.6, 1) - .06 * nx
    n = ny + .1 * nx
    lamp = smooth(-.74, -.62, n) * smooth(-.40, -.52, n)
    soft = np.exp(-((n + .45) / .30) ** 2)
    floor = np.exp(-((n - .72) / .09) ** 2)
    a = smooth(.7, 2.2, d) * (1 if along is None else along)
    return mix(c * (shade + .45 * soft)[..., None], rgb(.96, .97, 1), gloss * a * (lamp + .10 * soft + .16 * floor))


def dome(c, t, arch, cx, half, down, gloss):
    """Light on a glazed key: (shade to multiply, shine to add)."""
    rim = np.exp(-np.maximum(c, 0) / 1.4)
    if down:                       # pushed in: the rim throws its shadow on it
        shade = ramp(t, [(-1, .46), (-.72, .62), (-.2, .76), (.6, .86), (1, .90)]) - .22 * rim
        return shade, .25 * gloss * np.exp(-((t - .80) / .12) ** 2) * np.exp(-((X - cx) / (half * .9)) ** 2)
    shade = ramp(arch, [(-1, 1.06), (-.4, 1.02), (.3, .93), (.8, .82), (1.1, .76)]) - .20 * rim
    window = smooth(-.98, -.80, arch) * smooth(-.28, -.36, arch) * ramp(t, [(-1, 1), (-.3, .45)]) * smooth(0, 3.2, c)
    return shade, gloss * (window + .30 * np.exp(-((t - .84) / .09) ** 2) * smooth(0, 2, c))


# ---------- the brush ----------
class Brush:                       # cobalt on the raw body: a wide wet brush for the wash, a fine one for lines
    Z = K * 2

    def __init__(self, seed):
        self.wash, self.line = [Image.new('L', (W * self.Z, H * self.Z)) for _ in range(2)]
        self.w, self.l, self.g = ImageDraw.Draw(self.wash), ImageDraw.Draw(self.line), np.random.default_rng(seed)

    def area(self, pts, v, edge=1.0, clear=True):
        q = [(x * self.Z, y * self.Z) for x, y in pts]
        if clear: self.l.polygon(q, fill=0)
        self.w.polygon(q, fill=int(255 * v))
        if edge: self.stroke(pts + pts[:1], edge, taper=False)

    def stroke(self, pts, width, taper=True, v=1.0, on=None):
        d, z = on or self.l, self.Z
        p = np.array(pts, float)
        step = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(p, axis=0).T))])
        at = np.linspace(0, step[-1], max(2, int(step[-1] * z / 1.5)))
        x, y, u = np.interp(at, step, p[:, 0]), np.interp(at, step, p[:, 1]), at / max(step[-1], 1e-6)
        r = width / 2 * (np.sin(np.pi * np.clip(u * .86 + .10, 0, 1)) ** .7 if taper else .85 + .25 * np.sin(u * 17 + self.g.random() * 6))
        for a, b, c in zip(x * z, y * z, r * z): d.ellipse([a - c, b - c, a + c, b + c], fill=int(255 * v))

    @staticmethod
    def curve(pts, n=26):          # smooth way through the points
        p = np.array([pts[0]] + list(pts) + [pts[-1]], float)
        t = np.linspace(0, 1, n, endpoint=False)[:, None]
        out = [.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3) for a, b, c, d in zip(p, p[1:], p[2:], p[3:])]
        return [tuple(v) for v in np.vstack(out + [p[-1:]])]

    def leaf(self, x, y, turn, size, bend=.25):
        u = np.linspace(0, 1, 22)
        mid = np.column_stack([u * size, bend * size * np.sin(u * np.pi * .9) * .6])
        half = .23 * size * np.sin(np.pi * u ** .8) ** 1.1 * (1 + .10 * np.sin(u * 19))
        c, s = np.cos(turn), np.sin(turn)
        go = lambda q: [(x + a * c - b * s, y + a * s + b * c) for a, b in q]
        up, low = mid + np.column_stack([0 * u, half]), mid - np.column_stack([0 * u, half])
        self.area(go(np.vstack([up, low[::-1]])), .34, .8)
        self.w.polygon([(a * self.Z, b * self.Z) for a, b in go(np.vstack([mid + [0, .02 * size], low[::-1]]))], fill=150)
        self.stroke(go(mid), 1.0)
        for i in (6, 10, 14):
            for side in (up, low): self.stroke(go([mid[i], (mid[i + 3] + side[i + 3] * 2) / 3]), .6)

    def petal(self, x, y, turn, r0, r1, wide, v, lobes=3):
        u = np.linspace(-1, 1, 31)
        far = r1 * (1 - .20 * u ** 2 + .045 * np.cos(u * np.pi * lobes))
        out = np.column_stack([far * np.cos(u * wide), far * np.sin(u * wide)])
        base = np.column_stack([r0 * np.cos(u[::-1] * wide * .45), r0 * np.sin(u[::-1] * wide * .45)])
        c, s = np.cos(turn), np.sin(turn)
        go = lambda q: [(x + a * c - b * s, y + a * s + b * c) for a, b in q]
        self.area(go(np.vstack([out, base])), v * .30, .85)
        for k, a in ((.80, .62), (.62, 1.0)):                              # the wash gathers towards the heart
            self.w.polygon([(a_ * self.Z, b_ * self.Z) for a_, b_ in go(np.vstack([out * k, base]))], fill=int(255 * v * a))
        for q in (-.45, 0, .45): self.stroke(go([(r1 * .60 * np.cos(q * wide), r1 * .60 * np.sin(q * wide)), (r1 * .84 * np.cos(q * wide), r1 * .84 * np.sin(q * wide))]), .55)

    def peony(self, x, y, r, turn=0.):
        for part, n, v, off in ((1.0, 9, .42, 0), (.74, 7, .55, .3), (.50, 5, .70, .1)):
            for i in range(n):
                a = turn + off + (i * 2 % n) * 2 * np.pi / n + self.g.normal(0, .05)
                self.petal(x, y, a, r * part * .15, r * part * self.g.uniform(.93, 1.06), 3.6 / n, v)
        self.area([(x + r * .15 * np.cos(a), y + r * .15 * np.sin(a)) for a in np.linspace(0, 6.28, 20)], .15, .8)
        for a in np.linspace(0, 6.28, 7)[:-1]: self.stroke([(x + r * .08 * np.cos(a), y + r * .08 * np.sin(a))] * 2, 1.3, False)

    def bud(self, x, y, turn, r):
        for a in (-.5, .5, 0): self.petal(x, y, turn + a, r * .1, r * (1.05 if a == 0 else .9), .42, .6, 1)
        self.leaf(x, y, turn + .9, r * .8, -.3); self.leaf(x, y, turn - .9, r * .8, .3)

    def plum(self, x, y, r, turn=0.):
        for i in range(5): self.petal(x, y, turn + i * 2 * np.pi / 5, r * .1, r, .60, .34, 0)
        for i in range(5):
            a = turn + (i + .5) * 2 * np.pi / 5
            self.stroke([(x, y), (x + r * .42 * np.cos(a), y + r * .42 * np.sin(a))], .7)

    def done(self):                # how much cobalt lies where, 0..1
        size = (W * K, H * K)
        wash, line = [np.asarray(i.resize(size, Image.BOX), np.float32) / 255 for i in (self.wash, self.line)]
        pool = np.clip(gaussian_filter(wash, .4 * K) - gaussian_filter(wash, 2.6 * K), 0, 1)      # paint dries darker at its border
        wash = gaussian_filter(wash, .35 * K) * (.86 + .13 * S.noise(9, 7, 5) + .10 * S.noise(3, 3, 6)) + .55 * pool
        line = gaussian_filter(line, .22 * K) * np.clip(.80 + .16 * S.noise(14, 14, 7), .4, 1)    # and the iron in it makes dark spots
        return np.clip(1 - (1 - np.clip(wash, 0, 1)) * (1 - line), 0, 1)


def garden():
    b, kx, ky = Brush(3), *F.KNOB
    # right: a peony branch climbs beside the display; the three strokes in the corner (1138-1165, 354-381) stay free
    main = b.curve([(1106, 338), (1124, 333), (1148, 318), (1166, 296), (1160, 268), (1176, 232), (1158, 184), (1172, 138), (1166, 112)])
    b.stroke(main, 2.6)
    for q, w in (([(1161, 280), (1147, 262), (1141, 244)], 1.6), ([(1174, 236), (1187, 216), (1187, 194)], 1.5), ([(1160, 190), (1146, 176), (1142, 160)], 1.4)): b.stroke(b.curve(q), w)
    for v in ((1141, 245, -1.7, 27, -.3), (1187, 196, -1.45, 25, .3), (1142, 160, -1.8, 25, -.3), (1170, 142, -2.6, 24, .3), (1160, 206, 2.7, 22, .3), (1122, 334, .85, 19, -.3), (1108, 338, 2.95, 18, .3), (1182, 334, 1.15, 25, .3)): b.leaf(*v)
    b.peony(1163, 304, 33, .4)
    b.bud(1167, 116, -1.45, 17)
    b.plum(1171, 226, 11, .1)
    # left: a smaller branch below the knob
    b.stroke(b.curve([(262, 330), (240, 316), (206, 312), (172, 300), (128, 296), (92, 284), (62, 250), (49, 206), (53, 160)]), 2.2)
    for v in ((262, 330, .35, 24, .3), (236, 316, -.9, 22, .3), (206, 311, 1.0, 25, -.3), (100, 288, 2.2, 24, .3), (60, 246, 2.3, 17, -.3), (50, 200, -.95, 17, .3), (53, 162, -1.4, 24, -.25)): b.leaf(*v)
    b.peony(82, 292, 25, 0)
    b.plum(178, 303, 12, .3)
    # between knob and display
    b.stroke(b.curve([(262, 92), (246, 74), (222, 66), (196, 66)]), 1.8)
    for v in ((262, 92, 1.4, 22, .3), (240, 70, -.6, 23, .3), (198, 66, 3.0, 24, -.3)): b.leaf(*v)
    b.plum(228, 68, 12, .8)
    # the knob is one open flower
    for part, n, v, off in ((55, 14, .46, 0), (42, 14, .62, np.pi / 14)):
        for i in range(n): b.petal(kx, ky, off + (i * 3 % n) * 2 * np.pi / n, part * .45, part, 3.5 / n, v, 0)
    b.area([(kx + 25 * np.cos(a), ky + 25 * np.sin(a)) for a in np.linspace(0, 6.283, 60)], 0, 1.2)
    return b.done()


class Porcelain(Look):             # white porcelain painted with cobalt, cobalt glaze instead of chrome
    en, de = 'Porcelain', 'Porzellan'
    lines, grip, lip, seam, ring = '#1B3A8C', .75, .15, .05, .04
    ink = rgb(.030, .075, .30)
    paint = [(0, (1, 1, 1)), (.25, (.63, .74, .93)), (.55, (.20, .34, .74)), (.8, (.07, .15, .50)), (1, (.030, .065, .29))]

    def __init__(self):
        self.art = garden() if BIG else np.zeros_like(X)
        self.gleam = wavy(S.lacquer(), 1.4, 120, 11)

    def white(self): return rgb(.950, .955, .962)

    def front(self):
        light = .90 + .20 * (S.room(20) - .6) + .008 * S.noise(150, 90, 12)
        art = self.art
        if BIG:                    # a double line runs along the edge, lifted where the display is near
            free = smooth(5, 16, -box(*F.BEZEL, 64, None, .03)) * smooth(19, 30, np.hypot(X - 1155, Y - 370))     # and at the strokes in the corner
            hand = .30 * S.noise(50, 50, 13)
            line = np.maximum(cover(1.0 - np.abs(INNER - 6.5 - hand)), .8 * cover(.45 - np.abs(INNER - 10.5 - hand))) * free
            art = np.maximum(art, line * (.80 + .12 * S.noise(24, 24, 14)) * smooth(.10, .0, gaussian_filter(art, 1.6 * K)))
        pic = self.white() * light[..., None] * S.colours(art, self.paint)
        pool = np.exp(-np.maximum(INNER, 0) / 4.5)                             # the clear glaze is bluish where it lies thick
        pic = pic * mix(rgb(1, 1, 1), rgb(.86, .92, 1), pool)
        return calm(mix(pic, rgb(1, 1, 1), .46 * self.gleam), .72)

    def frame(self, d, width, part):
        nx, ny = normals(d, width)
        run = S.noise(60, 40, 15) if width > 12 else 0 * X
        thin = np.exp(-(np.clip(d / width, 0, 1) - .5) ** 2 / .012)            # on the ridge the glaze is thin and lighter
        c = mix(rgb(.012, .040, .215), rgb(.045, .125, .44), .55 * thin + .10 * run + .1)
        return glaze(c, d, nx, ny, .80, .90 + .10 * run)

    def top(self, c, ang, r):
        light = .90 + .10 * smooth(40, -50, Y - F.KNOB[1]) - .05 * smooth(-50, 50, Y - F.KNOB[1])
        pic = self.white() * light[..., None] * S.colours(self.art if BIG else 0 * X, self.paint)
        edge = np.exp(-np.maximum(c, 0) / 2)
        return pic * mix(rgb(1, 1, 1), rgb(.55, .64, .84), edge) + (.10 * self.shine(c))[..., None]

    def shine(self, c):            # a window mirrored in the shallow dome of the knob
        u, v = (X - F.KNOB[0]) / 60, (Y - F.KNOB[1]) / 60
        return smooth(0, .03, -.30 + .25 * u * u - v) * smooth(1.5, 5, c) * ramp(v, [(-1, 1), (-.2, .4)])

    def cap(self, c, t, arch, cx, cy, half, name, down):
        s, shine = dome(c, t, arch, cx, half, down, .10)
        edge = np.exp(-np.maximum(c, 0) / 2.2)
        return self.white() * mix(rgb(1, 1, 1), rgb(.72, .81, .98), edge) * s[..., None] + shine[..., None]


class Jade(Look):                  # polished green jade in dark rosewood, keys of white jade
    en, de = 'Jade', 'Jade'
    lines, grip, lip, seam, ring = '#0B2B20', .8, .12, .03, .04
    ink = rgb(.035, .13, .095)

    def __init__(self):
        self.gleam = S.lacquer()
        streak = gaussian_filter1d(S.noise(7, 1.6, 31), 34 * K, axis=1); streak /= streak.std()
        fine = gaussian_filter1d(S.noise(4, 1.0, 32), 9 * K, axis=1); fine /= fine.std()
        rings = .5 + .5 * np.sin(Y / 3.4 + 2.4 * S.noise(320, 40, 33) + X / 120)
        self.grain = .52 + .10 * streak + .07 * fine - .16 * rings ** 3

    def front(self):
        flow = lambda sx, sy, seed: S.bent(S.bent(S.noise(sx, sy, seed), 30, seed + 100), 14, seed + 200)
        a, b, c = flow(240, 90, 21), flow(80, 34, 22), flow(30, 12, 23)
        thread = np.exp(-np.abs(flow(120, 40, 24)) / .07) * np.clip(.5 + .5 * a, 0, 1)      # fine fibres, folded into each other
        v = .50 + .12 * a + .070 * b + .030 * c - .10 * thread
        pic = S.colours(v, [(0, (.030, .150, .095)), (.25, (.090, .285, .185)), (.45, (.215, .450, .300)), (.62, (.380, .605, .420)), (.80, (.590, .760, .575)), (1.1, (.86, .92, .81))])
        cloud = np.clip(flow(170, 50, 25) - .7, 0, 1.6)                        # milky clouds deep in the stone
        pic = mix(pic, rgb(.78, .90, .74), .30 * gaussian_filter(cloud, 2 * K))
        speck = gaussian_filter((np.random.default_rng(29).random(X.shape) > .99965).astype(np.float32), .9) * 7 * np.clip(.6 + b, 0, 1)
        pic = pic * (1 - .55 * np.clip(speck, 0, 1))[..., None]
        light = .80 + .40 * (S.room(24) - .5) - .10 * np.exp(-np.maximum(INNER, 0) / 14) * smooth(.3, -1, S.V)
        return calm(pic * light[..., None] + (.17 * self.gleam)[..., None], .5)

    def frame(self, d, width, part):
        c = S.colours(self.grain, [(0, (.050, .017, .012)), (.35, (.120, .040, .026)), (.65, (.200, .072, .044)), (1, (.30, .125, .075))])
        return satin(c * rgb(1.55, 1.42, 1.35), *normals(d, width), gloss=.36, tight=.13, depth=.60)

    white = [(0, (.60, .69, .58)), (.5, (.80, .85, .75)), (1, (.92, .94, .87))]

    def pale(self, shift):
        return S.colours(.60 + .16 * S.bent(S.noise(46, 24, 27), 10, 127) + .05 * S.noise(9, 6, 28) + shift, self.white)

    def top(self, c, ang, r):      # carved like an old jade disc: rows of small bosses between two rings
        h = np.zeros_like(X)
        for at, n in ((50.5, 34), (42.5, 29), (34.5, 23)):
            q = np.mod(ang / (2 * np.pi) * n + (at == 42.5) * .5, 1) - .5
            h = np.maximum(h, np.clip(1 - (np.hypot(q * 2 * np.pi / n * r, r - at) / 3.3) ** 2, 0, 1) ** .7 * 1.9)
        h = h - 1.1 * np.exp(-((r - 27.5) / 1.0) ** 2) - 1.1 * np.exp(-((r - 57) / 1.0) ** 2)
        nx, ny, _ = F.slope(gaussian_filter(h, .9))
        deep = np.clip(gaussian_filter(h, 3) - h, 0, 1)
        shade = .93 - .30 * ny - .08 * nx - .20 * deep + .05 * smooth(50, -50, Y - F.KNOB[1]) - .28 * np.exp(-np.maximum(c, 0) / 1.6)
        return self.pale(0) * shade[..., None] + (.30 * np.exp(-((ny + .62) / .16) ** 2))[..., None]

    def cap(self, c, t, arch, cx, cy, half, name, down):
        s, shine = dome(c, t, arch, cx, half, down, .11)
        return self.pale(.10 * t) * s[..., None] + shine[..., None]


def chips(size, share, seed):      # broken stone: (which one, how far to its border), the rest is cement
    g = np.random.default_rng(seed)
    n = int(W * H / size ** 2)
    p = np.column_stack([g.random(n) * W, g.random(n) * H])
    for _ in range(2):             # push neighbours apart, so that few slivers are left
        _, i = cKDTree(p).query(p, k=2)
        v = p - p[i[:, 1]]; l = np.hypot(*v.T)
        p = p + v / np.maximum(l, 1e-3)[:, None] * np.clip(size * .8 - l, 0, None)[:, None] * .5
    at = np.column_stack([(X + size * .045 * S.noise(size * .5, size * .5, seed + 1)).ravel(), (Y + size * .045 * S.noise(size * .5, size * .5, seed + 2)).ravel()])
    far, i = cKDTree(p).query(at, k=4, workers=-1)
    edge = np.full(len(at), 99.)
    for k in (1, 2, 3): edge = np.minimum(edge, (far[:, k] ** 2 - far[:, 0] ** 2) / 2 / np.maximum(np.hypot(*(p[i[:, k]] - p[i[:, 0]]).T), 1e-3))
    who = i[:, 0].reshape(X.shape)
    quiet = np.hypot(p[:, 0] - 1152, p[:, 1] - 367) < 14 + size * .55 if size > 5 and BIG else np.zeros(n)     # room for the strokes in the corner
    edge = edge.reshape(X.shape).astype(np.float32) - (size * g.uniform(.05, .20, n))[who]
    return who, np.where(g.random(n)[who] < share, edge, -9) - 99 * quiet[who], g, n


class Terrazzo(Look):              # plum coloured cement with bright stones, cream ceramic around it, saffron glaze as accent
    en, de = 'Terrazzo', 'Terrazzo'
    lines, grip, lip, seam, ring = '#E9DCC4', .75, .15, .03, .04
    ink = knob_ink = rgb(.185, .050, .070)
    stones = [(.88, .81, .71), (.80, .70, .60), (.56, .19, .17), (.80, .55, .23), (.78, .52, .48), (.47, .44, .47), (.33, .13, .17)]
    often = [.28, .17, .10, .11, .18, .08, .08]

    def __init__(self):
        self.gleam = S.lacquer()

    def floor(self):
        fine = S.noise(1.5, 1.5, 61)
        pic = rgb(.262, .098, .132) * (1 + .10 * fine + .10 * S.noise(14, 12, 62))[..., None]
        inside = .06 * S.bent(S.noise(16, 7, 63), 8, 163) + .025 * fine        # every stone has its own drawing
        for size, share, seed in ((3.4, .09, 64), (9, .13, 65), (28, .46, 66)):
            who, edge, g, n = chips(size, share, seed)
            c = (np.array(self.stones, np.float32)[g.choice(len(self.stones), n, p=self.often)] * g.uniform(.80, 1.08, n)[:, None])[who]
            c = c * (1 + inside * g.uniform(.3, 1.6, n)[who])[..., None]
            pic = pic * (1 - .28 * cover(edge + .5))[..., None]
            pic = mix(pic, c, cover(edge))
        return pic

    def front(self):
        light = .84 + .36 * (S.room(20) - .5)
        return calm(mix(self.floor() * light[..., None], rgb(1, 1, 1), .17 * self.gleam), .6)

    def frame(self, d, width, part):
        nx, ny = normals(d, width)
        c = rgb(.90, .835, .725) * (1 + .012 * S.noise(2, 2, 67) + .02 * S.noise(60, 40, 68))[..., None]
        return satin(c, nx, ny, gloss=.10, tight=.26, depth=.36)

    def saffron(self, c, wide):      # the glaze runs off the border and shows the cream body
        g = rgb(.860, .555, .150) * (1 + .014 * S.noise(18, 14, 69))[..., None]
        return mix(g, rgb(.96, .82, .58), .75 * np.exp(-(np.maximum(c, 0) / wide) ** 2))

    def top(self, c, ang, r):      # a shallow bowl in saffron glaze
        u, v = (X - F.KNOB[0]) / 60, (Y - F.KNOB[1]) / 60
        shade = .92 + .16 * v * smooth(8, 50, r) - .05 * u - .10 * np.exp(-((c - 4) / 2.5) ** 2)
        shine = np.exp(-((r - 50) / 3.2) ** 2) * np.clip(np.sin(ang), 0, 1) ** 3 * .30 + .06 * np.exp(-((r - 50) / 5) ** 2) * np.clip(-np.sin(ang), 0, 1) ** 3
        return self.saffron(c, 1.7) * shade[..., None] + shine[..., None]

    def cap(self, c, t, arch, cx, cy, half, name, down):
        s, shine = dome(c, t, arch, cx, half, down, .20 if name == 'play' else .14)
        if name == 'play': return self.saffron(c, 1.2) * s[..., None] + shine[..., None]
        return rgb(.925, .870, .765) * (s * (1 - .10 * np.exp(-np.maximum(c, 0) / 1.2)))[..., None] + shine[..., None]


LOOKS = {'porcelain': Porcelain, 'jade': Jade, 'terrazzo': Terrazzo}
