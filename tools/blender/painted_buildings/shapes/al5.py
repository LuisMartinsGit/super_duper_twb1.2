"""Alanthor's fortress, tinkerer build. The old stones carry it; the walls wear the colours of the game's own Alanthor buildings; the machines are out in the open.
Level 1: guns on turntables, clockwork gate, a telescope in a closed dome. Level 2: a coil engine lifts the dome and feeds the guns. Level 3: the dome opens like a flower round an armillary core."""
from kit5 import *
import states

PO, PR = 1.155, .145                                               # the red posts: how far out from the tower's middle, and their radius
def tower_post(p, z1, z0=.02):
    """Red post of a corner tower, from its stone foot on the ground up to the eave: gold rings and a black band at both ends, as on the game's own towers."""
    x, y = p; n = 12; lathe([(PR*1.41, z0), (PR*1.41, z0+.10), (PR*1.20, z0+.17)], n, (x, y, 0), "stone2", name="post foot", smooth=0); za = z0+.16; cyl(PR, z1-za, (x, y, za), "red", n, name="lacquer post")
    for zz in (z0+.40, z1-.46): cyl(PR*1.06, .17, (x, y, zz-.085), "black", n, name="post band"); [cyl(PR*1.15, .034, (x, y, q), "gold", n, name="post ring") for q in (zz-.119, zz+.085)]
    cyl(PR*1.20, .038, (x, y, z1-.038), "gold", n, name="post cap"); cyl(PR*1.12, .030, (x, y, za), "gold", n, name="post ring")
# ── corner towers: square like the game's, but the top is a gun on a turntable ──
def tower(k, L):
    sx, sy = CORN[k]; c = (sx*TC, sy*TC); out = math.degrees(math.atan2(sy, sx)); group("Towers"); z0, z1, z2 = 3.36, 4.42, 5.40; w0, w1 = 1.09, .99
    frus(2*w0, 2*w0, 2*w1+.02, 2*w1+.02, z1-z0, (*c, z0), "wstone", 0, "tower masonry"); box(2*w1+.13, 2*w1+.13, .06, (*c, z1), "stone2", 0, "string course"); box(2*w1-.10, 2*w1-.10, z2-z1-.06, (*c, z1+.06), "cream", 0, "upper wall")
    for px in (-1, 1):
        for py in (-1, 1): tower_post((c[0]+px*PO, c[1]+py*PO), z2-.02)
    for (dx, dy), rz in (((-1, 0), -90), ((1, 0), 90), ((0, 1), 180), ((0, -1), 0)):
        outer = dx == sx or dy == sy; t = V((-dy, dx, 0)); f = V((c[0]+dx*(w1+.045), c[1]+dy*(w1+.045), 0)); pband((f - t*1.05).to_2d(), (f + t*1.05).to_2d(), 4.10, .16, .05)
        for u in ((-.36, .36) if outer else (0,)): g = V((c[0]+dx*(w1-.05), c[1]+dy*(w1-.05), 4.66)) + t*u; lattice(tuple(g), rz, .34, .46, "warm" if outer else "dark")
        for i in range(7): g = V((c[0]+dx*(w1+.10), c[1]+dy*(w1+.10), 0)) + t*(-.78 + .26*i); box(.075, .26, .085, (g.x, g.y, z2-.115), "redd", 0, "bracket", rz=rz); g += V((dx, dy, 0))*.135; box(.085, .022, .095, (g.x, g.y, z2-.12), "gold", 0, "bracket end", rz=rz)
    box(2*PO+.20, 2*PO+.20, .06, (*c, z2-.03), "timber", 0, "roof plate"); tiled_hip(c, 1.315, 1.315, .84, .84, z2+.01, 5.86, .264, hip=.032)
    # the turntable: a fixed toothed ring, a pinion, and the turret that rides on it
    lathe([(.92, 5.80), (.92, 5.90), (.80, 5.94)], 24, (*c, 0), "dkiron", name="turntable", smooth=30); q = pc(c, out+180, 1.02, 5.965); lathe([(.12, -.12), (.12, -.04)], 8, tuple(q), "dkiron", name="pinion seat", smooth=0); tl, bt = .16 + .03*k, 9.0 + 1.7*k
    nm = f"Turret pinion {k+1}"; group(nm); mover(nm.lower(), [nm], "rock", tuple(q), tilt=-tl*44/9, beat=bt); gear(at(tuple(q)), .165, 9, .08, "copper", 0, .45, name="pinion")
    nm = f"Turret {k+1}"; group(nm); mover(nm.lower(), [nm], "rock", (*c, 6.3), tilt=tl, beat=bt); a0 = out + 15; annulus(None, .90, .74, .075, at((*c, 5.965)), "dkiron", teeth=44, depth=.055, name="toothed ring", bevel=0)
    lathe([(.74, 6.01), (.74, 6.09), (.67, 6.12), (.66, 6.44), (.72, 6.48)], 12, (*c, 0), "bplate", name="turret wall", smooth=0, rz=out+15); [lathe([(r, z), (r, z+.03)], 12, (*c, 0), "gold", name="turret hoop", smooth=0, rz=out+15) for r, z in ((.75, 6.05), (.725, 6.44))]
    for i in range(12):
        if i in (0, 11) or i % 2: continue
        p = pc(c, out + i*30, .642, 6.20); box(.15, .04, .15, tuple(p), "warm", 0, "vision slit", rz=out+i*30+90)
    tiled_cone(c, .97, 6.47, .13, 7.02, 12, 1, a0=out, pitch=.125, rib=.017, name="turret roof"); lathe([(.955, 6.492), (.775, 6.612)], 12, (*c, 0), "player", name="turret rim", smooth=0, rz=out); lathe([(.17, 0), (.17, .05), (.10, .09), (.07, .16), (.10, .21), (.05, .27)], 10, (*c, 6.99), "gold", name="finial", smooth=0)
    if L == 1: lathe([(.03, 0), (.045, .06), (0, .30)], 6, (*c, 7.25), "gold", name="finial tip", smooth=0)
    else: cyl(.018, .52 + .14*(L-2), (*c, 7.24), "dkiron", 6, name="aerial"); [torus((*c, 7.40+.105*i), .12-.018*i, .015, m="copper", n=14, k=4, name="aerial coil") for i in range(L)]; lathe([(0, 0), (.055, .05), (.065, .11), (.035, .18), (0, .21)], 8, (*c, 7.70+.14*(L-2)), "aether", name="aerial lamp", smooth=0)
    gun(c, out, L)
    group("Towers"); a = out + (90 if k in (0, 3) else -90); p = pc(c, a, 1.44, 5.62); flagpole(tuple(p), 2.35 + .12*(L-1), -45, .42, 1.30, 1 if k != 1 else 1)
