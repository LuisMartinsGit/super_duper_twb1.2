"""The Farm, 4 x 4 m, in the middle of its own field: a cloth-sailed mill that grinds what the field gives and waters it. The field is part of the design: corn stands on the
terrace as it stands round it, and four sluices lead the mill's water out to the four sides.
Level 1: mill, basin and sluices. Level 2: a storey more, steel stays with wind jars on the sails, and the water screw. Level 3: the sun lens above the cap that ripens the corn."""
from goods import *
MX, MY, ZT = .52, .52, .40                                # the mill's middle; the terrace
HUB = (3.10, 3.74, 4.20); DW = V(-math.sqrt(.5), -math.sqrt(.5), 0); SD = V(math.sqrt(.5), -math.sqrt(.5), 0)       # hub height by level; the way the sails look; to their right
SLUICE = ((-.95, -1.955, 0), (-1.955, -.95, -90), (1.25, 1.955, 180), (1.955, 1.25, 90))
def terrace(L):
    foundation(1.99, 1.99, 1.75, 3, -.02)
    with group("Terrace"):
        s = [((-1.99, -1.99), (1.99, -1.99)), ((1.99, -1.99), (1.99, 1.99)), ((1.99, 1.99), (-1.99, 1.99)), ((-1.99, 1.99), (-1.99, -1.99))]
        for i, (a, b) in enumerate(s): u = (1.99-.95) if i in (0,) else (1.99+1.25 if i == 1 else (1.99-1.25 if i == 2 else 1.99+.95)); courses(a, b, -.02, ZT-.05, 1, 1.0, .30, "ashlar", 60+i, wild=.01, skip=((u-.24, u+.24, -1, 1),))
        box(3.62, 3.62, ZT-.10, (0, 0, -.02), "dstone", "terrace core")
        for i, (a, b) in enumerate(s):
            o, d, n, q, rz = along(a, b); u = (1.04, 3.24, .74, 2.94)[i]
            for u0, u1 in ((0, u-.24), (u+.24, q)): c = o + d*(u0+u1)/2 - n*.17; box(u1-u0, .36, .075, (c[0], c[1], ZT-.05), "wstone", "terrace slab", rz)
        pave(-1.66, -1.66, 1.66, 1.66, 4, 4, ZT-.09, .07, 6, "stone2")
    with group("Sluices"):
        for x, y, rz in SLUICE:
            T = at((x, y, 0), rz); box(.44, .52, .10, (0, .22, ZT-.20), "pool", "sluice water", T=T); box(.40, .06, ZT-.12, (0, -.01, -.02), "pool", "sluice fall", T=T); [box(.10, .44, .34, (g*.25, .20, ZT-.20), "dkiron", "sluice cheek", T=T) for g in (-1, 1)]
            [bar(ap(T, (g*.25, .30, ZT+.02)), ap(T, (g*.25, .30, ZT+.52)), .085, None, "red", "sluice post") for g in (-1, 1)]; bar(ap(T, (-.34, .30, ZT+.54)), ap(T, (.34, .30, ZT+.54)), .10, None, "dkiron", "sluice head"); box(.40, .05, .24, (0, .30, ZT+.10), "steel", "sluice gate", T=T); valve(tuple(ap(T, (0, .22, ZT+.60))), tuple(-T[:3, 1]*1), .12)
def basin(L):
    """In the front corner, where one looks first: the water that goes to the field."""
    with group("Basin"):
        x, y, w = -1.16, -1.16, 1.02
        for i, (a, b) in enumerate((((x-w/2, y-w/2), (x+w/2, y-w/2)), ((x+w/2, y-w/2), (x+w/2, y+w/2)), ((x+w/2, y+w/2), (x-w/2, y+w/2)), ((x-w/2, y+w/2), (x-w/2, y-w/2)))): courses(a, b, ZT-.04, ZT+.26, 1, .5, .15, "wstone", 70+i, wild=.0, ch=.035, name="basin block")
        box(w-.24, w-.24, .05, (x, y, ZT+.12), "pool", "basin water")
