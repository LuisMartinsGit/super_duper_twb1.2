# colour.py : the paint of the crops, ripe and young. The brush, the light and the fruit are those of the resource nodes (../resource_nodes/paint.py);
# here stand the colours of our own plants and what two of them look like close by.
from crops import *
import paint as pt, weather as we
from paint import A3, col, ramp, strokes, shade, Sub
from skin import *

# as seen in the sun: root, body, tip; how strong the middle rib shows
RIPE = {'corn': ('#6A5226', '#C39A48', '#F0CF7C', 0.), 'wheat': ('#75632E', '#C6A348', '#F2DA8A', .3), 'ear': ('#B57A2A', '#EDB950', '#FFF0B0', 0.), 'cabbage': ('#2F5B4E', '#5E9A78', '#CFE6B4', .9), 'sorghum': ('#4E5A28', '#86913A', '#CFCB72', .5), 'russet': ('#7E2A18', '#CC5424', '#F8AE58', 0.)}
YOUNG = {'corn': ('#2C4A24', '#4F7E34', '#8DB551', 0.), 'wheat': ('#33562A', '#5C8E3A', '#A4C763', .3), 'ear': ('#4E7230', '#86AC48', '#D3E394', 0.), 'cabbage': ('#335F3C', '#68A052', '#C6E08A', .9), 'sorghum': ('#2E5228', '#5B8C38', '#A9C864', .5), 'russet': ('#4E6A2C', '#8CA644', '#D2DC84', 0.),
         'melonleaf': ('#3C6A2C', '#6FA03C', '#BCD470', .8), 'gourdleaf': ('#2C5E3A', '#559450', '#AED07E', .8), 'ashvine': ('#3E6A28', '#7AA83C', '#C6DC7C', .9)}
FRUIT_YOUNG = {F_MELON: ('#8FB26A', '#456B38', '#D6E8A6', 9), F_GOURD: ('#7E9E3E', '#3F5E2A', '#D0DC8A', 0), F_GOLD: ('#8FAA3C', '#465E26', '#DCE99A', 0)}


def bundle(s, tab):
    """Stalks side by side: each a stroke of its own, dark between them and toward the ground."""
    r, o, p, _ = tab['corn']; t = np.clip(s.ST[:, 1], 0, 1); u = s.ST[:, 0]*17 + (fbm3(s.P, 4., 2.)-.5)*1.6; k = np.floor(u); f = np.abs(u-k-.5)*2; own = np.modf(np.sin(k*12.9898+s.rnd*78.233)*43758.5453)[0]; own = np.abs(own).astype(f32)
    v = np.clip(sst(.02, .95, t)*.86 + (own-.5)*.34 + (strokes(s, 2.4, 3.)-1)*.25, 0, 1); c = ramp(v, (r, o, p), (0, .55, 1.)); c = c*(1-.40*sst(.45, 1., f)*(1-.30*t))[:, None]*mix(A3(.40, .40, .46), A3(1., 1., 1.), sst(-.02, .62, t+(own-.5)*.16)[:, None]); return c


def ears(s, tab, name):
    """Grain by grain, laid like shingles from the foot of the ear to its tip."""
    r, o, p, _ = tab[name]; t = np.clip(s.ST[:, 1], 0, 1); w = .5+.5*s.N[:, 2]; b = strokes(s, 2.2, 7.); a = np.abs(((s.ST[:, 0]*3) % 1)-.5)*2; k = t*(5.2 if name == 'ear' else 6.4)-a*.62+np.floor(s.ST[:, 0]*3)*.33; f = k-np.floor(k)
    v = np.clip(.10+.52*w+.20*sst(.45, 1., t)+(b-1)*.30+(s.tone-.5)*.22+.20*(f-.45), 0, 1); c = ramp(v, (r, o, p), (0, .50, 1.)); gap = np.maximum(sst(.16, .02, f), sst(.90, 1., a)*.6); c = c*(1-.46*gap)[:, None]
    if name == 'russet': _, e, z = worley(s.P*23.+s.rnd[:, None]*7); c = ramp(np.clip(v+(z-.5)*.34, 0, 1), (r, o, p), (0, .50, 1.))*mix(.52, 1.12, sst(.0, .17, e))[:, None]                 # a head of round grains, not an ear
    return mix(c, np.minimum(c*A3(1.32, 1.26, 1.10), .9), sst(.55, .95, f)*sst(.45, .9, w)*.55)


