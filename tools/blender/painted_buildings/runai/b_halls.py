"""Runai's halls, 8 x 8 m: Route Guard, Arrowyard, Grazing Grounds, Wagonworks, and Thessara's Crossing. A higher level adds storeys, towers and what floats over them; the plan stays."""
from kit_rb import *
def drillman(p, rz=0):
    """A post to practise on, wrapped in silk."""
    group("Drill posts"); T = at(p, rz=rz); raw.lathe([(.13, 0), (.10, .10), (.09, 1.35), (.12, 1.42), (0, 1.55)], 7, p, "cedar", name="drill post", smooth=0); bar(T @ V((-.42, 0, 1.05)), T @ V((.42, 0, 1.05)), .09, None, "cedar", "drill arm"); raw.lathe([(.14, .62), (.19, .72), (.19, 1.16), (.13, 1.24)], 8, p, PURP, name="drill wrap", smooth=40); raw.lathe([(.23, -.03), (.23, .03), (.05, .06)], 10, m="rteal", T=frame(T @ V((-.36, -.09, 1.0)), T.to_3x3() @ V((0, -1, 0)), (0, 0, 1)), name="drill shield", smooth=0)
def rack(p, rz=0, n=5):
    """Curved blades and spears on a rail."""
    group("Weapon rack"); T = at(p, rz=rz); [bar(T @ V((x, 0, 0)), T @ V((x, 0, 1.0)), .09, None, "cedar", "rack post") for x in (-.7, .7)]; [bar(T @ V((-.78, 0, z)), T @ V((.78, 0, z)), .07, None, "cedar", "rack bar") for z in (.42, .92)]
    for i in range(n): x = -.52 + 1.04*i/(n-1); a, b = T @ V((x, -.16, .02)), T @ V((x+.03, .02, 1.85)); raw.tube([a, b], .022, "cedar", 5, "spear shaft", smooth=0); raw.lathe([(.0, 0), (.055, .08), (0, .36)], 4, m="rsilver", T=frame(b, (1, 0, 0), (b-a).normalized()), name="spear blade", smooth=0)
