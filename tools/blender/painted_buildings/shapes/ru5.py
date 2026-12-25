"""Runai's fortress, the lifted caravanserai. Sandstone walls and drum towers stand on the old stones, whose cracks are healed with glowing sand; inside, dark silk shades the court.
Over a well of sand that runs upwards floats the upper house, on a piece of the old building torn out of the ground. Three long silk envelopes carry it, each by a whole side.
A level shows in how much of the house flies and how high: 1 = one storey under a silver dome; 2 = an open loggia on top, a ring of light, a cargo lift; 3 = the dome itself leaves its tower and floats on a sun-stone, a hanging pavilion joins."""
from kit_ru import *
import states
C0 = (0, .45); Z0, ZW, ZK = 3.40, 5.00, 4.94                                  # keep middle; top of the old tower stones, wall walk
ZBS = (7.30, 7.68, 8.02)                                            # underside of the floating house at each level
BEAT = 7.0; BOB = .055
Q = lambda r, d: (C0[0] + RD(r, d)[0], C0[1] + RD(r, d)[1])         # a place given as the match camera sees it: right, depth
Q3 = lambda r, d, z: V((*Q(r, d), z))
def chs(c, w, ch, z):
    q = w/2; return [V((c[0]+x, c[1]+y, z)) for x, y in ((-q+ch, -q), (q-ch, -q), (q, -q+ch), (q, q-ch), (q-ch, q), (-q+ch, q), (-q, q-ch), (-q, -q+ch))]
def edges(P): return [(P[i], P[(i+1) % len(P)]) for i in range(len(P))]

# ── corner towers ──
AIM = (225, 315, 45, 135)
def tower(k, L):
    sx, sy = CORN[k]; c = (sx*TC, sy*TC); group("Towers"); octo(c, [(1.19, Z0-.10), (1.19, Z0+.16), (1.10, Z0+.34)], "rpave", "tower shoulder", cap=0) if False else octo(c, [(1.19, Z0-.10), (1.19, Z0+.16), (1.10, Z0+.34)], "rpave", "tower shoulder")
    round5(c, [(1.135, Z0+.28), (1.03, 5.10)], "rblock", "tower drum"); r_ = lambda z: 1.135 + (1.03-1.135)*(z-Z0-.28)/(5.10-Z0-.28)
    for z in (3.92, 4.32): round5(c, [(r_(z)+.002, z), (r_(z)+.014, z), (r_(z+.13)+.014, z+.13), (r_(z+.13)+.002, z+.13)], "rdark", "dark course")
    round5(c, [(r_(4.70)+.045, 4.70), (r_(4.70)+.045, 4.76), (r_(4.76)+.01, 4.76)], "rpale", "tower band"); round5(c, [(r_(4.76)+.018, 4.76), (r_(4.96)+.018, 4.96)], "stile", "tile band"); round5(c, [(r_(4.96)+.01, 4.96), (r_(4.96)+.050, 4.97), (r_(4.96)+.050, 5.03), (r_(5.03), 5.03)], "rpale", "tower band")
    for a in (0, 90, 180, 270): z = 3.86; loop5(tuple(pc(c, a, r_(z+.3)+.004, z)), a+90, .085, .56)
    corbel_ring(c, 1.035, 5.06, .34, .25, 20, .115, a0=9); round5(c, [(1.05, 5.40), (1.31, 5.40), (1.33, 5.44), (1.33, 5.80), (1.10, 5.80), (1.10, 5.50)], "rblock", "tower crown"); sundial(c, 5.52, 1.11, k); rim5(c, [(1.08, 5.80), (1.36, 5.80), (1.36, 5.855), (1.08, 5.855)], "rpale", "coping"); merlon_circle(c, 1.225, 5.85, 12, a0=15, w=.40, h=.46, t=.19)
    for i in range(6): a = i*60 + 45; loop5(tuple(pc(c, a, 1.337, 5.47)), a+90, .06, .25, frame_=.030)
    nm = "Sun mirror " + "ABCD"[k]; group(nm); r = (.50, .57, .64)[L-1]; az = AIM[k]; mover(nm.lower(), [nm], "rock", (*c, 5.52), (0, 0, 1), tilt=(.30, .24, .28, .26)[k]*(1 if k % 2 else -1), beat=(11.0, 13.0, 12.0, 14.0)[k]); sunmirror((*c, 5.52), az, (34, 26, 26, 26)[k], r, L)
    group("Banners"); a = (225, 262, 45, 188)[k]; banner5(pc(c, a, 1.25, 4.68), (-Sn(a), C(a), 0), .62, 1.04, k)
    if k in (1, 3): a = (0, 338, 0, 112)[k]; banner5(pc(c, a, 1.25, 4.68), (-Sn(a), C(a), 0), .50, .90, k+4)
def sundial(c, z, r, k):
    """The tower's deck is a sundial: the mirror stands on its middle, twelve hour lines run to the parapet."""
    disc(at((*c, z)), r, "rpave", "tower deck", 24, 0, 1/1.9, (1.0,)); annulus((*c, z+.006), r*.90, r*.84, .012, None, "rdark", n=28, name="hour ring", bevel=0)
    for i in range(12): a = 30*i + 15; big = i % 3 == 0; p, q = pc(c, a, r*.42, z+.008), pc(c, a, r*(.84 if not big else .98), z+.008); bar(p, q, .050 if big else .028, .012, "rteal" if big else "rdark", "hour line")
