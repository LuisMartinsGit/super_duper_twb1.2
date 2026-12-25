"""Alanthor on ruin A: the aether citadel. Roman walls and a great round keep raised on the old stones, with the aether engine locked inside the keep.
Level 1 lights it, level 2 winds it up a storey, level 3 opens the crown. Every level has the same four bastions: only height and machinery grow."""
from fort import *
from ruin_f import G1
C0 = (0, .45)                                                     # middle of the keep
def arch_shape(w, h, n=8): r = w/2; return [(-r, 0), (r, 0)] + [(r*math.cos(math.pi*i/n), h-r + r*math.sin(math.pi*i/n)) for i in range(n+1)]
def arch_slit(p, rz, w, h, glow="aether", name="arrow slit light", fr=.10, m="trim", deep=.12):
    """Round-headed opening: a raised stone frame with the light set back inside it. rz turns local -Y outwards, p = foot of the opening on the wall face."""
    slab(round_poly(w, h, w+2*fr, h+fr, 7), deep, at(p, rz=rz), m, .012, "slit frame", 40); q = ctx_p(p, rz, (0, deep*.12, 0)); slab(arch_shape(w, h, 7), deep*.5, at(q, rz=rz), glow, 0, name, 0)
def merlons(a, b, z, n, w=.50, h=.50, t=.36, cap="trim", skip=()):
    for i, (p, rz) in enumerate(along(a, b, n)):
        if i in skip: continue
        q = ctx_p((p.x, p.y, 0), rz, (0, t/2, 0)); box(w, t, h, (q[0], q[1], z), "lime", .03, "merlon", rz=rz); frus(w+.10, t+.10, w-.06, t-.06, .13, (q[0], q[1], z+h), cap, .015, "merlon cap", rz=rz)
def ring_merlons(c, r, z, n, w, h=.50, t=.34, a0=0, cap="trim", skip=()):
    for i in range(n):
        if i in skip: continue
        a = a0 + i*360/n; p = pc(c, a, r - t/2, z); box(w, t, h, tuple(p), "lime", .03, "merlon", rz=a+90); frus(w+.10, t+.10, w-.06, t-.06, .13, (p.x, p.y, z+h), cap, .015, "merlon cap", rz=a+90)
def al_banner(p, w, h, rz):
    """Long swallow-tailed banner on a brass bar; the emblem is the old builders' ring."""
    T = at(p, rz=rz); sheet(lambda u, v: T @ V(((u-.5)*w, -.10 - .035*math.sin(6.283*u + 1) * v, -h*v - (.16*w if v == 1 else 0)*(1 - abs(2*u-1))*-1)), 6, 6, "cloth", .025, "banner", 50); tube([T @ V((-w*.60, -.10, .02)), T @ V((w*.60, -.10, .02))], .045, "brass", 6, "banner bar", smooth=0)
    torus(None, w*.24, .035, T @ at((0, -.15, -h*.40), rx=90), "brass", 16, 4, name="banner ring"); [box(.05, .10, .14, tuple(T @ V((s*w*.42, -.05, -.04))), "brass", 0, "banner hook", rz=rz) for s in (-1, 1)]
def pylon(c, a, P, w=(.60, .16), d=(.52, .14), m="lime", n=12, name="crown pylon"):
    """Square-cut stone horn: a rectangular section swept along (radius, height) points."""
    R = []; ex = V((C(a), Sn(a), 0)); ey = V((-Sn(a), C(a), 0))
    for i in range(n+1):
        t = i/n; q = spline([(r, 0, z) for r, z in P], t); g = (spline([(r, 0, z) for r, z in P], min(1, t+.02)) - spline([(r, 0, z) for r, z in P], max(0, t-.02))).normalized(); nr = V((g.z, 0, -g.x)); ww, dd = w[0]+(w[1]-w[0])*t**1.2, d[0]+(d[1]-d[0])*t**1.2
        R.append([V((c[0], c[1], 0)) + ex*(q.x + nr.x*s2*dd/2) + V((0, 0, q.z + nr.z*s2*dd/2)) + ey*s1*ww/2 for s1, s2 in ((-1, 1), (1, 1), (1, -1), (-1, -1))])
    loft(R, m, name=name, smooth=0, cap0=True, cap1=True, bevel=.02); return R
