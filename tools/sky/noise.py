"""The noise that sky, cloud shadows, mist and foam are made of (docs/Design/Sky_And_Weather.md).

    python tools/sky/noise.py <folder of the pictures> [--preview <png>]

Every picture repeats on all sides.
"Sky Noise.png"    R clouds: heaped, and level in number (a share x of it lies below the value x, so a sky
                     covered to 40 % is what stands above 0.6)
                   G the small shapes that eat into their edges
                   B where there are many and where few
                   A drawn out by the wind: high veils, mist
"Water Foam.png"   R lace, as it lies behind a wave
                   G froth, close and white
                   B the same lace as a current draws it out, along x
                   A break-up, soft
"""
import sys

import numpy as np
from PIL import Image
from scipy import ndimage
from scipy.spatial import cKDTree

rng = np.random.default_rng(11)


def perlin(size, cells, cells_y=None):
    cells_y = cells_y or cells
    a = rng.uniform(0, 2 * np.pi, (cells_y, cells))
    gx, gy = np.cos(a), np.sin(a)
    u, v = np.arange(size) / size * cells, np.arange(size) / size * cells_y
    x, y = np.meshgrid(u, v)
    i, j = x.astype(int), y.astype(int)
    fx, fy = x - i, y - j

    def corner(di, dj):
        q, r = (i + di) % cells, (j + dj) % cells_y
        return gx[r, q] * (fx - di) + gy[r, q] * (fy - dj)
    sx, sy = fx ** 3 * (fx * (fx * 6 - 15) + 10), fy ** 3 * (fy * (fy * 6 - 15) + 10)
    top = corner(0, 0) * (1 - sx) + corner(1, 0) * sx
    low = corner(0, 1) * (1 - sx) + corner(1, 1) * sx
    return top * (1 - sy) + low * sy


def fbm(size, cells, octaves, gain=0.5, cells_y=None):
    out, a = np.zeros((size, size)), 1.0
    for o in range(octaves):
        out += a * perlin(size, cells * 2 ** o, (cells_y or cells) * 2 ** o)
        a *= gain
    return out


def cells(size, count, nth=1, warp=None, rows=None):
    """Distance to the nth nearest of count x count points, in cells. rows: fewer or more of them upwards, so that they are drawn out."""
    rows = rows or count
    p = np.stack(np.meshgrid(np.arange(count), np.arange(rows)), -1).reshape(-1, 2) + rng.uniform(0.05, 0.95, (count * rows, 2))
    tree = cKDTree(p, boxsize=(count, rows))
    g = (np.arange(size) + 0.5) / size
    x, y = np.meshgrid(g, g)
    if warp is not None:
        x, y = x + warp[0], y + warp[1]
    d, _ = tree.query(np.stack([(x % 1.0) * count, (y % 1.0) * rows], -1).reshape(-1, 2), k=max(nth, 2), workers=-1)
    return d.reshape(size, size, -1)


def level(a):
    """Every value as often as every other."""
    r = np.empty(a.size)
    r[np.argsort(a, axis=None)] = np.linspace(0, 1, a.size)
    return r.reshape(a.shape)


def unit(a, low=0.5, high=99.5):
    l, h = np.percentile(a, [low, high])
    return np.clip((a - l) / (h - l), 0, 1)


def sky(size=1024):
    heaps = sum(w * (1 - np.clip(cells(size, c)[..., 0], 0, 1)) for c, w in ((5, 0.55), (11, 0.28), (23, 0.14)))
    clouds = unit(fbm(size, 4, 6, 0.52)) * 0.62 + unit(heaps) * 0.50
    clouds = level(ndimage.gaussian_filter(clouds, 1.0, mode="wrap"))
    small = unit(sum(w * (1 - np.clip(cells(size, c)[..., 0], 0, 1)) for c, w in ((18, 0.5), (37, 0.3), (75, 0.2))) + 0.35 * fbm(size, 16, 4))
    mass = level(fbm(size, 2, 3, 0.45))
    push = 0.055 * fbm(size, 3, 4), 0.055 * fbm(size, 3, 4)
    veil = fbm(size, 3, 6, 0.55, cells_y=8)
    g = np.arange(size)
    x, y = np.meshgrid(g, g)
    veil = level(ndimage.map_coordinates(veil, [y + push[1] * size, x + push[0] * size], order=1, mode="grid-wrap"))
    return np.stack([clouds, small, mass, veil], -1)


def foam(size=512):
    warp = 0.030 * fbm(size, 6, 4), 0.030 * fbm(size, 6, 4)
    lace = np.zeros((size, size))
    for count, w, thin in ((9, 1.0, 0.16), (19, 0.75, 0.20), (39, 0.5, 0.26)):
        d = cells(size, count, 2, warp)
        lace = np.maximum(lace, w * np.clip(1 - (d[..., 1] - d[..., 0]) / thin, 0, 1) ** 1.4)
    torn = unit(fbm(size, 5, 5, 0.6))
    lace = np.clip(lace * (0.35 + 1.1 * torn), 0, 1)
    froth = np.zeros((size, size))
    for count, w in ((30, 0.9), (55, 0.8), (90, 0.6)):
        froth = np.maximum(froth, w * np.clip(1.15 - cells(size, count, 1, warp)[..., 0] * 1.35, 0, 1) ** 0.8)
    froth = np.clip(unit(froth) * (0.45 + 0.75 * torn), 0, 1)
    parts = level(fbm(size, 4, 5, 0.55))
    # It winds, or it would be scratches: straight streaks were tried.
    bend = 0.030 * fbm(size, 5, 4), 0.050 * fbm(size, 4, 3) + 0.014 * fbm(size, 13, 3)
    drawn = np.zeros((size, size))
    for count, rows, w, thin in ((4, 9, 1.0, 0.15), (8, 19, 0.80, 0.20), (17, 40, 0.50, 0.28)):
        d = cells(size, count, 2, bend, rows)
        drawn = np.maximum(drawn, w * np.clip(1 - (d[..., 1] - d[..., 0]) / thin, 0, 1) ** 1.3)
    drawn *= 0.10 + 0.95 * np.clip((unit(fbm(size, 3, 5, 0.6, cells_y=8)) - 0.30) / 0.45, 0, 1)
    drawn = np.clip(drawn * 0.85 + ndimage.gaussian_filter(drawn, (2.5, 7), mode="wrap") * 0.75, 0, 1)
    return np.stack([lace, froth, drawn, parts], -1)


def main():
    out = sys.argv[1]
    s, f = sky(), foam()
    for a, name in ((s, "Sky Noise"), (f, "Water Foam")):
        Image.fromarray(np.clip(a * 255 + 0.5, 0, 255).astype(np.uint8), "RGBA").save(f"{out}/{name}.png")
    if "--preview" in sys.argv:
        def strip(a):
            return np.hstack([a[::a.shape[0] // 512, ::a.shape[0] // 512, c] for c in range(4)])
        Image.fromarray((np.vstack([strip(s), strip(f)]) * 255).astype(np.uint8)).save(sys.argv[sys.argv.index("--preview") + 1])


main()
