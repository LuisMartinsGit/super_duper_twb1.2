"""Feraldis on ruin A: the blood forge hold. A sloped black stronghold with timber war galleries. Blood runs from the vat to the great wheel,
the wheel works the two bellows over the gate, the bellows feed the furnace in the keep and the furnace boils the vat. A level adds a storey, machinery and fire."""
from fort import *
from ruin_f import G1
from st_fe import log, stake, horn, crucible, fall, flames, blaze, breaking_wheel, tongue
K0, KW, KB = (.35, .78), 5.30, .058                                # keep: middle, width at the foot, slope
KT = 8.05                                                          # its fighting top
def fang(p, d, w, h, t=None, lean=.14, m="drock", seed=0):
    """A merlon like a tooth: a rough block with a broad foot and a hooked tip that leans out over the enemy. d = outward direction."""
    R = random.Random(seed*31 + 7); d = V((d[0], d[1], 0)).normalized(); s = V((-d.y, d.x, 0)); t = t or w*.80; P = []
    for z, k, kd, o in ((-.06, 1.0, 1.0, -.02), (h*.40, .94, .90, lean*.20), (h*.74, .60, .56, lean*.62), (h, .13, .16, lean*1.25)):
        for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1)): P.append(tuple(V(p) + s*x*w/2*k*R.uniform(.94, 1.05) + d*(y*t/2*kd*R.uniform(.94, 1.05) + o*h) + V((0, 0, z*R.uniform(.97, 1.03)))))
    hull(P, m, "fang", bevel=.02, wear=0, dissolve=4)
def dwall(a, b, z0, z1, t=.60, batter=0.0, seed=0, cell=(1.0, .68), core=True):
    """Black masonry; a->b is its outer face at the foot, outside on the right."""
    A, B = V((*a, 0)), V((*b, 0)); d = (B-A).normalized(); n = V((d.y, -d.x, 0)); A, B = A - n*t/2, B - n*t/2; L = (B-A).length; masonry(straight(tuple(A.to_2d()), tuple(B.to_2d()), t, batter, z1-z0, z0), L, z1-z0, seed=seed, cell=cell, t=t, m="drock", rough=.045, bevel=0, gap=.016, name="dark block")
    if core: c, L2, rz = seg(tuple(A.to_2d()), tuple(B.to_2d())); q = ctx_p((c.x, c.y, 0), rz, (0, .05, 0)); box(L2-.04, max(.1, t-.16), z1-z0-.06, (q[0], q[1], z0), "drock", 0, "wall core", rz=rz)
def dmass(c, w, z0, z1, b, seed=0, cell=(1.0, .70), t=.50):
    """Square black mass, w wide at the foot over everything, leaning in by b metres per metre."""
    h = w/2; H = z1-z0
    for i in range(4): (ax, ay), (bx, by) = CORN[i], CORN[(i+1) % 4]; k = h - t; dwall((c[0] + (ax*k if ay == by else ax*h), c[1] + (ay*k if ax == bx else ay*h)), (c[0] + (bx*k if ay == by else bx*h), c[1] + (by*k if ax == bx else by*h)), z0, z1, t, b, seed+i*7, cell, False)
    frus(w-.26, w-.26, w-.26-2*b*H, w-.26-2*b*H, H-.03, (c[0], c[1], z0), "drock", 0, "tower core")
def planks(w, d, z, c, along_x=True, n=None, seed=0, m="dtim", t=.10, name="deck plank"):
    """A deck of rough boards, none of them quite level."""
    R = random.Random(seed*3 + 1); W, D_ = (d, w) if along_x else (w, d); n = n or max(3, round(W/.44)); b = W/n
    for i in range(n): x = -W/2 + (i+.5)*b; L = D_*R.uniform(.985, 1.0); box(*((L, b*.955) if along_x else (b*.955, L)), t, (c[0] + (0 if along_x else x), c[1] + (x if along_x else 0), z + R.uniform(-.018, .018)), m, .012, name)
