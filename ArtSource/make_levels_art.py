"""Cuts the level select layers (ArtSource/levels_layers) into sprites.

All layers share one 2000x1857 frame. Output goes to Assets/Art/levels:

- lv_board, lv_ribbon: cropped as drawn;
- lv_tile_open: the green "1" tile with its number and star wiped, so the
  game writes any number and the stars that level earned;
- lv_tile_locked: the wooden "6" tile with its number wiped, lock kept;
- lv_background.jpg: the meadow behind it all.

Both tiles are cut with the same box around the tile's middle, so they can
swap in one slot. Boxes are written to ArtSource/levels_layout.txt.

Run from the project folder:  python ArtSource/make_levels_art.py
"""
import os

import numpy as np
from PIL import Image, ImageFilter

SRC = "ArtSource/levels_layers"
OUT = "Assets/Art/levels"
PAD = 4

# Tile middles, measured on the layers: the green "1" and the wooden "6".
OPEN_MIDDLE = (386, 691)
LOCKED_MIDDLE = (385, 1091)
# The box around a tile middle: room for the stars below a green tile and
# the lock at a wooden tile's corner.
TILE_BOX = (-150, -148, 150, 182)


def lum(px):
    return px[..., :3] @ np.array([0.299, 0.587, 0.114])


def grow(mask, size):
    m = Image.fromarray((mask * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(size))
    return np.array(m) > 0


def fill(img, box, mask, axis, keep=None):
    """Fills masked pixels in box from the clean pixels on either side of each
    run: along columns (axis 0) or rows (axis 1). keep(pixel) can veto a side
    pixel (say, part of a lock); then the other side is used alone."""
    px = np.array(img).astype(np.float32)
    x0, y0, x1, y1 = box
    region = px[y0:y1, x0:x1]
    if axis == 1:
        region = region.transpose(1, 0, 2)
        mask = mask.T
    for c in range(region.shape[1]):
        rows = np.nonzero(mask[:, c])[0]
        if rows.size == 0:
            continue
        top, bottom = rows.min() - 1, rows.max() + 1
        a = region[top, c].copy() if top >= 0 else None
        b = region[bottom, c].copy() if bottom < region.shape[0] else None
        if keep is not None:
            if a is not None and not keep(a):
                a = None
            if b is not None and not keep(b):
                b = None
        if a is None and b is None:
            continue
        a = b if a is None else a
        b = a if b is None else b
        for r in range(top + 1, bottom):
            t = (r - top) / (bottom - top)
            region[r, c] = a * (1 - t) + b * t
    if axis == 1:
        region = region.transpose(1, 0, 2)
        mask = mask.T
    soft = np.array(Image.fromarray(region.clip(0, 255).astype(np.uint8)).filter(ImageFilter.BoxBlur(2)))
    region[mask] = soft[mask].astype(np.float32)
    px[y0:y1, x0:x1] = region
    return Image.fromarray(px.clip(0, 255).astype(np.uint8))


def cut(img, middle):
    cx, cy = middle
    l, t, r, b = TILE_BOX
    return img.crop((cx + l, cy + t, cx + r, cy + b)), (cx + l, cy + t, cx + r, cy + b)


def open_tile():
    img = Image.open(os.path.join(SRC, "unlocked.png")).convert("RGBA")
    before = np.array(img).astype(np.float32)
    # The green face is a smooth gradient: refill the number's whole box top
    # to bottom, then fade the refill in from its left and right edges.
    img = blended(img, before, (336, 628, 434, 776), axis=0)
    # The star sits on the frame's lower edge, whose bands run sideways:
    # refill its box side to side.
    before = np.array(img).astype(np.float32)
    img = blended(img, before, (338, 796, 434, 880), axis=1)
    return cut(img, OPEN_MIDDLE)


def blended(img, before, box, axis, feather=8):
    x0, y0, x1, y1 = box
    w, h = x1 - x0, y1 - y0
    # fill a box one pixel larger, so the clean pixels just outside lead in
    mask = np.zeros((h + 2, w + 2), dtype=bool)
    mask[1:-1, 1:-1] = True
    filled = np.array(fill(img, (x0 - 1, y0 - 1, x1 + 1, y1 + 1), mask, axis)).astype(np.float32)
    # weight 0 at the box sides the fill does not run between, 1 inside
    if axis == 0:
        d = np.minimum(np.arange(w), np.arange(w)[::-1])[None, :].repeat(h, 0)
    else:
        d = np.minimum(np.arange(h), np.arange(h)[::-1])[:, None].repeat(w, 1)
    wgt = np.clip(d / feather, 0, 1)[..., None]
    out = before.copy()
    out[y0:y1, x0:x1] = before[y0:y1, x0:x1] * (1 - wgt) + filled[y0:y1, x0:x1] * wgt
    return Image.fromarray(out.clip(0, 255).astype(np.uint8))


def locked_tile():
    img = Image.open(os.path.join(SRC, "locked.png")).convert("RGBA")
    box = (330, 1020, 446, 1176)
    region = np.array(img).astype(np.float32)[box[1]:box[3], box[0]:box[2]]
    cream = (lum(region) > 175) & (region[..., 2] > 120)
    digit = grow(cream, 21)   # the cream face plus its dark brown outline

    def wood(p):  # not the lock: the lock is yellow or grey, wood is brown
        r, g, b_ = p[:3]
        return r > g > b_ and r - b_ > 50 and r < 200

    img = fill(img, box, digit, axis=1, keep=wood)
    return cut(img, LOCKED_MIDDLE)


def crop(img):
    a = np.array(img.getchannel("A"))
    ys, xs = np.nonzero(a > 8)
    box = (max(xs.min() - PAD, 0), max(ys.min() - PAD, 0),
           min(xs.max() + 1 + PAD, img.width), min(ys.max() + 1 + PAD, img.height))
    return img.crop(box), box


def main():
    os.makedirs(OUT, exist_ok=True)
    spots = {}
    for name in ("board", "ribbon"):
        piece, box = crop(Image.open(os.path.join(SRC, name + ".png")).convert("RGBA"))
        piece.save(os.path.join(OUT, f"lv_{name}.png"))
        spots[f"lv_{name}"] = box
    for name, (piece, box) in (("lv_tile_open", open_tile()), ("lv_tile_locked", locked_tile())):
        piece.save(os.path.join(OUT, name + ".png"))
        spots[name] = box
    Image.open(os.path.join(SRC, "background.jpg")).convert("RGB").save(
        os.path.join(OUT, "lv_background.jpg"), quality=90)

    with open("ArtSource/levels_layout.txt", "w", encoding="utf-8") as f:
        f.write("# name x0 y0 x1 y1 in the 2000x1857 frame\n")
        for k, (x0, y0, x1, y1) in spots.items():
            f.write(f"{k} {x0} {y0} {x1} {y1}\n")
    for k, v in spots.items():
        print(k, v)


if __name__ == "__main__":
    main()
