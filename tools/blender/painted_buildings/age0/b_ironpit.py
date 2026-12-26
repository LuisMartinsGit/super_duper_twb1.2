"""Mine, 4 x 4 m: an L of deck on corner trunks round the two far sides of the iron node, which stays open to the match camera. Over the middle a great old stone hangs from three trunks lashed together, to be let fall on the rock and hauled up again with the big rope wheel.
Its trunks, its wheel, its flag and its ore stand where Alanthor's Mine has its columns, its wheel, its flag and its ingots."""
from dug0 import *
from reg0 import building
def pulley(c, r=.46, t=.12, ax=(1, 0, 0), spokes=(15, 75, 135), n=16):
    """Big rope wheel built of boards, with a groove for the rope."""
    T = frame(c, side_of(ax), ax); prof = ((r*.74, -t/2), (r, -t/2), (r*.91, 0), (r, t/2), (r*.74, t/2)); v = [T @ V((q*C(360*i/n), q*Sn(360*i/n), z)) for q, z in prof for i in range(n)]; obj("rope wheel rim", v, [(j*n+i, j*n+(i+1) % n, ((j+1) % 5)*n+(i+1) % n, ((j+1) % 5)*n+i) for j in range(5) for i in range(n)], "aplank", 0)
    [beam(T @ V((r*.82*C(a), r*.82*Sn(a), 0)), T @ V((-r*.82*C(a), -r*.82*Sn(a), 0)), .10, .06, "aplankd", "wheel spoke", ax) for a in spokes]; lathe([(r*.20, -t*.9), (r*.20, t*.9), (0, t*.9)], 8, m="alog", T=T, name="wheel hub", smooth=30)
@building("ironpit", "Mine", 2, 2, 1.75, "4 x 4 m")
def ironpit():
    hollow0(seed=41); zr = 2.36; k = 1.62; C3 = ((-1, 1), (1, 1), (1, -1))
    group("Old stones"); [oldstone(.54, .50, .42 + .10*(i % 2), (x*1.71, y*1.71, -.14), 11+i, 20*i+8, chips=3, taper=.86, name="foot stone") for i, (x, y) in enumerate(C3)]
    group("Corner trunks"); [trunk((x*1.71, y*1.71, .20), (x*k, y*k, zr+.50), .128, .108, 8, name="corner trunk", ends=(0, 1)) for x, y in C3]
    group("Deck beams"); trunk((-1.95, 1.58, zr), (1.95, 1.58, zr), .094, .088, 8, name="deck beam"); trunk((1.58, -1.95, zr+.02), (1.58, 1.95, zr+.02), .094, .088, 8, name="deck beam"); trunk((-1.95, 1.02, zr+.02), (1.10, 1.02, zr+.02), .080, .074, 8, name="deck beam"); trunk((1.02, -1.95, zr), (1.02, 1.10, zr), .080, .074, 8, name="deck beam"); [lash((x*k, y*k, zr), (0, 0, 1), .135, .24, 8, 3) for x, y in C3]
    [log(p, q, .066, .060, 6, name="knee brace") for p, q in (((-1.68, 1.66, 1.50), (-1.02, 1.60, zr-.06)), ((1.66, -1.68, 1.50), (1.60, -1.02, zr-.06)))]
    group("Deck"); zd = zr+.13; deck0((0, 1.40), .98, 3.84, zd, 90, 4, .045, .04, joists=False); deck0((1.40, -.52), .98, 2.80, zd, 0, 6, .045, .04, joists=False)
    group("Derrick"); t = V((-.02, -.02, 4.72)); [trunk((x*1.42, y*1.42, zr+.16), t + (t - V((x*1.42, y*1.42, zr+.16))).normalized()*.42 + V((0, 0, .05*i)), .108, .078, 8, name="derrick leg", ends=(0, 1)) for i, (x, y) in enumerate(C3)]; lash(t + V((0, 0, .02)), (0, 0, 1), .130, .20, 8, 3)
    group("Great stone"); fort.mover("great stone", ["Great stone"], "rock", tuple(t), (1, .35, 0), tilt=.030, beat=5.6); slung0(.80, .70, .88, (-.02, -.02, 2.34), (-.02, -.02, 3.56), 21, 24); rope0((-.02, -.02, 3.54), t - V((0, 0, .04)), 0, .030)
    group("Rope wheel"); w = V((-1.36, .96, 3.24)); pulley(w, .58, .14, (0, 1, 0)); [log((w.x + s*.40, w.y+g*.18, zd+.06), (w.x, w.y+g*.18, w.z+.06), .054, .048, 6, name="wheel post") for g in (-1, 1) for s in (-1, 1)]; log(w - V((0, .32, 0)), w + V((0, .32, 0)), .052, n=7, name="wheel axle"); rope0(w + V((.20, -.02, .52)), t - V((.05, 0, .02)), .0, .022)
    group("Thatch"); ya, yb, za, zb = .72, 1.97, 3.72, 4.52; a, b = -.50, 1.96; F1 = flat_roof((a, ya, za), (b, ya, za-.03), (a, yb, zb), (b, yb, zb-.03), .06, .03, 4); W = (b-a, math.hypot(yb-ya, zb-za)); [log((x, 1.84, zd+.06), (x, 1.84, zb-.14), .060, .054, 6, name="roof post") for x in (a+.20, b-.14)]; [log((x, .96, zd+.06), (x, .92, za+.12), .056, .050, 6, name="roof post") for x in (a+.20, b-.14)]
    [log((a+.03, y, z), (b-.03, y, z), .048, n=6, name="roof log") for y, z in ((.90, za+.06), (1.86, zb-.12))]; [log((x, ya+.04, za-.02), (x, yb-.02, zb-.06), .040, n=5, name="rafter") for x in (a+.10, (a+b)/2, b-.10)]
    straw(F1, W, 20, 4, .10, 7, drop_=.05, eave=.08); [roll0([F1(u, v)[0] + F1(u, v)[1]*.02 for v in (-.03, .5, 1.0)], .054, 5+u, "thatchm", .50, "verge roll", 6) for u in (0, 1)]; roll0([F1(u, 1.0)[0] + V((0, -.04, .02)) for u in (-.01, .5, 1.01)], .080, 12, "thatchm", .5, "ridge roll", 12)
    group("Roof patches"); patch0(F1, .74, .50, .84, .72, W, 1, .120, "pcl0p", turn=6); patch0(F1, .24, .46, .64, .58, W, 2, .120, "ahide", turn=-12)
    group("Ore"); tub0((1.40, -.78, zd+.07), .27, .32, (("orem", 6, .13), ("rustl", 3, .115)), 8); tub0((1.52, -.16, zd+.07), .24, .28, (("rustl", 5, .115), ("orem", 3, .10)), 9); tub0((-1.66, -1.66, .0), .28, .34, (("orem", 6, .13), ("rustl", 3, .12)), 5)
    group("Ladder"); ladder0((.52, -1.80, .02), (.92, -1.80, zd+.70), .36, (0, 1, 0))
    group("Pit fire"); cresset((1.26, -1.56, zd+.05), .74, 14, 3, 3)
    group("Flag"); p = (-1.80, 1.80); log((*p, zr-.30), (*p, 5.00), .046, .036, 6, "apole", "banner pole"); mark((p[0]+.02, p[1]-.40, 4.88), (0, -1, 0), .56, 1.30, 4)
    group("Banners"); mark((1.30, -1.935, zr-.10), (1, 0, 0), .56, .92, 2)
