"""Ground decals: what feet, wheels, rain and falling stone do to the earth round a fortress. Square pictures, 16 m wide, the building's middle in their middle, the gate side down.
They fade out in rags, so the map's own ground shows between and beyond. One layout per look, five weathers; one burnt layer for damage and rubble."""
import numpy as np, cv2, os, sys, random, math
import ingame as G, tex6, texs3
S = int(os.environ.get("DS", 2048)); M = 16.0; K = S/M; OUT = "<work>/out/decals/"; UPT = "<project>/Assets/Game Buffs/Free Stylized Textures/Textures/"
g2l = lambda a: G.g2l(a).astype(np.float32); sst = lambda a, b, x: (lambda t: t*t*(3-2*t))(np.clip((x-a)/(b-a), 0, 1)).astype(np.float32)
Y, X = np.mgrid[0:S, 0:S].astype(np.float32); X = (X+.5)/K - M/2; Y = M/2 - (Y+.5)/K
def nz(f, seed, oc=6, g=.55): a = tex6.even(tex6.fbm(S, f, oc, seed, g)); return a
DQ = np.hypot(np.maximum(np.abs(X)-4.70, 0), np.maximum(np.abs(Y)-4.70, 0)) - .25                                       # metres outside the plot
hx = lambda h: np.array([int(h[i:i+2], 16) for i in (1, 3, 5)], np.float32)/255
P_ = lambda pts: np.round(np.stack([(np.asarray(pts, np.float32)[:, 0] + M/2)*K - .5, (M/2 - np.asarray(pts, np.float32)[:, 1])*K - .5], 1)*16).astype(np.int32)
_T = {}
def tiled(name, tile, tint=(1, 1, 1), off=(0, 0)):
    """One of the project's ground pictures laid out over the decal, linear colour."""
    if name not in _T: a = cv2.imread(UPT + f"{name}/{name}_Albedo.png")[..., ::-1]; _T[name] = g2l(cv2.resize(a, (1024, 1024), interpolation=cv2.INTER_AREA)/255.)
    a = _T[name]; u, v = np.mod((X/tile + off[0])*1024, 1024).astype(np.float32), np.mod((-Y/tile + off[1])*1024, 1024).astype(np.float32); return cv2.remap(a, u, v, cv2.INTER_LINEAR, borderMode=cv2.BORDER_WRAP)*np.array(tint, np.float32)
def own(name, tile):
    a = cv2.imread(texs3.TD + name + ".png")[..., ::-1]; a = g2l(cv2.resize(a, (1024, 1024), interpolation=cv2.INTER_AREA)/255.); u, v = np.mod(X/tile*1024, 1024).astype(np.float32), np.mod(-Y/tile*1024, 1024).astype(np.float32); return cv2.remap(a, u, v, cv2.INTER_LINEAR, borderMode=cv2.BORDER_WRAP)
class Sheet:
    """Colour, cover and height that grow as things are laid on the ground."""
    def __init__(s, seed): s.R = random.Random(seed); s.c = np.zeros((S, S, 3), np.float32); s.a = np.zeros((S, S), np.float32); s.h = np.zeros((S, S), np.float32); s.slab = np.zeros((S, S), np.float32); s.peb = np.zeros((S, S), np.float32); s.org = np.zeros((S, S), np.float32)
    def over(s, col, m, h=None):
        s.c = s.c*(1-m[..., None]) + col*m[..., None]; s.a = np.maximum(s.a, m)
        if h is not None: s.h += h*m
    def polys(s, items, tex=None, grow=0, soft=.7):
        """items: (points, brightness, height). Returns mask, brightness and height pictures."""
        m, b, h = np.zeros((S, S), np.uint8), np.zeros((S, S), np.uint8), np.zeros((S, S), np.uint8)
        for pts, br, he in items: q = [P_(pts)]; cv2.fillPoly(m, q, 255, cv2.LINE_AA, 4); cv2.fillPoly(b, q, int(np.clip(br, 0, 1.99)*127), cv2.LINE_8, 4); cv2.fillPoly(h, q, int(np.clip(he*1000, 0, 255)), cv2.LINE_8, 4)
        return m.astype(np.float32)/255, b.astype(np.float32)/127, h.astype(np.float32)/1000
def blob(x, y, r, R, n=7, sq=1.0, rot=0.0, j=.28):
    a0 = R.uniform(0, 6.28); o = []
    for i in range(n): a = a0 + 6.2832*(i + R.uniform(-.28, .28))/n; q = r*R.uniform(1-j, 1+j*.4); u, v = q*math.cos(a), q*math.sin(a)*sq; o.append((x + u*math.cos(rot) - v*math.sin(rot), y + u*math.sin(rot) + v*math.cos(rot)))
    return o
