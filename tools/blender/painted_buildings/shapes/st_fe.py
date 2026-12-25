"""Feraldis on ruin A: a black fortress that is one blood-driven forge. Blood turns the wheel, the wheel works the bellows, the bellows feed the fire, the fire boils the blood."""
from kits2 import *
from ruins import *
from states import mend
X, F, ZB = 4.12, .38, 4.20
HB = ZB-.82
def log(a, b, r=.40):
    """A tree trunk in place of a lost beam, strapped down with iron."""
    a, b = V(a), V(b); tube([a, a.lerp(b, .5), b], [r, r*1.04, r*.96], "dtim", 9, "trunk beam", smooth=0); [tube([a.lerp(b, t-.022), a.lerp(b, t+.022)], r*1.16, "iron", 9, "iron strap", smooth=0) for t in (.10, .50, .90)]
def stake(p, d, L, r=.20): p, d = V(p), V(d).normalized(); tube([p, p+d*L*.70, p+d*L], [r, r*.92, .012], "dtim", 6, "stake", smooth=0); tube([p+d*L*.24, p+d*L*.32], r*1.12, "iron", 6, "stake band", smooth=0)
def horn(c, a, P, w=(.50, .06), bands=(.12, .30, .48, .64, .78)):
    """One huge curved tusk of tarred timber, banded and tipped with iron."""
    Q = [spline([(r, 0, z) for r, z in P], i/22) for i in range(23)]; W = [pc(c, a, q.x, q.z) for q in Q]; R = [w[0] + (w[1]-w[0])*(i/22)**1.35 for i in range(23)]; up = (-Sn(a), C(a), 0)
    tube(W, R, "dtim", 8, "horn", smooth=0, up=up, flat=.86); [tube([W[round(t*22)], W[round(t*22)+1]], R[round(t*22)]*1.17, "iron", 8, "horn band", smooth=0, up=up) for t in bands]; tube(W[19:], [R[19]*1.12, R[20]*1.12, R[21]*1.1, .01], "iron", 8, "horn tip", smooth=0, up=up); return W
def crucible(c, z, R, h, spout=None):
    """The great blood vat: riveted iron, spiked rim, one spout."""
    lathe([(R*.34, 0), (R*.70, h*.10), (R*.94, h*.36), (R*1.02, h*.70), (R*1.04, h*.84), (R*1.17, h*.90), (R*1.17, h), (R*.98, h), (R*.94, h*.82), (R*.30, h*.80)], 20, (c[0], c[1], z), "iron", name="crucible", smooth=30); pool(c, z+h*.90, R*.955, "boiling blood")
    for q in (.30, .62): r = R*(.90 if q < .5 else 1.02); torus((c[0], c[1], z+h*q), r, .085, m="metal", n=28, k=5, name="riveted band")
    for i in range(16):
        a = i*22.5 + 11.25; tube([pc(c, a, R*.96, z+h*.32), pc(c, a, R*1.05, z+h*.88)], .055, "metal", 4, "stave", smooth=0)
        if spout is None or abs((a-spout+180) % 360 - 180) > 16: spike(pc(c, a, R*1.12, z+h*.97), (C(a)*.45, Sn(a)*.45, 1), .52, .085)
    [lathe([(.10+.05*(i % 2), 0), (.08, .07), (0, .10)], 10, tuple(pc(c, a, r*R, z+h*.905)), "blood", name="bubble") for i, (a, r) in enumerate(((20, .5), (140, .62), (250, .3), (305, .7), (80, .25), (200, .68)))]
