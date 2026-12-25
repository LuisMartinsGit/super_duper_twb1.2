"""The parts a fortress is put together from, for the building animation. Big masonry is cut into its stones, roofs into rows of tiles; beams, wheels and cloth stay whole. Every stone is a closed block, so nothing looks hollow while it is on its way.
usage: geo8.py <states>   writes data/build/<f>.npz and .json"""
from frac6 import *
OUT8 = "<work>/data/build/"; os.makedirs(OUT8, exist_ok=True)
STONE = dict(al=(.74, .74, .42), fe=(.82, .82, .50), ru=(.72, .72, .46), ag=(.9, .9, .6))
def parts(f):
    t0 = time.time(); pcs, lamps, fx, mv = gather("A", f[:-1], int(f[-1])); T, N, U, P, out = [], [], [], [], []; sx, sy, sz = STONE[f[:2]]; n_cut = 0
    for i, p in enumerate(pcs):
        if p["gp"] == "Keep" and p["nm"] in ("keep band", "crosshead ring", "keep line"): bmesh.ops.delete(p["bm"], geom=[x for x in p["bm"].faces if abs(x.normal.z) > .9 and math.hypot(x.calc_center_median().x, x.calc_center_median().y - .45) < 1.9], context="FACES")      # rings, not lids: the crane stands in the middle and the dome comes up through them
        v = np.array([x.co for x in p["bm"].verts]); lo, hi = v.min(0), v.max(0); d = hi-lo; s = np.sort(d); g, mt, nm = p["gp"], p["mt"], p["nm"]; cells = {(0, 0, 0): p["bm"]}
        if not STAY(g):
            core = CORE.get(mt, "")
            if mt in ("tile", "shingle", "pshing") and s[2] > .7 and nm not in ("loose shingle", "tile rib"): cells, _ = cut_grid(p["bm"], .58, .58, .26, None, p["closed"], jig=.05)
            elif mt.startswith("thatch") and s[2] > 1.3: cells, _ = cut_grid(p["bm"], .75, .75, .55, None, p["closed"], jig=.10)
            elif core.startswith("brk") and s[2] > 1.05 and s[1] > .30 and p["closed"]:
                thin = s[0] < .30; cells, _ = cut_grid(p["bm"], sx if d[0] > sx*1.45 or thin else 0, sy if d[1] > sy*1.45 or thin else 0, sz if d[2] > sz*1.5 else 0, None, True, .30, jig=.06)
            elif core == "splint" and s[2] > 1.2 and s[1] > .55 and s[0] < .30: cells, _ = cut_grid(p["bm"], .34 if d[0] > .6 else 0, .34 if d[1] > .6 else 0, 0, None, p["closed"], jig=.05, bond=0)      # boards of a deck or a wall
        for q, bm in sorted(cells.items()):
            cap = bm.faces.layers.int["cap"]; a = sum(x.calc_area() for x in bm.faces if not x[cap])
            if a < 2e-5: continue                                                                                       # deep inside of a solid block
            if len(cells) > 1: bm.normal_update(); n_cut += 1
            t, n, u, c = arrays(bm)
            if not len(t): continue
            if c.any() and TEX.get(mt):
                for z in np.where(c)[0]: fn = uv_face(V(n[z, 0]), V(t[z].mean(0)), mt, None); u[z] = [fn(V(x)) for x in t[z]]
            b = t.reshape(-1, 3); T.append(t); N.append(n); U.append(u); P.append(np.full(len(t), len(out))); out.append((mt, nm, g, [round(float(x), 3) for x in (*b.min(0), *b.max(0))], p["sm"], i, int(q[0]) if len(cells) > 1 else -1, [round(float(x), 3) for x in (*lo, *hi)]))
    T, N, U, P = (np.concatenate(x) for x in (T, N, U, P)); np.savez(OUT8 + f"{f}.npz", T=T.astype(np.float32), N=N.astype(np.float32), U=U.astype(np.float32), P=P.astype(np.int32)); json.dump(dict(pieces=out, lamps=[[round(float(x), 3) for x in l[:3]] + [l[3], float(l[4])] for l in lamps], fx=fx, movers=mv), open(OUT8 + f"{f}.json", "w")); print(f, len(pcs), "parts of the model,", n_cut, "stones and tile rows cut,", len(out), "pieces,", len(T), "triangles", round(time.time()-t0, 1), "s", flush=True)
if __name__ == "__main__":
    for f in sys.argv[1].split(","): parts(f)
