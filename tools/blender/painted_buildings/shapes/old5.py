"""The ruin before anyone came, and the Age 0 shelter that survivors build into it.
The ruin is the building every culture later repairs: the same towers, posts, walls and gate, stone for stone, with what has fallen still lying where it fell."""
from kit_ol import *
import ruins, states
from ruin_f import gate_stones, pillars, G1
COUR = (1.16, 1.05, .95, .92, .88, .84); BM = F+5.60                          # courses of the corner towers; top of the gate beam
# corner: how many courses once stood highest here, and which stones are gone. The first three courses are the ones the cultures keep.
LEFT = {0: (3, ((1, 1), (2, 0), (2, 1))), 1: (4, ((3, 0), (3, 1))), 2: (6, ((4, 0), (5, 0), (5, 1))), 3: (4, ((2, 1), (3, 0), (3, 1)))}
HEART = {0: 1.30, 1: 3.30, 2: 4.24, 3: 2.36}
def paved(st): group("Old stones: floor"); paving(st, 3)
def merlon0(p, w=.96, d=.74, h=.96, seed=0, rz=0, rx=0, ry=0, broken=0, chips=0): return fit(w, d, h*(1-broken), p, seed, "mega", "old merlon", rz, chips=chips if not broken else 4, worn=.055 if not broken else .16, wear=.030, rough=.014 if not broken else .05, taper=.95, rx=rx, ry=ry)
def cracks():
    """The same cracks the Runai later fill with sand: here they are open and dark."""
    group("Cracks")
    for k, (sx, sy) in enumerate(CORN):
        for j, (ax, u, z, l) in enumerate(((0, -.38, 3.0, 2.1), (1, .34, 2.9, 1.9), (0, .70, 1.75, 1.3), (1, -.72, 1.95, 1.4))): d = 1.30; p = V((sx*(TC+d), sy*TC + u*sy, z)) if ax == 0 else V((sx*TC + u*sx, sy*(TC+d), z)); crack(p, (sx, 0, 0) if ax == 0 else (0, sy, 0), l, 10*k + j, .034, forks=2)
    for g in (-1, 1): crack((g*1.76, -4.50, 4.2), (0, -1, 0), 2.9, 60+g, .036, wild=.30, forks=3)
    for y, z in ((-1.15, 3.0), (1.45, 2.8)): crack((-4.72, y, z), (-1, 0, 0), 2.0, 70+int(y*3), .028, wild=.32)
    crack((-.72, -4.56, 5.70), (0, -1, 0), 1.25, 80, .040, (-.90, 0, -.30), .25, 2); crack((.92, -4.56, 5.62), (0, -1, 0), 1.25, 81, .040, (.90, 0, -.26), .25, 2)
def stones(st):
    """What still stands."""
    paved(st); gate_stones(); pillars(st); group("Old stones: towers")
    for k, (n, miss) in LEFT.items(): sx, sy = CORN[k]; old_tower(sx, sy, COUR[:n], 11+k, miss, k0=k); h = HEART[k]; frus(2.36, 2.36, 2.36-.10*h, 2.36-.10*h, h-.30, (sx*TC, sy*TC, .30), "megadark", 0, "tower heart")
    group("Old stones: walls"); gone = {"left": {31: (), 30: (), 32: ()}, "right": {30: (), 31: ((1, 0),), 32: ()}, "back": {30: ((1, 0),), 31: (), 32: ()}}; more = {("back", 31): .85, ("left", 32): .85, ("right", 30): .85}
    for s in ("left", "right", "back"):
        for y0, y1, sd in ((-2.40, -1.66, 30), (-.64, .94, 31), (1.98, 2.40, 32)): old_wall(*side(s, y0, y1, 4.14), F-.08, (1.0, .90) + ((more[s, sd],) if (s, sd) in more else ()), 1.0, sd, gone[s][sd])
    group("Old stones: battlements"); merlon0((-X, -1.22, ZB-.03), seed=301, rz=89); merlon0((-X, 1.40, ZB-.03), seed=302, rz=92, ry=-4, chips=1); merlon0((-X, .10, ZB-.03), .90, .72, .96, 303, 90, broken=.62); merlon0((-1.22, 4.05, ZB-.03), seed=304, rz=2); merlon0((.10, 4.05, ZB-.03), .92, .72, .94, 311, -1, broken=.70); merlon0((1.36, 4.05, ZB-.03), .92, .70, .92, 305, -2, chips=1)
    if st == "site": merlon0((TC+.62, TC+.52, 6.02), .96, .80, .98, 306, 92); merlon0((TC+.72, -TC+.70, 4.30), .90, .74, .92, 313, 90)      # Age 0 takes these two down to make room for its lookouts
    merlon0((TC-.72, TC+.70, 5.18), .92, .74, .94, 307, 1); merlon0((1.98, -3.74, BM-.03), 1.02, .84, 1.0, 308, 1); merlon0((.42, -3.72, BM-.03), 1.0, .82, 1.0, 312, 2, broken=.70); merlon0((-1.30, -3.70, BM-.03), 1.0, .84, 1.0, 309, -2); [tenon((X, y, F+3.03)) for y in (-1.15, 1.45)]
    merlon0((-TC-.76, -TC+.72, 3.37), .92, .74, .94, 314, 90, broken=.55)
