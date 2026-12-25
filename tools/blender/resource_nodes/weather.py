# weather.py : rain, snow, dust and ash over a painted node, and over the ground it stands on.
# A layer is a complete set of colours, and for every texel the moment it arrives (1 = first, 0 = last), so one number brings the weather in.
# Snow, sand and ash are the maps' own: Fiendstone's snow, Yiel's and the citadel's sand, the Hollow's ash.
from skin import *
import light as Lt, ground as gr
from paint import A3, col, ramp, strokes, Sub
from kits import *
WX = ('clear', 'rain', 'snow', 'dust', 'ash')
# sun; sky, side, ground; how soft the sun is; light thrown back by the land. The numbers of the Fortress page.
LIGHT = {'clear': ((1, 1, 1), ((1, 1, 1),)*3, .022, (1, 1, 1)), 'rain': ((.56, .59, .63), ((1.25, 1.18, .96), (1.42, 1.24, 1.16), (1.6, 1.45, 1.2)), .10, (.62, .66, .72)), 'snow': ((.92, .93, .95), ((1.08, 1.08, .92), (1.2, 1.18, 1.05), (3.2, 3.2, 2.9)), .045, (.84, 1.0, 1.34)),
         'dust': ((.96, .92, .87), ((1.12, 1.06, .90), (1.3, 1.12, .96), (1.9, 1.6, 1.25)), .05, (1.0, .92, .80)), 'ash': ((.80, .73, .69), ((1.22, 1.08, .92), (1.32, 1.15, 1.02), (1.7, 1.4, 1.25)), .06, (.80, .74, .72))}
SAND = {'yiel': ('sav:Sand', (.80, .82, .82), 6.), 'forest': ('cit:4', (.80, .86, .84), 7.), 'citadel': ('cit:4', (.92, .94, .84), 7.), 'hollow': ('cit:4', (.80, .78, .74), 7.)}
SNOW = ('cit:12', (.90, .92, .82), 8.6); ASH = ('vol:2', (1.80, 1.95, 2.02), 7.5)
PALE = {'snow': (0., (1, 1, 1)), 'dust': (.55, (1.17, 1.03, .85)), 'ash': (.55, (1.01, 1.0, .96))}      # powder is paler than the ground it came from
SOLID = (HOST, SLATE, SCORIA, OLD, BRONZE, WOOD, CAP, CLAY, SOIL)


def light(w):
    s, a, soft, b = LIGHT[w]; return Lt.SUNC*np.array(s, f32), Lt.AMB*np.array(a, f32), soft, np.array(b, f32)


# ── what lies open to the sky, and how far below an edge a wall is ──
STEP, HALF = .01, 2.7


@njit(cache=True, fastmath=True)
def _top(T, H, step, half):
    n = H.shape[0]
    for t in range(len(T)):
        x0 = (T[t, 0, 0]+half)/step; y0 = (T[t, 0, 1]+half)/step; x1 = (T[t, 1, 0]+half)/step; y1 = (T[t, 1, 1]+half)/step; x2 = (T[t, 2, 0]+half)/step; y2 = (T[t, 2, 1]+half)/step; d = (x1-x0)*(y2-y0)-(x2-x0)*(y1-y0)
        if abs(d) < 1e-9: continue
        for y in range(max(0, int(min(y0, y1, y2)-.5)), min(n-1, int(max(y0, y1, y2)+.5))+1):
            for x in range(max(0, int(min(x0, x1, x2)-.5)), min(n-1, int(max(x0, x1, x2)+.5))+1):
                px = x+.5; py = y+.5; u = ((x1-px)*(y2-py)-(x2-px)*(y1-py))/d; v = ((x2-px)*(y0-py)-(x0-px)*(y2-py))/d; w = 1-u-v
                if u > -.02 and v > -.02 and w > -.02:
                    z = u*T[t, 0, 2]+v*T[t, 1, 2]+w*T[t, 2, 2]
                    if z > H[y, x]: H[y, x] = z


