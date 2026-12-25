"""Runai on ruin A: the lifted kasbah. Blank desert walls with round towers guard a court that lies in the shade of dark silk; above it a cluster of
tapering towers floats on a well of sunlight, each corner of its platform hung from a balloon. A level lifts the citadel higher and grows its towers."""
from fort import *
from ruin_f import G1
C0 = (0, .45)
def lobed(c, prof, m, name, lobes=10, amp=.05, n=60, a0=0, cap=True):
    """Tapered round tower whose face swells into shallow half-round ribs."""
    w = lambda q: 1 + amp*(abs(math.sin(math.radians(lobes*(q*360/n - a0)/2))) - .5); loft([[V((c[0] + r*w(q)*C(q*360/n), c[1] + r*w(q)*Sn(q*360/n), z)) for q in range(n)] for r, z in prof], m, name=name, smooth=50, cap1=cap)
def step_merlon(p, rz, w=.56, h=.60, t=.34, m="adobe"):
    """The stepped merlon of a desert fort."""
    q = w/2; slab([(-q, 0), (q, 0), (q, .52*h), (q*.46, .52*h), (q*.46, h), (-q*.46, h), (-q*.46, .52*h), (-q, .52*h)], t, at(tuple(p), rz=rz), m, .03, "step merlon", 0)
def wall_merlons(a, b, z, n, w=.56, h=.60, t=.34, m="adobe"):
    for p, rz in along(a, b, n): step_merlon(ctx_p((p.x, p.y, z), rz, (0, t/2, 0)), rz, w, h, t, m)
def ring_merlons(c, r, z, n, w=.56, h=.58, t=.32, a0=0, m="adobe"): [step_merlon(pc(c, a0 + i*360/n, r-t/2, z), a0 + i*360/n + 90, w, h, t, m) for i in range(n)]
def pegs(P, L=.30, r=.045):
    """Palm-wood pegs left in the plaster, the ladder of every mud-brick wall."""
    for p, d in P: p, d = V(p), V(d).normalized(); tube([p - d*.06, p + d*L], r, "wood", 5, "wall peg", smooth=0)
def opening(p, rz, w, h, m="sun", frame=.07, mf="adobe", name="lit window", proud=.07):
    """Narrow pointed opening, light set back in a plaster frame; rz turns local -Y outwards."""
    slab(arch_poly(w, h, w+2*frame, h+frame*1.4, 4), proud*2, at(p, rz=rz), mf, .012, "window frame", 40); slab([(-w/2, 0), (w/2, 0), (w/2, h*.62), (0, h), (-w/2, h*.62)], .05, at(ctx_p(p, rz, (0, .0, 0)), rz=rz), m, 0, name, 0)
def tower(k, L):
    sx, sy = CORN[k]; c = (sx*TC, sy*TC); out = math.degrees(math.atan2(sy, sx)); z0 = 3.04; zt = 6.05 + .30*(L-1); group("Towers")
    lobed(c, [(1.27, z0-.10), (1.23, z0+.25), (1.10, z0+1.6), (1.01, zt-.50)], "adobe", "tower shaft", 8, .055, a0=out+22.5); lathe([(1.0, zt-.62), (1.10, zt-.57), (1.10, zt-.47), (1.0, zt-.42)], 28, (*c, 0), "trim", name="tower band")
    lathe([(1.02, zt-.46), (1.10, zt-.34), (1.30, zt-.02), (1.32, zt+.22), (1.00, zt+.22), (1.00, zt+.04), (.05, zt+.04)], 32, (*c, 0), "adobe", name="tower crown", smooth=30); ring_merlons(c, 1.32, zt+.20, 9, .60, .60, .34, out+20)
    pegs([(pc(c, out+22.5+i*45, 1.04, zt-.92), (C(out+22.5+i*45), Sn(out+22.5+i*45), 0)) for i in range(8)]); [opening(tuple(pc(c, a, 1.165, z0+.62)), a+90, .20, .92) for a in (180, 270)]
    group("Sun lamps"); lathe([(.32, 0), (.26, .10), (.13, .20), (.12, .46), (.32, .60), (.46, .80), (.40, .80), (.28, .66)], 16, (*c, zt+.04), "silver", name="lamp bowl", smooth=40); crystal(.60 + .12*L, .17 + .025*L, (*c, zt+.58), "sun", 6, name="tower sun")
