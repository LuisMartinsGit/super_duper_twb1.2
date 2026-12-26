"""packit.py fall|build ids: writes <id>_fall.bytes and <id>_build.bytes as the game reads them (PaintedFallData.cs, PaintedRiseData.cs).
show ids 1:30,2:72 and rise ids 0.3,0.8 write single moments of them as buildings that stand still, to look at (stretch:picture; share of the work)."""
import sys, os, pickle, time, math, ctypes, numpy as np, cv2
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")); import bake, look, where
from bake import File, mesh, classes, fp, f32, i32, cf, SK, SCALE
IN, OUT, STILLS = where.at("clip", ""), where.at("files", ""), where.at("stills", ""); [os.makedirs(d, exist_ok=True) for d in (OUT, STILLS)]
small = lambda g: (cv2.resize(np.asarray(g, np.float32), (128, 128), interpolation=cv2.INTER_AREA)*255).clip(0, 255).astype(np.uint8)
q16 = lambda a: np.round(np.asarray(a)/16*32767).clip(-32767, 32767).astype(int)
def oct_(v):
    v = np.asarray(v, float); l = np.abs(v).sum(1); l[l == 0] = 1; x, y = v[:, 0]/l, v[:, 1]/l; neg = v[:, 2] < 0; x, y = np.where(neg, (1-np.abs(y))*np.where(x >= 0, 1, -1), x), np.where(neg, (1-np.abs(x))*np.where(y >= 0, 1, -1), y); return np.round((x+1)*127.5).astype(int) + (np.round((y+1)*127.5).astype(int) << 8) - 32768
class Whole:
    """The standing building, as its pieces are."""
    def __init__(s, id):
        s.D = pickle.load(open(IN + id + ".pkl", "rb")); s.pc = s.D["pieces"]; s.T = np.concatenate([p["T"] for p in s.pc]); s.P = np.concatenate([np.full(len(p["T"]), i) for i, p in enumerate(s.pc)]); s.first = np.searchsorted(s.P, np.arange(len(s.pc)+1)); s.G, s.E = classes(s.T, s.P, [p["sm"] for p in s.pc]); s.height = float(s.T[..., 2].max()); s.top = max(3.5, s.height*.9)
        s.K = type("K", (), {})(); s.movers = s.D["movers"]
    def rows(s, pieces, near=.1):
        """What is painted how: pieces that were cut out of the standing building keep its rows to the letter."""
        o = np.zeros((len(pieces), 9, 4)); to = np.full(len(pieces), -1)
        for j, p in enumerate(pieces):
            nm = p[1]; i = int(nm.rsplit("#", 1)[1]) if "#" in nm else -1
            if i >= 0 and not nm.startswith("broken "): to[j] = i; o[j] = look.row(i, p[0], s.pc[i]["T"].reshape(-1, 3))
            else: b = np.array(p[3], float).reshape(2, 3); o[j] = look.row(j if i < 0 else i, p[0], b)
        return o, to
    def carried(s, T0, P, to, sm):
        """Flat faces and worn edges of a cut-up copy: the standing building's own; the cuts are no edges."""
        n = len(T0); Gt, ct = np.empty(n, np.int32), np.empty(3*n, np.int8); A, B, C = f32(T0), f32(s.T), i32(s.first); q = i32(to[P]); gs, es = i32(s.G), np.ascontiguousarray(s.E.reshape(-1), np.int8); lost = SK.carry(n, fp(A), fp(q), len(s.T), fp(B), fp(C), fp(gs), fp(es), fp(Gt), fp(ct)); own = Gt < 0; ct = ct.reshape(-1, 3)
        if own.any(): g2, c2 = classes(T0[own], P[own], sm); Gt[own] = g2 + len(s.T); ct[own] = c2
        return Gt, ct, lost
