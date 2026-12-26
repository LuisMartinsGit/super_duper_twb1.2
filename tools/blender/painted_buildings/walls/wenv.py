"""The breaking and building tools, set to one piece of the wall: B0=<piece>. env9 puts the plot, the fires and the pieces in; wcfg says what they are; wheld lets fall what nothing carries any more."""
import os, sys
os.environ["LIM5"] = "1.35"; sys.path[:0] = ["<work>/walls", "<work>/set", "<work>/shapes", "<work>/paint"]
import wcfg; sys.modules["cfg9"] = wcfg
import wscene, wheld
from env9 import *
sim6.plan0 = sim6.plan
def _plan(w):
    st, top = sim6.plan0(w); m = np.array([bool(wcfg.must(x)) for x in w.ch])
    if m.any(): st, more = wheld.carried(w, st, m); print(w.f, int(m.sum()), "chunks hold to the end for who is up there, and to carry them:", more)
    st, told = wheld.held(w, st); print(w.f, len(told), "chunks went with what carried them"); return st, top
sim6.plan = _plan
sim6.run0 = sim6.run
def _between(tris):
    """What falls bounces off these too."""
    w_ = np.array(tris, float); sim6.run = lambda w, stage, loc0, quat0, rel, dust, stat, kick, *a, **k: sim6.run0(w, stage, loc0, quat0, rel, dust, np.concatenate([stat, w_]), push(w, kick), *a, **k)
push = lambda w, kick: kick
def _fence(a, b, z0, z1): return [[(*a, z0), (*b, z0), (*b, z1)], [(*a, z0), (*b, z1), (*a, z1)]]
if wcfg.ENGINE:                                                                               # the battlements of its platform hold what rolls about, whichever way it is turned
    _a = [(1.80*np.cos(np.pi/8 + k*np.pi/4), 1.80*np.sin(np.pi/8 + k*np.pi/4)) for k in range(9)]; _between([t for p, q in zip(_a, _a[1:]) for t in _fence(p, q, -.2, 4.)])
    sim6.strays = lambda *a: None                                                             # so nothing lands beside it
if wcfg.MOUNT:                                                                                # the engine stands there until the tower itself comes down: nothing comes to lie in it
    _a = [(1.22*np.cos(k*np.pi/6), 1.22*np.sin(k*np.pi/6)) for k in range(13)]; _z = wcfg.HEAD; _engine = np.array([t for p, q in zip(_a, _a[1:]) for t in _fence(p, q, _z-.05, _z+1.3) + [[(*p, _z+1.3), (*q, _z+1.3), (0, 0, _z+2.6)]]], float)
    sim6.run = lambda w, stage, loc0, quat0, rel, dust, stat, kick, *a, **k: sim6.run0(w, stage, loc0, quat0, rel, dust, np.concatenate([stat, _engine]) if stage < 3 else stat, kick, *a, **k)
if wcfg.KIND == "seg":                                                                        # the next sections stand at its ends; what falls off the wall comes to lie before it and behind it
    _x, _y, _z = wcfg.HX + .03, wcfg.HY, wcfg.TOP; _between([t for x in (-_x, _x) for t in ([(x, -_y, -.2), (x, _y, -.2), (x, _y*.62, _z)], [(x, -_y, -.2), (x, _y*.62, _z), (x, -_y*.62, _z)])])
    def _strays(w, s, st, dust, burst, gone, rel_all, L_, TT):
        for k in range(len(w.ch)):
            v = TT[w.K == k].reshape(-1, 3)
            if st[k] > s or dust[k] or gone[k] or not len(v): continue
            p = L_[:, k]; far = np.abs(v[:, 1]).max() - wcfg.HY
            if far > 1.1 + 1.6*wcfg.K or np.abs(v[:, 0]).max() > wcfg.HX + .9 or p[-1, 2] < -.15: q = np.where((np.abs(p[:, 1]) > wcfg.HY) & (p[:, 2] < p[-1, 2] + .6))[0]; dust[k] = s; rel_all[s-1][k] = max(2, int(q[0]) if len(q) else wcfg.LEN[s-1]-10); burst[k] = 1
    sim6.strays = _strays
    def push(w, kick):
        """It breaks up to both sides, and does not get stuck between them."""
        def out(k, rr): v, t = kick(k, rr); y = w.c[k][1]; v = v.copy(); v[1] = (1 if y > .1 else -1 if y < -.1 else rr.choice((-1, 1)))*rr.uniform(.6, 1.6)*(.7 + wcfg.K); return v, t
        return out
_away = sim6.strays
def _hang(w, s, st, dust, burst, gone, rel_all, L_, TT):
    """What came to rest on nothing, because its hull is larger than it is, bursts where it hit."""
    _away(w, s, st, dust, burst, gone, rel_all, L_, TT); see = ~np.isin(w.K, np.where(gone | (dust > 0))[0]); told = []
    for k in wheld.hanging(TT[see].astype(float), w.K[see], sim6.mound(w.f)[0] if s == 3 else None):
        if k < 0 or st[k] > s: continue
        z = L_[:, k, 2]; q = np.where(np.abs(z - z[-1]) < .3)[0]; dust[k] = s; burst[k] = 1; rel_all[s-1][k] = max(2, int(q[0])) if st[k] == s or s == 3 else 12; told.append(w.ch[k]["name"])
    if told: print("  ", w.f, "stage", s, "in the air:", told)
if not wcfg.ALONE: sim6.strays = _hang