def curtain(s, L):
    group("Old stones: walls"); [old_wall(*side(s, y0, y1, 4.14), F-.08, (1.0, .90), 1.0, sd) for y0, y1, sd in ((-2.40, -1.66, 30), (-.64, .94, 31), (1.98, 2.40, 32))]
    group("Curtain walls"); slab_wall(*side(s, -2.45, 2.45, 4.38), F, ZB, .86, "adobe", "curtain", batter=.02); a, b = side(s, -2.55, 2.55, 4.72); slab_wall(a, b, ZB-.05, 5.22, 1.16, "adobe", "wall head", batter=.05, bevel=.05)
    group("Battlements"); wall_merlons(*side(s, -2.42, 2.42, 4.66), 5.20, 6, .60, .62, .36); pegs([((p.x, p.y, 4.72), tuple(ctx_p((0, 0, 0), rz, (0, -1, 0)))) for p, rz in along(*side(s, -2.3, 2.3, 4.66), 6)], .28)
def awning(s, y0, y1, z=3.0):
    """A trader's awning in the bay between two old posts."""
    a, b = side(s, y0, y1, 4.36); c_, d_ = side(s, y0-.02, y1+.02, 4.82); sail((*a, z), (*b, z), (*d_, z-.44), (*c_, z-.44), .05, 4, .035, (-1, 0, 0) if s == "left" else (1, 0, 0), .20, 6, m=("silk2", "silk"), border=.14, ph=1.0, seed=4)
def court(L):
    """The whole ring of court between wall and keep lies in the shade of silk."""
    group("Silk"); zi, zo, i, o = 5.42, 4.94, 2.06, 3.60; c = C0
    for a, b, d, e, ov, sd in (((c[0]-i, 2.75), (c[0]-i, -1.75), (-o, -3.05), (-o, 3.05), (-1, 0, 0), 1), ((c[0]+i, -1.75), (c[0]+i, 2.75), (o, 3.05), (o, -3.05), (1, 0, 0), 4), ((2.2, c[1]+i), (-2.2, c[1]+i), (-3.05, o), (3.05, o), (0, 1, 0), 2), ((-2.2, c[1]-i), (2.2, c[1]-i), (2.95, -2.75), (-2.95, -2.75), (0, -1, 0), 7)): sail((*a, zi), (*b, zi), (*d, zo), (*e, zo), .22, 5, .15, ov, .16, 12, ph=.7*sd, seed=sd, border=.12)
