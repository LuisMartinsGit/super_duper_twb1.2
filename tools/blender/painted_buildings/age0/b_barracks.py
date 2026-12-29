"""Barracks, 8 x 8 m: a long log hall whose door is three stones out of the ruin, shields along its front, and a fenced yard for drill: straw men, a sparring ring, spears, a war drum."""
from kit0 import *
from reg0 import building
def logwall(a, b, z0, z1, r=.115, seed=0, over=.16, m="atrunk", ends=(1, 1), skip=None):
    """Trunks laid on each other from a to b."""
    R = random.Random(seed*3 + 1); A, B = V((*a, 0)), V((*b, 0)); d = (B-A).normalized(); n = round((z1-z0)/(2*r*.93)); h = (z1-z0)/n
    for i in range(n): z = z0 + h*(i+.5); e0, e1 = (over + R.uniform(-.05, .06) if e else 0 for e in ends); trunk(A - d*e0 + V((0, 0, z)), B + d*e1 + V((0, 0, z + R.uniform(-.01, .01))), r*R.uniform(.96, 1.06), r*R.uniform(.92, 1.02), 7, m if R.random() < .7 else "atrunkd", "wall log", ends=ends)
def sheet(fn, nu, nv, m, name, t=.03, d=(0, 0, 1)):
    """Thin sheet over fn(u, v) -> point, with a thickness."""
    return grain(obj(name, [fn(i/nu, j/nv) for j in range(nv+1) for i in range(nu+1)], [(j*(nu+1)+i, j*(nu+1)+i+1, (j+1)*(nu+1)+i+1, (j+1)*(nu+1)+i) for j in range(nv) for i in range(nu)], m, 40, solid=t), d)
def closed(x0, x1, yf, yb, H, F1, F2):
    """What keeps the hall from being looked into: stones between the footing stones, a lining in the log walls, boards behind the gables and over the walls. Comes last, so that the paint of all else stays as it was."""
    group("Log walls"); R = random.Random(77); fill = lambda a, b, y, ax, q: [oldstone(*((b-a+.10, .46) if ax else (.46, b-a+.10)), .39 if ax else .48, (*(((a+b)/2, y) if ax else (y, (a+b)/2)), -.10), q, 0, chips=1, worn=.09, name="wedge stone")]
    for g in (-1, 1): [fill(*sorted((g*a, g*b)), yf, 1, 700+i+3*g) for i, (a, b) in enumerate(((1.36, 1.38), (2.04, 2.26), (2.94, 3.10)))]; [fill(a, b, g*3.55, 0, 710+i+4*g) for i, (a, b) in enumerate(((1.06, 1.20), (1.90, 2.25), (2.95, 3.14)))]; [oldstone(.40, .56, .14, (g*3.55, y, .26), 720+i+2*g, 0, chips=1, worn=.12, name="wedge stone") for i, y in enumerate((1.55, 2.6))]
    [fill(a, b, 3.55, 1, 730+i) for i, (a, b) in enumerate(((-3.08, -2.75), (-2.05, -1.45), (-.75, -.05), (.65, 1.15), (1.85, 2.25), (2.95, 3.10)))]
    top = lambda x, y: (F1((x-x0+.30)/(x1-x0+.58), (y-.42)/((yf+yb)/2-.42)) if y < (yf+yb)/2 else F2(1-(x-x0+.30)/(x1-x0+.58), (2*((yf+yb)/2)-.42-y)/((yf+yb)/2-.42)))[0].z - .05; ym = (yf+yb)/2; n = 3
    for y, a, b in ((yf, x0+.06, -1.28), (yf, 1.28, x1-.06), *((yb, x0+.06 + (x1-x0-.12)*i/n, x0+.06 + (x1-x0-.12)*(i+1)/n) for i in range(n))): sheet(lambda u, v: (a + (b-a)*u, y, .12 + (H-.10-.12)*v), 2, 1, "atrunkd", "wall lining", .05, (1, 0, 0))
    for x in (x0, x1): [sheet(lambda u, v: (x, a + (b-a)*u, .02 + (H+.03)*v), 2, 1, "atrunkd", "wall lining", .05, (0, 1, 0)) for a, b in ((yf, ym), (ym, yb))]
    group("Gable walls")
    for x in (x0+.03, x1): [sheet(lambda u, v: (x, a + (b-a)*u, H + (top(x, a + (b-a)*u) - H)*v), 5, 2, "aplankd", "gable lining", .03) for a, b in ((yf-.10, ym), (ym, yb+.10))]
    for y in (yf, yb): [sheet(lambda u, v: (x0 + (x1-x0)*(i+u)/5, y, H-.12 + (top(x0 + (x1-x0)*(i+u)/5, y) - H+.12)*v), 3, 1, "aplankd", "wall board", .05) for i in range(5)]
    group("Doorway"); lathe([(.262, 0), (.250, .062)], 14, m="mega", T=at((.02, -.318, 3.02), rx=90), name="seal seat", smooth=0)                    # the builders' mark does not float before its lintel; the mark itself stays where the Hall of Blood has it too
    group("Yard gate"); log((-.075, -3.86, 2.61), (.075, -3.86, 2.61), .028, n=5, name="banner pole")
