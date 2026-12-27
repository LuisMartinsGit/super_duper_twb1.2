"""Lets the chunks fall. Three stretches, each starting where the last one ended: first damage, heavy damage, the end. The old stones are part of the ground: nothing moves them.
Writes data/wreck/<state>_sim.npz: for every stretch the place and turn of every chunk at 24 pictures a second, when it lets go, and which chunks are ground to dust."""
import sys, os, json, math, random, time
import numpy as np
import bpy
from mathutils import Matrix, Quaternion, Vector as V
from state6 import Wreck, W6D, qrot
import old6
FPS = 24; LEN = (150, 174, 132)                                                             # long enough for everything to come to rest
ZN = dict(nn=(-3.62, -3.62), pn=(3.62, -3.62), pp=(3.62, 3.62), np=(-3.62, 3.62))
def plan(w):
    """What gives way when. 1 = first damage, 2 = heavy damage, 3 = stands until the end. The match camera looks from the front left, so that is where it shows."""
    top = max(x["hi"][2] for x in w.ch if x["kind"] != "gone"); c = w.c; k3 = w.f[:2]; st = np.full(len(w.ch), 3); nm = [x["name"] for x in w.ch]
    ball = lambda p, r: np.linalg.norm(c - np.array(p), axis=1) < r; named = lambda *q: np.array([any(n.startswith(k) for k in q) for n in nm])
    tw = lambda q, z0, z1=99: np.array([(x["name"].startswith("tower " + q) or x["name"].endswith("top " + q) or (abs(m[0]-ZN[q][0]) < 1.45 and abs(m[1]-ZN[q][1]) < 1.45)) and z0 < m[2] < z1 for x, m in zip(w.ch, c)])
    if k3 == "ag":
        d1 = tw("pn", 5.3) | ball((-1.35, .55, 3.9), 1.15) | ball((1.0, -3.7, 7.4), .9); d2 = d1 | tw("pn", 3.6) | tw("nn", 3.1) | ball((-.75, .9, 4.6), 2.15) | ball((.3, -3.8, 7.0), 1.9) | named("silk")
    else:
        kz = dict(al=7.0, fe=8.2, ru=8.6)[k3]; d1 = tw("pn", 5.2 if k3 == "fe" else 5.5) | ball((-4.2, .7, 4.9), 1.6) | ball((-1.9, -3.9, 7.4), 1.1) | ball((-1.75, -1.5, kz), 1.35); d2 = d1 | tw("pn", 3.35) | tw("nn", 3.9) | tw("np", 5.6) | ball((-4.2, -.5, 4.3), 2.0) | ball((1.5, -3.9, 7.0), 1.9) | ball((-.9, -1.1, top-1.0), 2.5) | ball((-1.4, -1.6, kz), 1.9)
        if k3 == "al": d2 |= named("L3 outer ring", "L3 planet", "L3 middle ring")
        if k3 == "fe": d2 |= named("horn r", "upper wheel")
        if k3 == "ru":                                                                      # first the left gate turret's dome, over the shaft that falls (the right one follows with its own); then the room on its stone, the awning on the left and the dome; tent, minaret and the rest of the house hold to the end. Balcony, posts and dome of a gate turret go when its shaft goes, whatever part they were cut from
            one, two, end = named("portal head l"), named("isle B", "ropes B", "pavilion", "great awning 0", "portal head r", "flying dome"), named("isle A", "isle C", "ropes A", "cargo", "great awning 1", "great awning 2"); head = lambda g: (np.hypot(c[:, 0]-g*2.02, c[:, 1]+3.94) < .62) & (c[:, 2] > 8.3); one |= head(-1); two |= head(1); d1 = (d1 | one) & ~two & ~end; d2 = (d2 | d1 | two) & ~end
    st[d2] = 2; st[d1] = 1; return st, top