def gate(L):
    group("Gate"); y0 = -4.36; ru_curtain((-1.16, -3.42), (1.16, -3.42), F+.05, F+4.36, .42, "silkd"); torus((.05, -4.55, 5.40), .40, .05, at((.05, -4.55, 5.40), rx=87), "sun", 28, name="gate seal"); torus((.05, -4.55, 5.40), .20, .045, at((.05, -4.55, 5.40), rx=87), "sun", 20, name="gate seal")
    # the portal: one tall pointed arch over the old gate, the highest thing on the wall
    group("Portal"); z0, z1 = 5.88, 8.10; frus(4.74, 1.50, 4.56, 1.36, z1-z0, (0, y0+.84, z0), "adobe", .05, "portal"); slab(arch_poly(2.30, 1.84, 3.94, 2.12, 8), .34, at((0, y0-.02, z0+.06)), "adobe", .03, "portal arch", 40); slab([(x, z) for x, z in arch_poly(2.26, 1.80, 2.26, 1.9, 8)[1:-3]], .05, at((0, y0+.10, z0+.06)), "sun", 0, "sun screen", 0)
    [slab([(-.026, 0), (.026, 0), (.026, h), (-.026, h)], .09, at((x, y0+.05, z0+.06)), "wood", 0, "screen bar") for x, h in ((-.84, .95), (-.56, 1.32), (-.28, 1.60), (0, 1.78), (.28, 1.60), (.56, 1.32), (.84, .95))]; [box(w, .09, .05, (0, y0+.05, z0+z), "wood", 0, "screen bar") for z, w in ((.42, 2.2), (.80, 2.1), (1.18, 1.5), (1.50, .9))]
    slab(arch_poly(2.30, 1.84, 2.60, 2.01, 8), .42, at((0, y0-.02, z0+.06)), "sand", .02, "arch rim", 40); [box(.30, .10, .30, (s*1.62, y0-.17, z0+1.42), "silver", .02, "portal boss", ry=45) for s in (-1, 1)]; wall_merlons((-2.20, y0+.10), (2.20, y0+.10), z1-.02, 6, .58, .62, .34); wall_merlons((2.20, y0+1.50), (-2.20, y0+1.50), z1-.02, 6, .58, .62, .34); [wall_merlons(a, b, z1-.02, 1, .58, .62, .34) for a, b in (((-2.28, y0+1.25), (-2.28, y0+.35)), ((2.28, y0+.35), (2.28, y0+1.25)))]
    for s in (-1, 1): lathe([(.33, 0), (.36, .10), (.30, .22), (.26, 1.95), (.35, 2.10), (.35, 2.24), (.20, 2.28)], 14, (s*2.24, y0+.02, z0), "adobe", name="portal turret", smooth=40); lathe([(.20, 0), (.30, .10), (.32, .24), (.24, .44), (.09, .60), (.04, .74), (0, .90)], 14, (s*2.24, y0+.02, z0+2.26), "silver", name="turret cap", smooth=50)
def lower_keep(L):
    c = C0; group("Lower keep"); z1 = 5.25; frus(4.45, 4.45, 4.12, 4.12, z1-F, (*c, F), "adobe", .05, "lower keep"); h = 2.12
    for a, b in (((-h, -h), (h, -h)), ((h, -h), (h, h)), ((h, h), (-h, h)), ((-h, h), (-h, -h))): wall_merlons((c[0]+a[0], c[1]+a[1]), (c[0]+b[0], c[1]+b[1]), z1-.02, 5, .60, .58, .34)
    group("Sun well"); lathe([(1.52, 0), (1.52, .22), (1.28, .22), (1.28, .06)], 32, (*c, z1), "silver", name="well rim", smooth=30); cyl(1.29, .05, (*c, z1+.10), "sun", 32, name="sun well"); lamp((*c, z1+.70), "sun", 85, .8)
def chs(c, w, ch, z):
    q = w/2; return [V((c[0]+x, c[1]+y, z)) for x, y in ((-q+ch, -q), (q-ch, -q), (q, -q+ch), (q, q-ch), (q-ch, q), (-q+ch, q), (-q, q-ch), (-q, -q+ch))]
def platform(c, w, ch, z, zr=1.15):
    """The floating base: a stepped root of old sandstone hanging free, a walled terrace on top."""
    loft([chs(c, w*k, ch*k, z+q*zr) for k, q in ((.12, -1.0), (.27, -.92), (.30, -.74), (.52, -.64), (.56, -.44), (.80, -.34), (.84, -.12), (1.0, -.02), (1.0, .30/zr), (1.05, .42/zr), (1.05, .64/zr))], "sand", name="hanging root", smooth=0, cap0=True); loft([chs(c, w*1.05-.60, ch*.90, z+.44), chs(c, w*1.05-.60, ch*.90, z+.46)], "floor", name="terrace floor", smooth=0, cap1=True)
    loft([chs(c, w*1.05-.60, ch*.90, z+.64), chs(c, w*1.05-.60, ch*.90, z+.44)], "sand", name="parapet inside", smooth=0); P = chs(c, w*1.05, ch, z+.62)
    for i in range(8): a, b = P[i], P[(i+1) % 8]; wall_merlons((a.x, a.y), (b.x, b.y), z+.62, 3 if i % 2 == 0 else 2, .56, .56, .30, "sand")
    loft([chs(c, w*1.012, ch, z+.02), chs(c, w*1.012, ch, z+.14)], "trim", name="root band", smooth=0)
    for i in range(0, 8, 2): a, b = P[i], P[i+1]; [opening((p.x, p.y, z-.02), rz, .01, .01) for p, rz in along((a.x, a.y), (b.x, b.y), 0)]
    return z+.46
