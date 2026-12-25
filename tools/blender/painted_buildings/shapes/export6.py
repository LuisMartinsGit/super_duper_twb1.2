"""The new fortresses for the review page, one file per culture: positions, texture places, contact shade, flames, and one row of numbers per material. The page lights them the way the pictures are lit."""
import base64, hashlib
import real5 as R5
from real5 import *
OUT = "<work>/out/view9/"; GEOT = "<work>/data/geo5t/"; SC, US = 16.0, 1/800
b64 = lambda a: base64.b64encode(np.ascontiguousarray(a).tobytes()).decode()
MATS, MOV = [], []
def mid(r): k = mid_row(r, r["mt"]); (k in MATS) or MATS.append(k); return MATS.index(k)
def mid_row(r, mt):
    """One row of numbers per material: colour, picture, sheen, metal, owner's colour, glow, flow, wind; then what weather does to it: cover, water, kind (1 leaf, 2 cloth, 4 dies down with the fortress, 8 blood: goes dark as well), share of the snow's depth."""
    from real6 import wmat, DIM
    c, we, lf, cl, pu = wmat(mt); return [*[round(x, 5) for x in r["tint"]], texs3.IX[r["tex"]] if r["tex"] else -1, r["smooth"], r["metal"], r["own"], *[round(float(x), 5) for x in r["em"]], r.get("flow", 0), WAVE.get(mt, 0), c, we, lf + 2*cl + 4*(mt in DIM) + 8*(mt == "bloodm"), pu]
def vid(m):
    if m is None: return -1
    d = {k: v for k, v in m.items() if k not in ("groups", "only")}; (d in MOV) or MOV.append(d); return MOV.index(d)
def pieces(s):
    mv = s.meta["movers"]; order = np.argsort(s.P, kind="stable"); cut = np.searchsorted(s.P[order], np.arange(len(s.pc)+1))
    for i, (mt, nm, gp, b, sm) in enumerate(s.pc):
        t = order[cut[i]:cut[i+1]]
        if not len(t): continue
        T = np.round(s.T[t]/SC*32767).clip(-32767, 32767).astype("<i2"); ok = np.linalg.norm(np.cross((T[:, 1]-T[:, 0]).astype(float), (T[:, 2]-T[:, 0]).astype(float)), axis=1) > 0
        if not ok.any(): continue
        t, T = t[ok], T[ok]; r, k = rule(mt, nm, s.L, b); mo = s.meta["moves"][i] if i < len(s.meta["moves"]) else -1; U = s.UV[t].copy()
        if r["tex"] and r["tex"] != "banner": U -= np.floor(U.reshape(-1, 2).mean(0))                               # whole repeats do not matter, small numbers do
        yield (int(sm), int(bool(r["tex"])), vid(mv[mo]) if mo >= 0 else -1), T, np.round(s.N[t]*127).astype("i1"), np.round(U/US).clip(-32767, 32767).astype("<i2"), s.AO[t], mid(dict(r, mt=mt)), k
def pack(L):
    T = np.concatenate([x[1] for x in L]); sm, tx, mv = L[0][0]; q = T.reshape(-1, 3)
    if sm: q = np.concatenate([q, np.concatenate([x[2] for x in L]).reshape(-1, 3).astype("<i2")], 1)
    u, inv = np.unique(q, axis=0, return_inverse=True); inv = inv.ravel(); wide = len(u) > 65535; d = dict(n=len(T), wide=int(wide), p=b64(u[:, :3].astype("<i2")), i=b64(inv.astype("<u4" if wide else "<u2")), a=b64(np.round(np.concatenate([x[4] for x in L])*255).clip(0, 255).astype("u1")), c=b64(np.array([[len(x[1]), x[5], round(x[6]*1000)] for x in L], "<u2")))
    if sm: d["q"] = b64(u[:, 3:].astype("i1"))
    if tx: d["u"] = b64(np.concatenate([x[3] for x in L]))
    if mv >= 0: d["mv"] = mv
    return d