def hull_mesh(P, name):
    """A small convex hull round the points, a little smaller than the chunk so that neighbours do not start inside each other."""
    import bmesh
    c = (P.min(0) + P.max(0))/2; Q = c + (P-c)*.86
    if len(Q) > 400: Q = Q[np.random.default_rng(len(Q)).choice(len(Q), 400, False)]; Q = np.concatenate([Q, c + (P[np.concatenate([P.argmin(0), P.argmax(0)])]-c)*.86])
    bm = bmesh.new(); [bm.verts.new(V(q - c)) for q in np.unique(np.round(Q, 3), axis=0)]; r = bmesh.ops.convex_hull(bm, input=bm.verts[:]); bmesh.ops.delete(bm, geom=list({g for g in r["geom_interior"] + r["geom_unused"] if isinstance(g, bmesh.types.BMVert) and g.is_valid}), context="VERTS"); me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); return me, c
DENS = dict(cloth=.25, wood=.7, metal=2.2, stone=2.0)
def heavy(w):
    """Rough weight of each chunk from what it is made of."""
    import dump5
def run(w, stage, loc0, quat0, rel, dust, stat, kick, n, seed=1, pull=8.0):
    """rel: frame at which a chunk lets go (-1: does not move in this stretch). Returns place and turn, frame by frame."""
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.fps = FPS; sc.frame_start, sc.frame_end = 1, n; bpy.ops.rigidbody.world_add(); rw = sc.rigidbody_world; rw.substeps_per_frame = 14; rw.solver_iterations = 24; rw.use_split_impulse = True; rw.point_cache.frame_start, rw.point_cache.frame_end = 1, n; col = bpy.data.collections.new("RigidBodies"); sc.collection.children.link(col); rw.collection = col; R = random.Random(seed)
    # what does not move: old stones, ground, chunks that hold
    T, N, keep = w.place(loc0, quat0, hide=[k for k in range(len(w.ch)) if rel[k] >= 0 or dust[k] or w.ch[k]["kind"] == "gone"]); T = T[keep]; T = T[(T[..., 2] > -.3).any(1)]; T = np.concatenate([T, stat] if len(stat) else [T]); a = np.linalg.norm(np.cross(T[:, 1]-T[:, 0], T[:, 2]-T[:, 0]), axis=1); T = T[a > 1e-4]; G = np.array([[[-30, -30, 0], [30, -30, 0], [30, 30, 0]], [[-30, -30, 0], [30, 30, 0], [-30, 30, 0]]], float); T = np.concatenate([T, G]); me = bpy.data.meshes.new("still"); v, inv = np.unique(np.round(T.reshape(-1, 3), 4), axis=0, return_inverse=True); me.from_pydata([tuple(x) for x in v], [], [tuple(x) for x in inv.reshape(-1, 3)]); me.validate(); o = bpy.data.objects.new("still", me); sc.collection.objects.link(o); bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.rigidbody.object_add(type="PASSIVE"); o.rigid_body.collision_shape = "MESH"; o.rigid_body.friction = .75; o.rigid_body.restitution = .02; o.rigid_body.use_margin = True; o.rigid_body.collision_margin = .004; o.select_set(False)
    act = [k for k in range(len(w.ch)) if rel[k] >= 0 and not dust[k] and w.ch[k]["kind"] != "gone"]; obs = {}
    P_ = {k: w.T[w.K == k].reshape(-1, 3) for k in act}
    for k in act:
        me, c = hull_mesh(P_[k], f"c{k}"); off = V(c - w.c[k]); o = bpy.data.objects.new(f"c{k}", me); sc.collection.objects.link(o); q = Quaternion(quat0[k]); o.rotation_mode = "QUATERNION"; o.rotation_quaternion = q; o.location = V(loc0[k]) + q @ off; obs[k] = (o, off); o.select_set(True)
    if act:
        bpy.context.view_layer.objects.active = obs[act[0]][0]; bpy.ops.rigidbody.objects_add(type="ACTIVE")
        for k in act:
            o, off = obs[k]; r = o.rigid_body; r.collision_shape = "CONVEX_HULL"; soft = w.soft[k]; r.mass = .6 + min(5.0, w.ch[k]["vol"]*2.2)*(.2 if soft else 1); r.friction = .82; r.restitution = .03; r.linear_damping = .11 if not soft else .55; r.angular_damping = .22 if not soft else .7; r.use_margin = True; r.collision_margin = .004; r.use_deactivation = True; r.deactivate_linear_velocity = .22; r.deactivate_angular_velocity = .35
            f = int(rel[k]); 
            if f > 1:
                v, av = kick(k, R); q = Quaternion(quat0[k]); p0 = o.location.copy()
                r.kinematic = True; o.keyframe_insert("rigid_body.kinematic", frame=1); o.keyframe_insert("rigid_body.kinematic", frame=f); r.kinematic = False; o.keyframe_insert("rigid_body.kinematic", frame=f+1); r.kinematic = True
                o.keyframe_insert("location", frame=max(1, f-1)); o.keyframe_insert("rotation_quaternion", frame=max(1, f-1)); o.location = p0 + v/FPS; o.rotation_quaternion = Quaternion(av.normalized(), av.length/FPS) @ q if av.length > 1e-6 else q; o.keyframe_insert("location", frame=f); o.keyframe_insert("rotation_quaternion", frame=f)
    if pull and act: bpy.ops.object.effector_add(type="FORCE", location=(0, 0, 1.0)); e = bpy.context.object; e.field.strength = -pull; e.field.falloff_power = 0; e.field.use_max_distance = False; e.field.shape = "LINE"
    m = len(w.ch); L_ = np.repeat(loc0[None], n, 0).astype(np.float32); Q_ = np.repeat(quat0[None], n, 0).astype(np.float32)
    for i in range(1, n+1):
        sc.frame_set(i); dg = bpy.context.evaluated_depsgraph_get()
        for k, (o, off) in obs.items(): M = o.evaluated_get(dg).matrix_world; q = M.to_quaternion(); p = M.translation - q @ off; L_[i-1, k] = p; Q_[i-1, k] = q
    return L_, Q_
