"""Turns the review page's data files into what the Unity project reads: one packed file a building for each of standing, falling and being built.
usage: pack.py stand|fall|build <state>...   states: site1 age01 al1..3 fe1..3 ru1..3 house barracks lookout temple vault palsection palhub palgate"""
import sys, json, gzip, base64, zlib, struct, ctypes, math, os, time
import numpy as np, cv2
W = ctypes.CDLL("<work>/unity/wear.so"); SC = 16.0; F16 = SC/32767
AGE0 = ("house", "gatherer", "ironpit", "veilpit", "barracks", "lookout", "temple", "vault", "palsection", "palhub", "palgate"); HOMES = ("houseal1", "houseal2", "houseal3"); TEMPLE_VAULT = ("templeal", "vaultal1", "vaultal2", "vaultal3"); sys.path.append("<work>/age0"); import skin_fe, skin_ru; BLOOD = tuple(skin_fe.ALL + skin_ru.ALL)
V12, SET, STAND, OUT = "<work>/out/view12/", "<work>/out/viewset/", "<work>/files/stand/", "<work>/files/bin/"
def source(kind, s):
    if s in AGE0 + HOMES + TEMPLE_VAULT + BLOOD or s.startswith(("wall", "battletower")): n = "altemple1" if s == "templeal" else "alvault" + s[-1] if s in TEMPLE_VAULT else "ag" + (s if s in HOMES + BLOOD else s + "1"); return SET + {"stand": f"set_{s}.json", "fall": f"story_{n}.json", "build": f"build_{n}.json"}[kind]
    return STAND + f"stand_{s}.json" if kind == "stand" else V12 + {"fall": "story_", "build": "build_"}[kind] + s + ".json"
