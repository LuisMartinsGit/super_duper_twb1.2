"""One Age 0 building through the breaking and building tools. usage: B0=house run9.py frac|sim|fall|look|geo ..."""
import sys, os; sys.path.insert(0, "<work>/set")
from env9 import *
import cv2, time, math
BURNT = ((Q.HX+1.0)/6.0, (Q.HY+1.0)/6.0)
def tale(zoom=1.0, spot=None, player="Blue"):
    import story9 as S9
    pl, x, y = Q.SPOTS[Q.B]; w = {1: 330, 0: 560}[int(Q.SMALL)] if False else (380 if Q.SMALL else 620); w = 700 if Q.B == "palgate" else w; s = S9.Tale(Q.FID, player, zoom=zoom, spot=spot or (pl, x, y, (x - w//2, y - int(w*.66), x + w//2, y + int(w*.34))), origin=Q.B + "1", burnt=BURNT); return s
def work(zoom=1.0, spot=None, player="Blue"):
    import plan9
    for k in ("site8",): sys.modules[k] = plan9.site8
    import work9 as W9, show8
    pl, x, y = Q.SPOTS[Q.B]; w = 700 if Q.B == "palgate" else 380 if Q.SMALL else 620; return W9.Work(Q.FID, player, zoom=zoom, spot=spot or (pl, x, y, (x - w//2, y - int(w*.66), x + w//2, y + int(w*.34))), origin=Q.B + "1", before=None, made=plan9.plan(Q.FID), burnt=BURNT)
if __name__ == "__main__":
    a = sys.argv[1]
    if a == "rise":
        from moving import bgr
        t = time.time(); s = work(float(os.environ.get("Z", 1.4))); print("ready", round(time.time()-t, 1), "s", s.mv.n, "triangles, not matched", s.mv.lost, flush=True); r = [bgr(s.at(min(1., v), v*Q.SECONDS, max(0, v-1)*Q.SECONDS)) for v in (float(q) for q in sys.argv[2].split(","))]; c = min(3, len(r)); r += [np.zeros_like(r[0])]*((-len(r)) % c); cv2.imwrite(sys.argv[3], np.concatenate([np.concatenate(r[i:i+c], 1) for i in range(0, len(r), c)], 0), [cv2.IMWRITE_JPEG_QUALITY, 90])
    if a in ("frac", "fall"): frac6.crack(Q.FID, target=Q.NC)
    if a in ("sim", "fall"): sim6.fall(Q.FID, int(sys.argv[2]) if len(sys.argv) > 2 else 3)
    if a == "geo": geo8.parts(Q.FID)
    if a == "look":
        import story9 as S9; from moving import bgr
        t = time.time(); s = tale(float(os.environ.get("Z", 1.4))); TS = S9.times(); want = [int(q) for q in sys.argv[2].split(",")]; r = []; print("ready", round(time.time()-t, 1), "s", s.mv.n, "triangles, not matched", s.mv.lost, len(TS), "pictures", flush=True)
        for n, (ts, t) in enumerate(TS):
            if n > max(want): break
            if n in want: r.append(bgr(s.at(ts, t)))
            else: s.sh.clock(ts, t)
        c = min(3, len(r)); r += [np.zeros_like(r[0])]*((-len(r)) % c); cv2.imwrite(sys.argv[3], np.concatenate([np.concatenate(r[i:i+c], 1) for i in range(0, len(r), c)], 0), [cv2.IMWRITE_JPEG_QUALITY, 90])