T15 = math.tan(math.radians(15)); SLOPE = (T15*.70711, T15*.70711)                       # the steepest ground the game lets you build on, falling towards the match camera
def png(a): ok, j = cv2.imencode(".png", (cv2.resize(a, (128, 128), interpolation=cv2.INTER_AREA)*255).astype(np.uint8)); return "data:image/png;base64," + base64.b64encode(j.tobytes()).decode()
def culture(key, name, fn, states=None):
    MATS.clear(); MOV.clear(); T5 = json.load(open("<work>/data/test5.json")); TRI = json.load(open("<work>/data/tris5.json")); seen, lamps, info, gao, gas, fires = {}, [], [], [], [], []
    states = states or [(f"{key}{L}", f"{name} L{L}") for L in (1, 2, 3)]; label = dict(states)
    for bit, f in enumerate([q[0] for q in states] + ["men1"]):
        s = Real(f, geo=GEOT); mask = 8 if f == "men1" else 1 << bit
        if f != "men1":
            lamps.append([[round(float(x), 4) for x in l] for l in s.lamps]); assert len(s.lamps) <= 24, len(s.lamps); info.append(dict(h=round(s.top, 1), tris=TRI[label[f]], share=T5[f]["player"][0])); gao.append(png(s.GAO)); fires.append([[*e["p"], e["w"], e["h"], e["f"], e["m"], e["g"], vid(s.meta["movers"][e["mv"]]) if e.get("mv", -1) >= 0 else -1] for e in s.meta.get("fx", [])])
            LIB.build(s.n, pf(s.T)); g = np.empty(65536, np.float32); LIB.groundao(64, ctypes.c_float(3.0), pf(g), *[ctypes.c_float(q) for q in (*SLOPE, -5*sum(SLOPE))]); gas.append(png(cv2.GaussianBlur(g.reshape(256, 256), (0, 0), 1.0)))
        for meta, T, N, U, A, m, k in pieces(s): h = hashlib.md5(repr((meta, m, round(k, 3))).encode() + T.tobytes()).hexdigest(); e = seen.setdefault(h, [0, meta, T, N, U, np.zeros_like(A), m, k, 0]); e[0] |= mask; e[5] = e[5] + A; e[8] += 1
        print(f, len(seen), len(MATS), "materials", flush=True)
    G_ = {}
    for m, meta, T, N, U, A, mt, k, n in seen.values(): G_.setdefault((m, meta), []).append((meta, T, N, U, A/n, mt, k))
    parts = []
    for (m, meta), L in sorted(G_.items()): p = pack(L); p["on"] = m; parts.append(p)
    assert len(MATS) <= 128, len(MATS); d = dict(scale=SC, uv=US, parts=parts, mats=MATS, moves=MOV, lamps=lamps, fires=fires, info=info, gao=gao, gas=gas); json.dump(d, open(OUT + fn, "w"), separators=(",", ":")); print(name, "blocks", len(parts), "triangles", sum(p["n"] for p in parts), len(MATS), "materials", len(MOV), "movements", round(os.path.getsize(OUT + fn)/1e6, 2), "MB", flush=True)
def shared():
    import real6 as R6, dress6
    im = np.concatenate([cv2.resize(cv2.imread(texs3.TD + n + ".png"), (512, 512), interpolation=cv2.INTER_AREA) for n in texs3.NAMES], 0); cv2.imwrite(OUT + "stuff.jpg", im, [cv2.IMWRITE_JPEG_QUALITY, 86]); cv2.imwrite(OUT + "fire.jpg", cv2.imread(texs3.TD + "fire.png"), [cv2.IMWRITE_JPEG_QUALITY, 88]); gr, gm = [], []
    for g in ("earth", "grass", "forest", "sand", "snow", "cinder"): gt, gs, tile, m = R6.terrain(g); a = np.asarray(gt).reshape(3, gs, gs).transpose(1, 2, 0); gr.append(cv2.resize((G.l2s(np.clip(a, 0, 1))*255).astype(np.uint8), (512, 512), interpolation=cv2.INTER_AREA)[..., ::-1]); gm.append([*[round(float(x), 4) for x in m], tile, len(gm)])
    cv2.imwrite(OUT + "grounds.jpg", np.concatenate(gr, 0), [cv2.IMWRITE_JPEG_QUALITY, 84]); gm.append([*[round(x, 4) for x in R6.MORE["fen"][2]], R6.MORE["fen"][1], 1]); json.dump(dict(grounds=gm, slope=[round(x, 5) for x in (*SLOPE, -5*sum(SLOPE))], tints=[[round(float(x), 5) for x in G.g2l(tint(n))] for n in NAMES], weather=[{k: v for k, v in R6.W6[w].items()} for w in R6.KINDS]), open(OUT + "shared.json", "w"), separators=(",", ":"))
if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); shared(); w = sys.argv[1:] or ["ol", "al", "fe", "ru"]
    if "ol" in w: culture("ol", "Ruin and Age 0", "early.json", [("site1", "Empty site"), ("age01", "Age 0")])
    if "al" in w: culture("al", "Alanthor", "alanthor.json")
    if "fe" in w: culture("fe", "Feraldis", "feraldis.json")
    if "ru" in w: culture("ru", "Runai", "runai.json")
    print({f: round(os.path.getsize(OUT + f)/1e6, 2) for f in sorted(os.listdir(OUT))}, "MB")