def stones(s, n, pick, r0, r1, col, seed, hk=.5, flat=.75, shadow=.42):
    """Loose stones with a dark foot and a light top."""
    R = random.Random(seed); A = []; k = 0
    while len(A) < n and k < n*40:
        k += 1; x, y = R.uniform(-7.6, 7.6), R.uniform(-7.6, 7.6)
        if DQ[min(S-1, int((M/2-y)*K)), min(S-1, int((x+M/2)*K))] < .02 or R.random() > pick(x, y): continue
        r = r0 + (r1-r0)*R.random()**3; A.append((x, y, r, R.uniform(.72, 1.25), R.uniform(0, 3.14), R.uniform(flat, 1)))
    base = s.polys([(blob(x+r*.10, y-r*.16, r*1.22, random.Random(i*7+1), 7, q, w), 1, 0) for i, (x, y, r, b, w, q) in enumerate(A)])[0]; s.c *= (1 - shadow*cv2.GaussianBlur(base, (0, 0), K*.012))[..., None]; s.a = np.maximum(s.a, base*.55)
    m, b, h = s.polys([(blob(x, y, r, random.Random(i*7+1), 7, q, w), b, r*hk) for i, (x, y, r, b, w, q) in enumerate(A)]); top = s.polys([(blob(x-r*.08, y+r*.12, r*.62, random.Random(i*7+1), 6, q, w), 1, 0) for i, (x, y, r, b, w, q) in enumerate(A)])[0]; c = col*(b*(.80 + .34*cv2.GaussianBlur(top, (0, 0), K*.006)))[..., None]; s.over(c, m, h); s.peb = np.maximum(s.peb, m); return A
def tufts(s, n, pick, L, cols, seed):
    R = random.Random(seed); u8 = np.zeros((S, S, 3), np.uint8); m = np.zeros((S, S), np.uint8); k = q = 0
    while q < n and k < n*40:
        k += 1; x, y = R.uniform(-7.7, 7.7), R.uniform(-7.7, 7.7)
        if DQ[min(S-1, int((M/2-y)*K)), min(S-1, int((x+M/2)*K))] < .06 or R.random() > pick(x, y): continue
        q += 1; c = np.array(cols[R.randrange(len(cols))])*R.uniform(.75, 1.2); l0 = R.uniform(*L)
        for i in range(R.randint(6, 11)): a = R.uniform(0, 6.28); l = l0*R.uniform(.5, 1); w = l*.085; d = (math.cos(a), math.sin(a)); p = [(x - d[1]*w, y + d[0]*w), (x + d[1]*w, y - d[0]*w), (x + d[0]*l + d[1]*l*.12, y + d[1]*l - d[0]*l*.12)]; cv2.fillPoly(u8, [P_(p)], [int(255*min(1, z*R.uniform(.8, 1.2))) for z in c], cv2.LINE_AA, 4); cv2.fillPoly(m, [P_(p)], 255, cv2.LINE_AA, 4)
    f = m.astype(np.float32)/255; s.over(g2l(u8/255.)/np.maximum(f, .25)[..., None]*np.minimum(1, f/.25)[..., None] if False else g2l(u8/255.), f*(f > .25)); s.org = np.maximum(s.org, f)
def slabs(s, items, tex, bright=1.0, worn=.5, seed=0, gap=.03, h=.03):
    """Laid stones: each its own shade, crumbled edges, earth creeping over them."""
    m, b, he = s.polys([(p, br, h) for p, br in items]); n = nz(24, 900+seed, 5, .62); er = cv2.erode(m, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2*int(K*.035)+1,)*2)); edge = m - er; m2 = m*np.clip(1 - edge*sst(.45, .75, n), 0, 1); foot = cv2.GaussianBlur(cv2.dilate(m, np.ones((3, 3), np.uint8)), (0, 0), K*.03); s.c *= (1 - .34*foot)[..., None]
    c = tex*(b*bright)[..., None]*(1 - .30*cv2.GaussianBlur(edge, (0, 0), 2))[..., None]; s.slab = np.maximum(s.slab, m2); s.over(c, m2, he); return m2
def rects(x0, x1, y0, y1, nx, ny, R, j=.10, drop=lambda x, y: 0, off=.5, gap=.018, br=(.84, 1.14)):
    """Rows of paving between two lines; drop says how likely a stone is missing at a place."""
    o = []; ys = np.linspace(y0, y1, ny+1)
    for i in range(ny):
        us = [x0] + [x0 + (x1-x0)*(q + (off if i % 2 else 0) + R.uniform(-j, j))/nx for q in range(0 if i % 2 else 1, nx)] + [x1]
        for a, b in zip(us[:-1], us[1:]):
            if b-a < .10: continue
            cx, cy = (a+b)/2, (ys[i]+ys[i+1])/2
            if R.random() < drop(cx, cy): continue
            t = R.uniform(-.018, .018); q = gap; P = [(a+q, ys[i]+q), (b-q, ys[i]+q), (b-q, ys[i+1]-q), (a+q, ys[i+1]-q)]; o.append(([(cx + (x-cx)*math.cos(t) - (y-cy)*math.sin(t) + R.uniform(-.012, .012), cy + (x-cx)*math.sin(t) + (y-cy)*math.cos(t) + R.uniform(-.012, .012)) for x, y in P], R.uniform(*br)))
    return o
