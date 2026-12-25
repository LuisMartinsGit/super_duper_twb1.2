"""Palisade: a hub (round, 4.2 m across), a section 3 m long that repeats end to end, and a gate 9 m long. Sharpened trunks set in a bank of earth and old stones, tied to rails, propped from behind; the crown stands 2.6 m above the ground."""
from kit0 import *
from reg0 import building
def bank(x0, x1, half, h, seed=0, m="trodm", ends=(0, 0), stones=5, n=None):
    """Earth heaped against the foot of the fence on both sides. ends = 1 closes that end, 0 leaves it open so the next section runs on."""
    R = random.Random(seed*3 + 1); n = n or max(4, round((x1-x0)/.42)); prof = ((-1.0, -.10), (-.86, .10), (-.42, .82), (0, 1.0), (.42, .84), (.84, .12), (1.0, -.10)); K = len(prof); v = []
    for i in range(n+1):
        t = i/n; e = 0 if 0 < i < n else 1; k = 1 if e and not ends[0 if i == 0 else 1] else 0; w = 1.0 if k else R.uniform(.86, 1.04); hh = 1.0 if k else R.uniform(.80, 1.12)
        for y, z in prof: q = 0 if e and ends[0 if i == 0 else 1] else 1; v.append((x0 + (x1-x0)*t, y*half*w, (h*z*hh if z > 0 else -.10) if q or z < 0 else .0))
    obj("earth bank", v, [(i*K+j, (i+1)*K+j, (i+1)*K+j+1, i*K+j+1) for i in range(n) for j in range(K-1)], m, 45)
    for i in range(stones): x = x0 + (x1-x0)*(i + R.uniform(.25, .75))/stones; g = 1 if i % 2 else -1; oldstone(R.uniform(.34, .56), R.uniform(.26, .36), R.uniform(.26, .42), (min(x1-.30, max(x0+.30, x)), g*half*R.uniform(.52, .64), -.05), seed*30+i, R.uniform(-14, 14), rx=-g*R.uniform(4, 14), chips=2, worn=.10, name="bank stone")
def fence(xs, z0, h=(2.36, 2.66), r=(.100, .124), seed=0, y=.0, lean=0, skip=()):
    """Row of sharpened trunks; xs = their places along x."""
    R = random.Random(seed*13 + 5)
    for i, x in enumerate(xs):
        hh, rr, jy, ln, tw = R.uniform(*h), R.uniform(*r), R.uniform(-.035, .035), R.uniform(-.018, .018), R.uniform(-.020, .020)
        if i in skip: continue
        d = V((tw, ln, 1)).normalized(); s = hh*R.uniform(.105, .15); a = V((x, y+jy, z0)); e = a + d*(hh-s-z0); m = "blogd" if R.random() < .3 else "alog"; o = grain(tube([a, a + d*(hh-s-z0)*.5, e], [rr*1.05, rr*1.02, rr], m, 7, "palisade trunk", cap=False, smooth=50), d); n = 7; a0 = R.uniform(0, 360); ap = e + d*s + V((R.uniform(-.02, .02), R.uniform(-.02, .02), 0)); sd = side_of(d) if abs(d.z) < .95 else V((1, 0, 0)); q = d.cross(sd); grain(obj("trunk point", [e + (sd*C(a0+360*k/n) + q*Sn(a0+360*k/n))*rr*1.0 for k in range(n)] + [ap], [(k, (k+1) % n, n) for k in range(n)], "apale", 0), d)
