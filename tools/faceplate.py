# Renders the chrome faceplate: python tools/faceplate.py   (needs numpy, scipy, pillow)
# Every part is a height field; its slope decides what it mirrors (bright sky, dark horizon, floor).
# Writes face.png, face-down.png (all keys pressed), glass.png and grip.png at twice the size,
# and the same in smoked chrome: dark.png, dark-down.png, and letters.png with the lit lettering
# (only its strength; the program gives it the colour of the display).
# The housings in other materials come from skins.py and looks.py. They all go to renders/; afterwards run pack.py.
# The positions below must match BuildFaceplate() in src/Deck.cs.
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import gaussian_filter, gaussian_filter1d

ASSETS = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'assets')
RENDERS = os.path.join(ASSETS, '..', 'renders')     # large; pack.py makes the small ones for the program
os.makedirs(RENDERS, exist_ok=True)
W, H = [int(v) for v in os.environ.get('FACE_SIZE', '1240x476').split('x')]      # other sizes: mini.py
K = 2
DARK = False
LIT = np.zeros((H * K, W * K), np.float32)
Y, X = np.mgrid[0:H * K, 0:W * K].astype(np.float32)
X = (X + 0.5) / K
Y = (Y + 0.5) / K

BODY = (22, 16, 1218, 432)
BEZEL = (274, 38, 1126, 314)
KNOB = (166, 184)
ROUND = [('SRC', 136, 337, 26), ('MENU', 212, 367, 26), ('play', 452, 367, 35), ('shuffle', 276, 367, 20), ('repeat', 628, 367, 20), ('heart', 680, 367, 20),
         ('min', 1127, 61, 9), ('close', 1151, 79, 9)]
PILLS = [('prev', 310, 346, 400, 388), ('next', 504, 346, 594, 388)]
PILLS += [(n, 722 + i * 126, 346, 836 + i * 126, 388) for i, n in enumerate(['VIS', 'DISP', 'LIST'])]


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def ramp(x, stops):
    return np.interp(x, [s[0] for s in stops], [s[1] for s in stops]).astype(np.float32)


# signed distance to the edge, positive inside
def box(x0, y0, x1, y1, r_left, r_right=None, bulge=0.0):
    r_right = r_left if r_right is None else r_right
    cx, cy, hx, hy = (x0 + x1) / 2, (y0 + y1) / 2, (x1 - x0) / 2, (y1 - y0) / 2
    dx = X - cx
    dy = (Y - cy) * (1 + bulge * (dx / hx) ** 2)
    r = np.where(dx < 0, r_left, r_right)
    qx, qy = np.abs(dx) - hx + r, np.abs(dy) - hy + r
    return r - np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) - np.minimum(np.maximum(qx, qy), 0)


def disc(cx, cy, r):
    return r - np.hypot(X - cx, Y - cy)


def cover(d):                      # anti-aliased coverage
    return np.clip(d * K + 0.5, 0, 1)


def slope(height):
    gy, gx = np.gradient(height, 1.0 / K)
    n = 1 / np.sqrt(gx * gx + gy * gy + 1)
    return -gx * n, -gy * n, n


SKY = [(-1, 0.50), (-0.8, 0.86), (-0.55, 1.04), (-0.28, 0.94), (-0.08, 0.72), (0.0, 0.50), (0.07, 0.17), (0.2, 0.24),
       (0.42, 0.50), (0.66, 0.90), (0.8, 0.80), (1, 0.26)]


def chrome(nx, ny):
    v = ramp(np.clip(ny + 0.42 * nx, -1, 1), SKY)
    return 0.03 + v ** 1.7 * 0.42 if DARK else v


def tube(d, width):                # a round bar following the edge
    t = np.clip(d / width, 0, 1) * 2 - 1
    return np.sqrt(np.maximum(1 - t * t, 0.0)) * width / 2


