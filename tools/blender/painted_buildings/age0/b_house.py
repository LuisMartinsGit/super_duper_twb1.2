"""House, 4 x 4 m: a round clay hut under a steep straw roof, one old stone at its back."""
from kit0 import *
from reg0 import building
@building("house", "House", 2, 2, 1.75, "4 x 4 m")
def house():
    base(2, 2, 1.75, 1); yard(2, 2, 1, green=9, straw_=26, pebbles=7, keep=lambda x, y: math.hypot(x, y-.2) > 1.7); c = (.0, .10); r = 1.43; H = 1.98; hw = 21                                                  # half the angle the doorway takes
    group("Old stones"); oldstone(.86, .52, 1.62, (-1.50, 1.44, -.08), 11, 47, rx=-5, ry=3, chips=3, taper=.84); oldstone(.50, .40, .46, (-1.72, .62, -.06), 12, 80, chips=2, taper=.9)
    [oldstone(.46 + .10*(i % 3), .30, .30 + .06*(i % 2), tuple(pc(c, a, r+.05, -.05)), 20+i, a+90, chips=1 + i % 2, worn=.08, name="foot stone") for i, a in enumerate(range(270+hw+13, 270+360-hw-4, 25))]
    group("Clay wall"); curved(c, r, .02, H, 270+hw, 270+360-hw, "daubm", (2.2, 1.9), 22, "clay wall", -.03, .022, 3); curved(c, r-.16, .02, H, 270+hw, 270+360-hw, "fdark", (1, 1), 10, "inside of the wall", 0, 0, 3, flip=True)
    for i, a in enumerate(range(270+hw+18, 270+360-hw-8, 31)): p = pc(c, a, r+.015, .02); log(p, pc(c, a+.6, r-.02, H+.10), .045, .038, 5, name="wall post")
    group("Doorway"); d = c[1]-r; [forked((c[0]+g*.55, d-.02, -.05), 2.26, .070, seed=i) for i, g in enumerate((-1, 1))]; log((c[0]-.74, d-.03, 2.20), (c[0]+.74, d-.03, 2.16), .062, .056, 6, name="door beam"); [log((c[0]+g*.50, d+.12, 0), (c[0]+g*.50, d+.12, 2.05), .045, n=5, name="door post") for g in (-1, 1)]
    box(1.02, .06, 1.98, (c[0], d+.42, .03), "fdark", 0, "dark room"); lamp((c[0]+.05, d-.05, .75), "fire", 9)
    curtain((c[0]+.02, d+.02, 2.13), (1, 0, 0), 1.02, 1.96, 3, "pcl0", .46); oldstone(1.02, .44, .12, (c[0], d-.20, -.02), 41, 2, chips=2, name="door step")
    group("Roof poles"); tz = 4.30
    for i in range(9): a = 15 + 40*i; e = .34*math.exp(-(((a-270+180) % 360 - 180)/26)**2); log(pc(c, a, 1.66, 1.70+e), pc(c, a+183, .20, tz+.36 + .05*(i % 3)), .038, .026, 5, "apole", "rafter")
    group("Thatch"); F_ = eyebrow(c, 1.735, 1.76, .10, tz, 270, .52, 25, .04, .05, (.03, .02), .035, 2); straw(F_, (2*math.pi*1.42, 3.1), 44, 8, .105, 3, closed=True, over=.32, wild=.05, eave=.12); roll0([F_(q/18, .0)[0] + F_(q/18, 0)[1]*.02 - V((0, 0, .02)) for q in range(19)], .050, 4, "thatchm", .40, "eave roll", 36)
    P = V((c[0]+.03, c[1]+.02, tz-.12)); lathe([(.30, -.06), (.27, .10), (.17, .22), (.12, .34), (.17, .52), (.26, .66)], 9, tuple(P), "thatchm", name="straw knot", smooth=0); [torus(tuple(P + V((0, 0, z))), q, .018, None, "arope", 9, 4, name="knot tie") for z, q in ((.30, .145), (.38, .145))]
    group("Roof ropes"); weigh(F_, [q/360 for q in (12, 58, 104, 150, 196, 236, 304, 336)], (.90, .015), .125, 7, 2, .070, .20, 1.93); [tube([F_(q/28, v)[0] + F_(q/28, v)[1]*.122 for q in range(29)], .011, "arope", 4, "roof rope", cap=False, smooth=0) for v in (.18, .50, .78)]
    group("Roof patches"); W = (2*math.pi*1.42, 3.1); patch0(F_, .585, .42, .98, .92, W, 1, .125, "ahide", turn=9); patch0(F_, .820, .52, .62, .54, W, 3, .125, "pcl0p", turn=-7); patch0(F_, .40, .30, .70, .66, W, 2, .125, "furm", turn=-16)
    group("Firewood"); firewood((-1.52, -.95, .03), 92, (4, 3, 2, 1), .56, .060, 1); logend((-1.44, -1.56, .30), (0, 0, 1), .150); log((-1.44, -1.56, -.02), (-1.44, -1.56, .30), .165, .150, 9, name="chopping block"); stoneaxe((-1.12, -1.60, .62), (-.62, .10, -.48), (-.35, 0, -1), .50)
    group("Cooking fire"); q = (1.42, -1.36); [boulder(.10, (q[0] + .27*C(a), q[1] + .27*Sn(a), -.01), 60+a, "mega", .9) for a in range(0, 360, 52)]; lathe([(.20, .02), (.10, .09), (0, .11)], 8, (*q, 0), "coalm", name="hearth coals", smooth=0); [log((q[0] + .22*C(a), q[1] + .22*Sn(a), .05), (q[0] + .03*C(a), q[1] + .03*Sn(a), .19), .030, .024, 5, "aplankd", "fire log") for a in (20, 95, 170, 245, 318)]; cookpot((q[0], q[1], .02), 1.02, .155, .40, 50); fire((q[0], q[1], .10), .42, 3, 7, .10, 12)
    group("Yard things"); hurdle((-1.90, .28), (-1.90, -.52), .0, .60, 3); wickers((1.60, .98, .02), .18, .27, ("flat", "leek"), 2); pot0((1.74, 1.42, .02), .46, lid=True); pot0((1.42, 1.66, .02), .36, "clayd"); log((.62, -1.68, .10), (1.02, -1.74, .10), .095, .090, 7, name="seat log")
    moss(.50, 3)
