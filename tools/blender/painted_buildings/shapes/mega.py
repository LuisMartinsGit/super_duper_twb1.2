"""Megalith kit: hewn monoliths, cyclopean masonry, rubble. Metres, Z up, front faces -Y."""
import bpy, random
from mathutils import noise
from bkit import *
import bkit, stage
GREY.update(mega=.235, megadark=.085, wall=.58, new=.60, thatch=.40, hide=.50, iron=.075, silver=.50, sand=.50, silk=.30, board=.19, rune=.14, brass=.42, slate=.105)
OLD = (1.36, 1.0, .68)                 # the old stones carry one warm tint in every state, everything added stays grey
GREY.update(drock=.070, dtim=.150, white=.62, leaf=.21, rug=.27, bone=.52, brass=.195, hide=.44, silk=.25, silk2=.60, silver=.46, canvas=.50, plate=.20, floor=.40, player=.30, lime=.48, adobe=.47, silkd=.16, silkl=.55)
GLOWS = dict(aether=((.045, .20, 1.0), 1.25), sun=((1.0, .43, .055), 1.15), blood=((.46, .006, .005), 1.0), hot=((.86, .022, .012), 1.05), fire=((1.0, .13, .012), 1.55))     # the only colours besides the old stone
def mat(k):
    if k in GLOWS:
        m = bpy.data.materials.get(k)
        if m: return m
        c, e = GLOWS[k]; m = clay(k, .5, .5, e, c); m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*[x*.12 for x in c], 1); m.diffuse_color = (*c, 1); return m
    if k in ("mega", "megadark"): return clay(k, GREY[k], .8, 0, OLD)
    return clay(k, GREY[k], {"crystal": .28, "silver": .35, "brass": .4, "iron": .5}.get(k, .66), {"crystal": .3, "glow": .9}.get(k, 0))
bkit.mat = mat                          # every bkit part now uses this table

def solid(name, bm, m, T=None, bevel=.03, ang=28):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(mat(m)); o = bpy.data.objects.new(name, me)
    (ctx["sub"].get(ctx["grp"]) or ctx["col"]).objects.link(o); o.matrix_world = ctx["T"] @ (T or Matrix()); o["mat"] = m
    if bevel: b = o.modifiers.new("bevel", "BEVEL"); b.width = bevel; b.segments = 1; b.limit_method = "ANGLE"; b.angle_limit = D(ang); b.use_clamp_overlap = True
    return o

def weather(bm, amp=.06, step=.45, seed=0.0, flat=9.0):
    """Wear a stone down: long edges are split, faces ripple a little, corners and edges are eaten back."""
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    for _ in range(6):
        e = [e for e in bm.edges if e.calc_length() > step*1.4]
        if not e: break
        bmesh.ops.subdivide_edges(bm, edges=e, cuts=1); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    bm.normal_update(); off = V((seed*1.71, seed*.93, seed*2.37)); mv = []
    for v in bm.verts:
        a, b = noise.noise(v.co*1.1 + off), noise.noise(v.co*2.7 + off*2); d = amp*(.50*a + .45*b); sharp = max((e.calc_face_angle(0) for e in v.link_edges), default=0) > .6
        if sharp: d -= amp*(.45 + 2.3*max(0, b + .12) + 1.2*max(0, a))
        mv.append(v.normal*d)
    for v, d in zip(bm.verts, mv): v.co += d
    bmesh.ops.dissolve_limit(bm, angle_limit=D(flat), verts=bm.verts[:], edges=bm.edges[:]); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])

