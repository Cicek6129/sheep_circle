"""Synthesises the candidate sound packs for Sheep Circle (numpy only).

Three packs, the same six events each, so they can be compared and swapped:
    dokunma   button tap
    gonder    an animal released onto the ring
    yerlesti  an animal placed safely
    carpisma  two animals crash
    seviye    level complete
    bitti     game over

usage (from the project folder):
    python -I ArtSource/make_sfx.py <out folder>
"""
import os
import sys
import wave

import numpy as np

SR = 44100
rng = np.random.default_rng(3)


# ------------------------------------------------------------------ building blocks

def t_(dur):
    return np.arange(int(SR * dur)) / SR


def note(name):
    names = {'C': -9, 'D': -7, 'E': -5, 'F': -4, 'G': -2, 'A': 0, 'B': 2}
    base = names[name[0]]
    acc = 1 if '#' in name else (-1 if 'b' in name[1:] else 0)
    octave = int(name[-1])
    return 440.0 * 2 ** ((base + acc + (octave - 4) * 12) / 12)


def osc(freq, dur, shape='sine'):
    """freq: number or array (for glides)."""
    n = int(SR * dur)
    f = np.full(n, float(freq)) if np.isscalar(freq) else np.asarray(freq)[:n]
    ph = 2 * np.pi * np.cumsum(f) / SR
    if shape == 'sine':
        return np.sin(ph)
    if shape == 'tri':
        return 2 / np.pi * np.arcsin(np.sin(ph))
    if shape == 'square':  # soft, band-limited-ish square: odd harmonics rolled off
        return sum(np.sin(ph * k) / k for k in (1, 3, 5, 7, 9)) * 0.9
    raise ValueError(shape)


def glide(f0, f1, dur, curve=1.0):
    x = np.linspace(0, 1, int(SR * dur)) ** curve
    return f0 * (f1 / f0) ** x


def decay(dur, rate, attack=0.004):
    t = t_(dur)
    a = np.clip(t / attack, 0, 1) if attack > 0 else 1
    return a * np.exp(-t * rate)


def lowpass(x, cutoff):
    """One-pole low-pass, vectorised through the FFT of its impulse response."""
    a = np.exp(-2 * np.pi * cutoff / SR)
    n = len(x)
    ir = (1 - a) * a ** np.arange(min(n, int(SR * 0.05)) + 1)
    return fconv(x, ir)[:n]


def highpass(x, cutoff):
    return x - lowpass(x, cutoff)


def fconv(a, b):
    n = len(a) + len(b) - 1
    m = 1 << (n - 1).bit_length()
    return np.fft.irfft(np.fft.rfft(a, m) * np.fft.rfft(b, m), m)[:n]


def noise(dur):
    return rng.uniform(-1, 1, int(SR * dur))


def mallet(freq, dur, partials, bright=1.0):
    """Struck bar: (ratio, amp, decay rate) partials plus a short knock."""
    out = np.zeros(int(SR * dur))
    for ratio, amp, rate in partials:
        out += osc(freq * ratio, dur) * amp * decay(dur, rate, attack=0.0015)
    knock = lowpass(noise(dur), 2500 * bright) * decay(dur, 180, attack=0.0005) * 0.25
    return out + knock


MARIMBA = [(1, 1.0, 7), (4.0, 0.22, 30), (9.9, 0.05, 60)]
XYLO = [(1, 1.0, 9), (3.93, 0.35, 22), (9.54, 0.10, 45)]
WOOD = [(1, 1.0, 45), (2.7, 0.35, 70), (5.2, 0.1, 110)]


