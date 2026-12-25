# kits.py : the 48 nodes. Four lands (Yiel Lymwerra, the two banks of Fiendstone Pass, Trine Hollow v2),
# three resources, four shapes of each. Metres; every node keeps inside its 4 x 4 m square; supplies leave the
# middle free, because the Gatherer's Hut stands there. What can stand on a slope reaches into the ground.
import math
import numpy as np
from geo import *

LANDS = {'yiel': 'Yiel Lymwérra', 'forest': 'Fiendstone Pass, forest bank', 'citadel': 'Fiendstone Pass, citadel bank', 'hollow': 'Trine Hollow v2'}
RES = ('supply', 'iron', 'veilstone')
TAU = 2*math.pi
UP = np.array([0, 0, 1.0])

# leaf colours by number, filled in by paint.py: what each plant is
(P_CACTUS, P_VINE, P_SORGHUM, P_ALOE, P_FERN, P_BERRY, P_MUSH, P_GOURDLEAF, P_WHEAT, P_ASHVINE, P_ROSETTE, P_SAVGRASS, P_FORGRASS, P_DRYGRASS, P_ASHGRASS, P_SEED) = range(16)
(F_PEAR, F_MELON, F_REDBERRY, F_CAPORANGE, F_CAPPALE, F_GOURD, F_OLIVE, F_GOLD, F_ALOEFLOWER, F_FLESH) = range(10)


def pol(a, r, z=0.):
    return np.array([math.cos(a)*r, math.sin(a)*r, z])


def area(p):
    x, y = p[:, 0], p[:, 1]
    return .5*(np.dot(x, np.roll(y, -1)) - np.dot(y, np.roll(x, -1)))


def clip(p, n, d):
    """The part of a convex outline where n . p <= d."""
    out = []
    for i in range(len(p)):
        a, b = p[i], p[(i+1) % len(p)]
        u, v = a @ n - d, b @ n - d
        if u <= 0: out.append(a)
        if u*v < 0: out.append(a + (b-a)*(u/(u-v)))
    return np.array(out)


def crack(rng, p, k, gap=.02, along=None):
    """k cuts through a convex outline."""
    out = [p]
    for _ in range(k):
        j = int(np.argmax([area(q) for q in out])); q = out.pop(j); c = q.mean(0)
        w, v = np.linalg.eigh(np.cov(q.T)); n = v[:, 1] if along is None else np.asarray(along, float)
        a = math.atan2(n[1], n[0]) + rng.normal(0, .30); n = np.array([math.cos(a), math.sin(a)]); d = c @ n + rng.normal(0, .12)*math.sqrt(area(q))
        for r in (clip(q, n, d-gap/2), clip(q, -n, -d-gap/2)):
            if len(r) > 2 and area(r) > .01: out.append(r)
    return out


def bed(m, rng, p, z0, z1, mat=HOST, cuts=1, taper=.05, bevel=.030, loose=.02, gap=.02, tip=.015, out=0., **k):
    """A bed of stone over an outline, cracked into blocks that have shifted a little."""
    for q in crack(rng, p, cuts, gap):
        c = q.mean(0); r = q - c
        lo = np.c_[r*(1+rng.uniform(0, .03)), np.full(len(r), z0)]
        hi = np.c_[r*(1-taper*rng.uniform(.5, 1.5)), z1 + r @ rng.normal(0, tip, 2) + rng.normal(0, .3*loose)]
        P = np.concatenate([lo, hi]); a = rng.normal(0, loose*.8)
        s = rng.normal(0, loose, 2) + unit(c)*out*rng.random()
        add_stone(m, P @ rot_z(a).T + [c[0]+s[0], c[1]+s[1], 0], mat, bevel, **k)


def cubes(m, rng, at, n, size, normal=UP, spread=.16, sink=.35, mat=ORE, flat=1.0):
    """Ore grows in blocks: cubes grown into one another, all turned nearly the same way."""
    at = np.asarray(at, float); R = frame_to(normal); Q0 = R @ rot_z(rng.random()*TAU) @ rot_axis(rng.normal(0, 1, 3), rng.uniform(.10, .38)); pos = [np.zeros(3)]; siz = [size*1.30]
    for i in range(1, n):
        j = int(rng.integers(len(pos))); k = int(rng.integers(2)) if rng.random() < .82 else 2; s = size*rng.uniform(.55, 1.10); o = np.zeros(3); o[k] = rng.choice([-1, 1])*(siz[j] + s)*.40; o[(k+1) % 3] += rng.normal(0, .16)*size; o[(k+2) % 3] += rng.normal(0, .10)*size; q = pos[j] + o
        q[:2] *= min(1, 2.0*spread/max(1e-6, np.linalg.norm(q[:2]))); pos.append(q); siz.append(s)
    for i, (p, s) in enumerate(zip(pos, siz)):
        B = np.array([[x, y, z] for x in (-.5, .5) for y in (-.5, .5) for z in (-.5, .5)])*[s, s*rng.uniform(.82, 1.12), s*rng.uniform(.80, 1.15)*flat]; Q = Q0 @ rot_axis(rng.normal(0, 1, 3), rng.normal(0, .10)); c = Q0 @ (p*[1, 1, .7]); g = R.T @ c; c = R @ np.array([g[0], g[1], max(g[2], -.05*s)*.6])
        add_stone(m, B @ Q.T + at + c + R[:, 2]*s*(.5-sink), mat, max(.010, s*.07) if s > .17 else 0)


def lump(m, rng, at, size, mat=ORE, planes=9, sq=.9, sink=.3, lean=None, bevel=None, **k):
    """A rough block lying about."""
    P = boulder(rng, size, planes, sq, jitter=.12); R = rot_z(rng.random()*TAU) if lean is None else lean
    add_stone(m, P @ R.T + np.asarray(at, float) + [0, 0, size[2]*(.5-sink)], mat, bevel if bevel is not None else (max(.014, min(size)*.07) if min(size) > .30 else 0), **k)


def rubble(m, rng, n, r0, r1, s0, s1, mat=HOST, arc=None, square=.7):
    for i in range(n):
        a = rng.random()*TAU if arc is None else rng.uniform(*arc); r = rng.uniform(r0, r1); s = rng.uniform(s0, s1)
        lump(m, rng, pol(a, r), (s*rng.uniform(.8, 1.3), s*rng.uniform(.8, 1.2), s*rng.uniform(.6, .95)), mat, 7, square, .32)


def halves(rng, P, n, d):
    """A convex stone cut by the plane n . x = d: both sides."""
    h = ConvexHull(P); N, D = h.equations[:, :3], -h.equations[:, 3]
    a = from_planes(np.r_[N, [n]], np.r_[D, d]); b = from_planes(np.r_[N, [-np.asarray(n)]], np.r_[D, -d])
    return a, b


def slice_stone(P, n, d0, d1):
    """The part of a convex stone between two parallel planes."""
    h = ConvexHull(P); return from_planes(np.r_[h.equations[:, :3], [n], [-np.asarray(n)]], np.r_[-h.equations[:, 3], d1, -d0])


def fan(m, rng, items, base=(0, 0, 0), spread=.30, **k):
    """Crystals from one root: (height, radius, lean in degrees, compass angle) each."""
    for h, r, l, a in items:
        l, a = math.radians(l), math.radians(a) + rng.normal(0, .06); d = np.array([math.cos(a)*math.sin(l), math.sin(a)*math.sin(l), math.cos(l)])
        crystal(m, rng, np.asarray(base, float) + pol(a, spread*min(1, l*2.2)), d, r, h, deep=.45)


def slivers(m, rng, n, r0, r1, h0, h1, arc=None, lean=(8, 40), at=(0, 0, 0)):
    """The small ones round the foot."""
    for i in range(n):
        a = rng.random()*TAU if arc is None else rng.uniform(*arc); h = rng.uniform(h0, h1); l = math.radians(rng.uniform(*lean))
        crystal(m, rng, np.asarray(at, float) + pol(a, rng.uniform(r0, r1)), [math.cos(a)*math.sin(l), math.sin(a)*math.sin(l), math.cos(l)], h*rng.uniform(.13, .19), h, deep=.25)


