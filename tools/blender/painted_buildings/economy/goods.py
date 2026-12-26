"""Parts of the economic buildings: walls in the round, the screw, sails, petals, and what is grown, dug and sold."""
from kit import *
def hollow(h=2.0, deep=1.75, t=.30, top=-.02, rows=3, m="fstone", seed=3):
    """Masonry into the ground for slopes, open in the middle: the node's own ground and what stands on it stay in sight."""
    with group("Underground base"):
        z = [-deep + (deep+top)*i/rows for i in range(rows+1)]; q = [(-h, -h), (h, -h), (h, h), (-h, h)]
        for i in range(4): courses(q[i], q[(i+1) % 4], -deep, top, z, 1.05, t, m, seed+i, wild=.0, ch=.05, name="foundation block")
def round_blocks(c, r0, r1, z0, z1, rows=2, n=12, t=.22, m="ashlar", a0=0., ch=.04, name="round wall block"):
    """A round wall of dressed blocks, one to a side, leaning in from r0 to r1."""
    for j in range(rows):
        r = r0 + (r1-r0)*j/max(1, rows-1) if rows > 1 else r0; h = (z1-z0)/rows; w = 2*r*math.tan(math.pi/n)
        for i in range(n): a = a0 + 360*(i + (.0 if j % 2 == 0 else .0))/n; block(w*.995, t, h, (c[0] + (r-t/2)*C(a), c[1] + (r-t/2)*S(a), z0+h*j), a+90, m, ch, name, seed=j*50+i)
def ngon(c, r0, r1, z0, z1, n=12, m="cream", a0=0., name="round wall"):
    """Flat-sided drum; the middle of side 0 looks to a0. r: to the middle of a side."""
    k = 1/math.cos(math.pi/n); return lathe([(r0*k, 0), (r1*k, z1-z0)], n, (c[0], c[1], z0), m, name, 0, rz=a0-180/n)
def round_band(c, r, z, h=.17, n=12, a0=0., m="player", t=.05):
    """The owner's band round a drum, a gold line above and below it."""
    k = 1/math.cos(math.pi/n); lathe([((r+t)*k, 0), ((r+t)*k, h)], n, (c[0], c[1], z), m, "player band", 0, rz=a0-180/n); [lathe([((r+t+.025)*k, 0), ((r+t+.025)*k, .05)], n, (c[0], c[1], q), "gold", "band line", 0, rz=a0-180/n) for q in (z-.045, z+h-.005)]
def auger(c, r0, r1, z0, z1, pitch=.55, n=12, t=.05, m="steel", rim="bright", core="dkiron", hand=1, rimw=.055, shrink=0.):
    """A screw: core, blade and the bright edge of the blade."""
    if core: cyl(r0, z1-z0, (c[0], c[1], z0), core, 10, "screw core")
    k = int(round((z1-z0)/pitch*n)); 
    def strip(ra, rb, th, mat, nm):
        v, f = [], []
        for i in range(k+1):
            a = hand*360*i/n; z = z0 + (z1-z0-th)*i/k; s = 1 - shrink*max(0., 1 - i/(n*1.2))
            for r in (ra, max(ra+.01, rb*s)): v += [(c[0]+r*C(a), c[1]+r*S(a), z), (c[0]+r*C(a), c[1]+r*S(a), z+th)]
        for i in range(k):
            o, q = i*4, i*4+4; F = [(o+1, o+3, q+3, q+1), (o, q, q+2, o+2), (o+2, q+2, q+3, o+3), (o, o+1, q+1, q)]; f += F if hand > 0 else [x[::-1] for x in F]
        E = [(0, 2, 3, 1), (k*4, k*4+1, k*4+3, k*4+2)]; f += E if hand > 0 else [x[::-1] for x in E]; return obj(v, f, mat, nm, 42)
    strip(r0*.8, r1-rimw*.5, t, m, "screw blade")
    if rim: strip(r1-rimw, r1, t*1.7, rim, "screw edge")
