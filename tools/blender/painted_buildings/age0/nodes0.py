"""The three resource patches, 4 x 4 m each: a wild field with berries and gourds, an iron crag, a veilstone outcrop. A hut or a mine is built around exactly these pieces; they stay when it burns down."""
from kit0 import *
from reg0 import building
def nbase(hx, hy, deep, seed, m="crag", core="mudm", stones=True):
    """Under the ground: a bank of natural rock round an earth core, for slopes."""
    group("Underground base"); box(2*hx-.55, 2*hy-.55, deep-.10, (0, 0, -deep), core, 0, "base core"); R = random.Random(seed*3 + 19); n = 2; h = (deep-.05)/n
    for j in range(n):
        for i, ((dx, dy), a, b) in enumerate((((0, -1), hx, hy), ((1, 0), hy, hx), ((0, 1), hx, hy), ((-1, 0), hy, hx))):
            tv, ov = V((-dy, dx, 0)), V((dx, dy, 0)); k = max(2, round(2*a/1.25)); us = [-a+.02] + [-a + 2*a*(q + R.uniform(-.16, .16))/k for q in range(1, k)] + [a-.02]
            for q in range(k):
                w = us[q+1]-us[q]; z0 = -.05 - h*(j+1); P = []
                for zz in (0, h*.5, h):
                    for u in (0, .5, 1):
                        for d in (.03 + R.uniform(0, .05), .52): P.append(tv*(us[q] + w*u*.97 + .015*w) + ov*(b - d - (.03 if zz in (0, h) or u in (0, 1) else 0)*R.uniform(.3, 1.2)) + V((0, 0, z0 + zz*(1 if zz < h else R.uniform(.93, 1.0)))))
                hull(P, m, "base rock", dissolve=9, bevel=0, wear=0)
def ground(hx, hy, seed, m, h=.07, pebbles=8, green=0, pm="crag", **k): yard(hx, hy, seed, h, m, pebbles=0, green=green, **k); group("Patch: ground"); R = random.Random(seed*7 + 13); [boulder(R.uniform(.04, .10), (R.uniform(-hx+.2, hx-.2), R.uniform(-hy+.2, hy-.2), h*.35), seed*61+i, pm) for i in range(pebbles)]
# ── wild field ──
def stand(P, h=1.0, dens=62, seed=0, m="grainm", keep=lambda x, y: True, green=.10):
    """Grain that grows: tufts of a few stalks, each a narrow leaf with three ragged ears, no two leaning the same way. P = outline of the stand."""
    R = random.Random(seed*13 + 3); xs, ys = [p[0] for p in P], [p[1] for p in P]; ins = lambda x, y: sum(((P[i][1] > y) != (P[i-1][1] > y)) and (x < (P[i-1][0]-P[i][0])*(y-P[i][1])/(P[i-1][1]-P[i][1]+1e-9) + P[i][0]) for i in range(len(P))) % 2 == 1; area = abs(sum(P[i-1][0]*P[i][1] - P[i][0]*P[i-1][1] for i in range(len(P)))/2); n = int(area*dens); pts = []; tries = 0
    while len(pts) < n and tries < n*60:
        tries += 1; x, y = R.uniform(min(xs), max(xs)), R.uniform(min(ys), max(ys))
        if ins(x, y) and keep(x, y) and all((x-a)**2 + (y-b)**2 > (.62/dens**.5)**2 for a, b in pts): pts.append((x, y))
    out = {}
    for x, y in pts:
        key = (round(x/.75), round(y/.75)); v, uv, f = out.setdefault(key, ([], [], [])); a0 = R.uniform(0, 180); hh = h*(.86 + .20*nz(x*1.1, y*1.1, seed)*2)*R.uniform(.90, 1.08)
        for a in (a0, a0 + R.uniform(65, 115)):
            s = V((C(a), Sn(a), 0)); l = V((R.uniform(-.13, .13), R.uniform(-.13, .13), 0)); w0, w1 = R.uniform(.035, .050), R.uniform(.085, .115); b = V((x, y, -.02)); t = V((x, y, 0)) + l; u = R.random(); k = len(v); z = [hh*R.uniform(.88, 1.10) for _ in range(3)]
            v += [b - s*w0, b + s*w0, t*1.0 + s*w1 + V((0, 0, hh*.70)), t + s*w1*R.uniform(1.1, 1.6) + l*.35 + V((0, 0, z[0])), t + s*w1*.42 + V((0, 0, hh*.76)), t + s*R.uniform(-.02, .02) + l*.35 + V((0, 0, z[1])), t - s*w1*.42 + V((0, 0, hh*.76)), t - s*w1*R.uniform(1.1, 1.6) + l*.35 + V((0, 0, z[2])), t - s*w1 + V((0, 0, hh*.70))]
            uv += [(u, .98), (u+.09, .98), (u+.17, .34), (u+.19, .03), (u+.13, .27), (u+.09, .02), (u+.05, .27), (u-.01, .03), (u+.01, .34)]; f += [(k, k+1, k+2, k+4, k+6, k+8), (k+2, k+3, k+4), (k+4, k+5, k+6), (k+6, k+7, k+8)]
    cl = lambda p: V((max(-1.965, min(1.965, p.x)), max(-1.965, min(1.965, p.y)), p.z))
    for v, uv, f in out.values(): v = [cl(V(p)) for p in v]; uvobj("standing grain", v, f, uv, m, None, 0)
