"""worker.py - the Worker with a man's proportions, a trimmed beard and a hammer.

The Worker of the review page is a dwarf: short legs, a head and hands too large for him, a beard to his belt, and a
pickaxe. Here every bone gets a new place and a new thickness, the mesh follows its weights, his feet and the hand on
the shaft are set again, and the head of the little hammer on his belt becomes the head of the tool he works with."""
import paths
import sys
import numpy as np
from unit import *

SRC = paths.PAGE+"worker.json"
HOOD = (.70, .70, .70)
A = np.array


def frame(d):
    """Three axes, the last along d."""
    d = d / np.linalg.norm(d); x = np.cross([0, 0, 1.] if abs(d[2]) < .9 else [0, 1., 0], d); x /= np.linalg.norm(x); return np.stack([x, np.cross(d, x), d], 1)


def limb(old, new, thick, along=None):
    """What a limb's mesh goes through: along its bone it takes the bone's new length, across it its thickness."""
    a, b = np.linalg.norm(old), np.linalg.norm(new); q = qmat(qfromto(old, new)); F = frame(old); return q @ F @ np.diag([thick, thick, along or b / a]) @ F.T


def places(u):
    """bone -> (where it goes, what its mesh goes through)."""
    H = {b: u.head[i] for i, b in enumerate(u.bones)}; N = {}; S = {}
    def put(b, p, m): N[b] = A(p, float); S[b] = np.diag(A(m, float)) if np.ndim(m) == 1 else A(m, float)
    put("root", (0, 0, 0), (1, 1, 1))
    put("k_pelvis", (0, .965, 0), (.735, 1.0, .77)); put("k_spine", (0, 1.095, 0), (.735, 1.02, .77)); put("k_chest", (0, 1.270, -.005), (.735, .98, .77)); put("k_neck", (0, 1.505, -.008), (.70,) * 3)
    HEAD, SHIFT = A(HOOD), A([0, -.004, .014])               # only his hood is left of the old head
    put("k_head", (0, 1.580, .006), HEAD); S["k_head"] = np.diag(HEAD)
    for b in ("hood1", "hood2"): put(b, N["k_head"] + SHIFT + HEAD * (H[b] - H["k_head"]), HEAD)
    for s, m in (("L", 1.), ("R", -1.)):
        put("k_clav_" + s, (m * .060, 1.462, -.010), (.735, .98, .77)); put("k_uarm_" + s, (m * .188, 1.418, -.010), (1, 1, 1))
        up, fo = H["k_farm_" + s] - H["k_uarm_" + s], H["k_hand_" + s] - H["k_farm_" + s]
        put("k_farm_" + s, N["k_uarm_" + s] + up / np.linalg.norm(up) * .292, (1, 1, 1)); put("k_hand_" + s, N["k_farm_" + s] + fo / np.linalg.norm(fo) * .298, (.60,) * 3)
        S["k_uarm_" + s] = limb(up, N["k_farm_" + s] - N["k_uarm_" + s], .80); S["k_farm_" + s] = limb(fo, N["k_hand_" + s] - N["k_farm_" + s], .74)
        put("k_thigh_" + s, (m * .088, .930, 0), (1, 1, 1)); put("k_shin_" + s, (m * .113, .505, .028), (1, 1, 1)); put("k_foot_" + s, (m * .124, .098, -.028), (.72, .891, .76))
        S["k_thigh_" + s] = limb(H["k_shin_" + s] - H["k_thigh_" + s], N["k_shin_" + s] - N["k_thigh_" + s], .80)
        S["k_shin_" + s] = limb(H["k_foot_" + s] - H["k_shin_" + s], N["k_foot_" + s] - N["k_shin_" + s], .76)
    put("weapon", N["k_hand_R"], (1, 1, 1))
    put("apron1", (0, 1.000, .166), (.735, .78, .77)); put("apron2", (0, .815, .204), (.735, .78, .77))
    return N, S


