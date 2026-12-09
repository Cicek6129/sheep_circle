"""Sheep Circle level solver: can a level be cleared, and how hard is it?

Replays the game's rules (GameManager, Animal, RingGeometry) with the values
the scene uses: ring radius 2.6, queue head 1.0 outside the ring, entry at the
bottom, and the animal sizes and trot speeds below. If those change in
Game.unity, change them here too.

For each tap it finds the safe windows: runs of frames in which a tap sends
the next animal in without touching anyone. It then searches for the order
of windows whose narrowest one is as wide as possible; that width is the
level's difficulty. Under ~0.2 s is very hard; no answer means the level
cannot be cleared.

Run from the project folder:  python ArtSource/level_solver.py
It reads the levels from Assets/Scripts/LevelBook.cs.

It uses the fact that everyone on the ring turns
rigidly at one speed: whether a release crashes into animal j depends only on
the angle j is at when the tap happens. So for each (incoming kind, ring kind)
pair a table of forbidden start angles is made once, by stepping the merge
frame by frame exactly like the game, and every release time is then a lookup.
"""
import math
from functools import lru_cache

import numpy as np

DT = 1 / 60
R = 2.6
ROAD = 1.0
SLIDE = 1.05 / 3.2
COOLDOWN = 0.34
LANE = 270.0
EXIT = 90.0
BASE_ENTER = 3.4
STEP = 0.1  # degrees per table cell
CELLS = int(360 / STEP)

KINDS = {
    "Koyun": (0.40, 1.0),
    "Inek": (0.55, 0.85),
    "Keci": (0.33, 1.3),
    "Tavuk": (0.26, 1.75),
    "Coban": (0.48, 1.1),
}


def merge_frames(kind):
    speed = BASE_ENTER * KINDS[kind][1]
    y, ys = -(R + ROAD), []
    while True:
        y = min(y + speed * DT, -R)
        landed = (y + R) ** 2 <= 0.0004
        if landed:
            y = -R
        ys.append(y)
        if landed:
            return np.array(ys)


@lru_cache(None)
def forbidden(kind, other, w):
    """Boolean per start angle of `other`: True if releasing `kind` now crashes."""
    ys = merge_frames(kind)
    reach = KINDS[kind][0] + KINDS[other][0]
    phi = np.arange(CELLS) * STEP
    k = np.arange(1, len(ys) + 1)
    ang = np.radians(phi[:, None] + w * k[None, :] * DT)
    px, py = R * np.cos(ang), R * np.sin(ang)
    d2 = px ** 2 + (py - ys[None, :]) ** 2
    return (d2 <= reach * reach).any(axis=1)


def land_time(kind):
    return len(merge_frames(kind)) * DT


class State:
    """Ring animals as arrays; angle at 'now', exit arc left (inf = stays)."""

    def __init__(self, kinds, angles, left):
        self.kinds = list(kinds)
        self.ang = np.array(angles, dtype=float)
        self.left = np.array(left, dtype=float)
        self.shep = []   # unused marker

    def shifted(self, dt, w):
        s = State(self.kinds, self.ang + w * dt, self.left - w * dt)
        keep = s.left > 0
        s.kinds = [k for k, m in zip(s.kinds, keep) if m]
        s.ang, s.left = s.ang[keep], s.left[keep]
        return s


def safe_times(st, kind, w, horizon):
    n = int(horizon / DT) + 1
    t = np.arange(n) * DT
    crash = np.zeros(n, dtype=bool)
    for k, a, left in zip(st.kinds, st.ang, st.left):
        idx = (np.round(((a + w * t) % 360) / STEP).astype(int)) % CELLS
        hit = forbidden(kind, k, w)[idx]
        if np.isfinite(left):
            hit &= (left - w * t) > 0
        crash |= hit
    return ~crash


def runs(mask):
    out, start = [], None
    for i, ok in enumerate(mask):
        if ok and start is None:
            start = i
        elif not ok and start is not None:
            out.append((start, i - 1))
            start = None
    if start is not None:
        out.append((start, len(mask) - 1))
    return out


def land(st, kind, w, i0):
    """Release at frame i0 (known safe); returns the state at the next tap."""
    tl = i0 * DT + land_time(kind)
    s = st.shifted(tl, w)
    kinds, ang, left = list(s.kinds), list(s.ang), list(s.left)
    if kind == "Coban":
        # herd the closest regular animal ahead within half a lap
        best, bd = None, 180.0
        for j, (k, a, l) in enumerate(zip(kinds, ang, left)):
            if k == "Coban" or np.isfinite(l):
                continue
            d = (a - LANE) % 360
            if 0 < d < bd:
                bd, best = d, j
        if best is not None:
            left[best] = (EXIT - ang[best]) % 360
        kinds.append(kind); ang.append(LANE); left.append(180.0)
    else:
        kinds.append(kind); ang.append(LANE); left.append(math.inf)
    s = State(kinds, ang, left)
    wait = max(0.0, max(COOLDOWN, ROAD / (BASE_ENTER * KINDS[kind][1]) + 0.06, SLIDE) - land_time(kind))
    land.elapsed = tl + wait
    return s.shifted(wait, w)