class Open:
    """Seen from straight above: the height of everything, and of the solid things alone."""
    def __init__(self, s):
        n = int(2*HALF/STEP); thin = np.array([c['thin'] for c in s.comps])[s.fcomp]; self.all, self.solid = [], []
        for v in range(len(s.models)):
            for out, pick in ((self.all, s.fpart == v), (self.solid, (s.fpart == v) & ~thin)): H = np.full((n, n), -1., f32); _top(s.V[s.F[pick]].astype(np.float64), H, STEP, HALF); out.append(H)

    def at(self, xy, part, solid=False):
        i = np.clip(((xy+HALF)/STEP).astype(int), 0, int(2*HALF/STEP)-1); o = np.empty(len(xy), f32)
        for v in range(len(self.all)): q = part == v; o[q] = (self.solid if solid else self.all)[v][i[q, 1], i[q, 0]]
        return o


def places(s):
    """Per texel: open to the sky (0..1), depth below the edge above it, a coordinate along the wall."""
    O = Open(s); N = s.N; nz = np.maximum(N[:, 2], .30); e = .045+.055*np.minimum(np.hypot(N[:, 0], N[:, 1])/nz, 2.6); o = np.zeros(s.n, f32); P = s.P
    for dx, dy in ((0, 0), (.05, 0), (-.05, 0), (0, .05), (0, -.05)): o += (O.at(P[:, :2]+A3(dx, dy), s.part) <= P[:, 2]+e)*.2
    h = N[:, :2]/np.maximum(np.hypot(N[:, 0], N[:, 1]), 1e-3)[:, None]; s.back = h; s.open = o.astype(f32); s.drop = (O.at(P[:, :2]-h*.075, s.part, True)-P[:, 2]).astype(f32); s.along = (P[:, 0]*h[:, 1]-P[:, 1]*h[:, 0]).astype(f32); s.O = O; return s


def lifted(s, m, v, thick):
    """The model with its open tops raised: snow has a body. Returns the raised corner heights."""
    V, F, mt, comp, smooth, st = m.arrays(); W = np.zeros(len(V)); key = {}; gid = np.empty(len(V), int); used = {}
    for i, f in enumerate(F):
        c = int(comp[i]); C = m.comps[c]
        if C['thin'] or mt[i] == SOIL: continue
        p = V[f]; n = np.zeros(3)
        for k in range(1, len(f)-1): n += np.cross(p[k]-p[0], p[k+1]-p[0])
        n /= np.linalg.norm(n)+1e-12
        if n[2] < .36: continue
        w = float(sst(.36, .72, n[2]))*{ORE: .35, CRYSTAL: .30, FRUIT: .35, CLAY: .5}.get(int(mt[i]), 1.)*min(1., float(np.min(C['dim']))/.20+.25); q = p.mean(0)
        for j, k in enumerate(f):
            a = p[j]+(q-p[j])*min(1., .05/max(np.linalg.norm(q-p[j]), 1e-6)); g = s.O.all[v][int(np.clip((a[1]+HALF)/STEP, 0, 539)), int(np.clip((a[0]+HALF)/STEP, 0, 539))]
            if g <= a[2]+.06: used[k] = max(used.get(k, 0.), w)
    for i, p in enumerate(V): gid[i] = key.setdefault((tuple(np.round(p*2000).astype(int))), len(key))
    top = np.zeros(len(key))
    for k, w in used.items(): top[gid[k]] = max(top[gid[k]], w)
    V = V.copy(); V[:, 2] += top[gid]*thick; return V


# ── cover ──
def even(x, y, a, b, off):
    """Patchy numbers spread evenly over 0..1: broad patches a metres wide, broken by b."""
    n = .64*fbm2(x/a+off, y/a-off)+.36*fbm2(x/b-off, y/b+off); return np.clip((n-.30)/.40, 0, 1)