def turn(items, k):
    """The same stones laid along another side: k quarter turns."""
    c, s_ = [(1, 0), (0, 1), (-1, 0), (0, -1)][k]; return [([(x*c - y*s_, x*s_ + y*c) for x, y in p], b) for p, b in items]
N1, N2, N3, N4 = nz(5, 1, 6, .56), nz(14, 2, 5, .6), nz(40, 3, 4, .62), nz(3, 4, 5, .5)
RAG = tex6.even(.46*N1 + .34*N2 + .20*N3)                                                                            # rags of three sizes, every share equally common
def ground(look, seed, reach=1.0, path=1.0):
    """The trodden earth itself: whole at the foot of the wall, then rags that get thinner and thinner, then nothing. It reaches furthest in front of the gate."""
    front = sst(2.1, .5, np.abs(X + .10*np.sin(Y*1.3)))*(Y < 0); ext = (2.55 + 1.3*N4)*reach + 1.4*front*path + .40*sst(-2, -6, Y)*reach; d = np.maximum(DQ, 0)/np.maximum(ext, .4); c = np.clip(1.10 - 1.10*d, 0, 1); fade = 1 - sst(6.5, 7.85, np.maximum(np.abs(X), np.abs(Y)) + .6*(N2-.5)); c = c*fade; rags = sst(-.30, .26, c - RAG*.92 - .02); return rags*(.10 + .90*sst(.06, .98, c))*sst(0, .10, c), front
