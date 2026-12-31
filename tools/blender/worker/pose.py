"""pose.py - the basic human brought into the Worker's rest pose: his joints on the game skeleton's, his fists shut
round the hammer's shaft. What comes out is the body everything he wears is modelled on."""
import numpy as np
import human as H

# His build is the Spearman's (Spearman.fbx, measured by measure_both.py): a head a fifth larger than a real man's, a deep
# chest, thick arms and large hands, on legs of a man's length and thickness. The flesh comes from the base mesh's own targets,
# so it stays a body; only the head is simply made larger, about the joint it turns on.
MAN = dict(gender=1., age=.575, muscle=.80, weight=.52)                    # a strong working man of about forty
HEAD = 1.22                                                               # his head against a real one
def _sides(name, w): return {name.format(s): w for s in "lr"}
DETAILS = {"torso/torso-scale-depth-incr": .6, "torso/measure-bust-circ-incr": .5, "torso/torso-muscle-dorsi-incr": .5, "torso/torso-trans-backward": .3,          # a deep chest carried over his hips, no belly
           "arms/measure-upperarm-circ-incr": .9, "hands/measure-wrist-circ-incr": 1., "neck/measure-neck-circ-incr": 1.2,
           **_sides("arms/{}-upperarm-muscle-incr", .9), **_sides("arms/{}-upperarm-shoulder-muscle-incr", 1.5), **_sides("arms/{}-lowerarm-muscle-incr", .9), **_sides("arms/{}-lowerarm-fat-incr", .7),
           **_sides("hands/{}-hand-scale-incr", 1.3), **_sides("hands/{}-hand-fingers-diameter-incr", 1.2), **_sides("feet/{}-foot-scale-horiz-incr", .4),
           **_sides("legs/{}-lowerleg-muscle-incr", .2),
           # his face: a broad jaw, a strong nose, a low brow. No more than that: it stays a man's face, as the base mesh has it
           "head/head-square": .5, "head/head-scale-horiz-incr": .25, "chin/chin-width-incr": .6, "chin/chin-bones-incr": .4, "nose/nose-scale-horiz-incr": .45, "nose/nose-volume-incr": .5,
           "eyebrows/eyebrows-trans-down": .4, "neck/neck-scale-horiz-incr": .4}                  # targets on top of the sliders: name -> share
LIFT, AHEAD = .008, .003                                                   # how he is set on the game's ground and middle
EL, WR, HIP, KN, AN = (.3397, 1.1704, -.041), (.4348, .9664, .0678), (.088, .930, 0), (.113, .505, .028), (.124, .098, -.028)      # the game skeleton's joints, his left side
G = np.array((-.4246, .8797, .1197)); AX = np.array((.1083, .4874, .8664)); AX /= np.linalg.norm(AX)                                # where the right fist holds the shaft, and the shaft
R_SHAFT = .0265
FINGERS = ("index", "middle", "ring", "pinky")
MX = np.diag([-1., 1., 1.])


def unit(v): v = np.asarray(v, float); return v / np.linalg.norm(v)
def right(p): return np.asarray(p, float) * (-1, 1, 1)


def rod(axis, ang):
    a = unit(axis); K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]]); return np.eye(3) + np.sin(ang) * K + (1 - np.cos(ang)) * K @ K


def between(a, b):
    """The smallest turn that brings a onto b."""
    a, b = unit(a), unit(b); c = np.cross(a, b); s = np.linalg.norm(c); return np.eye(3) if s < 1e-9 else rod(c, np.arctan2(s, a @ b))


def fr(u, n): u = unit(u); n = unit(n - (n @ u) * u); return np.stack([u, n, np.cross(u, n)], 1)
def aligned(u0, n0, u1, n1): return fr(u1, n1) @ fr(u0, n0).T


def aff(R, src, dst, axis=None, k=1.):
    """x -> dst + R S (x - src); S stretches by k along axis."""
    M = R if axis is None else R @ (np.eye(3) + (k - 1) * np.outer(unit(axis), unit(axis))); return np.concatenate([M, (np.asarray(dst) - M @ np.asarray(src))[:, None]], 1)