def plankdoor(o, w, h, flip=1, seed=0, t=.07):
    """Gate leaf of heavy split planks in a frame of poles, a Z of beams on its outside, two iron straps to the hinge post. o = foot of the hinge; it reaches along +x (flip = 1) or -x."""
    R = random.Random(seed*5 + 60); q = lambda x, y, z: V(o) + V((flip*x, y, z)); x = .0
    while x < w - .04:
        ww = min(R.uniform(.22, .32), w-x); ww = w-x if w-x-ww < .12 else ww; z1 = h*R.uniform(.955, 1.02); P = [(x+.006, R.uniform(0, .04)), (x+ww-.006, R.uniform(0, .04)), (x+ww-.006, z1-R.uniform(0, .07)), (x+.006, z1)]; dy = R.uniform(-.012, .012); grain(obj("door plank", [q(px, dy + s_*t/2, pz) for s_ in (-1, 1) for px, pz in P], [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], "aplank" if R.random() < .72 else "aplankd", 0), (0, 0, 1)); x += ww
    y = -t/2 - .045; [beam(q(.02, y, z), q(w-.02, y, z), .19, .07, "atrunkd", "door ledge", (0, 0, 1)) for z in (h*.17, h*.80)]; beam(q(.10, y-.004, h*.21), q(w-.10, y-.004, h*.76), .17, .06, "atrunkd", "door brace", (0, 0, 1)); [strap(q(.03, y-.036, z), q(w*.62, y-.036, z), (0, -1, 0), .075, .022, 3) for z in (h*.17, h*.80)]; [log(q(xx, .085, .02), q(xx, .085, h*.93), .048, n=6, name="door pole") for xx in (.07, w-.07)]; [log(q(.0, .10, z), q(w, .10, z), .044, n=6, name="door pole") for z in (h*.24, h*.72)]
def under(x0, x1, hy, deep, seed=0, ends=(0, 0), L=1.0):
    """Stone footing below ground, flush at the ends so sections meet."""
    group("Underground base"); R = random.Random(seed+40); n = max(1, round(deep/.55)); h = (deep-.06)/n; box(x1-x0, 2*hy-.34, deep-.10, ((x0+x1)/2, 0, -deep), "megadark", 0, "base core")
    for j in range(n):
        for g in (-1, 1):
            k = max(1, round((x1-x0)/L)); us = [x0] + [x0 + (x1-x0)*(q + R.uniform(-.14, .14))/k for q in range(1, k)] + [x1]
            for q in range(k): fit(us[q+1]-us[q]-.012, .34, h-.012, ((us[q]+us[q+1])/2, g*(hy-.17), -.06-h*(j+1)), seed*50 + j*20 + q*2 + (g > 0), "mega", "base stone", 0 if g < 0 else 180, chips=0, worn=.03, wear=.016, rough=.006, taper=1.0)
        for e, x in ((0, x0), (1, x1)):
            if ends[e]: [fit(.34, w-.012, h-.012, (x + (.17 if e == 0 else -.17), y, -.06-h*(j+1)), seed*50 + 400 + j*7 + i, "mega", "base stone", 0, chips=0, worn=.03, wear=.016, rough=.006, taper=1.0) for i, (y, w) in enumerate(((-hy*.5, hy), (hy*.5, hy)))]
@building("palsection", "Palisade section", 1.5, .5, .95, "3 m long, 1 m thick")
def palsection():
    under(-1.5, 1.5, .5, .95, 1); n = 13; p = 3.0/n; group("Bank"); bank(-1.5, 1.5, .49, .34, 1, stones=5); group("Trunks"); fence([-1.5 + p*(i+.5) for i in range(n)], -.30, seed=2)
    group("Rails"); [trunk((-1.5, y, z), (1.5, y, z), .062, .062, 6, name="rail", m="atrunkd", ends=(0, 0)) for y, z in ((.165, 1.02), (.165, 1.92), (-.165, 1.56))]; R = random.Random(3); [lash((-1.5 + p*(i+.5), y, z), (1, 0, 0), .072, .13, 6, 3) for y, z, ii in ((.165, 1.02, (1, 6, 11)), (.165, 1.92, (3, 8)), (-.165, 1.56, (2, 7, 11))) for i in ii]
    group("Props"); [(log((x, .47, .10), (x+.02, .15, 1.86), .056, .048, 6, name="prop"), ) for x in (-.92, .58)]
    moss(.40, 13)