def gun(c, out, L):
    d = V((C(out)*.988, Sn(out)*.988, .155)).normalized(); s = V((-Sn(out), C(out), 0)); u = d.cross(s); u = u if u.z > 0 else -u; o = V((*c, 6.25)); P = lambda x, y=0, z=0: o + d*x + s*y + u*z
    bar(P(.52), P(.92), .46, .32, "dkiron", "gun housing", u); bar(P(.90), P(.95), .52, .38, "gold", "housing lip", u); [bar(P(.56, y*.245), P(.88, y*.245), .02, .22, "player", "housing plate", u) for y in (-1, 1)]
    R1 = (1.50, 1.58, 1.62)[L-1]; r = (.070, .075, .066)[L-1]
    for y in ((0,) if L < 3 else (-.135, .135)):
        tube([P(.90, y), P(1.12, y)], r*1.55, "copper", 12, "gun breech", smooth=30); tube([P(1.10, y), P(R1, y)], r, "brass", 12, "gun barrel", smooth=30); [tube([P(x, y), P(x+w, y)], r*q, mm, 12, nm, smooth=0) for x, w, q, mm, nm in ((1.10, .035, 1.8, "gold", "gun ring"), (R1-.07, .075, 1.45, "gold", "muzzle"))]; tube([P(R1+.004, y), P(R1+.008, y)], r*.72, "dark" if L == 1 else "aether", 10, "gun mouth", smooth=0)
        for i in range((0, 2, 3)[L-1]): x = 1.17 + .115*i; tube([P(x, y), P(x+.055, y)], r*1.62, "copper", 12, "gun coil", smooth=0); tube([P(x+.056, y), P(x+.110, y)], r*1.18, "aether", 12, "coil gap", smooth=0)
    if L >= 2:
        for y in (-1, 1): a = P(.60, y*.30, .10); tube([a, a + d*.24], .062, "aether", 8, "charge cell", smooth=0); [tube([a + d*x, a + d*(x+.035)], .078, "dkiron", 8, "cell cap", smooth=0) for x in (-.03, .235)]

# ── curtain walls: the game's masonry between the old posts, a crowned walk, machinery along it ──
def merlon_row(a, b, z, n, w=.30, h=.36, t=.22):
    for p, rz in along(a, b, n):
        q = ctx_p((p.x, p.y, 0), rz, (0, t/2, 0)); box(w, t, h, (q[0], q[1], z), "ashlar", 0, "merlon", rz=rz); box(w+.06, t+.06, .026, (q[0], q[1], z+h), "stone2", 0, "merlon line", rz=rz); frus(w+.055, t+.055, w-.10, .03, .095, (q[0], q[1], z+h+.026), "tilep", 0, "merlon cap", rz=rz)
