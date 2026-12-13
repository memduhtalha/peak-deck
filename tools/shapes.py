# Renders the housings with a shape of their own: python tools/shapes.py [names]   (needs numpy, scipy, pillow)
# Writes assets/shape-<name>.zip: the layers as pictures (twice the size) and notes.txt with all positions,
# so that src/Shapes.cs needs no numbers of its own. Every line of the notes is "kind values ...":
#   size w h            the canvas                 layer name x y w h     a picture and where it lies
#   screen x y w        the display                key name x y w h color a key: middle, half size, color
#   everything else belongs to one shape (lamps, towers, the flag ...)
import io
import os
import subprocess
import sys
import zipfile

NAMES = ['neon', 'summit', 'eagle', 'skyline']
if __name__ == '__main__' and len(sys.argv) != 2:
    for n in sys.argv[1:] or NAMES: subprocess.check_call([sys.executable, os.path.abspath(__file__), n])
    sys.exit()
name = sys.argv[1]
# size of the canvas, and how far the drawing is moved into it (room for the glow and for moving wings)
SIZE, (OX, OY) = {'neon': ((1320, 500), (40, 38)), 'summit': ((1380, 850), (40, 40)), 'eagle': ((1580, 790), (40, 60)), 'skyline': ((1400, 850), (40, 40))}[name]
os.environ['FACE_SIZE'] = '%dx%d' % SIZE
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter
from scipy.spatial import Delaunay
import faceplate as F
F.BODY = {'neon': (30, 24, 1210, 376), 'summit': (40, 50, 1260, 720), 'eagle': (400, 316, 1100, 560), 'skyline': (16, 600, 1304, 752)}[name]
F.X = F.X - OX
F.Y = F.Y - OY
import skins as S
X, Y, K, W, H = F.X, F.Y, F.K, F.W, F.H
cover, ramp, smooth, box, disc = F.cover, F.ramp, F.smooth, F.box, F.disc
ONE = np.ones((H * K, W * K, 3), np.float32)
CY, MG, RED, GOLD = np.array([.25, .88, 1.]), np.array([1., .20, .68]), np.array([1, .13, .16]), np.array([1, .72, .20])
p = F.Picture()
layers, notes = [], ['size %d %d' % SIZE]


def note(kind, *v): notes.append(' '.join([kind] + [v_ if isinstance(v_, str) else '%.6g' % v_ for v_ in v]))


def layer(n, q, keep=None):        # only the part that shows something
    a = np.clip(q.a, 0, 1)
    if keep is not None: a = a * keep
    a = np.clip((a - .012) / .988, 0, 1)        # the last trace of a glow would still catch the mouse
    px = (np.dstack([np.clip(q.rgb, 0, 1), a]) * 255 + .5).astype(np.uint8)
    px[px[..., 3] == 0] = 0
    ys, xs = np.nonzero(px[..., 3].max(1))[0], np.nonzero(px[..., 3].max(0))[0]
    x0, y0, x1, y1 = max(0, xs[0] - 6) // 2 * 2, max(0, ys[0] - 6) // 2 * 2, min(W * K, (xs[-1] + 8) // 2 * 2), min(H * K, (ys[-1] + 8) // 2 * 2)
    out = io.BytesIO(); Image.fromarray(px[y0:y1, x0:x1], 'RGBA').save(out, 'PNG', optimize=True)
    layers.append((n, out.getvalue())); note('layer', n, x0 / K, y0 / K, (x1 - x0) / K, (y1 - y0) / K)


def poly(pts):                     # signed distance to a polygon, positive inside
    n = len(pts); best = np.full(X.shape, 1e9, np.float32); inside = np.zeros(X.shape, bool)
    for i in range(n):
        (ax, ay), (bx, by) = pts[i], pts[(i + 1) % n]; ex, ey = bx - ax, by - ay
        t = np.clip(((X - ax) * ex + (Y - ay) * ey) / (ex * ex + ey * ey), 0, 1)
        best = np.minimum(best, np.hypot(X - ax - t * ex, Y - ay - t * ey))
        inside ^= ((ay > Y) != (by > Y)) & (X < ex * (Y - ay) / (ey if abs(ey) > 1e-6 else 1e-6) + ax)
    return np.where(inside, best, -best)