def seam_roof(c, a, b, ra, z0, z1, up=.10, nseam=9):
    """The gatehouse roof: four sheets of enamelled metal with standing seams, brass on ridge and hips. Its corners lift a little, the one Japanese line."""
    P = lambda x, y, s: V((c[0]+x, c[1]+y, z0 + (z1-z0)*(s*.86 + .14*s*s) + up*(1-s)**2*(abs(x)/a)**6*(1 if s < 1 else 0)))
    for sg in (-1, 1): sheet(lambda u, v, sg=sg: P((2*u-1)*(a + (ra-a)*v), sg*b*(1-v), v), 10, 4, "roof", .07, "gate roof", 30, off=0); sheet(lambda u, v, sg=sg: P(sg*(a + (ra-a)*v), (2*u-1)*b*(1-v), v), 4, 4, "roof", .07, "gate roof", 30, off=0)
    for sg in (-1, 1):
        for i in range(1, nseam):
            x = -a + 2*a*i/nseam; vm = 1 if abs(x) <= ra else (a-abs(x))/(a-ra); tube([P(x, sg*b*(1-vm*j/3), vm*j/3) + V((0, 0, .045)) for j in range(4)], .030, "roof", 4, "gate roof seam", cap=False, smooth=0)
        for sx in (-1, 1): tube([P(sx*(a + (ra-a)*j/4), sg*b*(1-j/4), j/4) + V((0, 0, .05)) for j in range(5)], .050, "brass", 5, "roof hip", smooth=0)
    tube([P(-ra-.06, 0, 1) + V((0, 0, .06)), P(ra+.06, 0, 1) + V((0, 0, .06))], .065, "brass", 6, "roof ridge", smooth=0); [lathe([(.10, 0), (.06, .10), (.09, .16), (0, .34)], 7, tuple(P(s*(ra+.02), 0, 1) + V((0, 0, .08))), "brass", name="finial") for s in (-1, 1)]
