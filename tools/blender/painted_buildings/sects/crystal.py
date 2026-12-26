"""Cut crystal for painted buildings: closed bodies with flat faces, painted in three tones of a sect's colour (look.py), light in their gaps and along their edges.
What is of stone, metal, tile and cloth is put round them with Alanthor's own parts (../economy/kit.py)."""
import numpy as np
from goods import *

# ── closed bodies ──
def body(P, T=None):
    """The convex body round these places: corners, triangles, and its flat faces as rings of corners with the way they look."""
    from scipy.spatial import ConvexHull
    P = np.asarray([V(p) for p in P], float); M = np.eye(4) if T is None else T; P = P @ M[:3, :3].T + M[:3, 3]; h = ConvexHull(P); F = []
    for s, e in zip(h.simplices, h.equations): a, b, c = P[s]; F.append(tuple(s) if np.dot(np.cross(b-a, c-a), e[:3]) > 0 else tuple(s[::-1]))
    u, inv = np.unique(np.array(F), return_inverse=True); W, F = P[u], inv.reshape(-1, 3); n = np.cross(W[F[:, 1]]-W[F[:, 0]], W[F[:, 2]]-W[F[:, 0]]); ar = np.linalg.norm(n, axis=1); F, n, ar = F[ar > 1e-7], n[ar > 1e-7], ar[ar > 1e-7]; n /= ar[:, None]; left = set(range(len(F))); sides = []
    while left:
        i = max(left, key=lambda k: ar[k]); q = [k for k in left if np.dot(n[k], n[i]) > .9995 and abs(np.dot(W[F[k][0]]-W[F[i][0]], n[i])) < .004]; left -= set(q) | {i}; e = {}
        for k in q:
            for a, b in ((0, 1), (1, 2), (2, 0)): e[(F[k][a], F[k][b])] = 1
        rim = {a: b for a, b in e if (b, a) not in e}; a = next(iter(rim)); ring_ = [a]
        while rim.get(ring_[-1], a) != a and len(ring_) < 99: ring_.append(rim[ring_[-1]])
        sides.append((ring_, n[i]))
    return W, F, sides
def halves(W, T, p, n, gap=.012):
    """Both sides of a cut through a closed body, each closed again, a finger's width apart."""
    import bpy, bmesh
    out = []
    for s in (1, -1):
        bm = bmesh.new(); vs = [bm.verts.new(v) for v in W.tolist()]
        for t in T.tolist():
            try: bm.faces.new([vs[i] for i in t])
            except ValueError: pass
        nn = V(n)*s; r = bmesh.ops.bisect_plane(bm, geom=bm.verts[:]+bm.edges[:]+bm.faces[:], dist=1e-5, plane_co=tuple(V(p) - nn*gap/2), plane_no=tuple(nn), clear_outer=True); e = [x for x in r["geom_cut"] if isinstance(x, bmesh.types.BMEdge) and x.is_valid and len(x.link_faces) == 1]
        if e: bmesh.ops.holes_fill(bm, edges=e, sides=0)
        loose = [v for v in bm.verts if not v.link_faces]; bmesh.ops.delete(bm, geom=loose, context="VERTS"); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3]); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges[:], dist=1e-4); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3]); bm.verts.index_update(); out.append((np.array([v.co[:] for v in bm.verts], np.float32).reshape(-1, 3), np.array([[v.index for v in f.verts] for f in bm.faces], np.int64).reshape(-1, 3))); bm.free()
    return out
