"""The Hall of Arrows, 8 x 8 m, new ground: nothing stood here before. A black hall that turns its gable to the yard, and before the gable a fan of ten bows on one iron hub, drawn one after the other by a cam. On the right the lane, and at its end a
butt of black stone with the targets on it; on top of the butt stands what shows the path of the Hailbringer.
Level 1: a low hall, the fan over its door, a hand winch. Level 2: a fighting storey, the fan goes up with it, a treadwheel winds it. Level 3: a tower at the back of the hall with a second fan, and a trough of fire where the heads are dipped."""
from kit_fh import *
from fe5 import treadwheel
from b_bloodhall import axe
HX, FY = -1.0, -1.42                                                   # the middle of the hall, the plane of the great fan
def arrow(p, d, L, r=.035, face=(0, -1, 0), head=.30, w=.11, fl=.42, tip="fsteel"):
    """A great arrow from its nock p along d: broad steel head, vanes in the player's colour, both lying flat to face."""
    p, d = V(p), V(d).normalized(); f = V(face); f = (f - d*f.dot(d)).normalized(); o = d.cross(f); e = p + d*(L-head); RAW["tube"]([p, e + d*.05], r, "fpale", 6, "arrow shaft", smooth=50); c = [(0, -.35), (.30, -1), (1, 0), (.30, 1), (0, .35)]
    obj("arrow head", [e + d*x*head + o*y*w + f*z*(.030 if 0 < x < 1 else .018) for z in (-1, 1) for x, y in c], [(4, 3, 2, 1, 0), (5, 6, 7, 8, 9)] + [(i, (i+1) % 5, 5+(i+1) % 5, 5+i) for i in range(5)], tip, 0); RAW["tube"]([e - d*.07, e + d*.03], r*1.5, "firon", 6, "arrow socket", smooth=0)
    if fl:
        for g in (-1, 1): q = [(.06, .3), (.02, 1), (fl*.62, 1), (fl, .3)]; v = [p + d*x + o*g*(r*.4 + y*w*.95) + f*z*.014 for z in (-1, 1) for x, y in q]; obj("arrow vane", v, [(0, 1, 2, 3), (7, 6, 5, 4)] + [(i, i+4, (i+1) % 4+4, (i+1) % 4) for i in range(4)], "pshield", 0)
def bow(c, a, R, k, tip="fsteel"):
    """One arm of the fan: a stock out from the hub, a horn bow across it, its string drawn back, a great arrow laid on. k = how far it is drawn, 0 to 1."""
    d = V((C(a), 0, Sn(a))); o = V((-d.z, 0, d.x)); c = V(c); y = V((0, -1, 0)); s = R/2.35; w = .39*s; P = lambda r, u=0, f=0: c + d*r*R + o*u + y*f*s; beam(P(.13), P(.84), .115*s, .15*s, name="bow stock", up=(0, 1, 0))
    q = [P(.67, -w, .14), P(.80, -w*.68, .14), P(.825, 0, .14), P(.80, w*.68, .14), P(.67, w, .14)]; n = 8; W = [spline(q, i/n) for i in range(n+1)]; RAW["tube"](W, [s*(.030 + .046*(1-abs(2*i/n-1))) for i in range(n+1)], "hornt", 6, "bow limb", smooth=30); RAW["tube"]([P(.79, 0, .10), P(.87, 0, .10)], .085*s, "firon", 6, "bow clamp", smooth=0)
    nk = .56 - .22*k; RAW["tube"]([P(.67, -w, .14), P(nk, 0, .15), P(.67, w, .14)], .013*s, "rope", 4, "bow string", smooth=0); arrow(P(nk, 0, .19), d, (1.15-nk)*R, .036*s, (0, -1, 0), .50*s, .165*s, .46*s, tip)
