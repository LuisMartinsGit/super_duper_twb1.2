"""Culture kits for the blockouts: Age 0, Alanthor, Runai, Feraldis."""
from mega import *
from mega import mat as _m
P3 = lambda x, y, z=0.0: V((x, y, z))
def seg(a, b): a, b = V((a[0], a[1], 0)), V((b[0], b[1], 0)); d = b-a; return (a+b)/2, d.length, math.degrees(math.atan2(d.y, d.x))
def sheet(fn, nu, nv, m, thick=.05, name="sheet", smooth=40, off=0):
    v = [fn(i/nu, j/nv) for j in range(nv+1) for i in range(nu+1)]; w = nu+1
    return obj(name, v, [(j*w+i, j*w+i+1, (j+1)*w+i+1, (j+1)*w+i) for j in range(nv) for i in range(nu)], m, smooth, solid=thick, off=off)

# ── Alanthor: white walls, battlements, curved tile roofs, crystal ──
def al_panel(a, b, z0, z1, t=.34, slits=2, foot=.45, m="wall"):
    c, L, rz = seg(a, b); box(L, t, z1-z0, (c.x, c.y, z0), m, .01, "wall panel", rz=rz)
    if foot: frus(L, t+.22, L, t+.10, foot, (c.x, c.y, z0), "stone", .02, "footing", rz=rz)
    for i in range(slits): q = ctx_p((c.x, c.y, 0), rz, ((i+.5)/slits*L - L/2, 0, 0)); box(.17, t+.05, min(.85, (z1-z0)*.34), (q[0], q[1], z0 + (z1-z0)*.50), "dark", 0, "arrow slit", rz=rz)
def al_battle(a, b, z, t=.80, h=.30, mer=.46, step=.92, ends=True, m="wall"):
    """Walkway with merlons on the outer edge (right-hand side of a->b)."""
    c, L, rz = seg(a, b); box(L, t, h, (c.x, c.y, z), "trim", .02, "walkway", rz=rz); n = max(2, round(L/step)); w = L/n*.56
    for i in range(n): x = (i+.5)/n*L - L/2; q = ctx_p((c.x, c.y, 0), rz, (x, -t/2+.15, 0)); box(w, .30, mer, (q[0], q[1], z+h), m, .015, "merlon", rz=rz)
def al_merlons(a, b, z, off=0.0, w=.50, h=.44, t=.30, step=1.0, m="wall"):
    """Bare merlons standing straight on old stone; off moves them outwards (right of a->b)."""
    c, L, rz = seg(a, b); n = max(1, round(L/step))
    for i in range(n): q = ctx_p((c.x, c.y, 0), rz, ((i+.5)/n*L - L/2, -off, 0)); box(w, t, h+.10, (q[0], q[1], z-.10), m, .015, "merlon", rz=rz); box(w+.08, t+.08, .07, (q[0], q[1], z+h), "trim", .01, "merlon cap", rz=rz)
def al_storey(c, w, d, z0, z1, n=3, posts=True):
    box(w, d, z1-z0, (c[0], c[1], z0), "wall", .01, "storey"); box(w+.10, d+.10, .13, (c[0], c[1], z0), "trim", .01, "sill")
    if posts:
        for sx in (-1, 1):
            for sy in (-1, 1): box(.17, .17, z1-z0, (c[0]+sx*(w/2), c[1]+sy*(d/2), z0), "wood", .01, "corner post")
    H = z1-z0
    for i in range(n):
        x = (i+.5)/n*w - w/2; y = (i+.5)/n*d - d/2
        for s in (-1, 1): box(w/n*.42, .06, H*.42, (c[0]+x, c[1]+s*d/2, z0+H*.34), "dark", 0, "window"); box(.06, d/n*.42, H*.42, (c[0]+s*w/2, c[1]+y, z0+H*.34), "dark", 0, "window")
