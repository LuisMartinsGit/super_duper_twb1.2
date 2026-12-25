"""Mine, 4 x 4 m: the shaft goes down where the ore breaks the surface; over it a frame of tree trunks with a big rope wheel, one leg set on the crag; a windlass, and a roof that leans on the rock."""
from kit0 import *
from nodes0 import iron_deposit
from reg0 import building
def pulley(c, r=.46, t=.12, ax=(1, 0, 0), seed=0, spokes=(15, 75, 135)):
    """Big rope wheel built of boards, with a groove for the rope."""
    T = frame(c, side_of(ax), ax); n = 18; prof = ((r*.78, -t/2), (r, -t/2), (r*.92, 0), (r, t/2), (r*.78, t/2)); v = [T @ V((q*C(360*i/n), q*Sn(360*i/n), z)) for q, z in prof for i in range(n)]; obj("rope wheel rim", v, [(j*n+i, j*n+(i+1) % n, ((j+1) % 5)*n+(i+1) % n, ((j+1) % 5)*n+i) for j in range(5) for i in range(n)], "aplank", 30)
    [beam(T @ V((r*.86*C(a), r*.86*Sn(a), 0)), T @ V((-r*.86*C(a), -r*.86*Sn(a), 0)), .10, .06, "aplankd", "wheel spoke", ax) for a in spokes]; lathe([(r*.18, -t*.9), (r*.18, t*.9), (0, t*.9)], 8, m="alog", T=T, name="wheel hub", smooth=30); [obj("wheel peg", [T @ (V((r*.89*C(a), r*.89*Sn(a), g*(t/2+.002))) + V(q)) for q in ((-.022, -.022, 0), (.022, -.022, 0), (.022, .022, 0), (-.022, .022, 0), (0, 0, g*.03))], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], "apale", 0) for a in range(0, 360, 60) for g in (-1, 1)]