# how much of an open top is covered, by what it is
COV = {'snow': {ORE: .50, CRYSTAL: .70, LEAF: .56, STRAW: .56, FRUIT: .36, CLAY: .80, SOIL: .0, WOOD: .72, CAP: .5, OLD: .42, BRONZE: .50, GILL: .4}, 'dust': {ORE: .44, CRYSTAL: .40, LEAF: .34, STRAW: .30, FRUIT: .30, CLAY: .55, SOIL: .0, GILL: .3}, 'ash': {ORE: .50, CRYSTAL: .46, LEAF: .48, STRAW: .44, FRUIT: .42, CLAY: .70, SOIL: .0, OLD: .6, BRONZE: .6, GILL: .4}}
BARE = {'snow': (.80, .78, .92), 'dust': (.80, .60, .62), 'ash': (.78, .62, .74)}      # how far a node keeps its own bed clear: supplies, iron, veilstone
FILM = {'snow': (.25, (1, 1, 1), .20), 'dust': (.30, (1.35, 1.12, .75), .24), 'ash': (.55, (1.0, .95, .92), .30)}      # how much colour bare earth loses, to what, and how much powder it takes
RULE = {'snow': dict(cov=.88, lo=.38, hi=.62, lip=.115, foot=.62, fh=.26, film=.05, soft=.045), 'dust': dict(cov=.74, lo=.58, hi=.90, lip=.050, foot=.72, fh=.58, film=.15, soft=.20), 'ash': dict(cov=.84, lo=.48, hi=.80, lip=.060, foot=.50, fh=.36, film=.14, soft=.13)}


def covered(s, w):
    """How much lies on each texel, when it gets there, and what of it hangs over an edge (0 at its top, 1 at its lower rim)."""
    r = RULE[w]; thin = np.array([c['thin'] for c in s.comps])[s.comp]; cov = np.full(s.n, r['cov'], f32)
    for m, k in COV[w].items(): cov[s.mat == m] = k
    if (s.mat == ORE).any(): k = {'snow': .34, 'dust': .16, 'ash': .24}[w]; near = sst(.10, .02, s.dore)*(s.mat != ORE)*(s.mat != SOIL); cov = cov+(np.minimum(cov, k+.16)-cov)*near; cov[s.mat == ORE] = k      # the metal must still say "iron": less stays on ore and on the rust round it
    x, y = s.P[:, 0]+s.rnd*9.7, s.P[:, 1]-s.rnd*6.1; big = even(x, y, .95, .27, 1.7); small = even(x, y, .24, .09, 4.1); U = np.where(thin | (s.mat == FRUIT), small, big); n3 = fbm3(s.P, 3.1, 3.)
    if (s.mat == CRYSTAL).any():                                                      # the stone's own warmth keeps its points clear
        i = s.mat == CRYSTAL; C = s.comps; g = lambda k: np.array([c[k] for c in C], f32)[s.comp[i]]; l = np.einsum('nji,nj->ni', g('ax'), s.P[i]-g('o')); h = np.clip(l[:, 2]/np.maximum(g('dim')[:, 2], .05), 0, 1); cov[i] *= sst(.92, .30, h)
    rd = np.isin(s.mat, (CLAY, FRUIT))*.20; up = sst(r['lo']+rd, r['hi']+rd, s.N[:, 2]+(n3-.5)*.20); up = np.where(thin, sst(.12, .55, s.N[:, 2])*sst(.18, .70, s.ST[:, 1]+(small-.5)*.3), up); X = cov*1.14*np.clip(s.open*1.25-.25*(s.open < .5), 0, 1)*up
    sf = r['soft']; top = sst(0, sf, X-U); order = np.clip(1-(U+.07)/np.maximum(X, 1e-3), 0, 1)
    # over the edge
    q = s.P[:, :2]-s.back*.075; x2, y2 = q[:, 0]+s.rnd*9.7, q[:, 1]-s.rnd*6.1; U2 = np.where(s.mat == FRUIT, even(x2, y2, .24, .09, 4.1), even(x2, y2, .95, .27, 1.7)); L = r['lip']*(.30+1.45*np.clip((fbm2(s.along*3.3+s.rnd*31, s.rnd*7+s.P[:, 2]*.3)-.28)/.44, 0, 1))*np.minimum(1, cov*1.1); t = s.drop/np.maximum(L, 1e-3)
    over = sst(1.0, .80, t)*(s.drop > -.10)*sst(.05, .25, s.drop+.12)*(s.N[:, 2] < .80)*(s.N[:, 2] > -.35)*(~thin)*sst(0, sf, cov*1.14-U2)*sst(.2, .6, s.open+.4*(s.drop > 0)); edge = np.clip(t, 0, 1)*over
    # heaped against the foot
    if (s.mat == SOIL).any(): i = s.mat == SOIL; far = (np.abs(s.P[i, 0])**2.5+np.abs(s.P[i, 1])**2.5)**.4; k = sst(.36, .78, {'snow': .84, 'dust': .56, 'ash': .74}[w]*(1-BARE[w][0]*sst(2.35, .75, far))+(U[i]-.5)*.22); top[i] = k*{'snow': .95, 'dust': .8, 'ash': .85}[w]; order[i] = .5+.4*k
    small_ = sst(.10, .50, np.array([k['dim'][2] for k in s.comps], f32)[s.comp])*np.where(s.mat == ORE, .55, 1.); f = small_*r['foot']*sst(r['fh']*(.30+1.15*big), .0, s.P[:, 2]-.05*n3)*(~thin)*(s.mat != CRYSTAL)*(s.mat != SOIL)*(s.N[:, 2] > -.3); m = np.maximum(np.maximum(top, over), f); order = np.maximum(order*(top > .02), np.maximum(np.clip(.62-.4*edge, 0, 1)*(over > .02), .30*(f > .02))); return m, order, edge, top, sst(1.55, 1.0, t)*(t > 1.)*sst(.05, .25, s.drop)*(cov > .3)*(~thin)*sst(0, sf, cov*1.14-U2)


