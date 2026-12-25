# paint.py : the colours of the 48 nodes. Stone follows the maps' shaders to the number (TWBS_RockColour, TWBCitadelRock,
# TWBCitadelStone, TWBVolcanoRock and their materials as they stood on 25 December 2026), at the maps' own size of brush.
# Everything else is chosen as it should look on the screen and turned into paint by light.albedo_for.
from skin import *
A3 = lambda *v: np.array(v, f32)
_mem = {}


def col(h, n=(.36, -.52, .775)):
    if (h, n) not in _mem: _mem[h, n] = albedo_for(h, n).astype(f32)
    return _mem[h, n]


def ramp(v, hexes, xs=None):
    R = np.array([col(h) for h in hexes], f32); xs = np.linspace(0, 1, len(hexes)) if xs is None else np.asarray(xs, f32); return np.stack([np.interp(v, xs, R[:, i]) for i in range(3)], 1).astype(f32)


def strokes(s, tile=3.4, seed=0., name='sav:Rock Face', P=None):
    """The maps' own brushwork as light and dark round 1, for things the maps do not have."""
    c = tri(name, s.P if P is None else P, s.N, tile, np.c_[s.rnd*7.1+seed, s.rnd*3.3, s.rnd*5.7-seed]); l = c @ A3(.2127, .7152, .0722); return np.clip(l/max(float(l.mean()), 1e-4), .35, 1.9)


# ── stone, by the maps' rules ──
def worn(s, c, light, k, under, d, soft=.55):
    """Edges that look up catch a brush of light, edges that look down go dark; neither along an unbroken line."""
    n = fbm3(s.P, 3.6, 1.3); q = fbm3(s.P, 11., 4.); r = np.clip(s.lit*(1+soft*(n-.42)*2.4+(q-.5)*.5), 0, 1); u = np.clip(s.dark*(1+soft*(n-.5)*1.6), 0, 1)
    c = mix(c, np.minimum(c*A3(*light), 1.), sst(.16, .52, r)*k); return mix(c, A3(*under), sst(.22, .75, u)*d)


def height(s, own=.60):
    return sst(0, .95, own*s.g+(1-own)*s.rise)[:, None]


def sandstone(s):
    c = tri('sav:Rock Face', s.P, s.N, 7.0, np.c_[s.rnd*3.7, s.rnd*2.3, s.rnd*5.1])
    c = c*mix(A3(.56, .47, .56), A3(1.22, 1.15, 1.04), height(s)); c *= mix(A3(.88, .86, .88), A3(1.10, 1.06, 1.00), s.tone[:, None]); c *= mix(A3(.93, .92, .94), A3(1.07, 1.04, .98), s.facet[:, None])
    band = fbm2((s.P[:, 0]+s.P[:, 1]*.83)*.05+3, s.P[:, 2]*1.7); c *= mix(A3(.80, .76, .78), A3(1.14, 1.09, 1.02), sst(.38, .62, band)[:, None])
    c = worn(s, c, (1.62, 1.55, 1.36), .52, (.085, .040, .050), .50); c = A3(.905, .680, .752)*np.maximum(c, 1e-3)**A3(1.085, .908, .911); l = (c @ A3(.2127, .7152, .0722))[:, None]; c = (l+(c-l)*.88)*.84
    n = fbm2(s.P[:, 0]*.9+s.rnd*3, s.P[:, 1]*.9); w = s.N[:, 2]+(n-.5)*.55+(noise2(s.P[:, 0]*5, s.P[:, 1]*5)-.5)*.26; m = sst(-.05, .07, w-.90)*sst(.35, .70, s.g)*sst(.25, .6, s.sky)*(1-.55*sst(.25, .7, s.lit))
    return mix(c, sample('sav:Earth', s.P[:, 0]/6.5+s.rnd, s.P[:, 1]/6.5)*A3(.80, .80, .82), m*.88)