def seams(L):
    """The old stones' cracks, healed with melted sand. The light climbs from the ground towards the well."""
    group("Healed stones")
    for k, (sx, sy) in enumerate(CORN):
        for j, (ax, u, z, l) in enumerate(((0, -.38, 3.0, 2.1), (1, .34, 2.9, 1.9), (0, .70, 1.75, 1.3), (1, -.72, 1.95, 1.4))):
            if j > L: continue
            d = 1.30; p = V((sx*(TC+d), sy*TC + u*sy, z)) if ax == 0 else V((sx*TC + u*sx, sy*(TC+d), z)); seam(p, (sx, 0, 0) if ax == 0 else (0, sy, 0), l, 10*k + j, (.027, .031, .035)[L-1], forks=1+L)
    for g in (-1, 1): seam((g*1.76, -4.50, 4.2), (0, -1, 0), (2.4, 2.8, 3.3)[L-1], 60+g, (.030, .034, .038)[L-1], wild=.30, forks=2+L)
    for y, z in ((-1.15, 3.0), (1.45, 2.8)): seam((-4.72, y, z), (-1, 0, 0), 2.0, 70+int(y*3), (.020, .023, .026)[L-1], wild=.32, forks=L)
    if L >= 2: seam((-.72, -4.56, 5.70), (0, -1, 0), 1.25, 80, .032, (-.90, 0, -.30), .25, 2); seam((.92, -4.56, 5.62), (0, -1, 0), 1.25, 81, .032, (.90, 0, -.26), .25, 2)

# ── curtain walls ──
def curtain(s, L):
    group("Old stones: walls"); [old_wall(*side(s, y0, y1, 4.14), F-.08, (1.0, .90), 1.0, sd) for y0, y1, sd in ((-2.40, -1.66, 30), (-.64, .94, 31), (1.98, 2.40, 32))]
    group("Curtain walls"); sd = dict(left=1, right=2, back=3)[s]; slab_wall(*side(s, -2.45, 2.45, 4.28), F, ZB, .76, "rblock", "curtain", bevel=0); slab_wall(*side(s, -2.56, 2.56, 4.50), ZB-.04, 4.76, .95, "rblock", "wall head", bevel=0); slab_wall(*side(s, -2.56, 2.56, 4.512), 4.44, 4.56, .04, "rdark", "dark course", bevel=0)
    a, b = side(s, -2.52, 2.52, 4.50); corbels5(a, b, 4.70, .25, .17, .27, .11, lip=.06); slab_wall(*side(s, -2.60, 2.60, 4.70), 5.01, 5.31, .24, "rblock", "parapet", bevel=0); slab_wall(*side(s, -2.60, 2.60, 4.73), 5.31, 5.365, .30, "rpale", "coping", bevel=0); slab_wall(*side(s, -2.60, 2.60, 4.48), 4.80, ZW, .96, "rpave", "wall walk", bevel=0)
    group("Battlements"); a, b = side(s, -2.42, 2.42, 4.59); merlons5(a, b, 5.36, .485, w=.35, h=.44, t=.18)
    a, b = side(s, -2.30, 2.30, 4.705); [loop5((p.x, p.y, 5.06), rz, .055, .20, frame_=.026) for p, rz in along(a, b, 5)]
    if s == "left":
        group("Carpets"); o = V((-1, 0, 0)); [carpet5((-4.765, y, 5.33), (0, -1, 0), (0, 0, -1), .72, 1.18, m) for y, m in ((2.02, "rug1"), (-1.90, "rug2"))]
    if s != "back": stall(s, L)
def stall(s, L):
    """A trader's booth: a lit hatch in the wall above the old stones, which serve as its counter; awning on two poles, wares on the counter and on the ground."""
    group("Market"); a, b = side(s, -.62, .92, 4.285); p, rz = along(a, b, 1)[0]; q = lambda x, y, z: ctx_p((p.x, p.y, F), rz, (x, y, z)); zc = 1.84; iwan(q(0, 0, zc), rz, 1.0, 1.02, 1.34, 1.18, .16, "rblock", "screen", .05, "stile", .04, name="booth", proud=True); lamp(q(0, -.55, zc+.6), "sun", 34, .2)
    awning5(q(0, -.24, 3.02), rz, 1.40, .42, .30, "tealsilk", "creamsilk", 7, True, .13, F-.02, "cedar"); lantern5(q(.42, -.42, 2.76), .9, 0, .14); lantern5(q(-.42, -.42, 2.76), .9, 0, .20)
    jar5(q(-.40, -.36, zc), .34, "rteal"); jar5(q(-.18, -.30, zc), .24); roll5(q(.02, -.33, zc+.07), q(.40, -.28, zc+.07), .062, "rug2"); roll5(q(.06, -.30, zc+.18), q(.42, -.26, zc+.18), .055, "rug1"); sack5(q(.52, -.36, zc), .7, 40)
    jar5(q(-.66, -.47, .0), .48); jar5(q(-.40, -.53, .0), .34, "rteal"); sack5(q(.62, -.49, 0), .90, 20); sack5(q(.40, -.53, 0), .75, 80); crate5(q(.02, -.53, 0), .25, math.degrees(0)+rz)