def laid(s, w, land):
    """The colour of what lies there: the maps' own picture of it, its brushwork large and soft."""
    nm, t, tile = {'snow': SNOW, 'dust': SAND[land], 'ash': ASH}[w]; a = sample(nm, s.P[:, 0]/tile+s.rnd*.31, (s.P[:, 1]+s.P[:, 2]*.6)/tile+s.rnd*.17)*A3(*t); l = tex(nm).reshape(-1, 3).mean(0)*A3(*t); p, tt = PALE[w]; a = mix(a, lum(a)*A3(*tt), np.float32(p)); l = l+(float(l @ A3(.2127, .7152, .0722))*A3(*tt)-l)*p; k = np.abs((a @ A3(.2127, .7152, .0722))/float(l @ A3(.2127, .7152, .0722))-1); return mix(a, l*np.ones((s.n, 1), f32), sst(.10, .32, k)*.9)      # the pebbles in the picture stay on the ground


SOFT = .35


def arrives(order, amount):
    """How much of the weather is there on each texel, for an amount from 0 to 1."""
    return sst(0, 1, (order-1+amount*(1+SOFT))/SOFT)


def lum(c): return (c @ A3(.2127, .7152, .0722))[:, None]


def weathered(s, land, res, w, c, glow):
    """Colours in this weather, glow in this weather, order of arrival."""
    if w == 'clear': return c, glow, np.ones(s.n, f32)
    if not hasattr(s, 'open'): places(s)
    leaf = np.isin(s.mat, (LEAF, STRAW)); cact = s.pal == P_CACTUS; n3 = fbm3(s.P, 2.4, 6.); L = lum(c)
    if w == 'rain': return rained(s, land, res, c, glow, leaf, n3, L)
    m, order, edge, top, under = covered(s, w); q = laid(s, w, land); c0 = c
    # plants lose their sap
    k, tint = {'snow': (.30, (1.00, .98, .92)), 'dust': (.46, (1.45, 1.16, .70)), 'ash': (.58, (.92, .80, .72))}[w]; i = leaf | (s.mat == FRUIT); d = np.where(leaf, k, k*.30)*i*(.55+.9*(n3-.05)); d = np.where(leaf & cact, d*.5, d); c = mix(c, L*A3(*tint), np.clip(d, 0, .85))
    film = RULE[w]['film']*(.35+.65*np.clip(s.N[:, 2], 0, 1))*(.4+1.2*n3); film = np.where(s.mat == CRYSTAL, film*{'snow': .7, 'dust': .9, 'ash': 1.5}[w], film); e = s.mat == SOIL; c = mix(c, q, np.clip(film, 0, .5)*(~e))
    if e.any(): d, tt, k = FILM[w]; v = mix(c0[e], L[e]*A3(*tt), np.float32(d)); c[e] = mix(v, q[e], k*(.5+n3[e]))
    if w == 'snow':
        c = c*mix(np.ones(3, f32), A3(.52, .56, .70), (under*.62)[:, None])
        # soft and round: bright along its brow, blue where it turns under
        r = sst(.30, .85, s.lit); b = strokes(s, 3.2, 11.); shade_ = np.clip(1.02+.16*(b-1)+.10*r-.30*sst(.45, 1., edge)-.10*sst(.5, .15, s.ao), .55, 1.25); q = q*shade_[:, None]; q = mix(q, q*A3(.74, .84, 1.04), sst(.35, 1., edge)*.9); q = mix(q, q*A3(.84, .91, 1.04), sst(.75, .35, s.ao)); q = q*mix(A3(.90, .95, 1.03), A3(1.06, 1.03, .98), sst(.3, .7, fbm2(s.P[:, 0]*1.3+s.rnd*5, s.P[:, 1]*1.3+s.P[:, 2])))
        if res == 'veilstone': k = sst(.55, .04, s.dcry)*.55; q = mix(q, q*A3(.55, 1.02, 1.06), k)
        i = s.mat == CRYSTAL
        if i.any(): fr = sst(.62, .30, np.clip(s.P[:, 2]/1.5, 0, 1)+(n3-.5)*.5)*i; c = mix(c, col('#A9D3E6'), fr*.26)
    elif w == 'dust':
        c = c*mix(np.ones(3, f32), A3(.72, .66, .62), (under*.40)[:, None]); b = strokes(s, 3.0, 12.); q = q*np.clip(1.0+.22*(b-1)+.08*sst(.3, .8, s.lit)-.16*sst(.5, 1., edge)-.12*sst(.6, .2, s.ao), .6, 1.2)[:, None]
    else:
        run = sst(.52, .74, fbm2(s.along*4.4+s.rnd*17, s.P[:, 2]*.55)); c = c*(1-.34*run*sst(.6, .2, s.N[:, 2])*sst(.75, .0, np.clip(s.drop, 0, 9))*(~leaf))[:, None]; c = c*mix(np.ones(3, f32), A3(.60, .57, .58), (under*.5)[:, None]); b = strokes(s, 3.4, 13.); fl = sst(.70, .80, noise2(s.P[:, 0]*23+s.rnd*9, s.P[:, 1]*23+s.P[:, 2]*17))
        q = q*np.clip(1.0+.24*(b-1)+.10*sst(.3, .8, s.lit)-.22*sst(.4, 1., edge)-.14*sst(.6, .2, s.ao)-.10*fl*sst(.4, .9, m), .5, 1.25)[:, None]
    f = mix(c, q, np.clip(m, 0, 1)*({'snow': 1., 'dust': .92, 'ash': .94}[w])); g = glow*(1-m*{'snow': .55, 'dust': .60, 'ash': .72}[w])*{'snow': 1.05, 'dust': .88, 'ash': .78}[w]
    return np.clip(f, .004, .92), np.clip(g, 0, 1), np.clip(np.where(m > .03, order, .34+.25*n3), 0, 1)