def tail(x, ms=12):
    """Fade a part's last few ms, so a sound cut short does not click."""
    x = np.array(x, dtype=float)
    n = min(len(x) // 3, int(SR * ms / 1000))
    if n > 0:
        x[-n:] *= np.linspace(1, 0, n)
    return x


def mix(length, *parts):
    """parts: (signal, start seconds, gain)."""
    out = np.zeros(int(SR * length))
    for sig, start, gain in parts:
        i = int(SR * start)
        j = min(len(out), i + len(sig))
        out[i:j] += tail(sig[:j - i]) * gain
    return out


def reverb(x, wet=0.18, length=0.9, tone=3500):
    ir = noise(length) * np.exp(-t_(length) * 6.5)
    ir = lowpass(ir, tone)
    ir /= np.sqrt(np.sum(ir ** 2))
    x = tail(x)
    wet_sig = fconv(x, ir)[:len(x) + int(SR * length * 0.6)]
    dry = np.concatenate([x, np.zeros(len(wet_sig) - len(x))])
    return dry + tail(wet_sig, 60) * wet


def finish(x, peak=0.85):
    x = x - np.mean(x)
    n = len(x)
    fade = min(int(SR * 0.012), n // 4)
    x[:int(SR * 0.0015)] *= np.linspace(0, 1, int(SR * 0.0015))
    x[-fade:] *= np.linspace(1, 0, fade) ** 2
    # trim trailing silence
    loud = np.nonzero(np.abs(x) > 1e-4 * np.max(np.abs(x)))[0]
    if len(loud):
        x = x[:loud[-1] + 1]
    return x / (np.max(np.abs(x)) + 1e-9) * peak


def write(path, x, loudness):
    """Levels by loudness (RMS of the loudest 100 ms), not by peak, so a square
    wave and a marimba of the same event sound equally loud."""
    os.makedirs(os.path.dirname(path), exist_ok=True)
    x = finish(x)
    win = int(SR * 0.1)
    rms = np.sqrt(np.convolve(x ** 2, np.ones(win) / win, mode='same')).max()
    data = x * (loudness / (rms + 1e-9))
    if np.abs(data).max() > 0.95:
        data *= 0.95 / np.abs(data).max()
    with wave.open(path, 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((data * 32767).astype('<i2').tobytes())


# ------------------------------------------------------------------ pack A: bubbles + marimba

def pack_baloncuk():
    s = {}
    d = 0.09
    pop = osc(glide(1100, 480, d, 0.5), d) * decay(d, 45, attack=0.001)
    s['dokunma'] = pop + lowpass(noise(d), 3000) * decay(d, 260, 0.0005) * 0.15

    d = 0.22
    bloop = osc(glide(260, 820, d, 0.6), d) * decay(d, 14, attack=0.01)
    s['gonder'] = reverb(bloop, 0.12, 0.4)

    d = 0.6
    s['yerlesti'] = reverb(mix(d, (mallet(note('C6'), d, MARIMBA), 0, 0.8),
                               (mallet(note('G6'), d - 0.07, MARIMBA), 0.07, 0.7)), 0.15, 0.6)

    d = 0.75
    bonk = osc(glide(260, 70, 0.25, 0.4), 0.25) * decay(0.25, 16, attack=0.001)
    thump = lowpass(noise(0.2), 380) * decay(0.2, 22, attack=0.001) * 2.5
    vib = 170 * (1 + 0.25 * np.sin(2 * np.pi * 14 * t_(0.5)) * np.exp(-t_(0.5) * 5))
    boing = osc(glide(110, 240, 0.5, 0.3) * vib / 170, 0.5) * decay(0.5, 6, attack=0.02)
    s['carpisma'] = mix(d, (bonk, 0, 1.0), (thump, 0, 0.8), (boing, 0.08, 0.45))

    notes = ['C5', 'E5', 'G5', 'C6']
    parts = [(mallet(note(n), 0.7, MARIMBA), i * 0.09, 0.7) for i, n in enumerate(notes)]
    parts += [(mallet(note(n), 1.2, MARIMBA), 0.42, 0.45) for n in ('E6', 'G6', 'C7')]
    s['seviye'] = reverb(mix(1.7, *parts), 0.2, 1.0)

    parts = []
    for i, (n, ln) in enumerate([('G4', 0.22), ('F#4', 0.22), ('F4', 0.22), ('E4', 0.75)]):
        f = note(n) * (1 + (0.02 * np.sin(2 * np.pi * 6 * t_(ln)) if i == 3 else 0))
        tone = sum(osc(f * k, ln) / k ** 1.4 for k in range(1, 6))
        env = np.clip(t_(ln) / 0.02, 0, 1) * np.clip((ln - t_(ln)) / 0.06, 0, 1)
        parts.append((lowpass(tone * env, 1400), i * 0.24, 0.9))
    s['bitti'] = reverb(mix(1.6, *parts), 0.12, 0.7)
    return s


# ------------------------------------------------------------------ pack B: wood blocks + xylophone

def pack_ahsap():
    s = {}
    s['dokunma'] = mallet(1750, 0.12, WOOD, bright=1.4)

    s['gonder'] = mix(0.25, (mallet(1150, 0.12, WOOD), 0, 0.7), (mallet(1650, 0.14, WOOD), 0.07, 0.9))

    d = 0.7
    s['yerlesti'] = reverb(mix(d, (mallet(note('A5'), d, XYLO), 0, 0.85),
                               (mallet(note('E6'), d - 0.06, XYLO), 0.06, 0.55)), 0.14, 0.6)

    d = 0.8
    thunk = mallet(260, 0.3, [(1, 1.0, 28), (2.3, 0.5, 40)], bright=0.6)
    bell = (osc(545, 0.45, 'square') * 0.5 + osc(812, 0.45, 'square') * 0.4) * decay(0.45, 9, attack=0.001)
    vib = 1 + 0.3 * np.sin(2 * np.pi * 16 * t_(0.5)) * np.exp(-t_(0.5) * 6)
    boing = osc(150 * vib, 0.5) * decay(0.5, 7, attack=0.01)
    s['carpisma'] = mix(d, (thunk, 0, 1.0), (lowpass(bell, 3000), 0.005, 0.28), (boing, 0.1, 0.4))

    run = ['C5', 'D5', 'E5', 'G5', 'A5', 'C6']
    parts = [(mallet(note(n), 0.6, XYLO), i * 0.07, 0.65) for i, n in enumerate(run)]
    parts += [(mallet(note(n), 1.2, XYLO), 0.45, 0.4) for n in ('E6', 'G6', 'C7')]
    parts += [(mallet(note('C7'), 1.0, XYLO), 0.62, 0.35)]
    s['seviye'] = reverb(mix(1.8, *parts), 0.18, 0.9)

    seq = ['C5', 'A4', 'F4', 'D4', 'C4']
    parts = [(mallet(note(n), 0.6, XYLO), i * 0.16, 0.7) for i, n in enumerate(seq[:-1])]
    parts.append((lowpass(mallet(note('C4'), 1.0, [(1, 1.0, 5), (3.93, 0.2, 20)]), 1200), 0.68, 1.0))
    s['bitti'] = reverb(mix(1.8, *parts), 0.15, 0.8)
    return s


# ------------------------------------------------------------------ pack C: cartoon arcade

def blip(freq, dur, shape='square', rate=10, cutoff=4000):
    return lowpass(osc(freq, dur, shape), cutoff) * decay(dur, rate, attack=0.002)


def pack_cizgi():
    s = {}
    s['dokunma'] = blip(1046, 0.06, 'square', 40, 3500)

    d = 0.28
    f = glide(480, 1500, d, 0.8) * (1 + 0.012 * np.sin(2 * np.pi * 9 * t_(d)))
    whistle = osc(f, d) * np.clip(t_(d) / 0.03, 0, 1) * np.clip((d - t_(d)) / 0.08, 0, 1)
    s['gonder'] = whistle + lowpass(noise(d), 6000) * 0.015 * np.clip((d - t_(d)) / d, 0, 1)

    s['yerlesti'] = mix(0.45, (blip(note('G5'), 0.08, 'square', 5, 5000), 0, 0.7),
                        (blip(note('D6'), 0.37, 'square', 7, 5000), 0.075, 0.7))

    d = 0.7
    bwomp = lowpass(osc(glide(420, 70, 0.45, 0.6), 0.45, 'square'), 1500) * decay(0.45, 5, attack=0.002)
    crash = lowpass(noise(0.35), 5000) * decay(0.35, 12, attack=0.001)
    s['carpisma'] = mix(d, (crash, 0, 0.55), (bwomp, 0.02, 0.9))

    fan = [('C5', 0.0, 0.1), ('E5', 0.1, 0.1), ('G5', 0.2, 0.1), ('C6', 0.3, 0.12),
           ('G5', 0.45, 0.08), ('C6', 0.55, 0.6)]
    parts = [(blip(note(n), ln + 0.05, 'square', 4, 4500), st, 0.6) for n, st, ln in fan]
    parts += [(blip(note(n), 0.65, 'tri', 3, 6000), 0.55, 0.35) for n in ('E5', 'G5')]
    s['seviye'] = reverb(mix(1.4, *parts), 0.1, 0.5)

    seq = [('E5', 0.0, 0.16), ('D#5', 0.18, 0.16), ('D5', 0.36, 0.16), ('C#5', 0.54, 0.6)]
    parts = []
    for i, (n, st, ln) in enumerate(seq):
        f = note(n) * (1 + (0.03 * np.sin(2 * np.pi * 7 * t_(ln)) if i == 3 else 0))
        if i == 3:
            f = f * glide(1, 0.85, ln, 2)
        sig = lowpass(osc(f, ln, 'square'), 2200) * np.clip(t_(ln) / 0.01, 0, 1) * np.clip((ln - t_(ln)) / 0.05, 0, 1)
        parts.append((sig, st, 0.7))
    s['bitti'] = mix(1.3, *parts)
    return s


PACKS = {'baloncuk': pack_baloncuk, 'ahsap': pack_ahsap, 'cizgi': pack_cizgi}
LOUDNESS = {'dokunma': 0.10, 'gonder': 0.14, 'yerlesti': 0.15, 'carpisma': 0.22, 'seviye': 0.17, 'bitti': 0.16}

if __name__ == '__main__':
    out = sys.argv[1]
    for pack, fn in PACKS.items():
        for event, sig in fn().items():
            write(os.path.join(out, pack, event + '.wav'), sig, LOUDNESS[event])
        print('wrote', pack)