def lay(look):
    """Everything on the ground in clear weather, and the pictures the other weathers need."""
    seed = dict(ruin=1, age0=2, alanthor=3, feraldis=4, runai=5)[look]; s = Sheet(seed); R = random.Random(seed); a, front = ground(look, seed, *dict(ruin=(.85, .25), age0=(1.05, 1.0), alanthor=(.95, .9), feraldis=(1.12, 1.0), runai=(1.0, 1.0))[look])
    tint = dict(ruin=(.80, .74, .60), age0=(.88, .78, .62), alanthor=(.90, .82, .68), feraldis=(.50, .44, .40), runai=(1.10, .90, .66))[look]; dirt = tiled("Rocky_Dirt_2", 4.3, tint)*.62 + tiled("Forest_Ground_38", 3.9, np.array(tint)*(1.05, .92, .70), (.3, .1))*.38; near = np.exp(-np.maximum(DQ, 0)/.42)
    dirt = dirt*(.86 + .28*N2)[..., None]*(1 - .16*N3)[..., None]; s.c = dirt*(1 - .46*near)[..., None]; s.a = a*(.93 - .10*N2); s.h = .02*(N1-.5) + .008*(N3-.5)
    dens = lambda k0, k1: (lambda x, y: (lambda q: k0*float(np.exp(-max(0, DQ[q])/k1)) + .10*float(a[q]))((min(S-1, int((M/2-y)*K)), min(S-1, int((x+M/2)*K)))))
    # wheels and feet
    if look != "ruin":
        for g in (-1, 1): u = X - g*.52 - .16*np.sin(Y*.9 + .4) - .05*(N1-.5); r = np.exp(-(u/.085)**2)*sst(-4.7, -5.1, Y)*sst(.12, .5, a); s.c *= (1 - .36*r)[..., None]; s.h -= .035*r; e = np.exp(-((np.abs(u)-.16)/.05)**2)*sst(-4.7, -5.1, Y)*sst(.12, .5, a); s.c *= (1 + .14*e)[..., None]; s.h += .016*e
        st = [(blob(R.gauss(0, .62), y := R.uniform(-7.4, -5.0), .055, R, 7, .52, R.gauss(1.57, .3)), 1, 0) for _ in range(70)]; f = cv2.GaussianBlur(s.polys(st)[0], (0, 0), K*.008)*sst(.2, .6, a); s.c *= (1 - .30*f)[..., None]; s.h -= .014*f
    rock = own("rockw", 2.3); grey = lambda k: rock*np.array((k, k*.96, k*.90), np.float32)
    if look in ("ruin", "age0"):
        I = [];                                                                                                        # what is left of a causeway of giant flags, and chips off the towers
        for i in range(11): x = R.uniform(-1.5, 1.5); y = -5.35 - i*.23; I.append((blob(x, y, R.uniform(.24, .46), R, 6, R.uniform(.62, .9), R.uniform(0, 3)), R.uniform(.82, 1.12)))
        for k in range(26): t = R.uniform(-4.6, 4.6); d = 5.05 + R.random()**2*1.0; q = R.randrange(4); x, y = [(t, -d), (d, t), (t, d), (-d, t)][q]; I.append((blob(x, y, R.uniform(.13, .40), R, 6, R.uniform(.55, .95), R.uniform(0, 3)), R.uniform(.78, 1.10)))
        slabs(s, I, grey(1.45), 1.0, seed=1, h=.05); stones(s, 420, dens(.80, .75), .022, .105, grey(1.35), 11); green = [hx("#5d6a2e"), hx("#74783a"), hx("#8d8145"), hx("#4c5a2a")]; tufts(s, 150 if look == "ruin" else 70, dens(.75, .85), (.10, .24), green, 12)
        if look == "age0": tufts(s, 0, dens(1, 1), (.1, .2), green, 1); straw(s, 420, 13, lambda x, y: float(front[min(S-1, int((M/2-y)*K)), min(S-1, int((x+M/2)*K))])*.9 + .05); chips(s, 90, 14, hx("#a98a5c"))
    if look == "alanthor":
        pale = own("stone", 1.7)*np.array((.86, .82, .75), np.float32); I = []; at = lambda F, x, y: float(F[min(S-1, max(0, int((M/2-y)*K))), min(S-1, max(0, int((x+M/2)*K)))])
        for k in range(4):
            I += [(p, b) for p, b in turn(rects(-5.75, 5.75, -6.38, -4.90, 14, 4, R, .10, br=(.80, 1.10)), k) if (lambda cx, cy, d: not (k == 0 and abs(cx) < 1.35) and at(N1, cx, cy)*.72 + .28*R.random() < .66 - .40*d/1.45 + (.10 if k == 0 else 0) and max(abs(cx), abs(cy)) < 6.3)(sum(q[0] for q in p)/4, sum(q[1] for q in p)/4, max(abs(sum(q[0] for q in p)/4), abs(sum(q[1] for q in p)/4)) - 4.95)]
        I += rects(-1.25, 1.25, -7.55, -4.92, 4, 7, R, .08, lambda x, y: min(.95, max(0, (-y-5.9)/1.7)**1.3 + .03), br=(.86, 1.12)); slabs(s, I, pale, 1.0, seed=2, h=.035); br = np.zeros((S, S, 3), np.float32) + g2l(hx("#a87a36")); L_ = [([(g*1.30-.035, -4.95), (g*1.30+.035, -4.95), (g*1.30+.035, y1), (g*1.30-.035, y1)], 1) for g in (-1, 1) for y1 in (-6.75 - .3*g,)]; m = s.polys([(p, b, .02) for p, b in L_])[0]*sst(.70, .55, N3*.5 + N2*.5 + .15*sst(-6.0, -6.8, Y)); s.over(br*(.82 + .3*N2)[..., None], m, .03)
        cog(s, (0, -5.62), .56, br*(.85 + .3*N3)[..., None], pale*1.03); stones(s, 330, dens(.55, .8), .018, .075, pale*.82, 21); tufts(s, 40, dens(.25, 1.2), (.08, .17), [hx("#6b7436"), hx("#84803f")], 22); s.c *= (1 - .10*near)[..., None]
    if look == "feraldis":
        dk = own("rockw", 2.0)*np.array((.52, .49, .50), np.float32); I = [(blob(R.uniform(-1.35, 1.35), -5.25 - R.random()*2.0, R.uniform(.20, .40), R, 6, R.uniform(.6, .95), R.uniform(0, 3)), R.uniform(.8, 1.2)) for _ in range(20)] + [(lambda t, d, q: (blob(*[(t, -d), (d, t), (t, d), (-d, t)][q], R.uniform(.12, .32), R, 6, .8, R.uniform(0, 3)), R.uniform(.8, 1.2)))(R.uniform(-4.7, 4.7), 5.05 + R.random()**2*.8, R.randrange(4)) for _ in range(34)]
        planks(s, R); slabs(s, I, dk, 1.0, seed=3, h=.05); stones(s, 420, dens(.8, .8), .02, .10, dk*1.05, 31); cinders = sst(.62, .80, N1*.5 + N2*.5)*sst(.15, .6, s.a)*.72; s.c = s.c*(1-cinders[..., None]) + np.array((.012, .011, .011), np.float32)*cinders[..., None]
        blood(s, a, R); bones(s, R, dens(.7, .9)); tufts(s, 26, dens(.3, 1.1), (.07, .15), [hx("#5d5236"), hx("#6d5f3c")], 32)
    if look == "runai":
        sand = own("rstuc", 1.8)*np.array((1.0, .90, .74), np.float32); sil = own("rstuc", 2.0)*np.array((1.08, 1.02, .92), np.float32); I = []; at = lambda F, x, y: float(F[min(S-1, max(0, int((M/2-y)*K))), min(S-1, max(0, int((x+M/2)*K)))])
        for k in range(4): I += [(p, b) for p, b in turn(rects(-5.6, 5.6, -6.05, -4.90, 15, 3, R, .12, br=(.84, 1.10)), k) if (lambda cx, cy, d: not (k == 0 and abs(cx) < 1.5) and at(N2, cx, cy)*.6 + at(N1, cx, cy)*.4 < .60 - .36*d/1.1 and max(abs(cx), abs(cy)) < 6.0)(sum(q[0] for q in p)/4, sum(q[1] for q in p)/4, max(abs(sum(q[0] for q in p)/4), abs(sum(q[1] for q in p)/4)) - 4.95)]
        slabs(s, I, sand, .95, seed=4, h=.03); mosaic(s, R, sil); drift = sst(.56, .80, N1*.6 + N3*.4)*sst(.1, .5, s.a)*.72; sc = tiled("Rippled_Sand_2", 3.4, (.80, .70, .58)); s.c = s.c*(1-drift[..., None]) + sc*drift[..., None]; s.slab *= 1-drift; stones(s, 260, dens(.45, .8), .016, .070, sil*.80, 41); tufts(s, 30, dens(.25, 1.2), (.08, .18), [hx("#a08c4c"), hx("#8a7c44")], 42)
    s.a = np.clip(s.a, 0, 1); s.front, s.soil, s.near = front, a, near; return s
