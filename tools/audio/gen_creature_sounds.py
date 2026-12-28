#!/usr/bin/env python3
"""Synthesise the sounds of the curse's creatures: python tools/audio/gen_creature_sounds.py [Dart_1 ...]   (without a name: all)

Writes Assets/GameData/Audio/Creatures/Creature_*.wav and their metas (the guid follows from the file name, so
GameSounds.asset keeps its references across a re-run). Built here from partials and shaped noise, with no
sample from any asset pack. docs/Design/Sound_Effects.md says when each plays. Needs numpy.

They are crystal and have no throat: nothing here is a cry. What is small is glass that is cut and glass that
breaks; what is large has a low stroke under it that one feels more than hears. The light comes before the
blow, and so does the sound: what gathers rises, and what is let go falls.
"""
import hashlib, os, sys, wave
import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.environ.get("CREATURE_SOUNDS") or os.path.join(ROOT, "Assets", "GameData", "Audio", "Creatures")
SR = 44100
META = """fileFormatVersion: 2
guid: %s
AudioImporter:
  externalObjects: {}
  serializedVersion: 6
  defaultSettings:
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: 0.7
    conversionMode: 0
  platformSettingOverrides: {}
  forceToMono: 1
  normalize: 0
  preloadAudioData: 1
  loadInBackground: 0
  ambisonic: 0
  3D: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""

T = lambda s: np.arange(int(s * SR)) / SR
note = lambda n: 440.0 * 2 ** ((n - 69) / 12)

def swell(t, up, hold, down): return np.sin(np.clip(t / up, 0, 1) * np.pi / 2) ** 2 * np.exp(-np.maximum(t - up - hold, 0) / down)
def shaped(s, up, hold, down): return s * swell(np.arange(len(s)) / SR, up, hold, down)

def rung(freq, seconds, ratios, up=0.0008, beat=0.0, seed=0):
    """Partials (ratio, loudness, seconds until a third is left)."""
    t = T(seconds); out = np.zeros_like(t); R = np.random.default_rng(seed)
    for r, a, d in ratios:
        f = freq * r
        if f > 15000: continue
        p = R.uniform(0, 2 * np.pi); s = np.sin(2 * np.pi * f * t + p)
        if beat: s = 0.6 * s + 0.4 * np.sin(2 * np.pi * (f + beat * (1 + 0.4 * r)) * t + p)
        out += a * s * np.exp(-t / d)
    return out * np.clip(t / up, 0, 1) * np.clip((seconds - t) / 0.05, 0, 1)

GLASS = [(1.0, 1.0, 0.30), (2.32, 0.45, 0.18), (4.25, 0.26, 0.10), (6.63, 0.12, 0.06)]
SHARD = [(1.0, 1.0, 0.07), (1.83, 0.7, 0.05), (3.11, 0.45, 0.035), (4.9, 0.25, 0.02)]
STONE = [(1.0, 1.0, 0.09), (1.59, 0.8, 0.07), (2.31, 0.6, 0.05), (3.4, 0.35, 0.035)]

def warm(freq, seconds, bright=0.33):
    t = T(seconds); return sum(sum(bright ** (n - 1) * np.sin(2 * np.pi * freq * k * n * t + 1.7 * n + 5 * k) for n in range(1, 6)) for k in (0.997, 1.0, 1.0035)) / 3

def slide(f0, f1, seconds, bend=0.5, over=(1.0, 0.35, 0.12)):
    """A tone that goes from one pitch to another, most of the way at once."""
    t = T(seconds); ph = 2 * np.pi * np.cumsum(f0 * (f1 / f0) ** ((t / seconds) ** bend)) / SR
    return sum(a * np.sin(ph * (k + 1)) for k, a in enumerate(over))

def air(seconds, centre, wide, seed=0):
    """Noise that has a pitch: centre and wide in Hz, numbers or functions of time."""
    N, H = 1024, 256; n = int(seconds * SR); R = np.random.default_rng(seed); x = R.standard_normal(n + 2 * N); w = np.hanning(N); out = np.zeros(n + 2 * N); f = np.fft.rfftfreq(N, 1 / SR)
    for i in range(0, n + N, H):
        t = (i - N / 2) / SR; c = centre(max(0, t)) if callable(centre) else centre; b = wide(max(0, t)) if callable(wide) else wide; out[i:i + N] += np.fft.irfft(np.fft.rfft(x[i:i + N] * w) * np.exp(-0.5 * ((f - c) / b) ** 2)) * w
    out = out[N:N + n]; return out / max(1e-9, np.sqrt(np.mean(out ** 2))) * 0.25

def thud(f0, f1, seconds=0.30, body=0.25, seed=0, fall=0.30):
    t = T(seconds); s = np.sin(2 * np.pi * np.cumsum(f1 + (f0 - f1) * np.exp(-t / 0.035)) / SR) * np.exp(-t / (seconds * fall)); return s * np.clip(t / 0.002, 0, 1) + body * air(seconds, 420, 260, seed) * np.exp(-t / 0.045)

def stroke(f0, f1, seconds, body, seed, fall=0.30):
    """A thud one hears on small speakers too: its octaves are in it."""
    out = thud(f0, f1, seconds, body, seed, fall)
    for k, a, s in ((2.0, 0.55, 0.8), (3.02, 0.30, 0.55)):
        o = thud(k * f0, k * f1, seconds * s, 0.0, seed, fall); out[:len(o)] += a * o
    return out

def crack(f, seed=0, long=0.012):
    """Crystal gives: the edge of the noise is what one hears, and after it the piece rings a moment."""
    n = air(0.12, f, f * 0.65, seed); t = T(0.12); return n * np.exp(-t / long) * 2.2 + 0.30 * rung(f * 0.9, 0.12, SHARD, 0.0004, 0, seed)

def room(x, seconds=0.9, share=0.22, dark=3600, seed=3):
    t = T(seconds); R = np.random.default_rng(seed); h = R.standard_normal(len(t)) * np.exp(-t * 6.9 / seconds) * np.clip(t / 0.012, 0, 1); n = len(x) + len(h); f = np.fft.rfftfreq(n, 1 / SR); H = np.fft.rfft(h, n) * np.exp(-(f / dark) ** 2) * (1 - np.exp(-(f / 160) ** 2)); y = np.fft.irfft(np.fft.rfft(x, n) * H, n)
    y *= np.sqrt(np.mean(x ** 2)) / max(1e-9, np.sqrt(np.mean(y[:len(x)] ** 2))); return np.concatenate([x, np.zeros(len(h))]) * (1 - share * 0.4) + y * share

def mix(length, *parts):
    """parts: (seconds in, samples, how loud)"""
    out = np.zeros(int(length * SR))
    for at, s, g in parts:
        i = int(at * SR); n = min(len(s), len(out) - i)
        if n > 0: out[i:i + n] += s[:n] * g * np.clip((n - np.arange(n)) / min(0.04 * SR, n / 4), 0, 1)
    return out

def pieces(many, first, over, lo, hi, loud, seed, matter=GLASS):
    """Splinters that fall: many at first, then fewer, the last ones the smallest."""
    R = np.random.default_rng(seed); at = np.sort(first + over * R.power(0.45, many))
    return [(a, rung(R.uniform(lo, hi) * (1 + 0.4 * (a - first) / over), 0.30, [(r, g, d * R.uniform(0.25, 0.7)) for r, g, d in matter], 0.0005, 0, seed * 50 + i), loud * R.uniform(0.35, 1.0) * np.exp(-(a - first) / (over * 0.8))) for i, a in enumerate(at)]

# ── it breaks out of the ground: the ground gives first, crystal shoots up, and the last of it rings ──
def rises(v):
    R = np.random.default_rng(10 + v); at = np.cumsum(R.uniform(0.030, 0.075, 15)); k = (1.0, 0.92, 1.1)[v]
    cr = [(0.03 + a, crack(k * (700 + 2600 * (i / 14) ** 1.3), 20 * v + i, 0.010 + 0.006 * R.random()), 0.55 + 0.5 * R.random()) for i, a in enumerate(at)]
    up = [(0.12 + 0.07 * i, rung(k * note((57, 64, 69, 76, 81)[i]), 0.5, GLASS, 0.004, 1.4, 60 + i), 0.11) for i in range(5)]
    return mix(1.45, (0, thud(95 * k, 38, 0.75, 0.4, v), 0.75), (0, shaped(air(1.1, lambda t: 130 + 240 * t, 90, 30 + v), 0.05, 0.25, 0.22), 1.1), *cr, *up)

# ── two scythes, one after the other ──
def slash(v):
    k = (1.0, 0.9, 1.12)[v]
    cut = lambda s, f: mix(0.30, (0, shaped(air(0.20, lambda t: f * (1 + 9 * t), f * 0.35, s), 0.028, 0.006, 0.030), 1.0), (0.045, rung(f * 0.83, 0.22, SHARD, 0.0006, 0, s), 0.17), (0.045, rung(f * 0.41, 0.25, SHARD[:3], 0.001, 0, s + 1), 0.09))
    return mix(0.60, (0.0, cut(40 + v, 2600 * k), 1.0), (0.18, cut(50 + v, 3100 * k), 0.85))

# ── it falls to pieces ──
def shatters(v):
    k = (1.0, 0.88, 1.14)[v]
    return mix(1.30, (0, crack(3400 * k, 70 + v, 0.030), 1.1), (0.012, crack(1500 * k, 73 + v, 0.040), 0.9), (0, thud(210 * k, 80, 0.25, 0.6, v), 0.55), *pieces(24, 0.015, 0.75, 1500 * k, 5200 * k, 0.30, 80 + v))

# ── a dart leaves the lance: a string of glass let go ──
def dart(v):
    k = (1.0, 0.93, 1.08)[v]
    return mix(0.60, (0, slide(2900 * k, 620 * k, 0.16, 0.45) * np.exp(-T(0.16) / 0.045), 0.42), (0, crack(5200 * k, 90 + v, 0.008), 0.55), (0.004, shaped(air(0.35, lambda t: 4200 - 6000 * min(t, 0.35), 900, 93 + v), 0.008, 0.01, 0.07), 0.45), (0.01, rung(1180 * k, 0.5, GLASS, 0.002, 2.0, v), 0.16))

# ── the point over a group lets go of all of it ──
def point(v):
    k = (1.0, 0.94)[v]
    return mix(1.40, (0, stroke(190 * k, 56, 0.70, 0.8, v), 0.70), (0, crack(2400 * k, 100 + v, 0.035), 1.0), (0, slide(2200 * k, 180 * k, 0.45, 0.40) * np.exp(-T(0.45) / 0.12), 0.40), (0.01, shaped(air(0.9, lambda t: 5200 * np.exp(-t / 0.22) + 500, 1100, 103 + v), 0.006, 0.03, 0.16), 0.75), *[(0.02, rung(k * note(n), 1.1, GLASS, 0.003, 1.6, n), 0.13) for n in (69, 76, 81, 88)], *pieces(7, 0.10, 0.5, 2200, 4800, 0.12, 110 + v))

# ── and it leaps on: a short fork of light, never two alike ──
def leap(v):
    R = np.random.default_rng(120 + v); t = T(0.24); gate = np.zeros_like(t); a = 0.0
    while a < 0.13: i = int(a * SR); n = int(R.uniform(0.002, 0.006) * SR); gate[i:i + n] = R.uniform(0.5, 1.0); a += R.uniform(0.005, 0.016)
    gate = np.convolve(gate, np.hanning(60) / 30, "same"); k = (1.0, 1.18, 0.86, 1.32)[v]
    return mix(0.42, (0, air(0.24, 3800 * k, 1900, 124 + v) * gate * np.exp(-t / 0.075), 1.5), (0, crack(4600 * k, 128 + v, 0.006), 0.8), (0.004, rung(1650 * k, 0.35, GLASS, 0.001, 0, v), 0.14))

# ── the Godsplinter gathers its light (a second and a half), and the ball leaves ──
def gathers():
    t = T(1.55); up = np.clip(t / 1.5, 0, 1); ph = 2 * np.pi * np.cumsum(note(38) * 2 ** (up ** 1.6 * 1.5)) / SR; low = sum(a * np.sin(ph * n) for n, a in ((1, 1.0), (2, 0.6), (3, 0.4), (4.02, 0.25), (6.01, 0.12)))
    sh = [(0.12 + 1.25 * (i / 20) ** 0.75, rung(note(74 + (0, 3, 7, 10, 14)[i % 5] + 2 * (i // 5)), 0.30, GLASS, 0.004, 2.0, i), 0.05 + 0.07 * i / 20) for i in range(21)]
    return mix(1.62, (0, low * up ** 1.8 * np.clip((1.55 - t) / 0.05, 0, 1), 0.30), (0, air(1.55, lambda t: 300 + 2600 * min(1, t / 1.5) ** 2, 420, 130) * up ** 2 * np.clip((1.55 - t) / 0.05, 0, 1), 0.75), *sh)
def great():
    return mix(1.50, (0, stroke(150, 50, 0.95, 0.9, 131), 0.75), (0, shaped(air(1.2, lambda t: 900 * np.exp(-t / 0.18) + 120, 300, 132), 0.012, 0.05, 0.22), 1.1), (0, slide(900, 90, 0.7, 0.5) * np.exp(-T(0.7) / 0.18), 0.35), (0.0, crack(1900, 133, 0.03), 0.6), *[(0.02, rung(note(n), 1.2, GLASS, 0.004, 1.5, n), 0.10) for n in (57, 64, 69, 76)])
def great_lands():
    R = np.random.default_rng(140); cr = [(0.05 + 0.34 * (i / 17) ** 1.1, crack(R.uniform(800, 3200), 141 + i, 0.016), R.uniform(0.4, 0.8)) for i in range(18)]
    return mix(2.40, (0, stroke(130, 43, 1.50, 1.0, 140, 0.32), 0.85), (0, shaped(air(1.8, lambda t: 420 * np.exp(-t / 0.20) + 70, lambda t: 260 * np.exp(-t / 0.3) + 50, 159), 0.006, 0.08, 0.38), 1.5), (0, crack(1300, 160, 0.05), 0.9), *cr, *pieces(26, 0.25, 1.3, 1300, 4600, 0.22, 161))

# ── the ram: the horn goes in, then the whole weight comes down ──
def horn():
    return mix(0.95, (0, stroke(260, 78, 0.45, 1.0, 170), 0.7), (0, crack(1700, 171, 0.030), 1.0), (0, rung(330, 0.6, STONE, 0.0006, 0, 172), 0.55), (0.01, rung(note(76), 0.7, GLASS, 0.001, 1.2, 173), 0.16), *pieces(9, 0.05, 0.45, 700, 2200, 0.24, 174, STONE))
def weight():
    return mix(1.70, (0, stroke(110, 46, 1.05, 1.0, 180, 0.30), 0.85), (0, shaped(air(1.2, lambda t: 300 * np.exp(-t / 0.2) + 80, 160, 181), 0.005, 0.05, 0.26), 1.3), (0, rung(170, 0.7, STONE, 0.0008, 0, 182), 0.5), (0.03, crack(1100, 183, 0.04), 0.7), *pieces(18, 0.08, 0.9, 520, 2600, 0.22, 184, STONE), *pieces(8, 0.15, 0.8, 1800, 4200, 0.10, 185))

# ── its one flight: the cases spring open and the wings take hold (it goes 1.1 s after that) ... ──
def buzz(f0, f1, seconds, bend=1.4, seed=0):
    """Wings: a beat that gets faster, and the air it chops."""
    t = T(seconds); u = (t / seconds) ** bend; ph = 2 * np.pi * np.cumsum(f0 + (f1 - f0) * u) / SR
    beat = 0.5 + 0.5 * np.sin(ph); tone = sum(a * np.sin(ph * n + 0.7 * n) for n, a in ((1, 1.0), (2, 0.8), (3, 0.5), (4, 0.34), (5, 0.22), (7, 0.12)))
    return 0.5 * tone + 1.7 * air(seconds, lambda x: 700 + 1500 * x / seconds, 800, seed) * beat ** 2
def wings():
    t = T(1.16); up = np.clip((t - 0.22) / 0.80, 0, 1)
    open_ = [(0.10 + 0.05 * i, crack(1500 + 650 * i, 200 + i, 0.018), 0.75 - 0.07 * i) for i in range(4)] + [(0.13 + 0.06 * i, rung(note((69, 76, 81, 88)[i]), 0.55, GLASS, 0.004, 1.6, 210 + i), 0.13) for i in range(4)]
    return mix(1.20, (0.02, shaped(air(0.30, lambda x: 500 + 5200 * x, 500, 201), 0.10, 0.02, 0.06), 0.9), *open_, (0, buzz(38, 96, 1.16, 1.4, 202) * up ** 1.3 * np.clip((1.16 - t) / 0.05, 0, 1), 0.60))
# ── ... it goes over the ground faster than anything else ... ──
def flies():
    t = T(0.95); hill = np.exp(-((t - 0.22) / 0.20) ** 2)
    return mix(1.10, (0, stroke(140, 52, 0.55, 0.9, 220), 0.55), (0, air(0.95, lambda x: 500 + 2400 * np.exp(-((x - 0.20) / 0.16) ** 2), lambda x: 380 + 700 * np.exp(-((x - 0.20) / 0.16) ** 2), 221) * (0.15 + hill) * np.clip(t / 0.03, 0, 1) * np.exp(-np.maximum(t - 0.45, 0) / 0.16), 2.1),
               (0, buzz(104, 66, 0.95, 0.8, 222) * np.clip(t / 0.02, 0, 1) * np.exp(-np.maximum(t - 0.35, 0) / 0.14), 0.38), (0, slide(1500, 300, 0.6, 0.6) * np.exp(-T(0.6) / 0.16), 0.10))
# ── ... and all of it goes into the wall: the wall gives, it breaks, and the pieces come down for a long time ──
def smash():
    R = np.random.default_rng(230); cr = [(0.012 + 0.42 * (i / 21) ** 1.5, crack(R.uniform(700, 3600), 231 + i, 0.022), R.uniform(0.45, 0.95) * (1 - 0.5 * i / 21)) for i in range(22)]
    return mix(3.00, (0, stroke(150, 36, 1.90, 1.0, 230, 0.30), 0.95), (0.05, stroke(84, 33, 1.50, 0.6, 253, 0.30), 0.55), (0, shaped(air(2.4, lambda x: 520 * np.exp(-x / 0.22) + 75, lambda x: 330 * np.exp(-x / 0.3) + 55, 254), 0.004, 0.10, 0.45), 1.8),
               (0, rung(150, 0.9, STONE, 0.0006, 0, 255), 0.75), (0.02, rung(236, 0.8, STONE, 0.0006, 0, 256), 0.5), (0, crack(1200, 257, 0.06), 1.3), *cr, *pieces(46, 0.06, 1.9, 1100, 5400, 0.30, 258), *pieces(14, 0.20, 1.6, 240, 700, 0.30, 259, STONE))

CLIPS = {}
for v in range(3): CLIPS.update({f"Rises_{v+1}": (lambda v=v: rises(v), 0.18, 0.50), f"Slash_{v+1}": (lambda v=v: slash(v), 0.10, 0.34), f"Shatters_{v+1}": (lambda v=v: shatters(v), 0.18, 0.46), f"Dart_{v+1}": (lambda v=v: dart(v), 0.16, 0.36)})
for v in range(2): CLIPS[f"Point_{v+1}"] = (lambda v=v: point(v), 0.24, 0.62)
for v in range(4): CLIPS[f"Leap_{v+1}"] = (lambda v=v: leap(v), 0.14, 0.34)
CLIPS.update(Gathers=(gathers, 0.20, 0.44), Great=(great, 0.22, 0.62), Great_Lands=(great_lands, 0.24, 0.80), Horn=(horn, 0.18, 0.62), Weight=(weight, 0.22, 0.76), Wings=(wings, 0.16, 0.56), Flies=(flies, 0.18, 0.62), Smash=(smash, 0.26, 0.92))

def main():
    os.makedirs(OUT, exist_ok=True)
    only = sys.argv[1:]
    for name, (make, hall, peak) in CLIPS.items():
        if only and name not in only: continue
        x = make(); y = room(x, 0.8, hall); end = np.flatnonzero(np.abs(y) > 0.0012 * np.abs(y).max())[-1] + 1; y = y[:end]; y *= np.clip((end - np.arange(end)) / (0.05 * SR), 0, 1); y = np.tanh(y / np.abs(y).max() * 1.25) / np.tanh(1.25) * peak
        path = os.path.join(OUT, "Creature_%s.wav" % name)
        with wave.open(path, "wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((y * 32767).astype("<i2").tobytes())
        guid = hashlib.md5(("CreatureSounds/" + name).encode()).hexdigest(); open(path + ".meta", "w", encoding="utf8", newline="\n").write(META % guid)
        s = np.abs(np.fft.rfft(y)) ** 2; f = np.fft.rfftfreq(len(y), 1 / SR)
        print("%-12s %.2f s  peak %.2f  rms %.3f  below 200 Hz %2.0f %%  middle %4.0f Hz  guid %s" % (name, len(y) / SR, np.abs(y).max(), float(np.sqrt(np.mean(y ** 2))), 100 * s[f < 200].sum() / s.sum(), f[np.searchsorted(np.cumsum(s), s.sum() / 2)], guid))

if __name__ == "__main__":
    main()
