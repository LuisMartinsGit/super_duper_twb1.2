"""The review page's fortresses in the maps' painted look: standing, breaking and being built. Shapes, their worn edges, and one row of numbers per piece; the page does the painting.
usage: export9.py shared | plain <ol|al|fe|ru> | story <states> | build <states>"""
import sys, os, gzip, base64, json, hashlib, time
os.environ.setdefault("LIM5", "1.35"); sys.path[:0] = ["<work>/shapes", "<work>/paint"]
from moving import *
import skins, trim, export_w6 as XW, real6 as R6, moving, zlib
from real6 import wmat
moving.R5, moving.R6 = sys.modules["real5"], sys.modules["real6"]
OUT = "<work>/out/view12/"; os.makedirs(OUT, exist_ok=True); SC, US = 16.0, 1/800; BASE = "dry"
rnd = lambda x, k=3: [rnd(v, k) for v in x] if isinstance(x, (list, tuple, np.ndarray)) else {q: rnd(v, k) for q, v in x.items()} if isinstance(x, dict) else round(float(x), k) if isinstance(x, (float, np.floating)) else int(x) if isinstance(x, (np.integer, np.bool_, bool)) else x
def png(a, n=128): ok, j = cv2.imencode(".png", (cv2.resize(a, (n, n), interpolation=cv2.INTER_AREA)*255).clip(0, 255).astype(np.uint8)); return "data:image/png;base64," + base64.b64encode(j.tobytes()).decode()
FNAMES = list(FAM); PICS = ("banner", "banner0", "bannerf", "bannerr", "shield", "shield0", "rug1", "rug2", "silkr", "gore", "tilew"); STUFF = list(PICS) + ["blood", "coal", "sandg", "jali"]
def klass(mt): w = WHAT.get(mt); return 1 if w in ROCKY else 2 if mt in ("rpale", "rsand", "rdark", "cream") else 3 if w in WOODY else 0
def factor(c, m): return np.ones(3) if c == 0 else np.array(ROCK[m]) if c == 1 else .84*np.array(ROCK[m])**.8 if c == 2 else np.array(WOOD.get(m, (1, 1, 1)))
MATS = []
def stuff_row(r, mt):
    """What does not depend on the paint: glow, how it shines, picture, flow, wind, how it takes water and dust."""
    c, we, lf, cl, pu = wmat(mt); t = STUFF.index(r["tex"]) if r["tex"] in STUFF else -1; k = [*[round(float(x)*GLOWK.get(mt, 1.), 5) for x in r["em"]], r["metal"], t, r.get("flow", 0), R5.WAVE.get(mt, 0), we, int(c > 0), cl, int(mt in R6.DIM), int(mt == "bloodm")]
    if k not in MATS: MATS.append(k)
    return MATS.index(k)
class Rows:
    """One row per piece: colour, family, own number, foot, height, thinness, calm, axis, tone, stuff."""
    def __init__(s, n): s.n = n; s.col, s.tone = np.zeros((n, 3)), np.ones(n); s.fam, s.cls, s.flg, s.mat = (np.zeros(n, int) for _ in range(4)); s.num, s.z0, s.h, s.small, s.calm = (np.zeros(n) for _ in range(5)); s.ax = np.zeros((n, 3)); s.was = np.ones(n)
    KEYS = ("col", "tone", "fam", "cls", "flg", "mat", "num", "z0", "h", "small", "calm", "ax", "was")
    def take(s, to, src, frm):
        for k in s.KEYS: getattr(s, k)[to] = getattr(src, k)[frm]
    def pack(s):
        P = XW.Pack(); q = lambda a, k, hi: np.round(np.asarray(a)*k).clip(-hi, hi).astype(int)
        P.add("col", q(s.col, 20000, 65535), "<u2"); P.add("tone", q(s.tone, 20000, 65535), "<u2"); P.add("num", q(s.num, 65535, 65535), "<u2"); P.add("z0", q(s.z0, 1000, 32767), "<i2"); P.add("h", q(s.h, 1000, 32767), "<i2"); P.add("ax", q(s.ax, 127, 127), "i1"); P.add("was", q(s.was, 10000, 65535), "<u2")
        for k in ("fam", "cls", "flg", "mat"): P.add(k, getattr(s, k), "u1")
        P.add("small", q(s.small, 255, 255), "u1"); P.add("calm", q(s.calm, 255, 255), "u1"); return dict(P.done(), n=s.n)
