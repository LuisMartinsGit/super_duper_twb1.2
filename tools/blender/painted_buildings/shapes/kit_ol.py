"""What time has done to the old stones, and what people in need make of them: moss, ivy, roots, cracks, earth; then logs, stakes, straw, hides, rope and patched cloth.
Colours follow the game's own Age 0 buildings: golden thatch, plain brown wood, mud, tan canvas. Metres, z up, front faces -Y."""
from mathutils.bvhtree import BVHTree
from kit_fe import *
from kit_ru import seam, sack5
GREY.update(megat=.20, megaw=.22, mossm=.12, crack=.02, ivy1=.12, ivy2=.08, gdry=.34, ggrn=.18, treeb=.17, mudm=.14, water=.05, alog=.13, apole=.22, apale=.36, aplank=.18, aplankd=.10, thatchm=.40, thatchd=.20, acanvas=.42, ahide=.20, furm=.10, arope=.28, pcl0=.30, pban0=.30, pcl0d=.16, pcl0p=.30, clayd=.14)
OLDM = ("mega", "megaw", "megat")
# ── what lies under a point ──
_TOP = {}
def bvh(mats=OLDM, extra=()):
    """All old stones as one surface to feel for."""
    col = ctx["col"]; obs = [o for o in col.all_objects if o.type == "MESH" and (o.get("mat") in mats or o.name.split(".")[0] in extra)]; key = (col.name, mats, extra)
    if key not in _TOP or _TOP[key][0] != len(obs):
        bpy.context.view_layer.update(); vs, fs = [], []
        for o in obs: b = len(vs); M = o.matrix_world; vs += [M @ v.co for v in o.data.vertices]; fs += [tuple(b+i for i in f.vertices) for f in o.data.polygons]
        _TOP[key] = (len(obs), BVHTree.FromPolygons(vs, fs))
    return _TOP[key][1]
def drop(x, y, z=12.0, **k):
    """First old surface straight below: (point, normal) or None."""
    h = bvh(**k).ray_cast(V((x, y, z)), V((0, 0, -1)), 20); return (h[0], h[1]) if h[0] else None
def face(p, n, far=.8, **k):
    """The old surface behind p, looking along -n; None when there is nothing."""
    p, n = V(p), V(n).normalized(); h = bvh(**k).ray_cast(p + n*far*.5, -n, far); return (h[0], h[1]) if h[0] else None

# ── stone details ──
def tenon(p, r=.20, h=.15): lathe([(r*1.04, -.04), (r, h*.55), (r*.80, h*.90), (r*.45, h), (0, h)], 11, p, "mega", name="tenon", smooth=30)
def boss(p, n, w=.20, h=.15, t=.075, seed=0):
    """Lifting boss: the knob the builders left on a stone to hoist it by."""
    q = face(p, n)
    if not q: return
    R = random.Random(seed); T = frame(q[0], side_of(n), n); k = R.uniform(.9, 1.1); lathe([(w*.54*k, -.06), (w*.52*k, t*.30), (w*.40*k, t*.86), (w*.18*k, t), (0, t)], 9, m="mega", T=T @ Matrix.Diagonal((1, h/w, 1, 1)), name="lifting boss", smooth=50)
def dovetail(p, rz, L=.40, w=.20):
    """Socket of a stone clamp across a joint, seen from above: the shape is a bow tie."""
    d = drop(p[0], p[1])
    if d and abs(d[0].z - p[2]) < .30: obj("clamp socket", [(x*L/2, y*w/2, 0) for x, y in ((-1, -1), (-.10, -.34), (.10, -.34), (1, -1), (1, 1), (.10, .34), (-.10, .34), (-1, 1))], [tuple(range(8))], "crack", 0, T=at(tuple(d[0] + V((0, 0, .010))), rz=rz))
def crack(p, n, L, seed=0, w=.030, down=(0, 0, -1), wild=.42, forks=2): seam(p, n, L, seed, w*.72, down, wild*1.55, forks+1, "crack")
def sector(prof, a0, a1, m, name, T, n=None, z0=0.0):
    """Part of a turned shape between two angles, closed at both ends. prof = (radius, height) from the outside in."""
    n = n or max(2, round(abs(a1-a0)/12)); k = len(prof); P = [(prof[0][0], z0)] + list(prof) + [(prof[-1][0], z0)]; k = len(P); v = [(r*C(a0 + (a1-a0)*i/n), r*Sn(a0 + (a1-a0)*i/n), z) for i in range(n+1) for r, z in P]; f = [(i*k+j, (i+1)*k+j, (i+1)*k+j+1, i*k+j+1) for i in range(n) for j in range(k-1)] + [tuple(range(k)), tuple(n*k+j for j in reversed(range(k)))]; return obj(name, v, f, m, 0, T=T)
RINGS = ((1.24, .085), (.88, .080), (.54, .075))                              # the builders' mark: three rings round a cup
def ringstone(c, z, R=1.55, seed=3, cup="water"):
    """The mark again, as big as a room: a round stone in the middle of the court, cut with three rings and a cup, broken in three."""
    Rr = random.Random(seed); h = .23; prof = [(R, h*.62), (R-.05, h)]
    for r, w in RINGS: prof += [(r+w, h), (r+w*.55, h-.055), (r-w*.55, h-.055), (r-w, h)]
    prof += [(.335, h), (.30, h-.02)]; M_ = at((c[0], c[1], z))
    for i, (a0, a1, tl, dr, dz) in enumerate(((-28, 74, 2.4, 20, .035), (77, 196, 1.0, 130, .0), (199, 329, 3.0, 262, -.03))):
        T = M_ @ Matrix.Translation((.014*C((a0+a1)/2), .014*Sn((a0+a1)/2), dz)) @ Matrix.Rotation(D(tl), 4, V((-Sn(dr), C(dr), 0))); sector(prof, a0, a1, "mega", "ring stone", T, 10)
        for r, w in RINGS: sector([(r+w*.50, h-.049), (r-w*.50, h-.049)], a0+.6, a1-.6, "crack", "carved ring", T, 10, h-.056)
    lathe([(.325, 0), (.325, h+.015), (.27, h+.025), (.235, h-.015), (.12, h-.115), (0, h-.135)], 18, (c[0], c[1], z), "mega", name="cup stone", smooth=30)
    if cup == "water": lathe([(.20, h-.050), (0, h-.050)], 18, (c[0], c[1], z), "water", name="rain water", smooth=0)
    elif cup == "coal": lathe([(.23, h-.030), (.16, h+.03), (0, h+.055)], 12, (c[0], c[1], z), "coalm", name="hearth coals", smooth=0)