def hull(pts, m="mega", name="stone", T=None, cuts=(), dissolve=6.5, bevel=.03, wear=.06, step=.45, seed=0.0):
    """Convex stone from points, then clipped by planes (point, outward normal)."""
    bm = bmesh.new()
    for p in pts: bm.verts.new(p)
    r = bmesh.ops.convex_hull(bm, input=bm.verts[:]); dead = {g for k in ("geom_interior", "geom_unused") for g in r[k] if isinstance(g, bmesh.types.BMVert)}
    bmesh.ops.delete(bm, geom=list(dead), context="VERTS")
    for co, no in cuts:
        r = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-4, plane_co=co, plane_no=no, clear_outer=True)
        e = [g for g in r["geom_cut"] if isinstance(g, bmesh.types.BMEdge) and g.is_valid]
        if len(e) > 2: bmesh.ops.contextual_create(bm, geom=e)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=.004); bmesh.ops.dissolve_limit(bm, angle_limit=D(dissolve), verts=bm.verts[:], edges=bm.edges[:]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    if wear and m in ("mega", "drock"): weather(bm, wear, step, seed); bevel = 0
    return solid(name, bm, m, T, bevel)

def mono(w, d, h, p=(0, 0, 0), rz=0, rx=0, ry=0, seed=0, taper=.92, rough=.03, worn=.10, chips=3, snap=None, m="mega", name="monolith", bevel=.035, T=None, wear=None):
    """One hewn megalith standing on p. snap=(height share, tilt, direction) breaks its top off."""
    R = random.Random(seed*7919 + 13); s = min(w, d, h); n = [max(2, round(x/.9)) for x in (w, d, h)]; pts = []
    for i in range(n[0]+1):
        for j in range(n[1]+1):
            for k in range(n[2]+1):
                u, v, t = 2*i/n[0]-1, 2*j/n[1]-1, k/n[2]; e = (abs(u) == 1) + (abs(v) == 1) + (t in (0, 1))
                if not e: continue
                f = 1 + (taper-1)*t; q = worn*s*(0, 0, .22, .62)[e]*R.uniform(.5, 1.25)
                pts.append((u*(w/2*f - (q if abs(u) == 1 else 0)) + R.uniform(-1, 1)*rough, v*(d/2*f - (q if abs(v) == 1 else 0)) + R.uniform(-1, 1)*rough, t*h + (q if t == 0 else -q if t == 1 else 0) + R.uniform(-1, 1)*rough*(0 < t < 1)))
    cuts = []
    if snap:
        z, tl, dr = snap; no = V((math.sin(D(tl))*math.cos(D(dr)), math.sin(D(tl))*math.sin(D(dr)), math.cos(D(tl)))); cuts.append((V((0, 0, h*z)), no))
        a = D(dr + R.uniform(90, 150)); cuts.append((V((math.cos(a)*w*.18, math.sin(a)*d*.18, h*z)), V((math.cos(a)*.75, math.sin(a)*.75, .66)).normalized()))
    for c in range(chips):
        sx, sy, sz = R.choice((-1, 1)), R.choice((-1, 1)), 1 if R.random() < .75 else 0; ab = V((sx*R.uniform(.25, 1), sy*R.uniform(.25, 1), (1 if sz else -1)*R.uniform(.25, .9))).normalized()
        f = taper if sz else 1; co = V((sx*w/2*f, sy*d/2*f, h*sz)); 
        if snap and sz: co.z = h*snap[0]
        cuts.append((co - ab*s*R.uniform(.16, .34), ab))
    flr = 'slab' in name or 'step' in name or 'paving' in name
    return hull(pts, m, name, T or at(p, rz=rz, rx=rx, ry=ry), cuts, bevel=bevel, wear=(.035 if flr else min(.085, .055*s**.7)) if wear is None else wear, step=.62 if flr else max(.34, min(.50, s*.42)), seed=seed*.37 + 1)

def boulder(r, p, seed=0, m="mega", flat=.7):
    R = random.Random(seed*31 + 5); pts = []
    for i in range(22):
        z = R.uniform(-1, 1); a = R.uniform(0, 6.283); q = (1-z*z)**.5*R.uniform(.82, 1.1); pts.append((q*math.cos(a)*r*1.15, q*math.sin(a)*r*.9, z*r*flat))
    return hull(pts, m, "rubble", at((p[0], p[1], p[2] + r*flat*.55), rz=R.uniform(0, 360), rx=R.uniform(-18, 18)), dissolve=14, bevel=.02, wear=0)
def rubble(c, n, spread, seed, size=(.14, .42), keep=lambda x, y: True, lim=4.85):
    R = random.Random(seed); k = 0
    while k < n:
        x, y, r = c[0] + R.gauss(0, spread), c[1] + R.gauss(0, spread), size[0] + (size[1]-size[0])*R.random()**2; k += 1
        if abs(x) + r*1.2 < lim and abs(y) + r*1.2 < lim and keep(x, y): boulder(r, (x, y, c[2] if len(c) > 2 else 0), seed*100 + k)

def masonry(fn, L, H, seed=0, cell=(1.45, .98), top=None, t=1.0, gap=.022, m="mega", closed=False, hole=None, name="block", rough=.045, z0=0.0, lo=None, bevel=.03):
    """Cyclopean wall in (u along, z up, q across -.5..+.5). fn maps to space. Blocks above top(u) are missing; lo(u): only blocks above it."""
    R = random.Random(seed*101 + 7); zs = [z0]
    while zs[-1] < H - cell[1]*.35: zs.append(min(H, zs[-1] + cell[1]*R.uniform(.72, 1.35)))
    zs[-1] = H; ph = [(R.uniform(0, 6.28), R.uniform(.7, 1.5), R.uniform(.05, .13)*cell[1]) for _ in zs]
    wav = lambda j, u: 0 if j == 0 or (j == len(zs)-1) else ph[j][2]*(math.sin(u*ph[j][1]*2*math.pi/max(L/round(L/2.2 or 1), 1) + ph[j][0]) if closed else math.sin(u*ph[j][1] + ph[j][0]))
    out = []
    for j in range(len(zs)-1):
        us = [0.0]; w0 = cell[0]*(1.12 - .10*j/max(1, len(zs)-2))
        while us[-1] < L - w0*.55: us.append(us[-1] + w0*R.uniform(.62, 1.42))
        if len(us) == 1: us.append(L)
        k = L/us[-1]; us = [u*k for u in us]; off = R.uniform(0, w0) if closed else 0
        sl = [(R.uniform(-.09, .09)*w0) for _ in us]; sl[0] = sl[-1] = (sl[0] if closed else 0)
        for i in range(len(us)-1):
            a, b = us[i] + off, us[i+1] + off; mid = (a+b)/2; zc = (zs[j]+zs[j+1])/2; um = mid % L if closed else mid
            if top and zc > top(um): continue
            if lo and zc < lo(um): continue
            if hole and hole(um, zc): continue
            pts = []; dq = R.uniform(-.5, 1)*rough; n = max(1, round((b-a)/.7)); g = gap
            for q in (-.5, .5):
                for i2 in range(n+1):
                    f = i2/n
                    for jj, sg in ((j, 1), (j+1, -1)):
                        ue = a + (b-a)*f + (sl[i]*(1-f) + sl[i+1]*f)*(-1 if jj == j else 1); ue += g if i2 == 0 else -g if i2 == n else 0
                        c = .035*(i2 in (0, n)); pts.append(fn(ue + (c if i2 == 0 else -c if i2 == n else 0), zs[jj] + wav(jj, ue) + sg*(g + c*.8 + R.uniform(0, .02)), q*(1 + 2*dq/t) - (0 if q < 0 else 0)))
            cen = sum((V(p) for p in pts), V())/len(pts); out.append(hull(pts, m, name, dissolve=9, bevel=bevel, wear=.055, step=.42, seed=seed + j*3.1 + i*.7))
    return out
def straight(a, b, t, batter=0.0, H=1.0, z0=0.0):
    """Wall mapping from a to b; the outer face is on the right of a->b (q=-.5) and may lean in with height."""
    A, B = V((a[0], a[1], 0)), V((b[0], b[1], 0)); d = (B-A).normalized(); n = V((d.y, -d.x, 0))
    return lambda u, z, q: A + d*u + n*(-q*t - (batter*z if q < 0 else 0)*1.0) + V((0, 0, z0 + z))
def drum(c, r0, r1, H, t, a0=0.0, z0=0.0):
    """Round tower mapping; u runs counter-clockwise measured on the base circle, q=-.5 is the outer face."""
    def f(u, z, q):
        a = D(a0) + u/r0; r = r0 + (r1-r0)*z/H - (q+.5)*t; return V((c[0] + r*math.cos(a), c[1] + r*math.sin(a), z0 + z))
    return f

def groove(c, r, w=.07, m="megadark", T=None, n=40, depth=.05):
    """Carved ring: a dark band just proud of the face it sits on (local XY plane)."""
    v = [(rr*math.cos(2*math.pi*i/n), rr*math.sin(2*math.pi*i/n), z) for rr, z in ((r-w/2, 0), (r-w/2, depth), (r+w/2, depth), (r+w/2, 0)) for i in range(n)]
    obj("carved ring", v, [(j*n+i, j*n+(i+1) % n, (j+1)*n+(i+1) % n, (j+1)*n+i) for j in range(3) for i in range(n)], m, 0, T=T or at(c))
def seal(c, r=.5, rx=90, rz=0, ry=0, rings=3):
    """The builders' mark: rings cut round a cup."""
    T = at(c, rz=rz, rx=rx, ry=ry)
    for i in range(1, rings+1): groove(c, r*(.34 + .66*i/rings), max(.045, r*.10), T=T)
    lathe([(r*.20, 0), (r*.20, .05), (0, .05)], 14, T=T, m="megadark", name="carved cup")