def rows_of(o, L):
    """The rows of a painted model (map BASE)."""
    s = Rows(len(o.pc)); assert o.map == BASE
    for i, p in enumerate(o.pc):
        mt, nm, gp, b, sm = p[:5]; r, k = R5.rule(mt, nm, L, b); Q = o.PR[i]; own = bool(r["own"]); kind = int(Q[13]); s.mat[i] = stuff_row(r, mt); d = np.array(b[3:]) - np.array(b[:3]); mid = float(np.sort(d)[1]); cl = klass(mt); s.cls[i] = cl; s.num[i] = Q[8]; s.z0[i] = b[2]; s.h[i] = max(b[5]-b[2], .02); s.small[i] = max(.45, min(1., mid/.16)); s.calm[i] = min(1., max(.34, mid/.42)); s.flg[i] = own + 2*(kind == 1) + 4*(kind == 2) + 8*(kind == 0 and (r["tex"] or "") in PICS)
        if kind == 2: s.col[i] = np.array(r["tint"])*k; s.fam[i] = 0; continue
        fn = WHAT.get(mt, "stone" if mt == "mossm" else "small"); f = FAM[fn]; s.fam[i] = FNAMES.index(fn); s.ax[i] = Q[15:18]
        if own: av = R5.AVG.get(r["tex"]) if r["tex"] else None; s.col[i] = np.array(r["tint"])*(av if av is not None else 1); s.tone[i] = 1 + (s.num[i]-.5)*(.44 if f["p"] not in ("cloth", "thatch") else .16)*(.45 + .55*calm_(b))
        else: s.col[i] = o.C[i]/factor(cl, BASE)
    return s
def shapes(P, T, N, U, pid, rows, G, cls, corner=(), tri=()):
    """Welded corners plus an index, and for every triangle its piece, its flat face and which of its sides are worn edges."""
    tex = np.array([m[4] for m in MATS])[rows.mat]; pic = (tex >= 0) & ((rows.flg & 12) > 0); o = np.argsort(pid, kind="stable"); T, N, U, pid, G, cls = T[o], N[o], U[o], pid[o], G[o], cls.reshape(-1, 3)[o]; corner = [(a, d[o], k, f) for a, d, k, f in corner]; tri = [(a, d[o], k, f) for a, d, k, f in tri]
    keep_ = np.array([STUFF[t].startswith("banner") if t >= 0 else False for t in tex])[pid]; U = np.where(pic[pid][:, None, None], np.where(keep_[:, None, None], U, U - np.floor(U.mean(1, keepdims=True))), 0); p16 = np.round(T/SC*32767).clip(-32767, 32767).astype(int); ok = np.linalg.norm(np.cross((p16[:, 1]-p16[:, 0]).astype(float), (p16[:, 2]-p16[:, 0]).astype(float)), axis=1) > 0; m = int(ok.sum())
    cols = [("p", p16[ok], "<i2", True), ("n", np.round(N[ok]*127).astype(int), "i1", False), ("u", np.round(U[ok]/US).clip(-32767, 32767).astype(int), "<i2", True)] + [(a, d.astype(int)[ok], k, f) for a, d, k, f in corner]; cols = [(a, d.reshape(m*3, -1), k, f) for a, d, k, f in cols]; first, inv = XW.weld([d for _, d, _, _ in cols]); [P.add(a, d[first], k, f) for a, d, k, f in cols]; P.add("i", inv.reshape(-1, 1), "<i4", True)
    g = G[ok]; _, f1, gi = np.unique(g, return_index=True, return_inverse=True); rank = np.empty(len(f1), int); rank[np.argsort(f1)] = np.arange(len(f1)); P.add("g", rank[gi.ravel()], "<i4", True); c = cls[ok].astype(int); P.add("e", c[:, 0] + 4*c[:, 1] + 16*c[:, 2], "u1"); P.add("t", pid[ok], "<i4", True); [P.add(a, d[ok].astype(int), k, f) for a, d, k, f in tri]; return m
