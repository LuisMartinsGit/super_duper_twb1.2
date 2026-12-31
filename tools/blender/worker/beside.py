"""beside.py <look> [<look>] <out.png> - the Worker beside the Spearman of the game, under one light: close, from
behind, and from where a match's camera looks. The Spearman wears his own sheets, shown as a match shows them (seen.py)."""
import sys
import numpy as np
import wpaths as paths, spearman as SPM
import build, man, cyc, raster, seen
from PIL import Image

SP = SPM.SHEETS
TEAM = (0x2E / 255, 0x70 / 255, 0xE0 / 255)


def spearman(dx, team=TEAM):
    m, bones, head = SPM.model(); a = np.asarray(Image.open(SP + "Albedo.png").convert("RGB")) / 255.; c = np.asarray(Image.open(SP + "Cloth.png").convert("RGBA")) / 255.
    f = build.WORK + "spearman_seen.png"; Image.fromarray((seen.sheet(a, c, team) * 255 + .5).astype(np.uint8)).save(f)
    return dict(V=m.pos.astype(np.float32) + np.float32([dx, 0, 0]), N=m.nrm.astype(np.float32), T=m.idx, UV=m.uv, colour=f, normal=SP + "Normal.png")


def worker(name, dx, team=TEAM):
    look = man.LOOKS[name]; b = build.kept(look.name + "_baked"); u, parts = build.kept(look.name + "_unit"); posed, files = build.preview(look, parts, u, b, team); objs = posed("idle", 0)
    for o in objs: o["V"] = o["V"] + np.float32([dx, 0, 0])
    return objs


if __name__ == "__main__":
    names = sys.argv[1:-1]; out = sys.argv[-1]; step = 1.05; objs = [spearman(0.)]; place = [-step * 1.12, step * .95]                     # the Worker of Age 0 at the Spearman's right hand, the Alanthor's beyond his shield
    for i, n in enumerate(names): objs += worker(n, place[i] if len(names) == 2 else step * 1.0)
    xs = [0.] + (place if len(names) == 2 else [step]); mid = (min(xs) + max(xs)) / 2; span = max(xs) - min(xs) + 1.5; sc = cyc.scene(objs, samples=40); ims = []; w = int(300 * span)
    for i, (yaw, pitch, tgt, dist, ww, hh, fov) in enumerate(((6, 5, (mid, .95, .05), 6.6, w, 800, 24), (186, 5, (mid, .95, .05), 6.6, w, 800, 24), (0, 44, (mid, .85, 0.), 12., w, 560, 14))):
        f = build.WORK + f"beside{i}.png"; cyc.shoot(sc, tgt, yaw, pitch, dist, ww, hh, f, fov=fov); ims.append(np.asarray(Image.open(f).convert("RGB")) / 255.)
    raster.sheet(ims, 1, out); print("done")