def curtain(s, L):
    group("Old stones: walls"); [old_wall(*side(s, y0, y1, 4.14), F-.08, (1.0, .90), 1.0, sd) for y0, y1, sd in ((-2.40, -1.66, 30), (-.64, .94, 31), (1.98, 2.40, 32))]
    group("Curtain walls"); slab_wall(*side(s, -2.45, 2.45, 4.30), F, ZB, .78, "wstone", "curtain", bevel=0); a, b = side(s, -.62, .92, 4.32); p, rz = along(a, b, 1)[0]
    fan((*ctx_p((p.x, p.y, 0), rz, (0, -.05, 0))[:2], 2.80), rz, .44, 7, 5.0 if s != "right" else -6.0, f"Fan {s}")
    group("Battlements"); slab_wall(*side(s, -2.58, 2.58, 4.62), ZB-.04, 4.92, 1.08, "ashlar", "wall head", bevel=0); slab_wall(*side(s, -2.60, 2.60, 4.74), 4.92, 5.00, 1.24, "stone2", "wall walk", bevel=0); slab_wall(*side(s, -2.58, 2.58, 4.71), 5.00, 5.24, .22, "ashlar", "parapet", bevel=0); merlon_row(*side(s, -2.40, 2.40, 4.71), 5.24, 8)
    [box(.10, .17, .19, tuple(ctx_p((p.x, p.y, 0), rz, (0, -.01, 0))[:2]) + (4.73,), "stone2", 0, "corbel", rz=rz) for p, rz in along(*side(s, -2.45, 2.45, 4.64), 14)]; pband(*side(s, -2.36, 2.36, 4.625), 4.40, .17, .05)
    group("Battlements"); [cloth((p.x, p.y, 4.24), (C(rz), Sn(rz), 0), (0, 0, -1), .62, 1.95) for p, rz in along(*side(s, -2.72, 2.72, 4.80), 5)[0:5:4]]
    # the main that feeds the guns runs along the inner edge of the walk
    a, b = side(s, -2.35, 2.35, 3.66); pipe([(*a, 5.08), (*b, 5.08)], .045, every=.78); m = (V((*a, 5.08)) + V((*b, 5.08)))/2; valve(tuple(m + V((0, 0, .15))), (0, 0, 1), .10)
    if L >= 2:
        group("L2 Aether tanks"); [tank((p.x, p.y, 5.0), .46 + .10*(L-2), .115) for p, rz in along(*side(s, -1.85, 1.85, 3.90), 4 if L == 2 else 5) if abs((p - m).to_2d().length) > .30]