def bush(p, r=.42, h=.62, seed=0, n=74, fruit=16, fm="berry"):
    """Round shrub of folded leaves with berries in it."""
    R = random.Random(seed*7 + 2); p = V(p); L = {"leaf0": ([], []), "leaf1": ([], [])}; lathe([(r*.62, .02), (r*.80, h*.40), (r*.52, h*.76), (0, h*.86)], 8, tuple(p), "leaf1", name="bush heart", smooth=0)
    for i in range(n):
        a, e = R.uniform(0, 360), math.degrees(math.asin(R.uniform(-.05, 1))); d = V((C(a)*C(e), Sn(a)*C(e), Sn(e))); c = p + V((d.x*r*.86, d.y*r*.86, h*.10 + d.z*h*.80)); leaf(*L["leaf0" if R.random() < .62 else "leaf1"], c, d + V((R.uniform(-.5, .5), R.uniform(-.5, .5), R.uniform(-.1, .5))), V((R.uniform(-1, 1), R.uniform(-1, 1), R.uniform(-.8, .2))), R.uniform(.11, .185))
    for m_, (v, f) in L.items(): obj("bush leaves", v, f, m_, 0)
    for i in range(fruit): a, e = R.uniform(0, 360), R.uniform(8, 80); q = R.uniform(.92, 1.06); ball(tuple(p + V((C(a)*C(e)*r*q, Sn(a)*C(e)*r*q, h*.10 + Sn(e)*h*.84*q))), R.uniform(.030, .045), fm, i, "berry")
def gourd(p, r=.17, seed=0, rz=0):
    """Ribbed gourd with a stalk."""
    n = 14; v = []; prof = ((.30, -.02), (.82, .10), (1.0, .42), (.86, .74), (.46, .90), (.12, .84)); R = random.Random(seed); T = at(p, rz=rz, rx=R.uniform(-9, 9), ry=R.uniform(-9, 9))
    for k, z in prof: v += [T @ V((r*k*(1 if i % 2 else .90)*C(360*i/n), r*k*(1 if i % 2 else .90)*Sn(360*i/n), r*1.45*z)) for i in range(n)]
    obj("gourd", v, [(j*n+i, j*n+(i+1) % n, (j+1)*n+(i+1) % n, (j+1)*n+i) for j in range(5) for i in range(n)] + [tuple(5*n+i for i in range(n))], "gourdm", 40); tube([T @ V((0, 0, r*1.15)), T @ V((.02, 0, r*1.42)), T @ V((.06, .02, r*1.52))], [.026, .018, .016], "vinem", 5, "gourd stalk")
