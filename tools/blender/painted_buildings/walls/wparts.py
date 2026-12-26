"""Larger parts of the wall: turrets with guns, clockwork roofs, gate leaves, pylons, what the levels add."""
from wkit import *
def gun(c, z, out, L, k=1.0):
    """The Fortress's coil gun, its turret's middle at height z."""
    d = V((C(out)*.988, Sn(out)*.988, .155)).normalized(); s = V((-Sn(out), C(out), 0)); u = d.cross(s); u = u if u.z > 0 else -u; o = V((*c, z)); P = lambda x, y=0, q=0: o + d*x*k + s*y*k + u*q*k
    bar(P(.52), P(.92), .46*k, .32*k, "dkiron", "gun housing", u); bar(P(.90), P(.95), .52*k, .38*k, "gold", "housing lip", u); [bar(P(.56, y*.245), P(.88, y*.245), .02, .22*k, "player", "housing plate", u) for y in (-1, 1)]
    R1 = (1.42, 1.50, 1.54)[L-1]; r = (.070, .075, .066)[L-1]*k
    for y in ((0,) if L < 3 else (-.135, .135)):
        tube([P(.90, y), P(1.12, y)], r*1.55, "copper", 12, "gun breech", smooth=30); tube([P(1.10, y), P(R1, y)], r, "brass", 12, "gun barrel", smooth=30); [tube([P(x, y), P(x+w, y)], r*q, mm, 12, nm, smooth=0) for x, w, q, mm, nm in ((1.10, .035, 1.8, "gold", "gun ring"), (R1-.07, .075, 1.45, "gold", "muzzle"))]; tube([P(R1+.004, y), P(R1+.008, y)], r*.72, "dark" if L == 1 else "aether", 10, "gun mouth", smooth=0)
        for i in range((0, 2, 3)[L-1]): x = 1.17 + .10*i; tube([P(x, y), P(x+.05, y)], r*1.62, "copper", 12, "gun coil", smooth=0); tube([P(x+.05, y), P(x+.095, y)], r*1.18, "aether", 12, "coil gap", smooth=0)
def turret(c, z, L, dirs=(-90, 90), nm="Turret", tilt=.30, beat=11.0, tip=True, k=1.0):
    """A gun turret on its toothed ring, as at the corners of the Fortress, looking out over both faces of the wall."""
    group("Turntable"); lathe([(.92, z-.06), (.92, z+.10), (.80, z+.14)], 20, (*c, 0), "dkiron", name="turntable", smooth=30); group(nm); mover(nm.lower(), [nm], "rock", (*c, z+.4), tilt=tilt, beat=beat); a0 = dirs[0]
    annulus(None, .90, .74, .075, at((*c, z+.165)), "brass", teeth=44, depth=.055, name="toothed ring", bevel=0); lathe([(.74, z+.21), (.74, z+.29), (.67, z+.32), (.66, z+.64), (.72, z+.68)], 12, (*c, 0), "bplate", name="turret wall", smooth=0, rz=a0+15); [lathe([(r, q), (r, q+.03)], 12, (*c, 0), "gold", name="turret hoop", smooth=0, rz=a0+15) for r, q in ((.75, z+.25), (.725, z+.64))]
    for i in (2, 4, 8, 10): p = pc(c, a0 + i*30, .642, z+.40); box(.15, .04, .15, tuple(p), "warm", 0, "vision slit", rz=a0+i*30+90)
    tiled_cone(c, .97, z+.67, .13, z+1.22, 12, 1, a0=a0, pitch=.125, rib=.017, name="turret roof"); lathe([(.955, z+.692), (.775, z+.812)], 12, (*c, 0), "player", name="turret rim", smooth=0, rz=a0); lathe([(.17, 0), (.17, .05), (.10, .09), (.07, .16), (.10, .21), (.05, .27)], 10, (*c, z+1.19), "gold", name="finial", smooth=0)
    if tip and L == 1: lathe([(.03, 0), (.045, .06), (0, .30)], 6, (*c, z+1.45), "gold", name="finial tip", smooth=0)
    if tip and L > 1: cyl(.018, .52 + .14*(L-2), (*c, z+1.44), "dkiron", 6, name="aerial"); [torus((*c, z+1.60+.105*i), .12-.018*i, .015, m="copper", n=14, k=4, name="aerial coil") for i in range(L)]; lathe([(0, 0), (.055, .05), (.065, .11), (.035, .18), (0, .21)], 8, (*c, z+1.90+.14*(L-2)), "aether", name="aerial lamp", smooth=0)
    [gun(c, z+.45, a, L) for a in dirs]; group("Turntable")