def fill(c, a): p.put(ONE * np.asarray(c), np.clip(a, 0, 1))
def mix(a, b, t): return np.asarray(a) * (1 - t[..., None]) + np.asarray(b) * t[..., None]
def drop(d, dy=5, blur=6, k=.6): p.dark(np.clip(F.shadow(d, dy, blur, k), 0, 1) * (1 - cover(d)))
def hold(d): m = np.clip(F.shadow(d, 9, 6, .5), 0, 1); p.put(np.zeros_like(m), m * (1 - cover(d)))
def met(v, m): return S.colours(v, S.METAL[m])
def ring(d, width, m): p.put(met(S.bar(d, width), m), cover(d))
def hexa(c): return ''.join('%02X' % int(round(min(1, max(0, v)) * 255)) for v in c)


def shade(d, s=1.0):
    for dy, blur, k in ((6, 5, .40), (15, 12, .42)):
        m = F.shadow(d, dy, blur, k * s); p.put(np.zeros_like(m), m)


def tube(d, c, w, dim=.30):        # a neon tube that is switched off
    p.put(ONE * c * dim + .03, np.exp(-(np.abs(d) / w) ** 2))


def burn(q, d, c, w, g, k):        # the same tube, lit: goes into a layer of light
    c = ONE * c
    q.put(c, np.exp(-np.abs(d) / g) * k); q.put(c * .45 + .55, np.exp(-(d / w) ** 2))


def ink(n, cx, cy, size):
    if n in ('prev', 'next', 'play', 'shuffle', 'repeat', 'min', 'close', 'pin'): return F.symbol(n, cx + OX, cy + OY, size / 12)
    return F.letters(n, cx + OX, cy + OY, size, 1)


def key(n, cx, cy, size, c, hw=34, hh=21, g=.8):
    m = ink(n, cx, cy, size); c = np.asarray(c, np.float32)
    p.put(ONE * c, np.clip(gaussian_filter(m, 5 * K) * g * .8, 0, .6)); p.put(ONE * (c * .4 + .6), m)
    note('key', n, cx + OX, cy + OY, hw, hh, hexa(c * .7 + .3))


def small(n, cx, cy):              # minimise, power and overlay: quiet, so nobody hits them by accident
    p.put(np.full_like(X, .62), ink(n, cx, cy, 13)); note('key', n, cx + OX, cy + OY, 15, 15, 'E8EDF4')