def vine(P, seed=0, n=9, s=(.12, .20)):
    R = random.Random(seed*3 + 1); q = [spline([V((*p, .045)) for p in P], i/14) + V((0, 0, .03*(i % 2))) for i in range(15)]; tube(q, .012, "vinem", 4, "vine", cap=False, smooth=0); v, f = [], []
    for i in range(n): c = q[R.randrange(15)] + V((R.uniform(-.13, .13), R.uniform(-.13, .13), R.uniform(.05, .16))); leaf(v, f, c, (R.uniform(-.4, .4), R.uniform(-.4, .4), 1), (R.uniform(-1, 1), R.uniform(-1, 1), 0), R.uniform(*s), .14)
    obj("vine leaves", v, f, "leaf0", 0)
FIELD = (((-1.80, -.98), (-1.16, -.62), (-1.10, .30), (-1.30, 1.10), (-.86, 1.40), (-.30, 1.60), (-.34, 1.80), (-1.80, 1.80)), ((-.34, 1.80), (-.22, 1.58), (.60, 1.60), (1.38, 1.46), (1.50, .90), (1.46, .22), (1.80, .02), (1.80, 1.80)))
def supply_spot():
    """Wild grain in a horseshoe, two berry bushes, gourds on their vines; the middle is low, so a granary can stand in it."""
    nbase(2, 2, 1.75, 21, "crag", "mudm"); ground(2, 2, 21, "soilm", .08, pebbles=5, green=16, amp=.16, sq=3.6); group("Patch: grain"); [stand(P, h, 66, 5+i) for i, (P, h) in enumerate(zip(FIELD, (1.10, 1.04)))]; [stand(P, .86, 13, 9+i) for i, P in enumerate((((-1.20, -.95), (-.72, -.60), (-.66, .30), (-.80, 1.10), (-1.20, 1.10), (-1.05, .30)), ((-.80, 1.25), (.60, 1.35), (1.20, 1.20), (1.25, .40), (1.50, .40), (1.45, 1.60), (-.60, 1.62))))]
    group("Patch: berries"); bush((-1.42, -1.44, 0), .44, .66, 3); bush((1.50, -1.30, 0), .42, .60, 6); bush((1.62, -.58, 0), .28, .42, 9, 40, 8)
    group("Patch: gourds"); vine(((.92, -1.70), (.62, -1.25), (.30, -1.02), (.36, -.62)), 3, 10); vine(((.62, -1.25), (.98, -.98), (1.06, -.62)), 5, 7); [gourd((x, y, .02), r, i, 40*i) for i, (x, y, r) in enumerate(((.64, -.96, .20), (.98, -1.24, .165), (.36, -1.32, .15), (.86, -.60, .13)))]
    group("Patch: grass"); R = random.Random(5); [tuft((R.uniform(-1.0, 1.4), R.uniform(-1.8, 1.3), .02), R.randrange(7, 12), R.uniform(.12, .24), .11, 300+i, "gdry" if R.random() < .5 else "ggrn") for i in range(26)]; group("Patch: stones"); boulder(.17, (-.62, -1.74, -.02), 31, "crag"); boulder(.12, (-.40, -1.66, -.02), 32, "crag"); boulder(.14, (1.74, -1.76, -.02), 33, "crag")