def rained(s, land, res, c, glow, leaf, n3, L):
    drink = np.ones(s.n, f32)
    for m, k in {ORE: 1.0, CRYSTAL: .30, LEAF: .62, STRAW: .70, FRUIT: .40, CLAY: .95, BRONZE: .8, CAP: 1.1, SOIL: 1.12}.items(): drink[s.mat == m] = k
    flat = sst(.62, .90, s.N[:, 2]); st = np.clip((fbm2(s.along*3.6+s.rnd*21, s.P[:, 2]*.42+s.rnd*3)-.30)/.40, 0, 1); wet = drink*(.34+.66*s.open*flat+.52*(1-flat)*st*sst(1.6, .0, np.clip(s.drop, 0, 9))); wet = np.clip(wet*(.80+.4*n3), 0, 1.15)
    f = np.maximum(L+(c-L)*(1+np.where(leaf, .08, .24)*wet)[:, None], .002)*(1-.50*np.minimum(wet, 1))[:, None]*mix(np.ones(3, f32), A3(.93, .98, 1.08), wet)
    if res == 'iron': k = sst(1.25, 2.1, c[:, 0]/np.maximum(c[:, 2], 1e-3))*np.where(s.mat == ORE, 1., 0. if land == 'yiel' else sst(.5, .05, s.dore)); f = f*mix(np.ones(3, f32), A3(1.55, 1.10, .86), k)      # wet rust glows
    # the sky in the wet: a dull sheen on what lies level, water standing in the hollows of the broad tops, a glint along the edges
    sky = A3(.240, .285, .318); b = strokes(s, 2.6, 15.); big = np.array([min(np.sort(k['dim'])[1], 2.) for k in s.comps], f32)[s.comp]; thin = np.array([k['thin'] for k in s.comps])[s.comp]; sheen = np.where(s.mat == LEAF, .30, np.where(s.mat == SOIL, .22, np.where(s.mat == ORE, .22, 1.)))*flat*s.open*(~thin)*np.clip(.18+.55*(b-1)+.30*(n3-.4), 0, .5)*np.minimum(1, drink); f = mix(f, sky*.86, sheen*.70)
    U = even(s.P[:, 0]+s.rnd*8.3, s.P[:, 1]-s.rnd*5.9, .60, .20, 7.3); p = .62*sst(.17, .08, U)*sst(.90, .965, s.N[:, 2])*(s.open > .7)*sst(.22, .40, big)*sst(.36, .10, s.lit)*(~thin)*np.isin(s.mat, (HOST, SLATE, SCORIA, WOOD, CAP)); f = mix(f, f*.62, sst(.34, .14, U)*(s.N[:, 2] > .9)*sst(.22, .40, big)*.6*(s.open > .7)); f = mix(f, mix(f*.6, sky*(1+.5*(b-1))[:, None], .62), p)
    e = np.clip(s.lit*(1+1.5*(fbm3(s.P, 7., 5.)-.45)), 0, 1); f = mix(f, A3(.50, .57, .64), sst(.66, .98, e*(.55+.9*fbm3(s.P, 2.3, 8.)))*s.open*np.where(s.mat == CRYSTAL, .50, .34)*np.where(np.isin(s.mat, (BRONZE, LEAF)), .5, 1.)*(~thin)); run = sst(.70, .84, st)*(1-flat)*sst(1.0, .1, np.clip(s.drop, 0, 9))*sst(-.02, .06, s.drop); f = mix(f, sky*.9, run*.24*np.isin(s.mat, (HOST, SLATE, SCORIA, WOOD, OLD)))
    if leaf.any(): z = noise2(s.P[:, 0]*31+s.rnd*7, s.P[:, 1]*31+s.P[:, 2]*23); f = mix(f, A3(.55, .64, .60), sst(.74, .90, z)*sst(.30, .8, s.ST[:, 1])*sst(.2, .7, s.N[:, 2])*s.open*leaf*.50)
    i = s.mat == FRUIT; f = mix(f, A3(.80, .80, .78), sst(.90, .97, s.N[:, 2])*sst(.45, .60, n3)*i*.34); return np.clip(f, .004, .9), np.clip(glow*1.08, 0, 1), np.clip(.25+.55*s.open*flat+.35*(1-flat)*st-.35*p, 0, 1)


