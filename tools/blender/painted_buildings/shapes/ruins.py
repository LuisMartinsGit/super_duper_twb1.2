"""The four megalithic ruins. st = site | age0 | al | ru | fe. Standing stones never move; fallen ones are cleared or raised again by a culture."""
from mega import *
NAMES = {"A": ("Pillared Hall", "Giant posts and beams"), "B": ("Broken Tower", "One great round keep"),
         "C": ("Great Capstone", "One slab on giant legs"), "D": ("Empty Throne", "A giant's seat")}
wild = lambda st: st in ("site", "age0")

def paving(st, seed, half=4.72, z=.40, miss=(), lift=0):
    """Floor of giant slabs on a buried footing."""
    R = random.Random(seed); skirt(2*half-.30, 2*half-.30, .05, out=.02, deep=1.25, m="mega"); ys = [-half, -2.45, -.1, 2.3, half]
    for j in range(4):
        xs = [-half] + sorted(R.uniform(-half + 9.4*(i+.7)/4, -half + 9.4*(i+1.3)/4) for i in range(3 if j % 2 else 2)) + [half]
        for i in range(len(xs)-1):
            rx, ry = R.uniform(-.7, .7), R.uniform(-.7, .7)              # drawn first, so a missing slab never shifts the others
            if (j, i) in miss and wild(st): continue
            w, d = xs[i+1]-xs[i], ys[j+1]-ys[j]; mono(w-.05, d-.05, z+.25, ((xs[i]+xs[i+1])/2, (ys[j]+ys[j+1])/2, -.25), seed=seed*50 + j*7 + i, taper=.975, rough=.012, worn=.10, chips=2, rx=rx, ry=ry, name="floor slab")

# ── A: Pillared Hall ──
def ruin_A(st):
    group("Old stones: floor"); paving(st, 3, miss=((0, 0),))
    if wild(st): mono(2.1, 1.7, .5, (-3.7, -3.9, -.22), rz=14, rx=-9, ry=7, seed=71, chips=4, name="sunken slab")
    f = .38; group("Old stones: great gate")
    for s in (-1, 1): mono(1.30, 1.50, 4.45, (s*1.86, -3.72, f), seed=11 + s, taper=.88, chips=2, name="gate post", worn=.12)
    mono(5.55, 1.66, 1.20, (.05, -3.72, f+4.40), seed=5, taper=.95, chips=4, worn=.13, name="gate beam", ry=.6); seal((.05, -4.50, f+5.02), .40, 87)
    group("Old stones: posts"); X = 4.12; H = 3.05
    P = [(-X, -1.15, 1, 0), (-X, 1.45, 1, 0), (-X, 4.05, .55, 1), (X, -3.85, .74, 0), (X, -1.15, 1, 0), (X, 1.45, 1, 0), (X, 4.05, 1, 0), (-1.35, 4.05, 1, 0), (1.35, 4.05, 1, 0)]
    for i, (x, y, k, b) in enumerate(P):
        mono(1.06, 1.06, H, (x, y, f), seed=20+i, taper=.90, chips=2, snap=(k, 24, 200 + 60*i) if k < 1 else None, name="post", rz=(i*37 % 7) - 3)
    beam = lambda x, y, L, ax, s, z=f+H-.05, **k: mono(*((L, 1.12, .82) if ax == "x" else (1.12, L, .82)), (x, y, z), seed=s, taper=.95, chips=3, name="beam", **k)
    group("Old stones: beams"); beam(-X, .15, 3.75, "y", 41); beam(X, .15, 3.65, "y", 42); beam(X, 2.78, 0, "y", 0) if False else None; beam(0, 4.05, 3.85, "x", 43)
    if wild(st):
        group("Fallen stones")
        mono(1.06, 1.06, 1.0, (-X, -3.85, .05), seed=33, snap=(.72, 30, 40), chips=3, name="stump", rx=5, ry=-6)
        mono(1.02, 1.02, 3.0, (-3.35, -2.75, .66), rz=62, rx=90, seed=34, taper=.9, chips=3, name="fallen post")
        mono(1.10, 3.1, .80, (X-.62, 2.55, .72), seed=44, rx=-38, chips=3, name="slipped beam") if False else mono(1.10, 3.2, .80, (X-.10, 2.35, .50), seed=44, rx=47, ry=0, chips=3, name="slipped beam")
        mono(2.9, 2.1, .55, (1.15, 1.35, .30), rz=24, ry=-13, rx=6, seed=45, chips=4, name="fallen roof slab"); mono(1.6, 1.3, .5, (-1.35, 1.9, .34), rz=-31, rx=8, seed=46, chips=4, name="roof slab piece")
        rubble((-3.2, -3.6, .1), 9, .75, 3); rubble((-3.2, 3.2, .38), 8, .6, 4); rubble((1.5, 0, .38), 9, 1.3, 5, (.10, .30)); rubble((3.1, 3.0, .38), 5, .5, 6)
    else:
        if st == "ru": return                                          # the Runai lift the fallen stones themselves (states2)
        group("Raised stones"); mono(1.06, 1.06, H, (-X, -3.85, f), seed=33, taper=.90, chips=3, name="post"); beam(X, 2.80, 2.55, "y", 44)
        if st == "al":
            for x, y, L, ax, sd in ((-X, 2.90, 2.75, "y", 51), (-X, -2.72, 2.60, "y", 52), (X, -2.72, 2.60, "y", 53), (-2.95, 4.05, 2.35, "x", 54), (2.95, 4.05, 2.35, "x", 55), (-3.48, -3.85, 1.95, "x", 56), (3.48, -3.85, 1.95, "x", 57)): beam(x, y, L, ax, sd, z=f+H-.05-(.03 if ax == "x" else 0))

