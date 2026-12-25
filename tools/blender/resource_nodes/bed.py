# bed.py : the ground each node wears in the game. ground.py works a node's bed into its own map's ground; here the same bed comes away
# from that ground, as a sheet that can be laid on any: soil already times its cover, and beside it tilt, light and cover.
# A land's sheet holds four beds, 7.2 m each: supplies, supplies again | iron, veilstone.
import numpy as np
import ground as gr, weather as we, light as Lt
from kits import *
HALF = 3.6; SLOTS = (('supply', 31.7, 0, 0), ('supply', 74.9, 0, 1), ('iron', 118.3, 1, 0), ('veilstone', 163.1, 1, 1))      # what, where in the noise, row and column (row 0 on top)
REACH = {'supply': 2.15, 'iron': 1.95, 'veilstone': 1.75}
_ground, _cover = gr.ground, gr.cover; SHAPE = {}


def whole(land, x, y, nodes=(), seed=0., raw=False):
    """gr.ground with the soil of the bed everywhere; how much of it there should be is left in SHAPE."""
    calls = [0]
    def cov(g, t, w, edge, k=1.):
        calls[0] += 1
        if calls[0] < 3: return _cover(g, t, w, edge, k)      # the land's own two covers
        e = (t[..., 5]-g[..., 5])*.55+w*2-1; SHAPE['cover'] = gr.sst(-edge, edge, e)*gr.sst(0, .06, w); t = t.copy(); t[..., :3] *= k; return t
    gr.cover = cov
    try: return _ground(land, x, y, nodes, seed, raw)
    finally: gr.cover = _cover


def one(land, slot, w, n):
    """A bed: soil (linear, without the map's paint), tilt, light, cover, order of arrival."""
    res, at, _, _ = slot; at = (at, at*.37+5.); x, y = np.meshgrid((np.arange(n)+.5)/n*2*HALF-HALF+at[0], HALF-(np.arange(n)+.5)/n*2*HALF+at[1]); x, y = x.astype('f4'), y.astype('f4'); SHAPE.clear(); gr.ground = whole
    try: c, tilt, glow, order = we.ground(land, w, x, y, [(at, res)], 3.1+1.7*list(LANDS).index(land), True)
    finally: gr.ground = _ground
    f = SHAPE['cover']; r = gr.R(x, y, at, 1., .42, at[0]*3.1+at[1]); far = gr.sst(REACH[res]+1.0, REACH[res]-.3, r); return c/np.array(gr.PAINT[land], 'f4'), tilt, glow, f, f+(1-f)*.10*far, order


def sheet(land, w, n):
    """The four beds in one: soil times cover, tilt, light, how much of the ground under it is gone, order."""
    S = [np.zeros((2*n, 2*n, k), 'f4') for k in (3, 2, 1, 1, 1)]
    for s in SLOTS:
        c, t, g, f, a, o = one(land, s, w, n); q = (slice(s[2]*n, (s[2]+1)*n), slice(s[3]*n, (s[3]+1)*n))
        for k, v in zip(S, (c*f[..., None], t, g[..., None], a[..., None], o[..., None])): k[q] = v
    return S