def kasbah(c, w, z, h, nw=1, seed=0, face=(180, 270), wh=.80, batter=.045, zs=None):
    """One tapering mud-brick tower: blank below, a few narrow lights high up, a carved band and raised corners on top."""
    w1 = w - 2*batter*h; frus(w, w, w1, w1, h, (c[0], c[1], z), "sand", .05, "kasbah tower"); q = w1/2+.05; zt = z+h; box(2*q, 2*q, .12, (c[0], c[1], zt-.50), "trim", .012, "carved band"); box(2*q-.02, 2*q-.02, .40, (c[0], c[1], zt-.16), "sand", .03, "tower head"); zt += .22
    for i, (sx, sy) in enumerate(CORN): frus(.40, .40, .34, .34, .50, (c[0]+sx*(q-.20), c[1]+sy*(q-.20), zt), "sand", .03, "corner horn"); frus(.22, .22, .14, .14, .20, (c[0]+sx*(q-.17), c[1]+sy*(q-.17), zt+.49), "sand", .02, "corner horn tip")
    n = max(1, round((2*q-.95)/.62))
    for a, b in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))):
        if 2*q > 1.25: wall_merlons((c[0]+a[0]*q - (b[0]-a[0])/2*-.42, c[1]+a[1]*q - (b[1]-a[1])/2*-.42), (c[0]+b[0]*q - (b[0]-a[0])/2*.42, c[1]+b[1]*q - (b[1]-a[1])/2*.42), zt-.02, n, .46, .46, .26, "sand")
    for a in (0, 90, 180, 270):
        d = V((C(a), Sn(a), 0)); s = V((-d.y, d.x, 0)); zz = zs or z + h - 1.55
        for i in range(nw): x = (i - (nw-1)/2)*.62; r = w/2 - batter*(zz-z); p = V((c[0], c[1], zz)) + d*(r-.02) + s*x; opening(tuple(p), a+90, .19, wh, frame=.06, mf="sand")
    pegs([((c[0] + C(a)*(w/2-batter*(h-.85)) - Sn(a)*x*w1*.30, c[1] + Sn(a)*(w/2-batter*(h-.85)) + C(a)*x*w1*.30, z+h-.85), (C(a), Sn(a), 0)) for a in (180, 270, 0, 90) for x in (-1, 1)], .22, .038); return zt
def mirror(p, az, tilt, r=.62):
    """The burning mirror: a copper dish that gathers the light of its sun-stone and throws it at the enemy."""
    lathe([(.34, 0), (.28, .10), (.12, .18), (.10, .55)], 12, p, "silver", name="mirror foot", smooth=40); T = at((p[0], p[1], p[2]+.62)) @ Matrix.Rotation(D(az), 4, "Z") @ Matrix.Rotation(D(90-tilt), 4, "Y"); lathe([(.10, -.30), (r*.55, -.22), (r*.86, -.04), (r, .16), (r*.93, .16), (r*.78, -.02), (r*.48, -.15), (.0, -.20)], 20, T=T, m="silver", name="burning mirror", smooth=50)
    torus(None, r*.99, .045, T @ at((0, 0, .16)), "trim", 24, 5, name="mirror rim"); lathe([(.0, -.02), (.15, .14), (.17, .28), (.12, .42), (0, .58)], 6, T=T, m="sun", name="sun-stone", smooth=0); [tube([T @ V((r*.95*C(a), r*.95*Sn(a), .15)), T @ V((.10*C(a), .10*Sn(a), .30))], .022, "silver", 4, "mirror arm", smooth=0) for a in (90, 210, 330)]
