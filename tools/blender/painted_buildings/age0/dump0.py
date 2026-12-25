"""Every building of the Age 0 set as plain arrays for the renderer, with the fortress dumper."""
import os, sys, time
os.environ.setdefault("GEO_OUT", "<work>/data_age0/geo/")
import bpy, tx0, kit0
import dump5, fort, kit_fe
import set0
GEO = dump5.OUT; tx0.into(dump5)
def scene(k, st, L): col = bpy.data.collections.new(f"{k} {st} {L}"); bpy.context.scene.collection.children.link(col); kit0.begin(col); kit_fe.RW.seed(101); fort.MOVE.clear(); fort.FX.clear(); kit0._TOP.clear() if hasattr(kit0, "_TOP") else None; set0.SET[st](); [o.__setitem__("mat", "b" + o["mat"][1:]) for o in col.all_objects if o.get("mat") in ("alog", "alogd")]; return col
dump5.scene = scene
SOFT = dict(grainm=.80, gdry=.70, ggrn=.70, leaf0=.45, leaf1=.45)                # leaves and stalks take the light mostly as a whole, not blade by blade
def soften(n):
    """Turns the normals of grain, grass and leaves upwards, so a field reads as one surface."""
    import numpy as np, json; fn = GEO + f"A_{n}1.npz"; z = dict(np.load(fn)); q = json.load(open(fn[:-4] + ".json"))["pieces"]; k = np.array([SOFT.get(p[0], 0) if p[1] in ("standing grain", "ears", "grass", "bush leaves", "vine leaves", "loose ears", "sheaf") else 0 for p in q], np.float32)[z["P"]]
    if k.any(): N = z["N"]; up = np.zeros_like(N); up[..., 2] = 1; N = np.where(N[..., 2:] < 0, -N, N); k = k[:, None, None]; N = N*(1-k) + up*k; z["N"] = (N/np.linalg.norm(N, axis=2, keepdims=True)).astype(np.float32); np.savez(fn, **z)
if __name__ == "__main__":
    if not os.path.exists(GEO + "A_men1.npz"): import shutil; [shutil.copy("<work>/data/geo5t/A_men1." + e, GEO) for e in ("npz", "json")]
    for n in (sys.argv[1].split(",") if len(sys.argv) > 1 else list(set0.SET)): t = time.time(); r = dump5.dump("A", n, 1); soften(n); print(n, *r, round(time.time()-t, 1), "s", flush=True)
