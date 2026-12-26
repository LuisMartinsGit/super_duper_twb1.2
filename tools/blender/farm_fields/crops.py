# crops.py : what grows on a Farm's field. Every plant stands on its own foot at (0, 0), metres, z up; the game sets out hundreds of them in rows along x.
# Few and heavy parts: a match looks at them from forty metres. The parts are those of the resource nodes (../resource_nodes/geo.py, kits.py), and where a
# land's supplies are something one sows, they grow here too.
# How a plant grows is kept with every part: `joint` = where it hangs on the plant, `late` = when it begins to come (0 as it is sown .. 1 ripe).
# far = the same plant, part for part, out of a quarter of the triangles: what is drawn once the camera has pulled away.
import sys, os; sys.path.insert(0, os.environ.get('TWB_NODES') or os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'resource_nodes'))
from kits import *
P_CORN, P_CABBAGE = 16, 17                                             # leaf colours of our own, on from kits.py
C, S = math.cos, math.sin


def grows(m, k, at, late):
    """The parts made since the k-th hang at `at` and come at `late`."""
    for c in m.comps[k:]: c['joint'] = np.asarray(at, float); c['late'] = late


def own(r): return dict(tone=float(r.random()), rnd=float(r.random()))      # how light a part is painted: the same near and far


def corn(m, rng, far, ears=5, h=.84):
    """A handful of corn: the stalks as one bundle, heavy ears nodding out of it, a blade or two."""
    k = len(m.comps); q = rng.random()*TAU; foot = [(.066, -.06), (.080, .10), (.108, .34), (.148, h*.68), (.118, h*.79)]
    lathe(m, [foot[0], foot[3], foot[4]] if far else foot, STRAW, seg=5 if far else 8, wobble=.07, rng=rng, pal=P_CORN, cap=False, scale=(1.05, .95, 1), **own(rng)); grows(m, k, (0, 0, 0), 0.)
    for i in range(ears):
        a = q + i*TAU/max(1, ears-1) + rng.normal(0, .22) if i else 0.; r = 0. if not i else rng.uniform(.085, .125); H = h*(rng.uniform(1.00, 1.10) if not i else rng.uniform(.72, .96)); out = 0. if not i else rng.uniform(.30, .60)
        b = np.array([C(a)*r, S(a)*r, H*.74]); d = unit(np.array([C(a)*out, S(a)*out, 1.])); t = b + d*(H*.22); ph = np.random.default_rng(int(rng.integers(1 << 30))); f = unit(d + np.array([C(a)*.70, S(a)*.70, -.16])*(i > 0) + rng.normal(0, .10, 3)); L = rng.uniform(.29, .36)
        if not far: k = len(m.comps); tube(m, [b, t], [.022, .018], STRAW, 4, cap=False, rng=ph, pal=P_WHEAT); grows(m, k, (b[0]*.5, b[1]*.5, .0), .10)
        k = len(m.comps); lathe(m, [(.02, -.04), (.072, L*.36), (0, L)] if far else [(.014, -.02), (.060, L*.20), (.068, L*.47), (.045, L*.78), (0, L)], STRAW, at=t, R=frame_to(f), seg=4 if far else 6, rng=ph, wobble=.04, pal=P_SEED, cap=False, **own(ph)); grows(m, k, t, .42)
    for i in range(3):
        a = q + 1.1 + i*2.2 + rng.normal(0, .3); b = np.array([C(a)*.07, S(a)*.07, h*rng.uniform(.18, .40)]); l = .46*rng.uniform(.85, 1.15)
        if not far: k = len(m.comps); leaf(m, b, [C(a)*.75, S(a)*.75, .95], [-S(a), C(a), 0], l, .066, STRAW, 3, 1.55, .25, 'spear', pal=P_WHEAT); grows(m, k, (0, 0, 0), .05)


def sorghum1(m, rng, far, h=1.06):
    """The savannah's: canes in broad blades that arch over, a red head on each as heavy as a fist."""
    q = rng.random()*TAU; n = 2
    for i in range(n):
        a = q + i*math.pi + rng.normal(0, .3); l = rng.uniform(.06, .18); H = h*(1.05 if i == 0 else .84)*rng.uniform(.94, 1.06); b = np.array([C(a)*.085, S(a)*.085, 0]); d = unit(np.array([C(a)*S(l), S(a)*S(l), C(l)])); top = b + d*H; k = len(m.comps); ph = np.random.default_rng(int(rng.integers(1 << 30))); f = d + [C(a)*.40 + rng.normal(0, .16), S(a)*.40 + rng.normal(0, .16), 0]
        tube(m, [b - [0, 0, .06], top] if far else [b - [0, 0, .06], b + d*H*.5, top], [.034, .020] if far else [.034, .028, .020], STRAW, 3 if far else 5, cap=False, rng=np.random.default_rng(5), pal=P_SORGHUM, **own(ph)); grows(m, k, (0, 0, 0), 0.); k = len(m.comps)
        lathe(m, [(.03, -.04), (.104, .18), (0, .47)] if far else [(.02, -.02), (.070, .06), (.098, .17), (.080, .30), (.040, .42), (0, .47)], STRAW, at=top - d*.05, R=frame_to(f), seg=4 if far else 6, wobble=.09, rng=np.random.default_rng(6), pal=P_SEED, cap=False, **own(ph)); grows(m, k, top - d*.05, .42)
        for j in range(5):
            g = a + .5 + j*2.35 + rng.normal(0, .3); p = b + d*H*(.08 + .155*j); l = .72*rng.uniform(.88, 1.10)*(1 - .09*j); o = own(rng)
            if not far or j % 2 == 1: k = len(m.comps); leaf(m, p, [C(g)*.82, S(g)*.82, .85], [-S(g), C(g), 0], l, .135*(1.35 if far else 1), STRAW, 2 if far else 3, 1.9, .28, 'spear', pal=P_SORGHUM, **o); grows(m, k, (p[0]*.6, p[1]*.6, 0), .02)