def al_roof(c, a, b, ra, rb, z0, z1, up=.34, **k): hip_roof(a, b, ra, rb, z0, z1, c, k=.44, up=up, flare=.10, ribs=.42, thick=.10, **k)
def al_base(c, w, d, z0, z1, m="stone"): frus(w, d, w*.86, d*.86, z1-z0, (c[0], c[1], z0), m, .04, "battered base")
def al_turret(c, s, z0, z1, r=None, rh=1.25, fin="trim"):
    r = r or s*.5 + .42; frus(s*.80, s*.80, s*1.06, s*1.06, .34, (c[0], c[1], z0), "trim", .02, "corbel"); al_storey(c, s, s, z0+.34, z1, 2)
    al_roof(c, r, r, .03, .03, z1-.04, z1+rh, up=.26, fin=False)
    if fin == "crystal": crystal(.85, .17, (c[0], c[1], z1+rh-.05))
    else: lathe([(.12, 0), (.07, .16), (.12, .24), (.05, .42), (0, .62)], 8, (c[0], c[1], z1+rh-.03), "trim", name="finial")
def al_round(c, r, z0, z1, roof=True, rh=1.3, fin="trim", over=.42):
    """Round turret with a flared cone roof."""
    lathe([(r*.92, 0), (r*1.0, .22), (r, z1-z0)], 16, (c[0], c[1], z0), "wall", name="round turret"); lathe([(r*1.10, 0), (r*1.10, .14)], 16, (c[0], c[1], z0+.18), "trim", name="band")
    for i in range(8): a = i*45+22; box(.16, .08, .55, (c[0]+r*math.cos(D(a)), c[1]+r*math.sin(D(a)), z0+(z1-z0)*.45), "dark", 0, "slit", rz=a+90)
    R = r+over; lathe([(R+.06, .14), (R, 0), (R*.80, .13*rh), (R*.55, .34*rh), (R*.30, .64*rh), (R*.08, rh)], 16, (c[0], c[1], z1-.03), "roof", name="cone roof", smooth=50)
    if fin == "crystal": crystal(.85, .17, (c[0], c[1], z1+rh-.10))
    else: lathe([(.12, 0), (.07, .16), (.12, .24), (.05, .42), (0, .62)], 8, (c[0], c[1], z1+rh-.08), "trim", name="finial")
def hoop(c, r, t=.055, tilt=0, rz=0, m="brass", n=36):
    T = at(c, rz=rz, rx=tilt); tube([T @ V((r*math.cos(2*math.pi*i/n), 0, r*math.sin(2*math.pi*i/n))) for i in range(n+1)], t, m, 6, "ring", cap=False)
def round_poly(w, h, W, H, n=10):
    r = w/2; hs = h-r; arc = [(-r*math.cos(math.pi*i/n), hs + r*math.sin(math.pi*i/n)) for i in range(n+1)]; return [(-W/2, 0), (-r, 0)] + arc + [(r, 0), (W/2, 0), (W/2, H), (-W/2, H)]
def al_arcade(a, b, z0, z1, n=1, t=.40, open_=.66, hh=.82, slit=True, m="wall"):
    """Roman blind arches: n round-arched bays with a recessed wall and an arrow slit."""
    c, L, rz = seg(a, b); W, H = L/n, z1-z0; q = ctx_p((c.x, c.y, 0), rz, (0, t*.36, 0)); box(L, t*.4, H, (q[0], q[1], z0), "stone", .0, "recess", rz=rz)
    for i in range(n):
        q = ctx_p((c.x, c.y, 0), rz, ((i+.5)*W - L/2, 0, 0)); slab(round_poly(W*open_, H*hh, W-.01, H), t, at((q[0], q[1], z0), rz=rz), m, .012, "arch", 40)
        if slit: q = ctx_p((c.x, c.y, 0), rz, ((i+.5)*W - L/2, t*.10, 0)); box(.18, .10, H*.32, (q[0], q[1], z0+H*.28), "dark", 0, "arrow slit", rz=rz)
def al_peristyle(c, w, d, z0, z1, nx=4, ny=4, r=.13, inner=.62):
    """Marble colonnade round a dark cella: the Roman storey."""
    box(w*inner, d*inner, z1-z0, (c[0], c[1], z0), "stone", .01, "cella"); box(w+.42, d+.42, .16, (c[0], c[1], z0-.02), "trim", .02, "stylobate"); box(w+.34, d+.34, .26, (c[0], c[1], z1-.26), "wall", .02, "entablature")
    for i in range(nx):
        for sy in (-1, 1): column((c[0]-w/2+w*i/(nx-1), c[1]+sy*d/2, z0+.12), z1-z0-.36, r, "wall", 10)
    for i in range(1, ny-1):
        for sx in (-1, 1): column((c[0]+sx*w/2, c[1]-d/2+d*i/(ny-1), z0+.12), z1-z0-.36, r, "wall", 10)
