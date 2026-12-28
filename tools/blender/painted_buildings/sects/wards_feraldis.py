"""The wards of Feraldis' four sects. As with Alanthor's, each is the sculpture of its sect's hall in small, cut in crystal: the drum of the Muster Yard, the basket of the Ash Pyre, the broken arch of the
Ruinworks, the block that hangs in the chains of the Chain Altar. What carries it is Feraldis': black stone and rusted iron, no timber and no gold. No animals, no figures."""
from wards import *
def fbase(m): base(m, "dstone", "rust", "fstone", "dstone")
def horn(P, w, m="dkiron", name="iron horn"):
    """A curved iron horn through the places P, w thick at each."""
    P = [V(p) for p in P]; [tube([a, b], [u, v], m, 6, name, 0) for a, b, u, v in zip(P, P[1:], w, w[1:])]
def warddrum(L=1):
    """A drum of crimson crystal lies on its side between two iron horns, bound with rusted hoops. When it beats, both its skins leap out and the hammers fall."""
    m = "drm"; fbase(m); c, r, h = V(0, 0, 1.86), .66, .86; T = at(tuple(c), 0, 90)                                     # its axis runs from front to back
    with group("Yoke"):
        for g in (-1, 1):
            block(.26, .56, .20, (g*.40, 0, Z-.02), 0, "fstone", .03, "yoke foot", back=True); horn([(g*.40, 0, Z+.10), (g*.70, 0, Z+.46), (g*.86, 0, c[2]), (g*.80, 0, c[2]+.60), (g*.58, 0, c[2]+1.04)], [.095, .10, .095, .065, .006]); tube([(g*(r+.02), 0, c[2]), (g*.90, 0, c[2])], .07, "rust", 8, "drum pin", 0)
    with group("Drum of war"):
        n = 8; o = lambda f, y: [V(c[0] + r*f*C(22.5+45*k), y, c[2] + r*f*S(22.5+45*k)) for k in range(n)]
        gem(o(.86, -h/2+.10) + o(1., -.12) + o(1., .12) + o(.86, h/2-.10), m, "drum body", None, ((V(0, 0, c[2]-.20), (.25, .1, 1)), (V(0, 0, c[2]+.22), (-.2, .15, 1))), "dmh", .009)
        for y in (-h/2+.13, h/2-.13): ring(None, r*.99, .085, "rust", 16, 6, at((0, y, c[2]), 0, 90), "drum hoop", smooth=0)
        for g in (-1, 1):
            with push((0, g, 0), .12): gem(o(.80, g*(h/2-.10)) + o(.70, g*(h/2+.03)), m, "drum skin", None, (), "h", .008); gem([V(q[0], g*(h/2+.035), q[2]) for q in o(.40, 0)] + [V(q[0], g*(h/2+.075), q[2]) for q in o(.30, 0)], m, "drum heart", None, (), "l")
    with group("Hammers"):
        for g in (-1, 1):
            with swing((g*.80, 0, c[2]+.62), (1, 0, 0), g*-9.): tube([(g*.80, 0, c[2]+.62), (g*.40, g*.70, c[2]+.74)], .035, "dkiron", 6, "hammer shaft", 0); cube((g*.34, g*.74, c[2]+.76), .20, m, Rz(30), "mh", .12, ((.2, .3, 1),), edge=.006)
    shine(tuple(c), m, 1.5)
def wardember(L=1):
    """Embers in black glass, heaped in a basket of six iron claws. When it breathes the claws open and the embers rise."""
    m = "emb"; fbase(m)
    with group("Claws"):
        for i in range(6):
            a = 30 + 60*i; p = lambda r, z: tuple(pc((0, 0), a, r, Z+z))
            with swing(p(.42, 0), (-S(a), C(a), 0), 9.): horn([p(.42, -.02), p(.66, .30), p(.74, .74), p(.60, 1.20), p(.36, 1.50)], [.085, .090, .075, .050, .005])
        ring((0, 0, Z+.06), .44, .075, "rust", 12, 6, None, "basket ring", smooth=0)
    with group("Embers"):
        gem([V(*pc((0, 0), 30*i, .40, Z+.02)[:2], Z+.02) for i in range(12)] + [V(*pc((0, 0), 60*i, .50, Z+.34)[:2], Z+.34) for i in range(6)] + [V(*pc((0, 0), 60*i+30, .26, Z+.62)[:2], Z+.62) for i in range(6)], m, "ember bed", None, ((V(0, 0, Z+.30), (.3, .1, 1)),), "dm", .008)
        with push((0, 0, 1), .16):
            prism((0, 0, Z+.40), 1.62, .26, m, 6, .46, .3, .80, 12, seed=8, wild=.10, tones="dmh", edge=.011)
            for i in range(5):
                a = 20 + 72*i; k = (.86, 1.12, .74, 1.02, .66)[i]; prism(tuple(pc((0, 0), a, .27, Z+.34)), k, .155, m, 5, .46, .2, .80, 31*i, (C(a)*.17, S(a)*.17), i, .10, tones=("dmh", "dmm")[i % 2], edge=.008)
    with group("Embers"):
        with moving("spin", (0, 0, 3.02), turn=22., bob=.07, beat=3.4): [prism(tuple(V(.26*C(120*i), .26*S(120*i), 2.86 + .10*i)), .24, .05, m, 4, .5, 1., .8, 0, seed=i, cut=(), tones="l") for i in range(3)]
    shine((0, 0, 1.7), m, 1.8)
