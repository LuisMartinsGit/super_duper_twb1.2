"""Second pass of the culture kits. Alanthor = aether machine, Runai = lifted caravanserai, Feraldis = blood mill."""
from kits import *
C = lambda a: math.cos(D(a)); Sn = lambda a: math.sin(D(a))
def pc(c, a, r, z): return V((c[0] + r*C(a), c[1] + r*Sn(a), z))
def torus(c, R, r, T=None, m="brass", n=40, k=6, a0=0, a1=360, name="ring"):
    T = T or at(c); ax = (T.to_3x3() @ V((0, 0, 1))).normalized(); tube([T @ V((R*C(a0+(a1-a0)*i/n), R*Sn(a0+(a1-a0)*i/n), 0)) for i in range(n+1)], r, m, k, name, cap=abs(a1-a0) < 359.9, up=ax)
def annulus(c, R, ri, t, T=None, m="brass", teeth=0, depth=.16, n=48, name="gear", bevel=.012):
    """Flat ring, or a gear when teeth > 0."""
    T = T or at(c); N = teeth*4 if teeth else n; ang, rad = [], []
    for i in range(N):
        if teeth: k, ph = divmod(i, 4); ang.append((k + (0, .20, .50, .70)[ph])*360/teeth); rad.append(R if ph in (1, 2) else R-depth)
        else: ang.append(i*360/N); rad.append(R)
    v = [(q*C(a), q*Sn(a), z) for z in (-t/2, t/2) for q_ in (0, 1) for a, q in zip(ang, rad if q_ == 0 else [ri]*N)]; f = []
    for i in range(N):
        j = (i+1) % N; o0, i0, o1, i1 = 0, N, 2*N, 3*N; f += [(o1+i, o1+j, i1+j, i1+i), (o0+j, o0+i, i0+i, i0+j), (o0+i, o0+j, o1+j, o1+i), (i0+j, i0+i, i1+i, i1+j)]
    return obj(name, v, f, m, 0 if teeth else 30, bevel, T=T)
def spline(P, t):
    P = [V(p) for p in P]; n = len(P)-1; x = min(max(t, 0), 1)*n; i = min(int(x), n-1); u = x-i; a, b, c, d = P[max(i-1, 0)], P[i], P[i+1], P[min(i+2, n)]
    return .5*((2*b) + (c-a)*u + (2*a - 5*b + 4*c - d)*u*u + (3*b - a - 3*c + d)*u**3)
def path(P, r, m="brass", n=8, seg=16, name="pipe", **k): R = r if isinstance(r, (list, tuple)) else [r]*2; tube([spline(P, i/seg) for i in range(seg+1)], [R[0] + (R[-1]-R[0])*i/seg if len(R) == 2 else R[min(len(R)-1, round(i/seg*(len(R)-1)))] for i in range(seg+1)], m, n, name, **k)
def lerpw(W, v): x = min(max(v, 0), 1)*(len(W)-1); i = min(int(x), len(W)-2); return W[i] + (W[i+1]-W[i])*(x-i)

LAMP = dict(aether=(.10, .30, 1.0), sun=(1.0, .50, .12), blood=(1.0, .02, .012), hot=(1.0, .02, .012), fire=(1.0, .20, .03))
def lamp(p, k="fire", W=60, r=.30):
    """The light a glow throws on what is around it."""
    l = bpy.data.lights.new("glow light", "POINT"); l.energy = W; l.color = LAMP[k]; l.shadow_soft_size = r; o = bpy.data.objects.new("glow light", l); (ctx["sub"].get(ctx["grp"]) or ctx["col"]).objects.link(o); o.matrix_world = ctx["T"] @ at(p); o["mat"] = "lamp"; o["glow"] = k
def sector(R, ri, t, T, a0=0, a1=180, m="brass", teeth=0, depth=.14, n=36, name="arc", bevel=.012):
    """Part of a flat ring, optionally toothed."""
    N = teeth*4 if teeth else n; ang = [a0 + (a1-a0)*i/N for i in range(N+1)]; rad = [R if not teeth or i % 4 in (1, 2) else R-depth for i in range(N+1)]; K = N+1
    v = [(q*C(a), q*Sn(a), z) for z in (-t/2, t/2) for s in (0, 1) for a, q in zip(ang, rad if s == 0 else [ri]*K)]; f = []
    for i in range(N): j = i+1; o0, i0, o1, i1 = 0, K, 2*K, 3*K; f += [(o1+i, o1+j, i1+j, i1+i), (o0+j, o0+i, i0+i, i0+j), (o0+i, o0+j, o1+j, o1+i), (i0+j, i0+i, i1+i, i1+j)]
    f += [(0, 2*K, 3*K, K), (N, K+N, 3*K+N, 2*K+N)]; return obj(name, v, f, m, 0 if teeth else 30, bevel, T=T)

# ── Alanthor ──
def conduit(P, r=.15, bands=4, g="aether", m="brass"):
    """Arched aether main: a brass pipe with glowing sleeves."""
    path(P, r, m, 8, 18, "aether main")
    for j in range(bands):
        t = (j+.5)/bands; p, q = spline(P, t-.018), spline(P, t+.018); tube([p, q], r*1.22, g, 8, "aether sleeve"); d = (q-p).normalized()
        for s, e in ((p, -1), (q, 1)): tube([s + d*e*.0, s + d*e*.07], r*1.45, "trim", 8, "flange")
def petals(c, n, r0, z0, r1, z1, lift=.32, fill=.90, m="roof", rib="brass", a0=0, thick=.09, curve=1.9):
    """Roof of separate curved plates with upturned tips, like an iris."""
    k = math.tan(math.pi/n)*fill
    for i in range(n):
        a = a0 + i*360/n
        def f(u, v): r = r0 + (r1-r0)*v; x = 2*u-1; z = z0 + (z1-z0)*(1-(1-v)**curve) + lift*v**4*(1+.55*x*x); w = r*k*x*(1 - .10*v**6*0); return V((c[0] + r*C(a) - w*Sn(a), c[1] + r*Sn(a) + w*C(a), z))
        sheet(f, 6, 8, m, thick, "iris plate", 30, off=1)
        for u in (0, 1): tube([f(u, v/8) + V((0, 0, .06)) for v in range(9)], .055, rib, 5, "plate edge")
        tube([f(.5, v/8) + V((0, 0, .08)) for v in range(9)], .035, rib, 4, "plate rib", cap=False); tube([f(j/6, 1) + V((0, 0, .05)) for j in range(7)], .05, rib, 5, "plate lip")
