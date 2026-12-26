"""Breaks a finished fortress into the chunks it falls apart into. Walls break along their courses, roofs along their rows, beams across the grain, metal bends whole.
Nothing that belongs to the old ruin is ever cut: those stones are written out as they are and stay outside the chunks."""
import sys, json, time, os, math, random
import numpy as np
from dump5 import *
from scene9 import scene                                                             # the heavier models, tucked into their plots and with their faces turned out
OUT6 = "<work>/data/wreck/"; os.makedirs(OUT6, exist_ok=True)
STAY = lambda g: g.startswith("Old stones:") or g in ("Underground base", "Fallen stones", "Ring stone", "Cracks", "Old tree", "Earth", "Ivy", "Grass")
CORE = dict(wstone="brka", ashlar="brka", stone2="brka", cream="brka", dstone="brkf", dbrick="brkf", dtrim="brkf", dquoin="brkf", rsand="brkr", rblock="brkr", rpale="brkr", rdark="brkr", rpave="brkr", stile="brkr", timber="splint", plank="splint", redd="splint", red="splint", ftimber="splint", fplank="splint", fpale="splint", fwheel="splint", shingle="splint", pshing="splint", pplank="splint", cedar="splint", palmw="splint", alog="splint", apole="splint", apale="splint", aplank="splint", aplankd="splint", thatchm="thatchd", thatchd="thatchd", tile="brka")
CLOTH = ("pcloth", "pwar", "tealsilk", "purpsilk", "creamsilk", "psail", "pbanr", "rug1", "rug2", "pcl0", "pban0", "hided", "sandm", "bloodm", "aether", "screen", "coalm", "gdry", "arope", "rope")
GONE = {"Rising sand", "L3 Rising sand", "L2 Rising sand", "Healed stones", "Blood falls", "Blood marks", "L2 Blood marks", "Well sand"}                       # magic and falling blood: it simply stops
def whole(g, nm, c):
    """Things worth seeing fall in one piece."""
    q = f"{'n' if c.x < 0 else 'p'}{'n' if c.y < 0 else 'p'}"
    if g.startswith("Turret ") or g.startswith("Sun mirror"): return "top " + q
    if g in ("Blood wheel", "Wheel blood"): return "blood wheel"
    if g in ("L3 Upper wheel", "L3 Wheel blood", "L3 Wheel frame"): return "upper wheel"
    if g in ("Vat",): return "vat"
    if g == "L3 Horns": return "horn " + ("l" if c.x + c.y*.0 < 0 else "r") if abs(c.x) > .75 or abs(c.y) > .75 else None
    if g.startswith("L2 Treadwheel ") and g[-1] in "BD": return g
    if g.startswith("Bellows A"): return "bellows a"
    if g.startswith("Bellows B"): return "bellows b"
    if g == "Camshaft": return "camshaft"
    if g in ("L3 outer ring", "L3 middle ring", "L3 inner ring", "L3 planet one", "L3 planet two"): return g
    if g == "L3 Core": return "core"
    if g.startswith("Clockwork"): return "clockwork"
    if g == "Crane": return "crane"
    if g in ("L3 Flying dome", "L3 Sun-stone"): return "flying dome"
    if g == "Balloons": k = min(range(len(BALL)), key=lambda i: (BALL[i][0]-c.x)**2 + (BALL[i][1]-c.y)**2); return f"balloon {k}" if nm != "lifting rope" else f"ropes {k}"
    if nm in ("burning heart", "ring of light", "sand thread"): return "magic"
    if g == "Hanging stones": return f"hanging {round(math.degrees(math.atan2(c.y, c.x))/30)}"
    if nm == "riding stone": return f"hanging r{round(math.degrees(math.atan2(c.y, c.x))/20)}"
    if g == "L2 Cargo deck": return "cargo"
    if g == "L3 Pavilion": return "pavilion"
    if g == "Court palms": return "palm " + q + str(int(abs(c.x) > 2.4))
    if g == "Dome": return f"dome {int((math.degrees(math.atan2(c.y, c.x)) + 360) % 360 // 72)}"
    if g == "Keep finial": return "finial"
    if g in ("Gate lock",): return "lock"
    if g == "Hearth": return "hearth"
    return None
BALL = []                                                                          # middles of the balloons of the state being broken
def region(c, g):
    """Which part of the fortress a piece belongs to, so that a chunk never ties a wall to the keep behind it."""
    if g in ("Court silk", "Canopy"): return "silk"
    if g in ("Balloon beams",): return "beams"
    if abs(abs(c.x)-3.62) < 1.62 and abs(abs(c.y)-3.62) < 1.62 and abs(c.x) > 2.3 and abs(c.y) > 2.3: return f"tower {'n' if c.x < 0 else 'p'}{'n' if c.y < 0 else 'p'}"
    if c.y < -2.75: return "gate"
    if c.x < -3.05: return "wall l"
    if c.x > 3.05: return "wall r"
    if c.y > 3.05: return "wall b"
    return "keep"