def bastion(k, L):
    """Corner tower: old stone below, a limestone octagon above, an armoured gun cupola on the crown."""
    sx, sy = CORN[k]; c = (sx*TC, sy*TC); out = math.degrees(math.atan2(sy, sx)); z0 = 3.38; zt = 6.10 + .35*(L-1); group("Bastions")
    octo(c, [(1.31, z0-.08), (1.31, z0+.12), (1.19, z0+.34), (1.12, zt-.60)], "lime", "tower shaft"); octo(c, [(1.11, zt-.68), (1.20, zt-.62), (1.20, zt-.48), (1.11, zt-.42)], "brass", "tower band")
    octo(c, [(1.12, zt-.44), (1.32, zt-.04), (1.32, zt+.34), (1.00, zt+.34), (1.00, zt+.06), (.05, zt+.06)], "lime", "tower crown"); [box(.16, .24, .30, tuple(pc(c, a, 1.19, zt-.38)), "lime", .01, "corbel", rz=a+90) for a in [out + 22.5*i for i in range(16)]]; ring_merlons(c, 1.32, zt+.34, 8, .60, .46, a0=out, skip=(0,))
    faces = [a for a in range(0, 360, 45) if abs(((a-out+180) % 360) - 180) < 50 and a % 90 == 0]
    [arch_slit(tuple(pc(c, a, 1.17, z0+.72)), a+90, .20, 1.02) for a in faces]; al_banner(tuple(pc(c, out, 1.20, zt-.78)), .66, 1.62, out+90)
    # the cupola turns; the gun looks out through the gap in the battlements
    cyl(.84, .34, (*c, zt+.06), "plate", 16, name="cupola ring"); lathe([(.80, zt+.38), (.80, zt+.50)], 16, (*c, 0), "aether", name="cupola slot"); lathe([(.80, zt+.48), (.98, zt+.50), (.98, zt+.62), (.90, zt+.88), (.70, zt+1.12), (.40, zt+1.28), (.16, zt+1.33)], 24, (*c, 0), "roof", name="cupola", smooth=40)
    [tube([pc(c, out+22.5+i*45, r, z+.02) for r, z in ((.99, zt+.56), (.91, zt+.88), (.71, zt+1.12), (.41, zt+1.28), (.14, zt+1.34))], .038, "brass", 5, "cupola rib", cap=False) for i in range(8)]; torus((*c, zt+.56), .97, .055, m="brass", n=24, k=5, name="cupola rim")
    d = V((C(out)*.985, Sn(out)*.985, .17)); o = V((*c, zt+.56)); box(.62, .52, .46, tuple(o + d*.74 - V((0, 0, .20))), "brass", .04, "gun shield", rz=out+90); R1 = (1.66, 1.70, 1.70)[L-1]; g = (.16, .18, .20)[L-1]
    tube([o + d*.9, o + d*(R1-.26), o + d*(R1-.22), o + d*R1], [g, g*.90, g*1.34, g*1.34], "brass", 12, "aether gun", smooth=30); tube([o + d*(R1-.02), o + d*(R1+.012)], g*.92, "aether", 12, "gun eye"); [tube([o + d*(1.06 + i*.14), o + d*(1.12 + i*.14)], g*1.36, "aether" if L > 1 else "plate", 12, "gun coil", smooth=0) for i in range(L)]
    zc = zt+1.30; lathe([(.19, 0), (.13, .10), (.07, .18), (.10, .26), (.045, .34), (.045, .42)], 8, (*c, zc), "brass", name="finial")
    if L == 1: lathe([(.045, 0), (.09, .06), (0, .26)], 8, (*c, zc+.40), "brass", name="finial tip")
    else: h = .62 + .22*(L-2); cyl(.045, h, (*c, zc+.38), "silver", 6, name="aerial"); [torus((*c, zc+.50+i*.19), .23-.045*i, .038, m="brass", n=16, k=5, name="aerial coil") for i in range(L)]; crystal(.42 + .22*(L-2), .11 + .04*(L-2), (*c, zc+.34+h), "aether", 6, name="ward stone")
def curtain(s, L):
    """Curtain wall: the old posts and beam are its frame, limestone fills it, a Roman wall head stands on it."""
    group("Old stones: walls"); [old_wall(*side(s, y0, y1, 4.14), F-.08, (1.0, .90), 1.0, sd) for y0, y1, sd in ((-2.40, -1.66, 30), (-.64, .94, 31), (1.98, 2.40, 32))]
    group("Curtain walls"); slab_wall(*side(s, -2.45, 2.45, 4.30), F, ZB, .78, "lime", "curtain"); a, b = side(s, -.62, .92, 4.32); p, rz = along(a, b, 1)[0]; arch_slit((p.x, p.y, 2.28), rz, .92, .98, "stone", "blind arch", .14, "lime", .30); q = ctx_p((p.x, p.y, 0), rz, (0, .02, 0)); arch_slit((q[0], q[1], 2.38), rz, .20, .70)
    group("Battlements"); slab_wall(*side(s, -2.55, 2.55, 4.70), ZB-.04, 5.00, 1.16, "lime", "wall head"); slab_wall(*side(s, -2.55, 2.55, 4.82), 4.98, 5.14, 1.34, "trim", "wall walk"); slab_wall(*side(s, -2.52, 2.52, 4.78), 5.14, 5.46, .38, "lime", "parapet"); merlons(*side(s, -2.40, 2.40, 4.78), 5.46, 6)
    [box(.20, .24, .36, tuple(ctx_p((p.x, p.y, 0), rz, (0, 0, 0))[:2]) + (4.62,), "lime", .012, "corbel", rz=rz) for p, rz in along(*side(s, -2.4, 2.4, 4.72), 11)]
    if L >= 2:
        slab_wall(*side(s, -2.55, 2.55, 4.725), 4.36, 4.46, .10, "aether", "rampart light"); group("L2 Aether jars")
        for p, rz in along(*side(s, -1.75, 1.75, 3.78), 3): lathe([(.27, 0), (.27, .12), (.20, .18)], 10, (p.x, p.y, 5.14), "brass", name="jar foot"); cyl(.17, .46, (p.x, p.y, 5.30), "aether", 10, name="aether jar"); lathe([(.21, 0), (.21, .08), (.10, .16), (.06, .28)], 10, (p.x, p.y, 5.74), "brass", name="jar cap")
        a, b = side(s, -2.4, 2.4, 3.78); tube([(*a, 5.20), (*b, 5.20)], .06, "brass", 6, "jar pipe", smooth=0)