def tint(v, warm=0.0):             # neutral silver, a little blue in the shadows
    v = v[..., None]
    return v * np.array([1.0, 1.0, 1.0]) + (1 - np.clip(v, 0, 1)) * np.array([-0.012, 0.0, 0.022]) + warm


class Picture:
    def __init__(self):
        self.rgb = np.zeros((H * K, W * K, 3), np.float32)
        self.a = np.zeros((H * K, W * K), np.float32)

    def put(self, color, alpha):
        color = np.asarray(color, np.float32)
        if color.ndim == 2: color = tint(color)
        out = alpha + self.a * (1 - alpha)
        self.rgb = (color * alpha[..., None] + self.rgb * (self.a * (1 - alpha))[..., None]) / np.maximum(out, 1e-5)[..., None]
        self.a = out

    def dark(self, alpha):         # shadow on what is already there
        self.rgb = self.rgb * (1 - alpha * (self.a > 0))[..., None]

    def light(self, amount):
        self.rgb = self.rgb + (amount * (self.a > 0))[..., None]

    def only_keys(self):           # a picture of pressed keys needs nothing else: much smaller
        near = np.zeros((H * K, W * K), bool)
        for _, cx, cy, r in ROUND: near |= np.hypot(X - cx, Y - cy) < r + 9
        for _, x0, y0, x1, y1 in PILLS: near |= (X > x0 - 9) & (X < x1 + 9) & (Y > y0 - 9) & (Y < y1 + 9)
        self.rgb[~near] = 0
        self.a[~near] = 0
        return self

    def save(self, name):
        pixels = np.dstack([np.clip(self.rgb, 0, 1), np.clip(self.a, 0, 1)])
        Image.fromarray((pixels * 255 + 0.5).astype(np.uint8), 'RGBA').save(os.path.join(ASSETS if 'glass' in name else RENDERS, name), optimize=True)


def shadow(d, dy, blur, strength, dx=0):
    m = cover(d)
    m = np.roll(np.roll(m, int(dy * K), 0), int(dx * K), 1)
    return gaussian_filter(m, blur * K) * strength


# ---------- lettering ----------
def font(size):
    return ImageFont.truetype('C:/Windows/Fonts/bahnschrift.ttf', int(size * K))


def ink(draw_it):
    m = Image.new('L', (W * K, H * K), 0)
    draw_it(ImageDraw.Draw(m))
    return np.asarray(m, np.float32) / 255


def letters(s, x, y, size, space=0.0, bold=True):
    def go(d):
        f = font(size)
        if bold: f.set_variation_by_axes([700, 100])
        w = sum(d.textlength(c, font=f) for c in s) + space * K * (len(s) - 1)
        px = x * K - w / 2
        for c in s:
            d.text((px, y * K), c, font=f, fill=255, anchor='lm')
            px += d.textlength(c, font=f) + space * K
    return ink(go)


