"""make.py - makes one siege engine (Blender 5.1, no window):

    blender -b --factory-startup --python make.py -- Cannon <out folder> [shape | draft | full | again]

shape: a picture of the plain model; draft: small sheets, quickly; full: the sheets the game gets, and the FBX;
again: the sheets once more from what the last full run baked (<name>_baked.npz), in seconds."""
import os, sys, time
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.dont_write_bytecode = True
import random
import bpy
import numpy as np
import engine, engines

name, out, how = (sys.argv[sys.argv.index("--") + 1:] + ["full"])[:3]
t0 = time.time(); random.seed(7); engine.fresh(); obs = engine.build(engines.ENGINES[name]()); T = engine.tris(obs)
print(f"{name}: {len(obs)} objects, {sum(T.values())} triangles; " + ", ".join(f"{k} {v}" for k, v in T.items()), flush=True)
os.makedirs(out, exist_ok=True)
LOOKS = {"bare": ({"", "shot0", "head0"}), "best": ({"", "level3", "shot3", "plate3", "tech", "head1"}), "mid": ({"", "level2", "shot2", "plate1", "head0"})}


def show(which):
    for o in obs.values(): o.hide_render = o.get("gear", "") not in LOOKS[which]


if how == "shape":
    lit = {"Paint": None, "Enamel": None}
    for n in engine.SLOTS[:2]:
        g = engine.Nodes(bpy.data.materials[n]); b = g("ShaderNodeBsdfPrincipled", Base_Color=g.attr("Col") if n == "Paint" else (.04, .12, .75, 1), Roughness=.5); g.t.links.new(b.outputs[0], g("ShaderNodeOutputMaterial").inputs[0])
    engine.aether_nodes(bpy.data.materials["Aether"], 3.)
else:
    engine.unwrap(obs); print(f"unwrapped at {time.time() - t0:.1f} s", flush=True)
    full = how in ("full", "again"); raw = f"{out}/{name}_baked.npz"
    if how == "again":
        z = np.load(raw); b = {}
        for k in z.files: slot, mode = k.split("_"); b.setdefault(int(slot), {})[mode] = z[k].astype(np.float32)
    else: b = engine.bake(obs, 2048 if full else 1024, 1024 if full else 512, 16 if full else 6, 96 if full else 24, log=lambda s: print(s, flush=True))
    if how == "full": np.savez(raw, **{f"{slot}_{mode}": a.astype(np.float16) for slot, m in b.items() for mode, a in m.items()})
    engine.sheets(b, out, name); engine.dressed(out, name); print(f"sheets at {time.time() - t0:.1f} s", flush=True)
engine.stage()
for which, eye, wide in (("bare", (-4.6, -6.2, 4.4), 5.6), ("best", (-4.6, -6.2, 4.4), 5.9), ("best", (5.4, 5.2, 4.2), 5.9)):
    show(which); engine.picture(f"{out}/{name}_{how}_{which}{'_back' if eye[1] > 0 else ''}.png", eye, (0, -.1, 1.1), wide)
if how in ("full", "again"):
    for o in obs.values(): o.hide_render = False
    engine.export(obs, f"{out}/{name}.fbx")
print(f"done in {time.time() - t0:.1f} s", flush=True)