def turbine(c, z, r0, r1, n=14, chord=(.62, .98), twist=(38, 24), sweep=16, lift=.22, thick=.05, m="plate", rib="brass", a0=0):
    """Ring of twisted blades round the dome: the aether turbine (turns in the game)."""
    for i in range(n):
        a = a0 + i*360/n
        def f(u, v, a=a):
            r = r0 + (r1-r0)*v; b = a + sweep*v*v; w = chord[0] + (chord[1]-chord[0])*v; th = D(twist[0] + (twist[1]-twist[0])*v); x = (u-.5)*w*(1 - .22*max(0, v-.8)/.2)
            return V((c[0] + r*C(b) - x*math.cos(th)*Sn(b), c[1] + r*Sn(b) + x*math.cos(th)*C(b), z + x*math.sin(th) + lift*v*v - .10*w*(1-(2*u-1)**2)*.6))
        sheet(f, 4, 6, m, thick, "turbine blade", 40, off=0); tube([f(1, v/6) for v in range(7)], .045, rib, 5, "blade edge")
    torus((c[0], c[1], z+lift+.02), r1+.02, .075, m=rib, n=48, name="turbine hoop"); torus((c[0], c[1], z), r0-.02, .10, m=rib, n=40, name="turbine hub")
def piston(a, b, r=.16, f=.55): a, b = V(a), V(b); q = a.lerp(b, f); tube([a, q], r, "brass", 10, "cylinder"); tube([q, b], r*.55, "silver", 8, "rod"); d = (b-a).normalized(); [tube([p - d*.05, p + d*.05], r*1.3, "trim", 10, "collar") for p in (a + d*.06, q - d*.05)]
def coil(c, R, r, n, dz, m="brass", g=None):
    for i in range(n): torus((c[0], c[1], c[2]+i*dz), R*(1 - .03*i), r, m=m if not g or i % 2 == 0 else g, n=32, name="coil")
def dial(c, R, T, w=.30, ticks=12):
    """Astrolabe ring: a flat graduated band with glowing hour marks."""
    annulus(c, R, R-w, .09, T, "brass", n=60, name="dial"); annulus(c, R-.05, R-w+.045, .112, T, "player", n=60, name="dial enamel", bevel=0); torus(c, R+.02, .045, T, "trim", 60, 5); torus(c, R-w, .035, T, "trim", 60, 5)
    for i in range(ticks): a = i*360/ticks; L = w*(.72 if i % 3 == 0 else .42); box(L, .085, .13, (0, 0, 0), "aether", 0, "hour mark").matrix_world = ctx["T"] @ T @ Matrix.Rotation(D(a), 4, "Z") @ Matrix.Translation((R-w/2, 0, -.065))
def shard(p, h, r, m="aether", tilt=0, rz=0): crystal(h, r, tuple(p), m, 6, rx=tilt, rz=rz)
def core(c, z, h, r): crystal(h, r, (c[0], c[1], z), "aether", 6, .60)
def al_tholos(c, R, zf, z0, z1, n=12, rc=.17):
    """Round Roman temple: columns round a drum with arched, lit windows."""
    h = (z0-zf)/3; lathe([(R+.66, zf), (R+.66, zf+h), (R+.48, zf+h), (R+.48, zf+2*h), (R+.30, zf+2*h), (R+.30, z0)], 36, (c[0], c[1], 0), "wall", name="podium"); lathe([(R-.50, 0), (R-.50, z1-z0)], 32, (c[0], c[1], z0), "stone", name="cella")
    for i in range(n):
        a = i*360/n + 180/n; p = pc(c, a, R, z0); column(tuple(p), z1-z0-.30, rc, "wall", 12); b = i*360/n; q = pc(c, b, R-.50, z0+.05); box(.52, .10, (z1-z0)*.50, tuple(q), "aether" if i % 3 == 0 else "dark", 0, "window", rz=b+90); lathe([(.26, -.05), (.26, .05)], 14, T=at((q.x, q.y, z0+.05+(z1-z0)*.50), rz=b+90, rx=90), m="aether" if i % 3 == 0 else "dark", name="window arch")
    lathe([(R-.45, 0), (R+.18, 0), (R+.24, .10), (R+.24, .24), (R+.36, .30), (R+.36, .42), (R-.45, .42)], 36, (c[0], c[1], z1-.30), "wall", name="entablature")

# ── Runai: cloth and hanging floors ──
def sail(A, B, C_, D_, sag=.35, folds=6, amp=.09, over=(0, -1, 0), drape=.8, nv=12, m=("silk2", "silk"), border=.11, ph=0.0, wind=.0, seed=0, belly=0.0):
    """Broad flowing silk: gathered along A-B, laid over the edge D-C and falling `drape` metres down the far side."""
    a, b, c, d = V(A), V(B), V(C_), V(D_); o = V(over).normalized(); R = random.Random(seed); w1, w2 = R.uniform(.7, 1.3), R.uniform(0, 6.28); L = ((d+c)/2 - (a+b)/2).length; k = max(.001, drape/L); up = V((0, 0, 1)); nn = (b-a).cross(d-a).normalized(); nn = nn if nn.z > 0 else -nn
    def f(u, v):                                       # v 0..1 slope, 1..1+k hanging part
        w = min(v, 1); p = a.lerp(b, u).lerp(d.lerp(c, u), w**.92); uu = u + .045*math.sin(6.2832*u*1.3 + w2) + .03*math.sin(6.2832*u*2.1 + ph); fold = math.sin(6.2832*folds*uu + ph + 1.1*math.sin(3.1*w*w1 + w2)) + .55*math.sin(6.2832*folds*.43*uu + 2.1*ph + 2.4*w)
        p = p - up*(sag*math.sin(math.pi*w)**.85*(.62 + .38*math.sin(math.pi*u))) + nn*belly*math.sin(math.pi*u)*math.sin(math.pi*w)
        g = min(1, w*5+.35)*(1 - .30*w); p = p + nn*(amp*fold*g)*(1 if v <= 1 else .55)
        if v > 1: s = (v-1)/k; dr = drape*s*(1 + .16*math.sin(6.2832*1.5*u + ph*1.7) + .10*math.sin(6.2832*2.5*u + w2)); p = p + o*(.10*min(1, s*4) + amp*.9*fold*s + wind*s*s) - up*dr
        return p
    N = max(24, folds*6); V1 = 1+k; e = border; q = min(.30, .26/L/V1*1.0 + .04)
    sheet(lambda u, v: f(e + (1-2*e)*u, V1*(1-q)*v), N, nv + (4 if drape else 0), m[0], .03, "silk canopy", 60)
    for u0 in (0, 1-e): sheet(lambda u, v, u0=u0: f(u0 + e*u, V1*(1-q)*v), 5, nv + (4 if drape else 0), m[1], .035, "silk border", 60)
    sheet(lambda u, v: f(u, V1*(1-q) + V1*q*v), N+8, 4, m[1], .035, "silk hem", 60); return f
