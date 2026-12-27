"""What the last buildings of Feraldis share: great swords, iron claws, rings of black stone, bellows, screens of iron stakes. Black stone and rusted metal (age0/skin_fe.py)."""
from kit_eco import *
from kit_tv import crystal
def curve(P, n): return [spline(P, i/n) for i in range(n+1)]
def claw(P, r0, n=12, m="firon", name="iron claw", bands=(3, 7), k=8, thin=.85, up=(0, 0, 1)):
    """A curved arm of iron that runs out to a point, hooped where it bears."""
    W = curve(P, n); r = [r0*(1-i/n)**thin + .012 for i in range(n+1)]; RAW["tube"](W, r, m, k, name, smooth=30, up=up); [RAW["tube"]([W[i], W[i+1]], [r[i]*1.16, r[i+1]*1.18], "rust", k, name + " band", smooth=0, up=up) for i in bands]; return W
def sword(p, h, rz=0, rx=0, ry=0, name="great sword"):
    """A sword as tall as a house, driven upright into the stone. p = where its blade goes in."""
    M_ = ctx["T"]; ctx["T"] = M_ @ at(p, rz=rz, rx=rx, ry=ry); w, t, zb = h*.088, h*.034, h*.70; v = [(x*w*k, y*t, z) for z, k in ((0, .80), (zb, 1.0)) for x, y in ((-1, 0), (0, -1), (1, 0), (0, 1))]
    grain(obj(name + " blade", v, [(3, 2, 1, 0), (4, 5, 6, 7)] + [(i, (i+1) % 4, 4+(i+1) % 4, 4+i) for i in range(4)], "fsteel", 0), (0, 0, 1)); RAW["bar"]((-w*2.2, 0, zb+.02), (w*2.2, 0, zb+.02), h*.062, h*.062, "rust", name + " guard", (0, 0, 1)); [spike5((g*w*2.1, 0, zb+.02), (g, 0, -.5), h*.065, h*.026) for g in (-1, 1)]
    RAW["tube"]([(0, 0, zb), (0, 0, h*.93)], [h*.026, h*.021], "hided", 7, name + " grip", smooth=30); RAW["lathe"]([(h*.020, 0), (h*.045, h*.022), (h*.034, h*.055), (0, h*.066)], 7, (0, 0, h*.925), "firon", name=name + " pommel", smooth=0); ctx["T"] = M_
def curb(c, r0, r1, z0, h, n, seed=0, a0=0, a1=360, m="mega", name="rim stone", skip=()):
    """A ring of heavy blocks, each a little different, between the radii r0 and r1."""
    R = random.Random(seed*7+1); st = (a1-a0)/n; rm = (r0+r1)/2
    for i in range(n):
        if i in skip: continue
        a = a0 + st*(i+.5); hh = h*R.uniform(.92, 1.08); fit(2*rm*math.sin(D(st/2))*1.02 - .02, r1-r0, hh, tuple(pc(c, a, rm, z0)), seed*100+i, m, name, a+90, chips=1, worn=.06, wear=0, rough=.012, taper=.97)
def pool(c, r, z, name="blood pool", n=28, m="bloodm"): disc(at((*c, z)), r, m, name, n, 0, 1/1.7, (1.0, .66, .33), .015)
def hoop(c, r, z, h=.12, m="rust", n=16, name="iron hoop", t=.05): annulus(None, r+t, r, h, at((*c, z+h/2)), m, n=n, name=name, bevel=0)      # open: a turned one has a lid
def screen(a, b, z0, z1, seed=0, n=None, tips=(.30, .42), r=.095, back=.07, name="iron plate"):
    """A fence of iron: stakes with bare points before riveted plates. Its ends are flush, so the next one runs on."""
    A, B = V((*a, 0)), V((*b, 0)); L = (B-A).length; d = (B-A)/L; o = V((d.y, -d.x, 0)); R = random.Random(seed*13+5); k = max(1, round(L/1.5))
    for i in range(k): p, q = A + d*(L*i/k), A + d*(L*(i+1)/k); [RAW["bar"](p - o*back + V((0, 0, z)), q - o*back + V((0, 0, z)), .06, hh, "fplank", name, (0, 0, 1)) for z, hh in ((z0 + (z1-z0)*.40, (z1-z0)*.74),)]
    n = n or round(L/.25)
    for i in range(n):
        p = A + d*(L*(i+.5)/n) + o*R.uniform(-.015, .015); h = R.uniform(-.08, .16); RAW["bar"](p + V((0, 0, z0-.12)), p + V((0, 0, z1+h)), r*1.7, r*1.25, "firon", "iron stake", tuple(o)); obj("iron point", [p + V((0, 0, z1+h)) + d*x*r*.85 + o*y*r*.62 for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))] + [p + V((0, 0, z1+h+R.uniform(*tips)))], [(j, (j+1) % 4, 4) for j in range(4)], "fpale", 0)
def bellows(p, rz, s=1.0, nm="Bellows A", beat=3.4):
    """A forge bellows on its bed, its nose to local +Y. The upper board and the leather breathe about the hinge at the nose."""
    M_ = ctx["T"]; ctx["T"] = M_ @ at(p, rz=rz) @ Matrix.Scale(s, 4); group(nm + " bed"); [RAW["box"](.16, 1.9, .16, (x, -1.0, .26), "ftimber", 0, "bellows bed") for x in (-.42, .42)]; [RAW["box"](.17, .17, .30, (x, y, 0), "firon", 0, "bellows leg") for x in (-.42, .42) for y in (-1.75, -.35)]
    w = [(-1.95, .42), (-1.55, .62), (-.8, .56), (-.05, .20)]; P = lambda zf, k=1.0: [V((g*q*k, y, zf(y))) for g, L_ in ((1, w), (-1, w[::-1])) for y, q in L_]; low = P(lambda y: .42); n = len(low); obj("bellows board", low + [v + V((0, 0, .09)) for v in low], [tuple(range(n)), tuple(range(2*n-1, n-1, -1))] + [(i, n+i, n+(i+1) % n, (i+1) % n) for i in range(n)], "fplank", 0)
    RAW["tube"]([(0, -.15, .60), (0, .35, .56), (0, .95, .50)], [.17, .12, .08], "firon", 9, "bellows nose", smooth=30); piv = ctx["T"] @ V((0, -.05, .55)); ax = ctx["T"].to_3x3() @ V((1, 0, 0)); group(nm); mover(nm.lower(), [nm], "rock", tuple(piv), tuple(ax), tilt=.10, beat=beat)
    rings = [P(lambda y, t=t: .46 + t*(.14 + .42*(-y/1.95)), k) for t, k in ((0, .90), (.28, 1.02), (.5, .86), (.76, 1.0), (1.0, .92))]; v = [q for r_ in rings for q in r_]; obj("bellows leather", v, [(j*n+i, (j+1)*n+i, (j+1)*n+(i+1) % n, j*n+(i+1) % n) for j in range(4) for i in range(n)], "hided", 0)
    top = P(lambda y: .46 + .14 + .42*(-y/1.95), 1.04); obj("bellows board", top + [v + V((0, 0, .10)) for v in top], [tuple(range(n)), tuple(range(2*n-1, n-1, -1))] + [(i, n+i, n+(i+1) % n, (i+1) % n) for i in range(n)], "fplank", 0); [RAW["bar"]((-q, y, .71 + .42*(-y/1.95)), (q, y, .71 + .42*(-y/1.95)), .11, .06, "rust", "bellows band", (0, 0, 1)) for y, q in ((-1.55, .62), (-.8, .54))]; ctx["T"] = M_