# ════════ plants and things ═════════════════════════════════════════════
def prickly(m, rng, at, size=1.0, pads=6, face=None):
    """A clump of prickly pear: flat pads on pads, turned every way, red fruit along the rims."""
    at = np.asarray(at, float); face = rng.random()*TAU if face is None else face; done = []
    def pad(p, d, s, broad):
        d = unit(d); n = np.array([math.cos(broad), math.sin(broad), 0.]); n = unit(n - d*(n @ d)); R = np.stack([np.cross(n, d), n, d], 1); h, w, t = .50*s, .41*s, .110*s
        lathe(m, [(q*w*.5, z*h) for q, z in ((.12, 0), (.66, .16), (.97, .45), (1.0, .66), (.72, .90), (0, 1.0))], LEAF, at=p, R=R, seg=9, scale=(1, t/w, 1), cap=False, pal=P_CACTUS); done.append((p, R, h, w, s, broad))
    k = max(2, pads//3)
    for i in range(k):
        x = (i-(k-1)/2); d = np.array([math.cos(face)*.34*x + rng.normal(0, .08), math.sin(face)*.34*x + rng.normal(0, .08), 1.0]); o = rng.normal(0, .07, 2)*size; pad(at + [math.cos(face)*x*.27*size + o[0], math.sin(face)*x*.27*size + o[1], -.08], d, size*rng.uniform(1.0, 1.16), face + 1.57 + rng.normal(0, .55))
    base = list(done)
    for i in range(pads-k):
        p, R, h, w, s, b = base[i % len(base)] if i < 2*len(base) else done[int(rng.integers(len(base), len(done)))]
        side = (-1 if (i//len(base)) % 2 else 1)*rng.uniform(.25, .95); q = p + R @ np.array([math.sin(side)*w*.46, 0, h*(.50+.47*math.cos(side))]); d = R @ np.array([math.sin(side)*.90, rng.normal(0, .35), math.cos(side)+.35]); pad(q - unit(d)*.03, d, s*rng.uniform(.74, .92), b + rng.normal(0, .75))
    for p, R, h, w, s, b in done[k:] or done:
        for j in range(int(rng.integers(2, 4))): a = rng.uniform(-1.05, 1.05); o = R @ np.array([math.sin(a)*w*.47, 0, h*(.52+.47*math.cos(a))]); d = R @ np.array([math.sin(a), 0, math.cos(a)]); ball(m, p + o + d*.034*s, .048*s, seg=5, rings=3, scale=(1, 1, 1.45), R=frame_to(d), pal=F_PEAR)


def melon(m, rng, at, r=.22, pal=F_MELON, squash=.90, ribs=0, rib=0.):
    at = np.asarray(at, float); R = tilt(rng.uniform(.4, 1.3), rng.random()*TAU) if not ribs else tilt(rng.uniform(0, .25), rng.random()*TAU)
    ball(m, at + [0, 0, r*squash*.80], r, seg=11, rings=7, scale=(1, 1, squash), R=R, pal=pal, ribs=ribs, rib=rib)


def vine_leaves(m, rng, path, n, size=.20, pal=P_VINE, spread=.12, up=.10):
    path = np.asarray(path, float)
    for i in range(n):
        t = rng.random()*(len(path)-1); k = int(t); p = path[k] + (path[min(k+1, len(path)-1)]-path[k])*(t-k); a = rng.random()*TAU; d = np.array([math.cos(a), math.sin(a), rng.uniform(.15, .8)]); s = size*rng.uniform(.7, 1.25)
        leaf(m, p + [rng.normal(0, spread*.4), rng.normal(0, spread*.4), up*rng.random()], d, [-math.sin(a), math.cos(a), rng.normal(0, .2)], s, s*.95, LEAF, 2, rng.uniform(.5, 1.1), .30, 'round', pal=pal)


def creeper(rng, a0, a1, r, n=7, wob=.10, z=.03):
    a = np.linspace(a0, a1, n); q = r + rng.normal(0, wob, n); return np.c_[np.cos(a)*q, np.sin(a)*q, np.full(n, z)]


def sorghum(m, rng, at, n=4, h=1.45, r=.16):
    at = np.asarray(at, float)
    for i in range(n):
        a = i/n*TAU + rng.normal(0, .5); l = rng.uniform(.04, .20); H = h*rng.uniform(.78, 1.08); b = at + pol(a, r*math.sqrt(rng.uniform(.2, 1))); d = np.array([math.cos(a)*math.sin(l), math.sin(a)*math.sin(l), math.cos(l)]); top = b + d*H
        tube(m, [b - [0, 0, .15], b + d*H*.5, top], [.021, .018, .014], STRAW, 5, cap=False, pal=P_SORGHUM)
        lathe(m, [(0, 0), (.062, .05), (.088, .14), (.066, .27), (0, .38)], STRAW, at=top - d*.06, R=frame_to(d + [rng.normal(0, .16), rng.normal(0, .16), 0]), seg=6, wobble=.08, pal=P_SEED, cap=False)
        for j in range(5):
            q = a + j*2.2 + rng.normal(0, .4); leaf(m, b + d*H*(.10+.16*j), [math.cos(q)*.70, math.sin(q)*.70, .85], [-math.sin(q), math.cos(q), 0], .58*rng.uniform(.8, 1.15), .078, STRAW, 3, -1.75, .25, 'spear', pal=P_SORGHUM)


def aloe(m, rng, at, r=.38, n=15, flower=0, pal=P_ALOE, bend=-.35, width=.105):
    at = np.asarray(at, float)
    for i in range(n):
        a = i*2.39996 + rng.normal(0, .12); t = i/(n-1); l = math.radians(74 - 58*t); L = r*(1.22-.30*t)*rng.uniform(.9, 1.1); d = np.array([math.cos(a)*math.sin(l), math.sin(a)*math.sin(l), math.cos(l)])
        leaf(m, at + pol(a, .03, -.03), d, [-math.sin(a), math.cos(a), 0], L, width*r/.38, LEAF, 3, bend, .55, (1.0, .92, .60, .04), pal=pal)
    for i in range(flower):
        a = rng.random()*TAU; l = rng.uniform(.04, .22); d = np.array([math.cos(a)*math.sin(l), math.sin(a)*math.sin(l), math.cos(l)]); H = r*rng.uniform(2.3, 2.9); tube(m, [at, at + d*H*.6, at + d*H], [.016, .013, .010], LEAF, 5, cap=False, pal=pal)
        lathe(m, [(0, 0), (.050, .03), (.058, .12), (.034, .25), (0, .33)], FRUIT, at=at + d*(H-.20), R=frame_to(d), seg=7, wobble=.10, pal=F_ALOEFLOWER, cap=False)


def fern(m, rng, at, r=.55, n=11, pal=P_FERN):
    """A rosette of broad fronds that rise and arch over, like the ones on the forest floor."""
    at = np.asarray(at, float); q = rng.random()*TAU
    for i in range(n):
        a = q + i*2.39996 + rng.normal(0, .12); t = i/(n-1); l = r*rng.uniform(1.15, 1.45)*(1.12-.30*t); e = .30+.62*(1-t); d = np.array([math.cos(a)*e, math.sin(a)*e, .95]); leaf(m, at + [0, 0, -.04], d, [-math.sin(a), math.cos(a), 0], l, l*.24, LEAF, 4, -1.45*rng.uniform(.85, 1.15), .40, (.30, .92, 1.0, .66, .04), pal=pal)


def bush(m, rng, at, r=.46, h=.62, leaves=84, fruit=20, pal=P_BERRY, fpal=F_REDBERRY, L=.235):
    """A berry bush: a few rounded masses thick with leaves, berries in threes on the light side."""
    at = np.asarray(at, float); q = rng.random()*TAU; B = [((0, 0, h*.54), (r*.60, r*.58, h*.46))]
    for i in range(5): a = q + i*TAU/5 + rng.normal(0, .22); k = rng.uniform(.40, .56); B.append(((math.cos(a)*r*(1-k)*1.08, math.sin(a)*r*(1-k)*1.08, h*rng.uniform(.24, .50)), (r*k, r*k, h*rng.uniform(.28, .38))))
    clump(m, rng, at, B, round(leaves*1.55), L, L*.60, pal, low=-.45, heart=.66, spread=.55); done = 0; tries = 0
    while done < fruit and tries < 400:
        tries += 1; c, s = B[int(rng.integers(len(B)))]; u = rng.uniform(-.05, .95); a = rng.random()*TAU; w = math.sqrt(1-u*u); n = np.array([math.cos(a)*w, math.sin(a)*w, u]); p = np.asarray(c) + np.asarray(s)*n*1.10
        if any(np.linalg.norm((p-np.asarray(c2))/np.asarray(s2)) < 1.0 for c2, s2 in B if c2 is not c): continue
        t = unit(np.cross(n, rng.normal(0, 1, 3)))
        for j in range(3): b = j*2.09; o = t*math.cos(b) + np.cross(n, t)*math.sin(b); ball(m, at + p + o*.040 + n*.02*(j == 0), .044*rng.uniform(.85, 1.15), seg=5, rings=3, pal=fpal)
        done += 3


def log(m, rng, a, b, r, stubs=2, seg=11, **k):
    trunk(m, rng, a, b, r, stubs, 0, seg)


def bracket(m, rng, at, out, r=.17, pal=F_CAPORANGE):
    """A shelf fungus: half a plate growing out of the bark."""
    at = np.asarray(at, float); out = unit(np.asarray(out, float)*[1, 1, .15]); s = np.cross(UP, out); a = np.linspace(-1.75, 1.75, 9); V = []
    for q, z in ((.25, .055), (.78, .045), (1.0, .0), (.55, -.045)):
        V += [at + out*(math.cos(x)*q*r + (.0 if q > .3 else -.02)) + s*math.sin(x)*q*r*1.05 + UP*z*(r/.17) for x in a]
    F, st = [], []
    for k in range(3):
        for j in range(8): F.append([k*9+j, (k+1)*9+j, (k+1)*9+j+1, k*9+j+1]); st.append([(j/8, k/3), (j/8, (k+1)/3), ((j+1)/8, (k+1)/3), ((j+1)/8, k/3)])
    F.append(list(range(9))); st.append([(j/8, 0) for j in range(9)]); m.add(np.array(V), F, FRUIT, smooth=True, st=st, o=at, dim=np.array([r, r, .1]), pal=pal, kind=8)


def toadstools(m, rng, at, n=5, h=.34, spread=.24, pal=F_CAPORANGE):
    at = np.asarray(at, float); q0 = rng.random()*TAU
    for i in range(n):
        a = q0 + i*2.39996; H = h*rng.uniform(.55, 1.05)*(1.25 if i == 0 else 1); p = at + pol(a, spread*math.sqrt(i/n)); R = tilt(rng.uniform(.04, .30), a); c = H*rng.uniform(.56, .70)
        lathe(m, [(H*.15, -.08), (H*.11, H*.45), (H*.14, H*.78)], GILL, at=p, R=R, seg=6, cap=False); lathe(m, [(H*.12, H*.70), (c*.98, H*.76), (c*.92, H*.88), (c*.55, H*1.07), (0, H*1.15)], FRUIT, at=p, R=R, seg=9, pal=pal, cap=False, kind=7)


def wheat(m, rng, at, n=9, h=.92, r=.17, lean=.22):
    at = np.asarray(at, float)
    for i in range(n):
        a = rng.random()*TAU; l = lean*rng.uniform(.2, 1.2); q = a + rng.normal(0, .5); d = np.array([math.cos(q)*math.sin(l), math.sin(q)*math.sin(l), math.cos(l)]); b = at + pol(a, r*math.sqrt(rng.random())); H = h*rng.uniform(.78, 1.08); leaf(m, b - [0, 0, .1], d, [-math.sin(q), math.cos(q), 0], H+.1, .020, STRAW, 2, .25, .1, (1, .9, .8), pal=P_WHEAT)
        e = b + d*H*.97; f = unit(d + [math.cos(q)*.35, math.sin(q)*.35, -.05]); lathe(m, [(0, 0), (.026, .035), (.030, .10), (.018, .18), (0, .23)], STRAW, at=e, R=frame_to(f), seg=5, pal=P_SEED, cap=False)
        if i % 2 == 0: leaf(m, b + d*H*.3, [math.cos(q+1.5), math.sin(q+1.5), 1.1], [-math.sin(q+1.5), math.cos(q+1.5), 0], .38, .032, STRAW, 3, 1.5, .2, 'spear', pal=P_WHEAT)


def jar(m, rng, at, h=.85, lean=0., toward=0., broken=False, sink=.06):
    """A storage jar of the citadel: narrow foot, wide shoulder, two ears."""
    at = np.asarray(at, float); R = tilt(lean, toward) @ rot_z(rng.random()*TAU); P = [(.10, 0), (.13, .03), (.235, .24), (.305, .48), (.300, .62), (.215, .76), (.115, .84), (.105, .92), (.145, .97), (.150, 1.0), (.105, 1.0), (.085, .90)]
    if broken: P = P[:6]
    lathe(m, [(x*h, z*h) for x, z in P], CLAY, at=at - R[:, 2]*sink, R=R, seg=14, cap=False)
    if broken: lathe(m, [(x*h*.90, z*h) for x, z in P[1:6]][::-1], CLAY, at=at - R[:, 2]*sink, R=R, seg=14, cap=False, tone=0.)
    else:
        for s in (-1, 1):
            q = np.array([[.105, .92], [.225, .93], [.285, .80], [.255, .69]])*h; tube(m, [at - R[:, 2]*sink + R @ np.array([x*s, 0, z]) for x, z in q], .021*h/.85, CLAY, 6, cap=False)


def block(m, rng, at, size, turn=0., lean=0., toward=0., mat=SLATE, bevel=.022, chip=True, **k):
    """A dressed stone, its corners knocked."""
    sx, sy, sz = np.asarray(size, float)/2; N = np.concatenate([np.eye(3), -np.eye(3)]) + rng.normal(0, .012, (6, 3)); D = np.array([sx, sy, sz]*2)
    if chip:
        for i in range(int(rng.integers(1, 3))):
            c = rng.choice([-1, 1], 3)*np.array([1, 1, 1 if rng.random() < .75 else -1]); n = unit(c*rng.uniform(.5, 1.2, 3)); N = np.r_[N, [n]]; D = np.append(D, float(np.abs(n) @ [sx, sy, sz]) - rng.uniform(.05, .16)*min(1, 2*min(sx, sy)/.4))
    P = from_planes(N, D, np.zeros(3)); add_stone(m, P @ (tilt(lean, toward) @ rot_z(turn)).T + np.asarray(at, float), mat, bevel, **k)


def mound(m, rng, r=1.92, h=.13, inner=0., n=22, mat=SOIL, square=.35, deep=.70, bumps=.03):
    """The dug bed all supplies stand on. Its rim goes down into the ground, so it can lie on a slope."""
    a = np.arange(n)/n*TAU; k = 1/np.maximum(np.abs(np.cos(a)), np.abs(np.sin(a))); q = ((1-square) + square*k)*(1+.05*np.sin(a*3+rng.random()*6)+rng.normal(0, .025, n)); q = np.minimum(q*r, 1.96/np.maximum(np.abs(np.cos(a)), np.abs(np.sin(a))))
    V, st = [], []
    for s, z in ((1.0, -deep), (1.0, -.02), (.90, h*.75), (.70, h), (.45, h*.9), (.20, h*.8)): V += [[math.cos(x)*y*s, math.sin(x)*y*s, z + (rng.normal(0, bumps) if z > 0 else 0)] for x, y in zip(a, q)]
    V.append([0, 0, h*.8]); F = [[i*n+j, i*n+(j+1) % n, (i+1)*n+(j+1) % n, (i+1)*n+j] for i in range(5) for j in range(n)] + [[5*n+j, 5*n+(j+1) % n, 6*n] for j in range(n)]
    m.add(np.array(V), F, mat, smooth=True, o=np.zeros(3), dim=np.array([r, r, h]))


def burst_melon(m, rng, at, r, toward):
    """A ripe one that has split: its red inside looks up and toward the light."""
    R = tilt(.62, toward) @ rot_z(rng.random()*TAU); at = np.asarray(at, float) + [0, 0, r*.52]; n = 12; a = np.arange(n)/n*TAU; jag = 1 + .035*np.cos(3*a + 1) + rng.normal(0, .012, n)
    pr = [(math.sin(x)*r, -math.cos(x)*r*.92) for x in (0, .5, 1.0, 1.5)]; lathe(m, pr + [(r*1.0, r*.02)], FRUIT, at=at, R=R, seg=n, pal=F_MELON, cap=False)
    V = np.concatenate([[[0, 0, r*.05]], np.c_[np.cos(a)*r*.62, np.sin(a)*r*.62, np.full(n, r*.055)], np.c_[np.cos(a)*r*jag, np.sin(a)*r*jag, np.full(n, r*.02)]]) @ R.T + at; F = [[0, 1+i, 1+(i+1) % n] for i in range(n)] + [[1+i, 1+n+i, 1+n+(i+1) % n, 1+(i+1) % n] for i in range(n)]; q = lambda i, w: (0. if i == 0 else .62 if i <= n else 1., w)
    st = [[(0., (i+.5)/n), (.62, i/n), (.62, (i+1)/n)] for i in range(n)] + [[(.62, i/n), (1., i/n), (1., (i+1)/n), (.62, (i+1)/n)] for i in range(n)]; m.add(V, F, FRUIT, smooth=True, st=st, o=at, ax=R, dim=np.array([r, r, r]), pal=F_FLESH)


def patch(m, rng, at, r=.55, leaves=12, size=.30, pal=P_VINE, up=.15, fruit=(), inner=.0):
    """A creeping plant: broad cut leaves held just off the ground, fruit lying between them."""
    at = np.asarray(at, float); q0 = rng.random()*TAU
    for i in range(leaves):
        a = q0 + i*2.39996 + rng.normal(0, .25); q = inner + (r-inner)*math.sqrt((i+.4)/leaves); s = size*rng.uniform(.72, 1.20); p = at + pol(a, q, up*rng.uniform(.45, 1.25))
        for f in fruit:
            g = p[:2] - np.asarray(f[:2]); l = np.linalg.norm(g)
            if l < f[2]*1.05: p[:2] = np.asarray(f[:2]) + g/max(l, 1e-6)*f[2]*1.10; p[2] = at[2] + f[2]*rng.uniform(.5, 1.0)
        b = a + rng.normal(0, .5); lobed(m, rng, p, [math.cos(b), math.sin(b), rng.uniform(.0, .30)], [math.cos(b)*.25 + rng.normal(0, .18), math.sin(b)*.25 + rng.normal(0, .18), 1.0], s, pal=pal, droop=rng.uniform(.25, .55))


def melons(m, rng, at, L, leaves=11, r=.60, size=.30, pal=P_VINE):
    """A melon plant with its fruit: L = (dx, dy, radius)."""
    at = np.asarray(at, float); heap(m, rng, at*[1, 1, 0], r*.95, r*.85, .09, rng.random()*3); F = [(at[0]+x, at[1]+y, q) for x, y, q in L]
    for x, y, q in F: burst_melon(m, rng, (x, y, .05), q, math.atan2(-y, -x)*.35 - 1.2) if len(F) > 1 and (x, y, q) == min(F[1:], key=lambda f: f[1]) else melon(m, rng, (x, y, .05), q)
    patch(m, rng, at*[1, 1, 0] + [0, 0, .06], r, leaves, size, pal, .15, F)


def trunk(m, rng, a, b, r, stubs=2, roots=0, seg=11):
    """A fallen tree. The far end is snapped; the near end may still hold its roots and a clod of earth."""
    a, b = np.asarray(a, float), np.asarray(b, float); n = 6; d = unit(b-a); x = unit(np.cross(UP, d)); y = np.cross(d, x); t = np.linspace(0, 1, n); path = a + (b-a)*t[:, None] + np.c_[rng.normal(0, .02, (n, 2)), rng.normal(0, .012, n)]; rad = r*np.linspace(1.12, .86, n)*(1+rng.normal(0, .025, n)); g = np.arange(seg)/seg*TAU; ph = rng.random()*TAU; V = []; tone = float(rng.random())
    for i in range(n): q = rad[i]*(1 + .05*np.sin(3*g+ph+i*1.1) + .035*np.sin(2*g-ph+i*.6)); V.append(path[i] + np.outer(np.cos(g)*q, x) + np.outer(np.sin(g)*q, y))
    jag = r*(.15 + 1.05*rng.uniform(0, 1, seg)*(np.arange(seg) % 2 + .25)); V[-1] = V[-1] + np.outer(jag, d); V = np.concatenate(V); F, st = [], []
    for i in range(n-1):
        for j in range(seg): q = (j+1) % seg; F.append([i*seg+j, i*seg+q, (i+1)*seg+q, (i+1)*seg+j]); st.append([(j/seg, t[i]), ((j+1)/seg, t[i]), ((j+1)/seg, t[i+1]), (j/seg, t[i+1])])
    m.add(V, F, WOOD, smooth=True, st=st, o=path[0], ax=frame_to(d), dim=np.array([r, r, np.linalg.norm(b-a)]), tone=tone)
    for i, s in ((0, -1), (n-1, 1)):
        ring = V[i*seg:(i+1)*seg]; c = path[i] - d*r*.80*(s > 0); vv = np.r_[ring, [c]]; m.add(vv, [[j, (j+1) % seg, seg] if s > 0 else [(j+1) % seg, j, seg] for j in range(seg)], CAP, st=[[(1, 0), (1, 0), (0, 0)]]*seg, o=c, ax=frame_to(d*s), dim=np.array([r, r, r]), tone=tone)
    for i in range(stubs):
        q = a + (b-a)*rng.uniform(.25, .85); k = rng.uniform(-.95, .95); s = unit(np.cross(d, UP)); o = s*math.sin(k) + UP*math.cos(k); tube(m, [q, q + (o+d*.35)*r*1.25, q + (o+d*.60)*r*rng.uniform(1.8, 2.5)], [r*.30, r*.24, r*.14], WOOD, 6)
    for i in range(roots):
        k = i/roots*TAU + rng.normal(0, .15); o = x*math.cos(k) + y*math.sin(k); l = r*rng.uniform(2.2, 2.9)*(1.0 if o[2] > -.3 else .7); tube(m, [a + d*r*.7 + o*r*.45, a + o*r*1.15 - d*r*.05, a + o*l - d*r*rng.uniform(.05, .55) + rng.normal(0, .05, 3)], [r*.46, r*.27, r*.07], WOOD, 6, cap=False, tone=tone)
    if roots: lathe(m, [(0, -r*.30), (r*1.05, -r*.16), (r*1.18, r*.10), (r*.7, r*.42)], SOIL, at=a, R=frame_to(d), seg=9, wobble=.12, cap=False)


def stand(m, rng, x0, y0, x1, y1, z, h=.85, ears=34, wind=(.12, .05), wild=0.):
    """Wheat sown close: rows of blades like the teeth of a comb, ears nodding over them."""
    cx, cy = (x0+x1)/2, (y0+y1)/2; w = np.array([wind[0], wind[1], 0.])
    def row(a, b, k):
        a, b = np.asarray(a, float), np.asarray(b, float); n = max(4, int(np.linalg.norm(b-a)/.060)); V = []; side = unit(np.cross(b-a, UP)); st = []; o = rng.random()*.5
        for i in range(n+1):
            p = a + (b-a)*i/n; e = 1-.14*(i in (0, 1, n-1, n)); t = h*e*(rng.uniform(.76, .98) if (i+k) % 2 else rng.uniform(.40, .60)); f = -.10 if (i+k) % 2 else rng.uniform(.05, .17); V += [p + UP*f + side*rng.normal(0, .045), p + UP*max(t, f+.12) + w*t*.9 + side*rng.normal(0, .035)]; st += [(o + i*.12, 0.), (o + i*.12, t/h)]
        F = [[2*i, 2*i+2, 2*i+3, 2*i+1] for i in range(n)]; m.add(np.array(V), F, STRAW, smooth=True, st=[[st[j] for j in f] for f in F], o=(a+b)/2, dim=np.array([h, h, h]), thin=True, strip=(h, 1.), pal=P_WHEAT, kind=3)
    lx, ly = x1-x0, y1-y0; ny = max(2, round(ly/.15)+1); nx = max(2, round(lx/.42)+1)
    bay = lambda q: wild*(1-math.sqrt(max(0., 1-(2*q-1)**2))) + rng.uniform(0, .5)*wild
    for j in range(ny): y = y0 + ly*j/(ny-1); row((x0+rng.normal(0, .02)+bay(j/(ny-1)), y, z), (x1+rng.normal(0, .02)-bay(j/(ny-1)), y, z), j)
    for i in range(nx): x = x0 + lx*(i+.5*(wild > 0))/(nx-1+(wild > 0)); row((x, y0+bay(i/(nx-1))*.6, z), (x, y1-bay(i/(nx-1))*.6, z), i)
    for i in range(ears):
        px = x0 + lx*((i*.7548777+.1) % 1); py = y0 + ly*((i*.5698403+.1) % 1); ex = (px-cx)/lx*2; ey = (py-cy)/ly*2; d = unit(np.array([wind[0] + .20*ex + rng.normal(0, .09), wind[1] + .20*ey + rng.normal(0, .09), 1.0])); H = h*rng.uniform(.80, 1.06); p = np.array([px, py, z]); s = unit(np.cross(d, [rng.normal(0, 1), rng.normal(0, 1), 0])); leaf(m, p + d*H*.50, d, s, H*.50, .026, STRAW, 1, .1, .1, (1, .9), pal=P_WHEAT); f = unit(d + [wind[0]*2.6 + rng.normal(0, .26), wind[1]*2.6 + rng.normal(0, .26), -.14])
        lathe(m, [(0, 0), (.046, .055), (.048, .17), (0, .32)], STRAW, at=p + d*H*.97, R=frame_to(f), seg=5, pal=P_SEED, cap=False)


def gate(m, rng, at, R, w=1.30, h=1.55, gone=((2, 3), (0, 3))):
    """A leaf of the citadel's iron gate: plates between straps, a corner torn away. Foot of the leaf at `at`."""
    T = lambda P: np.asarray(P, float) @ R.T + np.asarray(at, float); nx, nz = 3, 4; pw, ph = w/nx, h/nz
    box = lambda c, s: np.array([[c[0]+a*s[0]/2, c[1]+b*s[1]/2, c[2]+e*s[2]/2] for a in (-1, 1) for b in (-1, 1) for e in (-1, 1)])
    for i in range(nx):
        for j in range(nz):
            if (i, j) in gone: continue
            o = rng.normal(0, .012); add_stone(m, T(box((-w/2+(i+.5)*pw, o, (j+.5)*ph), (pw-.02, .060, ph-.02))), OLD, 0)
    for j in range(nz+1):
        a = 1 if (0, min(j, nz-1)) in gone and j > 2 else 0; b = 1 if (2, min(j, nz-1)) in gone and j > 2 else 0; x0 = -w/2 + a*pw; x1 = w/2 - b*pw; add_stone(m, T(box(((x0+x1)/2, 0, j*ph), (x1-x0+.05, .115, .085))), BRONZE, .010)
    for s, k in ((-1, nz-1), (1, nz-1)): add_stone(m, T(box((s*w/2, 0, k*ph/2), (.090, .125, k*ph+.08))), BRONZE, .010)


def gourd_plant(m, rng, at, L, leaves=10, r=.60, size=.32):
    leaves += 4; size *= 1.22; r *= 1.06
    at = np.asarray(at, float); heap(m, rng, at*[1, 1, 0], r*.95, r*.85, .08, rng.random()*3); F = [(at[0]+x, at[1]+y, q) for x, y, q in L]; gourds(m, rng, F); patch(m, rng, at*[1, 1, 0] + [0, 0, .05], r, leaves, size, P_GOURDLEAF, .16, F)


def grass(m, rng, L, pal=P_SAVGRASS, h=.42):
    """Tufts of the land's own grass at the edges."""
    for x, y in L: tuft(m, rng, (x, y, 0), 7, h*rng.uniform(.8, 1.2), .10, .030, .45, segs=2) if pal is None else [leaf(m, np.array([x, y, 0]) + pol(a, .05*rng.random(), -.08), [math.cos(a)*.45, math.sin(a)*.45, 1], [-math.sin(a), math.cos(a), 0], h*rng.uniform(.6, 1.15), .034, STRAW, 2, rng.uniform(.5, 1.1), .2, 'blade', pal=pal) for a in rng.uniform(0, TAU, 7)]


def seamed(m, rng, P, n, seams, R=None, at=(0, 0, 0), bevel=.044, wide=1.03):
    """A stone with veins of iron running through it: seams = (d0, d1) along n."""
    n = unit(n); R = np.eye(3) if R is None else R; at = np.asarray(at, float); d = -9.; c = P.mean(0)
    for a, b in sorted(seams): add_stone(m, slice_stone(P, n, d, a) @ R.T + at, HOST, bevel); add_stone(m, slice_stone((P-c)*wide + c, n, a+.004, b-.004) @ R.T + at, ORE, .022); d = b
    add_stone(m, slice_stone(P, n, d, 9) @ R.T + at, HOST, bevel)


def tucked(m, rng, f, *a, lim=1.955, **k):
    """Build a clump on its own, then nudge it back inside the square if a leaf or pad hangs over the edge."""
    q = Model(int(rng.integers(1 << 30))); f(q, q.rng, *a, **k); V = np.concatenate(q.V)[:, :2]; hi, lo = V.max(0), V.min(0); m.merge(q, t=(*(np.minimum(0, lim-hi) + np.maximum(0, -lim-lo)), 0))


# ════════ YIEL LYMWERRA : a savannah on sandstone ═══════════════════════
def yiel_iron(v, rng, m):
    if v == 0:      # Balanced: a wide foot, a waist of iron, a great tilted cap
        bed(m, rng, outline(rng, 1.36, 1.14, 8, .06, .5) + [.02, .02], -.62, .38, HOST, 1, .05, .040, .02); bed(m, rng, outline(rng, 1.24, 1.02, 9, .08, .5) + [.02, .02], .38, .62, ORE, 3, .05, .022, .035); bed(m, rng, outline(rng, .88, .76, 8, .06, .5) + [-.16, .16], .62, 1.16, HOST, 1, .05, .036, .03); bed(m, rng, outline(rng, .90, .74, 8, .08, .5) + [-.12, .12], 1.16, 1.38, ORE, 2, .05, .022, .035)
        c = Model(int(rng.integers(1 << 30))); bed(c, c.rng, outline(c.rng, 1.02, .78, 7, .07, .45), 0, .50, HOST, 0, .10, .048, .0); m.merge(c, tilt(.20, -.95) @ rot_z(.35), (-.16, .24, 1.40))
        cubes(m, rng, (.72, -.36, .58), 7, .32, spread=.30); add_stone(m, boulder(rng, (.92, .58, 1.36), 11, .5, .06) @ (tilt(.38, .25)).T + [1.24, .30, .34], HOST, .036); lump(m, rng, (-1.32, -1.00, 0), (.66, .52, .46), HOST); cubes(m, rng, (.30, -1.38, .02), 7, .29, spread=.30); cubes(m, rng, (-1.42, .74, 0), 6, .32, spread=.26); cubes(m, rng, (.18, 1.40, .04), 8, .36, spread=.32); rubble(m, rng, 7, 1.45, 1.85, .10, .24)
    elif v == 1:    # Split: one great boulder cracked open round its iron
        P = boulder(rng, (2.60, 2.10, 2.25), 13, .55, .04) + [0, 0, .62]; n = unit([.94, .28, .06])
        for s, a in ((1, .22), (-1, .16)):
            half = slice_stone(P, n*s, .22, 9); face = slice_stone(P*[.93, .93, .92] + [0, 0, .04], n*s, .08, .32); R = tilt(a, math.atan2(n[1]*s, n[0]*s)); o = n*s*.12; add_stone(m, half @ R.T + o, HOST, .048); add_stone(m, face @ R.T + o, ORE, .024)
        lump(m, rng, (.02, .12, 0), (.46, 1.20, 1.10), ORE, 9, .7, .2, rot_z(.29)); cubes(m, rng, (.02, .20, .86), 8, .30, spread=.34); cubes(m, rng, (-.06, -.52, .42), 8, .30, spread=.32); lump(m, rng, (.42, -1.45, 0), (.74, .56, .52), HOST); cubes(m, rng, (-.50, -1.32, 0), 5, .26, spread=.22); lump(m, rng, (-1.45, .95, 0), (.44, .40, .34), HOST); rubble(m, rng, 7, 1.3, 1.85, .10, .24)
    elif v == 2:    # Ridge: tilted beds standing on edge like the back of a beast
        l = math.radians(24)
        for i, (x, w, h, t, mt) in enumerate(((-1.35, .86, .72, .32, HOST), (-1.05, .95, 1.02, .20, ORE), (-.74, 1.26, 1.34, .36, HOST), (-.36, 1.24, 1.70, .24, ORE), (.02, 1.42, 2.06, .40, HOST), (.43, 1.18, 1.58, .24, ORE), (.76, 1.18, 1.22, .32, HOST), (1.09, .88, .96, .20, ORE), (1.34, .74, .60, .26, HOST))):
            q = outline(rng, w, .85, 8, .05, .7); q[:, 1] = np.clip(q[:, 1], -.62, .8); P = np.concatenate([np.c_[np.full(len(q), -t/2), q[:, 0]*.72, (q[:, 1]*.5+.5)*(h+.75)-.75], np.c_[np.full(len(q), t/2), q[:, 0]*.70, (q[:, 1]*.5+.5)*(h+.72)-.75]]); add_stone(m, P @ tilt(l, 0).T + [x, rng.normal(0, .07), 0], mt, .022 if mt == ORE else .036)
        cubes(m, rng, (.30, -1.30, 0), 6, .28, spread=.26); lump(m, rng, (-.75, -1.42, 0), (.55, .46, .40), HOST); lump(m, rng, (1.35, 1.15, 0), (.50, .44, .38), HOST); rubble(m, rng, 7, 1.35, 1.85, .10, .24)
    else:           # Shelves: low broken terraces, wide rather than high
        for cx, cy, rx, ry, top, c in ((-.62, .46, 1.02, .92, 1.30, 1), (.74, .60, .92, .84, .90, 1), (.12, -.68, 1.18, .74, .54, 2)):
            p = outline(rng, rx, ry, 8, .09, .5) + [cx, cy]; b = top*.42; bed(m, rng, p, -.6, b, HOST, c, .04, .036, .02); bed(m, rng, (p-[cx, cy])*.96+[cx, cy], b, b+.27, ORE, c+1, .03, .020, .02); bed(m, rng, (p-[cx, cy])*.92+[cx, cy], b+.27, top+.05, HOST, c, .06, .036, .03)
        cubes(m, rng, (-.36, -.60, .50), 8, .34, spread=.30); cubes(m, rng, (.86, -.46, .50), 6, .30, spread=.22); cubes(m, rng, (.30, -1.50, 0), 5, .28, spread=.25); cubes(m, rng, (.12, 1.40, 0), 7, .34, spread=.30); lump(m, rng, (1.48, -.52, 0), (.46, .40, .36), HOST); rubble(m, rng, 7, 1.4, 1.85, .10, .22)


def yiel_plates(m, rng, n=8, r=1.02, h=.62, arc=None, lift=32):
    """The hard crust, broken and heaved outward by what came up through it."""
    for i in range(n):
        a = (i+rng.uniform(-.22, .22))/n*TAU if arc is None else arc[0]+(arc[1]-arc[0])*(i+.5)/n; s = rng.uniform(.75, 1.2); P = slab(rng, h*s*.80, h*s*.62, .20*rng.uniform(.8, 1.3), 6, .08, 0, .10, .35); l = math.radians(lift*rng.uniform(.6, 1.25)); q = r*rng.uniform(.92, 1.10)
        add_stone(m, P @ (rot_axis((-math.sin(a), math.cos(a), 0), -l) @ rot_z(a+rng.normal(0, .3))).T + pol(a, q, -.06+.5*math.sin(l)*h*s*.75), HOST, .028)


def yiel_veilstone(v, rng, m):
    if v == 0:      # Spire: one tall stone and its court
        fan(m, rng, [(3.35, .39, 4, 100), (2.55, .31, 27, 210), (2.30, .29, 33, 335), (2.05, .26, 38, 40), (1.80, .24, 45, 150), (1.65, .22, 50, 278)], (0, 0, 0), .42); yiel_plates(m, rng, 6, .90, .56); slivers(m, rng, 7, .62, 1.10, .34, .68); rubble(m, rng, 5, 1.0, 1.5, .10, .22)
    elif v == 1:    # Twins: two spires leaning apart
        fan(m, rng, [(3.05, .37, 23, 178), (2.80, .34, 27, -6), (1.80, .26, 8, 275), (1.60, .22, 42, 236), (1.65, .22, 44, 56), (1.35, .19, 50, 118)], (0, 0, 0), .30); yiel_plates(m, rng, 6, .88, .58); slivers(m, rng, 7, .6, 1.15, .32, .62); rubble(m, rng, 5, 1.0, 1.5, .10, .22)
    elif v == 2:    # Crown: a ring of middling stones round a sunk middle
        for i in range(9):
            a = i/9*TAU + rng.normal(0, .08); h = (2.25, 1.55, 2.00, 1.40, 2.35, 1.60, 1.90, 1.45, 2.10)[i]; l = math.radians((24, 34, 27, 38, 22, 35, 29, 37, 26)[i]); crystal(m, rng, pol(a, .52), [math.cos(a)*math.sin(l), math.sin(a)*math.sin(l), math.cos(l)], h*.125, h, deep=.45)
        slivers(m, rng, 5, 0, .30, .45, .85, lean=(0, 16)); yiel_plates(m, rng, 7, 1.00, .48, lift=26); slivers(m, rng, 6, .9, 1.25, .28, .50, lean=(30, 55)); rubble(m, rng, 5, 1.1, 1.55, .08, .20)
    else:           # Burst: everything thrown to one side of a boulder
        add_stone(m, boulder(rng, (1.05, 1.00, .95), 12, .5, .05) + [-.92, .36, .18], HOST, .040); add_stone(m, boulder(rng, (.68, .64, .58), 11, .5, .05) + [-.78, -.62, .10], HOST, .032)
        fan(m, rng, [(3.20, .39, 6, 165), (2.75, .34, 23, -16), (2.50, .31, 37, 18), (2.15, .27, 49, -28), (1.80, .24, 54, 46), (1.50, .21, 58, 4)], (-.28, 0, 0), .32); yiel_plates(m, rng, 4, .98, .54, (-1.2, 1.2), 22); slivers(m, rng, 7, .6, 1.3, .32, .62, (-1.5, 1.5)); rubble(m, rng, 5, 1.1, 1.55, .08, .20)


def yiel_supply(v, rng, m):
    def cactus(x, y, s, n): tucked(m, rng, lambda q, r: (heap(q, r, (x, y, 0), .56*s, .46*s, .10, math.atan2(y, x)+1.57), prickly(q, r, (x, y, .06), s, n, math.atan2(y, x)+1.57)))
    def reeds(x, y, n, h, r=.40): tucked(m, rng, lambda q, g: (heap(q, g, (x, y, 0), r, r*.8, .08), sorghum(q, g, (x, y, .05), n, h)))
    def rosette(x, y, r, f): tucked(m, rng, lambda q, g: (heap(q, g, (x, y, 0), r*.95, r*.85, .09), aloe(q, g, (x, y, .08), r, 17, f)))
    def fruit(x, y, L, n=11, r=.60, size=.30): tucked(m, rng, melons, (x, y, 0), L, n, r, size)
    if v == 0:      # Thicket: prickly pear in three corners, melons in the fourth
        cactus(-1.12, 1.14, 1.48, 13); cactus(1.26, 1.22, 1.22, 9); cactus(-1.22, -1.20, 1.30, 10); fruit(1.24, -1.22, ((.12, -.10, .30), (-.34, .14, .22), (.22, .40, .20)), 13, .66); fruit(.06, 1.62, ((0, 0, .20),), 5, .34, .25)
    elif v == 1:    # Melon patch: fruit in heaps, sorghum standing at the back
        fruit(1.22, -1.20, ((.08, -.12, .31), (-.38, .12, .23), (.28, .38, .21)), 14, .68); fruit(-1.22, -1.26, ((-.05, -.05, .29), (.42, -.02, .21), (-.20, .44, .19)), 14, .68); fruit(-1.38, .24, ((0, 0, .24), (-.05, .44, .18)), 9, .50, .28); reeds(-1.02, 1.46, 4, 1.42); reeds(.06, 1.58, 3, 1.52); reeds(1.16, 1.40, 5, 1.50, .46)
    elif v == 2:    # Aloes: spiked rosettes and tall flower heads
        rosette(-1.18, 1.18, .66, 2); rosette(1.26, 1.22, .52, 1); rosette(1.18, -1.16, .68, 2); rosette(-1.28, -1.24, .55, 1); cactus(.02, 1.52, 1.00, 6); fruit(-.02, -1.54, ((-.25, 0, .25), (.23, -.04, .20)), 8, .48, .28); fruit(-1.62, -.02, ((0, 0, .20),), 5, .32, .25)
    else:           # Hedge: a bank of cactus round two sides, open on the others
        cactus(-1.14, 1.18, 1.40, 10); cactus(-.12, 1.48, 1.18, 8); cactus(.78, 1.52, .98, 6); cactus(-1.48, .18, 1.12, 8); cactus(-1.46, -.74, .96, 6); reeds(1.50, 1.08, 4, 1.34, .36); rosette(1.36, -.24, .48, 1); fruit(.95, -1.36, ((.12, -.05, .29), (-.36, .10, .21), (.46, .26, .19)), 13, .64)


# ════════ FIENDSTONE PASS, NORTH : dark forest under grey crags ═════════
def crag_shard(m, rng, at, r, h, lean, toward, sides=6, slant=.55, flat=.62, turn=None, deep=.7, bevel=.040, mat=HOST, taper=.30):
    P = shard(rng, r, h+deep, sides, slant, taper, flat); add_stone(m, (P - [0, 0, deep]) @ (tilt(lean, toward) @ rot_z(rng.random()*TAU if turn is None else turn)).T + np.asarray(at, float), mat, bevel)


def forest_iron(v, rng, m):
    if v == 0:      # Leaning shards with iron between them
        def block_slab(x, y, w, d, h, lean, toward, turn, mat=HOST, bevel=.044): P = slab(rng, w/2, d/2, h+.7, 6, .10, 0, .07, .75, .10 if mat == HOST else .05); add_stone(m, (P - [0, 0, .7]) @ (tilt(lean, toward) @ rot_z(turn)).T + [x, y, 0], mat, bevel)
        block_slab(-.72, .30, 1.02, 1.42, 1.50, .28, 2.9, .15); block_slab(-.06, .22, .42, 1.30, 1.28, .26, 2.9, .10, ORE, .022); block_slab(.44, .26, .62, 1.38, 1.18, .28, 2.95, .02); block_slab(.88, .16, .38, 1.16, .96, .30, 2.9, .05, ORE, .022); block_slab(1.30, .14, .50, 1.10, .74, .34, 2.9, -.05); block_slab(-1.36, -.52, .74, .70, .66, .20, 3.6, .5)
        cubes(m, rng, (.12, -.88, .05), 8, .32, spread=.34); lump(m, rng, (-.95, -1.18, 0), (.72, .58, .46), HOST, sq=.4); lump(m, rng, (1.32, -.98, 0), (.52, .46, .36), HOST, sq=.4); rubble(m, rng, 6, 1.3, 1.85, .12, .26, square=.4); fern(m, rng, (-1.52, .62, 0), .36); fern(m, rng, (1.52, .85, 0), .32)
    elif v == 1:    # Vein: one great leaning crag, iron running through it on the slant
        P = from_planes([(-1, -.10, .10), (-.62, -.80, .16), (.12, -1, .20), (.86, -.50, .30), (.95, .30, .34), (.10, 1, .06), (-.70, .72, .10), (.52, -.34, .78), (-.30, -.30, .90), (0, 0, -1)], [1.02, 1.14, 1.10, 1.16, 1.14, 1.02, 1.12, 1.34, 1.50, .75], np.array([0, 0, .3])); n = unit([-.42, -.16, .89]); seamed(m, rng, P, n, ((.24, .56), (.98, 1.22)), tilt(.16, 2.9), (-.30, .26, 0), .050)
        P = from_planes([(-1, .1, .10), (-.3, -1, .20), (.80, -.62, .24), (1, .3, .20), (0, 1, .1), (.55, .10, .82), (-.4, -.4, .82), (0, 0, -1)], [.56, .52, .56, .54, .52, .98, 1.12, .65], np.array([0, 0, .1])); seamed(m, rng, P, n, ((.30, .54),), tilt(.26, -.1), (1.06, .02, 0), .036)
        cubes(m, rng, (.30, -.98, .02), 8, .32, spread=.36); lump(m, rng, (-1.22, -1.02, 0), (.76, .60, .54), HOST, sq=.4); lump(m, rng, (1.42, .98, 0), (.55, .5, .42), HOST, sq=.4); rubble(m, rng, 6, 1.40, 1.85, .10, .24, square=.4); fern(m, rng, (-1.58, .20, 0), .32); fern(m, rng, (.55, 1.58, 0), .32)
    elif v == 2:    # Table: a slab lying across two others, iron in the shadow under it
        crag_shard(m, rng, (-.96, .06, 0), .70, 1.12, .10, 3.1, 6, .10, .95, .4); crag_shard(m, rng, (.94, .14, 0), .64, .94, .12, 0, 6, .10, .95, 1.0); S = slab(rng, 1.62, 1.04, .50, 8, .10, 0, .10, .30); K = (tilt(.17, .2)).T; O = np.array([0, .18, .94])
        for a, b, mt, w in ((-9, .15, HOST, 1.), (.15, .33, ORE, .985), (.33, 9, HOST, .97)): add_stone(m, slice_stone(S*[w, w, 1], UP, a, b) @ K + O, mt, .034 if mt == HOST else .018)
        lump(m, rng, (.46, .34, 1.22), (.74, .62, .60), ORE, 10, .8, .30, rot_z(.5)); cubes(m, rng, (.04, .10, 1.34), 5, .30, spread=.20); cubes(m, rng, (-.62, 1.30, 0), 7, .34, spread=.30); cubes(m, rng, (1.48, .92, 0), 5, .30, spread=.20)
        for at, r, h in (((-.14, -.10, 0), .50, .86), ((.34, -.36, 0), .40, .66)): crag_shard(m, rng, at, r, h, .08, 4.2, 6, .2, .8, mat=ORE, bevel=.022, taper=.18)
        cubes(m, rng, (.02, -.92, .02), 8, .32, spread=.36); lump(m, rng, (1.35, -.90, 0), (.62, .52, .42), HOST, sq=.4); lump(m, rng, (-1.32, -.95, 0), (.52, .46, .40), HOST, sq=.4); rubble(m, rng, 6, 1.35, 1.85, .10, .24, square=.4); fern(m, rng, (-1.50, 1.10, 0), .34); fern(m, rng, (1.58, .95, 0), .30)
    else:           # Den: a broken ring of low rocks round a heap of iron
        for i, (a, s, h) in enumerate(((.55, .98, 1.02), (1.55, 1.10, 1.38), (2.65, .92, .92), (3.75, .80, .66), (5.65, .72, .60))): add_stone(m, boulder(rng, (s*1.05, s*.85, h*1.35), 11, .4, .07) @ (tilt(.14, a) @ rot_z(a)).T + pol(a, 1.12, h*.30), HOST, .036)
        lump(m, rng, (.02, .16, 0), (1.00, .88, 1.22), ORE, 10, .8, .18); cubes(m, rng, (.02, .10, .98), 7, .38, spread=.32); cubes(m, rng, (-.42, -.42, .05), 6, .38, spread=.26); cubes(m, rng, (.48, -.50, .02), 6, .34, spread=.26); cubes(m, rng, (.02, -1.18, 0), 5, .27, spread=.26); rubble(m, rng, 6, 1.35, 1.85, .10, .22, square=.4); cubes(m, rng, (.84, 1.44, 0), 7, .32, spread=.26); fern(m, rng, (-.72, 1.68, 0), .26); fern(m, rng, (1.60, -.42, 0), .32)


def forest_veilstone(v, rng, m):
    B = lambda at, s, w=.040: add_stone(m, boulder(rng, s, 12, .35, .06) @ rot_z(rng.random()*TAU).T + np.asarray(at, float), HOST, w)
    if v == 0:      # Spire standing in a nest of mossy rocks
        fan(m, rng, [(3.30, .39, 6, 85), (2.50, .31, 26, 200), (2.25, .28, 31, 335), (1.90, .25, 39, 268), (1.75, .23, 44, 35), (1.60, .21, 46, 140)], (0, .05, 0), .42)
        for at, s in (((-.86, -.42, .16), (.84, .72, .72)), ((.80, -.52, .14), (.78, .68, .66)), ((-.62, .84, .18), (.82, .70, .74)), ((.88, .60, .14), (.72, .68, .66)), ((.02, -1.00, .06), (.62, .50, .44))): B(at, s)
        slivers(m, rng, 7, .45, 1.1, .32, .64); fern(m, rng, (-1.30, .22, 0), .34); fern(m, rng, (1.36, -.05, 0), .30); rubble(m, rng, 4, 1.15, 1.55, .10, .22, square=.4)
    elif v == 1:    # Splitting a boulder
        P = boulder(rng, (2.05, 1.55, 1.20), 12, .4, .05) + [0, 0, .28]; n = unit([.98, .15, 0])
        for s in (1, -1): add_stone(m, slice_stone(P, n*s, .04, 9) @ tilt(.17, math.atan2(n[1]*s, n[0]*s)).T + n*s*.20, HOST, .045)
        fan(m, rng, [(3.35, .39, 5, 100), (2.70, .33, 21, 262), (2.30, .29, 28, 76), (2.00, .26, 37, 292), (1.75, .23, 45, 104), (1.55, .21, 49, 250)], (0, 0, .05), .46); slivers(m, rng, 6, .8, 1.2, .30, .56); fern(m, rng, (-1.22, -.88, 0), .34); fern(m, rng, (1.24, .92, 0), .32); B((1.12, -.92, .08), (.56, .50, .46)); rubble(m, rng, 4, 1.15, 1.55, .10, .22, square=.4)
    elif v == 2:    # Three small families between the rocks
        for a, h, r in ((1.75, 2.45, .58), (3.95, 2.10, .62), (5.95, 2.25, .60)):
            c = pol(a, r); g = math.degrees(a); fan(m, rng, [(h, h*.125, 15, g), (h*.74, h*.10, 32, g+62), (h*.68, h*.095, 36, g-66), (h*.50, h*.08, 48, g)], c, .20)
        for a, s in ((.75, (.82, .70, .80)), (2.85, (.80, .70, .74)), (4.95, (.76, .66, .64))): B(pol(a, .82, .16), s)
        slivers(m, rng, 7, .3, 1.2, .28, .56); fern(m, rng, pol(2.35, 1.36), .32); fern(m, rng, pol(.10, 1.38), .30); rubble(m, rng, 4, 1.15, 1.55, .10, .20, square=.4)
    else:           # Fan out from under a leaning slab
        crag_shard(m, rng, (-.86, .20, 0), .74, 1.12, .42, 3.2, 6, .30, .58, 1.4); crag_shard(m, rng, (-1.02, -.58, 0), .48, .72, .45, 3.6, 6, .3, .6, .9); B((-.28, .98, .10), (.78, .66, .58))
        fan(m, rng, [(3.25, .39, 6, 170), (2.75, .34, 23, -6), (2.45, .31, 37, 27), (2.15, .28, 45, -32), (1.80, .24, 53, 8), (1.55, .21, 55, 62)], (-.20, 0, 0), .34); slivers(m, rng, 7, .6, 1.3, .30, .58, (-1.6, 1.4)); fern(m, rng, (-1.24, .92, 0), .34); fern(m, rng, (.35, -1.28, 0), .30); rubble(m, rng, 4, 1.15, 1.55, .10, .22, square=.4)


def forest_supply(v, rng, m):
    if v == 0:      # Fallen trunk along the back, roots and all, fungus on its flank, berries in front
        trunk(m, rng, (-1.32, 1.30, .36), (1.62, 1.42, .27), .30, 2, 7)
        for x, z, r in ((-.72, .40, .24), (-.40, .58, .17), (.18, .34, .26), (.46, .52, .17), (1.02, .33, .21)): bracket(m, rng, (x, 1.36+.04*x-.27, z), (rng.normal(0, .15), -1, 0), r)
        tucked(m, rng, bush, (-1.28, -1.02, 0), .56, .80); tucked(m, rng, bush, (1.36, -.62, 0), .48, .68, 72, 18); tucked(m, rng, toadstools, (-.15, -1.55, 0), 6, .40, .27); tucked(m, rng, toadstools, (1.20, -1.55, 0), 4, .30, .19); tucked(m, rng, fern, (-1.66, .12, 0), .34); tucked(m, rng, fern, (1.66, .52, 0), .30)
    elif v == 1:    # Stump and a short log, a corner of a clearing
        tube(m, [(-1.15, 1.15, -.45), (-1.15, 1.15, .02), (-1.14, 1.14, .30), (-1.12, 1.13, .66)], [.60, .53, .46, .43], WOOD, 12, wobble=.07)
        for a in (.1, 1.3, 2.4, 3.5, 4.6, 5.5): tube(m, [(-1.15+math.cos(a)*.30, 1.15+math.sin(a)*.30, .24), (-1.15+math.cos(a)*.60, 1.15+math.sin(a)*.60, .06), (-1.15+math.cos(a)*.78, 1.15+math.sin(a)*.78, -.14)], [.17, .12, .07], WOOD, 6, cap=False)
        for a, z, r in ((4.4, .44, .22), (5.0, .27, .24), (5.75, .48, .18), (3.8, .33, .18)): bracket(m, rng, (-1.14+math.cos(a)*.44, 1.14+math.sin(a)*.44, z), (math.cos(a), math.sin(a), 0), r)
        trunk(m, rng, (1.68, .78, .25), (.12, 1.62, .23), .25, 2); tucked(m, rng, toadstools, (1.62, .10, 0), 5, .34, .22); tucked(m, rng, bush, (1.24, -1.20, 0), .60, .86, 92, 24); tucked(m, rng, bush, (-1.44, -.62, 0), .42, .58, 64, 15); tucked(m, rng, toadstools, (-.42, -1.52, 0), 7, .42, .30); tucked(m, rng, fern, (-1.42, -1.50, 0), .32)
    elif v == 2:    # Berry ring: a bush in every corner, mushrooms between
        for x, y, r, h, n in ((1.24, 1.24, .55, .80, 21), (-1.20, 1.22, .62, .90, 24), (-1.30, -1.26, .50, .70, 18), (1.24, -1.28, .56, .78, 21)): tucked(m, rng, bush, (x, y, 0), r, h, 80, n)
        for x, y, n, h in ((.02, 1.60, 5, .34), (-1.62, -.05, 4, .30), (-.05, -1.60, 6, .40), (1.64, .02, 4, .32)): tucked(m, rng, toadstools, (x, y, 0), n, h, .20)
        tucked(m, rng, fern, (.62, 1.68, 0), .26); tucked(m, rng, fern, (.62, -1.66, 0), .26)
    else:           # Windfall: two trunks crossed, everything growing out of them
        trunk(m, rng, (.38, 1.70, .27), (-1.62, .62, .25), .27, 1); trunk(m, rng, (-1.12, 1.62, .62), (-1.52, -1.15, .22), .23, 2)
        for x, y, z, r, o in ((-.62, .93, .34, .22, (.48, -.88, 0)), (-.18, 1.17, .42, .17, (.48, -.88, 0)), (-1.16, .12, .46, .20, (1, .1, 0)), (-1.24, -.42, .36, .17, (1, .1, 0))): bracket(m, rng, (x, y, z), o, r)
        tucked(m, rng, bush, (1.24, 1.18, 0), .60, .86, 90, 24); tucked(m, rng, bush, (.98, -1.40, 0), .48, .66, 72, 18); tucked(m, rng, toadstools, (1.60, -.30, 0), 6, .40, .24); tucked(m, rng, toadstools, (-.40, -1.55, 0), 5, .34, .23); tucked(m, rng, fern, (1.62, .40, 0), .28); tucked(m, rng, fern, (-1.60, -1.55, 0), .26)


# ════════ FIENDSTONE PASS, SOUTH : dry land under a fallen citadel ══════
def cut_face(m, rng, x0, x1, y0, y1, z0, z1, mat=HOST, rows=1, cols=2, jut=.035, bevel=.020):
    """Rock as quarrymen leave it: squared, in rows."""
    zs = np.linspace(z0, z1, rows+1)
    for r in range(rows):
        xs = np.linspace(x0, x1, cols+1); xs[1:-1] += rng.uniform(-.12, .12, cols-1)*(x1-x0)/cols
        for c in range(cols): block(m, rng, ((xs[c]+xs[c+1])/2+rng.normal(0, .01), (y0+y1)/2+rng.normal(0, jut*.6), (zs[r]+zs[r+1])/2), (xs[c+1]-xs[c]-.018, y1-y0, zs[r+1]-zs[r]-.012), rng.normal(0, .02), mat=mat, bevel=bevel)


def citadel_iron(v, rng, m):
    if v == 0:      # Quarry corner: steps cut into a hill of rock, iron in the risers
        cut_face(m, rng, -1.62, .52, .72, 1.66, -.6, .78, HOST, 1, 2); cut_face(m, rng, -1.58, .46, .70, 1.62, .78, 1.02, ORE, 1, 3, .05, .016); cut_face(m, rng, -1.60, .10, .84, 1.62, 1.02, 1.74, HOST, 1, 2)
        cut_face(m, rng, -1.66, -.78, -.42, .72, -.6, .46, HOST, 1, 1); cut_face(m, rng, -1.62, -.80, -.38, .70, .46, .68, ORE, 1, 2, .05, .016); cut_face(m, rng, -1.62, -.92, -.22, .72, .68, 1.12, HOST, 1, 1)
        cut_face(m, rng, .54, 1.52, .86, 1.60, -.6, .42, HOST, 1, 1); cut_face(m, rng, .56, 1.46, .88, 1.58, .42, .62, ORE, 1, 2, .05, .016)
        for at, s, t in (((.60, -.62, .20), (.58, .42, .40), .3), ((.66, -.60, .58), (.46, .38, .34), .75), ((1.26, -.20, .19), (.50, .42, .38), 1.2), ((-.42, -1.26, .18), (.52, .40, .36), -.25)): block(m, rng, at, s, t, mat=ORE if at[2] > .4 or at[0] < 0 else HOST)
        cubes(m, rng, (-.12, .28, .02), 8, .32, spread=.34); cubes(m, rng, (1.32, -1.16, 0), 5, .27, spread=.24); rubble(m, rng, 6, 1.2, 1.8, .10, .22, square=1.)
    elif v == 1:    # Pillar: what the quarry left standing
        z = -.6
        for h, mt, s, o in ((.98, HOST, 1.00, 0), (.24, ORE, .96, .02), (.44, HOST, .88, -.05), (.24, ORE, .82, .02), (.40, HOST, .70, .06), (.20, ORE, .62, .02)):
            w, d = 1.86*s, 1.56*s; cut_face(m, rng, -w/2+o, w/2+o, -d/2, 0, z, z+h, mt, 1, 2 if s > .8 else 1, .02, .018 if mt == ORE else .022); cut_face(m, rng, -w/2+o, w/2+o, 0, d/2, z, z+h, mt, 1, 2 if s > .9 else 1, .02, .018 if mt == ORE else .022); z += h
        for at, s, t, l, mt in (((1.30, -.30, .24), (.66, .52, .50), .25, .10, HOST), ((1.18, .62, .18), (.50, .42, .38), .9, .2, ORE), ((-1.32, -.60, .22), (.62, .48, .46), -.4, .06, HOST), ((-1.24, -.56, .62), (.44, .38, .34), .2, .12, ORE), ((-1.18, .72, .16), (.48, .40, .36), .7, .16, HOST), ((-.28, -1.34, .20), (.60, .46, .42), .12, .05, HOST)): block(m, rng, at, s, t, l, t*3, mat=mt)
        cubes(m, rng, (.72, -1.30, 0), 7, .30, spread=.30); rubble(m, rng, 6, 1.4, 1.85, .10, .20, square=1.)
    elif v == 2:    # Gate: a leaf of the citadel's iron gate, fallen against the blocks that were to mend the wall
        for at, s, t, mt in (((-.95, .66, .30), (1.00, .78, .96), .08, HOST), ((.18, .82, .30), (.96, .78, .96), -.05, HOST), ((1.16, .70, .20), (.76, .66, .80), .12, HOST), ((-1.12, -.22, .20), (.74, .68, .80), -.10, HOST), ((-.42, .74, 1.02), (.94, .74, .50), .18, HOST), ((.62, .78, .98), (.74, .66, .44), -.12, ORE), ((-1.02, -.12, .78), (.62, .56, .40), .30, ORE), ((-.10, .70, 1.46), (.70, .58, .40), .42, ORE)): block(m, rng, at, s, t, mat=mt)
        L = .56; R = rot_z(-.16) @ rot_axis((1, 0, 0), -L); gate(m, rng, (.34, -.62, -.10), R, 1.42, 1.72); tube(m, [(-.72, -1.32, .05), (-.05, -1.22, .08), (.62, -1.38, .05)], [.045, .045, .045], OLD, 6); tube(m, [(-.42, -1.62, .05), (.30, -1.30, .15), (.92, -1.02, .10)], [.045, .045, .045], OLD, 6)
        block(m, rng, (1.44, -.42, .20), (.52, .46, .44), .6, .16, 4.0, mat=HOST); cubes(m, rng, (-.95, -1.12, .0), 6, .29, spread=.28); cubes(m, rng, (1.42, -1.28, 0), 4, .24, spread=.18); rubble(m, rng, 6, 1.45, 1.8, .10, .20, square=1.)
    else:           # Trench: two cut walls, iron laid bare between them
        cut_face(m, rng, -1.72, 1.10, .92, 1.64, -.6, .72, HOST, 1, 3); cut_face(m, rng, -1.68, 1.02, .88, 1.60, .72, .94, ORE, 1, 4, .05, .016); cut_face(m, rng, -1.66, .32, .96, 1.62, .94, 1.42, HOST, 1, 2); cut_face(m, rng, -.92, 1.70, -1.48, -.90, -.6, .34, HOST, 1, 3); cut_face(m, rng, -.10, 1.62, -1.44, -.92, .34, .54, ORE, 1, 3, .05, .016); cut_face(m, rng, .66, 1.62, -1.42, -.94, .54, .84, HOST, 1, 1)
        cubes(m, rng, (-.95, .10, .02), 7, .40, spread=.32); cubes(m, rng, (-.10, .06, .05), 8, .46, spread=.36); cubes(m, rng, (.72, -.02, .02), 6, .36, spread=.28); block(m, rng, (1.42, .22, .26), (.60, .52, .52), .35, .12, 1, mat=HOST); block(m, rng, (-1.42, -.82, .19), (.54, .46, .40), -.5, .1, 2, mat=ORE); rubble(m, rng, 5, 1.2, 1.7, .10, .20, square=1.)


def paving(m, rng, r0=.55, r1=1.55, lift=24, skip=.18, step=.62):
    """Floor slabs of the citadel, heaved up by what grows under them."""
    n = int(2.0/step)+1; t = rng.uniform(-.2, .2)
    for i in range(-n, n+1):
        for j in range(-n, n+1):
            c = rot_z(t)[:2, :2] @ np.array([(i+.5*(j % 2))*step, j*step]); r = np.linalg.norm(c); a = math.atan2(c[1], c[0])
            if r < r0 or r > r1 or max(abs(c)) > 1.55 or rng.random() < skip: continue
            k = 1-(r-r0)/(r1-r0); l = math.radians(lift*(.25+.95*k)*rng.uniform(.6, 1.3)); P = np.array([[x, y, z] for x in (-.5, .5) for y in (-.5, .5) for z in (-.5, .5)])*[step*.95, step*.95, .16]
            add_stone(m, P @ (rot_axis((-math.sin(a), math.cos(a), 0), -l) @ rot_z(t+rng.normal(0, .06))).T + [c[0]*1.04, c[1]*1.04, .02+math.sin(l)*step*.42+.10*k*rng.random()], SLATE, .018)


def citadel_veilstone(v, rng, m):
    if v == 0:      # Through the wall: a corner of masonry burst from inside
        for r in range(3):
            for c in range(3):
                if (r, c) in ((2, 2), (2, 1), (1, 2)): continue
                block(m, rng, (-1.40+.54*c+.26*(r % 2)+rng.normal(0, .03), 1.06+rng.normal(0, .04), .12+.44*r), (.52, .48, .42), rng.normal(0, .05), rng.uniform(0, .05), 1.5)
                if c < 2 and r < 2: block(m, rng, (-1.44+rng.normal(0, .03), .54-.54*c-.2*(r % 2), .12+.44*r), (.48, .52, .42), rng.normal(0, .05), rng.uniform(0, .06), 3.1)
        fan(m, rng, [(3.35, .40, 5, 100), (2.70, .33, 26, 352), (2.30, .29, 34, 236), (2.00, .26, 42, 300), (1.80, .24, 46, 28), (1.45, .20, 52, 182)], (-.10, -.02, 0), .42); slivers(m, rng, 7, .55, 1.2, .32, .62, (-2.2, .9))
        for at, s, t, l, w in (((.92, .78, .22), (.54, .46, .42), .5, .35, .4), ((1.12, -.42, .18), (.50, .42, .38), 1.1, .25, 5.9), ((.18, -1.10, .17), (.50, .42, .38), .2, .3, 4.6)): block(m, rng, at, s, t, l, w)
        rubble(m, rng, 5, 1.0, 1.55, .10, .22, SLATE, square=1.)
    elif v == 1:    # Through the floor: paving heaved up in a ring
        paving(m, rng, .55, 1.36, 36, .10, .58); fan(m, rng, [(3.10, .37, 7, 110), (2.50, .31, 25, 232), (2.30, .29, 31, 350), (2.00, .26, 37, 62), (1.70, .23, 44, 172), (1.60, .21, 47, 292)], (0, 0, 0), .40); slivers(m, rng, 7, .6, 1.15, .30, .58); rubble(m, rng, 4, 1.25, 1.6, .10, .20, SLATE, square=1.)
    elif v == 2:    # Through the pillars: drums of a fallen column
        def drum(at, r, h, lean=0., toward=0.):
            a = np.arange(10)/10*TAU; P = np.concatenate([np.c_[np.cos(a)*r, np.sin(a)*r, np.full(10, -h/2)], np.c_[np.cos(a)*r*.98, np.sin(a)*r*.98, np.full(10, h/2)]]); add_stone(m, P @ tilt(lean, toward).T + np.asarray(at, float), SLATE, .026)
        drum((-.86, .72, .02), .46, .86); drum((-.84, .74, .70), .44, .48, .06, 1); drum((.96, .70, .32), .42, .62, 1.45, .5); drum((-.92, -.76, .28), .42, .60, 1.40, 2.4); drum((1.02, -.74, .12), .42, .56, .30, 5.4)
        fan(m, rng, [(3.15, .38, 6, 70), (2.60, .32, 24, 330), (2.35, .30, 30, 205), (2.00, .26, 38, 272), (1.70, .23, 45, 15), (1.55, .21, 49, 125)], (.03, -.02, 0), .40); slivers(m, rng, 7, .6, 1.2, .30, .60); rubble(m, rng, 5, 1.1, 1.6, .10, .22, SLATE, square=1.)
    else:           # Under the lintel: one long beam tipped up by a sheaf of crystal
        block(m, rng, (-.78, .34, .62), (1.80, .46, .42), .12, .44, 3.35); block(m, rng, (-1.30, .32, .10), (.56, .54, .52), .1); block(m, rng, (-1.08, -.58, .14), (.52, .46, .42), .7, .2, 3.6)
        fan(m, rng, [(3.25, .39, 5, 40), (2.70, .33, 23, -22), (2.40, .30, 32, 36), (2.05, .27, 45, 0), (1.75, .23, 50, -52), (1.60, .21, 50, 72)], (.10, -.02, 0), .38); slivers(m, rng, 7, .7, 1.25, .30, .58, (-1.8, 1.6)); paving(m, rng, .95, 1.40, 14, .62); rubble(m, rng, 4, 1.2, 1.6, .10, .20, SLATE, square=1.)


def planter(m, rng, x0, y0, x1, y1, h=.40, w=.24, broken=0.):
    """The kerb of a raised bed, some of it gone, and the watered earth it holds."""
    a, b = max(3, round((x1-x0)/.5)+1), max(3, round((y1-y0)/.5)+1); X, Y = np.meshgrid(np.linspace(x0+.04, x1-.04, a), np.linspace(y0+.04, y1-.04, b)); Z = .19 + rng.normal(0, .022, X.shape); m.add(np.c_[X.ravel(), Y.ravel(), Z.ravel()], [[j*a+i, j*a+i+1, (j+1)*a+i+1, (j+1)*a+i] for j in range(b-1) for i in range(a-1)], SOIL, smooth=True, o=np.array([(x0+x1)/2, (y0+y1)/2, 0]), dim=np.array([x1-x0, y1-y0, .2]), kind=9)
    for a, b in (((x0, y0), (x1, y0)), ((x1, y0), (x1, y1)), ((x1, y1), (x0, y1)), ((x0, y1), (x0, y0))):
        a, b = np.array(a), np.array(b); L = np.linalg.norm(b-a); n = max(1, round(L/.52)); t = math.atan2(*(b-a)[::-1])
        for i in range(n):
            if rng.random() < broken: continue
            c = a + (b-a)*(i+.5)/n; q = h*rng.uniform(.80, 1.12); block(m, rng, (c[0], c[1], q/2-.30), (L/n-.015, w, q+.60), t+rng.normal(0, .03), rng.uniform(0, .05), rng.random()*TAU)


def citadel_supply(v, rng, m):
    if v == 0:      # Bed of wheat along the back, jars and gourds in front
        planter(m, rng, -1.76, 1.02, 1.76, 1.80, broken=.06); tucked(m, rng, stand, -1.55, 1.20, 1.55, 1.62, .14, .92, 46); tucked(m, rng, jar, (-1.40, .02, 0), .98); tucked(m, rng, jar, (-1.46, -.92, .12), .82, 1.35, 5.0, sink=-.12); tucked(m, rng, gourd_plant, (1.20, -1.18, 0), ((.10, -.10, .30), (-.38, .12, .21), (.32, .40, .22)), 11, .66); tucked(m, rng, gourd_plant, (-.30, -1.62, 0), ((0, 0, .20),), 5, .34, .27)
    elif v == 1:    # Two beds in a corner
        planter(m, rng, -1.80, 1.00, .58, 1.76, broken=.08); planter(m, rng, -1.80, -1.05, -1.06, .78, broken=.08); tucked(m, rng, stand, -1.58, 1.18, .36, 1.58, .14, .94, 32); tucked(m, rng, stand, -1.60, -.86, -1.26, .62, .14, .86, 22); tucked(m, rng, jar, (1.30, 1.28, 0), 1.02); tucked(m, rng, jar, (1.60, .52, 0), .74); tucked(m, rng, gourd_plant, (1.22, -1.20, 0), ((.05, -.12, .31), (-.40, .06, .22), (.34, .36, .20)), 11, .66)
    elif v == 2:    # Store: jars standing and fallen, gourds run wild between them
        for at, h, l, t in (((-1.28, 1.24, 0), 1.10, 0, 0), ((-.56, 1.54, 0), .90, .05, 1), ((-1.60, .50, 0), .84, .04, 2), ((1.36, 1.22, .16), .96, 1.38, 3.9), ((1.52, -.30, 0), .88, .08, 5)): tucked(m, rng, jar, at, h, l, t, sink=-.14 if l > 1 else .06)
        tucked(m, rng, jar, (-1.38, -1.24, 0), 1.02, .15, 4, broken=True); tucked(m, rng, gourd_plant, (.62, -1.40, 0), ((-.10, -.05, .29), (.42, .06, .23), (-.52, -.08, .20)), 12, .70); tucked(m, rng, gourd_plant, (.48, 1.62, 0), ((0, 0, .22),), 5, .34, .27); tucked(m, rng, gourd_plant, (-.55, -1.60, 0), ((0, 0, .19),), 4, .30, .25); tucked(m, rng, stand, -1.88, -.70, -1.44, -.16, 0, .82, 10, wild=.10); tucked(m, rng, stand, 1.42, .24, 1.88, .78, 0, .80, 10, wild=.10)
    else:           # Gone wild: the kerb half buried, wheat escaping it on every side
        planter(m, rng, 1.04, -1.66, 1.78, 1.02, broken=.16); tucked(m, rng, stand, 1.24, -1.46, 1.58, .84, .14, .92, 30); tucked(m, rng, stand, -1.70, 1.08, -.56, 1.74, 0, .84, 22, wild=.26); block(m, rng, (.28, 1.55, .15), (.56, .32, .50), .4, .3, 1.2); block(m, rng, (-1.62, .40, .12), (.52, .32, .46), 1.4, .2, 3.0); tucked(m, rng, jar, (-1.40, -.42, 0), 1.00); tucked(m, rng, jar, (.42, -1.48, .13), .80, 1.32, 5.6, sink=-.12); tucked(m, rng, gourd_plant, (-1.15, -1.35, 0), ((0, -.05, .28), (.44, -.02, .20), (-.36, .28, .20)), 11, .60)


def gourds(m, rng, L):
    for x, y, r in L:
        ball(m, (x, y, .05+r*.62), r, seg=24, rings=8, scale=(1, 1, .78), pal=F_GOURD, ribs=8, rib=.075); a = rng.random()*TAU; tube(m, [(x, y, .05+r*1.28), (x+math.cos(a)*.1*r, y+math.sin(a)*.1*r, .05+r*1.58), (x+math.cos(a)*.42*r, y+math.sin(a)*.42*r, .05+r*1.80)], [.19*r, .12*r, .10*r], LEAF, 5, pal=P_GOURDLEAF)


# ════════ TRINE HOLLOW v2 : young lava and basalt columns ═══════════════
def colonnade(m, rng, step, reach, height, what=None, lean=None, at=(0, 0, 0), head=.05, bevel=.020, jitter=.09, squeeze=(1, 1)):
    """Columns packed like honeycomb. height(x, y) metres, or None for none; what(x, y) is what they are made of."""
    P = hex_points(rng, step, reach, jitter); C = cells(rng, P, 6., step*.63)
    for p, c in zip(P, C):
        if c is None or len(c) < 3: continue
        h = height(p[0], p[1])
        if h is None: continue
        mt = HOST if what is None else what(p[0], p[1])
        column(m, rng, c*squeeze, h, .75, .014, mt, bevel if mt == HOST else .018, head, lean, at)


def hollow_iron(v, rng, m):
    if v == 0:      # Organ: columns climbing to a heart of iron
        cx, cy = -.10, .18
        def H(x, y):
            r = math.hypot(x-cx, (y-cy)*1.12)
            if r > 1.52: return None
            return max(.18, 1.78*(1-(r/1.66)**1.6) + rng.normal(0, .16))
        colonnade(m, rng, .43, 1.7, H, lambda x, y: ORE if math.hypot(x-cx-.05, y-cy+.10) < .80 or (abs(x-.52) < .24 and y < -.1) else HOST)
        cubes(m, rng, (.55, -1.36, 0), 6, .29, spread=.28); lump(m, rng, (1.46, -.62, 0), (.56, .48, .42), SCORIA, sq=.5); lump(m, rng, (-1.32, -1.02, 0), (.56, .50, .42), SCORIA, sq=.5); rubble(m, rng, 8, 1.4, 1.85, .10, .24, SCORIA, square=.5)
    elif v == 1:    # Bomb: a cracked lump of lava with iron showing
        P = boulder(rng, (2.40, 2.05, 2.05), 15, .25, .05) + [0, .14, .52]; n = unit([.35, -.90, .30])
        add_stone(m, slice_stone(P, n, -9, -.52), HOST, .048); add_stone(m, slice_stone((P-P.mean(0))*[1.0, 1.0, .985]+P.mean(0), n, -.50, -.22), ORE, .026); add_stone(m, slice_stone(P, n, -.20, .55), HOST, .048); inner = P*[.93, .93, .93] + [0, 0, .03]; add_stone(m, slice_stone(inner, n, .50, .68), ORE, .026); d = float(n @ [0, .14, .52]); R = frame_to(n)
        for x, y, k, s in ((-.42, .18, 7, .40), (.34, -.14, 7, .38), (.12, .52, 5, .30), (-.30, -.42, 5, .30)): cubes(m, rng, n*(.62) + R[:, 0]*x + R[:, 1]*y + [0, .10, .36], k, s, n, .30)
        lump(m, rng, (1.05, -1.18, 0), (.80, .66, .56), HOST, 12, .25); lump(m, rng, (-1.12, -1.18, 0), (.70, .58, .50), SCORIA, sq=.5); lump(m, rng, (1.45, .42, 0), (.62, .56, .62), HOST, 12, .3); lump(m, rng, (-1.42, .55, 0), (.60, .55, .52), HOST, 12, .3); cubes(m, rng, (0, -1.46, 0), 6, .27, spread=.26); rubble(m, rng, 8, 1.40, 1.85, .10, .24, SCORIA, square=.5)
    elif v == 2:    # Tipped: a sheaf of columns leaning out of the ground, broken ends of iron
        L = tilt(.60, .25)
        def H(x, y):
            r = math.hypot(x*.95, y*1.20)
            return None if r > .98 else max(.5, 2.10-1.0*r-.35*x + rng.normal(0, .16))
        colonnade(m, rng, .40, 1.15, H, lambda x, y: ORE if math.hypot(x+.05, y) < .68 else HOST, L, (-.60, .15, -.12), .10)
        colonnade(m, rng, .42, 2.2, lambda x, y: (None if (math.hypot(x+.98, y-.1) > .80 or x > -.60) else max(.18, .62+.35*(-x-.8)+rng.normal(0, .10))), None)
        cubes(m, rng, (.62, -1.08, .02), 7, .31, spread=.30); lump(m, rng, (1.42, .98, 0), (.60, .5, .44), SCORIA, sq=.5); lump(m, rng, (-.45, -1.38, 0), (.58, .50, .42), HOST, 12, .3); rubble(m, rng, 8, 1.2, 1.8, .10, .24, SCORIA, square=.5)
    else:           # Pavement: low worn heads of columns, a ridge of iron across them
        def H(x, y):
            r = max(abs(x), abs(y)*1.05)
            if r > 1.62 or math.hypot(x, y) > 1.70: return None
            d = abs(y-.35*x); return max(.10, (1.25-.90*min(1, abs(x)/1.6) if d < .46 else .52-.20*r) + rng.normal(0, .08))
        colonnade(m, rng, .46, 2.1, H, lambda x, y: ORE if abs(y-.35*x) < .48 and abs(x) < 1.38 else HOST, None, (0, 0, 0), .06)
        cubes(m, rng, (-.05, 0, 1.16), 5, .27, spread=.22); cubes(m, rng, (.76, -.74, .26), 6, .28, spread=.24); lump(m, rng, (-.92, .92, .26), (.62, .52, .46), SCORIA, sq=.5); rubble(m, rng, 8, 1.6, 1.86, .10, .22, SCORIA, square=.5)


def hollow_veilstone(v, rng, m):
    def turned(step, reach, H, inner, lean=None, at=(0, 0, 0), splay=0., tip=.5, thick=1.):
        """Columns of basalt that turn to crystal toward the middle; the crystal ones splay outward a little."""
        P = hex_points(rng, step, reach, .08); C = cells(rng, P, 6., step*.63)
        for p, c in zip(P, C):
            if c is None: continue
            h = H(p[0], p[1])
            if h is None: continue
            k = inner(p[0], p[1])
            if k <= 0: column(m, rng, c, h, .75, .014, HOST, .020, .05, lean, at); continue
            r = math.sqrt(area(c)/math.pi)*.98*thick; o = np.array([p[0], p[1], 0.]) + np.asarray(at, float); d = UP if lean is None else lean[:, 2]; d = unit(d + np.array([p[0], p[1], 0.])*splay)
            if k < 1: L = lean if lean is not None else tilt(splay*np.linalg.norm(p), math.atan2(p[1], p[0])); column(m, rng, c, h*k, .75, .014, HOST, .020, .05, L, at); crystal(m, rng, o + d*h*k, d, r*.92, h*(1-k)+.25, deep=.15, tip=tip)
            else: crystal(m, rng, o, d, r*1.02, h+.35, deep=.5, tip=tip)
    if v == 0:      # Organ: basalt outside and low, crystal pipes within, the tallest in the middle
        def H(x, y):
            r = math.hypot(x, y*1.05); return None if r > 1.18 else (2.95 - 1.55*r + rng.normal(0, .22) if r < .70 else max(.16, .95-.65*r + rng.normal(0, .08)))
        turned(.47, 1.7, H, lambda x, y: 1 if math.hypot(x, y*1.05) < .70 else 0, splay=.78, tip=.55); slivers(m, rng, 8, .9, 1.25, .34, .66, lean=(28, 52)); rubble(m, rng, 5, 1.25, 1.6, .08, .20)
    elif v == 1:    # Crowned: tall columns standing apart, each with a point of crystal
        def H(x, y):
            r = math.hypot(x-.06, y); return None if r > 1.22 else (3.10-1.35*r + rng.normal(0, .22) if r < .84 else (None if rng.random() < .35 else rng.uniform(.16, .36)))
        turned(.60, 1.7, H, lambda x, y: .34 if math.hypot(x-.06, y) < .84 else 0, splay=.56, tip=.62, thick=.86); slivers(m, rng, 8, .9, 1.3, .32, .64, lean=(24, 48)); rubble(m, rng, 5, 1.2, 1.6, .08, .20)
    elif v == 2:    # Sheaf: a leaning bundle, crystal breaking from the end
        L = tilt(.46, -.35)
        def H(x, y):
            r = math.hypot(x, y*1.2); return None if r > .92 else 2.40-.75*r + rng.normal(0, .22)
        turned(.43, 1.1, H, lambda x, y: .34 if math.hypot(x, y) < .74 else 0, L, (-.62, .18, -.15), 0., .60); turned(.46, 2.2, lambda x, y: None if (math.hypot(x+.95, y-.15) > .80 or x > -.55) else max(.18, .62+rng.normal(0, .12)), lambda x, y: 0); fan(m, rng, [(2.75, .34, 7, 120)], (-.30, .72, 0), 0); fan(m, rng, [(1.45, .22, 22, 255), (1.20, .19, 35, 305), (1.05, .17, 40, 200)], (.04, -.62, 0), .25); slivers(m, rng, 8, .7, 1.5, .28, .56, (-1.9, .9)); rubble(m, rng, 8, 1.2, 1.85, .08, .20)
    else:           # Field: worn heads of columns, needles standing up among them
        def H(x, y):
            r = max(abs(x), abs(y)); return None if math.hypot(x, y) > 1.28 else max(.06, .28-.12*r + rng.normal(0, .05))
        turned(.47, 2.1, H, lambda x, y: 0)
        for x, y, h, l, t in ((.04, .12, 3.25, 4, 60), (-.46, .22, 2.45, 23, 165), (.48, -.04, 2.60, 23, 345), (-.16, -.46, 2.10, 27, 252), (.26, .62, 2.05, 27, 68), (-.72, -.44, 1.70, 36, 212), (.84, .42, 1.70, 36, 25), (.52, -.72, 1.75, 34, 306), (-.42, .82, 1.55, 34, 116)): fan(m, rng, [(h, h*.105, l, t)], (x, y, .08), 0)
        slivers(m, rng, 8, .3, 1.15, .36, .66, lean=(10, 38), at=(0, 0, .15)); rubble(m, rng, 5, 1.3, 1.65, .08, .18)


def windbreak(m, rng, a0, a1, r=1.55, h=.62, s=.40):
    """A crescent of lava stones laid dry against the wind."""
    n = max(3, round(abs(a1-a0)*r/(s*.98))); rows = max(1, round(h/(s*.72)))
    for c in range(rows):
        for i in range(n - (c % 2)):
            t = (i+.5+.5*(c % 2))/n; e = min(t, 1-t)*n
            if c and e < c*1.05: continue
            a = a0+(a1-a0)*t+rng.normal(0, .02); q = s*rng.uniform(.88, 1.18); add_stone(m, boulder(rng, (q*1.10, q*.92, q*.86), 7, .50, .09) @ rot_z(a+1.57+rng.normal(0, .2)).T + pol(a, r+rng.normal(0, .03)-c*.04, q*.16+c*s*.66), HOST if rng.random() < .80 else SCORIA, .016 if c == rows-1 else 0)


def grapevine(m, rng, at, size=1.0, fruit=5, open_to=None):
    """A low vine as they grow in ash: a crooked stem, a dome of broad leaves, bunches hanging out from under them."""
    at = np.asarray(at, float); S = size; heap(m, rng, at*[1, 1, 0], .58*S, .54*S, .07); tube(m, [at - [0, 0, .15], at + [.05*S, .03, .18*S], at + [-.03, .06*S, .36*S]], [.065*S, .050*S, .036*S], WOOD, 6, wobble=.12, cap=False); q = rng.random()*TAU
    B = [((0, 0, .40*S), (.36*S, .34*S, .24*S))] + [((math.cos(q+i*2.09)*.25*S, math.sin(q+i*2.09)*.25*S, rng.uniform(.27, .36)*S), (.29*S, .29*S, .19*S)) for i in range(3)]; clump(m, rng, at, B, round(58*S), .235*S, 0, P_ASHVINE, low=-.20, big=True, spread=.45, heart=.62)
    for i in range(fruit):
        a = (i/fruit*TAU if open_to is None else open_to + (i-(fruit-1)/2)*.62) + rng.normal(0, .15); k = rng.uniform(.88, 1.12)*S; k *= 1.16; lathe(m, [(0, -.27*k), (.050*k, -.235*k), (.092*k, -.15*k), (.105*k, -.07*k), (.07*k, -.01*k), (0, 0)], FRUIT, at=at + [math.cos(a)*.55*S, math.sin(a)*.55*S, .38*S], R=tilt(.30, a), seg=7, wobble=.14, pal=F_GOLD, cap=False)
    for i in range(max(2, fruit-2)):
        a = q + 1.0 + i*2.39996; k = rng.uniform(.92, 1.10)*S*1.08; r = .20 + .10*(i % 2); lathe(m, [(0, -.27*k), (.055*k, -.235*k), (.096*k, -.15*k), (.105*k, -.07*k), (.07*k, -.01*k), (0, 0)], FRUIT, at=at + [math.cos(a)*r*S, math.sin(a)*r*S, (.70-.5*r)*S], R=tilt(1.05, a+math.pi), seg=7, wobble=.14, pal=F_GOLD, cap=False)


def hollow_supply(v, rng, m):
    def R(x, y, s): tucked(m, rng, aloe, (x, y, .02), s, 13, 0, P_ROSETTE, -.55, .13)
    if v == 0:      # One long crescent, the vines in its lee
        windbreak(m, rng, .42, 3.00, 1.74, .66)
        for x, y, s in ((1.12, 1.06, .92), (0, 1.22, .86), (-1.12, 1.06, .98)): tucked(m, rng, grapevine, (x, y, 0), s, 4, math.atan2(-y, -x))
        tucked(m, rng, grapevine, (1.20, -1.24, 0), 1.06, 5); R(-1.40, -.55, .30); R(-1.15, -1.45, .36); R(.18, -1.60, .24); lump(m, rng, (-.50, -1.62, 0), (.36, .30, .26), SCORIA, sq=.5)
    elif v == 1:    # Two crescents facing each other
        windbreak(m, rng, .52, 2.62, 1.74, .64); windbreak(m, rng, .52+math.pi, 2.62+math.pi, 1.74, .64)
        for x, y, s in ((1.02, 1.12, .96), (-1.02, 1.12, 1.0), (-1.02, -1.12, .96), (1.02, -1.12, 1.0)): tucked(m, rng, grapevine, (x, y, 0), s, 4, math.atan2(-y, -x))
        R(1.62, .05, .30); R(-1.62, -.08, .32)
    elif v == 2:    # Four small pits, a vine in each
        for i, (x, y) in enumerate(((1.14, 1.14), (-1.14, 1.14), (-1.14, -1.14), (1.14, -1.14))):
            a = math.atan2(y, x)
            for k in range(5): b = a-1.12+k*.56; s = rng.uniform(.34, .44); add_stone(m, boulder(rng, (s*1.1, s*.92, s*.98), 7, .5, .09) @ rot_z(b+1.57).T + [x, y, 0] + pol(b, .64, s*.24), HOST if rng.random() < .8 else SCORIA, .016)
            tucked(m, rng, grapevine, (x, y, 0), (.98, .90, 1.02, .92)[i], 4, a+math.pi)
        R(0, 1.55, .30); R(.05, -1.58, .32); R(1.62, 0, .22); R(-1.62, .05, .24)
    else:           # Hook: a wall that curls round one great vine
        windbreak(m, rng, 1.05, 4.35, 1.72, .84); tucked(m, rng, grapevine, (-1.02, .72, 0), 1.24, 6, -.6); tucked(m, rng, grapevine, (.18, 1.24, 0), .84, 3, -1.57); tucked(m, rng, grapevine, (-.80, -1.02, 0), .92, 4, .9); tucked(m, rng, grapevine, (1.28, -1.10, 0), 1.0, 5); R(1.45, .95, .36); R(1.68, .28, .22); R(.35, -1.58, .28)


NAMES = {('yiel', 'iron'): ('Balanced rock', 'Split boulder', 'Ridge', 'Shelves'), ('yiel', 'veilstone'): ('Spire', 'Twins', 'Crown', 'Burst'), ('yiel', 'supply'): ('Thicket', 'Melon patch', 'Aloes', 'Hedge'),
         ('forest', 'iron'): ('Leaning slabs', 'Vein', 'Table', 'Den'), ('forest', 'veilstone'): ('Nest', 'Split rock', 'Three families', 'Fan'), ('forest', 'supply'): ('Fallen trunk', 'Stump', 'Berry ring', 'Windfall'),
         ('citadel', 'iron'): ('Quarry corner', 'Pillar', 'Fallen gate', 'Trench'), ('citadel', 'veilstone'): ('Through the wall', 'Through the floor', 'Through the pillars', 'Under the lintel'), ('citadel', 'supply'): ('Wheat bed', 'Two beds', 'Jar store', 'Gone wild'),
         ('hollow', 'iron'): ('Organ', 'Lava bomb', 'Tipped columns', 'Pavement'), ('hollow', 'veilstone'): ('Pipes', 'Crowned columns', 'Sheaf', 'Needle field'), ('hollow', 'supply'): ('Crescent', 'Two walls', 'Four pits', 'Hook')}


def make(land, res, v, seed=0):
    m = Model(hash_seed(land, res, v, seed))
    globals()['%s_%s' % (land, res)](v, m.rng, m)
    r = m.clip_square(2.)
    if r > 1.97:                                   # keep inside the 4 x 4 m square
        for V in m.V: V[:, :2] *= 1.97/r
        for c in m.comps: c['o'] = np.asarray(c['o'], float)*[1.97/r, 1.97/r, 1]
    m.fit = r
    m.name = '%s_%s_%s' % (land, res, 'ABCD'[v])
    return m


def hash_seed(*a):
    h = 2166136261
    for c in '/'.join(map(str, a)): h = ((h ^ ord(c))*16777619) & 0xffffffff
    return h