def mound(f):
    """Fine rubble in the middle of the court: hidden inside the keep while that stands, and what the big pieces come to rest on."""
    import tex6
    H = {"al": 1.15, "fe": 1.25, "ru": 1.20, "ag": .55}[f[:2]]; R_ = {"al": 2.55, "fe": 2.6, "ru": 2.55, "ag": 2.3}[f[:2]]; n = 26; g = np.linspace(-R_*1.18, R_*1.18, n); X, Y = np.meshgrid(g, g); nz = tex6.fbm(n, 4, 3, 40 + sum(map(ord, f)), .6, False); nz = nz/nz.std(); r = np.maximum(np.hypot(X, Y)/R_, np.maximum(np.abs(X), np.abs(Y))/R_*.98); Z = .36 + H*np.clip(1-r**2, -.3, 1)*(1 + .10*nz) + .055*nz; T = []
    for i in range(n-1):
        for j in range(n-1): p = [np.array([X[a, b], Y[a, b], Z[a, b]]) for a, b in ((i, j), (i, j+1), (i+1, j+1), (i+1, j))]; T += [[p[0], p[1], p[2]], [p[0], p[2], p[3]]] if (i+j) % 2 else [[p[0], p[1], p[3]], [p[1], p[2], p[3]]]
    T = np.array(T); T = T[(T[..., 2] > .30).any(1)]; return T, None
SOFTM = ("pcloth", "pwar", "tealsilk", "purpsilk", "creamsilk", "psail", "pbanr", "rug1", "rug2", "pcl0", "pban0", "pgore", "pgored", "leafm", "leafd", "hidem")
def soft_of(w):
    a = np.linalg.norm(np.cross(w.T[:, 1]-w.T[:, 0], w.T[:, 2]-w.T[:, 0]), axis=1); s = np.isin(np.array([p[0] for p in w.pieces])[w.P], SOFTM); m = w.K >= 0; n = len(w.ch); A = np.bincount(w.K[m], a[m], n); B = np.bincount(w.K[m], (a*s)[m], n); return B > .6*A