def tier(c, R, z, h=1.35, hall=.74, root=1.4, roof=True, n=8, op=.70, rail=.30, lamps=True):
    """One hanging floor: stepped sandstone root, balcony, ring of pointed arches (open to the sky when roof is off)."""
    k = 1/math.cos(math.pi/n); rz = 180/n; r = R*hall
    P = [(R*.07*k, -root), (R*.18*k, -root*.86), (R*.20*k, -root*.70), (R*.44*k, -root*.56), (R*.47*k, -root*.40), (R*.74*k, -root*.29), (R*.77*k, -root*.16), (R*.99*k, -.11), (R*1.05*k, -.03), (R*1.05*k, .10)] if root > .7 else [(R*.72*k, -root), (R*.78*k, -root*.45), (R*.99*k, -.11), (R*1.05*k, -.03), (R*1.05*k, .10)]
    lathe(P, n, (c[0], c[1], z), "sand", name="hanging root", smooth=0, rz=rz); cyl(R*.96*k, .02, (c[0], c[1], z+.10), "floor", n, name="terrace floor", rz=rz)
    if rail: lathe([(R*1.05*k, .10), (R*1.05*k, .10+rail), (R*.985*k, .10+rail), (R*.985*k, .10)], n, (c[0], c[1], z), "sand", name="balustrade", smooth=0, rz=rz)
    if h and roof:
        ru_arcade(c, r, z+.10, h, n, a0=0, t=.17, op=op); cyl(r*.70, h*.97, (c[0], c[1], z+.10), "dark", n, name="hall inside", rz=rz); lathe([((r+.12)*k, 0), ((r+.22)*k, .09), ((r+.22)*k, .22), ((r+.05)*k, .22), ((r*.84)*k, .30), (0, .36)], n, (c[0], c[1], z+h+.10), "sand", name="hall roof", smooth=0, rz=rz)
    elif h:                                                # open to the balloon: a court lit by the sun-stone
        W = 2*r*math.tan(math.pi/n); zt = z+.10+h
        for i in range(n): a = i*360/n; q = pc(c, a, r, z+.10); ru_arch(tuple(q), W*op, h*.88, W+.03, h, .17, a+90, "sand", False)
        lathe([((r+.24)*k, -.02), ((r+.24)*k, .16), ((r-.16)*k, .20), ((r-.16)*k, -.02), ((r+.24)*k, -.02)], n, (c[0], c[1], zt), "trim", name="cornice ring", rz=rz, smooth=0, a0=.05, a1=359.85); cyl(r*.86, .04, (c[0], c[1], z+.12), "rug", 24, name="great rug"); torus((c[0], c[1], z+.17), r*.70, .035, m="silk2", n=28, k=4, name="rug border"); torus((c[0], c[1], z+.17), r*.34, .03, m="silk2", n=20, k=4, name="rug border")
        for i in range(n*3): a0 = rz + i*120/n; sheet(lambda u, v, a0=a0: pc(c, a0+u*120/n, (r-.14)/math.cos(D(((a0+u*120/n)+180/n) % (360/n) - 180/n)), zt - .02 - v*(.20 + .20*math.sin(math.pi*u))), 4, 2, "silk" if i % 2 else "silk2", .02, "silk valance", 60)
        [lathe([(.05, 0), (.22, .05), (.22, .18), (.05, .24)], 8, tuple(pc(c, a, r*.80, z+.14)), "silk2" if j % 2 else "silk", name="cushion", smooth=50) for j, a in enumerate((20, 48, 100, 128, 175, 260, 330))]
    if h and lamps: [crystal(.30, .09, tuple(pc(c, (i+.5)*360/n, (r+.42)*k, z+h-.30)), "sun", 5, name="lantern") for i in range(n)]
def awning(c, a, r, R, z, w=36, m=("silk", "silk2"), ph=0):
    """Striped market awning over a terrace, on two poles."""
    f = lambda s, q, zz: tuple(pc(c, a+s*w/2, q, zz)); shade(f(-1, r, z+1.98), f(1, r, z+1.98), f(1.05, R*1.10, z+1.50), f(-1.05, R*1.10, z+1.50), .06, 3, .04, 6, 3, .16, m, nv=6, ph=ph); [tube([f(s, R*1.04, z+.30), f(s, R*1.08, z+1.52)], .035, "wood", 5, "awning pole") for s in (-1, 1)]
def rope_net(P, n=8, a0=22.5, r=.034):
    """Ropes running from ring to ring: P = [(centre, radius, z), ...] from the balloon down."""
    for i in range(n): a = a0 + i*360/n; tube([pc(c, a, R, z) for c, R, z in P], r, "wood", 5, "rope", cap=False)
def balloon(c, R, tall=.80, ribs=12, stone=True, m=("silk", "silk2")):
    """Balloon with the outline of an onion dome; the sun-stone under its mouth is what lifts it. c = its widest point."""
    pr = [spline([(x, 0, y*tall) for x, y in ONION], i/20) for i in range(21)]; k = 360/ribs
    for i in range(ribs):
        def f(u, v, i=i): p = pr[round(v*20)]; a = (i+u)*k; q = p.x*R*(1 + .085*math.sin(math.pi*u)*min(1, p.x*1.6)); return V((c[0] + q*C(a), c[1] + q*Sn(a), c[2] + p.z*R))
        sheet(f, 4, 20, m[i % 2], .02, "balloon gore", 60, off=0)
    lathe([(p.x*R*1.10 + .02, p.z*R) for p in pr[15:]], ribs*2, c, "silver", name="silver crown", smooth=40); torus((c[0], c[1], c[2]+.04*R*tall), R*1.085, .065, m="silver", n=40, name="load ring")
    lathe([(.09, 0), (.18, .12), (.06, .22), (.12, .30), (0, .52)], 8, (c[0], c[1], c[2]+1.53*R*tall), "silver", name="finial"); z = c[2]-1.36*R*tall
    lathe([(.15*R, -.12), (.21*R, 0), (.16*R, .16)], 16, (c[0], c[1], z), "silver", name="mouth ring")
    if stone: crystal(.74, .23, (c[0], c[1], z-.72), "sun", 6, name="sun-stone"); lamp((c[0], c[1], z-.55), "sun", 24*R)
    return z
def swirl(P0, c, r, z0, z1, turns, w=.075, a0=0, m="sun", n=60, name="rising sand"):
    """A thread of glowing sand that leaves the well and winds up round what it lifts."""
    q = []
    for i in range(n+1): t = i/n; a = a0 + turns*360*t; s = min(1, t*5); s = s*s*(3-2*s); e = pc(c, a, lerpw(r, t) if isinstance(r, (list, tuple)) else r, z0 + (z1-z0)*t); q.append(V(P0).lerp(e, s))
    tube(q, [w*(.35 + .65*math.sin(math.pi*min(1, max(.02, i/n)))**.6) for i in range(n+1)], m, 5, name, smooth=60)