def routeguard(L):
    """The Route Guard: a drill court behind a gate, a hall at its back, towers whose heads float; shade sails over the men who practise."""
    ground(4, 3.3, 51); paving(-3.94, 3.94, -3.94, 3.94, 7, 7, .09, 5); zw = (1.55, 1.85, 2.05)[L-1]
    for x in (-1, 1): wall((x*3.62, -3.30), (x*3.62, .55), .02, zw, .32, teeth=.34); wall((x*3.40, -3.60), (x*1.25, -3.60), .02, zw, .32, teeth=.34)
    # the gate
    zg = (2.75, 3.20, 3.60)[L-1]; gate((0, -3.42, .08), 0, 1.50, 2.15, 2.60, zg, "Gate", .42, PURP); group("Gate"); box(2.60, .44, zg+.06, (0, -3.24, .02), "rblock", 0, "gate wall"); box(2.80, .92, .16, (0, -3.42, zg+.02), "rpale", 0, "gate cornice"); merlons5((-1.3, -3.80, 0), (1.3, -3.80, 0), zg+.16, .52, .05, w=.34, h=.40, t=.16, cap="stile")
    # the hall
    z1 = (3.05, 3.35, 3.55)[L-1]; hall(-3.10, 3.10, .95, 3.80, .02, z1, "Hall", .34, .40, silk=True); arches((-2.9, .945), (2.9, .945), .10, 2.05, 5, "Arcade", H=2.35, deep=.30, cloth=(PURP, None, PURP, None, PURP), lit=18)
    zt = z1
    if L > 1: zt = z1+(1.75, 2.0)[L-2]; hall(-1.95, 1.95, 1.35, 3.70, z1-.05, zt, "Upper hall", .30, .38); arches((-1.6, 1.345), (1.6, 1.345), z1+.12, 1.20, 3, "Upper arcade", H=1.36, deep=.22, lit=14)
    c = (0, 2.45)
    if L == 1: rooftop(2.1, 2.5, z1, 10); rooftop(-2.1, 2.3, z1, 85, "rug2")
    if L == 1: tent("A", c, z1+1.50, 1.42, 1.02, 1.05, seed=3); climb(c, z1+.05, z1+1.25, .30, .75)
    else: z = zt+(1.40, 1.55)[L-2]; flying("A", c, z, (1.35, 1.52)[L-2], .92, drapes=(45, 135, 225, 315) if L == 3 else (), long=.85, seed=3, fin=.9, stones=7); climb(c, zt+.05, z, .45, .85, n=3)
    # towers: the two at the gate, then two behind
    ht = {1: ((-1, 3.55),), 2: ((-1, 4.6), (1, 4.6)), 3: ((-1, 5.5), (1, 5.5))}[L]; [tower("BC"[i], (x*3.28, -3.24), .60, h, .85, loops=((270, .42), (270+45*x, .72)), seed=3+i, swag=L == 3) for i, (x, h) in enumerate(ht)]
    if L == 1: group("Walls"); pier((3.55, -3.55), .62, .0, zw+.35, "Walls"); group("Fire bowls"); raw.lathe([(.14, 0), (.18, .06), (.11, .14), (.24, .32), (.24, .38), (.14, .38)], 9, (3.55, -3.55, zw+.40), "rsilver", name="fire bowl", smooth=0); crystal((3.55, -3.55, zw+.74), (0, 0, 1), .46, .12, 5, 6, name="sun-stone", set_=("sung",)*3); lamp((3.5, -3.8, zw+1.), "sun", 14, .1)
    if L == 3: [tower("DE"[i], (x*3.30, 3.28), .60, 6.9, .90, loops=((270, .45), (90+90*x, .7), (90, .6)), seed=6+i) for i, x in enumerate((-1, 1))]
    sail((-3.35, .85, 2.75), (-.95, .85, 2.75), (-.85, -1.75, 2.05), (-3.40, -1.75, 2.05), SAIL, sag=.22, peak=.10, folds=5, posts=(2,)); sail((3.35, .85, 2.75), (1.15, .85, 2.75), (1.15, -1.35, 2.05), (3.40, -1.35, 2.05), PURP, sag=.20, peak=.10, ph=2., posts=(2,)) if L > 1 else None
    [drillman(p, a) for p, a in (((-2.2, -.7, .09), 10), ((-1.4, -2.2, .09), -20), ((2.1, -2.0, .09), 25))[:2+(L > 1)]]; rack((2.65, .10, .09), -90 if L > 1 else -80); group("Drill ring"); inlay_ring((.0, -1.35), 1.12, .10, 0, 360, .115, "stile", 28, "tile line", .03)
    [flag((x*1.02, -3.875, zg-.12), (1, 0, 0), .46, 1.55, i) for i, x in enumerate((-1, 1))]; flag((0, .86, z1-.20), (1, 0, 0), .60, 1.05, 4) if L > 1 else None; goods([("jar", 3.05, .55, .09, .55, 1), ("jar", -3.05, -2.6, .09, .50, 0), ("crate", 2.9, -2.75, .09, .42, 15), ("pot", -.98, .62, .09, 1.2, 3), ("pot", .98, .62, .09, 1.2, 5)]); group("Hangings"); carpet5((0, -2.95, .125), (1, 0, 0), (0, 1, 0), .95, 1.9, "rug1", .004)
def butt(p, rz=0, s=1.):
    """A round target of coiled straw and silk on its stand."""
    group("Targets"); T = at(p, rz=rz); c = T @ V((0, 0, 1.12*s)); d = (T.to_3x3() @ V((0, -1, .18))).normalized(); F = frame(c, T.to_3x3() @ V((1, 0, 0)), d); [bar(T @ V((x*.42*s, .10, 0)), c + T.to_3x3() @ V((x*.10, .06, .35)), .075, None, "cedar", "target leg") for x in (-1, 1)]; bar(T @ V((0, .62, 0)), c + V((0, 0, .30)), .075, None, "cedar", "target leg")
    for r, z, m in ((.62, .0, "sack"), (.50, .10, CREAM), (.36, .125, TEAL), (.20, .15, PURP), (.08, .175, "sung")): raw.lathe([(r*s, z-.05 if r < .6 else -.02), (r*s, z+(.0 if r < .6 else .10)), (0, z+(.0 if r < .6 else .10))], 16, m=m, T=F, name="target", smooth=0)
