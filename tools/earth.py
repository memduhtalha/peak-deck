# Makes assets/earth.bin: 360 x 180 bits, 1 = land, from the north pole down, 180 W first.
# python tools/earth.py ne_110m_land.geojson ne_110m_lakes.geojson   (naturalearthdata.com, public domain)
import json, sys
from PIL import Image, ImageDraw
K = 4
im = Image.new('L', (360 * K, 180 * K)); d = ImageDraw.Draw(im)
for file, fill in zip(sys.argv[1:3], (255, 0)):
    for f in json.load(open(file, encoding='utf-8'))['features']:
        g = f['geometry']; parts = [g['coordinates']] if g['type'] == 'Polygon' else g['coordinates']
        for rings in parts:
            for n, ring in enumerate(rings):
                d.polygon([((p[0] + 180) * K, (90 - p[1]) * K) for p in ring], fill=fill if n == 0 else 255 - fill)
small = im.resize((360, 180), Image.BOX)
bits = [1 if v > 120 else 0 for v in small.tobytes()]
open('assets/earth.bin', 'wb').write(bytes(sum(bits[i + k] << k for k in range(8)) for i in range(0, len(bits), 8)))