# ── the gate: old stones, new doors, and a roof that opens on the clockwork that moves them ──
def gate(L):
    group("Gate"); y = -3.36
    for s in (-1, 1): box(.36, .46, 4.44, (s*1.13, y+.14, F), "ashlar", 0, "jamb"); box(.09, .10, 2.98, (s*.93, y-.10, F), "black", 0, "door frame")
    box(1.92, .46, 1.42, (0, y+.14, F+3.0), "ashlar", 0, "door head"); box(1.95, .10, .10, (0, y-.10, F+2.94), "black", 0, "door frame"); gauge((0, y-.095, F+3.66), 0, .27, 62)
    for s in (-1, 1):
        box(.875, .07, 2.92, (s*.445, y-.02, F+.01), "red", 0, "door leaf"); [box(.86, .025, .09, (s*.445, y-.065, F+z), "gold", 0, "door strap") for z in (.10, 2.72)]
        for i in range(4):
            for j in range(9):
                x, z = .13 + .205*i, .36 + .275*j
                if (x**2 + (z-1.46)**2)**.5 > .50: lathe([(.036, 0), (.026, .022), (0, .032)], 6, m="gold", T=at((s*x, y-.055, F+z), rx=90), name="door stud", smooth=0)
    T = at((0, y-.085, F+1.46), rx=90); group("Gate lock"); mover("gate lock", ["Gate lock"], "spin", (0, y-.085, F+1.46), (0, -1, 0), turn=14.0); gear(T, .40, 26, .06, "brass", 6, .30); group("Gate"); cyl(.095, .03, (0, y-.13, F+1.46), "aether", 12, name="lock light", rx=90)
    # the old builders' ring on the beam, now the hub of a gear
    torus((.05, -4.55, 5.40), .42, .020, at((.05, -4.55, 5.40), rx=87), "aether", 32, 5, name="gate seal"); annulus((.05, -4.53, 5.40), .60, .50, .06, at((.05, -4.53, 5.40), rx=87), "brass", teeth=36, depth=.045, name="seal gear", bevel=0)
    for s in (-1, 1):
        box(.13, 1.76, 1.30, (s*2.18, -3.72, 4.73), "dkiron", 0, "beam strap"); [cyl(.030, .03, (s*2.18, -4.605, 4.90+.24*i), "gold", 6, name="rivet", rx=90) for i in range(5)]; lantern((s*.98, -4.18, 4.52), .30, .095, 20); cloth((s*1.79, -4.535, 4.50), (1, 0, 0), (0, .03, -1), .66, 2.35)
    # gatehouse storey
    group("Gatehouse"); yc = -3.60; box(4.78, 1.76, .08, (0, yc, 5.95), "timber", 0, "gatehouse floor"); box(4.44, 1.36, .80, (0, yc, 6.03), "cream", 0, "gatehouse wall"); yf = yc-.68
    for i in range(6): x = -2.20 + .88*i; box(.12, .12, .82, (x, yf-.02, 6.02), "red", 0, "wall post"); box(.17, .22, .08, (x, yf-.05, 6.74), "gold", 0, "post head")
    for i in range(5): lattice((-1.76 + .88*i, yf, 6.27), 0, .54, .40, "warm", 5)
    for s in (-1, 1): [box(.12, .12, .82, (s*2.21, yc+v, 6.02), "red", 0, "wall post") for v in (0, .64)]; lattice((s*2.22, yc-.34, 6.27), s*90, .34, .40, "warm", 3); lattice((s*2.22, yc+.34, 6.27), s*90, .34, .40, "warm", 3)
    pband((-2.12, yf-.03), (2.12, yf-.03), 6.06, .14, .04)
    # the roof, with its front slope cut open
    a, b, ra, z0, z1 = 2.56, 1.06, 1.62, 6.86, 7.80; ce = (0, yc); q = lambda x, u: V((x, yc - b*(1-u), z0 + (z1-z0)*u)); tiled_hip(ce, a, b, ra, .001, z0, z1, .29, sides=(1, 2, 3), caps=True, name="gatehouse roof"); X0, X1, u0, u1 = -1.24, 1.24, .13, .90
    zf = V((0, -(z1-z0), b)).normalized(); up = V((0, b, z1-z0)).normalized(); LS = (b*b + (z1-z0)**2)**.5
    poly([q(-a, 0), q(X0, 0), q(X0, 1), q(-ra, 1)], "tile", "gatehouse roof", .05); poly([q(X1, 0), q(a, 0), q(ra, 1), q(X1, 1)], "tile", "gatehouse roof", .05); poly([q(X0, 0), q(X1, 0), q(X1, u0), q(X0, u0)], "tile", "gatehouse roof", .05); poly([q(X0, u1), q(X1, u1), q(X1, 1), q(X0, 1)], "tile", "gatehouse roof", .05); rack(q(-a, 0) + V((0, -.025, .025)), q(a, 0) + V((0, -.025, .025)))
    ribs_on(q(-a, 0), q(X0, 0), q(-ra, 1), q(X0, 1), .29); ribs_on(q(X1, 0), q(a, 0), q(X1, 1), q(ra, 1), .29); ribs_on(q(X0, 0), q(X1, 0), q(X0, u0), q(X1, u0), .29)
    bar(V((-ra-.10, yc, z1+.05)), V((ra+.10, yc, z1+.05)), .12, .14, "tilep", "roof ridge"); [bar(V((s*(ra+.02), yc, z1+.055)), V((s*(ra+.20), yc, z1+.055)), .17, .20, "gold", "ridge cap") for s in (-1, 1)]
    dp = .17; w = lambda x, u, d=0: q(x, u) + zf*d; poly([w(X0, u0, -dp), w(X1, u0, -dp), w(X1, u1, -dp), w(X0, u1, -dp)], "dkiron", "clockwork bed"); [poly(P, "timber", "clockwork case") for P in ([w(X0, u0, -dp), w(X0, u1, -dp), w(X0, u1), w(X0, u0)], [w(X1, u1, -dp), w(X1, u0, -dp), w(X1, u0), w(X1, u1)], [w(X0, u1, -dp), w(X1, u1, -dp), w(X1, u1), w(X0, u1)], [w(X1, u0, -dp), w(X0, u0, -dp), w(X0, u0), w(X1, u0)])]
    [bar(w(x0, v0, .02), w(x1, v1, .02), .055, .06, "gold", "clockwork frame", zf) for x0, v0, x1, v1 in ((X0-.02, u0, X1+.02, u0), (X0-.02, u1, X1+.02, u1), (X0, u0, X0, u1), (X1, u0, X1, u1))]
    cq = q(0, (u0+u1)/2); G = lambda x, v, d=0: cq + V((1, 0, 0))*x + up*v + zf*(d-.075); ax = tuple(zf); train = [("great wheel", -.42, .02, .475, 38, "brass", 6, 1), ("second wheel", .355, .085, .330, 26, "copper", 5, -1), ("third wheel", .835, -.165, .235, 18, "brass", 4, 1), ("small wheel", -1.02, -.23, .180, 14, "copper", 4, -1)]
    back = [("idle wheel", .60, .30, .36, 24, "dkiron", 5, .11), ("idle wheel", -.93, .36, .27, 18, "dkiron", 4, .11), ("idle wheel", 1.07, .30, .15, 12, "brass", 0, .07)]; [gear(frame(G(x, v, -d_ + .045), (1, 0, 0), zf), R, n, .04, mm, sp, depth=.04, hm=None) for nm, x, v, R, n, mm, sp, d_ in (back if L > 1 else back[:1])]
    for nm, x, v, R, n, mm, sp, sg in train: group("Clockwork " + nm); p = G(x, v); mover(nm, ["Clockwork " + nm], "spin", tuple(p), ax, turn=sg*n*.62); gear(frame(p, (1, 0, 0), zf), R, n, .06, mm, sp, depth=.045)
    group("Gatehouse"); bar(G(-.42, .02, .07), G(.355, .085, .07), .07, .02, "gold", "wheel bridge", zf); bar(G(.355, .085, .07), G(.835, -.165, .07), .055, .02, "gold", "wheel bridge", zf)
    for s in (-1, 1): pipe([(s*1.86, yc+.30, 7.55), (s*1.86, yc+.30, 8.02), (s*1.86, yc+.52, 8.10)], .055, seg=8, every=.4); 