@building("palhub", "Palisade hub", 2.1, 2.1, 1.8, "round, 4.2 m across")
def palhub():
    base(1.72, 1.72, 1.8, 6); group("Underground base"); [fit(.92, .50, .84, tuple(pc((0, 0), a, 1.72, -.90 - .86*j)), 800 + a + j, "mega", "base stone", a+90, chips=0, worn=.03, wear=.016, rough=.006, taper=1.0) for j in range(2) for a in range(0, 360, 30)]
    group("Bank"); R = random.Random(4); n = 30; v = []
    for q, z in ((2.06, -.10), (1.98, .06), (1.80, .30), (1.52, .46), (1.30, .46)): v += [pc((0, 0), 360*i/n, q*(1 + (.020*nz(C(360*i/n)*2, Sn(360*i/n)*2, 3) if q < 2.05 else 0)), z*(1 + .22*nz(C(360*i/n)*3, Sn(360*i/n)*3, 7)) if z > 0 else z) for i in range(n)]
    obj("earth bank", v, [(j*n+i, j*n+(i+1) % n, (j+1)*n+(i+1) % n, (j+1)*n+i) for j in range(4) for i in range(n)], "trodm", 45); [oldstone(R.uniform(.44, .74), .36, R.uniform(.40, .66), tuple(pc((0, 0), a + R.uniform(-5, 5), 1.74, -.06)), 40+i, a+90, rx=R.uniform(2, 10), chips=2, worn=.10, name="bank stone") for i, a in enumerate(range(8, 360, 40))]
    group("Trunks"); Q = random.Random(9); K = 8; rc = 1.63; cor = [pc((0, 0), 22.5 + 360*k/K, rc, 0) for k in range(K)]
    def tr(x, y, hh, rr, st, lean=.03, m="alog"):
        """One sharpened trunk that leans out a little."""
        q = V((x, y, 0)).normalized(); A = V((x, y, -.25)); d = (q*lean + V((Q.uniform(-.012, .012), Q.uniform(-.012, .012), 1))).normalized(); E = A + d*(hh+.25-st); grain(tube([A, A.lerp(E, .5), E], [rr*1.06, rr*1.02, rr], m, 7, "palisade trunk", cap=False, smooth=50), d); sd = side_of(q); w = d.cross(sd).normalized(); sd = w.cross(d); grain(obj("trunk point", [E + (sd*C(360*k/7) + w*Sn(360*k/7))*rr for k in range(7)] + [E + d*st], [(k, (k+1) % 7, 7) for k in range(7)], "apale", 0), d)
    for k in range(K):
        a, b = cor[k], cor[(k+1) % K]; tr(a.x, a.y, Q.uniform(3.56, 3.78), .165, .42, .02, "blogd"); [tr(*(a.lerp(b, (j+1)/6)*(1 + Q.uniform(-.012, .012))).to_2d(), Q.uniform(2.94, 3.36), Q.uniform(.104, .124), Q.uniform(.30, .40), .03, "blogd" if Q.random() < .3 else "alog") for j in range(5)]
    group("Rails")
    for z, o in ((1.02, .165), (2.20, .195)):
        for k in range(K): a, b = cor[k], cor[(k+1) % K]; d = (b-a).normalized(); n_ = ((a+b)/2).normalized(); zz = z + .105*(k % 2); trunk(a + n_*o - d*.20 + V((0, 0, zz)), b + n_*o + d*.20 + V((0, 0, zz)), .066, .060, 6, name="hub rail", m="atrunkd"); k % 2 and lash(a*1.055 + V((0, 0, zz-.05)), (0, 0, 1), .185, .15, 8, 3)
    group("Deck"); zd = 2.34; lathe([(1.42, zd-.16), (1.42, zd-.05), (0, zd-.03)], 8, m="mudm", name="earth fill", smooth=0, rz=22.5); w = .24; y = -1.30; j = 0
    while y < 1.20: hw = min(1.30, 1.84 - max(abs(y), abs(y+w)))*.985; grain(obj("deck plank", [(sx*hw, y + (w-.014)*sy, zd + zz + .006*(j % 3)) for zz in (-.02, .03) for sx, sy in ((-1, 0), (1, 0), (1, 1), (-1, 1))], [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], "aplank" if j % 4 else "aplankd", 0), (1, 0, 0)); y += w; j += 1
    group("Fire and flag"); cresset((-.22, -.42, zd+.03), 1.15, 22, 3, 4); m = V((.42, .40, zd)); log(m, m + V((-.03, 0, 2.55)), .052, .036, 7, name="mast"); t = m + V((-.03, 0, 2.34)); s_ = V((C(-45), Sn(-45), 0)); log(t - s_*.98, t + s_*.16, .026, .022, 5, name="yard pole"); lash(t, (0, 0, 1), .042, .10); spike5(m + V((-.03, 0, 2.52)), (0, 0, 1), .22, .034, "flint", 4, "mast point"); mark(tuple(t - s_*.50 - V((0, 0, .03))), tuple(s_), .84, 1.66, 5, bar_=False); [flintspear((x, y, zd+.02), (x*1.12, y*1.12, zd+1.86)) for x, y in ((1.02, -.38), (1.08, -.16), (.98, -.60))]; wickers((-.72, .66, zd+.03), .19, .26, (8, "crag"), 3); ladder0((.0, 1.02, zd-.2), (.0, 1.16, zd+.6), .36, (1, 0, 0)) if False else None
    moss(.44, 14)
