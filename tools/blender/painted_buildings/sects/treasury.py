"""The Treasury of the Sect of Prosperity (8 x 8 m): work that has time enough grows of itself. On a strongroom with a round steel door stand golden cubes grown into one
another, as pyrite does it; the smallest has come free and turns above them."""
from halls import *
W, H = 2.60, 2.30
def strongdoor():
    y = -W; r = 1.02; c = (0, y-.02, 1.20)
    with group("Portal"):
        [block(.42, .56, 2.36, (g*1.28, y+.10, .06), 0, "wstone", .05, "door jamb", back=True) for g in (-1, 1)]; box(2.20, .16, 2.30, (0, y+.22, .06), "dkiron", "door wall"); [block(1.9-.3*i, .34, .11, (0, y-.52+.26*i, .05+.10*i), 0, "stone2", .03, "door step", back=True) for i in range(2)]
    with group("Strongroom door"):
        T = at(c, 0, 90); lathe([(r+.16, -.22), (r+.16, .02), (r+.06, .06), (r-.02, .06)], 20, m="dkiron", T=T, name="door ring", smooth=0); disc(T @ Tm((0, 0, .06)), r+.10, r-.06, .10, "gold", 24, .10, name="door gear"); lathe([(r-.08, -.10), (r-.08, .08), (r-.20, .13), (r-.20, .10), (.44, .10), (.44, .16), (0, .16)], 20, m="steel", T=T, name="strong door", smooth=0)
        for i in range(10): a = 36*i + 18; bar(ap(T, (.50*C(a), .50*S(a), .135)), ap(T, ((r-.02)*C(a), (r-.02)*S(a), .135)), .105, .09, "gold", "door bolt", T[:3, 2])
        with moving("rock", tuple(ap(T, (0, 0, .2))), (0, -1, 0), 14., .85):
            ring(None, .46, .055, "gold", 18, 6, T @ Tm((0, 0, .27)), "door wheel"); [bar(ap(T, (.44*C(a), .44*S(a), .27)), ap(T, (0, 0, .27)), .085, None, "gold", "wheel spoke", T[:3, 2]) for a in (90, 210, 330)]; lathe([(.17, .15), (.17, .32), (.10, .37)], 8, m="gold", T=T, name="wheel hub", smooth=0); gem([V(.10*C(45*k), .10*S(45*k), .36) for k in range(8)] + [V(0, 0, .46)], "pros", "hub stone", T, tones="l")
def cubes():
    from wards import cluster
    z = drum(1.66, H+.86, t=.42); up = lambda t: (Rz(t) @ Rx(35.264) @ Ry(45)); J = up(20); f = lambda q: (J[:3, :3] @ q)
    with group("Cube seat"):
        lathe([(1.18, 0), (1.18, .16), (.86, .42), (.70, .42)], 12, (0, 0, z-.01), "gold", "cube seat", 0); lathe([(1.36, 0), (1.36, .12)], 12, (0, 0, z-.02), "dkiron", "seat ring", 0)
        for i in range(4): a = 45 + 90*i; tube(spline([pc((0, 0), a, 1.30, z), pc((0, 0), a, 1.52, z+.55), pc((0, 0), a, 1.26, z+1.12)], 6), [.13]*4 + [.10, .08, .04], "gold", 6, "seat claw", 0)
    with group("Cubes"):
        s = 2.52; c = V(0, 0, z + .16 + s*math.sqrt(3)/2); A = sorted([V(x, y, q) for x in (-1, 1) for y in (-1, 1) for q in (-1, 1)], key=lambda q: -f(q)[2]); T, a, low = A[0], sorted(A[1:4], key=lambda q: f(q) @ V(-.7, -.7, 0)), sorted(A[4:7], key=lambda q: f(q) @ V(-.7, -.7, 0))
        cluster(c, s, "pros", J, [(T*.80, .54, "mh"), (a[2]*.88, .48, "mh"), (a[0]*.96, .30, "h"), (a[1]*.92, .37, "mh"), ((a[2]+T)*.62, .29, "h"), (low[2]*.88, .33, "dm"), (low[0]*.90, .24, "dm"), ((low[1]+a[1])*.50, .22, "mh"), (T*.80 + V(.52, .10, .0)*T, .20, "h"), (a[2]*.88 + (a[2]-T)*.24, .19, "h"), ((T+a[1])*.52, .16, "h"), ((a[0]+low[1])*.50, .15, "mh"), (low[2]*1.18, .15, "dm")], .015)
    with group("Free cube"):
        q = min(9.82, c[2] + s*1.10 + .62)
        with moving("spin", (0, 0, q), turn=11., bob=.09, beat=5.): cube((0, 0, q), .62, "pros", up(0), "mh", .10, ((.2, .3, 1),), edge=.014)
    shine((-1.6, -1.6, z+.9), "pros", 1.6, 5.); shine((1.6, -1.6, z+.9), "pros", 1.2, 5.); shine((0, 0, q-.7), "pros", 1.5, 5.)
def growth(x, y, rz, s=1.):
    """Small cubes that have come up through the paving."""
    from wards import cluster
    R = Rz(rz) @ Rx(18) @ Ry(-12)
    with group("Young cubes"): cluster((x, y, .06+.26*s), .62*s, "pros", R, [((.9, -.8, .5), .52, "mh"), ((-.8, .9, .1), .44, "dm"), ((-.7, -.9, .9), .30, "h")])
def treasury(L=1):
    court("pros", 13); vault(W, H, 3.02, .70, 1.77, door=2.1, top=2.30, windows=((1, -1.6), (1, 1.6), (3, -1.6), (3, 1.6), (2, 0)), seed=23); strongdoor(); cubes(); growth(-3.38, -3.38, 20); growth(3.38, -3.38, 70, .85); growth(3.42, 3.36, 40, .8)
    with group("Banners"): [banner((x, -W-.17, H-.05), (1, 0, 0), .50, 1.30) for x in (-2.02, 2.02)]
    with group("Lanterns"): [lantern((g*1.36, -W-.36, H+.10), .44, .12, .9) for g in (-1, 1)]
    with group("Flags"): flagpole((-3.60, 3.60, .06), 5.0, -45, .54, 1.30)