# ── iron crag ──
def spire(p, r, h, lean=(0, 0), seed=0, m="orem", sq=(1.0, .72), rz=0, top=.42, cut=38, name="iron crag", chips=3):
    """Upthrust slab of rock with sharp edges: few sides, a sheared top, corners broken off."""
    R = random.Random(seed*17 + 5); n = 5; T = at(p, rz=rz); P = []; L = lambda z: V((lean[0]*z, lean[1]*z, 0)); ph = R.uniform(0, 72)
    for z, k in ((-.12, 1.04), (.50, .96), (1.0, top*1.35)):
        for i in range(n): a = ph + 360*(i + R.uniform(-.24, .24))/n; q = r*k*R.uniform(.88, 1.10); P.append(T @ (V((q*sq[0]*C(a), q*sq[1]*Sn(a), h*z)) + L(z)))
    cuts = []; M = T.to_3x3(); a = R.uniform(150, 260); d = V((Sn(cut)*C(a), Sn(cut)*Sn(a), C(cut))); cuts.append((T @ (V((0, 0, h*R.uniform(.80, .90))) + L(.85)), M @ d))
    for _ in range(chips): a = R.uniform(0, 360); d = V((C(a), Sn(a), R.uniform(.25, 1.1))).normalized(); z = R.uniform(.45, .85); cuts.append((T @ (V((C(a)*r*sq[0]*R.uniform(.50, .72), Sn(a)*r*sq[1]*R.uniform(.50, .72), h*z)) + L(z)), M @ d))
    return hull(P, m, name, None, cuts, dissolve=4, bevel=0, wear=0)
IRON = ("orem", "oredm")
def nuggets(p, n, k=5, s=(.05, .10), spread=.16, seed=0, far=1.2):
    """Knots of bare metal that stand out of the rock around a point on it."""
    R = random.Random(seed*5 + 3); n = V(n).normalized(); sd = side_of(n) if abs(n.z) < .95 else V((1, 0, 0)); up = n.cross(sd)
    for i in range(k):
        o = V(p) + sd*R.gauss(0, spread) + up*R.gauss(0, spread); q = face(o, n, far, mats=IRON)
        if not q: continue
        r = R.uniform(*s); T = frame(q[0], side_of(q[1]) if abs(q[1].z) < .95 else (1, 0, 0), q[1]); hull([T @ V((r*C(a)*R.uniform(.8, 1.1), r*Sn(a)*R.uniform(.7, 1.1), z*r)) for z in (-.5, .12, .52) for a in range(0, 360, 72)], "ironm", "bare iron", None, (), dissolve=16, bevel=0, wear=0)
def vein(p, n, d, L, seed=0, w=.045, m="ironm", mats=IRON, step=.11, wild=.35):
    """A seam of metal that runs over the rock."""
    R = random.Random(seed*11 + 7); o, n, d = V(p), V(n).normalized(), V(d).normalized(); s = n.cross(d).normalized(); q = []; dr = 0; l = 0
    while l < L: h = face(o, n, 1.0, mats=mats); q.append(h[0] + h[1]*.004 if h else None); dr = dr*.6 + R.uniform(-wild, wild); o = o + (d + s*dr).normalized()*step; l += step
    for i, (a, b) in enumerate(zip(q, q[1:])):
        if a is None or b is None or (b-a).length > step*2.2: continue
        bar(a, b + (b-a)*.12, w*math.sin(math.pi*(i+.7)/(len(q)+.4))**.6*R.uniform(.6, 1.2) + .008, .022, m, "iron vein", n)
# one big outcrop thrown up at the back left, all its slabs leaning the same way; a lower one at the right; broken pieces at the front
CRAGS = ((-1.24, 1.30, .60, 2.25, (-.32, .20), 1, "orem", (1.0, .62), 28, .50), (-.72, 1.48, .50, 1.72, (-.26, .16), 2, "oredm", (1.0, .60), 20, .50), (-1.55, .72, .46, 1.46, (-.24, .10), 3, "orem", (.9, .62), 42, .55), (-1.02, .84, .40, 1.05, (-.22, .12), 4, "oredm", (1.0, .55), 34, .55), (-.26, 1.64, .34, .98, (-.18, .06), 5, "orem", (1.0, .6), 12, .5), (-1.66, .16, .26, .70, (-.12, .06), 6, "oredm", (.8, .7), 60, .6),
    (1.42, 1.38, .50, 1.18, (-.20, .16), 7, "orem", (1.0, .62), 30, .55), (1.62, .78, .34, .84, (-.14, .10), 8, "oredm", (.9, .62), 44, .55), (.94, 1.64, .28, .62, (-.10, .05), 9, "oredm", (1.0, .6), 16, .55),
    (1.48, -1.48, .42, .66, (-.10, .08), 10, "orem", (1.0, .66), 24, .65), (1.72, -.98, .22, .40, (-.05, .04), 11, "oredm", (1.0, .7), 60, .6), (-1.62, -1.60, .28, .44, (-.08, .05), 12, "oredm", (1.0, .7), 30, .65))