def cabbage(m, rng, far, r=.25):
    """A head as big as a helmet in a ruff of blue-green leaves."""
    k = len(m.comps); ph = np.random.default_rng(int(rng.integers(1 << 30))); ball(m, (0, 0, r*.86), r*(.90 if far else .80), LEAF, seg=6 if far else 10, rings=4 if far else 6, scale=(1, 1, .92), rng=ph, wobble=.05, pal=P_CABBAGE, tone=.80, rnd=float(ph.random()), kind=1); grows(m, k, (0, 0, .02), .25); q = rng.random()*TAU
    for ring, (n, l, w, up, o) in enumerate(((6, 1.62, 1.42, .55, .30), (5, 1.22, 1.24, 1.30, .42))):
        for i in range(n):
            a = q + (i + ring*.5)*TAU/n + rng.normal(0, .10); s = r*rng.uniform(.90, 1.10)*(1.08 if far else 1.); t = own(rng)
            if not far or ring == 0: k = len(m.comps); leaf(m, [C(a)*r*o, S(a)*r*o, .02 + .05*ring], [C(a), S(a), up], [-S(a), C(a), 0], s*l, s*w, LEAF, 2 if far else 3, 1.05 if not ring else -.55, .30, (.50, 1.0, .56) if far else (.42, .96, 1.0, .46), pal=P_CABBAGE, **t); grows(m, k, (0, 0, 0), .0)


def creeping(m, rng, far, fruit, pal, leaves=9, size=.36, r=.46, up=.16):
    """Broad cut leaves on the ground with the fruit between them, longer along the row (x) than across it."""
    F = [(x, y, q) for x, y, q in fruit]; q0 = rng.random()*TAU
    for i in range(leaves):
        a = q0 + i*2.39996 + rng.normal(0, .25); g = r*math.sqrt((i + .5)/leaves); s = size*rng.uniform(.80, 1.18); p = np.array([C(a)*g*1.12, S(a)*g*.62, up*rng.uniform(.5, 1.25)])
        for f in F:
            v = p[:2] - np.asarray(f[:2]); l = np.linalg.norm(v)
            if l < f[2]*1.05: p[:2] = np.asarray(f[:2]) + v/max(l, 1e-6)*f[2]*1.12; p[2] = f[2]*rng.uniform(.5, 1.0)
        b = math.atan2(S(a)*.55, C(a)) + rng.normal(0, .4); k = len(m.comps); d = [C(b), S(b), rng.uniform(.0, .30)]; n = [C(b)*.25 + rng.normal(0, .15), S(b)*.25 + rng.normal(0, .15), 1.0]; ph = np.random.default_rng(int(rng.integers(1 << 30))); o = rng.uniform(.25, .50); t = own(rng)
        if far: leaf4(m, p, d, n, s*1.05, s*1.05, pal=pal, droop=o*.6, **t)
        else: lobed(m, ph, p, d, n, s, pal=pal, droop=o, **t)
        grows(m, k, (p[0]*.4, p[1]*.4, 0), .02 + .20*i/leaves)


def pair(rng, big, small, two, way):
    """One fruit, or a big and a small one beside each other along the row."""
    F = [(-way*.13*two + rng.normal(0, .02), rng.normal(0, .03), big*rng.uniform(.92, 1.08))]
    if two: F.append((way*rng.uniform(.27, .32), rng.normal(0, .07), small*rng.uniform(.9, 1.1)))
    return F


def melonplant(m, rng, far, two=True, way=1):
    F = pair(rng, .235, .165, two, way)
    for x, y, q in F: k = len(m.comps); R = tilt(rng.uniform(.4, 1.3), rng.random()*TAU); ball(m, (x, y, q*.72), q, seg=6 if far else 11, rings=4 if far else 7, scale=(1, 1, .90), R=R, rng=np.random.default_rng(1), pal=F_MELON, **own(rng)); grows(m, k, (x, y, .02), .40)
    creeping(m, rng, far, F, P_VINE, 9, .36)


