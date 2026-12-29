"""The water's waves, as a film that runs in a loop (docs/Design/Sky_And_Weather.md § 6).

    python tools/sky/waves.py <folder of the pictures> [--preview <png>]

Writes "Water Waves.png": COLUMNS x ROWS pictures, left to right and top to bottom, of one square of
water that repeats on every side:
    R, G  slope of the surface to the east and to the north (0.5 = level)
    B     height (0.5 = mean)
    A     caustics: how much light the waves gather on the bed under them (see decode())
Deep-water waves: long ones run faster than short ones, so the surface never looks like a picture being
pushed along. Each wave's speed is rounded so that all of them are back where they began after LOOP.
"""
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

N = 256             # pixels of a side
FRAMES, COLUMNS, ROWS = 32, 8, 4
TILE = 12.0         # metres of a side, as the waves are timed
LOOP = 4.0          # seconds
SLOPE = 0.62        # slope that is written as 1
WIND = 0.0          # heading of the wind in the picture: along +x
SEED = 7
FINEST = 24.0        # waves across a side: finer ones die away
GATHER = 8.5         # and only waves coarser than this gather light, or the web on the bed is grit


def waves():
    """Height, slopes, one (FRAMES, N, N) each. Row 0 of a picture is its south edge here."""
    rng = np.random.default_rng(SEED)
    f = np.fft.fftfreq(N, 1.0 / N)
    kx, kz = np.meshgrid(f, f)
    k = np.hypot(kx, kz) * 2 * np.pi / TILE
    idx = np.hypot(kx, kz)
    with np.errstate(divide="ignore", invalid="ignore"):
        # Two seas: the wind's own, and a ripple that has lost its direction.
        towards = np.where(idx > 0, (kx * np.cos(WIND) + kz * np.sin(WIND)) / np.maximum(idx, 1e-9), 0.0)
        spectrum = np.where(idx > 0, np.exp(-(3.1 / np.maximum(idx, 1e-9)) ** 2) * idx ** -3.35, 0.0)
    spread = 0.22 + 0.78 * np.clip(towards, 0, 1) ** 1.5
    amplitude = np.sqrt(spectrum) * np.sqrt(spread) * np.exp(-(idx / FINEST) ** 2)
    phase = rng.normal(size=(N, N)) + 1j * rng.normal(size=(N, N))
    h0 = phase * amplitude
    omega = np.sqrt(9.81 * k + 7.3e-5 * k ** 3)
    step = 2 * np.pi / LOOP
    omega = np.round(omega / step) * step
    heights, east, north, soft_east, soft_north = [], [], [], [], []
    soft = np.exp(-(idx / GATHER) ** 2)
    for i in range(FRAMES):
        t = LOOP * i / FRAMES
        spectrum_t = h0 * np.exp(-1j * omega * t)
        heights.append(np.real(np.fft.ifft2(spectrum_t)))
        east.append(np.real(np.fft.ifft2(1j * kx * 2 * np.pi / TILE * spectrum_t)))
        north.append(np.real(np.fft.ifft2(1j * kz * 2 * np.pi / TILE * spectrum_t)))
        soft_east.append(np.real(np.fft.ifft2(1j * kx * soft * spectrum_t)))
        soft_north.append(np.real(np.fft.ifft2(1j * kz * soft * spectrum_t)))
    h, e, n = np.array(heights), np.array(east), np.array(north)
    scale = 0.145 / np.std(np.hypot(e, n))
    e2, n2 = np.array(soft_east), np.array(soft_north)
    even = 1.0 / np.sqrt(np.mean(e2 ** 2 + n2 ** 2))
    return h * scale, e * scale, n * scale, e2 * even, n2 * even


def caustics(east, north, deep=0.026, supersample=4):
    """Light through the surface on to a level bed, counted. deep: how far a ray strays on the way, in sides."""
    out = []
    big = N * supersample
    g = (np.arange(big) + 0.5) / supersample
    x, z = np.meshgrid(g, g)
    for e, n in zip(east, north):
        e2 = ndimage.map_coordinates(e, [z - 0.5, x - 0.5], order=1, mode="grid-wrap")
        n2 = ndimage.map_coordinates(n, [z - 0.5, x - 0.5], order=1, mode="grid-wrap")
        lean = deep * N
        px, pz = (x - lean * e2) % N, (z - lean * n2) % N
        i, j = np.floor(px).astype(int), np.floor(pz).astype(int)
        fx, fz = px - i, pz - j
        light = np.zeros(N * N)
        for dj, wz in ((0, 1 - fz), (1, fz)):
            for di, wx in ((0, 1 - fx), (1, fx)):
                light += np.bincount((((j + dj) % N) * N + (i + di) % N).ravel(), (wx * wz).ravel(), N * N)
        light = light.reshape(N, N) / supersample ** 2
        out.append(ndimage.gaussian_filter(light, 0.7, mode="wrap"))
    return np.array(out)


def main():
    h, e, n, e2, n2 = waves()
    c = caustics(e2, n2, float(sys.argv[sys.argv.index("--deep") + 1]) if "--deep" in sys.argv else 0.026)
    print("slope: spread %.3f, 99.9th %.3f; height spread %.3f m; caustics 1st %.2f, 99th %.2f" % (
        np.std(np.hypot(e, n)), np.percentile(np.abs(e), 99.9), np.std(h), np.percentile(c, 1), np.percentile(c, 99)))
    lift = h / (np.percentile(np.abs(h), 99.95) * 2) + 0.5
    channels = [e / SLOPE * 0.5 + 0.5, n / SLOPE * 0.5 + 0.5, lift, np.sqrt(np.clip(c, 0, 6) / 6)]
    sheet = np.zeros((ROWS * N, COLUMNS * N, 4), np.uint8)
    for i in range(FRAMES):
        r, q = divmod(i, COLUMNS)
        picture = np.stack([ch[i] for ch in channels], -1)[::-1]          # north up
        sheet[r * N:(r + 1) * N, q * N:(q + 1) * N] = np.clip(picture * 255 + 0.5, 0, 255).astype(np.uint8)
    out = sys.argv[1]
    Image.fromarray(sheet, "RGBA").save(out + "/Water Waves.png")
    if "--preview" in sys.argv:
        first = np.tile(np.sqrt(np.clip(c[0], 0, 6) / 6), (2, 2))[::-1]
        slope = np.tile(channels[0][0], (2, 2))[::-1]
        height = np.tile(lift[0], (2, 2))[::-1]
        Image.fromarray((np.hstack([first, slope, height]).clip(0, 1) * 255).astype(np.uint8)).save(sys.argv[sys.argv.index("--preview") + 1])


main()