def plots(L):
    """The field climbs on to the terrace."""
    with group("Terrace corn"):
        for x, y, w, d, n in ((1.48, -1.42, .82, .92, (5, 6)), (-1.45, 1.42, .90, .84, (6, 5))):
            box(w, d, .13, (x, y, ZT-.03), "yard", "plot soil"); [bar((x+g*w/2, y-d/2-.04, ZT+.05), (x+g*w/2, y+d/2+.04, ZT+.05), .08, .17, "steel", "plot edge") for g in (-1, 1)]; [bar((x-w/2, y+g*d/2, ZT+.05), (x+w/2, y+g*d/2, ZT+.05), .08, .17, "steel", "plot edge") for g in (-1, 1)]; corn((x, y, ZT+.08), w-.10, d-.10, .86, n, int(x*7))
def mill(L):
    c = (MX, MY); n = 12; zt = HUB[L-1] + .10; z1 = 1.12
    with group("Mill foot"): round_blocks(c, 1.06, 1.02, ZT-.04, ZT+z1-.40, 2, n, .24, "ashlar", 15); ngon(c, .84, .84, ZT-.04, ZT+z1-.40, n, "dstone", 15, "mill core")
    zb = ZT+z1-.40
    with group("Mill wall"):
        ngon(c, .99, .86, zb, zt, n, "cream", 15, "mill wall"); round_band(c, .985, zb+.03, .17, n, 15)
        for z, k in ((zb+.62, 0),) + (((zb+1.36, 1),) if L > 1 else ()):
            for a in (-75, 165, 45, 105 if k else 285): r = .99 - .13*(z+.18-zb)/(zt-zb); q = pc(c, a, r-.005, z); lattice(tuple(q), a+90, .32, .40, "warm" if L < 3 else "aetherm", 1, .055, .08)
    with group("Mill posts"):
        for i in range(6): a = 15+60*i+30; post(tuple(pc(c, a, 1.215, ZT-.02)), 1.62, .130, 10)
    with group("Skirt roof"): cone_roof(c, 1.37, ZT+1.62, .90, ZT+2.0, 12, 0, own=(), pitch=.27)
    with group("Mill door"):
        a = -90; q = pc(c, a, 1.075, ZT-.02); T = at(tuple(q), a+90); box(.62, .10, 1.10, (0, .02, 0), "dark", "door dark", T=T); [box(.26, .07, .98, (g*.14, -.05, .02), "red", "door leaf", T=T) for g in (-1, 1)]; [box(.09, .20, 1.16, (g*.345, -.03, 0), "stone2", "door post", T=T) for g in (-1, 1)]; box(.84, .22, .14, (0, -.03, 1.10), "wstone", "door head", T=T); [box(.54, .04, .07, (0, -.095, z), "gold", "door strap", T=T) for z in (.18, .72)]
def cap_(L):
    c = (MX, MY); h = HUB[L-1]; z = h - .30
    with group("Mill cap"):
        lathe([(.98, 0), (.98, .09), (.90, .13)], 12, (*c, z-.05), "dkiron", "cap ring", 0); disc(at((*c, z+.08)), 1.02, .86, .09, "gold", 28, .08, name="cap gear"); ngon(c, .84, .80, z+.10, z+.52, 12, "cream", 15, "cap wall"); cone_roof(c, 1.18, z+.52, .13, z+1.36, 12, 0, own=(1, 4, 7, 10), pitch=.27)
    with group("Shaft hood"):
        f = V(MX, MY, 0) + DW*.70; T = at((f[0], f[1], 0), -45); box(.62, .62, .56, (0, 0, h-.28), "cream", "hood wall", T=T); lathe([(.24, 0), (.24, .09)], 10, m="gold", T=T @ at((0, -.29, h), rx=90), name="shaft collar", smooth=0); e = T @ V(0, 0, 0, 1)
        with place(T): slab([V(0, -.44, h+.52), V(-.44, -.44, h+.22), V(-.44, .40, h+.22), V(0, .40, h+.52)], "tile", "hood roof", .055); slab([V(.44, -.44, h+.22), V(0, -.44, h+.52), V(0, .40, h+.52), V(.44, .40, h+.22)], "tile", "hood roof", .055); bar((0, -.50, h+.54), (0, .36, h+.54), .13, .13, "tilep", "hood ridge"); bar((0, -.53, h+.54), (0, -.36, h+.54), .18, .19, "gold", "ridge cap"); [rack(*((V(-.44, -.46, h+.24), V(0, -.46, h+.54)) if g < 0 else (V(0, -.46, h+.54), V(.44, -.46, h+.24))), unit(V(g*.56, 0, -.83)), pitch=.19, h=.07, tooth=.06, t=.06) for g in (-1, 1)]
    return z+1.36
