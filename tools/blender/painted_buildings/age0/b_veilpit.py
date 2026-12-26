"""Veilstone Mine, 4 x 4 m: the crystals stand open to the match camera, and nobody touches them from the ground. A thatched loft in one corner, a long sweep in the other: a pole on a forked trunk with a great stone on its tail, that plucks the cut crystals out of the cluster in a net.
Everything on the ground keeps to the corners, which is all that sixteen versions of the node at any angle leave free."""
from dug0 import *
from reg0 import building
def net0(p, r=.30, h=.62, seed=0):
    """Rope net with cut crystals in it; p = where it hangs from."""
    x, y, z = p; c = (x, y, z-h); [tube([V((x, y, z)), pc(c, a, r*.72, c[2]+r*.95), pc(c, a+20*g, r*.98, c[2]+.02), pc(c, a+46*g, r*.55, c[2]-r*.62), V((x, y, c[2]-r*.80))], .015, "arope", 4, "sling rope", cap=False, smooth=0) for a in range(0, 360, 90) for g in (-1, 1)]
    [cut0(V((x + dx, y + dy, c[2]-r*.72)), d, L, q, seed+i) for i, (dx, dy, d, L, q) in enumerate(((0, 0, (.10, -.05, 1), .78, .165), (.10, .05, (.45, .2, 1), .50, .115), (-.10, -.02, (-.5, -.2, 1), .48, .115), (-.02, -.10, (-.1, -.6, 1), .44, .105)))]