def sun_ring(c, z, R, n=24, w=.16, gap=.30, stones=(), size=(.86, .60, 1.15), seed=70):
    """Levitation ring: arcs of light with old stones riding in it."""
    for i in range(n): a0 = i*360/n; sector(R+w/2, R-w/2, .07, at((c[0], c[1], z)), a0, a0+360/n*(1-gap), "sun", n=4, name="ring of light", bevel=0)
    for i, a in enumerate(stones): p = pc(c, a, R, z - size[2]*.5); mono(*size, tuple(p), seed=seed+i, chips=4, rz=a+8, ry=7*(-1)**i, rx=6, name="riding stone")
def sun_halo(c, z, R, w=.17, rays=36, stones=(), size=(.86, .60, 1.15), seed=70):
    """One band of light with rays, like a drawn sun; old stones ride on it."""
    annulus((*c, z), R+w/2, R-w/2, .07, None, "sun", n=72, name="ring of light", bevel=0)
    for i in range(rays):
        a = i*360/rays
        if min(abs((a-s+180) % 360 - 180) for s in stones) < 13: continue
        q, l = (.13, .46) if i % 2 == 0 else (.09, .26); r = R + w/2 + .09; hull([(x, y, h) for h in (-.03, .03) for x, y in ((r, -q), (r, q), (r+l, 0))], "sun", "sun ray", at((*c, z), rz=a), bevel=0, wear=0)
    for i, a in enumerate(stones): p = pc(c, a, R, z - size[2]*.5); mono(*size, tuple(p), seed=seed+i, chips=4, rz=a+8, ry=7*(-1)**i, rx=6, name="riding stone")
def pool(c, z, R, name, m="blood"):
    """A round surface of liquid with enough mesh to paint its slow turning on."""
    sheet(lambda u, v: V((c[0] + R*(.015+.985*u)*C(360*v), c[1] + R*(.015+.985*u)*Sn(360*v), z)), 11, 48, m, .02, name, 0)
def goods(c, R, z, seed=0, n=5, a0=0, a1=360):
    """Jars, bales and chests along the edge of a terrace."""
    G = random.Random(seed)
    for i in range(n):
        a = a0 + (a1-a0)*(i+.5)/n + G.uniform(-6, 6); p = pc(c, a, R, z)
        if i % 3 == 0: jar(tuple(p), G.uniform(.42, .58))
        elif i % 3 == 1: box(.42, .34, G.uniform(.24, .36), tuple(p), "board", .03, "chest", rz=a+G.uniform(-20, 20))
        else: lathe([(.05, 0), (.24, .05), (.24, .40), (.05, .45)], 8, tuple(p), "silk", name="bale", rz=a, smooth=50)
def rug_on(c, a, R, z, w=.62, L=.85, m="rug"):
    """A carpet hung over a balustrade."""
    p = pc(c, a, R, z); box(w, .05, L, (p.x, p.y, p.z-L), m, 0, "hung carpet", rz=a+90); [box(w*.8, .06, .07, (p.x, p.y, p.z-L*q), "silk2", 0, "carpet stripe", rz=a+90) for q in (.30, .72)]
ONION = [(.085, -1.36), (.13, -1.24), (.34, -1.04), (.66, -.72), (.90, -.34), (1.0, .04), (.975, .36), (.84, .66), (.60, .93), (.34, 1.15), (.15, 1.34), (.05, 1.52), (.0, 1.60)]
def onion(c, R, ribs=12, gem=True, tall=1.0, two=True):
    """Balloon shaped like an onion dome: striped gores that bulge between ropes, silver crown, load ring, a sun-stone burning under its mouth."""
    pr = [spline([(x, 0, y*tall) for x, y in ONION], i/22) for i in range(23)]; k = 360/ribs
    for i in range(ribs):
        def f(u, v, i=i): p = pr[round(v*22)]; a = (i+u)*k; q = p.x*R*(1 + .075*math.sin(math.pi*u)*min(1, p.x*1.6)); return V((c[0] + q*C(a), c[1] + q*Sn(a), c[2] + p.z*R))
        sheet(f, 4, 22, "silk" if i % 2 or not two else "silk2", .02, "balloon gore", 60, off=0)
        tube([V((c[0]+p.x*R*1.01*C(i*k), c[1]+p.x*R*1.01*Sn(i*k), c[2]+p.z*R)) for p in pr[::2]], .026, "wood", 4, "net rope", cap=False)
    lathe([(p.x*R*1.09 + .02, p.z*R) for p in pr[16:]], ribs*2, c, "silver", name="silver crown", smooth=40); torus((c[0], c[1], c[2]+.04*R*tall), R*1.075, .055, m="silver", n=36, name="load ring")
    lathe([(.07, 0), (.15, .10), (.05, .20), (.10, .30), (0, .50)], 8, (c[0], c[1], c[2]+1.55*R*tall), "silver", name="finial"); z = c[2]-1.36*R*tall
    lathe([(.16*R, -.10), (.20*R, 0), (.16*R, .14)], 16, (c[0], c[1], z), "silver", name="mouth ring")
    if gem: crystal(.60, .18, (c[0], c[1], z-.62), "sun", 6, name="sun-stone")
def rigging(c, R, room, Rr, z, n=8, a0=22.5, r=.030):
    """Ropes from the balloon's load ring straight to the rim of what it carries."""
    for i in range(n): a = a0 + i*360/n; tube([pc(c, a, R*1.07, c[2]+.02*R), pc(room, a, Rr, z)], r, "wood", 5, "rope")
def hang_room(c, R, z, h, n=8, roof=True, lamp=True, op=.72, ri=.74, a0=0):
    """A building section with nothing under it: stepped sandstone root, open balcony, a hall of pointed arches with a flat roof."""
    k = 1/math.cos(math.pi/n); q = R**.6; rz = a0+180/n
    lathe([(R*.08*k, -1.20*q), (R*.20*k, -1.06*q), (R*.22*k, -.86*q), (R*.44*k, -.74*q), (R*.46*k, -.54*q), (R*.72*k, -.42*q), (R*.75*k, -.22*q), (R*1.0*k, -.12), (R*1.05*k, -.04), (R*1.05*k, .10)], n, (c[0], c[1], z), "sand", name="hanging root", smooth=0, rz=rz)
    lathe([(R*1.05*k, .10), (R*1.05*k, .36), (R*.98*k, .36), (R*.98*k, .10)], n, (c[0], c[1], z), "sand", name="balustrade", smooth=0, rz=rz)
    if h:
        ru_arcade(c, R*ri, z+.10, h, n, a0=a0, t=.18, op=op); cyl(R*ri*.72, h*.96, (c[0], c[1], z+.10), "dark", n, name="hall inside", rz=rz)
        if roof: lathe([((R*ri+.12)*k, 0), ((R*ri+.20)*k, .10), ((R*ri+.20)*k, .24), ((R*ri+.02)*k, .24), ((R*ri*.80)*k, .30), (0, .34)], n, (c[0], c[1], z+h+.10), "sand", name="hall roof", smooth=0, rz=rz); [crystal(.34, .10, tuple(pc(c, a0+(i+.5)*360/n, (R*ri+.12)*k, z+h+.32)), "sand", 4, name="pinnacle") for i in range(n)]
    if lamp: crystal(.60, .17, (c[0], c[1], z-1.20*q-.52), "sun", 6, name="sun-stone")