def symbol(kind, x, y, k):
    def go(d):
        def poly(*v): d.polygon([c * K for c in v], fill=255)
        def bar(x0, y0, x1, y1): d.rectangle([x0 * K, y0 * K, x1 * K, y1 * K], fill=255)
        def tri(cx, s): poly(cx - 5 * k * s, y - 7 * k, cx + 6 * k * s, y, cx - 5 * k * s, y + 7 * k)
        if kind == 'play':
            tri(x - 8 * k, 1); bar(x + 2 * k, y - 7 * k, x + 5.5 * k, y + 7 * k); bar(x + 9 * k, y - 7 * k, x + 12.5 * k, y + 7 * k)
        elif kind in ('next', 'prev'):
            s = 1 if kind == 'next' else -1
            tri(x - 7 * k * s, s); tri(x + 4 * k * s, s); bx = x + 11.5 * k * s
            bar(bx - 1.4 * k, y - 7 * k, bx + 1.4 * k, y + 7 * k)
        elif kind in ('up', 'down'):
            s = -1 if kind == 'up' else 1
            poly(x - 8 * k, y - 4 * k * s, x + 8 * k, y - 4 * k * s, x, y + 6 * k * s)
        elif kind == 'shuffle':
            def way(v, width=1.9): d.line([c * K for c in v], fill=255, width=int(round(width * K)), joint='curve')
            for s in (1, -1):
                way([x - 7, y - 3.8 * s, x - 4, y - 3.8 * s, x + 1.5, y + 3.8 * s, x + 4, y + 3.8 * s])
                poly(x + 3.6, y + 3.8 * s - 3.1, x + 8.2, y + 3.8 * s, x + 3.6, y + 3.8 * s + 3.1)
        elif kind == 'repeat':
            def way(v, width=1.9): d.line([c * K for c in v], fill=255, width=int(round(width * K)), joint='curve')
            for s in (1, -1):
                way([x - 6.6 * s, y + 0.8 * s, x - 6.6 * s, y - 2.2 * s, x - 5 * s, y - 3.8 * s, x + 2.6 * s, y - 3.8 * s])
                poly(x + 2 * s, y - 3.8 * s - 3.1, x + 6.6 * s, y - 3.8 * s, x + 2 * s, y - 3.8 * s + 3.1)
        elif kind == 'speaker':
            bar(x - 8 * k, y - 3 * k, x - 4 * k, y + 3 * k); poly(x - 4 * k, y - 3 * k, x + 1 * k, y - 7.5 * k, x + 1 * k, y + 7.5 * k, x - 4 * k, y + 3 * k)
            for r in (4.5, 8.0):
                d.arc([(x + 1 * k - r * k) * K, (y - r * k) * K, (x + 1 * k + r * k) * K, (y + r * k) * K], start=-50, end=50, fill=255, width=int(round(1.9 * K)))
        elif kind in ('grow', 'shrink'):
            for side in (-1, 1):
                tip, base = (x + side * 11 * k, x + side * 4 * k) if kind == 'grow' else (x + side * 2.5 * k, x + side * 9.5 * k)
                poly(tip, y, base, y - 5 * k, base, y + 5 * k)
                stem = (x + side * 1 * k, base) if kind == 'grow' else (base, x + side * 12 * k)
                bar(min(stem), y - 1.3 * k, max(stem), y + 1.3 * k)
        elif kind == 'heart':
            r = 4.2 * k
            d.ellipse([(x - 2 * r) * K, (y - 4.6 * k - r) * K, x * K, (y - 4.6 * k + r) * K], fill=255)
            d.ellipse([x * K, (y - 4.6 * k - r) * K, (x + 2 * r) * K, (y - 4.6 * k + r) * K], fill=255)
            poly(x - 2 * r + 0.3, y - 3.4 * k, x + 2 * r - 0.3, y - 3.4 * k, x, y + 7 * k)
        elif kind == 'min':
            bar(x - 4, y - 0.8, x + 4, y + 0.8)
        elif kind == 'pin':
            bar(x - 2.8, y - 4.4, x + 2.8, y - 3); bar(x - 1.6, y - 3, x + 1.6, y + 0.4)
            bar(x - 3.4, y + 0.2, x + 3.4, y + 1.6); bar(x - 0.5, y + 1.6, x + 0.5, y + 4.8)
        else:
            d.line([(x - 3.5) * K, (y - 3.5) * K, (x + 3.5) * K, (y + 3.5) * K], fill=255, width=int(1.7 * K))
            d.line([(x - 3.5) * K, (y + 3.5) * K, (x + 3.5) * K, (y - 3.5) * K], fill=255, width=int(1.7 * K))
    return ink(go)


def engrave(p, m, depth=0.10):     # dark letters with a bright lower lip
    if DARK:                       # a window in the key, lit from behind
        p.put(np.full_like(m, 0.10), m)
        np.maximum(LIT, m, out=LIT)
        return
    p.light(np.roll(m, K, 0) * 0.45)
    p.put(np.full_like(m, depth), m)


