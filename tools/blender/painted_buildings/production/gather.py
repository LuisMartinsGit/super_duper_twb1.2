"""Our pieces as Blender meshes, for the toolchain's knife: triangles sewn together, with their normals and texture places."""
import json, os, numpy as np
GEO = os.environ["TWB_WORK"] + "/data_heavy/geo/"
def into(frac6, Q):
    bmesh, V = frac6.bmesh, frac6.V
    def gather(k, st, L):
        frac6.BALL.clear(); z = np.load(GEO + f"A_{Q.B}1.npz"); j = json.load(open(GEO + f"A_{Q.B}1.json")); T, N, U, P = (z[c] for c in "TNUP"); o = np.argsort(P, kind="stable"); cut = np.searchsorted(P[o], np.arange(len(j["pieces"])+1)); out = []; lost = 0
        for i, (mt, nm, gp, b, sm) in enumerate(j["pieces"]):
            q = o[cut[i]:cut[i+1]]; t, n, u = T[q].astype(float), N[q], U[q]; bm = bmesh.new(); lay = bm.loops.layers.uv.new("uv"); nl = bm.loops.layers.float_vector.new("nn"); bm.faces.layers.int.new("cap"); key = np.round(t.reshape(-1, 3)*2e4).astype(np.int64); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); vs = [bm.verts.new(p) for p in t.reshape(-1, 3)[first]]; ix = inv.reshape(-1, 3)
            for f in range(len(t)):
                a, c, d = ix[f]
                if a == c or c == d or a == d: continue
                try: x = bm.faces.new((vs[a], vs[c], vs[d]))
                except ValueError: lost += 1; continue
                for l, r in zip(x.loops, range(3)): l[lay].uv = u[f, r]; l[nl] = V([float(e) for e in n[f, r]])
            bm.normal_update()
            if len(bm.faces): out.append(dict(mt=mt, nm=nm, gp=gp, sm=int(sm), bm=bm, closed=all(len(e.link_faces) == 2 for e in bm.edges)))
            else: bm.free()
        print(Q.B, len(out), "pieces", sum(p["closed"] for p in out), "closed,", lost, "faces twice", flush=True); return out, [(*l[:3], l[3], l[4]) for l in j["lamps"]], [], j["movers"]
    frac6.gather = gather; frac6.GONE = set(frac6.GONE) | set(Q.HORSES) | {g for g in ()}
