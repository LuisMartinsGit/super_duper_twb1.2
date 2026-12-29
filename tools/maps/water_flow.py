"""How the water of a map moves (docs/Design/Sky_And_Weather.md § 6).

    python tools/maps/water_flow.py [map ...] [--preview <folder>]

Reads tools/maps/<map>/layout.json and heights.r16 and writes "Water Flow.png" beside the map's water picture,
over the same rectangle:
    R, G  current to the east and to the north: 0.5 is still, 1 is FASTEST metres a second
    B     how far the shore is: the root of metres / REACH
    A     a river: white water, on the rapids and carried on below them
          the sea: how open the place lies to the waves that come in

A river is let run from where it enters the map to where it leaves it. The pressure that drives it is the one
solution under which no water is lost on the way through the bed as the layout makes it (the finite volumes
below), so it goes round islands and through bends, and is fast where the bed is narrow or shallow.
Run it again after a change to a map's terrain.
"""
import json
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage, sparse
from scipy.sparse.linalg import spsolve

HERE = os.path.dirname(os.path.abspath(__file__))
MAPS = os.path.join(HERE, "..", "..", "Assets", "GameData", "Scenes", "Maps")
FASTEST = 3.0       # m/s
REACH = 40.0        # m
LEAST = 0.12        # m of water that still runs

# kind, where the picture goes, the rectangle it covers (as the map's water material has it: x, z, w, h),
# pixels of a metre, and for running water: its usual speed and the edges it comes from and goes to.
WATERS = {
    "fiendstone_pass": dict(kind="river", out="Fiendstone Pass/Citadel/Textures", rect=(-512, -112, 1024, 224), scale=2, speed=0.95, source="west", sink="east"),
    "petalford": dict(kind="river", out="Petalford/Blossom/Textures", rect=(-256, -256, 512, 512), scale=2, speed=0.80, source="west", sink="east"),
    "moatwatch": dict(kind="river", out="Moatwatch/Fen/Textures", rect=(-256, -256, 512, 512), scale=2, speed=0.32, source="north south", sink="west east"),
    "yiel_lymwerra": dict(kind="sea", out="Yiel Lymwerra/Savannah/Textures", rect=(-192, -96, 384, 192), scale=4, open="south"),
    "sallowmere": dict(kind="still", out="Sallowmere/Swamp/Textures", rect=(-128, -128, 256, 256), scale=4),
    "highfold": dict(kind="still", out="Highfold/Harvest/Textures", rect=(-56, -56, 112, 112), scale=8),
    "palecap": dict(kind="still", out="Palecap/Mushrooms/Textures", rect=None, scale=8),
}


def depth_of(name, w):
    """Metres of water over the picture's rectangle, first row = south."""
    folder = os.path.join(HERE, name)
    lay = json.load(open(os.path.join(folder, "layout.json"), encoding="utf-8"))
    res, sx = lay["heightRes"], lay["size"]
    sz = lay.get("sizeZ") or sx
    h = np.fromfile(os.path.join(folder, "heights.r16"), "<u2").reshape(res, res) / 65535.0 * lay["maxHeight"]
    rect = w["rect"]
    if rect is None:
        look = json.load(open(os.path.join(folder, "mushrooms", "look.json"), encoding="utf-8"))
        rect = (look["waterX"], look["waterZ"], look["waterSide"], look["waterSide"])
    nx, nz = int(rect[2] * w["scale"]), int(rect[3] * w["scale"])
    x = rect[0] + (np.arange(nx) + 0.5) / w["scale"]
    z = rect[1] + (np.arange(nz) + 0.5) / w["scale"]
    u, v = np.meshgrid((x + sx / 2) / sx * (res - 1), (z + sz / 2) / sz * (res - 1))
    return lay["waterLevel"] - ndimage.map_coordinates(h, [v, u], order=1, mode="nearest"), rect


def edges(shape, names):
    m = np.zeros(shape, bool)
    for n in names.split():
        m[{"west": np.s_[:, 0], "east": np.s_[:, -1], "south": np.s_[0, :], "north": np.s_[-1, :]}[n]] = True
    return m