def clockwork(g, yc, b, z0, z1, X0, X1, u0, u1, train, back=(), nm="Clockwork"):
    """The roof stands open on the wheels that move the gate. g: which slope; train: (name, x, up the slope, radius, teeth, metal, spokes, which way)."""
    q = lambda x, u: V((x, yc + g*b*(1-u), z0 + (z1-z0)*u)); zf = V((0, g*(z1-z0), b)).normalized(); up = V((0, -g*b, z1-z0)).normalized(); dp = .17; w = lambda x, u, d=0: q(x, u) + zf*d; grp = ctx["grp"]
    poly([w(X0, u0, -dp), w(X1, u0, -dp), w(X1, u1, -dp), w(X0, u1, -dp)][::-g], "dkiron", "clockwork bed"); [poly(P, "timber", "clockwork case") for P in ([w(X0, u0, -dp), w(X0, u1, -dp), w(X0, u1), w(X0, u0)], [w(X1, u1, -dp), w(X1, u0, -dp), w(X1, u0), w(X1, u1)], [w(X0, u1, -dp), w(X1, u1, -dp), w(X1, u1), w(X0, u1)], [w(X1, u0, -dp), w(X0, u0, -dp), w(X0, u0), w(X1, u0)])]
    [bar(w(x0, v0, .02), w(x1, v1, .02), .055, .06, "gold", "clockwork frame", zf) for x0, v0, x1, v1 in ((X0-.02, u0, X1+.02, u0), (X0-.02, u1, X1+.02, u1), (X0, u0, X0, u1), (X1, u0, X1, u1))]
    cq = q((X0+X1)/2, (u0+u1)/2); G = lambda x, v, d=0: cq + V((1, 0, 0))*x + up*v + zf*(d-.075); ax = tuple(zf)
    [gear(frame(G(x, v, -d_ + .045), (1, 0, 0), zf), R, n, .04, mm, sp, depth=.04, hm=None) for _, x, v, R, n, mm, sp, d_ in back]
    for nm_, x, v, R, n, mm, sp, sg in train: k = f"{nm} {nm_} {'front' if g < 0 else 'back'}"; group(k); p = G(x, v); mover(k.lower(), [k], "spin", tuple(p), ax, turn=sg*n*.62); gear(frame(p, (1, 0, 0), zf), R, n, .06, mm, sp, depth=.045)
    group(grp)
def open_slope(g, yc, a, b, ra, z0, z1, X0, X1, u0, u1, name="gatehouse roof"):
    """One long side of a hip roof with a window cut into it for the clockwork."""
    q = lambda x, u: V((x, yc + g*b*(1-u), z0 + (z1-z0)*u)); f = lambda P: poly(P if g < 0 else P[::-1], "tile", name, .05)
    f([q(-a, 0), q(X0, 0), q(X0, 1), q(-ra, 1)]); f([q(X1, 0), q(a, 0), q(ra, 1), q(X1, 1)]); f([q(X0, 0), q(X1, 0), q(X1, u0), q(X0, u0)]); f([q(X0, u1), q(X1, u1), q(X1, 1), q(X0, 1)]); o = V((0, g*.025, .025)); A, B = q(-a, 0)+o, q(a, 0)+o; rack(*((A, B) if g < 0 else (B, A)))
    ribs_on(q(-a, 0), q(X0, 0), q(-ra, 1), q(X0, 1), .29); ribs_on(q(X1, 0), q(a, 0), q(X1, 1), q(ra, 1), .29)