def al_pediment(p, w, h, depth, rz=0, disc=True):
    """Triangular temple front with a little curved roof running back into the big one."""
    q = lambda x, y, z: ctx_p(p, rz, (x, y, z)); slab([(-w/2, 0), (w/2, 0), (0, h)], .16, at(p, rz=rz), "wall", .01, "pediment")
    for s in (-1, 1): tube([q(s*(w/2+.24), -.10, -.04), q(s*w*.30, -.10, h*.36), q(0, -.10, h+.08)], [.085, .10, .10], "trim", 6, "raking cornice")
    hw = w/2+.20; f = lambda u, v: V(q((2*u-1)*hw, -.16 + (depth+.16)*v, (h+.06)*(1-abs(2*u-1)**.86) + .04)); sheet(f, 8, 2, "roof", .09, "gable roof", 25, off=0); box(w+.5, .22, .14, q(0, 0, -.12), "trim", .01, "cornice", rz=rz)
    if disc: lathe([(h*.27, 0), (h*.27, .07), (h*.18, .10), (0, .10)], 12, T=at(q(0, -.08, h*.36), rz=rz, rx=90), m="brass", name="seal")
def merlon_ring(c, r, z, n=14, h=.44, w=None, th=.30, foot=.26):
    w = w or 2*math.pi*r/n*.55; lathe([(r-.16, -.42), (r+.20, -.02), (r+.20, foot), (r-.55, foot)], 32, (c[0], c[1], z), "trim", name="corbel ring")
    for i in range(n): a = i*360/n; box(w, th, h, (c[0]+r*math.cos(D(a)), c[1]+r*math.sin(D(a)), z+foot), "wall", .015, "merlon", rz=a+90)
def al_drum(c, prof, slits=0, z=None, m="wall"):
    lathe(prof, 36, (c[0], c[1], 0), m, name="new masonry", smooth=40)
def hip(c, a, b, ra, rb, z0, z1, up=.34, **k): al_roof(c, a, b, ra, rb, z0, z1, up=up, **k)
def al_crest(p, s=1.0, rz=-45):
    """Big crystal turning in two brass rings: the level 3 crown."""
    lathe([(.34*s, 0), (.26*s, .12*s), (.12*s, .30*s), (.16*s, .42*s), (.05*s, .50*s)], 8, p, "brass", name="crest foot"); c = (p[0], p[1], p[2]+1.14*s)
    crystal(1.45*s, .27*s, (p[0], p[1], p[2]+.42*s)); hoop(c, .74*s, .055*s, 0, rz); hoop(c, .62*s, .04*s, 62, rz+25)
def al_door(p, w, h, rz=0): door(w, h, p, rz, .20, m="trim")

# ── Runai: open arches, ribbed domes, silk, balloons ──
def arch_poly(w, h, W, H, n=7, spring=None):
    hs = spring if spring is not None else h - w*.62; pts = [(-W/2, 0), (-w/2, 0)]
    f = lambda t: math.sin(D(72*t))/math.sin(D(72)); left = [(-w/2*(1-t) if t < 1 else 0, hs + (h-hs)*f(t)) for t in [i/n for i in range(n+1)]]
    left = [(-w/2*(1 - (i/n)**1.25), hs + (h-hs)*f(i/n)) for i in range(n+1)]
    return pts + left + [(-x, z) for x, z in reversed(left[:-1])] + [(w/2, 0), (W/2, 0), (W/2, H), (-W/2, H)]
def ru_arch(p, w, h, W, H, t=.34, rz=0, m="sand", trim=True):
    slab(arch_poly(w, h, W, H), t, at(p, rz=rz), m, .015, "arch", 40)
    if trim: q = ctx_p(p, rz, (0, 0, H)); box(W+.06, t+.14, .13, q, "trim", .015, "cornice", rz=rz)
