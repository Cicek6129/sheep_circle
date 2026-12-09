"""Designs the game's levels along one difficulty curve and writes them to
Assets/Scripts/LevelBook.cs.

Difficulty is measured, not guessed: for every candidate level the solver
(level_solver.py) finds the best order of taps and reports the narrowest
timing window that order must hit. The curve below sets that window for each
level, shrinking from about a second on level 1 to about 0.2 s on the last,
in blocks of ten: each block opens a little easier than the last one closed
and ends on a harder "boss" level. For each level many random candidates are
drawn (animals on the ring, where they stand, who waits in the queue) and the
one closest to the target is kept, provided that

- it can be cleared,
- three stars can be earned (see level_solver.most_perfects),
- early levels can be cleared without planning ahead (taking the first wide
  enough window every time), so the first ones teach rather than trap.

Run from the project folder (uses every CPU core, takes a while):
    python ArtSource/level_designer.py            design all levels
    python ArtSource/level_designer.py 40 45      redesign levels 40..45 only
then python ArtSource/level_designer.py --write  to update LevelBook.cs.
Designs are kept in ArtSource/levels.json; a level's seed is its number, so a
run gives the same levels again.
"""
import json
import math
import os
import random
import sys
import time
from multiprocessing import Pool

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from level_solver import (DT, KINDS, R, State, land, most_perfects, packing,  # noqa: E402
                          runs, safe_times, solve, stars_needed)

COUNT = 100
JSON = "ArtSource/levels.json"
BOOK = "Assets/Scripts/LevelBook.cs"

NAMES = {"K": "Koyun", "T": "Tavuk", "E": "Keci", "I": "Inek"}
WEIGHT = {"K": 5, "T": 3, "E": 3, "I": 2}
# Position in a block of ten -> how much more room than the smooth curve.
BLOCK = [1.14, 1.08, 1.04, 1.01, 0.99, 1.0, 0.97, 0.95, 0.96, 0.88]


# ------------------------------------------------------------------ the curve

def spec(n):
    """What level n (1-based) should be like."""
    p = (n - 1) / (COUNT - 1)
    k = (n - 1) % 10
    boss = k == 9
    target = (0.20 + 0.75 * (1 - p) ** 1.8) * BLOCK[k]
    if n == 1:
        target = 0.9
    target = min(target, 0.95)   # the first block: easy, but not slacker than level 1
    target = max(0.18, target)
    speed = round(35 + 32 * p ** 0.9 + (2 if boss else 0))
    regular = round(4 + 6 * p ** 0.85) + (1 if boss else 0)
    ring = 3 + round(5 * p ** 0.8)
    if n > 85:
        # The last levels are fast already: a fuller ring would leave windows
        # too narrow to hit with three stars still in reach.
        ring = min(ring, 7)
        regular = min(regular, 9 + (1 if boss else 0))
    pool = "KT" if n < 2 else "KTE" if n < 4 else "KTEI"
    if n < 3:
        shepherds = (0,)
    elif n < 30:
        shepherds = (0, 1)
    else:
        shepherds = (0, 1, 1, 2)
    return dict(n=n, target=round(target, 3), speed=speed, regular=regular, ring=ring,
                pool=pool, shepherds=shepherds, greedy=n <= 25)


# ------------------------------------------------------------------ candidates

def pick(rng, pool, count):
    letters = list(pool)
    return [NAMES[rng.choices(letters, [WEIGHT[c] for c in letters])[0]] for _ in range(count)]


def angles_for(rng, kinds):
    """Start angles with nobody touching, and the bottom (entry) clear."""
    for _ in range(300):
        a = sorted(rng.uniform(0, 360) for _ in kinds)
        ok = True
        for i in range(len(a)):
            j = (i + 1) % len(a)
            d = (a[j] - a[i]) % 360 or 360
            chord = 2 * R * math.sin(math.radians(min(d, 180)) / 2)
            if chord < KINDS[kinds[i]][0] + KINDS[kinds[j]][0] + 0.15:
                ok = False
                break
        if ok and all(abs(((x - 270 + 180) % 360) - 180) > 14 for x in a):
            return [round(x) for x in a]
    return None