def crag(s):
    """The forest bank: slice 9, moss and needles on what lies level."""
    c = tri('cit:9', s.P, s.N, 7.0, np.c_[s.rnd*3.1, s.rnd*1.9, s.rnd*4.3])*A3(1.02, 1.00, .92)
    c *= mix(A3(.56, .54, .62), A3(1.20, 1.17, 1.10), height(s)); c *= mix(A3(.86, .87, .90), A3(1.12, 1.08, 1.02), s.tone[:, None]); c *= mix(A3(.92, .93, .96), A3(1.08, 1.05, .99), s.facet[:, None])
    c = worn(s, c, (1.62, 1.55, 1.36), .60, (.024, .029, .046), .50)*A3(.95, .93, .89)
    p = fbm2(s.P[:, 0]*.9+s.rnd*5, s.P[:, 1]*.9); moss = sample('cit:0', s.P[:, 0]/7, s.P[:, 1]/7); q = s.N[:, 2]+(p-.5)*.55+(noise2(s.P[:, 0]*6, s.P[:, 1]*6)-.5)*.30-(1.02-.42*(.12+.50*((s.rnd*7.3) % 1)))
    m = sst(-.05, .07, q)*sst(.30, .65, s.g)*sst(.2, .5, s.sky)*(1-.80*sst(.28, .62, s.lit*(1+(noise2(s.P[:, 0]*7, s.P[:, 1]*7)-.5)*1.2))); s.moss = m; g = mix(moss*A3(1.5, 1.6, 1.2), sample('cit:1', s.P[:, 0]/6, s.P[:, 1]/6)*A3(1.3, 1.2, 1.05), sst(.54, .74, p)); lip = sst(.02, .4, m)*(1-sst(.4, .98, m)); g = g*mix(1.34, 1.0, sst(.15, .9, s.rise))[:, None]
    return mix(c, g, m)*(1-.28*lip[:, None])


def lavarock(s, columns=False):
    c = tri('vol:10' if columns else 'vol:14', s.P, s.N, 5.6 if columns else 6.2, np.c_[s.rnd*17.3, s.rnd*23.7, s.rnd*9.1])
    gain, side, foot, head, edge, under = (.86, .70, A3(.58, .55, .62), A3(1.16, 1.12, 1.06), (1.70, 1.60, 1.48), (.022, .020, .026)) if columns else (.72, .95, A3(.56, .53, .58), A3(1.12, 1.06, 1.0), (1.62, 1.50, 1.38), (.020, .017, .021))
    c = c*gain*mix(np.float32(side), np.float32(1.), np.clip(s.N[:, 2]*1.4, 0, 1))[:, None]*mix(foot, head, height(s))*mix(.80, 1.20, s.tone)[:, None]; c *= mix(A3(.93, .96, 1.08), A3(1.09, 1.0, .92), ((s.tone+s.rnd)*7.31 % 1)[:, None])
    c = worn(s, c, edge, .74, under, .55); a, b = (A3(.631, .681, .853), A3(.854, .877, 1.023)) if columns else (A3(.603, .630, .736), A3(.839, .849, .957)); c = a*np.maximum(c, 1e-3)**b
    q = s.N[:, 2]+(fbm2(s.P[:, 0]*.9, s.P[:, 1]*.9+s.P[:, 2]*.31)-.5)*.8-(1.02 if columns else 1.0); d = sst(0, .16, q)*sst(.55, .80, s.N[:, 2])*sst(.3, .6, s.sky)*.80*(1-.6*sst(.2, .7, s.lit))
    return mix(c, sample('vol:2', s.P[:, 0]/8, s.P[:, 1]/8)*1.25, d)


def scoria(s):
    c = tri('vol:3', s.P, s.N, 5.0, np.c_[s.rnd*3, s.rnd*5, s.rnd*7])*mix(A3(1.0, .92, .92), A3(1.75, 1.40, 1.28), (.5*s.tone+.5*s.facet)[:, None])*mix(.72, 1.18, sst(0, 1, s.g))[:, None]; return worn(s, c, (1.7, 1.45, 1.3), .62, (.03, .015, .015), .5)