# ── what grew and what blew in ──
def tuft(p, n=9, h=.26, r=.09, seed=0, m="gdry"):
    """A tuft of grass: bent blades, all from one spot."""
    R = random.Random(seed*7 + 1); v, f = [], []; p = V(p)
    for i in range(n):
        a = R.uniform(0, 6.283); b = p + V((math.cos(a), math.sin(a), 0))*r*R.random()**.6; ln = R.uniform(.10, .62); d = V((math.cos(a + R.uniform(-.5, .5)), math.sin(a + R.uniform(-.5, .5)), 0)); s = V((-d.y, d.x, 0)); hh = h*R.uniform(.55, 1.18); w = R.uniform(.012, .022); q = b + d*ln*hh*.36 + V((0, 0, hh*.62)); t = b + d*ln*hh + V((0, 0, hh*(1-.18*ln))); k = len(v); v += [b - s*w, b + s*w, q + s*w*.72, q - s*w*.72, t]; f += [(k, k+1, k+2, k+3), (k+3, k+2, k+4)]
    return obj("grass", v, f, m, 0)
def grass(n, seed, lo, hi, keep=lambda x, y, z: True, lim=4.86, h=(.16, .34), box_=None, dry=.68):
    """Tufts wherever a random point falls on level old stone between two heights."""
    R = random.Random(seed); k = 0; B = box_ or (-lim, lim, -lim, lim)
    for i in range(n):
        x, y = R.uniform(B[0], B[1]), R.uniform(B[2], B[3]); d = drop(x, y)
        if d and lo < d[0].z < hi and d[1].z > .80 and keep(x, y, d[0].z): tuft(d[0] - V((0, 0, .015)), R.randrange(6, 12), R.uniform(*h), .10, seed*131 + i, "gdry" if R.random() < dry else "ggrn"); k += 1
    return k
def soil(c, r, h=.10, seed=0, z=None, n=13, m="mudm", sx=1.0, rz=0, stones=5, green=4):
    """Earth that wind and rain have left: a low lumpy drift with small stones and grass in it, its rim just under the surface it lies on."""
    R = random.Random(seed*5 + 2); ph = [R.uniform(.62, 1.20) for _ in range(n)]; z = c[2] if len(c) > 2 else z; v, f = [], []; at_ = lambda q, a, i: sum_(r*q*ph[i % n]*sx*C(a), r*q*ph[i % n]*Sn(a), rz)
    for j, (q, u) in enumerate(((1.0, None), (.84, .30), (.60, .66), (.32, .92))):
        for i in range(n): x, y = at_(q, 360*(i + .5*(j % 2))/n, i); v.append((c[0]+x, c[1]+y, z + (-.03 if u is None else h*u*R.uniform(.45, 1.45))))
    v.append((c[0], c[1], z + h*R.uniform(.8, 1.1))); f = [t for j in range(3) for i in range(n) for t in ((j*n+i, j*n+(i+1) % n, (j+1)*n+i), (j*n+(i+1) % n, (j+1)*n+(i+1) % n, (j+1)*n+i))] + [(3*n+i, 3*n+(i+1) % n, 4*n) for i in range(n)]; o = obj("earth", v, f, m, 35)
    for i in range(stones): a, q = R.uniform(0, 360), R.uniform(.2, .95); x, y = at_(q, a, int(a/360*n)); boulder(R.uniform(.05, .13), (c[0]+x, c[1]+y, z + h*(1-q)*.8 - .03), seed*50+i)
    for i in range(green): a, q = R.uniform(0, 360), R.uniform(.1, .8); x, y = at_(q, a, int(a/360*n)); tuft((c[0]+x, c[1]+y, z + h*(1-q*q)*.8 - .02), R.randrange(7, 13), R.uniform(.16, .34), .11, seed*77+i, "gdry" if R.random() < .6 else "ggrn")
    return o
sum_ = lambda x, y, rz: (x*C(rz) - y*Sn(rz), x*Sn(rz) + y*C(rz))
def leaf(v, f, c, n, d, s, fold=.22):
    """One ivy leaf: a kite folded along its middle."""
    n, d = V(n).normalized(), V(d); d = (d - n*d.dot(n)).normalized(); e = n.cross(d); k = len(v); v += [c - d*s*.30, c + e*s*.46 + d*s*.10 - n*s*fold*.4, c + d*s*.72, c - e*s*.46 + d*s*.10 - n*s*fold*.4, c + d*s*.10 + n*s*fold*.4]; f += [(k, k+1, k+4), (k+1, k+2, k+4), (k+2, k+3, k+4), (k+3, k, k+4)]
def ivy(p, n, H, W, seed=0, stems=5, size=(.085, .150), step=.13, leafy=2.4, up=(0, 0, 1)):
    """Ivy that climbs a wall from p: stems feel their way over the real stones, leaves sit on both sides of them, thicker towards the foot."""
    R = random.Random(seed*17 + 5); n = V(n).normalized(); up = V(up); s = up.cross(n).normalized(); L = {"ivy1": ([], []), "ivy2": ([], [])}; todo = [(V(p) + s*W*(i/(stems-1)-.5)*.55 if stems > 1 else V(p), R.uniform(-.35, .35) + (i/(max(1, stems-1))-.5)*.9, H*R.uniform(.55, 1.05), 0) for i in range(stems)]
    while todo:
        o, dr, h, g = todo.pop(); P = []; l = 0
        while l < h:
            q = face(o, n, 1.1)
            if not q or q[1].dot(n) < .15 and q[1].z < .6: break
            pt = q[0] + n*.012; P.append(pt); m_ = "ivy1" if R.random() < .62 else "ivy2"; k = leafy*(1.25 - .75*l/max(h, .1))*(1 if g == 0 else .8)
            for _ in range(int(k) + (R.random() < k % 1)): a = R.uniform(0, 6.283); r = R.uniform(.02, .15); off = s*math.cos(a)*r + up*math.sin(a)*r; w = face(pt + off, n, .5); b = (w[0] if w else pt + off) + n*R.uniform(.02, .055); leaf(*L[m_], b, n + s*R.uniform(-.5, .5) + up*R.uniform(-.2, .7), -up + s*R.uniform(-1.0, 1.0), R.uniform(*size))
            dr = dr*.86 + R.uniform(-.30, .30); d = (up + s*dr).normalized(); o = o + d*step; l += step
            if g < 2 and R.random() < .12: todo.append((o, dr + R.choice((-1, 1))*R.uniform(.6, 1.1), (h-l)*R.uniform(.4, .8), g+1))
        if len(P) > 2: tube(P, [.017*(1 - .7*i/len(P)) for i in range(len(P))], "treeb", 3, "ivy stem", cap=False, smooth=0)
    for m_, (v, f) in L.items():
        if f: obj("ivy leaves", v, f, m_, 0)