def gallery(a, b, z, h=1.25, out=.42, deep=1.05, seed=0, slits=3, rise=.62, struts=True):
    """War gallery: a covered timber fighting deck that overhangs the wall, with loopholes and a slab roof in the clan's colour. a->b = the wall face below."""
    c, L, rz = seg(a, b); q = lambda x, y, k: ctx_p((c.x, c.y, 0), rz, (x, y, k)); R = random.Random(seed*7 + 1); box(L, out+deep, .14, q(0, (deep-out)/2, z), "dtim", .015, "gallery floor", rz=rz); n = max(4, round(L/.46)); k = max(2, round(L/1.5)); sl = [-L/2 + (i+.5)*L/slits for i in range(slits)]
    for i in range(n):
        x = -L/2 + (i+.5)*L/n; hit = min(abs(x-s) for s in sl) < L/n*.55; hh = h*R.uniform(.93, 1.02)
        if hit: box(L/n*.95, .10, hh*.42, q(x, -out, z+.10), "dtim", .012, "gallery plank", rz=rz); box(L/n*.95, .10, hh*.30, q(x, -out, z+.10+hh*.70), "dtim", .012, "gallery plank", rz=rz); box(L/n*.95, .04, hh*.30, q(x, -out+.06, z+.10+hh*.41), "blood", 0, "loophole", rz=rz)
        else: box(L/n*.95, .10, hh, q(x, -out, z+.10), "dtim", .012, "gallery plank", rz=rz+R.uniform(-1.5, 1.5))
    for i in range(k+1):
        x = -L/2+.10 + i*(L-.2)/k; box(.20, .20, h+.10, q(x, -out-.03, z+.02), "dtim", .02, "gallery post", rz=rz)
        if struts: beam3(q(x, .12, z-.85), q(x, -out+.04, z+.02), .22)
        beam3(q(-L/2 - .12 + i*(L+.24)/k, -out-.26, z+h+.09), q(-L/2 - .12 + i*(L+.24)/k, deep+.08, z+h+.20+rise*1.02), .13)
    for i in range(k): x0, x1 = -L/2 - .10 + i*(L+.2)/k, -L/2 - .10 + (i+1)*(L+.2)/k; dz = R.uniform(-.03, .03); sheet(lambda u, v, x0=x0, x1=x1, dz=dz: V(q(x0 + (x1-x0)*(.012+.976*u), -out-.22 + (out+deep+.28)*v, z+h+.06+dz + rise*v)), 2, 3, "slate", .12, "gallery roof", 0, off=1); xm = (x0+x1)/2; tube([V(q(xm, -out-.23 + (out+deep+.28)*v, z+h+.20+dz + rise*v)) for v in (.0, 1.0)], .045, "slate", 4, "roof batten", smooth=0)
def hip_corner(P, z, h, out, deep, rise):
    """Closes the corner between two gallery roofs. P = (corner of the wall, outward signs)."""
    (x, y), (sx, sy) = P; e = out+.22; a0, a1 = V((x - sx*.10, y + sy*e, z+h+.06)), V((x + sx*e, y - sy*.10, z+h+.06)); o = V((x + sx*e, y + sy*e, z+h+.05)); d = deep+.06; i = V((x - sx*d, y - sy*d, z+h+.06+rise)); k0, k1 = V((x - sx*.10, y - sy*d, z+h+.06+rise)), V((x - sx*d, y - sy*.10, z+h+.06+rise))
    for A, B in ((a0, k0), (a1, k1)): sheet(lambda u, v, A=A, B=B: A.lerp(o, u).lerp(B.lerp(i, u*.15), v), 1, 2, "slate", .12, "gallery roof", 0, off=1)
    beam3(i + V((0, 0, .16)), o + V((sx*.10, sy*.10, .06)), .15, name="hip timber")
def corner_timbers(c, H, b, z0, z1, r, shoes, top=.10):
    """Tree trunks that hold the corners of a sloped mass, shod with iron."""
    for ax, ay in CORN:
        f = lambda z, k=0: (c[0]+ax*(H-b*(z-z0)-k), c[1]+ay*(H-b*(z-z0)-k), z); tube([f(z0-.06, .05), f(z1+top, .05)], r, "dtim", 4, "corner timber", smooth=0); [box(r*1.95, r*1.95, .22, (*f(z, .05)[:2], z-.11), "iron", .02, "iron shoe") for z in shoes]
