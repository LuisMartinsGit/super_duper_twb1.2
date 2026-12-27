#!/usr/bin/env python3
"""Synthesise the sounds of the Litharchs' wards: python tools/audio/gen_ward_sounds.py [Drum_1 ...]   (without a name: all of them)

Writes Assets/GameData/Audio/Wards/Ward_*.wav and their metas (the guid follows from the file name, so
GameSounds.asset keeps its references across a re-run). Built here from partials and shaped noise, with no
sample from any asset pack. docs/Design/Sound_Effects.md says when each plays. Needs numpy.

A ward pulses every two seconds for as long as it stands, so a pulse is a breath, not a bell: it swells in
instead of being struck, stays soft and low, and there are three of each, never the same twice running. What
happens once (a ward is raised, a bounty is paid) may ring. Each sect has a voice of its own, the matter its
sculpture stands for: water in a bowl, a warm chord that is drawn in, glass and a counting wheel, small gold,
stone and an iron clamp; and for Feraldis' four a skin struck softly three times, embers that breathe and
crackle, iron that groans as it rusts, and a breath drawn in with chains. And where the Cleansing Ward's wave pushes back the curse, that is a wall of light which
leans into crystal: a low swell, and the sheet grinds as it slides.
"""
import hashlib, os, sys, wave
import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "GameData", "Audio", "Wards")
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
note = lambda n: 440.0 * 2 ** ((n - 69) / 12)                     # by its MIDI number

def swell(t, up, hold, down):
    """In with a breath, out like something that rings."""
    return np.sin(np.clip(t / up, 0, 1) * np.pi / 2) ** 2 * np.exp(-np.maximum(t - up - hold, 0) / down)

def rung(freq, seconds, ratios, up=0.002, beat=0.0, seed=0):
    """Partials (ratio, loudness, seconds it takes to fade to a third), each doubled a little off when it is to beat."""
    t = T(seconds); out = np.zeros_like(t); R = np.random.default_rng(seed)
    for r, a, d in ratios:
        f = freq * r
        if f > 15000: continue
        p = R.uniform(0, 2 * np.pi); s = np.sin(2 * np.pi * f * t + p)
        if beat: s = 0.6 * s + 0.4 * np.sin(2 * np.pi * (f + beat * (1 + 0.4 * r)) * t + p)
        out += a * s * np.exp(-t / d)
    return out * np.clip(t / up, 0, 1) * np.clip((seconds - t) / 0.08, 0, 1)

BOWL = [(1.0, 1.0, 0.95), (2.71, 0.42, 0.55), (5.15, 0.16, 0.28), (8.2, 0.05, 0.14)]
GLASS = [(1.0, 1.0, 0.36), (2.32, 0.38, 0.22), (4.25, 0.20, 0.13), (6.63, 0.09, 0.08)]
COIN = [(1.0, 0.8, 0.16), (1.47, 0.7, 0.13), (2.09, 0.55, 0.10), (2.56, 0.45, 0.08), (3.87, 0.2, 0.05)]
IRON = [(1.0, 1.0, 0.10), (1.62, 0.8, 0.075), (2.41, 0.6, 0.06), (3.3, 0.4, 0.04), (4.7, 0.22, 0.03)]

def warm(freq, seconds, bright=0.33):
    """A soft held tone, three voices a hair apart."""
    t = T(seconds); return sum(sum(bright ** (n - 1) * np.sin(2 * np.pi * freq * k * n * t + 1.7 * n + 5 * k) for n in range(1, 6)) for k in (0.997, 1.0, 1.0035)) / 3

def air(seconds, centre, wide, seed=0):
    """Noise that has a pitch: centre and wide in Hz, numbers or functions of time."""
    N, H = 2048, 512; n = int(seconds * SR); R = np.random.default_rng(seed); x = R.standard_normal(n + 2 * N); w = np.hanning(N); out = np.zeros(n + 2 * N); f = np.fft.rfftfreq(N, 1 / SR)
    for i in range(0, n + N, H):
        t = (i - N / 2) / SR; c = centre(max(0, t)) if callable(centre) else centre; b = wide(max(0, t)) if callable(wide) else wide; out[i:i + N] += np.fft.irfft(np.fft.rfft(x[i:i + N] * w) * np.exp(-0.5 * ((f - c) / b) ** 2)) * w
    out = out[N:N + n]; return out / max(1e-9, np.sqrt(np.mean(out ** 2))) * 0.25