def pumpkin(m, rng, far, two=True, way=1):
    F = pair(rng, .255, .175, two, way)
    for x, y, r in F:
        k = len(m.comps); ball(m, (x, y, .02+r*.62), r, seg=7 if far else 16, rings=4 if far else 6, scale=(1, 1, .78), rng=np.random.default_rng(2), pal=F_GOURD, ribs=0 if far else 8, rib=.085, **own(rng)); a = rng.random()*TAU
        if not far: tube(m, [(x, y, .02+r*1.28), (x+C(a)*.12*r, y+S(a)*.12*r, .02+r*1.60), (x+C(a)*.44*r, y+S(a)*.44*r, .02+r*1.80)], [.19*r, .13*r, .10*r], LEAF, 5, rng=np.random.default_rng(3), pal=P_GOURDLEAF)
        grows(m, k, (x, y, .02), .40)
    creeping(m, rng, far, F, P_GOURDLEAF, 9, .39)


def vine(m, rng, far, fruit=5):
    """The Hollow's: a crooked stem, a low dome of leaves, golden bunches hanging out from under it."""
    q = rng.random()*TAU; g = np.random.default_rng(4)
    if not far: k = len(m.comps); tube(m, [(0, 0, -.06), (.04, .02, .16), (-.02, .05, .32)], [.055, .045, .032], WOOD, 6, wobble=.12, rng=g, cap=False); grows(m, k, (0, 0, 0), 0.)
    k = len(m.comps); ball(m, (0, 0, .30), 1., LEAF, seg=5 if far else 7, rings=3 if far else 4, scale=(.22, .20, .16), rng=g, pal=P_ASHVINE, tone=0., heart=True); q1 = rng.random()*TAU; n = 16
    for i in range(n):                                                                         # leaves like shingles, from the crown down to the skirt
        u = (i+.5)/n; a = q1 + i*2.39996 + rng.normal(0, .15); e = u*1.75; p = np.array([C(a)*S(e)*.30*1.06, S(a)*S(e)*.30*.74, .30 + C(e)*.22]); d = np.array([C(a)*(.55+S(e)*.6), S(a)*(.55+S(e)*.6), .30-u*.95]); nn = [C(a)*S(e)*.8 + rng.normal(0, .15), S(a)*S(e)*.8 + rng.normal(0, .15), .55 + C(e)]; s = .31*rng.uniform(.85, 1.15); o = rng.uniform(.25, .50); ph = np.random.default_rng(int(rng.integers(1 << 30))); t = own(rng)
        if far: leaf4(m, p, d, nn, s*1.10, s*1.10, pal=P_ASHVINE, droop=o*.6, **t)
        else: lobed(m, ph, p, d, nn, s, pal=P_ASHVINE, droop=o, **t)
    grows(m, k, (0, 0, .14), .05)
    for i in range(fruit+2):
        low = i < fruit; a = q + (i*TAU/fruit if low else 1. + i*2.7) + rng.normal(0, .15); z = rng.uniform(1.02, 1.24); at = np.array([C(a)*.42, S(a)*.32, .37]) if low else np.array([C(a)*.19, S(a)*.18, .60]); k = len(m.comps)
        lathe(m, [(0, -.27*z), (.104*z, -.13*z), (0, 0)] if far else [(0, -.27*z), (.056*z, -.225*z), (.102*z, -.14*z), (.094*z, -.05*z), (0, 0)], FRUIT, at=at, R=tilt(.34, a) if low else tilt(1.05, a+math.pi), seg=4 if far else 6, wobble=.12, rng=np.random.default_rng(int(rng.integers(1 << 30))), pal=F_GOLD, cap=False, **own(rng)); grows(m, k, at, .45)


FIELD = {'yiel': (sorghum1, melonplant), 'forest': (corn, cabbage), 'citadel': (corn, pumpkin), 'hollow': (corn, vine)}      # land: what stands tall, what lies low
WHICH, VERSIONS = ('Tall', 'Low'), 3


def plants(land, seed=0):
    """[(name, model)] : Tall A, B, C, Low A, B, C, and the same from afar."""
    out = []
    for far in (False, True):
        for which, f in zip(WHICH, FIELD[land]):
            for v in range(VERSIONS):
                m = Model(hash_seed(land, which, v, seed)); more = ((5, 4, 6)[v],) if f is corn else ((True, 1), (True, -1), (False, 1))[v] if f in (melonplant, pumpkin) else (); f(m, np.random.default_rng(hash_seed(land, which, v, seed, 'grown')), far, *more); m.name = '%s %s%s' % (which, 'ABC'[v], ' far' if far else ''); out.append((m.name, m))
                if far:
                    for c in m.comps: c['dens'] = .50                                # seen from afar: half as fine a picture will do
    return out


def tris(m): return sum(len(f)-2 for f in m.arrays()[1])


if __name__ == '__main__':
    for l in FIELD: print(l, [(n, tris(m)) for n, m in plants(l)])