def current(depth, source, sink):
    """Metres a second for a pressure of one between source and sink; not yet scaled."""
    wet = depth > 0.0
    d = np.where(wet, np.maximum(depth, LEAST), 0.0)
    carry = d ** (5.0 / 3.0)                                       # what a bed of this depth lets through (Manning)
    number = np.full(depth.shape, -1)
    # Only water that touches both ends runs; the rest is pools.
    label, _ = ndimage.label(wet)
    through = np.intersect1d(label[source & wet], label[sink & wet])
    through = through[through > 0]
    runs = np.isin(label, through)
    number[runs] = np.arange(runs.sum())
    n = int(runs.sum())
    rows, cols, vals, diag = [], [], [], np.zeros(n)
    for axis in (0, 1):
        a = [slice(None), slice(None)]; b = [slice(None), slice(None)]
        a[axis], b[axis] = slice(None, -1), slice(1, None)
        a, b = tuple(a), tuple(b)
        both = runs[a] & runs[b]
        c = (2 * carry[a] * carry[b] / np.maximum(carry[a] + carry[b], 1e-9))[both]
        i, j = number[a][both], number[b][both]
        rows += [i, j]; cols += [j, i]; vals += [-c, -c]
        np.add.at(diag, i, c); np.add.at(diag, j, c)
    rhs = np.zeros(n)
    for ends, value in ((source, 1.0), (sink, 0.0)):
        k = number[ends & runs]
        diag[k] += 1e6; rhs[k] += 1e6 * value
    m = sparse.csr_matrix((np.concatenate(vals + [diag]), (np.concatenate(rows + [np.arange(n)]), np.concatenate(cols + [np.arange(n)]))), (n, n))
    p = np.zeros(depth.shape)
    p[runs] = spsolve(m.tocsc(), rhs)
    # The water's own share of each side: no pressure falls across a bank.
    vel = []
    for axis in (1, 0):
        g, w = np.zeros(depth.shape), np.zeros(depth.shape)
        a = [slice(None), slice(None)]; b = [slice(None), slice(None)]
        a[axis], b[axis] = slice(None, -1), slice(1, None)
        a, b = tuple(a), tuple(b)
        fall = np.where(runs[a] & runs[b], p[a] - p[b], 0.0)
        has = (runs[a] & runs[b]).astype(float)
        g[a] += fall; g[b] += fall; w[a] += has; w[b] += has
        vel.append(g / np.maximum(w, 1.0) * np.where(runs, d ** (2.0 / 3.0), 0.0))
    return vel[0], vel[1], runs


def carried(source, vx, vz, scale, seconds=26.0, fades=9.0, steps=26):
    """What the current takes along: at each place, what lay upstream of it, less for every second on the way."""
    j, i = np.mgrid[0:source.shape[0], 0:source.shape[1]].astype(float)
    dt = seconds / steps
    out = source.copy()
    for s in range(1, steps + 1):
        u = ndimage.map_coordinates(vx, [j, i], order=1, mode="nearest")
        v = ndimage.map_coordinates(vz, [j, i], order=1, mode="nearest")
        i, j = i - u * dt * scale, j - v * dt * scale
        out = np.maximum(out, ndimage.map_coordinates(source, [j, i], order=1, mode="nearest") * np.exp(-s * dt / fades))
    return out


def smooth(a, wet, sigma):
    """Blurred within the water only."""
    w = ndimage.gaussian_filter(wet.astype(float), sigma)
    return np.where(wet, ndimage.gaussian_filter(np.where(wet, a, 0.0), sigma) / np.maximum(w, 1e-6), 0.0)


def outward(a, wet):
    """The nearest water's value on dry land, so that the picture has no edge where the shore is."""
    k = ndimage.distance_transform_edt(~wet, return_distances=False, return_indices=True)
    return a[tuple(k)]


