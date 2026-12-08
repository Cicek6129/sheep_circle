"""Recolour and drawing helpers shared by the theme art scripts."""
import math

import numpy as np
from PIL import Image, ImageDraw

OUTLINE = (74, 42, 23, 255)

def arr(img):
    return np.asarray(img).astype(np.float32) / 255.0


def img(a):
    return Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8), 'RGBA')


def lum(a):
    return a[..., 0] * 0.299 + a[..., 1] * 0.587 + a[..., 2] * 0.114


def ramp(image, dark, light, lo=None, hi=None, keep=0.0):
    """Map luminance onto a dark->light colour ramp (keeps alpha)."""
    a = arr(image)
    L = lum(a)
    alpha = a[..., 3] > 0.05
    lo = np.percentile(L[alpha], 2) if lo is None else lo
    hi = np.percentile(L[alpha], 98) if hi is None else hi
    t = np.clip((L - lo) / max(hi - lo, 1e-3), 0, 1)[..., None]
    d = np.array(dark, np.float32) / 255
    l = np.array(light, np.float32) / 255
    rgb = d + (l - d) * t
    a[..., :3] = rgb * (1 - keep) + a[..., :3] * keep
    return img(a)


def hue_shift(image, deg, sat=1.0, val=1.0):
    a = arr(image)
    # vectorised HSV
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    mx = np.max(a[..., :3], axis=-1)
    mn = np.min(a[..., :3], axis=-1)
    d = mx - mn + 1e-6
    h = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) / 6
    s = np.where(mx > 0, (mx - mn) / (mx + 1e-6), 0)
    v = mx
    h = (h + deg / 360.0) % 1.0
    s = np.clip(s * sat, 0, 1)
    v = np.clip(v * val, 0, 1)
    i = np.floor(h * 6).astype(int) % 6
    f = h * 6 - np.floor(h * 6)
    p, q, t = v * (1 - s), v * (1 - f * s), v * (1 - (1 - f) * s)
    out = np.zeros_like(a[..., :3])
    for k, (x, y, z) in enumerate([(v, t, p), (q, v, p), (p, v, t), (p, q, v), (t, p, v), (v, p, q)]):
        m = i == k
        out[..., 0][m], out[..., 1][m], out[..., 2][m] = x[m], y[m], z[m]
    a[..., :3] = out
    return img(a)


def multiply(image, rgb):
    a = arr(image)
    a[..., :3] *= np.array(rgb, np.float32)[None, None, :]
    return img(a)


def blend(image, rgb, amount, where_light=False):
    a = arr(image)
    c = np.array(rgb, np.float32) / 255
    w = amount
    if where_light:
        w = amount * np.clip((lum(a) - 0.35) / 0.4, 0, 1)[..., None]
    a[..., :3] = a[..., :3] * (1 - w) + c * w
    return img(a)


def supersample(size, draw_fn, scale=4):
    big = Image.new('RGBA', (size[0] * scale, size[1] * scale), (0, 0, 0, 0))
    draw_fn(ImageDraw.Draw(big), scale)
    return big.resize(size, Image.LANCZOS)


def pumpkin(size_px):
    def fn(d, s):
        w = size_px * s
        o = 3 * s
        for i, (dx, sc) in enumerate([(-0.22, 0.62), (0.22, 0.62), (0, 0.7)]):
            cx = w / 2 + dx * w
            rw = w * sc / 2
            d.ellipse([cx - rw, w * 0.22, cx + rw, w * 0.92], fill=(236, 128, 38, 255) if i < 2 else (247, 150, 52, 255),
                      outline=OUTLINE, width=o)
        d.rounded_rectangle([w * 0.45, w * 0.06, w * 0.56, w * 0.3], radius=2 * s, fill=(98, 126, 48, 255), outline=OUTLINE, width=o)
    return supersample((size_px, size_px), fn)


def leaf(size_px, colour, angle):
    def fn(d, s):
        w = size_px * s
        d.ellipse([w * 0.1, w * 0.32, w * 0.9, w * 0.68], fill=colour, outline=(120, 60, 20, 255), width=2 * s)
        d.line([w * 0.12, w * 0.5, w * 0.88, w * 0.5], fill=(150, 80, 30, 255), width=2 * s)
    return supersample((size_px, size_px), fn).rotate(angle, resample=Image.BICUBIC)