def fan(c, R, seed=0, tip="fsteel", back=.5, n=10, a0=9, nm="Bow fan"):
    """Ten bows on one hub, spread like a tail. c = the middle of the hub; the cam that draws them turns before it."""
    c = V(c); s = R/2.35; Rn = random.Random(seed*3 + 1); group(nm); T = at(tuple(c), rx=90); y = V((0, 1, 0))
    for i in range(n): bow(c, a0 + (180-2*a0)*i/(n-1), R, (i*3 % n)/(n-1), tip)
    r = R*.60; q = [c + V((C(a), 0, Sn(a)))*r + y*.11*s for a in range(0, 181, 15)]; RAW["tube"](q, .055*s, "firon", 6, "fan hoop", smooth=30); lathe([(.36*s, -.10*s), (.40*s, 0), (.36*s, .10*s)], 12, m="fwheel", T=T, name="fan hub", smooth=0); lathe([(.42*s, -.05*s), (.42*s, .05*s)], 12, m="firon", T=T, name="hub band", smooth=0)
    group(nm + " cam"); mover(nm.lower() + " cam", [nm + " cam"], "spin", tuple(c), (0, -1, 0), turn=16.0*(1 if seed % 2 else -1)); Tc = at(tuple(c - y*.22*s), rx=90); annulus(None, .40*s, .27*s, .09*s, Tc, "firon", teeth=14, depth=.07*s, name="cam wheel", bevel=0); [RAW["bar"](Tc @ V((0, 0, .04*s)), Tc @ V((C(a)*.32*s, Sn(a)*.32*s, .04*s)), .09*s, .06*s, "firon", "cam spoke", (0, -1, 0)) for a in (0, 90, 180, 270)]; lathe([(.15*s, 0), (.13*s, .14*s), (0, .18*s)], 8, m="fsteel", T=Tc, name="cam boss", smooth=0)
    lathe([(.17*s, .06*s), (.17*s, .15*s), (0, .15*s)], 10, m="rust", T=Tc @ at((.18*s, 0, 0)), name="cam", smooth=0)
    group(nm + " frame"); [beam(tuple(c + V((g*.10*s, .02, -.2*s))), tuple(c + V((g*.62*s, back, -1.30*s))), .15*s, .16*s, name="fan strut", up=(0, 1, 0)) for g in (-1, 1)]; [beam(tuple(c + V((g*.60*R, .10*s, .02))), tuple(c + V((g*.52*R, back, -.42*s))), .12*s, .12*s, name="fan strut", up=(0, 1, 0)) for g in (-1, 1)]; box(.42*s, back, .30*s, tuple(c + V((0, back/2+.06, -.15*s))), "ftimber", 0, "fan bracket")
def target(p, r, seed=0, n=3):
    """A slice of a great trunk on a wall, a ring in the clan's colour, old blood run down from it, arrows and axes left in it. It faces -Y."""
    R = random.Random(seed*7 + 5); x, y, z = p; T = at(p, rx=90); lathe([(r, -.14), (r*1.03, 0), (r, .10), (0, .10)], 13, m="fpale", T=T, name="target", smooth=0); lathe([(r*1.05, -.05), (r*1.05, .05)], 13, m="firon", T=T, name="target band", smooth=0); [annulus(None, r*b, r*a, .02, T @ at((0, 0, .10)), m, n=14, name="target ring", bevel=0) for a, b, m in ((.62, .84, "pshield"), (.20, .40, "bloodm"))]
    ribbon([(x+.05, y-.13, z-r*.15), (x+.02, y-.15, z-r*.9), (x-.02, y-.12, z-r-.55)], (1, 0, 0), (.13, .20), seg=5, seed=seed, bulge=.1)
    for i in range(n): a = R.uniform(0, 360); q = R.uniform(.05, .6)*r; h = V((x+q*C(a), y-.02, z+q*Sn(a))); d = V((R.uniform(-.22, .22), 1, R.uniform(-.32, -.08))).normalized(); L = R.uniform(.72, .95); arrow(tuple(h - d*L), tuple(d), L+.2, .026, (0, 0, 1), .22, .08, .30)
def bundle(p, n, h, seed=0, spread=.10, lean=(0, 0), s=1.0, up=True):
    """Arrows standing in something, vanes up, or heads up."""
    R = random.Random(seed*5 + 3)
    for i in range(n): a = 360*i/n + R.uniform(-15, 15); q = spread*(0 if i == 0 else R.uniform(.6, 1)); d = V((C(a)*q*.8 + lean[0], Sn(a)*q*.8 + lean[1], 1)).normalized(); b = V(p) + V((C(a)*q, Sn(a)*q, 0)); L = h*R.uniform(.88, 1.1); arrow(tuple(b + d*L), tuple(-d), L, .028*s, (C(a+40), Sn(a+40), 0), .2*s, .085*s, .34*s) if up else arrow(tuple(b), tuple(d), L, .028*s, (C(a+40), Sn(a+40), 0), .32*s, .11*s, 0)