def seam(W, T, p, n, r=.03, m="gold", name="gold seam"):
    """A bead along the cut a plane makes through a body: how a broken thing is mended with gold."""
    p, n = V(p), unit(V(n)); d = (W-p) @ n; E = {}
    for t in T:
        s = [d[i] > 0 for i in t]
        if all(s) or not any(s): continue
        q = []
        for a, b in ((0, 1), (1, 2), (2, 0)):
            if s[a] != s[b]: i, j = sorted((int(t[a]), int(t[b]))); q.append((i, j))
        E.setdefault(q[0], []).append(q[1]); E.setdefault(q[1], []).append(q[0])
    at_ = lambda e: W[e[0]] + (W[e[1]]-W[e[0]])*(d[e[0]]/(d[e[0]]-d[e[1]])); left = set(E)
    while left:
        a = left.pop(); L = [a]; k = a
        while True:
            nx = [e for e in E[k] if e in left]
            if not nx: break
            k = nx[0]; left.discard(k); L.append(k)
        P = [at_(e) for e in L]; P.append(P[0]); Q = [P[0]]
        for q in P[1:]:
            if np.linalg.norm(q-Q[-1]) > r*2.2: Q.append(q)
        if len(Q) > 3: [tube([V(a), V(b)], r, m, 5, name, 0) for a, b in zip(Q, Q[1:])]

# ── what moves when a ward pulses (the game runs its "doors" from 0 to 1 and back: PaintedBuilding.Doors) ──
def swing(p, axis, angle): return moving("door", p, axis, 1., math.radians(angle))
def push(d, by, p=(0, 0, 0)):
    """What is inside, about p, goes so many metres along d: a turn too small to see about a point a hundred metres off."""
    d = unit(V(d)); a = unit(np.cross(d, V(0, 0, 1) if abs(d[2]) < .9 else V(1, 0, 0))); return moving("door", V(p) - np.cross(d, a)*100., a, 1., by/100.)

