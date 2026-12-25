"""Pictures of the story at any moment. ts says how many seconds ago each stretch began, such as {1: 2.4} or {1: 9, 2: .5}."""
from move7 import *
import move7, look6
since = lambda ev, ts: ts[ev[0]] - ev[1]/FPS if ev and ts.get(ev[0]) is not None else -1e9
clip = lambda a, lo=0., hi=1.: float(min(hi, max(lo, a)))
def prog(q, ts): return float(es(0, N[q]*.92/FPS, ts[q])) if ts.get(q) is not None else 0.
def size(e, ts):
    """How big a fire is: it flares up, settles, grows with the damage and dies with what it burns on."""
    a = since(e["born"], ts)
    if a <= 0: return 0.
    b = e["born"][0]; v = e["sz"][b]
    for q in range(b+1, 4):
        if q in e["sz"] and ts.get(q) is not None: v += (e["sz"][q]-v)*float(es(0, N[q]/FPS, ts[q]))
    k = float(es(0, .9, a))*(1 + .35*math.sin(math.pi*clip(a/1.3))); d = since(e.get("die"), ts); return v*k*(clip(1 - d/.5) if d > 0 else 1.)
def flames(st, ts):
    o = []
    for e in st.F:
        v = size(e, ts)
        if v > .03: o += [dict(p=[e["p"][k] + c[k]*v for k in range(3)], w=c[3]*v, h=c[4]*v, f=c[5], m=c[6], g=c[7]) for c in e["cards"]]
    for e in st.torch:
        d = since(e["die"], ts); k = clip(1 - d/.35) if d > 0 else 1.
        if k > .03: w, h, f, m, g = e["card"]; o.append(dict(p=e["p"], w=w*k, h=h*k, f=f, m=m, g=g))
    return o
def lamps(st, ts):
    g = 1 - .45*prog(2, ts); o = [[e["p"][0], e["p"][1], e["p"][2] + .55*v, "fire", (e.get("lamp") or (0 if e.get("soot") else 20*v**1.4))*(v/max(e["sz"].values()) if e.get("lamp") else 1)] for e in st.F for v in [size(e, ts)] if v > .03]
    for l in st.lamp: d = since(l["die"], ts); k = clip(1 - d/.4) if d > 0 else 1.; k > .02 and o.append([*l["p"], l["kind"], l["e"]*k*(1 if l["kind"] == "fire" else g)])
    o = [x for x in o if x[4] > .2]; o.sort(key=lambda x: -x[4]); return o[:24]
def smoke(st, ts, t):
    """Plumes climb from a young fire and tear off from a dead one."""
    o = []
    for q in st.plumes:
        a, d = since(q["born"], ts), since(q["die"], ts)
        if a <= 0: continue
        ks = sorted(q["by"]); v = dict(q["by"][ks[0]])
        for s_ in ks[1:]:
            if ts.get(s_) is not None: p = float(es(0, N[s_]/FPS, ts[s_])); v = {k: v[k] + (q["by"][s_][k]-v[k])*p for k in v}
        hi, lo = clip(a/3.4)*1.2, clip(d/2.6)*1.2 if d > 0 else 0.
        for i, e in enumerate(puffs(q["x"], q["y"], q["z"], v["h"], q["n"], v["w0"], v["w1"], q["seed"], v["shade"], v["alpha"], gl=q["gl"] if d <= 0 else 0., t=t*.11)):
            R = random.Random(q["seed"]*31 + 7); k = ((i + PH[q["seed"], q["n"]][i]*.35)/q["n"] + t*.11) % 1; f = clip((hi-k)/.16)*clip((k-lo+.16)/.16) if lo > 0 else clip((hi-k)/.16)
            if f > .01: o.append((*e[:9], e[9]*f, *e[10:]))
    return o
class _PH(dict):
    def __missing__(s, k):
        R = random.Random(k[0]*31 + 7); r = []
        for i in range(k[1]): r.append(R.random()); R.uniform(0, 6.283); R.randrange(16); R.choice((-1, 1)); R.uniform(0, 6.283); R.choice((-1, 1))
        s[k] = r; return r