# ---------- parts ----------
def plate(p):
    d = box(*BODY, 178, 138, 0.055)
    for dy, blur, s in ((6, 5, 0.40), (13, 11, 0.42)):
        m = shadow(d, dy, blur, s)
        p.put(np.zeros_like(m), m)
    # outer chrome bar
    h = tube(d, 17)
    nx, ny, _ = slope(gaussian_filter(h, 0.8))
    p.put(chrome(nx, ny), cover(d))
    # seam, then the mirror-finished front
    p.put(np.full_like(d, 0.07), cover(d - 15))
    inner = d - 17
    cx, cy = (BODY[0] + BODY[2]) / 2, (BODY[1] + BODY[3]) / 2
    u, v = (X - cx) / 600, (Y - cy) / 208
    bend = v + 0.16 * u * u - 0.05 * np.sin(u * 3.1 + 0.6)          # the horizon bows across the front
    tone = ramp(bend, [(-1.1, 0.93), (-0.72, 0.82), (-0.35, 0.66), (0.0, 0.51), (0.18, 0.40), (0.235, 0.31), (0.27, 0.66),
                       (0.45, 0.80), (0.75, 0.68), (1.15, 0.42)])
    tone = gaussian_filter(tone, 2.2 * K)
    for at, wide, s in ((-0.93, 0.05, 0.20), (-0.80, 0.018, 0.16), (0.90, 0.035, 0.20), (0.985, 0.012, 0.14), (0.10, 0.10, 0.07)):
        tone = tone + s * np.exp(-((u + 0.11 * v - at) / wide) ** 2)  # tall lamps mirrored in it
    grain = gaussian_filter1d(np.random.default_rng(4).normal(0, 1, (H * K, W * K)).astype(np.float32), 60, axis=1)
    tone = tone + grain / grain.std() * 0.011
    edge = np.exp(-np.maximum(inner, 0) / 5)
    nx, ny, _ = slope(gaussian_filter(np.minimum(inner, 12), 2))
    tone = tone + edge * (0.45 * ny + 0.10)
    if DARK: tone = 0.03 + np.clip(tone, 0, 1.2) ** 2.0 * 0.15
    p.put(np.clip(tone, 0, 1.05), cover(inner))


def window(p):
    d = box(*BEZEL, 64, None, 0.03)
    p.dark(np.clip(shadow(d + 2, 6, 7, 0.75), 0, 1) * (1 - cover(d)))
    p.light(np.clip(cover(d + 2.2) - cover(d + 0.6), 0, 1) * 0.35 * smooth(-40, 120, Y - 176))
    h = tube(d, 15)
    nx, ny, _ = slope(gaussian_filter(h, 0.8))
    p.put(chrome(nx, ny), cover(d))
    # inner step the other way round: light falls on its lower half
    step = d - 13
    p.put(ramp((Y - BEZEL[1]) / (BEZEL[3] - BEZEL[1]), [(0, 0.05), (0.5, 0.16), (0.93, 0.55), (1, 0.8)]), cover(step))
    panel(p, d - 17)


def panel(p, g):                   # behind the glass: black, with the logo and small lettering
    black = 0.022 + 0.05 * np.exp(-np.maximum(g, 0) / 12) * smooth(0.4, 1, (Y - 38) / 276)
    p.put(np.dstack([black, black * 1.06, black * 1.25]), cover(g))
    logo = Image.open(os.path.join(ASSETS, 'logo.png')).convert('RGBA')
    lh = 26 * K
    logo = logo.resize((round(logo.width * lh / logo.height), lh), Image.LANCZOS)
    full = Image.new('RGBA', (W * K, H * K), (0, 0, 0, 0))
    full.paste(logo, (326 * K, 54 * K - 1))
    full = np.asarray(full, np.float32) / 255
    p.put(full[..., :3], full[..., 3])
    for s, x, y in (('DIGITAL MEDIA RECEIVER', 700, 67), ('RD-60     50W x 4', 700, 289)):
        p.put(np.full_like(X, 0.58), letters(s, x, y, 10, 3, False))