def stair(st):
    """Giant steps up to the wall walk, the top ones gone."""
    group("Old stones: stair")
    for i in range(5):
        h = .50*(i+1) - (.0 if i < 4 else .34); fit(.60, 1.02, h, (-.18 + .615*i, 2.98 + .012*(i % 2), F-.02), 330+i, "mega", "stair stone", (0, .8, -.6, .5, 7)[i], chips=1 + (i > 2)*2, worn=.06, wear=.030, taper=.985, rx=0 if i < 4 else 3)
def fallen(st):
    """Age 0 has cleared the middle of the court; what was too heavy to move still lies where it fell."""
    group("Fallen stones"); wild_ = st == "site"
    fit(1.26, 1.14, .92, (-2.32, -2.66, .26), 75, name="fallen tower stone", rz=33, rx=9, ry=-7, chips=3, worn=.07); mono(1.10, 3.35, .80, (X-.10, .55, .62), seed=44, rx=40, chips=3, name="slipped beam"); mono(1.02, 1.02, 2.6, (2.02, -2.50, .84), rz=-28, rx=-87, seed=34, taper=.9, chips=3, name="fallen post")
    rubble((-3.0, -2.2, .38), 9, .50, 4); rubble((3.2, -3.9, 3.38), 4, .35, 13, (.07, .16)); rubble((2.9, 1.9, .38), 9, .4, 6, (.10, .30))
    if not wild_: return
    fit(1.12, 1.02, .86, (-2.62, -1.22, .30), 76, name="fallen tower stone", rz=-24, rx=-8, ry=8, chips=3, worn=.07); mono(2.5, 1.75, .46, (-2.10, 1.98, .44), rz=-31, rx=9, ry=6, seed=45, chips=4, name="fallen roof slab"); mono(1.5, 1.15, .42, (-1.62, .98, .56), rz=22, rx=-13, ry=-9, seed=46, chips=4, name="roof slab piece"); merlon0((2.30, 1.55, .66), seed=310, rz=40, rx=74)
    rubble((1.5, -1.6, .38), 8, .8, 5, (.08, .22)); rubble((-2.8, 2.6, .38), 6, .4, 7); rubble((-3.4, -3.9, 1.38), 5, .35, 3, (.08, .20)); rubble((3.1, 3.1, 4.30), 6, .3, 14, (.07, .20))
def details():
    """Marks of the builders: lifting bosses, clamp sockets across the joints."""
    group("Old stones: marks")
    for k, (sx, sy) in enumerate(CORN):
        for j, (ax, u, z) in enumerate(((0, .42, .78), (1, -.36, .74), (0, -.60, 1.86), (1, .55, 1.80), (0, .30, 2.86), (1, -.10, 2.84))): p = (sx*(TC+1.25), sy*TC + u, z) if ax == 0 else (sx*TC + u, sy*(TC+1.25), z); boss(p, (sx, 0, 0) if ax == 0 else (0, sy, 0), seed=k*10+j)
    for g in (-1, 1): boss((g*1.80 - .22, -4.44, 1.02), (0, -1, 0), .24, .18, .09, 90+g); boss((g*1.80 + .24, -4.44, 1.05), (0, -1, 0), .22, .17, .09, 92+g)
    for y in (-1.15, 1.45): boss((-4.64, y, .98), (-1, 0, 0), .22, .17, .08, 95)
    [dovetail(p, rz) for p, rz in (((-3.05, -3.10, 1.40), 40), ((TC+.05, -TC-.30, 3.40), 90), ((TC-.72, -TC+.25, 3.40), 0), ((TC-.55, TC-.05, 4.32), 90), ((TC-.10, TC-.62, 4.32), 0), ((-TC-.1, TC+.40, 4.32), 90))]
