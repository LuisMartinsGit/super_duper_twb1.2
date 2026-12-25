"""The building work in the painted look, on a real map. usage: work9.py stills <state> <V,V,..> <out.jpg>"""
import sys, os; sys.path[:0] = ["<work>/shapes", "<work>/paint"]
from moving import *
from show8 import *
from export8 import site
import moving
from story9 import SPOTS
class Work:
    def __init__(s, f, player="Blue", zoom=1.0, spot=None, T_=None, rubble=False, origin=None, before='site1', made=None, burnt=(1., 1.)):
        s.f = f; s.before = before; s.site = made or site(f)
        if T_: s.site.T_ = T_
        s.site = s.site.rubble() if rubble else s.site; s.sh = Show8(s.site, player, quick=False); s.sh.player = player; k = "ag" if f.startswith("age") else f[:2]; pl, x, y, box = spot or SPOTS[k]; s.sh.put(1., 0., 0.); s.sh.last = 0.; s.sh.mt[:] = 0; s.mv = Mover(s.sh, s.sh.RT, s.sh.RN, OF[pl], s.sh.WM, origin=origin or f, cut_from=[(*p[:3], p[7] if len(p) > 7 else p[3], p[4]) for p in s.site.pieces], before=before); fm = Proxy(); T, _, on, _ = s.sh.pose(1.); fm.T = T[on]; s.stage = Stage(pl, x, y, box, zoom, fm, burnt=burnt); s.rub = rubble
    def at(s, V, t=0., after=0., ns=2):
        sh = s.sh; sh.put(V, t, after); fx = [(*e["p"], e["w"], e["h"], (e["f"] + int(t*14)) % 16, e["m"], e["g"], 0, 1, 0, 0) for e in sh.meta["fx"]] + list(sh.extra)
        s.mv.pose(sh.T, sh.N, sh.AO, sh.SO, sh.GAO, sh.lamps, fx, sh.meta["coat"]); g = s.mv.gk if hasattr(s.mv, "gk") else 1.; s.mv.EM = f32(sh.EM*GK(s.mv)); s.mv.grown(1. if s.rub else float(es(.10, .90, V))); return s.stage.shoot(s.mv, ns, tread_k=1. if s.before else float(es(0, .16, V)), burnt_k=.85*(1 - float(es(0, .30, V))) if s.rub else 0.)
def GK(m):
    if not hasattr(m, "_gk"): import mapreal as MR_; m._gk = np.array([MR_.GLOWK.get(p[0], 1.) for p in m.pc], np.float32)[m.P][:, None]
    return m._gk
if __name__ == "__main__":
    f = sys.argv[2]; t0 = time.time(); s = Work(f, zoom=float(os.environ.get("Z", .62))); print("ready", round(time.time()-t0, 1), "s", s.mv.n, "triangles", flush=True); r = [bgr(s.at(min(1., v), v*20, max(0, v-1)*20)) for v in (float(q) for q in sys.argv[3].split(","))]; c = 2; r += [np.zeros_like(r[0])]*((-len(r)) % c); cv2.imwrite(sys.argv[4], np.concatenate([np.concatenate(r[i:i+c], 1) for i in range(0, len(r), c)], 0), [cv2.IMWRITE_JPEG_QUALITY, 90]); print(round(time.time()-t0, 1), "s")