def tower(k, L):
    sx, sy = CORN[k]; c = (sx*TC, sy*TC); z0 = 3.34; zt = 6.10 + .35*(L-1); group("Towers"); w = 2.56; b = .045; H = w/2; h1 = H - b*(zt-z0)
    dmass(c, w, z0-.04, zt, b, 60+k*9, (1.30, .90)); corner_timbers(c, H-.13, b, z0, zt, .25, (z0+.30, zt-.62)); W = 2*h1 + .30; box(W, W, .20, (*c, zt-.08), "dtim", .03, "tower deck"); planks(W-.30, W-.30, zt+.10, c, k % 2 == 0, 4, k); [beam3((c[0]+ax*(h1-.2), c[1]+ay*(h1-.2), zt-.80), (c[0]+ax*(W/2-.04), c[1]+ay*(W/2-.04), zt-.04), .18) for ax, ay in CORN]
    for i, (ax, ay) in enumerate(CORN): fang((c[0]+ax*(W/2-.39), c[1]+ay*(W/2-.39), zt+.12), (ax, ay), .70, 1.42, .70, .0, seed=k*10+i)
    for i, (dx, dy) in enumerate(((1, 0), (0, 1), (-1, 0), (0, -1))): fang((c[0]+dx*(W/2-.24), c[1]+dy*(W/2-.24), zt+.12), (dx, dy), .56, .86, .42, .03, seed=k*10+5+i)
    for dx, dy in ((-1, 0), (0, -1)):
        q = (c[0]+dx*(H-b*1.4-.01), c[1]+dy*(H-b*1.2-.01), z0+.66); murder_slit(q, 90 if dx > 0 else -90 if dx < 0 else 180 if dy > 0 else 0, .19, 1.02)
    group("Watch fires"); lathe([(.24, 0), (.20, .16), (.44, .40), (.54, .62), (.45, .62), (.38, .50)], 8, (*c, zt+.18), "iron", name="fire basket", smooth=0); cyl(.44, .05, (*c, zt+.68), "fire", 8, name="coals"); [tongue((c[0]+x, c[1]+y, zt+.64), hh, .17, (.14+.2*x, -.14+.2*y)) for x, y, hh in ((0, .02, 1.0), (.20, .08, .58), (-.17, .12, .70), (.03, -.20, .52))]; lamp((*c, zt+1.5), "fire", 22)
def murder_slit(p, rz, w, h):
    """Tall firing slit in an iron frame, red light set back inside it. rz turns local -Y outwards."""
    q = lambda x, y, z: ctx_p(p, rz, (x, y, z)); [box(.15, .20, h+.10, q(s*(w/2+.075), -.03, -.05), "iron", .02, "slit jamb", rz=rz) for s in (-1, 1)]; box(w+.46, .24, .20, q(0, -.05, h), "drock", .025, "slit lintel", rz=rz); box(w+.40, .22, .14, q(0, -.04, -.16), "drock", .02, "slit sill", rz=rz); box(w, .10, h, q(0, -.06, 0), "blood", 0, "lit slit", rz=rz)
def curtain(s, L):
    group("Old stones: walls"); [old_wall(*side(s, y0, y1, 4.14), F-.08, (1.06, 1.0, .98), 1.0, sd) for y0, y1, sd in ((-2.40, -1.66, 30), (-.64, .94, 31), (1.98, 2.40, 32))]
    group("Black walls"); sd = dict(left=1, right=2, back=3)[s]; [dwall(*side(s, y0, y1, 4.42), HB-.06, ZB-.02, .70, .01, 11*sd+i) for i, (y0, y1) in enumerate(((-2.45, -1.60), (1.92, 2.45)))]
    for y in (-1.15, 1.45): p, rz = along(*side(s, y-.01, y+.01, 4.12), 1)[0]; [box(1.22, 1.22, .20, (p.x, p.y, z), "iron", .02, "iron strap", rz=rz) for z in (1.45, 2.85)]
    dwall(*side(s, -2.45, 2.45, 4.42), ZB-.06, 4.80, .92, .0, 71+sd, (1.35, .66)); group("War galleries"); gallery(*side(s, -2.34, 2.34, 4.42), 4.70, 1.00, .28, 1.0, 5+sd, 3, .50)
    a, b = side(s, -.62, .92, 4.34); p, rz = along(a, b, 1)[0]; group("War banners"); war_banner(tuple(ctx_p((p.x, p.y, 3.86), rz, (0, -.22, 0))), .92, 2.10, rz, 3+sd)