def drop(f0, f1, seconds=0.055):
    """A drop falls into water: a short tone that slides up."""
    t = T(seconds); return np.sin(2 * np.pi * np.cumsum(f0 + (f1 - f0) * (t / seconds) ** 1.6) / SR) * np.sin(np.pi * np.clip(t / seconds, 0, 1)) ** 1.5

def thud(f0, f1, seconds=0.30, body=0.25, seed=0):
    """Stone is set down."""
    t = T(seconds); s = np.sin(2 * np.pi * np.cumsum(f1 + (f0 - f1) * np.exp(-t / 0.035)) / SR) * np.exp(-t / (seconds * 0.30)); return s * np.clip(t / 0.003, 0, 1) + body * air(seconds, 420, 260, seed) * np.exp(-t / 0.045)

def room(x, seconds=0.9, share=0.22, dark=3600, seed=3):
    """A little hall round it."""
    t = T(seconds); R = np.random.default_rng(seed); h = R.standard_normal(len(t)) * np.exp(-t * 6.9 / seconds) * np.clip(t / 0.012, 0, 1); n = len(x) + len(h); f = np.fft.rfftfreq(n, 1 / SR); H = np.fft.rfft(h, n) * np.exp(-(f / dark) ** 2) * (1 - np.exp(-(f / 160) ** 2)); y = np.fft.irfft(np.fft.rfft(x, n) * H, n)
    y *= np.sqrt(np.mean(x ** 2)) / max(1e-9, np.sqrt(np.mean(y[:len(x)] ** 2))); return np.concatenate([x, np.zeros(len(h))]) * (1 - share * 0.4) + y * share

def mix(length, *parts):
    """parts: (seconds in, samples, how loud)"""
    out = np.zeros(int(length * SR))
    for at, s, g in parts: i = int(at * SR); n = min(len(s), len(out) - i); out[i:i + n] += s[:n] * g * np.clip((n - np.arange(n)) / min(0.06 * SR, n / 4), 0, 1)      # nothing stops with a click
    return out

def shaped(s, up, hold, down): return s * swell(T(len(s) / SR + 1)[:len(s)], up, hold, down)

# ── the pulses: v is which of the three ──
def cleanse(v):
    f = note((72, 74, 79)[v]); R = np.random.default_rng(20 + v)
    drops = [(0.16 + 0.13 * i + R.uniform(0, 0.05), drop(R.uniform(900, 1300), R.uniform(1700, 2400)), 0.10) for i in range(3)]
    return mix(1.35, (0, shaped(rung(f, 1.35, BOWL, 0.05, 1.3, v), 0.09, 0.02, 0.5), 0.55), (0, shaped(rung(f / 2, 1.35, BOWL[:2], 0.05, 0.8, v), 0.12, 0.05, 0.5), 0.35), (0, shaped(air(1.35, lambda t: 5200 + 2600 * min(1, t / 0.5), 1500, v), 0.22, 0.05, 0.28), 0.20), *drops)
def heal(v):
    c = ((57, 64, 69, 73), (59, 64, 68, 71), (57, 61, 66, 73))[v]; w = sum(warm(note(n), 1.45, 0.30) * g for n, g in zip(c, (0.9, 0.8, 0.7, 0.5)))
    return mix(1.45, (0, shaped(w, 0.17, 0.05, 0.36), 0.42), (0.02, thud(74, 52, 0.40, 0.0), 0.34), (0, shaped(air(1.45, lambda t: 1500 + 1900 * np.exp(-t / 0.3), 700, 40 + v), 0.10, 0.02, 0.24), 0.16), (0.14, rung(note(c[3] + 12), 1.2, GLASS[:2], 0.02, 1.0, v), 0.08))
def look(v):
    f = note((88, 90, 93)[v]); ping = rung(f, 0.9, GLASS, 0.004, 0.9, v)
    return mix(1.40, (0.09, ping, 0.40), (0.35, ping, 0.17), (0.61, ping, 0.075), (0.09, rung(f / 4, 1.2, BOWL[:2], 0.03, 0.7, v), 0.22), *[(0.018 * i * (1 + 0.12 * i), rung(2300 + 140 * (i % 2), 0.05, IRON[:3], 0.0008), 0.11) for i in range(5)], (0, shaped(air(1.4, lambda t: 2600 + 1500 * t, 420, 60 + v), 0.12, 0.05, 0.25), 0.09))