def fall(P, w=.34, m="hot"):
    """Pouring blood: one thick strand and two thin ones that wind round it and part from it at the foot."""
    q = [spline(P, i/14) for i in range(15)]; tube(q, [w*(1 - .42*(i/14))*(1 + .10*math.sin(i*1.9)) for i in range(15)], m, 7, "pouring blood", smooth=60, flat=1.25)
    for s_, k in ((1, .30), (-1, .22)):
        off = [V((math.cos(i*.55*s_ + k*9)*w*(.72 + .55*(i/14)**2), math.sin(i*.55*s_ + k*9)*w*(.60 + .45*(i/14)**2), 0)) for i in range(15)]; tube([a + b for a, b in zip(q, off)], [w*k*(.55 + .45*math.sin(math.pi*min(1, i/14 + .12))) for i in range(15)], m, 4, "pouring blood", smooth=60)
def tongue(p, h, r, bend=(0, 0), n=6, m="fire"):
    """One tongue of flame: broad low belly, a neck, a tip that whips to one side."""
    pr = ((.55, 0), (.95, .10), (1.0, .24), (.80, .44), (.50, .64), (.24, .84), (.015, 1.0)); v = [(p[0] + bend[0]*h*t**1.7 + r*k*math.cos(2*math.pi*i/n + t*1.1), p[1] + bend[1]*h*t**1.7 + r*k*math.sin(2*math.pi*i/n + t*1.1), p[2] + h*t) for k, t in pr for i in range(n)]; N = len(pr)
    obj("flame", v, [tuple(reversed(range(n)))] + [(j*n+i, j*n+(i+1) % n, (j+1)*n+(i+1) % n, (j+1)*n+i) for j in range(N-1) for i in range(n)] + [tuple((N-1)*n+i for i in range(n))], m, 30)
def flames(p, s=1.0, seed=0, cup=True):
    """A clump of three flames, in an iron cup."""
    R = random.Random(seed); cup and lathe([(.07*s, -.16*s), (.17*s, 0), (.20*s, .10*s), (.12*s, .10*s)], 7, p, "iron", name="fire cup", smooth=0)
    for x, y, h, r in ((0, 0, 1.0, .15), (.13, .05, .60, .10), (-.11, .08, .70, .11)): tongue((p[0]+x*s, p[1]+y*s, p[2]-.02), h*s*R.uniform(.9, 1.15), r*s, (R.uniform(-.2, .2), R.uniform(-.2, .2)))
def blaze(c, R, z, a0, a1, n, h, seed=0):
    """A wall of fire along part of a rim: uneven tongues, highest in the middle, all leaning the same way."""
    G = random.Random(seed)
    for i in range(n): t = (i+.5)/n; a = a0 + (a1-a0)*t + G.uniform(-2, 2); q = pc(c, a, R + G.uniform(-.05, .07), z-.04); k = h*(.52 + .48*math.sin(math.pi*t))*(1 if i % 2 else .64)*G.uniform(.88, 1.12); tongue(tuple(q), k, .11 + .075*k, (.16 + G.uniform(-.10, .10), -.16 + G.uniform(-.10, .10)))
def breaking_wheel(p, h, r=.62, tilt=0, rz=0):
    beam3(p, (p[0], p[1], p[2]+h), .20); T = at((p[0], p[1], p[2]+h+.05), rz=rz, rx=tilt); annulus(None, r, r-.13, .12, T, "dtim", n=20, name="breaking wheel"); [beam3(T @ V((.10*C(a), .10*Sn(a), 0)), T @ V(((r-.06)*C(a), (r-.06)*Sn(a), 0)), .10) for a in range(0, 360, 60)]; tube([T @ V((0, 0, -.12)), T @ V((0, 0, .16))], .12, "iron", 8, "hub", smooth=0); [spike(T @ V((r*C(a), r*Sn(a), 0)), T.to_3x3() @ V((C(a), Sn(a), .5)), .26, .045) for a in range(30, 390, 60)]