LUNG = (.80, 1.55); LL = 1.84                                     # how far each of the two bellows is open, and their length
def wheel(c, R, w, paddles=14):
    """The great wheel: bigwheel without its blood, plus one filled scoop per paddle on the falling side only."""
    B = at(c); T = lambda x: B @ at((x, 0, 0), ry=90)
    for x in (-w/2, w/2):
        annulus(None, R, R-.28, .15, T(x), "dtim", n=32, name="wheel rim"); annulus(None, R*.52, R*.52-.14, .11, T(x), "iron", n=24, name="inner hoop")
        for i in range(8): p, q = B @ V((x, .22*C(i*45), .22*Sn(i*45))), B @ V((x, (R-.12)*C(i*45), (R-.12)*Sn(i*45))); beam3(p, q, .18, name="spoke")
    tube([B @ V((-w/2-.50, 0, 0)), B @ V((w/2+.50, 0, 0))], .15, "iron", 10, "axle"); tube([B @ V((-w/2-.10, 0, 0)), B @ V((w/2+.10, 0, 0))], .34, "iron", 10, "hub", smooth=0)
    for i in range(paddles):
        a = (i+.5)*360/paddles; o = box(w+.06, .46, .07, (0, 0, 0), "dtim", .01, "paddle"); o.matrix_world = ctx["T"] @ B @ Matrix.Rotation(D(a), 4, "X") @ Matrix.Translation((0, R-.16, 0)); b = a + 180/paddles; [spike(B @ V((x, (R-.01)*C(b), (R-.01)*Sn(b))), B.to_3x3() @ V((0, C(b), Sn(b))), .24, .05) for x in (-w/2, w/2)]
    for i in range(paddles):
        a = (i+.5)*360/paddles % 360; o = box(w-.05, .30, .05, (0, 0, 0), "blood", 0, "blood in paddle"); o.matrix_world = ctx["T"] @ B @ Matrix.Rotation(D(a), 4, "X") @ Matrix.Translation((0, R-.18, .055)); o["fill"] = round(a, 3)
def lung(x, L, flip):
    """One of the two bellows over the gate: nozzle in the furnace mouth, lever over the battlements."""
    y1 = K0[1] - KW/2 + KB*(7.4-F); y = y1 - .62; tip = V(bellows((x, y, 7.42), LL, 1.62, LUNG[flip], 0, 0)); mover("bellows " + "AB"[flip], ["Bellows " + "AB"[flip]], "bellows", (x, y, 7.52), (1, 0, 0), rest=math.atan2(LUNG[flip], LL), lo=math.atan2(LUNG[0], LL), hi=math.atan2(LUNG[1], LL), phase=flip, beat=4.0); return tip