def halves(bm, co, no, fill):
    d = [(v.co - co).dot(no) for v in bm.verts]
    if max(d) < 2e-4: return bm, None
    if min(d) > -2e-4: return None, bm
    b2 = bm.copy()
    for b, out in ((bm, True), (b2, False)):
        r = bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], dist=1e-5, plane_co=co, plane_no=no, clear_outer=out, clear_inner=not out)
        if fill:
            es = [g for g in r["geom_cut"] if isinstance(g, bmesh.types.BMEdge) and g.is_valid and len(g.link_faces) == 1]
            if len(es) >= 3:
                n = no if out else -no; f = bmesh.ops.triangle_fill(b, use_beauty=False, use_dissolve=True, edges=es, normal=n); lay = b.faces.layers.int["cap"]
                for x in f["geom"]:
                    if isinstance(x, bmesh.types.BMFace):
                        x[lay] = 1; x.normal_update()
                        if x.normal.dot(n) < 0: x.normal_flip()
    return bm, b2
def cut_grid(bm, sx, sy, sz, R, fill, z0=0.0, jig=.06, tilt=0.0, bond=.5):
    """Cells of a wall: level courses, upright joints that jump from course to course. Returns {cell: mesh} and a finder for the cell at a point."""
    lo = V([min(v.co[i] for v in bm.verts) for i in range(3)]); hi = V([max(v.co[i] for v in bm.verts) for i in range(3)]); zs = []; h = lambda *a: (math.sin(sum(x*y for x, y in zip(a, (127.1, 311.7, 74.7))))*43758.5453) % 1 - .5
    if sz and hi.z-lo.z > sz*1.25: i0 = math.floor((lo.z-z0)/sz); zs = [z for z in (z0 + sz*(i + 2*jig*h(i, 3, 1)) for i in range(i0, i0 + int((hi.z-lo.z)/sz) + 3)) if lo.z + .3*sz < z < hi.z - .3*sz]
    def lines(a, b, s, k, ax):
        if not s or b-a < s*1.25: return []
        i0 = math.floor(a/s) - 1; return [x for x in (s*(i + (bond if k % 2 else 0) + 2*jig*h(i, k, ax)) for i in range(i0, i0 + int((b-a)/s) + 4)) if a + .28*s < x < b - .28*s]
    out = {}; rest = bm; layers = []
    for k in range(len(zs)+1):
        if rest is None: break
        if k < len(zs): cur, rest = halves(rest, V((0, 0, zs[k])), V((0, 0, 1)), fill)
        else: cur, rest = rest, None
        if cur is None: layers.append(([], [])); continue
        a = [min(v.co[i] for v in cur.verts) for i in (0, 1)]; b = [max(v.co[i] for v in cur.verts) for i in (0, 1)]; xs, ys = lines(a[0], b[0], sx, k, 5), lines(a[1], b[1], sy, k, 9); layers.append((xs, ys)); rx = cur
        for i in range(len(xs)+1):
            if rx is None: break
            if i < len(xs): cx, rx = halves(rx, V((xs[i], 0, 0)), V((1, tilt*h(i, k, 2), tilt*h(i, k, 4))).normalized(), fill)
            else: cx, rx = rx, None
            ry = cx
            for j in range(len(ys)+1):
                if ry is None: break
                if j < len(ys): cy, ry = halves(ry, V((0, ys[j], 0)), V((tilt*h(j, k, 6), 1, tilt*h(j, k, 8))).normalized(), fill)
                else: cy, ry = ry, None
                if cy is not None and len(cy.faces): out[k, i, j] = cy
    def find(p): k = sum(p.z > z for z in zs); xs, ys = layers[k]; return k, sum(p.x > x for x in xs), sum(p.y > y for y in ys)
    return out, find
