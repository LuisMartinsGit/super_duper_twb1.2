"""The breakdown of a fortress in the painted look, on a real map. usage: story9.py stills <state> <n,n,..> <out.jpg>"""
import sys, os; sys.path[:0] = ["<work>/shapes", "<work>/paint"]
from moving import *
from show7 import *
import show7, moving
moving.R5, moving.R6 = sys.modules["real5"], sys.modules["real6"]
SPOTS = {"ag": ("dry", 900, 560, (430, 90, 1390, 810)), "al": ("forest", 800, 640, (320, 150, 1280, 870)), "fe": ("volcano", 1010, 760, (530, 270, 1490, 990)), "ru": ("savannah", 480, 640, (0, 100, 960, 820))}
def rest(st):
    """Every triangle where it sat when it first was there."""
    TT, NN = [], []; nt = st.L[1].shape[1]; B = np.zeros((nt, 3)); have = np.zeros(nt, bool)
    for q in (1, 2, 3):
        on = st.S[q] > .02; i = on.argmax(0); k = on.any(0) & ~have; B[k] = st.L[q][i[k], np.flatnonzero(k)]; have |= k
    for T, N_, U, P, G in st.blocks: TT.append(T + (B[np.maximum(G, 0)][:, None] if G[0] != -1 else 0)); NN.append(N_)
    return np.concatenate(TT), np.concatenate(NN)
class Tale:
    def __init__(s, f, player="Blue", zoom=1.0, spot=None, map_=None, origin=None, burnt=(1., 1.)):
        s.f = f; s.st = Story(f); s.sh = Show(s.st, player); s.sh.player = player; k = "ag" if f.startswith("age") else f[:2]; pl, x, y, box = spot or SPOTS[k]; T0, N0 = rest(s.st); s.mv = Mover(s.sh, T0, N0, OF[pl], s.sh.WM, origin=origin or f); fm = Proxy(); q = s.st.at(1, 0); fm.T = q[0][q[2]]; s.stage = Stage(pl, x, y, box, zoom, fm, burnt=burnt); s.blood = s.sh.blood
    def at(s, ts, t, ns=2):
        sh = s.sh; sh.put(ts, t); q = max([k for k in ts if ts[k] is not None] or [1]); p = prog(q, ts) if ts else 0.; val = lambda a: a[q-1]*(1-p) + a[q]*p; fx = [(*e["p"], e["w"], e["h"], (e["f"] + int(t*14)) % 16, e["m"], e["g"], 0, 1, 0, 0) for e in sh.meta["fx"]] + list(sh.extra)
        s.mv.pose(sh.T, sh.N, sh.AO, sh.SO, sh.GAO, sh.lamps, fx, sh.meta["coat"], sh.dying(val(GLOWK))); return s.stage.shoot(s.mv, ns, burnt_k=sh.burnt)
if __name__ == "__main__":
    f = sys.argv[2]; t0 = time.time(); s = Tale(f, zoom=float(os.environ.get("Z", .75))); print("ready", round(time.time()-t0, 1), "s", s.mv.n, "triangles", flush=True); TS = times(); want = [int(x) for x in sys.argv[3].split(",")]; r = []
    for n, (ts, t) in enumerate(TS):
        if n > max(want): break
        if n in want: t1 = time.time(); r.append(bgr(s.at(ts, t))); print(n, ts, round(time.time()-t1, 1), "s", flush=True)
        else: s.sh.clock(ts, t)
    c = 2 if len(r) > 1 else 1; r += [np.zeros_like(r[0])]*((-len(r)) % c); cv2.imwrite(sys.argv[4], np.concatenate([np.concatenate(r[i:i+c], 1) for i in range(0, len(r), c)], 0), [cv2.IMWRITE_JPEG_QUALITY, 90])