PH = _PH()
def corners_ao(T, N_, r=(40, 20)):
    """Contact shade once per corner that is shared."""
    LIB.build(len(T), pf(f32(T))); v, n = T.reshape(-1, 3), N_.reshape(-1, 3); key = np.round(np.concatenate([v*200, n*4], 1)).astype(np.int64); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); inv = inv.ravel(); c = np.repeat(T.mean(1), 3, 0) - v; m = len(first); cnt = np.bincount(inv, minlength=m); off = np.stack([np.bincount(inv, c[:, k], m) for k in range(3)], 1)/cnt[:, None]; q, nn = f32(v[first] + off*.08 + n[first]*.004), f32(n[first]); a = np.empty(m, np.float32); b = a.copy(); LIB.ao(m, pf(q), pf(nn), r[0], ctypes.c_float(2.2), pf(a)); LIB.ao(m, pf(q), pf(nn), r[1], ctypes.c_float(.45), pf(b)); return (np.clip(a, 0, 1)**1.15*(.55 + .45*np.clip(b, 0, 1)))[inv].reshape(-1, 3)
def contact(T): LIB.build(len(T), pf(f32(T))); g = np.empty(65536, np.float32); LIB.groundao(64, ctypes.c_float(3.0), pf(g), F0, F0, F0); return cv2.GaussianBlur(g.reshape(256, 256), (0, 0), 1.0)
def bake(st):
    """Shade and soot of every corner when whole, damaged, critical and down. Kept, because it takes a while."""
    fn = MV + f"{st.f}{getattr(st, 'tag', '')}_shade.npz"; src = max(os.path.getmtime(p) for p in (W6D + st.f + "_sim.npz", W6D + st.f + ".npz", __file__.replace("show7", "move7")))
    if os.path.exists(fn) and os.path.getmtime(fn) > src:
        z = np.load(fn)
        if z["ao"].shape[0] == st.n: return z["ao"], z["so"], z["gao"], z["vis"]
    ao, so, gao, vi = np.zeros((st.n, 3, 4), np.float32), np.zeros((st.n, 3, 4), np.float32), np.zeros((4, 256, 256), np.float32), np.zeros((st.n, 4), bool); old = (st.G == -1) | ((st.G >= st.stone0) & (st.G < st.stone0 + st.nstone))
    for q in (0, 1, 2, 3):
        T, N_, vis, G_ = st.at(max(q, 1), N[q] if q else 0); ao[vis, :, q] = corners_ao(T[vis], N_[vis]); gao[q] = contact(T[vis]); vi[:, q] = vis
        if q: F_ = [(*e["p"][:2], e["p"][2], e["sz"].get(q, 1)*(e.get("soot") or 1)) for e in st.F if e["born"][0] <= q and not (e.get("die") and e["die"][0] <= q)]; so[vis, :, q] = soot(T[vis], N_[vis], np.where(old, -1, 0)[vis], F_, None, st.w, st.z, q, st.k3)
    for q in (2, 1, 0): m = ~vi[:, q]; ao[m, :, q] = ao[m, :, q+1]                                      # what is not there yet takes the shade it will have
    for q in (1, 2, 3): m = ~vi[:, q]; ao[m, :, q], so[m, :, q] = ao[m, :, q-1], so[m, :, q-1]           # what has gone keeps the shade it had
    np.savez(fn, ao=ao, so=so, gao=gao, vis=vi); return ao, so, gao, vi
class Show(Real6):
    def __init__(s, st, player="Blue"):
        s.story = st; s.f, s.L, s.pc = st.f, st.w.L, st.pieces; s.meta = dict(lamps=[], fx=[], smoke=[], coat=(0, COAT[st.k3]), glow=None); s.aos, s.sos, s.gaos, s.vis4 = bake(st); s.UV, s.P, s.n = f32(st.U), i32(st.P), st.n; s.AO, s.SO = f32(s.aos[..., 0]), f32(s.sos[..., 0]); s.GAO = s.gaos[0]; s.top = 0.; s.wear(player); s.EM1, s.TI1 = s.EM.copy(), s.TI.copy(); s.Z = None; s.WM = f32(np.array([wmat(p[0]) for p in s.pc])[s.P]); s.kind = "clear"; s.mt = np.zeros(len(st.mv)); s.last = 0.; s.extra = []
        s.blood = np.array([p[0] == "bloodm" for p in s.pc])
    def clock(s, ts, t):
        """Lets the machines run on to time t: full speed while they are sound, limping when the fortress is critical, still when it falls."""
        dt = max(0., t - s.last); s.last = t; v = 1 - .65*prog(2, ts); d3 = since((3, 0), ts); v *= clip(1 - d3/.6) if d3 > 0 else 1.
        for k, e in enumerate(s.story.stop): d = since(e, ts); s.mt[k] += dt*v*(math.exp(-max(d, 0)/.35) if d > 0 else 1.)
    def put(s, ts, t):
        """Everything as it is t seconds after the start of the film."""
        s.clock(ts, t); q = max([k for k in ts if ts[k] is not None] or [1]); i = min(N[q], max(0., ts.get(q) or 0.)*FPS); T, N_, vis, _ = s.story.at(q, i, clock=s.mt); T[~vis] = (0, 0, -60); p = prog(q, ts) if ts else 0.; mix = lambda a: a[..., q-1]*(1-p) + a[..., q]*p; s.T, s.N, s.T0 = f32(T), f32(N_), f32(T); s.AO, s.SO, s.GAO = f32(mix(s.aos)), f32(mix(s.sos)), f32(s.gaos[q-1]*(1-p) + s.gaos[q]*p); val = lambda a: a[q-1]*(1-p) + a[q]*p
        ke, ka = s.dying(val(GLOWK)); s.EM, s.TI = f32(s.EM1*ke[s.P][:, None]), f32(s.TI1*ka[s.P][:, None]); s.Z = None; s.kind = "clear"; s.meta.update(coat=(val(COATK), COAT[s.story.k3]), fx=flames(s.story, ts)); s.lamps = f32([[x, y, z_, *(np.array(LAMPC[g])*w_/39.5*.5), 5.0 + w_/60] for x, y, z_, g, w_ in lamps(s.story, ts)] or [[0, 0, -99, 0, 0, 0, 1]]); s.extra = smoke(s.story, ts, t) + [e for k in (1, 2, 3) if ts.get(k) is not None for e in fall6.dust_at(s.story.D[k], ts[k], fall6.SHADE[s.story.k3])]; s.burnt = val(BURNT); return s