def sails(L):
    """Eight spars, four sails set on them as millers do: each made fast along its own spar, its corner tied to the next."""
    h = HUB[L-1]; o = V(MX, MY, h) + DW*1.52; ax = DW; R = 1.72; s, u = SD, V(0, 0, 1); P = lambda a, r, f=0.: o + (s*C(a) + u*S(a))*r + ax*f; tilt = 11.
    with group("Mill shaft"): tube([V(MX, MY, h) + DW*.5, o + ax*.10], .085, "dkiron", 8, "mill shaft", 0)
    with group("Sails"):
        with moving("spin", tuple(o), tuple(ax), (13., 11., 9.)[L-1]):
            T = frame(o, s, ax); lathe([(.21, -.12), (.21, .08), (.14, .16), (.05, .26), (0, .30)], 10, m="gold", T=T, name="sail hub", smooth=0)
            for i in range(8): a = tilt + 45*i; bar(P(a, .12), P(a, R), .075, .075, "red", "sail spar", ax); lathe([(.055, -.06), (.07, .0), (.055, .06)], 6, m="gold", T=frame(P(a, R), ax, unit(P(a, 1)-o)), name="spar tip", smooth=0)
            for i in range(8):                                                                               # the stays from tip to tip, and the clay jars on them that hum in the wind
                p, q = P(tilt+45*i, R-.03), P(tilt+45*(i+1), R-.03); bar(p, q, .034 if L == 1 else .050, None, "rope" if L == 1 else "bright", "sail stay", ax)
                if L > 1: m_ = (p+q)/2; lathe([(.02, -.09), (.062, -.03), (.055, .05), (.03, .09)], 7, m="clay" if L == 2 else "gold", T=frame(m_, ax, unit(q-p)), name="wind jar", smooth=40)
            for i in range(4):
                a = tilt + 90*i; A, B, D = P(a, .30, .05), P(a, R-.16, .05), P(a+43, R-.24, .04); n = 4; v, f = [], []
                for q in (1, -1):
                    for j in range(n+1):
                        for k in range(n+1-j): l, m_ = j/n, k/n; b = l*(1-l-m_)*2.2 + l*m_*1.6 + m_*(1-l-m_)*.25; v.append(A*(1-l-m_) + B*m_ + D*l + ax*(.16*b + .014*q))
                N = len(v)//2; I = lambda j, k, q: (0 if q > 0 else N) + sum(n+1-x for x in range(j)) + k
                for j in range(n):
                    for k in range(n-j):
                        t = (I(j, k, 1), I(j, k+1, 1), I(j+1, k, 1)); f += [t[::-1], tuple(x+N for x in t)]
                        if k < n-j-1: t = (I(j, k+1, 1), I(j+1, k+1, 1), I(j+1, k, 1)); f += [t[::-1], tuple(x+N for x in t)]
                rim = [(0, k) for k in range(n+1)] + [(j, n-j) for j in range(1, n+1)] + [(j, 0) for j in range(n-1, 0, -1)]; f += [(I(*p, 1), I(*q, 1), I(*q, -1), I(*p, -1)) for p, q in zip(rim, rim[1:] + rim[:1])]; X = [V(x) for x in v]; vol = sum(np.dot(X[g[0]], np.cross(X[g[h_]], X[g[h_+1]])) for g in f for h_ in range(1, len(g)-1)); f = f if vol > 0 else [g[::-1] for g in f]; obj(v, f, "psail" if i % 2 == 0 else "sail", "mill sail", 50)
def goods_(L):
    with group("Harvest"):
        z = ZT-.01; sheaf((-1.52, .46, z), .86, .185, 0, 8); sheaf((-1.18, .30, z), .80, .175, 40, -7)
        sack((-.62, .62, z), 1.0, 10); sack((-.72, 1.02, z), .92, 70); produce((.62, -1.44, z), .56, .40, .26, 0, 3, "steel", ("grain", "grain", "grain"), .10)
def flag(L):
    with group("Flag"): flagpole((-1.90, 1.90, ZT-.02), 3.0 + .35*L, -45, .46, 1.05)
