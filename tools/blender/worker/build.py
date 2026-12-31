"""build.py - from the man and his clothes to the Worker the game draws.

  python3 build.py <look> <dense|thin|bake|paint>     each stage keeps its work; a later one starts from it

dense: every solid as a closed mesh (marching cubes); his skin as the base mesh's own faces
thin:  thinned to the faces the game may spend (Blender's Decimate), what another part hides taken away
bake:  each part unwrapped onto its sheet; every texel brought onto the sculpture and told which way it looks there
paint: colours, the light painted in, his weights, pictures"""
import sys, time, pickle, os
import numpy as np
from sdf import *
import wpaths as paths, man, body, lowpoly, bake, paint, rig, raster

WORK = paths.WORK; T0 = time.time()
def say(*a): print(f"[{time.time() - T0:6.1f}]", *a, flush=True)
def keep(name, x): pickle.dump(x, open(WORK + name + ".pkl", "wb"), protocol=4); return x
def kept(name): return pickle.load(open(WORK + name + ".pkl", "rb"))


def others(look, n): return [(look.part(m)[0], look.part(m)[1]) for m in look.parts if m != n and m not in look.skin and m not in look.shows.get(n, ())] + ([] if n in look.skin else [(man.skin, (A(-1, -1, -1), A(1, 3, 1)))])


def skin_part(n, look):
    """His own surface where a part of him shows: the base mesh once refined, cut wide of what covers it."""
    s = body.get()["s1"]; V = s["V"]; G = s["G"]; x, y, z = V.T
    if n == "head": ok = (y > look.chest_from) & (np.abs(x) < .15) & (G["k_uarm_L"] + G["k_uarm_R"] < .35)
    elif n == "legs": ok = (y > .21) & (y < .57) & (np.abs(x) < .26)
    else:
        ok = np.zeros(len(V), bool)
        for sd, m in (("L", 1.), ("R", -1.)): t = (V * (m, 1, 1) - man.SH) @ man.U / np.linalg.norm(man.EL - man.SH); ok |= (G[f"k_farm_{sd}"] + G[f"k_hand_{sd}"] > .02) | ((G[f"k_uarm_{sd}"] > .3) & (t > look.arm_from))
    T = s["T"][ok[s["T"]].all(1)]; v, t = lowpoly.welded(V.astype(F), T); return v, t


def meshes(look):
    """Every part of a look as a dense mesh, and how much of it can be seen at all."""
    out = {}
    for n in look.parts:
        if n in look.skin: V, T = skin_part(n, look)
        else: f, (lo, hi), h, col = look.part(n); v, o, s = volume(f, lo, hi, h); V, T, N = surface(v, o, s)
        q = lowpoly.hidden(V, T, others(look, n)) & (n not in look.whole); ar = np.linalg.norm(np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]), axis=1); seen = float(ar[~q].sum() / ar.sum()); out[n] = (V, T, seen); say(f"{n}: {len(T)} faces, {100 * seen:.0f}% to be seen")
    return out


def thin(look, dense, share=1.):
    """Thinned out while still whole, so that no ragged edge has to be kept; then what another part hides goes. Twice:
    how many faces the hidden take with them is only known once it has been tried."""
    out = {}
    for n, (V, T, seen) in dense.items():
        want = look.faces[n] * share; ask = want / max(seen, .15)
        for go in range(3):
            v, t = lowpoly.thinned(V, T, int(ask)); q = lowpoly.hidden(v, t, others(look, n), .0045 if n not in look.skin else .004) & (n not in look.whole); got = int((~q).sum())
            if abs(got - want) < .04 * want: break
            ask = min(ask * want / max(got, 1), len(T))
        v, t = lowpoly.welded(v, t[~q]); out[n] = (v, t); say(f"{n}: {len(t)} faces")
    say("in all", sum(len(t) for _, t in out.values())); return out