def petal(c, a, P, W, m="gold", inner="brass", t=.045, name="mirror petal"):
    """A bent plate that opens round the middle: P (distance, height) from its foot up, W half its width there."""
    n = len(P); v, f = [], []; d, s = V(C(a), S(a), 0), V(-S(a), C(a), 0); q = [V(c[0], c[1], c[2]) + d*r + V(0, 0, z) for r, z in P]; tn = [unit(q[min(i+1, n-1)] - q[max(i-1, 0)]) for i in range(n)]; nr = [unit(np.cross(tn[i], s)) for i in range(n)]
    for i in range(n): v += [q[i] - s*W[i] + d*.10*W[i], q[i] - nr[i]*0, q[i] + s*W[i] + d*.10*W[i]]
    for i in range(n): v += [v[i*3+j] + (nr[i] if np.dot(nr[i], d) > 0 else -nr[i])*t for j in range(3)]
    I = lambda i, j, b: i*3+j+(3*n if b else 0); up = []; dn = []
    for i in range(n-1):
        for j in range(2): up.append((I(i, j, 0), I(i+1, j, 0), I(i+1, j+1, 0), I(i, j+1, 0))); dn.append((I(i, j, 1), I(i, j+1, 1), I(i+1, j+1, 1), I(i+1, j, 1)))
    rim = [(i, 0) for i in range(n)] + [(n-1, 1)] + [(i, 2) for i in range(n-1, -1, -1)] + [(0, 1)]; side = [(I(*a_, 0), I(*a_, 1), I(*b_, 1), I(*b_, 0)) for a_, b_ in zip(rim, rim[1:] + rim[:1])]
    A = [V(x) for x in v]; vol = lambda F: sum(np.dot(A[g[0]], np.cross(A[g[i]], A[g[i+1]])) for g in F for i in range(1, len(g)-1)); F = up + dn + side; F = F if vol(F) > 0 else [g[::-1] for g in F]; obj(v, F, m, name, 0)
def ball(p, r, m="gold", n=9, name="ball", squash=1.): return lathe([(0, -r*squash)] + [(r*C(a), r*S(a)*squash) for a in (-54, -18, 18, 54)] + [(0, r*squash)], n, p, m, name, 60)
def ingot(p, rz=0, l=.46, w=.18, h=.125, m="pig"): return frus(l, w, l*.84, w*.66, h, p, m, "iron ingot", rz)
def ingots(p, rz=0, n=3, l=.46, w=.19, h=.125, m="pig", gap=.03):
    """A pile of ingots, one fewer in every layer, all lying the same way."""
    with place(at(p, rz)): [ingot((0, (i-(n-k-1)/2)*(w+gap), k*h), 0, l, w, h, m) for k in range(n) for i in range(n-k)]
def lumps(p, r=.30, n=6, seed=0, m="ore", big=.17):
    """A heap of raw ore, rust in some of it."""
    R = random.Random(seed*13+5)
    for i in range(n): a = 360*i/max(1, n-1) + R.uniform(-15, 15); q = 0 if i == n-1 else r*.62; s = big*R.uniform(.85, 1.25); stone(s*1.5, s*1.3, s*1.25, (p[0]+q*C(a), p[1]+q*S(a), p[2] + (big*.75 if i == n-1 else 0)), seed*31+i, R.uniform(0, 90), "rust" if i % 3 == 1 else m, 2, .8, .03, "ore lump", R.uniform(-14, 14), R.uniform(-14, 14))
def sack(p, s=1., rz=0, m="sack", tie="red", tilt=0):
    T = at(p, rz, tilt, s=s); lathe([(.15, 0), (.21, .05), (.225, .17), (.18, .31), (.085, .39), (.07, .42), (.12, .50)], 9, m=m, T=T, name="sack", smooth=45); lathe([(.092, .385), (.092, .43)], 7, m=tie, T=T, name="sack tie", smooth=0)
