"""breakit.py frac|sim|story|geo|plan: one of these buildings through the tools that break and build the Fortress (../../shapes, set). Which one: B0=guild3. make.py runs it."""
import sys, os, time, json, math, pickle, random
HERE = os.path.dirname(os.path.abspath(__file__)); W, OUT = os.environ["TWB_WORK"] + "/", os.environ["TWB_CLIPS"] + "/"; sys.path[:0] = [W+"set", W+"shapes", W+"paint", W+"age0"]
sys.path.insert(0, HERE); import cfg_eco as Q; sys.modules["cfg9"] = Q; sys.path.pop(0)
import numpy as np
from env9 import *
import bpy, bmesh
D = pickle.load(open(OUT + Q.B + ".pkl", "rb")); V3 = frac6.V
# Alanthor's own stuffs under the small buildings' key
for m, k in ((dress6, "BITS"), (dress6, "COAT"), (dress6, "DARK"), (fall6, "SHADE")): getattr(m, k)["ag"] = getattr(m, k)["al"]
dress6.BITS["ag"] = [((("brkw" if m == "wstone" else m),) + tuple(r)) for m, *r in dress6.BITS["al"]]
if Q.BITS: dress6.BITS["ag"] = list(Q.BITS) + dress6.BITS["ag"]                              # what else lies about where this one fell
for m in list(sys.modules.values()):
    if getattr(m, "__name__", "") in ("frac6", "geo8"):
        m.CLOTH = tuple(m.CLOTH) + Q.CLOTH + ("aetherl", "aetherm", "aetherc", "warm", "forge", "ear", "hay", "pool"); m.CORE.update(old="brka", mega="brka", fstone="brka", dstone="brka", red="splint", redd="splint", tile="brka", cream="brka", ore="brka", rust="brka")
sim6.SOFTM = tuple(sim6.SOFTM) + Q.CLOTH
for m in (dress6, move7): m.BURN = tuple(m.BURN) + Q.CLOTH + ("hay", "ear", "cream", "gold", "dkiron", "brass")
KE = dict(aether=("aether", 26.), warm=("sun", 20.), fire=("fire", 26.))
def lamps_():
    """Our lamps by the toolchain's kinds and strengths."""
    o = []
    for x, y, z, r, g, b, reach in D["lamps"]: k = "aether" if b > r else "sun" if r/max(g, 1e-6) < 2.4 else "fire"; o.append((x, y, z, k, max(r, b)/dict(aether=.329, sun=.253, fire=.329)[k]*dict(aether=26., sun=20., fire=26.)[k]))
    return o
def movers_():
    o = []
    for i, e in enumerate(D["movers"]): o.append(dict(kind=e["kind"], pivot=e["pivot"], axis=e["axis"], turn=e["turn"], beat=e["turn"] if e["kind"] == "rock" else e["beat"], tilt=e["tilt"], bob=e["bob"], groups=sorted({f"{p['gp']}@{i}" for p in D["pieces"] if p["mv"] == i})))
    return o
