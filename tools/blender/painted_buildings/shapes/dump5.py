"""Alanthor as plain arrays for the plain renderer: triangles, normals, texture coordinates, pieces, movers."""
import sys, json, time, os
from tests import *
import fort, trim, texs3
import al5, fe5, ru5, old5
OUT = os.environ.get("GEO_OUT", "<work>/data/geo5/"); os.makedirs(OUT, exist_ok=True)
TEX = dict(tile="tile", wstone="wstone", ashlar="ashlar", stone2="stone", mega="rock", megadark="rock", cream="stucco", plank="plank", timber="plank", pcloth="banner", redd=None, dstone="evil", dbrick="dung", dtrim="rock", dquoin="rock", ftimber="wood", fwheel="wood", fplank="pboard", fpale="wood", shingle="shing", bone="stucco", hornm="wood", hornt="wood", hidem="hide", hided="hide", pshield="shield", pwar="bannerf", pshing="shing", pplank="pboard", bloodm="blood", coalm="coal",
    rsand="rstuc", rblock="rbrick", rpale="rstuc", rdark="rstuc", rpave="rbrick", rsilver="hsilver", stile="tilew", tealsilk="silkr", purpsilk="silkr", creamsilk="silkr", psail="silkr", pgore="gore", pgored="gore", pbanr="bannerr", cedar="wood", palmw="wood", rug1="rug1", rug2="rug2", sack="rstuc", sandm="sandg", screen="jali",
    megat="rockm", megaw="rockw", mossm="moss", treeb="bark", mudm="mud", alog="bark", apole="wood", apale="wood", aplank="pboard", aplankd="pboard", thatchm="thatch", thatchd="thatch", acanvas="cloth0", ahide="hide", furm="fur", pcl0="cloth0", pcl0d="cloth0", pcl0p="cloth0", pban0="banner0",
    brka="ashlar", brkf="dung", brkr="rbrick", brko="rock", splint="wood", char="wood", sandd="rstuc", arag="cloth0", pdrape="cloth0", pdraped="silkr", dustm="rstuc")
ROOFS = ("tile", "shingle", "pshing"); STONES = ("mega", "megat", "megaw", "dquoin", "dtrim")
SC = {n: texs3.SRC[n][2] for n in texs3.NAMES}
def uv_face(n, c, mt, cyl):
    """Per face: returns a function p -> (u, v) in texture repeats; v grows downwards as in the picture."""
    mu, mv = SC[TEX[mt]]; k = (hash_(c)*7.3) % 1
    if mt in ROOFS: e = V((-n.y, n.x, 0)); e = e.normalized() if e.length > 1e-4 else V((1, 0, 0)); s = max(.15, math.sqrt(max(0, 1-n.z**2))); return lambda p, c0=c: ((p - c0).dot(e)/mu if cyl else p.dot(e)/mu, -p.z/s/mv)
    if abs(n.z) > .75: return lambda p: (p.x/mu + k*(mt in STONES), -p.y/mv)
    e = V((-n.y, n.x, 0)).normalized(); return lambda p: (p.dot(e)/mu + (hash_(V((round(n.x, 1), round(n.y, 1), 0)))*3.1 if mt in STONES else 0), -p.z/mv)