def candidate(rng, s):
    nring = max(2, s["ring"] + rng.choice((-1, 0, 0, 1)))
    nreg = max(3, s["regular"] + rng.choice((-1, 0, 0, 1)))
    ring = pick(rng, s["pool"], nring)
    ang = angles_for(rng, ring)
    if ang is None:
        return None
    order = sorted(range(nring), key=lambda i: ang[i])
    queue = pick(rng, s["pool"], nreg)
    for _ in range(rng.choice(s["shepherds"])):
        queue.insert(rng.randint(max(1, nreg // 3), len(queue)), "Coban")
    return dict(speed=s["speed"], ring=[ring[i] for i in order],
                angles=[ang[i] for i in order], queue=queue)


def greedy(level, need):
    """Clears the level taking the first window at least `need` wide?"""
    w = level["speed"]
    st = State(level["ring"], level["angles"], [math.inf] * len(level["ring"]))
    for kind in level["queue"]:
        rs = [r for r in runs(safe_times(st, kind, w, 360 / w * 1.02)) if (r[1] - r[0] + 1) * DT >= need]
        if not rs:
            return False
        a, b = rs[0]
        st = land(st, kind, w, (a + b) // 2)
    return True


def design(n, budget=None):
    s = spec(n)
    budget = budget or (420.0 if n > 85 else 240.0)
    rng = random.Random(n * 7919)
    lo, hi = s["target"] * 0.92, s["target"] * 1.10
    best, best_gap, tried = None, None, 0
    start = time.time()
    while time.time() - start < budget:
        tried += 1
        lv = candidate(rng, s)
        if lv is None:
            continue
        score = solve(lv, branch=3)["score"]
        if score < lo * 0.9:
            continue
        gap = abs(score - s["target"])
        if best is not None and gap >= best_gap:
            continue
        if s["greedy"] and not greedy(lv, min(0.25, s["target"])):
            continue
        total = sum(1 for k in lv["queue"] if k != "Coban")
        if most_perfects(lv, seconds=8.0) < stars_needed(total)[1]:
            continue
        best, best_gap = dict(lv, score=round(score, 3)), gap
        if lo <= score <= hi and tried >= 25:
            break
    if best is not None:
        best.update(n=n, target=s["target"], pack=round(packing(best), 2), tried=tried)
    return best


def work(n):
    t = time.time()
    lv = design(n)
    print(f"level {n:3d}  target {spec(n)['target']:.3f}  got "
          f"{(lv or {}).get('score')}  ({time.time() - t:.0f}s)", flush=True)
    return n, lv


# ------------------------------------------------------------------ LevelBook.cs

def arr(xs, kind):
    if kind == "s":
        return "{ " + ", ".join(f'"{x}"' for x in xs) + " }"
    return "{ " + ", ".join(f"{x}f" for x in xs) + " }"


def write_book(levels):
    rows = []
    for lv in levels:
        shep = lv["queue"].count("Coban")
        regular = len(lv["queue"]) - shep
        note = f"{len(lv['ring'])} on the ring, {regular} to send"
        if shep:
            note += f", {shep} shepherd" + ("s" if shep > 1 else "")
        rows.append(f"""            // {lv['n']}: {note}; narrowest window {int(round(lv['score'] * 1000))} ms
            Make({lv['speed']}f,
                 new[] {arr(lv['ring'], 's')},
                 new[] {arr(lv['angles'], 'f')},
                 new[] {arr(lv['queue'], 's')}),""")
    text = open(BOOK, encoding="utf-8").read()
    start = text.index("        public static LevelData[] Levels() => new[]\n        {\n") + \
        len("        public static LevelData[] Levels() => new[]\n        {\n")
    end = text.index("        };", start)
    text = text[:start] + "\n".join(rows) + "\n" + text[end:]
    open(BOOK, "w", encoding="utf-8").write(text)
    print(f"wrote {len(levels)} levels to {BOOK}")


# ------------------------------------------------------------------ main

def main():
    if sys.argv[1:] == ["--write"]:
        data = json.load(open(JSON))
        write_book([data[str(n)] for n in range(1, COUNT + 1)])
        return
    first = int(sys.argv[1]) if len(sys.argv) > 1 else 1
    last = int(sys.argv[2]) if len(sys.argv) > 2 else COUNT
    data = json.load(open(JSON)) if os.path.exists(JSON) else {}
    with Pool(min(30, os.cpu_count() or 4)) as pool:
        for n, lv in pool.imap_unordered(work, range(first, last + 1)):
            if lv is not None:
                data[str(n)] = lv
            json.dump(data, open(JSON, "w"), indent=1)
    missing = [n for n in range(1, COUNT + 1) if str(n) not in data]
    print("missing:", missing or "none")


if __name__ == "__main__":
    main()