def lifted_by(b, R, tip, z, c, tall):
    """A balloon over the end of an outrigger beam: it carries that corner of the citadel."""
    pr = [spline([(x, 0, y*tall) for x, y in ONION], i/20) for i in range(21)]; k = 360/12
    for i in range(12): sheet(lambda u, v, i=i: (lambda p, a: V((b[0] + p.x*R*(1 + .07*math.sin(math.pi*u)*min(1, p.x*1.6))*C(a), b[1] + p.x*R*(1 + .07*math.sin(math.pi*u)*min(1, p.x*1.6))*Sn(a), b[2] + p.z*R)))(pr[round(v*20)], (i+u)*k), 3, 20, "silk" if i % 2 else "silkd", .02, "balloon gore", 60, off=0)
    lathe([(p.x*R*1.10 + .02, p.z*R) for p in pr[17:]], 24, b, "silver", name="silver crown", smooth=40); torus((b[0], b[1], b[2]+.04*R*tall), R*1.08, .055, m="silver", n=40, k=5, name="load ring"); lathe([(.07, 0), (.14, .10), (.05, .18), (.09, .26), (0, .44)], 8, (b[0], b[1], b[2]+1.54*R*tall), "silver", name="finial")
    zm = b[2]-1.36*R*tall; lathe([(.15*R, -.12), (.21*R, 0), (.16*R, .16)], 16, (b[0], b[1], zm), "silver", name="mouth ring"); crystal(.62, .19, (b[0], b[1], zm-.62), "sun", 6, name="sun-stone")
    d = V((tip[0]-c[0], tip[1]-c[1], 0)).normalized(); s = V((-d.y, d.x, 0)); a = V((*tip, z)); [tube([a - d*1.65 + s*g*.46, a + s*g*.13], .11, "wood", 5, "outrigger", smooth=0) for g in (-1, 1)]; tube([a - d*1.45 - V((0, 0, .40)), a - d*.25 - V((0, 0, .06))], .09, "wood", 5, "outrigger strut", smooth=0); lathe([(.20, -.14), (.28, 0), (.20, .14)], 10, tuple(a), "silver", name="outrigger shoe")
    for i in range(6): q = 30 + i*60; p = pc(b, q, R*1.08, b[2]+.03); m = V((b[0] + .30*R*C(q), b[1] + .30*R*Sn(q), zm + .30*R*tall)); tube([p, p.lerp(m, .55) + V((C(q), Sn(q), 0))*.10*R, a + V((C(q)*.16, Sn(q)*.16, .08))], .034, "wood", 5, "rope", cap=False)