def gate(L):
    group("Gate"); slab(round_poly(1.72, 3.24, 2.44, 4.42, 10), .55, at((0, -3.22, F)), "lime", .02, "gate arch", 40); [slab(arch_shape(1.74, 3.22, 10)[:1] + [(0, 0), (0, 3.22)] + [(-x, z) for x, z in arch_shape(1.74, 3.22, 10)[2:7]][::-1] if s < 0 else [(0, 0)] + [(.87, 0)] + arch_shape(1.74, 3.22, 10)[2:7] + [(0, 3.22)], .16, at((0, -3.08, F)), "plate", .01, "gate leaf", 0) for s in (-1, 1)]
    [box(.80, .09, .17, (s*.44, -3.18, z), "brass", .01, "gate strap") for s in (-1, 1) for z in (.80, 1.62, 2.44)]; annulus(None, .44, .30, .10, at((0, -3.22, 1.72), rx=90), "brass", teeth=12, depth=.07, name="gate lock"); cyl(.29, .07, (0, -3.20, 1.72), "aether", 16, name="gate lock light", rx=90)
    torus((.05, -4.55, 5.40), .47, .06, at((.05, -4.55, 5.40), rx=87), "aether", 28, name="gate seal"); annulus((.05, -4.53, 5.40), .70, .54, .09, at((.05, -4.52, 5.40), rx=87), "brass", teeth=16, depth=.07, name="gate gear")
    for s in (-1, 1): box(.22, 1.82, 1.34, (s*2.06, -3.72, 4.71), "brass", .02, "beam strap"); [cyl(.055, .05, (s*2.06, -4.61, 4.95+.42*i), "trim", 6, name="rivet", rx=90) for i in range(3)]
    # the gatehouse storey: a gallery of round arches, battlements, one low roof
    group("Gatehouse"); y0 = -4.46; box(4.95, 1.66, 1.00, (0, y0+.83, 5.90), "lime", .02, "gatehouse"); [arch_slit((-1.80+.90*i, y0-.02, 6.02), 0, .34, .66, "aether", "gallery light", .10, "trim", .14) for i in range(5)]
    box(5.05, 1.90, .17, (0, y0+.83, 6.86), "trim", .02, "gatehouse walk"); [box(.18, .22, .26, (-2.25+.45*i, y0-.06, 6.62), "lime", .01, "corbel") for i in range(11)]; slab_wall((-2.45, y0-.10), (2.45, y0-.10), 7.03, 7.30, .36, "lime", "parapet"); merlons((-2.42, y0-.10), (2.42, y0-.10), 7.30, 6)
    box(3.6, .86, .52, (0, y0+1.06, 7.03), "wall", .02, "gate lodge"); seam_roof((0, y0+1.06), 2.12, .70, 1.50, 7.50, 8.10)
