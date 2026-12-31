"""look_man.py <look> [parts] - the man dressed, in clay and at a coarse step, beside the Spearman at one scale."""
import sys, time
import numpy as np
import wpaths as paths, raster, lowpoly, compare, man
from sdf import volume, surface
F = np.float32

if __name__ == "__main__":
    t0 = time.time(); lk = man.LOOKS[sys.argv[1]]; names = sys.argv[2].split(",") if len(sys.argv) > 2 else [n for n in lk.parts if n not in lk.skin]; M = []; bg = (.42, .44, .46)
    s = man.b0["s1"]; M.append((s["V"].astype(F), s["T"], s["N"], (.80, .62, .52)))
    for n in names:
        f, (lo, hi), h, col = man.PART[n]; V, T, N = surface(*volume(f, lo, hi, max(h, .003) if n != "eyes" else h)); M.append((V, T, lowpoly.normals(V, T), col)); print(f"[{time.time() - t0:5.1f}]", n, len(T), "box", np.round(V.min(0), 3), np.round(V.max(0), 3), flush=True)
        lo, hi = np.asarray(lo), np.asarray(hi); touch = [("x-", V[:, 0].min() - lo[0]), ("x+", hi[0] - V[:, 0].max()), ("y-", V[:, 1].min() - lo[1]), ("y+", hi[1] - V[:, 1].max()), ("z-", V[:, 2].min() - lo[2]), ("z+", hi[2] - V[:, 2].max())]
        cutby = [k for k, d in touch if d < .004]
        if cutby: print("      touches its box at", cutby)
    S = [compare.spearman()]; ims = []
    for yaw in (0, 90, 180): ims += [raster.shoot(S, (.12, .95, .03), yaw, 0, 6, 500, 760, bg=bg, ortho=2.0), raster.shoot(M, (0, .95, .03), yaw, 0, 6, 500, 760, bg=bg, ortho=2.0)]
    raster.sheet(ims, 6, paths.OUT + f"man_{lk.name}_beside.png")
    P = lambda yaw, pitch=6, tgt=(0, .92, .05), dist=4.9, w=460, h=760: raster.shoot(M, tgt, yaw, pitch, dist, w=w, h=h, bg=bg)
    raster.sheet([P(15), P(100), P(195), P(15, 6, (0, 1.55, .05), 1.9, 620), P(120, 8, (0, 1.55, .05), 1.9, 620), P(200, 10, (0, 1.40, .0), 2.4, 620)], 6, paths.OUT + f"man_{lk.name}.png")