def leaf(nm, hx, hy, face, w=1.86, h=2.74, t=.11, swing=86, lit="aether", R=.40):
    """A gate leaf that turns on its hinge at (hx, hy); face -1 / 1: which side of the wall it looks out to."""
    s = 1 if hx < 0 else -1; rz = 0 if face < 0 else 180; x = lambda u: hx + s*u; yo = hy + face*(t/2); group(nm); mover(nm.lower(), [nm], "door", (hx, hy, 0), tilt=swing*(1 if (s > 0) == (face < 0) else -1))
    O["box"](w, t, h, (x(w/2), hy, .06), "red", 0, "door leaf"); [O["box"](w-.02, .05, .13, (x(w/2), yo + face*.022, z), "gold", 0, "door strap") for z in ((.26, h-.30) if h < 3.2 else (.30, h*.36, h*.70, h-.36))]; [O["box"](.09, .05, h-.06, (x(q), yo + face*.018, .09), "black", 0, "door frame") for q in (.05, w-.05)]
    for i in range(3):
        for z in (.20*h, .34*h, .70*h, .82*h) if h < 3.2 else (.14*h, .24*h, .80*h, .88*h): O["lathe"]([(.062, 0), (.050, .035), (0, .055)], 6, m="gold", T=at((x(.36 + (w-.72)*i/2), yo, z), rz=rz, rx=90), name="door stud", smooth=0) if abs(i-1) + (z < .3*h or z > .75*h) > 0 else None
    T = at((x(w/2), yo + face*.03, h*.53), rz=rz, rx=90); O["annulus"](None, R, R*.70, .08, T, "brass", teeth=12, depth=R*.20, name="lock wheel", bevel=0); O["box"](.08, .05, R*1.5, (x(w/2), yo + face*.03, h*.53-R*.75), "brass", 0, "lock bar"); O["lathe"]([(R*.33, 0), (R*.33, .08), (0, .12)], 10, m=lit, T=T, name="lock light", smooth=0)
def seal_wheel(p, rz, R=.44, lit="aether"):
    """The old builders' ring over a gate, now the hub of a gear."""
    T = at(p, rz=rz, rx=87); torus(p, R, .024, T, lit, 28, 5, name="gate seal"); annulus(p, R*1.43, R*1.19, .06, T, "brass", teeth=36, depth=.045, name="seal gear", bevel=0); O["lathe"]([(R*.30, 0), (R*.30, .06), (0, .09)], 10, m="gold", T=T, name="seal boss", smooth=0)
def twall(x0, x1, y1, z0, z1, m="cream", nm="upper wall"): O["box"](x1-x0, 2*y1, z1-z0, ((x0+x1)/2, 0, z0), m, 0, nm)
def windows(xs, y, z, w, h, lit="warm", bars=4): [lattice((x, g*y, z), rz, w, h, lit, bars) for g, rz in SIDES2 for x in xs]
def end_windows(x, ys, z, w, h, lit="warm", bars=3): [lattice((g*x, y, z), 90*g, w, h, lit, bars) for g in (-1, 1) for y in ys]
def hip(c, a, b, ra, rb, z0, z1, step=.30, nm="tower roof", sides=(0, 1, 2, 3), plate=True):
    if plate: O["box"](2*a-.34, 2*b-.34, .10, (*c, z0-.07), "timber", 0, "roof plate")
    return tiled_hip(c, a, b, ra, rb, z0, z1, step, name=nm, sides=sides, hip=.036)
def merlon(x, y, rz, z, w=.70, h=.52, t=.29, shield_=False, sr=.33): O["box"](w, t, h, (x, y, z), "ashlar", 0, "merlon", rz=rz); al5.frus(w+.08, t+.09, w-.14, .09, .062, (x, y, z+h), "tilep", 0, "merlon cap", rz=rz); shield_ and disc_shield(tuple(ctx_p((x, y, z+.02), rz, (0, -t/2-.005, 0))), rz, sr)
def parapet(x0, x1, z, xs, y=1.775, h=.44, mh=.52, mw=.70, shields=False, cutx=.25, sr=.33, t=.25, name="parapet"):
    """Low wall along both edges of the wall's head, with broad merlons; in pieces, so that the game can leave out what would stand in another wall's way."""
    ed = [x0] + [q for q in (-cutx, cutx) if x0 < q < x1] + [x1]
    for g, rz in SIDES2:
        for a, b in zip(ed, ed[1:]):
            with gap(spot((a+b)/2)): O["box"](b-a, t, h+.03, ((a+b)/2, g*y, z-.03), "ashlar", 0, name, rz=rz)
        for x in xs:
            with gap(spot(x)): merlon(x, g*y, rz, z+h, mw, mh, t+.05, shields, sr)