def straw(s, n, seed, pick):
    R = random.Random(seed); it = []
    for _ in range(n*12):
        if len(it) >= n: break
        x, y = R.uniform(-6, 6), R.uniform(-7.6, 6)
        if DQ[int((M/2-y)*K), int((x+M/2)*K)] < .03 or R.random() > pick(x, y): continue
        a = R.uniform(0, 3.14); l = R.uniform(.05, .13); w = .0065; d = (math.cos(a)*l, math.sin(a)*l); e = (-math.sin(a)*w, math.cos(a)*w); it.append(([(x-d[0]-e[0], y-d[1]-e[1]), (x+d[0]-e[0], y+d[1]-e[1]), (x+d[0]+e[0], y+d[1]+e[1]), (x-d[0]+e[0], y-d[1]+e[1])], R.uniform(.7, 1.25), .005))
    m, b, h = s.polys(it); s.over(g2l(hx("#b89a5a"))*b[..., None], m*.92, h); s.org = np.maximum(s.org, m)
def chips(s, n, seed, col): R = random.Random(seed); m, b, h = s.polys([(blob(R.gauss(0, 1.6), R.uniform(-7.2, -5.05), R.uniform(.02, .05), R, 4, .45, R.uniform(0, 3)), R.uniform(.7, 1.2), .008) for _ in range(n)]); s.over(g2l(col)*b[..., None], m, h)
def cog(s, c, r, metal, inner):
    """A brass gear let into the paving before the gate."""
    n = 16; P = []
    for i in range(n):
        for q, rr in ((-.30, r*.88), (-.20, r), (.20, r), (.30, r*.88)): a = 6.2832*(i+q)/n; P.append((c[0] + rr*math.cos(a), c[1] + rr*math.sin(a)))
    ring = lambda q: [(c[0] + q*math.cos(6.2832*i/40), c[1] + q*math.sin(6.2832*i/40)) for i in range(40)]; m = s.polys([(P, 1, 0)])[0]; m -= s.polys([(ring(r*.66), 1, 0)])[0]; m = np.maximum(m, s.polys([(ring(r*.30), 1, 0)])[0] - s.polys([(ring(r*.15), 1, 0)])[0])
    for i in range(6): a = 6.2832*i/6; d = (math.cos(a), math.sin(a)); w = r*.045; m = np.maximum(m, s.polys([([(c[0]+d[0]*r*.26-d[1]*w, c[1]+d[1]*r*.26+d[0]*w), (c[0]+d[0]*r*.70-d[1]*w, c[1]+d[1]*r*.70+d[0]*w), (c[0]+d[0]*r*.70+d[1]*w, c[1]+d[1]*r*.70-d[0]*w), (c[0]+d[0]*r*.26+d[1]*w, c[1]+d[1]*r*.26-d[0]*w)], 1, 0)])[0])
    bed = s.polys([(ring(r*1.10), 1, 0)])[0]; s.over(inner, bed*sst(.80, .66, N3), .03); s.slab = np.maximum(s.slab, bed*.9); s.over(metal, np.clip(m, 0, 1)*sst(.84, .70, N3), .012)
def planks(s, R):
    """Old planks over the worst mud before the gate."""
    t = own("pboard", 2.2)*np.array((.66, .60, .56), np.float32); it = []
    for i in range(12): y = -5.02 - i*.20; w = R.uniform(1.15, 1.42); x = R.uniform(-.10, .10); q = R.uniform(-.05, .05); (R.random() < .80 - .055*i) and it.append(([(x-w, y-.085-q*w), (x+w, y-.085+q*w), (x+w, y+.085+q*w), (x-w, y+.085-q*w)], R.uniform(.72, 1.15)))
    slabs(s, it, t, 1.0, seed=6, h=.045)
def blood(s, a, R):
    m = np.zeros((S, S), np.float32)
    for x, y, rx, ry in ((-.35, -5.9, .85, .55), (.75, -6.6, .40, .55), (-5.55, .15, .52, .70), (-6.0, -.45, .30, .32), (5.4, 1.2, .30, .45)): q = ((X-x)/rx)**2 + ((Y-y)/ry)**2; m = np.maximum(m, sst(1.15, .55, q + .9*(N2-.5) + .5*(N3-.5)))
    m = np.maximum(m, np.exp(-((Y - .15 - .10*np.sin(X*3))/.10)**2)*sst(-6.3, -5.6, X)*(X < -4.9)*.95); m = np.maximum(m, np.exp(-((X + .55 + .10*np.sin(Y*2.4))/.07)**2)*sst(-6.9, -6.1, Y)*(Y < -4.9)*.8); s.c = s.c*(1 - .93*m)[..., None] + np.array((.075, .0045, .0035), np.float32)*(.93*m)[..., None]; s.a = np.maximum(s.a, m*.9)
