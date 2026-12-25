"""Feraldis's fortress, blood-forge build. The old stones carry it, cut with marks that fill with blood; the walls wear the materials of the game's own Feraldis buildings.
Blood boils in the vat, pours onto the great wheel, the wheel turns the camshaft over the gate, the cams work the two bellows, the bellows feed the furnace under the vat.
Level 1: one wheel, two bellows. Level 2: an upper keep, a taller fall and a screw that lifts the blood back up. Level 3: a second wheel, great horns and a crown of fire."""
from kit_fe import *
import states
K, KW, KB, KT = (.55, .95), 4.80, .055, 7.90                       # keep: middle, width at the foot, lean per metre, top of its stone
kh = lambda z: KW/2 - KB*(z-F)                                     # its half width at height z
WX, WY, WZ, WR, WW = -2.85, .05, 6.10, 2.18, .62                   # great wheel: middle, radius, width
PX, RP, RS = -2.10, .92, .34                                       # belt line, big and small pulley
BEAT = 4.6; TURN = BEAT*RP/RS                                      # one stroke of the bellows; one turn of the wheel, geared by the belt
ZD, YH, ZH, BL, TO, TS, LC, CR = 6.45, -2.20, 6.76, 1.80, .46, .10, 1.48, .40      # gate deck; bellows hinge, length, angle open and shut; where the cams press; cam radius
YS = YH - LC*math.cos((TO+TS)/2); CP = CR + .117; _y = YS-YH; _a, _b = (CP - _y*math.sin(TO))/math.cos(TO), (CP - _y*math.sin(TS))/math.cos(TS); CE = (_a-_b)/2; ZS = ZH + (_a+_b)/2      # the cams touch the boards at both ends of the stroke
def press(p, g=1):
    """Angle of a bellows board pressed by an off-centre wheel, p = how far the shaft has turned; g = 1 for the first cam, -1 for the one opposite."""
    y, z = YS-YH - g*CE*math.sin(p), ZS-ZH + g*CE*math.cos(p); return math.atan2(y, z) + math.acos(CP/math.hypot(y, z))
sq = lambda c, H: [((c[0] + dy*H + dx*H, c[1] - dx*H + dy*H), (c[0] - dy*H + dx*H, c[1] + dx*H + dy*H), (dx, dy), rz) for (dx, dy), rz in (((0, -1), 0), ((1, 0), 90), ((0, 1), 180), ((-1, 0), 270))]      # four sides, outside on the right

