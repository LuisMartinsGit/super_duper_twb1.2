"""Gatherer's Hut, 4 x 4 m: a store for the harvest on one great stump of old masonry, out of reach of mice and damp. The stump stands in the middle of the supplies node, the one place every version of the node leaves free,
the floor is above the plants, and the garden goes on growing round it and under it."""
from dug0 import *
from reg0 import building
@building("gatherer", "Gatherer's Hut", 2, 2, 1.75, "4 x 4 m")
def gatherer():
    hollow0(seed=31); zf = 1.84; x0, x1, y0, y1 = -.92, 1.08, -.48, .92; zw = 2.94; ym = (y0+y1)/2
    group("Old stones: stump"); oldstone(1.04, 1.00, .62, (.02, .02, -.12), 11, 8, chips=3, taper=.90, name="foot stone"); oldstone(.88, .84, .52, (-.02, .04, .47), 12, -14, chips=2, taper=.95, name="stump stone"); oldstone(.78, .76, .40, (.02, .02, .97), 13, 10, chips=2, taper=.95, name="stump stone"); oldstone(1.36, 1.26, .22, (.02, .03, 1.34), 14, -4, chips=4, worn=.12, taper=.92, name="cap stone")
    group("Floor beams"); [trunk((-1.24, ym+g*.52, 1.65), (1.36, ym+g*.52, 1.65), .100, .092, 8, name="floor beam") for g in (-1, 1)]; [log((x*.30, ym + g*.24, .80), (x*1.00, ym + g*.52, 1.56), .070, .062, 6, name="floor brace") for x in (-1, 1) for g in (-1, 1)]
    ya, yb = -1.06, y1+.08; deck0((.08, (ya+yb)/2), yb-ya, 2.30, zf-.09, 90, 5, .045, .05, joists=False)
    group("Slatted walls"); hx0, hx1 = .22, .84
    for i, (x, y) in enumerate(((x0, y0), (x1, y0), (x1, y1), (x0, y1))): log((x, y, zf-.04), (x, y, zw+.10), .064, .056, 6, name="corner post")
    slat = lambda x, y, side: beam((x, y, zf-.02), (x, y, zw), .115, .045, "aplank", "wall slat", (1, 0, 0) if side == "x" else (0, 1, 0))
    for x in (x0, x1): [slat(x, y0 + (y1-y0)*(i+.5)/5, "x") for i in range(5)]; log((x*1.05, y0-.05, zf+.46), (x*1.05, y1+.05, zf+.46), .034, n=5, m="apole", name="wall rail")
    [slat(x, y0, "y") for x in (-.74, -.48, -.22, .04)]; [slat(x0 + (x1-x0)*(i+.5)/7, y1, "y") for i in range(7)]; log((x0-.02, y0-.06, zf+.46), (hx0-.08, y0-.06, zf+.46), .034, n=5, m="apole", name="wall rail"); log((x0, y1+.06, zf+.46), (x1, y1+.06, zf+.46), .034, n=5, m="apole", name="wall rail")
    group("Harvest inside"); R = random.Random(4); d = .19; row = lambda a, b, n: [(a[0] + (b[0]-a[0])*i/(n-1) + R.uniform(-.02, .02), a[1] + (b[1]-a[1])*i/(n-1) + R.uniform(-.02, .02)) for i in range(n)]
    for a, b, n in (((x0+.12, y0+.14), (x0+.12, y1-.14), 7), ((x0+.22, y0+.12), (.10, y0+.12), 6), ((x1-.12, y0+.14), (x1-.12, y1-.14), 7), ((x0+.14, y1-.12), (x1-.14, y1-.12), 10)):          # along the walls, a handful to a piece, so that it scatters when the wall gives way
        q = row(a, b, n); [lumps0("stored harvest", [(x, y, zf + .09 + d*.92*(k+h), .112) for h in (0, 1) for x, y in q[i:i+2 if n-i != 3 else i+3]], "maize", 6) for k in (0, 2) for i in range(0, n-1, 2) if n-i != 1]
    lumps0("spilled harvest", [(hx0 + .10 + .145*i + R.uniform(-.02, .02), y0 + .12 - .06*(2-k), zf + .07 + .15*k, .105) for k in range(3) for i in range(4)], "maize", 6)
    group("Hatch"); [log((x, y0-.05, zf-.06), (x, y0-.07, zw+.02), .052, .046, 6, name="hatch post") for x in (hx0, hx1)]; log((hx0-.13, y0-.09, zw-.12), (hx1+.13, y0-.09, zw-.10), .056, .050, 6, name="hatch beam"); curtain(((hx0+hx1)/2 + .02, y0-.13, zw-.16), (1, 0, 0), hx1-hx0+.06, .84, 3, "pcl0", .62); lamp(((hx0+hx1)/2, y0-.24, zf+.45), "fire", 5)
    group("Thatch"); ze, zr = 2.98, 4.22; e = 1.06; a, b = x0-.24, x1+.26; F1 = flat_roof((a, ym-e, ze), (b, ym-e, ze-.04), (a, ym, zr), (b, ym, zr-.05), .06, .04, 1); F2 = flat_roof((b, ym+e, ze-.04), (a, ym+e, ze), (b, ym, zr-.05), (a, ym, zr), .06, .04, 2); W = (b-a, math.hypot(e, zr-ze))
    [gable(g, y0-.04, y1+.04, x, zw-.02, zr-.40, z0=zw-.05, seed=5+g) for g, x in ((-1, x0-.05), (1, x1+.05))]; [log((a+.03, ym+g*(e-.14), ze+.05), (b-.03, ym+g*(e-.14), ze+.03), .050, .046, 6, name="eave log") for g in (-1, 1)]; [log((x, ym + g*(e-.08), ze+.02), (x, ym, zr-.10), .040, n=5, name="rafter") for x in (a+.08, b-.08) for g in (-1, 1)]
    [straw(F_, W, 18, 5, .10, s, drop_=.04, eave=.05) for F_, s in ((F1, 1), (F2, 2))]; rp = lambda u: F1(u, 1.0)[0] + V((0, 0, .06)); roll0([rp(-.02), rp(.33), rp(.67), rp(1.02)], .105, 3, "thatchm", .46, "ridge roll", 12)
    for F_ in (F1, F2): [roll0([F_(u, v)[0] + F_(u, v)[1]*.02 for v in (-.03, .35, .68, 1.0)], .054, 5+u, "thatchm", .50, "verge roll", 8) for u in (0, 1)]
    [crossed(rp(u), (1, 0, 0), .46, .024, .26, 3+i) for i, u in enumerate((.10, .36, .64, .92))]; group("Roof ropes"); [weigh(F_, (.20, .50, .80), (.98, .02), .125, 7, 3+k, .050, .16) for k, F_ in enumerate((F1, F2))]
    group("Roof patches"); patch0(F1, .62, .60, .80, .68, W, 1, .122, "pcl0p", turn=6); patch0(F1, .20, .42, .66, .60, W, 2, .122, "ahide", turn=-12); patch0(F2, .5, .5, .9, .8, W, 3, .122, "pcl0p", turn=9)
    group("Hoist"); h = V((-1.72, ym, zr-.36)); trunk(h - V((.12, 0, 0)), (x0+.30, ym, zr-.30), .080, .074, 7, name="hoist beam", ends=(1, 0)); q = (h.x+.02, ym, 2.02); [rope0((q[0] + .24*C(t), q[1] + .24*Sn(t), q[2]+.32), (q[0], q[1], q[2]+.80), 0, .013) for t in (45, 135, 225, 315)]; rope0((q[0], q[1], q[2]+.80), (h.x+.02, ym, h.z), 0, .016); tub0(q, .25, .32, (("squash", 6, .125),), 3)
    group("Hung harvest"); yh = ym-e+.05; log((a+.10, yh, ze-.12), (b-.10, yh, ze-.14), .030, n=5, m="apole", name="drying pole"); [bunch0((x, yh, ze-.14), L, m, 6, r, i) for i, (x, L, m, r) in enumerate(((-.98, .42, "pepper", .044), (-.52, .46, "maize", .056), (-.08, .40, "pepper", .044), (1.18, .46, "maize", .056)))]
    group("Climbing trunk"); pegged0((.54, -1.44, -.06), (.54, -1.10, 2.20), 6, w=.25)
    group("Porch things"); [sheaf((x, y, zf), .78, .145, (.0, .10), 41+i, 12) for i, (x, y) in enumerate(((-.76, -.80), (-.40, -.84)))]; sack0((1.02, -.78, zf-.03), .90, 20)
    group("Banners"); mark((x0-.36, y1-.36, zf-.16), (0, -1, 0), .52, .80, 4); mark((x1-.02, ya-.09, zf-.12), (1, 0, 0), .46, .74, 2)
    group("Baskets"); tub0((-1.66, -1.66, .0), .27, .34, (("pepper", 7, .105),), 5); tub0((1.68, -1.68, .0), .25, .32, (("maize", 7, .105),), 6); sheaf((-1.70, 1.66, .0), 1.02, .17, (.05, -.03), 7)