def ivy_fall(a, b, n, Lg, seed=0, pitch=.10, size=(.080, .140), top=.40):
    """Ivy that hangs over an edge from a to b, longer in the middle; it also covers a strip of the top."""
    R = random.Random(seed*23 + 7); a, b, n = V(a), V(b), V(n).normalized(); d = b-a; W = d.length; d /= W; L = {"ivy1": ([], []), "ivy2": ([], [])}; k = max(2, round(W/pitch))
    for i in range(k):
        t = (i+.5)/k; q = Lg*(.35 + .75*math.sin(math.pi*min(1, max(0, t + .08*math.sin(9*t))))**.8)*R.uniform(.45, 1.12); p = a + d*W*t + n*R.uniform(.0, .03); l = -top*R.uniform(.3, 1.0); P = []
        while l < q:
            if l < 0: w = drop(*(p - n*(-l))[:2], z=p.z + .5); c = (w[0] if w and abs(w[0].z-p.z) < .35 else p - n*(-l)) + V((0, 0, .03)); nn = V((0, 0, 1)) + n*.4; dd = n
            else: c = p - V((0, 0, l)) + n*(.035 + .05*math.sin(l*5 + i)); nn = n + V((0, 0, .45)); dd = V((0, 0, -1)); P.append(c.copy())
            m_ = "ivy1" if R.random() < .60 else "ivy2"; leaf(*L[m_], c + d*R.uniform(-.06, .06) + nn*R.uniform(0, .03), nn + d*R.uniform(-.5, .5), dd + d*R.uniform(-.8, .8), R.uniform(*size)*(1 - .35*max(0, l)/max(q, .1))); l += R.uniform(.055, .095)
        if len(P) > 2: tube(P[::2], .009, "treeb", 3, "ivy stem", cap=False, smooth=0)
    for m_, (v, f) in L.items():
        if f: obj("ivy leaves", v, f, m_, 0)
def barked(P, W, m, n, name, flat=1.0, nrm=None, seed=0, rough=.0):
    """Tube with the bark laid along it and round it. flat < 1 presses it against what it lies on (nrm = outward direction at each point)."""
    P = [V(p) for p in P]; R = random.Random(seed); v, uv, f = [], [], []; N = None; l = 0.0; o = R.uniform(0, 3); turns = max(1, round(6.28*W[0]/.62))
    for i, p in enumerate(P):
        t = (P[min(i+1, len(P)-1)] - P[max(i-1, 0)]).normalized(); N = V(nrm[i]) if nrm else (N or (V((0, 0, 1)) if abs(t.z) < .9 else V((0, 1, 0)))); N = (N - t*N.dot(t)).normalized(); B = t.cross(N); l += (p - P[i-1]).length if i else 0; j = [1 + R.uniform(-rough, rough) for _ in range(n)]
        for k in range(n+1): a = 6.28319*k/n; w = W[i]*j[k % n]; v.append(p + B*math.cos(a)*w + N*math.sin(a)*w*flat); uv.append((l/1.15 + o, k/n*turns*(.35 + .65*W[i]/W[0]) if False else k/n*turns))
    c = n+1; f = [(i*c+k, i*c+k+1, (i+1)*c+k+1, (i+1)*c+k) for i in range(len(P)-1) for k in range(n)]; return uvobj(name, v, f, uv, m, None, 45)
def limb(P, r0, r1, m="treeb", n=6, seg=7, name="branch", seed=0, knot=.10): R = random.Random(seed); q = [spline(P, i/seg) for i in range(seg+1)]; return barked(q, [(r0 + (r1-r0)*(i/seg)**.85)*(1 + R.uniform(-knot, knot)) for i in range(seg+1)], m, n, name, seed=seed, rough=.08 if n > 5 else 0)
def oldtree(p, h=3.3, lean=(-.35, .10), seed=4, r=.32, m="treeb"):
    """A dead tree that has outlived the walls: thick twisted trunk, heavy crooked limbs, broken ends, bare twigs."""
    R = random.Random(seed*3 + 1); p = V(p); T = [p - V((0, 0, .25)), p + V((.12, -.05, h*.20)), p + V((lean[0]*.45 - .10, lean[1]*.5 + .08, h*.42)), p + V((lean[0], lean[1], h*.64))]; limb(T, r*1.25, r*.66, m, 10, 10, "tree trunk", seed, .10)
    def grow(o, d, L, w, lv, sd):
        """One crooked limb: it bends upwards, forks two or three times and ends in twigs."""
        d = d.normalized(); s = side_of(d) if abs(d.z) < .95 else V((1, 0, 0)); q = [o, o + d*L*.36 + s*L*R.uniform(-.10, .10) - V((0, 0, L*.03)), o + d*L*.70 + s*L*R.uniform(-.14, .14) + V((0, 0, L*.10)), o + d*L + V((0, 0, L*R.uniform(.18, .38)))]; e = max(.010, w*(.34 if lv < 2 else .30)); limb(q, w, e, m, (7, 5, 3)[lv], (7, 5, 3)[lv], ("limb", "branch", "twig")[lv], sd, .08)
        if lv == 2: return
        for j, u in enumerate(((.45, .72, .98), (.55, .95))[lv]):
            b = spline(q, u); t = (spline(q, min(1, u+.05)) - spline(q, u-.05)).normalized(); a = R.uniform(28, 62)*(1 if j % 2 else -1); n = (side_of(t)*math.cos(a*.03 + j*2.1) + V((0, 0, 1))*R.uniform(.25, .9)).normalized(); dd = (t*math.cos(D(a)) + n*math.sin(D(abs(a)))*(1 if j % 2 else -1 if n.z < .3 else 1)).normalized(); dd = (dd + V((0, 0, .18))).normalized(); grow(b, dd, L*R.uniform(.44, .62)*(1.0 if lv == 0 else .8), max(.012, w*(1-.62*u)*.72), lv+1, sd*7 + j)
    for i, (t, a, up, L, k) in enumerate(((.60, 215, .42, 1.35, .56), (.74, 28, .52, 1.55, .54), (.88, 125, .75, 1.30, .50), (1.0, 300, .85, 1.45, .56), (1.0, 170, 1.5, 1.35, .50))): a += R.uniform(-12, 12); grow(spline(T, t), V((C(a), Sn(a), up)), L*h/3.3, r*k, 0, seed*9 + i)