# ── the keep: a round engine house ──
def drum_cols(c, R, z, h, count, fn, a0=0, **k): [fn(tuple(pc(c, a0 + i*360/count, R, z)), h, **k) for i in range(count)]
DOME = [(1.0, 0), (.985, .20), (.92, .46), (.80, .68), (.62, .85), (.38, .97), (.14, 1.0)]
def shell(c, r, z, h, n, gaps, T=None, blue=(), lining=False):
    """Dark dome plates between thin gold ribs; gaps = plates left out. T swings the whole piece (an opened half)."""
    st = 360/n; X = lambda v: (T @ V(v)) if T else V(v); P = lambda i, j, k=0.0: X(pc(c, i*st, r*DOME[j][0]+k, z + h*DOME[j][1] + k*.5)); m = len(DOME); on = [i for i in range(n) if i not in gaps]
    for i in on:
        v = [P(i+u, j) for j in range(m) for u in (0, 1)]; f = [(2*j, 2*j+1, 2*j+3, 2*j+2) for j in range(m-1)]; obj("dome plate", v, f[2:], "bplate", 0, solid=.03); obj("dome belt", v, f[:2], "player", 0, solid=.03)
        if lining: v = [P(i+u, j, -.035) for j in range(m) for u in (0, 1)]; obj("dome lining", v, f, "dkiron", 0); obj("lining band", [P(i+u, j, -.045) for j in (1, 2) for u in (0, 1)], [(0, 1, 3, 2)], "player", 0)
    for i in sorted({q % n for i in on for q in (i, i+1)}): tube([P(i, j, .012) for j in range(m)], .020, "gold", 4, "dome rib", cap=False, smooth=0); (tube([P(i, j, -.05) for j in range(m)], .016, "brass", 4, "dome rib", cap=False, smooth=0) if lining else None)
    for j in (2, 4): [tube([P(i, j, .012), P(i+1, j, .012)], .013, "gold", 4, "dome line", cap=False, smooth=0) for i in on]
    return P
def telescope(c, z, face, k=1.0, el=36):
    d = V((C(face)*C(el), Sn(face)*C(el), Sn(el))); o = V((*c, z)); s = V((-Sn(face), C(face), 0)); t = lambda x: o + d*x*k
    [tube([t(x0), t(x1)], q, mm, 14, nm, smooth=30) for x0, x1, q, mm, nm in ((.30, 1.05, .185, "black", "telescope"), (1.00, 1.75, .145, "brass", "telescope"), (1.70, 1.86, .175, "gold", "telescope hood"), (.98, 1.08, .205, "gold", "telescope ring"), (1.38, 1.43, .160, "copper", "telescope ring"))]; tube([t(1.862), t(1.866)], .135, "lens", 14, "telescope lens", smooth=0); [bar(V((*c, z-.36)) + V((d.x, d.y, 0))*.35*k + s*q*.24, o + d*.62*k + s*q*.21, .05, None, "dkiron", "telescope fork") for q in (-1, 1)]
def dome(c, r, z, h, face, n=14, tel=1.0):
    """Closed observatory: it turns with the ring gear under it, the telescope looks out of the one open slot."""
    group("Dome"); mover("dome", ["Dome"], "rock", (*c, z), tilt=.13, beat=16.0); f0 = round(face/(360/n) - .5); P = shell(c, r, z, h, n, (f0 % n,), blue=()); st = 360/n
    [bar(P(f0+u, j, .02), P(f0+u, j+1, .02), .055, .10, "gold", "slot rail", P(f0+u, j) - V((*c, z))) for u in (0, 1) for j in range(5)]; lathe([(r*.17, h*.985), (r*.17, h*1.05), (r*.09, h*1.10)], 12, (*c, z), "gold", name="dome cap", smooth=0)
    lathe([(r*.93, .02), (0, .02)], 20, (*c, z), "dkiron", name="dome floor", smooth=0); lathe([(r*.42, .03), (r*.42, h*.28), (r*.30, h*.36)], 12, (*c, z), "aether", name="dome lamp", smooth=0); lamp((*c, z+h*.45), "aether", 26); telescope(c, z+h*.36, (f0+.5)*st, tel)
def finial(c, z, h, L):
    group("Keep finial"); lathe([(.10, 0), (.13, .05), (.07, .12), (.05, .20)], 10, (*c, z), "gold", name="finial", smooth=0); cyl(.022, h, (*c, z+.16), "dkiron", 6, name="mast"); [torus((*c, z+.34+.13*i), .17-.025*i, .017, m="copper", n=18, k=5, name="mast coil") for i in range(L+1)]; lathe([(0, 0), (.07, .06), (.085, .14), (.05, .24), (0, .28)], 8, (*c, z+.12+h), "aether", name="mast lamp", smooth=0)
def ring_gear(c, r, z, teeth, pins, beat=16.0):
    """Toothed ring the dome rides on, with its pinions."""
    group("Ring gear"); lathe([(r-.02, z-.14), (r-.02, z-.07), (r-.22, z-.04)], 32, (*c, 0), "dkiron", name="ring seat", smooth=30); g = f"Great ring {round(z)}"; group(g); mover(g.lower(), [g], "rock", (*c, z), tilt=.13, beat=beat); annulus(None, r, r-.18, .09, at((*c, z)), "brass", teeth=teeth, depth=.06, name="ring gear", bevel=0); group("Ring gear")
    for a in pins: p = pc(c, a, r+.20, z-.01); lathe([(.20, -.24), (.20, -.07), (.10, -.05)], 10, tuple(p), "dkiron", name="motor", smooth=0); g = f"Pinion {a} {round(z)}"; group(g); mover(g.lower(), [g], "rock", tuple(p), tilt=-.13*teeth/11, beat=beat); gear(at(tuple(p)), .235, 11, .09, "copper", 0, .42, name="pinion"); group("Ring gear")
