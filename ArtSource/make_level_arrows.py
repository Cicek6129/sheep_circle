"""Draws the page arrows of the level select: the green level tile
(Assets/Art/levels/lv_tile_open.png) with a cream arrow on it, outlined in
the tile numbers' dark green, so they read as the same set of buttons.

Writes lv_arrow_next.png and lv_arrow_prev.png to Assets/Art/levels. The
tile is not mirrored for "prev": its gloss and sparkle stay where the light is.

Run from the project folder:  python ArtSource/make_level_arrows.py
"""
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

OUT = "Assets/Art/levels"
CREAM = (255, 248, 226, 255)
OUTLINE = (44, 98, 31, 255)
SS = 4  # supersampling


def tile():
    img = Image.open(f"{OUT}/lv_tile_open.png").convert("RGBA")
    a = np.array(img.getchannel("A"))
    ys, xs = np.nonzero(a > 8)
    return img.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))


def arrow_mask(size, pointing_right):
    """A chunky rounded triangle, a little right of centre so it looks centred."""
    w, h = size
    big = Image.new("L", (w * SS, h * SS), 0)
    d = ImageDraw.Draw(big)
    cx, cy = w * 0.52 * SS, h * 0.48 * SS
    half = h * 0.2 * SS
    pts = [(cx - half * 0.78, cy - half), (cx + half * 0.92, cy), (cx - half * 0.78, cy + half)]
    if not pointing_right:
        pts = [(2 * w * 0.5 * SS - x, y) for x, y in pts]
    d.polygon(pts, fill=255)
    # round the corners: blur, then cut at half way
    big = big.filter(ImageFilter.GaussianBlur(h * 0.035 * SS))
    return big.point(lambda v: 255 if v >= 128 else 0)


def make(pointing_right):
    base = tile()
    w, h = base.size
    shape = arrow_mask((w, h), pointing_right)
    # a round-cornered outline: blur the arrow out, cut low
    outline = shape.filter(ImageFilter.GaussianBlur(h * 0.03 * SS)).point(lambda v: 255 if v >= 20 else 0)
    shadow = outline.filter(ImageFilter.GaussianBlur(3 * SS))
    shadow = ImageChops.offset(shadow, 0, int(0.025 * h * SS))

    def down(m):
        return m.resize((w, h), Image.LANCZOS)

    out = base.copy()
    for mask, colour, alpha in ((down(shadow), (20, 60, 15, 255), 0.45),
                                (down(outline), OUTLINE, 1.0),
                                (down(shape), CREAM, 1.0)):
        layer = Image.new("RGBA", (w, h), colour)
        m = mask.point(lambda v: int(v * alpha))
        out = Image.composite(layer, out, m)
    # keep the tile's own silhouette
    out.putalpha(base.getchannel("A"))
    return out


if __name__ == "__main__":
    make(True).save(f"{OUT}/lv_arrow_next.png")
    make(False).save(f"{OUT}/lv_arrow_prev.png")
    print("written", tile().size)