def harpoon(p, d, L, s=1.0, face=(0, -1, 0)):
    """A head as long as a man, two pairs of hooks on it."""
    p, d = V(p), V(d).normalized(); f = V(face); f = (f - d*f.dot(d)).normalized(); o = d.cross(f); RAW["tube"]([p, p+d*(L-.7*s)], .07*s, "ftimber", 7, "harpoon haft", smooth=50); e = p + d*(L-.75*s); RAW["tube"]([e - d*.22*s, e + d*.10*s], .11*s, "firon", 7, "harpoon socket", smooth=0); RAW["tube"]([e, e + d*.55*s], .06*s, "fsteel", 6, "harpoon neck", smooth=0); c = e + d*.42*s; q = [(0, -.10), (.12, -.23), (.80, 0), (.12, .23), (0, .10)]
    obj("harpoon head", [c + d*x*s + o*y*s + f*z*s*.045 for z in (-1, 1) for x, y in q], [(4, 3, 2, 1, 0), (5, 6, 7, 8, 9)] + [(i, (i+1) % 5, 5+(i+1) % 5, 5+i) for i in range(5)], "fsteel", 0)
    for t in (.05, .30):
        for g in (-1, 1): RAW["tube"]([c - d*(.42-t)*s + o*g*.03*s, c - d*(.46-t)*s + o*g*.24*s, c - d*(.70-t)*s + o*g*.36*s], [.05*s, .042*s, .006*s], "fsteel", 5, "harpoon hook", smooth=0)