def bounty(v):
    n = ((88, 91, 95, 98), (86, 91, 93, 98), (88, 93, 95, 100))[v]; at = (0.0, 0.13, 0.225, 0.29)
    return mix(1.15, *[(0.03 + a, rung(note(q), 0.7, [(1.0, 1.0, 0.24), (2.0, 0.3, 0.14), (3.01, 0.14, 0.08), (5.4, 0.05, 0.04)], 0.006, 1.5, i), 0.20 + 0.05 * i) for i, (a, q) in enumerate(zip(at, n))], (0, shaped(warm(note(n[0] - 24), 1.15, 0.36), 0.14, 0.05, 0.30), 0.20), (0, shaped(air(1.15, 7200, 1700, 80 + v), 0.16, 0.04, 0.16), 0.08))
def repair(v):
    f = note((43, 41, 45)[v]); hum = warm(f, 1.35, 0.52) + 0.7 * warm(f * 1.5, 1.35, 0.42); clamp = rung((310, 286, 334)[v], 0.35, IRON, 0.001)
    return mix(1.35, (0, shaped(hum, 0.13, 0.08, 0.32), 0.42), (0.03, thud(96, 58, 0.36, 0.5, v), 0.50), (0.045, clamp, 0.22), (0.13, clamp * 0.6, 0.12), (0.05, shaped(air(1.2, lambda t: 900 - 380 * min(1, t), 300, 100 + v), 0.05, 0.02, 0.20), 0.13))
# ── Feraldis' four ──
def drum(v):
    f = (62, 58, 66)[v]; hit = lambda k: thud(f * 1.55 * k, f * k, 0.55, 0.10, 200 + v)
    return mix(1.35, (0.03, hit(1.0), 0.62), (0.23, hit(1.06), 0.36), (0.43, hit(0.97), 0.24), (0, shaped(warm(f, 1.35, 0.40), 0.10, 0.10, 0.32), 0.22), (0, shaped(air(1.2, 260, 150, 210 + v), 0.10, 0.10, 0.25), 0.16))
def ember(v):
    R = np.random.default_rng(230 + v); at = np.sort(R.uniform(0.06, 0.95, 13)); n = note((45, 43, 47)[v])
    snaps = [(a, air(0.030, R.uniform(1800, 5200), 1500, 240 + 20 * v + i) * np.exp(-T(0.030)[:int(0.030 * SR)] / 0.006), R.uniform(0.25, 0.75) * (1 - 0.6 * a)) for i, a in enumerate(at)]
    return mix(1.45, (0, shaped(air(1.45, lambda t: 380 + 620 * np.sin(np.pi * min(1, t / 0.9)), 300, 250 + v), 0.28, 0.05, 0.30), 0.80), (0, shaped(warm(n, 1.45, 0.36), 0.25, 0.05, 0.34), 0.20), *snaps)
def rust(v):
    R = np.random.default_rng(260 + v); f = note((40, 38, 42)[v]); t = T(1.4); bend = f * (1.05 - 0.09 * np.clip(t / 0.9, 0, 1) + 0.006 * np.sin(2 * np.pi * 5.3 * t)); ph = 2 * np.pi * np.cumsum(bend) / SR
    groan = sum(a * np.sin(ph * k + 1.3 * k) for k, a in ((1.0, 0.8), (1.51, 0.45), (2.76, 0.34), (4.07, 0.16), (5.4, 0.07))); at = np.cumsum(R.uniform(0.022, 0.055, 18)) + 0.05
    return mix(1.40, (0, shaped(groan, 0.22, 0.10, 0.28), 0.34), *[(a, shaped(air(0.06, R.uniform(700, 1900), 420, 270 + 30 * v + i), 0.004, 0.001, 0.012), R.uniform(0.35, 0.80) * np.exp(-a / 0.5)) for i, a in enumerate(at)], (0, shaped(air(1.3, 2400, 800, 265 + v), 0.25, 0.05, 0.25), 0.12))