# ── the gate ──
def starseal(c, r, T, m="sunline", w=.030):
    """An eight-pointed star in a ring, the caravan's seal, drawn in light."""
    torus(None, r, w*.75, T, m, 36, 4, name="gate seal"); torus(None, r*.34, w*.6, T, m, 20, 4, name="gate seal"); P = [T @ V((r*.93*(1 if i % 2 == 0 else .62)*C(22.5*i), r*.93*(1 if i % 2 == 0 else .62)*Sn(22.5*i), 0)) for i in range(17)]; n = T.to_3x3() @ V((0, 0, 1)); [bar(a, b, w, .022, m, "gate seal", n) for a, b in zip(P, P[1:])]
def gate(L):
    group("Gate"); y = -3.52; iwan((0, y, F), 0, 1.90, 3.72, 2.90, 4.50, .50, "rblock", None, .10, "stile", 0, name="gate"); box(2.9, .12, 4.45, (0, -2.52, F), "rdark", 0, "passage end"); [box(.55, .62, 4.46, (g*1.22, y+.34, F), "rsand", 0, "gate jamb") for g in (-1, 1)]; box(2.9, .60, .72, (0, y+.36, F+3.76), "rsand", 0, "gate vault")
    lamp((0, -2.90, 2.2), "sun", 85, .4); lamp((0, -4.05, 3.2), "sun", 34, .3)
    for i in range(7): x = -.81 + .27*i; z1 = F + 3.72 - .9*abs(x/.95)**2.2; bar((x, y+.30, F+2.05), (x, y+.30, z1), .042, None, "rsteel", "portcullis", (1, 0, 0)); spike5((x, y+.30, F+2.06), (0, 0, -1), .22, .040, "rsteel")
    [bar((-.92, y+.30, F+z), (.92, y+.30, F+z), .040, None, "rsteel", "portcullis bar") for z in (2.28, 2.70, 3.12)]
    drape5((-.95, y+.06), (.95, y+.06), F+.03, F+2.95, .42, "purpsilk", "creamsilk", .30, 5); [lantern5((g*1.02, -4.02, 4.86), 1.15, 0, .42) for g in (-1, 1)]
    group("Carpets"); carpet5((0, -3.46, .458), (1, 0, 0), (0, -1, 0), 1.02, 1.34, "rug1", .006)
    group("Healed stones"); starseal((.05, -4.555, 5.40), .40, at((.05, -4.555, 5.40), rx=87))
    # the portal over the old lintel: a tall framed arch with a lit screen between two slim turrets
    group("Portal"); z0, z1, yf = 5.90, 7.96, -4.36; box(3.42, .84, z1-z0, (0, yf+.89, z0), "rblock", 0, "portal"); [box(.62, .50, z1-z0, (g*1.40, yf+.255, z0), "rblock", 0, "portal") for g in (-1, 1)]; box(3.42, .50, .18, (0, yf+.255, z1-.18), "rblock", 0, "portal"); T = iwan((0, yf, z0+.06), 0, 2.02, 1.62, 3.20, 1.98, .46, "rblock", "screen", .10, "stile", .09, hs=.42, name="portal arch"); box(3.36, .20, .09, (0, yf+.02, z0-.01), "rpale", 0, "portal sill"); lamp((0, yf-.35, z0+.9), "sun", 26, .3)
    box(1.74, .16, .30, (0, yf+.02, z0+.06), "rpale", 0, "balcony wall"); [box(.05, .05, .26, (-.76 + .19*i, yf-.055, z0+.08), "stile" if i % 2 else "rpurp", 0, "balcony tile") for i in range(9)]
    corbels5((-1.62, yf), (1.62, yf), z1-.02, .24, .15, .25, .10); box(3.46, .24, .28, (0, yf-.03, z1+.28), "rblock", 0, "parapet"); box(3.52, .30, .055, (0, yf-.03, z1+.56), "rpale", 0, "coping"); merlons5((-1.62, yf-.03), (1.62, yf-.03), z1+.61, .47, w=.35, h=.44, t=.18); box(3.42, .24, .34, (0, yf+1.20, z1-.02), "rblock", 0, "parapet"); merlons5((1.62, yf+1.20), (-1.62, yf+1.20), z1+.31, .47, w=.35, h=.40, t=.18); box(3.4, 1.2, .06, (0, yf+.60, z1-.02), "rpave", 0, "portal roof")
    for g in (-1, 1):
        c = (g*2.02, yf+.42); octo(c, [(.42, z0-.02), (.42, z0+.18), (.36, z0+.28)], "rpave", "turret foot"); round5(c, [(.375, z0+.26), (.335, 8.62)], "rblock", "turret", 16); [round5(c, [(.372, z), (.386, z), (.386, z+.09), (.372, z+.09)], "rdark", "dark course", 16) for z in (6.52, 6.92)]; round5(c, [(.352, 8.14), (.366, 8.14), (.366, 8.34), (.352, 8.34)], "stile", "tile band", 16)
        corbel_ring(c, .325, 8.50, .24, .17, 12, .075); round5(c, [(.33, 8.74), (.52, 8.74), (.52, 9.02), (.45, 9.02), (.45, 8.80), (.02, 8.80)], "rpale", "turret balcony", 16); [pole((c[0]+.37*C(a), c[1]+.37*Sn(a), 8.80), (c[0]+.37*C(a), c[1]+.37*Sn(a), 9.36), .035, None, 6, "rpale", "turret post") for a in range(22, 382, 60)]; round5(c, [(.30, 9.34), (.47, 9.36), (.49, 9.42), (.36, 9.47)], "rpale", "turret ring", 16); dome5(c, 9.45, .355, 1.05, 8, fin=.52, rib=.014); crystal(.34, .085, (*c, 8.86), "sung", 6, name="sun-stone")
        group("Banners"); banner5((c[0], c[1]-.42, 7.92), (1, 0, 0), .54, 1.52, 9+g); group("Portal")