def works(L):
    """Level 2: the gears that couple mill and water, and the screw that lifts it out of the basin."""
    with group("Water screw"):
        a, b = V(-.92, -1.48, ZT+.20), V(1.24, -1.48, ZT+1.62); d = unit(b-a); T = frame(a, (0, -1, 0), d); q = np.linalg.norm(b-a); None
        with moving("spin", tuple(a), tuple(d), 4.6):
            with place(T): lathe([(.15, .06), (.15, q-.06)], 10, m="aetherl", name="screw glass", smooth=40); auger((0, 0), .14, .215, .04, q-.05, .34, 10, .055, "bright", None, None, 1, .05); [lathe([(.20, z), (.20, z+.09)], 10, m="gold", name="screw collar", smooth=0) for z in (-.02, q-.10)]; gear(Tm((0, 0, -.06)), .26, 10, .08, "gold", 0, .4)
        for p in (a + d*(q*.30), a + d*(q*.80)): [bar((p[0], p[1]+g*.27, ZT-.02), (p[0], p[1]+g*.25, p[2]+.02), .11, None, "red", "screw post") for g in (-1, 1)]; bar((p[0], p[1]-.30, p[2]-.24), (p[0], p[1]+.30, p[2]-.24), .10, .10, "dkiron", "screw saddle")
    with group("Header tank"):
        x, y = 1.48, -1.48; cyl(.27, .50, (x, y, ZT+1.42), "aetherl", 10, "tank glass", smooth=0); [lathe([(.30, q), (.30, q+.07)], 10, (x, y, ZT+1.42), "gold", "tank hoop", 0) for q in (-.04, .22)]; cone_roof((x, y), .39, ZT+1.94, .05, ZT+2.18, 8, 0, own=(1, 3, 5, 7), pitch=.22); finial((x, y, ZT+2.15), .6); [bar((x+.19*C(a), y+.19*S(a), ZT-.02), (x+.19*C(a), y+.19*S(a), ZT+1.42), .085, None, "dkiron", "tank leg") for a in (45, 135, 225, 315)]
        run([(x, y+.22, ZT+1.56), (x, y+.62, ZT+1.56), (x, y+.62, ZT+.10)], .06, "steel", .16)
    with group("Mill gears"):
        h = HUB[L-1]; c = V(MX, MY, 0); p = V(MX, MY, h-.62) + V(-1, 0, 0)*.93
        for q, R, n, m, t in ((p, .40, 13, "gold", 11.), (p + V(0, -.42, -.36)*1.0, .20, 7, "steel", -11.*7/13)):
            with moving("spin", tuple(q), (-1, 0, 0), t): gear(at(tuple(q), -90, 90), R, n, .10, m, 5 if R > .3 else 0, .28)
def sun(L, z):
    """Level 3: a lens on the cap holds the sun over the field when the sky does not."""
    c = V(MX, MY, z+.50)
    with group("Sun lens"):
        lathe([(.30, 0), (.30, .08), (.16, .16), (.10, .30)], 10, (MX, MY, z-.16), "dkiron", "lens seat", 0); [tube(spline([V(MX, MY, z+.02), c + SD*g*.44 + V(0, 0, -.26), c + SD*g*.52], 6), .045, "gold", 6, "lens fork", 0) for g in (-1, 1)]; T = frame(c, SD, DW + V(0, 0, .35)); disc(T, .47, .37, .09, "gold", 22, .07, name="lens rim"); lathe([(0, -.10), (.24, -.07), (.37, 0), (.24, .07), (0, .10)], 14, m="aetherc", T=T, name="sun lens", smooth=40)
    with group("Sun rays"):
        for i in range(6): a = 30+60*i-0; e = lambda r: c + (T[:3, 0]*C(a) + T[:3, 1]*S(a))*r; bar(e(.50), e(.74), .07, .05, "gold", "sun ray", T[:3, 2]); 
    lamp(tuple(c + DW*.3), "aether", 2.0)
def farm(L):
    terrace(L); basin(L); plots(L); mill(L); z = cap_(L); sails(L); goods_(L); flag(L)
    if L < 3: 
        with group("Cap top"): finial((MX, MY, z-.03), 1.0) if L == 1 else aerial((MX, MY, z-.03), .5, 2)
    if L >= 2: works(L)
    if L >= 3: sun(L, z)
    lamp((MX-.55, MY-1.35, ZT+1.45), "warm", 1.0)
    with group("Door lantern"): lantern((MX-.62, MY-1.22, ZT+1.72), .40, .11, 0)