def growth(st):
    group("Earth"); soil((-3.15, -3.05, 1.37), .62, .09, 1); soil((-1.35, -2.40, .37), .85, .08, 2, sx=1.3, rz=20); soil((2.95, -.45, .37), .70, .10, 3, sx=.8, rz=70); soil((2.75, 2.35, .37), .75, .14, 4); soil((-3.10, .35, .37), .62, .12, 5, sx=.7, rz=80); soil((-2.75, 2.95, .37), .60, .12, 6); soil((3.08, 3.02, 4.29), .56, .09, 7); soil((3.25, -3.45, 3.37), .72, .08, 8); soil((-2.98, 3.02, 2.42), .70, .16, 9); soil((.95, -2.55, .37), .55, .05, 10, sx=1.4, rz=10); soil((-4.55, -2.9, 2.42), .32, .06, 11, sx=1.6, rz=90, stones=3)
    group("Ivy"); ivy_fall((-2.62, -4.50, 5.93), (-.62, -4.50, 5.93), (0, -1, 0), 1.55, 1); ivy_fall((-2.66, -3.05, 5.90), (-2.66, -4.42, 5.90), (-1, 0, 0), 1.05, 2); ivy((-1.95, -4.44, .45), (0, -1, 0), 3.7, .95, 3, 4); ivy((-4.72, -1.00, .15), (-1, 0, 0), 3.6, 1.1, 4, 5); ivy((2.28, 3.45, .60), (-1, 0, 0), 4.6, 1.3, 5, 5); ivy((3.10, 2.28, 1.6), (0, -1, 0), 3.4, 1.0, 6, 4)
def tree_of(st):
    """The tree on the left tower. Its roots have pushed a stone out and run down the outer face to the ground."""
    group("Old tree"); U, W, S_ = (0, 0, 1), (-1, 0, 0), (0, -1, 0)
    for i, (P, r) in enumerate((
        ([((-3.2, 3.05, 3.7), U), ((-3.80, 3.18, 3.55), U), ((-4.55, 3.30, 3.45), (-.25, 0, 1)), ((-4.90, 3.34, 3.12), (-1, 0, .30)), ((-4.90, 3.52, 2.2), W), ((-4.92, 3.34, 1.2), W), ((-4.94, 3.66, .10), W)], .150),
        ([((-3.2, 2.95, 3.6), U), ((-3.85, 2.70, 3.5), U), ((-4.55, 2.62, 3.45), (-.25, 0, 1)), ((-4.90, 2.62, 3.08), (-1, 0, .30)), ((-4.90, 2.84, 2.0), W), ((-4.92, 2.58, .9), W), ((-4.93, 2.72, .10), W)], .125),
        ([((-3.10, 2.80, 3.1), (0, -.4, 1)), ((-3.05, 2.42, 2.60), (0, -.7, 1)), ((-3.12, 2.30, 2.1), (0, -1, .1)), ((-3.28, 2.28, 1.2), S_), ((-3.0, 2.22, .45), (0, -1, .3)), ((-2.6, 1.75, .42), U)], .140),
        ([((-2.95, 3.0, 3.1), (.4, 0, 1)), ((-2.52, 3.1, 2.60), (.7, 0, 1)), ((-2.30, 3.15, 2.0), (1, 0, .1)), ((-2.28, 3.38, 1.1), (1, 0, 0)), ((-2.2, 3.2, .45), (1, 0, .4)), ((-1.6, 3.28, .42), U)], .125),
        ([((-3.2, 3.2, 3.65), U), ((-3.95, 3.66, 3.5), U), ((-4.6, 3.90, 3.45), (-.25, 0, 1)), ((-4.89, 3.98, 3.05), (-1, 0, .25)), ((-4.90, 4.26, 2.2), W), ((-4.92, 4.10, 1.3), W)], .105))): root(P, r, .03, 40+i)
    if st == "site": oldtree((-3.10, 3.00, 2.95), 3.3, (-.40, .10), 4, .33); return
    # in Age 0 it has been felled: a stump with a fresh cut, the axe still in it
    p = V((-3.10, 3.00, 2.70)); t = p + V((-.02, 0, 1.12)); limb([p, p + V((.10, -.05, .45)), t - V((0, 0, .25)), t], .41, .32, "treeb", 10, 6, "tree stump", 4, .06); logend(t, (.10, -.12, 1), .325); d = V((.45, -.55, .78)).normalized(); a = t + V((.02, -.02, .03)); log(a - d*.02, a + d*.62, .020, .017, 5, "apole", "axe handle"); T = frame(a + d*.05, d, V((.55, .45, 0)).cross(d) if False else side_of(d)); hull([T @ V(q) for q in ((-.03, -.03, -.05), (.05, -.03, -.05), (-.03, .03, -.05), (.05, .03, -.05), (-.07, -.004, .14), (.09, -.004, .14), (-.07, .004, .14), (.09, .004, .14))], "fsteel", "axe head", bevel=0, wear=0)
def slits():
    """Firing slits, only in the upper courses that no culture keeps."""
    group("Old stones: slits")
    for p, n, h in (((TC-1.12, TC-.05, 3.52), (-1, 0, 0), .58), ((TC+.62, TC-1.08, 4.46), (0, -1, 0), .54), ((TC-.10, TC-1.14, 3.54), (0, -1, 0), .56)):
        a, b = face(p, n), face((p[0], p[1], p[2]+h), n)
        if a and b: d = V(n); s = side_of(d); A, B = a[0] + d*.008, b[0] + d*.008; obj("old slit", [A - s*.055, A + s*.055, B + s*.055, B + V((0, 0, .06)), B - s*.055], [(0, 1, 2, 3, 4)], "crack", 0)