def make(name, preview):
    w = WATERS[name]
    depth, rect = depth_of(name, w)
    scale, wet = w["scale"], depth > 0.0
    shore = ndimage.distance_transform_edt(np.pad(wet, 1, mode="edge"))[1:-1, 1:-1] / scale
    vx = vz = extra = np.zeros(depth.shape)
    told = ""
    if w["kind"] == "river":
        coarse = 2 if scale >= 2 else 1                             # one metre is fine enough to solve
        small = ndimage.zoom(depth, 1.0 / coarse, order=1, grid_mode=True, mode="nearest")
        ux, uz, runs = current(small, edges(small.shape, w["source"]), edges(small.shape, w["sink"]))
        ux, uz = smooth(ux, runs, 1.2), smooth(uz, runs, 1.2)
        # Slower along the banks, where a real river drags.
        away = ndimage.distance_transform_edt(np.pad(runs, 1, mode="edge"))[1:-1, 1:-1] * coarse / scale
        drag = 0.30 + 0.70 * np.clip(away / 3.5, 0, 1) ** 0.6
        ux, uz = ux * drag, uz * drag
        speed = np.hypot(ux, uz)
        usual = np.median(speed[runs & (away > 1.5)])
        ux, uz = ux * w["speed"] / usual, uz * w["speed"] / usual
        speed = np.hypot(ux, uz)
        free = speed + 0.05                                        # before it is held back below: only here does it show where it slows
        cap = 1.75 * w["speed"] + 0.30                             # a trickle over a sill is not a waterfall
        slow = np.where(speed > 1e-6, cap * np.tanh(speed / cap) / np.maximum(speed, 1e-6), 0.0)
        ux, uz, speed = ux * slow, uz * slow, speed * slow
        # Quick water over a shallow bed is only streaked with white. It is white all over where it runs into
        # deep, slow water and has to give up its speed: along the lower lip of a ford.
        lively = np.clip((w["speed"] - 0.2) / 0.5, 0, 1)
        rapid = np.clip((speed / w["speed"] - 1.15) / 0.60, 0, 1)
        dz, dx = np.gradient(np.log(np.where(runs, free, np.median(free[runs]))), coarse / scale)
        slows = -(ux * dx + uz * dz) / np.maximum(speed, 0.05)      # the share of its speed it loses on a metre of its way
        lip = np.clip((np.where(runs & (away > 1.0), slows, 0.0) - 0.10) / 0.16, 0, 1) * np.clip((free / w["speed"] - 1.05) / 0.35, 0, 1)
        lip = ndimage.gaussian_filter(lip, 0.8) * runs
        white = carried(np.maximum(0.40 * rapid, 0.95 * np.clip(lip * 1.5, 0, 1)) * lively, ux, uz, scale / coarse, seconds=20.0, fades=5.0)
        shape = depth.shape
        zoom = (shape[0] / small.shape[0], shape[1] / small.shape[1])
        def big(a): return ndimage.zoom(outward(a, runs), zoom, order=1, grid_mode=True, mode="nearest")[:shape[0], :shape[1]]
        vx, vz, extra = big(ux), big(uz), big(white)
        told = "usual %.2f m/s, on the rapids %.2f, %.0f %% of the water runs, white water on %.1f %% of it" % (
            w["speed"], np.percentile(speed[runs], 98), 100 * runs.sum() / max((small > 0).sum(), 1), 100 * np.mean(white[runs] > 0.35))
    elif w["kind"] == "sea":
        # How far one has to swim to the open sea, with land in the way.
        far = np.full(depth.shape, np.inf)
        front = edges(depth.shape, w["open"]) & wet
        far[front] = 0
        for _ in range(2000):
            grown = np.minimum(far, ndimage.minimum_filter(np.where(wet, far, np.inf), size=3) + 1.0 / scale)
            grown = np.where(wet, grown, np.inf)
            if np.array_equal(grown, far): break
            far = grown
        extra = outward(np.where(np.isfinite(far), np.exp(-np.where(np.isfinite(far), far, 0) / 70.0), 0.0), wet)
        extra = ndimage.gaussian_filter(extra, 2 * scale)
        told = "open to the %s; at the inmost shore the waves keep %.0f %%" % (w["open"], 100 * np.min(extra[wet]))
    b = np.sqrt(np.clip(np.where(wet, shore, 0.0) / REACH, 0, 1))
    b = ndimage.gaussian_filter(b, 0.35 * scale)
    channels = [vx / FASTEST * 0.5 + 0.5, vz / FASTEST * 0.5 + 0.5, b, extra]
    picture = (np.clip(np.stack(channels, -1), 0, 1) * 255 + 0.5).astype(np.uint8)[::-1]
    folder = os.path.join(MAPS, w["out"])
    if not os.path.isdir(folder): raise SystemExit("no folder " + folder)
    Image.fromarray(picture, "RGBA").save(os.path.join(folder, "Water Flow.png"))
    print("%-16s %4d x %-4d %s  %s" % (name, picture.shape[1], picture.shape[0], w["kind"], told), flush=True)
    if preview:
        look(name, depth, vx, vz, b, extra, wet, preview)


def look(name, depth, vx, vz, shore, extra, wet, folder):
    """The current as short strokes over the depth."""
    h, w = depth.shape
    k = max(1, int(np.ceil(max(h, w) / 1600)))
    base = np.zeros((h, w, 3)) + (0.24, 0.20, 0.17)
    d = np.clip(depth / 3.0, 0, 1)[..., None]
    base = np.where(wet[..., None], (0.36, 0.62, 0.66) * (1 - d) + np.array((0.05, 0.16, 0.30)) * d, base)
    speed = np.hypot(vx, vz)
    rng = np.random.default_rng(3)
    ink = np.zeros((h, w))
    ys, xs = np.nonzero(wet & (speed > 0.02))
    if len(ys):
        pick = rng.choice(len(ys), min(len(ys), max(400, len(ys) // 140)), replace=False)
        y, x = ys[pick].astype(float), xs[pick].astype(float)
        for _ in range(60):
            iy, ix = np.clip(y.astype(int), 0, h - 1), np.clip(x.astype(int), 0, w - 1)
            ink[iy, ix] = np.maximum(ink[iy, ix], 1)
            y, x = y + vz[iy, ix] * 0.35, x + vx[iy, ix] * 0.35
    out = base * (1 - ink[..., None] * 0.75) + np.array((1.0, 0.92, 0.55)) * ink[..., None] * 0.75
    out = out * (1 - extra[..., None] * wet[..., None] * 0.55) + extra[..., None] * wet[..., None] * 0.55
    Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8)[::-1][::k, ::k]).save(os.path.join(folder, "flow_%s.png" % name))


if __name__ == "__main__":
    args = sys.argv[1:]
    folder = args[args.index("--preview") + 1] if "--preview" in args else None
    if folder: del args[args.index("--preview"):args.index("--preview") + 2]
    for name in args or WATERS:
        make(name, folder)
