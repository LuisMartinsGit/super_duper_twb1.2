"""Building blockout kit. Metres, Z up, the building's front faces -Y (Unity +Z)."""
import bpy, bmesh, math
from mathutils import Vector as V, Matrix, Quaternion
from stage import clay
D = math.radians
GREY = dict(stone=.30, wall=.56, roof=.155, trim=.44, wood=.21, cloth=.33, crystal=.88, dark=.035, prop=.25, metal=.40, glow=.95, man=.36)
ctx = dict(col=None, T=Matrix(), grp="part")

def mat(k): return clay(k, GREY[k], .28 if k == "crystal" else .62, {"crystal": .3, "glow": .9}.get(k, 0))

def begin(col, T=None): ctx.update(col=col, T=T or Matrix(), grp="part", sub={})
def group(name):
    ctx["grp"] = name
    if name not in ctx["sub"]:
        c = bpy.data.collections.new(f"{ctx['col'].name} | {name}"); ctx["col"].children.link(c); ctx["sub"][name] = c

def obj(name, verts, faces, m, smooth=35, bevel=0.0, solid=0.0, T=None, weld=False, off=-1):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces)
    if weld:
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
        bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-4); bm.to_mesh(me); bm.free()
    bm = bmesh.new(); bm.from_mesh(me)
    if not solid: bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me); bm.free()
    me.materials.append(mat(m)); o = bpy.data.objects.new(name, me)
    (ctx["sub"].get(ctx["grp"]) or ctx["col"]).objects.link(o); o.matrix_world = ctx["T"] @ (T or Matrix())
    if solid: s = o.modifiers.new("thick", "SOLIDIFY"); s.thickness = solid; s.offset = off; s.use_even_offset = m not in ('silk', 'silk2'); s.use_quality_normals = True
    if bevel: b = o.modifiers.new("bevel", "BEVEL"); b.width = bevel; b.segments = 1; b.limit_method = "ANGLE"; b.angle_limit = D(40); b.use_clamp_overlap = True
    if smooth: me.polygons.foreach_set("use_smooth", [True]*len(me.polygons)); me.set_sharp_from_angle(angle=D(smooth))
    o["mat"] = m
    return o

def at(p=(0, 0, 0), rz=0, rx=0, ry=0): return Matrix.Translation(V(p)) @ Matrix.Rotation(D(rz), 4, "Z") @ Matrix.Rotation(D(ry), 4, "Y") @ Matrix.Rotation(D(rx), 4, "X")