def silk(P, W, side=(1, 0, 0), ripple=.07, waves=2.5, cup=.16, m="silk", nu=6, nv=22, edge=True, ph=0.0):
    """Long flowing cloth along a curve. W = widths along it, side = its width direction (one, or one per end)."""
    S = [V(s).normalized() for s in (side if isinstance(side[0], (tuple, list, V)) else (side, side))]
    def f(u, v):
        p = spline(P, v); w = lerpw(W, v); s = S[0].lerp(S[-1], v).normalized(); t = (spline(P, min(1, v+.02)) - spline(P, max(0, v-.02))).normalized(); n = t.cross(s).normalized()
        if n.z < 0: n = -n
        return p + s*w*(u-.5) - n*cup*w*4*u*(1-u)*.5 + n*ripple*math.sin(6.283*(waves*v + .35*u) + ph)*min(1, v*3)
    sheet(f, nu, nv, m, .03, "silk", 50)
    if edge:
        for u in (0, 1): tube([f(u, v/nv) for v in range(nv+1)], .028, "trim", 4, "silk hem", cap=False)
def shade(A, B, C_, D_, sag=.35, folds=5, amp=.085, stripes=7, scallop=2, drop=.30, m=("silk", "silk2"), tail=.0, nv=14, ph=0.0):
    """Draped silk. A-B is the gathered high edge, D-C the wide low edge pinned at its corners (and scallop-1 points between)."""
    a, b, c, d = V(A), V(B), V(C_), V(D_); nu = stripes*4
    nn = (b-a).cross(d-a); nn = nn.normalized() if nn.length > 1e-6 else V((0, 0, 1)); nn = nn if nn.z > 0 else -nn
    def f(u, v):
        sc = abs(math.sin(math.pi*scallop*u)); w = v*(1 - .11*sc*v); p = a.lerp(b, u).lerp(d.lerp(c, u), w)
        p.z -= sag*math.sin(math.pi*min(1, w))**.8*(.55 + .45*math.sin(math.pi*u)) + drop*sc*v**5
        g = (v*(1.15-v)*2.6)**.8 if v < 1.15 else 0; return p + nn*amp*math.sin(6.2832*folds*u + ph + 1.3*v)*min(1, g)
    for i in range(stripes): sheet(lambda u, v, i=i: f((i+u)/stripes, v), 4, nv, m[i % 2], .025, "silk canopy", 60)
    tube([f(i/(nu), 1) for i in range(nu+1)], .035, "trim", 5, "hem rope", cap=False); [tube([f(u, j/nv) for j in range(nv+1)], .022, "trim", 4, "side hem", cap=False) for u in (0, 1)]
    if tail:
        for i in range(scallop+1): p = f(i/scallop*.999, 1); silk([tuple(p), tuple(p + V((.05, -.02, -.35*tail))), tuple(p + V((-.06, .05, -.75*tail))), tuple(p + V((.04, .02, -1.1*tail)))], [.16, .24, .20, .05], (.7, -.7, 0), .02, 1, m=m[0], nu=2, nv=8, edge=False)
def palm(p, h=3.2, lean=(.4, .1), seed=0, s=1.0):
    R = random.Random(seed); q = [V(p), V(p) + V((lean[0]*.25, lean[1]*.25, h*.4)), V(p) + V((lean[0], lean[1], h))]; path(q, [.17*s, .10*s], "wood", 7, 8, "palm trunk"); t = q[-1]
    for i in range(9):
        a = i*40 + R.uniform(-9, 9); L = s*R.uniform(1.0, 1.3); d = R.uniform(.55, .95); P = [t, t + V((C(a)*L*.45, Sn(a)*L*.45, .30*s)), t + V((C(a)*L*.95, Sn(a)*L*.95, .02*s)), t + V((C(a)*L*1.2, Sn(a)*L*1.2, -d*s*.62))]
        silk(P, [.10*s, .34*s, .30*s, .03*s], (-Sn(a), C(a), 0), 0, 0, -.35, "leaf", 2, 7, False)
def jar(p, h=.55): lathe([(.06*h/.5, 0), (.22*h/.5, .30*h), (.24*h/.5, .52*h), (.10*h/.5, .80*h), (.13*h/.5, .95*h), (.09*h/.5, h)], 10, p, "sand", name="jar")
def stall(p, rz=0, w=1.7, seed=0, cloth=True):
    R = random.Random(seed); q = lambda x, y, z: ctx_p(p, rz, (x, y, z)); box(w, .55, .72, q(0, 0, 0), "wood", .02, "counter", rz=rz); box(w+.1, .65, .06, q(0, 0, .72), "trim", .01, "counter top", rz=rz)
    for i in range(4): x = -w/2+.25+i*(w-.5)/3; [jar(q(x, 0, .78), R.uniform(.28, .42)), box(.30, .30, R.uniform(.16, .30), q(x, 0, .78), "board", .02, "goods", rz=rz+R.uniform(-20, 20))][i % 2:] and None
    if cloth: [cyl(.045, 2.15 - .35*(y < 0), q(x, y, 0), "wood", 6, name="stall pole") for x in (-w/2, w/2) for y in (-.62, .42)]; shade(q(-w/2-.1, .45, 2.2), q(w/2+.1, .45, 2.2), q(w/2+.1, -.72, 1.8), q(-w/2-.1, -.72, 1.8), .10, 2, .03, 5, 2, .14, nv=5)
def wagon(p, rz=0):
    q = lambda x, y, z: ctx_p(p, rz, (x, y, z)); box(1.0, 1.9, .38, q(0, 0, .55), "wood", .03, "wagon bed", rz=rz)
    for x in (-.60, .60):
        for y in (-.62, .62): T = at(q(x, y, .45), rz=rz, ry=90); annulus(None, .45, .33, .09, T, "wood", name="wagon wheel"); [box(.05, .80, .05, (0, 0, 0), "wood", 0, "spoke").__setattr__("matrix_world", ctx["T"] @ T @ Matrix.Rotation(D(a), 4, "Z") @ Matrix.Translation((0, 0, -.025))) for a in (0, 60, 120)]
    sheet(lambda u, v: V(q((2*u-1)*.56*1.0, -.95+1.9*v, .93 + .85*math.sin(math.pi*u)**.6)), 10, 4, "silk", .04, "wagon cover")