def jar(p, s=1., rz=0, m="clay", lid=True, tilt=0):
    T = at(p, rz, tilt, s=s); lathe([(.10, 0), (.185, .12), (.205, .25), (.16, .38), (.095, .44), (.095, .49), (.125, .52)], 10, m=m, T=T, name="clay jar", smooth=40); lathe([(.212, .235), (.205, .29)], 10, m="gold", T=T, name="jar band", smooth=0, caps=False)
    if lid: lathe([(.135, .515), (.115, .55), (.04, .575), (.04, .61)], 8, m="gold", T=T, name="jar lid", smooth=0)
def sheaf(p, h=.95, r=.20, rz=0, tilt=0, tie="red"):
    """A bound sheaf of ripe corn."""
    T = at(p, rz, tilt); lathe([(r*1.15, 0), (r*.72, h*.38), (r*.70, h*.46), (r*1.1, h*.72)], 9, m="hay", T=T, name="sheaf", smooth=30); lathe([(r*.80, h*.37), (r*.80, h*.47)], 9, m=tie, T=T, name="sheaf tie", smooth=0)
    for i in range(7): a = 360*i/6; q = 0 if i == 6 else r*.82; o = ap(T, (q*C(a), q*S(a), h*.68)); e = ap(T, (q*1.75*C(a), q*1.75*S(a), h*(1.06 if i < 6 else 1.12))); tube([o, (o+e)/2, e], [.055, .075, .022], "ear", 5, "ears", 40)
def corn(p, w, d, h=.62, n=(3, 2), seed=0, m="hay"):
    """A block of standing corn: thick stems in bunches, heavy ears."""
    R = random.Random(seed*7+3)
    for i in range(n[0]):
        for j in range(n[1]):
            x = p[0] - w/2 + w*(i+.5)/n[0] + R.uniform(-.04, .04); y = p[1] - d/2 + d*(j+.5)/n[1] + R.uniform(-.04, .04); k = h*R.uniform(.84, 1.14); a = R.uniform(0, 360); q = .11*k; t = V(x + q*C(a), y + q*S(a), p[2] + k*.80); tube([(x, y, p[2]-.03), (x + q*.25*C(a), y + q*.25*S(a), p[2] + k*.45), t], [.024, .021, .017], m, 4, "corn stem", 30); e = t + V(.055*C(a), .055*S(a), .24*h); tube([t - V(0, 0, .02), t*.55 + e*.45, e], [.026, .050, .014], "ear", 5, "ears", 40)
def produce(p, w=.50, d=.36, h=.24, rz=0, seed=0, bin_="steel", kinds=("fruit1", "fruit2", "fruit3"), r=.085):
    """An open bin heaped with what was picked."""
    R = random.Random(seed*11+1)
    with place(at(p, rz)):
        frus(w*.86, d*.84, w, d, h, (0, 0, 0), bin_, "harvest bin"); [bar((g*w*.5, -d*.5, h), (g*w*.5, d*.5, h), .055, None, "gold", "bin rim") for g in (-1, 1)]; [bar((-w*.5, g*d*.5, h), (w*.5, g*d*.5, h), .055, None, "gold", "bin rim") for g in (-1, 1)]; nx, ny = max(2, round(w/(r*2.05))), max(2, round(d/(r*2.05)))
        for i in range(nx):
            for j in range(ny): ball(((i-(nx-1)/2)*(w-.05)/nx, (j-(ny-1)/2)*(d-.05)/ny, h + R.uniform(0, .02)), r*R.uniform(.9, 1.1), kinds[(i*2+j+seed) % len(kinds)], 7, "fruit")
        ball((0, 0, h+r*1.35), r, kinds[seed % len(kinds)], 7, "fruit"); ball((w*.2, .02, h+r*1.25), r*.95, kinds[(seed+1) % len(kinds)], 7, "fruit")
def shards(p, s=1., seed=0, tray=True):
    """Veilstone, the money of the land, in a gold tray."""
    x, y, z = p
    if tray: lathe([(.30*s, 0), (.34*s, .10*s), (.30*s, .10*s), (.26*s, .05*s)], 10, p, "gold", "money tray", 0)
    for i, (a, q, h, t) in enumerate(((0, 0, .52, 4), (70, .13, .36, 20), (190, .14, .40, 18), (310, .13, .30, 24))): crystal((0, 0, 0), h*s, .085*s, "aetherc" if i == 0 else "aetherm", 5, "veilstone", T=at((x + q*s*C(a), y + q*s*S(a), z + .05*s), a+90, t))