def strays(w, s, st, dust, burst, gone, rel_all, L_, TT):
    """What lands far outside the plot, or stands taller than knee-high beside it, bursts where it hits the ground; loose pieces will lie there. Old stones the Runai had in the air never do."""
    n = len(w.ch); loc = L_[-1]
    for k in range(n):
        if st[k] > s or dust[k] or gone[k] or w.ch[k]["name"].startswith("hanging"): continue
        v = TT[w.K == k].reshape(-1, 3)
        if not len(v): continue
        e = np.abs(v[:, :2]).max(1); o = e > 5.12; far = np.abs(loc[k, :2]).max(); tall = o.any() and far > 5.0 and v[o, 2].max() > .72 and v[:, 2].min() < 1.6
        if far > 5.9 or e.max() > 6.6 or loc[k, 2] < -.15 or tall: p = L_[:, k]; q = np.where((np.abs(p[:, :2]).max(1) > 5.0) & (p[:, 2] < p[-1, 2] + .9))[0]; dust[k] = s; rel_all[s-1][k] = max(2, int(q[0]) if len(q) else LEN[s-1]-10); burst[k] = 1
ORDER = {1: {"tower pn": 3, "gate": 9, "keep": 14, "wall l": 22, "tower nn": 18, "tower np": 26, "wall r": 16, "wall b": 26, "tower pp": 26}, 2: {"tower nn": 3, "wall l": 12, "tower pn": 17, "gate": 24, "keep": 31, "wall r": 26, "tower np": 42, "wall b": 38, "tower pp": 40}}
def place_of(c):
    """Which part of the fortress a chunk stands in."""
    x, y = c[0], c[1]
    if abs(x) > 2.3 and abs(y) > 2.3: return "tower " + ("n" if x < 0 else "p") + ("n" if y < 0 else "p")
    return "gate" if y < -2.75 else "wall l" if x < -3.05 else "wall r" if x > 3.05 else "wall b" if y > 3.05 else "keep"
def rows(w, s, R):
    """When each chunk lets go: one part of the fortress after the other, and within a part from the bottom up."""
    P = [place_of(c) for c in w.c]; return np.array([ORDER[s][p] for p in P]) + R.integers(0, 8, len(P)) + np.clip((w.c[:, 2] - 4.0)*1.3, 0, 9).astype(int)