def iron_deposit():
    """Rusty slabs of ore thrown up out of the ground, knots and seams of bare metal in them; in front of them the rock only just breaks the surface: that is where the shaft goes down."""
    nbase(2, 2, 1.75, 22, "oredm", "mudm"); ground(2, 2, 22, "rustm", .07, pebbles=46, green=5, pm="oredm", amp=.20, sq=3.4); group("Patch: crags")
    for x, y, r, h, ln, sd, m, sq, rz, tp in CRAGS: spire((x, y, 0), r, h, ln, sd, m, sq, rz, tp, 30)
    group("Patch: low rock"); R = random.Random(4); [boulder(R.uniform(.15, .27), (.16 + q*C(a), -.14 + q*Sn(a), -.11), 400+i, "orem" if i % 3 else "oredm", .72) for i, (a, q) in enumerate([(a + R.uniform(-12, 12), R.uniform(.08, .56)) for a in range(0, 720, 48)])]; [heap((x, y, 0), r, h, n, 7+i, m, sz) for i, (x, y, r, h, n, m, sz) in enumerate(((1.06, -1.46, .22, .15, 5, "orem", (.07, .13)), (-1.22, -1.52, .20, .12, 4, "oredm", (.06, .12)), (-.72, .60, .26, .18, 7, "orem", (.08, .15)), (1.32, .34, .24, .16, 6, "oredm", (.07, .14)), (1.62, -.52, .16, .10, 4, "orem", (.06, .11))))]
    group("Patch: bare iron"); S_, W_, U = V((0, -1, 0)), V((-1, 0, 0)), V((0, 0, 1)); F_ = (S_*.9 + W_*.45).normalized(); [nuggets(p, n, k, s, sp, i, 1.6) for i, (p, n, k, s, sp) in enumerate((((-1.42, .92, 1.40), S_, 3, (.09, .16), .15), ((-.86, 1.10, 1.05), S_, 3, (.08, .13), .12), ((-1.95, .72, .92), W_, 3, (.08, .14), .12), ((1.30, 1.05, .70), S_, 3, (.08, .13), .12), ((1.42, -1.80, .36), S_, 2, (.07, .11), .10), ((.06, -.14, .5), U, 3, (.07, .13), .20), ((-1.80, 1.36, 1.24), W_, 2, (.08, .13), .12)))]
    [vein(p, n, d, L, i, w) for i, (p, n, d, L, w) in enumerate((((-1.62, .80, 1.96), S_, (.42, 0, -1), 1.7, .075), ((-1.12, .98, 1.62), S_, (.50, 0, -1), 1.1, .060), ((-1.98, 1.02, 1.36), W_, (0, .5, -1), 1.1, .062), ((1.12, 1.0, 1.02), S_, (.55, 0, -1), .85, .056), ((1.24, -1.9, .52), S_, (.9, 0, -1), .55, .046)))]