def moved(u, mesh, N, S):
    """The mesh with every bone at its new place."""
    v = np.zeros_like(mesh.pos); n = np.zeros_like(mesh.nrm)
    for k in range(4):
        for i, b in enumerate(u.bones):
            m = (mesh.ji[:, k] == i) & (mesh.jw[:, k] > 0)
            if not m.any(): continue
            w = mesh.jw[m, k:k + 1]; v[m] += w * (N[b] + (A([0, -.004, .014]) if b == "k_head" else 0) + (mesh.pos[m] - u.head[i]) @ S[b].T); n[m] += w * (mesh.nrm[m] @ np.linalg.inv(S[b]))
    mesh.pos = v; mesh.nrm = n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9); return mesh


def leg(P, Q, u, new, side, foot):
    """Two bones that bring the foot to its place; the knee keeps the side it had."""
    h, k, f = (new.bones.index(f"k_{n}_{side}") for n in ("thigh", "shin", "foot"))
    a, b = np.linalg.norm(new.head[k] - new.head[h]), np.linalg.norm(new.head[f] - new.head[k]); H = P[:, h]; T = foot.copy(); d = T - H; L = np.linalg.norm(d, axis=1); far = L > (a + b) * .999; d /= L[:, None]; L = np.minimum(L, (a + b) * .999); T = H + d * L[:, None]
    pole = P[:, k] - H; pole = pole - (pole * d).sum(1, keepdims=True) * d; ln = np.linalg.norm(pole, axis=1, keepdims=True); pole = np.where(ln > 1e-3, pole / np.maximum(ln, 1e-9), A([0, 0, 1.]))
    c = (a * a + L * L - b * b) / (2 * a * L); s = np.sqrt(np.clip(1 - c * c, 0, 1)); K = H + d * (a * c)[:, None] + pole * (a * s)[:, None]
    for j, p, q, r in ((h, H, K, new.head[k] - new.head[h]), (k, K, T, new.head[f] - new.head[k])):
        was = qrot(Q[:, j], np.tile(r, (len(P), 1))); Q[:, j] = qmul(qfromto(was, q - p), Q[:, j])
    P[:, k] = K; P[:, f] = T; return far.sum()


def arm(P, Q, new, side, hand):
    h, k, f = (new.bones.index(f"k_{n}_{side}") for n in ("uarm", "farm", "hand")); a, b = np.linalg.norm(new.head[k] - new.head[h]), np.linalg.norm(new.head[f] - new.head[k])
    H = P[:, h]; d = hand - H; L = np.linalg.norm(d, axis=1); d /= L[:, None]; far = L > (a + b) * .995; L = np.minimum(L, (a + b) * .995); T = H + d * L[:, None]
    pole = P[:, k] - H; pole = pole - (pole * d).sum(1, keepdims=True) * d; pole /= np.maximum(np.linalg.norm(pole, axis=1, keepdims=True), 1e-6)
    c = (a * a + L * L - b * b) / (2 * a * L); s = np.sqrt(np.clip(1 - c * c, 0, 1)); K = H + d * (a * c)[:, None] + pole * (a * s)[:, None]
    for j, p, q, r in ((h, H, K, new.head[k] - new.head[h]), (k, K, T, new.head[f] - new.head[k])):
        was = qrot(Q[:, j], np.tile(r, (len(P), 1))); Q[:, j] = qmul(qfromto(was, q - p), Q[:, j])
    P[:, k] = K; P[:, f] = T; return far.sum()


def fk(u, c):
    return u.world(c)


