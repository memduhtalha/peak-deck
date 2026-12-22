# Housings whose frame, knob and keys need not be metal: python tools/looks.py [names]
# A look says what every part is made of; shapes, positions and lettering come from faceplate.py, helpers from skins.py.
# Writes assets/<name>.png and assets/<name>-down.png (all keys pressed).
import importlib
import sys
import numpy as np
from scipy.ndimage import gaussian_filter
import faceplate as F
import skins as S
X, Y, K, W, H = F.X, F.Y, F.K, F.W, F.H
cover, ramp, smooth, box, disc = F.cover, F.ramp, F.smooth, F.box, F.disc
FILES = ('stone', 'plastic', 'cloth', 'glow', 'din', 'night', 'craft')
SYMBOLS = ('prev', 'next', 'play', 'min', 'close', 'shuffle', 'repeat', 'heart')


def rgb(*c): return np.array(c, np.float32)


def full(c): return np.broadcast_to(np.asarray(c, np.float32), X.shape + (3,)).copy()


def normals(d, width, blur=0.8):   # of a round bar that follows an edge; ny < 0 looks up to the light
    nx, ny, _ = F.slope(gaussian_filter(F.tube(d, width), blur))
    return nx, ny


def satin(colour, nx, ny, gloss=0.25, tight=0.16, depth=0.45):
    """Light from above on something that is not metal: soft shade, and a highlight as strong as gloss.
    colour: (3,) or a picture; tight: width of the highlight; depth: how dark the lower side gets."""
    c = np.asarray(colour, np.float32)
    shade = 1 - depth * 0.35 - depth * 1.0 * np.clip(ny, -0.45, 1) - depth * 0.15 * nx
    shine = gloss * np.exp(-((ny + 0.52 + 0.12 * nx) / tight) ** 2) + gloss * 0.22 * np.exp(-((ny - 0.62) / 0.12) ** 2)
    return c * shade[..., None] + shine[..., None]


class Look:
    en = de = ''                   # the name in the menu
    lines = '#50555F'              # the three strokes in the lower right corner, must be seen on the front
    grip, lip = 1, 0.2             # how strong the ribs of the knob and the bright lip of the corner are (0 to 1)
    ink = 'dark'                   # lettering of the keys: dark, white, or a colour (r, g, b)
    knob_ink = None                # the word VOL, if it needs another one
    under = 1                      # the light line below every part: strong on varnish, weak on cloth
    seam = 0.04                    # the dark line between frame and front
    ring = 0.05                    # the channel of the light ring round the knob

    def front(self): raise NotImplementedError                 # picture of the whole front
    def frame(self, d, width, part): raise NotImplementedError  # a bar along an edge; part: body, window, knob, top, key
    def lip_(self, t): return full(rgb(1, 1, 1)) * ramp(t, [(0, .03), (.5, .10), (.93, .34), (1, .5)])[..., None]     # step into the glass, t: 0 top, 1 bottom
    def top(self, c, ang, r): raise NotImplementedError         # the round top of the knob; c: distance to its edge, r: to its middle
    def cap(self, c, t, arch, cx, cy, half, name, down): raise NotImplementedError   # a key; c: distance to its edge, t: -1 top, 1 bottom


def write(p, m, how):
    if isinstance(how, str) and how == 'dark': p.light(np.roll(m, K, 0) * .30); p.put(np.full_like(m, .10), m)
    elif isinstance(how, str): p.put(np.full_like(m, .92), m)
    else: p.put(full(how), m)