def keep(L):
    c = C0; group("Keep"); lathe([(2.42, F), (2.27, 4.98)], 40, (*c, 0), "ashlar", name="keep base", smooth=40); lathe([(2.27, 4.96), (2.44, 5.02), (2.44, 5.12), (1.9, 5.12)], 40, (*c, 0), "stone2", name="keep cornice", smooth=30)
    lathe([(1.93, 5.10), (1.93, 6.86)], 32, (*c, 0), "cream", name="engine house", smooth=40); drum_cols(c, 2.18, 5.12, 1.64, 12, piston_col, 225+15, r=.092)
    for i in range(12): a = 225 + i*30; lattice(tuple(pc(c, a, 1.925, 5.50)), a+90, .50, .98, "aether" if i % 2 == 0 else "dark", 4, .05)
    lathe([(2.36, 6.72), (2.36, 6.80), (2.1, 6.82)], 40, (*c, 0), "dkiron", name="crosshead ring", smooth=30); lathe([(2.33, 6.80), (2.33, 6.97)], 40, (*c, 0), "player", name="keep band", smooth=40); [torus((*c, z), 2.33, .022, m="gold", n=40, k=4, name="keep line") for z in (6.80, 6.97)]; iris_roof(c, 2.64, 6.95, 1.50, 7.40, 12, .26, 225)
    zt = 7.62; lathe([(1.52, 7.34), (1.52, zt-.05)], 32, (*c, 0), "bplate", name="ring wall", smooth=40); ring_gear(c, 1.62, zt+.06, 72, (188, 262))
    if L == 1:
        group("Ring gear"); lathe([(1.34, zt), (1.34, zt+.56), (1.40, zt+.60), (1.40, zt+.68), (1.28, zt+.70)], 28, (*c, 0), "bplate", name="dome drum", smooth=30); [torus((*c, z), 1.36, .018, m="gold", n=36, k=4, name="drum line") for z in (zt+.20, zt+.54)]
        for i in range(14): p = pc(c, 225+i*360/14, 1.335, zt+.37); T = frame(p, (0, 0, 1), (C(225+i*360/14), Sn(225+i*360/14), 0)); lathe([(.095, 0), (.095, .035), (.07, .04)], 10, m="gold", T=T, name="porthole rim", smooth=0); lathe([(.07, .012), (0, .012)], 10, m="warm", T=T, name="porthole", smooth=0)
        dome(c, 1.36, zt+.68, 1.10, 200); finial(c, zt+.68+1.18, .66, 1); return
    # level 2 and up: the coil engine stands open between eight pistons
    z1 = 9.30; group("L2 Engine"); lathe([(1.42, zt), (1.42, zt+.12), (1.0, zt+.14)], 32, (*c, 0), "dkiron", name="engine bed", smooth=30); lathe([(.80, zt+.12), (.80, z1)], 24, (*c, 0), "aether", name="engine core", smooth=40); lamp((*c, (zt+z1)/2), "aether", 60, .6)
    nr = 11; [torus((*c, zt+.24 + i*(z1-zt-.36)/(nr-1)), .93, .040, m="copper", n=32, k=6, name="engine coil") for i in range(nr)]; [bar(pc(c, 22.5+i*45, .99, zt+.12), pc(c, 22.5+i*45, .99, z1), .07, .10, "dkiron", "coil bar", (C(22.5+i*45), Sn(22.5+i*45), 0)) for i in range(8)]
    drum_cols(c, 1.27, zt+.12, z1-zt-.12, 8, piston_col, 225, r=.085)
    lathe([(.9, z1), (1.44, z1), (1.44, z1+.05)], 32, (*c, 0), "dkiron", name="engine plate"); lathe([(1.43, z1+.04), (1.43, z1+.20)], 36, (*c, 0), "player", name="engine band", smooth=40); [torus((*c, z), 1.43, .020, m="gold", n=36, k=4, name="keep line") for z in (z1+.04, z1+.20)]; lathe([(1.43, z1+.20), (1.36, z1+.24), (1.0, z1+.25)], 36, (*c, 0), "dkiron", name="engine deck", smooth=30)
    group("L2 Aether mains")
    for a, sx, sy in ((135, -1, 1), (-45, 1, -1), (45, 1, 1)):
        q = V((sx*(TC-.84), sy*(TC-.84), 5.74)); P = [tuple(pc(c, a, 1.38, zt+.42)), tuple(pc(c, a, 2.05, zt+.66)), tuple(q + V((-sx*.24, -sy*.24, 1.70))), tuple(q)]; pipe(P, .075, "brass", 18, .85); u = V((-Sn(a), C(a), 0))*.15; pipe([tuple(V(p)+u) for p in P], .032, "copper", 16, 1.7, "gold", 6); valve(tuple(spline(P, .34) + V((0, 0, .20))), (0, 0, 1), .11)
    z2 = z1+.30; ring_gear(c, 1.30, z2+.02, 60, (188, 262), 16.0)
    if L == 2: group("Ring gear"); lathe([(1.10, z2), (1.10, z2+.16), (1.14, z2+.20)], 28, (*c, 0), "bplate", name="dome drum", smooth=30); dome(c, 1.12, z2+.19, .95, 200, 12, .88); finial(c, z2+.19+1.02, .72, 2); return
    orrery(c, z2, L)
