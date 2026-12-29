"""The Fiendstone Keep, 12 x 12 m: a castle. Four round towers and crenellated curtain walls of black stone, a gatehouse with its portcullis and an iron drawbridge, and in the middle the donjon, tall and turreted; on its roof, behind the battlements, stands the throne of the Crowned. The throne is empty while he is out; while he is dead a red fire burns on it (sign 0)."""
from kit_rest import *
W0, ZW, ZT = 4.45, 3.05, 4.55                                       # the curtain walls: their middle line, their walk; the walk of the corner towers
X1, Y0, Y1, ZD = 2.30, -.95, 3.65, 8.05                             # the donjon: half its width, front and back, its roof
def merlon(p, w, t, h, seed=0, rz=0, cap=True):
    """One tooth of the battlements, under a cap of rusted iron."""
    fit(w, t, h, p, seed, "dquoin", "merlon", rz, chips=1, worn=.05, wear=0, rough=.010, taper=.97)
    if cap: frus(w+.09, t+.09, w*.55, t*.40, .16, (p[0], p[1], p[2]+h-.01), "rust", 0, "merlon cap", rz=rz)
def teeth(a, b, z, seed=0, w=.52, gap=.40, h=.62, t=.34, sill=.26, ends=True):
    """Battlements from a to b: a low wall, and teeth upon it with wide gaps."""
    A, B = V((*a, z)), V((*b, z)); d = B-A; L = d.length; d /= L; rz = math.degrees(math.atan2(d.y, d.x)); m = (A+B)/2; RAW["box"](L, t, sill, tuple(m), "dstone", 0, "battlement sill", rz=rz); n = max(2, round((L+gap)/(w+gap))); s = (L-w)/(n-1)
    [merlon(tuple(A + d*(w/2 + s*i) + V((0, 0, sill-.02))), w, t, h, seed*50+i, rz) for i in range(n)]
def corbels(a, b, z, out, n, h=.42, w=.20):
    """Stone brackets that carry a battlement out over the wall's foot."""
    A, B = V((*a, z)), V((*b, z)); d = (B-A).normalized(); o = V((d.y, -d.x, 0)); rz = math.degrees(math.atan2(d.y, d.x))
    for i in range(n): p = A.lerp(B, (i+.5)/n); T = at(tuple(p), rz=rz); obj("corbel", [T @ V((x*w/2, y, zz)) for x in (-1, 1) for y, zz in ((.05, 0), (.05, h), (-out, h), (-out, h*.62))], [(0, 1, 2, 3), (7, 6, 5, 4), (0, 3, 7, 4), (3, 2, 6, 7), (2, 1, 5, 6), (1, 0, 4, 5)], "dquoin", 0)
def drum(c, r0, r1, z0, z1, n=12, seed=0, m="dstone", name="tower wall"):
    """A round tower: smooth courses, and stones here and there standing proud."""
    lathe([(r0*1.10, z0), (r0*1.08, z0+.55), (r0, z0+.72), (r1, z1)], n, (*c, 0), m, name=name, smooth=0); R = random.Random(seed*13+1)
    for i in range(12): z = z0+.9 + (z1-z0-1.5)*(i+R.random())/12; a = R.uniform(0, 360); r = r0 + (r1-r0)*(z-z0)/(z1-z0); fit(R.uniform(.42, .66), .20, R.uniform(.26, .38), tuple(pc(c, a, r-.02, z)), seed*30+i, "dquoin", "proud stone", a+90, chips=1, worn=.05, wear=0, rough=.01)
def crown(c, r, z, n, seed=0, h=.60, t=.30, skip=(), sill=.24):
    """Battlements round a tower, carried on brackets."""
    lathe([(r-.34, -.50), (r, -.10), (r, .16), (r-.02, .16)], 16, (*c, z), "dquoin", name="tower collar", smooth=0); annulus(None, r, r-t, sill, at((*c, z+.14+sill/2)), "dstone", n=16, name="battlement sill", bevel=0); RAW["cyl"](r-.05, .16, (*c, z+.02), "dtrim", 16, name="tower deck"); hoop(c, r-.02, z-.06, .13, n=16)
    st = 360/n
    for i in range(n):
        if i not in skip: a = st*(i+.5); merlon(tuple(pc(c, a, r-t/2, z+.12+sill)), 2*math.pi*r/n*.56, t, h, seed*60+i, a+90)