def A_fe(L):
    K1, K2 = (.80, .70), (1.74, 1.62); ys = (-3.85, -1.15, 1.45, 4.05); W1 = (-2.46, .55, 4.62); R1 = 2.55
    group("Bound stones"); mend(-X, 4.05, F+1.55, F+3.02, .92, "drock", "iron"); mend(X, -3.85, F+2.1, F+3.02, .92, "drock", "iron"); [box(1.24, 1.24, .24, (x, y, z), "iron", .02, "iron strap", rz=(i*37 % 7)-3) for i, (x, y) in enumerate(((-X, -3.85), (-X, -1.15), (-X, 1.45), (X, -1.15), (X, 1.45), (X, 4.05), (-1.35, 4.05), (1.35, 4.05))) for z in ((F+1.75,) if i else (F+.95, F+2.35))]
    log((-X, 1.95, HB+.42), (-X, 4.35, HB+.42)); log((X, -3.55, HB+.42), (X, -1.55, HB+.42)); log((-4.35, 4.05, HB+.42), (-1.85, 4.05, HB+.42)); log((1.85, 4.05, HB+.42), (4.35, 4.05, HB+.42)); log((2.55, -3.85, HB+.42), (4.45, -3.85, HB+.42))
    group("Raised stones"); mono(1.12, 2.60, .82, (-X, -2.72, HB), seed=52, taper=.95, chips=3, name="beam"); mono(1.95, 1.12, .82, (-3.48, -3.85, HB-.03), seed=56, taper=.95, chips=3, name="beam")
    group("Black walls")
    for s in (-1, 1):
        for i in range(3): a, b = (s*4.06, ys[i]+.42), (s*4.06, ys[i+1]-.42); dark_wall(*((a, b) if s > 0 else (b, a)), F, HB+.10, .66, .03, 11*i+s)
        dark_wall((s*3.07-.62, -3.80), (s*3.07+.62, -3.80), F, HB+.10, .66, .03, 41+s)
    for i, (a, b) in enumerate(((-X, -1.35), (-1.35, 1.35), (1.35, X))): dark_wall((b-.42, 4.0), (a+.42, 4.0), F, HB+.10, .66, .03, 61+i)
    [slit((-4.42, y, 2.0), 90, .15, .75) for y in (-2.5, 2.75)]
    [(tube([(-4.62, y, 2.35), (-4.86, y, 2.45)], .05, "iron", 5, "sconce arm"), flames((-4.86, y, 2.60), .62, i), lamp((-4.98, y, 3.0), "fire", 34)) for i, y in enumerate((-1.15, 1.45))]
    group("War banners"); war_banner((3.02, -4.44, 4.02), .98, 2.35, 0, 1); war_banner((-4.70, .15, 3.62), 1.05, 2.10, -90, 3)
    group("Clan cloth"); [drape(((x, -3.02, 5.35), (x, -3.10, 5.98), (x, -4.32, 5.98), (x, -4.44, 5.86), (x, -4.50, 4.45)), .72, (1, 0, 0), 5+i) for i, x in enumerate((-1.23, 1.23))]; drape(((-3.52, -1.55, 3.75), (-3.55, -1.55, 4.24), (-4.64, -1.55, 4.24), (-4.72, -1.55, 4.12), (-4.76, -1.55, 2.75)), .84, (0, 1, 0), 8)
    group("Dragon's teeth")
    for y in (2.35, 3.2): stake((-4.0, y, 3.55), (-.28, 0, 1), 1.75)
    for i, y in enumerate((-3.3, -2.2, -1.1, 0, 1.1, 2.2, 3.2)): stake((4.0, y, 3.55), (.28, 0, 1), 1.7 + .35*(i % 2))
    for i, x in enumerate((-2.9, -1.95, -1.0, 0, 1.1, 2.2, 3.2)): stake((x, 3.98, 3.55), (0, .28, 1), 1.7 + .35*(i % 2))
    group("Gate"); [box(1.46, 1.66, .26, (s*1.86, -3.72, z), "iron", .02, "iron strap") for s in (-1, 1) for z in (1.35, 3.55)]; [box(.55, 1.80, 1.32, (x, -3.72, 4.73), "iron", .03, "beam clamp") for x in (-2.0, 2.0)]
    for x in [-1.05+.30*i for i in range(8)]: tube([(x, -3.42, 2.75), (x, -3.42, 4.85)], .06, "iron", 5, "portcullis", smooth=0); spike((x, -3.42, 2.77), (0, 0, -1), .46, .07)
    [tube([(-1.15, -3.42, z), (1.15, -3.42, z)], .05, "iron", 5, "portcullis bar", smooth=0) for z in (2.95, 3.55, 4.15)]; box(2.5, .20, 4.2, (0, -2.35, F), "drock", 0, "inner wall"); [box(.30, 1.0, 4.2, (s*1.32, -2.75, F), "drock", 0, "passage wall") for s in (-1, 1)]; box(1.5, .5, .05, (0, -2.72, F+.02), "blood", 0, "blood gutter"); lamp((0, -2.95, 1.5), "blood", 230, .5)
    [stake((x, -3.62, 5.85), (x*.14, .10, 1), 1.35 if i % 2 else 1.85, .17) for i, x in enumerate((-2.45, -1.63, -.82, 0, .82, 1.63, 2.45))]; [(brazier((s*3.35, -3.80, ZB+.02), 1.15), lamp((s*3.35, -3.80, ZB+1.3), "fire", 40)) for s in (-1, 1)]
    torus((.05, -4.55, 5.40), .40, .05, at((.05, -4.55, 5.40), rx=87), "blood", 28); torus((.05, -4.55, 5.40), .20, .045, at((.05, -4.55, 5.40), rx=87), "blood", 20)
    # the keep: one black block, its front corner is the hearth, the two bellows lie along its edges
    group("Keep"); dark_tower(K1, 4.80, 4.55, F, 5.90, .05, 3); x0, y0 = K1[0]-2.40+.28, K1[1]-2.275+.28
    rubble_merlons((K1[0]+1.55, y0+.06), (K1[0]+2.1, y0+.06), 5.90, 3); rubble_merlons((x0+.06, K1[1]+1.95), (x0+.06, K1[1]+1.4), 5.90, 4); hoarding((K1[0]+2.1, K1[1]-1.95), (K1[0]+2.1, K1[1]+1.95), 5.55, 1.05, .38, True, 5); hoarding((K1[0]+2.1, K1[1]+2.0), (K1[0]-2.1, K1[1]+2.0), 5.55, 1.05, .38, True, 6)
    [slit((K1[0]-2.37+.05*(z-F), K1[1]+y, z), 90) for y, z in ((1.3, 4.7), (.2, 4.7))]; [slit((K1[0]+x, K1[1]-2.27+.05*(z-F), z), 0) for x, z in ((-.2, 4.75), (.8, 4.75), (1.6, 4.75))]
    H0 = (x0+.66, y0+.66); group("Hearth"); lathe([(1.02, 0), (.94, .55), (1.06, .60), (1.06, .80), (.76, .80), (.66, .40)], 10, (*H0, 5.88), "drock", name="hearth", smooth=0); cyl(.74, .06, (*H0, 6.46), "fire", 14, name="coals"); [crystal(h, .26, (H0[0]+x, H0[1]+y, 6.42), "fire", 5, name="flame") for x, y, h in ((0, 0, 1.30), (.32, .10, .85), (-.24, .24, .95), (.05, -.34, .75), (-.34, -.18, .65))]; lamp((*H0, 7.4), "fire", 90)
    group("Bellows"); BL, BW, BH = 2.95, 1.72, 1.75; tip = V(bellows((H0[0]+.98, H0[1]+.06, 6.02), BL, BW, BH, 90, 0)); xb = K1[0]+1.55
    [beam3((xb, y, 5.8), (xb, y, 9.05 if y > 0 else 8.6), .26) for y in (y0+.02,)]; beam3((xb, y0-.12, 8.5), (xb, y0+2.1, 8.5), .30); chain((tip.x, y0+.70, 8.42) if False else (xb, tip.y, 8.42), tuple(tip))
    group("Blood wheel"); bigwheel(W1, R1, .86, 0, 8, 14); frus(1.45, 6.3, 1.30, 6.2, 1.95, (-2.62, .35, F), "drock", .04, "race wall"); box(.98, 5.9, .06, (-2.56, .35, F+1.96), "blood", 0, "blood race"); lamp((-2.6, -1.9, 3.2), "blood", 90); lamp((-2.6, 2.6, 3.2), "blood", 60)
    [beam3((W1[0]-.62, W1[1]+s*1.35, F+1.9), (W1[0]-.62, W1[1]+s*.10, W1[2]+.10), .34) for s in (-1, 1)]; box(.40, .60, .50, (W1[0]-.62, W1[1], W1[2]-.25), "iron", .04, "bearing")
    group("Hoist"); T0 = K2; E = V((1, -1, 0)).normalized(); O0 = V((*T0, 0)); at_ = lambda s, z: O0 + E*s + V((0, 0, z))
    lathe([(.42, 0), (.90, .22), (1.08, .70), (1.12, 1.05), (1.24, 1.14), (1.24, 1.32), (1.04, 1.32), (1.0, 1.10)], 16, (*T0, 6.12), "iron", name="small vat", smooth=30); pool(T0, 7.31, 1.02, "surface"); lamp((*T0, 7.9), "blood", 45); [box(.5, .5, .4, tuple(pc(T0, a, .8, 5.82)), "drock", .03, "vat foot", rz=a) for a in (45, 135, 225, 315)]
    [beam3(at_(s*1.52, 5.85), at_(s*1.40, 8.42), .34) for s in (-1, 1)]; beam3(at_(-1.78, 8.36), at_(1.78, 8.36), .36); [beam3(at_(s*1.45, 7.55), at_(s*.75, 8.30), .20) for s in (-1, 1)]; [spike(at_(s*1.60, 8.5), E*s*.5 + V((0, 0, 1)), .35, .10) for s in (-1, 1)]
    T = Matrix.Translation(at_(0, 8.36)) @ Matrix((E, V((0, 0, 1)), E.cross(V((0, 0, 1))))).transposed().to_4x4(); annulus(None, .50, .36, .30, T, "dtim", n=18, name="hoist wheel"); [beam3(T @ V((-.4*C(q), -.4*Sn(q), 0)), T @ V((.4*C(q), .4*Sn(q), 0)), .10) for q in (0, 60, 120)]
    gutter([tuple(pc(T0, 205, 1.10, 7.36)), tuple(pc(T0, 200, 2.35, 7.36)), (W1[0]+.55, W1[1]+.50, 7.28)], .32); fall([(W1[0]+.60, W1[1]+.48, 7.30), (W1[0]+.10, W1[1]+.30, 7.20), (W1[0]+.02, W1[1]-.05, 6.85)], .22)
    group("Breaking wheel"); breaking_wheel((-3.98, 3.92, 3.9), 2.55, .74, 26, -45)
    if L >= 2:
        group("L2 Upper keep"); dark_tower(K2, 2.95, 2.85, 5.85, 8.95, .03, 23, (.90, .64)); hoarding((K2[0]-.55, K2[1]-1.32), (K2[0]+1.45, K2[1]-1.32), 8.30, 1.0, .40, True, 7); hoarding((K2[0]-1.36, K2[1]+1.40), (K2[0]-1.36, K2[1]-.55), 8.30, 1.0, .40, True, 8); hoarding((K2[0]+1.36, K2[1]-1.40), (K2[0]+1.36, K2[1]+1.40), 8.30, 1.0, .40, True, 9); hoarding((K2[0]+1.45, K2[1]+1.32), (K2[0]-1.45, K2[1]+1.32), 8.30, 1.0, .40, True, 10)
        [slit((K2[0]-1.46, K2[1]+y, 7.55), 90, .19, .7) for y in (.35, 1.0)]; [slit((K2[0]+x, K2[1]-1.41, 7.55), 0, .19, .7) for x in (.35, 1.0)]
        group("L2 Second bellows"); tip = V(bellows((H0[0]+.06, H0[1]+.98, 6.02), BL, BW, BH, 180, 0)); q = V((W1[0]+.80, W1[1]+1.75, W1[2]+1.0)); beam3(q, tip, .22, "iron", 6, "crank rod"); tube([q - V((.45, 0, 0)), q + V((.15, 0, 0))], .14, "iron", 8, "crank pin", smooth=0)
        group("L2 Crucible"); crucible(K2, 9.20, 1.42, 1.62, 225); [beam3(pc(K2, a, 1.35, 8.6), pc(K2, a, 1.15, 9.7), .34) for a in (0, 90, 180, 270)]; lamp((*K2, 11.6), "blood", 55, .8)
        group("L2 Rim fire"); sector(1.42*1.17+.20, 1.42*1.17-.02, .16, at((*K2, 10.78)), 5, 85, "iron", n=10, name="fire trough"); blaze(K2, 1.42*1.17+.09, 10.80, 6, 84, 9, 1.05, 5); lamp((K2[0]+.9, K2[1]+.9, 11.9), "fire", 60)
        group("L2 Blood chute"); gutter([tuple(pc(K2, 225, 1.40, 10.72)), tuple(pc(K2, 225, 2.02, 10.35)), tuple(pc(K2, 225, 2.34, 8.7)), tuple(pc(K2, 225, 2.52, 7.55))], .44); fall([tuple(pc(K2, 225, 2.50, 7.68)), (H0[0]+.25, H0[1]+.25, 7.35), (H0[0]+.12, H0[1]+.12, 6.5)], .28, "hot")
        gutter([tuple(pc(K2, 225, 2.24, 9.25)), tuple(pc(K2, 212, 2.42, 8.55)), tuple(pc(K2, 201, 2.36, 7.95))], .34); fall([tuple(pc(K2, 201, 2.36, 8.0)), tuple(pc(K2, 200, 2.38, 7.7)), tuple(pc(K2, 200, 2.40, 7.35))], .22)
        q = gallows((X-.05, -3.80, 3.5), 2.55, .85, 225, .30); cage(q, 1.15, .34, .40)
    if L >= 3:
        group("L3 Horns"); P = [(1.72, 7.9), (2.42, 8.9), (2.78, 10.3), (2.62, 11.7), (2.02, 12.75), (1.30, 13.35)]; W = [horn(K2, a, P) for a in (135, -45)]
        [cage(tuple(w[20] + V((0, 0, -.05))), 1.0, .32, .55) for w in W]; tube([pc(K2, 135, 2.75, 10.35), pc(K2, 135, 1.40, 10.35)], .20, "iron", 8, "trunnion"); tube([pc(K2, -45, 2.75, 10.35), pc(K2, -45, 1.40, 10.35)], .20, "iron", 8, "trunnion")
        q = gallows((X-.05, 3.95, 3.5), 2.55, .85, 315, .30); cage(q, 1.15, .34, .40)
        group("L3 Crown of fire"); [(sector(1.42*1.17+.20, 1.42*1.17-.02, .16, at((*K2, 10.78)), a0, a1, "iron", n=8, name="fire trough"), blaze(K2, 1.42*1.17+.09, 10.80, a0+1, a1-1, 6, 1.55, 11+a0)) for a0, a1 in ((-33, 5), (85, 123))]; blaze(K2, 1.42*1.17+.02, 10.95, 28, 62, 4, 2.0, 3); lamp((K2[0]-.2, K2[1]+1.7, 11.9), "fire", 45)
        group("L3 Tilting wheels"); T = lambda a: at(tuple(pc(K2, a, 2.02, 10.35)), rz=a, ry=90); [annulus(None, .92, .70, .20, T(a), "dtim", teeth=12, depth=.13, name="tilting gear") for a in (135, -45)]