def arrowyard(L):
    """The Arrowyard: a colonnade the archers shoot from, a long range with butts, and a tall tower for the best of them."""
    ground(4, 3.3, 53); paving(-3.94, 3.94, -3.94, 3.94, 7, 7, .09, 7); z1 = (3.05, 3.15, 3.25)[L-1]
    # the gallery on the left, open to the range on the right
    hall(-3.80, -.95, -2.55, 3.80, .02, z1, "Hall", .34, .38, silk=True); arches((-.945, -2.35), (-.945, 3.35), .10, 2.05, 5, "Arcade", H=2.35, deep=.34, cloth=(None, PURP, None, PURP, None), lit=18); gate((-2.38, -2.55, .08), 0, 1.10, 1.90, 1.70, 2.70, "Gate", .26, PURP)
    zt = z1
    if L > 1: zt = z1+(1.65, 1.80)[L-2]; hall(-3.60, -1.30, -.70, 3.70, z1-.05, zt, "Upper hall", .30, .36); arches((-1.295, -.45), (-1.295, 3.45), z1+.12, 1.18, 4, "Upper arcade", H=1.34, deep=.22, cloth=(TEAL, None), lit=12)
    # the archers' tower at the front corner and the one behind
    c = (-2.42, 1.70 if L > 1 else 1.55)
    if L == 1: rooftop(-2.3, -.9, z1, 12)
    if L == 1: tent("A", c, z1+1.45, 1.32, 1.0, 1.0, seed=6); climb(c, z1+.05, z1+1.2, .30, .70)
    else: z = zt+(1.35, 1.50)[L-2]; flying("A", c, z, (1.22, 1.32)[L-2], .95, drapes=(45, 135, 225, 315) if L == 3 else (), long=.8, seed=6, fin=.85); climb(c, zt+.05, z, .42, .80, n=3)
    tower("B", (-3.20, -3.10), .68, (4.75, 6.05, 7.45)[L-1], .92, loops=((270, .35), (330, .55), (270, .74)), seed=2, swag=True, tall=1.05)
    if L > 1: tower("C", (3.24, 3.22), .56, (3.9, 4.9)[L-2], .80, loops=((270, .5), (200, .7)), seed=5)
    if L == 3: tower("D", (-3.22, 3.22), .56, 6.1, .80, loops=((90, .5), (180, .7)), seed=7)
    # the range: a low wall round it, butts at its end
    wall((3.66, -3.40), (3.66, 3.62), .02, 1.15, .28, tile=False, course=False); wall((-.75, 3.66), (3.52, 3.66), .02, 1.75, .28, teeth=.30); wall((1.30, -3.66), (3.52, -3.66), .02, 1.15, .28, tile=False, course=False)
    [butt((x, 2.95, .09), a) for x, a in ((.30, 0), (1.52, 0), (2.72, 0))[:2+(L > 1)]]; group("Range"); [inlay((x, -2.6), (x, 2.3), .07, .108, "stile", "tile line", .03) for x in (-.30, .91, 2.12, 3.30)]; box(3.6, .16, .05, (1.50, -2.62, .085), "rpale", 0, "shooting line")
    sail((-.90, -2.3, 2.95), (-.90, .7, 2.95), (1.55, .9, 2.15), (1.55, -2.5, 2.15), SAIL, sag=.24, peak=.10, folds=5, posts=(2, 3)); sail((.35, 3.50, 2.95), (3.0, 3.50, 2.95), (3.0, 2.10, 2.35), (.35, 2.10, 2.35), PURP, sag=.14, peak=.10, ph=1.7, posts=(0, 2, 3)) if L > 1 else None
    group("Bow rack"); T = at((2.75, -2.75, .09), rz=20); [bar(T @ V((x, 0, 0)), T @ V((x, 0, 1.25)), .09, None, "cedar", "rack post") for x in (-.65, .65)]; [bar(T @ V((-.72, 0, z)), T @ V((.72, 0, z)), .07, None, "cedar", "rack bar") for z in (.35, 1.18)]; [raw.tube([T @ V((x + .16*math.sin(math.pi*i/8), -.08, .22 + 1.15*i/8)) for i in range(9)], .028, "cedar" if j % 2 else "rsteel", 5, "bow", smooth=0) for j, x in enumerate((-.48, -.18, .12, .40))]
    flag((-3.10, -2.63, z1-.28), (1, 0, 0), .42, 1.50, 1) if L > 1 else None; flag((-1.36, -2.63, z1-.28), (1, 0, 0), .46, 1.50, 2)
    goods([("jar", -.52, -2.95, .09, .52, 0), ("crate", 3.15, -1.5, .09, .42, 10), ("crate", 3.15, -1.0, .09, .36, 40), ("jar", 3.2, 1.5, .09, .48, 1), ("roll", .2, -3.3, .09, 1.0, 10), ("pot", -1.3, -3.15, .09, 1.2, 2)])