def palm(size_px):
    def fn(d, s):
        w = size_px * s
        c = w / 2
        for k in range(7):
            a = math.radians(k * 360 / 7 + 10)
            pts = []
            for t, half in [(0, 0), (0.25, 0.10), (0.55, 0.13), (0.85, 0.08), (1.0, 0)]:
                r = t * w * 0.48
                nx, ny = -math.sin(a), math.cos(a)
                px, py = c + math.cos(a) * r, c + math.sin(a) * r
                pts.append((px + nx * half * w, py + ny * half * w))
            for t, half in [(0.85, 0.08), (0.55, 0.13), (0.25, 0.10)]:
                r = t * w * 0.48
                nx, ny = -math.sin(a), math.cos(a)
                px, py = c + math.cos(a) * r, c + math.sin(a) * r
                pts.append((px - nx * half * w, py - ny * half * w))
            d.polygon(pts, fill=(92, 168, 62, 255) if k % 2 else (74, 146, 50, 255), outline=OUTLINE, width=3 * s)
            d.line([c, c, c + math.cos(a) * w * 0.44, c + math.sin(a) * w * 0.44], fill=(52, 110, 40, 255), width=2 * s)
        d.ellipse([c - w * 0.07, c - w * 0.07, c + w * 0.07, c + w * 0.07], fill=(150, 98, 52, 255), outline=OUTLINE, width=3 * s)
    return supersample((size_px, size_px), fn)


def cactus(size_px):
    def fn(d, s):
        w = size_px * s
        g = (110, 170, 80, 255)
        o = 3 * s
        d.ellipse([w * 0.2, w * 0.2, w * 0.8, w * 0.8], fill=g, outline=OUTLINE, width=o)
        for k in range(8):
            a = math.radians(k * 45)
            d.line([w / 2, w / 2, w / 2 + math.cos(a) * w * 0.27, w / 2 + math.sin(a) * w * 0.27], fill=(80, 136, 58, 255), width=2 * s)
        d.ellipse([w * 0.43, w * 0.43, w * 0.57, w * 0.57], fill=(240, 110, 150, 255), outline=OUTLINE, width=2 * s)
    return supersample((size_px, size_px), fn)


def pine(size_px, snow=True):
    def fn(d, s):
        w = size_px * s
        c = w / 2
        for k, (r, col) in enumerate([(0.48, (40, 96, 70)), (0.36, (52, 116, 82)), (0.22, (66, 136, 94))]):
            pts = []
            n = 9
            for i in range(n * 2):
                a = math.radians(i * 180 / n + k * 10)
                rr = r * w if i % 2 == 0 else r * w * 0.72
                pts.append((c + math.cos(a) * rr, c + math.sin(a) * rr))
            d.polygon(pts, fill=col + (255,), outline=OUTLINE, width=3 * s)
            if snow:
                for i in range(0, n * 2, 2):
                    a = math.radians(i * 180 / n + k * 10 - 8)
                    px, py = c + math.cos(a) * r * w * 0.82, c + math.sin(a) * r * w * 0.82
                    d.ellipse([px - w * 0.04, py - w * 0.03, px + w * 0.04, py + w * 0.03], fill=(250, 252, 255, 255))
        d.ellipse([c - w * 0.06, c - w * 0.06, c + w * 0.06, c + w * 0.06], fill=(250, 252, 255, 255), outline=OUTLINE, width=2 * s)
    return supersample((size_px, size_px), fn)


def snowman(size_px):
    def fn(d, s):
        w = size_px * s
        o = 3 * s
        d.ellipse([w * 0.12, w * 0.12, w * 0.88, w * 0.88], fill=(250, 252, 255, 255), outline=OUTLINE, width=o)
        d.ellipse([w * 0.3, w * 0.3, w * 0.7, w * 0.7], fill=(240, 246, 252, 255), outline=OUTLINE, width=o)
        d.ellipse([w * 0.42, w * 0.42, w * 0.58, w * 0.58], fill=(40, 40, 48, 255), outline=OUTLINE, width=o)  # hat from above
        d.polygon([(w * 0.5, w * 0.5), (w * 0.5, w * 0.22), (w * 0.56, w * 0.42)], fill=(240, 130, 40, 255))
        d.rectangle([w * 0.18, w * 0.6, w * 0.82, w * 0.68], fill=(214, 60, 60, 255))
    return supersample((size_px, size_px), fn)


def lantern_post(size_px):
    def fn(d, s):
        w = size_px * s
        o = 3 * s
        d.ellipse([w * 0.3, w * 0.3, w * 0.7, w * 0.7], fill=(255, 214, 110, 255), outline=OUTLINE, width=o)
        d.ellipse([w * 0.42, w * 0.42, w * 0.58, w * 0.58], fill=(255, 248, 220, 255))
    return supersample((size_px, size_px), fn)


def snowy(s):
    a = arr(hue_shift(s, 38, sat=0.75, val=0.85))
    L = lum(arr(s))
    w = (np.clip((L - 0.42) / 0.12, 0, 1) * 0.92)[..., None]  # snow on the lit tops of the leaves
    a[..., :3] = a[..., :3] * (1 - w) + np.array([0.97, 0.985, 1.0]) * w
    return img(a)
