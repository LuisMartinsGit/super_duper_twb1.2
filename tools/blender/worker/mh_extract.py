"""mh_extract.py - reads the MakeHuman base human (hm08) out of the MPFB2 repository and writes it down as plain arrays.

Run it as `python3 -I mh_extract.py <repository> <out folder>`: what it reads was downloaded, so it is read as data only.
The base mesh, its targets, rigs, weights and mesh tables are CC0 (see LICENSE.md and LICENSE.ASSETS.md there)."""
import sys, os, json, gzip, pickle
import numpy as np

src, out = sys.argv[1], sys.argv[2]; d = os.path.join(src, "src", "mpfb", "data")
V, VT, F, FT, FG, groups = [], [], [], [], [], []
for line in open(os.path.join(d, "3dobjs", "base.obj")):
    p = line.split()
    if not p: continue
    if p[0] == "v": V.append([float(x) for x in p[1:4]])
    elif p[0] == "vt": VT.append([float(x) for x in p[1:3]])
    elif p[0] == "g": groups.append(p[1])
    elif p[0] == "f":
        a = [q.split("/") for q in p[1:]]; assert len(a) in (3, 4), len(a); a = a + [a[-1]] * (4 - len(a))
        F.append([int(q[0]) - 1 for q in a]); FT.append([int(q[1]) - 1 for q in a]); FG.append(len(groups) - 1)
targets = {}
for root, _, files in os.walk(os.path.join(d, "targets")):
    for f in files:
        if not f.endswith(".target.gz"): continue
        name = os.path.relpath(os.path.join(root, f), os.path.join(d, "targets"))[:-len(".target.gz")].replace(os.sep, "/"); idx, off = [], []
        for line in gzip.open(os.path.join(root, f), "rt"):
            p = line.split()
            if len(p) == 4 and not line.startswith("#"): idx.append(int(p[0])); off.append([float(x) for x in p[1:]])
        targets[name] = (np.array(idx, np.int32), np.array(off, np.float32).reshape(-1, 3))
J = lambda *a: json.load(open(os.path.join(d, *a)))
Z = lambda *a: json.load(gzip.open(os.path.join(d, *a), "rt"))
raw = dict(V=np.array(V, np.float32), VT=np.array(VT, np.float32), F=np.array(F, np.int32), FT=np.array(FT, np.int32), FG=np.array(FG, np.int32), groups=groups, targets=targets,
           macro=J("targets", "macrodetails", "macro.json"), vgroups=J("mesh_metadata", "basemesh_vertex_groups.json"), config=J("mesh_metadata", "hm08_config.json"),
           rigs={n: J("rigs", "standard", f"rig.{n}.json") for n in ("default", "game_engine")}, weights={n: J("rigs", "standard", f"weights.{n}.json")["weights"] for n in ("default", "game_engine")},
           uv_layers={f[:-len(".json.gz")]: Z("uv_layers", f) for f in sorted(os.listdir(os.path.join(d, "uv_layers")))},
           mirror=open(os.path.join(d, "mesh_metadata", "hm08.mirror")).read())
pickle.dump(raw, open(os.path.join(out, "raw.pkl"), "wb"), 4)
from PIL import Image
np.savez_compressed(os.path.join(out, "masks.npz"), **{n.replace("-", "_"): np.asarray(Image.open(os.path.join(d, "textures", f"mpfb_{n}.jpg")).convert("L").resize((1024, 1024), Image.LANCZOS), np.uint8) for n in ("lips", "ears", "eyelids", "face", "fingernails", "inside-mouth")})
print(len(V), "places,", len(F), "faces,", len(groups), "groups,", len(targets), "targets")