# ── B: Broken Tower ──
BRK_DIR = 178
TB = dict(c=(.25, .70), r0=3.35, r1=2.72, H=5.7, t=1.0)
def tower_top(st):
    L = 2*math.pi*TB["r0"]
    def f(u):
        a = math.degrees(u/TB["r0"]) % 360; k = .5 - .5*math.cos(D(a - BRK_DIR)); return 1.95 + 3.65*k**.62 + .22*math.sin(D(a*5 + 40))
    return f, L
def ruin_B(st):
    group("Old stones: floor"); skirt(9.3, 9.3, .05, out=.02, deep=1.25, m="mega"); R = random.Random(9)
    for i in range(20):
        a = i*18 + 5; r = 4.25 + (.30 if 25 < a % 90 < 65 else 0); x, y = TB["c"][0]*.4 + r*math.cos(D(a)), TB["c"][1]*.4 + r*math.sin(D(a))
        if abs(x) < 4.18 and abs(y) < 4.18: mono(1.35, 1.5, .5, (x, y, -.25), rz=a, seed=300+i, chips=2, rough=.015, name="paving", taper=.96, rx=R.uniform(-1.5, 1.5))
    top, L = tower_top(st); c, r0, r1, H, t = (TB[k] for k in ("c", "r0", "r1", "H", "t")); da = 1.02/r0
    dr = lambda u, z: abs(((u/r0 - D(270) + math.pi) % (2*math.pi)) - math.pi)*r0 < (.92 - .09*z) and z < 2.75
    group("Old stones: tower"); masonry(drum(c, r0, r1, H, t), L, H, seed=4, cell=(1.42, 1.02), top=top, t=t, closed=True, hole=dr, rough=.07, bevel=.04)
    yf = c[1] - r0 + .42
    for s in (-1, 1): mono(.62, 1.15, 2.45, (c[0] + s*.98, yf, .0), seed=61+s, ry=-s*2.6, chips=1, name="door post", taper=.96)
    mono(3.1, 1.30, .92, (c[0], yf+.02, 2.38), seed=63, chips=3, name="door lintel"); mono(1.7, .75, 1.05, (c[0], yf+.12, 3.22), seed=64, chips=0, name="relieving stone", taper=.28); seal((c[0], yf-.66, 2.84), .30, 88)
    group("Old stones: bastions"); B = [(-3.68, -3.68, 1.75), (3.68, -3.68, 2.45), (3.68, 3.68, 2.1), (-3.68, 3.68, 2.85)]
    for i, (x, y, h) in enumerate(B):
        r = 1.12; g = (lambda h, i: lambda u: h + .38*math.sin(u*1.3 + i*2))(h, i); masonry(drum((x, y), r, r*.90, 2.9, .52), 2*math.pi*r, 2.9, seed=20+i, cell=(1.25, .80), top=g, t=.52, closed=True, rough=.05)
        mono(1.25, 1.2, h*.80, (x, y, 0), seed=520+i, rz=i*31, taper=.96, rough=.07, worn=.2, name="core")
    group("Old stones: curtain")
    for i, (a, b, h) in enumerate((((-2.6, -4.22), (-1.35, -4.22), 1.15), ((1.85, -4.22), (2.65, -4.22), 1.3), ((4.22, -2.6), (4.22, 2.6), 1.25), ((-4.22, 2.6), (-4.22, -2.6), 1.10), ((2.6, 4.22), (-2.6, 4.22), 1.2))):
        LL = (V(b)-V(a)).length; masonry(straight(a, b, .8, 0, h), LL, 1.75, seed=40+i, cell=(1.35, .66), top=(lambda h: lambda u: h + .30*math.sin(u*1.9))(h), t=.8)
    if wild(st):
        group("Fallen stones")
        mono(1.9, 1.15, 1.0, (-3.15, -.35, .0), rz=78, rx=14, seed=70, chips=4); mono(1.5, 1.1, .95, (-2.95, -1.95, .0), rz=-20, ry=16, seed=71, chips=4); mono(1.4, 1.2, .9, (-.35, .95, .1), rz=12, rx=-12, seed=72, chips=4); mono(1.5, 1.0, .85, (-1.45, .55, .25), rz=70, rx=20, seed=73, chips=4)
        mono(1.3, .9, .8, (-2.1, -3.75, .0), rz=8, ry=-9, seed=74, chips=4); rubble((-3.0, -.9, 0), 18, .95, 8, (.13, .40)); rubble((.1, .7, .1), 8, .8, 9, (.12, .32)); rubble((3.2, 3.1, 0), 5, .5, 10); rubble((2.6, -4.2, 0), 4, .4, 11)