def spire(c, r, z, h, seed=0, n=8):
    """A pointed roof of rusted plates, its lowest course in the player's colour, on short iron posts."""
    P = [(r, 0), (r*.80, h*.13), (r*.56, h*.36), (r*.30, h*.66), (.05, h)]; mm = ("pshing", "shingle", "shingle", "shingle")
    for j in range(4): (ra, za), (rb, zb) = P[j], P[j+1]; lathe([(ra+.05, za-.03), (rb, zb)], n, (*c, z), mm[j], name="spire roof", smooth=0, rz=360/n/2)
    [RAW["bar"](tuple(pc(c, 360*i/n + 360/n/2, r+.05, z-.02)), (c[0], c[1], z+h), .07, .07, "rust", "spire rib", (0, 0, 1)) for i in range(0, n)] if False else None
    [RAW["bar"](tuple(pc(c, 360*(i+.5)/n, P[j][0]+.06, z+P[j][1])), tuple(pc(c, 360*(i+.5)/n, P[j+1][0]+.03, z+P[j+1][1]+.02)), .075, .075, "rust", "spire rib", (0, 0, 1)) for i in range(n) for j in range(4)]
    spike5((*c, z+h-.12), (0, 0, 1), .85, .075); hoop(c, .08, z+h-.10, .10, n=8, t=.05)