def ru_arcade(c, r, z, h, n=8, m="sand", a0=22.5, t=.30, op=.62):
    W = 2*r*math.tan(math.pi/n)
    for i in range(n): a = a0 + i*360/n; ru_arch((c[0]+r*math.cos(D(a)), c[1]+r*math.sin(D(a)), z), W*op, h*.84, W+.03, h, t, a+90, m, False)
    k = 1/math.cos(math.pi/n); lathe([((r+t*.5+.16)*k, 0), ((r+t*.5+.16)*k, .16), ((r-.2)*k, .20)], n, (c[0], c[1], z+h-.02), "trim", name="cornice ring", rz=a0+180/n, smooth=0)
def ru_dome(c, r, z, tall=1.0, m="silver", ribs=10, fin=True):
    pr = [(1.0, 0), (1.07, .16), (1.085, .36), (1.02, .62), (.86, .88), (.62, 1.10), (.36, 1.27), (.14, 1.40), (.045, 1.50)]
    lathe([(x*r, y*r*tall) for x, y in pr], 24, (c[0], c[1], z), m, name="dome", smooth=50)
    for i in range(ribs): a = D(i*360/ribs + 9); tube([(c[0]+x*r*1.004*math.cos(a), c[1]+x*r*1.004*math.sin(a), z+y*r*tall) for x, y in pr], .028*r**.5, "trim", 5, "dome rib", cap=False)
    if fin: s = .34*r**.5; lathe([(.10*s, 0), (.34*s, .22*s), (.36*s, .50*s), (.12*s, .80*s), (.26*s, 1.0*s), (.08*s, 1.25*s), (0, 2.5*s)], 8, (c[0], c[1], z+1.46*r*tall), "brass", name="finial")
def ru_minaret(c, z, h, r=.40, base=True):
    if base: frus(r*3.0, r*3.0, r*2.5, r*2.5, .34, (c[0], c[1], z), "sand", .02, "minaret foot")
    lathe([(r*1.18, .2), (r*1.0, .7), (r*.84, h*.60), (r*1.0, h*.625), (r*1.62, h*.655), (r*1.62, h*.70), (r*1.42, h*.70), (r*1.42, h*.665), (r*.72, h*.665), (r*.66, h*.83), (r*1.02, h*.85)], 12, (c[0], c[1], z), "sand", name="minaret")
    ru_dome(c, r*.92, z+h*.85, 1.05, ribs=0)
def ru_awning(A, B, C, D_, sag=.35, m="silk", edge=.10, poles=(), thick=.035):
    a, b, c, d = V(A), V(B), V(C), V(D_)
    def f(u, v): p = a.lerp(b, u).lerp(d.lerp(c, u), v); p.z -= sag*16*u*(1-u)*v*(1-v)*.8 + edge*4*(u*(1-u)*(1 if v in (0, 1) else .5) + v*(1-v)*(1 if u in (0, 1) else .5))*.5; return p
    sheet(f, 8, 8, m, thick, "awning")
    for p in poles: q = V(p); cyl(.055, q.z+.25, (q.x, q.y, 0), "wood", 8, name="pole")
def ru_sail(A, B, C, sag=.25, m="silk"):
    a, b, c = V(A), V(B), V(C); cen = (a+b+c)/3
    def f(u, v): p = a.lerp(b, u).lerp(c, v); w = min((1-v)*min(u, 1-u)*2, 1); p = p.lerp(cen, .16*(4*u*(1-u))*(1-v)*(1 if v == 0 else .6)); p.z -= sag*4*v*(1-v)*4*u*(1-u); return p
    sheet(f, 8, 7, m, .035, "sail")
def ru_infill(p, w, H, op=.80, t=.36, rz=0, m="sand"):
    """Pointed arch that fills the top corners of an existing opening."""
    slab(arch_poly(w*op, H*.94, w, H), t, at(p, rz=rz), m, .015, "pointed infill", 40)
def ru_curtain(a, b, z0, z1, tie=.55, m="silk"):
    """Silk hung in an opening, gathered to both sides."""
    A, B = V((a[0], a[1], 0)), V((b[0], b[1], 0)); L = (B-A).length; n = V((B-A).y, -(B-A).x) if False else V(((B-A).y, -(B-A).x, 0)).normalized()
    for s in (0, 1):
        def f(u, v, s=s): w = L*.5*(1 - tie*math.sin(math.pi*min(1, v*1.15)*.5)); x = u*w; p = A.lerp(B, 0) + (B-A).normalized()*(x if s == 0 else L-x); return p + n*(.06*math.sin(u*14)) + V((0, 0, z1 - (z1-z0)*v))
        sheet(f, 10, 5, m, .03, "curtain")
