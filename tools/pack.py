# Packs the rendered housings for the program: python tools/pack.py [names]   (needs numpy, pillow)
# renders/<name>.png, -down, mini-, minikeys- become assets/skins/*.jpg, half the size without a visible difference.
# All housings of a shape have the same outline, so their transparency is stored only once: mask.png, mask-down.png, ...
# Also writes assets/pictures.rsp, the list of pictures Start.bat puts into the program.
import glob
import os
import shutil
import sys
import numpy as np
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
FROM, TO = os.path.join(ROOT, 'renders'), os.path.join(ROOT, 'assets', 'skins')
KINDS = {'': '%s', '-down': '%s-down', '-mini': 'mini-%s', '-minikeys': 'minikeys-%s'}


def pack(name):
    for kind, form in KINDS.items():
        p = np.asarray(Image.open(os.path.join(FROM, form % name + '.png')).convert('RGBA'))
        rgb, a = p[..., :3].copy(), p[..., 3]
        rgb[a == 0] = 0
        if kind == '' and os.path.exists(os.path.join(FROM, name + '-disk0.png')): kind = '-sky'      # it has a window, see src/Sky.cs
        kind = ('-din' if name.startswith('din') and 'mini' not in kind else '') + kind       # the car radio has its own outline
        file = os.path.join(TO, 'mask%s.png' % kind)
        if not os.path.exists(file): Image.fromarray(a).save(file, optimize=True)
        if not np.array_equal(np.asarray(Image.open(file)), a): sys.exit(form % name + ' has another outline than mask%s.png' % kind)
        Image.fromarray(rgb).save(os.path.join(TO, form % name + '.jpg'), quality=94, subsampling=0, optimize=True)
    for i in range(3):                # the light of the living housings, see src/Live.cs
        light = os.path.join(FROM, '%s-light%d.png' % (name, i))
        if os.path.exists(light): shutil.copy(light, TO)
        disk = os.path.join(FROM, '%s-disk%d.png' % (name, i))
        if os.path.exists(disk): Image.open(disk).convert('RGB').save(os.path.join(TO, '%s-disk%d.jpg' % (name, i)), quality=90, subsampling=0, optimize=True)


if __name__ == '__main__':
    os.makedirs(TO, exist_ok=True)
    names = sys.argv[1:] or sorted(os.path.basename(f)[5:-4] for f in glob.glob(os.path.join(FROM, 'mini-*.png')))
    for n in names: pack(n)
    files = sorted(os.path.basename(f) for f in glob.glob(os.path.join(TO, '*.*')))
    with open(os.path.join(ROOT, 'assets', 'pictures.rsp'), 'w', newline='\r\n') as f:
        for n in files: f.write('/resource:assets\\skins\\%s,%s\n' % (n, n))
    print(len(names), 'housings,', len(files), 'files,', sum(os.path.getsize(os.path.join(TO, n)) for n in files) // 1024, 'KB')