# ── Feraldis ──
def dark_wall(a, b, z0, z1, t=.62, batter=.05, seed=0, cell=(.92, .62), top=None, core=True):
    """Rough black masonry from a to b, outer face on the right."""
    L = (V((*b, 0))-V((*a, 0))).length; masonry(straight(a, b, t, batter, z1-z0, z0), L, z1-z0, seed=seed, cell=cell, top=top, t=t, m="drock", rough=.07, bevel=0, name="dark block")
    if core: c, L2, rz = seg(a, b); box(L2-.06, t*.62, z1-z0-.10, (c.x, c.y, z0), "drock", 0, "wall core", rz=rz)
def dark_tower(c, w, d, z0, z1, batter=.06, seed=0, cell=(1.0, .68), corner="dtim"):
    """Battered square mass in black masonry, corners held by iron-shod timber."""
    x, y = w/2, d/2; P = [(c[0]-x, c[1]-y), (c[0]+x, c[1]-y), (c[0]+x, c[1]+y), (c[0]-x, c[1]+y)]; H = z1-z0
    for i in range(4): a, b = P[i], P[(i+1) % 4]; dark_wall(a, b, z0, z1, .55, batter, seed+i*7, cell, core=False)
    frus(w-.5, d-.5, w-.5-2*batter*H, d-.5-2*batter*H, H-.04, (c[0], c[1], z0), "drock", 0, "tower core")
    if corner:
        for i, (px, py) in enumerate(P):
            sx, sy = (1 if px > c[0] else -1), (1 if py > c[1] else -1); k = batter*H; a = V((px-sx*.02, py-sy*.02, z0)); b = V((px-sx*(.02+k), py-sy*(.02+k), z1+.12)); tube([a, b], .24, corner, 4, "corner timber", smooth=0)
            for t in (.18, .52, .86): q = a.lerp(b, t); box(.44, .44, .16, tuple(q), "iron", .02, "iron shoe")
def beam3(a, b, w=.30, m="dtim", n=4, name="timber"): tube([a, b], w*.70, m, n, name, smooth=0)
def bigwheel(c, R, w, ax=0, spokes=8, paddles=14, m="dtim", spikes=True, blood=True):
    """Undershot mill wheel; its axle runs along local X (turned by ax round Z)."""
    B = at(c, rz=ax); T = lambda x: B @ at((x, 0, 0), ry=90)
    for x in (-w/2, w/2):
        annulus(None, R, R-.30, .15, T(x), m, n=32, name="wheel rim"); annulus(None, R*.52, R*.52-.14, .11, T(x), "iron", n=24, name="inner hoop")
        for i in range(spokes): a = i*360/spokes; p, q = B @ V((x, .22*C(a), .22*Sn(a))), B @ V((x, (R-.12)*C(a), (R-.12)*Sn(a))); beam3(p, q, .19)
    tube([B @ V((-w/2-.45, 0, 0)), B @ V((w/2+.45, 0, 0))], .17, "iron", 10, "axle"); tube([B @ V((-w/2-.10, 0, 0)), B @ V((w/2+.10, 0, 0))], .36, "iron", 10, "hub", smooth=0)
    for i in range(paddles):
        a = (i+.5)*360/paddles; o = box(w+.10, .62, .07, (0, 0, 0), m, .01, "paddle"); o.matrix_world = ctx["T"] @ B @ Matrix.Rotation(D(a), 4, "X") @ Matrix.Translation((0, R-.02, 0))
        if spikes: [spike(B @ V((x, (R+.02)*C(a+180/paddles), (R+.02)*Sn(a+180/paddles))), (B.to_3x3() @ V((0, C(a+180/paddles), Sn(a+180/paddles)))), .36, .06) for x in (-w/2, w/2)]
    if blood: [box(w-.05, .30, .05, (0, 0, 0), "blood", 0, "blood in paddle").__setattr__("matrix_world", ctx["T"] @ B @ Matrix.Rotation(D((i+.5)*360/paddles), 4, "X") @ Matrix.Translation((0, R-.06, .055))) for i in range(paddles) if 20 < (i+.5)*360/paddles % 360 < 175]
def bellows(p, L, W, H, rz=0, rx=0, pleats=5):
    """Giant forge bellows. Local: nozzle at the origin pointing +Y, body behind it, mouth opening upwards. Returns the lever tip."""
    T = at(p, rz=rz, rx=rx); old = ctx["T"]; ctx["T"] = old @ T; th = math.atan2(H, L); plan = [(-.10, 0), (.10, 0), (.26, -.12), (.42, -.34), (.50, -.62), (.47, -.86), (.36, -.97), (.16, -1.0), (-.16, -1.0), (-.36, -.97), (-.47, -.86), (-.50, -.62), (-.42, -.34), (-.26, -.12)]
    def rg(a, s, z=0): return [V((x*W*s, y*L*(s if y < -.05 else 1)*math.cos(a), z - y*L*(s if y < -.05 else 1)*math.sin(a))) for x, y in plan]
    n = 2*pleats; loft([rg(th*i/n, 1.0 if i % 2 == 0 else .86, .10) for i in range(n+1)], "hide", smooth=0, name="leather pleats")
    for i in range(2, n, 2): q = rg(th*i/n, 1.012, .10); tube(q[2:-2], .040, "iron", 4, "fold rib", cap=False, smooth=0)
    for a, z, s in ((0, -.04, 1.07), (th, .10, 1.07)):
        lo = rg(a, s, z); up = [q + V((0, math.sin(a)*.15, math.cos(a)*.15)) for q in lo]; m = len(lo); obj("bellows board", lo + up, [tuple(range(m)), tuple(reversed(range(m, 2*m)))] + [(i, (i+1) % m, m+(i+1) % m, m+i) for i in range(m)], "dtim", 0, .02)
        if a: pa = [q + V((0, math.sin(a)*.163, math.cos(a)*.163)) for q in rg(a, .95, z)]; obj("painted board", pa, [tuple(range(m))], "player", 0, 0)
        tube(up + [up[0]], .045, "iron", 4, "board edge", cap=False, smooth=0)
    for y, w_ in ((-.30, .40), (-.60, .50), (-.86, .47)): x = W*w_*1.02; q = V((0, y*L*1.07*math.cos(th) + math.sin(th)*.16, .10 + .16*math.cos(th) - y*L*1.07*math.sin(th))); tube([q - V((x, 0, 0)), q + V((x, 0, 0))], .06, "iron", 4, "iron strap", smooth=0)
    tube([V((0, -.15, .06)), V((0, .22, .05)), V((0, .80, -.02))], [.24, .19, .11], "iron", 10, "nozzle"); e = V((0, -L*1.05*math.cos(th) + .1*math.sin(th), .22 + L*1.05*math.sin(th))); d = V((0, -math.cos(th), math.sin(th))); tube([e + d*-.9, e + d*.62], .10, "dtim", 6, "lever", smooth=0); tube([e + d*.40, e + d*.56], .14, "iron", 6, "lever shoe", smooth=0); ctx["T"] = old
    return ctx["T"] @ T @ (e + d*.48)