def cut_beam(bm, L, R, fill):
    """Long thin things snap across, at a slant."""
    P = np.array([v.co for v in bm.verts]); c = P.mean(0); w, E = np.linalg.eigh(np.cov((P-c).T)); ax = V(E[:, 2]); t = (P-c) @ E[:, 2]; a, b = t.min(), t.max(); n = max(1, round((b-a)/L)); cuts = [a + (b-a)*(i + R.uniform(-.18, .18))/n for i in range(1, n)]; out = {}; rest = bm
    for i, x in enumerate(cuts):
        s = V((R.uniform(-1, 1), R.uniform(-1, 1), R.uniform(-1, 1))); no = (ax + (s - ax*s.dot(ax))*.55).normalized(); cur, rest = halves(rest, V(c) + ax*x, no, fill)
        if cur is not None: out[0, i, 0] = cur
        if rest is None: break
    if rest is not None: out[0, len(cuts), 0] = rest
    return out, lambda p: (0, sum((p - V(c)).dot(ax) > x for x in cuts), 0)
def gather(k, st, L):
    """The state's pieces with their texture places and shading normals, as dump5 makes them, but whole and still as polygons."""
    fort.FX.clear(); BALL.clear(); bpy.ops.wm.read_factory_settings(use_empty=True); col = scene(k, st, L); obs = [o for o in col.all_objects if o.type == "MESH"]; lamps = [(*o.matrix_world.translation, o["glow"], o.data.energy) for o in col.all_objects if o.type == "LIGHT"]
    for o in obs:
        for m in o.modifiers:
            if m.type == "BEVEL": m.show_viewport = False
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); out = []
    for o in obs:
        nm = o.name.split(".")[0]
        if nm == "base": continue
        e = o.evaluated_get(dg); me = e.to_mesh(); bm = bmesh.new(); bm.from_mesh(me); M = o.matrix_world; bm.transform(M); mt = o["mat"]; tx = TEX.get(mt)
        if M.to_3x3().determinant() < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
        bm.normal_update(); lay = bm.loops.layers.uv.active or bm.loops.layers.uv.new("uv"); drum = o.get("drum") or (2.2 if nm in ("keep base", "engine house", "keep cornice") else 0); c0 = M.translation
        if tx and not o.get("uvx"):
            for f in bm.faces:
                c = f.calc_center_median(); fn = uv_face(f.normal, c, mt, o.get("uvc"))
                if "uvd" in o: mu, mvv = SC[tx]; ee = V(o["uvd"][:3]); oo = V(o["uvd"][3:]); ee = (ee - f.normal*ee.dot(f.normal)).normalized(); wv = f.normal.cross(ee); wv = wv if wv.z > 0 else -wv; fn = lambda p: ((p-oo).dot(ee)/mu, -(p-oo).dot(wv)/mvv)
                if drum and abs(f.normal.z) < .7:
                    mu, mvv = SC[tx]; ac = math.atan2(c.y-c0.y, c.x-c0.x)
                    for l in f.loops: a = math.atan2(l.vert.co.y-c0.y, l.vert.co.x-c0.x); a = ac + ((a-ac+math.pi) % (2*math.pi)) - math.pi; l[lay].uv = (a*drum/mu, -l.vert.co.z/mvv)
                else:
                    for l in f.loops: l[lay].uv = fn(l.vert.co)
        sm = bool(len(me.polygons) and me.polygons[0].use_smooth); nl = bm.loops.layers.float_vector.new("nn")
        for f in bm.faces:
            for l in f.loops:
                if sm:
                    q = V((0, 0, 0))
                    for g in l.vert.link_faces:
                        if g.normal.angle(f.normal, 0) < math.radians(42): q += g.normal*g.calc_area()
                    l[nl] = q.normalized() if q.length > 1e-9 else f.normal
                else: l[nl] = f.normal
        bm.faces.layers.int.new("cap"); closed = all(len(x.link_faces) == 2 for x in bm.edges); e.to_mesh_clear()
        if len(bm.faces): out.append(dict(mt=mt, nm=nm, gp=o.users_collection[0].name.split(" | ")[1], sm=int(sm), bm=bm, closed=closed, gap=int(o.get("gap", -1))))
        else: bm.free()
    return out, lamps, [dict(e) for e in fort.FX], [m for m in fort.MOVE]
def arrays(bm, nl="nn"):
    """Triangles of one part: corners, normals, texture places, and which of them are fresh breaks."""
    cap = bm.faces.layers.int["cap"]; uv = bm.loops.layers.uv.active; nn = bm.loops.layers.float_vector["nn"]; bmesh.ops.triangulate(bm, faces=bm.faces[:]); T, N, U, C = [], [], [], []
    for f in bm.faces:
        if f.calc_area() < 1e-7: continue
        ls = f.loops; T.append([l.vert.co[:] for l in ls]); C.append(f[cap])
        if f[cap]: f.normal_update(); N.append([f.normal[:]]*3); U.append([(0, 0)]*3)
        else: N.append([(l[nn].normalized() if l[nn].length > 1e-6 else f.normal)[:] for l in ls]); U.append([l[uv].uv[:] for l in ls])
    return (np.array(T, np.float32).reshape(-1, 3, 3), np.array(N, np.float32).reshape(-1, 3, 3), np.array(U, np.float32).reshape(-1, 3, 2), np.array(C, np.int8))
