"""The starting monolith inside every fortress. The cultures' own files only hold the old stones you can see while the walls stand; the rest of the ruin (upper courses of the towers, old battlements, the stair, the ring stone)
is still in there, and it is what stands again when everything built on it has come down."""
import json, numpy as np, math
G5 = "<work>/data/geo5/"
NAMES_ = ("tower stone", "wall stone", "gate post", "gate beam", "post", "beam", "floor slab", "threshold stone")
def ruin_stones():
    z = np.load(G5 + "A_site1.npz"); j = json.load(open(G5 + "A_site1.json")); return z, j["pieces"]
SOLID = ("megat", "megaw", "mega", "megadark"); UPG = ("Old stones: towers", "Old stones: walls", "Old stones: battlements", "Old stones: stair", "Ring stone", "Old stones: posts", "Old stones: beams", "Old stones: great gate", "Old stones: floor", "Old stones: slits")
def near(a, b, t=.05): return all(abs(a[i]-b[i]) < t for i in range(5))
def missing(pieces):
    """Which stones of the ruin a culture's own model leaves out. The ruin splits each stone into a mossy top and weathered sides, so a stone is looked up by name and place of its sides."""
    z, P = ruin_stones(); have = [(p[1], p[3]) for p in pieces if p[0] in SOLID]; out = []; stone = {}
    for i, p in enumerate(P):
        if p[2] in UPG and p[0] in SOLID + ("crack", "water") and p[1] not in ("moss", "base stone"): stone.setdefault((p[1], p[2], round((p[3][0]+p[3][3])/2, 1), round((p[3][1]+p[3][4])/2, 1), 0), []).append(i)
    for i, p in enumerate(P):
        if p[2] not in UPG or p[0] not in ("megaw", "megadark", "crack", "water") or p[1] in ("base stone",): continue
        if any(p[1] == n and near(p[3], b) for n, b in have): continue
        out.append(i)
    # the tops belong to the sides they sit on
    tops = [i for i, p in enumerate(P) if p[0] == "megat" and p[2] in UPG]; side = [i for i in out if P[i][0] == "megaw"]
    for i in tops:
        b = P[i][3]; c = [(b[0]+b[3])/2, (b[1]+b[4])/2]
        if any(P[k][1] == P[i][1] and P[k][3][0]-.02 <= c[0] <= P[k][3][3]+.02 and P[k][3][1]-.02 <= c[1] <= P[k][3][4]+.02 and abs(P[k][3][5]-b[5]) < .04 for k in side): out.append(i)
    return z, P, sorted(set(out))
def hidden(f, pieces):
    """The ruin's stones that a finished fortress hides. Age 0 shows them all but two battlements, which its lookouts stand over; those keep their moss."""
    return extra(pieces) if f != "age01" else extra(pieces, lambda p: p[1] == "old merlon", False)
def extra(pieces, pick=lambda p: True, plain=True):
    """Those stones as plain old stone, without the moss: (triangles, normals, texture places, piece number, pieces)."""
    z, P, ix = missing(pieces); ix = [i for i in ix if pick(P[i])]; m = np.isin(z["P"], ix); mp = {i: k for k, i in enumerate(ix)}; ren = dict(megat="mega", megaw="mega", water="crack") if plain else {}; return z["T"][m], z["N"][m], z["U"][m], np.array([mp[i] for i in z["P"][m]], np.int32), [(ren.get(P[i][0], P[i][0]), P[i][1], P[i][2], P[i][3], P[i][4]) for i in ix]
MOUND = dict(al=(1.15, 2.55, "moa"), fe=(1.25, 2.60, "mof"), ru=(1.20, 2.55, "mor"), ag=(.55, 2.30, "moo"))
def mound(f):
    """Fine rubble in the middle of the court: hidden inside the keep while that stands, and what the big pieces come to rest on."""
    import tex6
    H, R_, m = MOUND[f[:2]]; n = 26; g = np.linspace(-R_*1.18, R_*1.18, n); X, Y = np.meshgrid(g, g); nz = tex6.fbm(n, 4, 3, 40 + sum(map(ord, f)), .6, False); nz = nz/nz.std(); r = np.maximum(np.hypot(X, Y)/R_, np.maximum(np.abs(X), np.abs(Y))/R_*.98); Z = .36 + H*np.clip(1-r**2, -.3, 1)*(1 + .10*nz) + .055*nz; gx, gy = np.gradient(Z, g, axis=1), np.gradient(Z, g, axis=0); NN = np.stack([-gx, -gy, np.ones_like(Z)], 2); NN /= np.linalg.norm(NN, axis=2, keepdims=True); T, N = [], []
    for i in range(n-1):
        for j in range(n-1):
            q = [(i, j), (i, j+1), (i+1, j+1), (i+1, j)]; p = [np.array([X[a], Y[a], Z[a]]) for a in q]; k = [NN[a] for a in q]
            for t in ((0, 1, 2), (0, 2, 3)) if (i+j) % 2 else ((0, 1, 3), (1, 2, 3)): T.append([p[x] for x in t]); N.append([k[x] for x in t])
    T, N = np.array(T), np.array(N); ok = (T[..., 2] > .30).any(1); return T[ok], N[ok], m
if __name__ == "__main__":
    import sys, trim
    from collections import Counter
    for f in sys.argv[1].split(","):
        j = json.load(open(G5 + f"A_{f}.json")); a = np.load(G5 + f"A_{f}.npz"); T, N, U, P, pcs = extra(j["pieces"]); print(f, "stones the culture hides:", dict(Counter((p[2].replace("Old stones: ", ""), p[0]) for p in pcs)), "triangles", len(T)); A = trim.f32(np.concatenate([a["T"], T])); n0 = len(a["T"]); trim.LIB.build(len(A), trim.pf(A)); W, H = 700, 760; hit = np.zeros(len(pcs), int); X, Y = np.meshgrid((np.arange(W)+.5)/W*2-1, 1-(np.arange(H)+.5)/H*2); c = np.array([0, 0, 4.5]); rad = 8.2; o = np.zeros(W*H, np.int32)
        for p in (20, 35, 47, 65, 85):
            for az in range(0, 360, 30): az_, pi_ = math.radians(az+11), math.radians(p); d = np.array([math.sin(az_)*math.cos(pi_), -math.cos(az_)*math.cos(pi_), math.sin(pi_)]); r = np.cross(-d, [0, 0, 1]); r /= np.linalg.norm(r); u = np.cross(r, -d); S = (c + d*60 + r*(X*rad)[..., None] + u*(Y*rad)[..., None]).reshape(-1, 3); trim.LIB.cross_(len(S), trim.pf(trim.f32(S)), trim.pf(trim.f32(S - d*120)), o.ctypes.data_as(trim.PI)); q = o[o >= n0] - n0; hit += np.bincount(P[q], minlength=len(pcs))
        s = sorted(((int(h), p[1], p[2].replace("Old stones: ", ""), [round((p[3][k]+p[3][k+3])/2, 1) for k in range(3)], round(p[3][5], 2)) for h, p in zip(hit, pcs) if h > 60), reverse=True); print("   pokes out:", len(s), "of", len(pcs)); [print("     ", x) for x in s[:26]]