def then(A, B):
    """First B, then A."""
    return np.concatenate([A[:, :3] @ B[:, :3], (A[:, :3] @ B[:, 3] + A[:, 3])[:, None]], 1)


def at(A, p): return A[:, :3] @ np.asarray(p, float) + A[:, 3]
def about(p, R): return aff(R, p, p)
def mirrored(A): return np.concatenate([MX @ A[:, :3] @ MX, (MX @ A[:, 3])[:, None]], 1)
ID = aff(np.eye(3), np.zeros(3), np.zeros(3))


def thickness(V, W, bone, a, b):
    """Half the thickness of what one bone moves."""
    i, w = W[bone]; p = V[i[w > .6]]; ab = b - a; t = np.clip((p - a) @ ab / (ab @ ab), 0, 1); return float(np.median(np.linalg.norm(p - a - t[:, None] * ab, axis=1)))


def fist(sk, V, W, a0=np.radians(20.), spread=1.0, thumb=None):
    """His right hand shut round a shaft, worked out where the hand lies at rest: every finger bone's move, and the
    shaft's line there (a place on it, its direction from little finger to forefinger)."""
    wr = sk["hand_r"][0]; J = {f: [sk[f"{f}_01_r"][0], sk[f"{f}_02_r"][0], sk[f"{f}_03_r"][0], sk[f"{f}_03_r"][1]] for f in FINGERS + ("thumb",)}
    p = unit(np.cross(J["index"][0] - wr, J["pinky"][0] - wr)); p = -p if p[1] > 0 else p                                   # out of the palm
    a = J["index"][0] - J["pinky"][0]; a = unit(a - (a @ p) * p); out = {}; C = {}; info = {}
    for f in FINGERS:
        j = J[f]; L1, L2, L3 = (np.linalg.norm(j[k + 1] - j[k]) for k in range(3)); t = np.mean([thickness(V, W, f"{f}_0{k + 1}_r", j[k], j[k + 1]) for k in range(2)]); R = R_SHAFT + t
        d = unit(j[1] - j[0]); flat = unit(d - (d @ p) * p - (d @ a) * a * spread); side = between(unit(d - (d @ p) * p), flat)                   # the fingers side by side, square to the shaft
        e = a if a @ np.cross(flat, p) > 0 else -a; a1, a2, a3 = (np.arcsin(min(L / (2 * R), .97)) for L in (L1, L2, L3)); th = (a0 + a1, a1 + a2, a2 + a3)
        D1 = then(about(j[0], rod(e, th[0])), about(j[0], side)); D2 = then(D1, about(j[1], rod(e, th[1]))); D3 = then(D2, about(j[2], rod(e, th[2])))
        out[f"{f}_01_r"], out[f"{f}_02_r"], out[f"{f}_03_r"] = D1, D2, D3; d1 = D1[:, :3] @ d; C[f] = j[0] + R * (rod(e, np.pi / 2 - a1) @ d1); info[f] = dict(t=t, R=R, deg=np.degrees(th), L=(L1, L2, L3))
    c0 = np.mean([C[f] for f in FINGERS], 0); _, _, vt = np.linalg.svd(np.array([C[f] for f in FINGERS]) - c0); ax = vt[0] if vt[0] @ a > 0 else -vt[0]
    for f in FINGERS: info[f]["off"] = float(np.linalg.norm((C[f] - c0) - ((C[f] - c0) @ ax) * ax))
    # the thumb: laid round the shaft from the other side, beside the forefinger
    j = J["thumb"]; b = unit((wr - c0) - ((wr - c0) @ ax) * ax); c = np.cross(ax, b); tt = thickness(V, W, "thumb_03_r", j[2], j[3]); Rt = R_SHAFT + tt
    cyl = lambda x: ((x - c0) @ ax, np.linalg.norm((x - c0) - ((x - c0) @ ax) * ax), np.arctan2((x - c0) @ c, (x - c0) @ b))
    ix = out["index_03_r"]; tipi = cyl(at(ix, J["index"][3])); mi = cyl(J["index"][0]); pi_ = cyl(at(out["index_01_r"], J["index"][1])); sense = np.sign(np.sin(pi_[2] - mi[2])); s_index = cyl(at(out["index_02_r"], J["index"][2]))[0]
    d = unit(j[2] - j[1]); et = unit(np.cross(d, -a))
    def chain(x):
        D1 = about(j[0], rod(x[:3], np.linalg.norm(x[:3])) if np.linalg.norm(x[:3]) > 1e-9 else np.eye(3)); D2 = then(D1, about(j[1], rod(et, x[3]))); D3 = then(D2, about(j[2], rod(et, x[4]))); return D1, D2, D3
    want = tipi[2] + sense * np.radians(thumb["gap"] if thumb else 55.); along = s_index + (info["index"]["t"] + tt) * (thumb["beside"] if thumb else 1.05)
    def cost(x):
        D1, D2, D3 = chain(x); m, i, t = cyl(at(D1, j[1])), cyl(at(D2, j[2])), cyl(at(D3, j[3])); da = np.arctan2(np.sin(t[2] - want), np.cos(t[2] - want))
        return ((i[1] - Rt) / .004) ** 2 + ((t[1] - Rt) / .004) ** 2 + (max(Rt + .002 - m[1], 0) / .003) ** 2 + ((t[0] - along) / .006) ** 2 + ((i[0] - along) / .012) ** 2 + (da / .25) ** 2 + .05 * (x[:3] @ x[:3]) + (max(-x[3], 0) + max(-x[4], 0) + max(x[3] - 1.0, 0) + max(x[4] - 1.2, 0)) ** 2 * 50
    from scipy.optimize import minimize
    best = None
    for seed in ([0, 0, 0, .3, .4], list(.6 * p) + [.3, .4], list(-.6 * a) + [.4, .5], list(.5 * p - .5 * a) + [.5, .5], list(-.8 * unit(j[1] - j[0])) + [.4, .4], list(.8 * unit(j[1] - j[0])) + [.4, .4]):
        r = minimize(cost, np.array(seed, float), method="Powell", options=dict(maxiter=6000, xtol=1e-5, ftol=1e-9)); best = r if best is None or r.fun < best.fun else best
    out["thumb_01_r"], out["thumb_02_r"], out["thumb_03_r"] = chain(best.x); info["thumb"] = dict(cost=float(best.fun), x=np.round(best.x, 3), t=tt, tip=np.round(cyl(at(out["thumb_03_r"], j[3])), 3), want=(along, Rt, want))
    return out, c0, ax, b, info