def frus(w0, d0, w1, d1, h, p=(0, 0, 0), m="stone", bevel=.03, name="block", **k):
    a, b, c, d = w0/2, d0/2, w1/2, d1/2
    v = [(-a, -b, 0), (a, -b, 0), (a, b, 0), (-a, b, 0), (-c, -d, h), (c, -d, h), (c, d, h), (-c, d, h)]
    f = [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    return obj(name, v, f, m, 0, bevel, T=at(p, **k))
def box(w, d, h, p=(0, 0, 0), m="stone", bevel=.02, name="box", **k): return frus(w, d, w, d, h, p, m, bevel, name, **k)

def lathe(prof, n=24, p=(0, 0, 0), m="stone", bevel=0, name="lathe", T=None, smooth=35, a0=0, a1=360, sx=1, sy=1, **k):
    full = abs(a1 - a0) >= 359.9; cnt = n if full else n + 1
    v = [(r*math.cos(D(a0 + (a1-a0)*i/n))*sx, r*math.sin(D(a0 + (a1-a0)*i/n))*sy, z) for r, z in prof for i in range(cnt)]
    f = [(j*cnt + i, j*cnt + (i+1) % cnt, (j+1)*cnt + (i+1) % cnt, (j+1)*cnt + i) for j in range(len(prof)-1) for i in range(cnt if full else n)]
    if full and prof[0][0] > 1e-4: f.append(tuple(reversed(range(cnt))))
    if full and prof[-1][0] > 1e-4: f.append(tuple((len(prof)-1)*cnt + i for i in range(cnt)))
    return obj(name, v, f, m, smooth, bevel, T=T or at(p, **k), weld=True)
def cyl(r, h, p=(0, 0, 0), m="stone", n=16, r1=None, bevel=0, name="cyl", **k): return lathe([(r, 0), (r if r1 is None else r1, h)], n, p, m, bevel, name, **k)

def tube(pts, r, m="trim", n=8, name="tube", cap=True, flat=1.0, up=None, smooth=40):
    """Sweep a round (or flattened) section along points; r is a number or one radius per point."""
    P = [V(p) for p in pts]; R = r if isinstance(r, (list, tuple)) else [r]*len(P); v, f = [], []; N = None
    for i, p in enumerate(P):
        t = (P[min(i+1, len(P)-1)] - P[max(i-1, 0)]).normalized()
        if N is None: N = (V(up) if up else (V((0, 0, 1)) if abs(t.z) < .9 else V((0, 1, 0)))); 
        N = (N - t*N.dot(t)).normalized(); B = t.cross(N)
        v += [p + (B*math.cos(2*math.pi*k/n)*flat + N*math.sin(2*math.pi*k/n))*R[i] for k in range(n)]
    for i in range(len(P)-1): f += [(i*n + k, i*n + (k+1) % n, (i+1)*n + (k+1) % n, (i+1)*n + k) for k in range(n)]
    if cap: f += [tuple(reversed(range(n))), tuple((len(P)-1)*n + k for k in range(n))]
    return obj(name, v, f, m, smooth, weld=min(R) < 1e-3)

def slab(poly, t, T=None, m="trim", bevel=.015, name="slab", smooth=30):
    """Extrude a 2D outline (x,z) by t along +Y, centred."""
    n = len(poly); v = [(x, -t/2, z) for x, z in poly] + [(x, t/2, z) for x, z in poly]
    f = [tuple(range(n)), tuple(reversed(range(n, 2*n)))] + [(i, (i+1) % n, n + (i+1) % n, n + i) for i in range(n)]
    return obj(name, v, f, m, smooth, bevel, T=T)

def crystal(h, r, p, m="crystal", n=6, waist=.62, name="crystal", **k):
    return lathe([(0, 0), (r*.92, h*.30), (r, h*waist*.8), (r*.80, h*.74), (0, h)], n, p, m, 0, name, smooth=0, **k)

# ── curved roofs ─────────────────────────────────────────────────────────
def sag(s, k): return (1-k)*s + k*s*s
def hip_roof(a, b, ra, rb, z0, z1, c=(0, 0), k=.42, up=.30, flare=.12, ns=8, nt=14, ribs=.46, thick=.09, m="roof", beams=True, trim="trim", name="roof", fin=True):
    """Rectangular curved roof with lifted corners. a,b half sizes at the eave; ra,rb at the top (rb=0 -> ridge along X, ra=0 -> along Y)."""
    def surf(side, t, s):
        x, y = a + (ra-a)*s, b + (rb-b)*s; e = abs(t)**4*(1-s)**2; q = flare*e; z = z0 + (z1-z0)*sag(s, k) + up*e
        X, Y = x + q, y + q
        return [(t*X, -Y, z), (X, t*Y, z), (-t*X, Y, z), (-X, -t*Y, z)][side]
    C = V((c[0], c[1], 0)); v, f = [], []; cnt = 4*nt
    for j in range(ns+1): v += [V(surf(i, -1 + 2*q/nt, j/ns)) + C for i in range(4) for q in range(nt)]
    for j in range(ns): f += [(j*cnt+i, j*cnt+(i+1) % cnt, (j+1)*cnt+(i+1) % cnt, (j+1)*cnt+i) for i in range(cnt)]
    if ra > .01 and rb > .01: f.append(tuple(ns*cnt+i for i in range(cnt)))
    obj(name, v, f, m, 30, solid=thick, weld=True)
    def line(side, w0, smax, n=5):       # a tile rib: constant offset along the eave, running up the slope
        out = []
        for i in range(n+1):
            s = smax*i/n; full = (a + (ra-a)*s) if side % 2 == 0 else (b + (rb-b)*s)
            out.append(V(surf(side, max(-1, min(1, w0/full if full > 1e-4 else 0)), s)) + C + V((0, 0, .015)))
        return out
    if ribs:
        for side in range(4):
            A, B, T = (a, ra, b-rb) if side % 2 == 0 else (b, rb, a-ra)
            if T < .05: continue
            q = max(1, round(2*A/ribs))
            for i in range(1, q):
                w0 = -A + 2*A*i/q; sm = 1 if abs(w0) <= B or A-B < 1e-4 else (A-abs(w0))/(A-B)
                if sm > .12: tube(line(side, w0, sm*.985), .034, m, 4, "rib", cap=False, smooth=0)
    if beams:
        for i in range(4):
            pts = [V(surf(i, 1, s/6)) + C + V((0, 0, .06)) for s in range(7)]; d = (pts[0]-pts[1]).normalized()
            tube([pts[0] + d*.16 + V((0, 0, .10)), pts[0] + d*.02 + V((0, 0, .02))] + pts[1:], [.03, .075] + [.085]*6, trim, 6, "hip")
        if max(ra, rb) > .2:
            ax = V((1, 0, 0)) if ra > rb else V((0, 1, 0)); L = max(ra, rb); mid = V((c[0], c[1], z1))
            tube([mid - ax*(L+.12) + V((0, 0, .13)), mid - ax*L*.5 + V((0, 0, .05)), mid + V((0, 0, .03)), mid + ax*L*.5 + V((0, 0, .05)), mid + ax*(L+.12) + V((0, 0, .13))], .13, trim, 6, "ridge")
            if fin:
                for sg in (-1, 1): crystalfin(mid + ax*sg*(L+.05) + V((0, 0, .1)), ax*sg)

def crystalfin(p, d):
    rz = math.degrees(math.atan2(d.y, d.x))
    slab([(-.16, 0), (.10, 0), (.20, .22), (.08, .52), (.02, .26), (-.10, .20)], .10, at(p, rz=rz), "trim", .01, "finial")

def ring(a, b, n=2.6, cnt=48, th0=0, th1=360, z=0, c=(0, 0), lift=0.0, pw=3):
    """Points on a superellipse; corners can be lifted like an upturned eave."""
    full = abs(th1-th0) >= 359.9; out = []
    for i in range(cnt if full else cnt+1):
        t = D(th0 + (th1-th0)*i/cnt); ct, st = math.cos(t), math.sin(t)
        out.append(V((c[0] + a*math.copysign(abs(ct)**(2/n), ct), c[1] + b*math.copysign(abs(st)**(2/n), st), z + lift*abs(math.sin(2*t))**pw)))
    return out

def loft(rings, m, closed=True, solid=0.0, name="loft", smooth=35, cap0=False, cap1=False, bevel=0, off=-1):
    n = len(rings[0]); v = [p for r in rings for p in r]
    f = [(j*n+i, j*n+(i+1) % n, (j+1)*n+(i+1) % n, (j+1)*n+i) for j in range(len(rings)-1) for i in range(n if closed else n-1)]
    if cap0: f.append(tuple(reversed(range(n))))
    if cap1: f.append(tuple((len(rings)-1)*n+i for i in range(n)))
    return obj(name, v, f, m, smooth, bevel, solid, weld=True, off=off)

# ── parts ────────────────────────────────────────────────────────────────
def column(p, h, r=.13, m="wood", n=12):
    lathe([(r*1.7, 0), (r*1.7, .09), (r*1.15, .15), (r, .22), (r*.86, h-.30), (r*1.05, h-.24), (r*1.6, h-.10), (r*1.6, h)], n, p, m, name="column")
def steps(w, n, rise, run, p, m="stone"):
    """p = middle of the top edge; steps go down toward -Y."""
    for i in range(n): box(w, run*(i+1)+.25, rise, (p[0], p[1] + .125 - run*(i+1)/2, p[2] - rise*(i+1) - .008), m, .015, "step")
def door(w, h, p, rz=0, frame=.16, leaf=True, m="trim"):
    T = lambda q: ctx_p(p, rz, q)
    box(w, .12, h, T((0, -.01, 0)), "dark", 0, "opening", rz=rz)
    for s in (-1, 1): box(w*.36, .05, h-.12, T((s*w*.30, -.09, 0)), "wood", .01, "door leaf", rz=rz)
    for s in (-1, 1): box(frame, .24, h+frame, T((s*(w/2+frame/2), 0, 0)), m, .015, "jamb", rz=rz)
    box(w+2*frame+.16, .28, frame*1.15, T((0, 0, h)), m, .02, "lintel", rz=rz)
def ctx_p(p, rz, q): return tuple(V(p) + Matrix.Rotation(D(rz), 3, "Z") @ V(q))
def shield(r, p, rx=90, rz=0, m="metal", boss="trim"):
    """Round shield; its face looks along local +Z before rotation (rx=90 faces -Y)."""
    T = at(p, rz=rz, rx=rx)
    lathe([(r, -.03), (r, .04), (r*.90, .05), (r*.86, .03), (r*.60, .10), (r*.30, .14), (0, .15)], 20, m=m, T=T, name="shield")
    lathe([(r*.27, .10), (r*.24, .22), (r*.12, .28), (0, .29)], 10, m=boss, T=T, name="boss")
def spear(p0, p1, r=.055, blade=1.3, bw=.30, m="wood", bm="metal", band=True, face=(0, -1, 0)):
    a, b = V(p0), V(p1); d = (b-a).normalized(); n = b - d*blade
    tube([a, a.lerp(n, .5), n], r, m, 8, "shaft"); s = d.cross(V(face)).normalized(); q = s.cross(d).normalized()
    T = Matrix.Translation(n) @ Matrix([[s.x, q.x, d.x], [s.y, q.y, d.y], [s.z, q.z, d.z]]).to_4x4()
    w, L, t = bw, blade, bw*.26
    v = [(0, 0, L)] + [(sx*w*.5, 0, L*.32) for sx in (-1, 1)] + [(sx*w*.17, 0, 0) for sx in (-1, 1)] + [(0, sy*t*.5, L*.34) for sy in (-1, 1)] + [(0, sy*t*.4, 0) for sy in (-1, 1)]
    obj("blade", v, [(0, 1, 5), (0, 5, 2), (0, 6, 1), (0, 2, 6), (1, 3, 7, 5), (5, 7, 4, 2), (1, 6, 8, 3), (6, 2, 4, 8), (3, 8, 4, 7)], bm, 0, T=T)
    if band: lathe([(r*1.2, -.12), (r*2.2, -.06), (r*2.2, .06), (r*1.4, .12)], 8, m="trim", T=T, name="collar")
def banner(p, w=.6, h=1.5, rz=0, pole=None, m="cloth"):
    T = at(p, rz=rz); slab([(-w/2, 0), (w/2, 0), (w/2, -h), (0, -h-.22), (-w/2, -h)], .05, T, m, 0, "banner"); box(w+.16, .07, .07, p, "trim", .01, "rod", rz=rz)
    if pole: cyl(.045, pole, (p[0], p[1]+.06, p[2]-pole+.25), "wood", 8)
def soldier(p, rz=0, m="man", spear_=True):
    """A stand-in for the Spearman prefab: 2.0 m tall."""
    q = lambda x, y, z: ctx_p(p, rz, (x, y, z))
    for s in (-1, 1): lathe([(.10, 0), (.115, .12), (.09, .45), (.125, .86)], 8, q(s*.13, 0, 0), m, name="leg")
    lathe([(.23, .82), (.25, 1.0), (.21, 1.18), (.27, 1.46), (.22, 1.58), (.09, 1.64)], 10, q(0, 0, 0), m, name="torso", sy=.72, rz=rz)
    lathe([(.09, 1.62), (.13, 1.70), (.145, 1.82), (.10, 1.95), (0, 2.0)], 10, q(0, 0, 0), m, name="head")
    for s in (-1, 1): tube([q(s*.27, 0, 1.48), q(s*.36, -.05, 1.20), q(s*.34, -.26, 1.06)], [.085, .07, .06], m, 6, "arm")
    shield(.42, q(.34, -.34, 1.12), 90, rz, m, m)
    if spear_: spear(q(-.36, -.30, .05), q(-.36, -.30, 2.5), .022, .32, .10, m, m, False)
def dummy(p, rz=0):
    q = lambda x, y, z: ctx_p(p, rz, (x, y, z))
    cyl(.07, 1.75, p, "wood", 8); tube([q(-.55, 0, 1.32), q(.55, 0, 1.32)], .05, "wood", 6); lathe([(.16, .75), (.25, 1.0), (.24, 1.35), (.12, 1.5)], 10, p, "prop"); lathe([(.10, 1.5), (.15, 1.62), (.13, 1.78), (0, 1.86)], 10, p, "metal"); shield(.32, q(.42, -.14, 1.15), 90, rz)
def rack(p, rz=0, n=5, w=1.7):
    q = lambda x, y, z: ctx_p(p, rz, (x, y, z))
    for s in (-1, 1): box(.09, .5, .08, q(s*w/2, 0, 0), "wood", .01, rz=rz); box(.09, .09, 1.35, q(s*w/2, .1, 0), "wood", .01, rz=rz)
    for z in (.45, 1.22): box(w+.2, .08, .08, q(0, .1, z), "wood", .01, rz=rz)
    for i in range(n): x = -w/2 + w*(i+.5)/n; spear(q(x, -.14, .02), q(x, .12, 1.98), .022, .34, .11, "wood", "metal", False)
def lowwall(x0, y0, x1, y1, h=1.05, t=.30, cap=True, m="wall"):
    a, b = V((x0, y0, 0)), V((x1, y1, 0)); L = (b-a).length; rz = math.degrees(math.atan2(y1-y0, x1-x0)); c = (a+b)/2
    frus(L, t+.18, L, t, .40, (c.x, c.y, 0), "stone", .02, "footing", rz=rz); box(L, t-.08, h-.40, (c.x, c.y, .40), m, .01, "low wall", rz=rz)
    if cap: box(L+.04, t+.14, .10, (c.x, c.y, h), "trim", .02, "coping", rz=rz)
    else: box(L, t-.06, .02, (c.x, c.y, h), m, 0, "wall top", rz=rz)
def post(p, h, w=.34, top="crystal"):
    frus(w*1.5, w*1.5, w*1.1, w*1.1, .35, p, "stone", .02); box(w*.82, w*.82, h-.35, (p[0], p[1], p[2]+.35), "wall", .02); frus(w*1.2, w*1.2, w*1.45, w*1.45, .14, (p[0], p[1], p[2]+h), "trim", .015)
    if top == "crystal": crystal(.52, .13, (p[0], p[1], p[2]+h+.14))
    elif top == "fire": lathe([(.10, 0), (.24, .10), (.26, .22), (.18, .22)], 10, (p[0], p[1], p[2]+h+.14), "metal"); crystal(.5, .14, (p[0], p[1], p[2]+h+.30), "glow", 5)
def skirt(w, d, h=.5, c=(0, 0), out=.16, deep=1.3, m="stone"):
    """Stone base leaning in, running 1.3 m underground so it can stand on a slope."""
    g = out*(deep+h)/h if h else out
    frus(w+2*min(g, .55), d+2*min(g, .55), w, d, deep+h, (c[0], c[1], -deep), m, .03, "base")