def orrery(c, z, L):
    """The dome has opened like a shell. Between its halves an orrery turns round a sphere of aether."""
    group("L3 Shell"); r, h, n, op = 1.14, 1.0, 14, 47
    for a in (135, -45):
        e = V((C(a), Sn(a), 0)); hinge = V((*c, z+.12)) + e*r; T = Matrix.Translation(hinge) @ Matrix.Rotation(D(op), 4, V((-Sn(a), C(a), 0))) @ Matrix.Translation(-hinge); f0 = round((a % 360)/(360/n) - .5); keep_ = [(f0 + q) % n for q in (-2, -1, 0, 1, 2)]; shell(c, r, z+.12, h, n, [i for i in range(n) if i not in keep_], T, lining=True)
        s = V((-Sn(a), C(a), 0)); [tube([hinge + s*q*.5 - s*.07 - V((0, 0, .02)), hinge + s*q*.5 + s*.07 - V((0, 0, .02))], .07, "gold", 8, "hinge", smooth=0) for q in (-1, 0, 1)]
        for q in (-1, 1): p0 = hinge + e*.02 + s*q*.30 - V((0, 0, .20)); p1 = T @ (V((*c, z+.12)) + e*r*.95 + s*q*.26 + V((0, 0, h*.42))); m = p0.lerp(p1, .55); tube([p0, m], .042, "red", 8, "shell piston", smooth=30); tube([m, p1], .022, "brass", 7, "piston rod")
    group("L3 Core"); lathe([(.62, z+.06), (.62, z+.20), (.40, z+.27), (.31, z+.60), (.38, z+.67), (.38, z+.73), (.10, z+.77)], 16, (*c, 0), "brass", name="core stand", smooth=0); [torus((*c, z+q), .40-.12*(q-.30), .022, m="copper", n=20, k=5, name="stand coil") for q in (.34, .41, .48, .55)]; zc = z + 1.74
    lathe([(.42*C(a), .42*Sn(a)) for a in range(-90, 91, 15)], 24, (*c, zc), "aether", name="core sphere", smooth=60); lamp((*c, zc), "aether", 80, .5); [tube([pc(c, a, .24, z+.72), pc(c, a, .33, zc-.60), pc(c, a, .42, zc-.22), pc(c, a, .435, zc-.06)], [.030, .026, .022, .010], "gold", 5, "core claw", smooth=0) for a in (0, 60, 120, 180, 240, 300)]
    cyl(.022, 2.05, (*c, zc+.40), "dkiron", 6, name="mast"); [torus((*c, zc+1.52+.11*i), .15-.022*i, .016, m="copper", n=16, k=4, name="mast coil") for i in range(4)]; lathe([(0, 0), (.065, .06), (.08, .13), (.045, .22), (0, .26)], 8, (*c, zc+2.42), "aether", name="mast lamp", smooth=0)
    for nm, R, w, rx, rz, turn, tk, mm in (("outer ring", 1.10, .085, 22, 30, 28, 52, "brass"), ("middle ring", .93, .07, 66, -20, -20, 0, "copper"), ("inner ring", .77, .06, 52, 85, 15, 0, "gold")):
        group("L3 " + nm); T = at((*c, zc), rz=rz, rx=rx); ax = T.to_3x3() @ V((0, 0, 1)) if tk else V((0, 0, 1)); mover(nm, ["L3 " + nm], "spin", (*c, zc), tuple(ax), turn=turn); annulus(None, R, R-w, .042, T, mm, teeth=tk, depth=.030, n=48, name="armillary ring", bevel=0)
        if tk: annulus(None, R-w*.60, R-w*.92, .050, T, "player", n=48, name="ring enamel", bevel=0)
        for s in (-1, 1): lathe([(.075*C(a), .075*Sn(a)) for a in range(-90, 91, 30)], 8, m="gold" if mm != "gold" else "copper", T=T @ Matrix.Translation((s*(R-w/2), 0, 0)), name="little planet", smooth=40)
    for nm, R, dz, a, rr, turn, mm, h0 in (("planet one", 1.40, .24, 210, .135, -34, "copper", 1.02), ("planet two", 1.62, -.06, 330, .175, 47, "brass", 1.22)):
        group("L3 " + nm); mover(nm, ["L3 " + nm], "spin", (*c, zc), turn=turn); p = pc(c, a, R, zc+dz); cyl(.05, .07, (*c, zc+h0-.035), "gold", 8, name="arm hub", smooth=0); path([tuple(pc(c, a, .04, zc+h0)), tuple(pc(c, a, R*.55, zc+h0+.13)), tuple(pc(c, a, R*.99, zc+h0-.26)), tuple(p)], .018, "gold", 5, 10, "planet arm"); lathe([(rr*C(b), rr*Sn(b)) for b in range(-90, 91, 20)], 14, tuple(p), mm, name="planet", smooth=50); annulus(None, rr*1.55, rr*1.25, .015, at(tuple(p), rz=a, rx=24), "gold", n=20, name="planet ring", bevel=0)