# ── veilstone ──
VC = (.22, .26)
CRYS = ((.02, .16, (-.10, .02, 1), 3.15, .37), (.48, -.02, (.40, -.12, 1), 2.12, .27), (-.44, -.04, (-.42, -.22, 1), 1.95, .26), (.06, -.36, (.10, -.52, 1), 1.44, .22), (.36, .54, (.30, .30, 1), 1.75, .23), (-.34, .52, (-.38, .30, 1), 1.62, .21), (.62, -.42, (.75, -.55, 1), .98, .16), (-.64, -.40, (-.85, -.60, 1), .92, .15), (-.18, -.64, (-.25, -.95, 1), .80, .14), (.82, .20, (1.0, .2, 1), .82, .13))
OUT = ((-1.62, -.30, (-.40, -.10, 1), .88, .140), (-1.46, -.58, (.10, -.50, 1), .52, .095), (-1.76, -.62, (-.55, -.45, 1), .36, .070), (1.60, -.30, (.45, -.20, 1), .62, .105), (1.72, -.06, (.30, .30, 1), .40, .075), (-1.10, 1.60, (-.30, .20, 1), 1.02, .150), (-.80, 1.74, (.35, .15, 1), .60, .100), (-1.40, 1.44, (-.70, -.10, 1), .48, .080), (1.38, 1.50, (.30, .25, 1), .74, .120), (.42, -1.52, (.10, -.45, 1), .56, .100), (.64, -1.62, (.55, -.25, 1), .36, .070))
def veil_outcrop():
    """A crystal has broken through the rock; around it smaller ones come up, and light runs in the cracks of the ground."""
    nbase(2, 2, 1.75, 23, "crag", "mudm"); ground(2, 2, 23, "ashsoil", .07, pebbles=10, green=0, amp=.22, sq=3.0); cx, cy = VC; group("Patch: rock"); R = random.Random(8)
    for i, (a, q) in enumerate([(a + R.uniform(-9, 9), R.uniform(.52, .82)) for a in range(0, 360, 34)]): spire((cx + q*C(a), cy + q*Sn(a), -.05), R.uniform(.26, .38), R.uniform(.34, .72), (.16*C(a), .16*Sn(a)), 60+i, "crag", (1, .8), a, .55, 30, "outcrop rock")
    [boulder(R.uniform(.11, .19), (cx + q*C(a), cy + q*Sn(a), -.02), 240+i, "crag", .82) for i, (a, q) in enumerate([(a + R.uniform(-9, 9), R.uniform(.98, 1.24)) for a in range(12, 360, 40)])]; [boulder(R.uniform(.12, .20), (max(-1.74, min(1.74, x + .17*C(b))), max(-1.74, min(1.74, y + .17*Sn(b))), -.04), 280+i*3+b, "crag", .8) for i, (x, y, d, L, r) in enumerate(OUT[::2]) for b in (40, 200)]
    group("Patch: veilstone"); [crystal0((cx+x, cy+y, .02), d, L, r, 3+i) for i, (x, y, d, L, r) in enumerate(CRYS)]; [crystal0((x, y, -.04), d, L, r, 40+i, n=5) for i, (x, y, d, L, r) in enumerate(OUT)]
    group("Patch: glowing cracks"); R = random.Random(12)
    for i, a in enumerate((205, 252, 298, 338, 160, 60, 20, 118)):
        q = V((cx + .95*C(a), cy + .95*Sn(a), .0)); dr = a; w = .036
        for j in range(5 if i % 2 else 7):
            d = V((C(dr), Sn(dr), 0)); e = q + d*R.uniform(.12, .22)
            if max(abs(e.x), abs(e.y)) > 1.86: break
            z = lambda p: (lambda h: h[0].z if h else .06)(drop(p.x, p.y, 3.0, mats=("ashsoil",))) + .006; A, B = V((q.x, q.y, z(q))), V((e.x, e.y, z(e))); bar(A, B + (B-A)*.1, w, .012, "veilh", "glowing crack"); q = e; dr += R.uniform(-34, 34); w *= .80
    lamp((cx-.35, cy-1.05, 1.05), "veil", 46); lamp((cx+.1, cy+.9, 2.0), "veil", 26)
@building("supplyspot", "Supply spot", 2, 2, 1.75, "4 x 4 m")
def _a(): supply_spot()
@building("irondeposit", "Iron deposit", 2, 2, 1.75, "4 x 4 m")
def _b(): iron_deposit()
@building("veiloutcrop", "Veilstone outcrop", 2, 2, 1.75, "4 x 4 m")
def _c(): veil_outcrop()