# ── inside: lower keep, well, masts, sails ──
def lowerkeep(L):
    group("Lower keep"); z = ZK; frus(4.26, 4.26, 4.06, 4.06, z-F, (*C0, F), "rblock", 0, "lower keep"); h = 2.04; S_ = [((C0[0]+a[0]*h, C0[1]+a[1]*h), (C0[0]+b[0]*h, C0[1]+b[1]*h)) for a, b in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1)))]
    for a, b in S_: corbels5(a, b, z-.24, .20, .12, .30, .10, lip=.05); d = (V((*b, 0)) - V((*a, 0))).normalized(); o = V((d.y, -d.x, 0)); A, B = V((*a, 0)) + o*.14, V((*b, 0)) + o*.14; slab_wall(tuple(A.to_2d()), tuple(B.to_2d()), z, z+.20, .20, "rpale", "parapet", bevel=0)
    box(4.0, 4.0, .05, (*C0, z-.02), "rpave", 0, "keep roof")
    group("Sun well"); round5(C0, [(1.74, z), (1.74, z+.10), (1.62, z+.12), (1.62, z+.32), (1.68, z+.34), (1.68, z+.40), (1.44, z+.40), (1.42, z+.10)], "rpale", "well rim", 32, smooth=0); rim5(C0, [(1.60, z+.13), (1.632, z+.13), (1.632, z+.315), (1.60, z+.315)], "stile", "tile band", 32); torus((*C0, z+.41), 1.56, .030, None, "rsilver", 40, 5, name="well hoop"); g = "Well sand"; group(g); mover(g.lower(), [g], "spin", (*C0, z), turn=26.0); v, uv = [], []; n = 32
    for j, (r, zz) in enumerate(((1.44, .28), (1.12, .30), (.76, .36), (.38, .47), (.05, .60))):
        for i in range(n+1): a = 360*i/n + (1.44-r)*62; v.append(pc(C0, a, r, z+zz)); uv.append((i/n*4, r/1.3*.8))
    uvobj("well sand", v, [(j*(n+1)+i, j*(n+1)+i+1, (j+1)*(n+1)+i+1, (j+1)*(n+1)+i) for j in range(4) for i in range(n)], uv, "sandm", None, 80); lamp((*C0, z+.95), "sun", (85, 105, 130)[L-1], .8)
    group("Masts"); M_ = [(C0[0]+x*1.98, C0[1]+y*1.98) for x, y in CORN]
    for i, (x, y) in enumerate(M_): pole((x, y, z-.1), (x, y, 6.22), .052, .040, 7, "cedar", "sail mast"); lathe([(.05, 0), (.075, .05), (.05, .11), (.02, .20), (0, .32)], 8, (x, y, 6.20), "rsilver", name="mast tip", smooth=30)
    group("Court silk"); t = 6.12; w = 5.06; i_ = 3.58; sag = .36; K_ = dict(bands=True)
    sail5((*M_[3], t), (*M_[0], t), (-i_, -2.40, w), (-i_, 2.40, w), sag, .42, 5, .085, 4, .20, ph=.4, **K_); sail5((*M_[1], t), (*M_[2], t), (i_, 2.40, w), (i_, -2.40, w), sag, .42, 5, .085, 4, .20, ph=1.7, **K_); sail5((*M_[2], t), (*M_[3], t), (-2.40, i_, w), (2.40, i_, w), .20, .42, 5, .080, 4, .16, ph=2.6, **K_); sail5((*M_[0], t), (*M_[1], t), (2.30, -3.02, 5.62), (-2.30, -3.02, 5.62), .22, .42, 5, .080, 3, .16, ph=3.9, **K_)

# ── the floating house ──
FLY = ["Upper house", "Hanging stones", "Upper silk", "Upper garden", "Balloons", "Balloon beams", "L2 Loggia", "L2 Upper house", "L3 Pavilion", "L3 Upper house"]
def merlon8(P, z, t, h, m="rblock", nb=(3, 2), cap=None, par=.26):
    for i, (a, b) in enumerate(edges(P)):
        slab_wall(tuple(a.to_2d()), tuple(b.to_2d()), z, z+par, t, m, "parapet", bevel=0); slab_wall(tuple(a.to_2d()), tuple(b.to_2d()), z+par, z+par+.045, t, "rpale", "coping", bevel=0); d = (b-a).normalized(); o = V((d.y, -d.x, 0)); L_ = (b-a).length; n = max(2, round(L_/.46)); [smerlon((p.x - o.x*t/2, p.y - o.y*t/2, z+par+.04), rz, .31, h, t*.85, "rpale", cap) for p, rz in along(tuple(a.to_2d()), tuple(b.to_2d()), n)]