@building("mine", "Mine", 2, 2, 1.75, "4 x 4 m")
def mine():
    iron_deposit(); cx, cy = .16, -.14; s = .70; zt = 3.72
    group("Shaft"); box(2*s-.16, 2*s-.16, .34, (cx, cy, -.02), "fdark", 0, "shaft"); [trunk((cx - (s+.17), cy + g*s, .09 + .185*j), (cx + s+.17, cy + g*s, .10 + .185*j), .098, .092, 7, name="crib log") for j in range(4) for g in (-1, 1)]; [trunk((cx + g*s, cy - (s+.17), .19 + .185*j), (cx + g*s, cy + s+.17, .19 + .185*j), .096, .090, 7, name="crib log") for j in range(3) for g in (-1, 1)]; ladder0((cx+.32, cy+.38, .10), (cx+.52, cy+.52, 1.36), .34, (.7, -.7, 0))
    group("Head frame"); L = [((cx+g*1.00, cy-1.24, -.04), (cx+g*.42, cy-.12, zt+.36)) for g in (-1, 1)] + [((cx-.90, cy+1.12, .66), (cx-.42, cy+.12, zt+.30)), ((cx+1.00, cy+1.20, .10), (cx+.42, cy+.12, zt+.30))]; [trunk(a, b, .112, .080, 8, name="frame leg", ends=(0, 1)) for a, b in L]
    at_ = lambda k, z: V(L[k][0]).lerp(V(L[k][1]), (z - L[k][0][2])/(L[k][1][2] - L[k][0][2])); [lash(V((cx+g*.45, cy, zt+.12)), (0, 0, 1), .17, .24, 8, 4) for g in (-1, 1)]
    for z, w in ((1.62, .062), (2.72, .052)):
        for a, b in ((0, 1), (2, 3), (0, 2), (1, 3)): p, q = at_(a, z), at_(b, z); d = (q-p).normalized(); log(p - d*.18, q + d*.18, w, w*.9, 6, name="cross log"); [lash(x, d, w+.012, .12, 6, 3) for x in (p, q)]
    log(at_(3, .50), at_(1, 1.58), .046, n=6, name="brace"); log(at_(1, 1.70), at_(0, 2.66), .042, n=6, name="brace"); log(at_(2, 1.70), at_(0, 2.66), .042, n=6, name="brace")
    group("Rope wheel"); w = V((cx, cy, zt+.42)); pulley(w, .60, .15); trunk(w - V((.66, 0, 0)), w + V((.66, 0, 0)), .055, .050, 7, name="wheel axle")
    group("Load"); zb = 1.16; yb = cy-.57; bucket((cx, yb, zb), .25, .36, "orem", 3, .34); rope0((cx, yb, zb+.70), (cx, yb, w.z), 0, .017)
    group("Windlass"); p = windlass((-1.46, -1.22, -.02), (-1.46, -.26, -.02), .84, .115, 2); rope0(p + V((.06, 0, 0)), w + V((-.02, .10, .58)), .03, .017, 8)
    group("Roof on the rock"); x0, x1, y0, y1 = -1.88, -.44, -.06, 1.08; zf, zb_ = 1.66, 2.24; [forked((x, .06, -.05), zf-.02, .066, seed=i) for i, x in enumerate((-1.76, -.62))]; [log((x0+.02, y, z), (x1-.02, y, z), .056, .050, 6, name="roof log") for y, z in ((.06, zf+.02), (1.02, zb_-.02))]; [log((x, -.04, zf+.05), (x, 1.14, zb_+.05), .038, n=5, name="rafter") for x in (-1.64, -1.16, -.66)]
    F1 = flat_roof((x0, y0, zf+.06), (x1, y0, zf+.03), (x0, y1, zb_+.12), (x1, y1, zb_+.09), .06, .04, 5); W = (x1-x0, math.hypot(y1-y0, zb_-zf)); straw(F1, W, 16, 4, .10, 7, drop_=.05, eave=.08); [roll0([F1(u, v)[0] + F1(u, v)[1]*.02 for v in (-.03, .5, 1.0)], .060, 9+u, "thatchm", .5, "verge roll", 7) for u in (0, 1)]; roll0([F1(u, 1.0)[0] + V((0, 0, .03)) for u in (-.02, .5, 1.02)], .080, 12, "thatchm", .5, "ridge roll", 9); patch0(F1, .30, .48, .80, .74, W, 1, .120, "pcl0p", turn=6); patch0(F1, .78, .50, .52, .56, W, 2, .120, "ahide", turn=-12); weigh(F1, (.07, .55, .95), (.98, .02), .125, 6, 5, .060, .16)
    group("Ore"); heap((1.24, -.70, 0), .44, .50, 20, 4, "orem", (.09, .21)); wickers((.72, -1.70, .02), .21, .28, None, 5); [oreboulder(.10, (.72 + .10*C(a), -1.70 + .10*Sn(a), .20), 90+a) for a in (10, 130, 250)]; oreboulder(.10, (.72, -1.70, .28), 95)
    group("Cart"); cart0((-.24, -1.58, .01), 82, .86, .50, 9, 4, .25, lambda B: [oreboulder(.100 + .03*(i % 3), tuple(B @ V((-.14 + .14*(i % 3), -.20 + .17*(i//3), .12 + .10*(i > 5)))), 100+i, "orem" if i % 4 else "oredm") for i in range(10)])
    group("Tools"); [pick0(p, d, .88) for p, d in (((-.56, .22, .02), (-.18, .22, 1)), ((1.50, .20, .02), (-.20, .45, 1)))]; wickers((-1.30, .24, .02), .19, .26, (6, "orem"), 7); pot0((-.92, .20, .02), .40)
    group("Banner"); a = at_(0, 2.30); log(a, a + V((0, -.40, .03)), .026, n=5, m="apole", name="banner arm"); mark(tuple(a + V((.0, -.36, -.02))), (1, 0, 0), .58, 1.14, 3)
    moss(.42, 7)