def shut():
    """Straw is laid open underneath, stakes and sacks are open where nobody was meant to look: here they are closed, and end grain stands a hair off the log it belongs to."""
    import bmesh
    for o in list(ctx["col"].all_objects):
        n = o.name.split(".")[0]
        if n == "log end": M = o.matrix_world.copy(); M.translation += M.to_3x3() @ V((0, 0, .005)); o.matrix_world = M
        if n not in ("thatch", "stake", "sack", "basket"): continue
        bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); k = len(bm.verts); w = k//5; uv = bm.loops.layers.uv.active; at_ = {l.vert.index: l[uv].uv.copy() for f in bm.faces for l in f.loops} if uv else {}
        new = [bm.faces.new([bm.verts[q] for q in (4*w+i, 4*w+i+1, i+1, i)]) for i in range(w-1)] if n == "thatch" else [bm.faces.new(bm.verts[k-11:k-1])] if n == "sack" else bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=12)["faces"]
        if new:
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            for f in new:
                f.smooth = True
                for l in f.loops:
                    if uv: l[uv].uv = at_[l.vert.index]
        bm.to_mesh(o.data); bm.free()
def settle():
    """Things that lie on others lie on them: stones hang from their ropes, the drum's skin over its rim, hides and cloths on the straw."""
    from mathutils.bvhtree import BVHTree; bpy.context.view_layer.update(); obs = lambda g: list(ctx["sub"][g].objects); pts = lambda o: [o.matrix_world @ q.co for q in o.data.vertices]
    def move(o, d): M = o.matrix_world.copy(); M.translation += V(d); o.matrix_world = M
    ro = obs("Roof ropes"); ends = [min(pts(o), key=lambda q: q.z) for o in ro if o.name.split(".")[0] == "rope"]
    for o in ro:
        if o.name.split(".")[0] in ("rope", "roof rope"): continue
        P = pts(o); c = sum(P, V((0, 0, 0)))/len(P); e = min(ends, key=lambda q: (q-c).length); move(o, (0, 0, e.z + .035 - max(q.z for q in P)))
    for o in obs("War drum"):
        if o.name.startswith("drum skin"): move(o, sum((p.normal*p.area for p in o.data.polygons), V((0, 0, 0))).normalized() @ o.matrix_world.to_3x3().transposed() * .02)
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); vs, fs = [], []
    def lay(o): e = o.evaluated_get(dg); me = e.to_mesh(); k = len(vs); vs.extend(o.matrix_world @ q.co for q in me.vertices); fs.extend([k+i for i in p.vertices] for p in me.polygons); e.to_mesh_clear()
    [lay(o) for g in ("Thatch", "Porch", "Smoke hole", "Roof ropes") for o in obs(g)]; pa = [o for o in obs("Roof patches")]
    for o in pa[:3] + pa[4:] + pa[3:4]:                                       # the last one lies over the great cloth's corner
        tree = BVHTree.FromPolygons(vs, fs); P = pts(o); T = [tuple(q) for p in o.data.polygons for q in ((p.vertices[0], p.vertices[i], p.vertices[i+1]) for i in range(1, len(p.vertices)-1))]; n = sum(((P[b]-P[a]).cross(P[c]-P[a]) for a, b, c in T), V((0, 0, 0))).normalized(); n = n if n.z > 0 else -n
        a = n.orthogonal().normalized(); b = n.cross(a); fan = [V((0, 0, 0))] + [(a*C(60*k) + b*Sn(60*k))*r for r in (.06, .12) for k in range(6)]; flat = [q - n*q.dot(n) for q in P]
        def gap(q): h = [tree.ray_cast(q + d + n*.03, -n, .6)[3] for d in fan]; h = [x-.03 for x in h if x is not None]; return min(h) if h else None
        G = [gap(q) for q in P]; mid = sorted(x for x in G if x is not None)[sum(x is not None for x in G)//2]; G = [mid if x is None else x for x in G]
        W_ = [[math.exp(-((f-g).length/.40)**2) for g in flat] for f in flat]; P = [q - n*(sum(w*x for w, x in zip(W, G))/sum(W) - .016) for q, W in zip(P, W_)]
        for _ in range(30):                                                   # no straw comes through
            up = {}
            for t in T:
                for i in range(7):
                    for j in range(7-i):
                        h = tree.ray_cast((P[t[0]]*i + P[t[1]]*j + P[t[2]]*(6-i-j))/6 + n*.35, -n, .345)[3]
                        if h is not None:
                            for k in t: up[k] = max(up.get(k, 0), min(.358-h, .05))
            if not up: break
            P = [q + n*max(x*w[k] for k, x in up.items()) for q, w in zip(P, W_)]                # softly, with its neighbours: a crease would show in the brushwork
        else: print("straw still through", o.name)
        I_ = o.matrix_world.inverted()
        for q, x in zip(o.data.vertices, P): q.co = I_ @ x
        o.data.update(); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); lay(o)