def ru_kiosk(c, z, r=.82, h=1.55, n=6):
    lathe([(r+.24, 0), (r+.24, .14)], n*2, (c[0], c[1], z), "trim", name="kiosk floor"); ru_arcade(c, r, z+.12, h, n, t=.16, op=.70); ru_dome(c, r*.98, z+h+.24, 1.0, ribs=0)
def rope(a, b, sag=.0, r=.022, m="wood"):
    a, b = V(a), V(b); tube([a.lerp(b, i/6) - V((0, 0, sag*4*(i/6)*(1-i/6))) for i in range(7)], r, m, 5, "rope")
def ru_balloon(c, r, hang, m="silk", ribs=10, basket=True):
    pr = [(.10, -1.30), (.30, -1.06), (.66, -.62), (.92, -.14), (1.0, .26), (.94, .60), (.72, .88), (.38, 1.04), (.0, 1.09)]
    lathe([(x*r, y*r) for x, y in pr], 20, c, m, name="balloon", smooth=60)
    for i in range(ribs): a = D(i*360/ribs); tube([(c[0]+x*r*1.006*math.cos(a), c[1]+x*r*1.006*math.sin(a), c[2]+y*r) for x, y in pr], .022, "trim", 4, "gore", cap=False)
    lathe([(.14*r+.03, 0), (.14*r+.03, .10)], 10, (c[0], c[1], c[2]-1.32*r), "brass", name="mouth ring")
    if basket:
        z = c[2]-1.32*r-hang; lathe([(.26, 0), (.36, .10), (.34, .42), (.40, .46), (.30, .46)], 10, (c[0], c[1], z), "wood", name="basket")
        for i in range(4): a = D(45+i*90); rope((c[0]+.34*math.cos(a), c[1]+.34*math.sin(a), z+.44), (c[0]+.13*r*math.cos(a), c[1]+.13*r*math.sin(a), c[2]-1.28*r))
def ru_cap(c, z, s=.62): lathe([(s*1.05, 0), (s*1.05, .10), (s*.72, .14)], 12, (c[0], c[1], z), "trim", name="cap"); ru_dome(c, s*.70, z+.12, .95, ribs=0)

# ── Feraldis: steep timber halls, smokestacks, spikes, runestones ──
def fe_hall(T, L, w, z0, ze, zr, over=.50, rise=.55, prow=1.0, m="slate", door_=True, walls=True, ov=.55, ns=8, nl=10, prof=.42, back=True):
    """Local frame: ridge along Y, front gable at y=-L/2."""
    old = ctx["T"]; ctx["T"] = old @ T; hw, hl = w/2 + ov, L/2 + over
    drop = ov*(zr-ze)/(w/2)*.45; zt = lambda y: rise*abs(y/hl)**2.4
    def f(u, v): y = -hl + 2*hl*v; x = -hw + 2*hw*u; s = 1 - abs(x)/hw; return V((x, y, ze - drop + (zr-ze+drop)*((1-prof)*s + prof*s*s) + zt(y)*s))
    sheet(f, 2*ns, nl, m, .15, "steep roof", 25, off=1)
    for i in range(1, ns):
        for sg in (-1, 1):
            u = .5 + sg*i/(2*ns); pts = []
            for v in range(9): t = f(u+.02, v/8) - f(u-.02, v/8); nn = V((-t.z, 0, t.x)).normalized(); pts.append(f(u, v/8) + nn*(.155 if nn.z > 0 else -.155))
            tube(pts, .05, "board", 4, "shingle line", cap=False, smooth=0)
    e = 1 if rise else 0; tube([V((0, -hl-prow*.55, zr+rise+prow*.95*e)), V((0, -hl-prow*.42, zr+rise+prow*.50*e)), V((0, -hl-.05, zr+rise+.16))] + [f(.5, v/6) + V((0, 0, .17)) for v in range(1, 6)] + [V((0, hl+.05, zr+rise+.16)), V((0, hl+prow*.42, zr+rise+prow*.50*e)), V((0, hl+prow*.55, zr+rise+prow*.95*e))], [.02, .09, .14] + [.13]*5 + [.14, .09, .02], "wood", 7, "ridge beam")
    for sy, v in ((-1, 0), (1, 1)):
        for sg in (-1, 1):
            p = [f(.5 + sg*(.5 - .5*i/5), v) + V((0, 0, .10)) for i in range(6)]; d = (p[5]-p[4]).normalized(); tube([p[0]] + p[1:] + [p[5] + d*.55 + V((0, 0, .10)), p[5] + d*.95 + V((0, 0, .34))], [.09]*6 + [.08, .015], "wood", 6, "bargeboard")
    if walls:
        box(w, L-.30, ze-z0, (0, 0, z0), "board", .01, "hall wall")
        for sy in ((-1, 1) if back else (-1,)):
            pr = [(-w/2, z0), (w/2, z0)] + [(x*w/2, f(.5 + x*w/2/hw/2, .5).z - .04) for x in (1, .75, .5, .25, 0, -.25, -.5, -.75, -1)]; slab(pr, .16, at((0, sy*(L/2-.18), 0)), "board", .01, "gable")
        n = max(2, round(L/1.5))
        for i in range(n+1):
            for sg in (-1, 1): box(.20, .20, ze-z0+.10, (sg*w/2, -L/2+.2 + (L-.4)*i/n, z0), "wood", .02, "hall post")
    if door_:
        dw, dh = min(1.5, w*.42), min(2.3, (zr-z0)*.52); q = (0, -L/2+.06, z0); box(dw, .10, dh, q, "dark", 0, "door"); box(dw+.42, .20, .24, (0, -L/2+.03, z0+dh), "wood", .02, "door beam")
        for sg in (-1, 1): box(.22, .22, dh+.05, (sg*(dw/2+.10), -L/2+.03, z0), "wood", .02, "door post")
    ctx["T"] = old