def root(P, r0, r1=.03, seed=0, m="treeb", n=6, seg=18, fork=.62):
    """A root laid along a line of points, pressed flat onto the stones it crosses; near its end it forks. P = (point, outward direction) pairs."""
    R = random.Random(seed); q = []; ph = R.uniform(0, 6)
    for i in range(seg+1):
        t = i/seg*(len(P)-1); j = min(len(P)-2, int(t)); u = t-j; u2 = u*u*(3-2*u); p = V(P[j][0]).lerp(V(P[j+1][0]), u); d = V(P[j][1]).normalized().lerp(V(P[j+1][1]).normalized(), u2).normalized(); sd = d.cross(V(P[j+1][0])-V(P[j][0])).normalized(); w = face(p + sd*.07*math.sin(i*1.1 + ph), d, 1.5); r = r0 + (r1-r0)*(i/seg)**.75; q.append(((w[0] if w else p) + d*r*.18, r, d))
    barked([a for a, _, _ in q], [r for _, r, _ in q], m, n, "root", .74, [d for _, _, d in q], seed, .10)
    for g in (-1, 1):
        k = int(seg*(fork + .10*g)); a, r, d = q[k]; t = (q[min(seg, k+2)][0]-q[k-1][0]).normalized(); s = d.cross(t).normalized()*g; o, dr, L = a, t*.8 + s*.75, []
        for i in range(8):
            w = face(o, d, .8)
            if not w: break
            L.append((w[0] + d*r*.10, r*.62*(1 - i/8.5), d)); dr = (dr + t*.22 + s*R.uniform(-.25, .12)).normalized(); o = o + dr*.115
        if len(L) > 3: barked([a for a, _, _ in L], [r for _, r, _ in L], m, 5, "root", .74, [d for _, _, d in L], seed+g)
def overgrow(green=.5, seed=2, keep=lambda o: True, drip=1.0):
    """The last pass over the ruin. Faces that look up get the mossy picture, upright ones the weathered one; from the rim of the greener stones moss hangs over the edge."""
    bpy.context.view_layer.update(); R = random.Random(seed)
    for o in [o for o in ctx["col"].all_objects if o.type == "MESH" and o.get("mat") == "mega" and o.name.split(".")[0] not in ("base stone",)]:
        if not keep(o): continue
        g = o.users_collection[0]; bm = bmesh.new(); bm.from_mesh(o.data); M = o.matrix_world.copy(); bm.transform(M); bm.normal_update(); up = {f for f in bm.faces if f.normal.z > .60}; c = M.translation; k = noise.noise(V((c.x*.55 + seed, c.y*.55, c.z*.45)))*.9 + .5 + (.10 if c.y > 1 or c.x < -2 else 0); wet = k > 1-green and o.name.split(".")[0] not in ("lifting boss", "tenon", "rubble")
        if wet and drip:
            v, f = [], []
            for e in bm.edges:
                if len(e.link_faces) != 2 or (e.link_faces[0] in up) == (e.link_faces[1] in up): continue
                a, b = (e.link_faces[0], e.link_faces[1]) if e.link_faces[0] in up else (e.link_faces[1], e.link_faces[0])
                if not -.35 < b.normal.z < .52: continue
                p, q = e.verts[0].co, e.verts[1].co; L = (q-p).length; d = (q-p)/max(L, 1e-6); n1, n2 = b.normal, a.normal; dn = V((0, 0, -1)); dn = (dn - n1*dn.dot(n1)).normalized(); inn = n2.cross(d).normalized(); inn = inn if inn.dot(a.calc_center_median()-p) > 0 else -inn
                for i in range(max(1, round(L/.15*drip))):
                    u = p + d*L*R.uniform(.05, .95); z_ = noise.noise(u*2.3 + V((seed, 0, 0)))
                    if z_ < .02: continue
                    w = R.uniform(.05, .13); l = .04 + (.10 + .55*z_)*R.random()**1.4; s = R.uniform(-.25, .25); j = len(v); o1, o2 = n1*.009, n2*.009; tip = u + dn*l + o1
                    if max(abs(tip.x), abs(tip.y), abs(u.x)+.02, abs(u.y)+.02) > 4.955: continue
                    v += [u - d*w + o1, u + d*w + o1, u + d*w*(.72+s) + dn*l*.50 + o1, u + d*w*s*1.2 + dn*l + o1, u - d*w*(.72-s) + dn*l*.55 + o1]; f.append((j, j+1, j+2, j+3, j+4)); j = len(v); l2 = R.uniform(.05, .16); v += [u - d*w + o2 + o1*.6, u + d*w + o2 + o1*.6, u + d*w*.8 + inn*l2*.6 + o2, u + inn*l2 + o2, u - d*w*.8 + inn*l2*.55 + o2]; f.append((j, j+1, j+2, j+3, j+4))
            if f: old, ctx["T"] = ctx["T"], Matrix(); x = obj("moss", v, f, "mossm", 0); ctx["T"] = old; [cc.objects.unlink(x) for cc in list(x.users_collection)]; g.objects.link(x)
        if up and len(up) < len(bm.faces):
            b2 = bm.copy(); b2.faces.ensure_lookup_table(); b2.normal_update(); bmesh.ops.delete(b2, geom=[f for f in b2.faces if f.normal.z <= .60], context="FACES"); me = bpy.data.meshes.new(o.name); I = M.inverted(); b2.transform(I); b2.to_mesh(me); b2.free(); me.materials.append(mat("megat")); t = bpy.data.objects.new(o.name.split(".")[0], me); g.objects.link(t); t.matrix_world = M; t["mat"] = "megat"; bmesh.ops.delete(bm, geom=list(up), context="FACES"); bm.transform(I); bm.to_mesh(o.data)
        elif up: o["mat"] = "megat"; bm.free(); continue
        bm.free(); o["mat"] = "megaw"