_HI = None
def fine():
    """His skin's fine surface, with how hollow or proud each place of it is."""
    global _HI
    if _HI is None:
        s = body.get()["s2"]; S = body.Surface(s["V"], s["T"]); N = s["N"].astype(np.float64); V = S.V; nb = np.zeros_like(V); cnt = np.zeros(len(V))
        for a, b in ((0, 1), (1, 2), (2, 0)): np.add.at(nb, S.T[:, a], V[S.T[:, b]]); np.add.at(cnt, S.T[:, a], 1); np.add.at(nb, S.T[:, b], V[S.T[:, a]]); np.add.at(cnt, S.T[:, b], 1)
        lap = nb / np.maximum(cnt, 1)[:, None] - V; c = (lap * N).sum(1); e = np.sqrt(np.maximum((lap * lap).sum(1), 1e-12))
        for _ in range(2):                                                  # a little wider than one face
            acc = np.zeros(len(V)); 
            for a, b in ((0, 1), (1, 2), (2, 0)): np.add.at(acc, S.T[:, a], c[S.T[:, b]]); np.add.at(acc, S.T[:, b], c[S.T[:, a]])
            c = .5 * c + .5 * acc / np.maximum(cnt, 1)
        _HI = dict(S=S, N=N, UV=s["UV"].astype(np.float64), curv=c)
    return _HI


def baked(look):
    """For every sheet of a look: the game mesh with its place on the sheet, and what each texel knows of the sculpture."""
    low = kept(look.name + "_low"); lo = np.min([v.min(0) for v, _ in low.values()], 0) - .08; hi = np.max([v.max(0) for v, _ in low.values()], 0) + .08
    space = bake.Space([(look.part(n)[0], look.part(n)[1]) for n in look.parts], lo, hi); say("the whole of him on a grid", space.vol.shape); out = {"space": space, "sheets": {}}
    for sheet, size in look.sheets.items():
        names = [n for n in look.parts if look.sheet_of(n) == sheet]; uv, info = bake.unwrap({n: low[n] for n in names}, look.density, size); say(sheet, "unwrapped:", info)
        W = H = size; tex = dict(part=np.full((H, W), -1, np.int16), S=np.zeros((H, W, 3), F), n=np.zeros((H, W, 3), F), nm=np.zeros((H, W, 3), F), occ=np.zeros((H, W), F), sky=np.ones((H, W), F), cav=np.zeros((H, W), F), edge=np.zeros((H, W), F), lown=np.zeros((H, W, 3), F), uv0=np.zeros((H, W, 2), F)); mesh = {}
        for k, n in enumerate(names):
            V, T, UV, vm = uv[n]; N = lowpoly.normals(*low[n])[vm]; tn, sg = bake.tangents(V, T, N, UV); mesh[n] = dict(V=V, T=T, UV=UV, N=N)
            ids, bc = bake.texels(T, UV, W, H); q, (P, Ni, Ti, si) = bake.on(ids, bc, T, V, N, tn, sg[:, None]); nn = Ni / np.maximum(L(Ni), 1e-9)[:, None]; nn[L(Ni) < 1e-6] = (0, 1, 0)        # a face without area has no normal: any will do
            if n in look.skin:
                hi_ = fine(); d, t, b = hi_["S"].nearest(P, k=3); S = hi_["S"].at(t, b, hi_["S"].V).astype(F); g = hi_["S"].at(t, b, hi_["N"]); g = (g / np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9)).astype(F); c = hi_["S"].at(t, b, hi_["curv"][:, None])[:, 0]
                tex["uv0"][q] = hi_["S"].at(t, b, hi_["UV"]); tex["cav"][q] = np.clip(c / 9e-5, 0, 1); tex["edge"][q] = np.clip(-c / 9e-5, 0, 1); bad = d > .004; moved = d
            else:
                body.Field.order = 3; f = look.detail(n); S, tt, err = bake.seat(f, P, nn); bad = err > .0015; S[bad] = P[bad]; g = grad(f, S); g[bad] = nn[bad]; h = F(.004); tex["cav"][q] = np.clip((h - f(S + g * h)) / h, 0, 1); tex["edge"][q] = np.clip((f(S - g * h) + h) / h, 0, 1); body.Field.order = 1; moved = np.abs(tt)
            tex["part"][q] = k; tex["S"][q] = S; tex["n"][q] = g; tex["lown"][q] = nn; tex["nm"][q] = bake.packed(g, Ni, Ti, np.sign(si[:, 0])); tex["occ"][q] = space.occlusion(S, nn); tex["sky"][q] = space.sky(S, nn)
            say(f"  {n}: {q.sum()} texels, {100 * bad.mean():.1f}% not seated, moved {1000 * np.mean(moved):.2f} mm on average")
        out["sheets"][sheet] = dict(names=names, tex=tex, mesh=mesh)
    return out