# ── the tinkerers' own clutter ──
def yard(L):
    group("Crane"); p = (-3.86, 1.18, 5.0); az = 262; e = crane(p, 2.15, 1.95, az, .95, .55, .42); T = frame(e - V((0, 0, .34)), (1, 0, 0), (.6, .75, .1)); gear(T, .27, 18, .07, "brass", 5, name="spare wheel"); [bar(e, e - V((0, 0, .16)) + V((q*.11, 0, 0)), .012, None, "black", "sling", (0, 1, 0)) for q in (-1, 1)]; lathe([(.03, 0), (.045, .04), (.02, .08)], 6, tuple(e - V((0, 0, .03))), "gold", name="hook", smooth=0)
    box(.42, .30, .26, (-3.80, -1.55, 5.0), "plank", 0, "tool chest", rz=8); box(.46, .33, .035, (-3.80, -1.55, 5.26), "gold", 0, "chest lid", rz=8); gear(at((-3.62, -1.10, 5.05), rz=20), .19, 14, .06, "copper", 4, name="spare wheel"); gear(at((-3.60, -1.08, 5.12), rz=50), .13, 11, .06, "brass", 0, .4, name="spare wheel")
    # inner faces of the far walls: mains, gauges and valves
    group("Wall mains")
    for z, r, m in ((4.62, .075, "brass"), (4.36, .045, "copper"), (4.18, .045, "copper")): pipe([(3.42, -2.3, z), (3.42, 2.3, z)], r, m, every=1.15); pipe([(-2.3, 3.42, z), (2.3, 3.42, z)], r, m, every=1.15)
    for v in (-1.3, .2, 1.5): valve((3.30, v, 4.62), (-1, 0, 0), .13); gauge((v, 3.36, 4.70), 0, .14, 50); gauge((3.36, v+.55, 4.72), -90, .14, 110)
def staple(p, rz, L=.46, up=True):
    """Iron cramp across a joint in the old stones, held by two gold bolts. rz turns local -Y outwards, p = its middle on the stone face."""
    q = lambda x, y, z: ctx_p(p, rz, (x, y, z)); w, h = (.085, L) if up else (L, .085); box(w, .07, h, q(0, -.02, -h/2), "dkiron", 0, "stone cramp", rz=rz)
    for s in (-1, 1): e = (0, s*(L/2-.05)) if up else (s*(L/2-.05), 0); box(.15, .08, .15, q(e[0], -.022, e[1]-.075), "dkiron", 0, "cramp plate", rz=rz); lathe([(.036, 0), (.030, .03), (0, .036)], 6, m="gold", T=at(q(e[0], -.062, e[1]), rz=rz, rx=90), name="cramp bolt", smooth=0)
def mending():
    """How the tinkerers patched the ruin: cramps over the joints of the four bases, straps round the old posts."""
    group("Stone cramps")
    for k, (sx, sy) in enumerate(CORN):
        R = random.Random(50+k)
        for ax in (0, 1):
            for z, u0, up in ((1.40, -.70, True), (1.40, .34, True), (2.45, -.18, True), (1.95, .72, False)):
                for i in range(1): d = 1.30 - .05*(z-.24) + .012; u = (u0 + R.uniform(-.10, .10))*(1 if (k + ax) % 2 else -1); p = (sx*(TC+d), sy*TC + u, z) if ax == 0 else (sx*TC + u, sy*(TC+d), z); staple(p, (sx*90) if ax == 0 else (0 if sy < 0 else 180), .46 if up else .52, up)
    for sd in ("left", "right", "back"):
        for y in (-1.15, 1.45):
            if sd == "back": y = {-1.15: -1.35, 1.45: 1.35}[y]
            a, b = side(sd, y-.62, y+.62, 4.70); [bar((*a, z), (*b, z), .05, .11, "dkiron", "post strap") for z in (1.55, 2.85)]; m = (V((*a, 0)) + V((*b, 0)))/2; o = V((*side(sd, -.01, .01, 1.0)[0], 0)).normalized(); t = (V((*b, 0)) - V((*a, 0))).normalized(); [lathe([(.040, 0), (.034, .03), (0, .036)], 6, m="gold", T=frame((m.x + t.x*u + o.x*.025, m.y + t.y*u + o.y*.025, z), t, (o.x, o.y, 0)), name="cramp bolt", smooth=0) for z in (1.55, 2.85) for u in (-.42, 0, .42)]
        a, b = side(sd, -.30, .60, 4.74); o = V((*side(sd, -.01, .01, 1.0)[0], 0)).normalized(); [pipe([(*q, F-.05), (*q, 1.10), (*q, 2.16), tuple(V((*q, 2.50)) - o*.34)], r, m_, 14, .74) for q, r, m_ in ((a, .065, "brass"), (b, .045, "copper"))]; c_ = V((*a, 1.62)) + o*.10; valve(tuple(c_), tuple(o), .12); rz = {"left": -90, "right": 90, "back": 180}[sd]; g = V((*b, 1.75)) + o*.03; gauge(tuple(g), rz, .13, 65)
def A_al5(L):
    group("Old stones: towers"); [old_tower(*CORN[k], (1.16, 1.05, .95), 11+k, k0=k) for k in range(4)]; [frus(2.36, 2.36, 2.08, 2.08, 3.0, (sx*TC, sy*TC, .30), "megadark", 0, "tower heart") for sx, sy in CORN]; notch(2*PO-.03); footing(); threshold()
    mending(); [tower(k, L) for k in range(4)]; [curtain(s, L) for s in ("left", "right", "back")]; gate(L); keep(L); yard(L)
states.BUILD["A", "al"] = A_al5
