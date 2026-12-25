"""Fortress kit: what every state shares. Old stone tower bases and wall courses, crowned walls and towers, merlon shapes per culture.
The plan is the same for ruin, Age 0 and all three cultures: four corner towers, a great gate at the front, three curtain walls and a keep."""
from kits2 import *
from ruins import mono, rubble, boulder, seal, paving, wild
from states import mend
X, F, ZB = 4.12, .38, 4.20                        # line of the old posts, floor, top of the old beams
HB = ZB-.82                                       # underside of the beams
TC, TW = 3.62, 2.60                               # tower centre and the width of its old base
CORN = ((-1, -1), (1, -1), (1, 1), (-1, 1))       # near, right, back, left as the match camera sees them
RD = lambda r, d: ((r+d)/2**.5, (d-r)/2**.5)      # right and depth as the match camera sees them
MOVE = []                                         # the working parts of the state being built
def mover(name, groups, kind, pivot, axis=(0, 0, 1), only=None, **k): MOVE.append(dict(name=name, groups=list(groups), only=only and list(only), kind=kind, pivot=[round(float(x), 4) for x in pivot], axis=[round(float(x), 4) for x in axis], **k))
FX = []                                           # soft flames: pictures of fire that always turn towards the viewer
def flame(p, w, h, f=0, m=1, g=1.7): FX.append(dict(p=[round(float(x), 3) for x in ctx["T"] @ V(p)], w=round(float(w), 3), h=round(float(h), 3), f=int(f) % 16, m=m, g=g, grp=ctx["grp"]))
def fire(p, s=1.0, n=4, seed=0, spread=.30, W=None, k="fire"):
    """A fire: one tall flame and a few lower ones round it, each at its own moment of the loop."""
    R = random.Random(seed*7 + 3); flame(p, .78*s, 1.15*s, R.randrange(16), R.choice((-1, 1)))
    for i in range(n-1): a = 6.283*i/(n-1) + R.uniform(-.4, .4); q = R.uniform(.55, .82); flame((p[0] + math.cos(a)*spread*s, p[1] + math.sin(a)*spread*s, p[2] - .03*s), .66*s*q, .98*s*q, R.randrange(16), R.choice((-1, 1)), 1.5)
    if W: lamp((p[0], p[1], p[2] + .55*s), k, W)
DEEP = 4.0                                        # the game lets you build on 15 degrees and stands a building on its highest corner, so the lowest corner of a 10 m plot can be 3.8 m further down
def footing(m="mega", deep=DEEP, top=.05, edge=4.95):
    """The part under the ground: four courses of the same giant stones, square to the plot, as deep as the steepest building ground needs."""
    group("Underground base"); H = (1.05, 1.02, 1.0, .98); zz = top; box(2*edge-.9, 2*edge-.9, deep+top-.03, (0, 0, -deep), "megadark", 0, "base core"); R = random.Random(9)
    for j, h in enumerate(H):
        zz -= h; n = 6; off = .5 if j % 2 else 0
        for i, ((dx, dy), rz) in enumerate((((0, -1), 0), ((1, 0), 90), ((0, 1), 180), ((-1, 0), 270))):
            t = V((-dy, dx, 0)); o = V((dx, dy, 0)); a, b = (-edge, edge-.80) if j % 2 else (-edge+.80, edge); us = [a] + [a + (b-a)*(q + R.uniform(-.13, .13))/n for q in range(1, n)] + [b]
            for q in range(n): w = us[q+1]-us[q]; c = o*(edge-.40-R.uniform(0, .015)) + t*(us[q]+us[q+1])/2; fit(w-.018, .80, h-.012, (c.x, c.y, zz), 900 + j*40 + i*10 + q, m, "base stone", rz, chips=0, worn=.03, wear=.022, rough=.010, taper=1.0)
def threshold(m="mega"): group("Old stones: floor"); fit(2.30, 2.02, .17, (0, -3.90, .265), 951, m, "threshold stone", 0, chips=1, worn=.05, wear=.02, rough=.008, taper=.99)
def notch(sumd, grp="Old stones: towers"):
    """Cuts the upright corners of the old tower stones back to a flat, so that a post can stand in the corner and run down to the ground. sumd = how far out the flat lies, measured along x plus y from the tower's middle."""
    for o in list(ctx["sub"][grp].objects):
        M = o.matrix_world; q = min(CORN, key=lambda k: (M.translation.x - k[0]*TC)**2 + (M.translation.y - k[1]*TC)**2); c = V((q[0]*TC, q[1]*TC, 0)); bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(M); hit = False
        for a, b in CORN:
            n = V((a, b, 0)).normalized(); p = c + V((a, b, 0))*sumd/2
            if max((v.co-p).dot(n) for v in bm.verts) < .004: continue
            r = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-4, plane_co=p, plane_no=n, clear_outer=True); e = [g for g in r["geom_cut"] if isinstance(g, bmesh.types.BMEdge) and g.is_valid]; hit = True
            if len(e) > 2: bmesh.ops.holes_fill(bm, edges=e, sides=0)
        if hit: bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=.002); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); bm.transform(M.inverted()); bm.to_mesh(o.data); o.data.update()
        bm.free()
_BV = {}
def on_stone(p, n, mats=("mega",), far=.55):
    """The point on the old stones straight behind p, looking along -n: marks and straps lie on the real surface, however uneven it is."""
    from mathutils.bvhtree import BVHTree
    col = ctx["col"]; key = col.name
    if key not in _BV or _BV[key][0] != sum(1 for o in col.all_objects if o.get("mat") in mats):
        bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); vs, fs = [], []; k = 0
        for o in col.all_objects:
            if o.type != "MESH" or o.get("mat") not in mats: continue
            k += 1; e = o.evaluated_get(dg); me = e.to_mesh(); b = len(vs); M = e.matrix_world; vs += [M @ v.co for v in me.vertices]; fs += [tuple(b+i for i in f.vertices) for f in me.polygons]; e.to_mesh_clear()
        _BV.clear(); _BV[key] = (k, BVHTree.FromPolygons(vs, fs))
    p, n = V(p), V(n).normalized(); h = _BV[key][1].ray_cast(p + n*far*.5, -n, far); return h[0] if h[0] else p