def bones(s, R, pick):
    it = []; k = 0
    while len(it) < 46 and k < 4000:
        k += 1; x, y = R.uniform(-7, 7), R.uniform(-7.2, 7)
        if DQ[int((M/2-y)*K), int((x+M/2)*K)] < .08 or R.random() > pick(x, y): continue
        a = R.uniform(0, 3.14); l = R.uniform(.06, .15); w = l*.14; d = (math.cos(a), math.sin(a)); e = (-d[1], d[0]); q = lambda u, v: (x + d[0]*u*l + e[0]*v*w, y + d[1]*u*l + e[1]*v*w); it.append(([q(-1, .9), q(-.8, 1.7), q(-.62, .6), q(.62, .6), q(.8, 1.7), q(1, .9), q(1, -.9), q(.8, -1.7), q(.62, -.6), q(-.62, -.6), q(-.8, -1.7), q(-1, -.9)], R.uniform(.75, 1.1), .02))
    m, b, h = s.polys(it); sh = cv2.GaussianBlur(cv2.dilate(m, np.ones((3, 3), np.uint8)), (0, 0), K*.012); s.c *= (1 - .4*sh)[..., None]; s.over(g2l(hx("#c3b48f"))*b[..., None], m, h)
def mosaic(s, R, pale):
    """The caravan road: pale flags with small glazed stars, worn through in places."""
    I, T_, D_ = [], [], []; w = .46
    for j in range(6):
        for i in range(-3, 3):
            x, y = (i+.5)*w, -5.16 - j*w; q = w/2-.016
            if R.random() < min(.95, max(0, (-y-6.3)/1.3)**1.3 + .04): continue
            I.append(([(x-q, y-q), (x+q, y-q), (x+q, y+q), (x-q, y+q)], R.uniform(.90, 1.10)))
            for k, L_ in ((0, T_), (1, D_)):
                if (i+j) % 2 == k: r = .15; L_.append(([(x + (r if t % 2 == 0 else r*.52)*math.cos(6.2832*t/16 + .3927*0), y + (r if t % 2 == 0 else r*.52)*math.sin(6.2832*t/16)) for t in range(16)], R.uniform(.85, 1.12)))
    slabs(s, I, pale, 1.0, seed=5, h=.03); ok = sst(.80, .66, N3*.6 + N2*.4)
    for L_, c in ((T_, hx("#1f7f7c")), (D_, hx("#3f5f8e"))): m, b, h = s.polys([(p, q, 0) for p, q in L_]); s.over(g2l(c)*b[..., None], m*ok)
    for g in (-1, 1): m = s.polys([([(g*(3*w+.05)-.045, -4.94), (g*(3*w+.05)+.045, -4.94), (g*(3*w+.05)+.045, -7.1), (g*(3*w+.05)-.045, -7.1)], 1, 0)])[0]*ok*sst(-7.2, -6.2, Y); s.over(g2l(hx("#b98d48"))*(.85 + .3*N2)[..., None], m, .02)