def fe_stack(c, z0, h, r=.62, m="iron", spikes=7, glow=True, bands=3):
    lathe([(r*1.5, 0), (r*1.35, h*.12), (r*1.02, h*.24), (r*.80, h*.90), (r*1.06, h*.925), (r*1.06, h), (r*.80, h), (r*.72, h*.94)], 14, (c[0], c[1], z0), m, name="smokestack", smooth=40)
    for i in range(bands): z = h*(.34 + .22*i); q = r*(1.02 - .22*(z/h-.24)/.66); lathe([(q+.02, -.07), (q+.10, -.05), (q+.10, .05), (q+.02, .07)], 14, (c[0], c[1], z0+z), "metal", name="iron band")
    if glow: cyl(r*.72, .06, (c[0], c[1], z0+h*.945), "glow", 12, name="fire glow")
    for i in range(spikes): a = D(i*360/spikes + 12); spike((c[0]+r*1.0*math.cos(a), c[1]+r*1.0*math.sin(a), z0+h*.95), (math.cos(a)*.30, math.sin(a)*.30, 1), r*1.05, .06)
def spike(p, d, L, r=.08, m="iron", n=5):
    p, d = V(p), V(d).normalized(); tube([p, p+d*L*.55, p+d*L], [r, r*.62, .004], m, n, "spike", smooth=0)
def fe_palisade(a, b, h=2.2, z=0, seed=0, r=.15, lean=0):
    R = random.Random(seed+77); c, L, rz = seg(a, b); n = max(2, round(L/(r*2.05))); A, B = V((a[0], a[1], z)), V((b[0], b[1], z))
    for i in range(n): p = A.lerp(B, (i+.5)/n); q = h*R.uniform(.82, 1.12); lathe([(r*1.02, -.3), (r*.96, q-.42), (0, q)], 6, tuple(p), "wood", name="stake", rx=R.uniform(-3, 3), ry=R.uniform(-3, 3), rz=R.uniform(0, 60), smooth=0)
    q = (A+B)/2; box(L, .10, .12, (q.x, q.y, z+h*.62), "board", .01, "rail", rz=rz)
