"""The Reliquary, hall of the Sect of Antiquity (8 x 8 m): what has been is kept. Over the vault stands a column of square blue plates, a page for every age. They turn against
each other, the higher the further, wind up, stand straight one over the other for a moment and wind up the other way."""
from halls import *
W, H = 2.55, 2.42
def stele(x, y, rz, s=1.):
    """A slab of crystal with the marks of a count on it."""
    with place(at((x, y, .06), rz)):
        block(.60*s, .60*s, .22*s, (0, 0, 0), 0, "ashlar", .035, "stele foot", back=True); box(.50*s, .50*s, .05*s, (0, 0, .22*s), "gold", "stele line")
        gem([(a*.20*s, b*.085*s, .25*s) for a in (-1, 1) for b in (-1, 1)] + [(a*.20*s, b*.085*s, 1.72*s) for a in (-1,) for b in (-1, 1)] + [(.20*s, b*.085*s, 1.44*s) for b in (-1, 1)] + [(-.10*s, b*.06*s, 1.88*s) for b in (-1, 1)], "ant", "stele", None, ((V(0, 0, .8*s), (.8, 0, 1)), (V(0, 0, 1.35*s), (-.6, 0, 1))), "dmh", .009)
        [bar((-.12*s, -.092*s, z*s), (l*s, -.092*s, z*s), .045*s, .03, "antl", "stele mark", (0, 1, 0)) for z, l in ((.52, .12), (.70, .02), (.88, .12), (1.06, .06), (1.24, .12))]
def pages():
    z = drum(1.82, H+.95); n = 9
    with group("Turntable"): lathe([(1.86, 0), (1.80, .06)], 24, (0, 0, z-.02), "dkiron", "turntable seat", 0)
    for i in range(n):
        r, h, a = 1.66 - .122*i, .385 - .010*i, 12.5*i
        with group("Page %d" % (i+1)):
            cyl(r*.80, .16, (0, 0, z-.02), "antl", 12, "page light", smooth=0)
            with moving("rock", (0, 0, z), (0, 0, 1), 58., math.radians(a)):
                if i == 0: disc(Tm((0, 0, z+.10)), 1.74, 1.30, .11, "gold", 30, .10, name="turntable gear")
                plate((0, 0, z+.12), h, r, "ant", a, .30, .035, ("dm", "mh")[i % 2], slant=(.9, .4, 1), edge=.011)
                if i in (3, 6): [box(.26, .08, h*.62, (0, -r-.01, z+.12+h*.19), "gold", "page clasp", T=Rz(a + 90*k)) for k in range(4)]
        z += h + .12
    with group("Newest page"):
        lathe([(.34, 0), (.24, .10), (.17, .12)], 8, (0, 0, z-.01), "gold", "crown seat", 0)
        with moving("spin", (0, 0, z+.75), turn=18., bob=.06, beat=6.): prism((0, 0, z+.20), 1.28, .24, "ant", 6, .46, 1., .95, 10, seed=3, wild=.05, edge=.010, tones="mhh")
    shine((0, 0, z+.8), "ant", 2.2, 5.4)
def reliquary(L=1):
    court("ant"); vault(W, H, 3.02, .76, 1.93, windows=((1, -1.55), (1, 1.55), (3, -1.55), (3, 1.55), (2, 0))); portal(W, "ant"); banners(W, H-.10, (-1.78, 1.78)); pages()
    with group("Steles"): stele(-3.36, -3.36, -45); stele(3.36, -3.36, 45); stele(3.36, 3.36, 135, .92); stele(-3.36, 3.36, -135, .92)
    with group("Lanterns"): [lantern((g*1.07, -W-.36, H+.12), .44, .12, .9) for g in (-1, 1)]
    [shine((x, y, 4.4), "ant", 1.1, 4.) for x, y in ((-2.3, -2.3), (2.3, -2.3), (2.3, 2.3), (-2.3, 2.3))]