def grown(st):
    group("Grass"); grass(330, 5, .30, .75, h=(.14, .34)); grass(120, 6, 1.2, 4.6, h=(.12, .28)); [tuft((x + R0.uniform(-.15, .15), y, .02), 9, .26, .10, int(x*31 + y*7), "gdry" if R0.random() < .6 else "ggrn") for x, y in ()]
R0 = random.Random(3)
def ruin5(st):
    MOVE.clear(); FX.clear()
    if not wild(st): group("Old stones: floor"); paving(st, 3); gate_stones(); pillars(st); return
    stones(st); stair(st); fallen(st); group("Ring stone"); ringstone(C0, .36, cup="water" if st == "site" else "coal"); details(); cracks(); slits(); tree_of(st)
    if st == "site": growth(st); grown(st)
    else: trodden(); group("Grass"); grass(90, 5, .30, .75, h=(.12, .28), keep=lambda x, y, z: abs(x) > 3.4 or abs(y) > 3.6); grass(60, 6, 1.2, 4.6, h=(.12, .26))
    footing(); threshold(); overgrow(.56 if st == "site" else .44, 2)
ruins.RUIN["A"] = ruin5

# ═══ Age 0: the shelter ═══
def trodden():
    """Mud carried in through the gate, straw thrown on it."""
    group("Yard"); soil((-.05, -3.35, .37), .85, .035, 21, sx=1.15, rz=90, stones=0, green=0); soil((.15, -2.05, .37), .95, .04, 22, sx=1.2, rz=70, stones=2, green=0); soil((-1.45, -1.75, .37), .80, .04, 23, stones=2, green=0); soil((1.9, -.85, .37), .75, .04, 24, stones=2, green=0); R = random.Random(8); v, f = [], []
    for i in range(150): x, y = R.gauss(.0, .75), R.gauss(-1.75, .75); a = R.uniform(0, 3.14); d = V((math.cos(a), math.sin(a), 0))*R.uniform(.06, .15); s_ = V((-d.y, d.x, 0)).normalized()*.008; q = V((x, y, .445 + R.uniform(0, .015))); k = len(v); v += [q-d-s_, q-d+s_, q+d]; f.append((k, k+1, k+2))
    obj("strewn straw", v, f, "gdry", 0)