def solve(level, branch=4):
    w = level["speed"]
    lap = 360.0 / w
    st = State(level["ring"], level["angles"], [math.inf] * len(level["ring"]))
    queue = level["queue"]
    best = {"score": -1.0, "path": None}

    def go(st, i, floor, path, clock=0.0):
        if floor <= best["score"]:
            return
        if i == len(queue):
            best["score"], best["path"] = floor, list(path)
            return
        kind = queue[i]
        rs = runs(safe_times(st, kind, w, lap * 1.02))
        rs.sort(key=lambda r: r[1] - r[0], reverse=True)
        for a, b in rs[:branch]:
            width = (b - a + 1) * DT
            f = min(floor, width)
            if f <= best["score"]:
                break
            mid = (a + b) // 2
            nxt = land(st, kind, w, mid)
            path.append((kind, round(width, 2), round(clock + mid * DT, 3)))
            go(nxt, i + 1, f, path, clock + land.elapsed)
            path.pop()

    go(st, 0, 99.0, [])
    return best


def packing(level):
    rs = [KINDS[k][0] for k in level["ring"]] + [KINDS[k][0] for k in level["queue"] if k != "Coban"]
    if "Coban" in level["queue"]:
        rs.remove(sorted(rs)[len(rs) // 2])
    return sum(2 * r for r in rs) / (2 * math.pi * R)


# ------------------------------------------------------------------ stars

PERFECT_MARGIN = 0.5   # GameManager.perfectMargin
MIN_WINDOW = 0.12      # narrowest window a player hits on purpose


def perfect_mask(st, kind, w, n):
    """Per release frame: the landing ends up just past touching distance
    from the nearest animal on the ring, which the game counts as PERFECT."""
    t = np.arange(n) * DT + land_time(kind)
    best = np.full(n, 1e9)
    reach = np.zeros(n)
    for k, a, left in zip(st.kinds, st.ang, st.left):
        ang = np.radians(a + w * t)
        d = np.hypot(R * np.cos(ang), R * np.sin(ang) + R)
        if np.isfinite(left):
            d = np.where(left - w * t > 0, d, 1e9)
        nearer = d < best
        best = np.where(nearer, d, best)
        reach = np.where(nearer, KINDS[kind][0] + KINDS[k][0], reach)
    return (best > reach) & (best <= reach + PERFECT_MARGIN)


def stars_needed(total):
    """LevelProgress.StarsEarned: PERFECT landings for two and three stars."""
    return -(-total // 3), -(-total * 2 // 3)


def most_perfects(level, seconds=20.0):
    """Most PERFECT landings a player can make and still clear the level,
    hitting no window narrower than MIN_WINDOW."""
    import time
    w = level["speed"]
    lap = 360.0 / w
    queue = level["queue"]
    best = [-1]
    taps = []
    start = time.time()

    def go(st, i, got, clock=0.0, path=()):
        if time.time() - start > seconds:
            return
        if got + sum(1 for k in queue[i:] if k != "Coban") <= best[0]:
            return
        if i == len(queue):
            best[0] = got
            taps[:] = path
            return
        kind = queue[i]
        safe = safe_times(st, kind, w, lap * 1.02)
        wide = lambda r: (r[1] - r[0] + 1) * DT >= MIN_WINDOW
        widest = lambda rs: sorted(filter(wide, rs), key=lambda r: r[1] - r[0], reverse=True)[:2]
        options = []
        if kind != "Coban":
            options += [(r, 1) for r in widest(runs(perfect_mask(st, kind, w, len(safe)) & safe))]
        options += [(r, 0) for r in widest(runs(safe))]
        for (a, b), gain in options:
            mid = (a + b) // 2
            nxt = land(st, kind, w, mid)
            go(nxt, i + 1, got + gain, clock + land.elapsed, path + (round(clock + mid * DT, 3),))

    go(State(level["ring"], level["angles"], [math.inf] * len(level["ring"])), 0, 0)
    most_perfects.taps = taps
    return best[0]


def read_book(path="Assets/Scripts/LevelBook.cs"):
    import re
    text = open(path, encoding="utf-8").read()
    levels = []
    for m in re.finditer(r"Make\(([\d.]+)f,\s*new\[\] \{([^}]*)\},\s*new\[\] \{([^}]*)\},\s*new\[\] \{([^}]*)\}\)", text):
        names = lambda s: re.findall(r'"(\w+)"', s)
        levels.append(dict(speed=float(m.group(1)), ring=names(m.group(2)),
                           angles=[float(x) for x in re.findall(r"([\d.]+)f", m.group(3))],
                           queue=names(m.group(4))))
    return levels


if __name__ == "__main__":
    import sys
    if len(sys.argv) > 1:
        # python ArtSource/level_solver.py 5 [perfect]  ->  tap times for the preview tool
        lv = read_book()[int(sys.argv[1]) - 1]
        if sys.argv[2:] == ["perfect"]:
            most_perfects(lv)
            print("taps=" + ",".join(f"{t:.3f}" for t in most_perfects.taps))
        else:
            best = solve(lv, branch=3)
            print("taps=" + ",".join(f"{p[2]:.3f}" for p in best["path"]))
        sys.exit()
    for i, lv in enumerate(read_book()):
        best = solve(lv, branch=3)
        verdict = f"{best['score'] * 1000:.0f} ms" if best["path"] else "CANNOT BE CLEARED"
        total = sum(1 for k in lv["queue"] if k != "Coban")
        two, three = stars_needed(total)
        most = most_perfects(lv)
        stars = "3 stars possible" if most >= three else f"3 STARS OUT OF REACH (needs {three})"
        print(f"level {i + 1:2d}  speed {lv['speed']:4.0f}  ring {packing(lv):.0%} full  "
              f"narrowest window {verdict}  perfects {most}/{total}, {stars}")