# ── what people in need build ──
log = lambda a, b, r=.09, r1=None, n=7, m="alog", name="log", cap=True: pole(a, b, r, r1 if r1 is not None else r*.86, n, m, name, cap)
def logend(p, d, r, m="apale"): T = frame(p, side_of(d), d); lathe([(r, 0), (0, .004)], 8, m=m, T=T, name="log end", smooth=0)
def lash(p, d, r, h=.11, n=7, turns=3):
    """Rope wound round a pole."""
    k = h/turns; prof = []
    for i in range(turns): prof += [(r+.004, k*i), (r+.026, k*(i+.5))]
    lathe(prof + [(r+.004, h)], n, m="arope", T=frame(V(p) - V(d).normalized()*h/2, side_of(d), d), name="lashing", smooth=0)
def rope0(a, b, sag=0.0, r=.013, seg=6): a, b = V(a), V(b); return tube([a.lerp(b, i/seg) - V((0, 0, sag*4*(i/seg)*(1-i/seg))) for i in range(seg+1)] if sag else [a, b], r, "arope", 4, "rope", cap=False, smooth=0)
def pales(a, b, z, n, h=(.8, 1.15), r=(.060, .085), lean=7, seed=0, skip=(), rail=.45, m="alog", zf=None):
    """Sharpened logs side by side, no two alike, tied to a rail. Outside is on the right of a->b."""
    stake_row_(a, b, z, n, h, r, lean, seed, skip, m, zf); A, B = V((*a, z)), V((*b, z)); d = (B-A).normalized(); o = V((d.y, -d.x, 0)); k = math.tan(D(lean))
    for q in ((rail,) if isinstance(rail, (int, float)) else rail or ()): zz = h[0]*q; p = lambda t: A.lerp(B, t) + V((0, 0, zz)) + o*(k*zz - r[1] - .035); log(p(0) - d*.08, p(1) + d*.08, .038, n=5, name="rail"); [lash(p(t), d, .040, .10) for t in ((.5,) if (B-A).length < .8 else (.12, .5, .88))]
def stake_row_(a, b, z, n, h, r, lean, seed, skip, m, zf=None):
    R = random.Random(seed*13 + 5); A, B = V((*a, z)), V((*b, z)); d = (B-A); L = d.length; d /= L; o = V((d.y, -d.x, 0)); k = math.tan(D(lean))
    for i in range(n):
        hh, rr, ln, jt, tw = R.uniform(*h), R.uniform(*r), k*R.uniform(.6, 1.4), R.uniform(-.02, .02), R.uniform(-.05, .05)
        if i in skip: continue
        p = A + d*(L*(i+.5)/n + jt)
        if zf: p.z = zf(p.x, p.y, p.z)
        stake(p, o*ln + V((0, 0, 1)) + d*tw, hh + (z-p.z), rr, seed*97 + i, m, "apale", 6, 2.6)
def boards(a, b, z, h=(.80, 1.12), w=(.15, .24), seed=0, t=.035, m="aplank", lean=0, tip=.6, rails=(.22, .72), gap=.012):
    """Breastwork of split planks nailed to two rails; heads cut every which way. Outside on the right of a->b."""
    R = random.Random(seed*7 + 9); A, B = V((*a, z)), V((*b, z)); d = (B-A); L = d.length; d /= L; o = V((d.y, -d.x, 0)); k = math.tan(D(lean)); x = 0.0; rz = math.degrees(math.atan2(d.y, d.x))
    while x < L - .05:
        ww = min(R.uniform(*w), L-x); hh = R.uniform(*h); s1, s2 = (R.uniform(0, .10), R.uniform(0, .10)) if R.random() > tip else (R.uniform(.10, .18), R.uniform(.10, .18)); mid = R.uniform(.3, .7); dz = R.uniform(-.06, .03); P = [(gap/2, dz), (ww-gap/2, dz), (ww-gap/2, hh-s2), (ww*mid, hh), (gap/2, hh-s1)]; T = Matrix.Translation(A + d*x + o*R.uniform(0, .018)) @ Matrix.Rotation(D(rz), 4, "Z") @ Matrix.Rotation(D(lean), 4, "X") @ Matrix.Rotation(D(R.uniform(-1.6, 1.6)), 4, "Y"); q = len(P); grain(obj("plank", [(u, y, v) for y in (-t/2, t/2) for u, v in P], [tuple(range(q)), tuple(reversed(range(q, 2*q)))] + [(i, (i+1) % q, q+(i+1) % q, q+i) for i in range(q)], m if R.random() < .78 else "aplankd", 0, T=T), (0, 0, 1)); x += ww
    for r_ in rails: zz = h[0]*r_; log(A + V((0, 0, zz)) - o*(.055 - k*zz) - d*.05, B + V((0, 0, zz)) - o*(.055 - k*zz) + d*.05, .034, n=5, name="rail")
def deck0(c, w, d, z, rz=0, seed=0, t=.045, over=.06, joists=True, m="aplank"):
    """Floor of split planks on two logs."""
    R = random.Random(seed*3 + 4); T = at((c[0], c[1], z), rz=rz); y = -d/2
    while y < d/2 - .04: h = min(R.uniform(.15, .25), d/2-y); e = R.uniform(-over, over); grain(obj("deck plank", [(sx*(w/2) + e, y + (h-.012)*sy, zz + R.uniform(-.004, .004)) for zz in (0, t) for sx, sy in ((-1, 0), (1, 0), (1, 1), (-1, 1))], [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], m if R.random() < .75 else "aplankd", 0, T=T), T.to_3x3() @ V((1, 0, 0))); y += h
    if joists: [log(T @ V((x, -d/2-.14, -.075)), T @ V((x, d/2+.14, -.075)), .070, n=6, name="joist") for x in (-w*.34, w*.34)]
def ladder0(a, b, w=.36, side=None, r=.030, pitch=.27):
    """Two poles and rungs, each tied on."""
    a, b = V(a), V(b); d = (b-a).normalized(); s = V(side).normalized() if side else side_of(d); [log(a + s*g*w/2 - d*.05, b + s*g*w*.44 + d*R_(.05, .25, g), r, n=5, name="ladder pole") for g in (-1, 1)]; n = max(2, round((b-a).length/pitch)); [log(a.lerp(b, (i+.6)/n) - s*(w/2+.06), a.lerp(b, (i+.6)/n) + s*(w/2+.06), r*.72, n=5, name="rung") for i in range(n)]