def clean_tail(m, p):
    """The tail of his hood shares its place on the sheet with the back of the hood, and wears its shade in dark
    patches. Those faces get a clean place of the same cloth, further up the tail."""
    f = m.idx; c = m.pos[f].mean(1); n = np.cross(m.pos[f[:, 1]] - m.pos[f[:, 0]], m.pos[f[:, 2]] - m.pos[f[:, 0]]); at = lambda i: np.stack([m.uv[i, 0] * 1024 - 300, (1 - m.uv[i, 1]) * 1024 - 540], -1) * 4
    y = at(f)[..., 1]; bad = (p[f] == 26).all(1) & (n[:, 2] < 0) & (c[:, 2] < -.2) & (c[:, 1] < 1.62) & (y.max(1) > 560) & (y.min(1) < 830) & (y.max(1) < 900)
    old = np.unique(f[bad]); k = np.full(len(m.pos), -1); k[old] = len(m.pos) + np.arange(len(old)); uv = at(old)
    new = np.stack([1370 - 1040 + (uv[:, 0] - (1345 - 1040)) * .45, 500 + np.clip((uv[:, 1] - 600) / 270, -.3, 1) * 120], 1); new = new / 4 + [300, 540]
    for a in ("pos", "nrm", "ji", "jw"): setattr(m, a, np.concatenate([getattr(m, a), getattr(m, a)[old]]))
    m.uv = np.concatenate([m.uv, np.stack([new[:, 0] / 1024, 1 - new[:, 1] / 1024], 1)]); m.idx = f.copy(); m.idx[bad] = k[f[bad]]; return np.concatenate([p, p[old]])


def closed(cape, bone):
    """The cape was cut open at the throat, where the beard hung over it: a piece of the same cloth behind the cut."""
    v, f = cape.pos, cape.idx; c = v[f].mean(1); n = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]); front = (c[:, 2] > .01) & (n[:, 2] > 0); q = (v[:, 2] > .03) & (np.abs(v[:, 0]) < .20) & (v[:, 1] > 1.36) & (cape.nrm[:, 2] > .1)
    X = lambda x, y: np.stack([np.ones_like(x), x * x, y - 1.45, (y - 1.45) ** 2, x * x * (y - 1.45)], -1); k = np.linalg.lstsq(X(v[q, 0], v[q, 1]), v[q, 2], rcond=None)[0]
    xs, ys = np.linspace(-.125, .125, 9), np.linspace(1.405, 1.530, 6); g = A([[x, y] for y in ys for x in xs]); z = X(g[:, 0], g[:, 1]) @ k - .005
    ff = f[front]; uv = []
    for x, y in g:                                                       # the cloth beside the cut, as it lies there
        s = A([.085 + (x + .125) * .36, min(y, 1.462)]); a, b, d = (v[ff[:, i], :2] for i in range(3)); e = (b - a)[:, 0] * (d - a)[:, 1] - (b - a)[:, 1] * (d - a)[:, 0]
        w1 = ((s - a)[:, 0] * (d - a)[:, 1] - (s - a)[:, 1] * (d - a)[:, 0]) / e; w2 = ((b - a)[:, 0] * (s - a)[:, 1] - (b - a)[:, 1] * (s - a)[:, 0]) / e; w0 = 1 - w1 - w2; j = np.argmax(np.minimum(np.minimum(w0, w1), w2)); uv.append(cape.uv[ff[j]].T @ A([w0[j], w1[j], w2[j]]))
    nx = len(xs); idx = A([t for r in range(len(ys) - 1) for i in range(nx - 1) for a in [r * nx + i] for t in ((a, a + 1, a + nx + 1), (a, a + nx + 1, a + nx))])
    pos = np.column_stack([g, z]); m = Mesh(pos, np.tile([0, 0, 1.], (len(pos), 1)), A(uv), np.tile([bone, 0, 0, 0], (len(pos), 1)), np.tile([1., 0, 0, 0], (len(pos), 1)), idx); m.nrm = m.fresh_normals(False); return m