def war_banner(p, w, h, rz=0, seed=0):
    """Heavy cloth on an iron bar, torn along the foot, marked with the old stone's ring. p = middle of the bar, cloth faces local -Y."""
    G = random.Random(seed); old = ctx["T"]; ctx["T"] = old @ at(p, rz=rz); tube([(-w*.62, 0, 0), (w*.62, 0, 0)], .055, "iron", 6, "banner bar", smooth=0); [spike((s*w*.62, 0, 0), (s, 0, 0), .20, .06) for s in (-1, 1)]; tear = [G.uniform(-.05, .16) + (.10 if i % 2 else 0) for i in range(13)]; ph = G.uniform(0, 6)
    y = lambda u, v: -.07 - .05*math.sin(6.283*1.6*u + ph)*min(1, v*2.2) - .05*v
    def f(u, v): j = min(11, int(u*12)); t = tear[j] + (tear[j+1]-tear[j])*(u*12-j); return V(((u-.5)*w*(1 - .05*v), y(u, v), -.02 - (h - t*v**3)*v))
    sheet(f, 12, 8, "player", .025, "war banner", 40); q = h*.42
    ring_ = [V((math.cos(a)*w*.27, y(.5 + math.cos(a)*.27, .42) - .025, -q + math.sin(a)*w*.27)) for a in [i*6.2832/18 for i in range(16)]]; tube(ring_, .038, "drock", 4, "ring mark", smooth=0); cyl(.075, .03, (0, y(.5, .42)-.02, -q), "drock", 10, name="ring mark"); ctx["T"] = old
def drape(P, w, side, seed=0, mark=True):
    """Clan cloth thrown over a beam: follows the profile P (points across the beam), w wide along `side`, torn at both ends."""
    G = random.Random(seed); s = V(side).normalized(); Q = [V(p) for p in P]; L = [0]; [L.append(L[-1] + (b-a).length) for a, b in zip(Q, Q[1:])]; tear = [G.uniform(0, .20) for _ in range(11)]; ph = G.uniform(0, 6)
    def at_len(l):
        l = max(0, min(L[-1], l)); i = max(j for j in range(len(L)-1) if L[j] <= l + 1e-9); t = (l-L[i])/max(1e-6, L[i+1]-L[i]); return Q[i].lerp(Q[i+1], t)
    def f(u, v): j = min(9, int(u*10)); t = tear[j] + (tear[j+1]-tear[j])*(u*10-j); l = t*.6 + (L[-1] - t*1.3)*v; p = at_len(l); e = min(v, 1-v); d = (at_len(l+.03) - at_len(l-.03)); d = d.normalized() if d.length else V((0, 0, 1)); n = d.cross(s).normalized(); n = n if n.z > -.2 else -n; return p + s*w*(u-.5)*(1 - .06*abs(2*v-1)) + n*(.035 + .030*math.sin(6.283*1.7*u + ph)*(1 if e < .30 else .35))
    sheet(f, 10, 18, "player", .025, "clan cloth", 40)
def chain(a, b, s=.16):
    a, b = V(a), V(b); L = (b-a).length; d = (b-a)/L; n = max(2, round(L/s)); u = d.cross(V((0, 0, 1))) if abs(d.z) < .9 else V((1, 0, 0)); u.normalize(); w = d.cross(u).normalized()
    for i in range(n): p = a.lerp(b, (i+.5)/n); e = u if i % 2 else w; tube([p - d*s*.62, p - d*s*.30 + e*.050, p + d*s*.30 + e*.050, p + d*s*.62, p + d*s*.30 - e*.050, p - d*s*.30 - e*.050, p - d*s*.62], .020, "iron", 4, "link", cap=False)
def cage(p, h=1.15, r=.34, hang=.7, lit=True):
    """Empty gibbet cage on a chain; p = where the chain is fixed."""
    z = p[2]-hang; top = V((p[0], p[1], z)); chain(p, tuple(top)); lathe([(.05, 0), (.10, -.05), (r*1.04, -.30), (r*1.04, -.36)], 8, tuple(top), "iron", name="cage cap", smooth=0)
    for i in range(8): a = i*45; tube([pc(p, a, r, z-.32), pc(p, a, r*1.10, z-.32-h*.5), pc(p, a, r*.92, z-.32-h)], .026, "iron", 4, "bar")
    for q in (.33, .66): torus((p[0], p[1], z-.32-h*q), r*1.07, .028, m="iron", n=16, k=4)
    lathe([(r*.98, 0), (r*1.02, .07)], 8, (p[0], p[1], z-.36-h), "iron", name="cage floor", smooth=0); [spike((p[0], p[1], z-.36-h), (0, 0, -1), .30, .05)]
def gallows(p, h, reach, rz, w=.26): q = lambda x, y, z: ctx_p(p, rz, (x, y, z)); beam3(q(0, 0, 0), q(0, 0, h), w); beam3(q(0, -.35, h-.12), q(0, reach, h-.12), w*.85); beam3(q(0, 0, h-1.0), q(0, reach*.62, h-.16), w*.7); return q(0, reach-.10, h-.26)
def rib(c, a, P, w=(.24, .06), m="dtim", flat=1.0):
    """Ship's rib: P = (radius, height) points."""
    tube([pc(c, a, spline([(r, 0, z) for r, z in P], i/14).x, spline([(r, 0, z) for r, z in P], i/14).z) for i in range(15)], [w[0] + (w[1]-w[0])*(i/14)**1.6 for i in range(15)], m, 5, "rib", smooth=0, flat=flat, up=(-Sn(a), C(a), 0))
def gutter(P, w=.24, m="iron", g="hot"):
    """Open channel of running blood."""
    for p, q in zip(P, P[1:]): p, q = V(p), V(q); d = (q-p).normalized(); s = d.cross(V((0, 0, 1))); s = s.normalized() if s.length > .1 else V((0, 1, 0)); tube([p, q], w*.62, m, 4, "gutter", smooth=0, up=tuple(s.cross(d))); off = s.cross(d)*w*.34; tube([p+off, q+off], w*.40, g, 4, "blood", smooth=0, up=tuple(s.cross(d)))