_D = {}
def ground_pic(f, w, k):
    """The stamped ground with the burnt layer k strong."""
    import decal6
    if (f[:2], w) not in _D: _D[f[:2], w] = decal6.load(f"Fortress_ground_{look6.LOOK[f[:2]]}_{w}"); _D["b"] = decal6.load("Fortress_ground_burnt")
    a, h = _D[f[:2], w]
    if k > 0: b, _ = _D["b"]; ba = b[..., 3:]*k; ca = a[..., 3:]*(1-ba); A = ba+ca; a = np.concatenate([(b[..., :3]*ba + a[..., :3]*ca)/np.maximum(A, 1e-4), A], 2).astype(np.float32)
    return a, h
VIEW = {"age01": (3.8, 25.6), "al1": (3.9, 25.5), "al2": (4.3, 26.5), "al3": (4.9, 28.5), "fe1": (4.3, 26.5), "fe2": (4.8, 28.5), "fe3": (5.0, 29), "ru1": (4.5, 27.5), "ru2": (4.9, 29), "ru3": (5.3, 30)}
def snap(sh, W, ns=2, weather="clear", az=-45, view=None): z, fov = view or VIEW[sh.f]; o = shot6(sh, W, W, z, fov, az, 37.5, ns, None, 47, 0, 0, weather=weather, decal=ground_pic(sh.f, weather, round(sh.burnt, 2)), extra=sh.extra); return o
SEG = [("hold", 1.2), (1, None), ("hold", 1.0), (2, None), ("hold", 1.0), (3, None), ("hold", 3.0)]
def times(seg=SEG):
    """For every picture of the film: how long each stretch has been going, and the running time."""
    o = []; ts = {}; n = 0
    for k, d in seg:
        m = N[k] if d is None else round(d*FPS)
        if d is None: ts[k] = 0.
        for _ in range(m): o.append((dict(ts), n/FPS)); n += 1; ts = {q: v + 1/FPS for q, v in ts.items()}
    return o
if __name__ == "__main__":
    f = sys.argv[1]; t0 = time.time(); st = Story(f); sh = Show(st); print("ready", round(time.time()-t0, 1), "s", sh.n, "triangles", flush=True); TS = times(); W = int(os.environ.get("W", 480)); r = []
    want = [int(x) for x in sys.argv[2].split(",")]
    for n, (ts, t) in enumerate(TS):
        if n > max(want): break
        if n in want: t1 = time.time(); r.append(snap(sh.put(ts, t), W)["img"]); print(n, ts, round(time.time()-t1, 1), "s", len(sh.extra), "clouds", len(sh.lamps), "lamps", flush=True)
        else: sh.clock(ts, t)
    c = int(sys.argv[4]) if len(sys.argv) > 4 else 4; r += [np.zeros_like(r[0])]*((-len(r)) % c); save(sys.argv[3], np.concatenate([np.concatenate(r[j:j+c], 1) for j in range(0, len(r), c)], 0)); print(len(TS), "pictures in the film")
