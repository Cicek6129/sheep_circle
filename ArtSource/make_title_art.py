"""Cuts the new title screen layers (ArtSource/title_layers) into sprites.

The layers are full 1512x2688 frames (9:16, 1.4x the 1080x1920 canvas) with one
element each. This crops every element, writes its spot in the frame to
ArtSource/title_layout.txt (TitleScreenSetup uses these numbers), and makes two edits the game needs:

- the record ribbon loses its baked "REKOR 4" so the game can write the score;
- the sound button gets a muted twin: waves wiped, a cross drawn in their place.

Run from the project folder:  python ArtSource/make_title_art.py
"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SRC = "ArtSource/title_layers"
OUT = "Assets/Art/title"
BASE = "Gemini_Generated_Image_av7q8lav7q8lav7q"
PAD = 4


def layer(tag=""):
    name = BASE + (f" ({tag})" if tag else "") + ".png"
    return Image.open(os.path.join(SRC, name)).convert("RGBA")


def crop(img, box=None, threshold=8):
    """Crops to the element (alpha above threshold) inside box, padded."""
    a = np.array(img.getchannel("A"))
    if box:
        x0, y0, x1, y1 = box
        mask = np.zeros_like(a, dtype=bool)
        mask[y0:y1, x0:x1] = a[y0:y1, x0:x1] > threshold
    else:
        mask = a > threshold
    ys, xs = np.nonzero(mask)
    x0, y0 = max(xs.min() - PAD, 0), max(ys.min() - PAD, 0)
    x1, y1 = min(xs.max() + 1 + PAD, img.width), min(ys.max() + 1 + PAD, img.height)
    piece = img.crop((x0, y0, x1, y1))
    if box:  # drop anything of a neighbour that leaked into the padding
        pa = np.array(piece)
        keep = np.zeros(pa.shape[:2], dtype=bool)
        bx0, by0, bx1, by1 = box
        keep[max(by0 - y0, 0):by1 - y0, max(bx0 - x0, 0):bx1 - x0] = True
        pa[~keep, 3] = 0
        piece = Image.fromarray(pa)
    return piece, (x0, y0, x1, y1)


def wipe(img, box, is_mark):
    """Fills marked pixels in box column by column, blending the clean pixels
    just above and below them, so a gradient behind the mark carries on."""
    px = np.array(img).astype(np.float32)
    x0, y0, x1, y1 = box
    region = px[y0:y1, x0:x1]
    mark = is_mark(region)
    # grow the mark a little so anti-aliased edges go too
    m = Image.fromarray((mark * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(7))
    mark = np.array(m) > 0
    for cx in range(region.shape[1]):
        rows = np.nonzero(mark[:, cx])[0]
        if rows.size == 0:
            continue
        top, bottom = rows.min() - 1, rows.max() + 1
        if top < 0 or bottom >= region.shape[0]:
            continue
        a, b = region[top, cx].copy(), region[bottom, cx].copy()
        for r in range(top + 1, bottom):
            t = (r - top) / (bottom - top)
            region[r, cx] = a * (1 - t) + b * t
    # soften the filled band sideways, only where it was filled
    filled = Image.fromarray(region.clip(0, 255).astype(np.uint8)).filter(ImageFilter.BoxBlur(3))
    fa = np.array(filled).astype(np.float32)
    region[mark] = fa[mark]
    px[y0:y1, x0:x1] = region
    return Image.fromarray(px.clip(0, 255).astype(np.uint8))


def dark(region, limit=150):
    rgb = region[..., :3]
    lum = rgb @ np.array([0.299, 0.587, 0.114])
    return (lum < limit) & (region[..., 3] > 128)


def light(region, limit=200):
    rgb = region[..., :3]
    lum = rgb @ np.array([0.299, 0.587, 0.114])
    return (lum > limit) & (region[..., 3] > 128)


def cross(img, centre, size, width):
    """A brown-outlined cream X, in the hand of the chip icons."""
    w, h = img.size
    scale = 4
    big = Image.new("RGBA", (w * scale, h * scale), (0, 0, 0, 0))
    d = ImageDraw.Draw(big)
    cx, cy = centre[0] * scale, centre[1] * scale
    r = size * scale / 2
    for colour, wd in (((92, 48, 22, 255), (width + 10) * scale), ((255, 244, 222, 255), width * scale)):
        for (ax, ay, bx, by) in ((cx - r, cy - r, cx + r, cy + r), (cx - r, cy + r, cx + r, cy - r)):
            d.line((ax, ay, bx, by), fill=colour, width=int(wd))
            for (px_, py_) in ((ax, ay), (bx, by)):
                rr = wd / 2
                d.ellipse((px_ - rr, py_ - rr, px_ + rr, py_ + rr), fill=colour)
    big = big.resize((w, h), Image.LANCZOS)
    out = img.copy()
    out.alpha_composite(big)
    return out


def main():
    os.makedirs(OUT, exist_ok=True)
    spots = {}

    def save(name, piece_box):
        piece, box = piece_box
        piece.save(os.path.join(OUT, name + ".png"))
        spots[name] = box
        return piece, box

    save("title_logo", crop(layer("4")))
    save("title_mascot", crop(layer("3")))
    save("title_play", crop(layer("2")))

    corners = layer()
    save("title_chip_levels", crop(corners, (0, 2300, 756, 2688)))
    sound, sbox = save("title_chip_sound_on", crop(corners, (756, 2300, 1512, 2688)))

    # Muted twin: wipe the waves (cream strokes right of the speaker), draw an X.
    # Measured on the 254x260 crop: the waves sit in x 139-198, y 62-174.
    sw, sh = sound.size
    waves = (139, 50, 204, 190)
    muted = wipe(sound, waves, lambda r: light(r, 212) | dark(r, 150))
    muted = cross(muted, (169, 117), 52, 11)
    muted.save(os.path.join(OUT, "title_chip_sound_off.png"))
    spots["title_chip_sound_off"] = sbox

    record, rbox = crop(layer("1"))
    rw, rh = record.size
    text = (int(rw * 0.19), int(rh * 0.22), int(rw * 0.69), int(rh * 0.58))
    record = wipe(record, text, lambda r: dark(r, 165))
    record.save(os.path.join(OUT, "title_record.png"))
    spots["title_record"] = rbox

    bg = Image.open(os.path.join(SRC, BASE + ".jpeg")).convert("RGB")
    bg.save(os.path.join(OUT, "title_bg.jpg"), quality=92)

    with open("ArtSource/title_layout.txt", "w", encoding="utf-8") as f:
        f.write("# name x0 y0 x1 y1 in the 1512x2688 frame\n")
        for k, (x0, y0, x1, y1) in spots.items():
            f.write(f"{k} {x0} {y0} {x1} {y1}\n")
    for k, v in spots.items():
        print(k, v)


if __name__ == "__main__":
    main()