def build(log=print, bare=False):
    old = Unit(SRC); new = old.copy(); N, S = places(old)
    p = old.mesh.parts(); m = old.mesh.copy()
    # --- the skirts of tunic and apron end above the knee
    for k, top, keep in ((13, .90, .70), (27, .92, .74)):
        q = p == k; y = m.pos[q, 1]; m.pos[q, 1] = np.where(y < top, top + (y - top) * keep, y)
    # --- the hood closes under his chin, where the beard used to hang over its corners
    ease0 = lambda x: np.clip(x, 0, 1) ** 2 * (3 - 2 * np.clip(x, 0, 1))
    q = ((p == 26) | (p == 29)) & (m.pos[:, 2] > -.02); t = ease0((1.500 - m.pos[q, 1]) / .13); m.pos[q, 0] *= 1 - .42 * t; m.pos[q, 1] -= .035 * t; m.pos[q, 2] -= .020 * t
    # --- the bib of the apron and its straps go up under the cape: the beard used to hide where they end
    ease = lambda x: np.clip(x, 0, 1) ** 2 * (3 - 2 * np.clip(x, 0, 1))
    q = p == 27; t = ease((m.pos[q, 1] - 1.10) / .10); m.pos[q, 1] += .045 * t; m.pos[q, 2] -= .034 * t
    for k in (25, 41): q = p == k; m.pos[q, 2] -= .050 * ease((m.pos[q, 1] - 1.16) / .08)
    q = (p == 13) & (m.pos[:, 2] > .05); m.pos[q, 2] -= .040 * ease((m.pos[q, 1] - 1.05) / .12)
    q = (p == 12) & (m.pos[:, 2] > .08); m.pos[q, 2] += .034 * ease((1.34 - m.pos[q, 1]) / .12) * ease((.33 - np.abs(m.pos[q, 0])) / .16)
    # --- the straps bend with the tunic below them, and not with his chest alone
    cloth = np.where(p == 13)[0]
    for k in (23, 28, 25, 41):
        for i in np.where(p == k)[0]:
            d = np.linalg.norm(m.pos[cloth] - m.pos[i], axis=1); j = np.argsort(d)[:6]; w = 1 / (d[j] + .01) ** 2; t = np.zeros(len(old.bones))
            for a, b in zip(cloth[j], w): np.add.at(t, m.ji[a], m.jw[a] * b)
            t[[old["k_thigh_L"], old["k_thigh_R"]]] = 0; b = np.argsort(-t)[:4]; m.ji[i] = b; m.jw[i] = t[b] / t[b].sum()
    m.nrm = m.fresh_normals()
    p = clean_tail(m, p)
    # --- his tool: the head of the hammer on his belt, on the shaft of the pick
    drop = [6, 8, 10, 45, 47, 30, 31, 32, 33, 36, 37]; tool = [2, 3, 5, 11]
    W = old["weapon"]; o = old.head[W]
    v = m.pos[p == 3] - o; c = v.mean(0); ax = np.linalg.svd(v - c)[2][0]; ax = ax if ax @ A([0, .5, .87]) > 0 else -ax
    strike = A([.0761, -.1185, .6089]) - A([.0598, .269, .4783]); strike -= ax * (strike @ ax); strike /= np.linalg.norm(strike); side = np.cross(strike, ax)
    # Pieces of the tool, in its own frame: (across, ahead, along the shaft)
    F = np.stack([side, strike, ax], 1); own = lambda q: ((m.pos[q] - o) - c) @ F
    BUTT, TOP, THICK = -.470, .395, .74
    out = []
    for k in tool:
        q = p == k; w = own(q)
        if k == 3: w[:, 2] = np.interp(w[:, 2], [w[:, 2].min(), w[:, 2].max()], [BUTT, TOP]); w[:, :2] *= THICK
        if k == 2: w = (w - w.mean(0)) * A([.77, .77, .90]) + A([0, 0, BUTT - .002])
        if k == 5: w[:, :2] *= THICK; w[:, 2] = np.interp(w[:, 2], [w[:, 2].min(), w[:, 2].max()], [-.300, -.055])
        if k == 11: w = (w - w.mean(0)) * 1.0; w = w[:, [0, 1, 2]]
        out.append((k, q, w))
    head = p == 45; hv = m.pos[head]; hn = m.nrm[head]; hc = hv.mean(0)
    long = np.linalg.svd(hv - hc)[2][0]; g = m.pos[p == 47]; up = np.linalg.svd(g - g.mean(0))[2][0]; up = up if up @ (hc - g.mean(0)) > 0 else -up
    up = up - long * (up @ long); up /= np.linalg.norm(up); R = np.stack([np.cross(long, up), long, up], 1)            # across, along the head, up the handle
    SIZE = A([1.60, 1.62, 1.55]); HEADAT = A([0, 0, .345])
    hw = ((hv - hc) @ R) * SIZE + HEADAT
    log("hammer head", np.ptp(hw, axis=0).round(3), "shaft", round(TOP - BUTT, 3))
    if bare: drop = drop + [26, 29]
    keep = ~np.isin(p, drop + tool); body = moved(old, m.only(keep), N, S)
    cape = moved(old, m.only(p == 12), N, S); pieces = [body, closed(cape, new["k_chest"])]
    o2 = N["weapon"]; GRIP = c * 1.0
    def place(q, w, turn=None):
        t = m.only(q); t.pos = o2 + GRIP + w @ F.T; t.ji = np.tile([W, 0, 0, 0], (len(t.pos), 1)); t.jw = np.tile([1., 0, 0, 0], (len(t.pos), 1))
        if turn is not None: t.nrm = t.nrm @ turn.T
        t.nrm = t.nrm / np.linalg.norm(t.nrm, axis=1, keepdims=True); return t
    for k, q, w in out:
        if k == 11: continue
        pieces.append(place(q, w))
    pieces.append(place(head, hw, F @ R.T))
    # the brass nut of the pick holds the hammer's head too: turned to lie on its top
    q = p == 11; w = own(q); wc = w.mean(0); l = np.linalg.svd(w - wc)[2]; flat = l[2]; T = qmat(qfromto(flat, A([0, 0, 1.]))); s = 1.35
    nv = (w - wc) @ T.T * s; nv[:, 2] += HEADAT[2] + np.ptp(hw[:, 2]) / 2 + .006; pieces.append(place(q, nv, F @ T @ F.T))
    new.mesh = Mesh.join(*pieces); new.mesh.nrm = np.where(np.isfinite(new.mesh.nrm), new.mesh.nrm, 0)
    new.head = A([N[b] for b in new.bones]); new.light = None
    # --- his clips: the turns stay, the ground and the shaft are found again
    up_ = (new.head[1, 1]) / old.head[1, 1]
    LH = A([-.026, -.117, -.208])
    for name, c0 in old.clips.items():
        P0, Q0 = old.world(c0); c1 = c0.copy(); pel = old["k_pelvis"]; c1.l = c0.l * up_
        P, Q = new.world(c1); far = 0
        # A little lower than his legs are long: the knees stay as soft as they were.
        for s, sg in (("L", 1.), ("R", -1.)):
            f = old["k_foot_" + s]; t = P0[:, f].copy(); t[:, 0] = t[:, 0] * .69; t[:, 1] = (t[:, 1] - old.head[f, 1]) + new.head[f, 1]
            far += leg(P, Q, old, new, s, t); Q[:, f] = Q0[:, f]
        if name == "mine":
            W1 = new["weapon"]; hand = P[:, W1] + qrot(Q[:, W1], np.tile(LH, (len(P), 1))); far2 = arm(P, Q, new, "L", hand); log("  left arm at full stretch in", far2, "pictures")
        log(name, "legs at full stretch in", far, "of", 2 * len(P))
        new.clips[name] = new.local(P, Q, c1)
    w = new["weapon"]; tip = GRIP + (HEADAT + A([0, np.ptp(hw[:, 1]) / 2, 0])) @ F.T; base = GRIP + (HEADAT - A([0, np.ptp(hw[:, 1]) / 2, 0])) @ F.T
    new.pts = {"tip": ["weapon", *tip.round(4).tolist()], "base": ["weapon", *base.round(4).tolist()], "hand": ["weapon", 0., 0., 0.]}
    P, Q = new.world("mine"); f = int(round(.62 * 30)); new.hits = {"mine": (P[f, w] + qrot(Q[f, w], tip)).round(3).tolist()}; log("the blow lands at", new.hits)
    return old, new