# ── the ground ──
def ground(land, w, x, y, nodes=(), seed=0., when=False):
    """gr.ground in this weather: colour, tilt, glow."""
    g, glow = gr.ground(land, x, y, nodes, seed, raw=True); N, R = gr.N, gr.R; paint = np.array(gr.PAINT[land], f32)
    if w == 'clear': g[..., :3] *= paint; return (g[..., :3], g[..., 3:5], glow)+((np.ones(x.shape, f32),) if when else ())
    near = {k: np.zeros(x.shape, f32) for k in RES}
    for at, res in nodes:
        q = (abs(x-at[0]) < 3.9) & (abs(y-at[1]) < 3.9)
        if q.any(): r = R(x[q][None], y[q][None], at, 1., .42, at[0]*3.1+at[1])[0]; near[res][q] = np.maximum(near[res][q], sst(2.35, .75, r))
    n1 = N(x, y, .19, 11.+seed); n2 = N(x, y, .62, 4.+seed); inv = 1/paint
    if w == 'rain':
        c = g[..., :3]; L = (c @ A3(.2127, .7152, .0722))[..., None]; h = g[..., 5]; wet = np.clip(.62+.5*(.5-h), .3, .95)[..., None]; c = np.maximum(L+(c-L)*1.04, .002)*(1-{'forest': .30, 'hollow': .42}.get(land, .52)*wet)*A3(.93, .98, 1.10); z = .60*N(x, y, .52, 5.+seed)+.33*N(x, y, 1.15, 9.+seed)+.07*N(x, y, 2.6, 8.+seed)+.03*(h-.5)+.05*(n1-.5)-.050*near['supply']-.036*near['iron']-.028*near['veilstone']+{'forest': .052, 'yiel': .034}.get(land, .010)*(1-np.maximum(np.maximum(near['supply'], near['iron']), near['veilstone'])); a = np.float32(.332); p = sst(a, a-.012, z)[..., None]; rim = (sst(a-.002, a-.010, z)*sst(a-.024, a-.012, z))[..., None]; c = c*(1-.42*sst(a+.05, a, z)[..., None]); sky = A3(.106, .121, .112)*inv*(1+1.5*(N(x, y, .55, 2.)-.5)[..., None]); lit = near['veilstone'][..., None]
        c = c+(c*.42+sky*.80-c)*p*.90; c = c+(A3(.012, .165, .205)-c*.10)*p*lit*.75; c = c+sky*.60*rim*.30; g[..., :3] = c; g[..., 3:5] *= 1-.95*p; glow = glow*(1+.25*p[..., 0]); order = np.clip(.42+.45*(.5-h)+.5*(n2-.5)-.30*p[..., 0], 0, 1)
    else:
        t = {'snow': SNOW, 'dust': SAND[land], 'ash': ASH}[w]; q = gr.lay(t[0], x, y, t[2]*1.12, .4, (.21, .37)); k = A3(*t[1])*inv*{'snow': 1.02, 'dust': 1.0, 'ash': 1.0}[w]; mean = q[..., :3].reshape(-1, 3).mean(0)*k
        dry, dt, film = FILM[w]; dt = A3(*dt); p, tt = PALE[w]; lq = (q[..., :3] @ A3(.2127, .7152, .0722))[..., None]; q[..., :3] += (lq*A3(*tt)-q[..., :3])*p; lm = float(lq.mean()); far = sst(.10, .32, np.abs(lq/lm-1))*{'snow': .3, 'dust': .3, 'ash': .75}[w]; q[..., 3:5] *= {'snow': 1., 'dust': .8, 'ash': .55}[w]; mean = q[..., :3].reshape(-1, 3).mean(0); q[..., :3] += (mean-q[..., :3])*far; mean = mean*k; c = g[..., :3]; L = (c @ A3(.2127, .7152, .0722))[..., None]; c = c+(L*dt-c)*dry; g[..., :3] = c+(mean-c)*film*(.5+n2)[..., None]
        bare = (1-BARE[w][0]*near['supply'])*(1-BARE[w][1]*near['iron'])*(1-BARE[w][2]*near['veilstone'])
        if w == 'snow': W = np.clip(.72+(n1-.5)*2.9+(n2-.5)*.9, 0, 1); W = W*bare
        elif w == 'dust': a = N(x*.55+y*.18, y*1.25-x*.10, .30, 7.+seed); W = np.clip(.44+(a-.5)*3.0+(n2-.5)*.6, 0, 1); W = W*bare
        else: W = np.clip(.66+(n1-.5)*2.6+(n2-.5)*.9, 0, 1); W = W*bare
        W = W.astype(f32); g = gr.cover(g, q, W, {'snow': .30, 'dust': .42, 'ash': .42}[w], k)
        glow = glow*(1-.75*sst(.35, .75, W)); order = np.clip(.08+.80*W+.45*(n2-.5)+.25*(g[..., 5]-.5), 0, 1)
    g[..., :3] *= paint; return (g[..., :3], g[..., 3:5], glow)+((order.astype(f32),) if when else ())