def maw(p, w, h, rz=0, teeth=5, g="blood", frame="drock", deep=.20):
    """Furnace mouth: heavy jamb stones, iron teeth, fire behind."""
    q = lambda x, y, z: ctx_p(p, rz, (x, y, z)); box(w, .10, h, q(0, .02, 0), g, 0, "fire behind", rz=rz)
    for s in (-1, 1): frus(.42, .50, .36, .44, h+.10, q(s*(w/2+.16), -deep*.4, 0), frame, .04, "jamb", rz=rz)
    slab([(-w/2-.42, 0), (w/2+.42, 0), (w/2+.20, .42), (0, .62), (-w/2-.20, .42)], .56, at(q(0, -deep*.4, h), rz=rz), frame, .04, "lintel")
    for i in range(teeth): x = (i+.5)/teeth*w - w/2; spike(q(x, -deep, h+.02), (0, 0, -1), h*.52, .085); spike(q(x + w/teeth*.5*(i < teeth-1), -deep, -.02), (0, 0, 1), h*.40, .085) if i < teeth-1 else None
    box(w, .10, .10, q(0, -deep, h*.98), "iron", .01, "grate bar", rz=rz)
def cauldron(c, z, R, h, fill="blood"):
    lathe([(R*.30, 0), (R*.72, h*.12), (R*.98, h*.42), (R*1.04, h*.78), (R*1.16, h*.92), (R*1.16, h), (R*.96, h), (R*.92, h*.84)], 16, (c[0], c[1], z), "iron", name="cauldron", smooth=30); cyl(R*.95, .05, (c[0], c[1], z+h*.86), fill, 20, name="surface")
    for i in range(8): a = i*45; tube([pc(c, a, R*1.0, z+h*.30), pc(c, a, R*1.10, z+h*.74)], .05, "metal", 4, "stave", smooth=0)
def heart(c, z, R, tall=1.15):
    """Iron-plated furnace heart; the fire shows through its seams."""
    pr = [(0, -1.0), (.42, -.86), (.80, -.52), (1.0, -.05), (.94, .42), (.66, .78), (.30, .96), (0, 1.0)]; lathe([(x*R*.93, y*R*tall) for x, y in pr], 20, (c[0], c[1], z), "blood", name="heart fire", smooth=60)
    for i in range(8):
        a = i*45; k = 15.5
        def f(u, v, a=a): x, y = spline([(px, 0, py) for px, py in pr], .05+.90*v).x, spline([(px, 0, py) for px, py in pr], .05+.90*v).z; b = a + (2*u-1)*k; return V((c[0] + x*R*1.02*C(b), c[1] + x*R*1.02*Sn(b), z + y*R*tall))
        sheet(f, 3, 9, "iron", .07, "heart plate", 25, off=1)
    for y in (-.35, .30): torus((c[0], c[1], z+y*R*tall), R*1.07*(1.0 if y > 0 else .95), .07, m="metal", n=24, k=5)
def hoarding(a, b, z, h=1.25, out=.42, roof=True, seed=0):
    """Overhanging timber gallery on struts, for dropping things on people."""
    c, L, rz = seg(a, b); q = lambda x, y, k: ctx_p((c.x, c.y, 0), rz, (x, y, k)); box(L, out+.40, .10, q(0, -out/2+.10, z), "dtim", .01, "gallery floor", rz=rz); R = random.Random(seed); n = max(2, round(L/.34))
    for i in range(n): box(L/n*.92, .08, h*R.uniform(.86, 1.06), q(-L/2 + (i+.5)*L/n, -out, z+.08), "dtim", 0, "gallery plank", rz=rz)
    for i in range(max(2, round(L/1.3))+1): x = -L/2 + i*L/max(2, round(L/1.3)); beam3(q(x*.96, .10, z-.75), q(x*.96, -out+.02, z+.02), .17); beam3(q(x*.96, -out-.03, z-.05), q(x*.96, -out-.03, z+h+.12), .15)
    if roof: sheet(lambda u, v: V(q((u-.5)*(L+.24), -out-.26 + (out+.95)*v, z+h+.02 + .62*v)), 2, 3, "slate", .09, "gallery roof", 0)

def spine(c, a, P, w=(.34, .10), m="dtim", n=9):
    """The back of the chest: one thick curved timber with iron vertebrae."""
    Q = [spline([(r, 0, z) for r, z in P], i/18) for i in range(19)]; W = [pc(c, a, q.x, q.z) for q in Q]; tube(W, [w[0] + (w[1]-w[0])*(i/18)**1.5 for i in range(19)], m, 6, "spine", smooth=0, up=(-Sn(a), C(a), 0))
    for i in range(1, n): j = round(i/n*18); d = (W[min(18, j+1)]-W[max(0, j-1)]).normalized(); s_ = V((-Sn(a), C(a), 0)); o = d.cross(s_).normalized(); o = o if o.dot(V((C(a), Sn(a), .4))) > 0 else -o; r = w[0] + (w[1]-w[0])*(j/18)**1.5; tube([W[j]-d*.11, W[j]+d*.11], r*1.28, "iron", 6, "vertebra", smooth=0); spike(W[j]+o*r*.9, tuple(o + V((0, 0, .5))), .62*(1.15-j/24), .10)
def side_rib(c, a, z, R, span=128, drop=.55, w=(.17, .03), m="dtim", bulge=.16):
    """A pair of ribs springing from the spine at angle a and curling forward round the heart."""
    for s in (-1, 1):
        P = [pc(c, a + s*span*t, R*(1 + bulge*math.sin(math.pi*t) - .16*t), z - drop*t**1.4 + .16*math.sin(math.pi*t)) for t in [i/16 for i in range(17)]]; tube(P, [w[0] + (w[1]-w[0])*(i/16)**1.7 for i in range(17)], m, 5, "rib", smooth=0, up=(0, 0, 1)); q = P[4]; d = (P[5]-P[3]).normalized(); tube([q-d*.08, q+d*.08], w[0]*1.35, "iron", 5, "rib strap", smooth=0)
def brazier(p, s=1.0, g="fire"): lathe([(.10*s, 0), (.14*s, .30*s), (.40*s, .46*s), (.46*s, .68*s), (.38*s, .68*s)], 8, p, "iron", name="brazier", smooth=0); [crystal(h*s, .17*s, (p[0]+x*s, p[1]+y*s, p[2]+.50*s), g, 5, name="flame") for x, y, h in ((0, 0, .85), (.16, .06, .55), (-.13, .10, .60), (.02, -.17, .50))]
def slit(p, rz, w=.17, h=.60, g="blood"): box(w, .10, h, p, g, 0, "lit slit", rz=rz)
def rubble_merlons(a, b, z, seed=0, w=.62, h=.62, t=.50, step=1.05):
    R = random.Random(seed); c, L, rz = seg(a, b); n = max(1, round(L/step))
    for i in range(n): q = ctx_p((c.x, c.y, 0), rz, ((i+.5)/n*L - L/2, 0, 0)); hull([(x*w/2*R.uniform(.85, 1.1), y*t/2, k*h*R.uniform(.85, 1.15)) for x in (-1, 1) for y in (-1, 1) for k in (0, 1)], "drock", "rough merlon", at((q[0], q[1], z-.04), rz=rz+R.uniform(-4, 4)), bevel=.03, wear=0)