@building("veilpit", "Veilstone Mine", 2, 2, 1.75, "4 x 4 m")
def veilpit():
    hollow0(seed=51); zd = 1.92; P3 = ((-1.84, 1.84), (-1.84, .56), (-.56, 1.84)); c = (-1.085, 1.085)
    group("Old stones"); [oldstone(w, w*.94, h, (x, y, -.14), 11+i, 25*i+8, chips=3, taper=.86, name="foot stone") for i, (x, y, w, h) in enumerate(((-1.72, 1.72, .52, .46), (1.62, -1.62, .60, .50), (-1.70, -1.70, .46, .40)))]
    group("Loft posts"); [trunk((x, y, -.06), (x*.98, y*.98, 3.04), .092, .080, 7, name="loft post", ends=(0, 0)) for x, y in P3]
    group("Loft floor"); A, B, C_ = (-1.96, .30), (-.30, 1.96), (-1.96, 1.96); [trunk((*p, zd-.12), (*q, zd-.12), .078, .070, 7, name="floor beam") for p, q in (((-1.86, .28), (-1.86, 1.96)), ((-1.96, 1.86), (-.28, 1.86)), ((-1.93, .42), (-.42, 1.93)))]
    n = 5
    for i in range(n):                                                      # planks along the open edge, shorter towards the corner
        t0, t1 = i/n, (i+.93)/n; q = [V((*A, zd)).lerp(V((*C_, zd)), t0), V((*B, zd)).lerp(V((*C_, zd)), t0), V((*B, zd)).lerp(V((*C_, zd)), t1), V((*A, zd)).lerp(V((*C_, zd)), t1)]; grain(obj("deck plank", [p - V((0, 0, .075)) for p in q] + q, [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], "aplank" if i % 2 else "aplankd", 0), (1, 1, 0))
    [log(V((*A, zd+h)) + V((.02, .02, 0)), V((*B, zd+h)) + V((-.02, -.02, 0)), .030, n=5, m="apole", name="hand rail") for h in (.34, .66)]
    group("Thatch"); P = eyebrow(c, .885, 3.04, .07, 4.16, 270, 0, 25, 0, .05, (0, 0), .03, 8, sq=6.0); W = (2*math.pi*.82, 1.40); [log((*p, 3.02), (*q, 3.02), .046, n=6, name="roof log") for p, q in (((-1.80, .30), (-1.80, 1.90)), ((-1.90, 1.80), (-.30, 1.80)), ((-1.90, .42), (-.30, .42)), ((-.42, .30), (-.42, 1.90)))]; [log((c[0]+g*.60, c[1]+h*.60, 3.04), (c[0]+g*.07, c[1]+h*.07, 3.98), .032, n=5, name="rafter") for g in (-1, 1) for h in (-1, 1)]
    straw(P, W, 32, 5, .095, 8, closed=True, wild=.045, eave=.10); roll0([P(k/16, .0)[0] + P(k/16, 0)[1]*.02 - V((0, 0, .02)) for k in range(17)], .042, 5, "thatchm", .5, "eave roll", 26); top = V((c[0], c[1], 4.05)); lathe([(.19, -.06), (.16, .06), (.09, .16), (.12, .27), (.18, .34)], 8, tuple(top), "thatchm", name="straw knot", smooth=0); torus(tuple(top + V((0, 0, .17))), .105, .016, None, "arope", 8, 4, name="knot tie")
    group("Roof patches"); patch0(P, .72, .42, .66, .60, W, 1, .094, "pcl0p", turn=4); patch0(P, .53, .50, .54, .52, W, 2, .052, "ahide", turn=-10); patch0(P, .20, .52, .6, .56, W, 3, .022, "pcl0p", turn=6)
    group("Bench"); oldstone(.62, .40, .30, (-1.36, 1.36, zd), 61, 45, chips=2, name="bench slab"); [cut0((x, y, zd+.28), d, L, r, 80+i) for i, (x, y, d, L, r) in enumerate(((-1.50, 1.24, (.9, .5, .35), .46, .10), (-1.26, 1.44, (.2, .3, 1), .40, .10), (-1.42, 1.42, (-.4, -.2, 1), .34, .09)))]; lamp((-1.20, 1.20, zd+.70), "veil", 16)
    group("Ladder"); ladder0((.66, 1.88, .02), (-.20, 1.88, zd+.56), .36, (0, 1, .02))
    group("Sweep post"); m = V((1.50, -1.50, 0)); trunk((1.60, -1.60, .24), (1.46, -1.46, 3.00), .120, .100, 8, name="sweep post", ends=(0, 0)); f = V((1.46, -1.46, 3.00)); s = V((1, 1, 0)).normalized(); [log(f - V((0, 0, .18)), f + s*g*.24 + V((0, 0, .34)), .070, .052, 6, name="fork") for g in (-1, 1)]; [log((x, y, -.03), (1.52, -1.52, 1.34), .056, .050, 6, name="prop") for x, y in ((1.88, -1.12), (1.12, -1.88))]
    group("Sweep"); a, b = V((1.86, -1.86, 2.60)), V((.06, -.06, 4.92)); trunk(a, b, .092, .052, 8, name="sweep pole", ends=(1, 1)); g0 = a.lerp(b, .225); lash(g0, (b-a), .10, .22, 7, 3); slung0(.64, .60, .74, (1.66, -1.66, 1.18), (1.78, -1.78, 2.42), 51, 20); rope0((1.79, -1.79, 2.40), a.lerp(b, .04), 0, .024)
    group("Net"); t = a.lerp(b, .97); fort.mover("net", ["Net"], "rock", tuple(t), (1, .6, 0), tilt=.075, beat=4.6); rope0(t, (t.x, t.y, 4.44), 0, .020); net0((t.x, t.y, 4.46), .27, .52, 60)
    group("Flag"); log((1.88, -1.22, -.05), (1.88, -1.22, 4.42), .060, .042, 6, "apole", "banner pole"); mark((1.88, -1.60, 4.30), (0, -1, 0), .52, 1.16, 4)
    group("Banners"); mark((-1.935, 1.16, zd-.10), (0, -1, 0), .60, 1.0, 3); mark((-1.16, .98, zd-.08), (1, 1, 0), .60, .74, 5)
    group("Cut crystals"); tub0((-1.62, -1.62, .22), .28, .34, (), 5); [cut0((-1.62 + x, -1.62 + y, .42), d, L, r, 70+i) for i, (x, y, d, L, r) in enumerate(((0, 0, (.1, -.1, 1), .54, .105), (.10, -.06, (.6, -.3, 1), .42, .085), (-.10, .04, (-.6, .2, 1), .44, .085), (.02, .12, (.1, .7, 1), .36, .08)))]