ALLOW = dict(breeches=("k_pelvis", "k_spine", "k_thigh_L", "k_thigh_R", "k_shin_L", "k_shin_R"), wraps=("k_shin_L", "k_shin_R", "k_foot_L", "k_foot_R"), tunic=("k_pelvis", "k_spine", "k_chest", "k_neck", "k_clav_L", "k_clav_R", "k_uarm_L", "k_uarm_R", "k_thigh_L", "k_thigh_R"),
             vest=("k_pelvis", "k_spine", "k_chest", "k_neck", "k_clav_L", "k_clav_R"), trousers=("k_pelvis", "k_spine", "k_thigh_L", "k_thigh_R", "k_shin_L", "k_shin_R"), boots=("k_shin_L", "k_shin_R", "k_foot_L", "k_foot_R"),
             shirt=("k_pelvis", "k_spine", "k_chest", "k_neck", "k_clav_L", "k_clav_R", "k_uarm_L", "k_uarm_R", "k_farm_L", "k_farm_R"))


def bound(look, baked):
    """The unit: his skeleton and clips (the review page's Worker), and the game mesh hung on it by the base man's own weights."""
    import unit as U, w_fall, skeleton
    u = skeleton.unit(); s = body.get()["s1"]; Vb = s["V"].astype(F); B = len(u.bones); Wb = np.zeros((len(Vb), B), F)
    for i, b in enumerate(u.bones):
        if b in s["G"]: Wb[:, i] = s["G"][b]
    Wb /= np.maximum(Wb.sum(1, keepdims=True), 1e-9); parts = {}
    for sheet, d in baked["sheets"].items():
        for n in d["names"]:
            m = d["mesh"][n]; P = m["V"]; rule = look.stiff.get(n)
            if rule == "apron":
                t = paint.ease(.985, .72, P[:, 1]) * .88; sl = paint.ease(-.07, .07, P[:, 0]); W = np.zeros((len(P), B), F); W[:, u["k_pelvis"]] = 1 - t; W[:, u["k_thigh_L"]] = t * sl; W[:, u["k_thigh_R"]] = t * (1 - sl)      # it hangs from his belt and lies on his thighs
            elif rule: W = np.zeros((len(P), B), F); W[:, u[rule]] = 1
            elif n in ALLOW:
                cols = [u[b] for b in ALLOW[n]]; ok = Wb[:, cols].sum(1) > .5; w = np.zeros_like(Wb[ok]); w[:, cols] = Wb[ok][:, cols]; w /= w.sum(1, keepdims=True); W = rig.spread(Vb[ok], w, P, 5)
            else: W = rig.spread(Vb, Wb, P, 4)
            ji, jw = rig.four(W); parts[n] = U.Mesh(P, m["N"], m["UV"], ji, jw, m["T"])
    u.mesh = U.Mesh.join(*parts.values()); u.light = None; u.clips["fall"] = w_fall.worker_fall(u); return u, parts


def preview(look, parts, u, baked, team=(0x2E / 255, 0x70 / 255, 0xE0 / 255), name="worker"):
    """Pictures as a match would show him."""
    from PIL import Image; import cyc; sh = paint.sheets(look, baked); files = {}
    for sheet, (c, m, nm) in sh.items():
        sv = lambda a, f: Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(f); files[sheet] = (WORK + f"{look.name}_{sheet}_c.png", WORK + f"{look.name}_{sheet}_n.png"); sv(paint.dyed(c, m, team), files[sheet][0]); sv(nm, files[sheet][1]); sv(c, WORK + f"{look.name}_{sheet}_page_c.png"); sv(m, WORK + f"{look.name}_{sheet}_page_m.png")
    def posed(clip, t):
        import unit as U
        c = u.clips[clip]; f = int(round(t * (c.n - 1))); objs = []; M = U.qmat(u.world(c)[1][f])
        for sheet, d in baked["sheets"].items():
            for n in d["names"]:
                m = parts[n]; nr = np.zeros_like(m.nrm, dtype=float)
                for k in range(4): nr += m.jw[:, k:k + 1] * np.einsum("vij,vj->vi", M[m.ji[:, k]], m.nrm)
                objs.append(dict(V=u.skinned(c, [f], m)[0], N=nr / np.maximum(np.linalg.norm(nr, axis=1, keepdims=True), 1e-9), T=m.idx, UV=m.uv, colour=files[sheet][0], normal=files[sheet][1]))
        return objs
    return posed, files