def squaretower(p, w, z, h, L, face=(0, 1, 2, 3), nw=1, dome=None, nic=None, dark=True, par=.20, mer=.34, cap=None, lift=None):
    """Tapering tower of the upper house: coursed stone, niches with lit screens or loops, corbelled head, stepped merlons; dome = radius of a dome on it."""
    b = .035; w1 = w - 2*b*h; frus(w, w, w1, w1, h, (*p, z), "rblock", 0, "house tower"); H = lambda zz: w/2 - b*(zz-z)
    if dark: coursed(p, w/2, b, z, [z+.16, z+h-.42] if h > 1.2 else [z+.16], "rdark", .10)
    for (dx, dy), rz in (((0, -1), 0), ((1, 0), 90), ((0, 1), 180), ((-1, 0), -90)):
        t = V((-dy, dx, 0)); o = V((dx, dy, 0))
        if nic: nw_, nh, nz = nic; q = V((*p, z+nz)) + o*(H(z+nz+nh*.5)); iwan(tuple(q), rz, nw_, nh, nw_+.26, nh+.20, .15, "rblock", "screen", .055, "stile", .045, name="house niche", proud=True); lamp(tuple(q + o*.42 + V((0, 0, nh*.5))), "sun", 7, .15) if (dx, dy) in ((0, -1), (-1, 0)) else None
        else: [loop5(tuple(V((*p, z+h*.42)) + o*(H(z+h*.42+.25)+.004) + t*x), rz, .070, min(.50, h*.34)) for x in ([0] if nw == 1 else [-.26, .26])]
        A, B = V((*p, 0)) + o*H(z+h) - t*H(z+h), V((*p, 0)) + o*H(z+h) + t*H(z+h); corbels5(tuple(A.to_2d()), tuple(B.to_2d()), z+h-.20, .20, .11, .20, .080, lip=.045, inset=.05); q0 = H(z+h) + .125; A, B = V((*p, 0)) + o*q0 - t*q0, V((*p, 0)) + o*q0 + t*q0; slab_wall(tuple(A.to_2d()), tuple(B.to_2d()), z+h+.04, z+h+.04+par, .15, "rblock", "parapet", bevel=0); merlons5(tuple((A-o*.075).to_2d()), tuple((B-o*.075).to_2d()), z+h+.03+par, .40, inset=.02, w=.29, h=mer, t=.14, cap=cap)
    box(2*H(z+h)+.02, 2*H(z+h)+.02, .05, (*p, z+h+.02), "rpave", 0, "tower deck"); return z+h+.07