SKYR = np.array((.150, .190, .245), np.float32)
def weathered(s, w):
    """The same ground under another sky."""
    c, a, h = s.c.copy(), s.a.copy(), s.h.copy(); hard = np.maximum(s.slab, s.peb); lu = np.array([.2126, .7152, .0722], np.float32)
    if w == "rain":
        L = (c @ lu)[..., None]; c = (L + (c-L)*1.22)*(.50 + .10*hard)[..., None]*np.array((.98, 1.0, 1.02), np.float32); low = cv2.GaussianBlur(h, (0, 0), K*.05); q = .30*N4 + .45*N2 + .25*N1 - 5.0*low - .10*np.exp(-np.maximum(DQ, 0)/.30) + .12*hard; p = sst(.335, .305, q)*sst(.35, .60, s.soil); rim = sst(.43, .335, q)*(1-p); c *= (1 - .30*rim)[..., None]; c = c*(1-p[..., None]*.92) + (SKYR*(.80 + .40*N1)[..., None] + .10*c)*p[..., None]*.92; a = np.maximum(a, p*.90); h = h*(1-p)
    if w == "snow":
        sn = tiled("Dirty_Snow_2", 4.6, (.92, .95, .98)); br = (sn @ lu)[..., None]; sn = np.where(br > .42, sn, sn*.35 + np.array((.62, .68, .76), np.float32)*.65)*(.92 + .12*N3)[..., None]; tread = np.clip(s.front + .75*np.exp(-np.maximum(DQ-.30, 0)/.85), 0, 1)*sst(.05, .55, s.soil); slush = np.array((.300, .312, .335), np.float32)*(.72 + .56*N3)[..., None]; q = RAG*.75 + N3*.25; k1 = sst(.10, -.12, q - 1.02*tread + .06); k2 = sst(.10, -.10, q - .80*tread + .14); m = sn*(1-.85*k1[..., None]) + slush*.85*k1[..., None]; m = m*(1-k2[..., None]) + c*.62*k2[..., None]; bank = np.exp(-((k1-.45)/.22)**2)*(1-k2); m = m*(1 + .10*bank)[..., None]; wall = np.exp(-((np.maximum(DQ, 0)-.02)/.24)**2)*sst(.62, .40, N1); m = m*(1 - wall[..., None]) + sn*1.04*wall[..., None]; st = np.maximum(s.peb*sst(.35, .55, N3)*.85, s.slab*np.clip(k1*1.2, 0, 1)*.72); m = m*(1-st[..., None]) + c*.80*st[..., None]; c = m; a = np.maximum(s.soil*(.80 + .20*k1), s.peb*sst(.35, .55, N3)*.85); a = np.maximum(a, s.slab*k1*.9); h = h*.6 + .03*(1-k1)
    if w == "dust":
        sd = tiled("Rippled_Sand_2", 4.4, (.62, .56, .54)); sd = sd*.45 + np.array((.445, .268, .160), np.float32)*.55*(.88 + .24*N3)[..., None]; q = .60*N1 + .40*N2; k = sst(.74, .36, q - .30*np.exp(-np.maximum(DQ, 0)/.35) + .16*hard); c = c*np.array((1.16, .98, .82), np.float32); c = c*(1 - .84*k[..., None]) + sd*.84*k[..., None]; wall = np.exp(-(np.maximum(DQ, 0)/.34)**2)*sst(.80, .45, N1); c = c*(1 - .85*wall[..., None]) + sd*1.08*.85*wall[..., None]; a = np.maximum(a*(1 - .34*k), hard*a*(1 - .4*k)); a = np.maximum(a, wall*.92*(DQ < 1)); h = h*(1-.6*k) + .035*wall
    if w == "ash":
        co = tiled("Coal_Surface_2", 4.7, (.95, .88, .84)); as_ = np.array((.145, .137, .132), np.float32)*(.76 + .48*N3)[..., None]; q = .55*N1 + .45*N2; L = (c @ lu)[..., None]; c = (L*.7 + c*.3)*.46; k0 = sst(.40, .62, N2*.5 + N4*.5)*(1-hard); c = c*(1 - .62*k0[..., None]) + co*.62*k0[..., None]; k = sst(.70, .42, q + .10*hard); c = c*(1 - .72*k[..., None]) + as_*.72*k[..., None]; em = sst(.990, .997, N3*.8 + .2*N2)*sst(.25, .6, s.soil)*(1-hard); c = c + np.array((.45, .075, .009), np.float32)*em[..., None]; a = a*.95
    return np.clip(c, 0, 1), np.clip(a, 0, 1), h
def burnt():
    """Soot, ash and splinters over whatever ground there is: for damage and for the rubble."""
    s = Sheet(9); R = random.Random(9); d = np.maximum(DQ, 0); a = np.clip(1.22 - d/(1.75 + 1.7*(N4-.35)), 0, 1); a = sst(0, .75, a*1.5 - .74*(.6*N1 + .4*N2)); fade = 1 - sst(6.7, 7.8, np.maximum(np.abs(X), np.abs(Y)) + .5*(N2-.5)); a *= fade*(.18 + .82*sst(.02, .92, np.clip(1.10 - d/2.8, 0, 1))); tongues = np.zeros_like(a)
    for i in range(13): t = R.uniform(-4.9, 4.9); q = R.randrange(4); x, y = [(t, -5.0), (5.0, t), (t, 5.0), (-5.0, t)][q]; dx, dy = [(0, -1), (1, 0), (0, 1), (-1, 0)][q]; u = (X-x)*dx + (Y-y)*dy; v = (X-x)*-dy + (Y-y)*dx; tongues = np.maximum(tongues, np.exp(-(v/(.34 + .20*u*.6))**2)*sst(R.uniform(1.6, 2.7), .1, u)*(u > -.3))
    a = np.maximum(a*.86, tongues*fade*sst(.20, .60, .5*N1 + .5*N2 + .25)); soot = np.array((.0155, .0135, .0125), np.float32)*(.75 + .6*N3)[..., None]; ash_ = np.array((.150, .140, .132), np.float32)*(.75 + .5*N3)[..., None]; k = sst(.70, .86, N2*.6 + N1*.4)*.85; s.c = soot*(1-k[..., None]) + ash_*k[..., None]; s.a = a*(.90 - .25*k); s.h = .01*(N3-.5); s.soil = a
    dens = lambda x, y: float(np.exp(-max(0, DQ[min(S-1, int((M/2-y)*K)), min(S-1, int((x+M/2)*K))])/1.0)); stones(s, 520, lambda x, y: dens(x, y)*.8, .018, .105, own("rockw", 2.3)*.95, 51); it = []
    while len(it) < 130:
        x, y = R.uniform(-7.2, 7.2), R.uniform(-7.2, 7.2)
        if DQ[int((M/2-y)*K), int((x+M/2)*K)] < .03 or R.random() > dens(x, y): continue
        q = R.uniform(0, 3.14); l = R.uniform(.05, .26); w = R.uniform(.012, .030); d_ = (math.cos(q), math.sin(q)); e = (-d_[1], d_[0]); it.append(([(x-d_[0]*l-e[0]*w, y-d_[1]*l-e[1]*w), (x+d_[0]*l*.8-e[0]*w, y+d_[1]*l*.8-e[1]*w), (x+d_[0]*l, y+d_[1]*l), (x+d_[0]*l*.8+e[0]*w, y+d_[1]*l*.8+e[1]*w), (x-d_[0]*l+e[0]*w, y-d_[1]*l+e[1]*w)], R.uniform(.5, 1.5), .02))
    m, b, h = s.polys(it); sh = cv2.GaussianBlur(cv2.dilate(m, np.ones((3, 3), np.uint8)), (0, 0), K*.012); s.c *= (1 - .4*sh)[..., None]; s.a = np.maximum(s.a, sh*.4); s.over(np.array((.030, .021, .015), np.float32)*b[..., None], m, h); em = sst(.966, .985, N3)*sst(.45, .8, a)*(1 - s.peb); s.c += np.array((.75, .12, .014), np.float32)*em[..., None]; return np.clip(s.c, 0, 1), np.clip(s.a, 0, 1), s.h