def crownkeep(L):
    kit0.base(6, 6, 4.0, 61, 1.5, .66, .5); kit0.yard(6, 6, 61, h=.06, green=0, straw_=0, pebbles=16, amp=.08, sq=7, n=64, keep=lambda x, y: max(abs(x), abs(y)) > 5.3)
    # ── curtain walls between the towers, with a walk behind their teeth ──
    q, t = W0, .46; i_ = 3.35
    group("Curtain walls"); [mass(*r, 0, ZW, .05, 501+k, (), .7, stones=(s,), name="curtain wall") for k, (r, s) in enumerate((((-i_, -1.5, -q-t, -q+t), (0, -1, 3)), ((1.5, i_, -q-t, -q+t), (0, -1, 3)), ((-i_, i_, q-t, q+t), (0, 1, 6)), ((-q-t, -q+t, -i_, i_), (-1, 0, 7)), ((q-t, q+t, -i_, i_), (1, 0, 7))))]
    o = q+.34; W = (((-i_-.2, -o), (-1.7, -o), 4), ((1.7, -o), (i_+.2, -o), 4), ((o, -i_), (o, i_), 11), ((i_, o), (-i_, o), 11), ((-o, i_), (-o, -i_), 11))
    [RAW["box"](*s, .16, p, "dtrim", 0, "wall walk") for s, p in (((i_-1.2, .95), (-(i_+1.4)/2, -q, ZW-.02)), ((i_-1.2, .95), ((i_+1.4)/2, -q, ZW-.02)), ((2*i_, .95), (0, q, ZW-.02)), ((.95, 2*i_), (-q, 0, ZW-.02)), ((.95, 2*i_), (q, 0, ZW-.02)))]
    group("Wall teeth"); [(corbels(a, b, ZW-.42, .20, n), teeth(a, b, ZW, 60+k)) for k, (a, b, n) in enumerate(W)]
    # ── four round towers; the two behind wear pointed roofs ──
    for k, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
        c = (sx*q, sy*q); back = sy > 0; z = ZT + (.85 if back else 0); group(f"Tower {k+1}"); drum(c, 1.14, 1.0, 0, z, 14, 70+k); crown(c, 1.30, z, 9, 80+k, .54)
        for a in ((-90, 180 if sx < 0 else 0) if not back else (90, 180 if sx < 0 else 0)): p = pc(c, a, 1.035, z*.60); slit5(tuple(p), a+90, .15, .72)
        if back: group(f"Spire {k+1}"); RAW["cyl"](.74, .95, (*c, z+.1), "dstone", 10, name="spire drum"); spire(c, 1.02, z+1.02, 1.95, k)
    # ── the gatehouse: two square towers, the gate and its portcullis between them, a fighting deck above ──
    yg = -5.12; group("Gatehouse"); [mass(g*1.42-.62, g*1.42+.62, yg, -3.55, 0, 4.55, .035, 511+g, (0, 1, 2, 3), .62, stones=((0, -1, 2),), name="gatehouse wall") for g in (-1, 1)]; mass(-.95, .95, yg+.42, -3.6, 2.62, 4.30, 0, 513, (), .6, name="gatehouse wall")
    RAW["box"](4.35, 1.95, .24, (0, -4.34, 4.52), "dquoin", .02, "gatehouse collar"); group("Gate teeth"); corbels((-2.1, yg+.12), (2.1, yg+.12), 4.12, .24, 9, .44); teeth((-2.17, yg-.05), (2.17, yg-.05), 4.74, 65, .54, .40, .64, .32); teeth((2.05, yg+.2), (2.05, -3.45), 4.74, 66, .5, .4, .6, .28); teeth((-2.05, -3.45), (-2.05, yg+.2), 4.74, 67, .5, .4, .6, .28)
    group("Gate"); arch((0, yg+.40, 0), 0, 1.62, 2.45, .34, "dquoin", 405, 7); box(1.7, .10, 2.35, (0, yg+.85, .05), "fdark", 0, "dark hall"); [(bar((x, yg+.50, .42), (x, yg+.50, 2.36), .10, None, "firon", "portcullis", (1, 0, 0)), spike5((x, yg+.50, .44), (0, 0, -1), .26, .07)) for x in (-.60, -.30, 0, .30, .60)]; [bar((-.80, yg+.47, z), (.80, yg+.47, z), .085, None, "rust", "portcullis bar") for z in (.80, 1.30, 1.80)]; lamp((0, yg-.5, 1.2), "blood", 30, .4)
    group("Drawbridge"); [RAW["box"](.33, 1.02, .12, (-.68+.34*i, yg-.30, .06), "fplank", .01, "bridge plate") for i in range(5)]; [RAW["box"](1.78, .14, .07, (0, yg-.30+y, .17), "rust", 0, "bridge band") for y in (-.40, .34)]; [links((g*.80, yg-.72, .22), (g*.80, yg-.02, 2.75), .17, .034) for g in (-1, 1)]
    group("Gate skull"); fiend_skull((0, yg+.10, 3.12), 0, 1.30)
    group("Lit slits"); [slit5((g*1.42, yg+.035*3-.01, 2.95), 0, .15, .66) for g in (-1, 1)]
    # ── the donjon: buttressed, a turret on every corner, its battlements wide over the walls ──
    group("Donjon"); mass(-X1, X1, Y0, Y1, 0, ZD, .028, 520, (0, 1, 2, 3), .80, stones=((0, -1, 7), (-1, 0, 6), (1, 0, 6), (0, 1, 4)), name="donjon wall"); [mass(*r, 0, 5.4, .05, 523+k, (), .5, name="buttress") for k, r in enumerate(((-X1-.42, -X1+.2, .75, 1.55), (X1-.2, X1+.42, .75, 1.55), (-.40-.95, -.40-.25, Y0-.40, Y0+.2), (.40+.25, .40+.95, Y0-.40, Y0+.2)))]
    [RAW["box"](2*X1-.02, Y1-Y0-.02, .22, (0, (Y0+Y1)/2, z), "dquoin", .02, "string course") for z in (2.9, 5.55)]; RAW["box"](2*X1+.42, Y1-Y0+.42, .26, (0, (Y0+Y1)/2, ZD-.08), "dtrim", .02, "donjon roof")
    r, s, u, v = X1+.10, 1.42, Y0-.10, Y1+.10; ym = (Y0+Y1)/2; group("Donjon teeth"); [corbels(a, b, ZD-.55, .26, 7, .50, .24) for a, b in (((-1.9, Y0+.22), (1.9, Y0+.22)), ((X1-.22, Y0+.4), (X1-.22, Y1-.4)), ((1.9, Y1-.22), (-1.9, Y1-.22)), ((-X1+.22, Y1-.4), (-X1+.22, Y0+.4)))]
    [teeth(a, b, ZD+.14, 90+k, .50, .40, .56, .30, .22) for k, (a, b) in enumerate((((-1.62, u), (1.62, u)), ((r, u+.8), (r, v-.8)), ((1.62, v), (-1.62, v)), ((-r, v-.8), (-r, u+.8))))]
    for k, (sx, y) in enumerate(((-1, Y0), (1, Y0), (1, Y1), (-1, Y1))):
        c = (sx*(X1-.02), y); hi = 9.05 + (.65 if k > 1 else 0); group(f"Turret {k+1}"); lathe([(.05, 5.2), (.34, 5.75), (.62, 6.25), (.66, 6.4), (.62, hi)], 10, (*c, 0), "dstone", name="turret wall", smooth=0); hoop(c, .62, 6.36, .14, n=10); crown(c, .80, hi, 6, 95+k, .42, .22, sill=.18); slit5(tuple(pc(c, -90 if k < 2 else (0 if sx > 0 else 180), .635, 7.35)), 0 if k < 2 else 90*sx, .13, .62)
        if k > 1: spire(c, .78, hi+.98, 1.42, k, 8); RAW["cyl"](.46, .95, (*c, hi+.1), "dstone", 8, name="spire drum")
    group("Lit slits"); [slit5((x, Y0+.028*z-.02, z), 0, .17, .84) for x, z in ((-1.5, 6.3), (1.5, 6.3), (-1.62, 3.9), (1.62, 3.9))]; [slit5((g*(X1-.028*z+.02), y, z), 90*g, .17, .84) for g in (-1, 1) for y, z in ((.2, 6.3), (2.5, 6.3), (2.6, 4.1))]
    # ── the great window over the donjon's front, and the blood that runs from the throne ──
    group("Great window"); arch((0, Y0+.20, 5.95), 0, .95, 1.45, .24, "dquoin", 440, 7); box(.95, .10, 1.42, (0, Y0+.20, 5.95), "slit", 0, "great window glow"); [bar((x, Y0+.10, 5.95), (x, Y0+.10, 7.30), .06, None, "firon", "window bar", (1, 0, 0)) for x in (-.24, 0, .24)]; lamp((0, Y0-.8, 6.6), "blood", 26, .4)
    group("Blood falls"); ribbon([(0, Y0+.06, 5.86), (0, Y0-.10, 5.60), (0, Y0-.10, 3.3)], (1, 0, 0), (.50, .62), seg=9, seed=21); group("Blood basin"); fit(1.30, .70, 3.28, (0, Y0-.12, 0), 430, "dquoin", "basin stone", 0, chips=1, worn=.06, wear=0, taper=.96); RAW["box"](.94, .42, .03, (0, Y0-.16, 3.28), "bloodm", 0, "basin blood")
    # ── the throne, on the roof ──
    M_ = ctx["T"]; zt = ZD+.10; ty = 1.85; k = .82; ctx["T"] = M_ @ Matrix.Translation((0, ty, zt)) @ Matrix.Scale(k, 4); zt = ty = 0
    group("Throne"); fit(3.10, 2.50, .62, (0, ty-.10, zt-.02), 431, "dquoin", "throne step", 0, chips=2, worn=.06, wear=0, taper=.96); fit(1.90, 1.36, .84, (0, ty+.05, zt+.50), 432, "dquoin", "throne seat", 0, chips=1, worn=.05, wear=0, taper=.97); [fit(.42, 1.30, 1.42, (g*.98, ty+.0, zt+.50), 433+g, "dquoin", "throne arm", 0, chips=1, worn=.05, wear=0, taper=.94) for g in (-1, 1)]; fit(2.26, .50, 2.95, (0, ty+.84, zt+.46), 436, "dquoin", "throne back", 0, chips=2, worn=.05, wear=0, taper=.86, rx=-3); zt = .22
    [RAW["box"](2.20-.10*i, .62, .16, (0, ty+.86+.03*i, z), "rust", .01, "throne band") for i, z in enumerate((zt+1.46, zt+2.60))]; [spike5((x, ty+.98, zt+3.10), (x*.32, .05, 1), l, .15) for x, l in ((-.78, .62), (-.40, .86), (0, 1.16), (.40, .86), (.78, .62))]; [RAW["lathe"]([(.22, 0), (.26, .10), (.14, .22), (0, .24)], 7, (g*.98, ty-.42, zt+1.64), "firon", name="throne knob", smooth=0) for g in (-1, 1)]
    for g in (-1, 1): P = [V((g*.95, ty+.95, zt+2.1)), V((g*1.62, ty+.95, zt+2.3)), V((g*2.02, ty+.85, zt+3.0)), V((g*1.75, ty+.70, zt+3.9))]; W = curve(P, 12); r = [.23*(1-i/12)**.8+.012 for i in range(13)]; grain(RAW["tube"](W, r, "hornm", 8, "throne horn", smooth=30), (0, 0, 1)); [RAW["tube"]([W[i], W[i+1]], [r[i]*1.14, r[i+1]*1.16], "firon", 8, "horn band", smooth=0) for i in (1, 4)]
    skull((0, ty+.52, zt+2.0), 0, 2.0)
    with sign(0):                                                      # he is dead: his throne burns
        lumps0("throne coals", [(-.42, ty-.20, zt+1.20, .22), (.02, ty-.26, zt+1.20, .24), (.44, ty-.16, zt+1.20, .21), (-.22, ty+.18, zt+1.24, .23), (.26, ty+.20, zt+1.24, .23), (.02, ty+.0, zt+1.42, .22)], "coalm", 7); [obj("throne flame", [V((x-w, y, z)), V((x+w, y, z)), V((x+w*.55, y+.03, z+h*.55)), V((x+w*.1, y, z+h)), V((x-w*.6, y-.03, z+h*.5)), V((x, y-.10, z+h*.2))], [(0, 1, 5), (1, 2, 5), (2, 3, 5), (3, 4, 5), (4, 0, 5)], "rune", 0, solid=.03) for x, y, z, w, h in ((-.36, ty-.10, zt+1.26, .20, .90), (.02, ty-.20, zt+1.30, .26, 1.35), (.40, ty-.06, zt+1.26, .19, .80), (-.10, ty+.22, zt+1.3, .22, 1.10))]
        [RAW["box"](.10, .06, 1.30, (x, ty+.53, zt+1.10), "slit", 0, "throne crack", rz=0) for x in (-.55, .55)]
    ctx["T"] = M_
    # ── swords before the gate, fires on the front towers, colours ──
    group("Great swords"); [sword((g*2.62, -5.42, -.15), 3.3, g*-12, 3, g*4) for g in (-1, 1)]
    group("Keep fires"); [cresset((g*q, -q, ZT+.18), 1.35, 34, 12+g, 5) for g in (-1, 1)]
    group("Shields"); [shield((g*x, -q-t+.05*1.7-.04, 1.75), 0, .36, 4, 20*x) for g in (-1, 1) for x in (3.06,)]; [shield((g*(q+t-.05*1.6+.04), y, 1.6), 90*g, .40, 4, 20*y) for g in (-1, 1) for y in (-2.7, 0, 2.7)]
    group("Banners"); [wcloth((g*1.42, yg-.02, 2.80), (1, 0, 0), (0, 0, -1), .74, 1.75, 451+g) for g in (-1, 1)]; [wcloth((g*(q+t+.02), y, 2.62), (0, -g, 0), (0, 0, -1), 1.05, 1.75, 455+int(y)) for g in (-1, 1) for y in (-1.38, 1.38)]; [wcloth((g*(X1+.03), .10, 5.35), (0, -g, 0), (0, 0, -1), .01, .01, 1) for g in ()]; [wcloth((g*1.45, Y0+.02, 5.40), (1, 0, 0), (0, 0, -1), .72, 1.35, 460+g) for g in (-1, 1)]
