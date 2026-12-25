"""The building work for the review page, one file per fortress: triangles that know their piece, the table with one row per piece, the moving frames, dust, sparks, lamps, fires.
usage: export8.py <states>"""
import gzip, base64, importlib
from show8 import *
import export6 as X6, export_w6 as XW
from export7 import mesh, rnd, SC, US
OUT = "<work>/out/view10/"; NB = 481; SECS = {"ag": (14,), "al": (17, 19, 21), "fe": (17, 19, 21), "ru": (17, 19, 21)}
def site(f): s = importlib.import_module(dict(al="al8", fe="fe8", ru="ru8", ag="ag8")[f[:2]]).plan(f); s.T_ = float(SECS[f[:2]][int(f[-1])-1]); return s
def seen_ever(sh):
    """Every triangle that anyone can see at some moment of the work."""
    vis = np.zeros(sh.n, bool); T, _, on, _ = sh.pose(1.12); r = np.where(on)[0]; vis[r[trim.visible2(T[r])]] = True
    for v in np.concatenate([np.linspace(.0, 1.0, 71), [1.02, 1.05]]): T, _, on, _ = sh.pose(v); r = np.where(on)[0]; vis[r[XW.seen_some(T[r], 6)]] = True
    return vis
Q = dict(c=1/2048, D=1/2048, W=1/8192, arc=1/2048, swirl=1/8192, g=1/16384, t0=1/16384, d=1/65536, t1=1/16384, d1=1/65536, fade=1/16384, glow=1/8192, delay=1/8192)
def table(s):
    t = s.tab; n = t.n; P = XW.Pack(); q = lambda a, k: np.round(np.asarray(a, float)/Q[k])
    def add(k, a, lim=32767): v = q(a, k); assert np.abs(v).max() <= 32767 or k in ("t1",), (k, float(np.abs(a).max())); P.add(k, v.clip(-32767, 32767).astype(int), "<i2", False)
    for k in ("c", "D", "W", "g"): add(k, getattr(t, k))
    for k in ("arc", "swirl", "fade", "glow"): add(k, getattr(t, k))
    add("t0", np.minimum(t.t0, 1.99))
    P.add("d", np.round(t.d/Q["d"]).astype(int), "<u2"); P.add("d1", np.round(np.minimum(t.d1, .99)/Q["d1"]).astype(int), "<u2"); add("t1", np.minimum(t.t1, 1.99)); P.add("e", np.stack([t.ease, t.kind, t.bone, (s.shine if s.shine is not None else np.zeros(n, bool)).astype(int)], 1), "u1"); add("delay", np.broadcast_to(s.delay if s.delay is not None else 0., n)); return dict(P.done(), n=n, q=Q)
def frames(s):
    if not s.bones: return None
    B = np.zeros((NB, len(s.bones), 8)); V = np.linspace(0, 1, NB)
    for i, v in enumerate(V):
        for k, b in enumerate(s.bones): q, o, z = b(float(v)); q = np.asarray(q, float); q = q*(1 if i == 0 or q @ B[i-1, k, :4] >= 0 else -1); B[i, k] = (*q, *o, z)
    P = XW.Pack(); P.add("q", np.round(B[..., :4]*32767).clip(-32767, 32767).transpose(1, 0, 2).reshape(-1, 4).astype(int), "<i2", True); P.add("o", np.round(B[..., 4:]*1638).clip(-32767, 32767).transpose(1, 0, 2).reshape(-1, 4).astype(int), "<i2", True); return dict(P.done(), n=len(s.bones), rows=NB, k=1/1638, names=s.bone_names)
def export(f):
    t0 = time.time(); XW.MATS.clear(); s = site(f); sh = Show8(s, quick=False); vis = seen_ever(sh); ix = np.where(vis)[0]; G16 = lambda a: np.round(a*255).clip(0, 255); mv = sh.pm[sh.P] + 1; pcs = [tuple(p[:5]) for p in s.pieces]
    P = XW.Pack(); y = np.stack([G16(sh.AO0[ix]), G16(sh.AO1[ix]), np.repeat(mv[ix][:, None], 3, 1), np.zeros((len(ix), 3))], 2); nt = mesh(P, sh.RT[ix], sh.UV[ix], pcs, sh.P[ix], s.L if hasattr(s, "L") else int(f[-1]), [("n", np.round(sh.RN[ix]*127), "i1", False), ("y", y, "u1", False), ("x", np.repeat(sh.P[ix][:, None], 3, 1)[..., None], "<u2", True)])
    col = lambda k: [float(x) for x in np.array(LAMPC[k])/39.5*.5]; out = dict(f=f, scale=SC, uv=US, T=s.T_, mesh=dict(P.done(), tris=nt), tab=table(s), bones=frames(s), magic=list(s.magic), wave=list(s.wave), shade=__import__("fall6").SHADE[s.k3], coat=list(COAT[s.k3]))
    out["movers"] = [{k: v for k, v in m.items() if k not in ("groups", "only")} for m in s.meta["movers"]]
    out["dust"] = [[*d[:8], round(d[8], 4), *d[9:]] for d in s.dust]; out["sparks"] = [list(x) for x in s.sparks]; out["fx"] = [[*q["p"], q["w"], q["h"], q["f"], q["m"], q["g"]] for q in s.meta["fx"]]; out["lamps"] = [[x, y_, z, *[c*w for c in col(k)], 5 + w/60, .10*math.hypot(x, y_-.45), w] for x, y_, z, k, w in s.meta["lamps"]]
    VS = np.linspace(0, 1.1, 111); out["fires"] = [dict(xy=list(w["xy"]), W=w["W"], c=col("fire"), z=[round(w["z"](v), 3) for v in VS], k=[round(w["size"](v), 3) for v in VS]) for w in s.work_fire]; out["lights"] = [[*p, *[c*w for c in col(k)], 5 + w/60, a, b, w] for p, k, w, a, b in s.work_light]; out["gao"] = [X6.png(sh.G[SNAPS[0]]), X6.png(sh.G[SNAPS[-1]])]; out["mats"] = XW.MATS[:]; assert len(XW.MATS) <= 128, len(XW.MATS)
    fn = OUT + f"build_{f}.json"; json.dump(rnd(out, 5), open(fn, "w"), separators=(",", ":")); print(f, nt, "triangles of", sh.n, "pieces", s.tab.n, "bones", len(s.bones), "materials", len(XW.MATS), "dust", len(s.dust), round(os.path.getsize(fn)/1e6, 2), "MB", {k: round(len(out[k]["data"])/1e6, 2) for k in ("mesh", "tab", "bones") if out[k]}, round(time.time()-t0, 1), "s", flush=True)
if __name__ == "__main__":
    for f in sys.argv[1].split(","): export(f)