def gather(k=None, st=None, L=None):
    """Our pieces as the tools want them: whole polygon bodies with texture places and shading normals. The number behind # leads back to the standing building."""
    out = []; bpy.ops.wm.read_factory_settings(use_empty=True)
    for i, p in enumerate(D["pieces"]):
        bm = bmesh.new(); T = p["T"].reshape(-1, 3); key = np.round(T*4000).astype(np.int64); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); inv = inv.ravel(); vs = [bm.verts.new(T[j]) for j in first]; uv = bm.loops.layers.uv.new("uv"); nl = bm.loops.layers.float_vector.new("nn"); bm.faces.layers.int.new("cap"); N, U = p["N"].reshape(-1, 3), p["U"].reshape(-1, 2)
        for f in range(len(T)//3):
            q = inv[3*f:3*f+3]
            if len(set(q)) < 3: continue
            try: a = bm.faces.new([vs[j] for j in q])
            except ValueError: continue
            for e, l in enumerate(a.loops): l[uv].uv = U[3*f+e]; l[nl] = V3(N[3*f+e])
        bm.normal_update()
        if not len(bm.faces): bm.free(); continue
        out.append(dict(mt=p["m"], nm=f"{p['nm']}#{i}", gp=p["gp"] + (f"@{p['mv']}" if p["mv"] >= 0 else ""), sm=p["sm"], bm=bm, closed=all(len(x.link_faces) == 2 for x in bm.edges)))
    return out, lamps_(), [], movers_()
frac6.gather = gather; geo8.gather = gather
geo8.STONE["ag"] = (.62, .62, .36) if Q.SMALL else (.74, .74, .42)
_plan = sim6.plan
def plan_(w):
    """What the balls say, and then: whatever is no longer held by anything that stands comes down with what held it."""
    from scipy.spatial import cKDTree
    st, top = _plan(w); n = len(w.ch); R = np.random.default_rng(1); P, I = [], []
    for k in range(-1, n):
        t = w.T[w.K == k].astype(float)
        if not len(t): continue
        a = np.linalg.norm(np.cross(t[:, 1]-t[:, 0], t[:, 2]-t[:, 0]), axis=1)/2; m = np.maximum(1, np.minimum(60, np.round(a/.0025))).astype(int); i = np.repeat(np.arange(len(t)), m); u, v = R.random(len(i)), R.random(len(i)); f = u+v > 1; u[f], v[f] = 1-u[f], 1-v[f]; q = np.concatenate([t.reshape(-1, 3), t[i, 0] + (t[i, 1]-t[i, 0])*u[:, None] + (t[i, 2]-t[i, 0])*v[:, None]]); P.append(q); I.append(np.full(len(q), k))
    P, I = np.concatenate(P), np.concatenate(I); pr = cKDTree(P).query_pairs(.045, output_type="ndarray"); a, b = I[pr[:, 0]], I[pr[:, 1]]; d = a != b; e, cnt = np.unique(np.stack([np.minimum(a[d], b[d]), np.maximum(a[d], b[d])], 1), axis=0, return_counts=True); A = [set() for _ in range(n+1)]
    for (x, y), c in zip(e, cnt):
        if c >= 2: A[x].add(int(y)); A[y].add(int(x))                               # A[-1] is what never moves
    lo = np.array([x["lo"][2] for x in w.ch]); soft = [x["name"].startswith("cloth") for x in w.ch]; gone = [x["kind"] == "gone" for x in w.ch]
    for s in () if getattr(Q, "BLOW", False) else (1, 2):                             # what breaks at one blow is held by all of itself until then
        for _ in range(12):
            held = set(); todo = [k for k in A[-1] if k >= 0 and st[k] > s and not gone[k]] + [k for k in range(n) if (lo[k] < .06 or Q.floats and Q.floats(w.ch[k]["name"])) and st[k] > s and not gone[k]]
            while todo:
                k = todo.pop()
                if k in held: continue
                held.add(k); todo += [j for j in A[k] if j >= 0 and j not in held and st[j] > s and not gone[j] and not soft[k]]
            fall_ = [k for k in range(n) if st[k] > s and k not in held and not gone[k]]
            # and a thing held only from the side by something much lighter does not count as held: a leg must be under it
            if not fall_: break
            st[fall_] = s
    c = w.c
    for k in range(n):
        if gone[k]: j = min((q for q in range(n) if w.ch[q]["name"].startswith("sprinkler")), key=lambda q: np.linalg.norm(c[q]-c[k]), default=None); st[k] = st[j] if j is not None else st[k]
    print("   stages", {s: int((st == s).sum()) for s in (1, 2, 3)}, "| first:", [w.ch[k]["name"] for k in np.where(st == 1)[0]][:14]); return st, top
sim6.plan = plan_
_loose, _drop = move7.Story.loose, move7.drop
move7.drop = lambda T, xy, *a: _drop(T, np.asarray(xy, float).reshape(-1, 2), *a)
def loose_(s):
    """What breaks at one blow has nothing that comes down in the first stretches: they shed nothing then, but want something to shed it from."""
    st = s.st.copy(); none = [q for q in (1, 2) if not (st == q).any()]
    for i, q in enumerate(none): s.st[i] = q
    _loose(s); s.st[:] = st
move7.Story.loose = loose_
def story():
    """Everything the fall's file needs, as plain arrays."""
    import show7; from export7 import seen_ever
    t0 = time.time(); st = move7.Story(Q.FID); ao, so, gao, vi = show7.bake(st); vis = seen_ever(st); N = move7.N; nt = st.L[1].shape[1]; mid = np.zeros((nt, 3)); have = np.zeros(nt, bool)
    for q in (1, 2, 3): on = st.S[q] > .02; i = on.argmax(0); k = on.any(0) & ~have; mid[k] = st.L[q][i[k], np.flatnonzero(k)]; have |= k
    T, NN, U, G = (np.concatenate([b[i] for b in st.blocks]) for i in (0, 1, 2, 4)); P = np.asarray(st.P); blk = np.concatenate([np.full(len(b[0]), i) for i, b in enumerate(st.blocks)]); cb = getattr(st, "cb", -1); H = N[1]+N[2]+N[3]+3; mix = np.zeros((H, nt, 2)); r = 0
    for q in (1, 2, 3):
        for i in range(N[q]+1): a, b = st.mix(q, i); mix[r, :st.nc, 0], mix[r, :st.nc, 1] = a, b; r += 1
    A, Bq, S = (np.concatenate([x[q] for q in (1, 2, 3)]) for x in (st.L, st.Q, st.S)); Bq = Bq.copy()
    for i in range(1, H): sg = np.sign((Bq[i]*Bq[i-1]).sum(1)); Bq[i] *= np.where(sg == 0, 1, sg)[:, None]
    top, rest = [], []
    for q in range(4): T_, _, v, _ = st.at(max(q, 1), N[q] if q else 0); top.append(float(T_[v][..., 2].max())); rest.append(T_[v])
    lc = lambda k: [float(x) for x in np.array(dress6.LAMPC[k])/39.5*.5]; W_ = lambda e: [float(e[0]), float(e[1])] if e else [-1., 0.]
    fires = [[*e["p"], *[e["sz"].get(q, 0) for q in (0, 1, 2, 3)], *W_(e["born"]), *W_(e.get("die")), e.get("lamp", 0) if e.get("soot") else -1, len(e["cards"])] for e in st.F]; cards = [c for e in st.F for c in e["cards"]]; by = lambda b: [b[q] for q in ("h", "w0", "w1", "alpha", "shade")] if b else [-1.]*5
    plumes = [[e["x"], e["y"], e["z"], e["n"], e["seed"], e["gl"], *W_(e["born"]), *W_(e["die"]), *[x for q in (0, 1, 2, 3) for x in by(e["by"].get(q))]] for e in st.plumes]
    d = dict(T=T, N=NN, U=U, G=G, P=P, blk=blk, cb=cb, vis=vis, ao=ao, so=so, gao=gao, mid=mid, loc=A, quat=Bq, size=S, mix=mix, pm=np.array(st.pm), pieces=st.pieces, nc=st.nc, cl=st.cl if cb >= 0 else None, off=np.cumsum([0] + [len(b[0]) for b in st.blocks]), fires=fires, cards=cards,
        torch=[[*e["p"], *e["card"], *W_(e["die"])] for e in st.torch], lamps=[[*l["p"], *lc(l["kind"]), l["e"], int(l["kind"] == "fire"), *W_(l["die"])] for l in st.lamp], plumes=plumes, dust={q: st.D[q] for q in (1, 2, 3)}, stop=[W_(e) for e in st.stop], gone=[int(k) for k in np.where(st.gone)[0]], rows=[N[1]+1, N[2]+1, N[3]+1], fps=move7.FPS, stones=[int(st.stone0), int(st.nstone)],
        shade=fall6.SHADE["ag"], coat=list(dress6.COAT["ag"]), coatk=list(move7.COATK), glowk=list(move7.GLOWK), burnt=list(move7.BURNT), firelamp=lc("fire"), top=top)
    pickle.dump(d, open(OUT + Q.B + "_story.pkl", "wb")); print(Q.B, "story:", len(T), "triangles,", nt, "tracks,", len(st.pieces), "pieces, tops", np.round(top, 2), "fires", len(fires), "plumes", len(plumes), "dust", {q: len(st.D[q]) for q in (1, 2, 3)}, "lamps", len(st.lamp), "stops", d["stop"], round(time.time()-t0, 1), "s", flush=True)
if __name__ == "__main__":
    a = sys.argv[1]; t = time.time()
    if a == "frac": frac6.crack(Q.FID, target=Q.NC)
    if a == "sim": sim6.fall(Q.FID, int(sys.argv[2]) if len(sys.argv) > 2 else 3)
    if a == "story": story()
    if a == "geo": geo8.parts(Q.FID)
    if a == "plan": sys.path.insert(0, HERE); import rise; rise.run(Q, D, OUT)
    print("   ", Q.B, a, round(time.time()-t, 1), "s", flush=True)