def grudge(v):
    R = np.random.default_rng(280 + v); n = (45, 44, 47)[v]; w = warm(note(n), 1.3, 0.42) + 0.75 * warm(note(n + 3), 1.3, 0.36) + 0.4 * warm(note(n + 13), 1.3, 0.25)      # drawn in, and held back at once
    return mix(1.25, (0, w * np.clip(T(1.3) / 0.55, 0, 1) ** 2.2 * np.exp(-np.maximum(T(1.3) - 0.55, 0) / 0.11), 0.34), (0, air(1.25, lambda t: 500 + 2200 * min(1, t / 0.55) ** 2, 420, 285 + v) * np.clip(T(1.25) / 0.55, 0, 1) ** 2 * np.exp(-np.maximum(T(1.25) - 0.55, 0) / 0.08), 0.34), *[(a, rung(R.uniform(900, 1500), 0.20, IRON, 0.001, 0, 290 + 10 * v + i), 0.085) for i, a in enumerate((0.20, 0.31, 0.47, 0.58))], (0.56, thud(84, 50, 0.35, 0.2, 288 + v), 0.30))
def answers():
    R = np.random.default_rng(31); return mix(1.4, (0.0, thud(170, 52, 0.45, 0.9, 31), 0.70), (0.0, rung(420, 0.5, IRON, 0.0005, 0, 32), 0.45), *[(0.02 + 0.035 * i, rung(R.uniform(1700, 3600), 0.5, GLASS, 0.0008, 1.2, 33 + i), 0.13) for i in range(8)], (0.03, shaped(warm(note(45), 1.2, 0.5) + 0.8 * warm(note(48), 1.2, 0.45), 0.02, 0.08, 0.30), 0.28))
# ── the curse is pushed back: the wall of light swells up and leans into the crystal, which slides, crowds and grinds, and rings a little where it is pressed ──
def pushes(v):
    R = np.random.default_rng(300 + v); low = (1.0, 0.94, 1.06)[v]; f = note((38, 36, 40)[v]); at, a = [], 0.05
    while a < 0.80: at.append(a); a += R.uniform(0.018, 0.040) * (1 + 0.9 * a)                                # it sticks and slips, and ever slower
    grind = [(a, shaped(air(0.07, low * R.uniform(900, 2300), 620, 1000 * v + i), 0.004, 0.002, 0.013), R.uniform(0.70, 1.60) * np.sin(np.pi * min(1, a / 0.16) / 2) * np.exp(-max(0, a - 0.30) / 0.30)) for i, a in enumerate(at)]
    rings = [(a, rung(low * R.uniform(1500, 2900), 0.5, GLASS, 0.002, 0.8, 40 * v + i), R.uniform(0.045, 0.080)) for i, a in enumerate(np.sort(R.uniform(0.08, 0.62, 5)))]
    swell_ = warm(f, 1.30, 0.50) + 0.55 * warm(f * 1.5, 1.30, 0.42) + 0.30 * warm(f * 2, 1.30, 0.40)
    return mix(1.30, (0, shaped(swell_, 0.10, 0.20, 0.28), 0.34), (0.01, thud(low * 105, low * 48, 0.50, 0.0), 0.20), (0, shaped(air(1.25, lambda t: low * (420 + 900 * np.sin(np.pi * min(1, t / 0.55))), 340, 320 + v), 0.12, 0.18, 0.24), 0.95), *grind, *rings, (0.03, shaped(rung(note((67, 69, 64)[v]), 1.2, BOWL[:2], 0.05, 1.2, v), 0.10, 0.04, 0.35), 0.13))
# ── a ward is raised: the slab and the plinth are set down, the crystal grows, and then the sect's own voice, once at full ──
def raised(voice, steps, matter, low=58):
    k = len(steps); at = 0.50 + 1.10 * (np.arange(k) / k) ** 0.72; x = [(0.00, thud(118, low, 0.5, 0.7, 1), 0.85), (0.24, thud(132, low + 8, 0.4, 0.6, 2), 0.55), (0.42, thud(150, low + 16, 0.3, 0.5, 3), 0.40)]
    x += [(a, rung(note(n), 0.6, matter, 0.003, 1.0, i), 0.10 + 0.10 * i / k) for i, (a, n) in enumerate(zip(at, steps))]
    return mix(3.3, *x, (0.45, shaped(air(1.7, lambda t: 900 + 3600 * (t / 1.3) ** 1.5, 700, 9), 1.15, 0.02, 0.14), 0.22), (1.66, voice, 1.0))