def gate(L):
    group("Gate"); [box(1.40, 1.68, .24, (s*G1, -3.72, z), "iron", .02, "iron strap") for s in (-1, 1) for z in (1.45, 3.60)]; [box(.34, 1.80, 1.32, (x, -3.72, 4.73), "iron", .03, "beam clamp") for x in (-2.05, 2.05)]
    for x in [-1.05+.30*i for i in range(8)]: tube([(x, -3.30, 2.05), (x, -3.30, 4.85)], .060, "iron", 5, "portcullis", smooth=0); spike((x, -3.30, 2.07), (0, 0, -1), .50, .08)
    [tube([(-1.15, -3.30, z), (1.15, -3.30, z)], .055, "iron", 5, "portcullis bar", smooth=0) for z in (2.25, 2.85, 3.45, 4.05)]; box(2.4, .16, 4.3, (0, -2.52, F), "dark", 0, "gate dark"); box(1.5, .06, 1.9, (0, -2.62, F), "blood", 0, "furnace glow"); lamp((0, -3.0, 1.3), "blood", 120, .5)
    [cage((s*.72, -4.08, 4.84), .92, .29, .42) for s in (-1, 1)]; torus((.05, -4.55, 5.40), .40, .05, at((.05, -4.55, 5.40), rx=87), "blood", 28, name="gate seal"); torus((.05, -4.55, 5.40), .20, .045, at((.05, -4.55, 5.40), rx=87), "blood", 20, name="gate seal")
    group("Gatehouse"); y0 = -4.42; dwall((-2.45, y0-.28), (2.45, y0-.28), 5.90, 7.06, 1.70, .05, 90, (1.40, .60)); box(4.9, 1.92, .16, (0, y0+.91, 7.02), "dtim", .03, "gate deck"); planks(4.86, 1.86, 7.16, (0, y0+.94), False, 11, 9); box(3.95, 1.16, .16, (.46, y0+2.44, 7.02), "dtim", .03, "gate deck"); planks(3.90, 1.14, 7.16, (.46, y0+2.44), False, 9, 10)
    [(box(.86, .12, .22, (s*1.22, y0-.27, 6.30), "blood", 0, "gate eye", ry=s*-13), box(1.12, .30, .16, (s*1.22, y0-.24, 6.51), "iron", .02, "eye brow", ry=s*-13), box(1.06, .24, .10, (s*1.22, y0-.24, 6.18), "iron", .02, "eye brow", ry=s*-13)) for s in (-1, 1)]
    [fang((x, y0-.05, 7.18), (0, -1), .66, h, .52, .03, seed=130+i) for i, (x, h) in enumerate(((-2.12, 1.30), (2.12, 1.30), (0, 1.25)))]; [fang((x, y0-.08, 7.18), (0, -1), .46, .62, .38, .03, seed=140+i) for i, x in enumerate((-1.56, -.62, .62, 1.56))]
    # a rocker beam on one post hauls the two bellows by turns
    tips = [(group(("Bellows A", "Bellows B")[i]), lung(x, L, i))[1] for i, x in enumerate((-1.20, 1.20))]; yb = max(t.y for t in tips) + .10; zp = 9.30; sl = (tips[1].z - tips[0].z)/2.40*.92; e = lambda x: V((x, yb, zp + sl*x))
    group("Rocker post"); [beam3((s*.11, yb+.50, 7.2), (s*.11, yb, zp+.05), .20) for s in (-1, 1)]; [beam3((s*.11, yb-.36, 7.2), (s*.11, yb, zp-.10), .18) for s in (-1, 1)]; group("Rocker beam"); mover("rocker beam", ["Rocker beam"], "rock", (0, yb, zp), (0, -1, 0), tilt=math.atan(sl), beat=4.0); [mover("chain " + "AB"[i], ["Chain " + "AB"[i]], "lift", tuple(t), rise=abs(sl)*1.272*(1 if i == 0 else -1), beat=4.0) for i, t in enumerate(tips)]; tube([e(-1.50), e(0), e(1.50)], [.17, .23, .17], "dtim", 4, "rocker beam", smooth=0); tube([(-.42, yb, zp), (.42, yb, zp)], .13, "iron", 8, "rocker pin", smooth=0); [tube([e(x-.09), e(x+.09)], .25, "iron", 4, "rocker strap", smooth=0) for x in (-1.30, -.56, .56, 1.30)]; [(group(("Chain A", "Chain B")[i]), chain(tuple(e(t.x*1.06) - V((0, 0, .12))), tuple(t))) for i, t in enumerate(tips)]
    group("Furnace mouths"); y1 = K0[1] - KW/2 + KB*(7.4-F); [maw((x, y1+.02, 7.14), .92, .74, 0, 4, "fire", "drock", .14) for x in (-1.20, 1.20)]; lamp((0, y1-.7, 8.3), "fire", 42)
def keep_stage(c, w, z0, z1, b, sd, cell, nm, timb, shoes):
    group(nm); dmass(c, w, z0, z1, b, sd, cell); corner_timbers(c, w/2-.15, b, z0, z1, timb, shoes, .12); return w/2 - b*(z1-z0)
