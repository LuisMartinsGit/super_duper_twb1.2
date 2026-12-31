"""export.py <look> <out folder> [check] - what the game gets of a look:

  <File>.fbx                       <File>_LOD0 and <File>_LOD1 on one skeleton, takes Idle, Run, Build, Death
  <File>_Albedo/_Emission/_Mask/_Normal.png          everything but the player's cloth, 2048
  <File>Cloth_Albedo/_Emission/_Cloth/_Normal.png    the player's cloth with the map the dye reads, 1024"""
import sys, os
import numpy as np
import wpaths as paths
import build, man, paint, lod, lowpoly
import unit as U, to_sheets as TS, to_fbx as FX
from PIL import Image

FILES = dict(alanthor=("Worker", "Assets/GameData/TechTree/Civs/Alanthor/Buildings/Fortress/Units/Worker/Art/"), ragged=("WorkerRagged", "Assets/GameData/TechTree/Age0/Buildings/Fortress/Units/Worker/Art/"))
SECOND = 6835                                                              # the Ledger's second mesh has so many triangles


def made(look, say=print):
    b = build.kept(look.name + "_baked"); u, parts = build.kept(look.name + "_unit"); file, _ = FILES[look.name]; first = {}; second = {}
    for sheet, d in b["sheets"].items(): first[sheet] = U.Mesh.join(*[parts[n] for n in d["names"]])
    total = sum(len(m.idx) for m in first.values()); share = SECOND / total
    for sheet, m in first.items(): second[sheet] = lod.lower(m, share)
    meshes = list(first.values()) + list(second.values()); used = set(); keep = set()
    for m in meshes: used |= set(np.unique(m.ji[m.jw > 0]).tolist())
    for bn in used | {u["weapon"]}:
        while bn >= 0 and bn not in keep: keep.add(bn); bn = u.parent[bn]
    keep = sorted(keep); new = {o: i for i, o in enumerate(keep)}; gone = [u.bones[i] for i in range(len(u.bones)) if i not in new]
    for m in meshes: m.ji = np.vectorize(lambda j: new.get(j, 0))(m.ji)
    u.bones = [u.bones[i] for i in keep]; u.parent = [new[u.parent[i]] if u.parent[i] >= 0 else -1 for i in keep]; u.head = u.head[keep]
    for c in u.clips.values(): c.q = c.q[:, keep]; c.l = c.l[:, keep]
    name = lambda sheet: file if sheet == "main" else file + "Cloth"; objs = {f"{file}_LOD0": [(name(s), m) for s, m in first.items()], f"{file}_LOD1": [(name(s), m) for s, m in second.items()]}
    clips = {"Idle": u.clips["idle"], "Run": u.clips["move"], "Build": u.clips["mine"], "Death": u.clips["fall"]}
    say(file, "first", total, "triangles,", sum(len(m.pos) for m in first.values()), "corners; second", sum(len(m.idx) for m in second.values()), "triangles,", sum(len(m.pos) for m in second.values()), "corners;", len(u.bones), "bones, without", gone)
    return u, objs, clips, b


if __name__ == "__main__":
    look = man.LOOKS[sys.argv[1]]; out = sys.argv[2] if len(sys.argv) > 2 and sys.argv[2] != "." else paths.ROOT; file, where = FILES[look.name]; at = os.path.join(out, where, file); os.makedirs(os.path.dirname(at), exist_ok=True); u, objs, clips, b = made(look)
    if len(sys.argv) > 3 and sys.argv[3] == "check":
        import check_one; check_one.check(at + ".fbx", u, objs, clips); sys.exit()
    sh = paint.sheets(look, b)
    for sheet, (c, m, nm) in sh.items():
        p = at if sheet == "main" else at + "Cloth"; TS.write(p, c, m, sheet == "cloth", sheet == "main"); Image.fromarray((np.clip(nm, 0, 1) * 255 + .5).astype(np.uint8), "RGB").save(p + "_Normal.png", optimize=True)
    FX.skinned(at + ".fbx", u, objs, clips)
    for f in sorted(os.listdir(os.path.dirname(at))): print("  ", f, os.path.getsize(os.path.join(os.path.dirname(at), f)))
