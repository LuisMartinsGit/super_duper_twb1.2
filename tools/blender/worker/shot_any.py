"""shot_any.py <look> <out.png> <clip> <t> <yaw,pitch,tx,ty,tz,dist,w,h> ... - pictures of a finished look from anywhere."""
import sys, numpy as np
import wpaths as paths
import build, man, cyc, raster
from PIL import Image
look = man.LOOKS[sys.argv[1]]; out = sys.argv[2]; clip = sys.argv[3]; t = float(sys.argv[4]); b = build.kept(look.name + "_baked"); u, parts = build.kept(look.name + "_unit"); posed, files = build.preview(look, parts, u, b)
sc = cyc.scene(posed(clip, t), samples=40); ims = []
for i, a in enumerate(sys.argv[5:]):
    yaw, pitch, tx, ty, tz, dist, w, h = [float(x) for x in a.split(",")]; f = build.WORK + f"any{i}.png"; cyc.shoot(sc, (tx, ty, tz), yaw, pitch, dist, int(w), int(h), f); ims.append(np.asarray(Image.open(f).convert("RGB")) / 255.)
raster.sheet(ims, len(ims), out); print("done")