def glass(p):                      # lies over the running display
    d = box(*BEZEL, 64, None, 0.03) - 17
    a = np.zeros_like(X)
    curve = 118 + 66 * ((X - 250) / 860) ** 2 - 70 * ((X - 250) / 860)          # a bright ceiling, cut off by a curve
    a += 0.15 * smooth(0, 1.6, curve - Y) * ramp(Y, [(50, 1.0), (130, 0.42)])
    s = X + 0.55 * (Y - 60)
    a += 0.060 * smooth(0, 3, s - 905) * smooth(0, 3, 985 - s) + 0.035 * smooth(0, 3, s - 998) * smooth(0, 3, 1014 - s)
    a += 0.16 * np.exp(-np.maximum(d, 0) / 2.2) * smooth(190, 310, Y)
    p.put(np.dstack([np.full_like(X, 0.90), np.full_like(X, 0.95), np.ones_like(X)]), np.clip(a, 0, 1) * cover(d))


def key(p, d, cx, cy, half, name, down, label=None):
    x0, x1 = int((cx - half * 2.2 - 14) * K), int((cx + half * 2.2 + 14) * K)
    y0, y1 = int((cy - half - 16) * K), int((cy + half + 22) * K)
    small = half < 14
    gap, rim = (1.6, 2.6) if small else (3.2, 5.0)
    p.dark(np.clip(shadow(d + gap, 3, 3.5, 0.45), 0, 1))
    # the hole it sits in: dark above, a bright lip below
    p.light(np.clip(cover(d + gap + 1.5) - cover(d + gap), 0, 1) * 0.5 * smooth(-half * 0.2, half, Y - cy))
    p.put(ramp((Y - cy) / (half + gap), [(-1, 0.02), (0.4, 0.07), (1, 0.22)]), cover(d + gap))
    # polished rim
    nx, ny, _ = slope(gaussian_filter(tube(d, rim * 2), 0.6))
    v = chrome(nx, ny)
    p.put(v * (0.72 if down else 1), cover(d))
    # cap: a cushion that mirrors the room
    c = d - rim
    t = (Y - cy) / (half - rim)
    if down:
        tone = ramp(t, [(-1, 0.34), (-0.5, 0.54), (0.2, 0.68), (1, 0.84)])
    else:
        arch = t + 0.16 * ((X - cx) / half) ** 2 * (1 if abs(x1 - x0) else 0)
        tone = ramp(arch, [(-1, 1.0), (-0.45, 0.93), (0.02, 0.83), (0.10, 0.69), (0.55, 0.76), (1.1, 0.95)])
        tone = tone + 0.20 * np.exp(-((t + 0.80) / 0.13) ** 2) * np.exp(-((X - cx) / (half * 0.62)) ** 2)
    tone = tone - 0.30 * np.exp(-np.maximum(c, 0) / 1.3)
    if DARK: tone = 0.025 + np.clip(tone, 0, 1.3) ** 2.2 * 0.11
    p.put(np.clip(tone, 0, 1.04), cover(c))
    move = 1 if down else 0
    if name in ('prev', 'next', 'play', 'up', 'down', 'min', 'close', 'pin', 'shuffle', 'repeat', 'heart', 'speaker', 'grow', 'shrink'):
        m = symbol(name, cx, cy + move, {'play': 1.35, 'prev': 1.05, 'next': 1.05, 'speaker': 1.75, 'grow': 1.65, 'shrink': 1.65}.get(name, 0.95))
    else:
        m = letters(name, cx, cy + move, label or (11.8 if name == 'MENU' else 13), 0.5)
    engrave(p, m)