SHOTS = dict(full=[("idle", 0, 22, 8, (0, .98, .05), 4.5, 560, 800), ("idle", 0, 200, 8, (0, .98, .05), 4.5, 560, 800), ("idle", 0, 14, 4, (0, 1.56, .06), 1.45, 560, 800), ("mine", .58, 62, 10, (0, .85, .40), 5.0, 560, 800)],
             face=[("idle", 0, 0, 2, (0, 1.63, .08), .80, 640, 800), ("idle", 0, 38, 4, (0, 1.63, .08), .80, 640, 800), ("idle", 0, 95, 2, (0, 1.63, .06), .80, 640, 800), ("idle", 0, -50, 12, (-.33, 1.02, .16), .95, 640, 800)])


if __name__ == "__main__":
    look = man.LOOKS[sys.argv[1]]; stage = sys.argv[2]; shots = SHOTS[sys.argv[3]] if len(sys.argv) > 3 else SHOTS["full"]
    if stage == "dense": keep(look.name + "_dense", meshes(look))
    if stage in ("dense", "thin"):
        low = keep(look.name + "_low", thin(look, kept(look.name + "_dense")))
        m = [(v, t, lowpoly.normals(v, t), look.part(n)[3]) for n, (v, t) in low.items()]
        S = lambda yaw, pitch=6, tgt=(0, .95, .05), dist=4.6, w=440, h=640: raster.shoot(m, tgt, yaw, pitch, dist, w=w, h=h, bg=(.42, .44, .46))
        raster.sheet([S(20), S(200), S(20, 8, (0, 1.50, .05), 1.6), S(-60, 10, (-.3, 1.0, .25), 1.7), S(0, 2, (0, 1.63, .08), .8), S(70, 2, (0, 1.63, .08), .8)], 6, paths.OUT + "low.png")
    if stage in ("dense", "thin", "bake"):
        b = keep(look.name + "_baked", baked(look)); from PIL import Image
        for sheet, d in b["sheets"].items():
            t = d["tex"]; got = t["part"] >= 0; nm = bake.fill(np.where(got[..., None], t["nm"], A(.5, .5, 1.)), got); ao = bake.fill((1 - t["occ"]) * (.55 + .45 * t["sky"]), got)
            Image.fromarray((np.clip(nm, 0, 1) * 255 + .5).astype(np.uint8)).save(paths.OUT + f"{look.name}_{sheet}_n.png"); Image.fromarray((np.clip(ao, 0, 1) * 255 + .5).astype(np.uint8)).save(paths.OUT + f"{look.name}_{sheet}_ao.png")
    if stage in ("dense", "thin", "bake", "paint", "shoot"):
        b = kept(look.name + "_baked"); u, parts = bound(look, b); keep(look.name + "_unit", (u, parts)); posed, files = preview(look, parts, u, b); import cyc; from PIL import Image
        out = []; last = None
        for i, (clip, t, yaw, pitch, tgt, dist, w, h) in enumerate(shots):
            if (clip, t) != last: sc = cyc.scene(posed(clip, t)); last = (clip, t)
            cyc.shoot(sc, tgt, yaw, pitch, dist, w, h, WORK + f"shot{i}.png"); out.append(np.asarray(Image.open(WORK + f"shot{i}.png").convert("RGB")) / 255.); say("picture", i)
        raster.sheet(out, 4, paths.OUT + f"{look.name}.png")