def drumdome(p, z, r, L, m="rsilver", hd=.30, fin=.7, tall=1.0, ribs=12, windows=8, lit=True):
    """Dome on a low drum with small lit windows and a tile band."""
    round5(p, [(r*1.03, z-.04), (r*1.03, z+hd*.28), (r*.96, z+hd*.30), (r*.96, z+hd), (.02, z+hd)], "rpale", "dome drum", 24, smooth=0); [loop5(tuple(pc(p, a, r*.965, z+hd*.36)), a+90, .050, hd*.46, frame_=.018) for a in range(0, 360, 360//windows)] if windows else None; return dome5(p, z+hd, r*.94, tall, ribs, m, fin=fin, rib=.022*max(.6, r))
def upper(L):
    zb = ZBS[L-1]; c = C0; w, ch = 3.96, 1.06; mover("upper house", FLY, "bob", (*c, zb), bob=BOB, beat=BEAT)
    group("Hanging stones"); rootstones(c, zb+.03, 1.84, (1.00, 1.18, 1.32)[L-1])
    group("Upper house"); P0 = chs(c, w-.16, ch, 0)
    for a, b in edges(P0): corbels5(tuple(a.to_2d()), tuple(b.to_2d()), zb-.16, .20, .12, .24, .10, lip=.05, inset=.08)
    lo = lambda q, z: chs(c, w+q, ch, z); loft([lo(-.30, zb-.10), lo(-.02, zb+.02), lo(.06, zb+.07), lo(.06, zb+.13), lo(-.04, zb+.14)], "rpale", name="house edge", smooth=0); loft([lo(-.04, zb+.13), lo(-.04, zb+.35)], "stile", name="tile band", smooth=0); loft([lo(-.04, zb+.34), lo(.08, zb+.36), lo(.08, zb+.43), lo(-.42, zb+.43)], "rpale", name="house edge", smooth=0); zf = zb+.42; poly(lo(-.40, zf), "rpave", "terrace floor"); merlon8(lo(.02, 0), zf-.01, .19, .33)
    M, N, O = Q(0, .50), Q(-1.13, -.02), Q(1.13, -.02); wm = 1.84
    if L == 1: zt = squaretower(M, wm, zf, 1.50, L, nic=(.80, 1.10, .12)); tip = drumdome(M, zt, .78, L, hd=.28, fin=.64)
    else:
        hA = (0, 1.56, 1.46)[L-1]; zt = squaretower(M, wm, zf, hA, L, nic=(.84, 1.14, .12)); group("L2 Loggia"); w2 = 1.42; h2 = (0, .98, .98)[L-1]; box(w2+.12, w2+.12, .09, (*M, zt-.02), "rpale", 0, "loggia floor"); q = w2/2
        for (dx, dy), rz in (((0, -1), 0), ((1, 0), 90), ((0, 1), 180), ((-1, 0), -90)):
            o = V((dx, dy, 0)); t = V((-dy, dx, 0)); [iwan(tuple(V((*M, zt+.06)) + o*q + t*x), rz, .46, h2-.20, w2/2, h2, .13, "rsand", None, .035, "rsand", 0, name="loggia arch") for x in (-w2/4, w2/4)]; [lathe([(.075, 0), (.075, .06), (.050, .09), (.045, h2-.40), (.075, h2-.33), (.075, h2-.28)], 8, tuple(V((*M, zt+.07)) + o*(q-.05) + t*x), "rpale", name="loggia column", smooth=0) for x in (-q+.05, 0)]
        box(.50, .50, h2, (*M, zt+.04), "rsand", 0, "loggia core"); crystal(.40, .11, (M[0]-.42, M[1]-.42, zt+.22), "sung", 6, name="sun-stone"); lamp((*M, zt+.55), "sun", 40, .3); z2 = zt+.06+h2
        for (dx, dy), rz in (((0, -1), 0), ((1, 0), 90), ((0, 1), 180), ((-1, 0), -90)): o = V((dx, dy, 0)); t = V((-dy, dx, 0)); A, B = V((*M, 0)) + o*q - t*q, V((*M, 0)) + o*q + t*q; corbels5(tuple(A.to_2d()), tuple(B.to_2d()), z2-.02, .17, .12, .18, .07, lip=.05, inset=.04)
        box(w2+.14, w2+.14, .18, (*M, z2-.01), "rsand", 0, "loggia head"); box(w2+.36, w2+.36, .05, (*M, z2+.19), "rpale", 0, "loggia cornice"); zt = z2+.24
        if L == 2: tip = drumdome(M, zt, .74, L, hd=.30, fin=.66, tall=1.02)
    group("Upper house" if L < 2 else "L2 Upper house"); hN, hO = ((.92, .66), (1.50, 1.10), (1.94, 1.46))[L-1]; zn = squaretower(N, 1.10, zf, hN, L, mer=.30, par=.16); zo = squaretower(O, 1.10, zf, hO, L, mer=.30, par=.16)
    if L >= 2: [drumdome(p, z, .40, L, "rteal", .16, .46, 1.05, 8, 0) for p, z in ((N, zn), (O, zo))]
    if L >= 3: floating_dome(M, zt)
    garden(L, zf, M); balloons(L, zb); 
    if L >= 2: group("L2 Ring of light"); mover("ring of light", ["L2 Ring of light"], "spin", (*c, zb-.90), turn=-44.0, bob=BOB, beat=BEAT); sunring(c, zb-.90, 2.36, L, (196, 318, 76) if L == 2 else (196, 256, 318, 16, 76, 136)); lamp((c[0]-1.1, c[1]-1.1, zb-1.2), "sun", 30, .6)
    group(("Rising sand", "L2 Rising sand", "L3 Rising sand")[L-1]); mover("rising sand", ["Rising sand", "L2 Rising sand", "L3 Rising sand"], "spin", (*c, 5.2), turn=13.0); dp = (1.00, 1.18, 1.32)[L-1]; vortex(c, ZK+.30, zb-.56*dp, 1.26, 1.16, 1.72, zb-1.0*dp, .90, 3); grains(c, ZK+.45, zb-.56*dp, 1.24, 1.80, (30, 44, 60)[L-1], L)
def floating_dome(M, zt):
    """Level 3: the dome has left its tower. It hangs over a blazing sun-stone, its own ring of light round it."""
    group("L3 Upper house"); round5(M, [(.80, zt-.03), (.80, zt+.07), (.70, zt+.09), (.70, zt+.16), (.34, zt+.18)], "rpale", "stone socket", 24, smooth=0); uvobj("burning heart", [pc(M, 360*i/20, r, zt+zz) for r, zz in ((.62, .165), (.02, .22)) for i in range(21)], [(i, i+1, 22+i, 21+i) for i in range(20)], [(i/20*3, r) for r in (0, .5) for i in range(21)], "sandm", None, 80)
    [spline and tube([spline([pc(M, a, .60, zt+.14), pc(M, a, .78, zt+.42), pc(M, a, .56, zt+.74)], i/7) for i in range(8)], [.040*(1-i/8.5) for i in range(8)], "rsilver", 6, "stone claw") for a in range(45, 405, 90)]
    g = "L3 Sun-stone"; group(g); mover(g.lower(), [g], "spin", (*M, zt), turn=16.0, bob=BOB, beat=BEAT); crystal(.72, .22, (*M, zt+.20), "sung", 6, name="sun-stone"); [crystal(.30, .070, tuple(pc(M, a, .44, zt+.42 + .10*(i % 2))), "sung", 5, name="sun shard") for i, a in enumerate((20, 140, 260))]; lamp((*M, zt+.58), "sun", 105, .4)
    g = "L3 Flying dome"; group(g); mover(g.lower(), [g], "bob", (*M, zt+1.0), bob=.10, beat=5.2); z = zt+1.02; round5(M, [(.30, z+.06), (.78, z), (.90, z+.03), (.92, z+.12), (.86, z+.16)], "rsilver", "dome rim", 28, smooth=0); round5(M, [(.875, z+.15), (.875, z+.30)], "stile", "tile band", 28); round5(M, [(.86, z+.29), (.93, z+.31), (.93, z+.36), (.84, z+.37)], "rsilver", "dome rim", 28, smooth=0); uvobj("burning heart", [pc(M, 360*i/24, r, z+zz) for r, zz in ((.77, .004), (.03, .12)) for i in range(25)], [(i, i+1, 26+i, 25+i) for i in range(24)], [(i/24*3, r) for r in (0, .5) for i in range(25)], "sandm", None, 80); dome5(M, z+.35, .86, .98, 14, fin=.74, rib=.024)
    for i in range(14): a = 360*i/14; q = [pc(M, a-7, .915, z+.075), pc(M, a+7, .915, z+.075), pc(M, a, 1.17 if i % 2 == 0 else 1.06, z+.03), pc(M, a, .93, z+.13)]; obj("dome ray", q, [(0, 1, 2), (0, 2, 3), (1, 3, 2)], "rsilver", 0)
def garden(L, zf, M):
    """The terrace of the upper house: a fan of teal silk for shade, carpets, cushions, water jars, green in glazed pots."""
    group("Upper silk"); e = V((M[0]-.95, M[1]-.95, 0)); t = V((1, -1, 0)).normalized(); top = zf + (1.46, 1.62, 1.70)[L-1]; A, B = e + t*.10 + V((-.03, -.03, top)), e - t*.10 + V((-.03, -.03, top)); D_, C_ = Q3(1.06, -1.52, zf+1.12), Q3(-1.06, -1.52, zf+1.12); sail5(tuple(A), tuple(B), tuple(C_), tuple(D_), .10, .0, 4, .035, 2, .20, "tealsilk", "creamsilk", .09, 22, 9, .6, name="terrace silk")
    [(pole(Q3(r, -1.52, zf), Q3(r, -1.52, zf+1.20), .030, .024, 6, "cedar", "awning pole"), lathe([(.03, 0), (.045, .03), (0, .13)], 6, tuple(Q3(r, -1.52, zf+1.19)), "rsilver", name="pole tip", smooth=0)) for r in (-1.06, 1.06)]
    group("Upper garden"); carpet5(tuple(Q3(-.50, -1.02, zf+.02)), (.707, .707, 0), (.707, -.707, 0), .62, 1.0, "rug1", .004); [cushion5(tuple(Q3(r, d, zf+.03)), .17, m) for r, d, m in ((-.52, -.78, "purpsilk"), (.50, -.76, "tealsilk"), (.10, -1.36, "purpsilk"), (-.34, -1.34, "tealsilk"))]; lathe([(.05, 0), (.05, .14), (.20, .16), (.20, .19), (0, .19)], 10, tuple(Q3(0, -1.04, zf)), "rsilver", name="tea table", smooth=0); jar5(tuple(Q3(.04, -1.03, zf+.19)), .15, "rteal"); lantern5(tuple(Q3(0, -1.18, zf+1.13)), .85, 9, .16)
    pot5(tuple(Q3(-1.60, -.94, zf)), 1.0, 3); pot5(tuple(Q3(1.62, -.92, zf)), 1.05, 4); jar5(tuple(Q3(1.32, -1.18, zf)), .40); jar5(tuple(Q3(1.50, -1.32, zf)), .28, "rteal"); palm5(tuple(Q3(-1.42, -1.34, zf+.18)), 1.30, (-.16, -.06), 11, .62, 10); lathe([(.15, 0), (.21, .12), (.24, .27), (.27, .30), (.27, .34), (.20, .34), (.18, .28)], 10, tuple(Q3(-1.42, -1.34, zf)), "rteal", name="glazed pot", smooth=0)
    group("Banners up") if False else None
def balloons(L, zb):
    """Three long envelopes. Each hangs outside one side of the upper house and holds a beam that carries that side."""
    zc = zb + (2.62, 2.86, 3.10)[L-1]; Ls, W, Hu, Hd = ((3.55, .92, .80, .72), (3.80, 1.0, .87, .78), (4.05, 1.08, .94, .84))[L-1]; rb = 3.50; zs = zb+.02
    sk, ck = Sn(34), C(34)
    for i, (ctr, ax, ed, span, off) in enumerate((((-rb, .06), (sk, ck), (0, 1), (-1.30, 1.24), (-1, 0)), ((rb, .06), (-sk, ck), (0, 1), (-1.30, 1.24), (1, 0)), ((.72, 3.42), (1, 0), (1, 0), (-1.30, 1.36), (0, 1)))):
        group("Balloon beams"); a3 = V((*RD(*ax), 0)); e3 = V((*RD(*ed), 0)); o3 = V((*RD(*off), 0)); base = V((*C0, 0)) + o3*(3.38 if i < 2 else 3.26) + (V((*RD(.62, 0), 0)) if i == 2 else V((0, 0, 0))); A, B = base + a3*span[0] + V((0, 0, zs)), base + a3*span[1] + V((0, 0, zs)); beam(A - a3*.16, B + a3*.16, .085, .11, "palmw", "yoke beam"); [tube([e - a3*.05, e + a3*.05], .078, "rope", 7, "cord lashing", smooth=0) for e in (A, B, A.lerp(B, .5))]
        for u in (-.52, .52): e = V((*C0, zs-.10)) + o3*1.60 + e3*u; f_ = V((base.x, base.y, zs-.10)) + a3*(u*1.65 if i < 2 else u*1.6); d_ = (f_-e).normalized(); beam(e, f_ + d_*.10, .10, .13, "cedar", "carrying beam"); d = (f_-e).normalized(); beam(e + d*.55 - V((0, 0, .34)), f_ - d*.35 - V((0, 0, .08)), .085, .085, "cedar", "beam strut"); box(.17, .10, .20, tuple(e + d*.42 - V((0, 0, .10))), "rsilver", 0, "beam shoe", rz=math.degrees(math.atan2(d.y, d.x))+90)
        group("Balloons"); skyboat((*Q(*ctr), zc + (0, 0, .18)[i]), a3, Ls*(1 if i < 2 else 1.06), W, Hu, Hd, .34, 6, 10, 3+i, (A, B), stern=.55)
    if L >= 2: lift((V((*C0, 0)) + V((*RD(-3.38, .06), 0)) + V((0, 0, zs))), L)
    if L >= 3: pavilion(V((*C0, 0)) + V((*RD(3.38 + sk*.62, -ck*.62), 0)) + V((0, 0, zs)))
def lift(o, L):
    """Cargo lift on the left beam: a plank deck on four ropes, crates and sacks, swaying a little."""
    z = -1.30; g = "L2 Cargo deck"; group(g); mover(g.lower(), [g], "rock", tuple(o), (*RD(.9, .43), 0), tilt=.045, beat=BEAT, bob=BOB); D_ = o + V((0, 0, z)); box(.86, .66, .06, tuple(D_), "fplank", 0, "cargo deck", rz=45); T = at(tuple(D_ + V((0, 0, .06))), rz=45); [bar(T @ V((x, y, 0)), T @ V((x*.10, y*.10, .80)), .016, None, "rope", "cargo rope") for x in (-.39, .39) for y in (-.29, .29)]; torus(None, .055, .014, T @ at((0, 0, .84), rx=90), "rsilver", 10, 4, name="cargo ring"); pole(T @ V((0, 0, .86)), o + V((0, 0, .02)), .016, None, 4, "rope", "cargo rope"); q = lambda x, y, z: tuple(T @ V((x, y, z)))
    crate5(q(-.20, .10, 0), .30, 50); crate5(q(-.17, .09, .27), .22, 70); sack5(q(.12, -.12, 0), .9, 10); sack5(q(.26, .08, 0), .8, 60); jar5(q(-.20, -.18, 0), .30)
def pavilion(o):
    """Tea pavilion under the right beam: a small round deck, six posts, a peaked roof of silk."""
    group("L3 Pavilion"); c = (o.x, o.y); z = o.z - 1.44; round5(c, [(.10, z-.30), (.34, z-.20), (.60, z-.07), (.68, z-.04), (.68, z+.05), (.02, z+.05)], "rpale", "pavilion deck", 18, smooth=0); round5(c, [(.69, z-.03), (.69, z+.04)], "stile", "tile band", 18); P = [pc(c, a, .58, 0) for a in range(0, 360, 60)]; [pole((p.x, p.y, z+.04), (p.x, p.y, z+.74), .022, None, 6, "cedar", "pavilion post") for p in P]; [torus((*c, z+zz), .58, .014, None, m, 24, 4, name="pavilion rail") for zz, m in ((.24, "cedar"), (.74, "rsilver"))]
    for i in range(6):
        a0, a1 = 60*i, 60*(i+1); f = lambda u, v, a0=a0, a1=a1: (lambda p, q: p.lerp(q, u) + V((0, 0, -.05*math.sin(math.pi*u)*v - .10*math.sin(math.pi*v)*(1-.3*math.sin(math.pi*u)))))(pc(c, a0, .05 + .73*v, z+1.20 - .53*v), pc(c, a1, .05 + .73*v, z+1.20 - .53*v)); silk5(f, 4, 6, "purpsilk" if i % 2 else "tealsilk", "pavilion silk", solid=.012); p, q = f(0, 1), f(1, 1); obj("awning edge", [p, q, q - V((0, 0, .06)), p.lerp(q, .5) - V((0, 0, .15)), p - V((0, 0, .06))], [(0, 1, 2, 3, 4)], "creamsilk", 0, solid=.010)
    finialS((*c, z+1.18), .28); [pole((p.x, p.y, z+.74), o + V((0, 0, .0)), .010, None, 3, "rope", "pavilion rope", cap=False) for p in P]; cushion5((c[0]-.24, c[1]-.10, z+.05), .15); cushion5((c[0]+.10, c[1]-.28, z+.05), .15, "tealsilk"); lantern5((*c, z+1.0), .75, 0, .12)

def A_ru5(L):
    group("Old stones: towers"); [old_tower(*CORN[k], (1.16, 1.05, .95), 11+k, k0=k) for k in range(4)]; [frus(2.36, 2.36, 2.08, 2.08, 3.0, (sx*TC, sy*TC, .30), "megadark", 0, "tower heart") for sx, sy in CORN]; footing(); threshold()
    [tower(k, L) for k in range(4)]; [curtain(s, L) for s in ("left", "right", "back")]; gate(L); lowerkeep(L); seams(L); upper(L)
    group("Court palms"); palm5((-2.62, -2.36, 3.9), 2.55, (-.02, .10), 5, .84);
    if L < 3: palm5((2.62, -2.42, 3.9), 2.6, (-.06, .10), 6, .84)                     # at level 3 the hanging pavilion takes this corner
    if L < 2: palm5((-2.40, 2.62, 3.9), 2.5, (.12, -.06), 8, .82)                      # and at level 2 the cargo lift that one
states.BUILD["A", "ru"] = A_ru5