HX0, HX1, YE, YR, YB_ = -2.45, 2.05, -.28, 2.05, 3.56; ZE, ZR, ZBK = 2.72, 6.10, 4.56          # the hall: its two ends, front eave, ridge, back eave, and their heights
def hall():
    """The shelter itself: one big thatched roof thrown over the court. Its back rests on the old beam, its front on tree trunks that stand on the ring stone, open towards the hearth."""
    group("Hall frame"); lean = lambda x: x*.02
    for i, x in enumerate((-2.25, -1.02, 1.00, 1.92)): y = -.16 + (.05 if i % 2 else 0); z0 = .58 if abs(x) < 1.4 else .38; t = V((x + .03, y + .02, ZE - .02)); log((x, y, z0 - .05), t, .105, .088, 8); [log(t - V((0, 0, .22)), t + V((g*.16, .02, .12)), .050, .036, 5, name="fork") for g in (-1, 1)]; lash(t - V((0, 0, .12)), (0, 0, 1), .094, .12)
    log((HX0-.32, YE+.10, ZE+.06), (HX1+.26, YE+.12, ZE+.03), .082, .070, 7, name="eave log"); log((HX0-.30, YR, ZR-.10), (HX1+.18, YR, ZR-.22), .090, .080, 7, name="ridge log"); log((HX0-.25, YB_-.06, ZBK-.02), (HX1+.10, YB_-.06, ZBK-.05), .080, .070, 7, name="eave log")
    for i in range(7):
        x = HX0 + .02 + (HX1-HX0-.04)*i/6; d = (V((x, YR, ZR-.08)) - V((x, YE, ZE+.06))).normalized(); log(V((x, YE, ZE+.02)) - d*(.30 + .07*(i % 3)), V((x + .03, YR, ZR-.06)) + d*.10, .052, .042, 6, name="rafter")
    for x, g in ((HX0-.02, 1), (HX1+.02, -1)): log((x, YR, .40 if g > 0 else 2.3), (x, YR, ZR-.10), .095, .080, 7); log((x, YE+.12, 3.02), (x, YB_-.1, 3.86 if g < 0 else 3.6), .060, .055, 6, name="tie log") if g < 0 else log((x, YE+.12, 3.02), (x, 2.25, 3.02), .060, .055, 6, name="tie log")
    group("Hall gable"); R = random.Random(12); y = YE+.16                   # the end towards the left wall: split planks up to the thatch, a hide over the gap
    while y < 3.05:
        w = R.uniform(.17, .25); ym = y + w/2; zt = ZE + (ZR-ZE)*(ym-YE)/(YR-YE) if ym < YR else ZR - (ZR-ZBK)*(ym-YR)/(YB_-YR); z0 = .40 if ym < 2.25 else 3.45; zt -= .10; T = Matrix.Translation((HX0 - .02 + R.uniform(-.012, .012), y, z0)) @ Matrix.Rotation(D(90), 4, "Z") @ Matrix.Rotation(D(R.uniform(-.8, .8)), 4, "Y"); dz = (ZR-ZE)/(YR-YE)*w/2*(1 if ym < YR else -.7); h = zt - z0; P = [(0, 0), (w-.014, 0), (w-.014, h + dz), (0, h - dz)]; grain(obj("plank", [(u, q, v_) for q in (-.018, .018) for u, v_ in P], [(0, 1, 2, 3), (7, 6, 5, 4)] + [(i, (i+1) % 4, 4+(i+1) % 4, 4+i) for i in range(4)], "aplank" if R.random() < .72 else "aplankd", 0, T=T), (0, 0, 1)); y += w
    for z, y0, y1 in ((3.35, YE+.35, 2.2), (4.55, .95, 3.05)): log((HX0-.07, y0, z), (HX0-.07, y1, z), .038, n=5, name="rail")
    group("Thatch"); W1 = (HX1-HX0+.44, math.hypot(YR-YE, ZR-ZE)); F1 = flat_roof((HX0-.24, YE-.06, ZE+.10), (HX1+.20, YE-.06, ZE+.06), (HX0-.20, YR, ZR+.03), (HX1+.17, YR, ZR-.09), .11, .07, 1); straw(F1, W1, 36, 9, .11, 1); W2 = (W1[0], math.hypot(YB_-YR, ZR-ZBK)); F2 = flat_roof((HX1+.20, YB_+.05, ZBK+.06), (HX0-.24, YB_+.05, ZBK+.09), (HX1+.17, YR, ZR-.09), (HX0-.20, YR, ZR+.03), .11, .05, 2); straw(F2, W2, 36, 5, .11, 2)
    rp = lambda u: F1(u, 1.0)[0] + V((0, 0, .06)); roll0([rp(-.03), rp(.33), rp(.67), rp(1.03)], .155, 3, "thatchm", .52, "ridge roll", 16)
    for u, sd in ((.0, 5), (1.0, 6)): roll0([F1(u, v)[0] + F1(u, v)[1]*.02 for v in (-.05, .35, .68, 1.0)], .085, sd, "thatchm", .60, "verge roll", 12); roll0([F2(1-u, v)[0] + F2(1-u, v)[1]*.02 for v in (-.05, .5, 1.0)], .085, sd+2, "thatchm", .60, "verge roll", 8)
    for i in range(8): u = .04 + .92*i/7; p = rp(u); [log(p + V((g*.03, -g*.34, -.36)), p + V((-g*.05, g*.26, .34 + .05*(i % 3))), .026, .020, 5, "apole", "crossed pole") for g in (-1, 1)]; lash(p + V((0, 0, .10)), (1, 0, 0), .030, .06, 6, 2)
    group("Roof ropes"); R = random.Random(4)                               # ropes with stones on them keep the straw down in the wind
    for i in range(6):
        u = .10 + .80*i/5 + R.uniform(-.015, .015); P = [F1(u + .006*math.sin(j*2.0+i), 1 - j/9*1.03) for j in range(10)]; tube([p + n*.135 for p, n in P], .013, "arope", 4, "roof rope", cap=False, smooth=0); e = P[-1][0] + P[-1][1]*.10 + V((0, -.05, -.05)); z = e.z - R.uniform(.22, .42); rope0(e, (e.x, e.y, z), r=.011); boulder(R.uniform(.085, .115), (e.x, e.y, z - .16), 700+i, "mega", .95); lathe([(.05, -.02), (.062, .0), (.05, .02)], 6, (e.x, e.y, z), "arope", name="rope loop", smooth=0)
    [tube([F1(u, v)[0] + F1(u, v)[1]*.128 for u in [q/14*.98 + .01 for q in range(15)]], .012, "arope", 4, "roof rope", cap=False, smooth=0) for v in (.16, .47, .78)]
    group("Roof patches"); patch0(F1, .74, .34, 1.35, 1.25, W1, 1, .135, "ahide", turn=8); patch0(F1, .235, .62, 1.20, 1.15, W1, 2, .135, "furm", turn=-14); patch0(F1, .48, .80, .95, .72, W1, 3, .135, "pcl0p", turn=-5)