@building("barracks", "Barracks", 4, 4, 3.3, "8 x 8 m")
def barracks():
    base(4, 4, 3.3, 7, 1.3, .64, .5); yard(4, 4, 7, h=.06, green=16, straw_=130, pebbles=22, amp=.10, sq=6, n=56, keep=lambda x, y: y < .3 or max(abs(x), abs(y)) > 3.6)
    x0, x1, yf, yb, H = -3.50, 3.50, .74, 3.52, 2.40; ym = (yf+yb)/2; ze, zr = 2.42, 5.10; ov = .38; yo = .42
    group("Old stones: footing"); R = random.Random(3)
    for i, (x, y, w, d, rz) in enumerate([(-3.46, .74, .78, .66, 6), (3.46, .74, .76, .64, -8), (3.46, 3.46, .74, .66, 12), (-3.46, 3.46, .80, .66, -5)] + [(x, .74, .70, .50, R.uniform(-6, 6)) for x in (-2.6, -1.7, 1.7, 2.6)] + [(-3.56, y, .50, .70, R.uniform(-6, 6)) for y in (1.55, 2.6)] + [(3.56, y, .50, .70, R.uniform(-6, 6)) for y in (1.55, 2.6)] + [(x, 3.56, .72, .50, R.uniform(-6, 6)) for x in (-2.4, -1.1, .3, 1.5, 2.6)]): oldstone(w, d, .40, (x, y, -.10), 11+i, rz, chips=2, worn=.10, name="foot stone")
    group("Old stones: doorway"); yd = .02; [oldstone(.66, .62, 2.86, (g*.98, yd, -.10), 41+g, 3*g, chips=3, taper=.90, worn=.06, name="door stone") for g in (-1, 1)]; oldstone(3.05, .74, .62, (.02, yd-.02, 2.72), 45, .8, ry=.7, chips=4, taper=.95, worn=.07, name="door lintel"); seal((.02, yd-.40, 3.02), .235); oldstone(1.62, .70, .14, (0, yd-.30, -.03), 46, 1, chips=2, name="door step")
    group("Log walls"); [logwall((g*1.25, yf), (g*x1, yf), .20, H, seed=5+g, over=.26, ends=(0, 1)) for g in (-1, 1)]; logwall((x0, yf), (x0, yb), .383, H+.193, seed=9, over=.25); logwall((x1, yf), (x1, yb), .383, H+.193, seed=10, over=.25); logwall((x0, yb), (x1, yb), .20, H, seed=11, over=.26); [log((g*1.27, yf-.04, 0), (g*1.27, yf-.04, H+.1), .085, .075, 7, name="door post") for g in (-1, 1)]
    group("Doorway"); box(2.44, .08, 2.7, (0, yf+.30, .02), "fdark", 0, "dark hall"); lamp((-.1, yd+.45, .9), "fire", 16); curtain((-.02, yd+.02, 2.64), (1, 0, 0), 1.30, 2.36, 5, "ahide", .52, "door hide", 3, .06)
    group("Gable walls"); [gable(g, yf-.16, yb+.16, x, H+.02, zr-.16, z0=H+.02, seed=12+g, w=(.19, .30)) for g, x in ((-1, x0-.03), (1, x1+.03))]; [log((g*(x1+.10), ym-.98, 3.32), (g*(x1+.10), ym+.98, 3.32), .05, n=6, name="gable rail") for g in (-1, 1)]; [log((g*(x1+.10), ym-.56, 4.06), (g*(x1+.10), ym+.56, 4.06), .045, n=6, name="gable rail") for g in (-1, 1)]; pshield((x0-.17, ym, 2.95), -90, .40, 0, 15)
    group("Roof frame"); trunk((x0-.36, ym, zr-.12), (x1+.34, ym, zr-.18), .092, .082, 7, name="ridge log"); [trunk((x0-.34, y, ze+.02), (x1+.32, y, ze+.01), .080, .072, 7, name="eave log") for y in (yo+.16, 2*ym-yo-.16)]
    for g, x in ((-1, x0-.30), (1, x1+.26)):                                   # the end rafters run on over the ridge and cross
        for s in (-1, 1): a, b = V((x, ym + s*(ym-yo+.02), ze-.02)), V((x, ym, zr-.02)); d = (b-a).normalized(); trunk(a - d*.10, b + d*.82, .070, .050, 7, name="crossed rafter")
        lash((x, ym, zr+.02), (1, 0, 0), .12, .18, 7, 4)
    group("Thatch"); e = ym-yo; xa, xb = x0-.30, x1+.28; F1 = flat_roof((xa, yo, ze+.02), (xb, yo, ze-.03), (xa, ym, zr+.02), (xb, ym, zr-.05), .16, .08, 1); F2 = flat_roof((xb, 2*ym-yo, ze-.03), (xa, 2*ym-yo, ze+.02), (xb, ym, zr-.05), (xa, ym, zr+.02), .16, .08, 2); W = (xb-xa, math.hypot(e, zr-ze)); [straw(F_, W, 56, 8, .115, s, drop_=.08, eave=.10) for F_, s in ((F1, 1), (F2, 2))]
    rp = lambda u: F1(u, 1.0)[0] + V((0, 0, .06)); roll0([rp(-.005), rp(.25), rp(.5), rp(.75), rp(1.005)], .155, 3, "thatchm", .60, "ridge roll", 26); [roll0([F_(u, v)[0] + F_(u, v)[1]*.02 for v in (-.03, .35, .68, 1.0)], .080, 5+u, "thatchm", .58, "verge roll", 11) for F_ in (F1, F2) for u in (0, 1)]; [crossed(rp(u), (1, 0, 0), .64, .025, .32, 3+i) for i, u in enumerate((.06, .17, .28, .39, .61, .72, .83, .94))]
    group("Smoke hole"); P = rp(.5); [log(P + V((sx*.42, sy*.30, -.20)), P + V((sx*.42, sy*.26, .47)), .034, n=5, name="louver post") for sx in (-1, 1) for sy in (-1, 1)]; C1, C2 = [flat_roof(P + V((-.66*g, -.52*g, .28)), P + V((.66*g, -.52*g, .28)), P + V((-.62*g, 0, .66)), P + V((.62*g, 0, .66)), .02, .02, 5) for g in (1, -1)]; [straw(F_, (1.3, .64), 9, 2, .08, 21+i, drop_=.03, eave=.06, stalks=14) for i, F_ in enumerate((C1, C2))]; roll0([P + V((-.68, 0, .70)), P + V((.68, 0, .70))], .080, 8, "thatchm", .45, "ridge roll", 6)
    group("Porch"); F3 = flat_roof((-1.46, yd+.42, 3.30), (1.46, yd+.42, 3.28), (-1.30, 1.52, 3.98), (1.30, 1.52, 3.96), .05, .03, 9); straw(F3, (2.9, 1.3), 20, 3, .10, 31, drop_=.05, eave=.08); [roll0([F3(u, v)[0] + F3(u, v)[1]*.02 for v in (-.04, .5, 1.0)], .070, 11+u, "thatchm", .5, "verge roll", 7) for u in (0, 1)]
    group("Roof ropes"); [weigh(F_, (.035, .14, .25, .36, .64, .75, .86, .965), (.985, .015), .140, 9, 3+k, .078, .22) for k, F_ in enumerate((F1, F2))]; [tube([F_(u, v)[0] + F_(u, v)[1]*.136 for u in [q/22*.98 + .01 for q in range(23)]], .012, "arope", 4, "roof rope", cap=False, smooth=0) for F_ in (F1, F2) for v in (.18, .74)]
    group("Roof patches"); [patch0(F_, u, v, w, h, W, sd, .138, m, turn=t) for F_, u, v, w, h, sd, m, t in ((F1, .785, .60, 1.62, 1.36, 1, "pcl0p", 5), (F1, .135, .46, 1.40, 1.30, 2, "ahide", -9), (F1, .335, .72, 1.10, .96, 3, "furm", 12), (F1, .935, .28, .84, .78, 4, "ahide", 20), (F2, .30, .55, 1.4, 1.2, 5, "furm", 8), (F2, .72, .45, 1.3, 1.1, 6, "pcl0p", -6))]
    group("Shields"); [pshield((x, yf-.17, 1.52 + .04*(i % 2)), 0, .33, 6, 23*i) for i, x in enumerate((-3.10, -2.38, -1.70, 1.70, 2.38, 3.10))]
    group("Yard fence"); lo = (.92, 1.22); rr = (.070, .092); pales((-3.80, .20), (-3.80, -3.62), 0, 21, lo, rr, 4, 41, rail=(.42, .80)); pales((-3.76, -3.78), (-1.34, -3.78), 0, 14, lo, rr, 4, 42, rail=(.42, .80)); pales((1.34, -3.78), (3.76, -3.78), 0, 14, lo, rr, 4, 43, rail=(.42, .80)); pales((3.80, -3.62), (3.80, .20), 0, 21, lo, rr, 4, 44, rail=(.42, .80))
    group("Yard gate"); [trunk((g*1.16, -3.76, -.1), (g*1.16, -3.76, 2.96), .125, .105, 8, name="gate post", ends=(0, 1)) for g in (-1, 1)]; trunk((-1.62, -3.76, 2.62), (1.62, -3.76, 2.66), .090, .080, 7, name="gate beam"); [lash((g*1.16, -3.76, 2.64), (1, 0, 0), .115, .18, 7, 4) for g in (-1, 1)]; [oldstone(.52, .46, .50, (g*1.58, -3.60, -.08), 61+g, 20*g, chips=3, worn=.12) for g in (-1, 1)]; mark((-.60, -3.86, 2.59), (1, 0, 0), .78, 1.10, 1); mark((.60, -3.86, 2.59), (1, 0, 0), .78, 1.10, 2)
    group("Straw men"); [pell(p, rz, sd, 1.78) for p, rz, sd in (((-2.86, -1.02, 0), -24, 1), ((-1.72, -1.52, 0), 10, 2), ((-2.78, -2.42, 0), -40, 4))]
    group("Sparring ring"); c = (2.02, -2.02); lathe([(1.36, .02), (1.24, .075), (0, .085)], 20, (*c, 0), "ringsand", name="ring sand", smooth=30); Q = random.Random(6); [oldstone(Q.uniform(.26, .40), Q.uniform(.20, .28), Q.uniform(.18, .30), tuple(pc(c, a + Q.uniform(-5, 5), 1.40, -.05)), 70+i, a+90, chips=2, worn=.14, name="ring stone") for i, a in enumerate(range(0, 360, 24))]; [flintspear(tuple(pc(c, a, .50, .09)), tuple(pc(c, a+168, .74, .13)), .020, .22) for a in (20, 74)]; pshield((c[0]+.42, c[1]+.46, .165), 30, .32, 82)
    group("Weapon rack"); T = at((3.02, -.30, 0), rz=0); [log(T @ V((g*.72, 0, -.05)), T @ V((g*.72, .02, 1.24)), .046, n=6, name="rack post") for g in (-1, 1)]; [log(T @ V((-.86, y, z)), T @ V((.86, y, z)), .032, n=5, name="rack bar") for y, z in ((.02, 1.14), (.02, .50))]; [flintspear(T @ V((-.60 + .20*i + Q.uniform(-.03, .03), -.30, .03)), T @ V((-.60 + .20*i + Q.uniform(-.05, .05), .12, 2.10 + Q.uniform(-.12, .10)))) for i in range(7)]; pshield((3.02, -.40, .42), 0, .30, 24, 50)
    group("War drum"); drumhide((-1.94, -.12, 0), .52, .66, 26, -12)
    group("Flint bench"); slatebench((-3.16, -.18, 0), .92, .50, .60, 80, 4); [stoneaxe((-3.46 + .22*i, -.34, .64), (.20, 1, .02), (1, 0, .3), .40, .9) for i in range(3)]; [boulder(.045 + .02*(i % 3), (-3.40 + .13*i, .02 + .05*(i % 2), .62), 600+i, "flint") for i in range(5)]; [boulder(.05 + .02*(i % 3), (-2.72 + .10*i, -.42 + .07*(i % 3), .02), 620+i, "flint") for i in range(5)]
    group("Yard fire"); cresset((.02, -1.42, .03), 1.15, 26, 4, 5); [(log((-.62, -2.12, .14), (.10, -2.26, .14), .125, .115, 8, name="seat log"), logend((-.62, -2.12, .14), (-1, .19, 0), .125), logend((.10, -2.26, .14), (1, -.19, 0), .115))]; bale0((3.24, -3.30, .03), 12); bale0((3.30, -2.98, .03), -8) if False else None; [sack0((-3.40, -3.30, .03), 1.05, 30), wickers((-3.30, -2.92, .03), .20, .28, (9, "crag"), 7)]
    group("War standard"); m = V((3.52, .06, 0)); log(m - V((0, 0, .1)), m + V((-.04, 0, 6.60)), .078, .046, 7, name="mast"); t = m + V((-.04, 0, 6.32)); s_ = V((C(-45), Sn(-45), 0)); log(t - s_*1.16, t + s_*.18, .032, .026, 5, name="yard pole"); lash(t, (0, 0, 1), .050, .12); spike5(m + V((-.04, 0, 6.56)), (0, 0, 1), .30, .046, "flint", 4, "mast point"); mark(tuple(t - s_*.58 - V((0, 0, .03))), tuple(s_), 1.02, 2.20, 5, bar_=False)
    closed(x0, x1, yf, yb, H, F1, F2); shut(); settle()
    moss(.44, 17)
