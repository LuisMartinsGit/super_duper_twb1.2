"""lodview.py <look> <out.png> - both meshes of a look as the match's camera sees them, and the second one close."""
import sys, numpy as np
import wpaths as paths
import export, build, man, cyc, raster, paint
import unit as U
from PIL import Image
look = man.LOOKS[sys.argv[1]]; u, objs, clips, b = export.made(look); team = (0x2E / 255, 0x70 / 255, 0xE0 / 255); sh = paint.sheets(look, b); files = {}
for sheet, (c, m, nm) in sh.items():
    sv = lambda a, f: Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(f); files[sheet] = (build.WORK + f"{look.name}_{sheet}_c.png", build.WORK + f"{look.name}_{sheet}_n.png"); sv(paint.dyed(c, m, team), files[sheet][0]); sv(nm, files[sheet][1])
def posed(lod, clip, t, shift=0.):
    c = clips[clip]; f = int(round(t * (c.n - 1))); M = U.qmat(u.world(c)[1][f]); out = []
    for (mat, m), sheet in zip(objs[[k for k in objs if k.endswith(lod)][0]], ("main", "cloth")):
        nr = np.zeros_like(m.nrm, dtype=float)
        for k in range(4): nr += m.jw[:, k:k + 1] * np.einsum("vij,vj->vi", M[m.ji[:, k]], m.nrm)
        out.append(dict(V=u.skinned(c, [f], m)[0] + (shift, 0, 0), N=nr / np.maximum(np.linalg.norm(nr, axis=1, keepdims=True), 1e-9), T=m.idx, UV=m.uv, colour=files[sheet][0], normal=files[sheet][1]))
    return out
ims = []
sc = cyc.scene(posed("LOD0", "Idle", 0, -.55) + posed("LOD1", "Idle", 0, .55), samples=40, studio=False)
cyc.shoot(sc, (0, .9, 0), 0, 48, 13., 520, 420, build.WORK + "lv0.png"); ims.append(np.asarray(Image.open(build.WORK + "lv0.png").convert("RGB")) / 255.)
cyc.shoot(sc, (0, .9, 0), 20, 30, 6.5, 720, 620, build.WORK + "lv1.png"); ims.append(np.asarray(Image.open(build.WORK + "lv1.png").convert("RGB")) / 255.)
sc = cyc.scene(posed("LOD1", "Idle", 0), samples=40)
cyc.shoot(sc, (0, .95, .05), 22, 7, 4.3, 520, 800, build.WORK + "lv2.png"); ims.append(np.asarray(Image.open(build.WORK + "lv2.png").convert("RGB")) / 255.)
cyc.shoot(sc, (0, 1.56, .06), 20, 4, 1.4, 520, 800, build.WORK + "lv3.png"); ims.append(np.asarray(Image.open(build.WORK + "lv3.png").convert("RGB")) / 255.)
raster.sheet(ims, 4, sys.argv[2])