def standing():
    """The man as the base mesh stands, set on the game's ground."""
    V = H.shaped(DETAILS, **MAN); V[:, 1] += LIFT - V[:H.NBODY, 1].min(); V[:, 2] += AHEAD
    i, w = H.weights()["head"]; c = H.skeleton(V)["head"][0]; V[i] += w[:, None] * (HEAD - 1) * (V[i] - c); return V             # the larger head, joined to the neck by the rig's own shares


def fitted(say=None):
    """The man in the Worker's rest pose: every place of the base mesh, and the move of each of its bones."""
    V = standing(); sk = H.skeleton(V); W = H.weights(); A = {b: ID for b in sk}
    # legs
    hip, knee, ank = sk["thigh_r"][0], sk["calf_r"][0], sk["foot_r"][0]; t0, t1 = knee - hip, right(KN) - right(HIP); A["thigh_r"] = aff(between(t0, t1), hip, right(HIP), t0, np.linalg.norm(t1) / np.linalg.norm(t0))
    s0, s1 = ank - knee, right(AN) - right(KN); A["calf_r"] = aff(between(s0, s1), knee, right(KN), s0, np.linalg.norm(s1) / np.linalg.norm(s0)); A["foot_r"] = A["ball_r"] = aff(np.eye(3), ank, right(AN))
    # the fist, then the arm that carries it
    fingers, c0, ax, b, info = fist(sk, V, W); sh, el, wr = sk["upperarm_r"][0], sk["lowerarm_r"][0], sk["hand_r"][0]
    wdir = right(WR) - G; wdir = unit(wdir - (wdir @ AX) * AX); Rg = aligned(ax, b, AX, wdir); hand = aff(Rg, c0, G); wrist = at(hand, wr)
    u0, f0 = el - sh, wr - el; n0 = np.cross(u0, f0); u1, f1 = right(EL) - sh, wrist - right(EL); n1 = np.cross(u1, f1)
    Ru = aligned(u0, n0, u1, n1); A["upperarm_r"] = aff(Ru, sh, sh, u0, np.linalg.norm(u1) / np.linalg.norm(u0)); Rf = aligned(f0, n0, f1, n1)
    rel = Rg @ Rf.T; q = unit(f1); x = fr(q, n1)[:, 1]; y = rel @ x; y = unit(y - (y @ q) * q); twist = np.arctan2(np.cross(x, y) @ q, x @ y)                     # how far the hand is turned round the forearm
    Rf = rod(q, twist * .5) @ Rf; A["lowerarm_r"] = aff(Rf, el, right(EL), f0, np.linalg.norm(f1) / np.linalg.norm(f0)); A["hand_r"] = hand
    for k, D in fingers.items(): A[k] = then(hand, D)
    for k in list(A):
        if k.endswith("_r"): A[k[:-2] + "_l"] = mirrored(A[k])
    P = np.zeros_like(V); cov = np.zeros(len(V))
    for bone, (i, w) in W.items(): P[i] += w[:, None] * (V[i] @ A[bone][:, :3].T + A[bone][:, 3]); cov[i] += w
    P /= np.maximum(cov, 1e-9)[:, None]
    if say:
        say("wrist", np.round(wrist, 4), "the game's", right(WR), "apart", round(float(np.linalg.norm(wrist - right(WR))) * 1000, 1), "mm; grip to wrist", round(float(np.linalg.norm(wr - c0)) * 1000, 1), "mm; hand turned", round(float(np.degrees(twist)), 1), "deg round the forearm")
        say("upper arm x", round(float(np.linalg.norm(u1) / np.linalg.norm(u0)), 3), "forearm x", round(float(np.linalg.norm(f1) / np.linalg.norm(f0)), 3), "thigh x", round(float(np.linalg.norm(t1) / np.linalg.norm(t0)), 3), "shin x", round(float(np.linalg.norm(s1) / np.linalg.norm(s0)), 3))
        for f in FINGERS: say(f, "half thick", round(info[f]["t"] * 1000, 1), "bends", np.round(info[f]["deg"]), "its middle off the shaft's line by", round(info[f]["off"] * 1000, 1), "mm")
        say("thumb", info["thumb"])
    return dict(V=P, V0=V, A=A, sk=sk, W=W, grip=(c0, ax, b))


if __name__ == "__main__":
    import sys, raster, lowpoly, man, wpaths as paths
    from sdf import volume, surface
    f = fitted(print); V = f["V"].astype(np.float32); T = H.tris(H.faces()); N = lowpoly.normals(V, T)
    FE = H.RAW["F"][np.isin(H.RAW["FG"], [H.RAW["groups"].index(g) for g in ("helper-l-eye", "helper-r-eye")])]; TE = H.tris(FE)
    fn, (lo, hi), h, col = man.PART["hammer"]; HV, HT, _ = surface(*volume(fn, lo, hi, .003)); HN = lowpoly.normals(HV, HT)
    M = [(V, T, N, (.80, .64, .55)), (V, TE, lowpoly.normals(V, TE), (.95, .95, .95)), (HV, HT, HN, (.5, .5, .55))]
    ims = [raster.shoot(M, (0, .9, 0), yaw, 4, 5.2, 420, 760, fov=22) for yaw in (0, 90, 180)] + [raster.shoot(M, G + (0, .02, 0), yaw, pitch, .75, 520, 760, fov=22) for yaw, pitch in ((-90, 5), (-20, 10), (-160, 10), (60, -20), (-60, 60))]
    raster.sheet(ims, 8, paths.OUT + "posed.png")