def arrowhall(L):
    kit0.base(4, 4, 3.3, 17, 1.3, .64, .5); kit0.yard(4, 4, 17, h=.06, green=0, straw_=0, pebbles=14, amp=.10, sq=6, n=56, keep=lambda x, y: y < .3 or max(abs(x), abs(y)) > 3.6)
    # ── the hall, its gable to the yard ──
    X0, X1, Y0, Y1, H = HX-2.22, HX+2.22, -.70, 3.56, 2.62; EX0, EX1, EY0, EY1 = X0-.24, X1+.24, -.98, 3.84; hz = (2.92, 4.25, 4.35)[L-1]; dw, dh = .66, 1.98
    group("Hall walls"); mass(X0, HX-dw, Y0, Y1, 0, H, .055, 11, (0, 3), stones=((0, -1, 1), (-1, 0, 5))); mass(HX+dw, X1, Y0, Y1, 0, H, .055, 12, (1, 2), stones=((0, -1, 1), (1, 0, 5))); box(2*dw+.4, 3.2, H, (HX, 1.75, 0), "dstone", 0, "hall wall"); box(2*dw+.3, .9, H-dh, (HX, -.18, dh), "dstone", 0, "hall wall"); fit(2*dw+.9, .46, .40, (HX, Y0-.02, dh-.04), 40, "dtrim", "door beam", 0, chips=1, worn=.05, wear=0)
    [fit(.40, .46, dh/2, (HX+g*(dw+.12), Y0-.04, k*dh/2), 41+g+3*k, "dquoin", "door jamb", 2*g, chips=1, worn=.06, wear=0, taper=.97) for g in (-1, 1) for k in (0, 1)]
    group("Doorway"); box(2*dw+.2, .10, dh+.05, (HX, .12, 0), "fdark", 0, "dark hall"); [bar((HX+x, -.40, .10), (HX+x, -.40, dh), .075, None, "firon", "portcullis", (1, 0, 0)) for x in (-.42, 0, .42)]; [bar((HX-dw, -.41, z), (HX+dw, -.41, z), .07, None, "firon", "portcullis bar") for z in (.55, 1.25)]; [spike5((HX+x, -.40, .12), (0, 0, -1), .16, .06) for x in (-.42, 0, .42)]; lamp((HX, -.6, 1.1), "blood", 32, .4)
    group("Blood marks"); [tally((HX+g*.80, Y0-.30, 1.80), (1, 0, 0), (0, 0, 1), (.8, 1.0, 1.2)[L-1], 31+g, .036, .15) for g in (-1, 1)]
    ze = H - .08
    if L > 1: group("Fighting storey"); ze = 4.0; storey(X0-.14, X1+.14, Y0-.12, Y1+.18, H, ze+.02, .28, 13)
    zr = ze + 2.30; group("Hall roof"); gabled(EX0, EX1, EY0, EY1, ze, zr, 15, "y", s=.62, dragons=(1, 0), ends=(1, 1))
    if L > 1: group("Hoarding spikes"); [stake_row(a, b, H-.02, n, (.60, .82), (.07, .085), 58, sd) for a, b, n, sd in (((X0-.12, Y1+.1), (X0-.12, Y0-.1), 13, 61), ((X1+.12, Y0-.1), (X1+.12, Y1+.1), 13, 62))]
    # ── the great fan before the gable ──
    fan((HX, FY, hz), 2.36, 1, "fsteel", .62 if L == 1 else .56); lamp((HX, FY-.9, hz+.2), "fire", 12, .3)
    group("Shields"); [shield((HX+x, Y0-.06 if L == 1 else Y0-.22, z), 0, .30, 6, 31*i) for i, (x, z) in enumerate(((-1.72, 1.95), (1.72, 1.95)) if L == 1 else ((-1.72, 2.95), (-1.10, 2.88), (1.10, 2.88), (1.72, 2.95)))]
    if L > 1: group("Banners"); [wcloth((HX+g*1.62, Y0-.20, 2.42), (1, 0, 0), (0, 0, -1), .66, 1.62, 21+g) for g in (-1, 1)]
    group("Side banners"); [wcloth((X0-.07 if L == 1 else X0-.20, y, 2.36), (0, 1, 0), (0, 0, -1), .84, 1.55, 24+i) for i, y in enumerate((.55, 2.35))]
    # ── level 3: a tower at the back of the hall and the second fan before it ──
    if L == 3:
        group("Hall tower"); tx0, tx1, ty0, ty1, zt = HX-1.12, HX+1.12, 1.30, 3.42, 7.75; mass(tx0, tx1, ty0, ty1, 3.4, zt, .02, 18, stones=((-1, 0, 3), (0, -1, 2), (1, 0, 2)), name="tower wall"); [slit5((tx0+.02*(z-3.4)-.01, 2.36, z), 270, .12, .46) for z in (6.7,)]
        group("Tower top"); storey(tx0-.16, tx1+.16, ty0-.10, ty1+.14, zt, zt+.70, .24, 19, pitch=.86); xl, xr, yl, yr = tx0-.14, tx1+.14, ty0-.08, ty1+.12
        for i, (a, b) in enumerate((((xr, yl), (xr, yr)), ((xr, yr), (xl, yr)), ((xl, yr), (xl, yl)))): stake_row(a, b, zt+.58, 9, (.58, .86), (.07, .085), 9, 81+i)
        fan((HX, ty0-.50, zt+.60), 1.62, 2, "hotiron", .40, nm="High fan"); group("Tower fire"); cresset((HX, 2.75, zt+.70), 1.15, 30, 9, 5); group("Banners"); wcloth((HX-1.17, 2.36, 6.30), (0, 1, 0), (0, 0, -1), .74, 1.3, 27)
    # ── the butt at the end of the lane, and on it the sign of the path ──
    bx0, bx1, by0, by1, hb = 1.86, 3.68, 2.16, 3.66, (2.35, 3.15, 3.75)[L-1]; bx, by = (bx0+bx1)/2, (by0+by1)/2; group("Butt"); mass(bx0, bx1, by0, by1, 0, hb, .04, 50, size=.5, stones=((1, 0, 2), (0, -1, L)), name="butt wall"); fit(1.92, 1.60, .22, (bx, by, hb-.06), 55, "dtrim", "butt cap", 0, chips=2, worn=.06, wear=0)
    group("Targets"); target((bx-.02, by0+.04, 1.42), .60, 1, 4); L > 1 and target((bx+.06, by0+.10, 2.62), .42, 2, 2)
    group("Butt spikes"); [stake_row(a, b, hb-.36, n, (.56, .76), (.065, .08), 50, sd) for a, b, n, sd in (((bx0+.05, by1), (bx0+.05, by0), 6, 71), ((bx1-.05, by0), (bx1-.05, by1), 6, 72))] if L > 1 else None
    ztp = hb + .16; group("Path sign")
    with sign(0):                                                      # Rain: a quiver as big as a man, full to the brim
        RAW["lathe"]([(.40, 0), (.50, .10), (.58, 1.12), (.62, 1.18), (.52, 1.16), (.44, .98), (0, .95)], 11, (bx, by, ztp), "hided", name="great quiver", smooth=0); [RAW["lathe"]([(r, z), (r+.012, z+.11)], 11, (bx, by, ztp), "firon", name="quiver band", smooth=0) for r, z in ((.515, .16), (.595, .98))]; [strap((bx+.52*C(a), by+.52*Sn(a), ztp+.2), (bx+.60*C(a), by+.60*Sn(a), ztp+1.0), (C(a), Sn(a), 0), .10, .03, 2) for a in (225, 315, 45, 135)]; bundle((bx, by, ztp+.5), 10, 2.0, 5, .30, s=1.75)
    with sign(1):                                                      # Barbs: three hooked heads
        for i, (dx, dl) in enumerate(((-.62, 2.15), (0, 2.75), (.62, 2.15))): harpoon((bx+dx*.62, by+.04*abs(i-1), ztp-.1), (dx*.55, 0, 1), dl, 1.30, (-.35, -1, 0))
        beam((bx-.78, by-.12, ztp+.62), (bx+.78, by-.12, ztp+.62), .14, .16, name="sign beam"); rchain((bx-.66, by-.22, ztp+.62), (bx+.66, by-.22, ztp+.62), .34, .15)
    with sign(2):                                                      # Pitch: a cauldron of it, its fire under it
        [RAW["bar"]((bx+.66*C(a), by+.66*Sn(a), ztp-.02), (bx+.40*C(a), by+.40*Sn(a), ztp+.95), .10, .10, "firon", "cauldron leg", (C(a), Sn(a), 0)) for a in (45, 135, 225, 315)]; RAW["lathe"]([(.46, 0), (.40, .14), (.18, .26), (0, .28)], 9, (bx, by, ztp), "coalm", name="cauldron coals", smooth=0); RAW["lathe"]([(.14, .42), (.50, .56), (.70, .92), (.68, 1.26), (.80, 1.34), (.80, 1.44), (.66, 1.42), (.62, 1.30)], 13, (bx, by, ztp), "firon", name="cauldron", smooth=30)
        disc(at((bx, by, ztp+1.33)), .64, "fdark", "pitch", 13, 0, 1/1.7, (1.0, .5), .03); [disc(at((bx+x, by+y, ztp+1.37)), r, "hotiron", "pitch glow", 7, 0, 1, (1.0,)) for x, y, r in ((-.28, -.14, .15), (.20, -.30, .12), (.24, .20, .17), (-.12, .28, .11))]; [arrow((bx+x*2.4, by+y, ztp+2.45), (-x, -y*.6, -1.1), 1.3, .045, (0, -1, 0), .2, .1, .46) for x, y in ((.40, .10), (-.36, .16))]; [RAW["lathe"]([(.69, z), (.705, z+.08)], 13, (bx, by, ztp), "rust", name="cauldron band", smooth=0) for z in (1.0,)]
    # ── the lane: a stone line to throw from, a drain for what runs off the targets, a wall of stakes ──
    group("Lane"); [RAW["box"](.13, 3.9, .17, (bx+g*.86, .10, -.03), "dtrim", .01, "lane curb") for g in (-1, 1)]; fit(1.86, .42, .20, (bx, -2.06, -.04), 57, "dquoin", "throwing stone", 0, chips=1, worn=.05, wear=0); RAW["box"](.22, 2.2, .10, (bx, 1.02, 0), "bloodm", 0, "channel blood"); [RAW["box"](.10, 2.2, .15, (bx+g*.17, 1.02, -.03), "dtrim", .01, "channel edge") for g in (-1, 1)]; lamp((bx, 1.2, .6), "blood", 14, .3)
    group("Yard wall"); h = (.78, 1.08); paling((-3.72, -1.02), (-3.72, -3.72), 46, h); paling((-3.72, -3.72), (HX-1.22, -3.72), 47, h); paling((HX+1.22, -3.72), (3.72, -3.72), 48, h); paling((3.72, -3.72), (3.72, 2.02), 49, h)
    group("Yard gate"); hg = (2.35, 2.55, 2.75)[L-1]
    for g in (-1, 1): fit(.60, .58, .70, (HX+g*1.02, -3.66, -.10), 64+g, "dquoin", "gate stone", 4*g, chips=1, worn=.08, wear=0, taper=.9); beam((HX+g*1.02, -3.66, .4), (HX+g*1.02, -3.66, hg), .18, .18, name="gate post", up=(1, 0, 0)); stake((HX+g*1.02, -3.66, hg), (g*.18, 0, 1), .50, .11, 15+g)
    beam((HX-1.40, -3.66, hg-.18), (HX+1.40, -3.66, hg-.18), .16, .19, name="gate beam"); wcloth((HX, -3.80, hg-.30), (1, 0, 0), (0, 0, -1), .80, .62, 35)
    group("War standard"); standard((-3.58, 3.58, 0), 6.9 + .8*(L-1), 1, .66, 1.75)
    # ── what winds the fan: a crank for two, or a wheel with Slaves in it ──
    if L == 1:
        group("Hand winch"); wx, wy = -2.72, -2.30; [beam((wx+g*.34, wy+s*.42, 0), (wx+g*.34, wy+s*.04, 1.06), .10, .10, name="winch leg", up=(1, 0, 0)) for g in (-1, 1) for s in (-1, 1)]; tube([(wx-.62, wy, 1.0), (wx+.52, wy, 1.0)], .05, "firon", 7, "winch shaft", smooth=30); lathe([(.20, -.22), (.16, 0), (.20, .22)], 10, m="rope", T=at((wx, wy, 1.0), ry=90), name="rope drum", smooth=0)
        annulus(None, .46, .35, .07, at((wx-.62, wy, 1.0), ry=90), "fwheel", n=14, name="winch wheel", bevel=0); [pole((wx-.62, wy-.64*C(a), 1.0-.64*Sn(a)), (wx-.62, wy+.64*C(a), 1.0+.64*Sn(a)), .035, None, 6, name="winch handle") for a in (20, 80, 140)]; group("Chains"); rchain((wx+.05, wy+.10, 1.16), (HX-.26, FY-.24, hz-.16), .06, .13)
    else:
        k = 1.30; M_ = ctx["T"]; ctx["T"] = M_ @ Matrix.Scale(k, 4); treadwheel((-2.62/k, -2.46/k), 0.04, 0); ctx["T"] = M_; group("Chains"); rchain((-2.50, -1.72, 1.45), (HX-.26, FY-.20, hz-.20), .08, .13)
    # ── the yard ──
    group("Arrow barrels"); [(barrel((x, y, .04), .25, .62, False), bundle((x, y, .16), n, 1.35, sd, .13, s=1.15)) for x, y, n, sd in (((1.02, -1.62, 7, 1), (1.20, -2.32, 6, 2)) if L == 1 else ((1.02, -1.62, 7, 1), (1.20, -2.32, 6, 2), (.52, -2.02, 6, 3)))]
    group("Axe block"); RAW["lathe"]([(.36, 0), (.33, .10), (.31, .56), (0, .56)], 9, (3.10, -2.74, .02), "fpale", name="chopping block", smooth=0); [axe((3.10+dx, -2.74+dy, 1.42), (-dx*.3, -dy*.3, -1), .98, s=.62, two=False) for dx, dy in ((-.26, -.10), (.14, .10), (.30, -.22))]
    if L < 3: group("Yard fires"); cresset((1.18, -3.10, .04), 1.05, 26, 4, 4)
    else:
        group("Fire trough"); tx, ty = 1.02, -3.02; [RAW["box"](w, d, .56, (tx+x, ty+y, 0), "dquoin", .02, "trough stone") for w, d, x, y in ((1.60, .16, 0, -.34), (1.60, .16, 0, .34), (.16, .54, -.72, 0), (.16, .54, .72, 0))]; RAW["box"](1.3, .54, .42, (tx, ty, 0), "coalm", 0, "trough coals"); [fire((tx+x, ty, .46), s, 3, sd, .18, 18) for x, s, sd in ((-.40, .80, 3), (.05, .95, 4), (.44, .74, 5))]; [arrow((tx+x, ty+1.00, 1.02), (0, -1, -.52), 1.12, .032, (1, 0, 0), .24, .09, .34, "hotiron") for x in (-.48, -.16, .16, .48)]; beam((tx-.74, ty+.62, .80), (tx+.74, ty+.62, .80), .09, .09, name="trough rest")