# ── crystal ──
def gem(P, m, name="crystal", T=None, cut=(), tones="dmh", edge=.0, gap=0., least=20., mend=0.):
    """A cut crystal: the body these places are the corners of. m: the sect it is of. cut: planes ((place, direction), ..) that part it into its tones, from the foot up.
    edge: how thick the light along its edges is. mend: a bead of gold so thick along every cut, which then stands a little open."""
    W, F, sides = body(P, T); M = np.eye(4) if T is None else T; B = [(W, F)]; out = []
    for p, n in cut:
        p, n = V(p) @ M[:3, :3].T + M[:3, 3], unit(M[:3, :3] @ V(n))
        if mend and (W-p).dot(n).min() < -.02 and (W-p).dot(n).max() > .02: seam(W, F, p, n, mend)
        B = [q for w, t in B for q in (halves(w, t, p, n, gap) if (w-p).dot(n).min() < -.02 and (w-p).dot(n).max() > .02 else [(w, t)]) if len(q[1]) > 3]
    order = sorted(range(len(B)), key=lambda i: B[i][0][:, 2].mean())
    for k, i in enumerate(order): out.append(obj(B[i][0].astype(float), B[i][1].tolist(), m + (tones[min(k, len(tones)-1)] if len(B) > 1 else tones[len(tones)//2]), name, 0))
    if edge:
        E = {}
        for r_, n in sides:
            for a, b in zip(r_, r_[1:] + r_[:1]): E.setdefault((min(a, b), max(a, b)), []).append(n)
        for (a, b), q in E.items():
            if len(q) == 2 and np.dot(q[0], q[1]) < math.cos(math.radians(least)) and np.linalg.norm(W[a]-W[b]) > .05: bar(W[a], W[b], edge*2, None, m + "e", "crystal edge", unit(q[0]+q[1]))
    return out
def prism(p, h, r, m, n=6, tip=.24, foot=.0, top=.86, turn=0., lean=(0, 0), seed=0, wild=.08, T=None, **k):
    """A pointed crystal of n sides that stands at p. foot: how much narrower it is where it stands (1: a point there too)."""
    R = random.Random(seed*17 + 5); x, y, z = p; w = [R.uniform(-wild, wild) for _ in range(n)]; q = lambda f, zz, i: V(x + r*f*C(turn + 360*i/n)*(1 + w[i]) + lean[0]*zz, y + r*f*S(turn + 360*i/n)*(1 + w[i]) + lean[1]*zz, z + zz); zt = [h*(1-tip)*(1 + R.uniform(-.06, .06)) for _ in range(n)]
    P = ([V(x, y, z)] if foot >= 1 else [q(1-foot, 0, i) for i in range(n)]) + [q(1, h*(tip if foot >= 1 else .30), i) for i in range(n) if foot] + [q(top, zt[i], i) for i in range(n)] + [V(x + lean[0]*h, y + lean[1]*h, z + h)]
    return gem(P, m, T=T, cut=k.pop("cut", ((V(x, y, z+h*.36), (.25, .1, 1)), (V(x, y, z+h*.70), (-.2, .2, 1)))), **k)
def blade(P, W, D, side, m, tones="dmmh", name="crystal blade", edge=.0, ridge=.30):
    """A curved blade: through the places P, W wide and D thick there, its width along side (one way, or one for each place). A width of 0 at its end is its point."""
    P = [V(p) for p in P]; n = len(P); S_ = [unit(V(s)) for s in side] if hasattr(side[0], "__len__") else [unit(V(side))]*n; t = [unit(P[min(i+1, n-1)] - P[max(i-1, 0)]) for i in range(n)]
    def cut(i):
        if W[i] < .02: return [P[i]]
        s = unit(S_[i] - t[i]*np.dot(S_[i], t[i])); o = np.cross(t[i], s); w, d = W[i]/2, D[i]/2; return [P[i] + s*w, P[i] + s*w*ridge + o*d, P[i] - s*w*ridge + o*d, P[i] - s*w, P[i] - s*w*ridge - o*d, P[i] + s*w*ridge - o*d]
    for i in range(n-1): gem(cut(i) + cut(i+1), m, name, tones=tones[min(len(tones)-1, i*len(tones)//(n-1))])
    if edge:
        for g in (0, 3): L = [cut(i)[g if len(cut(i)) > 1 else 0] for i in range(n)]; [bar(a, b, edge*2, None, m + "e", "crystal edge") for a, b in zip(L, L[1:])]
def plate(p, h, r, m, rot=0., cut=.22, bevel=.10, tones="m", name="crystal plate", slant=None, T=None, edge=.0):
    """A square plate with its corners cut and its rims bevelled, r half its side; p the middle of its foot. slant: the way a plane leans that parts it into two tones."""
    c = r*cut; k = lambda q, z: [V(a*sx, b*sy, z) for sx, sy in ((1, 1), (-1, 1), (-1, -1), (1, -1)) for a, b in ((q, q-c), (q-c, q))]; P = k(r-bevel, 0) + k(r, bevel) + k(r, h-bevel) + k(r-bevel, h); M = at(p, rot) if T is None else T
    return gem(P, m, name, M, ((V(0, 0, h/2), slant),) if slant else (), tones, edge)
def cube(c, s, m, R=None, tones="dmh", ch=.10, cut=((.35, .25, 1), (-.2, .45, 1)), name="crystal cube", steps=(), edge=.0, heart=""):
    """A cube with side s round c, its edges cut off by ch of its half side. R: how it is turned. steps: the faces ((1, 0, 0), ..) it grows on from, with one plate on the other. heart: the last of them shines."""
    a = s/2; b = a*(1-ch); M = Tm(c) @ (np.eye(4) if R is None else R); P = [V(*[sg[i]*(a if i == k else b) for i in range(3)]) for sg in ((x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)) for k in range(3)]
    q = [(V(0, 0, a*(-.38 + .76*i/max(1, len(cut)-1))) if len(cut) > 1 else V(0, 0, 0), n) for i, n in enumerate(cut)]; q = [(M[:3, :3].T @ p, M[:3, :3].T @ V(n)) for p, n in q]; gem(P, m, name, M, q, tones, edge)
    for f in steps:
        n = V(f); u = V(n[1], n[2], n[0]); w = np.cross(n, u); u, w = unit(u), unit(w); F = np.eye(4); F[:3, 0], F[:3, 1], F[:3, 2], F[:3, 3] = u, np.cross(n, u), n, n*(a-.01)
        for i, (k, h, t) in enumerate(((.70, .055, "h"), (.40, .10, heart or "m"))): plate((0, 0, 0), s*h + .01, a*k, m, 0, .0, min(.03, s*.02), t, "crystal step", None, M @ F)
