"""Synthesises a short, cute voice for each animal (numpy only), played as it
is sent onto the ring: a little "meeh" from the sheep, a small "muu" from the
cow, a squeaky "mee" from the goat, a "pıt pıt pıdık" from the chicken and a
cheerful two-note whistle from the shepherd.

Voices are built additively: a pitch contour, and on it a few harmonics
weighted by vowel formants that move over time. The voices are young ones:
pitched high, with formants raised as in a child's voice, few harmonics so
they stay round and soft, a gentle wobble instead of a rough bleat, and a
lilt up at the end. Cartoon voices, not recordings; any of the wav files can
be swapped for a recording of the same name.

The game no longer uses these: its calls are real recordings, cut by
ArtSource/trim_animal_calls.py (Assets/Audio/sfx/CREDITS.txt). Kept to try
ideas; it writes to the folder given, never over the game's calls.

usage (from the project folder):
    python -I ArtSource/make_animal_voices.py <style> <out folder>
styles: cocuk, oyuncak, bebek
"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_sfx import SR, glide, lowpass, mix, osc, reverb, t_, write  # noqa: E402


# A child's vocal tract is shorter: every formant sits this much higher.
YOUNG = 1.25


def contour(points, dur):
    """Piecewise-linear curve through (time fraction, value) points."""
    xs, ys = zip(*points)
    return np.interp(np.linspace(0, 1, int(SR * dur)), xs, ys)


def voice(f0, formants, dur, harmonics=14, softness=1.6):
    """f0: per-sample pitch. formants: list of (freq curve, bandwidth, gain).
    softness above 1 rolls the upper harmonics off faster: rounder, sweeter."""
    n = int(SR * dur)
    f0 = np.asarray(f0)[:n]
    phase = 2 * np.pi * np.cumsum(f0) / SR
    out = np.zeros(n)
    for k in range(1, harmonics + 1):
        fk = f0 * k
        live = fk < 9000
        if not live.any():
            break
        amp = np.full(n, 0.12)   # a little of every harmonic, so it never thins out
        for freq, bw, gain in formants:
            amp += gain * np.exp(-0.5 * ((fk - np.asarray(freq) * YOUNG) / (bw * YOUNG)) ** 2)
        amp *= (1.0 / k) ** softness * live
        out += amp * np.sin(phase * k)
    return out


def envelope(dur, attack, release):
    t = t_(dur)
    return np.clip(t / attack, 0, 1) ** 1.5 * np.clip((dur - t) / release, 0, 1) ** 1.5


def wobble(rate, depth, dur):
    """A soft flutter in loudness, the gentle cousin of a bleat."""
    return 1 - depth * (0.5 + 0.5 * np.sin(2 * np.pi * rate * t_(dur)))


def vibrato(rate, depth, dur, delay=0.1):
    t = t_(dur)
    return 1 + depth * np.clip(t / max(delay, 1e-3), 0, 1) * np.sin(2 * np.pi * rate * t)


def flat(value, dur):
    return np.full(int(SR * dur), float(value))


# ------------------------------------------------------------------ voices

def sheep():
    # "meeh?" - high, round, with a little lift at the end.
    d = 0.46
    f0 = contour([(0, 520), (0.15, 600), (0.65, 580), (1, 680)], d) * vibrato(9, 0.02, d)
    f1 = contour([(0, 300), (0.18, 560), (1, 520)], d)
    f2 = contour([(0, 1100), (0.18, 1800), (1, 1750)], d)
    x = voice(f0, [(f1, 120, 1.0), (f2, 180, 0.35)], d)
    x *= wobble(13, 0.25, d) * envelope(d, 0.035, 0.12)
    return reverb(x, wet=0.06, length=0.3)


def cow():
    # A small "muu~": low for this flock, but a calf, not a bull.
    d = 0.62
    f0 = contour([(0, 230), (0.25, 270), (0.75, 260), (1, 230)], d) * vibrato(6, 0.015, d, 0.2)
    f1 = contour([(0, 250), (0.3, 340), (1, 320)], d)
    f2 = contour([(0, 650), (0.3, 780), (1, 740)], d)
    x = voice(f0, [(f1, 90, 1.0), (f2, 120, 0.3), (flat(240, d), 60, contour([(0, 0.8), (0.3, 0.1), (1, 0.1)], d))],
              d, harmonics=10, softness=1.9)
    x *= envelope(d, 0.06, 0.2)
    return reverb(lowpass(x, 3000), wet=0.07, length=0.35)


def goat():
    # A squeaky little "mee-e": the highest, quickest flutter.
    d = 0.38
    f0 = contour([(0, 700), (0.15, 820), (0.6, 780), (1, 900)], d) * vibrato(11, 0.025, d, 0.05)
    f1 = contour([(0, 320), (0.15, 600), (1, 560)], d)
    f2 = contour([(0, 1300), (0.15, 2000), (1, 1950)], d)
    x = voice(f0, [(f1, 130, 1.0), (f2, 200, 0.4)], d, harmonics=10)
    x *= wobble(17, 0.35, d) * envelope(d, 0.025, 0.1)
    return reverb(x, wet=0.06, length=0.3)


def peep(f_start, f_end, dur):
    f0 = glide(f_start, f_end, dur, 0.6)
    x = voice(f0, [(contour([(0, 700), (1, 900)], dur), 160, 1.0)], dur, harmonics=6, softness=1.8)
    return x * envelope(dur, 0.006, dur * 0.55)


def chicken():
    # "pıt, pıt, pıdık!" - little peeps, the last one hopping up.
    parts = [
        (peep(1000, 900, 0.06), 0.00, 0.8),
        (peep(1050, 940, 0.06), 0.11, 0.8),
        (peep(980, 1000, 0.05), 0.22, 0.7),
        (peep(1100, 1450, 0.12), 0.28, 1.0),
    ]
    return reverb(mix(0.44, *parts), wet=0.05, length=0.25)


def whistle_note(f, dur):
    x = osc(f, dur) + 0.06 * osc(np.asarray(f) * 2, dur)
    return x * envelope(dur, 0.015, 0.04)


def shepherd():
    # A happy "fi-fiu!": two quick notes a sixth apart, the second sliding up.
    a = whistle_note(flat(1320, 0.09) * vibrato(12, 0.01, 0.09, 0.02), 0.09)
    b = whistle_note(contour([(0, 1760), (0.5, 2200), (1, 2093)], 0.2) * vibrato(8, 0.012, 0.2), 0.2)
    return reverb(mix(0.36, (a, 0.0, 0.8), (b, 0.12, 1.0)), wet=0.08, length=0.35)


# ------------------------------------------------------------------ toy voices
# The animals as squeaky toys: near-pure tones on the notes of the placed
# chime's scale, bent and wobbled into each animal's shape.

def toy(f, dur, wob_rate=0.0, wob_depth=0.0, bright=0.25):
    f = np.asarray(f) * (1 + wob_depth * np.sin(2 * np.pi * wob_rate * t_(dur)))
    x = osc(f, dur) + bright * osc(f * 2, dur) + bright * 0.3 * osc(f * 3, dur)
    return x * envelope(dur, 0.02, dur * 0.35)


def toy_sheep():
    a = toy(contour([(0, 784), (1, 880)], 0.12), 0.12)
    b = toy(contour([(0, 1047), (0.7, 1000), (1, 1175)], 0.3), 0.3, 13, 0.035)
    return reverb(mix(0.46, (a, 0.0, 0.7), (b, 0.13, 1.0)), wet=0.06, length=0.3)


def toy_cow():
    f = contour([(0, 392), (0.35, 523), (1, 440)], 0.5)
    x = toy(f, 0.5, 5, 0.012, bright=0.45)
    return reverb(lowpass(x, 1800) * 1.4, wet=0.06, length=0.3)


def toy_goat():
    a = toy(contour([(0, 1175), (1, 1319)], 0.1), 0.1)
    b = toy(contour([(0, 1568), (1, 1760)], 0.24), 0.24, 18, 0.045)
    return reverb(mix(0.37, (a, 0.0, 0.7), (b, 0.11, 1.0)), wet=0.06, length=0.3)


def toy_chicken():
    blip = lambda f0, f1, d: toy(glide(f0, f1, d, 0.6), d, bright=0.15)
    return reverb(mix(0.42, (blip(1568, 1480, 0.05), 0.0, 0.8), (blip(1568, 1480, 0.05), 0.1, 0.8),
                      (blip(1760, 2093, 0.12), 0.2, 1.0)), wet=0.05, length=0.25)


def toy_shepherd():
    a = whistle_note(flat(1568, 0.08), 0.08)
    b = whistle_note(contour([(0, 2093), (0.5, 2349), (1, 2349)], 0.16), 0.16)
    return reverb(mix(0.3, (a, 0.0, 0.8), (b, 0.1, 1.0)), wet=0.08, length=0.3)


# ------------------------------------------------------------------ baby voices
# Cartoon babies: very high, only the first few harmonics, a big slow wobble
# and a sing-song rise and fall, like a toddler saying the sound.

def baby(f0, f1, f2, d, wob=7, depth=0.06):
    f0 = f0 * (1 + depth * np.sin(2 * np.pi * wob * t_(d)))
    x = voice(f0, [(f1, 140, 1.0), (f2, 220, 0.25)], d, harmonics=6, softness=2.2)
    return x * envelope(d, 0.04, d * 0.3)


def baby_sheep():
    d = 0.5
    return reverb(baby(contour([(0, 700), (0.3, 880), (1, 800)], d), flat(500, d), flat(1600, d), d), wet=0.06, length=0.3)


def baby_cow():
    d = 0.55
    return reverb(baby(contour([(0, 420), (0.4, 560), (1, 470)], d), flat(320, d), flat(760, d), d, 5, 0.04),
                  wet=0.06, length=0.3)


def baby_goat():
    d = 0.42
    return reverb(baby(contour([(0, 950), (0.3, 1150), (1, 1050)], d), flat(520, d), flat(1700, d), d, 9, 0.07),
                  wet=0.06, length=0.3)


def baby_chicken():
    p = lambda f0, f1, dd: baby(glide(f0, f1, dd, 0.6), flat(700, dd), flat(1500, dd), dd, 0, 0)
    return reverb(mix(0.45, (p(1100, 1000, 0.07), 0.0, 0.8), (p(1100, 1000, 0.07), 0.12, 0.8),
                      (p(1200, 1600, 0.14), 0.25, 1.0)), wet=0.05, length=0.25)


STYLES = {
    "cocuk": {"sheep": sheep, "cow": cow, "goat": goat, "chicken": chicken, "shepherd": shepherd},
    "oyuncak": {"sheep": toy_sheep, "cow": toy_cow, "goat": toy_goat, "chicken": toy_chicken, "shepherd": toy_shepherd},
    "bebek": {"sheep": baby_sheep, "cow": baby_cow, "goat": baby_goat, "chicken": baby_chicken, "shepherd": toy_shepherd},
}
# Under the placed chime and the crash, a touch over the release whoosh.
LOUDNESS = {"sheep": 0.12, "cow": 0.13, "goat": 0.11, "chicken": 0.10, "shepherd": 0.09}

if __name__ == "__main__":
    if len(sys.argv) < 3:
        sys.exit(__doc__)
    style, out = sys.argv[1], sys.argv[2]
    for name, fn in STYLES[style].items():
        path = os.path.join(out, f"voice_{name}.wav")
        write(path, fn(), LOUDNESS[name])
        print("wrote", path)