def slate(s, old=False):
    """The ruined citadel's masonry: slice 15, cool and warm block by block, dust on every ledge and against every foot."""
    c = tri('cit:15', s.P, s.N, 5.6, np.c_[s.tone*17.1, s.tone*9.3, s.tone*5.7])*A3(.84, .83, .78)*mix(.76, 1.24, s.tone)[:, None]; c *= mix(A3(.93, .98, 1.08), A3(1.10, 1.02, .90), (s.tone*7.31 % 1)[:, None]); c *= mix(A3(.80, .79, .84), A3(1.13, 1.10, 1.05), sst(0, .85, .4*s.g+.6*s.rise)[:, None])
    if old: c = mix(c*A3(1.55, 1.28, 1.05), A3(.34, .245, .172), .5)
    st = sst(.56, .74, fbm2((s.P[:, 0]+s.P[:, 1]*.83)*1.9, s.P[:, 2]*.2)); c = mix(c, A3(.050, .052, .066), st*.42*sst(.5, .1, s.N[:, 2]))
    c = worn(s, c, (1.95, 1.86, 1.68), .86, (.020, .020, .030), .66); gr = fbm3(s.P, 1.3, 2.); c = mix(c, A3(.33, .235, .155), sst(.30, 0., s.P[:, 2])*sst(.30, .62, gr)*.70); c = A3(.735, .725, .770)*np.maximum(c, 1e-3)**A3(.973, .975, 1.06)*A3(.70, .715, .75)
    l = sst(.62, .86, s.N[:, 2]+(gr-.5)*.55)*.78*sst(.25, .55, s.sky); return mix(c, sample('cit:4', s.P[:, 0]/7+s.tone, s.P[:, 1]/7)*A3(.86, .88, .92)*(1-.22*sst(.62, .50, sample('cit:14', s.P[:, 0]/2.6+s.tone*3, s.P[:, 1]/2.6)[:, 1]/.18))[:, None], np.minimum(1, l*1.2)*mix(.55, 1., sst(.30, .62, gr))*(1-.35*sst(.2, .7, s.lit)))


def bed_stone(s):
    """Under the citadel's iron: the same slate, rough from the quarry, warmer and paler."""
    return slate(s)


def gate_paint(s, straps):
    """The fallen gate, as the map paints its own: dark plates eaten by rust, brass-brown straps."""
    b = strokes(s, 3.0, 2.); n = fbm3(s.P, 1.9, 7.); q = fbm3(s.P, 7., 2.)
    if straps: c = ramp(np.clip(.52+(b-1)*.55+(n-.5)*.5, 0, 1), ('#46301F', '#6E4A28', '#936839', '#BE9152')); c = mix(c, col('#8A4A26'), sst(.50, .66, fbm3(s.P, 2.6, 3.))*.6)
    else: c = mix(ramp(np.clip(.45+(b-1)*.6, 0, 1), ('#23262E', '#3A4049', '#566070')), ramp(np.clip(.5+(q-.5)*1.2+(b-1)*.4, 0, 1), ('#5B2B1A', '#93471F', '#C06C2E')), sst(.40, .60, n+(q-.5)*.35))
    return worn(s, c, (1.8, 1.65, 1.4), .75, (.015, .012, .014), .55)


def shade(s, c, dark=(.46, .44, .56), k=1., lo=.18, hi=.82):
    """Soft painted shade where little light gets: tinted, never black."""
    a = sst(lo, hi, np.clip(s.ao, 0, 1)); return c*mix(np.ones(3, f32), mix(A3(*dark), np.ones(3, f32), a[:, None]), k)


# ── iron ──
def stained(s, c, k=1., reach=1., tint=(1.02, .62, .38), add=(.036, .012, .003)):
    """Rust run out of the ore into the stone beside and under it."""
    n = fbm3(s.P, 2.2, 5.); run = fbm2((s.P[:, 0]-s.P[:, 1]*.7)*4.6+3, s.P[:, 2]*.7); q = fbm3(s.P, 6.5, 8.); d = s.dore/reach+(n-.5)*.40+(q-.5)*.30; near = sst(.22, .02, d)*sst(-.16, -.02, s.uore+(1-s.N[:, 2])*.4)*mix(.18, 1., sst(.42, .60, fbm3(s.P, 1.25, 12.))); fall = sst(.60, .05, d+(run-.5)*.6)*sst(-.02, .12, s.uore)*sst(.44, .60, run); m = np.clip(near*.62+fall*.85, 0, 1)*k; c = mix(c, c*A3(*tint)+A3(*add), m)
    return mix(c, c*A3(.42, .38, .42), sst(.040, .006, s.dore+(n-.5)*.02)*.6*k)


