"""The Hall of Blood, 8 x 8 m, where the Barracks stood: its three door stones, its footing, its yard and its gate. Black masonry behind the old doorway, and in the middle of the yard the slab on which a dead champion's armour is filled with blood again.
Level 1: a low hall, one vat on its fire, a hand winch, the armour laid out on the slab. Level 2: a fighting storey on the hall, the vat raised on a tower, a blood wheel that turns the winch, the armour lifted in its chains.
Level 3: a tower over the hall, a horned frame over the slab, and the armour stands up in it with light behind its eyes."""
from kit_fh import *
SX, SY, SL, SW, SZ = -.36, -1.62, 2.30, 1.30, .56                    # the slab: middle, length, width, height
def axe(p, d, L, face=(0, -1, 0), s=1.0, two=True):
    """A champion's great axe: p = foot of the haft, d = along it, face = where the flat of its blades looks."""
    p, d = V(p), V(d).normalized(); f = V(face); f = (f - d*f.dot(d)).normalized(); o = d.cross(f); RAW["tube"]([p, p+d*L], .055*s, "ftimber", 6, "axe haft", smooth=50); c = p + d*(L-.30*s); RAW["tube"]([c - d*.16*s, c + d*.16*s], .085*s, "firon", 6, "axe socket", smooth=0); spike5(p+d*L, d, .20*s, .05*s, "fsteel")
    for g in ((-1, 1) if two else (1,)):
        q = [(.04, -.10), (.34, -.36), (.50, -.20), (.55, 0), (.50, .20), (.34, .36), (.04, .10)]; obj("axe blade", [c + o*g*x*s + d*y*s + f*z*s for z in (-.03, .03) for x, y in q], [tuple(range(7)), tuple(range(13, 6, -1))] + [(i, (i+1) % 7, 7+(i+1) % 7, 7+i) for i in range(7)], "fsteel", 0)
def tower_shield(p, rz=0, h=1.7, w=.86, tilt=8):
    """A shield as tall as a man: painted boards in an iron frame."""
    T = at(p, rz=rz, rx=-tilt); q = [(-w/2, .10), (0, 0), (w/2, .10), (w/2, h-.16), (0, h), (-w/2, h-.16)]; uvobj("tower shield", [T @ V((x, 0, z)) for x, z in q], [tuple(range(6))], [(.5+x/w*.9, .5-(z/h-.5)*.9) for x, z in q], "pshield", None, 0, .05)
    for a, b in zip(q, q[1:]+q[:1]): RAW["bar"](T @ V((a[0], -.02, a[1])), T @ V((b[0], -.02, b[1])), .10, .10, "firon", "shield frame", T.to_3x3() @ V((0, -1, 0)))
    RAW["lathe"]([(.20, 0), (.17, .08), (0, .15)], 8, m="fsteel", T=T @ at((0, -.03, h*.52), rx=90), name="shield boss", smooth=30)
