"""show.py <look> <out.png> [team rrggbb] - pictures of a finished look for showing: front, back, his face, at work."""
import sys, numpy as np
import wpaths as paths
import build, man, cyc, raster
from PIL import Image
look = man.LOOKS[sys.argv[1]]; team = tuple(int(sys.argv[3][i:i + 2], 16) / 255 for i in (0, 2, 4)) if len(sys.argv) > 3 else (0x2E / 255, 0x70 / 255, 0xE0 / 255)
b = build.kept(look.name + "_baked"); u, parts = build.kept(look.name + "_unit"); posed, files = build.preview(look, parts, u, b, team)
shots = [("idle", 0, 24, 7, (0, .93, .05), 4.3, 620, 900), ("idle", 0, 205, 7, (0, .93, .05), 4.3, 620, 900), ("idle", 0, 28, 3, (.02, 1.60, .07), 1.05, 620, 900), ("mine", .58, 62, 9, (0, .88, .36), 4.6, 620, 900)]
out = []; last = None
for i, (clip, t, yaw, pitch, tgt, dist, w, h) in enumerate(shots):
    if (clip, t) != last: sc = cyc.scene(posed(clip, t), samples=48); last = (clip, t)
    cyc.shoot(sc, tgt, yaw, pitch, dist, w, h, build.WORK + f"show{i}.png"); out.append(np.asarray(Image.open(build.WORK + f"show{i}.png").convert("RGB")) / 255.)
raster.sheet(out, 4, sys.argv[2]); print("done")
