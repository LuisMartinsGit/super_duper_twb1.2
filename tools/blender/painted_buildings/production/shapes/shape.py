"""shape.py <id>,..: a building's pieces, written the way the toolchain's own dumper writes a model (data_heavy/geo/A_<id>1), and beside them their paint, one row of 36 numbers a piece (data_mine).
It runs in a process of its own: the toolchain has a look.py too."""
import importlib, json, os, sys
import numpy as np
WORK = os.environ["TWB_WORK"]; GEO, MINE = WORK + "/data_heavy/geo/", WORK + "/data_mine/"; os.makedirs(MINE, exist_ok=True)
WHO = dict(garrison=("garrison", "garrison"), range=("archery", "archery"), stable=("stable", "stable"), siegeyard=("siege", "siege"))      # id without its level: file, function
# our materials by the names the toolchain knows (for weight, cloth, breaking); the paint itself comes from look.py
MT = dict(mega="mega", old="mega", wstone="wstone", ashlar="ashlar", stone2="stone2", fstone="mega", dstone="dstone", gold="gold", brass="brass", copper="copper", dkiron="dkiron", steel="bplate", bright="bplate", red="red", redd="redd", black="redd", tile="tile", tilep="tilep", cream="cream", hide="ahide", dhide="ahide", rope="arope", white="cream", sand="cream", water="bplate", hay="thatchm", player="player", pcloth="pcloth", pflag="pcloth", psaddle="pcloth", dark="dark", yard="trodm", forge="warm", horse1="ahide", horse2="ahide", horse3="ahide", mane="ahide")
def mt(m): return MT[m] if m in MT else "aether" if m.startswith("aether") else "warm"
WATT = dict(aether=26., sun=20., fire=26.)
def dump(id):
    import look; from kit import K, tuck
    n, L = id[:-1], int(id[-1]); mod, fn = WHO[n]; K.clear(); getattr(importlib.import_module(mod), fn)(L); tuck(); T, N, U, P, names, rows, moves = [], [], [], [], [], [], []
    for i, p in enumerate(K.pieces):
        t = p["T"]; under = p["grp"] == "Underground base"; k = np.ones(len(t), bool) if under else (t[:, :, 2] > -.02).any(1); t = t[k]
        if not len(t): continue
        b = t.reshape(-1, 3); g = p["grp"] + (f"#{p['mv']}" if p["mv"] >= 0 else ""); names.append((mt(p["m"]), p["name"], g, [round(float(x), 3) for x in (*b.min(0), *b.max(0))], int(p["sm"] > 0))); T.append(t); N.append(p["N"][k]); U.append(p["U"][k]); P.append(np.full(len(t), len(names)-1)); rows.append(look.row(i, p["m"], p["T"].reshape(-1, 3))); moves.append(p["mv"])
    mv = []
    for i, e in enumerate(K.movers):
        d = dict(name=f"m{i}", groups=[g for g in dict.fromkeys(q[2] for q in names) if g.endswith(f"#{i}")], only=None, kind=e["kind"], pivot=[round(float(x), 4) for x in e["pivot"]], axis=[round(float(x), 4) for x in e["axis"]])
        if e["kind"] == "spin": d["turn"] = float(e["turn"])
        else: d["beat"] = float(e["turn"] if e["kind"] == "rock" else e["beat"]); d["tilt"] = float(e["tilt"])
        if e["bob"]: d["bob"], d["beat"] = float(e["bob"]), float(e["beat"])
        mv.append(d)
    kind = lambda c: "aether" if c[2] > c[0] else "fire" if c[1]/max(c[0], 1e-9) < .42 else "sun"; base = dict(aether=.151, sun=.127, fire=.115); lamps = [[round(float(x), 3) for x in l[:3]] + [kind(l[3:6]), round(float(l[4]/base[kind(l[3:6])]*WATT[kind(l[3:6])]), 2)] for l in K.lamps]
    f32 = lambda a: np.concatenate(a).astype(np.float32); np.savez(GEO + f"A_{id}1.npz", T=f32(T), N=f32(N), U=f32(U), P=np.concatenate(P).astype(np.int32)); json.dump(dict(full=int(sum(map(len, T))), fx=[], movers=mv, moves=[int(x) for x in moves], pieces=names, lamps=lamps), open(GEO + f"A_{id}1.json", "w")); np.savez(MINE + id + ".npz", rows=np.stack(rows).astype(np.float32), lamps=np.array(K.lamps, np.float32).reshape(-1, 7)); return len(names), len(mv)
if __name__ == "__main__":
    for id in sys.argv[1].split(","): print(id, "%d pieces, %d of them move" % dump(id))