def ring(T):
    """How far the ground is from the foot of the building, 16 m wide: 0 at the foot, white at 3 m."""
    m = Proxy(); m.T = T; m._foot = None; import plate as PLT; D, lo, res = PLT.foot(m); n = 128; g = (np.arange(n)+.5)/n*16-8; X, Y = np.meshgrid(g, g); d = cv2.remap(D.astype(np.float32), ((X-lo[0])/res).astype(np.float32), ((Y-lo[1])/res).astype(np.float32), cv2.INTER_LINEAR, borderValue=3.); return png(np.clip(d/3, 0, 1), n)
def lampsrow(l): return [[round(float(x), 4) for x in q] for q in l]
T15 = math.tan(math.radians(15)); SLOPE = (T15*.70711, T15*.70711)
MOV = []
def vid(m):
    if m is None: return -1
    d = {k: v for k, v in m.items() if k not in ("groups", "only")}; (d in MOV) or MOV.append(d); return MOV.index(d)
ALIAS = {}                                                                                  # file name of a building -> name of its standing model
def origin(f): return painted("+" + ALIAS.get(f, f), BASE)
_R = {}
def origin_rows(f):
    if f not in _R: _R[f] = rows_of(origin(f), int(f[-1]))
    return _R[f]
def share_of(m, own_p):
    """Share of the building's picture that wears the owner's colour, from the match camera."""
    P_ = plate("dry"); cam = P_.cam.copy(); q = m.shoot(cam, P_.tv, 960, 540, 1); k = q["pid"]; on = k >= 0; return round(float(np.isin(k[on], own_p).mean()*100))