R_ = lambda lo, hi, g: random.Random(int(g*7+31)).uniform(lo, hi)
def straw(S_, W, nu, nc, t=.10, seed=0, closed=False, over=.30, wild=.045, lump=.030, m="thatchm", name="thatch", rep=1.1, stalks=26, drop_=.10, eave=.14):
    """Thatch on any roof shape S_(u, v) -> (point, normal): v = 0 at the eave, 1 at the ridge. Courses lie on each other, each with a thick ragged edge; loose stalks stick out."""
    R = random.Random(seed*11 + 3); cn = nu if closed else nu+1
    for j in range(nc):
        v, uv, f = [], [], []; vb, vt = (j - (over if j else eave))/nc, (j+1.06)/nc; off = R.uniform(0, 1); jag = [R.uniform(-wild, wild) + (.5*wild if i % 2 else -.5*wild) for i in range(cn)]; lp = [R.uniform(-lump, lump) for _ in range(cn)]
        for q, (k, th, vv) in enumerate(((0.0, .012, 0.0), (.46, .62*t, .46), (1.0, t, .945), (.985, -.012, 1.0))):
            for i in range(cn):
                u = i/nu; a = vt + (vb-vt)*k + (jag[i]/max(W[1], .1) if q > 1 else 0); p, n = S_(u, a); v.append(p + n*(th + (lp[i] if 0 < q < 3 else 0)) - V((0, 0, drop_*(j == 0)*(q > 1)*.5))); uv.append((u*W[0]/rep + off, vv))
        cuts = [0]
        while cuts[-1] < nu: cuts.append(min(nu, cuts[-1] + R.randrange(5, 12)))
        if len(cuts) > 2 and cuts[-1]-cuts[-2] < 4: cuts.pop(-2)
        for c0, c1 in zip(cuts, cuts[1:]):                                     # every stretch is an object of its own, so it can have its own age
            v2, uv2, f2 = [], [], []
            for q in range(4):
                for i in range(c0, c1+1): k = q*cn + i % cn; v2.append(v[k]); uv2.append((i/nu*W[0]/rep + off, uv[k][1]))
            w_ = c1-c0+1; f2 = [(q*w_+i, q*w_+i+1, (q+1)*w_+i+1, (q+1)*w_+i) for q in range(3) for i in range(w_-1)]; uvobj(name, v2, f2, uv2, m if R.random() < .80 else "thatchd", None, 38)
        V_, F_ = [], []
        for i in range(max(0, round(stalks*W[0]/(4 if j else 2.2)))): u = R.random(); p, n = S_(u, vb + R.uniform(0, .02)); q, _ = S_(u + R.uniform(-.02, .02), vb - R.uniform(.05, .16)/max(W[1], .1)); q = q + V((0, 0, -R.uniform(0, .05))); s = side_of(q-p)*R.uniform(.006, .011); k = len(V_); p = p + n*t*R.uniform(.2, 1.0); q = q + n*t*R.uniform(.0, 1.1); V_ += [p-s, p+s, q]; F_.append((k, k+1, k+2))
        if F_: obj("loose straw", V_, F_, "gdry", 0)
def flat_roof(E0, E1, R0, R1, sag=.10, bow=.05, seed=0, bump=.035):
    """Shape for straw(): one roof side between the eave E0-E1 and the ridge R0-R1. The ridge sags like an old horse's back, the slope hangs a little."""
    E0, E1, R0, R1 = V(E0), V(E1), V(R0), V(R1)
    def P(u, v): p = E0.lerp(E1, u).lerp(R0.lerp(R1, u), v); s = math.sin(math.pi*min(1, max(0, u))); return p - V((0, 0, sag*s*(.35 + .65*max(0, v)) + bow*math.sin(math.pi*min(1, max(0, v))))) + V((0, 0, bump*noise.noise(V((u*4.1 + seed, v*3.3, seed*1.7)))))
    def S_(u, v): e = .012; p = P(u, v); n = (P(u+e, v)-P(u-e, v)).cross(P(u, v+e)-P(u, v-e)).normalized(); return p, (n if n.z > 0 else -n)
    return S_
def cone_roof(c, r0, z0, r1, z1, sag=.06, tilt=(0, 0), wob=.05, seed=0):
    """Shape for straw(): a cone or hipped cap that sits a little askew."""
    def P(u, v): a = 360*u; r = r0 + (r1-r0)*v; r *= 1 + wob*noise.noise(V((C(a)*1.3 + seed, Sn(a)*1.3, v))); return V((c[0] + r*C(a) + tilt[0]*v, c[1] + r*Sn(a) + tilt[1]*v, z0 + (z1-z0)*v - sag*math.sin(math.pi*min(1, max(0, v)))))
    def S_(u, v): e = .012; p = P(u, v); n = (P(u+e, v)-P(u-e, v)).cross(P(u, v+e)-P(u, v-e)).normalized(); o = V((p.x-c[0], p.y-c[1], .2)); return p, (n if n.dot(o) > 0 else -n)
    return S_
def roll0(P, r, seed=0, m="thatchm", wraps=.55, name="straw roll", seg=12):
    """Bundle of straw laid along a line and tied round every half metre."""
    R = random.Random(seed*3 + 8); q = [spline(P, i/seg) if len(P) > 2 else V(P[0]).lerp(V(P[1]), i/seg) for i in range(seg+1)]; L = sum((b-a).length for a, b in zip(q, q[1:])); n = 8; v, uv = [], []; l = 0.0
    for i, p in enumerate(q):
        d = (q[min(i+1, seg)] - q[max(i-1, 0)]).normalized(); s = side_of(d); w = d.cross(s); rr = r*R.uniform(.90, 1.10); l += (p - q[i-1]).length if i else 0
        for k in range(n+1): a = 6.2832*k/n; v.append(p + s*math.cos(a)*rr + w*math.sin(a)*rr); uv.append((k/n*max(.5, r*6.28/1.1) + seed*.31, .26 + .60*abs((l/.46) % 2 - 1)))
    f = [(i*(n+1)+k, i*(n+1)+k+1, (i+1)*(n+1)+k+1, (i+1)*(n+1)+k) for i in range(seg) for k in range(n)]; uvobj(name, v, f, uv, m, None, 50); [uvobj(name + ' end', [v[i*(n+1)+k] for k in range(n)] + [q[i]], [(k, (k+1) % n, n) for k in range(n)], [(k/n*.6, .985) for k in range(n)] + [(.3, .955)], m, None, 0) for i in (0, seg)]; [lathe([(r*1.02, -.03), (r*1.10, 0), (r*1.02, .03)], 9, m="arope", T=frame(q[i], side_of(q[min(i+1, seg)]-q[max(i-1, 0)]), q[min(i+1, seg)]-q[max(i-1, 0)]), name="straw tie", smooth=0) for i in range(1, seg, max(1, round(wraps/(L/seg))))]