def hearth():
    """The survivors light their fire in the cup of the old ring."""
    group("Hearth"); c = (*C0, .60); cookpot((C0[0], C0[1], .58), 1.35, .19, .56, 15); R = random.Random(2)
    for i in range(7): a = i*51 + R.uniform(-9, 9); q = pc(C0, a, .34, .66); log(q, V((C0[0] + .05*C(a), C0[1] + .05*Sn(a), .80)), .036, .030, 5, "aplankd", "fire log")
    fire((C0[0], C0[1], .62), .72, 5, 3, .20, 46); [box(.26, .09, .05, (-1.15 + .1*i, -.72 + .5*i, .60 + .0*i), "aplankd", 0, "ladle board", rz=20) for i in range(0)]
    log((-1.55, -.55, .53), (-.75, -.98, .53), .125, .120, 8, name="seat log"); logend((-.75, -.98, .53), (.8, -.43, 0), .12); log((1.62, -.35, .53), (1.05, -.92, .53), .12, .115, 8, name="seat log"); logend((1.05, -.92, .53), (-.57, -.57, 0), .115)
def gatehouse():
    group("Gate"); w = 1.13; gateleaf((-1.17, -3.62, .40), 6, w, 3.05, 1, 1); gateleaf((1.17, -3.62, .40), -58, w, 3.05, 2, -1); log((-1.55, -3.42, 3.62), (1.55, -3.42, 3.58), .095, .085, 7, name="gate beam log"); boards((-1.16, -3.52), (1.16, -3.52), 3.56, (.95, 1.12), (.16, .24), 5, rails=(.30, .75), tip=.2); [lash((x, -3.42, 3.60), (1, 0, 0), .092, .12) for x in (-1.05, 1.05)]
    group("Gate hoarding"); yb = -4.36; boards((-2.52, yb), (-1.84, yb), BM-.04, (.80, 1.05), seed=11, rails=(.3, .8)); boards((-.80, yb), (1.44, yb), BM-.04, (.92, 1.22), seed=12, rails=(.28, .78)); boards((2.52, yb), (2.52, -3.05), BM-.06, (.75, 1.0), seed=14, rails=(.3, .8)); boards((-2.50, -3.05), (-2.50, yb), BM-.06, (.75, 1.0), seed=13, rails=(.3, .8)); P = [(-.72, -4.14), (1.36, -4.14), (1.36, -3.02), (-.72, -3.02)]
    for i, (x, y) in enumerate(P): log((x, y, BM-.10), (x + .02, y, 7.32 if y < -3.5 else 7.86), .060, .050, 6)
    [log(a, b, .048, n=5, name="roof log") for a, b in (((-1.02, -4.14, 7.30), (1.66, -4.14, 7.27)), ((-1.02, -3.02, 7.84), (1.66, -3.02, 7.82)))]; F_ = flat_roof((-1.02, -4.44, 7.20), (1.62, -4.44, 7.16), (-1.00, -2.86, 7.98), (1.60, -2.86, 7.94), .06, .05, 6); straw(F_, (2.6, 1.8), 21, 4, .095, 6); [roll0([F_(u, v)[0] + F_(u, v)[1]*.02 for v in (-.07, .5, 1.02)], .070, 8+u, "thatchm", .6, "verge roll", 7) for u in (0, 1)]; roll0([F_(u, 1.0)[0] + V((0, 0, .03)) for u in (-.02, .5, 1.02)], .10, 12, "thatchm", .6, "ridge roll", 8)
    group("Banners"); mark((-1.62, -4.70, BM+.16), (1, 0, 0), .84, 1.95, 1); mark((1.52, -4.70, BM+.12), (1, 0, 0), .84, 1.80, 2)
    group("Barrier"); cheval((-.72, -4.52, .30), 6, 1.15, 1, .95)
def near_stump():
    """The broken corner: logs close the gap where the stones are gone, a deck behind them, a fire basket on it."""
    group("Near corner"); o = 4.72
    deck0((-3.38, -3.72), 2.05, 1.95, 2.50, 0, 3); [log((x, y, 1.36), (x, y, 2.46), .085, .080, 7) for x, y in ((-2.52, -4.55), (-3.5, -4.55), (-2.52, -3.2))]
    pales((-4.10, -o), (-2.38, -o), 1.36, 11, (2.00, 2.40), (.070, .092), 3, 1, rail=(.42, .80)); pales((-2.36, -o+.06), (-2.36, -3.15), 1.36, 9, (1.95, 2.30), (.070, .090), 3, 2, rail=(.42, .80)); pales((-o-.02, -2.42), (-o-.02, -o+.05), 2.40, 13, (1.00, 1.38), (.068, .090), 5, 3, rail=(.55,))
    pales((-o+.02, -o), (-4.12, -o), 2.40, 4, (1.05, 1.35), (.070, .090), 5, 4, rail=(.5,)); cresset((-3.30, -3.95, 2.56), 1.05, 26, 2, 5); spearrack((-2.95, -2.98, 2.55), 4, 4, .80, 1); ladder0((-2.10, -2.35, .40), (-2.55, -2.95, 3.0), .36, (.8, -.6, 0)); basket0((-4.15, -3.2, 2.55), .17, .24); basket0((-4.20, -3.62, 2.55), .14, .20, fill="mega")