def paid():
    R = np.random.default_rng(7); coins = [(0.02 + 0.52 * (i / 11) ** 0.8, rung(R.uniform(2900, 4300), 0.35, COIN, 0.0006, 0, i), R.uniform(0.10, 0.20)) for i in range(11)]
    return mix(1.5, *coins, *[(0.34 + 0.085 * i, rung(note(n), 0.8, [(1.0, 1.0, 0.30), (2.0, 0.35, 0.16), (3.01, 0.15, 0.09)], 0.004, 1.4, i), 0.26) for i, n in enumerate((83, 88, 91, 95))], (0.30, shaped(warm(note(64), 1.1, 0.35), 0.06, 0.05, 0.28), 0.22))

UP = lambda root, scale, n: [root + 12 * (i // len(scale)) + scale[i % len(scale)] for i in range(n)]
CLIPS = {}
for v in range(3): CLIPS.update({f"Cleanse_{v+1}": (cleanse(v), 0.20, 0.30), f"Heal_{v+1}": (heal(v), 0.18, 0.30), f"Look_{v+1}": (look(v), 0.24, 0.30), f"Bounty_{v+1}": (bounty(v), 0.22, 0.30), f"Repair_{v+1}": (repair(v), 0.14, 0.32)})
for v in range(3): CLIPS[f"Push_{v+1}"] = (pushes(v), 0.22, 0.34)
for v in range(3): CLIPS.update({f"Drum_{v+1}": (drum(v), 0.16, 0.34), f"Ember_{v+1}": (ember(v), 0.14, 0.28), f"Rust_{v+1}": (rust(v), 0.20, 0.28), f"Grudge_{v+1}": (grudge(v), 0.22, 0.30)})
CLIPS.update(Drum_Raised=(raised(drum(0) * 1.5, UP(41, (0, 7, 12), 7), IRON, 48), 0.18, 0.66), Ember_Raised=(raised(ember(0) * 1.4, UP(64, (0, 3, 7, 10), 10), GLASS), 0.20, 0.62), Rust_Raised=(raised(rust(0) * 1.4, UP(45, (0, 6, 13), 7), IRON, 50), 0.20, 0.64), Grudge_Raised=(raised(grudge(0) * 1.5, UP(57, (0, 3, 8), 8), BOWL, 52), 0.24, 0.62), Answers=(answers(), 0.22, 0.52))
CLIPS.update(Cleanse_Raised=(raised(cleanse(0) * 1.2, UP(72, (0, 2, 7, 9), 9), BOWL), 0.24, 0.62), Heal_Raised=(raised(heal(0) * 1.2, UP(69, (0, 4, 7, 11), 9), GLASS), 0.24, 0.62), Look_Raised=(raised(look(0) * 1.3, UP(76, (0, 2, 4, 7, 9), 12), GLASS), 0.24, 0.62),
    Bounty_Raised=(raised(bounty(0) * 1.3 + 0, UP(76, (0, 3, 7, 10), 12), COIN), 0.24, 0.62), Repair_Raised=(raised(repair(0) * 1.4, UP(43, (0, 7, 12), 6), IRON, 50), 0.18, 0.66), Paid=(paid(), 0.22, 0.50))

def main():
    os.makedirs(OUT, exist_ok=True)
    only = sys.argv[1:]
    for name, (x, hall, peak) in CLIPS.items():
        if only and name not in only: continue
        y = room(x, 0.7 if "_R" not in name else 1.1, hall); end = np.flatnonzero(np.abs(y) > 0.0012 * np.abs(y).max())[-1] + 1; y = y[:end]; y *= np.clip((end - np.arange(end)) / (0.06 * SR), 0, 1); y = np.tanh(y / np.abs(y).max() * 1.15) / np.tanh(1.15) * peak
        path = os.path.join(OUT, "Ward_%s.wav" % name)
        with wave.open(path, "wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((y * 32767).astype("<i2").tobytes())
        guid = hashlib.md5(("WardSounds/" + name).encode()).hexdigest(); open(path + ".meta", "w", encoding="utf8", newline="\n").write(META % guid)
        print("%-15s %.2f s  peak %.2f  rms %.3f  guid %s" % (name, len(y) / SR, np.abs(y).max(), float(np.sqrt(np.mean(y ** 2))), guid))

if __name__ == "__main__":
    main()