def grazing(L):
    """The Grazing Grounds: a stable of open arches round a paddock with water, palms and hay, the riders' tent floating over it."""
    ground(4, 3.3, 55); paving(-3.94, 3.94, -3.94, 3.94, 7, 7, .09, 9, skip=lambda x, y: abs(x) < 1.6 and -2.8 < y < .5); group("Court"); box(3.36, 3.36, .16, (0, -1.13, -.055), "trodm", 0, "paddock ground")
    z1 = (2.85, 3.0, 3.1)[L-1]; hall(-3.80, 3.80, 1.55, 3.80, .02, z1, "Hall", .34, .38, silk=True); arches((-2.0, 1.545), (2.0, 1.545), .10, 2.10, 3, "Arcade", H=2.40, deep=.36, cloth=(TEAL, None, TEAL), lit=20)
    for x, n in ((-1, "l"), (1, "r")):                                                       # the two wings
        x0, x1 = (-3.80, -2.05) if x < 0 else (2.05, 3.80); zw = z1-.35; hall(x0, x1, -2.45, 1.60, .02, zw, "Wings", .30, .32, pitch=.52); f = x*2.045; a, b = ((f, -2.3), (f, 1.45)) if x < 0 else ((f, 1.45), (f, -2.3)); arches(a, b, .10, 1.75, 3, "Arcade", H=2.05, deep=.34, cloth=(None, PURP, None), lit=16); m = (x0+x1)/2; gate((m, -2.45, .08), 0, .86, 1.62, 1.30, 2.10, "Gate", .20, None, lampw=12)
    zt = z1; c = (0, 2.68)
    if L > 1: zt = z1+(1.55, 1.75)[L-2]; hall(-1.75, 1.75, 1.75, 3.70, z1-.05, zt, "Upper hall", .30, .36); arches((-1.5, 1.745), (1.5, 1.745), z1+.12, 1.12, 3, "Upper arcade", H=1.28, deep=.22, lit=14)
    rooftop(2.92, .75, z1-.35, 95) if L < 3 else None; L == 1 and (rooftop(-2.92, -.6, z1-.35, 90, "rug2"), rooftop(-2.4, 2.7, z1, 5))
    if L == 1: tent("A", c, z1+1.40, 1.12, 1.0, 1.0, seed=2); climb(c, z1+.05, z1+1.15, .30, .60)
    else: z = zt+(1.35, 1.50)[L-2]; flying("A", c, z, (1.12, 1.18)[L-2], .95, drapes=(45, 135, 225, 315) if L == 3 else (), long=.8, seed=2, fin=.8); climb(c, zt+.05, z, .40, .74, n=3)
    if L > 1: tent("B", (-2.92, -.55), z1+(.75, .85)[L-2], .86, .82, .82, seed=5, drapes=((90, CREAM), (210, PURP))); climb((-2.92, -.55), z1-.25, z1+.45, .22, .45, g="Sand B")
    [tower("CD"[i], (x*3.22, 3.22), .56, h, .82, loops=((90, .5), (90+90*x, .7)), seed=4+i) for i, (x, h) in enumerate({1: (), 2: ((1, 4.7),), 3: ((1, 5.9), (-1, 5.9))}[L])]
    if L == 3: tent("E", (2.92, -.55), z1+.85, .86, .82, .82, seed=7, drapes=((90, CREAM), (330, PURP)), m=TEAL); climb((2.92, -.55), z1-.25, z1+.55, .22, .45, g="Sand E")
    # the paddock
    group("Fence"); P = [(-2.0, -2.95), (-.75, -2.95), (.75, -2.95), (2.0, -2.95)]; [(raw.lathe([(.10, 0), (.07, .08), (.06, 1.02), (.09, 1.08), (0, 1.20)], 7, (x, y, .05), "cedar", name="fence post", smooth=0)) for x, y in P]; [bar((*P[i], z), (*P[i+1], z), .08, .05, "cedar", "fence rail") for i in (0, 2) for z in (.42, .86)]
    group("Trough"); box(1.50, .62, .42, (-.55, .55, .02), "rpale", 0, "trough"); box(1.34, .46, .03, (-.55, .55, .425), "water", 0, "spring water"); box(1.54, .66, .08, (-.55, .55, .20), "stile", 0, "tile band"); group("Hay"); [kit0.hay(q, r, h, i) for i, (q, r, h) in enumerate((((1.22, .78, .05), .50, .62), ((1.45, .15, .05), .34, .42)))]
    group("Palms"); palm5((-1.42, -2.35, .02), 2.5, (-.25, .1), 5, .80, 9); L > 1 and palm5((1.50, -2.40, .02), 2.1, (.2, -.1), 8, .70, 9)
    sail((-2.05, 1.40, 2.62), (2.05, 1.40, 2.62), (1.55, -.65, 2.05), (-1.55, -.65, 2.05), SAIL, sag=.26, peak=.12, folds=6, scallop=4, posts=(2, 3)); shade((-2.92, -2.68, 2.02), 0, 1.35, .80, .42, PURP, CREAM, 5, .07); shade((2.92, -2.68, 2.02), 0, 1.35, .80, .42, TEAL, CREAM, 5, .07)
    group("Saddles"); T = at((.35, -3.42, .09)); [bar(T @ V((x, 0, 0)), T @ V((x, 0, .86)), .08, None, "cedar", "rack post") for x in (-.85, .85)]; bar(T @ V((-.95, 0, .86)), T @ V((.95, 0, .86)), .09, None, "cedar", "rack bar"); [silk5(lambda u, v, x=x: T @ V((x + (u-.5)*.46, .30*math.sin((v-.5)*2.6), .93 - .42*abs(2*v-1)**1.7)), 5, 8, m, "saddle cloth", solid=.03) for x, m in ((-.52, SAIL), (.0, PURP), (.52, SAIL))]
    [flag((x, 1.46, z1-.30), (1, 0, 0), .40, 1.40, i) for i, x in enumerate((-1.98, 1.98))]; [flag((x*3.88, .25, z1-.62), (0, x, 0), .46, 1.45, 4+i) for i, x in enumerate((-1, 1))]; goods([("jar", 3.55, -3.35, .09, .55, 1), ("sack", 3.0, -3.55, .09, 1.1, 0), ("jar", -3.5, -3.3, .09, .48, 0), ("crate", -2.9, -3.55, .09, .42, 20)])