def bloodhall(L):
    kit0.base(4, 4, 3.3, 7, 1.3, .64, .5); kit0.yard(4, 4, 7, h=.06, green=0, straw_=0, pebbles=14, amp=.10, sq=6, n=56, keep=lambda x, y: y < .3 or max(abs(x), abs(y)) > 3.6)
    old("barracks", lambda g, n: g.startswith("Old stones"), {"mossm": "mega", "megat": "mega", "megaw": "mega"})
    # ── the hall ──
    X, Y0, Y1, H = 3.25, .62, 3.56, 2.70; YM = 2.05; EY0, EY1, EX = .28, 3.82, 3.42
    group("Hall walls"); mass(-X, -1.24, Y0, Y1, 0, H, .06, 1, (0, 3), stones=((0, -1, 2), (-1, 0, 4))); mass(1.24, X, Y0, Y1, 0, H, .06, 2, (1, 2), stones=((0, -1, 2), (1, 0, 4))); box(2.7, 1.9, H, (0, 2.60, 0), "dstone", 0, "hall wall"); box(2.62, .9, .40, (0, 1.12, H-.40), "dstone", 0, "hall wall"); [RAW["box"](.62, .12, .34, (x, 3.57, z), "dquoin", .012, "proud stone", rz=2) for x, z in ((-.7, .5), (.5, 1.3), (-.2, 2.0))]
    group("Doorway"); box(1.9, .10, 2.72, (0, .74, 0), "fdark", 0, "dark hall"); [bar((x, .47, .10), (x, .47, 2.70), .075, None, "firon", "portcullis", (1, 0, 0)) for x in (-.48, -.16, .16, .48)]; [bar((-.72, .46, z), (.72, .46, z), .07, None, "firon", "portcullis bar") for z in (.62, 1.42, 2.22)]; [spike5((x, .47, .12), (0, 0, -1), .16, .06) for x in (-.48, -.16, .16, .48)]; lamp((0, .30, 1.2), "blood", 40, .4)
    group("Blood marks"); [tally((g*.98, -.30, 2.42), (1, 0, 0), (0, 0, 1), (1.0, 1.35, 1.75)[L-1], 21+g, .040, .19) for g in (-1, 1)]
    ze = H - .08
    if L > 1: group("Fighting storey"); ze = 4.02; storey(-X-.12, X+.12, Y0-.24, Y1+.18, H, ze+.02, .30, 3)
    zr = ze + 2.45; group("Hall roof"); gabled(-EX, EX, EY0, EY1, ze, zr, 5, "x", s=.62, dragons=(1, 1), ends=(1, 1))
    group("Door roof"); gabled(-1.52, 1.52, -.42, .95, 3.36, 4.42, 9, "y", (1, 0), (1, 0), .62, .20); [beam((g*1.30, -.05, 3.30), (g*1.30, .90, 3.30), .12, .12, name="porch beam") for g in (-1, 1)]
    if L > 1:
        group("Door skull"); fiend_skull((0, -.36, 3.62), 0, .92)
        group("Hoarding spikes"); [stake_row((x0, Y0-.22), (x1, Y0-.22), H-.02, n, (.62, .84), (.07, .085), 58, sd) for x0, x1, n, sd in ((-X-.10, -1.55, 9, 51), (1.55, X+.10, 9, 52))]; [stake_row(a, b, H-.02, 13, (.62, .84), (.07, .085), 58, sd) for a, b, sd in (((-X-.0, Y1+.1), (-X-.0, Y0-.2), 53), ((X+.0, Y0-.2), (X+.0, Y1+.1), 54))] if False else None
    if L == 3:                                                         # the tower stands on the left end of the hall
        group("Hall tower"); tx0, tx1, ty0, ty1, zt = -3.18, -.92, .92, 3.18, 6.95; mass(tx0, tx1, ty0, ty1, 3.0, zt, .03, 8, stones=((-1, 0, 2), (0, -1, 2)), name="tower wall"); [slit5((-2.05, .92+.03*(z-3.0)-.01, z), 0, .12, .46) for z in (5.75,)]
        group("Tower top"); storey(tx0-.12, tx1+.12, ty0-.12, ty1+.12, zt, zt+.86, .26, 6, pitch=.86); xl, xr, yl, yr = tx0-.10, tx1+.10, ty0-.10, ty1+.10
        for i, (a, b) in enumerate((((xl, yl), (xr, yl)), ((xr, yl), (xr, yr)), ((xr, yr), (xl, yr)), ((xl, yr), (xl, yl)))): stake_row(a, b, zt+.74, 11, (.62, .92), (.07, .085), 9, 71+i)
        group("Tower fire"); cresset(((tx0+tx1)/2, (ty0+ty1)/2, zt+.86), 1.25, 34, 9, 5)
    # ── on its ridge: which path its champion follows. The Butcher's two axes, or the Bulwark's shield; the game shows one or none ──
    group("Path sign"); px, ry_ = 1.15, (EY0+EY1)/2
    with sign(0):
        y = ry_-.30; beam((px, y, zr-.50), (px, y, zr+1.18), .17, .17, name="sign post", up=(0, 1, 0)); [axe((px+g*.98, y-.13-.10*(g > 0), zr-.16), (-g*.92, 0, 1), 2.70, s=1.45) for g in (-1, 1)]; RAW["lathe"]([(.24, 0), (.20, .10), (0, .17)], 8, m="firon", T=at((px, y-.24, zr+1.0), rx=90), name="sign boss", smooth=0)
    with sign(1):
        y = ry_+.30; beam((px, y+.22, zr-.55), (px, y+.62, zr+1.30), .17, .17, name="sign post", up=(0, 1, 0)); tower_shield((px, y, zr-.10), 0, 2.10, 1.44, 20); T = at((px, y, zr-.10), rx=-20)
        for z in (.56, 1.56): RAW["bar"](T @ V((-.80, -.07, z)), T @ V((.80, -.07, z)), .12, .22, "firon", "shield band", T.to_3x3() @ V((0, -1, 0)))
        for a, b in (((-.72, .10), (-.72, 1.94)), ((.72, .10), (.72, 1.94)), ((-.72, 1.94), (0, 2.10)), ((0, 2.10), (.72, 1.94))): RAW["bar"](T @ V((a[0], -.03, a[1])), T @ V((b[0], -.03, b[1])), .17, .17, "firon", "shield frame", T.to_3x3() @ V((0, -1, 0)))
        for x, z, dx in ((-.72, 1.96, -.35), (0, 2.12, 0), (.72, 1.96, .35)): spike5(T @ V((x, -.02, z)), T.to_3x3() @ V((dx, 0, 1)), .46, .09, "fsteel")
        for g in (-1, 1): beam((px+g*.86, y+.10, zr-.62), (px+g*.50, y+.34, zr+.62), .12, .12, name="sign strut", up=(0, 1, 0))
    group("Shields"); zs = {1: 1.95, 2: 3.05, 3: 3.05}[L]; ys = {1: Y0-.02, 2: Y0-.36, 3: Y0-.36}[L]
    [shield((x, ys, zs + .05*(i % 2)), 0, .30, 6, 23*i) for i, x in enumerate((-2.98, -2.36, -1.74, 1.74, 2.36, 2.98) if L > 1 else (-2.90, -1.72, 1.72, 2.90))]
    group("Banners"); [wcloth((x, .50 if L == 1 else .30, 2.46 if L == 1 else 2.60), (1, 0, 0), (0, 0, -1), .72, 1.62, 3+i) for i, x in enumerate((-2.32, 2.32))]; [wcloth((g*(X+.12 if L == 1 else X+.20), 2.06, 2.46 if L == 1 else 2.62), (0, -g, 0), (0, 0, -1), .92, 1.60, 7+g) for g in (-1, 1)]
    if L == 3: wcloth((-2.05, .72, 6.78), (1, 0, 0), (0, 0, -1), .80, 1.55, 11); wcloth((-3.38, 2.05, 6.78), (0, 1, 0), (0, 0, -1), .80, 1.55, 12)
    group("War standard"); standard((3.60, .06, 0), 6.60 + .5*(L-1), -1, .66, 1.75)
    # ── the yard's wall and gate, where the fence stood ──
    group("Yard wall"); h = (.78, 1.08); paling((-3.72, .22), (-3.72, -3.72), 41, h); paling((-3.72, -3.72), (-1.42, -3.72), 42, h); paling((1.42, -3.72), (3.72, -3.72), 43, h); paling((3.72, -3.72), (3.72, .22), 44, h)
    group("Yard gate"); hg = (2.62, 2.90, 3.15)[L-1]
    for g in (-1, 1): fit(.62, .60, .72, (g*1.20, -3.66, -.10), 61+g, "dquoin", "gate stone", 4*g, chips=1, worn=.08, wear=0, taper=.9); beam((g*1.20, -3.66, .4), (g*1.20, -3.66, hg), .19, .19, name="gate post", up=(1, 0, 0)); stake((g*1.20, -3.66, hg), (g*.18, 0, 1), .52, .11, 5+g)
    beam((-1.60, -3.66, hg-.18), (1.60, -3.66, hg-.18), .17, .20, name="gate beam"); [wcloth((g*.62, -3.80, hg-.30), (1, 0, 0), (0, 0, -1), .52, .78, 15+g) for g in (-1, 1)]
    # ── the slab ──
    group("Slab"); fit(SL+.44, SW+.44, .26, (SX, SY, -.06), 91, "dquoin", "slab step", 0, chips=2, worn=.06, wear=0, taper=.97); fit(SL-.10, SW-.10, SZ-.32, (SX, SY, .18), 92, "dtrim", "slab foot", 0, chips=0, worn=.04, wear=0, taper=1.0); fit(SL, SW, .20, (SX, SY, SZ-.18), 93, "mega", "slab", 0, chips=2, worn=.05, wear=0, taper=.99)
    for a, b in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))): RAW["bar"]((SX+a[0]*(SL/2-.14), SY+a[1]*(SW/2-.14), SZ+.02), (SX+b[0]*(SL/2-.14), SY+b[1]*(SW/2-.14), SZ+.02), .085, .04, "bloodm", "blood groove")
    [ribbon([(SX+x, SY-SW/2+.12, SZ+.05), (SX+x, SY-SW/2-.01, SZ+.02), (SX+x, SY-SW/2-.05, .22)], (1, 0, 0), (.16, .10), seg=5, seed=8+i) for i, x in enumerate((-.62, .48))]; lamp((SX, SY-.5, SZ+.7), "blood", 26, .3)
    # ── the frame over it ──
    zf = (3.05, 3.75, 4.30)[L-1]; xa, xb = SX-SL/2-.34, SX+SL/2+.34; group("Slab frame")
    for g, x in ((-1, xa), (1, xb)):
        fit(.56, .72, .34, (x, SY, -.08), 95+g, "dquoin", "frame stone", 3*g, chips=1, worn=.07, wear=0, taper=.92)
        if L < 3: beam((x, SY, .1), (x, SY, zf+.16), .17, .19, name="frame post", up=(0, 1, 0)); spike5((x, SY, zf+.16), (0, 0, 1), .34, .07)
        else: horn_post((x, SY, .1), (x+g*.02, SY, zf+.05), (g*.10, -.06, 1.62), .17); RAW["tube"]([(x, SY, .22), (x, SY, .52)], .235, "firon", 8, "horn socket", smooth=0); RAW["tube"]([(x, SY, zf-.32), (x, SY, zf-.12)], .20, "firon", 8, "horn socket", smooth=0)
        [beam((x, SY+s*.62, .06), (x, SY+s*.05, 1.35), .10, .11, name="frame strut", up=(1, 0, 0)) for s in (-1, 1)]; beam((x, SY, zf-.62), (x-g*.55, SY, zf-.04), .10, .11, name="frame brace", up=(0, 1, 0))
    beam((xa-.24, SY, zf), (xb+.24, SY, zf), .18, .22, name="frame beam")
    for x in (SX-.62, SX+.62): RAW["tube"]([(x, SY-.15, zf-.24), (x, SY+.15, zf-.24)], .15, "firon", 10, "frame sheave", smooth=0); strap((x, SY-.12, zf-.30), (x, SY-.12, zf+.10), (0, -1, 0), .08, .03, 1)
    # ── the champion's armour ──
    group("Champion's armour"); A = .74; lift = SZ + .30 if L == 1 else SZ + 1.12
    if L < 3:
        T = Matrix.Translation(V((SX+1.18, SY, lift))) @ Matrix.Rotation(D(-90), 4, "Y") @ Matrix.Rotation(D(-90), 4, "Z"); armour(T, .72, L > 1); group("Chains")
        for x in (SX-.62, SX+.62): [rchain((x, SY+s*.10, zf-.30), (x+(.02 if x < SX else -.12), SY+s*.42, lift+.05), 0, .13) for s in (-1, 1)]
    else:
        armour(at((SX, SY+.02, SZ+.02)), .92, True); group("Chains"); [rchain((x, SY, zf-.30), (SX+g*.62, SY, SZ+2.66), .02, .13) for g, x in ((-1, SX-.62), (1, SX+.62))]; [rchain((x-g*.10, SY, 2.0), (SX+g*1.02, SY-.18, 1.75), .10, .12) for g, x in ((-1, xa+.02), (1, xb-.02))]
    # ── the vat and what it drives ──
    vt = (.95, 2.45, 2.95)[L-1]; vx, vy, R = 2.86, -1.42, .70; group("Vat tower"); mass(1.98, 3.60, vy-.86, vy+.86, 0, vt, .035, 30, size=.46, stones=((0, -1, 1+L), (-1, 0, L)), name="vat tower")
    vat((vx, vy), vt-.02, R, 1); fire((vx-.55, vy-.72, vt+.10), .62, 3, 5, .16, 22); lamp((vx, vy-.95, vt+.5), "fire", 30, .3); lamp((vx, vy, vt+1.9), "blood", 16, .3)
    if L > 1: group("Vat crown"); stake_row((1.96, vy-.92), (3.62, vy-.92), vt-.50, 8, (.62, .84), (.07, .085), 10, 77); beam((1.94, vy-.90, vt-.34), (3.66, vy-.90, vt-.34), .10, .13, name="crown rail"); box(.09, .30, .80, (2.80, vy-.86, .9), "firon", 0, "tower ladder") if False else None
    group("Blood chutes"); zv = vt + .34 + .62
    if L == 1: chute([(vx-R*.95, vy+.30, zv), (1.62, vy+.24, zv-.42), (SX+SL/2-.12, SY+.36, SZ+.16)], .26, .15, 6); beam((1.60, vy+.24, 0), (1.60, vy+.24, zv-.48), .10, .10, name="chute prop", up=(1, 0, 0))
    else:
        wr = (1.10, 1.30)[L-2]; c = (1.60, -1.62, wr+.24); chute([(vx-R*.95, vy+.02, zv), (2.02, vy+.02, zv-.12), (1.62, c[1]+.26, c[2]+wr+.34)], .30, .16, 4)
        P, T = millwheel(c, wr, .40, 16, 9.0*(-1 if False else 1), "Blood wheel", 6, .30, .22, .085); bloodband(c, wr, .30, 95, 205, .30, 12); group("Blood falls"); ribbon([(1.62, c[1]+.30, c[2]+wr+.42), (1.61, c[1]+.10, c[2]+wr+.34), (1.60, c[1]-.10, c[2]+wr-.06)], (1, 0, 0), (.26, .30), seg=5, seed=5)
        group("Wheel frame"); tube([(xb-.20, c[1], c[2]), (2.10, c[1], c[2])], .080, "firon", 8, "axle", smooth=30); box(.24, .26, .28, (xb, c[1], c[2]-.14), "firon", 0, "bearing"); lathe([(.17, -.11), (.14, 0), (.17, .11)], 10, m="rope", T=at((1.20, c[1], c[2]), ry=90), name="rope drum", smooth=0); lamp((1.5, c[1]-1.2, c[2]+.4), "blood", 24, .3)
        group("Blood channel"); [RAW["box"](.98, .14, .20, (1.40, SY+g*.20, -.04), "dtrim", .01, "channel edge") for g in (-1, 1)]; RAW["box"](.98, .28, .10, (1.40, SY, 0), "bloodm", 0, "channel blood"); group("Chains"); rchain((1.20, c[1]-.02, c[2]+.16), (SX+.66, SY, zf-.10), 0, .13)
    if L == 1:
        group("Hand winch"); wx, wy = 1.52, -2.42; [beam((wx+g*.34, wy+s*.42, 0), (wx+g*.34, wy+s*.04, 1.06), .10, .10, name="winch leg", up=(1, 0, 0)) for g in (-1, 1) for s in (-1, 1)]; tube([(wx-.52, wy, 1.0), (wx+.62, wy, 1.0)], .05, "firon", 7, "winch shaft", smooth=30); lathe([(.20, -.22), (.16, 0), (.20, .22)], 10, m="rope", T=at((wx, wy, 1.0), ry=90), name="rope drum", smooth=0)
        annulus(None, .44, .34, .06, at((wx+.60, wy, 1.0), ry=90), "fwheel", n=14, name="winch wheel", bevel=0); [pole((wx+.60, wy-.62*C(a), 1.0-.62*Sn(a)), (wx+.60, wy+.62*C(a), 1.0+.62*Sn(a)), .035, None, 6, name="winch handle") for a in (20, 80, 140)]; group("Chains"); rchain((wx-.05, wy+.12, 1.14), (SX+.66, SY-.02, zf-.10), .04, .13)
    # ── along the left wall: what the champion will carry ──
    group("Arms rack"); rx, ry, rh = -2.52, -.28, (1.75, 2.05, 2.05)[L-1]; [beam((rx+g*.78, ry, 0), (rx+g*.78, ry, rh), .12, .12, name="rack post", up=(1, 0, 0)) for g in (-1, 1)]; [beam((rx-.94, ry, z), (rx+.94, ry, z), .10, .11, name="rack bar") for z in (rh-.10, .62)]
    axe((rx-.48, ry-.34, .04), (.02, .16, 1), 2.25, s=1.05); axe((rx+.46, ry-.34, .04), (-.03, .16, 1), 2.35, s=1.05)
    if L > 1: tower_shield((rx-.02, ry-.42, .05), 0, 1.55, .80, 10)
    else: shield((rx, ry-.16, .95), 0, .40, 6, 20)
    group("Yard things"); [barrel((x, y, .04), .24, .60) for x, y in ((-3.22, -1.18), (-3.18, -1.74))]; barrel((-2.74, -1.46, .04), .22, .54, False)
    group("Yard fires"); cresset((-2.62, -2.86, .04), 1.10, 26, 4, 4)
    if L == 3: cresset((.98+.12, -3.02, .04), 1.10, 26, 7, 4)
