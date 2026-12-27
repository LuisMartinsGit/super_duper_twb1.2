"""The heavier buildings as Blender objects, for every tool that wants a model: built, tucked into their plots, faces turned outwards.
usage: scene9.py <names> writes data/geo (site1 age01 al1 .. ru3 house1 barracks1 ... houseal1 .. templeal1 vaultal1 ..)"""
import sys, os, json, math
sys.path[:0] = [p for p in ("<work>/shapes",) if p not in sys.path]; sys.path += [p for p in ("<work>/heavy", "<work>/age0", "<work>/temple_vault", "<work>/feraldis", "<work>/runai") if p not in sys.path]
import bpy, numpy as np
FLIP = "<work>/data_heavy/flips.json"; HG = "<work>/data_heavy/geo/"
LIM = dict(house=(2, 2), lookout=(2, 2), gatherer=(2, 2), ironpit=(2, 2), veilpit=(2, 2), barracks=(4, 4), temple=(4, 4), vault=(4, 4), palsection=(1.5, .62), palhub=(2.06, 2.06), palgate=(4.5, 1.5), templeal=(4, 4), vaultal=(4, 4), houseal=(2, 2))
import skin_fe, skin_ru; LIM.update({n: (s/2, s/2) for n, s in (*skin_fe.SIZE.items(), *skin_ru.SIZE.items())}); LIM.update(stakeseg=(1.5, .75), stakehub=(2.06, 2.06), stakegate=(4.5, 1.7), staketower=(1.85, 1.95))
MATES = {"stake": "S", "stake point": "S", "palisade trunk": "P", "trunk point": "P", "banner": "B", "banner bar": "B", "bar knob": "B", "hip": "H", "hip shoe": "H", "post foot": "O", "post cap": "O", "lacquer post": "O", "post band": "O", "post ring": "O", "verge roll": "V", "verge roll end": "V"}
_K = [None, None]
def _kit(st):
    fam = "al" if st in ("al", "fe", "ru", "houseal") else "tv" if st in ("templeal", "vaultal") else "fh" if st in skin_fe.NAMES else "rh" if st in skin_ru.NAMES else "ag"
    if _K[0] is None:
        import importlib; keep = list(sys.path); _K[:] = [fam, importlib.import_module(dict(al="heavy5", tv="temple_vault", fh="feraldis", rh="runai", ag="heavy")[fam])]; sys.path[:] = keep
    assert _K[0] == fam, "one kit per run"; return _K[1]
def box_of(o): v = np.empty(3*len(o.data.vertices)); o.data.vertices.foreach_get("co", v); v = v.reshape(-1, 3); M = np.array(o.matrix_world); v = v @ M[:3, :3].T + M[:3, 3]; return np.concatenate([v.min(0), v.max(0)]) if len(v) else np.zeros(6)
def scene(k, st, L):
    H = _kit(st); col = H.scene_(k, st, L); bpy.context.view_layer.update(); ob = [o for o in col.all_objects if o.type == "MESH"]; nm = [o.name.split(".")[0] for o in ob]; gp = [o.users_collection[0].name for o in ob]; B = np.array([box_of(o) for o in ob]); f = f"{st}{L}"
    lx, ly = LIM.get(st, (5, 5)); T = np.array([lx, ly]) - .002; ex = np.maximum(B[:, 3:5] - T, 0) - np.maximum(-T - B[:, :2], 0); ex[[g.split(" | ")[1] == "Underground base" or n == "base" for g, n in zip(gp, nm)]] = 0; done = np.zeros(len(ob), bool)
    for i in np.flatnonzero(np.abs(ex).max(1) > 0):
        if done[i]: continue
        m = MATES.get(nm[i], nm[i]); c = (B[i, :2]+B[i, 3:5])/2; g = [i] + [q for q in range(max(0, i-9), min(len(ob), i+10)) if q != i and MATES.get(nm[q], nm[q]) == m and gp[q] == gp[i] and np.hypot(*((B[q, :2]+B[q, 3:5])/2 - c)) < .42]; d = ex[g]; s = np.where(np.abs(d.max(0)) > np.abs(d.min(0)), d.max(0), d.min(0)); done[g] = True
        for q in g: M = ob[q].matrix_world.copy(); M.translation.x -= s[0]; M.translation.y -= s[1]; ob[q].matrix_world = M
    bpy.context.view_layer.update(); fl = json.load(open(FLIP)).get(f, []) if os.path.exists(FLIP) else []
    if fl:
        B = np.array([box_of(o) for o in ob]); names = np.array(nm); seen = set()
        for a, *b in fl:
            c = np.flatnonzero(names == a); d = np.abs(B[c] - np.array(b)).max(1) if len(c) else np.zeros(0); d = np.array([v if int(q) not in seen else 9 for v, q in zip(d, c)])
            if len(d) and d.min() < .12: q = int(c[d.argmin()]); seen.add(q); o = ob[q]; o.data = o.data.copy() if o.data.users > 1 else o.data; o.data.flip_normals()
        if len(seen) < len(fl): print(f, len(fl)-len(seen), "turned pieces not found")
    return col
def key(p): return [p[1], *[round(float(v), 1) for v in p[3]]]
if __name__ == "__main__":
    import dump5, time; dump5.OUT = HG; dump5.scene = scene
    for n in sys.argv[1].split(","): t = time.time(); _kit(n[:-1]); _K[0] == "ag" and __import__("dump0"); _K[0] in ("tv", "fh", "rh") and __import__("tx0").into(dump5); dump5.OUT = HG; dump5.scene = scene; print(n, *dump5.dump("A", n[:-1], int(n[-1])), round(time.time()-t, 1), "s", flush=True)