def bleed(c, a, r=6):
    """Colour spreads under the clear parts so that no dark rim appears where the decal ends."""
    f = (a > .02).astype(np.float32); k = c*f[..., None]; w = f.copy(); o, ow = k.copy(), w.copy()
    for q in (K*.05, K*.2, K*.8): n, m = cv2.GaussianBlur(k, (0, 0), q), cv2.GaussianBlur(w, (0, 0), q); t = (ow < .5)[..., None] & (m[..., None] > 1e-4); o = np.where(t, n/np.maximum(m, 1e-4)[..., None], o); ow = np.where(t[..., 0], 1, ow)
    return np.where(f[..., None] > 0, c, np.where(ow[..., None] > 0, o, c[a > .3].mean(0)))
EDGE = 1 - sst(7.55, 7.93, np.maximum(np.abs(X), np.abs(Y)))
def write(name, c, a, size=None):
    a = a*EDGE
    u = np.concatenate([np.round(G.l2s(bleed(c, a))*255), np.round(a*255)[..., None]], 2).astype(np.uint8)[..., [2, 1, 0, 3]]
    if size and size != S: u = cv2.resize(u, (size, size), interpolation=cv2.INTER_AREA)
    cv2.imwrite(OUT + name + ".png", u, [cv2.IMWRITE_PNG_COMPRESSION, 9]); return os.path.getsize(OUT + name + ".png")
def normal(name, h, size=None):
    h = cv2.GaussianBlur(h, (0, 0), 1.2); gx, gy = cv2.Sobel(h, cv2.CV_32F, 1, 0, ksize=3)/8*K, cv2.Sobel(h, cv2.CV_32F, 0, 1, ksize=3)/8*K; n = np.stack([-gx, gy, np.ones_like(gx)], 2); n /= np.linalg.norm(n, axis=2, keepdims=True); u = np.round((n*.5+.5)*255).astype(np.uint8)[..., ::-1]
    if size and size != S: u = cv2.resize(u, (size, size), interpolation=cv2.INTER_AREA)
    cv2.imwrite(OUT + name + ".png", u, [cv2.IMWRITE_PNG_COMPRESSION, 9])
LOOKS, WEATHERS = ("ruin", "age0", "alanthor", "feraldis", "runai"), ("clear", "rain", "snow", "dust", "ash")
def load(name):
    """A finished decal for the picture maker: linear colour and cover, and half its width in metres."""
    a = cv2.imread(OUT + name + ".png", cv2.IMREAD_UNCHANGED).astype(np.float32)/255; return np.concatenate([g2l(a[..., [2, 1, 0]]), a[..., 3:]], 2), M/2
if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); size = int(os.environ.get("SIZE", 1024))
    for k in (sys.argv[1].split(",") if len(sys.argv) > 1 else LOOKS + ("burnt",)):
        if k == "burnt": c, a, h = burnt(); print(k, write("Fortress_ground_burnt", c, a, size)//1000, "kB"); normal("Fortress_ground_burnt_normal", h, size); continue
        s = lay(k); normal(f"Fortress_ground_{k}_normal", s.h, size); print(k, {w: write(f"Fortress_ground_{k}_{w}", *weathered(s, w)[:2], size)//1000 for w in (os.environ.get("WX", "").split(",") if os.environ.get("WX") else WEATHERS)}, "kB", flush=True)
