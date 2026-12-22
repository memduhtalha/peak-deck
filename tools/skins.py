# Renders the housings in other materials: python tools/skins.py [names]   (needs numpy, scipy, pillow)
# Only surfaces and colours live here; shapes, positions and lettering come from faceplate.py.
# Writes assets/<name>.png and assets/<name>-down.png (all keys pressed).
import sys
import numpy as np
from scipy.ndimage import gaussian_filter, gaussian_filter1d, zoom, map_coordinates
from scipy.spatial import cKDTree
import faceplate as F
X, Y, K, W, H = F.X, F.Y, F.K, F.W, F.H
cover, ramp, smooth, box, disc = F.cover, F.ramp, F.smooth, F.box, F.disc


def noise(sx, sy, seed):           # soft random field, features about sx by sy dots large
    fx, fy = max(1, int(sx / 3)), max(1, int(sy / 3))
    r = np.random.default_rng(seed).normal(0, 1, (H * K // fy + 3, W * K // fx + 3)).astype(np.float32)
    r = gaussian_filter(r, (sy * K / fy / 2, sx * K / fx / 2))
    r = zoom(r, (fy, fx), order=1)[:H * K, :W * K]
    return (r - r.mean()) / r.std()


def colours(v, stops):
    v = np.clip(v, 0, 1.1)
    return np.dstack([np.interp(v, [s[0] for s in stops], [s[1][i] for s in stops]) for i in range(3)]).astype(np.float32)


METAL = {
    'silver': [(0, (0, 0, .02)), (.5, (.49, .495, .51)), (1.1, (1.06, 1.06, 1.06))],
    'gold': [(0, (.05, .025, 0)), (.3, (.36, .215, .055)), (.6, (.80, .57, .21)), (.85, (1, .85, .48)), (1.1, (1, .98, .85))],
    'champagne': [(0, (.04, .032, .025)), (.3, (.32, .27, .21)), (.6, (.70, .62, .50)), (.85, (.94, .88, .77)), (1.1, (1, .98, .93))],
    'rose': [(0, (.05, .02, .02)), (.3, (.38, .22, .18)), (.6, (.79, .55, .47)), (.85, (1, .82, .74)), (1.1, (1, .97, .94))],
    'copper': [(0, (.045, .016, .008)), (.3, (.34, .145, .075)), (.6, (.76, .40, .25)), (.85, (.98, .67, .50)), (1.1, (1, .92, .84))],
    'black': [(0, (.015, .015, .02)), (.4, (.055, .057, .063)), (.75, (.20, .205, .22)), (1.1, (.62, .63, .66))],
}


def bar(d, width, blur=0.8):
    nx, ny, _ = F.slope(gaussian_filter(F.tube(d, width), blur))
    return F.chrome(nx, ny)


# ---------- the fronts ----------
CX, CY = (F.BODY[0] + F.BODY[2]) / 2, (F.BODY[1] + F.BODY[3]) / 2
U, V = (X - CX) / 600, (Y - CY) / 208
BEND = V + 0.16 * U * U - 0.05 * np.sin(U * 3.1 + 0.6)


def room(blur):                    # what the front mirrors
    t = ramp(BEND, [(-1.1, 0.93), (-0.72, 0.82), (-0.35, 0.66), (0, 0.51), (0.18, 0.40), (0.235, 0.31), (0.27, 0.66), (0.45, 0.80), (0.75, 0.68), (1.15, 0.42)])
    t = gaussian_filter(t, blur * K)
    for at, wide, s in ((-0.93, 0.05, 0.20), (-0.80, 0.018, 0.16), (0.90, 0.035, 0.20), (0.985, 0.012, 0.14), (0.10, 0.10, 0.07)):
        t = t + s * np.exp(-((U + 0.11 * V - at) / wide) ** 2)
    return t


def lacquer():                     # a bright ceiling with a crisp edge, as in polished varnish
    edge = -0.36 + 0.20 * U * U - 0.05 * np.sin(U * 2.4 + 0.4)
    top = smooth(0.012, -0.012, V - edge) * ramp(V, [(-1.1, 1.0), (-0.3, 0.42)])
    low = np.exp(-((V - 0.97) / 0.10) ** 2) * 0.5
    s = U + 0.16 * V
    lamps = 0.8 * smooth(0, 0.004, s + 0.955) * smooth(0, 0.004, -0.885 - s) + 0.5 * smooth(0, 0.004, s + 0.87) * smooth(0, 0.004, -0.855 - s) + 0.7 * smooth(0, 0.004, s - 0.93) * smooth(0, 0.004, 0.965 - s)
    return top + low + lamps * smooth(1.1, 0.2, np.abs(V))


def carbon():
    c = 5.0
    i, j = np.floor(X / c), np.floor(Y / c)
    warp = (i + j) % 4 < 2
    fx, fy = X / c - i, Y / c - j
    run_v = ((i + j) % 4) % 2      # first or second half of the visible stretch
    along = np.where(warp, np.mod(Y / c + i, 4) / 2, np.mod(X / c + j + 2, 4) / 2)
    across = np.where(warp, fx, fy)
    round_ = 1 - (2 * across - 1) ** 2 * 0.55
    arch = 0.55 + 0.45 * np.sin(np.clip(along % 1, 0, 1) * np.pi)
    threads = 1 + 0.10 * np.sin(across * np.pi * 8)
    light = room(14)
    t = np.where(warp, 0.05 + 0.20 * light, 0.025 + 0.085 * light[:, ::-1]) * round_ * arch * threads
    t = t + 0.085 * lacquer()
    return np.dstack([t, t * 1.015, t * 1.06])


def walnut():
    # boards are cut from a leaning trunk: the rings open into long arches
    heart = 150 + 70 * np.sin(X / 420 + 0.6)
    field = np.sqrt(((Y - heart) / 30) ** 2 + ((X - 700) / 330) ** 2 + 0.4) + 0.42 * noise(620, 60, 1) + 0.10 * noise(300, 14, 2)
    saw = np.mod(field * 1.25, 1)                                    # early wood runs slowly into a dark late line
    rings = saw ** 2.2 * smooth(1, 0.90, saw)
    fine = gaussian_filter1d(noise(8, 1.0, 4), 60 * K, axis=1); fine /= fine.std()
    streak = gaussian_filter1d(noise(8, 3.2, 5), 160 * K, axis=1); streak /= streak.std()
    pores = gaussian_filter1d((np.random.default_rng(6).random((H * K, W * K)) > 0.9965).astype(np.float32), 9 * K, axis=1)
    pores = np.clip(pores * 26, 0, 1)
    v = 0.60 - 0.42 * rings + 0.055 * fine + 0.06 * streak + 0.07 * noise(420, 60, 8) + 0.03 * noise(30, 110, 7) - 0.16 * pores
    rgb = colours(v, [(0, (.085, .036, .018)), (.25, (.20, .092, .044)), (.5, (.395, .205, .100)), (.75, (.55, .32, .170)), (1.05, (.72, .47, .28))])
    light = 0.70 + 0.42 * room(16)
    return rgb * light[..., None] + (0.095 * lacquer())[..., None] * np.array([1.0, .97, .92])


def gold():
    g = np.random.default_rng(4).normal(0, 1, (H * K, W * K)).astype(np.float32)
    brushed = gaussian_filter1d(g, 90, axis=1) + 0.5 * gaussian_filter1d(g[::-1], 22, axis=1)
    brushed /= brushed.std()
    s = U + 0.10 * V
    sheen = 0.42 + 0.34 * np.exp(-((s + 0.62) / 0.20) ** 2) + 0.36 * np.exp(-((s - 0.28) / 0.26) ** 2) + 0.26 * np.exp(-((s - 0.95) / 0.09) ** 2)
    t = sheen + 0.10 * smooth(0.9, -0.9, V) + brushed * 0.040 + 0.10 * (room(8) - 0.6)
    return colours(t, METAL['gold'])


def piano():
    t = 0.010 + 0.175 * lacquer() + 0.012 * room(5)
    return np.dstack([t, t * 1.01, t * 1.06])


def pearl():
    a, b = noise(210, 80, 21), noise(120, 46, 22)
    n = 0.55 * a + 0.35 * b + 0.10 * noise(40, 16, 23) + 1.1 * U + 0.5 * V
    sheen = np.dstack([np.cos(2 * np.pi * (n * 0.62 + p)) for p in (0.0, 0.34, 0.67)])
    layers = 0.5 + 0.5 * np.sin(2 * np.pi * (n * 2.1 + 0.15 * a))
    base = 0.815 + 0.085 * layers + 0.13 * (room(10) - 0.6)
    return np.clip(base[..., None] * np.array([.985, .98, .975]) + sheen * 0.030 * (0.6 + 0.6 * layers)[..., None], 0, .98) + (0.10 * lacquer())[..., None]


def red():
    t = room(12)
    flake = gaussian_filter(np.random.default_rng(31).normal(0, 1, (H * K, W * K)).astype(np.float32), 0.55)
    flake = np.clip(flake / flake.std() - 1.5, 0, 2.2)
    inside = box(*F.BODY, 178, 138, 0.055) - 17
    tone = (0.14 + 0.85 * (t - 0.30)) * (0.55 + 0.45 * smooth(0, 70, inside)) + 0.06
    rgb = colours(tone, [(0, (.10, .0, .006)), (.25, (.27, .004, .015)), (.5, (.56, .012, .028)), (.8, (.86, .06, .06)), (1.1, (1, .30, .22))])
    return rgb + (flake * 0.26 * np.clip(t, .2, 1))[..., None] * np.array([1.0, .42, .34]) + (0.16 * lacquer())[..., None] * np.array([1, .93, .92])


def flakes(seed):
    f = gaussian_filter(np.random.default_rng(seed).normal(0, 1, (H * K, W * K)).astype(np.float32), 0.55)
    return np.clip(f / f.std() - 1.5, 0, 2.2)


def coat(stops, glitter, seed):    # metallic paint under clear varnish, like the red one
    t = room(12)
    inside = box(*F.BODY, 178, 138, 0.055) - 17
    tone = (0.14 + 0.85 * (t - 0.30)) * (0.55 + 0.45 * smooth(0, 70, inside)) + 0.06
    return colours(tone, stops) + (flakes(seed) * 0.26 * np.clip(t, .2, 1))[..., None] * np.array(glitter) + (0.16 * lacquer())[..., None]


def blue():
    return coat([(0, (.0, .008, .05)), (.25, (.004, .035, .16)), (.5, (.012, .10, .37)), (.8, (.07, .27, .70)), (1.1, (.36, .60, 1))], [.45, .68, 1.0], 41)


def green():
    return coat([(0, (.0, .022, .012)), (.25, (.004, .075, .040)), (.5, (.010, .175, .095)), (.8, (.06, .36, .20)), (1.1, (.34, .68, .48))], [.55, .90, .62], 43)


def chameleon():                   # the paint changes its colour with the angle of the light
    t = room(12)
    n = 0.52 + 0.46 * np.sin(U * 2.5 + V * 1.15 + 0.9 * t - 0.5) + 0.03 * noise(160, 70, 51)
    wheel = colours(n, [(0, (.02, .52, .56)), (.28, (.05, .27, .70)), (.52, (.24, .12, .70)), (.76, (.54, .08, .56)), (1.05, (.80, .20, .32))])
    tone = 0.10 + 1.15 * np.clip(t - 0.22, 0, 1)
    bits = flakes(53)
    return wheel * tone[..., None] + (bits * 0.22 * np.clip(t, .2, 1))[..., None] * (0.4 + 0.8 * wheel) + (0.16 * lacquer())[..., None]


def brushed(seed, long_):
    g = np.random.default_rng(seed).normal(0, 1, (H * K, W * K)).astype(np.float32)
    b = gaussian_filter1d(g, long_, axis=1) + 0.5 * gaussian_filter1d(g[::-1], long_ / 4, axis=1)
    return b / b.std()


def copper():
    s_ = U + 0.10 * V
    sheen = 0.40 + 0.36 * np.exp(-((s_ + 0.45) / 0.24) ** 2) + 0.34 * np.exp(-((s_ - 0.42) / 0.22) ** 2) + 0.24 * np.exp(-((s_ - 0.97) / 0.08) ** 2)
    t = sheen + 0.10 * smooth(0.9, -0.9, V) + brushed(61, 100) * 0.042 + 0.10 * (room(8) - 0.6)
    age = np.clip(0.55 * noise(260, 90, 62) + 0.45 * noise(70, 30, 63) - 1.0, 0, 1.4)       # a breath of darker, older copper
    return colours(t, METAL['copper']) * (1 - 0.22 * age)[..., None]


def bent(field, strength, seed):   # the same field, flowing
    a, b = noise(260, 150, seed), noise(230, 140, seed + 1)
    yy, xx = np.mgrid[0:H * K, 0:W * K].astype(np.float32)
    return map_coordinates(field, [yy + a * strength * K, xx + b * strength * K], order=1, mode='reflect')


def veins(sx, sy, seed, width, lean):
    f = bent(noise(sx, sy, seed) + lean * (U * 1.5 + V), 26, seed + 100)
    gy, gx = np.gradient(f)
    away = np.abs(np.mod(f + 0.5, 1.0) - 0.5) / np.maximum(np.hypot(gx, gy), 1e-4) / K      # how far to the nearest vein
    strong = np.clip(0.5 + 0.6 * noise(130, 90, seed + 7), 0, 1.2)
    return np.exp(-(away / (width * (0.35 + strong))) ** 1.3) * strong


def marble():
    cloud = noise(330, 150, 71) * 0.5 + noise(110, 60, 72) * 0.3 + noise(36, 22, 73) * 0.2
    grey, thin, gold_ = veins(300, 170, 74, 2.6, 1.3), veins(130, 90, 75, 0.8, 1.2), veins(420, 260, 76, 1.3, 1.6)
    haze = gaussian_filter(grey, 9 * K)
    v = 0.865 + 0.035 * cloud - 0.30 * haze - 0.24 * grey - 0.13 * thin + 0.10 * (room(12) - 0.6)
    rgb = v[..., None] * np.array([1.0, .99, .975])
    rgb = rgb * (1 - 0.85 * np.clip(gold_, 0, 1))[..., None] + np.array([.72, .53, .25]) * (0.85 * np.clip(gold_, 0, 1) * (0.75 + 0.4 * room(6)))[..., None]
    return np.clip(rgb, 0, .985) + (0.10 * lacquer())[..., None]


def nero():
    cloud = noise(260, 120, 81)
    white, thin, gold_ = veins(330, 190, 84, 1.5, 1.4), veins(150, 100, 85, 0.55, 1.3), veins(400, 230, 86, 1.9, 1.6)
    base = 0.030 + 0.010 * cloud + 0.035 * room(8)
    rgb = base[..., None] * np.array([1, 1.01, 1.06]) + (0.42 * white + 0.22 * thin + 0.05 * gaussian_filter(white, 7 * K))[..., None] * np.array([.95, .95, .97])
    g_ = np.clip(gold_, 0, 1)
    rgb = rgb * (1 - 0.9 * g_)[..., None] + np.array([.86, .62, .26]) * (0.9 * g_ * (0.6 + 0.6 * room(6)))[..., None]
    return rgb + (0.17 * lacquer())[..., None]


def around(d, at):                 # the way along the edge, at this distance from it
    cx, cy = W / 2, H / 2
    turn = np.linspace(-np.pi, np.pi, 3600)
    far = np.linspace(0, np.hypot(W, H) / 2, 2400)
    px, py = cx + np.cos(turn)[:, None] * far, cy + np.sin(turn)[:, None] * far
    inside = map_coordinates(d, [py * K, px * K], order=1, mode='constant', cval=-99) > at
    last = far[np.maximum(0, inside.shape[1] - 1 - np.argmax(inside[:, ::-1], axis=1))]
    x, y = cx + np.cos(turn) * last, cy + np.sin(turn) * last
    way = np.concatenate([[0], np.cumsum(np.hypot(np.diff(x), np.diff(y)))])
    return np.interp(np.arctan2(Y - cy, X - cx), turn, way).astype(np.float32), way[-1]


def leather():
    g = np.random.default_rng(91)
    n = int(W * H / 22)
    tree = cKDTree(np.column_stack([g.random(n) * W, g.random(n) * H]))
    near, _ = tree.query(np.column_stack([X.ravel(), Y.ravel()]), k=2, workers=-1)
    gap = (near[:, 1] - near[:, 0]).reshape(X.shape).astype(np.float32)          # folds between small cushions
    h = smooth(0, 2.3, gap) * 1.0 + 0.35 * noise(16, 12, 92) + 0.10 * noise(3, 3, 93)
    nx, ny, _ = F.slope(gaussian_filter(h, 0.9))
    tone = 0.52 + 0.10 * noise(300, 130, 94) - 0.55 * ny * 0.5 - 0.10 * nx + 0.10 * smooth(0, 1.6, gap) + 0.30 * (room(26) - 0.6)
    d = box(*F.BODY, 178, 138, 0.055) - 17
    if W > 1000:                   # a seam along the edge
        at = 11.0
        tone = tone - 0.20 * np.exp(-((d - at) / 3.2) ** 2) + 0.10 * np.exp(-((d - at - 7) / 4) ** 2)
        way, all_ = around(d, at)
        step = all_ / round(all_ / 11.0)
        part = np.mod(way, step) / step
        mid = (part - 0.5) * step
        thread = np.clip(1.6 - np.hypot(np.maximum(np.abs(mid) - 2.7, 0), d - at), 0, 1)
        hole = np.clip(1.7 - np.hypot(np.abs(mid) - 4.9, d - at), 0, 1)
    rgb = colours(tone, [(0, (.07, .024, .010)), (.3, (.27, .115, .045)), (.55, (.50, .245, .105)), (.8, (.70, .40, .20)), (1.1, (.92, .66, .42))])
    if W > 1000:
        rgb = rgb * (1 - 0.75 * hole)[..., None]
        shade = 0.72 + 0.28 * np.sin((d - at) * 1.0 + 1.2)
        rgb = rgb * (1 - thread)[..., None] + np.array([.93, .84, .66]) * (thread * shade)[..., None]
    return rgb


def damascus():                    # folded steel: layers, forged and etched
    f = bent(Y / 7.5 + 1.9 * noise(150, 70, 95) + 0.8 * noise(52, 30, 96) + X / 600.0, 12, 97)
    wave, fine = 0.5 + 0.5 * np.sin(2 * np.pi * f), 0.5 + 0.5 * np.sin(2 * np.pi * f * 2 + 1.4 * noise(90, 40, 98))
    line = smooth(0.12, 0.90, 0.62 * wave + 0.38 * fine)
    depth = 0.45 + 0.35 * np.clip(0.5 + 0.5 * noise(240, 110, 93), 0, 1)        # some places are etched deeper
    t = (0.335 - 0.21 * depth * (1 - line)) * (0.42 + 0.80 * room(14)) + brushed(99, 26) * 0.010 + 0.07 * lacquer()
    return np.dstack([t * .97, t * 1.0, t * 1.05])


# front, metal of bars and knob, key caps, lettering (lit = a window, lit from behind in the colour of the display)
SKINS = {
    'carbon': (carbon, 'black', 'ink', 'lit'),
    'walnut': (walnut, 'champagne', 'champagne', 'dark'),
    'gold': (gold, 'gold', 'gold', 'dark'),
    'piano': (piano, 'silver', 'ink', 'white'),
    'pearl': (pearl, 'rose', 'pearl', 'dark'),
    'red': (red, 'silver', 'silver', 'dark'),
    'blue': (blue, 'silver', 'silver', 'dark'),
    'green': (green, 'champagne', 'champagne', 'dark'),
    'chameleon': (chameleon, 'silver', 'ink', 'white'),
    'copper': (copper, 'copper', 'copper', 'dark'),
    'marble': (marble, 'gold', 'pearl', 'dark'),
    'nero': (nero, 'gold', 'ink', 'white'),
    'leather': (leather, 'champagne', 'champagne', 'dark'),
    'damascus': (damascus, 'black', 'ink', 'lit'),
}
CAP = dict(METAL)
CAP['ink'] = [(0, (.006, .006, .009)), (.65, (.022, .023, .028)), (.85, (.060, .062, .070)), (1.02, (.24, .245, .26)), (1.2, (.5, .5, .52))]
CAP['pearl'] = [(0, (.30, .26, .26)), (.4, (.66, .62, .62)), (.7, (.90, .87, .865)), (1.0, (.985, .97, .965)), (1.2, (1, 1, 1))]


def write(p, m, how):
    if how == 'lit': p.put(np.full_like(m, .10), m)
    elif how == 'white': p.put(np.full_like(m, .90), m)
    else: p.light(np.roll(m, K, 0) * .35); p.put(np.full_like(m, .10), m)


def build(key, down):
    front, metal, cap, how = SKINS[key]
    p, metal = F.Picture(), METAL[metal]
    d = box(*F.BODY, 178, 138, 0.055)
    for dy, blur, s in ((6, 5, .40), (13, 11, .42)):
        m = F.shadow(d, dy, blur, s); p.put(np.zeros_like(m), m)
    p.put(colours(bar(d, 17), metal), cover(d))
    p.put(np.full_like(d, .04), cover(d - 15))
    inner = d - 17
    rgb = front()
    nx, ny, _ = F.slope(gaussian_filter(np.minimum(inner, 12), 2))
    edge = np.exp(-np.maximum(inner, 0) / 5)
    rgb = rgb * (1 + edge * (0.9 * ny - 0.25))[..., None]
    p.put(np.clip(rgb, 0, 1.05), cover(inner))

    # window
    d = box(*F.BEZEL, 64, None, 0.03)
    p.dark(np.clip(F.shadow(d + 2, 6, 7, .75), 0, 1) * (1 - cover(d)))
    p.light(np.clip(cover(d + 2.2) - cover(d + .6), 0, 1) * .30 * smooth(-40, 120, Y - 176))
    p.put(colours(bar(d, 15), metal), cover(d))
    p.put(colours(ramp((Y - F.BEZEL[1]) / (F.BEZEL[3] - F.BEZEL[1]), [(0, .05), (.5, .16), (.93, .55), (1, .8)]), metal), cover(d - 13))
    F.panel(p, d - 17)

    # knob
    cx, cy = F.KNOB
    ang, r, d = np.arctan2(Y - cy, X - cx), np.hypot(X - cx, Y - cy), disc(cx, cy, 96)
    p.dark(np.clip(F.shadow(d, 14, 9, .62, 3), 0, 1)); p.dark(np.clip(F.shadow(d + 2, 3, 3, .5), 0, 1))
    p.light(np.clip(cover(d + 5) - cover(d + 3.4), 0, 1) * .4 * smooth(-20, 90, Y - cy))
    p.put(ramp((Y - cy) / 100, [(-1, .03), (1, .16)]), cover(d + 3.4))
    p.put(colours(bar(d, 30, 1), metal), cover(d))
    p.put(np.full_like(X, .05), cover(disc(cx, cy, 72)))
    e = disc(cx, cy, 65)
    p.put(colours(bar(e, 9, .7), metal), cover(e))
    c = e - 5
    fan = .60 + .36 * np.abs(np.cos(ang + .95)) ** 7 + .20 * np.abs(np.cos(ang - .45)) ** 14 - .12 * np.abs(np.sin(ang + .95)) ** 6
    rings = np.interp(r * 4, np.arange(400), np.random.default_rng(2).normal(0, 1, 400)).astype(np.float32)
    p.put(colours(fan + rings * .016 - .28 * np.exp(-np.maximum(c, 0) / 1.5), metal), cover(c))
    write(p, F.letters('VOL', cx, cy, 13, 1), 'lit' if how == 'lit' else 'dark')

    # keys
    keys = [(n, disc(a, b, q), a, b, q) for n, a, b, q in F.ROUND] + [(n, box(a, b, q, s, (s - b) / 2), (a + q) / 2, (b + s) / 2, (s - b) / 2) for n, a, b, q, s in F.PILLS]
    for n, d, cx, cy, half in keys:
        gap, wide = (1.6, 2.6) if half < 14 else (3.2, 5.0)
        p.dark(np.clip(F.shadow(d + gap, 3, 3.5, .45), 0, 1))
        p.light(np.clip(cover(d + gap + 1.5) - cover(d + gap), 0, 1) * .35 * smooth(-half * .2, half, Y - cy))
        p.put(ramp((Y - cy) / (half + gap), [(-1, .02), (.4, .07), (1, .22)]), cover(d + gap))
        p.put(colours(bar(d, wide * 2, .6) * (.72 if down else 1), metal), cover(d))
        c, t = d - wide, (Y - cy) / (half - wide)
        arch = t + .16 * ((X - cx) / half) ** 2
        if down:
            tone = ramp(t, [(-1, .45), (-.5, .58), (.2, .70), (1, .86)]) if cap == 'ink' else ramp(t, [(-1, .34), (-.5, .54), (.2, .68), (1, .84)])
        elif cap == 'ink':
            tone = ramp(arch, [(-1, 1.02), (-.5, .92), (-.06, .84), (.02, .60), (.6, .62), (1.1, .84)])
        else:
            tone = ramp(arch, [(-1, 1.0), (-.45, .93), (.02, .83), (.10, .69), (.55, .76), (1.1, .95)])
        tone = tone + (0 if down else .20) * np.exp(-((t + .80) / .13) ** 2) * np.exp(-((X - cx) / (half * .62)) ** 2) - .30 * np.exp(-np.maximum(c, 0) / 1.3)
        p.put(np.clip(colours(tone, CAP[cap]), 0, 1.04), cover(c))
        if n in ('prev', 'next', 'play', 'min', 'close', 'pin', 'shuffle', 'repeat', 'heart'): m = F.symbol(n, cx, cy + down, {'play': 1.35, 'prev': 1.05, 'next': 1.05}.get(n, .95))
        else: m = F.letters(n, cx, cy + down, 11.8 if n == 'MENU' else 13, .5)
        write(p, m, how)
    return p


if __name__ == '__main__':
    for key in sys.argv[1:] or SKINS:
        build(key, False).save(key + '.png')
        build(key, True).only_keys().save(key + '-down.png')
        print(key, flush=True)