def build(k, down):
    if hasattr(k, 'picture'): return k.picture(down)          # a housing of another shape
    p = F.Picture()
    d = box(*F.BODY, 178, 138, 0.055)
    for dy, blur, s in ((6, 5, .40), (13, 11, .42)):
        m = F.shadow(d, dy, blur, s); p.put(np.zeros_like(m), m)
    p.put(np.clip(k.frame(d, 17, 'body'), 0, 1.05), cover(d))
    p.put(np.full_like(d, k.seam), cover(d - 15))
    inner = d - 17
    nx, ny, _ = F.slope(gaussian_filter(np.minimum(inner, 12), 2))
    edge = np.exp(-np.maximum(inner, 0) / 5)
    p.put(np.clip(k.front() * (1 + edge * (0.9 * ny - 0.25))[..., None], 0, 1.05), cover(inner))

    d = box(*F.BEZEL, 64, None, 0.03)
    p.dark(np.clip(F.shadow(d + 2, 6, 7, .75), 0, 1) * (1 - cover(d)))
    p.light(np.clip(cover(d + 2.2) - cover(d + .6), 0, 1) * .22 * k.under * smooth(-40, 120, Y - 176))
    p.put(np.clip(k.frame(d, 15, 'window'), 0, 1.05), cover(d))
    p.put(np.clip(k.lip_((Y - F.BEZEL[1]) / (F.BEZEL[3] - F.BEZEL[1])), 0, 1), cover(d - 13))
    F.panel(p, d - 17)

    cx, cy = F.KNOB
    ang, r, d = np.arctan2(Y - cy, X - cx), np.hypot(X - cx, Y - cy), disc(cx, cy, 96)
    p.dark(np.clip(F.shadow(d, 14, 9, .62, 3), 0, 1)); p.dark(np.clip(F.shadow(d + 2, 3, 3, .5), 0, 1))
    p.light(np.clip(cover(d + 5) - cover(d + 3.4), 0, 1) * .3 * k.under * smooth(-20, 90, Y - cy))
    p.put(ramp((Y - cy) / 100, [(-1, .03), (1, .12)]), cover(d + 3.4))
    p.put(np.clip(k.frame(d, 30, 'knob'), 0, 1.05), cover(d))
    p.put(np.full_like(X, k.ring), cover(disc(cx, cy, 72)))
    e = disc(cx, cy, 65)
    p.put(np.clip(k.frame(e, 9, 'top'), 0, 1.05), cover(e))
    c = e - 5
    p.put(np.clip(k.top(c, ang, r), 0, 1.05), cover(c))
    write(p, F.letters('VOL', cx, cy, 13, 1), k.ink if k.knob_ink is None else k.knob_ink)

    keys = [(n, disc(a, b, q), a, b, q) for n, a, b, q in F.ROUND] + [(n, box(a, b, q, s, (s - b) / 2), (a + q) / 2, (b + s) / 2, (s - b) / 2) for n, a, b, q, s in F.PILLS]
    for n, d, cx, cy, half in keys:
        gap, wide = (1.6, 2.6) if half < 14 else (3.2, 5.0)
        p.dark(np.clip(F.shadow(d + gap, 3, 3.5, .45), 0, 1))
        p.light(np.clip(cover(d + gap + 1.5) - cover(d + gap), 0, 1) * .25 * k.under * smooth(-half * .2, half, Y - cy))
        p.put(ramp((Y - cy) / (half + gap), [(-1, .02), (.4, .06), (1, .16)]), cover(d + gap))
        p.put(np.clip(k.frame(d, wide * 2, 'key') * (.74 if down else 1), 0, 1.05), cover(d))
        c, t = d - wide, (Y - cy) / (half - wide)
        p.put(np.clip(k.cap(c, t, t + .16 * ((X - cx) / half) ** 2, cx, cy, half, n, down), 0, 1.04), cover(c))
        m = F.symbol(n, cx, cy + down, {'play': 1.35, 'prev': 1.05, 'next': 1.05}.get(n, .95)) if n in SYMBOLS else F.letters(n, cx, cy + down, 11.8 if n == 'MENU' else 13, .5)
        write(p, m, k.ink)
    return p


def every():                       # all looks there are, by the name of their file
    found = {}
    for m in FILES:
        try: found.update(importlib.import_module(m).LOOKS)
        except ModuleNotFoundError as e:
            if e.name != m: raise
    return found


if __name__ == '__main__':
    looks = every()
    for name in sys.argv[1:] or looks:
        build(looks[name](), False).save(name + '.png')
        if getattr(looks[name], 'sky', False): sys.modules[looks[name].__module__].save_sky(looks[name](), name)       # turns, see src/Sky.cs
        build(looks[name](), True).only_keys().save(name + '-down.png')
        if hasattr(looks[name], 'light'): sys.modules[looks[name].__module__].save_light(looks[name](), name)       # fades in and out, see src/Live.cs
        print(name, flush=True)