def heads(s, tab):
    """A closed head: leaf over leaf, their pale ribs running up to the crown."""
    r, o, p, _ = tab['cabbage']; w = .5+.5*s.N[:, 2]; n = fbm3(s.P, 7., 2.); a = np.arctan2(s.P[:, 1]-0., s.P[:, 0])+(n-.5)*.9; z = np.clip(s.ST[:, 1], 0, 1); q = (a/TAU*5+z*1.6) % 1; f = np.abs(q-.5)*2; v = np.clip(.10+.62*w+.24*q+(strokes(s, 2.2, 9.)-1)*.35, 0, 1)
    c = ramp(v, (r, o, p), (0, .45, 1.)); c = mix(c, col('#E6F2CE'), sst(.12, .02, np.abs(f-.08))*.45*sst(.3, .8, w)); return c*(1-.50*sst(.93, 1., f)*(q > .5))[:, None]


def leafy(s, land, tab, own):
    """pt.leafy with our bundles, ears and heads in it."""
    c = own(s, land); w = np.zeros(s.n, bool); m = mix(A3(.82, .85, .90), A3(1.16, 1.12, 1.02), s.tone[:, None])*mix(A3(.58, .64, .74), A3(1.14, 1.10, 1.0), sst(.10, .85, np.clip(.55*s.sky+.50*s.ao, 0, 1))[:, None])
    for pick, f in (((s.pal == P_CORN), lambda q: bundle(q, tab)), ((s.pal == P_SEED), lambda q: ears(q, tab, 'russet' if land == 'yiel' else 'ear')), ((s.pal == P_CABBAGE) & (s.kind == 1), lambda q: heads(q, tab))):
        i = np.nonzero(pick)[0]
        if len(i): c[i] = f(Sub(s, i))*m[i]
    return c


def paint(s, land, young=False):
    keep = dict(pt.LEAF_), dict(pt.PLANT), dict(pt.FRUIT_), pt.leafy; tab = {**pt.LEAF_, **RIPE, **(YOUNG if young else {})}
    try:
        pt.LEAF_.update(tab); pt.PLANT.update({P_CORN: 'corn', P_CABBAGE: 'cabbage'}); own = keep[3]; pt.leafy = lambda q, l: leafy(q, l, tab, own)
        if young: pt.FRUIT_.update(FRUIT_YOUNG)
        return pt.paint(s, land, 'supply')[0]
    finally: pt.LEAF_.clear(); pt.LEAF_.update(keep[0]); pt.PLANT.clear(); pt.PLANT.update(keep[1]); pt.FRUIT_.clear(); pt.FRUIT_.update(keep[2]); pt.leafy = keep[3]


def snowed(s):
    """The snow on the crops: its colour everywhere, how much of a spot it hides, when it gets there (1 first)."""
    we.places(s); m, order, edge, top, under = we.covered(s, 'snow'); q = we.laid(s, 'snow', 'forest'); r = sst(.30, .85, s.lit); b = strokes(s, 3.2, 11.); q = q*np.clip(1.02+.16*(b-1)+.10*r-.24*sst(.45, 1., edge)-.10*sst(.5, .15, s.ao), .55, 1.25)[:, None]
    q = mix(q, q*A3(.80, .88, 1.03), sst(.65, .20, np.clip(s.N[:, 2], 0, 1))[:, None]*.8); return np.clip(q, .01, .92), np.clip(m, 0, 1), np.clip(np.where(m > .03, order, .3), 0, 1)