def skybarge(c, z, L):
    """The Sky Barge on its slip: hull of cedar and silver, held in the air by nothing but its own keel stones."""
    group("Float S"); mover("float s", ["Float S", "Float S silk"], "bob", (*c, z), bob=.05, beat=8.); n = 12; H = []; l = 4.7
    for i in range(n+1):
        t = i/n; y = c[1] - l/2 + l*t; w = .86*max(.03, math.sin(math.pi*min(1, .10+.86*t))**.62)*(1 if t < .9 else 1-(t-.9)*2.2); s = .70*(2*t-1)**4 + .10*(2*t-1)**2; H.append([V((c[0] + w*u, y, z + s + d)) for u, d in ((-1, .92), (-1.02, .62), (-.78, .22), (0, .0 + .25*(2*t-1)**4), (.78, .22), (1.02, .62), (1, .92))])
    k = 7; v = [p for r in H for p in r]; f = [(i*k+j, (i+1)*k+j, (i+1)*k+j+1, i*k+j+1) for i in range(n) for j in range(k-1)]; obj("barge hull", v, f, "fplank", 30); obj("barge hull", [p*1 for r in H for p in (r[0], r[-1])], [(2*i, 2*i+1, 2*i+3, 2*i+2) for i in range(n)], "cedar", 0).location.z -= .18; obj("barge stem", [*H[0]], [tuple(range(k))], "cedar", 0); obj("barge stem", [*H[-1]], [tuple(reversed(range(k)))], "cedar", 0)
    for j in (0, k-1): raw.tube([r[j] + V((0, 0, .02)) for r in H], .055, "rsilver", 6, "barge rail", smooth=0)
    raw.tube([r[3] - V((0, 0, .03)) for r in H], .07, "rsilver", 6, "barge keel", smooth=0); [raw.tube([r[j]*1.0 for j in range(k)], .035, "cedar", 5, "barge rib", smooth=0) for r in H[2:-1:2]]; [crystal((c[0], c[1]+y, z-.02), (0, 0, -1), .34, .11, i, 6, name="keel stone", set_=("sung",)*3) for i, y in enumerate((-1.2, 0, 1.2))]; lamp((c[0], c[1], z-.4), "sun", 26, .5)
    raw.lathe([(.09, 0), (.06, .1), (.045, 2.1 + .25*L), (.08, 2.16 + .25*L), (0, 2.45 + .25*L)], 7, (c[0], c[1]-.2, z+.4), "cedar", name="barge mast", smooth=0); group("Float S silk"); zt = z + 2.25 + .25*L; sail5((c[0]-1.0, c[1]-.25, zt), (c[0]+1.0, c[1]-.25, zt), (c[0]+.86, c[1]+1.75, z+1.35), (c[0]-.86, c[1]+1.75, z+1.35), .20, -.02, 5, .05, 3, .12, SAIL, CREAM, .12, 24, 9, .3, name="barge sail"); raw.bar(V((c[0]-1.08, c[1]-.25, zt)), V((c[0]+1.08, c[1]-.25, zt)), .06, None, "cedar", "barge yard")