def crown(c, h, z, n, fw, fh, sd, nm, deck=.22, skip=(), hole=None):
    """Fanged fighting top."""
    group(nm); W = 2*h + deck*2; box(W, W, .24, (*c, z-.10), "dtim", .04, "keep deck"); planks(W-.36, W-.36, z+.12, c, True, None, sd)
    for i, (ax, ay) in enumerate(CORN):
        if ("c", i) not in skip: fang((c[0]+ax*(W/2-fw*.52), c[1]+ay*(W/2-fw*.52), z+.13), (ax, ay), fw*1.16, fh*1.45, fw*1.16, .15, seed=sd+i)
    for j, (a, b) in enumerate(((CORN[0], CORN[1]), (CORN[1], CORN[2]), (CORN[2], CORN[3]), (CORN[3], CORN[0]))):
        d = ((a[0]+b[0])/2, (a[1]+b[1])/2)
        for i in range(n):
            if (j, i) in skip: continue
            t = (i+1)/(n+1); x, y = a[0]+(b[0]-a[0])*t, a[1]+(b[1]-a[1])*t; m = W/2 - fw*.34; fang((c[0] + (x*(W/2-fw*.3) if d[0] == 0 else d[0]*m), c[1] + (y*(W/2-fw*.3) if d[1] == 0 else d[1]*m), z+.13), d, fw*.84, fh*(.80 if i % 2 else 1), fw*.60, .13, seed=sd+10*j+i)
def vat(K, z, R, h, grp):
    """The blood vat on its fire bed."""
    group(grp); lathe([(R*1.30, 0), (R*1.34, .10), (R*1.34, .40), (R*1.14, .44), (R*1.10, .26)], 12, (*K, z), "drock", name="fire bed", smooth=0); cyl(R*1.12, .05, (*K, z+.24), "fire", 16, name="coals"); [box(.42, .42, .62, tuple(pc(K, a, R*.86, z+.12)), "iron", .03, "vat foot", rz=a) for a in (0, 90, 180, 270)]
    crucible(K, z+.60, R, h, 180); lamp((*K, z+h+1.7), "blood", 45, .7); return z+.60