def knob(p):
    cx, cy = KNOB
    ang = np.arctan2(Y - cy, X - cx)
    r = np.hypot(X - cx, Y - cy)
    d = disc(cx, cy, 96)
    p.dark(np.clip(shadow(d, 14, 9, 0.62, 3), 0, 1))
    p.dark(np.clip(shadow(d + 2, 3, 3, 0.5), 0, 1))
    p.light(np.clip(cover(d + 5) - cover(d + 3.4), 0, 1) * 0.5 * smooth(-20, 90, Y - cy))
    p.put(ramp((Y - cy) / 100, [(-1, 0.03), (1, 0.16)]), cover(d + 3.4))
    # flank: a wide polished bar
    nx, ny, _ = slope(gaussian_filter(tube(d, 30) * 1.0, 1))
    p.put(chrome(nx, ny), cover(d))
    # channel for the light ring
    ch = disc(cx, cy, 72)
    p.put(np.full_like(X, 0.05), cover(ch))
    # cap edge
    e = disc(cx, cy, 65)
    nx, ny, _ = slope(gaussian_filter(tube(e, 9), 0.7))
    p.put(chrome(nx, ny), cover(e))
    # turned metal: the light gathers in two fans
    c = e - 5
    fan = 0.60 + 0.36 * np.abs(np.cos(ang + 0.95)) ** 7 + 0.20 * np.abs(np.cos(ang - 0.45)) ** 14 - 0.12 * np.abs(np.sin(ang + 0.95)) ** 6
    rings = np.interp(r * 4, np.arange(400), np.random.default_rng(2).normal(0, 1, 400)).astype(np.float32)
    tone = fan + rings * 0.016
    tone = tone - 0.28 * np.exp(-np.maximum(c, 0) / 1.5)
    if DARK: tone = 0.03 + np.clip(tone, 0, 1.2) ** 1.8 * 0.22
    p.put(np.clip(tone, 0, 1.05), cover(c))
    engrave(p, letters('VOL', cx, cy, 13, 1))


def grip():                        # the ribs turn with the volume, the mirror image stays
    size = 200
    yy, xx = np.mgrid[0:size * K, 0:size * K].astype(np.float32)
    xx = (xx + 0.5) / K - size / 2
    yy = (yy + 0.5) / K - size / 2
    r, a = np.hypot(xx, yy), np.arctan2(yy, xx)
    wave = np.cos(a * 60)
    on = smooth(76, 79, r) * smooth(94, 91, r)
    dark = smooth(0.35, 0.95, wave) * 0.72 * on
    lit = smooth(0.35, 0.95, np.cos(a * 60 - 1.9)) * 0.45 * on
    alpha = np.maximum(dark, lit)
    v = np.where(dark >= lit, 0.06, 1.0)
    pixels = np.dstack([v, v, v, alpha])
    Image.fromarray((np.clip(pixels, 0, 1) * 255 + 0.5).astype(np.uint8), 'RGBA').save(os.path.join(ASSETS, 'grip.png'), optimize=True)


def face(down):
    p = Picture()
    plate(p)
    window(p)
    knob(p)
    for name, cx, cy, r in ROUND:
        key(p, disc(cx, cy, r), cx, cy, r, name, down)
    for name, x0, y0, x1, y1 in PILLS:
        key(p, box(x0, y0, x1, y1, (y1 - y0) / 2), (x0 + x1) / 2, (y0 + y1) / 2, (y1 - y0) / 2, name, down)
    return p


if __name__ == '__main__':
    face(False).save('face.png')
    face(True).only_keys().save('face-down.png')
    g = Picture(); glass(g); g.save('glass.png')
    grip()
    DARK = True
    face(True).only_keys().save('dark-down.png')
    LIT[:] = 0                     # only the keys at rest
    face(False).save('dark.png')
    glow = np.clip(gaussian_filter(LIT, 4.5 * K / 2) * 1.2, 0, 1) * 0.42         # more glow makes small letters soft
    Image.fromarray((np.clip(LIT + (1 - LIT) * glow, 0, 1) * 255 + 0.5).astype(np.uint8)).save(os.path.join(ASSETS, 'letters.png'), optimize=True)
    print('ok')