def pylon_top(x, y, z1, L, r=.165, W=0):
    """What a post at the wall's edge carries: richer with every level."""
    if L == 1: knob(x, y, z1-.02, .115)
    if L == 3: [O["torus"]((x, y, z1-1.30+.17*i), r*1.24, .055, m="copper", n=12, k=5, name="coil") for i in range(3)]; aether_drop((x, y, z1), .64, .17, W)
def aether_tank(p, h=.62, r=.17): O["lathe"]([(r*1.35, 0), (r*1.35, .07), (r*1.1, .11)], 10, p, "dkiron", name="tank foot", smooth=0); O["cyl"](r, h, (p[0], p[1], p[2]+.09), "aether", 10, name="tank glass"); O["lathe"]([(r*1.18, 0), (r*1.18, .07), (r*.7, .13), (r*.25, .16), (r*.25, .24)], 10, (p[0], p[1], p[2]+h+.07), "brass", name="tank cap"); O["cyl"](r*1.12, .05, (p[0], p[1], p[2]+h*.5), "brass", 10, name="tank hoop")
class scaled:
    """with scaled(c, z, k): what is made inside comes out k times as large, measured from (c, z)."""
    def __init__(s, c, z, k): s.o, s.k = V((*c, z)), k
    def __enter__(s): s.was = ctx["T"]; ctx["T"] = s.was @ Matrix.Translation(s.o) @ Matrix.Scale(s.k, 4) @ Matrix.Translation(-s.o)
    def __exit__(s, *a): ctx["T"] = s.was
