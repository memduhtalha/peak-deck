# The light of the living housings: up to three pictures that fade in and out over the front, see src/Live.cs.
from looks import *
from PIL import Image
BIG = W > 1000
INNER = box(*F.BODY, 178, 138, 0.055) - 17 if BIG else box(*F.BODY, 46) - 10.5


def layer(light):                  # light as a picture that can be laid over another one
    a = np.clip(light.max(axis=2), 0, 1)
    return np.clip(light / np.maximum(a, 1e-4)[..., None], 0, 1), a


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
        one = look.light(i)
        if one is None: continue
        c, a = one
        a = a * m * 255                # rounded by chance: no steps in soft light
        a = np.floor(a + g.random(a.shape)) * (a > 1.2)
        c = np.where(a[..., None] < 90, np.round(c * 31) / 31, np.round(c * 85) / 85) * (a > 0)[..., None]       # weak light needs no fine colours
        Image.fromarray(np.dstack([c * 255 + .5, np.clip(a, 0, 255)]).astype(np.uint8), 'RGBA').save(F.RENDERS + '/%s-light%d.png' % (name, i), optimize=True)


def window(look):
    """The housing with a window where the front was, for what moves behind it. Shadows and reflections stay in the glass."""
    real, shots = look.front, []
    for flat in (0, 1, None):
        look.front = (lambda: look.fixed()) if flat is None else (lambda: np.full(X.shape + (3,), flat, np.float32))
        shots.append(build(look, False))
    look.front = real
    dark, white, p = shots
    through = np.clip((white.rgb - dark.rgb).max(axis=2), 0, 1) * p.a
    a = np.maximum(p.a - through, np.clip((p.rgb * p.a[..., None]).max(axis=2), 0, 1) * (through > .004))
    p.rgb = np.clip(p.rgb * p.a[..., None] / np.maximum(a, 1e-4)[..., None], 0, 1)
    p.a = np.where(through > .004, np.clip(a, 0, 1), p.a)
    return p
