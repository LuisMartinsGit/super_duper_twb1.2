# check.py - does a painted map's plan keep to its layout?
#
# Run:  python tools/maps/painted/check.py <map>
# Rocks, trees and ruins have no colliders: one that stands where units walk
# would be walked through. So all that is solid has to stand on ground that is
# blocked already (NoWalk paint, a cliff, deep water), and has to meet it.
import sys, csv
import numpy as np
from PIL import Image
from scipy import ndimage as ndi
from maps import MAPS, MAX_H, WATER, WADE

m = MAPS[sys.argv[1]]; S, Sz = m.size, m.sizez
h = np.fromfile(m.layout + "/heights.r16", "<u2").reshape(m.res, m.res).astype(np.float64) / 65535 * MAX_H
q, qz = S / (m.res - 1), Sz / (m.res - 1)
gz, gx = np.gradient(h, qz, q)
mask = lambda n: np.asarray(Image.open(f"{m.layout}/{n}.png").convert("L"))[::-1] > 127
column, row = (np.linspace(0, s, m.res).round().astype(int) for s in (S, Sz))
nowalk = (mask("forest") | mask("nowalk"))[np.ix_(row, column)]
walk = (np.hypot(gx, gz) <= 1.0) & (h > WATER - WADE) & ~nowalk
into = ndi.distance_transform_edt(walk, sampling=(qz, q))                   # metres from here to the nearest blocked ground
def at(a, x, z): return ndi.map_coordinates(a, [[(z + Sz / 2) / qz], [(x + S / 2) / q]], order=1, mode="nearest")[0]

kit = {r["mesh"]: r for r in csv.DictReader(open(m.plan + "/kit.csv"))}
names = {int(r["kind"]): n for n, r in kit.items() if int(r["kind"]) >= 0}
bad = 0
seen = {}
for r in csv.DictReader(open(m.plan + "/trees.csv")):
    n = names[int(r["kind"])]; k = n.rsplit(" ", 1)[0]; x, y, z = (float(r[c]) for c in "xyz")
    s = seen.setdefault(k, [0, 0, 0.0, 0.0]); d = at(into, x, z)
    s[0] += 1; s[1] += d > 1.0; s[2] = max(s[2], d); s[3] = max(s[3], abs(at(h, x, z) - y))
for k, (n, out, far, off) in sorted(seen.items()):
    print(f"  {k:8} {n:5}  on open ground {out:4} (farthest in {far:.1f} m)  off the ground by up to {off:.2f} m")
    if k != "Shrub": bad += out
for r in csv.DictReader(open(m.plan + "/works.csv")):
    b = kit[r["piece"]]; t = np.radians(float(r["turn"])); x0, z0 = float(r["x"]), float(r["z"])
    u, w = np.meshgrid(np.linspace(float(b["minx"]), float(b["maxx"]), 9), np.linspace(float(b["minz"]), float(b["maxz"]), 9))
    inside = (np.linspace(-1, 1, 9)[None] ** 2 + np.linspace(-1, 1, 9)[:, None] ** 2) <= 1.05     # the corners of the box are empty air
    u, w = u[inside], w[inside]
    x = x0 + u * np.cos(t) + w * np.sin(t); z = z0 - u * np.sin(t) + w * np.cos(t)
    d = max(at(into, a, c) for a, c in zip(x.flat, z.flat)); g = [at(h, a, c) for a, c in zip(x.flat, z.flat)]
    gap = float(r["y"]) + float(b["miny"]) - min(g)
    if d > 1.0 or gap > 0.1: bad += 1; print(f"  {r['piece']} at {x0:.0f}, {z0:.0f}: {d:.1f} m into open ground, foot {gap:+.2f} m over the lowest ground under it")
print(f"{sys.argv[1]}: {'nothing solid on open ground' if not bad else str(bad) + ' TO LOOK AT'}")
sys.exit(int(bad > 0))