def fall(f, seed=3):
    t0 = time.time(); w = Wreck(f); w.soft = soft_of(w); n = len(w.ch); st, top = plan(w); R = np.random.default_rng(seed); gone = np.array([x["kind"] == "gone" for x in w.ch]); reg = np.array([x["kind"] == "reg" for x in w.ch]); eT = np.zeros((0, 3, 3)); eP = None
    eT, _, _, eP, epc = old6.hidden(f, w.pieces)
    loc, quat = w.c.astype(np.float64).copy(), np.tile([1., 0, 0, 0], (n, 1)); dust = np.zeros(n, int); burst = np.zeros(n, int); out = {}; rel_all = np.zeros((3, n), int) - 1
    for s in (1, 2, 3):
        go = (st == s) if s < 3 else (st == 3) | (dust == 0); go &= ~gone & (dust == 0); fresh = st == s
        # ground to dust: part of the masonry, so that the heap is no bigger than what fell
        share = (.52, .50, .46)[s-1]; pr = R.random(n); small = np.array([x["vol"] for x in w.ch]); d = go & fresh & reg & ~w.soft & (pr < share); dust[d] = s
        if s < 3: t = rows(w, s, R)
        else: q = w.c - np.array([-3.4, -3.8, 0]); dist = np.hypot(q[:, 0], q[:, 1]); t = 4 + (dist*2.15 + R.random(n)*7 + w.c[:, 2]*.55).astype(int)
        rel = np.where(go, t, -1); rel_all[s-1] = np.where(go | d, t, -1)
        if s == 3: rel = np.where(go & ~fresh, 2, rel)                                                  # what lay on the ground already may be hit
        def kick(k, rr):
            """A push as it lets go: towers and walls lean in over the court, the keep breaks up on the spot."""
            c = loc[k]; r = math.hypot(c[0], c[1]) + 1e-6; out_ = V((c[0]/r, c[1]/r, 0))
            if s == 3 and not fresh[k]: return V((0, 0, 0)), V((0, 0, 0))
            if s == 2 and w.ch[k]["name"] == "flying dome": return V((-2.3, -2.6, .4)), V((1.1, -.9, .2))
            edge = min(1, max(0, (max(abs(c[0]), abs(c[1]))-2.2)/1.6)); big = w.ch[k]["kind"] == "whole"; v = -out_*edge*(rr.uniform(1.7, 2.6) if big else rr.uniform(.7, 2.1)) + V((rr.uniform(-.5, .5), rr.uniform(-.5, .5), rr.uniform(-.2, .7))); return v, V((rr.uniform(-1, 1), rr.uniform(-1, 1), rr.uniform(-1, 1)))*rr.uniform(.5, 2.0)
        stat = np.zeros((0, 3, 3))
        if len(eT):
            if s == 3: ok = np.ones(len(eT), bool)
            else:                                                                                       # an old stone counts as soon as nothing that still stands covers it
                hold = (w.K >= 0) & np.isin(w.K, np.where((st > s) & ~gone)[0]); C = w.T[hold].mean(1); ok = np.zeros(len(eT), bool); ids = []
                for i in np.unique(eP):
                    b = epc[i][3]; lo, hi = np.array(b[:3]) + .02, np.array(b[3:]) - .02
                    if not ((C > lo) & (C < hi)).all(1).any(): ids.append(i)
                ids = [] if f == "age01" else ids; ok = np.isin(eP, ids); out[f"ext{s}"] = np.array(ids)
            stat = eT[ok]
        if s == 3: stat = np.concatenate([stat, mound(f)[0]])
        L_, Q_ = run(w, s, loc, quat, rel, (dust > 0) & ~((dust == s) & False), stat, kick, LEN[s-1], seed+s); out[f"loc{s}"], out[f"quat{s}"] = L_, Q_; loc, quat = L_[-1].astype(np.float64), Q_[-1].astype(np.float64); mv = np.linalg.norm(L_[-1]-L_[-13], axis=1).max() if len(L_) > 13 else 0; far = np.abs(loc[:, :2]).max(1); live = (st <= s) & (dust == 0) & ~gone; print(f, "stage", s, "let go", int((go & fresh).sum()), "dust", int((dust == s).sum()), "still moving %.2f m in the last half second" % mv, "| reach", np.round(np.sort(far[live])[-6:], 1), "highest %.1f" % (loc[live, 2].max() if live.any() else 0), round(time.time()-t0, 1), "s", flush=True)
        TT = w.place(loc, quat)[0]
        strays(w, s, st, dust, burst, gone, rel_all, L_, TT)
    np.savez(W6D + f"{f}_sim.npz", burst=burst, rel=rel_all, dust=dust, stage=st, gone=gone, soft=w.soft, **out)
if __name__ == "__main__":
    for f in sys.argv[1].split(","):
        if "strays" in sys.argv[2:]:                                                         # the same rule on a fall that has been worked out before
            w = Wreck(f); z = dict(np.load(W6D + f"{f}_sim.npz")); d0 = z["dust"].copy()
            for s in (1, 2, 3): strays(w, s, z["stage"], z["dust"], z["burst"], z["gone"], z["rel"], z[f"loc{s}"], w.place(z[f"loc{s}"][-1].astype(float), z[f"quat{s}"][-1].astype(float))[0])
            np.savez(W6D + f"{f}_sim.npz", **z); print(f, "burst beside the plot:", int((z["dust"] != d0).sum()), [w.ch[k]["name"] for k in np.where(z["dust"] != d0)[0]])
        else: fall(f, int(sys.argv[2]) if len(sys.argv) > 2 else 3)