def stage(c, r, z0, z1, n_fin, w_fin, slit_z, crown, nm, win=.24, cap="trim", mw=.60):
    """One storey of the keep: a drum between stepped buttresses, with a crown of battlements. A slot of light faces the camera, never a buttress."""
    group(nm); lathe([(r+.12, z0), (r, z0+.5), (r-.04, z1)], 48, (*c, 0), "wall", name="keep drum", smooth=40); zm = z0 + (z1-z0)*.70
    for i in range(n_fin):
        a = 360/n_fin*(i+.5) + 225; p = pc(c, a, r+.12, z0); frus(w_fin, 1.0, w_fin*.90, .84, zm-z0, tuple(p), "lime", .03, "buttress", rz=a+90); q = pc(c, a, r+.08, zm); frus(w_fin*.90, .84, w_fin*.72, .50, .22, tuple(pc(c, a, r+.12, zm)), "trim", .015, "buttress step", rz=a+90); frus(w_fin*.72, .62, w_fin*.66, .52, z1-zm-.05, tuple(q), "lime", .025, "buttress", rz=a+90)
    for i in range(n_fin): a = 360/n_fin*i + 225; arch_slit(tuple(pc(c, a, r-.02, slit_z[0])), a+90, win, slit_z[1]-slit_z[0], "aether", "slit window", .11, "trim", .16)
    R = r + crown; lathe([(r-.05, z1-.12), (r+.10, z1), (R, z1+.38), (R, z1+.68), (R-.40, z1+.68), (R-.40, z1+.46), (.05, z1+.46)], 48, (*c, 0), "wall", name="keep crown", smooth=30)
    m = round(2*math.pi*R/.50); [box(.20, .34, .34, tuple(pc(c, i*360/m, R-.15, z1+.04)), "lime", .012, "corbel", rz=i*360/m+90) for i in range(m)]; n = max(12, round(2*math.pi*R/.92)); ring_merlons(c, R, z1+.68, n, 2*math.pi*R/n*mw, .50, .34, a0=225 + 180/n, cap=cap); return z1+.46
def eye_dome(c, r, z, h, tip, grp):
    """Armoured dome in the player's colour, with an open eye the core shines through."""
    pr = [(1.0, 0), (.985, .18), (.90, .52), (.72, .80), (.50, .95), (.33, 1.0)]; lathe([(r*x, z+h*y) for x, y in pr], 40, (*c, 0), "roof", name="dome", smooth=40); torus((*c, z+.05), r+.03, .09, m="brass", n=48, name="dome rim"); torus((*c, z+h*.52), r*.905, .045, m="brass", n=40, k=5, name="dome hoop")
    [tube([pc(c, 225+22.5+i*45, r*x*1.005, z+y*h+.03) for x, y in pr], .055, "brass", 5, "dome rib", cap=False) for i in range(8)]; torus((*c, z+h), r*.34, .085, m="brass", n=24, name="dome eye"); cyl(r*.31, .05, (*c, z+h-.05), "aether", 18, name="oculus light")
    group(grp); mover("core", [grp], "spin", (*c, z+h), only=["crystal"], turn=9.0, bob=.05, beat=4.5); crystal(tip, tip*.28, (*c, z+h-.10), "aether", 6, .60); [rib(c, i*90+45, [(r*.36, z+h), (r*.52, z+h+tip*.24), (r*.44, z+h+tip*.56), (r*.20, z+h+tip*.76)], (.07, .03), "brass") for i in range(4)]; lamp((*c, z+h+tip*.6), "aether", 50)