def fe_rune(p, h=2.6, w=1.0, rz=0, seed=0, glow=True):
    pr = [(-w*.46, 0), (w*.50, 0), (w*.47, h*.62), (w*.24, h*.93), (-w*.06, h), (-w*.38, h*.80), (-w*.50, h*.40)]; slab(pr, w*.30, at(p, rz=rz, rx=-3), "rune", .05, "runestone")
    if glow:
        for i, (x, z, l, a) in enumerate(((0, .30, .30, 8), (.12, .46, .20, -40), (-.10, .58, .22, 35), (.02, .70, .18, 0))): q = ctx_p(p, rz, (x*w, -w*.17, z*h)); box(.07, .05, l*h*.62, q, "glow", 0, "rune mark", rz=rz, ry=a)
def fe_horns(p, w, h, r=.24, rz=0, m="trim", lean=0):
    for s in (-1, 1): tube([ctx_p(p, rz, (s*w*(.5 + .30*math.sin(math.pi*t*.92) - .10*t), -lean*math.sin(math.pi*t*.5), h*t)) for t in [i/8 for i in range(9)]], [r*(1-(i/8)**1.4)+.012 for i in range(9)], m, 8, "horn")
def fe_pyre(p, s=1.0):
    for i in range(3): a = D(i*120+15); tube([V(p) + V((math.cos(a)*.42*s, math.sin(a)*.42*s, 0)), V(p) + V((math.cos(a)*.16*s, math.sin(a)*.16*s, .75*s))], .045*s, "iron", 5, "leg")
    lathe([(.14*s, 0), (.42*s, .18*s), (.48*s, .40*s), (.40*s, .40*s)], 10, (p[0], p[1], p[2]+.70*s), "iron", name="bowl"); crystal(.95*s, .28*s, (p[0], p[1], p[2]+.98*s), "glow", 5, name="flame")
def strut(a, b, w=.22, m="wood"): tube([a, b], w/2, m, 6, "strut", smooth=0)
def fe_furnace(c, r, h, face=225, z=0):
    lathe([(r*1.12, 0), (r*1.06, h*.30), (r*.86, h*.86), (r*.92, h*.90), (r*.92, h), (r*.4, h)], 12, (c[0], c[1], z), "rune", name="furnace", smooth=0); a = D(face); q = (c[0]+r*.92*math.cos(a), c[1]+r*.92*math.sin(a), z+.12)
    box(r*.95, .36, h*.52, q, "iron", .03, "furnace frame", rz=face+90); box(r*.62, .42, h*.36, (q[0], q[1], z+.16), "glow", .02, "furnace mouth", rz=face+90)

# ── Age 0: whatever was lying around ──
def a0_thatch(f, nu=9, nv=6, seed=0, thick=.17, rag=.13, courses=3):
    """Thatch laid in overlapping ragged courses; f(u, v) gives the smooth surface, v=0 is the eave."""
    R = random.Random(seed)
    for c in range(courses):
        v0, v1 = max(0, c/courses - .05), min(1, (c+1)/courses + .04); j = [[R.uniform(-1, 1) for _ in range(nu+1)] for _ in range(4)]
        def g(u, w, c=c, v0=v0, v1=v1, j=j):
            i, k = round(u*nu), round(w*3); p = V(f(u, v0 + (v1-v0)*w)); q = V(f(u, min(1, v1))) - V(f(u, v0)); n = max(q.length, 1e-6); q /= n
            return p + q*(-(.35+abs(j[k][i]))*rag*1.7 if k == 0 else 0) + V((0, 0, (.13*(1-w) + .02) + j[k][i]*rag*.40))
        sheet(g, nu, 3, "thatch", thick, "thatch", 0, off=0)