# ── corner towers: black stage on the old stones, timber fighting top with a crown of stakes and a fire, as on the game's towers ──
def tower(k, L):
    sx, sy = CORN[k]; c = (sx*TC, sy*TC); z0, z1, z2 = 3.36, 4.52, 5.84; H = 1.15; group("Towers"); frus(2.22, 2.22, 2.04, 2.04, z1-z0, (*c, z0), "dstone", 0, "tower masonry"); quoins(c, 1.11, .078, z0, z1-.05, 40+k, size=.46)
    for i in range(5): u = -.92 + .46*i; beam((c[0]-H-.10, c[1]+u, z1+.02), (c[0]+H+.10, c[1]+u, z1+.02), .10, .12, name="floor beam"); beam((c[0]+u, c[1]-H-.10, z1-.09), (c[0]+u, c[1]+H+.10, z1-.09), .10, .12, name="floor beam")
    box(2*H, 2*H, z2-z1-.08, (*c, z1+.08), "fplank", 0, "hoarding"); box(2*H-.08, 2*H-.08, .06, (*c, z2-.05), "fplank", 0, "tower deck")
    for ax, ay in CORN: q = (c[0]+ax*(H-.03), c[1]+ay*(H-.03)); beam((*q, z1-.18), (*q, z2+.30), .19, name="corner post", up=(1, 0, 0))
    for a, b, (dx, dy), rz in sq(c, H):
        o = V((dx, dy, 0)); t = V((-dy, dx, 0)); m = V((*c, 0)) + o*H; outer = dx == sx or dy == sy
        for z in (z1+.14, z1+.68, z2-.06): beam(m - t*H + V((0, 0, z)), m + t*H + V((0, 0, z)), .09, .10, name="rail", up=(0, 0, 1))
        if outer: [slit5(tuple(m + t*u + o*.005 + V((0, 0, z1+.80))), rz, .095, .36) for u in (-.52, .52)]; [box(.24, .03, .07, tuple(m + t*g*(H-.12) + o*.075 + V((0, 0, z))), "firon", 0, "corner iron", rz=rz) for g in (-1, 1) for z in (z1+.34, z2-.30)]; wcloth(tuple(m + o*.155 + V((0, 0, z1+.06))), t, (0, 0, -1), 1.02, 2.42, 7*k + (dx != 0)); obj("painted boards", [m - t*(H-.10) + o*.012 + V((0, 0, z1+.18)), m + t*(H-.10) + o*.012 + V((0, 0, z1+.18)), m + t*(H-.10) + o*.012 + V((0, 0, z1+.64)), m - t*(H-.10) + o*.012 + V((0, 0, z1+.64))], [(0, 1, 2, 3)], "pplank", 0)
        stake_row(a, b, z2-.12, 10, (.66, 1.02), (.058, .076), 7, 20*k + rz//90); beam(m - t*(H-.10) - o*.09 + V((0, 0, z2+.30)), m + t*(H-.10) - o*.09 + V((0, 0, z2+.30)), .06, .08, name="crown rail")
    group("Watch fires")
    if L >= 2 and k in (1, 3): treadwheel(c, z2+.01, k); a = (-1, 1) if k == 3 else (1, -1); cresset((c[0]+a[0]*.76, c[1]+a[1]*.76, z2+.01), .74, 18, 11+k, 3)
    else: cresset((*c, z2+.01), 1.45, 40, 11+k, 5); [barrel((c[0]-sx*.70 + dx, c[1]-sy*.62 + dy, z2+.01), .16, .42, i == 0) for i, (dx, dy) in enumerate(((0, 0), (.16*sx, -.34*sy)))]
    group("Trophies"); q = (c[0]+sx*(H-.03), c[1]+sy*(H-.03), z2+.30); skull(q, math.degrees(math.atan2(sy, sx))+90, 1.25) if k == 0 else (group("War standards"), standard(q if k != 2 else (c[0]-(H-.03), c[1]+(H-.03), z2+.30), 2.45, {1: -1, 2: 1, 3: 1}[k]))
    if k in (0, 1):                                                     # a gibbet on each side of the gate
        group("Gibbets"); x = c[0] - sx*H; y = -4.745; beam((x + sx*.30, y, 5.60), (x - sx*.66, y, 5.70), .10, .11, name="gibbet arm"); beam((x - sx*.02, y, 5.02), (x - sx*.44, y, 5.60), .075, name="gibbet brace", up=(0, 1, 0)); cage((x - sx*.52, y, 5.64), .84, .200, .20, k)

def treadwheel(c, z, k):
    """Prisoners walk inside it and haul the cages up from the cells: rope drum, frame, a wheel with treads and iron points."""
    R, w = .86, .60; h = R + .16; g_ = "L2 Treadwheel " + "ABCD"[k]; M_ = ctx["T"]; rz = 0 if k == 3 else 90; F_ = M_ @ at((*c, z+h), rz=rz); piv = F_.translation; ax = F_.to_3x3() @ V((1, 0, 0)); ctx["T"] = F_; group(g_); mover(g_.lower(), [g_], "spin", tuple(piv), tuple(ax), turn=9.0 if k == 3 else -10.5); T = lambda x: at((x, 0, 0), ry=90); P = lambda x, a, r: V((x, r*C(a), r*Sn(a)))
    for g in (-1, 1):
        x = g*w/2; annulus(None, R, R-.12, .06, T(x), "fwheel", n=20, name="tread rim", bevel=0); annulus(None, R+.012, R-.03, .035, T(x), "firon", n=20, name="wheel tyre", bevel=0); [beam(P(x, a, .06), P(x, a, R-.08), .075, .06, "fwheel", "wheel spoke", up=(1, 0, 0)) for a in range(15, 375, 60)]; [spike5(P(x, a, R), P(0, a, 1), .11, .026) for a in range(0, 360, 30)]
    [beam(P(-w/2, a, R-.07), P(w/2, a, R-.07), .15, .035, "fplank", "tread", up=P(0, a, 1)) for a in range(0, 360, 20)]; tube([V((-w/2-.40, 0, 0)), V((w/2+.24, 0, 0))], .050, "firon", 7, "axle", smooth=30); lathe([(.15, -.10), (.13, 0), (.15, .10)], 10, m="rope", T=T(-w/2-.17), name="rope drum", smooth=0); [lathe([(.19, -.015), (.19, .015)], 10, m="fwheel", T=T(-w/2-.17+g*.115), name="drum cheek", smooth=0) for g in (-1, 1)]
    group("L2 Treadwheel frames")
    for x in (-w/2-.34, w/2+.17): [beam((x, g*.52, -h), (x, g*.03, .06), .10, .10, name="tread frame", up=(1, 0, 0)) for g in (-1, 1)]; beam((x, -.34, -h+.32), (x, .34, -h+.32), .06, .07, name="frame tie"); box(.12, .16, .14, (x, 0, -.07), "firon", 0, "bearing")
    pole((-w/2-.17, .145, 0), (-w/2-.17, .145, -h), .014, None, 4, "rope", "hauling rope"); box(.20, .30, .05, (-w/2-.19, .145, -h), "firon", 0, "hatch"); ctx["T"] = M_

# ── curtain walls ──
def arch(p, rz, w, h, out=.16, m="dquoin", seed=0, n=7):
    """Rough stone frame round an opening. p = middle of the sill on the wall's face."""
    R = random.Random(seed); q = lambda x, y, z: ctx_p(p, rz, (x, y, z)); hs = h - w/2; zz = 0
    for g in (-1, 1):
        zz, j = 0, 0
        while zz < hs-.05: b = min(R.uniform(.22, .34), hs-zz); a = R.uniform(.20, .30); fit(a, out+.10, b-.01, q(g*(w/2+a/2), -out/2+.05, zz), seed*10+j+(5 if g > 0 else 0), m, "frame stone", rz, chips=0, worn=.06, wear=0, taper=1.0); zz += b; j += 1
    for i in range(n): a = 180*(i+.5)/n; T = at(q(0, -out/2+.05, hs), rz=rz) @ Matrix.Rotation(D(-(a-90)), 4, "Y"); r0, r1 = w/2, w/2 + R.uniform(.22, .30); ww = math.pi*(r0+r1)/2/n*.96; frus(ww*1.10, out+.10, ww*1.32, out+.10, r1-r0, (0, 0, 0), m, .012, "arch stone").matrix_world = ctx["T"] @ T @ at((0, 0, r0))
def curtain(s, L):
    group("Old stones: walls"); [old_wall(*side(s, y0, y1, 4.14), F-.08, (1.0, .90), 1.0, sd) for y0, y1, sd in ((-2.40, -1.66, 30), (-.64, .94, 31), (1.98, 2.40, 32))]
    group("Curtain walls"); sd = dict(left=1, right=2, back=3)[s]; slab_wall(*side(s, -2.45, 2.45, 4.30), F, ZB, .78, "dstone", "curtain", bevel=0); slab_wall(*side(s, -2.58, 2.58, 4.50), ZB-.04, 4.84, .96, "dbrick", "wall head", bevel=0); a, b = side(s, -2.45, 2.45, 4.52)
    for p, rz in along(a, b, 11): o = V((Sn(rz), -C(rz), 0)); beam(p - o*.30 + V((0, 0, 4.62)), p + o*.13 + V((0, 0, 4.62)), .10, .11, name="beam end")
    slab_wall(*side(s, -2.58, 2.58, 4.60), 4.84, 4.92, 1.12, "fplank", "wall walk", bevel=0); group("Battlements"); a, b = side(s, -2.52, 2.52, 4.50); stake_row(a, b, 4.80, 24, (.86, 1.30), (.066, .088), 8, 50+sd)
    a2, b2 = side(s, -2.46, 2.46, 4.42); beam((*a2, 5.42), (*b2, 5.42), .08, .10, name="palisade rail"); [beam((p.x, p.y, 4.92), (p.x, p.y, 5.52), .09, name="palisade post", up=(1, 0, 0)) for p, rz in along(a2, b2, 6)]
    for p, rz in along(*side(s, -2.30, 2.30, 4.42), 9): o = V((Sn(rz), -C(rz), 0)); stake(p + V((0, 0, 4.50)), o + V((0, 0, .40)), .62, .050, 300 + sd*20 + int(p.x*7 + p.y*11))
    group("War shields"); n = 6; [shield((p.x + Sn(rz)*.02, p.y - C(rz)*.02, 5.20), rz, .325, 8, 37*i + 50*sd) for i, (p, rz) in enumerate(along(*side(s, -2.34, 2.34, 4.655), n))]
    if s != "left": group("War shields"); [shield((p.x - Sn(rz)*.02, p.y + C(rz)*.02, 5.36), rz+180, .29, -6, 41*i + 20*sd) for i, (p, rz) in enumerate(along(*side(s, -1.9, 1.9, 4.36), 4))]
    a, b = side(s, -.62, .92, 4.32); p, rz = along(a, b, 1)[0]
    if s == "left":                                                     # the wheel pit drains here
        group("Blood drain"); q = lambda x, y, z: ctx_p((p.x, p.y, .52), rz, (x, y, z)); arch(q(0, -.30, 0), rz, .92, 1.42, .16, seed=61); T = at(q(0, -.335, 0), rz=rz); w, h = .92, 1.42; v, uv = [], []
        for j in range(7):
            for i in range(5): x, z = (i/4-.5)*w, j/6*h; v.append(tuple(T @ V((x, 0, min(z, h - w/2 + math.sqrt(max(0, (w/2)**2 - x*x))))))); uv.append((x/1.7*2.2, -z/1.7*.6))
        uvobj("falling blood", v, [(j*5+i, j*5+i+1, (j+1)*5+i+1, (j+1)*5+i) for j in range(6) for i in range(4)], uv, "bloodm", None, 0)
        for i in range(5): x = -.34+.17*i; zt = h - w/2 + math.sqrt((w/2)**2 - x*x); bar(q(x, -.385, .02), q(x, -.385, zt), .034, None, "firon", "drain bar", (C(rz), Sn(rz), 0))
        [bar(q(-w/2, -.385, z), q(w/2, -.385, z), .034, None, "firon", "drain bar") for z in (.46, .90)]; ribbon([q(0, -.40, .05), q(0, -.50, -.02), q(0, -.56, -.22), q(0, -.57, -.46)], (C(rz), Sn(rz), 0), (.74, .60), name="falling blood", seg=6, seed=3); lamp(q(0, -.75, .7), "blood", 34, .3)
    else:
        group("Cells")
        for u in (-.42, .30): q = lambda x, y, z, u=u: ctx_p((p.x, p.y, 1.45), rz, (u+x, y, z)); box(.38, .02, .46, q(0, -.33, 0), "slit", 0, "lit slit", rz=rz); arch(q(0, -.31, 0), rz, .38, .55, .10, seed=70+int(u*10), n=5); [bar(q(x, -.36, 0), q(x, -.36, .50), .03, None, "firon", "cell bar", (C(rz), Sn(rz), 0)) for x in (-.11, 0, .11)]
    group("Old stones bound")                                           # iron and chain round the old posts
    for y in (-1.15, 1.45):
        if s == "back": y = {-1.15: -1.35, 1.45: 1.35}[y]
        a, b = side(s, y-.60, y+.60, 4.70); o = V((*side(s, -.01, .01, 1.0)[0], 0)).normalized(); [strap((*a, z), (*b, z), o, .12, .035, 4) for z in (1.35, 2.95)]
        if L >= 2: t = V((*b, 0)) - V((*a, 0)); m = (V((*a, 0)) + V((*b, 0)))/2; tally(m - o*.06 + V((0, 0, 2.78)), t, (0, 0, 1), 1.26, sd*3 + (y > 0), .038, .18)
def clamps():
    """How this people patch a ruin: iron dogs hammered across the joints of the four bases."""
    group("Old stones bound")
    for k, (sx, sy) in enumerate(CORN):
        R = random.Random(80+k)
        for ax in (0, 1):
            for z, u0, up in ((1.40, -.62, True), (1.40, .46, True), (2.45, -.10, True)):
                d = 1.30 - .05*(z-.24) + .010; u = (u0 + R.uniform(-.10, .10))*(1 if (k + ax) % 2 else -1); p = V((sx*(TC+d), sy*TC + u, z)) if ax == 0 else V((sx*TC + u, sy*(TC+d), z)); o = V((sx, 0, 0)) if ax == 0 else V((0, sy, 0)); e = V((R.uniform(-.10, .10)*(ax == 1), R.uniform(-.10, .10)*(ax == 0), .24)); bar(p - e + o*.02, p + e + o*.02, .075, .05, "firon", "iron dog", o); [spike5(p + g*e + o*.05, -o, .10, .055, "firon", 4, "iron dog") for g in (-1, 1)]

# ── the gate ──
def gate(L):
    group("Gate"); y = -3.30
    for g in (-1, 1): box(.40, .60, 4.44, (g*1.14, y+.20, F), "dbrick", 0, "jamb"); box(.16, .72, 4.40, (g*1.30, y+.64, F), "dstone", 0, "passage wall")
    box(4.62, .84, 2.56, (0, -2.64, 3.90), "dstone", 0, "gate vault"); box(2.5, .12, 4.0, (0, -2.30, F), "dstone", 0, "passage end"); lamp((0, -2.80, 1.45), "blood", 120, .4); lamp((0, -3.9, 1.0), "blood", 26, .4)
    for i in range(7): x = -.84 + .28*i; bar((x, y-.04, 2.15), (x, y-.04, 4.80), .060, None, "firon", "portcullis", (1, 0, 0)); spike5((x, y-.04, 2.16), (0, 0, -1), .34, .058)
    [bar((-.95, y-.04, z), (.95, y-.04, z), .055, None, "firon", "portcullis bar") for z in (2.40, 3.00, 3.60, 4.20)]; [links((g*.46, -2.60, 4.55), (g*.46, -2.60, 2.7 + .4*(g > 0)), .13, .024) for g in (-1, 1)]
    group("Blood marks")
    for g in (-1, 1): tally((g*1.79, -4.455, 4.14), (1, 0, 0), (0, 0, 1), (1.55, 2.15, 2.75)[L-1], 21+g, .044, .22)
    c = (.05, -4.545, 5.40); T = at(c, rx=87); torus(None, .43, .026, T, "rune", 32, 4, name="gate seal"); torus(None, .27, .020, T, "rune", 24, 4, name="gate seal")
    for i in range(9): a = 40*i + 12; bar(T @ V((.285*C(a), .285*Sn(a), 0)), T @ V((.415*C(a+9*(i % 2)), .415*Sn(a+9*(i % 2)), 0)), .026, .03, "rune", "blood mark", T.to_3x3() @ V((0, 0, 1)))
    for x, z1_ in ((-.22, 4.82), (.02, 4.79), (.13, 4.95), (.34, 4.84)): bar((c[0]+x, c[1]-.004, c[2]-math.sqrt(max(.01, .43**2-x*x))), (c[0]+x, c[1]+.012, z1_), .022, .022, "rune", "blood run", (0, -1, 0))
    if L >= 2: [tally((g*.62, -4.545, 5.40), (0, 0, 1), (-g, 0, 0), 1.30 if L == 2 else 1.50, 31+g, .036, .15) for g in (-1, 1)]
    for g in (-1, 1): strap((g*2.32, -4.565, 4.86), (g*2.32, -4.565, 5.92), (0, -1, 0), .13, .04, 4)
    # gatehouse: a low black wall over the old beam, shields and stakes, the skull in the middle
    group("Gatehouse"); box(4.86, 1.92, .52, (0, -3.63, 5.94), "dbrick", 0, "gate wall"); box(4.94, .10, .07, (0, -4.60, 6.38), "dtrim", 0, "gate ledge")
    box(4.86, .22, .32, (0, -4.47, ZD), "dbrick", 0, "gate parapet"); [box(.46, .26, .30, (x, -4.47, ZD+.32), "dbrick", 0, "merlon") for x in (-2.18, -1.18, 1.18, 2.18)]; [box(.52, .32, .045, (x, -4.47, ZD+.62), "dtrim", 0, "merlon cap") for x in (-2.18, -1.18, 1.18, 2.18)]
    box(.16, 1.50, .42, (2.35, -3.62, ZD), "dbrick", 0, "gate parapet"); box(.12, 1.50, .30, (-2.37, -3.62, ZD), "dbrick", 0, "gate parapet"); stake_row((-2.30, -4.52), (2.30, -4.52), ZD+.10, 23, (.44, .66), (.046, .060), 9, 71, skip=set(range(8, 15)))
    box(4.30, 1.86, .06, (.27, -3.42, ZD-.005), "fplank", 0, "gate deck"); box(3.66, 1.50, .08, (0, -1.98, ZD-.025), "fplank", 0, "gangway"); [beam((x, -2.75, ZD-.09), (x, -1.12, ZD-.09), .14, .16, name="gangway beam") for x in (-1.5, -.5, .5, 1.5)]
    group("War shields"); [shield((x, -4.625, 6.20), 0, .300, 0, 31*i) for i, x in enumerate((-2.18, -1.60, -1.02, 1.02, 1.60, 2.18))]; group("Trophies"); fiend_skull((0, -4.63, 6.30), 0, .98, -6)
    for i, x in enumerate((-.96, .96)): lung(x, i)
    camshaft(); furnace(L)
PLAN = [(0, .14), (-.10, .19), (-.24, .265), (-.40, .37), (-.58, .48), (-.78, .565), (-.98, .618), (-1.18, .640), (-1.36, .625), (-1.52, .565), (-1.66, .465), (-1.75, .325), (-1.80, .17)]
def lung(x, i):
    """One forge bellows over the gate: board, leather in folds, iron nose. Each fold is a stiff frame on the same hinge, so plain turning is all the motion there is."""
    n = 5; th = (TO, TS)[i]; nm = "AB"[i]; hinge = V((x, YH, ZH)); rg = lambda a, s, z=0.0, cut=0: [hinge + V((g*w*s, y*math.cos(a)*(1+(s-1)*.35), -y*math.sin(a)*(1+(s-1)*.35) + z)) for g, L_ in ((1, PLAN[cut:]), (-1, PLAN[cut:][::-1])) for y, w in L_]; dl = TO/n*.60; m = 2*len(PLAN)
    group("Bellows bed"); box(1.02, 1.42, .17, (x, YH-1.02, ZD+.05), "ftimber", 0, "bellows bed"); [beam((x-.60, YH+y, ZD+.09), (x+.60, YH+y, ZD+.09), .12, .10, name="bed beam") for y in (-.45, -1.55)]
    q = rg(0, 1.05, -.035); q2 = [p + V((0, 0, .055)) for p in q]; grain(obj("bellows board", q + q2, [tuple(reversed(range(m))), tuple(range(m, 2*m))] + [(j, (j+1) % m, m+(j+1) % m, m+j) for j in range(m)], "ftimber", 0), (0, 1, 0))
    d = V((.12 - x*.52, 1, -.02)).normalized(); o = hinge + V((0, -.02, .05)); tube([o - d*.10, o + d*.30, o + d*1.02], [.150, .115, .070], "firon", 9, "bellows nose", smooth=30); [tube([o + d*(t-.025), o + d*(t+.025)], r, "fsteel", 9, "nose ring", smooth=0) for t, r in ((.04, .155), (.55, .115), (.90, .098))]; box(.52, .16, .30, (x, YH+.03, ZH-.12), "ftimber", 0, "hinge block"); tube([hinge - V((.34, 0, 0)), hinge + V((.34, 0, 0))], .040, "fsteel", 7, "hinge pin", smooth=0)
    ax = (-1, 0, 0)
    for j in range(1, n):
        g = f"Bellows {nm} fold {j}"; group(g); mover(g.lower(), [g], "press", tuple(hinge), ax, k=round(j/n, 4), g=1-2*i, y=round(YS-YH, 5), z=round(ZS-ZH, 5), e=round(CE, 5), r=round(CP, 5), beat=BEAT); a = th*j/n; Q = [rg(a + dl*u, s, cut=2) for u, s in ((-1, .80), (-.55, .93), (0, 1.0), (.55, .93), (1, .80))]
        for z_, q_ in enumerate(Q):                                     # the leather puckers between its stitches
            for k in range(len(q_)): q_[k] = hinge + V(((q_[k]-hinge).x*(1 + (.030 if k % 2 else -.030)), (q_[k]-hinge).y*(1 + (.018 if k % 2 else -.018)), (q_[k]-hinge).z))
        m_ = len(Q[0]); obj("leather fold", [p for q_ in Q for p in q_], [(r_*m_+k, r_*m_+(k+1) % m_, (r_+1)*m_+(k+1) % m_, (r_+1)*m_+k) for r_ in range(4) for k in range(m_)], "hidem", 32)
    g = f"Bellows {nm}"; group(g); mover(g.lower(), [g], "press", tuple(hinge), ax, k=1.0, g=1-2*i, y=round(YS-YH, 5), z=round(ZS-ZH, 5), e=round(CE, 5), r=round(CP, 5), beat=BEAT); up = V((0, math.sin(th), math.cos(th))); q = [p + up*.010 for p in rg(th, 1.075)]; q2 = [p + up*.070 for p in q]; f = V((0, -math.cos(th), math.sin(th))); grain(obj("bellows board", q + q2, [tuple(reversed(range(m))), tuple(range(m, 2*m))] + [(j, (j+1) % m, m+(j+1) % m, m+j) for j in range(m)], "ftimber", 0), f)
    P = lambda u, r, h=.083: hinge + f*r + V((u, 0, 0)) + up*h; [strap(P(-w, r), P(w, r), up, .085, .022, 4) for r, w in ((.46, .38), (.92, .59), (1.70, .38))]; [bolt(hinge + ((e_-hinge) - up*.0)*.972 + up*.070, up, .026, "bronze") for k_, e_ in enumerate(rg(th, 1.05)) if 2 < k_ < m-3]; strap(P(0, .34), P(0, LC-.24), up, .10, .022, 4); bar(P(0, LC-.20, .098), P(0, LC+.20, .098), .30, .030, "fsteel", "wear plate", up); [lathe([(.115, 0), (.115, .035), (.085, .045)], 10, m="firon", T=frame(P(u, 1.22), (1, 0, 0), up), name="air valve", smooth=0) for u in (-.38, .38)]; [obj("painted board", [P(u*a, r, .0725) for u, r in ((.32, .62), (.525, .86), (.565, 1.12), (.525, 1.42), (.37, 1.42), (.41, 1.12), (.37, .90), (.20, .70))], [tuple(range(8))], "pshing", 0) for a in (-1, 1)]
def camshaft():
    """The shaft over the gate: a belt pulley at one end, two off-centre wheels that press the bellows down by turns."""
    group("Camshaft"); mover("camshaft", ["Camshaft"], "spin", (0, YS, ZS), (1, 0, 0), turn=BEAT); pole((-2.36, YS, ZS), (2.02, YS, ZS), .082, None, 8, name="camshaft"); R90 = lambda x, dz=0: at((x, YS, ZS+dz), ry=90)
    [tube([(x-.05, YS, ZS), (x+.05, YS, ZS)], .100, "firon", 8, "shaft hoop", smooth=0) for x in (-1.60, -.42, .42, 1.60, 1.93)]
    for x, e in ((-.96, CE), (.96, -CE)):
        T = R90(x, e); lathe([(CR-.022, -.085), (CR-.022, .085)], 22, m="fwheel", T=T, name="cam", smooth=30); lathe([(CR, -.055), (CR, .055)], 22, m="firon", T=T, name="cam tyre", smooth=30)
        for g in (-1, 1): [bar(T @ V((-.30, u, g*.094)), T @ V((.30, u, g*.094)), .06, .020, "firon", "cam strap", T.to_3x3() @ V((0, 0, g))) for u in (-.13, .13)]; [bolt(T @ V((a, u, g*.104)), T.to_3x3() @ V((0, 0, g)), .022) for a in (-.24, .24) for u in (-.13, .13)]
        lathe([(.108, -.125), (.108, .125)], 8, m="firon", T=R90(x), name="cam boss", smooth=0)
    T = R90(PX); lathe([(RS-.012, -.13), (RS-.012, .13)], 18, m="fwheel", T=T, name="small pulley", smooth=30); [annulus(None, RS+.035, .10, .025, T @ at((0, 0, g*.142)), "firon", n=18, name="pulley flange", bevel=0) for g in (-1, 1)]
    group("Shaft trestles")
    for x in (-1.79, 0, 1.80): [beam((x, YS+g*.34, ZD+.03), (x, YS+g*.04, ZS+.10), .12, .12, name="trestle leg", up=(1, 0, 0)) for g in (-1, 1)]; beam((x, YS-.26, ZD+.42), (x, YS+.26, ZD+.42), .07, .09, name="trestle tie"); box(.20, .34, .12, (x, YS, ZS-.15), "firon", 0, "bearing"); [box(.18, .055, .30, (x, YS+g*.135, ZS-.10), "firon", 0, "bearing") for g in (-1, 1)]; box(.18, .30, .05, (x, YS, ZS+.13), "firon", 0, "bearing cap")
def furnace(L):
    """The mouth of the forge in the foot of the keep, between the two bellows."""
    group("Furnace"); x, z, w, h = .12, 6.52, 1.24, 1.24; yf = K[1] - kh(z+.4); out = .42; arch((x, yf+.02, z), 0, w, h, out, seed=90, n=7); box(w+.9, out+.14, .16, (x, yf-out/2+.02, z-.15), "dtrim", 0, "furnace sill"); q = []
    n = 12; P = [(x-w/2, z), (x+w/2, z)] + [(x + w/2*C(a), z+h-w/2 + w/2*Sn(a)) for a in [180*i/n for i in range(n+1)]]; uvobj("furnace back", [(px, yf-.03, pz) for px, pz in P], [tuple(range(len(P)))], [((px-x)/.95, (pz-z)/.95) for px, pz in P], "coalm", None, 0)
    N = 6; v = [(x-w/2 + w*i/N, yf-.04 - (out-.12)*j/3, z + .34*(1-j/3)**1.4 + .05*math.sin(i*2.1+j*1.7) + .04) for j in range(4) for i in range(N+1)]; uvobj("furnace bed", v, [(j*(N+1)+i, j*(N+1)+i+1, (j+1)*(N+1)+i+1, (j+1)*(N+1)+i) for j in range(3) for i in range(N)], [(p[0]/.95, p[1]/.95) for p in v], "coalm", None, 0)
    for i in range(5): u = x - w*.40 + w*.20*i; t = h - w/2 + math.sqrt(max(0, (w/2)**2 - (u-x)**2)); spike5((u, yf-out+.03, z+t+.03), (0, 0, -1), .30 + .06*(i % 2), .055); spike5((u + w*.10*(i < 4), yf-out+.03, z-.02), (0, 0, 1), .24, .050) if i < 4 else None
    [fire((x+u, yf-.20, z+.16), s, 3, 60+i, .16) for i, (u, s) in enumerate(((-.36, .72), (.02, 1.0), (.38, .78)))]; lamp((x, yf-.62, z+.55), "fire", 70, .25); lamp((x, yf-1.1, z+1.4), "fire", 26, .3)

# ── the great wheel and the belt ──
wp = lambda x, a, r, c=(WX, WY, WZ): V((c[0]+x, c[1]+r*C(a), c[2]+r*Sn(a)))
def millwheel(c, R, w, n, turn, nm, spokes=8, th=.34, hub=.24, rimw=.085):
    """Overshot wheel. Its axle runs along X; the top moves towards the front. The filled side is a still band of blood that the buckets sweep through."""
    P = lambda x, a, r: wp(x, a, r, c); group(nm); mover(nm.lower(), [nm], "spin", c, (1, 0, 0), turn=turn); T = lambda x: at((c[0]+x, c[1], c[2]), ry=90); N = max(16, n)
    for g in (-1, 1):
        x = g*(w/2-rimw/2); annulus(None, R, R-th, rimw, T(x), "fwheel", n=N, name="wheel rim", bevel=0); annulus(None, R+.014, R-.05, rimw*.55, T(x), "firon", n=N, name="wheel tyre", bevel=0)
        for i in range(8): a = 45*i + 11; o = V((g, 0, 0)); bar(P(g*w/2, a, R-th+.02), P(g*w/2, a, R-.03), .15*R/2.2, .030, "firon", "rim plate", o); [bolt(P(g*(w/2+.014), a, R-th*q), o, .024) for q in (.28, .72)]
        for i in range(spokes): a = 360*i/spokes; beam(P(x, a, hub*.6), P(x, a, R-th+.03), .125*R/2.2, .11*R/2.2, "fwheel", "wheel spoke", up=(1, 0, 0))
        if R > 1.5: annulus(None, R*.50, R*.50-.07, .05, T(g*(w/2-.01)), "firon", n=16, name="inner hoop", bevel=0)
    lathe([(R-th, -w/2+rimw), (R-th, w/2-rimw)], N, m="fplank", T=T(0), name="wheel drum", smooth=30)
    for i in range(n): a = 360*i/n; b = a - 26*th/.34*2.2/R*.55; q = [P(x, a_, r) for a_, r in ((a, R-th), (b, R-.015)) for x in (-w/2+rimw, w/2-rimw)]; obj("bucket board", q, [(0, 1, 3, 2)], "fplank", 0, solid=.028)
    lathe([(hub, -w/2-.05), (hub*1.04, 0), (hub, w/2+.05)], 10, m="fwheel", T=T(0), name="wheel hub", smooth=0); [lathe([(hub*1.08, -.035), (hub*1.08, .035)], 10, m="firon", T=T(g*(w/2+.01)), name="hub band", smooth=0) for g in (-1, 1)]; return P, T
def bloodband(c, R, w, a0, a1, th=.34, n=14, nm="Wheel blood"):
    group(nm); P = lambda x, a, r: wp(x, a, r, c); v, uv = [], []; L = R*D(abs(a1-a0))
    for i in range(n+1):
        t = i/n; a = a0 + (a1-a0)*t; r = R - .075 - .05*(t > .8)*(t-.8)*5 - (0 if i % 2 else .012)
        for x in (-w/2, 0, w/2): v.append(P(x, a, r)); uv.append((x/1.7*1.4, t*L/1.7*.62))
    uvobj("wheel blood", v, [(i*3+k, i*3+k+1, i*3+k+4, i*3+k+3) for i in range(n) for k in (0, 1)], uv, "bloodm", None, 80)
def wheelhouse(L):
    c = (WX, WY, WZ); P, T = millwheel(c, WR, WW, 20, TURN, "Blood wheel"); tube([(c[0]-.86, WY, WZ), (K[0]-kh(WZ)+.06, WY, WZ)], .088, "firon", 8, "axle", smooth=30)
    dx = PX - WX; lathe([(RP-.012, -.13), (RP-.012, .13)], 28, m="fwheel", T=T(dx), name="great pulley", smooth=30); lathe([(RP-.10, .13), (RP-.10, -.13)], 28, m="fwheel", T=T(dx), name="great pulley", smooth=30); [annulus(None, RP+.03, RP-.10, .025, T(dx+g*.142), "firon", n=28, name="pulley flange", bevel=0) for g in (-1, 1)]; [beam(P(dx, a, .10), P(dx, a, RP-.08), .10, .12, "fwheel", "pulley spoke", up=(1, 0, 0)) for a in range(0, 360, 60)]; lathe([(.19, -.16), (.19, .16)], 8, m="firon", T=T(dx), name="pulley hub", smooth=0)
    bloodband(c, WR, WW-.17, 97, 205); lamp((WX-.25, WY-1.5, WZ+1.55), "blood", 26, .3); lamp((WX, WY, WZ-2.6), "blood", 60, .5)
    group("Watch fires"); [cresset((-3.86, WY+y, 4.92), .82, 24, 40+i, 3) for i, y in enumerate((-1.62, 1.66))]; lamp((WX-1.25, WY-.4, WZ+.9), "fire", 34, .4); lamp((WX-1.1, WY-1.2, WZ+1.9), "blood", 26, .4)
    group("Wheel frame"); x = -3.60; beam((x, WY, 4.90), (x, WY, WZ+.14), .20, .20, name="bearing post", up=(1, 0, 0)); [beam((x, WY+g*.95, 4.94), (x, WY+g*.06, WZ-.10), .12, .12, name="bearing strut", up=(1, 0, 0)) for g in (-1, 1)]; box(.26, .30, .30, (x, WY, WZ-.15), "firon", 0, "bearing"); lathe([(.36, 0), (.36, .07), (.22, .12)], 8, m="firon", T=at((K[0]-kh(WZ), WY, WZ), ry=-90), name="wall bearing", smooth=0)
    # the belt: straight runs and the parts that lie on the pulleys
    group("Belt"); A, B = V((0, WY, WZ)), V((0, YS, ZS)); d = B-A; dd = d.length; u = d/dd; n_ = V((0, -u.z, u.y)); n_ = n_ if n_.z > 0 else -n_; cs = (RP-RS)/dd; sn = math.sqrt(1-cs*cs); hi, lo = u*cs + n_*sn, u*cs - n_*sn; an = lambda v: math.degrees(math.atan2(v.z, v.y)); r1, r2 = RP+.012, RS+.012
    ah, al = an(hi) % 360, an(lo) % 360; pts = [wp(PX-WX, a, r1) for a in [al - ((al-ah) % 360 - 360)*i/14 for i in range(15)]]; pts2 = [wp(PX, a, r2, (0, YS, ZS)) for a in [ah + ((al-ah) % 360)*i/8 for i in range(9)]]; loop = pts + pts2; n = len(loop); v, uv, l = [], [], 0.0
    for i in range(n+1): p = loop[i % n]; l += (p - loop[i-1]).length if i else 0; v += [p - V((.105, 0, 0)), p + V((.105, 0, 0))]; uv += [(0.0, l/1.5), (.14, l/1.5)]
    uvobj("belt", v, [(2*i, 2*i+1, 2*i+3, 2*i+2) for i in range(n)], uv, "hided", None, 30, .022)

# ── the keep ──
def hall_roof(o, i, r, z0, z1, zi, t0, t1, m0, m1, d, seed=0, dragons=(True, False)):
    """Long shingled roof over a fighting gallery: outer eave o, inner eave i, ridge r (distances from the keep's middle along d), running from t0 to t1 across it."""
    X = lambda q, t, z: V((K[0] + d[0]*q - d[1]*t, K[1] + d[1]*q + d[0]*t, z)); a, b = X(o, t0, 0).to_2d(), X(o, t1, 0).to_2d(); shroof(a, b, o-r, z0, z1, seed=seed); a, b = X(i, t1, 0).to_2d(), X(i, t0, 0).to_2d(); shroof(a, b, r-i, zi, z1, seed=seed+1, pband_=False, ends=False); beam(X(r, t0-.12, z1+.045), X(r, t1+.12, z1+.045), .13, .12, name="ridge")
    for e, t, on, dr in ((-1, t0, m0, dragons[0]), (1, t1, m1, dragons[1])):
        if not on: continue
        obj("gable", [X(o-.14, t-e*.10, z0+.04), X(i+.10, t-e*.10, zi+.04), X(r, t-e*.10, z1-.03)], [(0, 1, 2)], "fplank", 0, solid=.05); barge(X(o+.03, t+e*.03, z0-.01), X(r, t+e*.03, z1+.02), .15, .05, .20); barge(X(i-.03, t+e*.05, zi-.01), X(r, t+e*.05, z1+.02), .15, .05, .20)
        if dr: q = X(r, t+e*.02, z1+.02); dragon(tuple(q), (X(0, 1, 0)-X(0, 0, 0))*e, .74)
def gallery(d, t0, t1, z=6.72, h=1.02, seed=0, end0=True):
    """Timber fighting gallery hung on the keep's side; d = where it looks, t0..t1 = its reach along the wall."""
    X = lambda q, t, zz: V((K[0] + d[0]*q - d[1]*t, K[1] + d[1]*q + d[0]*t, zz)); rz = math.degrees(math.atan2(d[1], d[0])) + 90; L = t1-t0; m = (t0+t1)/2; bx = lambda w, dd, hh, p, mm, nm: box(w, dd, hh, tuple(p), mm, 0, nm, rz=rz); bx(L, .07, h, X(2.33, m, z), "fplank", "gallery wall"); bx(L, .52, .07, X(2.12, m, z-.05), "fplank", "gallery floor"); n = max(3, round(L/.86))
    for i in range(n+1): t = t0 + .07 + (L-.14)*i/n; beam(X(2.38, t, z-.16), X(2.38, t, z+h+.02), .13, .12, name="gallery post", up=(d[0], d[1], 0)); beam(X(kh(6.05)-.02, t, 6.02), X(2.33, t, z-.06), .10, .11, name="gallery strut", up=(d[0], d[1], 0)); beam(X(1.95, t, z-.09), X(2.50, t, z-.09), .11, .11, name="floor beam")
    [beam(X(2.385, t0, zz), X(2.385, t1, zz), .06, .09, name="rail") for zz in (z+.04, z+.40)]
    for i in range(n): t = t0 + .07 + (L-.14)*(i+.5)/n; slit5(tuple(X(2.365, t, z+.52)), rz, .10, .34)
    if end0: box(.10, .10, h, tuple(X(2.12, t0+.05, z)), "fplank", 0, "gallery end"); bx2 = X(2.12, t0+.04, z); box(*((.46, .07) if d[0] else (.07, .46)), h, tuple(bx2), "fplank", 0, "gallery end")
def keep(L):
    group("Keep"); H1 = KT-F; frus(KW, KW, KW-2*KB*H1, KW-2*KB*H1, H1, (*K, F), "dstone", 0, "keep"); quoins(K, kh(F), KB, 3.0, KT-.02, 5, size=.58, zb=F); knobs(K, kh(F), KB, 3.6, 6.5, 3, ((-1, 0), (0, -1)), 9, zb=F); knobs(K, kh(F), KB, 3.6, 6.5, 4, ((1, 0), (0, 1)), 5, zb=F)
    for z in (5.62,): h = kh(z)+.012; [strap(a + V((0, 0, z)), b + V((0, 0, z)), (dx, dy, 0), .13, .035, 9, name="keep band") for a, b, (dx, dy), rz in [(V((*a, 0)), V((*b, 0)), o, rz) for a, b, o, rz in sq(K, h)]]
    for g, x in ((-1, K[0]-1.62), (1, K[0]+1.42)): slit5((x, K[1]-kh(6.0)-.004, 5.86), 0, .11, .50)
    box(3.30, 3.70, .07, (K[0], K[1]-.12, KT-.03), "fplank", 0, "keep deck"); group("Keep galleries"); gallery((-1, 0), -3.30+K[1], 1.52, seed=1); gallery((1, 0), -1.52, 2.35, seed=2); gallery((0, 1), -2.35, 2.35, seed=3, end0=False)
    group("Keep roofs"); hall_roof(2.66, 1.46, 2.02, 7.68, 8.42, 7.86, -2.72, 1.58, False, True, (-1, 0), 1, (False, True)); hall_roof(2.66, 1.46, 2.02, 7.68, 8.42, 7.86, -1.58, 2.72, True, False, (1, 0), 3); hall_roof(2.66, 1.46, 2.02, 7.68, 8.42, 7.86, -2.66, 2.66, True, True, (0, 1), 5, (False, False))
    group("Keep crown"); yb = K[1]-kh(KT)+.10; box(3.50, .24, .30, (K[0], yb, KT), "dbrick", 0, "keep parapet"); stake_row((K[0]-1.72, yb-.10), (K[0]+1.72, yb-.10), KT+.10, 17, (.50, .78), (.052, .068), 9, 81)
    if L == 1: vat((K[0]+.02, K[1]+.10), KT+.02, 1.14, 1); gallows((K[0]+.02, K[1]+.10), KT+.02, 2.52, 1.80)
    else: upper(L)
def gallows(c, z, h, r, arm=.55):
    """Hoist over the vat: the cage goes in, the blood comes out."""
    group("Vat hoist"); a, b = pc(c, 135, r, z), pc(c, -45, r, z); top = V((0, 0, h)); [beam(p, p + top + V((0, 0, .16)), .15, .15, name="hoist post", up=(1, 1, 0)) for p in (a, b)]; beam(a + top - (b-a).normalized()*.22, b + top + (b-a).normalized()*.22, .16, .18, name="hoist beam"); [beam(p + V((0, 0, h-.62)), p.lerp(q, .22) + V((0, 0, h-.06)), .085, .09, name="hoist brace", up=(1, 1, 0)) for p, q in ((a, b), (b, a))]; m = (a+b)/2 + V((0, 0, h-.08)); tube([m - V((.10, .10, 0)), m + V((.10, .10, 0))], .10, "firon", 8, "hoist sheave", smooth=0); cage(tuple(m - V((0, 0, .06))), .70, .185, .16, 2); [spike5(p + top + V((0, 0, .16)), (0, 0, 1), .22, .05) for p in (a, b)]
def vat(c, z, R, L):
    """The blood vat on its fire bed: riveted iron, hooked rim, a spout on the wheel's side. Returns the height of its rim."""
    group("Fire bed"); lathe([(R*1.30, 0), (R*1.33, .08), (R*1.27, .30), (R*1.15, .34), (R*1.10, .16)], 13, (*c, z), "dquoin", name="fire bed", smooth=0); lathe([(R*1.13, .16), (R*.5, .24), (0, .22)], 13, (*c, z), "coalm", name="furnace bed", smooth=0); group("Vat"); z0 = z + .34; Rr = R
    lathe([(R*.30, 0), (R*.62, .05), (R*.86, .24), (R*.965, .54), (R*.985, .88), (R*1.085, .96), (R*1.085, 1.03), (R*.985, 1.03), (R*.955, .86)], 22, (*c, z0), "firon", name="vat", smooth=30); [box(.26, .26, .34, tuple(pc(c, a, R*.80, z+.10)), "firon", 0, "vat foot", rz=a) for a in (20, 110, 200, 290)]
    for zz, r in ((.38, .925), (.70, .982)): lathe([(R*r+.012, -.035), (R*r+.016, .035)], 22, (*c, z0+zz), "rust", name="vat band", smooth=30); [bolt(pc(c, 18*i, R*r+.012, z0+zz), (C(18*i), Sn(18*i), 0), .024) for i in range(20)]
    for i in range(11): a = 360*i/11 + 8; bar(pc(c, a, R*.90, z0+.24), pc(c, a, R*1.0, z0+.90), .055, .03, "firon", "vat stave", (C(a), Sn(a), 0))
    zr = z0+1.03; disc(at((*c, z0+.93)), R*.968, "bloodm", "blood pool", 22, 0, 1/1.7, (1.0, .66, .33), .02)
    for i in range(15):
        a = 24*i + 12
        if abs((a-180+180) % 360 - 180) > 15: p = pc(c, a, R*1.055, zr-.02); o = V((C(a), Sn(a), 0)); tube([p, p + o*.07 + V((0, 0, .14)), p + o*.03 + V((0, 0, .30))], [.034, .026, .003], "firon", 4, "rim hook", smooth=0)
    lamp((*c, zr+.75), "blood", (34, 40, 50)[L-1], .6); [lamp(tuple(pc(c, a, R*1.55, z+.75)), "fire", 14, .3) for a in (225, 315)]
    n, s = ((9, .72), (11, .95), (16, 1.55))[L-1]; [flame(tuple(pc(c, 360*i/n + 13, R*1.20, z+.18)), .62*s*(1 if i % 2 else .8), 1.0*s*(1 if i % 2 else .74), 5*i, 1 if i % 3 else -1, 1.6) for i in range(n)]; return zr
def spout(c, R, zr, end):
    p = V((c[0]-R*1.02, c[1], zr-.20)); group("Blood chutes"); return chute([tuple(p), end], .30, .17, 4)
def lower_chute(P):
    """Last run down to the great wheel, and the fall onto its buckets."""
    group("Blood chutes"); chute(P, .32, .18, 8); e = V(P[-1]); group("Blood falls"); ribbon([tuple(e + V((.05, .02, .10))), tuple(e + V((-.10, -.07, .04))), tuple(e + V((-.19, -.15, -.17))), (WX-.04, WY-.24, WZ+WR-.05)], (.35, -1, 0), (.28, .36), seg=8, seed=5); group("Blood chutes")
def rchain(a, b, sag, s=.13):
    q = [spline([a, V(a).lerp(V(b), .5) - V((0, 0, sag)), b], i/8) for i in range(9)]; [links(q[i], q[i+1], s, .024) for i in range(8)]
U2, UW, UB = (.64, 1.10), 2.94, .045                               # upper keep
def upper(L):
    c, zt = U2, (10.10, 10.95)[L-2]; z0 = KT-.04; uh = lambda z: UW/2 - UB*(z-z0); group("L2 Upper keep"); H = zt-z0; frus(UW, UW, UW-2*UB*H, UW-2*UB*H, H, (*c, z0), "dstone", 0, "upper keep"); quoins(c, UW/2, UB, z0, zt-.9, 9, size=.50, zb=z0); knobs(c, UW/2, UB, z0+.3, zt-1.2, 6, ((-1, 0), (0, -1)), 4, zb=z0)
    zg = zt-.86; Hg = 1.64
    for a, b, (dx, dy), rz in sq(c, Hg):
        o = V((dx, dy, 0)); t = V((-dy, dx, 0)); m = V((*c, 0)) + o*Hg; box(2*Hg, .07, .82, tuple(m - o*.03 + V((0, 0, zg))), "fplank", 0, "gallery wall", rz=rz); [beam(m + t*u - o*.40 + V((0, 0, zg-.05)), m + t*u + o*.13 + V((0, 0, zg-.05)), .10, .11, name="floor beam") for u in (-1.38, -.69, 0, .69, 1.38)]; [beam(m + t*u - o*(Hg-uh(zg-.6)+.02) + V((0, 0, zg-.62)), m + t*u - o*.02 + V((0, 0, zg-.06)), .09, .10, name="gallery strut", up=o) for u in (-1.38, 0, 1.38)]
        [beam(m - t*Hg + o*.025 + V((0, 0, zz)), m + t*Hg + o*.025 + V((0, 0, zz)), .06, .085, name="rail") for zz in (zg+.04, zg+.36)]; [slit5(tuple(m + t*u + o*.006 + V((0, 0, zg+.45))), rz, .095, .28) for u in (-1.0, -.34, .34, 1.0)]; [beam(m + t*u + o*.03 + V((0, 0, zg-.10)), m + t*u + o*.03 + V((0, 0, zg+.86)), .11, .11, name="gallery post", up=o) for u in (-.67, .67)]
    box(2*Hg, 2*Hg, .06, (*c, zg-.03), "fplank", 0, "gallery floor"); [beam((c[0]+ax*(Hg-.02), c[1]+ay*(Hg-.02), zg-.18), (c[0]+ax*(Hg-.02), c[1]+ay*(Hg-.02), zg+.88), .15, name="corner post", up=(1, 0, 0)) for ax, ay in CORN]
    group("L2 Upper roof"); He, Hr, ze, zr_ = 1.94, 1.16, zt-.10, zt+.50
    for i, (a, b, (dx, dy), rz) in enumerate(sq(c, He)): skirt5(a, b, He-Hr, ze, zr_, 30+i)
    for ax, ay in CORN: e, r = V((c[0]+ax*He, c[1]+ay*He, ze)), V((c[0]+ax*Hr, c[1]+ay*Hr, zr_)); beam(e + V((0, 0, .045)), r + V((0, 0, .045)), .12, .12, name="hip"); dragon(tuple(e + V((-ax*.10, -ay*.10, .06))), (ax, ay), .56, .12, 6)
    group("L2 Upper keep"); box(2*Hr+.06, 2*Hr+.06, .10, (*c, zr_-.04), "dtrim", 0, "crown stone"); [box(2*Hr+.10 if dy else .16, .16 if dy else 2*Hr+.10, .20, (c[0]+dx*Hr, c[1]+dy*Hr, zr_+.02), "dbrick", 0, "crown parapet") for dx, dy in ((0, -1), (1, 0), (0, 1), (-1, 0))]
    group("L2 Blood marks"); [tally((c[0]+x, c[1]-uh(zg-.14)+.01, zg-.14), (1, 0, 0), (0, -UB, 1), .98 if L == 2 else 1.5, 41+i, .038, .17, False) for i, x in enumerate((-.92, .95))]; [tally((c[0]-uh(zg-.14)+.01, c[1]+y, zg-.14), (0, -1, 0), (-UB, 0, 1), .98 if L == 2 else 1.5, 45+i, .038, .17, False) for i, y in enumerate((-.92, .92))]
    R = 1.06; rim = vat(c, zr_+.06, R, L); z1 = rim-.16; screw(c, R, rim, L)
    if L == 2:
        gallows(c, zr_+.06, 2.02, 1.58); fallx = -1.62; group("Blood chutes"); chute([(c[0]-R*1.0, c[1]-.02, rim-.22), (-1.05, .98, rim-.33), (fallx+.10, .92, rim-.44)], .30, .17, 6); group("Blood falls"); ribbon([(fallx+.14, .93, rim-.34), (fallx-.02, .92, rim-.42), (fallx-.10, .92, rim-.80), (fallx-.12, .92, 10.0), (fallx-.12, .92, 9.12)], (0, 1, 0), (.26, .36), seg=12, seed=8)
        basin((fallx-.12, .92), 8.62)
    else: second_wheel(c, R, rim); horns(c, zr_, rim)
    lower_chute([(-1.92, .84, 8.98), (-2.24, .52, 8.90), (-2.62, .14, 8.74)]); group("L2 Gibbets")
    for a in (135, -45): p0, p1 = pc(c, a, 1.75, zg+.96), pc(c, a, 3.02, zg+1.12); beam(p0, p1, .12, .13, name="gibbet arm"); beam(pc(c, a, 1.95, zg+.40), pc(c, a, 2.62, zg+1.02), .085, .09, name="gibbet brace", up=(0, 0, 1)); cage(tuple(p1 - (p1-p0).normalized()*.12 - V((0, 0, .05))), .88, .215, .30, 1 + (a > 0))
def skirt5(a, b, up, z0, z1, seed):
    """One side of the upper roof, narrowing to the top; painted row near the eave."""
    A, B = V((*a, z0)), V((*b, z0)); d = (B-A); L = d.length; d /= L; n = V((d.y, -d.x, 0)); U = -n*up + V((0, 0, z1-z0)); q = lambda x, t: A + d*(up*t + (L-2*up*t)*x) + U*t; [obj("shingle roof", [q(0, t0), q(1, t0), q(1, t1), q(0, t1)], [(0, 1, 2, 3)], mm, 0, solid=.055) for t0, t1, mm in ((0, .16, "shingle"), (.16, .44, "pshing"), (.44, 1, "shingle"))]; R = random.Random(seed); k = round(L/.17); nr = d.cross(U).normalized(); nr = nr if nr.z > 0 else -nr; Ul = U.normalized()
    for i in range(k): x = L*(i+.5)/k; w = L/k*R.uniform(.80, .96); T = frame(A + d*x + Ul*(.09-R.uniform(.02, .10)) + nr*(.012 + R.uniform(0, .012)), d, nr) @ Matrix.Rotation(D(R.uniform(-4, 4)), 4, "Z"); obj("loose shingle", [(x_*w/2, y_, z_) for z_ in (0, .022) for x_, y_ in ((-1, -.11), (1, -.11), (1, .13), (-1, .13))], [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (3, 0, 4, 7)], "shingle", 0, T=T)
def basin(c, z):
    group("Blood chutes"); lathe([(.20, 0), (.34, .10), (.42, .38), (.46, .40), (.46, .46), (.38, .46), (.36, .36)], 10, (*c, z), "firon", name="basin", smooth=0); disc(at((*c, z+.39)), .375, "bloodm", "basin blood", 12, 0, 1/1.7, (1.0,), .015); [beam((c[0]+x, c[1]+y, 8.10), (c[0]+x*.8, c[1]+y*.8, z+.10), .09, .09, name="basin leg", up=(1, 0, 0)) for x in (-.26, .26) for y in (-.26, .26)]
def second_wheel(c, R, rim):
    """Level 3: the fall drives a second wheel before it reaches the great one."""
    r, w = .92, .36; q = (-1.72, .92, 10.20); millwheel(q, r, w, 12, 5.4, "L3 Upper wheel", 6, .20, .13, .055); bloodband(q, r, w-.11, 97, 205, .20, 10, "L3 Wheel blood"); group("L3 Wheel frame"); tube([(q[0]-.46, q[1], q[2]), (c[0]-1.30, q[1], q[2])], .055, "firon", 7, "axle", smooth=30)
    x = q[0]-.36; beam((x, q[1], 8.30), (x, q[1], q[2]+.10), .12, .12, name="bearing post", up=(1, 0, 0)); [beam((x, q[1]+g*.62, 8.05), (x, q[1]+g*.05, q[2]-.12), .085, .085, name="bearing strut", up=(1, 0, 0)) for g in (-1, 1)]; box(.16, .19, .19, (x, q[1], q[2]-.095), "firon", 0, "bearing")
    group("Blood chutes"); chute([(c[0]-R*1.0, c[1]-.02, rim-.22), (-1.02, .98, rim-.40), (-1.52, .86, rim-.62)], .30, .17, 6); group("Blood falls"); ribbon([(-1.46, .88, rim-.52), (-1.60, .84, rim-.60), (-1.70, .80, rim-.86), (-1.73, .78, q[2]+r-.03)], (.2, 1, 0), (.24, .28), seg=8, seed=11); ribbon([(-1.74, .42, 9.46), (-1.78, .56, 9.26), (-1.82, .74, 9.04)], (1, 0, 0), (.26, .28), seg=4, seed=12); basin((-1.80, .86), 8.60)
def screw(c, R, rim, L):
    """The blood screw: an endless thread in an open trough that lifts the blood from the pit back to the vat."""
    A, B = V((2.92, -2.04, 5.30)), V((.86, -1.02, rim+.24)); d = (B-A); Ln = d.length; d /= Ln; T = frame(A, V((0, -1, .3)), d); r = .315; nm = "L2 Blood screw"; group(nm); mover("blood screw", [nm], "spin", tuple(A), tuple(d), turn=-3.2); tube([A - d*.20, A + d*(Ln+.22)], .070, "ftimber", 8, "screw shaft", smooth=30); pit = .52; Lt = Ln-.30; n = round(Lt/pit*10); v = []
    for i in range(n+1): a = 36*i; z = Lt*i/n; v += [T @ V((.06*C(a), .06*Sn(a), z)), T @ V((r*C(a), r*Sn(a), z))]
    obj("screw thread", v, [(2*i, 2*i+1, 2*i+3, 2*i+2) for i in range(n)], "rust", 60, solid=.022); [tube([A + d*(z-.03), A + d*(z+.03)], .105, "firon", 8, "shaft hoop", smooth=0) for z in (-.12, Ln+.10)]
    group("L2 Screw trough"); a0, a1, m = 98, 262, 8; k = round(Ln/.62); ang = [a0 + (a1-a0)*i/m for i in range(m+1)]; w0 = r+.035; v = [T @ V((q*C(a), q*Sn(a), z)) for z in (.0, Ln) for q in (w0, w0+.045) for a in ang]; N = m+1
    grain(obj("screw trough", v, [(i, i+1, 2*N+i+1, 2*N+i) for i in range(m)] + [(N+i+1, N+i, 3*N+i, 3*N+i+1) for i in range(m)] + [(0, N, 3*N, 2*N), (m+N, m, 2*N+m, 3*N+m)] + [(i+1, i, N+i, N+i+1) for i in range(m)] + [(2*N+i, 2*N+i+1, 3*N+i+1, 3*N+i) for i in range(m)], "ftimber", 30), d)
    for j in range(k+1): z = .06 + (Ln-.12)*j/k; full = j % 2 == 0; p = [T @ V(((w0+.055)*C(a), (w0+.055)*Sn(a), z)) for a in ([a0-8 + (a1-a0+16)*i/m for i in range(m+1)] if not full else range(0, 361, 24))]; tube(p, .028, "firon", 4, "trough hoop", smooth=0, up=d, cap=not full)
    v, uv = [], []; K_ = 26
    for i in range(K_+1):
        z = Ln*i/K_
        for a in (112, 146, 180, 214, 248): v.append(T @ V(((r*.86)*C(a), (r*.86)*Sn(a), z))); uv.append((a/360*r*6.28/1.7*1.6, -z/1.7*.7))
    uvobj("screw blood", v, [(i*5+q, i*5+q+1, i*5+q+6, i*5+q+5) for i in range(K_) for q in range(4)], uv, "bloodm", None, 80); lamp(tuple(A + d*Ln*.45 + V((0, -.8, .3))), "blood", 16, .4)
    group("L2 Screw frame"); x = A + d*.02; box(1.02, .94, 4.70, (2.94, -2.0, F), "dbrick", 0, "sump"); box(1.10, 1.02, .08, (2.94, -2.0, 5.04), "dtrim", 0, "sump lip"); disc(at((2.94, -2.0, 5.125)), .44, "bloodm", "basin blood", 12, 0, 1/1.7, (1.0,), .01)
    for t, foot in ((.40, (K[0]+1.55, K[1]-1.90, KT-.1)), (.70, (c[0]+.60, c[1]-1.62, 9.4 if L == 2 else 9.9))): p = A + d*Ln*t; o = T.to_3x3() @ V((-1, 0, 0)); b = p + o*(w0+.13); s = d.cross(o).normalized(); [beam(b + s*g*.24, V(foot) + s*g*.16, .10, .10, name="screw prop", up=(1, 0, 0)) for g in (-1, 1)]; beam(b - s*.40, b + s*.40, .11, .11, name="screw cradle")
    group("Blood chutes"); e = B - d*.16; q = pc(c, -66, R*.96, rim-.10); s0 = e + V((-.02, .46, -.10)); chute([tuple(s0), tuple(s0.lerp(q, .5) + V((0, 0, -.02))), tuple(q)], .26, .15, 4); group("Blood falls"); ribbon([tuple(e + V((-.02, .10, .06))), tuple(e + V((-.02, .28, .10))), tuple(s0 + V((0, .06, .08)))], (1, 0, 0), (.20, .22), seg=4, seed=21)
def horns(c, z, rim):
    """Two great horns grown over the vat, held in iron sockets and chained to each other."""
    group("L3 Horns"); tips = []
    for a in (135, -45):
        P = [(1.30, z-.72), (1.95, z-.46), (2.62, z+.22), (2.98, z+1.10), (2.96, z+2.00), (2.56, z+2.80)]; N = 30; W_ = [spline([(r, 0, zz) for r, zz in P], i/N) for i in range(N+1)]; W_ = [pc(c, a, p.x, p.z) for p in W_]; r = [(.43*(1-i/N)**.82 + .012)*(1.055 if i % 2 else .965) for i in range(N+1)]; up = (-Sn(a), C(a), 0); k = 21
        o = grain(tube(W_[:k+1], r[:k+1], "hornm", 10, "great horn", smooth=30, up=up), (0, 0, 1)); grain(tube(W_[k:], r[k:], "hornt", 10, "great horn tip", smooth=30, up=up), (0, 0, 1)); [tube([W_[i], W_[i+1], W_[i+2]], [r[i]*1.12, r[i+1]*1.12, r[i+2]*1.13], "firon", 10, "horn band", smooth=0, up=up) for i in (5, 12, 19)]; box(.92, .92, .50, tuple(pc(c, a, 1.44, z-.98)), "firon", 0, "horn socket", rz=a); [bolt(pc(c, a, 1.44, z-.72) + V((-Sn(a), C(a), 0))*g*.47, V((-Sn(a), C(a), 0))*g, .05) for g in (-1, 1)]; tips.append(W_[25]); low = globals().setdefault('_low', {}); low[a] = W_[18]
    rchain(tips[0], tips[1], .30, .17); m = V(tips[0]).lerp(V(tips[1]), .5) - V((0, 0, .33)); cage(tuple(m), .64, .185, .10, 4); group("L3 Horns"); [rchain(tuple(low[a]), tuple(pc(c, a+g*38, 1.50, z+.15)), .20, .15) for a in (135, -45) for g in (-1, 1)]

# ── what stands about ──
def barrel(p, r=.17, h=.44, blood=True):
    lathe([(r*.86, 0), (r*1.04, h*.5), (r*.88, h), (r*.80, h), (r*.80, h*.90)], 10, p, "ftimber", name="barrel", smooth=30); [lathe([(r*q, 0), (r*q, .035)], 10, (p[0], p[1], p[2]+h*t), "firon", name="barrel hoop", smooth=0) for q, t in ((.98, .14), (1.0, .76))]
    if blood: disc(at((p[0], p[1], p[2]+h*.90)), r*.80, "bloodm", "basin blood", 10, 0, 1/1.7, (1.0,))
def yard(L):
    group("Torture yard"); breaking_wheel((3.92, .30, 4.92), 2.55, .50, -45, 50); breaking_wheel((-.95, 3.95, 4.92), 2.35, .47, -35, 54, 1); [barrel((x, y, 4.92)) for x, y in ((3.86, 1.75), (3.74, 2.12), (3.98, 2.16))]; [barrel((x, y, 4.92), .16, .42, False) for x, y in ((-3.78, 2.10), (-3.80, 1.72))]
    # stretching frame on the back wall
    q = lambda x, y, z: V((1.35 + x, 3.80 + y, 4.92 + z)); [beam(q(g*.34, -.42, .34), q(g*.34, .42, .74), .075, .085, name="rack frame") for g in (-1, 1)]; [beam(q(g*.34, y, 0), q(g*.34, y, z), .07, .07, name="rack leg", up=(1, 0, 0)) for g in (-1, 1) for y, z in ((-.34, .36), (.34, .70))]; [pole(q(-.46, y, z), q(.46, y, z), .050, None, 7, name="rack roller") for y, z in ((-.40, .42), (.40, .80))]; box(.62, .74, .04, tuple(q(0, 0, .50)), "fplank", 0, "rack bed", rx=25)
    [links((3.44, y, 4.72), (3.44, y, 3.5), .13, .024) for y in (-1.2, -.7, 1.1)]; [links((x, 3.44, 4.72), (x, 3.44, 3.6), .13, .024) for x in (-2.0, 1.9)]
def A_fe5(L):
    group("Old stones: towers"); [old_tower(*CORN[k], (1.16, 1.05, .95), 11+k, k0=k) for k in range(4)]; [frus(2.36, 2.36, 2.08, 2.08, 3.0, (sx*TC, sy*TC, .30), "megadark", 0, "tower heart") for sx, sy in CORN]; footing(); threshold()
    clamps(); [tower(k, L) for k in range(4)]; [curtain(s, L) for s in ("left", "right", "back")]; gate(L); wheelhouse(L); keep(L); yard(L)
    if L == 1: lower_chute([(K[0]+.02-1.14*.98, K[1]+.08, 9.14), (-1.55, .62, 9.00), (-2.62, .14, 8.74)]); beam((K[0]-2.02, .60, 8.42), (K[0]-2.02, .60, 8.94), .11, .11, name="chute prop", up=(1, 0, 0))
    group("Blood chutes"); beam((K[0]-2.36, .16, 7.72), (-2.50, .14, 8.68), .10, .10, name="chute prop", up=(0, 1, 0))
states.BUILD["A", "fe"] = A_fe5