def wardrust(L=1):
    """Two halves of an arch of rust-brown crystal lean apart; where it broke it is white-hot, and an iron jack holds it up. When it pulses the crack opens."""
    m = "rst"; fbase(m); zs = Z + .92; R0, R1 = .30, .72
    for g in (-1, 1):
        with group("Arch"), swing((g*.52, 0, Z), (0, 1, 0), g*7.):
            q = lambda x, z: [V(x, y, z) for y in (-.30, .30)]; gem(q(g*.27, Z-.01) + q(g*.77, Z-.01) + q(g*.31, zs) + q(g*.73, zs), m, "arch pier", None, ((V(g*.5, 0, Z+.34), (.3*g, .2, 1)),), "dm", .009)
            A = ((2, 31), (33, 60), (62, 84)) if g > 0 else ((2, 31), (33, 60), (62, 78))
            for k, (a0, a1) in enumerate(A): w = .30 - .015*k; gem([V(g*r*C(a), y, zs + .02 + r*1.12*S(a)) for r in (R0, R1 + .05*(k == 1)) for a in (a0, a1) for y in (-w, w)], m, "arch stone", None, (), ("m", "h", "m")[k], .009)
    with group("White seam"):
        for g, a in ((1, 85.), (-1, 79.)):
            with swing((g*.52, 0, Z), (0, 1, 0), g*7.): p = lambda r, y: V(g*r*C(a), y, zs + .02 + r*1.12*S(a)); [bar(p(R0+.05+.115*k, y), p(R0+.05+.115*(k+1), y2), .07, .045, m + "l", "white crack") for y, y2, k in ((-.20, -.10, 0), (-.10, -.22, 1), (-.22, -.12, 2), (.12, .20, 0), (.20, .08, 1), (.08, .18, 2))]
        prism((0, 0, zs+.62), .86, .085, m, 4, .5, 1., .8, 45, seed=3, tones="l", cut=())
    with group("Jack"):
        lathe([(.24, 0), (.22, .07), (.12, .13), (.11, .52), (.15, .55), (.15, .62)], 9, (0, 0, Z-.01), "rust", "jack foot", 0); tube([(0, 0, Z+.58), (0, 0, zs+.22)], .062, "steel", 8, "jack screw", 0); [lathe([(.062, 0), (.095, .025), (.062, .05)], 8, (0, 0, Z+.66+.085*i), "dkiron", "jack thread", 0) for i in range(5)]; box(.40, .40, .09, (0, 0, zs+.20), "dkiron", "jack head"); [box(.60, .72, .10, (g*.52, 0, Z+.40), "rust", "pier band") for g in (-1, 1)]
    shine((0, 0, zs+.95), m, 1.4)
def chain(a, b, m="dkiron", size=.17):
    """Links from a to b, each across the one before."""
    a, b = V(a), V(b); d = b-a; L_ = np.linalg.norm(d); d = d/L_; n = max(2, round(L_/(size*.72))); s = unit(np.cross(d, V(0, 0, 1))); u = np.cross(d, s)
    for i in range(n): c = a + d*L_*(i+.5)/n; w = (s if i % 2 else u)*size*.30; e = d*size*.50; [bar(p, q, .036, None, m, "chain link") for p, q in ((c-e-w, c+e-w), (c+e-w, c+e+w), (c+e+w, c-e+w), (c-e+w, c-e-w))]
def wardgrudge(L=1):
    """A block of bone-pale crystal hangs in chains between four black pylons and pulls at all of them. When it pulses it rears up, and the pylons bend to it."""
    m = "grd"; fbase(m); c = V(0, 0, 1.98)
    for i in range(4):
        a = 45 + 90*i; u = V(C(a), S(a), 0); s = (-S(a), C(a), 0); tip = u*.98 + V(0, 0, Z+(1.72, 1.50, 1.86, 1.60)[i])
        with group("Pylons"), swing(tuple(u*.60 + V(0, 0, Z)), s, -6.):
            q = lambda k, w, z: [u*k + V(*s)*g*w + u*h_*w + V(0, 0, z) for g in (-1, 1) for h_ in (-1, 1)]; pylon(q(.58, .135, Z-.02) + q(.80, .10, Z+.86)); horn([u*.80 + V(0, 0, Z+.80), u*.93 + V(0, 0, Z+1.10), u*1.0 + V(0, 0, tip[2]-.28), tip - u*.22], [.075, .070, .050, .006])
            bar(u*.66 + V(*s)*-.17 + V(0, 0, Z+.36), u*.66 + V(*s)*.17 + V(0, 0, Z+.36), .30, .08, "rust", "pylon band", (0, 0, 1))
        with group("Chains"): chain(u*.96 + V(0, 0, Z+1.10), u*.33 + V(0, 0, c[2]+(.10 if i % 2 else -.16)))
    with group("Hanging crystal"), push((0, 0, 1), .14):
        k = lambda r, z, t: [V(r*C(t+90*i), r*S(t+90*i), c[2]+z) for i in range(4)]; gem(k(.30, -.52, 0) + k(.47, -.18, 45) + k(.50, .20, 45) + k(.24, .72, 0) + [V(0, 0, c[2]-.98), V(0, 0, c[2]+1.10)], m, "hanging block", None, ((V(0, 0, c[2]-.22), (.3, .2, 1)), (V(0, 0, c[2]+.26), (-.35, .15, 1))), "dmh", .011)
        ring((0, 0, c[2]), .47, .06, "rust", 4, 6, Tm((0, 0, c[2])) @ Rz(45), "block band", smooth=0); [gem([V(C(a)*.36 + -S(a)*x*.05 + C(a)*y, S(a)*.36 + C(a)*x*.05 + S(a)*y, c[2] + z) for x, z in ((0, -.17), (1, 0), (0, .17), (-1, 0)) for y in (0, .025)], m, "grudge", None, (), "l") for a in (0, 90, 180, 270)]
    shine(tuple(c), m, 1.3)
def pylon(P): W, F, _ = body(P); return obj(W.astype(float), F.tolist(), "fstone", "pylon", 0)
