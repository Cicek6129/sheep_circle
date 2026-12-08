"""Cuts the game-over card layers (ArtSource/gameover_layers) into sprites.

card.png, retry.png and ribbon.png share one 1238x2000 frame, so they keep
their spots relative to each other; medal.png is placed on its own. Output goes
to Assets/Art/gameover:

- go_card, go_retry, go_ribbon: cropped as drawn;
- go_medal: the medallion with its painted chicken replaced by an empty
  sunburst, so the game can put whichever animal fell over on it;
- go_chip_home: the title screen's levels button with a house in place of the
  grid, so both buttons under the card are the same painted plate.

The crop boxes are written to ArtSource/gameover_layout.txt; GameOverSetup
uses those numbers.

Run from the project folder:  python ArtSource/make_gameover_art.py
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, os.path.dirname(__file__))
from make_title_art import wipe, light  # noqa: E402

SRC = "ArtSource/gameover_layers"
OUT = "Assets/Art/gameover"
PAD = 4

# The medallion's face, measured on medal.png: centre and the radius just
# inside its dark inner rim line.
MEDAL_CX, MEDAL_CY, FACE_R = 618, 509, 291

BROWN = (92, 48, 22, 255)
CREAM = (255, 244, 222, 255)


def crop(img, threshold=8):
    a = np.array(img.getchannel("A"))
    ys, xs = np.nonzero(a > threshold)
    box = (max(xs.min() - PAD, 0), max(ys.min() - PAD, 0),
           min(xs.max() + 1 + PAD, img.width), min(ys.max() + 1 + PAD, img.height))
    return img.crop(box), box


def ring_colour(px, r, cx, cy):
    """Mean colour of the face on a circle of radius r."""
    samples = []
    for i in range(360):
        t = math.radians(i)
        x, y = int(cx + r * math.cos(t)), int(cy + r * math.sin(t))
        samples.append(px[y, x, :3])
    return np.mean(samples, axis=0)


def empty_medal(medal):
    """Paints a sunburst over the medallion's face: a warm glow from the
    middle, soft rays, and the face's own rim colour at the edge."""
    px = np.array(medal).astype(np.float32)
    h, w = px.shape[:2]
    edge = ring_colour(px, FACE_R - 6, MEDAL_CX, MEDAL_CY)
    centre = np.array([255.0, 243.0, 170.0])
    mid = np.array([253.0, 214.0, 92.0])

    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    dx, dy = xx - MEDAL_CX, yy - MEDAL_CY
    r = np.sqrt(dx * dx + dy * dy) / FACE_R
    ang = np.arctan2(dy, dx)

    # glow: centre -> mid by r 0.55 -> edge colour by r 1
    t1 = np.clip(r / 0.55, 0, 1)[..., None]
    t2 = np.clip((r - 0.55) / 0.45, 0, 1)[..., None]
    col = centre * (1 - t1) + mid * t1
    col = col * (1 - t2) + edge * t2

    # rays: 16 soft wedges, lighter, fading out toward the rim
    rays = (np.cos(ang * 8) + 1) / 2
    rays = np.clip((rays - 0.55) / 0.45, 0, 1) ** 1.5
    lift = (rays * np.clip(r / 0.25, 0, 1) * np.clip((1 - r) / 0.35, 0, 1) * 0.22)[..., None]
    col = col + (255 - col) * lift

    # blend in over the face; the last few pixels fade back to the painted rim
    inside = np.clip((1.0 - r) * FACE_R / 6.0, 0, 1)[..., None]
    px[..., :3] = px[..., :3] * (1 - inside) + col * inside
    return Image.fromarray(px.clip(0, 255).astype(np.uint8))


def home_chip(levels):
    """The levels plate with its grid wiped and a cream house drawn on it."""
    w, h = levels.size
    # measured: the grid sits in x 67-185, y 60-175 of the 251x258 plate
    plate = wipe(levels, (58, 50, 194, 194), lambda r: light(r, 200) | dark_outline(r, 150))

    s = 4
    mask = Image.new("L", (w * s, h * s), 0)
    d = ImageDraw.Draw(mask)
    cx, top = w / 2 * s, 66 * s
    roof = [(cx, top), (cx + 70 * s, top + 64 * s), (cx - 70 * s, top + 64 * s)]
    d.polygon(roof, fill=255)
    d.rounded_rectangle((cx - 50 * s, top + 50 * s, cx + 50 * s, top + 124 * s), radius=10 * s, fill=255)
    door = Image.new("L", mask.size, 0)
    ImageDraw.Draw(door).rounded_rectangle((cx - 16 * s, top + 82 * s, cx + 16 * s, top + 124 * s),
                                           radius=8 * s, fill=255)

    outline = mask.filter(ImageFilter.MaxFilter(2 * 7 * s + 1))
    shadow = Image.new("RGBA", mask.size, (0, 0, 0, 0))
    shadow.paste((120, 62, 26, 150), (0, 6 * s), outline)

    layer = Image.new("RGBA", mask.size, (0, 0, 0, 0))
    layer.alpha_composite(shadow)
    layer.paste(BROWN, (0, 0), outline)
    layer.paste(CREAM, (0, 0), mask)
    # the door: an opening in the plate's own orange, ringed in brown
    door_ring = door.filter(ImageFilter.MaxFilter(2 * 3 * s + 1))
    layer.paste(BROWN, (0, 0), door_ring)
    layer.paste((222, 150, 72, 255), (0, 0), door)

    # a touch smaller than drawn, so it sits like the grid on the levels button
    k = 0.86
    small = layer.resize((round(w * k), round(h * k)), Image.LANCZOS)
    out = plate.copy()
    out.alpha_composite(small, ((w - small.width) // 2, (h - small.height) // 2))
    return out


def dark_outline(region, limit=150):
    rgb = region[..., :3]
    lum = rgb @ np.array([0.299, 0.587, 0.114])
    return (lum < limit) & (region[..., 3] > 128)


def main():
    os.makedirs(OUT, exist_ok=True)
    spots = {}
    for name in ("card", "retry", "ribbon"):
        piece, box = crop(Image.open(os.path.join(SRC, name + ".png")).convert("RGBA"))
        piece.save(os.path.join(OUT, f"go_{name}.png"))
        spots[f"go_{name}"] = box

    medal = empty_medal(Image.open(os.path.join(SRC, "medal.png")).convert("RGBA"))
    piece, box = crop(medal)
    piece.save(os.path.join(OUT, "go_medal.png"))
    spots["go_medal"] = box
    print("medal face centre in crop:", MEDAL_CX - box[0], MEDAL_CY - box[1], "radius", FACE_R)

    levels = Image.open("Assets/Art/title/title_chip_levels.png").convert("RGBA")
    home_chip(levels).save(os.path.join(OUT, "go_chip_home.png"))

    with open("ArtSource/gameover_layout.txt", "w", encoding="utf-8") as f:
        f.write("# name x0 y0 x1 y1 in the 1238x2000 frame\n")
        for k, (x0, y0, x1, y1) in spots.items():
            f.write(f"{k} {x0} {y0} {x1} {y1}\n")
    for k, v in spots.items():
        print(k, v)


if __name__ == "__main__":
    main()