def A_al(L):
    group("Old stones: towers"); [old_tower(*CORN[k], (1.16, 1.05, .95), 11+k, k0=k) for k in range(4)]
    [bastion(k, L) for k in range(4)]; [curtain(s, L) for s in ("left", "right", "back")]; gate(L)
    c = C0; zc = stage(c, 2.24, F, 7.10, 8, .72, (4.95, 6.72), .50, "Keep", .28); torus((*c, 6.98), 2.27, .07, m="brass", n=48, name="keep band")
    if L == 1:
        group("Keep dome"); lathe([(1.86, zc-.05), (1.86, zc+.44), (1.98, zc+.54), (1.98, zc+.66), (1.70, zc+.66)], 48, (*c, 0), "wall", name="upper drum"); [arch_slit(tuple(pc(c, i*45+225, 1.85, zc+.08)), i*45+315, .20, .34, "aether", "slit window", .06, "trim", .08) for i in range(8)]; eye_dome(c, 1.80, zc+.64, 1.25, 1.0, "Core")
    if L >= 2:
        z1 = 9.62; r2 = 1.52; z2 = stage(c, r2, zc-.02, z1, 8, .42, (zc+.55, z1-.22), .44, "L2 Keep storey", .24, "brass" if L == 2 else "trim", .58)
        group("L2 Coils"); [(torus((*c, z), r2+.46, .10, m="brass", n=48, k=7, name="coil"), torus((*c, z), r2+.46, .125, m="plate", n=48, k=4, name="coil jacket") if False else None) for z in [zc+.62 + .30*i for i in range(4)]]; [box(.16, .30, 1.30, tuple(pc(c, i*45+247.5, r2+.46, zc+.44)), "plate", .015, "coil clamp", rz=i*45+337.5) for i in range(8)]
        group("L2 Aether mains")
        for a, sx, sy in ((135, -1, 1), (-45, 1, -1), (45, 1, 1)):
            q = V((sx*(TC-.70), sy*(TC-.70), 6.34 + .35*(L-1))); conduit([tuple(pc(c, a, 2.42, 7.62)), tuple(pc(c, a, 2.95, 8.62)), tuple(q + V((-sx*.10, -sy*.10, 1.75))), tuple(q + V((0, 0, .25)))], .19, 3); lathe([(.34, 0), (.34, .16), (.24, .26)], 10, tuple(q + V((0, 0, -.02))), "brass", name="main socket"); p = pc(c, a, 2.40, 7.42); lathe([(.36, 0), (.36, .18), (.25, .30)], 10, tuple(p), "brass", name="main socket")
    if L == 2: group("L2 Dome"); eye_dome(c, 1.34, z2+.02, 1.02, 1.05, "L2 Core")
    if L >= 3:
        z3 = z2; group("L3 Crown"); lathe([(1.26, z3-.02), (1.26, z3+.46), (1.40, z3+.56), (1.40, z3+.72), (1.12, z3+.72), (1.12, z3+.60)], 40, (*c, 0), "wall", name="core seat", smooth=30); lathe([(1.14, z3+.70), (.92, z3+.56), (.60, z3+.50), (.05, z3+.48)], 40, (*c, 0), "plate", name="core cradle", smooth=30); [arch_slit(tuple(pc(c, i*45+225, 1.25, z3+.06)), i*45+315, .18, .30, "aether", "slit window", .06, "trim", .08) for i in range(8)]
        P = [(1.56, z3-.20), (2.02, z3+.80), (2.20, z3+1.72), (2.19, z3+2.32), (2.05, z3+2.80)]
        for a in (180, 270, 0, 90): pylon(c, a, P); pylon(c, a, [(r+.27-.17*i/4, z) for i, (r, z) in enumerate(P)], (.24, .10), (.10, .06), "brass", 12, "pylon rail"); [box(.72-.10*j, .66-.10*j, .16, tuple(pc(c, a, x, z3+zz)), "brass", .02, "pylon shoe", rz=a+90) for j, (x, zz) in enumerate(((1.83, .32), (2.14, 1.52)))]
        group("L3 Core"); mover("core", ["L3 Core"], "spin", (*c, z3+2.0), only=["core crystal"], turn=12.0, bob=.07, beat=5.0); crystal(3.42, .67, (*c, z3+1.04), "aether", 6, .55, name="core crystal"); lamp((*c, z3+2.0), "aether", 110, .6); [torus((*c, z3+.98+.26*i), .92-.10*i, .05, m="brass", n=32, k=5, name="core coil") for i in range(2)]
        group("L3 Shield ring"); zr = z3+2.05; mover("shield ring", ["L3 Shield ring"], "spin", (*c, zr), turn=-18.0); annulus((*c, zr), 1.80, 1.44, .16, None, "brass", n=56, name="ring rim"); annulus((*c, zr+.02), 1.74, 1.50, .19, None, "roof", n=56, name="ring enamel", bevel=0); torus((*c, zr), 1.435, .05, m="aether", n=48, name="ring light"); [box(.34, .13, .22, tuple(pc(c, i*45+22.5, 1.62, zr-.11)), "brass", .015, "ring stud", rz=i*45+22.5) for i in range(8)]
import states
states.BUILD["A", "al"] = A_al