# ── C: Great Capstone ──
CAP = dict(z=3.78, t=1.28)
CAPO = [(-4.0, 1.5), (-3.55, 3.55), (-1.1, 4.25), (1.30, 4.12), (.62, 1.9), (1.05, -.3), (.55, -2.1), (.85, -3.93), (.05, -3.82), (-2.05, -1.15)]   # the half that lost its corner
CAPR = [(1.42, 4.12), (2.2, 4.05), (4.2, 2.6), (4.45, -.3), (3.75, -3.2), (.98, -3.95), (.70, -2.1), (1.20, -.3), (.78, 1.9)]                          # cracked off, still on its legs
CAPF = [(.05, -3.82), (-2.75, -3.45), (-4.3, -1.65), (-4.0, 1.5), (-2.05, -1.15)]                                                                     # the corner that fell
def settle(o, sink=.10, z=0.0):
    """Drop a stone until it sits on z."""
    bpy.context.view_layer.update(); lo = min((o.matrix_world @ v.co).z for v in o.data.vertices); o.matrix_world = Matrix.Translation((0, 0, z-sink-lo)) @ o.matrix_world; return o
def plate(poly, z, t, seed, m="mega", name="capstone", T=None, wear=.075, step=.55):
    """Thick slab over any simple outline: undercut below, worn above."""
    R = random.Random(seed); n = len(poly); a2 = sum(poly[i][0]*poly[(i+1) % n][1] - poly[(i+1) % n][0]*poly[i][1] for i in range(n)); P = poly if a2 > 0 else poly[::-1]
    def ringz(k, zz):
        out = []
        for i in range(n):
            p, a, b = V((*P[i], 0)), V((*P[i-1], 0)), V((*P[(i+1) % n], 0)); u, w = (p-a).normalized(), (b-p).normalized(); nn = V((u.y+w.y, -u.x-w.x, 0)); nn = nn/max(.5, nn.length**2/2)
            out.append(p - nn*k + V((0, 0, zz)))
        return out
    bm = bmesh.new(); rs = [[bm.verts.new(p) for p in ringz(k, z + t*q)] for k, q in ((.20, 0), (.02, .25), (.0, .70), (.13, 1))]
    for r0, r1 in zip(rs, rs[1:]):
        for i in range(n): bm.faces.new((r0[i], r0[(i+1) % n], r1[(i+1) % n], r1[i]))
    bm.faces.new(rs[0][::-1]); bm.faces.new(rs[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    if m == "mega": weather(bm, wear, step, seed*1.3, 7)
    return solid(name, bm, m, T, 0 if m == "mega" else .03)
def plate_old(poly, z, t, seed, m="mega", name="capstone", T=None, inset=.16, rough=.05, dissolve=5, bevel=.05):
    R = random.Random(seed); c = V((sum(p[0] for p in poly)/len(poly), sum(p[1] for p in poly)/len(poly), 0)); pts = []; n = len(poly)
    for i in range(n):
        a, b = V((*poly[i], 0)), V((*poly[(i+1) % n], 0))
        for k in (0, .5):
            p = a.lerp(b, k); d = (p-c); L = d.length; d /= L; g = 0 if k == 0 else R.uniform(.02, .12)
            for zz, q in ((0, .20), (.28, 0), (.72, .02), (1, inset)): pts.append(p - d*(q + g + R.uniform(0, rough)) + V((0, 0, z + t*zz + R.uniform(-1, 1)*rough*.5)))
    for i in range(10): p = c + V((R.uniform(-1.8, 1.8), R.uniform(-1.8, 1.8), 0)); pts += [p + V((0, 0, z + t + R.uniform(.02, .10)))]
    return hull(pts, m, name, T, dissolve=dissolve, bevel=bevel)
LEGS = [(3.05, -2.35, 1.75, 1.30, 12), (3.15, 2.35, 1.35, 1.75, -8), (-2.75, 2.65, 1.70, 1.35, 6), (.2, 3.25, 2.1, .95, 2), (-.25, -2.15, 1.15, 1.35, 24)]
LEG0 = (-2.80, -1.95, 1.45, 1.55, -14)
def ruin_C(st):
    group("Old stones: floor"); skirt(9.3, 9.3, .05, out=.02, deep=1.25, m="mega"); R = random.Random(5)
    for i, (x, y, w, d) in enumerate(((-3.3, -3.6, 2.5, 2.1), (-.7, -3.75, 2.5, 1.8), (2.0, -3.8, 2.7, 1.7), (3.9, -1.0, 1.5, 3.3), (3.9, 2.9, 1.6, 3.2), (.6, -1.2, 4.4, 3.0), (.4, 1.6, 4.6, 2.5), (-3.6, .2, 2.0, 5.0), (-2.9, 3.85, 3.2, 1.7), (.8, 4.0, 3.9, 1.4))):
        mono(w, d, .56, (x, y, -.25), seed=200+i, taper=.97, chips=2, rough=.015, name="floor slab", rx=R.uniform(-1, 1), ry=R.uniform(-1, 1), rz=R.uniform(-3, 3))
    group("Old stones: legs")
    for i, (x, y, w, d, rz) in enumerate(LEGS): mono(w, d, CAP["z"]-.16, (x, y, .24), rz=rz, seed=80+i, taper=.84, chips=2, worn=.14, name="leg")
    group("Old stones: capstone"); plate(CAPO, CAP["z"], CAP["t"], 3); plate(CAPR, CAP["z"]-.05, CAP["t"]-.02, 8, name="capstone, right half"); seal((-1.35, 1.15, CAP["z"]+CAP["t"]-.035), 1.45, 0, rings=4)
    if wild(st):
        x, y, w, d, rz = LEG0; group("Fallen stones"); mono(w, d, 3.2, (x+.45, y+.75, .05), rz=rz, seed=90, taper=.88, snap=(.42, 28, 230), chips=3, name="broken leg")
        c = V((-2.6, -2.2, CAP["z"]+.6)); ax = math.degrees(math.atan2(-3.82-1.5, .05+4.0))
        settle(plate(CAPF, CAP["z"], CAP["t"]*.92, 4, name="fallen corner", T=Matrix.Translation((-2.75, -2.75, 1.2)) @ Matrix.Rotation(D(ax), 4, "Z") @ Matrix.Rotation(D(34), 4, "X") @ Matrix.Rotation(D(-ax), 4, "Z") @ Matrix.Translation(-c)), .12, .25); mono(1.25, 1.2, 1.5, (-4.05, 1.6, .1), rz=30, rx=72, seed=92, chips=3, name="leg piece")
        rubble((-3.0, -2.6, .25), 14, 1.0, 21); rubble((0, 0, .28), 7, 1.4, 22, (.1, .28)); rubble((3.6, 3.7, .2), 4, .5, 23)
    else:
        x, y, w, d, rz = LEG0; group("Raised stones"); mono(w, d, 3.2, (x, y, .24), rz=rz, seed=90, taper=.88, snap=(.42, 14, 230), chips=3, name="leg stump")

# ── D: Empty Throne ──
def volute(x, y, z, r=.74, w=1.95, m="mega", T=None, seed=0):
    """Rolled front end of a giant armrest: a stone drum lying across the arm."""
    n = 14; R = random.Random(seed); pts = [(sx*w/2*(1 if k else .97), r*(1-.05*R.random())*math.cos(2*math.pi*i/n), r*(1-.05*R.random())*math.sin(2*math.pi*i/n)) for sx in (-1, 1) for k in (0,) for i in range(n)]
    hull(pts, m, "arm scroll", T or at((x, y, z)), dissolve=4, wear=.045, step=.5, seed=seed+2)
    M = (T or at((x, y, z)))
    for sx in (-1, 1):
        for q in (.62, .32): groove((0, 0, 0), r*q, .07, T=M @ at((sx*w/2 - (.05 if sx < 0 else -.0) - (0 if sx < 0 else .0), 0, 0), ry=90))
def ruin_D(st):
    group("Old stones: floor"); skirt(9.4, 9.4, .05, out=.02, deep=1.25, m="mega"); R = random.Random(6)
    for i in range(4): mono(2.32, 1.55, .58, (-3.52 + 2.35*i, -4.0, -.22), seed=400+i, taper=.97, chips=2, rough=.015, name="first step", rx=R.uniform(-1, 1))
    for i in range(3): mono(1.88, 1.5, .98, (-1.9 + 1.9*i, -2.62, -.18), seed=410+i, taper=.97, chips=2, rough=.02, name="second step", rx=R.uniform(-1, 1))
    group("Old stones: seat")
    for i, (x, y, w, d) in enumerate(((-1.55, -.55, 2.75, 2.7), (1.45, -.55, 3.1, 2.7), (0, 1.75, 5.9, 1.85))): mono(w, d, 1.62, (x, y, -.2), seed=420+i, taper=.985, chips=2, rough=.02, name="seat slab")
    group("Old stones: back")
    for i, (x, w, h, sn) in enumerate(((-2.18, 2.05, 7.0, (.90, 20, 185)), (0, 2.40, 8.0, None), (2.18, 2.05, 7.0, (.63, 24, 20)))): mono(w, 1.62, h, (x, 3.62, -.2), seed=430+i, taper=.95, chips=1 if i == 1 else 3, snap=sn, worn=.10, name="back slab")
    seal((0, 2.86, 6.55), .72, 89, rings=3)
    for s in (-1, 1): mono(1.0, 1.5, 4.3 if s < 0 else 3.3, (s*3.66, 3.72, -.2), seed=440+s, taper=.86, chips=2, name="buttress")
    group("Old stones: arms")
    for i, (y, d, h) in enumerate(((1.80, 2.35, 2.92), (-.55, 2.35, 2.86))):
        mono(1.72, d, h, (3.78, y, -.2), seed=450+i, taper=.96, chips=1, name="arm block"); mono(1.72, d, h, (-3.78, y, -.2), seed=460+i, taper=.96, chips=1 + i, name="arm block")
    mono(1.72, 1.7, 2.1, (3.78, -2.5, -.2), seed=452, taper=.97, chips=1, name="arm block"); volute(3.78, -2.62, 2.42, seed=3)
    if wild(st):
        group("Fallen stones"); mono(1.72, 1.7, 1.5, (-3.78, -2.5, -.2), seed=470, snap=(.8, 18, 200), chips=3, name="arm stump"); volute(0, 0, 0, seed=4, T=at((-3.75, -4.05, .78), rz=24, ry=17), w=1.55)
        mono(2.0, 1.45, 2.5, (1.95, .10, 1.72), rz=30, rx=82, ry=0, seed=472, taper=.9, chips=4, name="fallen back piece"); mono(1.3, 1.2, 1.0, (-1.35, 1.05, 1.42), rz=20, rx=10, seed=473, chips=4)
        rubble((-2.9, -3.3, .3), 10, .7, 31); rubble((1.4, .6, 1.42), 8, .9, 32, (.1, .3), keep=lambda x, y: abs(x) < 2.7 and -1.7 < y < 2.5); rubble((2.4, 2.4, 1.42), 5, .4, 33, (.1, .26), keep=lambda x, y: abs(x) < 2.7 and y < 2.6)
    else:
        group("Raised stones"); mono(1.72, 1.7, 2.1, (-3.78, -2.5, -.2), seed=470, taper=.97, chips=2, name="arm block"); volute(-3.78, -2.62, 2.42, seed=4)
RUIN = dict(A=ruin_A, B=ruin_B, C=ruin_C, D=ruin_D)