@building("palgate", "Palisade gate", 4.5, 1.5, 1.6, "9 m long")
def palgate():
    ow = 1.92; tw = 1.02; tc = ow + .16 + tw; under(-4.5, 4.5, .5, 1.6, 3, L=1.1); group("Underground base"); [box(2*tw+.06, 2.40, 1.5, (g*tc, 0, -1.58), "megadark", 0, "base core") for g in (-1, 1)]; [fit(1.04, .40, .74, (g*tc + x, y, -.80 - .76*j), 700 + int(g*3 + x*7 + y*5 + j*40), "mega", "base stone", 0 if y < 0 else 180, chips=0, worn=.03, wear=.016, rough=.006, taper=1.0) for g in (-1, 1) for j in range(2) for x in (-.54, .54) for y in (-1.10, 1.10)]
    group("Bank"); xe = tc + tw; bank(-4.5, -xe+.10, .49, .34, 4, stones=1, n=3); bank(xe-.10, 4.5, .49, .34, 5, stones=1, n=3); group("Trunks"); p = 3.0/13; [fence([g*x for x in (4.5 - p*.5, 4.5 - p*1.5, 4.5 - p*2.5, 4.5 - p*3.5, 4.5 - p*4.5) if x > xe - .02], -.30, seed=6+g) for g in (-1, 1)]; group("Rails"); [trunk((g*4.5, y, z), (g*(xe-.1), y, z), .062, .062, 6, name="rail", m="atrunkd", ends=(0, 0)) for g in (-1, 1) for y, z in ((.165, 1.02), (.165, 1.92), (-.165, 1.56))]
    zd = 2.62
    for g in (-1, 1):                                                          # two square towers of trunks, filled with earth; a stake crown and a fire on each
        n_ = "Left" if g < 0 else "Right"; group(f"{n_} tower"); cx = g*tc; s = tw - .13; R = random.Random(20+g); q = [(-s, -s*1.12), (s, -s*1.12), (s, s*1.12), (-s, s*1.12)]
        for i in range(4):
            a, b = V(q[i]), V(q[(i+1) % 4]); L = (b-a).length; k = round(L/.235)
            for j in range(k):
                c = a + (b-a)*(j + (.5 if i % 2 else 0) + (0 if i % 2 else 0))/k; hh = R.uniform(3.36, 3.80); rr = R.uniform(.112, .130); st = R.uniform(.30, .40); A = V((cx+c.x, c.y, -.25)); E = V((cx+c.x*1.03, c.y*1.03, hh-st)); d = (E-A).normalized(); grain(tube([A, A.lerp(E, .5), E], [rr*1.05, rr*1.02, rr], "blogd" if R.random() < .3 else "alog", 7, "palisade trunk", cap=False, smooth=50), d); grain(obj("trunk point", [E + V((rr*C(360*m/7), rr*Sn(360*m/7), 0)) for m in range(7)] + [E + d*st], [(m, (m+1) % 7, 7) for m in range(7)], "apale", 0), d)
        for z in (1.0, 2.34):
            for i in range(4): a, b = V(q[i])*1.16, V(q[(i+1) % 4])*1.16; d = (b-a).normalized(); trunk((cx+a.x-d.x*.16, a.y-d.y*.16, z + .11*(i % 2)), (cx+b.x+d.x*.16, b.y+d.y*.16, z + .11*(i % 2)), .064, .058, 6, name="tower rail", m="atrunkd")
        group(f"{n_} deck"); box(2*s-.18, 2*s*1.12-.18, .16, (cx, 0, zd-.18), "mudm", 0, "earth fill"); deck0((cx, 0), 2*s-.16, 2*s*1.12-.16, zd-.02, 90, 30+g, .045, .0, joists=False); cresset((cx - g*.10, -.32, zd+.03), 1.05, 20, 8+g, 4)
        group("Bank"); [oldstone(*d, (cx+x, y, -.08), 60 + i*3 + g, rz, chips=2, worn=.10, name="bank stone") for i, (d, x, y, rz) in enumerate((((.62, .34, .62), -.62, -1.24, 4), ((.52, .32, .46), .10, -1.27, -6), ((.60, .34, .54), .72, -1.22, 8), ((.60, .34, .58), -.55, 1.24, 184), ((.52, .32, .44), .38, 1.26, 172)))]
    group("Gate frame"); zb = 3.18; [trunk((g*ow, 0, -.2), (g*ow, 0, zb+.40), .150, .130, 8, name="gate post", ends=(0, 1)) for g in (-1, 1)]; trunk((-ow-.72, -.02, zb), (ow+.72, -.02, zb+.03), .125, .112, 8, name="gate beam"); trunk((-ow-.62, .20, zb+.24), (ow+.62, .20, zb+.21), .095, .085, 8, name="gate beam"); [lash((g*ow, -.01, zb+.02), (1, 0, 0), .165, .20, 8, 4) for g in (-1, 1)]; boards((-ow+.12, -.10), (ow-.12, -.10), zb+.14, (.62, .86), (.17, .26), 12, rails=(.24, .70), tip=.3)
    [(log((g*(ow-.10), .06, zb-.78), (g*(ow-.86), .06, zb-.06), .056, .050, 6, name="corner brace")) for g in (-1, 1)]; oldstone(3.40, .62, .16, (0, 0, -.10), 90, 0, chips=2, worn=.05, name="threshold stone")
    for g in (-1, 1): group("Door left" if g < 0 else "Door right"); plankdoor((g*(ow-.16), -.02, .09), ow-.163, 2.72, 1 if g < 0 else -1, 70+g)
    group("Banners"); mark((-tc, -1.36, 2.46), (1, 0, 0), .84, 1.72, 1); mark((tc, -1.36, 2.46), (1, 0, 0), .84, 1.72, 2); mark((0, -.20, zb+.58), (1, 0, 0), 1.10, .98, 3) if False else pshield((0, -.21, zb+.50), 0, .42); [pshield((x, -.20, zb+.46), 0, .30, 0, r) for x, r in ((-.86, 20), (.86, -30))]
    moss(.44, 15)