hash_ = lambda c: (math.sin(c.x*12.9898 + c.y*78.233 + c.z*37.719)*43758.5453) % 1
def crew(): c = bpy.data.collections.new("men"); bpy.context.scene.collection.children.link(c); begin(c); fort.MOVE.clear(); fort.FX.clear(); group("Men"); soldier((.55, -5.6, 0)); soldier((-.55, -5.6, 0)); return c
def dump(k, st, L):
    fort.FX.clear(); bpy.ops.wm.read_factory_settings(use_empty=True); col = scene(k, st, L) if st != "men" else crew(); obs = [o for o in col.all_objects if o.type == "MESH"]; lamps = [(*o.matrix_world.translation, o["glow"], o.data.energy) for o in col.all_objects if o.type == "LIGHT"]
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); T, N, U, P, names, gaps = [], [], [], [], [], []; mv, fx = [m for m in fort.MOVE], [dict(e) for e in fort.FX]
    def moves(g, nm): return next((i for i, m in enumerate(mv) if g in m["groups"] and (not m["only"] or nm in m["only"])), -1)
    for o in obs:
        for m in o.modifiers:
            if m.type == "BEVEL": m.show_viewport = False
    for e in fx: e["mv"] = moves(e.pop("grp", ""), "flame")
    dg = bpy.context.evaluated_depsgraph_get()
    for o in obs:
        e = o.evaluated_get(dg); me = e.to_mesh(); bm = bmesh.new(); bm.from_mesh(me); M = o.matrix_world; bm.transform(M); bm.normal_update(); mt = o["mat"]; tx = TEX.get(mt)
        if M.to_3x3().determinant() < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
        lay = bm.loops.layers.uv.active or bm.loops.layers.uv.new("uv"); nm = o.name.split(".")[0]; drum = o.get("drum") or (2.2 if nm in ("keep base", "engine house", "keep cornice") else 0); c0 = M.translation
        if tx and not o.get("uvx"):
            for f in bm.faces:
                c = f.calc_center_median(); fn = uv_face(f.normal, c, mt, o.get("uvc"))
                if "uvd" in o: mu, mvv = SC[tx]; ee = V(o["uvd"][:3]); oo = V(o["uvd"][3:]); ee = (ee - f.normal*ee.dot(f.normal)).normalized(); wv = f.normal.cross(ee); wv = wv if wv.z > 0 else -wv; fn = lambda p: ((p-oo).dot(ee)/mu, -(p-oo).dot(wv)/mvv)
                if drum and abs(f.normal.z) < .7:
                    mu, mvv = SC[tx]; R = drum; ac = math.atan2(c.y-c0.y, c.x-c0.x)
                    for l in f.loops: a = math.atan2(l.vert.co.y-c0.y, l.vert.co.x-c0.x); a = ac + ((a-ac+math.pi) % (2*math.pi)) - math.pi; l[lay].uv = (a*R/mu, -l.vert.co.z/mvv)
                else:
                    for l in f.loops: l[lay].uv = fn(l.vert.co)
        bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.normal_update(); bm.faces.ensure_lookup_table(); n = len(bm.faces)
        if not n: bm.free(); e.to_mesh_clear(); continue
        sm = bool(len(me.polygons) and me.polygons[0].use_smooth); v = np.empty((n, 3, 3), np.float32); nn = np.empty((n, 3, 3), np.float32); uu = np.empty((n, 3, 2), np.float32)
        for i, f in enumerate(bm.faces):
            for j, l in enumerate(f.loops):
                v[i, j] = l.vert.co; uu[i, j] = l[lay].uv
                if sm:
                    q = V((0, 0, 0))
                    for g in l.vert.link_faces:
                        if g.normal.angle(f.normal, 0) < math.radians(42): q += g.normal*g.calc_area()
                    nn[i, j] = q.normalized() if q.length > 1e-9 else f.normal
                else: nn[i, j] = f.normal
        g = o.users_collection[0].name.split(" | ")[1]; keep = (v[:, :, 2] > -.02).any(1) | (g == "Underground base"); keep &= nm != "base" ; v, nn, uu = v[keep], nn[keep], uu[keep]; bm.free(); e.to_mesh_clear()
        if not len(v): continue
        g = o.users_collection[0].name.split(" | ")[1]; b = v.reshape(-1, 3); gaps.append(int(o.get("gap", -1))); names.append((mt, nm, g, [round(float(x), 3) for x in (*b.min(0), *b.max(0))], int(sm))); T.append(v); N.append(nn); U.append(uu); P.append(np.full(len(v), len(names)-1, np.int32))
    T, N, U, P = np.concatenate(T), np.concatenate(N), np.concatenate(U), np.concatenate(P); mo = np.array([moves(n[2], n[1]) for n in names]); full = len(T)
    if os.environ.get("TRIM"): keep = trim.visible(T, mo[P]); T, N, U, P = T[keep], N[keep], U[keep], P[keep]; use = np.unique(P); names = [names[i] for i in use]; mo = mo[use]; P = np.searchsorted(use, P).astype(np.int32)
    np.savez(OUT + f"{k}_{st}{L}.npz", T=T, N=N, U=U, P=P); json.dump(dict(**(dict(gaps=gaps) if max(gaps, default=-1) >= 0 and len(gaps) == len(names) else {}), full=full, fx=fx, movers=mv, moves=[int(x) for x in mo], pieces=names, lamps=[[round(float(x), 3) for x in l[:3]] + [l[3], float(l[4])] for l in lamps]), open(OUT + f"{k}_{st}{L}.json", "w")); return full, "->", len(T), "triangles", len(names), "pieces", "top %.2f" % T[..., 2].max()
if __name__ == "__main__":
    for a in sys.argv[1].split(","): t = time.time(); print(a, *dump("A", a[:-1], int(a[-1])), round(time.time()-t, 1), "s", flush=True)
