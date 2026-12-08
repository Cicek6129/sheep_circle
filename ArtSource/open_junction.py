"""Open the ring's outer rim where the two straight roads join it.

ring.png has its rim (light lip + dark band) drawn all the way round, so it
crosses the road mouths and the junctions look closed. Inside the road band
the rim is faded out, so the road drawn beneath the ring shows through and its
own edge lines run into the ring.

usage: python -I open_junction.py <original ring.png> <out ring.png> <preview.png> <road_tile.png>
"""
import sys
import numpy as np
from PIL import Image

src, out, preview, road_path = sys.argv[1:5]

ring = np.asarray(Image.open(src).convert('RGBA')).astype(np.float32)
H, W = ring.shape[:2]
cx = W / 2

PX_PER_WORLD = W / 7.245367          # RingRoad scale: the 1024px sprite spans 7.245 units
ROAD_HALF = 0.775 * PX_PER_WORLD     # opaque half-width of the road art (60% of 2.6)
BAND = ROAD_HALF - 10                # carve a little narrower, so no grass gap shows
SIDE_FEATHER = 10.0
RADIAL_FEATHER = 22.0

lum = ring[..., :3] @ np.array([0.299, 0.587, 0.114], np.float32)
alpha = ring[..., 3]


def rim_depth(col, top):
    """Rows from the outer edge to the inner end of the dark rim band."""
    a = alpha[:, col]
    ys = np.nonzero(a > 128)[0]
    if len(ys) == 0:
        return None, None
    edge = ys[0] if top else ys[-1]
    seg = range(edge, edge + 140) if top else range(edge, edge - 140, -1)
    last_dark = 0
    for i, y in enumerate(seg):
        if lum[y, col] < 168:
            last_dark = i
    return edge, last_dark


def carve(top):
    cols = np.arange(int(cx - BAND - SIDE_FEATHER) - 2, int(cx + BAND + SIDE_FEATHER) + 3)
    edges, depths = [], []
    for c in cols:
        e, d = rim_depth(c, top)
        edges.append(e)
        depths.append(d)
    depths = np.array(depths, np.float32)
    # The dark band is wavy and dirt spots inside it can fool the scan: smooth hard.
    k = 31
    pad = np.pad(depths, k // 2, mode='edge')
    smooth = np.array([np.median(pad[i:i + k]) for i in range(len(depths))])
    pad = np.pad(smooth, k // 2, mode='edge')
    smooth = np.convolve(pad, np.ones(k) / k, mode='valid')

    for c, e, d in zip(cols, edges, smooth):
        dx = abs(c + 0.5 - cx)
        side = np.clip((BAND + SIDE_FEATHER - dx) / SIDE_FEATHER, 0, 1)
        side = side * side * (3 - 2 * side)
        if side <= 0:
            continue
        cut = d + (14 if top else 34)  # past the dark band (and the bottom lip), into clean dirt
        for y in range(H):
            depth = (y - e) if top else (e - y)  # rows inward from the outer edge
            t = np.clip((depth - cut + RADIAL_FEATHER) / RADIAL_FEATHER, 0, 1)
            t = t * t * (3 - 2 * t)
            keep = 1 - side * (1 - t)
            alpha[y, c] *= keep


carve(top=True)
carve(top=False)
ring[..., 3] = alpha
Image.fromarray(ring.clip(0, 255).astype(np.uint8), 'RGBA').save(out)

# ---- preview: grass + roads + ring, in ring pixel space, both tinted 0.86
road = Image.open(road_path).convert('RGBA')
road_w = int(round(2.6 * PX_PER_WORLD))       # across the road
tile_len = int(round(4.0 * PX_PER_WORLD))     # along the road
tile = road.rotate(90, expand=True).resize((road_w, tile_len), Image.LANCZOS)

canvas_h = H + 600
canvas = Image.new('RGBA', (W, canvas_h), (107, 161, 92, 255))
oy = 300
for top in (True, False):
    x0 = int(cx - road_w / 2)
    if top:
        y_end = oy + H / 2 - 2.4 * PX_PER_WORLD
        y = y_end - tile_len
        while y > -tile_len:
            canvas.alpha_composite(tile, (x0, int(y)))
            y -= tile_len
    else:
        y = oy + H / 2 + 2.4 * PX_PER_WORLD
        while y < canvas_h:
            canvas.alpha_composite(tile, (x0, int(y)))
            y += tile_len
canvas.alpha_composite(Image.fromarray(ring.clip(0, 255).astype(np.uint8), 'RGBA'), (0, oy))
canvas.save(preview)
print('ok', BAND, ROAD_HALF)