OWNM = R6.OWN; SETS = {}
def plain(key):
    """Three levels (or the ruin and the shelter) in one file; pieces that stay the same from level to level are kept once."""
    t0 = time.time(); MATS.clear(); MOV.clear(); name, states = SETS.get(key) or dict(ol=("early", ["site1", "age01"]), al=("alanthor", ["al1", "al2", "al3"]), fe=("feraldis", ["fe1", "fe2", "fe3"]), ru=("runai", ["ru1", "ru2", "ru3"]))[key]; seen, info, lamps, fires, gao, gas, rings = {}, [], [], [], [], [], []
    for bit, f in enumerate(states):
        o = origin(f); R = origin_rows(f); mv = o.meta["movers"]; mo = np.array([vid(mv[k]) if k >= 0 else -1 for k in o.meta["moves"]] + [-1]*(len(o.pc)-len(o.meta["moves"]))); vis = trim.visible2(o.T) | (mo[o.P] >= 0); order = np.argsort(o.P, kind="stable"); cut = np.searchsorted(o.P[order], np.arange(len(o.pc)+1)); cls = o.cls.reshape(-1, 3)
        info.append(dict(h=round(o.top, 1), tris=int(len(np.load(HV + f"A_{f}.npz")["P"])), share=share_of(o, [i for i, p in enumerate(o.pc) if p[0] in OWNM]))); lamps.append(lampsrow(o.lamps)); fires.append([[*e["p"], e["w"], e["h"], e["f"], e["m"], e["g"], vid(mv[e["mv"]]) if e.get("mv", -1) >= 0 else -1] for e in o.meta.get("fx", [])]); gao.append(png(o.GAO)); rings.append(ring(o.T)); LM.build(o.n, pf(o.T)); g = np.empty(65536, np.float32); R5.LIB.build(o.n, pf(o.T)); R5.LIB.groundao(64, ctypes.c_float(3.0), pf(g), *[ctypes.c_float(q) for q in (*SLOPE, -5*sum(SLOPE))]); gas.append(png(cv2.GaussianBlur(g.reshape(256, 256), (0, 0), 1.0)))
        for i, p in enumerate(o.pc):
            t = order[cut[i]:cut[i+1]]
            if not len(t): continue
            h = hashlib.md5(repr((p[0], p[1], int(mo[i]), [round(float(getattr(R, k)[i]), 3) for k in ("fam", "cls", "flg", "mat", "num", "tone")])).encode() + np.round(o.T[t], 3).tobytes()).hexdigest(); e = seen.setdefault(h, dict(on=0, f=f, i=i, t=t, vis=np.zeros(len(t), bool), ao=0., n=0, mv=mo[i])); e["on"] |= 1 << bit; e["vis"] |= vis[t]; e["ao"] = e["ao"] + o.AO[t]; e["n"] += 1
        print(f, len(seen), "pieces so far", o.n, "triangles", int(vis.sum()), "can be seen", round(time.time()-t0, 1), "s", flush=True)
    E = sorted(seen.values(), key=lambda e: e["on"]); rows = Rows(len(E)); TT, NN, UU, PP, GG, CC, AA, MM = [], [], [], [], [], [], [], []; parts = []; base = 0
    for j, e in enumerate(E):
        o = origin(e["f"]); rows.take(j, origin_rows(e["f"]), e["i"]); t = e["t"][e["vis"]]
        if not len(t): continue
        TT.append(o.T[t]); NN.append(o.N[t]); UU.append(o.UV[t]); PP.append(np.full(len(t), j)); GG.append(o.G[t] + base); CC.append(o.cls.reshape(-1, 3)[t]); AA.append((e["ao"]/e["n"])[e["vis"]]); MM.append(np.full(len(t), e["mv"]+1)); base += o.n
    T, N, U, P_, G_, C, A, M = (np.concatenate(x) for x in (TT, NN, UU, PP, GG, CC, AA, MM)); P = XW.Pack(); n = shapes(P, T, N, U, P_, rows, G_, C, corner=[("y", np.stack([np.round(A*255).clip(0, 255), np.repeat(M[:, None], 3, 1)], 2), "u1", False)]); on = np.array([e["on"] for e in E]); d = dict(scale=SC, uv=US, mesh=dict(P.done(), tris=n), rows=rows.pack(), on=[int(x) for x in on], mats=MATS[:], moves=MOV[:], lamps=lamps, fires=fires, info=info, gao=gao, gas=gas, ring=rings, topz=[max(3.5, i["h"]*.9) for i in info]); assert len(MOV) <= 32 and len(MATS) <= 255, (len(MOV), len(MATS)); fn = OUT + name + ".json"; json.dump(rnd(d, 5), open(fn, "w"), separators=(",", ":")); print(name, n, "triangles", len(E), "pieces", len(MATS), "stuffs", len(MOV), "movers", info, round(os.path.getsize(fn)/1e6, 2), "MB", {k: round(len(d[k]["data"])/1e6, 2) for k in ("mesh", "rows")}, round(time.time()-t0, 1), "s", flush=True)