HIDE = ((-.46, -.50), (-.20, -.40), (0, -.44), (.20, -.40), (.47, -.48), (.36, -.22), (.38, .06), (.50, .34), (.24, .30), (.12, .44), (0, .50), (-.12, .44), (-.25, .30), (-.49, .36), (-.37, .06), (-.35, -.22))
def patch0(S_, u, v, w, h, W, seed=0, t=.13, m="ahide", pegs=True, turn=0):
    """A hide, or a square of cloth, pegged over a leak in a roof. u, v = its middle; w, h in metres."""
    R = random.Random(seed*7 + 6); sq = m.startswith("p") or m == "acanvas"; O = [(x, y) for x, y in ((-.5, -.5), (-.17, -.47), (.17, -.48), (.5, -.5), (.47, -.17), (.48, .17), (.5, .5), (.17, .47), (-.17, .48), (-.5, .5), (-.47, .17), (-.48, -.17))] if sq else HIDE; O = [(x*R.uniform(.96, 1.04), y*R.uniform(.96, 1.04)) for x, y in O]; n = len(O); V_, uv = [], []; ct, st = C(turn), Sn(turn)
    for q, dz in ((1.0, .012), (.62, .030), (.28, .036)):
        for x, y in O: a, b = (x*ct - y*st)*q, (x*st + y*ct)*q; p, nr = S_(u + a*w/W[0], v - b*h/W[1]); V_.append(p + nr*(t + dz + R.uniform(-.006, .010))); uv.append((x*q*w + .5 + seed*.37, y*q*h + .5 + seed*.21))
    p, nr = S_(u, v); V_.append(p + nr*(t+.036)); uv.append((.5 + seed*.37, .5 + seed*.21)); f = [(j*n+i, j*n+(i+1) % n, (j+1)*n+(i+1) % n, (j+1)*n+i) for j in range(2) for i in range(n)] + [(2*n+i, 2*n+(i+1) % n, 3*n) for i in range(n)]; uvobj("roof patch", V_, f, uv, m, None, 60, .02)
    if pegs: [log(V_[k].lerp(V_[-1], .10) - nr*.04, V_[k].lerp(V_[-1], .10) + nr*.075, .013, n=4, m="apole", name="peg") for k in ((0, 3, 6, 9) if sq else (0, 4, 7, 10, 13))]
def board_roof(E0, E1, R0, R1, seed=0, w=(.17, .27), over=(.02, .20), t=.030):
    """Rough roof of split boards laid ridge to eave, every second one on top of its neighbours. Returns a shape for patch0()."""
    E0, E1, R0, R1 = V(E0), V(E1), V(R0), V(R1); d = (E1-E0); L = d.length; d /= L; U = (R0-E0); H = U.length; U /= H; n = d.cross(U).normalized(); n = n if n.z > 0 else -n; R = random.Random(seed*13 + 2); x = 0.0; k = 0
    while x < L-.03:
        ww = min(R.uniform(*w), L-x); up = k % 2; a, b = -R.uniform(*over), H + R.uniform(0, .10); e = .045 if up else 0; T = frame(E0 + d*(x + ww/2) + n*(.036*up), d, n) @ Matrix.Rotation(D(R.uniform(-1.4, 1.4)), 4, "Z"); sg = 1 if (T.to_3x3() @ V((0, 1, 0))).dot(U) > 0 else -1; P = [(-ww/2-e, a*sg), (ww/2+e, (a + R.uniform(-.05, .05))*sg), (ww/2+e, b*sg), (-ww/2-e, b*sg)]
        grain(obj("roof board", [(px, py, z) for z in (0, t) for px, py in P], [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], "aplank" if R.random() < .62 else "aplankd", 0, T=T), U); x += ww; k += 1
    return lambda u, v: (E0.lerp(E1, u) + U*H*v, n)
def awn0(A, B, C_, D_, sag=.30, m="pcl0", seed=0, nu=10, nv=8, rep_=1.9, bite=.10, thick=.014, name="patched cloth", o=(0, 0)):
    """Cloth held by its four corners: it hangs in the middle and its edges curve in."""
    A, B, C_, D_ = V(A), V(B), V(C_), V(D_); R = random.Random(seed*5 + 3); W, H = ((B-A).length + (C_-D_).length)/2, ((D_-A).length + (C_-B).length)/2; ph = R.uniform(0, 6); v, uv = [], []; ax, ay = (B-A).normalized(), (D_-A).normalized()
    for j in range(nv+1):
        for i in range(nu+1): a, b = i/nu, j/nv; s, t = math.sin(math.pi*a), math.sin(math.pi*b); p = A.lerp(B, a).lerp(D_.lerp(C_, a), b); p = p + ay*bite*s*(1-2*b)*(1 if b < .5 else 1)*abs(1-2*b)**2 + ax*bite*t*(1-2*a)*abs(1-2*a)**2 - V((0, 0, sag*(s*t)**.75)) + V((0, 0, .030*math.sin(9*a + ph)*t + .022*math.sin(7*b + 2*ph)*s)); v.append(p); uv.append((a*W/rep_ + o[0], b*H/rep_ + o[1]))
    return uvobj(name, v, [(j*(nu+1)+i, j*(nu+1)+i+1, (j+1)*(nu+1)+i+1, (j+1)*(nu+1)+i) for j in range(nv) for i in range(nu)], uv, m, None, 70, thick)
def mark(o, side, w, h, seed=0, bar_=True, m="pban0", wave=.045): return wcloth(o, side, (0, 0, -1), w, h, seed, m, "hand-painted banner", False, wave) if not bar_ else (wcloth(o, side, (0, 0, -1), w, h, seed, m, "hand-painted banner", False, wave), log(V(o) - V(side).normalized()*(w/2+.10) + V((0, 0, .02)), V(o) + V(side).normalized()*(w/2+.10) + V((0, 0, .02)), .024, n=5, name="banner pole"))[0]
def cheval(p, rz, L=1.7, seed=0, h=.92):
    """Spiked barrier: a log on crossed stakes."""
    R = random.Random(seed+40); T = at(p, rz=rz); log(T @ V((-L/2, 0, h*.52)), T @ V((L/2, 0, h*.52)), .070, n=7, name="barrier log"); n = max(2, round(L/.34))
    for i in range(n): x = -L/2 + L*(i+.5)/n; g = 1 if i % 2 else -1; a, b = T @ V((x, g*.36, -.02)), T @ V((x + R.uniform(-.05, .05), -g*.36, h*R.uniform(.95, 1.1))); stake(a, b-a, (b-a).length, .034, seed*20 + i, "alog", "apale", 5, 3.0)