def quad(A, B, C, D_): a, b, c, d = V(A), V(B), V(C), V(D_); return lambda u, v: a.lerp(b, u).lerp(d.lerp(c, u), v)
def a0_gable(T, L, w, ze, zr, seed=0, ov=.4, z0=0, wall=True, tilt=0):
    """Rough hut, ridge along Y, thatch on both sides, plank walls."""
    old = ctx["T"]; ctx["T"] = old @ T; hw, hl = w/2 + ov, L/2 + .35; lo = ze - ov*(zr-ze)/(w/2)
    for s in (-1, 1): a0_thatch(lambda u, v, s=s: (s*hw*(1-v), (-hl + 2*hl*u)*s, lo + (zr-lo)*v + .14*math.sin(3*u+s) + tilt*(-hl + 2*hl*u)*s), 8, 5, seed+s+2)
    tube([(0, -hl-.35, zr+.16+tilt*-hl), (0, 0, zr+.10), (0, hl+.30, zr+.2+tilt*hl)], .10, "wood", 6, "ridge pole")
    for y in (-hl-.05, hl+.05):
        for s in (-1, 1): tube([(s*(hw-.1), y, lo+.12+tilt*y), (-s*.42, y, zr+.62+tilt*y)], .065, "wood", 5, "crossed pole")
    if wall:
        a0_planks((-w/2, -L/2), (-w/2, L/2), ze-z0, z0, seed+5); a0_planks((w/2, -L/2), (w/2, L/2), ze-z0, z0, seed+6)
        for sy in (-1, 1):
            for i in range(int(w/.27)): x = -w/2 + .14 + i*.27; box(.25, .07, ze-z0 + (zr-ze)*(1-abs(x)/(w/2)) - .1, (x, sy*(L/2-.05), z0), "board", 0, "plank") if not (sy < 0 and abs(x) < .55) else None
        box(1.15, .05, 1.8, (0, -L/2+.02, z0), "dark", 0, "doorway")
    ctx["T"] = old
def a0_planks(a, b, h, z=0, seed=0):
    R = random.Random(seed+9); A, B = V((a[0], a[1], z)), V((b[0], b[1], z)); c, L, rz = seg(a, b); n = max(1, round(L/.30))
    for i in range(n): p = A.lerp(B, (i+.5)/n); box(L/n*.95, .07+.03*R.random(), h*R.uniform(.84, 1.10), tuple(p), "board", 0, "plank", rz=rz+R.uniform(-3, 3), ry=R.uniform(-2, 2))
def a0_cloth(A, B, C, D_, sag=.35, m="canvas"): ru_awning(A, B, C, D_, sag, m, .16, thick=.045)
def a0_pole(a, b, r=.07): tube([a, b], [r, r*.8], "wood", 6, "pole", smooth=0)
def a0_ladder(a, b, w=.5, side=(1, 0, 0)):
    a, b, s = V(a), V(b), V(side)*w/2
    for k in (-1, 1): tube([a+s*k, b+s*k], .045, "wood", 5, "ladder rail")
    n = round((b-a).length/.42)
    for i in range(1, n): p = a.lerp(b, i/n); tube([p-s, p+s], .032, "wood", 5, "rung")
def a0_fire(p):
    for i in range(7): a = D(i*51); boulder(.16, (p[0]+.46*math.cos(a), p[1]+.46*math.sin(a), p[2]), 600+i, "stone")
    for i in range(3): a = D(i*120+20); tube([V(p)+V((math.cos(a)*.34, math.sin(a)*.34, .06)), V(p)+V((-math.cos(a)*.05, -math.sin(a)*.05, .46))], .06, "wood", 5, "log")
    crystal(.75, .22, (p[0], p[1], p[2]+.10), "glow", 5, name="flame")
def a0_crates(p, seed=0, n=3):
    R = random.Random(seed)
    for i in range(n): s = R.uniform(.45, .65); box(s, s, s, (p[0]+(i % 2)*.62, p[1]+(i//2)*.05+R.uniform(-.1, .1), p[2]+(.58 if i > 1 else 0)), "board", .02, "crate", rz=R.uniform(-20, 20))
def a0_fence(a, b, seed=0, h=1.1, z=0):
    R = random.Random(seed+3); A, B = V((a[0], a[1], z)), V((b[0], b[1], z)); n = max(1, round((B-A).length/1.15))
    for i in range(n+1): p = A.lerp(B, i/n); tube([p-V((0, 0, .2)), p+V((R.uniform(-.1, .1), R.uniform(-.1, .1), h*R.uniform(.85, 1.2)))], .06, "wood", 5, "fence post", smooth=0)
    for k in (.45, .82): tube([A+V((0, 0, h*k+R.uniform(-.08, .08))), B+V((0, 0, h*k+R.uniform(-.08, .08)))], .04, "wood", 5, "rail")
def flag(p, h, w=.62, l=1.15, rz=-45): cyl(.05, h, p, "wood", 6, name="flag pole"); slab([(0, 0), (w, .02), (w, -l*.92), (w*.5, -l), (0, -l*.9)], .04, at((p[0], p[1], p[2]+h-.05), rz=rz), "cloth", 0, "flag")