def right_lookout():
    """Watch hut on the right tower."""
    group("Right lookout"); c = (TC-.02, -TC-.02); zd = 4.40; s_ = 1.08; [log((c[0]+x*.92, c[1]+y*.92, 3.36 if not (x > 0 and y > 0) else 4.28), (c[0]+x*.90, c[1]+y*.90, 6.36), .078, .064, 7) for x in (-1, 1) for y in (-1, 1)]; deck0(c, 2.3, 2.25, zd, 2, 5); q = [(c[0]+x*s_, c[1]+y*s_) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    [boards(q[i], q[(i+1) % 4], zd+.02, (.82, 1.06), seed=20+i, rails=(.25, .78)) for i in range(4)]; [log((*q[i], 6.22), (*q[(i+1) % 4], 6.22), .050, n=5, name="roof log") for i in range(4)]
    F_ = board_roof((c[0]-1.42, c[1]-1.16, 6.12), (c[0]+1.28, c[1]-1.16, 6.20), (c[0]-1.42, c[1]+1.50, 7.07), (c[0]+1.28, c[1]+1.50, 7.15), 4, over=(.02, .15)); [log((c[0]-1.5, c[1]+y, z), (c[0]+1.33, c[1]+y, z+.06), .052, n=5, name="roof log") for y, z in ((-1.02, 6.10), (1.0, 6.82))]; [log((c[0]+x*.90, c[1]+.90, 6.2), (c[0]+x*.90, c[1]+.90, 6.84), .064, n=6) for x in (-1, 1)]; Wr = (2.78, 2.96); patch0(F_, .34, .40, 1.45, 1.40, Wr, 5, .10, "ahide", turn=20); patch0(F_, .74, .66, 1.15, 1.10, Wr, 6, .10, "furm", turn=-30)
    for u, v in ((.10, .16), (.90, .22), (.55, .86), (.62, .12)): q = F_(u, v)[0]; boulder(.13, (q.x, q.y, q.z+.05), int(u*100), "mega", .8)
    [rope0(F_(-.02, v)[0] + F_(0, v)[1]*.10, F_(1.0, v)[0] + F_(1, v)[1]*.10, 0, .013) for v in (.20, .80)]
    group("Banners"); mark((TC-.10, -4.91, 3.55), (1, 0, 0), .80, 1.70, 3); group("Right lookout"); ladder0((1.92, -3.02, .42), (2.42, -3.12, 4.75), .36, (0, 1, 0))
def high_lookout():
    """The highest stump becomes the beacon: a deck crowned with stakes, a signal fire and the flag."""
    group("High lookout"); c = (TC, TC); zd = 6.10; [log((c[0]+x*.95, c[1]+y*.95, z), (c[0]+x*.95, c[1]+y*.95, zd), .085, .078, 7) for x, y, z in ((-1, -1, 4.28), (1, -1, 5.16), (-1, 1, 5.16), (-.1, -1, 4.28), (-1, -.1, 4.28))]; [log((c[0]-.95, c[1]-.95, 4.45), (c[0]-.10, c[1]-.95, 5.95), .045, n=5, name="brace"), log((c[0]-.95, c[1]-.95, 4.45), (c[0]-.95, c[1]-.10, 5.95), .045, n=5, name="brace")]
    deck0(c, 2.30, 2.26, zd, 0, 7); o = 1.115; q = [(c[0]+x*o, c[1]+y*o) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; [pales(q[i], q[(i+1) % 4], zd-.12, 13, (.98, 1.32), (.066, .088), 5, 30+i, rail=(.30, .72)) for i in range(4)]
    cresset((c[0]-.30, c[1]-.38, zd+.05), 1.25, 34, 5, 6); m = V((c[0]+.62, c[1]+.55, zd)); log(m, m + V((-.05, 0, 3.45)), .062, .040, 7, name="mast"); t = m + V((-.05, 0, 3.22)); s_ = V((C(-45), Sn(-45), 0)); log(t - s_*1.12, t + s_*.18, .030, .026, 5, name="yard pole"); lash(t, (0, 0, 1), .046, .11); spike5(m + V((-.05, 0, 3.42)), (0, 0, 1), .26, .040, "fsteel", 4, "mast point")
    group("Banners"); mark(tuple(t - s_*.56 - V((0, 0, .03))), tuple(s_), .98, 2.05, 5, bar_=False); [rope0(m + V((-.05, 0, 3.1)), p, .10, .012) for p in ((c[0]+1.08, c[1]+1.08, zd+.85), (c[0]+1.08, c[1]-1.08, zd+.85))]
def left_corner():
    group("Left corner"); pales((-4.74, 4.72), (-4.74, 2.42), 3.36, 13, (.92, 1.28), (.068, .090), 5, 41, rail=(.55,)); pales((-2.45, 4.72), (-4.70, 4.72), 4.28, 12, (.80, 1.10), (.066, .086), 5, 42, rail=(.55,)); firewood((-4.18, 3.28, 3.42), 82, (4, 3, 2, 1), .62, .062, 1); basket0((-3.98, 4.05, 4.32), .16, .22); sack5((-3.55, 4.10, 4.32), 1.1, 20); sack5((-3.20, 4.02, 4.32), 1.0, 70)
def walls0():
    """Every gap is closed with whatever was at hand: stakes behind the low courses, planks between the old battlements."""
    group("Palisade"); x = 4.32
    for s, segs in (("left", ((-2.40, -1.68, 2.16, 4, (1.75, 2.15)), (1.98, 2.36, 3.00, 2, (1.1, 1.4)))), ("right", ((-2.40, -1.68, 3.00, 4, (.95, 1.30)), (-.62, .92, 1.26, 9, (2.05, 2.45)), (1.98, 2.38, 2.16, 2, (1.5, 1.9)))), ("back", ((-2.38, -1.90, 1.26, 3, (2.3, 2.7)), (1.92, 2.38, 2.16, 3, (1.5, 1.9))))):
        for i, (y0, y1, z, n, h) in enumerate(segs): a, b = side(s, y0, y1, x); pales(a, b, z-.05, n, h, (.074, .094), 3, 50 + i*3 + len(s), rail=(.35, .78))
    group("Wall planks"); a, b = side("left", -.62, .92, 4.18); d = (V((*b, 0))-V((*a, 0))).normalized()
    for i in range(6): z = 2.26 + i*.20; R = random.Random(i+60); e = .10 + R.uniform(0, .10); (i != 3) and log((*(V((*a, 0)) - d*e).to_2d(), z), (*(V((*b, 0)) + d*e).to_2d(), z + R.uniform(-.03, .03)), .088, .082, 7, name="wall log")
    boards(*side("left", -.70, .90, 4.50), ZB-.05, (.72, 1.02), seed=31, rails=(.3, .8)); boards(*side("left", 1.92, 2.36, 4.50), ZB-.05, (.72, 1.0), seed=32, rails=(.3, .8)); boards(*side("back", -.72, .86, 4.48), ZB-.05, (.72, 1.0), seed=33, rails=(.3, .8))
    group("Banners"); mark((-4.72, .14, ZB-.08), (0, -1, 0), .86, 1.70, 4)
def canopy():
    """Patched cloth in the owner's colour over the yard."""
    group("Canopy"); A, B, C_, D_ = V((-3.42, -.52, 3.22)), V((-1.72, -.40, 2.86)), V((-1.62, -2.62, 2.66)), V((-3.40, -2.66, 3.30)); awn0(D_, C_, B, A, .30, "pcl0", 1); [log((p.x, p.y, .38), p + V((0, 0, .16)), .048, .040, 6, "apole", "canopy pole") for p in (C_, )]; lash(C_, (0, 0, 1), .042, .08); rope0(D_, (-3.40, -2.98, 3.42)); rope0(C_ + V((0, 0, .02)), (-1.15, -3.02, .42), 0, .012); rope0(A, (-3.66, -.70, 3.34)); rope0(B, (-1.60, -.18, 2.78))
def yard0():
    group("Yard"); frame0((2.72, -1.35, .38), -62, 1.0, 1.25, 12, 1); firewood((-3.05, -.55, .38), 88, (5, 4, 3, 2), .66, .062, 2); bale0((-2.95, .72, .38), 12); bale0((-2.95, 1.18, .38), 4); bale0((-2.98, .94, .74), -7); [basket0(p, r, h, fill=m) for p, r, h, m in (((-1.78, -.28, .38), .17, .25, "clayd"), ((-2.05, -.62, .38), .15, .22, "gdry"), ((2.28, -.32, .38), .18, .26, "clayd"))]; sack5((2.62, .02, .38), 1.15, 30); sack5((2.95, -.22, .38), 1.0, 80); lathe([(.24*.46, 0), (.42*.46, .22*.46), (.46*.46, .46*.46), (.34*.46, .70*.46), (.20*.46, .86*.46), (.24*.46, .46)], 9, (2.45, .38, .38), "clayjar", name="jar", smooth=45); spearrack((1.18, -2.72, .40), 176, 3, .62, 2)
def A0_5(L): hall(); hearth(); gatehouse(); near_stump(); right_lookout(); high_lookout(); left_corner(); walls0(); canopy(); yard0()
states.BUILD["A", "age0"] = A0_5