def A_ru(L):
    c = C0; group("Old stones: towers"); [old_tower(*CORN[k], (1.04, .94, .84), 11+k, k0=k) for k in range(4)]; [tower(k, L) for k in range(4)]; [curtain(s, L) for s in ("left", "right", "back")]; gate(L); lower_keep(L); court(L)
    group("Market"); awning("left", -.62, .92); jar((-4.72, -.32, F-.10), .52); jar((-4.77, .06, F-.10), .40); box(.32, .46, .36, (-4.78, .55, F-.10), "board", .03, "chest", rz=12)
    zb = (6.80, 7.05, 7.30)[L-1]; w, ch = 3.90, .98; group("Citadel"); zf = platform(c, w, ch, zb); crystal(.72, .22, (*c, zb-1.42), "sun", 6, name="sun-stone")
    H = ((2.45, 1.45, .95), (3.55, 2.25, 1.50), (4.20, 2.80, 1.95))[L-1]; q = lambda r, d: (c[0]+RD(r, d)[0], c[1]+RD(r, d)[1]); M, N, O = q(0, .62), q(-1.10, -.02), q(1.10, .02)
    group(("Citadel towers", "L2 Citadel towers", "L3 Citadel towers")[L-1]); zt = kasbah(M, 1.95, zf, H[0], 2, 1); kasbah(N, 1.22, zf, H[1], 1, 2, wh=.62); kasbah(O, 1.18, zf, H[2], 1, 3, wh=.55 if L > 1 else .40, zs=zf+H[2]-(1.35 if L > 1 else .98))
    if L >= 2: kasbah(q(-.38, 1.28) if L == 2 else q(-.45, 1.30), .98, zf, H[0]*.66, 1, 4, wh=.50)
    group("Terrace"); lathe([(.20, 0), (.27, .10), (.24, .34), (.30, .38), (.22, .38)], 10, (*q(-1.22, -1.02), zf), "silver", name="palm pot", smooth=40); palm((*q(-1.22, -1.02), zf+.30), 1.25, (-.10, -.06), 11, .56); [lathe([(.05, 0), (.22, .05), (.22, .15), (.05, .20)], 8, (*q(x, y), zf), "silk", name="cushion", smooth=50) for x, y in ((1.15, -1.05), (.85, -1.38))]; mirror((*q(0, -1.12), zf), 225, 14, .60)
    a, b, d_, e_ = q(-.62, .02), q(.62, .02), q(.98, -.86), q(-.98, -.86); 
    group("Banners"); [silk([tuple(pc(c, a, w*.525+.03, zb+.40)), tuple(pc(c, a, w*.525+.12, zb-.10)), tuple(pc(c, a, w*.525+.02, zb-.68)), tuple(pc(c, a, w*.525+.10, zb-1.12))], [.86, .90, .80, .12], (-Sn(a), C(a), 0), .03, 1.2, .04, "silk", 5, 12, True) for a in (180, 270)]
    mover("citadel", ["Citadel", "Citadel towers", "L2 Citadel towers", "L3 Citadel towers", "Terrace", "Banners", "Balloons", "L2 Cargo hoist", "L3 Sun beacon"], "bob", (*c, zb), bob=.08, beat=7.0)
    R = (.98, 1.10, 1.22)[L-1]; tall = 1.02; dist = (3.02, 3.10, 3.20)[L-1]; zc = zb + (2.20, 3.15, 3.70)[L-1]
    for i, (r, d, dz) in enumerate(((-dist, .05, 0), (dist, .05, 0), (0, dist-.1, -.35))): tip = q(r, d); bb = q(r*1.05, d*1.05 + .10); group("Balloons"); lifted_by((*bb, zc+dz), R, tip, zb+.05, c, tall)
    group(("Rising sand", "L2 Rising sand", "L3 Rising sand")[L-1]); mover("rising sand", ["Rising sand", "L2 Rising sand", "L3 Rising sand"], "spin", (*c, 5.4), turn=11.0); [swirl((*c, 5.42), c, [1.10, 1.95, 1.45], 5.50, zb-.10, .85, .08, a) for a in (200, 20)]
    if L >= 2: group("L2 Ring of light"); mover("ring of light", ["L2 Ring of light"], "spin", (*c, zb-.74), turn=-40.0, bob=.08, beat=7.0); sun_halo(c, zb-.74, 2.60, .13, 32, stones=(196, 318, 76) if L == 2 else (196, 254, 318, 14, 76, 136), size=(.60, .46, .74)); lamp((*c, zb-.8), "sun", 45, 1.2)
    if L >= 2: group("L2 Cargo hoist"); a = V((*q(-1.35, -1.55), zf+.30)); o = V((*q(-2.35, -2.75), zf+1.00)); tube([a, a.lerp(o, .5)+V((0, 0, .10)), o], .075, "wood", 6, "hoist arm", smooth=0); tube([o, o-V((0, 0, 1.45))], .026, "wood", 4, "hoist rope"); box(.50, .50, .44, tuple(o-V((0, 0, 1.90))), "board", .03, "cargo", rz=20); [box(.52, .06, .46, tuple(o-V((0, 0, 1.91))), "trim", 0, "cargo strap", rz=20+k) for k in (0, 90)]
    if L >= 3:
        group("L3 Sun beacon"); lathe([(.44, 0), (.34, .12), (.15, .24), (.14, .46), (.44, .66), (.60, .92), (.52, .92), (.36, .72)], 18, (*M, zt-.02), "silver", name="lamp bowl", smooth=40); crystal(1.25, .36, (*M, zt+.62), "sun", 6, name="sun-stone"); lamp((*M, zt+1.4), "sun", 60); [torus((*M, zt+1.10), .74+.18*i, .035, at((*M, zt+1.10), rz=30+80*i, rx=62), "sun", 32, 4, name="sun hoop") for i in range(2)]
import states
states.BUILD["A", "ru"] = A_ru