def logo(cx, cy, w):
    l = Image.open(os.path.join(F.ASSETS, 'logo.png')).convert('RGBA'); l = l.resize((int(w * K), round(l.height * w * K / l.width)), Image.LANCZOS)
    f = Image.new('RGBA', (W * K, H * K)); f.paste(l, (int((cx + OX) * K) - l.width // 2, int((cy + OY) * K) - l.height // 2)); f = np.asarray(f, np.float32) / 255
    p.put(f[..., :3], f[..., 3])


def blackglass(d):
    t = .012 + .09 * S.lacquer() * smooth(1.2, 0, np.abs(S.V)); p.put(np.dstack([t, t * 1.02, t * 1.15]), cover(d))


def screen(x, y, w, g):            # the dark window behind the display, and the glass in front of it
    h = w / 4; p.put(ONE * np.array([.018, .020, .026]), cover(g)); note('screen', x + OX, y + OY, w)
    q = F.Picture(); s = X + .55 * (Y - y); cv = y + h * .22 - h * .22 * ((X - x) / w)
    q.put(ONE * np.array([.9, .95, 1]), np.clip(.10 * smooth(0, 1.6, cv - Y) + .05 * smooth(0, 3, s - x - w * .74) * smooth(0, 3, x + w * .83 - s), 0, 1) * cover(g))
    layer('glass', q)


def spot(q, x, y, w, c, near):     # one window of a tower: only its own corner of the picture is drawn
    part = np.s_[int((y - 14 + OY) * K):int((y + 25 + OY) * K), int((x - 14 + OX) * K):int((x + w + 14 + OX) * K)]
    dx, dy = np.maximum(x - X[part], X[part] - x - w), np.maximum(y - Y[part], Y[part] - y - 11); e = np.hypot(np.maximum(dx, 0), np.maximum(dy, 0)) + np.minimum(np.maximum(dx, dy), 0)
    small_ = F.Picture.__new__(F.Picture); small_.rgb, small_.a = q.rgb[part], q.a[part]; one = np.ones(e.shape + (3,), np.float32)
    if near: small_.put(one * (c * .8 + .1), np.exp(-np.maximum(e, 0) / 3.0) * near)
    small_.put(one * c, cover(-e)); q.rgb[part], q.a[part] = small_.rgb, small_.a


KEYS = ['prev', 'play', 'next', 'SRC', 'VIS', 'DISP', 'LIST', 'EQ', 'MENU']


def row(x, step, y, size=13, names=KEYS, hw=34):
    n = len(names) - 1
    for i, k in enumerate(names): key(k, x + i * step, y, size * (1.3 if k == 'play' else 1), CY * (1 - i / n) + MG * i / n, hw)


if name == 'neon':                 # black glass, and a tube of light around it
    d = box(*F.BODY, 34); hue = mix(CY, MG, smooth(30, 1210, X))
    shade(d, .5); p.put(np.full_like(X, .02), cover(d)); blackglass(d); tube(d - 5, hue, 1.7)
    fr = box(286, 48, 1114, 276, 16); screen(300, 62, 800, fr - 1); tube(fr, hue, .9, .35)
    light = F.Picture(); light.put(hue, np.clip(gaussian_filter(cover(d + 1), 15 * K) * .75 + gaussian_filter(cover(d + 1), 5 * K) * .25, 0, 1) * (1 - cover(d)))
    burn(light, d - 5, hue, 1.7, 8, .5); burn(light, fr, hue, .9, 4, .22); layer('light', light)
    cx, cy = 168, 162; kd = disc(cx, cy, 64); ang = np.arctan2(Y - cy, X - cx)
    drop(kd, 6, 8, .8); p.put(met(S.bar(kd, 8), 'black'), cover(kd))
    p.put((.035 + .05 * np.abs(np.cos(ang + .95)) ** 7 + .03 * np.abs(np.cos(ang - .45)) ** 12)[..., None] * np.array([1, 1, 1.1]), cover(kd - 4))
    p.put(np.full_like(X, .6), ink('VOL', cx, cy + 27, 10)); note('wheel', cx + OX, cy + OY, 64, 82)
    row(322, 75.5, 326, 13, ['shuffle', 'prev', 'play', 'next', 'repeat', 'SRC', 'VIS', 'DISP', 'LIST', 'EQ', 'MENU']); logo(168, 326, 88)
    for i, n in enumerate(['close', 'min', 'pin']): small(n, 1163, 66 + i * 40)
    note('frame', 35 + OX, 29 + OY, 1170, 342, 29); layer('base', p)

elif name == 'summit':             # a crystal mountain; the volume climbs its ridge
    out = [(40, 716), (92, 560), (150, 470), (214, 420), (300, 300), (372, 268), (446, 180), (508, 196), (640, 52), (742, 176), (800, 168), (900, 280), (968, 290), (1082, 420), (1150, 470), (1214, 570), (1260, 716)]
    d = poly(out); hue = mix(CY, MG, smooth(80, 1220, X)); shade(d, .6); rng = np.random.default_rng(12)
    ins = [(640, 150), (560, 270), (700, 280), (430, 300), (850, 330), (620, 380), (330, 400), (980, 400), (480, 400), (760, 400), (240, 520), (1060, 520), (160, 640), (1140, 640), (300, 620), (1000, 620), (500, 560), (800, 560), (650, 640), (400, 700), (900, 700)]
    pts = np.array(out + ins, float); z = np.array([0] * len(out) + [60 + 60 * rng.random() for _ in ins]); z[8] = 25; z[len(out)] = 120
    im = Image.new('RGB', (W * K, H * K)); dr = ImageDraw.Draw(im); lines = Image.new('L', (W * K, H * K)); dl = ImageDraw.Draw(lines)
    for t in Delaunay(pts).simplices:
        a, b, c = [np.array([*pts[i], z[i]]) for i in t]; nrm = np.cross(b - a, c - a); nrm = nrm / np.linalg.norm(nrm); nrm = nrm if nrm[2] > 0 else -nrm
        l = max(0, float(np.dot(nrm, np.array([-.50, -.62, .60])))); cxm, cym = (a + b + c)[:2] / 3
        snow = np.clip((330 - cym) / 190, 0, 1) * np.clip(l * 1.6, .25, 1)
        col = (np.array([.035, .045, .075]) + l ** 2 * np.array([.15, .19, .30])) * (1 - snow) + (np.array([.55, .64, .80]) * (.35 + .75 * l)) * snow + (CY * (1 - cxm / 1300) + MG * cxm / 1300) * .06 * l
        tri = [((pts[i][0] + OX) * K, (pts[i][1] + OY) * K) for i in t]; dr.polygon(tri, fill=tuple(int(255 * min(1, v)) for v in col)); dl.line(tri + [tri[0]], fill=255, width=2)
    p.put(np.asarray(im, np.float32) / 255, cover(d)); ln = np.asarray(lines, np.float32) / 255 * cover(d - 1); p.put(hue * .5 + .5, ln * .07); tube(d - 2, hue, 1.8, .40)
    g = poly([(262, 436), (286, 412), (1014, 412), (1038, 436), (1038, 596), (1014, 620), (286, 620), (262, 596)]); drop(g + 3, 3, 6, .8); screen(290, 426, 720, g); tube(g + 1, hue, 1.1, .45)
    light = F.Picture(); light.put(hue, np.clip(gaussian_filter(cover(d + 2), 13 * K) * .75, 0, 1) * (1 - cover(d)))
    light.put(hue * .6 + .4, np.clip(gaussian_filter(ln, 2 * K) * .5 + ln * .35, 0, 1) * (1 - cover(g + 1))); burn(light, d - 2, hue, 1.8, 8, .42); burn(light, g + 1, hue, 1.1, 5, .25); layer('light', light)
    path = out[1:9]; seg = [np.hypot(path[i + 1][0] - path[i][0], path[i + 1][1] - path[i][1]) for i in range(7)]; tot = sum(seg)
    for i in range(34):
        q = i / 33 * tot; j = 0
        while j < 6 and q > seg[j]: q -= seg[j]; j += 1
        x = path[j][0] + (path[j + 1][0] - path[j][0]) * q / seg[j] + 13; y = path[j][1] + (path[j + 1][1] - path[j][1]) * q / seg[j] + 19
        if i == 33: x, y = 640, 78
        fill((.10, .13, .20), cover(disc(x, y, 3.4))); note('lamp', x + OX, y + OY)
    fill((.85, .88, .95), cover(box(639, 6, 641.5, 60, 1))); note('flag', 641.5 + OX, 7 + OY, 46, 25)
    logo(640, 344, 150); row(250, 100, 668)
    for i, n in enumerate(['close', 'min', 'pin']): small(n, 1072, 466 + i * 42)
    layer('base', p)

elif name == 'eagle':              # the eagle carries the display in its claws
    cx = 750

    def leaf(ax, ay, bx, by, w, c0, c1, edge=None, lit=None, below=None):      # one feather from its root to its tip
        L = np.hypot(bx - ax, by - ay); ux, uy = (bx - ax) / L, (by - ay) / L
        t = ((X - ax) * ux + (Y - ay) * uy) / L; v = -(X - ax) * uy + (Y - ay) * ux
        prof = np.sqrt(np.clip(t * 5 + .25, 0, 1)) * np.sqrt(np.clip((1 - t) * 3.2, 0, 1))
        f = np.where((t > -.05) & (t < 1), w * prof - np.abs(v), -99.0); a = cover(f)
        for q in below or []: q.a *= 1 - a                                     # it covers the light of the feathers behind it
        p.dark(np.clip(gaussian_filter(np.roll(a, 5 * K, 0), 4 * K) * .55, 0, 1) * (1 - a))
        barb = .06 * np.sin((np.abs(v) * .9 + t * L * .55)); tone = .34 + .30 * (v / max(w, 1) * np.sign(ux + .01)) * -1 + .34 * t + barb
        p.put(np.clip(mix(c0, c1, np.clip(t, 0, 1)) * np.clip(tone, .08, 1.2)[..., None], 0, 1), a); p.put(ONE * (np.asarray(c1) * .5 + .5), .55 * np.exp(-(v / .9) ** 2) * a * (t < .93))
        if edge is None: return None
        p.put(ONE * edge * .55, np.exp(-(np.clip(f, 0, 99) / 1.3) ** 2) * a * .7)
        if lit is None: return None
        q = F.Picture(); far = np.where((t > -.05) & (t < 1.15), np.maximum(np.abs(v) - w * prof, np.where(t > 1, (t - 1) * L, -99)), 99)
        q.put(ONE * edge, np.where(a > 0, .20 + .55 * np.exp(-np.clip(f, 0, 99) / 7), np.exp(-np.clip(far, 0, 99) / 6) * .55 * (t > .08)) * smooth(0, .25, t))
        q.put(ONE * (edge * .45 + .55), np.exp(-((f - .8) / 1.4) ** 2) * (t > .03)); q.put(ONE * (edge * .5 + .5), .8 * np.exp(-(v / 1.2) ** 2) * a * (t < .93) * (t > .05))
        lit.append(q); return q

    for side, s in (('left', -1), ('right', 1)):
        p = F.Picture(); c = CY if s < 0 else MG; lights = []
        pr = [((700, 64), 33), ((726, 140), 33), ((722, 222), 32), ((694, 300), 31), ((648, 366), 30), ((592, 420), 29), ((530, 462), 28)]
        for i, ((tx, ty), w) in enumerate(pr): leaf(cx + s * (400 - i * 14), 150 + i * 14, cx + s * tx, ty, w, (.10, .13, .22), (.30, .38, .58), c, lights, lights)
        inner = []
        for i in range(7): leaf(cx + s * (350 - i * 44), 190 + i * 9, cx + s * (478 - i * 52), 486 - i * 8, 27, (.10, .13, .22), (.28, .35, .52), c * .8, inner, lights + inner)
        for i in range(9): leaf(cx + s * (420 - i * 40), 128 + i * 11, cx + s * (520 - i * 47 + (30 if i == 0 else 0)), 232 + i * 14, 24, (.24, .29, .42), (.52, .60, .78), None, None, lights + inner)
        for i in range(8): leaf(cx + s * (408 - i * 42), 112 + i * 12, cx + s * (452 - i * 44), 176 + i * 14, 19, (.42, .48, .62), (.78, .84, .95), None, None, lights + inner)
        layer(side, p)
        q = F.Picture()
        for k in inner: q.put(k.rgb, np.clip(k.a, 0, 1))
        for i, k in enumerate(lights + [q]): layer('%s%d' % (side, i), k)
        note('joint', side, cx + s * 150 + OX, 225 + OY)
    p = F.Picture(); tail = []
    for a in (-2, 2, -1, 1, 0): leaf(cx + a * 14, 470, cx + a * 62, 672 - abs(a) * 22, 34, (.12, .15, .25), (.80, .85, .95), CY * (1 - (a + 2) / 4) + MG * (a + 2) / 4, tail, tail)
    layer('tail', p)
    for q, a in zip(tail, (-2, 2, -1, 1, 0)): layer('tail%d' % (a + 2), q, 1.0 * (Y > 556))
    note('wheel', cx + OX, 616 + OY, 136, 58)
    p = F.Picture()
    for r in range(5):             # chest
        for j in range(-3 + r // 2, 4 - r // 2): leaf(cx + j * 27 + (r % 2) * 13, 170 + r * 24, cx + j * 31 + (r % 2) * 13, 236 + r * 25, 18, (.16, .20, .32), (.40, .47, .64))
    for r in range(4):             # white collar
        for j in range(-2, 3): leaf(cx + j * 20, 108 + r * 18, cx + j * 27 + 2, 168 + r * 19, 15, (.70, .74, .82), (.97, .98, 1))
    hd = poly([(700, 128), (702, 84), (722, 48), (758, 32), (796, 40), (822, 62), (826, 92), (800, 126), (786, 160), (716, 160)]); drop(hd, 3, 5, .4); p.put(np.clip(ramp((Y - 32) / 130, [(0, 1.0), (.5, .88), (1, .74)]) + .06 * np.sin((X + Y * .6) * .55), 0, 1)[..., None] * np.array([.96, .98, 1]), cover(hd))
    bk = poly([(812, 54), (850, 58), (880, 76), (888, 100), (880, 122), (872, 104), (846, 98), (812, 100)]); drop(bk, 2, 3, .4); p.put(ONE * GOLD * ramp((Y - 54) / 70, [(0, 1.1), (.5, .86), (1, .55)])[..., None], cover(bk)); p.put(np.full_like(X, .15), cover(1.1 - np.abs(Y - 84 - (X - 812) * .10)) * cover(bk - 1) * (X < 862))
    p.put(np.full_like(X, .05), cover(poly([(776, 62), (822, 70), (812, 60), (784, 52)]))); p.put(ONE * GOLD, cover(disc(796, 74, 8.5))); p.put(np.full_like(X, .02), cover(disc(797, 74, 4.6))); p.put(ONE, cover(disc(795, 71.5, 1.8)))
    note('eye', 796 + OX, 75 + OY, 9); note('head', 764 + OX, 96 + OY, 64)
    pl = box(400, 316, 1100, 560, 26); drop(pl + 2, 8, 10, .7); ring(pl, 12, 'silver'); p.put(np.full_like(X, .03), cover(pl - 8)); blackglass(pl - 9); screen(430, 332, 640, box(414, 328, 1086, 498, 16))
    row(448, 62, 526, 12, KEYS, 28)
    for i, n in enumerate(['pin', 'min', 'close']): small(n, 996 + i * 34, 526)
    layer('base', p); p = F.Picture()
    for s in (-1, 1):              # claws over the edge, in front of the display
        for dx in (-30, 0, 30):
            x = cx + s * 150 + dx; t = poly([(x - 8, 334), (x + 8, 334), (x + 1, 366)])
            e = np.full(X.shape, -1e9); pts = [(cx + s * 150 + dx * .4, 282), (x, 312), (x, 336)]
            for (ax, ay), (bx, by) in zip(pts, pts[1:]):
                u = np.clip(((X - ax) * (bx - ax) + (Y - ay) * (by - ay)) / ((bx - ax) ** 2 + (by - ay) ** 2), 0, 1); e = np.maximum(e, 9 - np.hypot(X - ax - u * (bx - ax), Y - ay - u * (by - ay)))
            hold(e); ring(e, 18, 'gold'); p.put(np.full_like(X, .06) + .25 * np.exp(-((X - x + 3) / 2) ** 2), cover(t))
        ax, ay, bx, by = cx + s * 140, 250, cx + s * 150, 286; u = np.clip(((X - ax) * (bx - ax) + (Y - ay) * (by - ay)) / ((bx - ax) ** 2 + (by - ay) ** 2), 0, 1); e = 15 - np.hypot(X - ax - u * (bx - ax), Y - ay - u * (by - ay))
        hold(e); ring(e, 30, 'gold')
    layer('claws', p)

else:                              # skyline: every window is a light of the spectrum, the sun is the volume
    B = [(40, 92, 470, 0), (132, 78, 330, 1), (210, 96, 400, 0), (306, 70, 210, 2), (376, 104, 300, 3), (480, 84, 150, 1), (564, 112, 250, 0), (676, 92, 96, 2), (768, 104, 280, 3), (872, 84, 190, 0), (956, 100, 340, 1), (1056, 76, 240, 2), (1132, 92, 390, 3), (1224, 60, 480, 0)]
    ba, hue = 692, mix(CY, MG, smooth(60, 1260, X)); mx, my = 1006, 130; mo = disc(mx, my, 74); sun = F.Picture()
    sun.put(ONE * np.array([1, .45, .55]), np.exp(-np.maximum(-mo, 0) / 20) * .34 * (1 - cover(mo))); sun.put(mix((1, .92, .75), (1, .42, .55), smooth(my - 70, my + 74, Y)), cover(mo) * ((np.mod(Y - my, 14) < 11) | (Y < my - 10)))
    layer('sun', sun); note('sun', mx + OX, my + OY, 74, 178)
    lit, top_ = F.Picture(), F.Picture(); air = F.Picture()
    for i, (x, w, top, kind) in enumerate(B):
        pts = [(x, ba), (x, top), (x + w, top), (x + w, ba)] if kind == 0 else [(x, ba), (x, top + 26), (x + w * .2, top + 26), (x + w * .2, top), (x + w * .8, top), (x + w * .8, top + 26), (x + w, top + 26), (x + w, ba)] if kind == 1 else [(x, ba), (x, top + 54), (x + w / 2 - 3, top), (x + w / 2, top - 46), (x + w / 2 + 3, top), (x + w, top + 54), (x + w, ba)] if kind == 2 else [(x, ba), (x, top + 34), (x + w, top), (x + w, ba)]
        b = poly(pts); u = (X - x) / w; p.put((.045 + .055 * (1 - u) + .03 * smooth(ba, top, Y))[..., None] * np.array([.85, .95, 1.5]), cover(b)); c = CY * (1 - x / 1260) + MG * x / 1260
        n = max(3, int(w // 17)); st = (w - 12) / n; h0 = top + (60 if kind == 2 else 44); rows = int((ba - h0) / 19); h0 = ba - rows * 19 + 1
        for r in range(rows):
            y = h0 + r * 19
            for j in range(n):
                xx = x + 8 + j * st; spot(p, xx, y, st - 4, c * .10, 0); spot(lit, xx, y, st - 4, c * (.60 + .40 * (((i * 7 + r * 5 + j * 3) % 5) / 4)), .30); spot(top_, xx, y, st - 4, np.array([.92, .95, 1.]), .30)
        note('tower', x + OX, w, h0 + OY, rows, 19)
        burn_ = np.where(Y < ba - 2, b - 1, 99); tube(burn_, c, 1.2, .75); air.put(ONE * c, np.exp(-np.abs(burn_) / 6) * .32)
        if kind == 2: fill(RED * .35, cover(disc(x + w / 2, top - 48, 3.5))); note('beacon', x + w / 2 + OX, top - 48 + OY)
    q = F.Picture(); q.put(air.rgb, air.a); q.put(p.rgb, p.a); p = q; p.put(air.rgb, air.a * .55)      # the glow lies behind the towers and a little on them
    g = box(268, 438, 1052, 662, 14); drop(g + 8, 2, 12, .9); ring(g + 8, 14, 'black'); screen(300, 452, 720, g)
    gr = poly([(16, 684), (1304, 684), (1290, 752), (30, 752)]); shade(gr, .7); blackglass(gr); free = (1 - cover(g + 8)) * (1 - cover(gr))
    layer('lit', lit, free); layer('top', top_, free)
    for e, w, gl, k in ((g + 2, 1.8, 9, .5), (gr - 1, 1.6, 8, .4)): burn(p, e, hue, w, gl, k)
    row(300, 84, 719); logo(130, 719, 86); note('volume', 1086 + OX, 719 + OY)
    for i, n in enumerate(['pin', 'min', 'close']): small(n, 1178 + i * 38, 719)
    layer('base', p)

with zipfile.ZipFile(os.path.join(F.ASSETS, 'shape-%s.zip' % name), 'w', zipfile.ZIP_STORED) as z:
    z.writestr('notes.txt', '\n'.join(notes))
    for n, data in layers: z.writestr(n + '.png', data)
print(name, len(layers), 'layers', sum(len(d) for _, d in layers) // 1024, 'KB', flush=True)