def hip_band(c, a, b, ra, rb, z0, z1, u0=.12, u1=.38):
    """The owner's enamel round a hipped roof."""
    E = [V((c[0]+x*a, c[1]+y*b, z0)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; R = [V((c[0]+x*ra, c[1]+y*rb, z1)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for i in range(4): j = (i+1) % 4; n = (E[j]-E[i]).cross(R[i]-E[i]).normalized()*.030; poly([E[i].lerp(R[i], u0)+n, E[j].lerp(R[j], u0)+n, E[j].lerp(R[j], u1)+n, E[i].lerp(R[i], u1)+n], "player", "roof band", .02)
def corner_posts(cx, wx, wy, z0, z1, r=.11): [O["cyl"](r, z1-z0, (cx+s*wx, g*wy, z0), "red", 8, name="wall post") for s in (-1, 1) for g in (-1, 1)]
def aerial(c, z, n=3, r=.17, h=.70, tip=.10): O["cyl"](.035, h, (*c, z), "dkiron", 6, name="aerial"); [O["torus"]((*c, z+.14+.15*i), r-.022*i, .034, m="copper", n=14, k=5, name="aerial coil") for i in range(n)]; O["lathe"]([(0, 0), (tip*.85, tip*.8), (tip, tip*1.7), (tip*.55, tip*2.8), (0, tip*3.3)], 8, (*c, z+h-.02), "aether", name="aerial lamp", smooth=0)
def coil_engine(c, z0, z1, r, n=4, posts=6, W=30, nm="Coil engine"):
    """Aether under glass between red pistons, wound with copper."""
    group(nm); O["lathe"]([(r*2.05, z0), (r*2.05, z0+.12), (r*1.2, z0+.16)], 16, (*c, 0), "dkiron", name="engine bed", smooth=0); O["lathe"]([(r, z0+.12), (r, z1)], 16, (*c, 0), "aether", name="engine core", smooth=40); coils(c, r*1.20, z0+.34, z1-.22, n, r*.13, seg=20)
    for i in range(posts): p = pc(c, 15 + i*360/posts, r*1.72, z0+.10); O["cyl"](r*.17, (z1-z0)*.56, tuple(p), "red", 8, name="piston cylinder"); O["cyl"](r*.21, .07, (p.x, p.y, z0+.10+(z1-z0)*.52), "gold", 8, name="post ring"); O["cyl"](r*.10, (z1-z0)*.40, (p.x, p.y, z0+.10+(z1-z0)*.55), "brass", 8, name="piston rod")
    O["lathe"]([(r*1.2, z1-.04), (r*2.10, z1), (r*2.10, z1+.07), (r*1.95, z1+.08)], 16, (*c, 0), "dkiron", name="engine plate", smooth=0); O["lathe"]([(r*2.02, z1+.07), (r*2.02, z1+.27)], 16, (*c, 0), "player", name="engine band", smooth=40); [O["torus"]((*c, q), r*2.03, .030, m="gold", n=20, k=4, name="engine line") for q in (z1+.07, z1+.27)]
    if W: lamp((*c, (z0+z1)/2), "aether", W, .5)
def beacon(c, z, r=.95, h=.62, blue=True): tiled_cone(c, r, z, .14, z+h, 12, 1, a0=15, pitch=.125, rib=.020, name="engine roof"); q = lambda x: (x, z + h*(r-x)/(r-.14) + .035); blue and O["lathe"]([q(r*.95), q(r*.70)], 12, (*c, 0), "player", name="roof ring", smooth=0, rz=15)
def mains(P, r=.10, g="aether", bands=4): O["tube"]([spline(P, i/14) for i in range(15)], r, g, 8, "main glass", smooth=40); [O["tube"]([spline(P, max(0, t-.022)), spline(P, min(1, t+.022))], r*1.55, "copper", 8, "main coil", smooth=0) for t in [(i+.5)/bands for i in range(bands)]]; [O["tube"]([spline(P, max(0, t-.03)), spline(P, min(1, t+.03))], r*1.7, "brass", 8, "main collar", smooth=0) for t in (0, 1)]
def ridge_main(x0, x1, z, r=.085, at_=(-1.41, -.47, .47, 1.41)): O["tube"]([(x0, 0, z), (x1, 0, z)], r, "aether", 8, "ridge glass"); [O["tube"]([(x-.09, 0, z), (x+.09, 0, z)], r*1.6, "copper", 8, "ridge coil", smooth=0) for x in at_]; [O["box"](.18, .32, .20, (x, 0, z-.18), "dkiron", 0, "ridge saddle") for x in [(a+b)/2 for a, b in zip(at_, at_[1:])]]
def core_sphere(c, z, r=.40, W=60): O["lathe"]([(r*C(a), r*Sn(a)) for a in range(-90, 91, 18)], 16, (*c, z), "aether", name="core sphere", smooth=60); W and lamp((*c, z), "aether", W, .5)
def arm_ring(nm, c, z, R, w, rx, rz, turn, m="brass", teeth=0, blue=False):
    g = ctx["grp"]; group(nm); T = at((*c, z), rz=rz, rx=rx); mover(nm.lower(), [nm], "spin", (*c, z), tuple(T.to_3x3() @ V((0, 0, 1))) if teeth else (0, 0, 1), turn=turn); O["annulus"](None, R, R-w, .085, T, m, teeth=teeth, depth=.085, n=36, name="armillary ring", bevel=0); blue and O["annulus"](None, R-w*.55, R-w*.92, .095, T, "player", n=36, name="ring enamel", bevel=0); group(g)
def turn_ring(z, R=1.12, c=(0, 0)):
    """The toothed ring an engine turns on."""
    group("Turn ring"); O["lathe"]([(R+.12, z-.10), (R+.12, z+.03), (R-.02, z+.045), (0, z+.045)], 24, (*c, 0), "dkiron", name="turntable", smooth=0); annulus(None, R, R-.17, .05, at((*c, z+.07)), "brass", teeth=40, depth=.05, name="toothed ring", bevel=0); O["torus"]((*c, z+.06), R-.30, .035, m="aether", n=28, k=4, name="ring light")
def bolt_rack(p, rz, n=4):
    """Bolts for the ballista, points up."""
    q = lambda x, y, z: ctx_p(p, rz, (x, y, z)); O["box"](.16*n+.10, .26, .12, q(0, 0, 0), "timber", 0, "rack foot", rz=rz); O["box"](.16*n+.10, .07, .10, q(0, .10, .52), "timber", 0, "rack rail", rz=rz)
    for i in range(n): x = (i-(n-1)/2)*.16; O["cyl"](.040, .82, q(x, 0, .06), "plank", 6, name="bolt shaft"); O["lathe"]([(.062, 0), (.050, .08), (0, .24)], 6, q(x, 0, .86), "aether", name="bolt head", smooth=0)
def wedge(R, ri, z, a0, a1, t=.18, n=3, m="stone2", name="walk flag"):
    """One stone of a round pavement."""
    A = [a0 + (a1-a0)*i/n for i in range(n+1)]; slab([(R*C(a), R*Sn(a)) for a in A] + [(ri*C(a), ri*Sn(a)) for a in reversed(A)], t, at((0, 0, z-t/2), rx=-90), m, 0, name, 0)
