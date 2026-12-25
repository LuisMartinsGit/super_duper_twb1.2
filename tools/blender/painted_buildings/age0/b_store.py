"""Gatherer's Hut, 4 x 4 m: a granary on stone legs with broad caps, so that neither damp nor mice get at the grain. It stands in the middle of the wild field, and the field goes on growing round it."""
from kit0 import *
from nodes0 import supply_spot
from reg0 import building
@building("store", "Gatherer's Hut", 2, 2, 1.75, "4 x 4 m")
def store():
    supply_spot(); cx, cy = .30, .44; w, d, L = 1.02, .86, .10; zd = 1.34; zw = 2.56; ze, zr = 2.46, 4.42; hx = .36; ox = -.30   # w, d half size of the box; ox where the hatch sits
    group("Old stones: legs")
    for i, (x, y) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))): p = (cx+x*.84, cy+y*.68); oldstone(.46, .42, 1.04, (*p, -.10), 11+i, 13*i, chips=2, taper=.72, name="leg stone"); oldstone(.80, .74, .18, (*p, .90), 21+i, 31*i+8, chips=3, worn=.12, taper=.90, name="cap stone")
    group("Floor beams"); [(log((cx-1.14, cy+y*.68, 1.17), (cx+1.14, cy+y*.68, 1.19), .088, .080, 7, name="floor beam"), [logend((cx+g*1.14, cy+y*.68, 1.18 + .01*g), (g, 0, 0), .080 if g > 0 else .088) for g in (-1, 1)]) for y in (-1, 1)]; deck0((cx, cy), 1.86, 2.18, zd-.02, 90, 4, .045, .05, joists=False)
    group("Woven walls"); q = [(cx-w, cy-d), (cx+w, cy-d), (cx+w, cy+d), (cx-w, cy+d)]; hc = cx+ox
    panel((cx-w, cy-d), (hc-hx, cy-d), zd, zw, lean=L); panel((hc+hx, cy-d), (cx+w, cy-d), zd, zw, lean=L); [panel(q[i], q[(i+1) % 4], zd, zw, lean=L) for i in (1, 2, 3)]
    for i, (x, y) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))): log((cx+x*w, cy+y*d, zd-.06), (cx+x*(w+L), cy+y*(d+L), zw+.10), .056, .048, 6, name="corner post")
    log((cx+.30, cy-d-.07, zd+.56), (cx+w+.10, cy-d-.07, zd+.56), .030, n=5, m="apole", name="wall rail"); log((cx-w-.07, cy-d-.05, zd+.58), (cx-w-.07, cy+d+.05, zd+.58), .030, n=5, m="apole", name="wall rail"); [log((cx-w-.40, cy+g*(d+L), zw+.02), (cx+w+.36, cy+g*(d+L), zw+.02), .060, .054, 6, name="eave log") for g in (-1, 1)]
    group("Hatch"); y = cy-d-.03; box(2*hx, .05, 1.18, (hc, y+.16, zd), "fdark", 0, "dark store"); [log((hc+g*(hx+.02), y-.02, zd-.05), (hc+g*(hx+.02), y-.10, 2.48), .042, .038, 5, name="hatch post") for g in (-1, 1)]; log((hc-hx-.14, y-.05, zd+.03), (hc+hx+.14, y-.05, zd+.03), .044, n=5, name="hatch sill")
    v = [V((hc + (i/6-.5)*2*hx*.96, y + .13 - .15*j, zd + .05 + (.46 - .40*j)*(1 + .10*math.sin(i*2.1+j)))) for j in range(2) for i in range(7)]; uvobj("grain", v, [(i, i+1, i+8, i+7) for i in range(6)], [(i*.13, .55 + .4*j) for j in range(2) for i in range(7)], "thatchm", None, 60); [sheaf((hc + .11*g, y+.06, zd+.34), .74, .10, (.10*g, -.55), 40+g, 9) for g in (-1, 1)]
    T = at((hc-hx-.05, y-.09, zd+.05), rz=200); [grain(obj("hatch board", [T @ V((x0+sx*.16, yy, zz)) for yy in (-.03, 0) for sx, zz in ((0, 0), (1, 0), (1, 1.00 - .05*k), (0, 1.02 - .03*k))], [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], "aplank" if k % 2 else "aplankd", 0), (0, 0, 1)) for k, x0 in enumerate((.02, .19, .36))]; [log(T @ V((.0, .012, z)), T @ V((.52, .012, z)), .020, n=4, m="apole", name="hatch cleat") for z in (.22, .80)]
    ladder0((hc+.02, -1.36, .02), (hc+.02, y-.10, zd+.18), .40, (1, 0, 0))
    group("Gables"); [gable(g, cy-d-.10, cy+d+.10, x, zw-.04, zr-.18, z0=zw-.03, seed=5+g) for g, x in ((-1, cx-w-.09), (1, cx+w+.09))]; log((cx-w-.50, cy, zr-.12), (cx+w+.44, cy, zr-.17), .070, .062, 7, name="ridge log"); logend((cx-w-.50, cy, zr-.12), (-1, 0, 0), .070)
    group("Thatch"); x0, x1, e = cx-w-.34, cx+w+.28, 1.28; F1 = flat_roof((x0, cy-e, ze-.02), (x1, cy-e, ze-.07), (x0, cy, zr), (x1, cy, zr-.06), .07, .05, 1); F2 = flat_roof((x1, cy+e, ze-.07), (x0, cy+e, ze-.02), (x1, cy, zr-.06), (x0, cy, zr), .07, .05, 2); W = (x1-x0, math.hypot(e, zr-ze)); [straw(F_, W, 20, 6, .10, s, drop_=.06, eave=.08) for F_, s in ((F1, 1), (F2, 2))]
    rp = lambda u: F1(u, 1.0)[0] + V((0, 0, .05)); roll0([rp(-.02), rp(.33), rp(.67), rp(1.02)], .125, 3, "thatchm", .46, "ridge roll", 12)
    for F_ in (F1, F2): [roll0([F_(u, v)[0] + F_(u, v)[1]*.02 for v in (-.03, .35, .68, 1.0)], .068, 5+u, "thatchm", .50, "verge roll", 8) for u in (0, 1)]
    [crossed(rp(u), (1, 0, 0), .56, .022, .28, 3+i) for i, u in enumerate((.06, .35, .64, .93))]; group("Roof ropes"); [weigh(F_, (.14, .46, .82), (.98, .02), .125, 7, 3+k, .062, .18) for k, F_ in enumerate((F1, F2))]
    group("Roof patches"); patch0(F1, .70, .60, .86, .74, W, 1, .122, "pcl0p", turn=6); patch0(F1, .22, .44, .92, .80, W, 2, .122, "ahide", turn=-12); patch0(F2, .5, .5, .9, .8, W, 3, .122, "furm", turn=9)
    group("Banner"); mark((cx+.62, cy-e-.06, ze-.10), (1, 0, 0), .60, 1.16, 2)
    group("Harvest"); [sheaf((x, yy, .02), h, r, l, 3+i) for i, (x, yy, h, r, l) in enumerate(((-.96, -1.20, 1.08, .175, (.08, .06)), (-.62, -1.44, 1.02, .165, (.0, .13)), (-.62, -1.00, 1.10, .175, (.0, .0)), (-.98, -1.62, 1.0, .165, (.10, .08))))]; [sack0((x, yy, .03), s, rz) for x, yy, s, rz in ((1.18, -.10, 1.10, 20), (.66, .02, 1.04, 80), (.98, .42, 1.06, 140))]; sack0((.94, .06, .42), .92, 50, 12); wickers((.10, -1.72, .02), .21, .28, (9, "berry"), 1); wickers((-.24, -1.76, .02), .18, .25, (7, "gourdm"), 4); wickers((.60, -1.70, .02), .18, .26, (8, "leek"), 3)
    pot0((cx-.20, cy+.25, .02), .52, lid=True); pot0((cx+.12, cy+.42, .02), .42)
    moss(.46, 5)