def A_fe(L):
    group("Old stones: towers"); [old_tower(*CORN[k], (1.16, 1.05, .95), 11+k, k0=k) for k in range(4)]; [box(TW+.02-.10*(z-.24), TW+.02-.10*(z-.24), .18, (sx*TC, sy*TC, z), "iron", .02, "iron band") for sx, sy in CORN for z in (1.32,)]
    [tower(k, L) for k in range(4)]; [curtain(s, L) for s in ("left", "right", "back")]; gate(L); c = K0
    h1 = keep_stage(c, KW, F, KT, KB, 3, (1.45, 1.00), "Keep", .30, (5.3, 7.4)); crown(c, h1, KT, 3, .80, 1.05, 200, "Keep crown", skip={(3, 1)} if L == 1 else {(3, 1), (0, 1), (3, 0), (3, 2), (0, 0), (0, 2), ("c", 0)} if False else {(3, 1)})
    group("Keep"); [murder_slit((c[0]+x, c[1]-KW/2+KB*(z+.5-F)-.05, z), 0, .20, 1.0) for x, z in ((-1.75, 5.6), (-.35, 5.6), (1.35, 5.6))]
    # the blood wheel on the left flank, between the towers and clear of both
    R1 = 1.90; W1 = (-2.80, .0, 6.56); group("Blood wheel"); mover("blood wheel", ["Blood wheel"], "spin", W1, (1, 0, 0), turn=14.0); wheel(W1, R1, .74); group("Wheel frame"); [beam3((W1[0]+s*.70, W1[1]+q*1.05, 4.55), (W1[0]+s*.70, W1[1], W1[2]+.12), .22) for s in (-1, 1) for q in (-1, 1)]; [box(.28, .52, .44, (W1[0]+s*.70, W1[1], W1[2]-.22), "iron", .04, "bearing") for s in (-1, 1)]; lamp((W1[0]-.2, W1[1], W1[2]-1.7), "blood", 55)
    if L == 1: K, zd, R, h = c, KT+.24, 1.16, 1.05
    else:
        z1 = (10.05, 10.75)[L-2]; K = (c[0]+.34, c[1]+.34); h2 = keep_stage(K, 3.56, KT-.05, z1, .045, 23, (1.25, .86), "L2 Upper keep", .24, (8.9, z1-.55)); group("L2 War galleries"); zg = z1-1.62; y = 1.78-.045*(zg-KT)
        [gallery((K[0]+a[0]*y, K[1]+a[1]*y), (K[0]+b_[0]*y, K[1]+b_[1]*y), zg, .92, .34, .50, 20+i, 2, .42) for i, (a, b_) in enumerate((((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))))]
        [murder_slit((K[0]+x, K[1]-1.78+.045*.7-.05, KT+.38), 0, .17, .62) for x in (-.8, .3)]; [murder_slit((K[0]-1.78+.045*.7-.05, K[1]+x, KT+.38), -90, .17, .62) for x in (-1.0, .85)]; [hip_corner(((K[0]+ax*y, K[1]+ay*y), (ax, ay)), zg, .92, .34, .50, .42) for ax, ay in CORN]; crown(K, h2, z1, 2, .60, .80, 300, "L2 Keep crown", .10, skip={(3, 0)}); zd, R, h = z1+.24, 1.06, 1.05
    zv = vat(K, zd, R, h, ("Crucible", "L2 Crucible", "L3 Crucible")[L-1]); rim = zv + h*.97; G_ = ("Hearth", "L2 Hearth", "L3 Hearth")[L-1]; group(G_); sector(R*1.17+.20, R*1.17-.02, .16, at((*K, rim-.02)), -6 if L > 1 else 10, 96 if L > 1 else 80, "iron", n=10, name="fire trough"); blaze(K, R*1.17+.09, rim, -4 if L > 1 else 12, 94 if L > 1 else 78, (6, 9, 10)[L-1], (.70, .95, 1.30)[L-1], 5); lamp((K[0]+.9, K[1]+.9, rim+1.0), "fire", 45)
    # the blood: out of the vat, down the keep, onto the wheel
    group("Blood chute"); xe = K[0]-R*1.05; top = (W1[0]+.02, W1[1]-.05, W1[2]+R1-.02)
    if L == 1: gutter([(xe, K[1], rim-.20), (c[0]-h1-.30, K[1]-.18, rim-.52), (W1[0]+.20, W1[1]+.18, W1[2]+R1+.56)], .28); fall([(W1[0]+.24, W1[1]+.20, W1[2]+R1+.60), (W1[0]+.10, W1[1]+.08, W1[2]+R1+.40), top], .17); beam3((c[0]-h1-.12, K[1]-.18, KT), (c[0]-h1-.12, K[1]-.18, rim-.62), .20)
    else:
        xf = K[0]-2.34; gutter([(xe, K[1]-.10, rim-.20), (xf+.10, K[1]-.10, rim-.38)], .34); fall([(xf+.16, K[1]-.10, rim-.34), (xf-.02, K[1]-.12, rim-.85), (xf-.02, K[1]-.14, KT+1.9), (xf-.02, K[1]-.14, KT+1.25)], .19); lathe([(.20, 0), (.44, .16), (.50, .42), (.40, .42), (.34, .26)], 8, (xf-.02, K[1]-.14, KT+.85), "iron", name="splash basin", smooth=0); cyl(.40, .05, (xf-.02, K[1]-.14, KT+1.16), "hot", 10, name="basin blood"); beam3((xf-.02, K[1]-.14, KT), (xf-.02, K[1]-.14, KT+.9), .26)
        gutter([(xf-.12, K[1]-.40, KT+1.12), (W1[0]+.18, W1[1]+.20, W1[2]+R1+.56)], .28); fall([(W1[0]+.22, W1[1]+.22, W1[2]+R1+.62), (W1[0]+.08, W1[1]+.08, W1[2]+R1+.40), top], .17)
        group("L2 Gibbets")
        for a in (135, -45): p0, p1 = pc(K, a, 1.9, zd-.30), pc(K, a, 3.05, zd-.02); beam3(p0, p1, .22, name="gibbet arm"); beam3(pc(K, a, 2.05, zd-1.0), pc(K, a, 2.75, zd-.14), .15); cage(tuple(p1 - V((0, 0, .10))), .95, .30, .35)
    if L >= 3:
        group("L3 Horns"); z = zd; [horn(K, a, [(1.30, z-.40), (2.15, z-.02), (2.92, z+.62), (3.34, z+1.50), (3.30, z+2.42), (2.86, z+3.20)], (.52, .06)) for a in (135, -45)]; [box(.86, .86, .40, tuple(pc(K, a, 1.55, z-.34)), "iron", .04, "horn socket", rz=a) for a in (135, -45)]
import states
states.BUILD["A", "fe"] = A_fe