def ore(s, rust=1., dust=None):
    """The same on every map: blue-dark iron in flat brushed faces, a dull shine where an edge catches the sky, rust in the hollows."""
    w = .5+.5*s.N[:, 2]; b = strokes(s, 3.6, 1.); v = np.clip(.05+.52*w+(s.facet-.5)*.34+(s.tone-.5)*.22+(b-1)*.42+.08*(s.rise-.4), 0, 1)
    c = ramp(v, ('#23262D', '#393F49', '#58606D', '#7E8893', '#A6AFB5')); n = fbm3(s.P, 1.9, 9.); q = fbm3(s.P, 6.0, 2.); m = np.clip(sst(.52-.06*(rust-1)*4, .68-.06*(rust-1)*4, n*.66+q*.34+(1-s.ao)*.24-s.lit*.16+(.25-s.N[:, 2])*.05)*min(rust, 1.15), 0, 1)
    c = mix(c, ramp(np.clip(.10+.72*w+(b-1)*.6+(q-.5)*.5, 0, 1), ('#4A2419', '#7E3E22', '#AD6233', '#CB8A52')), m*.86)
    e = sst(.48, .86, s.lit*(1+1.3*(q-.45)+(n-.5)*.8)); c = mix(c, np.minimum(c*A3(1.75, 1.72, 1.62)+A3(.030, .034, .038), .8), e*.50*(1-.35*m)); c = mix(c, col('#1E222B'), sst(.35, .9, s.dark)*.30)
    if dust: nm, t, tile, k = dust; g = fbm2(s.P[:, 0]*1.7+s.rnd*3, s.P[:, 1]*1.7+5); c = mix(c, sample(nm, s.P[:, 0]/tile+s.rnd, s.P[:, 1]/tile)*A3(*t), sst(.80, .97, s.N[:, 2])*sst(.46, .66, g+(b-1)*.25)*sst(.3, .6, s.sky)*(1-.8*sst(.2, .6, s.lit))*k)
    return shade(s, c, (.66, .60, .66), 1.)


# ── veilstone ──
def crystal_paint(s):
    """Dark and deep at the foot, pale at the point. Colour, and how strongly it glows (0..1; the game multiplies that by its cyan)."""
    C = s.comps; g = lambda k: np.array([c[k] for c in C], f32)[s.comp]; ax, o, dm = g('ax'), g('o'), g('dim'); l = np.einsum('nji,nj->ni', ax, s.P-o); h = np.clip(l[:, 2]/np.maximum(dm[:, 2], .05), 0, 1); r = np.maximum(dm[:, 0], .06)
    # long planes inside the stone, drawn out along it, and here and there a bright veil between two of them
    q = np.c_[l[:, 0]/r*.80, l[:, 1]/r*.80, l[:, 2]*.42]+s.rnd[:, None]*17+s.facet[:, None]*5; _, e, plane = worley(q); veil = sst(.060, .0, e)*sst(.45, .7, fbm3(s.P, 1.3, 4.)); b = strokes(s, 4.2, 3.); w = .5+.5*s.N[:, 2]
    big = sst(.25, 1.6, dm[:, 2]); rise = sst(0, 1.5, s.P[:, 2]); v = np.clip(-.05+(.26+.30*big)*h**1.35+.16*rise+.20*w+(s.facet-.5)*.18+(plane-.5)*.16+(b-1)*.22+(s.tone-.5)*.08, 0, 1)
    c = ramp(v, ('#0C2C40', '#115066', '#1B7F94', '#46B2BF', '#93DEE0', '#D6F4F0'), (0, .18, .40, .62, .82, 1.)); c = mix(c, col('#86DCDF'), veil*(.10+.40*h))
    e = np.clip(s.lit+s.dark*.45, 0, 1); e = sst(.30, .75, e*(1+.9*(fbm3(s.P, 4., 2.)-.45))); c = mix(c, col('#D9F6F2'), e*(.22+.50*h)); c = shade(s, c, (.38, .54, .66), 1.)
    glow = np.clip(.015+.15*h**2.2+.15*e*(.15+.85*h)+.12*veil*h+.08*(plane-.4)*h*h, 0, 1)*sst(0, .35, s.ao+.08); return c, glow


def lit_by(s, c, k=.85):
    """Rock beside the crystal takes a little of its colour."""
    m = sst(.42, .03, s.dcry)*k; return mix(c, c*A3(.62, 1.10, 1.22)+A3(.000, .030, .040), m)