def awning(o, side, out, w, d, drop, n=5, m=("pawn", "awn"), valance=.16, posts=(), sag=.05):
    """Striped cloth on a red frame: o the middle of its high edge, side the way it runs, out the way it falls."""
    s, e = unit(V(side)), unit(V(out)); o = V(o); nr = unit(np.cross(s, e)*-1); nr = nr if nr[2] > 0 else -nr; k = 3; P = lambda i, j: o + s*(i/n-.5)*w + e*d*j/k - V(0, 0, drop*j/k + sag*math.sin(math.pi*j/k))
    for i in range(n):
        v, f, q = [], [], []
        for up in (0, 1): v += [P(i+a, j) - V(0, 0, .035*up) for j in range(k+1) for a in (0, 1)]
        lo = P(i, k), P(i+1, k); mid = (lo[0]+lo[1])/2; v += [lo[0] - V(0, 0, valance), mid - V(0, 0, valance+.07), lo[1] - V(0, 0, valance)]; v += [x - e*.03 for x in v[-3:]]; m1 = 2*(k+1)
        for j in range(k): f += [(2*j, 2*j+1, 2*j+3, 2*j+2), (m1+2*j, m1+2*j+2, m1+2*j+3, m1+2*j+1), (2*j, 2*j+2, m1+2*j+2, m1+2*j), (2*j+1, m1+2*j+1, m1+2*j+3, 2*j+3)]
        a, b = 2*k, 2*k+1; c = 2*m1; f += [(a, b, c+2, c+1, c), (m1+b, m1+a, c+3, c+4, c+5), (0, m1, m1+1, 1), (c, c+1, c+4, c+3), (c+1, c+2, c+5, c+4), (a, c, c+3, m1+a), (b, m1+b, c+5, c+2)]; A = [V(x) for x in v]; vol = sum(np.dot(A[g[0]], np.cross(A[g[h]], A[g[h+1]])) for g in f for h in range(1, len(g)-1)); f = f if vol > 0 else [g[::-1] for g in f]; obj(v, f, m[i % 2], "awning", 0)
    bar(P(0, 0) + V(0, 0, .03), P(n, 0) + V(0, 0, .03), .075, None, "gold", "awning rail"); bar(P(0, k) + V(0, 0, .02), P(n, k) + V(0, 0, .02), .065, None, "dkiron", "awning rail")
def tile_field(E0, E1, T0, T1, u0, u1, v0=.04, v1=.80, m="player", edge=True):
    """A field of glazed tile in the owner's colour on a roof's slope: u along the eave, v up to its top."""
    E0, E1, T0, T1 = V(E0), V(E1), V(T0), V(T1); n = unit(np.cross(E1-E0, (T0+T1)/2-E0)); n = n if n[2] > 0 else -n; P = lambda u, v, e=.045: (E0 + (E1-E0)*u)*(1-v) + (T0 + (T1-T0)*u)*v + n*e; q = [P(u0, v0), P(u1, v0), P(u1, v1), P(u0, v1)]; slab(q, m, "roof field", .06)
    if edge: [bar(a + n*.01, b + n*.01, .062, .052, "gold", "field edge", n) for a, b in zip(q, q[1:] + q[:1])][0:0]