def columns(p):
    """The page's own columns, back as arrays."""
    B = np.frombuffer(gzip.decompress(base64.b64decode(p["data"])), np.uint8); o = {}
    for k, (at, n, w, kind, diff) in p["cols"].items():
        z = int(kind[-1]); q = B[at:at + n*w*z].reshape(z, n*w).T.copy(); a = q.reshape(-1).view({1: "u1", 2: "<u2", 4: "<u4"}[z]).reshape(w, n).T.astype(np.int64)
        if diff:
            if z == 2: a = np.where(a > 32767, a - 65536, a)
            if z == 1 and "i" in kind: a = np.where(a > 127, a - 256, a)
            if z == 4: a = np.where(a > 2**31-1, a - 2**32, a)
            a = np.cumsum(a, 0)
        if "i" in kind: m = 1 << (8*z); a = (a + m//2) % m - m//2
        else: a = a % (1 << (8*z))
        o[k] = a
    if "a" in o: n = p["cols"]["a"][1]; at = p["cols"]["f"][0] - n*3; o["d"], o["n2"], o["f"] = o["d"], np.frombuffer(B[at:at + n*3].tobytes(), "i1").reshape(3, n).T.astype(np.int64), o["f"]          # the page's file names two columns e: the normals of the second lie come right before the third's
    return o
def weld(cols):
    q = np.ascontiguousarray(np.concatenate([c.astype(np.int32) for c in cols], 1)); v = q.view(np.dtype((np.void, q.dtype.itemsize*q.shape[1]))).ravel(); _, first, inv = np.unique(v, return_index=True, return_inverse=True); o = np.argsort(first); rank = np.empty(len(o), np.int64); rank[o] = np.arange(len(o)); return first[o], rank[inv.ravel()]
class File:
    """Named columns, squeezed together. A column of two-byte numbers is stored as differences, low bytes first, then high bytes."""
    def __init__(s): s.h, s.b, s.o = [], [], 0
    def put(s, name, a, kind, diff=False):
        """kind: b (0..255), c (-127..127), h, H, i, f"""
        a = np.asarray(a); a = a if a.ndim == 2 else a.reshape(len(a), -1) if a.ndim and len(a) else a.reshape(1, 1) if a.ndim == 0 else a.reshape(0, 1); n, w = a.shape; dt = {"b": "<u1", "c": "<i1", "h": "<i2", "H": "<u2", "i": "<i4", "f": "<f4"}[kind]
        if kind == "f": by = a.astype(dt).tobytes()
        else:
            z = np.dtype(dt).itemsize; d = np.diff(a.astype(np.int64), axis=0, prepend=0) if diff else a.astype(np.int64); by = (d.T % (1 << (8*z))).astype({1: "<u1", 2: "<u2", 4: "<u4"}[z]).reshape(-1).view("u1").reshape(-1, z).T.tobytes()
        nm = name.encode(); s.h.append(struct.pack("<B", len(nm)) + nm + struct.pack("<cBiii", kind.encode(), int(diff), n, w, s.o)); s.b.append(by); s.o += len(by)
    def save(s, fn, what):
        c = zlib.compressobj(9, zlib.DEFLATED, -15); body = c.compress(b"".join(s.b)) + c.flush(); head = b"".join(s.h); open(fn, "wb").write(b"TWBP" + struct.pack("<iiii", 1, len(s.h), len(head), s.o) + head + body); print(what, os.path.basename(fn), round(os.path.getsize(fn)/1e6, 2), "MB", flush=True)
SH = json.load(open(V12 + "shared.json")); NOWN, OWNK = SH["own"], SH["ownk"]
def table(rows, mats, topz=None):
    """Nine numbers of four a piece, as the shader reads them. What the map and the owner add comes later, in the shader."""
    c = rows; n = len(c["fam"]); T = np.zeros((n, 9, 4), np.float32); fam = np.array(SH["fam"], float)[c["fam"][:, 0]]; m = np.array(mats, float)[c["mat"][:, 0]]; flg = c["flg"][:, 0]; own, glow, yard, pic = flg & 1 > 0, flg & 4 > 0, flg & 2 > 0, flg & 8 > 0; num, sm, ca = c["num"][:, 0]/65535, c["small"][:, 0]/255, c["calm"][:, 0]/255; tone = c["tone"][:, 0]/20000; col = c["col"]/20000.; ow = own & ~glow; col[ow] *= (fam[ow, 15]*tone[ow])[:, None]
    T[:, 0] = np.c_[col, fam[:, 0]]; T[:, 1] = np.c_[fam[:, 3]*sm, fam[:, 4]*ca, fam[:, 5]*ca, fam[:, 6]*ca]; T[:, 2] = np.c_[np.where(own, np.minimum(.30, fam[:, 7]*1.4), fam[:, 7]), fam[:, 8], fam[:, 9], fam[:, 1]]; T[:, 3] = np.c_[num, fam[:, 12], c["z0"][:, 0]/1000, c["h"][:, 0]/1000]
    T[:, 4] = np.c_[fam[:, 10], np.where(glow, 2, np.where(yard, 1, 0)), fam[:, 2], fam[:, 11]]; T[:, 5] = np.c_[c["ax"]/127., fam[:, 13]]; T[:, 6] = m[:, 0:4]; T[:, 7] = m[:, 4:8]
    cls = c["cls"][:, 0]; code = m[:, 8] + 2*m[:, 9] + 4*m[:, 10] + 8*m[:, 11] + 16*own + 32*(cls & 3) + 128*ow*(fam[:, 16] > 0) + 256*(cls >> 2); T[:, 8] = np.c_[np.where(pic, fam[:, 14], 0), np.where(ow, tone, 1), c["was"][:, 0]/10000, code]; return T
def movers(l):
    """Turning, pressing, rocking and floating things, four rows of four each."""
    M = np.zeros((len(l), 4, 4), np.float32); K = dict(spin=0, press=1, rock=2, bob=3, door=4)
    for i, e in enumerate(l):
        a = np.array(e["axis"], float); a /= np.linalg.norm(a); M[i, 0] = [*e["pivot"], K[e["kind"]]]; M[i, 1] = [*a, e["turn"] if e["kind"] == "spin" else e.get("beat", 1)]
        if e["kind"] == "press": M[i, 2] = [e["y"], e["z"], e["g"]*e["e"], e["r"]]; M[i, 3] = [e["k"], 0, 1, 0]
        elif e["kind"] == "rock": M[i, 2] = [e["tilt"], 0, 0, 0]
        elif e["kind"] == "door": M[i, 2] = [math.radians(e["tilt"]), 0, 0, 0]; M[i, 3] = [0, 0, 1, 0]                 # how far it swings when the game opens it
        if e.get("bob"): M[i, 3, 1:3] = [e["bob"], e["beat"]]
    return M
def sky(W_=1100, H_=1100):
    """The directions the building is looked at from: 6 heights, 24 ways round."""
    for k, p in enumerate((9, 24, 38, 47, 60, 78)):
        for a in range(24): az, pi_ = math.radians(a*15 + k*2.5 + 1.3), math.radians(p); yield np.array([math.sin(az)*math.cos(pi_), -math.cos(az)*math.cos(pi_), math.sin(pi_)])
FP = lambda a: a.ctypes.data_as(ctypes.POINTER(ctypes.c_float))
def sides(T, w=1100, h=1100):
    T = np.ascontiguousarray(T, np.float32); lo, hi = T.reshape(-1, 3).min(0), T.reshape(-1, 3).max(0); c = ((lo+hi)/2).astype(np.float32); rad = float(np.linalg.norm(hi-lo)/2*1.02); hit = np.zeros(len(T), np.uint8); Z, I = np.empty(w*h, np.float32), np.empty(w*h, np.int32)
    for d in sky(): r = np.cross(-d, [0, 0, 1]); r /= np.linalg.norm(r); u = np.cross(r, -d); r, u, d = (np.ascontiguousarray(x, np.float32) for x in (r, u, d)); W.sides(len(T), FP(T), FP(c), FP(r), FP(u), FP(d), ctypes.c_float(rad), w, h, hit.ctypes.data_as(ctypes.c_void_p), FP(Z), I.ctypes.data_as(ctypes.c_void_p))
    return hit
OCT = lambda m: None
def mesh(f, pre, c, base=None, extra=(), both=False, sided=False):
    """One set of triangles. Corners are shared again once every corner knows its worn edges."""
    n = len(c["t"]); i = c["i"][:, 0]; P = c["p"][i]; Q = P.copy()
    if base is not None: Q += base[np.repeat(c["x"][:, 0], 3)]
    Q = np.ascontiguousarray(Q.clip(-32767, 32767), np.int16); g = np.ascontiguousarray(c["g"][:, 0], np.int32); e = np.ascontiguousarray(c["e"][:, 0], np.uint8); D, E = np.zeros((n*3, 4), np.int16), np.zeros((n*3, 16), np.int8); W.wear(n, Q.ctypes.data_as(ctypes.c_void_p), g.ctypes.data_as(ctypes.c_void_p), e.ctypes.data_as(ctypes.c_void_p), D.ctypes.data_as(ctypes.c_void_p), E.ctypes.data_as(ctypes.c_void_p))
    q = E.reshape(-1, 4); key = (q.astype(np.int64) + 128) @ np.array([1 << 24, 1 << 16, 1 << 8, 1]); u, inv0 = np.unique(key, return_inverse=True); assert len(u) < 65536, len(u); EI = inv0.reshape(-1, 4); f.put(pre + "edges", np.stack([(u >> 24) - 128, (u >> 16 & 255) - 128, (u >> 8 & 255) - 128, (u & 255) - 128], 1), "c", True); N = c["n"][i]; U = c["u"][i]; pid = np.repeat(c["t"][:, 0], 3)[:, None]; cols = [("p", P, "h", True), ("n", N, "c", False), ("u", U, "h", True), ("id", pid, "H", True), ("d", D, "h", True), ("e", EI, "H", True), ("y", c["y"][i], "b", False)]
    if "z" in c: cols.append(("z", c["z"][i], "b", False))
    if "x" in c: cols.append(("x", np.repeat(c["x"][:, 0], 3)[:, None], "H", True))
    if "a" in c:
        for k, m in zip("abc", ("d", "n2", "f")):
            v = c[m][i].astype(float); l = np.abs(v).sum(1); l[l == 0] = 1; x, y = v[:, 0]/l, v[:, 1]/l; neg = v[:, 2] < 0; x, y = np.where(neg, (1-np.abs(y))*np.where(x >= 0, 1, -1), x), np.where(neg, (1-np.abs(x))*np.where(y >= 0, 1, -1), y); cols.append((k, np.c_[c[k][i], np.round((x+1)*127.5).astype(int) + (np.round((y+1)*127.5).astype(int) << 8) - 32768], "h", True))
    first, inv = weld([q for _, q, _, _ in cols]); ix = inv.reshape(-1, 3); T = Q.reshape(-1, 3, 3)*F16; gn = np.cross(T[:, 1]-T[:, 0], T[:, 2]-T[:, 0]); mn = N.reshape(-1, 3, 3).sum(1); turned = (gn*mn).sum(1) < 0; info = ""
    if sided:                                                               # the game leaves out what looks away: every face the way it is seen, and twice when it is seen from both sides
        s = sides(T); fr = np.where(turned, (s & 2) > 0, (s & 1) > 0); bk = np.where(turned, (s & 1) > 0, (s & 2) > 0); fr |= ~(fr | bk); a = np.where(turned[:, None], ix[:, [0, 2, 1]], ix); keep = np.concatenate([a[fr], a[bk][:, [0, 2, 1]]]); order = np.argsort(np.concatenate([np.flatnonzero(fr), np.flatnonzero(bk)]), kind="stable"); ix = keep[order]; info = f"front {int(fr.sum())} back {int(bk.sum())}"
    for k, q, kind, diff in cols: f.put(pre + k, q[first], kind, diff)
    f.put(pre + "i", ix.reshape(-1, 1), "i", True); lo, hi = T.reshape(-1, 3).min(0), T.reshape(-1, 3).max(0); f.put(pre + "box", np.r_[lo, hi], "f"); return n, len(first), info
pic = lambda s: cv2.imdecode(np.frombuffer(base64.b64decode(s.split(",")[1]), np.uint8), cv2.IMREAD_GRAYSCALE)
def common(f, d):
    f.put("rows", table(columns(d["rows"]), d["mats"]).reshape(-1, 36), "f"); f.put("movers", movers(d.get("moves", d.get("movers", []))).reshape(-1, 16) if d.get("moves", d.get("movers", [])) else np.zeros((0, 16)), "f")
LAMPS = 24                                                              # as many as the shader reads of one building (PaintedBuildingMesh.Lamps)
def few(l, c):
    """Its lamps, no more than the shader reads. Where there are more, two become one with the light of both, always the two by which the light on the building itself changes least."""
    l = [tuple(map(float, q)) for q in l]
    if len(l) <= LAMPS: return np.array(l).reshape(-1, 7)
    T = c["p"][c["i"][:, 0]].astype(float).reshape(-1, 3, 3)*F16; n = np.cross(T[:, 1]-T[:, 0], T[:, 2]-T[:, 0]); a = np.linalg.norm(n, axis=1); k = np.random.default_rng(1).choice(len(T), 4000, p=a/a.sum()); P, N = T[k].mean(1), n[k]/a[k][:, None]
    def on(q): v = q[:3]-P; d = (v*v).sum(1); to = (v*N).sum(1)/(np.sqrt(d) + 1e-5); return sum(q[3:6])*np.abs(to)*np.where(to > 0, 1, 1j)*np.where(d < q[6]**2, (1-(d/q[6]**2)**2)**2, 0)/np.maximum(d, .08)      # the two sides of a sheet apart
    def one(a, b): t = sum(a[3:6])/(sum(a[3:6]) + sum(b[3:6])); return (*(x*t + y*(1-t) for x, y in zip(a[:3], b[:3])), *(x + y for x, y in zip(a[3:6], b[3:6])), max(a[6], b[6]))
    has = {q: on(q) for q in l}; cost = {}
    while len(l) > LAMPS:
        cost.update({(a, b): np.abs(on(one(a, b)) - has[a] - has[b]).sum() for i, a in enumerate(l) for b in l[:i] if (a, b) not in cost})
        a, b = min((p for p in cost if p[0] in l and p[1] in l), key=cost.get); q = one(a, b); has[q] = on(q); l = [x for x in l if x not in (a, b)] + [q]
    return np.array(l)
def stand(s):
    t0 = time.time(); d = json.load(open(source("stand", s))); f = File(); c = columns(d["mesh"]); n, v, info = mesh(f, "", c, sided=True); common(f, d); f.put("lamps", few(d["lamps"][0], c), "f"); f.put("flames", np.array(d["fires"][0], float).reshape(-1, 9), "f"); f.put("top", [d["topz"][0]], "f"); f.put("ring", pic(d["ring"][0]), "b"); f.put("shade", pic(d["gao"][0]), "b"); f.save(OUT + s + ".twbbuilding", f"{s}: {n} triangles {v} corners ({v/n:.2f}) {info} {time.time()-t0:.1f} s")
def when(e): return [float(e[0]), float(e[1])] if e else [-1., 0.]
def fall(s):
    """From whole to rubble: every loose thing on its own track."""
    t0 = time.time(); d = json.load(open(source("fall", s))); f = File(); pth = columns(d["path"]); n = d["path"]["n"]; H = sum(d["path"]["rows"]); mid = np.r_[pth["mid"], np.zeros((1, 3), int)]; a, b = columns(d["still"]), columns(d["move"]); k = len(a["p"]); g0 = int(a["g"].max()) + 1 if len(a["g"]) else 0
    a["x"] = np.full((len(a["t"]), 1), n); m = {q: np.concatenate([a[q], b[q]]) for q in ("p", "n", "u", "y", "z", "e", "t", "x")}; m["i"] = np.concatenate([a["i"], b["i"] + k]); m["g"] = np.concatenate([a["g"], b["g"] + g0]); tri, v, _ = mesh(f, "", m, base=mid); cl = ""
    if "cloth" in d: c = columns(d["cloth"]); ct, cv, _ = mesh(f, "cloth.", c, base=mid); cl = f"cloth {ct} triangles {cv} corners"
    common(f, d); one = lambda a, z: np.concatenate([a.reshape(n*H, -1), np.tile(np.array([z]), (H, 1))])                          # the last track holds what never moves
    f.put("loc", one(pth["loc"], [0, 0, 0]), "h", True); f.put("quat", one(pth["quat"], [32767, 0, 0, 0]), "h", True); f.put("size", one(pth["size"], [255]), "b", True); f.put("mix", one(pth["mix"], [0, 0]), "b", True); f.put("mid", mid, "h")
    f.put("fires", [[*e["p"], *e["sz"], *when(e["born"]), *when(e.get("die")), e["lamp"], len(e["cards"])] for e in d["fires"]], "f"); f.put("cards", [c for e in d["fires"] for c in e["cards"]], "f"); f.put("torch", [[*e["p"], *e["card"], *when(e["die"])] for e in d["torch"]], "f"); f.put("lamps", [[*e["p"], *e["c"], e["e"], e["fire"], *when(e["die"])] for e in d["lamps"]], "f")
    by = lambda b: [b[q] for q in ("h", "w0", "w1", "alpha", "shade")] if b else [-1.]*5
    f.put("plumes", [[e["x"], e["y"], e["z"], e["n"], e["seed"], e["gl"], *when(e["born"]), *when(e.get("die")), *[x for b in e["by"] for x in by(b)]] for e in d["plumes"]], "f"); [f.put(f"dust{q}", d["dust"][q], "f") for q in (1, 2, 3)]; f.put("stop", [when(e) for e in d["stop"]], "f"); f.put("gone", d["gone"], "i")
    f.put("numbers", [*d["path"]["rows"], d["path"]["fps"], *d["stones"], d["shade"], *d["coat"], *d["coatk"], *d["glowk"], *d["burnt"], *d["firelamp"], d["topz"], *d["top"]], "f"); f.put("ring", pic(d["ring"]), "b"); f.put("shades", np.concatenate([pic(x) for x in d["gao"]]), "b"); f.save(OUT + s + "_fall.bytes", f"{s} falls: {tri} triangles {v} corners {cl}, tracks {n}, pictures {d['path']['rows']}, fires {len(d['fires'])} plumes {len(d['plumes'])} dust {[len(x) for x in d['dust']]} {time.time()-t0:.1f} s")
def build(s):
    """From bare ground, the ruin or the rubble to the finished building."""
    t0 = time.time(); d = json.load(open(source("build", s))); f = File(); tri, v, _ = mesh(f, "", columns(d["mesh"])); common(f, d); t = columns(d["tab"]); q = d["tab"]["q"]; c1 = lambda k: t[k][:, 0:1]*q[k]; t1 = c1("t1"); T = np.concatenate([t["c"]*q["c"], c1("t0"), t["D"]*q["D"], np.maximum(1e-4, c1("d")), t["W"]*q["W"], c1("arc"), t["g"]*q["g"], c1("swirl"), t["e"][:, 0:1] + 10*t["e"][:, 1:2], c1("fade"), np.where(t1 > 1.9, 9, t1), np.maximum(1e-4, c1("d1")), t["e"][:, 2:3], c1("glow"), t["e"][:, 3:4], c1("delay")], 1); f.put("plan", T, "f"); nb = 0
    if d["bones"]: b = columns(d["bones"]); nb = d["bones"]["n"]; f.put("boneq", b["q"], "h", True); f.put("boneo", b["o"]*d["bones"]["k"], "f")
    f.put("dust", d["dust"], "f"); f.put("sparks", d["sparks"], "f"); f.put("flames", d["fx"], "f"); f.put("lamps", d["lamps"], "f"); f.put("lights", d["lights"], "f"); f.put("fires", [[*e["xy"], e["W"], *e["c"], *e["z"], *e["k"]] for e in d["fires"]], "f")
    f.put("numbers", [d["T"], *d["magic"], *d["wave"], d["shade"], *d["coat"], *d["topz"], nb, d["bones"]["rows"] if d["bones"] else 0], "f"); f.put("ring", pic(d["ring"]), "b"); f.put("shades", np.concatenate([pic(x) for x in d["gao"]]), "b"); f.save(OUT + s + "_build.bytes", f"{s} is built: {tri} triangles {v} corners, pieces {len(T)}, frames {nb}, seconds {d['T']}, dust {len(d['dust'])} sparks {len(d['sparks'])} fires {len(d['fires'])} lights {len(d['lights'])} {time.time()-t0:.1f} s")
if __name__ == "__main__":
    for s in sys.argv[2:]: globals()[sys.argv[1]](s)