# ── what grows, and what people left ──
# as seen in the sun: root, body, tip; how strong the middle rib shows
LEAF_ = {'cactus': ('#3F5F4B', '#5E8C68', '#A9C489', .0), 'melonleaf': ('#46612B', '#74943A', '#B7C163', .8), 'sorghum': ('#6E6128', '#A48E3B', '#D9C673', .5), 'aloe': ('#3F6E68', '#6FA095', '#CBD3AE', .25), 'fern': ('#2C5530', '#5D9140', '#AECB6B', .8), 'berry': ('#264A2A', '#52803A', '#A4C05C', .6),
         'gourdleaf': ('#2A4E3A', '#4E8450', '#A2C07A', .8), 'wheat': ('#2F4A38', '#8A9044', '#E6CB78', .2), 'ashvine': ('#3F5828', '#77953A', '#BCC873', .9), 'rosette': ('#587268', '#9AB59E', '#E2EBD0', .3), 'russet': ('#6B2A1C', '#A94A28', '#E0945A', .0), 'ear': ('#B38537', '#DDB75C', '#FBEBB2', .0)}
from kits import *
PLANT = {P_CACTUS: 'cactus', P_VINE: 'melonleaf', P_SORGHUM: 'sorghum', P_ALOE: 'aloe', P_FERN: 'fern', P_BERRY: 'berry', P_GOURDLEAF: 'gourdleaf', P_WHEAT: 'wheat', P_ASHVINE: 'ashvine', P_ROSETTE: 'rosette', P_SEED: 'ear'}
# flesh, shaded side, sheen; stripes
FRUIT_ = {F_FLESH: ('#C93A3C', '#8E1F2C', '#EE7E68', 0), F_PEAR: ('#C53A4C', '#741C38', '#F7A698', 0), F_MELON: ('#C3D69A', '#5F7F4B', '#F6F5D6', 9), F_REDBERRY: ('#DC3B2E', '#7E1626', '#FFBFA8', 0), F_CAPORANGE: ('#E08A3A', '#97462C', '#FFE3AE', 0), F_GOURD: ('#DD7730', '#8E3A22', '#FFD59A', 0), F_GOLD: ('#E3B63E', '#8E6026', '#FFF3B4', 0), F_ALOEFLOWER: ('#E2583A', '#8E2C2C', '#FFC58A', 0)}


def leafy(s, land):
    t = np.clip(s.ST[:, 1], 0, 1); x = np.abs(s.ST[:, 0]-.5)*2; c = np.zeros((s.n, 3), f32); thin = np.array([k['thin'] for k in s.comps])[s.comp]; b = strokes(s, 2.6, 5.)
    for k in np.unique(s.pal):
        i = s.pal == k; nm = PLANT.get(int(k), 'berry'); nm = 'russet' if nm == 'ear' and land == 'yiel' else nm; r, o, p, rib = LEAF_[nm]
        if nm in ('cactus', 'russet', 'ear'):                                     # a body, not a blade: light on its rim and its sunny side
            w = .5+.5*s.N[i, 2]; v = np.clip(.05+.55*w+.30*sst(.55, 1., t[i])+(b[i]-1)*.35+(s.tone[i]-.5)*.18, 0, 1); q = ramp(v, (r, o, p), (0, .52, 1.))
            if nm == 'cactus': d = fbm3(s.P[i], 24., 2., 1); q = mix(q, col('#E9E2B8'), sst(.80, .88, d)*.55)
        else:
            q = mix(mix(col(r), col(o), sst(0, .46, t[i])[:, None]), col(p), sst(.40, 1.05, t[i])[:, None]); q = q*(1+rib*.50*sst(.20, .0, x[i])-rib*.16*sst(.55, 1., x[i]))[:, None]*mix(.88, 1.10, (s.ST[i, 0] > .5).astype(f32))[:, None]*(1+(b[i]-1)*.30)[:, None]
        c[i] = q
    c *= mix(A3(.82, .85, .90), A3(1.16, 1.12, 1.02), s.tone[:, None]); r = np.clip(.10+.55*s.sky+.50*s.ao-.10, 0, 1); return c*mix(A3(.58, .64, .74), A3(1.14, 1.10, 1.0), sst(.10, .85, r)[:, None])


