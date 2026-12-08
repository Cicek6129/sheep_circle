"""Builds the art for the board themes from the game's own sprites.

Every theme is a folder Assets/Art/themes/<theme>/ of sprites named after the
sprite they replace (grass_tile.png replaces grass_tile, and so on); the props
only some themes add (pumpkins, palms, lanterns...) go to themes/props/.
MapThemeSetup picks all of it up by name.

usage (from the project folder):
    python -I ArtSource/make_theme_art.py
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from theme_art_lib import (arr, blend, cactus, hue_shift, img, leaf, lum, multiply,  # noqa: E402
                           palm, pumpkin, ramp, snowman, snowy, lantern_post)

ART = 'Assets/Art'
OUT = os.path.join(ART, 'themes')


def load(name):
    return Image.open(os.path.join(ART, name + '.png')).convert('RGBA')


def save(image, theme, name):
    folder = os.path.join(OUT, theme)
    os.makedirs(folder, exist_ok=True)
    image.save(os.path.join(folder, name + '.png'))


DECOR = ['pond', 'crop_field', 'barn', 'windmill', 'fence', 'trough', 'signpost', 'scarecrow', 'rocks',
         'tree', 'haybale', 'well', 'bush', 'flower_patch']


def leafy_tile(tile, seed, count=7):
    """Scatter fallen leaves over a ground tile, clear of its edges so it still tiles."""
    t = tile.copy()
    rng = np.random.default_rng(seed)
    cols = [(232, 120, 40, 255), (210, 70, 40, 255), (240, 176, 60, 255)]
    size = t.width // 9
    for _ in range(count):
        lf = leaf(size, cols[int(rng.integers(0, 3))], float(rng.uniform(0, 360)))
        x = int(rng.uniform(size, t.width - 2 * size))
        y = int(rng.uniform(size, t.height - 2 * size))
        t.alpha_composite(lf, (x, y))
    return t


# ------------------------------------------------------------------ autumn
def autumn():
    save(leafy_tile(hue_shift(load('grass_tile'), -26, sat=0.95, val=1.04), 7), 'sonbahar', 'grass_tile')
    save(hue_shift(load('island'), -26, sat=0.95, val=1.04), 'sonbahar', 'island')
    for n in ('road_tile', 'ring'):
        save(hue_shift(load(n), -6, sat=1.1, val=0.92), 'sonbahar', n)
    save(hue_shift(load('tree'), -75, sat=1.2), 'sonbahar', 'tree')
    save(hue_shift(load('bush'), -100, sat=1.2), 'sonbahar', 'bush')
    save(hue_shift(load('pond'), -10, sat=0.9), 'sonbahar', 'pond')
    save(hue_shift(load('flower_patch'), -30, sat=1.1), 'sonbahar', 'flower_patch')


# ------------------------------------------------------------------ winter
def winter():
    save(ramp(load('grass_tile'), (196, 214, 234), (250, 252, 255)), 'kis', 'grass_tile')
    save(ramp(load('road_tile'), (128, 150, 184), (214, 226, 242)), 'kis', 'road_tile')
    save(ramp(load('ring'), (128, 150, 184), (214, 226, 242)), 'kis', 'ring')
    save(ramp(load('island'), (214, 228, 244), (252, 253, 255)), 'kis', 'island')
    save(snowy(load('tree')), 'kis', 'tree')
    save(snowy(load('bush')), 'kis', 'bush')
    save(ramp(load('pond'), (120, 160, 200), (230, 244, 255), keep=0.25), 'kis', 'pond')
    save(blend(load('well'), (245, 250, 255), 0.35, where_light=True), 'kis', 'well')
    for n in ('barn', 'windmill'):
        save(blend(load(n), (245, 250, 255), 0.55, where_light=True), 'kis', n)
    for n in ('fence', 'trough', 'signpost', 'rocks'):
        save(blend(load(n), (240, 246, 255), 0.25), 'kis', n)
    # The haybale in the middle becomes a snowman.
    save(snowman(512), 'kis', 'haybale')


# ------------------------------------------------------------------ desert
def desert():
    save(ramp(load('grass_tile'), (226, 186, 120), (246, 222, 166)), 'col', 'grass_tile')
    for n in ('road_tile', 'ring'):
        save(hue_shift(load(n), -14, sat=1.35, val=0.86), 'col', n)
    save(hue_shift(load('island'), 8, sat=1.1), 'col', 'island')
    save(hue_shift(load('rocks'), -10, sat=0.9), 'col', 'rocks')


# ------------------------------------------------------------------ night
NIGHT = (0.42, 0.48, 0.72)


def night():
    for n in ['grass_tile', 'road_tile', 'ring', 'island'] + DECOR:
        save(multiply(load(n), NIGHT), 'gece', n)


# ------------------------------------------------------------------ props
def soft_dot(size, colour, falloff=1.6, strength=1.0):
    a = np.zeros((size, size, 4), np.float32)
    yy, xx = np.mgrid[0:size, 0:size]
    r = np.hypot(xx - (size - 1) / 2, yy - (size - 1) / 2) / (size / 2)
    a[..., :3] = np.array(colour, np.float32) / 255
    a[..., 3] = np.clip(1 - r, 0, 1) ** falloff * strength
    return img(a)


def with_shadow(sprite, offset, opacity=0.3):
    pad = int(abs(offset)) + 2
    out = Image.new('RGBA', (sprite.width + 2 * pad, sprite.height + 2 * pad), (0, 0, 0, 0))
    shadow = Image.new('RGBA', sprite.size, (90, 60, 20, 0))
    shadow.putalpha(sprite.split()[3].point(lambda v: int(v * opacity)))
    out.alpha_composite(shadow, (pad + offset, pad + offset))
    out.alpha_composite(sprite, (pad, pad))
    return out


def props():
    save(pumpkin(256), 'props', 'pumpkin')
    save(with_shadow(palm(480), 18), 'props', 'palm')
    save(cactus(256), 'props', 'cactus')
    save(lantern_post(128), 'props', 'lantern')
    save(soft_dot(256, (255, 196, 90), strength=0.55), 'props', 'lantern_glow')
    save(soft_dot(64, (255, 255, 255), falloff=0.8), 'props', 'snowflake')
    save(soft_dot(64, (255, 240, 150), falloff=1.2), 'props', 'firefly')
    save(hue_shift(load('tree'), -95, sat=1.2), 'props', 'autumn_tree_red')
    save(hue_shift(load('tree'), -110, sat=1.15), 'props', 'autumn_tree_wine')


if __name__ == '__main__':
    autumn()
    winter()
    desert()
    night()
    props()
    print('theme art written to', OUT)