SLICES = []
LAND = dict(dry=[(("fsp", 14), 11., (1.02, 1.04, 1.01)), (("fsp", 4), 11.5, (.86, .85, .86)), (("fsp", 3), 9., (1.08, 1.08, 1.08))], forest=[(("fsp", 0), 9., (1.15, 1.12, 1.08)), (("fsp", 2), 8., (1.25, 1.2, 1.2)), (("fsp", 1), 8., (1.0, 1.12, 1.06))], winter=[(("boh", 0), 12., (.98, .98, .95)), (("boh", 1), 12., (1.04, 1.04, 1.0)), (("boh", 5), 9., (1.12, 1.14, 1.14))], volcano=[(("thv", 2), 11., (1.10, 1.10, 1.06)), (("thv", 0), 10.5, (1.28, 1.27, 1.27)), (("thv", 7), 9., (1.28, 1.26, 1.30))], savannah=[(("yiel", "Earth"), 9., (.78, .79, .70)), (("yiel", "Straw"), 6., (.92, .95, 1.10)), (("yiel", "Plates"), 9., (.82, .78, .64))])      # the open ground of the page: means as in the captures
def slice_of(k): (k in SLICES) or SLICES.append(k); return len(OWNP) + SLICES.index(k)
def shared():
    """Brushwork, grounds, pictures, light, and the numbers of families and maps."""
    maps = []
    for m in ("dry", "forest", "winter", "volcano", "savannah"):
        M = MAPS[m]; q = lambda k: dict(s=slice_of(M[k][0]), tile=M[k][1], tint=list(M[k][2]) if len(M[k]) > 2 else [1, 1, 1]); maps.append(dict(name=m, ledge=q("ledge"), foot=q("foot"), yard=q("yard"), yard2=q("yard2"), much=M["much"], slope=M["slope"], cover=M["cover"], fh=M["fh"], fk=M["fk"], bounce=M["bounce"], grip=M.get("grip", 1.), rock=ROCK[m], wood=WOOD.get(m, (1, 1, 1)), dust=list(moving.DUSTS[m]), land=[dict(s=slice_of(k), tile=t, tint=list(c)) for k, t, c in LAND[m]]))
    enc = lambda a, k: (G.l2s(np.clip(cv2.resize(a, (512, 512), interpolation=cv2.INTER_AREA)*k, 0, 1))*255 + .5).astype(np.uint8)[..., ::-1]; OWNK = .30; im = np.concatenate([enc(PT.get(n), OWNK) for n in OWNP] + [enc(PT.ground(*k), 1.) for k in SLICES], 0); cv2.imwrite(OUT + "paint.webp", im, [cv2.IMWRITE_WEBP_QUALITY, 90]); st = np.concatenate([cv2.resize(cv2.imread(R5.texs3.TD + n + ".png"), (512, 512), interpolation=cv2.INTER_AREA) for n in STUFF], 0); cv2.imwrite(OUT + "stuff.webp", st, [cv2.IMWRITE_WEBP_QUALITY, 88])
    fam = [[OWNP.index(f["p"]), f["tile"], f["way"], f["e"], f["l"], f["d"], f["j"], f["ld"], f["ft"], f["st"], f["rd"], f["top"], f["sheen"], f["pk"], f["pic"], f["val"], int(n != "dark")] for n, f in FAM.items()]; w = R6.W6["rain"]; NAMES = R6.NAMES if hasattr(R6, "NAMES") else R5.NAMES
    d = dict(own=len(OWNP), ownk=OWNK, slices=len(SLICES), fam=fam, maps=maps, light=dict(sun=list(G.SUN_COL*G.SUN_I), dir=list(G.SUN_FROM), shadow=G.SHADOW, sky=list(G.SKY), equ=list(G.EQU), gnd=list(G.GND), white=list(WHITE)), rain=dict(sun=list(w["sun"]), amb=[list(a) for a in w["amb"]], fog=w.get("fog", 0), fc=list(w.get("fc") or (0, 0, 0)), pudg=w.get("pudg", 0)), slope=[*SLOPE, -5*sum(SLOPE)], tints=[list(map(float, G.g2l(R5.tint(n)))) for n in NAMES], names=list(NAMES)); json.dump(rnd(d, 5), open(OUT + "shared.json", "w"), separators=(",", ":")); print("shared:", len(OWNP), "paints", len(SLICES), "grounds", {f: round(os.path.getsize(OUT + f)/1e6, 2) for f in ("paint.webp", "stuff.webp")}, "MB", d["names"], flush=True)
if __name__ == "__main__":
    if sys.argv[1] == "shared": shared()
    elif sys.argv[1] == "plain": [plain(k) for k in sys.argv[2].split(",")]
    else: import export9b as B; [getattr(B, sys.argv[1])(f) for f in sys.argv[2].split(",")]