def kmeans(P, W, k, seed=0, it=14):
    R = np.random.default_rng(seed); c = [int(np.argmax(W))]; d = ((P - P[c[0]])**2).sum(1)
    for _ in range(k-1): i = int(np.argmax(d*(.5 + .5*(W > np.percentile(W, 55))))); c.append(i); d = np.minimum(d, ((P-P[i])**2).sum(1))
    C = P[c].copy()
    for _ in range(it):
        a = ((P[:, None] - C[None])**2).sum(2).argmin(1)
        for j in range(k):
            m = a == j
            if m.any(): C[j] = (P[m]*W[m, None]).sum(0)/W[m].sum()
    return a
def crack(f, target=170, seed=1):
    """f such as al3. Writes data/wreck/f.npz: triangles, normals, texture places, piece, chunk; and f.json."""
    t0 = time.time(); pcs, lamps, fx, mv = gather("A", f[:-1], int(f[-1])); R = random.Random(seed*100 + sum(map(ord, f))); parts = []; stay = []
    silk = [np.array([v.co for v in p["bm"].verts]).mean(0) for p in pcs if p["nm"] == "balloon silk"]
    if silk: a = kmeans(np.array(silk), np.ones(len(silk)), 3); BALL.extend([tuple(np.array(silk)[a == j].mean(0)) for j in range(3)])
    for i, p in enumerate(pcs):
        P = np.array([v.co for v in p["bm"].verts]); lo, hi = P.min(0), P.max(0); d = hi-lo; s = np.sort(d); c = V((lo+hi)/2); p["b"] = [round(float(x), 3) for x in (*lo, *hi)]; g, mt, nm = p["gp"], p["mt"], p["nm"]
        if STAY(g): stay.append(i); continue
        w = whole(g, nm, c); fill = p["closed"] and mt not in CLOTH; key = None
        if w or s[2] < .92: cells, find = {(0, 0, 0): p["bm"]}, None
        elif s[1] < .34 and (s[2] > 1.05): cells, find = cut_beam(p["bm"], 1.25 if mt in ("alog", "ftimber", "red", "timber", "cedar", "palmw") else .95, R, fill)
        elif mt in ("tile", "shingle", "pshing"): cells, find = cut_grid(p["bm"], .52, .52, .30, R, fill, jig=.05)
        elif mt in CLOTH: cells, find = cut_grid(p["bm"], .85, .85, .9, R, False, jig=.10, tilt=.5)
        elif CORE.get(mt, "").startswith("brk") and mt != "tile":
            thin = s[0] < .30; cells, find = cut_grid(p["bm"], .66 if d[0] > .95 or thin else 0, .66 if d[1] > .95 or thin else 0, .44 if d[2] > .6 else 0, R, fill, .30, jig=.07)
        elif CORE.get(mt) == "splint": cells, find = cut_grid(p["bm"], .8, .8, .7, R, fill, jig=.12, tilt=.35)
        elif mt.startswith("thatch"): cells, find = cut_grid(p["bm"], .8, .8, .8, R, fill, jig=.10, tilt=.3)
        else: cells, find = cut_grid(p["bm"], .95, .95, .95, R, fill, jig=.08, tilt=.15)
        for q, bm in cells.items():
            cap = bm.faces.layers.int["cap"]; a = sum(x.calc_area() for x in bm.faces if not x[cap])
            if a < 2e-5: bm.free(); cells[q] = None; continue                                                              # inside of a solid block: nobody ever sees it
            v = np.array([x.co for x in bm.verts]); parts.append(dict(i=i, q=q, bm=bm, c=(v.min(0)+v.max(0))/2, a=a, w=w, g=g, vol=float(np.prod(np.maximum(v.max(0)-v.min(0), .02))), find=find))
        p["cells"] = cells
    print(f, len(pcs), "pieces,", len(stay), "stay,", len(parts), "parts", round(time.time()-t0, 1), "s", flush=True)
    # chunks
    reg = [("gone", "rest") if q["g"] in GONE else ("gone", q["w"]) if q["w"] and (q["w"].startswith("ropes") or q["w"] == "magic") else ("whole", q["w"]) if q["w"] else ("reg", region(V(q["c"]), q["g"])) for q in parts]; names = list(dict.fromkeys(reg)); K = np.zeros(len(parts), int); info = []; tot = sum(q["a"]**.5*0 + q["vol"]**(2/3) for q, r in zip(parts, reg) if r[0] == "reg")
    for r in names:
        m = np.array([i for i, x in enumerate(reg) if x == r])
        if r[0] != "reg": K[m] = len(info); info.append(dict(name=r[-1], kind=r[0])); continue
        P = np.array([parts[i]["c"] for i in m]); W = np.array([max(1e-3, parts[i]["vol"]) for i in m]); n = max(2, round(target*sum(parts[i]["vol"]**(2/3) for i in m)/tot)); n = min(n, len(m)); a = kmeans(P*np.array([1, 1, 1.15]), W**.5, n, seed)
        for j in range(n):
            if (a == j).any(): K[m[a == j]] = len(info); info.append(dict(name=f"{r[1]} {j}", kind="reg", reg=r[1]))
    # drop the faces between two cells that stay together
    T, N, U, PI_, KK, pieces, cp, gaps = [], [], [], [], [], [], {}, []; by = {(q["i"], q["q"]): k for q, k in zip(parts, K)}
    def piece(mt, nm, gp, b, sm, gap=-1):                                                    # gap: which place it leaves open where another wall arrives (walls/wkit.py)
        pieces.append((mt, nm, gp, b, sm)); gaps.append(gap); return len(pieces)-1
    for i in stay: p = pcs[i]; t, n, u, c = arrays(p["bm"]); j = piece(p["mt"], p["nm"], p["gp"], p["b"], p["sm"], p.get("gap", -1)); T.append(t); N.append(n); U.append(u); PI_.append(np.full(len(t), j)); KK.append(np.full(len(t), -1))
    pj = {}
    for q, k in zip(parts, K):
        p = pcs[q["i"]]; t, n, u, c = arrays(q["bm"]); keep = np.ones(len(t), bool)
        if q["find"] and c.any():
            for z in np.where(c)[0]:
                m = t[z].mean(0); nb = {by.get((q["i"], q["find"](V(m*.4 + x*.6 + n[z, 0]*.012)))) for x in t[z]} | {by.get((q["i"], q["find"](V(m + n[z, 0]*.012))))}; keep[z] = nb != {k}
        t, n, u, c = t[keep], n[keep], u[keep], c[keep]
        if not len(t): continue
        if q["i"] not in pj: pj[q["i"]] = piece(p["mt"], p["nm"], p["gp"], p["b"], p["sm"], p.get("gap", -1))
        jj = np.full(len(t), pj[q["i"]])
        if c.any():
            cm = CORE.get(p["mt"], p["mt"]); b = [round(float(x), 3) for x in (*t[c > 0].reshape(-1, 3).min(0), *t[c > 0].reshape(-1, 3).max(0))]; jj[c > 0] = piece(cm, "broken " + p["nm"], p["gp"], b, 0, p.get("gap", -1))
            if TEX.get(cm):
                for z in np.where(c)[0]: fn = uv_face(V(n[z, 0]), V(t[z].mean(0)), cm, None); u[z] = [fn(V(x)) for x in t[z]]
        T.append(t); N.append(n); U.append(u); PI_.append(jj); KK.append(np.full(len(t), k))
    T, N, U, PI_, KK = (np.concatenate(x) for x in (T, N, U, PI_, KK)); vol = np.bincount(K, [q["vol"] for q in parts], len(info))
    for k, x in enumerate(info): v = T[KK == k].reshape(-1, 3); x["lo"], x["hi"] = ([round(float(y), 3) for y in z] for z in ((v.min(0), v.max(0)) if len(v) else (np.zeros(3), np.zeros(3)))); x["vol"] = round(float(vol[k]), 4); x["n"] = int((KK == k).sum())
    for x in lamps: pass
    np.savez(OUT6 + f"{f}.npz", T=T.astype(np.float32), N=N.astype(np.float32), U=U.astype(np.float32), P=PI_.astype(np.int32), K=KK.astype(np.int32)); json.dump(dict(pieces=pieces, **(dict(gaps=gaps) if max(gaps, default=-1) >= 0 else {}), chunks=info, lamps=[[round(float(x), 3) for x in l[:3]] + [l[3], float(l[4])] for l in lamps], fx=fx, movers=mv), open(OUT6 + f"{f}.json", "w")); print(f, len(T), "triangles,", len(pieces), "pieces,", len(info), "chunks", {k: sum(x["kind"] == k for x in info) for k in ("reg", "whole", "gone")}, round(time.time()-t0, 1), "s", flush=True)
if __name__ == "__main__":
    for f in sys.argv[1].split(","): crack(f)
