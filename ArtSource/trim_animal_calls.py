"""Cuts game-ready animal calls out of field recordings.

The recordings are CC0 sounds from Freesound (see Assets/Audio/sfx/CREDITS.txt
for which). Each one is longer than a call and has the field around it, so
this keeps the single loudest call, trims it to under a second, takes off the
low rumble and the room between calls, raises it a little so it sounds young
and sweet, and levels it like the other sound effects.

usage (from the project folder):
    python -I ArtSource/trim_animal_calls.py <in folder> <out folder> [name ...]
Reads <name>.mp3/.wav (koyun_1, inek_2, ...); the part of the name before "_"
picks the animal's settings. Needs soundfile (pip install soundfile).
"""
import os
import sys

import numpy as np
import soundfile as sf

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_sfx import SR, highpass, write  # noqa: E402

# animal: (low cut Hz, longest call s, pitch-up factor, loudness, gap bridged s)
# A hen's call is a run of clucks, so hers keeps going over longer gaps.
SETTINGS = {
    "koyun": (120, 0.9, 1.12, 0.12, 0.08),
    "keci": (120, 0.8, 1.08, 0.11, 0.08),
    "inek": (60, 1.1, 1.15, 0.13, 0.08),
    "tavuk": (150, 0.8, 1.0, 0.10, 0.3),
    "coban": (300, 0.9, 1.0, 0.09, 0.08),
}


def load(path):
    data, rate = sf.read(path, always_2d=True)
    x = data.mean(axis=1)
    if rate != SR:
        n = int(len(x) * SR / rate)
        x = np.interp(np.linspace(0, len(x) - 1, n), np.arange(len(x)), x)
    return x


def loudest_call(x, longest, gap_s):
    """(start, end) samples of the loudest stretch of sound, gaps under gap_s bridged."""
    hop = int(SR * 0.01)
    frames = len(x) // hop
    rms = np.sqrt(np.array([np.mean(x[i * hop:(i + 1) * hop] ** 2) for i in range(frames)]) + 1e-12)
    floor = np.percentile(rms, 20)
    # Loud against the field around it, but in a noisy field the loudest half.
    on = rms > max(rms.max() * 0.12, min(floor * 4, rms.max() * 0.5))

    # Bridge short gaps, so one call with a breath in it stays one call.
    gap = int(gap_s / 0.01)
    idx = np.nonzero(on)[0]
    for a, b in zip(idx[:-1], idx[1:]):
        if 1 < b - a <= gap:
            on[a:b] = True

    runs, start = [], None
    for i, v in enumerate(np.append(on, False)):
        if v and start is None:
            start = i
        elif not v and start is not None:
            runs.append((start, i))
            start = None
    runs = [r for r in runs if r[1] - r[0] >= 12] or runs
    a, b = max(runs, key=lambda r: np.sum(rms[r[0]:r[1]] ** 2))
    a = max(0, a - 3)
    b = min(frames, b + 6, a + int(longest / 0.01))
    return a * hop, b * hop


def shape(x, low_cut, longest, pitch, gap):
    x = highpass(x, low_cut)
    a, b = loudest_call(x, longest * pitch, gap)
    call = x[a:b].copy()
    fade_in, fade_out = int(SR * 0.01), int(SR * 0.08)
    call[:fade_in] *= np.linspace(0, 1, fade_in)
    call[-fade_out:] *= np.linspace(1, 0, fade_out) ** 2
    if pitch != 1.0:
        # Played faster: a touch higher and quicker, a younger animal.
        n = int(len(call) / pitch)
        call = np.interp(np.linspace(0, len(call) - 1, n), np.arange(len(call)), call)
    return call, a / SR, b / SR


def main():
    src, out = sys.argv[1], sys.argv[2]
    names = sys.argv[3:] or sorted(os.path.splitext(f)[0] for f in os.listdir(src))
    os.makedirs(out, exist_ok=True)
    for name in names:
        path = next(os.path.join(src, name + e) for e in (".mp3", ".wav", ".ogg")
                    if os.path.exists(os.path.join(src, name + e)))
        low_cut, longest, pitch, loudness, gap = SETTINGS[name.split("_")[0]]
        call, t0, t1 = shape(load(path), low_cut, longest, pitch, gap)
        write(os.path.join(out, name + ".wav"), call, loudness)
        print(f"{name}: {t0:.2f}-{t1:.2f}s -> {len(call) / SR:.2f}s")


if __name__ == "__main__":
    main()