def qrot(q, v): w, u = q[:, :1], q[:, 1:]; t = 2*np.cross(u, v); return v + w*t + np.cross(u, t)
class Fall:
    def __init__(s, id):
        s.id = id; s.w = Whole(id); d = s.d = pickle.load(open(IN + id + "_story.pkl", "rb")); G = d["G"]; s.base = np.where((G >= 0)[:, None], d["mid"][np.maximum(G, 0)], 0.); s.T0 = d["T"] + s.base[:, None]; s.R, s.to = s.w.rows(d["pieces"]); s.sm = [p[4] for p in d["pieces"]]; s.G, s.E, s.lost = s.w.carried(s.T0, d["P"], s.to, s.sm); s.pic = s.R[:, 7, 0] >= 0; s.U = np.where(s.pic[d["P"]][:, None, None], d["U"], 0.)
    def save(s):
        t0 = time.time(); d = s.d; f = File(); nt = len(d["mid"]); H = sum(d["rows"]); keep = d["vis"]; cl = d["blk"] == d["cb"]; mv = d["pm"][d["P"]]+1; one = lambda a, z: np.concatenate([a.reshape(nt*H, -1), np.tile(np.array([z]), (H, 1))])
        def part(pre, m, more=()):
            ix = np.where(m & keep)[0]; g = np.where(d["G"][ix] >= 0, d["G"][ix], nt); y = np.round(d["ao"][ix]*255).clip(0, 255).astype(int); z = np.concatenate([np.round(d["so"][ix][..., 1:]*255).clip(0, 255), np.repeat(np.repeat(mv[ix][:, None, None], 3, 1), 1, 2)], 2).astype(int)
            return mesh(f, pre, d["T"][ix], d["N"][ix], s.U[ix], d["P"][ix], s.G[ix], s.E[ix], [("y", y, "b", False), ("z", z, "b", False), ("x", np.repeat(g, 3)[:, None], "H", True)] + [(a, q[ix - d["off"][d["cb"]]].reshape(len(ix)*3, -1), "h", True) for a, q in more], at_=s.base[ix][:, None])
        n, v = part("", ~cl); nc = vc = 0
        if d["cb"] >= 0 and (cl & keep).any(): nc, vc = part("cloth.", cl, [("abc"[q-1], np.concatenate([q16(d["cl"]["q"][q]), oct_(d["cl"]["n"][q].reshape(-1, 3)).reshape(-1, 3, 1)], 2)) for q in (1, 2, 3)])
        f.put("rows", s.R.reshape(-1, 36), "f"); f.put("movers", bake.movers(s.w.movers) if s.w.movers else np.zeros((0, 16)), "f")
        f.put("loc", one(q16(d["loc"]).transpose(1, 0, 2), [0, 0, 0]), "h", True); f.put("quat", one(np.round(d["quat"]*32767).clip(-32767, 32767).astype(int).transpose(1, 0, 2), [32767, 0, 0, 0]), "h", True); f.put("size", one(np.round(d["size"]*255).clip(0, 255).astype(int).T, [255]), "b", True); f.put("mix", one(np.round(d["mix"]*255).clip(0, 255).astype(int).transpose(1, 0, 2), [0, 0]), "b", True); f.put("mid", np.concatenate([q16(d["mid"]), np.zeros((1, 3), int)]), "h")
        for k in ("fires", "cards", "torch", "lamps", "plumes"): f.put(k, d[k], "f")
        [f.put(f"dust{q}", d["dust"][q], "f") for q in (1, 2, 3)]; f.put("stop", d["stop"], "f"); f.put("gone", d["gone"], "i"); f.put("numbers", [*d["rows"], d["fps"], *d["stones"], d["shade"], *d["coat"], *d["coatk"], *d["glowk"], *d["burnt"], *d["firelamp"], s.w.top, *d["top"]], "f")
        T1, _, on = s.at(1, 0); f.put("ring", bake.foot(T1[on]), "b"); f.put("shades", np.concatenate([small(g) for g in d["gao"]]), "b"); size = f.save(OUT + s.id + "_fall.bytes"); print(f"{s.id} falls: {n} triangles {v} corners, cloth {nc}, {len(s.R)} pieces, {nt} tracks, {s.lost} faces of their own, tops {np.round(d['top'], 2)}, {size/1e6:.2f} MB, {time.time()-t0:.1f} s", flush=True)
    def at(s, q, i):
        """Corners, normals, what is there, at picture i of stretch q (0: whole)."""
        d = s.d; r = sum(d["rows"][:q-1]) + i; L, Q, S, M = d["loc"][r], d["quat"][r], d["size"][r], d["mix"][r]; G = d["G"]; T, N = d["T"].copy(), d["N"].copy(); m = G >= 0; k = np.repeat(G[m], 3); T[m] = (qrot(Q[k], T[m].reshape(-1, 3)*S[k][:, None]) + L[k]).reshape(-1, 3, 3); N[m] = qrot(Q[k], N[m].reshape(-1, 3)).reshape(-1, 3, 3); on = ~m; on[m] = S[G[m]] > .02
        if d["cb"] >= 0: c = d["blk"] == d["cb"]; g = G[c]; a1, a2 = M[g, 0][:, None, None], M[g, 1][:, None, None]; T[c] = T[c]*(1-a1-a2) + (d["cl"]["q"][q-1]*a1 if q > 1 else 0) + d["cl"]["q"][q]*a2; n = N[c]*(1-a1-a2) + (d["cl"]["n"][q-1]*a1 if q > 1 else 0) + d["cl"]["n"][q]*a2; N[c] = n/np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-9)
        return T, N, on
    def still(s, q, i, fn):
        """One moment as a building that stands, for the viewer. Soot and dust are put into the colours piece by piece."""
        d = s.d; T, N, on = s.at(q, i); ix = np.where(on & d["vis"])[0]; k = i/(d["rows"][q-1]-1); ao = d["ao"][ix][..., q-1]*(1-k) + d["ao"][ix][..., q]*k; so = (d["so"][ix][..., q-1] if q > 1 else 0*d["so"][ix][..., 0])*(1-k) + d["so"][ix][..., q]*k; f = File(); R = s.R.copy(); P = d["P"][ix]; w = np.bincount(P, minlength=len(R)); m = np.bincount(P, so.mean(1), len(R))/np.maximum(w, 1); c = d["coatk"][q-1]*(1-k) + d["coatk"][q]*k; g = R[:, 4, 1] != 2; R[g, 0, :3] = (R[g, 0, :3]*(1-c*.6) + np.array(d["coat"])*c*.6)*(1-m[g])[:, None]
        mesh(f, "", T[ix], N[ix], s.U[ix], P, s.G[ix], s.E[ix], [("y", np.stack([np.round(ao*255).clip(0, 255), np.zeros((len(ix), 3))], 2).astype(int), "b", False)], np.full(len(ix), 3, np.uint8), rest=s.T0[ix]); f.put("rows", R.reshape(-1, 36), "f"); f.put("movers", np.zeros((0, 16)), "f"); f.put("lamps", np.zeros((0, 7)), "f"); f.put("flames", np.zeros((0, 9)), "f"); f.put("top", [s.w.top], "f"); f.put("ring", bake.foot(T[ix]), "b"); f.put("shade", small(d["gao"][q-1]*(1-k) + d["gao"][q]*k), "b"); f.save(fn)
if __name__ == "__main__":
    for id in sys.argv[2].split(","):
        if sys.argv[1] == "fall": Fall(id).save()
        elif sys.argv[1] == "build": import risepack; risepack.Rise(id).save()
        elif sys.argv[1] == "rise":
            import risepack; F = risepack.Rise(id)
            for a in sys.argv[3].split(","): F.still(float(a), f"{STILLS}{id}_r{int(round(float(a)*1000)):04d}.twbbuilding")
        else:
            F = Fall(id)
            for a in sys.argv[3].split(","): q, i = map(int, a.split(":")); F.still(q, i, f"{STILLS}{id}_f{q}{i:02d}.twbbuilding")