def firewood(p, rz=0, n=(4, 3, 2), L=.62, r=.062, seed=0):
    R = random.Random(seed*3 + 77); T = at(p, rz=rz)
    for j, k in enumerate(n):
        for i in range(k): y = (i-(k-1)/2)*r*2.06; z = r + j*r*1.78; e = R.uniform(-.05, .05); a, b = T @ V((-L/2 + e, y, z)), T @ V((L/2 + e, y, z)); rr = r*R.uniform(.86, 1.05); log(a, b, rr, rr, 7, cap=False, name="firewood"); logend(b, b-a, rr); logend(a, a-b, rr)
def frame0(p, rz, w=.95, h=1.15, tilt=14, seed=0, m="ahide"):
    """A hide stretched in a frame of poles to dry."""
    T = at(p, rz=rz, rx=-tilt); q = lambda x, z, y=0: T @ V((x, y, z)); [log(q(g*w/2, -.04), q(g*w/2*.96, h+.16), .030, n=5, name="frame pole") for g in (-1, 1)]; [log(q(-w/2-.12, z), q(w/2+.12, z), .026, n=5, name="frame pole") for z in (.16, h)]; [log(q(g*w*.44, h*.9), q(g*w*.44, 0) + (T.to_3x3() @ V((0, 1, 0)))*.52 - V((0, 0, .02)), .022, n=4, name="frame prop") for g in (-1, 1)]; R = random.Random(seed+9); P = [(-.40, .22), (-.18, .26), (0, .22), (.18, .27), (.40, .22), (.34, .42), (.37, .62), (.43, .92), (.17, .84), (0, .90), (-.17, .84), (-.43, .92), (-.36, .62), (-.34, .42)]; Q = [(x*w/.95*R.uniform(.94, 1.03), z*h/1.15 + .03) for x, z in P]; uvobj("stretched hide", [q(x, z, -.01 + .03*math.sin(5*x)) for x, z in Q] + [q(0, .58*h/1.15, .035)], [(i, (i+1) % len(Q), len(Q)) for i in range(len(Q))], [(x + .5, z) for x, z in Q] + [(.5, .58)], m, None, 60, .012)
    for x, z in Q[::1]: e = (max(-w/2, min(w/2, x*1.6)), max(.16, min(h, .16 + (z-.16)*1.0 + (.16 if z > .55 else -.16)))); e = (e[0], h) if abs(x) < .3*w and z > .6 else (e[0], .16) if abs(x) < .3*w else ((w/2 if x > 0 else -w/2), z); rope0(q(x, z), q(*e), r=.007)
def spearrack(p, rz=0, n=4, w=.9, seed=0):
    T = at(p, rz=rz); [log(T @ V((g*w/2, 0, 0)), T @ V((g*w/2, .02, 1.0)), .032, n=5, name="rack post") for g in (-1, 1)]; log(T @ V((-w/2-.1, 0, .92)), T @ V((w/2+.1, 0, .92)), .026, n=5, name="rack bar"); R = random.Random(seed+3)
    for i in range(n): x = -w/2 + w*(i+.5)/n; a, b = T @ V((x + R.uniform(-.05, .05), -.24, 0)), T @ V((x + R.uniform(-.08, .08), .07, 1.95 + R.uniform(-.12, .10))); log(a, b, .018, .016, 4, "apole", "spear shaft"); d = (b-a).normalized(); spike5(b - d*.02, d, .24, .036, "fsteel", 4, "spear head")
def cookpot(p, h=1.05, r=.17, spread=.46, a0=20):
    """Iron pot on a chain under three poles."""
    t = V(p) + V((0, 0, h)); [log(pc(p, a, spread, p[2]), t + (t - pc(p, a, spread, p[2])).normalized()*.16, .022, n=5, name="tripod") for a in (a0, a0+120, a0+240)]; lash(t, (0, 0, 1), .045, .08); z = p[2] + h*.48; links((p[0], p[1], h + p[2]), (p[0], p[1], z + r*.95), .10, .014); lathe([(0, -r*.62), (r*.62, -r*.50), (r*.98, 0), (r*.92, r*.42), (r*1.04, r*.52), (r*.90, r*.52), (r*.82, r*.30)], 11, (p[0], p[1], z), "firon", name="cooking pot", smooth=40); lathe([(r*.84, r*.30), (0, r*.32)], 11, (p[0], p[1], z), "clayd", name="stew", smooth=0)
def basket0(p, r=.17, h=.24, seed=0, fill="gdry"): lathe([(r*.74, 0), (r*.95, h*.45), (r, h*.92), (r*1.05, h), (r*.93, h), (r*.86, h*.80)], 9, p, "thatchd", name="basket", smooth=0); lathe([(r*.86, h*.80), (r*.40, h*.96), (0, h*1.0)], 9, p, fill, name="basket fill", smooth=0)
def bale0(p, rz=0, w=.62, d=.40, h=.36): T = at(p, rz=rz); box(w, d, h, p, "thatchm", .02, "straw bale", rz=rz); [obj("bale rope", [T @ V((x*(1 if True else 1) + dx, y*(d/2+.008), z)) for dx in (-.014, .014) for y, z in ((-1, 0), (-1, h+.008), (1, h+.008), (1, 0))], [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6)], "arope", 0) for x in (-w*.27, w*.27)]
def gateleaf(o, rz, w, h, seed=0, flip=1, n=6):
    """Gate leaf of sharpened logs on two crossbars and a brace. o = the hinge foot; it reaches along local +x (flip = 1) or -x."""
    R = random.Random(seed*5 + 60); T = at(o, rz=rz); q = lambda x, y, z: T @ V((flip*x, y, z)); r = w/n/2
    for i in range(n): x = r + 2*r*i; hh = h*R.uniform(.90, 1.06); stake(q(x, 0, 0), T.to_3x3() @ V((0, 0, 1)), hh, r*.96, seed*50 + i, "alog", "apale", 7, 2.2)
    [beam(q(-.03, .10, z), q(w+.03, .10, z), .11, .06, "aplankd", "gate bar", (0, 0, 1)) for z in (h*.20, h*.68)]; beam(q(.05, .13, h*.23), q(w-.05, .13, h*.65), .10, .05, "aplankd", "gate brace", (0, 0, 1)); [lash(q(x, .06, z), T.to_3x3() @ V((1, 0, 0)), .065, .09, 7, 2) for x in (.12, w-.12) for z in (h*.20, h*.68)]