def fruity(s):
    c = np.zeros((s.n, 3), f32); u = .5+.5*s.N[:, 2]; b = strokes(s, 2.2, 6.)
    for k in np.unique(s.pal):
        i = s.pal == k; a, d, h, stripes = FRUIT_[int(k)]; w = u[i]+(b[i]-1)*.16; q = ramp(w, (d, a, a, h), (.18, .62, .88, 1.06))
        if stripes:
            z = np.cos(s.ST[i, 0]*stripes*TAU+(fbm3(s.P[i], 9., 4.)-.5)*3.2); q = mix(q, q*A3(.40, .52, .42), sst(.10, .60, z)*.85)
        if k == F_GOLD: _, e, _ = worley(s.P[i]*21.); q = q*mix(.62, 1.10, sst(.0, .16, e))[:, None]                        # single grapes in the bunch
        if k == F_CAPORANGE:                                                                                                # chestnut crown, scales, a pale rim
            t = s.ST[i, 1]; shelf = s.kind[i] == 8; r = np.where(shelf, np.interp(t, (0, .333, .667, 1.), (.25, .78, 1., 1.2)), np.interp(t, (0, .25, .5, .75, 1.), (1.2, 1., .93, .56, 0.))); n = fbm3(s.P[i], 9., 3., 2); _, e, z = worley(s.P[i]*15.)
            q = ramp(np.clip(r+(n-.5)*.30, 0, 1.2), ('#7E3F22', '#B8632C', '#DD9048', '#F3D49C', '#C99E70'), (0, .34, .74, .96, 1.2)); q = mix(q, col('#7A3D22'), sst(.10, .26, e)*sst(.50, .62, z)*sst(.10, .35, r)*sst(.92, .66, r)*.62); q = q*mix(.70, 1.12, sst(.25, 1., w))[:, None]
        if k == F_FLESH:
            r = s.ST[i, 0]; a = s.ST[i, 1]*TAU; q = ramp(np.clip(.25+.5*(b[i]-1)+.55*w-.35*r, 0, 1), ('#8E1F2C', '#C93A3C', '#EE7E68')); z = np.stack([np.cos(a)*r, np.sin(a)*r], 1)*6.; f = z-np.floor(z)-.5; pip = sst(.17, .10, np.hypot(f[:, 0]*1.7, f[:, 1]))*sst(.25, .4, r)*sst(.80, .70, r); q = mix(q, col('#3A1B1E'), pip*.9); q = mix(q, col('#F3E9C2'), sst(.80, .88, r)); q = mix(q, col('#7F9C62'), sst(.93, .97, r))
        c[i] = q
    return shade(s, c*mix(A3(.86, .86, .90), A3(1.12, 1.08, 1.0), s.tone[:, None]), (.52, .46, .54))


def bark(s, moss=0., tint=(1, 1, 1)):
    c = sample('bark:x', s.ST[:, 1]*.8+s.rnd, s.ST[:, 0]*1.0+s.rnd*3)*A3(1.75, 1.55, 1.32)*A3(*tint)*mix(.82, 1.22, s.tone)[:, None]; c *= mix(A3(.66, .62, .70), A3(1.28, 1.20, 1.06), sst(-.4, .9, s.N[:, 2])[:, None])
    if moss:
        p = fbm3(s.P, 1.6, 6.); q = s.N[:, 2]*.8+(p-.5)*1.5+moss-.62+(fbm3(s.P, 9., 1.)-.5)*.35; m = sst(.0, .13, q); c = mix(c, sample('cit:0', s.P[:, 0]/6, s.P[:, 1]/6)*A3(1.72, 1.74, 1.34)*mix(.62, 1.20, sst(-.2, .9, s.N[:, 2]))[:, None], m)*(1-.25*(sst(.02, .4, m)*(1-sst(.4, .98, m))))[:, None]
    return shade(s, c, (.44, .43, .54))


def cutwood(s):
    r = s.ST[:, 0]; ring = .5+.5*np.sin(r*30+fbm3(s.P, 6., 2.)*7); c = mix(col('#C0935E'), col('#DDB781'), ring[:, None]); c = mix(c, col('#7A5232'), sst(.80, 1., r)*.8); return shade(s, c*mix(.88, 1.12, s.tone)[:, None], (.5, .46, .52))


def clay(s):
    t = s.ST[:, 1]; w = .5+.5*s.N[:, 2]; b = strokes(s, 3.0, 8.); c = ramp(np.clip(.02+.80*w+(b-1)*.40+(s.tone-.5)*.20, 0, 1), ('#4E2A28', '#8C4A34', '#BC6E48', '#E2A273')); n = fbm3(s.P, 4., 3.)
    d = sst(.560, .575, t)*sst(.690, .675, t); c = mix(c, ramp(np.clip(.2+.8*w+(b-1)*.4, 0, 1), ('#3A4452', '#61707F', '#9FB0B8')), d*.90*sst(.25, .45, n)); return shade(s, mix(c, col('#C9A67E'), sst(.60, .76, fbm3(s.P, 2.4, 8.))*sst(.6, .1, s.g)*.45), (.48, .42, .50))