SIDES = dict(left=((-1, 0), 90), right=((1, 0), -90), back=((0, 1), 180), front=((0, -1), 0))

# ── old stone ──
def fit(w, d, h, p, seed=0, m="mega", name="fitted stone", rz=0, chips=1, worn=.035, wear=.034, rough=.012, taper=.985, snap=None, rx=0, ry=0):
    """A giant stone dressed to sit tight against its neighbours: flat faces, crisp edges, a bite out of a corner here and there."""
    return mono(w, d, h, p, rz=rz, rx=rx, ry=ry, seed=seed, taper=taper, rough=rough, worn=worn, chips=chips, m=m, name=name, wear=wear, snap=snap)
def old_tower(sx, sy, courses, seed=0, miss=(), w=TW, z=.24, batter=.05, m="mega", name="tower stone", c=None, k0=0):
    """Base of a corner tower: courses of three or four giant stones that bond at the corners. miss = {(course, stone)} that have fallen."""
    R = random.Random(seed*17 + 3); c = c or (sx*TC, sy*TC); zz = z
    for j, h in enumerate(courses):
        W = w - 2*batter*(zz-z); H = W/2; u, v = R.uniform(.02, .20)*R.choice((-1, 1)), R.uniform(.02, .16)*R.choice((-1, 1)); t = (j + k0) % 4
        if t == 0: S = ((-H, -H, H, v), (-H, v, u, H), (u, v, H, H))                                         # one long stone at the front, two behind
        elif t == 1: S = ((-H, -H, v, H), (v, -H, H, u), (v, u, H, H))                                       # one long stone on the left, two beside it
        elif t == 2: S = ((-H, -H, u, v), (u, -H, H, v), (-H, v, H, H))
        else: S = ((-H, -H, v, u), (-H, u, v, H), (v, -H, H, H))
        for k, (x0, y0, x1, y1) in enumerate(S):
            q = R.uniform(-.5, .5)
            if (j, k) in miss: continue
            fit(x1-x0-.022, y1-y0-.022, h-.014, (c[0]+(x0+x1)/2, c[1]+(y0+y1)/2, zz), seed*40 + j*5 + k, m, name, q, chips=1 if (j+k) % 3 else 2)
        zz += h
    return zz
def old_wall(a, b, z0, courses, t=.92, seed=0, miss=(), step=1.35, m="mega", name="wall stone"):
    """Courses of giant wall stones from a to b, a->b being the middle of the wall."""
    R = random.Random(seed*13 + 1); A, B = V((*a, 0)), V((*b, 0)); L = (B-A).length; rz = math.degrees(math.atan2(B.y-A.y, B.x-A.x)); d = (B-A)/L; zz = z0
    for j, h in enumerate(courses):
        n = max(1, round(L/step) + (1 if j % 2 and L > 1.4*step else 0)); us = [0] + sorted(L*(i + R.uniform(-.16, .16))/n for i in range(1, n)) + [L]
        for i in range(len(us)-1):
            w = us[i+1]-us[i]; q = R.uniform(-.5, .5); hh = h*R.uniform(.985, 1.0)-.012
            if (j, i) in miss: continue
            p = A + d*(us[i]+w/2); fit(w-.022, t*(1-.03*j), hh, (p.x, p.y, zz), seed*50 + j*9 + i, m, name, rz+q)
        zz += h
    return zz

# ── shared shapes ──
def octo(c, prof, m, name, n=8, rz=None, **k):
    """Profile given as (distance to the flat side, z); flats face the four walls."""
    q = 1/math.cos(math.pi/n); lathe([(r*q, z) for r, z in prof], n, (c[0], c[1], 0), m, name=name, smooth=0, rz=180/n if rz is None else rz, **k)
def along(a, b, n, inset=0.0):
    """n points spread along a->b, with the turn that makes local -Y look to the right of a->b."""
    A, B = V((*a, 0)), V((*b, 0)); d = (B-A); L = d.length; d /= L; rz = math.degrees(math.atan2(d.y, d.x)); return [(A + d*(inset + (L-2*inset)*(i+.5)/n), rz) for i in range(n)]
def slab_wall(a, b, z0, z1, t, m, name="wall", off=0.0, batter=0.0, bevel=.02):
    """Straight wall: a->b is its outer face at the foot, thickness runs inwards; batter leans the outer face in (m per m)."""
    A, B = V((*a, 0)), V((*b, 0)); d = (B-A).normalized(); n = V((d.y, -d.x, 0)); k = batter*(z1-z0); A, B = A + n*off, B + n*off
    v = [A, B, B - n*t, A - n*t]; w = [A - n*k, B - n*k, B - n*t, A - n*t]; P = [(*q.to_2d(), z0) for q in v] + [(*q.to_2d(), z1) for q in w]
    return obj(name, P, [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], m, 0, bevel)
def side(s, y0, y1, d):
    """Outer line of a wall: s = left / right / back / front, from y0 to y1 along it, at distance d from the middle. Returned so that outside is on its right."""
    return {"left": ((-d, y1), (-d, y0)), "right": ((d, y0), (d, y1)), "back": ((y1, d), (y0, d)), "front": ((y0, -d), (y1, -d))}[s]
