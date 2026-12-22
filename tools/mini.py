# Renders the frames of the mini mode: python tools/mini.py [names]   (needs numpy, scipy, pillow)
# Only the display, in a slim frame of the same material as the housing.
# Writes assets/mini-<name>.png for every housing and assets/mini-glass.png.
# The positions must match src/Mini.cs.
import os
import sys
KEYS = os.environ.get('MINI_KEYS') == '1'     # the frame with a row of keys below the display
os.environ['FACE_SIZE'] = '898x392' if KEYS else '898x306'
import numpy as np
from scipy.ndimage import gaussian_filter, gaussian_filter1d
import faceplate as F
F.BODY = (14, 8, 884, 367 if KEYS else 281)
SLIM = (14, 8, 884, 281)        # the window stays where it is in both
# the row of keys: name, centre, half height, round or long (see src/Mini.cs)
ROW_Y = 314
ROW = [('SRC', 104, 20, False), ('prev', 214, 21, True), ('play', 292, 27, True), ('next', 370, 21, True),
       ('speaker', 470, 20, False), ('heart', 556, 21, True), ('shrink', 640, 20, False), ('grow', 742, 20, False), ('close', 836, 16, True)]
import skins as S
import looks as L
X, Y, K, W, H = F.X, F.Y, F.K, F.W, F.H
cover, ramp, smooth, box = F.cover, F.ramp, F.smooth, F.box
R = 46


def front(key):
    if key not in ('face', 'dark'): return S.SKINS[key][0]()
    tone = S.room(2.2)
    grain = gaussian_filter1d(np.random.default_rng(4).normal(0, 1, (H * K, W * K)).astype(np.float32), 60, axis=1)
    tone = tone + grain / grain.std() * 0.011
    if key == 'dark': tone = 0.03 + np.clip(tone, 0, 1.2) ** 2.0 * 0.15
    return F.tint(tone)


def build(key):
    F.DARK = key == 'dark'
    metal = S.METAL['silver' if key in ('face', 'dark') else S.SKINS[key][1]]
    paint = (lambda v: F.tint(v)) if key in ('face', 'dark') else (lambda v: S.colours(v, metal))
    p = F.Picture()
    d = box(*F.BODY, R)
    for dy, blur, s in ((3, 3, .42), (7, 6, .40)):
        m = F.shadow(d, dy, blur, s); p.put(np.zeros_like(m), m)
    p.put(paint(S.bar(d, 10)), cover(d))
    p.put(np.full_like(d, .05), cover(d - 9))
    inner = d - 10.5
    rgb = front(key)
    nx, ny, _ = F.slope(gaussian_filter(np.minimum(inner, 8), 1.4))
    rgb = rgb * (1 + np.exp(-np.maximum(inner, 0) / 3.5) * (0.9 * ny - 0.1))[..., None]
    p.put(np.clip(rgb, 0, 1.05), cover(inner))
    if KEYS:
        for name, cx, half, rnd in ROW:
            k = F.disc(cx, ROW_Y, half) if rnd else box(cx - half * 2.2, ROW_Y - half, cx + half * 2.2, ROW_Y + half, half)
            F.key(p, k, cx, ROW_Y, half, name, False, 18 if name == 'SRC' else None)
    g = box(*SLIM, R) - 23         # the window
    p.dark(np.clip(F.shadow(g + 2, 2, 3, .6), 0, 1) * (1 - cover(g)))
    p.put(paint(S.bar(g, 10)), cover(g))
    p.put(ramp((Y - 31) / 227, [(0, .04), (.5, .12), (.93, .45), (1, .7)]), cover(g - 9))
    g = g - 11
    black = 0.022 + 0.05 * np.exp(-np.maximum(g, 0) / 12) * smooth(0.4, 1, (Y - 31) / 227)
    p.put(np.dstack([black, black * 1.06, black * 1.25]), cover(g))
    return p


def build_look(k):                 # a housing from looks.py: nothing of it has to be metal
    p = F.Picture()
    d = box(*F.BODY, R)
    for dy, blur, s in ((3, 3, .42), (7, 6, .40)):
        m = F.shadow(d, dy, blur, s); p.put(np.zeros_like(m), m)
    p.put(np.clip(k.frame(d, 10, 'body'), 0, 1.05), cover(d))
    p.put(np.full_like(d, k.seam), cover(d - 9))
    inner = d - 10.5
    nx, ny, _ = F.slope(gaussian_filter(np.minimum(inner, 8), 1.4))
    p.put(np.clip(k.front() * (1 + np.exp(-np.maximum(inner, 0) / 3.5) * (0.9 * ny - 0.1))[..., None], 0, 1.05), cover(inner))
    if KEYS:
        for name, cx, half, rnd in ROW:
            d = F.disc(cx, ROW_Y, half) if rnd else box(cx - half * 2.2, ROW_Y - half, cx + half * 2.2, ROW_Y + half, half)
            p.dark(np.clip(F.shadow(d + 3.2, 3, 3.5, .45), 0, 1))
            p.put(ramp((Y - ROW_Y) / (half + 3.2), [(-1, .02), (.4, .06), (1, .16)]), cover(d + 3.2))
            p.put(np.clip(k.frame(d, 10, 'key'), 0, 1.05), cover(d))
            c, t = d - 5, (Y - ROW_Y) / (half - 5)
            p.put(np.clip(k.cap(c, t, t + .16 * ((X - cx) / half) ** 2, cx, ROW_Y, half, name, False), 0, 1.04), cover(c))
            size = {'play': 1.35, 'prev': 1.05, 'next': 1.05, 'speaker': 1.75, 'grow': 1.65, 'shrink': 1.65}.get(name, .95)
            L.write(p, F.letters(name, cx, ROW_Y, 18, .5) if name == 'SRC' else F.symbol(name, cx, ROW_Y, size), k.ink)
    g = box(*SLIM, R) - 23
    p.dark(np.clip(F.shadow(g + 2, 2, 3, .6), 0, 1) * (1 - cover(g)))
    p.put(np.clip(k.frame(g, 10, 'window'), 0, 1.05), cover(g))
    p.put(np.clip(k.lip_((Y - 31) / 227), 0, 1), cover(g - 9))
    g = g - 11
    black = 0.022 + 0.05 * np.exp(-np.maximum(g, 0) / 12) * smooth(0.4, 1, (Y - 31) / 227)
    p.put(np.dstack([black, black * 1.06, black * 1.25]), cover(g))
    return p


def glass():
    p = F.Picture()
    d = box(*F.BODY, R) - 34
    curve = 92 + 46 * ((X - 190) / 640) ** 2 - 52 * ((X - 190) / 640)
    a = 0.11 * smooth(0, 1.6, curve - Y) * ramp(Y, [(40, 1.0), (110, 0.42)])
    s = X + 0.55 * (Y - 60)
    a += 0.05 * smooth(0, 3, s - 640) * smooth(0, 3, 704 - s) + 0.03 * smooth(0, 3, s - 716) * smooth(0, 3, 730 - s)
    p.put(np.dstack([np.full_like(X, .90), np.full_like(X, .95), np.ones_like(X)]), np.clip(a, 0, 1) * cover(d))
    return p


if __name__ == '__main__':
    new = L.every()
    for key in sys.argv[1:] or ['face', 'dark'] + list(S.SKINS) + list(new):
        (build_look(new[key]()) if key in new else build(key)).save(('minikeys-' if KEYS else 'mini-') + key + '.png')
        print(key, flush=True)
    if not KEYS: glass().save('mini-glass.png')