def garden_lantern(p, s=1., glow="warm", k=.8):
    """A stone garden lantern: foot, stem, light box, hipped cap."""
    x, y, z = p; block(.44*s, .44*s, .20*s, p, 0, "ashlar", .035, "lantern foot", back=True); lathe([(.15*s, 0), (.125*s, .10*s), (.125*s, .34*s), (.17*s, .42*s)], 8, (x, y, z+.20*s), "wstone", "lantern stem", 0); box(.44*s, .44*s, .08*s, (x, y, z+.62*s), "wstone", "lantern table"); box(.29*s, .29*s, .33*s, (x, y, z+.70*s), glow, "lantern light")
    [box(.075*s, .075*s, .36*s, (x+g*.15*s, y+h*.15*s, z+.69*s), "dkiron", "lantern bar") for g in (-1, 1) for h in (-1, 1)]; frus(.46*s, .46*s, .12*s, .12*s, .20*s, (x, y, z+1.04*s), "tilep", "lantern cap"); box(.48*s, .48*s, .05*s, (x, y, z+1.02*s), "gold", "cap line"); lathe([(.07*s, 0), (.09*s, .06*s), (.03*s, .12*s), (0, .22*s)], 7, (x, y, z+1.23*s), "gold", "lantern tip", 0)
    if k: lamp((x, y, z+.88*s), "warm" if glow == "warm" else "aether", k)
def moon_window(T, r=.33, glow="warm"):
    """A round window in a gold ring behind two red bars. Local +z looks out."""
    lathe([(r, .0), (r, .012), (0, .02)], 18, m=glow, T=T, name="lit window", smooth=0); ring(None, r+.035, .055, "gold", 20, 6, T @ Tm((0, 0, .03)), "window ring"); [bar(ap(T, (g*r*.36, -r*.95, .05)), ap(T, (g*r*.36, r*.95, .05)), .055, .055, "redd", "window bar", T[:3, 2]) for g in (-1, 1)]; bar(ap(T, (-r*.95, 0, .055)), ap(T, (r*.95, 0, .055)), .055, .055, "redd", "window bar", T[:3, 2])

def small_gable(c, hw, l, z0, z1, k=.62, step=.42, wall="cream", field=()):
    """A gabled roof of a small house, its trims as much smaller; the ridge runs away from the front. c: its middle. field: slopes (0 right, 1 left) with the owner's tile."""
    x, y0, y1 = c[0], c[1]-l/2, c[1]+l/2; A = [V(x+hw, y0, z0), V(x+hw, y1, z0), V(x, y1, z1), V(x, y0, z1)]; B = [V(x-hw, y1, z0), V(x-hw, y0, z0), V(x, y0, z1), V(x, y1, z1)]
    for i, P in enumerate((A, B)):
        slab(P, "tile", "tile roof", .06); ribs(P[0], P[1], P[3], P[2], step, .036); o = unit(P[1]-P[0]); n = V(o[1], -o[0], 0); rack(P[0] + n*.025 + V(0, 0, .03), P[1] + n*.025 + V(0, 0, .03), h=.08, tooth=.07, pitch=.24, t=.07)
        if i in field: tile_field(P[0], P[1], P[3], P[2], .28, .72, .08, .86)
    for y, s in ((y0, 1), (y1, -1)):
        l_, r_, t = V(x-hw*s, y-.02*s, z0+.03), V(x+hw*s, y-.02*s, z0+.03), V(x, y-.02*s, z1+.03)
        for a, b in ((l_, t), (t, r_)): d = unit(b-a); dn = V(0, 0, -1); rack(a, b, unit(dn - d*np.dot(dn, d)), h=.08, tooth=.07, pitch=.22, t=.07)
        q = (hw-.10)/hw; slab([V(x-hw*q*s, y+.13*s, z0-.02), V(x+hw*q*s, y+.13*s, z0-.02), V(x, y+.13*s, z0-.02 + (z1-z0)*q)], wall, "gable wall", .07); bar(V(x-hw+.05, y+.07*s, z0+.04), V(x+hw-.05, y+.07*s, z0+.04), .10, .11, "red", "gable tie")
    bar(V(x, y0-.03, z1+.04), V(x, y1+.03, z1+.04), .19*k+.03, .20*k+.03, "tilep", "roof ridge"); [bar(V(x, y-g*.03, z1+.045), V(x, y+g*.13, z1+.045), .27*k, .29*k, "gold", "ridge cap") for y, g in ((y0-.03, -1), (y1+.03, 1))]