def soil(s, name, tint, tile=7.):
    c = sample(name, s.P[:, 0]/tile+s.rnd, s.P[:, 1]/tile)*A3(*tint); c = c*np.where(s.kind == 9, np.float32(.80), np.float32(1.))[:, None]; return shade(s, c*mix(.94, 1.10, sst(.1, 1, s.g))[:, None], (.66, .60, .64))


def pale(s):
    w = .5+.5*s.N[:, 2]; return shade(s, ramp(np.clip(.1+.8*w, 0, 1), ('#A08C74', '#E0D2B4', '#FAF1DA')), (.6, .54, .58))


HOST_ = {'yiel': sandstone, 'forest': crag, 'citadel': bed_stone, 'hollow': lambda s: lavarock(s, True)}
SHADE = {'yiel': (.70, .56, .58), 'forest': (.50, .52, .66), 'citadel': (.52, .48, .56), 'hollow': (.62, .59, .66)}
SOIL_ = {'yiel': ('sav:Dirt', (.80, .81, .79), 7.4), 'forest': ('cit:7', (.84, .87, .78), 8.), 'citadel': ('cit:7', (1.22, 1.20, 1.04), 8.), 'hollow': ('vol:2', (.62, .60, .58), 9.)}      # the bed's own earth, so a mound has no rim
RUST = {'yiel': 1., 'forest': 1.04, 'citadel': 1.12, 'hollow': 1.10}; ORE_ = {'yiel': 1.32, 'forest': .98, 'citadel': .86, 'hollow': 1.06}
DUST_ = {'yiel': ('sav:Earth', (.80, .80, .82), 6.5, .45), 'citadel': ('cit:4', (.86, .88, .92), 7., .60), 'hollow': ('vol:2', (1.25, 1.25, 1.25), 8., .60)}


class Sub:
    """The texels of one material, seen as a skin of their own."""
    def __init__(self, s, i):
        self.comps = s.comps; self.models = s.models; self.n = len(i)
        for k in ('P', 'N', 'FN', 'ST', 'comp', 'part', 'ao', 'sky', 'tone', 'rnd', 'kind', 'pal', 'g', 'rise', 'dore', 'uore', 'dcry', 'facet', 'lit', 'dark', 'near'): setattr(self, k, getattr(s, k)[i])


def paint(s, land, res):
    """Colour and glow of every texel."""
    c = np.full((s.n, 3), .2, f32); glow = np.zeros(s.n, f32)
    for mt in np.unique(s.mat):
        i = np.nonzero(s.mat == mt)[0]; q = Sub(s, i)
        if mt in (HOST, SLATE, SCORIA):
            u = HOST_[land](q) if mt == HOST else slate(q) if mt == SLATE else scoria(q); u = shade(q, u, SHADE[land], .85)
            if res == 'iron': u = stained(q, u, 1., 2.1) if land == 'hollow' else stained(q, u)
            if res == 'veilstone': u = lit_by(q, u, .85-.55*getattr(q, 'moss', np.zeros(q.n, f32)))
        elif mt == ORE: u = ore(q, RUST[land], DUST_.get(land))*ORE_[land]
        elif mt == CRYSTAL: u, glow[i] = crystal_paint(q)
        elif mt in (LEAF, STRAW): u = leafy(q, land)
        elif mt == FRUIT: u = fruity(q)
        elif mt == WOOD: u = bark(q, .42 if land == 'forest' else 0., (1, 1, 1) if land == 'forest' else (.8, .76, .74))
        elif mt == CAP: u = cutwood(q)
        elif mt == GILL: u = pale(q)
        elif mt == CLAY: u = clay(q)
        elif mt == SOIL: u = soil(q, *SOIL_[land])
        elif mt in (OLD, BRONZE): u = shade(q, gate_paint(q, mt == BRONZE), SHADE[land], .9)
        c[i] = u
    # the foot of a thing is darker and duller than its head: the eye goes up
    k = sst(0, .75, s.rise); l = (c @ A3(.2127, .7152, .0722))[:, None]; c = l+(c-l)*mix(.80, 1.06, k)[:, None]; c *= mix(.86, 1.05, k)[:, None]
    return np.clip(c, .004, .90), glow