def wagonworks(L):
    """The Wagonworks: a slip where a Sky Barge hangs in the air while it is built, a crane over it, the smith's hall beside it, and silk stretched over all of it."""
    ground(4, 3.3, 57); paving(-3.94, 3.94, -3.94, 3.94, 7, 7, .09, 11); z1 = (3.0, 3.1, 3.2)[L-1]; hall(-3.80, -.85, .20, 3.80, .02, z1, "Hall", .34, .38, silk=True); arches((-3.6, .195), (-1.05, .195), .10, 2.10, 2, "Arcade", H=2.40, deep=.36, cloth=(PURP, None), lit=22); c = (-2.32, 2.0)
    zt = z1
    if L > 1: zt = z1+(1.6, 1.8)[L-2]; hall(-3.60, -1.05, .85, 3.70, z1-.05, zt, "Upper hall", .30, .36); arches((-3.45, .845), (-1.2, .845), z1+.12, 1.16, 2, "Upper arcade", H=1.32, deep=.22, lit=14)
    if L == 1: tent("A", c, z1+1.40, 1.22, 1.0, 1.0, seed=2); climb(c, z1+.05, z1+1.15, .30, .64)
    else: z = zt+(1.35, 1.50)[L-2]; flying("A", c, z, (1.20, 1.28)[L-2], .95, drapes=(45, 135, 225, 315) if L == 3 else (), long=.8, seed=2, fin=.85); climb(c, zt+.05, z, .42, .78, n=3)
    # the slip on the right
    s = (1.75, -.35); group("Slip"); [(box(.44, .60, .74, (s[0]+x*1.30, s[1]+y, .03), "rpave", 0, "slip block"), box(.34, .50, .16, (s[0]+x*1.30, s[1]+y, .74), "rpale", 0, "slip cap")) for x in (-1, 1) for y in (-1.6, 0, 1.6)]; [box(.12, 4.4, .05, (s[0]+x*.5, s[1], .085), "stile", 0, "tile line") for x in (-1, 1)]; [group("Slip"), climb(s, .12, 1.05, .70, .40, 0, "Rising sand", 3, (.10, .16, .12, .14, .18), 20.)]
    skybarge(s, (1.10, 1.25, 1.35)[L-1], L)
    # the crane: two great piers and a beam, its load hanging
    zc = (4.35, 5.2, 6.0)[L-1]; [pier((s[0]+x*1.80, 2.92), .56, .0, zc, "Crane") for x in (-1, 1)]; group("Crane"); box(4.24, .44, .34, (s[0]-.02, 2.92, zc+.03), "rpale", 0, "crane beam"); box(4.10, .48, .14, (s[0]-.02, 2.92, zc-.10), "stile", 0, "tile band"); [bar((s[0]+x*.24, 3.0, zc+.42), (s[0]+x*.24, 1.0, zc+.80), .13, .16, "cedar", "crane arm") for x in (-1, 1)]; raw.cyl(.20, .62, (s[0]-.31, 2.92, zc+.62), "cedar", 10, name="crane drum", smooth=0, ry=90) if False else raw.lathe([(.20, -.32), (.20, .32)], 10, m="rsteel", T=frame((s[0], 2.92, zc+.66), (0, 0, 1), (1, 0, 0)), name="crane drum", smooth=0); e = V((s[0], 1.05, zc+.78)); raw.tube([e, e - V((0, 0, .9))], .022, "rope", 5, "rope", smooth=0); group("Load"); q = e - V((0, 0, 1.45)); [fit(.52, .40, .30, tuple(q + V((0, 0, .27))), 811, "mega", "hanging stone", 20, chips=2, worn=.1, wear=.03, rough=.02), crystal(tuple(q + V((0, 0, .30))), (0, 0, -1), .42, .15, 5, 6, name="keel stone", set_=("sung",)*3)]
    if L > 1: tower("B", (-3.24, -3.20), .58, (4.0, 5.3)[L-2], .84, loops=((270, .45), (330, .68)), seed=5)
    if L == 3: tower("C", (-3.24, 3.24), .56, 6.2, .82, loops=((180, .5), (90, .7)), seed=7)
    sail((-.80, .10, 2.80), (-3.55, .10, 2.80), (-3.55, -1.95, 2.05), (-.55, -1.95, 2.05), SAIL, sag=.24, peak=.10, folds=5, posts=(2, 3))
    # the yard: a wheel, planks, ribs
    group("Workbench"); T = at((-2.0, -1.15, .09), rz=8); box(1.6, .62, .10, tuple(T @ V((0, 0, .70))), "fplank", 0, "bench top", rz=8); [bar(T @ V((x*.68, y*.22, 0)), T @ V((x*.68, y*.22, .72)), .10, None, "cedar", "bench leg") for x in (-1, 1) for y in (-1, 1)]; raw.lathe([(.12, 0), (.16, .05), (.13, .30)], 8, tuple(T @ V((.45, 0, .80))), "rteal", name="glaze pot", smooth=0); group("Planks"); [box(2.2, .22, .08, (-2.25+.05*i, -3.05+.24*(i % 3), .09+.09*(i//3)), "fplank", 0, "plank", rz=4*(i % 2)) for i in range(8)] if L == 1 else [box(1.9, .22, .08, (-1.35+.05*i, -3.25+.24*(i % 3), .09+.09*(i//3)), "fplank", 0, "plank", rz=4*(i % 2)) for i in range(9)]
    group("Wheels"); [(raw.annulus(None, .50, .38, .12, T_, "cedar", n=16, name="wheel rim", bevel=0), raw.lathe([(.11, -.10), (.13, 0), (.11, .10)], 8, m="rsilver", T=T_, name="wheel hub", smooth=0), [raw.bar(T_ @ V((0, 0, 0)), T_ @ V((.42*C(a), .42*Sn(a), 0)), .055, None, "cedar", "wheel spoke") for a in range(0, 360, 60)]) for T_ in (at((-3.62, -.15, .60), rz=80, rx=80), at((-3.42, -.45, .60), rz=75, rx=76))]
    [flag((x, .11, z1-.24), (1, 0, 0), .38, 1.25, i) for i, x in enumerate((-3.62, -1.0))]; flag((s[0]-1.80, 2.60, zc-.45), (1, 0, 0), .46, 1.7, 3); flag((s[0]+1.80, 2.60, zc-.45), (1, 0, 0), .46, 1.7, 4)
    goods([("crate", -.45, -2.55, .09, .46, 10), ("crate", -.35, -3.35, .09, .40, 35), ("jar", 3.55, -3.4, .09, .55, 1), ("sack", 3.2, -3.55, .09, 1.0, 0), ("roll", .5, -3.6, .09, 1.1, 5)])
def crossing(L=1):
    """Thessara's Crossing: where all roads meet. A market hall with a great gate to each side, four minarets at its corners, and over it the greatest dome of the desert, held by nothing."""
    ground(4, 3.3, 59); paving(-3.94, 3.94, -3.94, 3.94, 7, 7, .09, 13); h = 2.62; z1 = 4.10; hall(-h, h, -h, h, .02, z1, "Hall", .40, .44, pitch=.62)
    for a in (0, 90, 180, 270): d = V((Sn(a), -C(a), 0)); p = d*h; gate((p.x, p.y, .08), a, 1.72, 3.05, 2.70, 4.75, "Gate", .46, PURP, lampw=34); q = d*(h+.20); group("Gate"); box(2.86, .70, .18, (q.x, q.y, 4.80), "rpale", 0, "gate cornice", rz=a); T = at((d.x*(h+.40), d.y*(h+.40), 0), rz=a); A, B = T @ V((-1.35, 0, 0)), T @ V((1.35, 0, 0)); merlons5((A.x, A.y, 0), (B.x, B.y, 0), 4.96, .54, .05, w=.35, h=.42, t=.16, cap="stile"); [(group("Hall"), loop5(tuple((d*(h+.012)) + V((C(a), Sn(a), 0))*x + V((0, 0, 1.9))), a, .13, .8)) for x in (-1.95, 1.95)]
    group("Drum"); round5((0, 0), [(2.10, z1-.05), (2.10, z1+.30), (1.98, z1+.36), (1.98, z1+1.05), (2.12, z1+1.10), (2.12, z1+1.26), (.02, z1+1.26)], "rblock", "drum", 24, smooth=0); round5((0, 0), [(1.985, z1+.44), (2.03, z1+.44), (2.03, z1+.96), (1.985, z1+.96)], "stile", "tile band", 24); [loop5(tuple(pc((0, 0), a, 2.03, z1+.44)), a+90, .14, .52) for a in range(0, 360, 45)]
    zd = z1+2.85; top = flying("A", (0, 0), zd, 2.02, .88, drapes=(45, 135, 225, 315), long=1.15, seed=4, stones=9, ribs=16, fin=1.6, lit=60, ring=1.25); climb((0, 0), z1+1.28, zd+.1, .80, 1.35, 0, "Rising sand", 4, (.16, .26, .20, .22, .30), 14.); group("Sun crystal"); crystal((0, 0, z1+1.22), (0, 0, 1), 1.25, .36, 3, 6, name="sun crystal", set_=("suncrd", "suncr", "suncrh")); lamp((-.6, -1.2, z1+1.9), "sun", 60, .5)
    [tower("BCDE"[i], (x*3.30, y*3.30), .56, 6.35, .95, loops=((270 if y < 0 else 90, .35), (270 if y < 0 else 90, .66), (0 if x > 0 else 180, .5)), seed=2+i, swag=True, tall=1.1) for i, (x, y) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1)))]
    for a, m in ((0, SAIL), (90, PURP), (180, SAIL), (270, PURP)):                              # stalls between the gates and the towers
        for x in (-1, 1): T = at((0, 0, 0), rz=a); p = T @ V((x*2.0, -h-.02, 2.05)); shade(tuple(p), a, .96, .92, .46, m if x < 0 else TEAL, CREAM, 5, .08); group("Stalls"); q = T @ V((x*2.0, -h-.62, .08)); box(.84, .42, .56, tuple(q), "cedar", 0, "stall table", rz=a); group("Goods"); [jar5(tuple(T @ V((x*2.0+u, -h-.62, .64))), .24, "rteal" if u > 0 else "clayjar") for u in (-.26, .02, .28)]
    for i in range(4): a = 45+90*i; p = pc((0, 0), a, 2.36, zd+.45); q = pc((0, 0), a, 4.20, 6.20); rope(p, q, .22)
    [flag(tuple(V((Sn(a), -C(a), 0))*(h+.475) + V((C(a), Sn(a), 0))*x*1.12 + V((0, 0, 4.45))), (C(a), Sn(a), 0), .40, 2.1, 3*i+x) for i, a in enumerate((0, 90, 180, 270)) for x in (-1, 1)]
    group("Hangings"); [carpet5((V((Sn(a), -C(a), 0))*2.95 + V((0, 0, .125)))[:], (C(a), Sn(a), 0), (Sn(a), -C(a), 0), 1.05, .92, "rug1", .004) for a in (0, 90, 180, 270)]
    goods([("sack", 1.30, -3.70, .09, 1.0, 10), ("crate", -1.25, -3.72, .09, .36, 30), ("crate", 3.72, 1.25, .09, .36, 5), ("jar", -3.70, -1.2, .09, .5, 1), ("jar", 3.68, -1.22, .09, .46, 0)])
