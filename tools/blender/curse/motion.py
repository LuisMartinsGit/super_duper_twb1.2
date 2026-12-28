"""motion.py - how the three creatures move. A pose turns stiff parts about their joints; legs are solved from the toe, so a
foot that stands stays where it is. bake() samples every clip, for the review page and for the game alike.

    python motion.py crystalling <folder>                      what the page plays: <kind>_moves.json
    python motion.py crystalling <picture> slash [count turn height metres paint]        a strip of moments of one clip

A clip: seconds, whether it loops, the moments something leaves or lands (hits), for a walk how far one round carries it,
and a function from time (or from how far round the walk is, 0..1) to a pose."""
import cmath, importlib, math, os, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from facets import A, TAU, turn, unit

X, Y, Z = np.eye(3)
FPS = 30
SIDES = ((1, "R"), (-1, "L"))


def ease(x): x = min(1.0, max(0.0, x)); return x * x * (3 - 2 * x)
def ramp(a, b, t): return ease((t - a) / (b - a))


def keys(t, *ks):
    """Through these (time, value) points, resting at each. A third entry: 'in' starts slowly, 'out' ends slowly, 'even' neither."""
    if t <= ks[0][0]: return np.asarray(ks[0][1], float)
    for a, b in zip(ks, ks[1:]):
        if t <= b[0]:
            x = (t - a[0]) / max(b[0] - a[0], 1e-6); how = b[2] if len(b) > 2 else ""; x = x ** 2.4 if how == "in" else 1 - (1 - x) ** 2.4 if how == "out" else x if how == "even" else ease(x); return np.asarray(a[1], float) * (1 - x) + np.asarray(b[1], float) * x
    return np.asarray(ks[-1][1], float)


num = lambda t, *ks: float(keys(t, *ks))
wave = lambda t, period, at=0.0: math.sin(TAU * (t / period + at))
hump = lambda a, b, t: math.sin(math.pi * min(1, max(0, (t - a) / (b - a))))
rot = lambda x=0, y=0, z=0: turn(Y, y) @ turn(X, x) @ turn(Z, z)                   # x: nose down, y: to the right, z: its right side up
ring_out = lambda t, at, often, soon: math.exp(-(t - at) * soon) * math.sin(TAU * often * (t - at)) if t > at else 0.0        # trembles after a blow


def snaps(t, period, *ks, quick=.09):
    """Holds still, then jerks to the next (time, value): how small things look about."""
    t %= period; i = max([j for j, (a, _) in enumerate(ks) if a <= t], default=len(ks) - 1); a, v = ks[i]; was = ks[i - 1][1]; return was + (v - was) * ease(((t - a) % period) / quick)


def step(phase, duty, span, lift):
    """Where a foot is in its round: how far ahead of its place and how high. On the ground it goes back evenly; it leaves and
    lands with the speed of the ground, so it never slides."""
    p = phase % 1
    if p < duty: return span * (.5 - p / duty), 0.0
    q = (p - duty) / (1 - duty); m = -span * (1 - duty) / duty; return (2 * q ** 3 - 3 * q * q + 1) * -span / 2 + (q ** 3 - 2 * q * q + q) * m + (3 * q * q - 2 * q ** 3) * span / 2 + (q ** 3 - q * q) * m, lift * math.sin(math.pi * q ** .82)


class Pose:
    def __init__(s):
        s.R, s.t = np.eye(3), A(0, 0, 0)                 # the whole: how it is turned, how far it is from its place
        s.turn, s.move, s.size, s.aim = {}, {}, {}, {}    # by part: turn about its joint, way from it, size; aim: its turn in the world, whatever carries it
        s.toe, s.free, s.foot, s.curl = {}, {}, {}, {}    # by leg: where its toe is; how far its plane leans with the body; how its foot is tilted; how far its needle is tucked in (radians)
        s.tip, s.arm = {}, {}                             # by scythe: where its point is, or (wrist, turn from rest, how much this counts)
        s.charge = 0.0


# ── joints ───────────────────────────────────────────────────────────────────────────────────────────────────────────

def least(a, b):
    """The smallest turn that takes direction a to direction b."""
    a, b = unit(a), unit(b); v = np.cross(a, b); s = np.linalg.norm(v); return np.eye(3) if s < 1e-9 else turn(v / s, math.degrees(math.atan2(s, a @ b)))


def basis(d, p): d = unit(d); x = unit(p - d * (p @ d)); return np.array([x, np.cross(d, x), d]).T


def two(a, c, l1, l2, pole):
    """Where the joint between two bones is, from a to c; c comes back nearer if it is out of reach."""
    v = c - a; L = np.linalg.norm(v); d = v / max(L, 1e-9); L = min(max(L, abs(l1 - l2) * 1.001), (l1 + l2) * .9995); m = (l1 * l1 - l2 * l2 + L * L) / (2 * L); p = pole - d * (pole @ d); return a + d * m + unit(p) * math.sqrt(max(l1 * l1 - m * m, 0)), a + d * L


class Chain:
    """Bones in one upright plane, from the hip to the toe. Bent, they stay as near to how they stand at rest as their lengths let them."""

    def __init__(s, joints):
        J = np.array(joints); v = J[-1] - J[0]; s.r0 = unit(A(v[0], 0, v[2])); s.n0 = np.cross(Y, s.r0); w = J - J[0]; s.p = w @ s.r0 + 1j * (w @ Y); s.off = w @ s.n0; s.L = np.abs(np.diff(s.p)); d = np.diff(s.p) / s.L; s.F0 = [np.array([s.n0, np.cross(e, s.n0), e]) for e in (s.r0 * z.real + Y * z.imag for z in d)]

    def bent(s, end, curl):
        """A leg of four bones: the hip bone and the needle lean only part of the way, the two long ones between them do the rest."""
        p = s.p; lean = cmath.phase(end / p[4]); a = p[1] * cmath.exp(.42j * lean); c = end - (p[4] - p[3]) * cmath.exp(1j * (.50 * lean - curl)); v = c - a; l1, l2 = s.L[1], s.L[2]; L = min(max(abs(v), abs(l1 - l2) * 1.02), (l1 + l2) * .998); d = v / max(abs(v), 1e-9); m = (l1 * l1 - l2 * l2 + L * L) / (2 * L); side = 1 if ((p[3] - p[1]).conjugate() * (p[2] - p[1])).imag > 0 else -1; return np.array([0, a, a + d * (m + 1j * side * math.sqrt(max(l1 * l1 - m * m, 0))), a + d * L, end])

    def solve(s, hip, toe, up, R, curl=0.):
        v = toe - hip; f = v - up * (v @ up); r = unit(f) if np.linalg.norm(f) > .06 else unit((lambda q: q - up * (q @ up))(R @ s.r0)); n = np.cross(up, r); end = (v @ r) + 1j * (v @ up); q = s.bent(end, curl) if len(s.p) == 5 else s.p * (end / s.p[-1]); m = len(q)
        for _ in range(24):
            if max(abs(abs(q[i + 1] - q[i]) - s.L[i]) for i in range(m - 1)) < 1e-6: break
            q[-1] = end
            for i in range(m - 2, -1, -1): e = q[i] - q[i + 1]; q[i] = q[i + 1] + e / max(abs(e), 1e-9) * s.L[i]
            q[0] = 0
            for i in range(1, m): e = q[i] - q[i - 1]; q[i] = q[i - 1] + e / max(abs(e), 1e-9) * s.L[i - 1]
            if abs(q[-1] - end) < 1e-5: break
        out = []
        for i in range(m - 1): z = (q[i + 1] - q[i]) / s.L[i]; d = r * z.real + up * z.imag; out.append((np.array([n, np.cross(d, n), d]).T @ s.F0[i], hip + r * q[i].real + up * q[i].imag + n * s.off[i]))
        return out


class Rig:
    def __init__(s, c):
        s.c, s.names, s.at, s.up = c, [p.name for p in c.parts], {p.name: p.at if p.hinge is None else p.hinge for p in c.parts}, {p.name: p.parent for p in c.parts}; s.rest = {p.name: 1. if p.hinge is None else 0. for p in c.parts}; s.legs, s.root = {l["name"]: l for l in c.legs}, c.parts[0].name; s.arms = {a["name"]: a for a in getattr(c, "arms", [])}; s.long = "elbow" in c.legs[0]; s.of = set()
        for n, l in s.legs.items():
            l["parts"] = [k + n for k in (("Coxa", "Femur", "Tibia", "Tarsus") if s.long else ("Femur", "Tibia", "Foot"))]; s.of |= set(l["parts"]); l["chain"] = Chain([l[k] for k in ("hip", "elbow", "knee", "ankle", "toe")]) if s.long else None
        for n, a in s.arms.items(): a["parts"] = [k + n for k in ("Shoulder", "Arm", "Scythe")]; s.of |= set(a["parts"]); a["chain"] = Chain([a[k] for k in ("shoulder", "elbow", "wrist", "tip")])

    def solve(s, P):
        """Every part's turn, place of its joint, and size."""
        W = {}
        for n in s.names:
            if n in s.of: continue
            up, at, k1 = s.up[n], s.at[n], P.size.get(n, s.rest[n])                      # what is stowed is not there until a motion says so
            if up is None: W[n] = (P.R @ P.turn.get(n, np.eye(3)), at + P.t, k1); continue
            R, p, k = W[up]; W[n] = (P.aim[n] if n in P.aim else R @ P.turn.get(n, np.eye(3)), p + R @ (k * (at + P.move.get(n, 0) - s.at[up])), k * k1)
        R, p, k = W[s.root]; o = s.at[s.root]; put = lambda q: p + R @ ((q - o) * k)
        for n, l in s.legs.items():
            hip, toe, free = put(l["hip"]), P.toe.get(n, l["toe"]), P.free.get(n, 0.0); up = unit(Y * (1 - free) + (R @ Y) * free)
            if s.long: got = l["chain"].solve(hip, toe, up, R, P.curl.get(n, 0.0))
            else:
                f = P.foot.get(n, np.eye(3)); knee0 = l["knee"] - l["hip"]; to0 = l["ankle"] - l["hip"]; pole0 = knee0 - unit(to0) * (knee0 @ unit(to0)); shin0 = l["ankle"] - l["knee"]; ankle = toe + f @ (l["ankle"] - l["toe"]); pole = least(R @ to0, ankle - hip) @ R @ pole0; knee, ankle = two(hip, ankle, np.linalg.norm(knee0), np.linalg.norm(shin0), pole)
                got = [(basis(knee - hip, pole) @ basis(knee0, pole0).T, hip), (basis(ankle - knee, pole) @ basis(shin0, pole0).T, knee), (f, ankle)]
            for name, (Q, q) in zip(l["parts"], got): W[name] = (Q, q, k * P.size.get(name, 1.0))
        for n, a in s.arms.items():
            got = a["chain"].solve(put(a["shoulder"]), P.tip.get(n, a["tip"]), Y, R); w = 0.
            if n in P.arm: wrist, Q, w = P.arm[n]
            if w > 0:
                S, E, N = a["shoulder"], a["elbow"], a["wrist"]; v = N - S; pole0 = (E - S) - unit(v) * ((E - S) @ unit(v)); h, c = put(S), put(np.asarray(wrist)); pole = least(R @ v, c - h) @ R @ pole0; e, c = two(h, c, np.linalg.norm(E - S), np.linalg.norm(N - E), pole)
                own = [(basis(e - h, pole) @ basis(E - S, pole0).T, h), (basis(c - e, pole) @ basis(N - E, pole0).T, e), (R @ Q, c)]; got = own if w >= 1 else [(between(g[0], o_[0], w), g[1] * (1 - w) + o_[1] * w) for g, o_ in zip(got, own)]
            for name, (Q, q) in zip(a["parts"], got): W[name] = (Q, q, k * P.size.get(name, 1.0))
        return [W[n] for n in s.names]


def quat(R):
    t = np.trace(R)
    if t > 0: s = math.sqrt(t + 1) * 2; q = A((R[2, 1] - R[1, 2]) / s, (R[0, 2] - R[2, 0]) / s, (R[1, 0] - R[0, 1]) / s, s / 4)
    else:
        i = int(np.argmax(np.diag(R))); j, k = (i + 1) % 3, (i + 2) % 3; s = math.sqrt(max(1e-12, 1 + R[i, i] - R[j, j] - R[k, k])) * 2; q = np.zeros(4); q[i] = s / 4; q[j] = (R[j, i] + R[i, j]) / s; q[k] = (R[k, i] + R[i, k]) / s; q[3] = (R[k, j] - R[j, k]) / s
    return q / np.linalg.norm(q)


def matrix(q): x, y, z, w = q; return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
def between(a, b, w): p, q = quat(a), quat(b); q = -q if p @ q < 0 else q; r = p * (1 - w) + q * w; return matrix(r / np.linalg.norm(r))


def bake(c, clips):
    """name -> dict: frames, seconds, loop, hits, round, joints (frame, part, place 3 + turn 4 + size), charge (frame)."""
    rig, out = Rig(c), {}
    for name, m in clips.items():
        n = m.get("frames") or int(round(m["seconds"] * FPS)) + (0 if m.get("loop") else 1); T = np.zeros((n, len(rig.names), 8)); ch = []; last = None
        for f in range(n):
            u = f / n if "round" in m else m["seconds"] * f / (n if m.get("loop") else n - 1); P = m["pose"](rig, u); W = P if isinstance(P, list) else rig.solve(P); ch.append(0.0 if isinstance(P, list) else P.charge)
            for i, (R, p, k) in enumerate(W): T[f, i] = [*p, *quat(R), k]
            if last is not None: T[f, :, 3:7] *= np.where((T[f, :, 3:7] * last).sum(1) < 0, -1, 1)[:, None]
            last = T[f, :, 3:7].copy()
        out[name] = dict(frames=n, seconds=m["seconds"], loop=bool(m.get("loop")), hits=m.get("hits", []), round=m.get("round", 0), joints=T, charge=np.array(ch), steps=m.get("steps", []))
    return out


def fall(rig, start, seconds, seed, blow=1.0, pull=13.0, gone=(1.5, 2.4), push=(0, 0, 0), dust=()):
    """It comes apart: from this pose on every part is a stone of its own; those whose names begin like dust are gone at once.
    Returns the poses of the frames that follow."""
    q = np.random.default_rng(seed); n = len(start); mid = np.array([p for _, p, _ in start]); size = []
    for p in rig.c.parts: V = np.concatenate([g.V for g in p.pieces]); size.append(((V.min(0) + V.max(0)) / 2 - p.at, np.sort((V.max(0) - V.min(0)) / 2)))
    c = np.array([p + R @ size[i][0] for i, (R, p, _) in enumerate(start)]); R = [r for r, _, _ in start]; k0 = [k for _, _, k in start]; o = c - A(mid[:, 0].mean(), 0, mid[:, 2].mean()); v = o * A(1.5, .5, 1.5) * blow / max(np.abs(o).max(), .1) + np.column_stack([q.uniform(-.7, .7, n), q.uniform(.6, 2.4, n), q.uniform(-.7, .7, n)]) * blow + A(*push); w = q.normal(0, 3.4, (n, 3)) / np.array([max(.35, size[i][1][1] * 3) for i in range(n)])[:, None]; out = []
    for f in range(int(seconds * FPS)):
        t = f / FPS
        for _ in range(3):
            h = 1 / FPS / 3; v[:, 1] -= pull * h; c += v * h
            for i in range(n):
                r = size[i][1][0] * .9 + .01
                if c[i, 1] < r:
                    c[i, 1] = r
                    if v[i, 1] < 0: v[i, 1] *= -.28; v[i, 0] *= .72; v[i, 2] *= .72; w[i] *= .66
                a = np.linalg.norm(w[i]); R[i] = turn(w[i] / a, math.degrees(a * h)) @ R[i] if a > 1e-3 else R[i]
        k = [max(0.0, k0[i] * (1 - (ramp(0, .16, t) if rig.names[i].startswith(tuple(dust)) else ramp(gone[0] + (i * .37 % 1) * .4, gone[1] + (i * .37 % 1) * .4, t)))) for i in range(n)]; out.append([(R[i].copy(), c[i] - R[i] @ size[i][0] * k[i], k[i]) for i in range(n)])
    return out


def ends(until, pose, seconds, **how):
    """A death: the pose up to a moment, then it falls to pieces."""
    state = {}
    def die(rig, t):
        if t < until: return pose(rig, t)
        if "run" not in state: state["run"] = fall(rig, rig.solve(pose(rig, until)), seconds - until + .1, **how)
        return state["run"][min(len(state["run"]) - 1, int(round((t - until) * FPS)))]
    return die


# ── the Crystalling: four needles run, two scythes climb over the ground ahead of them ───────────────────────────────

def crystalling():
    def blade(P, side, k, wrist, pitch, yaw=0., roll=0., count=1.): P.arm[side] = (A(wrist[0] * k, wrist[1], wrist[2]), rot(pitch, yaw * k, roll * k), count)
    def mouth(P, t, open_=0., tap=0.):
        for k, s in SIDES: P.turn["Fang" + s] = rot(-7 * open_, 13 * k * open_ + 2 * k * wave(t, .5, .1 * k)); P.turn["PalpA" + s] = rot(-15 * tap * abs(wave(t, .4, .12 * k)) - 8 * open_, 6 * k * open_); P.turn["PalpB" + s] = rot(13 * tap * wave(t, .4, .2 + .12 * k))
    def stand(rig, t):
        """Never still for long: it looks about in jerks, feels the ground, scrapes it with a scythe."""
        P = Pose(); b = wave(t, 2); yaw = snaps(t, 4, (0., 0), (.65, 15), (1.2, 20), (1.95, -11), (3.05, -18), (3.6, 0)); nod = snaps(t, 4, (0., 0), (.67, -7), (1.95, 6), (3.07, -5), (3.6, 0)); P.t = A(.0008 * yaw, .012 * b, 0); P.R = rot(1.3 * wave(t, 2, .1), yaw * .20); P.turn["Abdomen"] = rot(3.4 * wave(t, 2, -.12), 2.5 * wave(t, 4, .3) - .22 * yaw); P.turn["Head"] = rot(nod, yaw * .9, -.2 * yaw)
        mouth(P, t, .3 + .3 * wave(t, 2, .4), max(0, wave(t, 4, .05))); A_ = rig.arms
        u = (t - 1.30) / .60
        if 0 < u < 1: P.tip["R"] = A_["R"]["tip"] + A(.05 * math.sin(math.pi * u), .20 * math.sin(math.pi * u) ** .7, .10 * math.sin(TAU * u))
        u = (t - 2.75) / .30
        if 0 < u < 1: P.tip["L"] = A_["L"]["tip"] + A(0, .11 * math.sin(math.pi * u), .05 * math.sin(math.pi * u))
        for n, a, b_ in (("FL", .72, .92), ("BR", 2.02, 2.22), ("BL", 3.12, 3.32)):
            u = (t - a) / (b_ - a)
            if 0 < u < 1: P.toe[n] = rig.legs[n]["toe"] + A(0, .12 * math.sin(math.pi * u), 0)
        P.charge = .10 + .06 * b; return P
    DUTY, SPAN = .46, .69
    def run(rig, u):
        """Two threes: a scythe, the needle across from it, and the hind one on its own side."""
        P = Pose(); b = lambda at=0.: wave(u, .5, at); s = lambda at=0.: wave(u, 1, at); P.t = A(.014 * s(.05), -.030 + .024 * b(.02), .018 * b(.3)); P.R = rot(5 + 2.6 * b(.33), 3.4 * s(.20), 3.6 * s(.02)); P.turn["Abdomen"] = rot(-5 + 4.0 * b(.58), -6.5 * s(.10), -2.5 * s(.0)); P.turn["Head"] = rot(-4 - 2.4 * b(.36), -3.0 * s(.18), -2.6 * s()); mouth(P, u, .8)
        for n, l in rig.legs.items():
            at = {"FL": .06, "BR": .10, "FR": .56, "BL": .60}[n]; z, y = step(u + at, DUTY, SPAN, .23); P.toe[n] = l["toe"] + A(l["side"] * .02, y, z + (.10 if n[0] == "B" else -.02)); P.curl[n] = 1.3 * y
        for k, side in SIDES: z, y = step(u + (0. if k > 0 else .5), DUTY, SPAN * .94, .34); P.tip[side] = rig.arms[side]["tip"] + A(k * -.06, y - .015, z + .03)
        P.charge = .16; return P
    REST, HIGH, DOWN, PAST = ((.425, .625, .430), 0, 0, 0), ((.345, .800, .300), -124, 16, 10), ((.250, .535, .610), -4, -20, 0), ((.215, .455, .560), 30, -30, -8)
    def slash(rig, t):
        """Rears up with both scythes over its head, throws itself forward and brings them down one after the other."""
        P = Pose(); z, y, nose, yaw = keys(t, (0, (0, 0, 0, 0)), (.18, (-.15, .02, -16, 0)), (.29, (-.05, .15, -27, 6)), (.38, (.25, .03, 9, -11), "in"), (.46, (.24, .09, -9, -2)), (.56, (.36, .01, 11, 12), "in"), (.68, (.33, -.02, 8, 9)), (1.05, (0, 0, 0, 0))); P.t = A(0, y, z); P.R = rot(nose, yaw); P.turn["Abdomen"] = rot(num(t, (0, 0), (.18, 9), (.30, 15), (.40, -15, "in"), (.48, 5), (.58, -13, "in"), (.75, 4), (1.05, 0)), -yaw * .6); P.turn["Head"] = rot(num(t, (0, 0), (.28, 14), (.39, -10, "in"), (.47, 4), (.57, -10, "in"), (1.05, 0)), -yaw * .5); mouth(P, t, num(t, (0, .2), (.26, 1.6), (.60, 1.4), (1.05, .2)))
        for k, side in SIDES:
            hit = .38 if k > 0 else .56; q = [np.r_[v[0], v[1:]] for v in (REST, HIGH, DOWN, PAST)]; w = keys(t, (0, q[0]), (.20, q[1]), (hit - .085, q[1] + (0, .02, -.03, -9, 5, 0)), (hit, q[2], "in"), (hit + .06, q[3], "out"), (hit + .16, q[3]), (1.05, q[0])); blade(P, side, k, w[:3], *w[3:])
        for n, l in rig.legs.items():
            f = n[0] == "F"; a, b = ((.24, .38) if f else (.31, .43)); c_, d = ((.72, .90) if f else (.80, .98)); go = ramp(a, b, t) * (1 - ramp(c_, d, t)); P.toe[n] = l["toe"] + A(0, .14 * (hump(a, b, t) + hump(c_, d, t)), (.27 if f else .22) * go)
        P.charge = num(t, (0, .1), (.28, .7), (.38, 1), (.46, .7), (.56, 1), (.8, .2), (1.05, .1)); return P
    def rise(rig, t):
        """Two blades break out of the ground, hook into it and pull the rest up after them."""
        P = Pose(); y, z, nose = keys(t, (0, (-1.45, -.10, -30)), (.16, (-.82, -.08, -26), "out"), (.34, (-.74, -.08, -22)), (.46, (-.70, .0, -20), "in"), (.78, (.13, .06, 3), "out"), (.96, (-.05, .01, 2)), (1.2, (0, 0, 0))); P.t = A(0, y, z); P.R = rot(nose, 0, 5 * ring_out(t, .80, 6, 9)); P.turn["Abdomen"] = rot(num(t, (0, 24), (.60, 26), (.86, -10), (1.2, 0)), 5 * ring_out(t, .84, 5, 8)); P.turn["Head"] = rot(num(t, (0, 25), (.60, 20), (.80, -12), (1.2, 0)), 14 * ring_out(t, .86, 5, 7)); mouth(P, t, 1.6 * hump(.5, 1.15, t))
        for k, side in SIDES:
            late = .04 * (k < 0); up = keys(t - late, (0, (.20, .78, .24, -138, -4, 0)), (.24, (.24, .80, .30, -132, 8, 0)), (.44, (.26, .74, .52, -34, 2, 0), "in"), (.60, (.40, .66, .46, -8, 0, 0))); own = 1 - ramp(.38 + late, .48 + late, t); blade(P, side, k, up[:3], *up[3:], count=own); P.tip[side] = rig.arms[side]["tip"] + A(0, 0, .06 * (1 - ramp(.70, 1.0, t)))
        for n, l in rig.legs.items():
            a = (.42 if n[0] == "F" else .56) + (.05 if l["side"] < 0 else 0); u = ramp(a, a + .26, t); low = l["toe"] * A(.30, 0, .4) + A(0, -1.25, .05); P.toe[n] = low * (1 - u) + l["toe"] * u + A(0, .50 * math.sin(math.pi * u), 0)
        P.charge = num(t, (0, 1), (.5, .9), (.8, .5), (1.2, .1)); return P
    def die(rig, t):
        P = Pose(); y, nose, lean = keys(t, (0, (0, 0, 0)), (.12, (.13, -20, 6), "out"), (.34, (-.24, 5, 14), "in"), (.42, (-.20, 3, 12)), (.55, (-.22, 4, 13))); P.t = A(-.04 * ramp(.1, .34, t), y, -.12 * ramp(0, .2, t)); P.R = rot(nose, 8 * ramp(0, .3, t), lean); P.turn["Abdomen"] = rot(num(t, (0, 0), (.12, 18), (.36, -8, "in"), (.5, -4))); P.turn["Head"] = rot(num(t, (0, 0), (.12, -18), (.38, 16)), 20 * ramp(.05, .3, t)); mouth(P, t, 1.6 * hump(0, .5, t))
        for k, side in SIDES: v = keys(t, (0, (.425, .625, .430, 0, 0, 0)), (.14, (.36, .78, .36, -80, 34, 0), "out"), (.44, (.33, .52, .56, 26, -34, 0), "in"), (.55, (.33, .52, .56, 30, -36, 0))); blade(P, side, k, v[:3], *v[3:])
        for n, l in rig.legs.items(): u = ramp(.08, .42, t); P.toe[n] = l["toe"] * (1 - u) + (l["hip"] * A(1, 0, 1) + (l["toe"] - l["hip"]) * A(.48, 0, .48)) * u + A(0, .30 * math.sin(math.pi * u) + .10 * u, 0); P.free[n] = .6 * u
        P.charge = num(t, (0, .5), (.12, 1), (.40, .5), (.52, 0)); return P
    return dict(stand=dict(seconds=4, loop=True, pose=stand), walk=dict(seconds=1, loop=True, frames=32, round=SPAN / DUTY, pose=run), slash=dict(seconds=1.05, hits=[.38, .56], pose=slash), rise=dict(seconds=1.2, pose=rise), die=dict(seconds=3.2, pose=ends(.55, die, 3.2, seed=5, dust=("Coxa", "Shoulder", "Palp", "Fang"))))


# ── the Veilstinger: thin legs under a level lance ───────────────────────────────────────────────────────────────────

def veilstinger():
    MANE = {}
    def dress(P, rig, open_=0., spin=0., near=0., slide=0., grow=1., t=0.):
        """The mane opens like an iris; the splinters go round the lance; the lance slides in its collar."""
        for n in rig.names:
            if n.startswith("Mane"):
                p = rig.c.by[n].pieces[0]; d = unit(p.V.mean(0) - p.root); r = d * A(1, 1, 0); q = np.linalg.norm(r)
                if q < .12: P.move[n] = A(0, 0, -.075 * open_)
                else: P.turn[n] = turn(np.cross(d, r / q), 27 * open_); P.move[n] = r / q * .022 * open_
            elif n.startswith("Shard"):
                i = int(n[5:]); o = rig.at[n] - rig.at["Lance"]; a = spin + 5 * wave(t, 5, i * .31); T = turn(Z, a); r = unit(o * A(1, 1, 0)); out = (.014 * wave(t, 2.5, i * .23) + near); P.turn[n] = T @ turn(unit(rig.c.by[n].pieces[0].axis), 9 * wave(t, 5, i * .17)); P.move[n] = T @ (o + r * out) - o; P.size[n] = grow
        P.move["Lance"] = A(0, 0, slide)
    def neck(P, bend, yaw=0.): P.turn["NeckA"] = rot(bend, yaw * .3); P.turn["NeckB"] = rot(-bend * 1.2, yaw * .3)
    def stand(rig, t):
        """Stands high and sways a little; only the lance goes slowly from side to side, looking."""
        P = Pose(); yaw = num(t, (0, 0), (.5, 0), (1.25, 13), (2.05, 13), (3.15, -11), (4.0, -11), (4.75, 0), (5, 0)); lift = num(t, (0, 0), (1.25, -2.5), (2.1, 1.5), (3.15, -3), (4.0, 1), (5, 0)); P.t = A(.018 * wave(t, 5, .1), .016 * wave(t, 2.5), .012 * wave(t, 5, .3)); P.R = rot(1.0 * wave(t, 2.5, .2), yaw * .22, 1.3 * wave(t, 5)); neck(P, 2.2 * wave(t, 2.5, .15), yaw); P.aim["Head"] = rot(lift + .8 * wave(t, 2.5, .3), yaw, 0); dress(P, rig, .16 + .16 * wave(t, 2.5, -.1), t=t, slide=.010 * wave(t, 2.5, .1))
        for n, a, b in (("FR", 1.35, 1.75), ("BL", 3.4, 3.8)):
            u = (t - a) / (b - a)
            if 0 < u < 1: P.toe[n] = rig.legs[n]["toe"] + A(0, .13 * math.sin(math.pi * u), 0)
        P.charge = .10 + .08 * wave(t, 2.5); return P
    DUTY, SPAN = .54, 1.10
    def go(rig, u):
        """Long quick steps, two and two across; the body swings, the lance stays level."""
        P = Pose(); b = lambda at=0.: wave(u, .5, at); s = lambda at=0.: wave(u, 1, at); P.t = A(.028 * s(.02), -.045 + .046 * b(.05), .03 * b(.3)); P.R = rot(6 + 2.4 * b(.3), 4.2 * s(.22), 3.0 * s(.02)); neck(P, -5 + 3.0 * b(.45), -3 * s(.2)); P.aim["Head"] = rot(1.0 * b(.55), .8 * s(.3), .8 * s(.1)); dress(P, rig, -.10 + .10 * b(.6), near=-.012, t=u * 5, slide=.012 * b(.5))
        for n, l in rig.legs.items(): at = {"FR": 0., "BL": .055, "FL": .5, "BR": .555}[n]; z, y = step(u + at, DUTY, SPAN, .36); P.toe[n] = l["toe"] + A(-l["side"] * .09, y, z + (-.03 if n[0] == "F" else .10)); P.curl[n] = 1.25 * y
        P.charge = .14; return P
    FIRE = .44
    def shoot(rig, t):
        """The lance draws back into its collar, the mane opens, the splinters race round it; then all of it at once goes forward."""
        P = Pose(); y, z, nose = keys(t, (0, (0, 0, 0)), (.30, (-.085, -.055, 1.5)), (FIRE - .02, (-.095, -.060, 1.5)), (FIRE + .06, (-.03, -.27, -11), "out"), (.72, (-.035, -.05, 2.0)), (1.0, (0, 0, 0))); P.t = A(0, y, z); P.R = rot(nose); neck(P, num(t, (0, 0), (.30, 5), (FIRE - .02, 6), (FIRE + .07, -9, "out"), (.72, 2), (1., 0)))
        P.aim["Head"] = rot(num(t, (0, 0), (.30, .6), (FIRE - .02, 0), (FIRE + .07, -14, "out"), (.72, 1.6), (1., 0))); dress(P, rig, num(t, (0, .1), (.30, 1.), (FIRE - .02, 1.12), (FIRE + .07, -.45, "out"), (.66, .18), (1., .1)), spin=num(t, (0, 0), (FIRE, 300, "in"), (FIRE + .30, 360, "out")), near=num(t, (0, 0), (.30, -.030), (FIRE - .01, -.036), (FIRE + .10, .085, "out"), (.90, 0)), slide=num(t, (0, 0), (.32, -.19), (FIRE - .02, -.20), (FIRE + .02, .07, "even"), (FIRE + .10, -.12), (.74, .012), (1., 0)), t=t * 5)
        P.charge = num(t, (0, .1), (.30, .75), (FIRE, 1.15), (FIRE + .12, .25), (1., .1)); return P
    SHOTS = tuple(.15 + .6 * i for i in range(5))
    def link(rig, t):
        """Linked to others: braced on its hind legs, the lance raised to the point over all of them, and it shoots without a break."""
        P = Pose(); b = wave(t, 3); k = max((max(0., 1 - ((t - s) % 3) / .42) ** 2 * ramp(0, .03, (t - s) % 3) for s in SHOTS)); P.t = A(.012 * wave(t, 3, .1), -.115 + .010 * b - .030 * k, -.055 - .035 * k); P.R = rot(-10 + 1.0 * wave(t, 3, .2), 0, .8 * wave(t, 3, .4)); neck(P, 15 + 1.5 * b - 3 * k)
        P.aim["Head"] = rot(-50 + 1.4 * wave(t, 3, .3) - 3.5 * k, 1.5 * wave(t, 3, .55), 0); dress(P, rig, .85 + .10 * b - .5 * k, spin=240 * t, near=-.012 + .035 * k, slide=.02 - .10 * k, t=t * 5 / 3)
        P.charge = .62 + .06 * b + .45 * k; return P
    def rise(rig, t):
        """Grows out of the ground as a closed bud, straight up; then the legs let go of it and the lance comes down level."""
        P = Pose(); y = num(t, (0, -3.15), (.80, .16, "out"), (1.05, .10), (1.42, -.07), (1.65, .02), (1.9, 0)); P.t = A(0, y, 0); P.R = rot(0, 25 * (1 - ramp(.1, 1.2, t)), 0); u = 1 - ramp(.86, 1.42, t); neck(P, 4 * ring_out(t, 1.42, 3.5, 6)); nose = num(t, (0, -90), (.90, -90), (1.42, 9, "in"), (1.58, -4), (1.75, 1), (1.9, 0)); P.aim["Head"] = P.R @ rot(nose); dress(P, rig, num(t, (0, -.9), (.95, -.9), (1.34, 1.1), (1.6, -.1), (1.9, .1)), grow=ramp(1.25, 1.7, t), spin=-120 * (1 - ramp(1.2, 1.9, t)), t=t)
        for n, l in rig.legs.items(): a = .90 + (.05 if l["side"] < 0 else 0) + (.07 if n[0] == "B" else 0); v = ramp(a, a + .40, t); o = l["toe"] * A(1, 0, 1); shut = unit(o) * .20 + Y * min(y + .05, -.06 + .02 * n.count("B")); P.toe[n] = shut * (1 - v) + l["toe"] * v + A(0, .26 * math.sin(math.pi * v), 0) + unit(o) * .16 * math.sin(math.pi * v)
        P.charge = num(t, (0, 1), (1.0, .8), (1.5, .4), (1.9, .1)); return P
    def die(rig, t):
        """One leg gives way, the others after it; the lance goes down first and strikes."""
        P = Pose(); y, x, z, nose, lean = keys(t, (0, (0, 0, 0, 0, 0)), (.14, (.05, -.03, -.06, -7, 3), "out"), (.62, (-1.02, .16, .20, 24, -20), "in"), (.72, (-1.0, .17, .22, 22, -19))); P.t = A(x, y, z); P.R = rot(nose, 10 * ramp(.1, .6, t), lean); neck(P, num(t, (0, 0), (.14, -8), (.6, 10, "in"))); P.turn["Head"] = rot(num(t, (0, 0), (.16, -14), (.62, 22, "in"), (.70, 19)), 8 * ramp(.1, .6, t)); dress(P, rig, num(t, (0, .1), (.14, .9), (.62, .3)), near=.06 * ramp(.1, .6, t), t=t, grow=1 - .3 * ramp(.3, .7, t))
        for n, l in rig.legs.items(): a = {"FR": .08, "BR": .20, "FL": .24, "BL": .30}[n]; u = ramp(a, a + .34, t); o = unit(l["toe"] * A(1, 0, 1)); P.toe[n] = l["toe"] + o * .52 * u + A(0, .06 * math.sin(math.pi * u), 0)
        P.charge = num(t, (0, .4), (.14, 1.1), (.5, .3), (.70, 0)); return P
    return dict(stand=dict(seconds=5, loop=True, pose=stand), walk=dict(seconds=1, loop=True, frames=36, round=SPAN / DUTY, pose=go), shoot=dict(seconds=1.0, hits=[FIRE], pose=shoot), link=dict(seconds=3, loop=True, hits=list(SHOTS), pose=link), rise=dict(seconds=1.9, pose=rise), die=dict(seconds=3.4, pose=ends(.72, die, 3.4, seed=8, blow=1.2, dust=("Coxa", "Neck", "Head", "ManeSide"))))


# ── the Godsplinter: weight on six pillars ───────────────────────────────────────────────────────────────────────────

FIRE, RAM, SHOTS, OFF = 1.55, (.86, 1.40), (.70, .82, .94, 1.06, 1.18), 1.10


def godsplinter():
    def cases(P, o, shake=0.):
        """The wing cases rise about their hinges, the front plate leans the other way: light comes out of the seams."""
        for k, s in SIDES: P.turn["Wing" + s] = turn(Y, k * -7 * o) @ turn(Z, k * (19 * o + shake)) @ turn(X, 11 * o); P.move["Wing" + s] = A(k * .10 * o, .07 * o, -.06 * o)
        P.turn["Front"] = rot(7.0 * o); P.move["Front"] = A(0, .030 * o, .07 * o)
    def jaws(P, t, open_=0., chew=0.):
        for k, s in SIDES: c = chew * max(0, wave(t, 1.5, .5 * (k < 0))); P.turn["JawA" + s] = rot(-6 * open_, k * 15 * open_, k * 4 * c); P.turn["JawB" + s] = rot(0, k * 9 * open_ - k * 10 * c); P.turn["Fang" + s] = rot(-6 * c, k * 7 * open_)
    def orb(P, rig, size=1., out=0.): P.size["Orb"] = size; P.move["Cannon"] = unit(A(0, .735, .678)) * out
    def turrets(P, rig, back=(0,) * 5, look=(0,) * 5):
        for i in range(5): b, tip = (A(*v) for v in rig.c.marks["turret%d" % i]); d = unit(tip - b); P.move["Turret%d" % i] = d * -back[i]; P.turn["Turret%d" % i] = turn(unit(np.cross(d, Y) + A(1e-6, 0, 0)), look[i])
    beat = lambda t, period=1.5: (lambda u: math.exp(-((u - .10) / .055) ** 2) + .6 * math.exp(-((u - .28) / .07) ** 2))((t / period) % 1)
    def stand(rig, t):
        """Breathes: the plates part a finger's breadth and close again, the light in the great prism beats like a heart."""
        P = Pose(); b = wave(t, 3); P.t = A(.02 * wave(t, 6), .030 * b, 0); P.R = rot(.7 * wave(t, 3, .1), .7 * wave(t, 6, .2), .6 * wave(t, 6)); P.turn["Head"] = rot(2.6 * wave(t, 3, .2), 6 * wave(t, 6, .1), 1.5 * wave(t, 6, .3)); cases(P, .13 + .13 * wave(t, 3, .05)); jaws(P, t, .25 + .2 * wave(t, 3, .5), 1.); orb(P, rig, 1 + .13 * beat(t), .012 * b); turrets(P, rig, look=[3.5 * wave(t, 6, .19 * i) for i in range(5)])
        for n, a, c in (("FR", 1.7, 2.35), ("BL", 4.4, 5.0)):
            u = (t - a) / (c - a)
            if 0 < u < 1: P.toe[n] = rig.legs[n]["toe"] + A(0, .17 * math.sin(math.pi * u), 0); P.foot[n] = rot(16 * math.sin(math.pi * u) * (1 - u))
        P.charge = .10 + .08 * wave(t, 3) + .10 * beat(t); return P
    DUTY, SPAN = .64, 1.10; ORDER = dict(FR=0., BR=.06, ML=.03, FL=.5, BL=.56, MR=.53)
    def go(rig, u):
        """Three pillars carry it while three go forward; it sinks a little each time they come down."""
        P = Pose(); b = lambda at=0.: wave(u, .5, at); s = lambda at=0.: wave(u, 1, at); P.t = A(.055 * s(.03), -.050 + .050 * b(.02), .035 * b(.3)); P.R = rot(.9 * b(.28), 1.7 * s(.18), 2.3 * s(.02)); P.turn["Head"] = rot(2.8 * b(.52), -2.6 * s(.14), -1.6 * s(.05)); cases(P, .10 + .05 * b(.6), .7 * b(.7)); jaws(P, u * 1.5, .2, .6); orb(P, rig, 1 + .10 * beat(u, .5), .010 * b(.6)); turrets(P, rig, look=[1.8 * b(.55 + .07 * i) for i in range(5)])
        for n, l in rig.legs.items():
            p = (u + ORDER[n]) % 1; z, y = step(p, DUTY, SPAN, .40); q = max(0, (p - DUTY) / (1 - DUTY)); P.toe[n] = l["toe"] + A(-l["side"] * .04 * hump(DUTY, 1, p), y, z + dict(F=-.12, M=.04, B=.22)[n[0]]); P.foot[n] = rot(26 * math.sin(math.pi * min(1, q * 1.7)) - 13 * math.sin(math.pi * max(0, q * 1.9 - .9)))
        P.charge = .12; return P
    def bombard(rig, t):
        """Braces itself, opens its back, and the light in the great prism grows until it leaves. The blow drives it into the ground."""
        P = Pose(); y, z, nose = keys(t, (0, (0, 0, 0)), (.55, (-.04, -.10, -7)), (FIRE - .08, (-.02, -.18, -13)), (FIRE + .08, (-.38, -.46, -5), "out"), (FIRE + .38, (-.24, -.26, 3)), (2.35, (.03, -.03, -.5)), (3.0, (0, 0, 0))); shake = hump(.7, FIRE, t); P.t = A(.006 * wave(t, .07) * shake, y, z); P.R = rot(nose + .5 * wave(t, .09) * shake, 0, .4 * wave(t, .11) * shake); P.turn["Head"] = rot(num(t, (0, 0), (.6, 7), (FIRE - .05, 10), (FIRE + .12, -12, "out"), (2.2, 3), (3., 0))); jaws(P, t, num(t, (0, .2), (1.2, 1.1), (1.8, .4), (3., .2)))
        cases(P, num(t, (0, .1), (.50, .35), (FIRE - .06, 1.35), (FIRE + .10, .45, "out"), (FIRE + .30, .02), (2.5, .16), (3., .1)), 1.4 * wave(t, .08) * hump(.6, 1.75, t)); orb(P, rig, num(t, (0, 1), (.35, .75), (FIRE - .05, 2.05), (FIRE + .01, .0, "even"), (2.05, .0), (2.85, 1., "out")), num(t, (0, 0), (.60, -.10), (FIRE - .06, .16), (FIRE + .07, -.52, "out"), (2.3, .03), (3., 0))); turrets(P, rig, look=[-9 * hump(.4, 1.9, t)] * 5)
        for n, l in rig.legs.items(): a = .10 + .07 * (n[0] == "B"); u = ramp(a, a + .34, t) * (1 - ramp(2.35 + .1 * (n[0] == "B"), 2.7 + .1 * (n[0] == "B"), t)); P.toe[n] = l["toe"] + l["out"] * .17 * u + A(0, .12 * (hump(a, a + .34, t) + hump(2.35, 2.7, t)), 0) if n[0] != "M" else l["toe"]
        P.charge = num(t, (0, .1), (FIRE - .02, 1.3), (FIRE + .15, .5), (2.2, .05), (3., .1)); return P
    def ram(rig, t):
        """Sets its horn under the wall, tears it upward, and comes down on what is left with both forelegs."""
        P = Pose(); z, y, nose = keys(t, (0, (0, 0, 0)), (.48, (-.46, -.14, 7)), (.62, (-.48, -.16, 8)), (.80, (.62, -.14, 6), "in"), (1.02, (.60, .58, -31), "out"), (1.20, (.62, .64, -34)), (1.40, (.76, -.26, 6), "in"), (1.56, (.70, -.13, 3)), (2.4, (0, 0, 0))); P.t = A(0, y, z); P.R = rot(nose, 0, 1.0 * ring_out(t, 1.40, 7, 7)); P.turn["Head"] = rot(num(t, (0, 0), (.48, 17), (.70, 21), (.80, 17), (.98, -36, "out"), (1.20, -30), (1.42, 15, "in"), (1.7, 3), (2.4, 0))); jaws(P, t, num(t, (0, .2), (.6, 1.4), (.86, -.3, "in"), (1.2, 1.), (2.4, .2)))
        cases(P, num(t, (0, .1), (.5, .02), (1.10, .75), (1.40, .02, "in"), (1.52, .55, "out"), (2.1, .1)), .8 * ring_out(t, 1.42, 9, 6)); orb(P, rig, 1 + .25 * hump(.6, 1.6, t), .06 * ring_out(t, 1.40, 5, 6)); turrets(P, rig, look=[5 * ring_out(t, 1.40, 6 + i * .4, 6) for i in range(5)])
        for n, l in rig.legs.items():
            g = l["toe"].copy()
            if n[0] == "F": u = ramp(.60, .76, t); up = ramp(.80, 1.00, t) * (1 - ramp(1.24, 1.40, t, )); back = ramp(1.86, 2.22, t); g += A(l["side"] * .10 * up, .22 * hump(.60, .76, t) + 1.55 * up + .24 * hump(1.86, 2.22, t), (.52 * u + .34 * ramp(1.0, 1.36, t)) * (1 - back)); P.free[n] = up; P.foot[n] = rot(-34 * up)
            else: a, c = ((.58, .78), (1.62, 1.92)) if n[0] == "M" else ((.66, .84), (1.80, 2.12)); g += A(0, .20 * (hump(*a, t) + hump(*c, t)), (.50 if n[0] == "M" else .46) * ramp(*a, t) * (1 - ramp(*c, t)))
            P.toe[n] = g
        P.charge = num(t, (0, .1), (.70, .6), (.86, 1.2), (1.1, .5), (1.40, 1.2), (1.8, .2), (2.4, .1)); return P
    def volley(rig, t):
        """The five smaller prisms turn, each to its own victim, and go off one after the other."""
        P = Pose(); kick = sum(math.exp(-((t - g - .03) / .04) ** 2) for g in SHOTS); g = hump(.0, 1.9, t); P.t = A(0, -.10 * ramp(0, .5, t) * (1 - ramp(1.5, 2.1, t)) - .035 * kick, -.03 * kick); P.R = rot(2.0 * g - .7 * kick, 0, .6 * math.sin(t * 9) * kick); P.turn["Head"] = rot(5 * g, 0, 0); cases(P, .1 + .30 * g, .5 * kick); jaws(P, t, .2 + .5 * g); orb(P, rig, 1 + .12 * beat(t, .75))
        turrets(P, rig, back=[num(t, (0, 0), (s - .16, 0), (s - .02, -.05), (s + .05, .30, "out"), (s + .62, 0)) for s in SHOTS], look=[11 * ramp(.12, .5, t) * (1 - ramp(1.5, 2.0, t)) * (-1 if i in (1, 4) else 1) for i in range(5)]); P.charge = num(t, (0, .1), (.6, .8), (1.2, .7), (1.8, .1)); return P
    def fly(rig, t):
        """The one time it flies. It crouches, throws its back open, unfolds its wings and hangs in the air, its horn on the wall; at
        OFF it goes, and the simulation carries it."""
        P = Pose(); y, z, nose = keys(t, (0, (0, 0, 0)), (.26, (-.36, -.10, -6), "out"), (.50, (-.20, -.08, -9)), (.90, (.86, -.40, 8)), (OFF, (.94, -.52, 11)), (OFF + .10, (.92, .10, 17), "in"), (2.4, (.86, .04, 15))); air = ramp(.50, .92, t); fast = ramp(OFF, OFF + .1, t); hang = wave(t, .29) * air; P.t = A(.03 * wave(t, .37) * air, y + .045 * hang, z); P.R = rot(nose + 1.2 * hang, .8 * wave(t, .41) * air, 2.0 * wave(t, .53) * air * (1 - .6 * fast))
        P.turn["Head"] = rot(num(t, (0, 0), (.26, -12, "out"), (.60, 4), (OFF, 22), (OFF + .10, 27, "in"), (2.4, 25)), 0, 0); jaws(P, t, num(t, (0, .2), (.3, 1.2), (OFF, 1.5), (OFF + .2, .2)))
        o = num(t, (0, .06), (.12, -.04), (.36, 1.18, "out"), (.52, .96), (OFF, 1.0), (OFF + .12, .84, "in"), (2.4, .88)); shake = 2.2 * wave(t, .067) * air + 5 * ring_out(t, .34, 8, 7)
        for k, s in SIDES: P.turn["Wing" + s] = turn(Y, k * -34 * o) @ turn(Z, k * (50 * o + shake)) @ turn(X, 20 * o); P.move["Wing" + s] = A(k * .20 * o, .17 * o, .02 * o)
        P.turn["Front"] = rot(8 * o); P.move["Front"] = A(0, .035 * o, .08 * o); orb(P, rig, num(t, (0, 1), (.4, 1.4), (OFF, 1.9), (2.4, 2.0)), .02); turrets(P, rig, look=[-14 * o] * 5)
        out, size = ramp(.30, .62, t), num(t, (.28, 0), (.46, 1.15, "out"), (.62, 1.55)); beat_ = t * (5.4 + 1.6 * fast); u = math.sin(TAU * beat_); v = math.cos(TAU * beat_); beats = ramp(.52, .74, t)
        for k, s in SIDES: P.size["Hind" + s] = size; P.turn["Hind" + s] = turn(Z, k * (12 * out + beats * (6 + 33 * u))) @ turn(Y, k * (80 * (1 - out) + (4 + 10 * fast) * beats)) @ turn(X, beats * (6 - 24 * v))
        for n, l in rig.legs.items():
            a = dict(F=.62, M=.56, B=.52)[n[0]]; u = ramp(a, a + .34, t); d = dict(F=(-.12, -.10, -.34), M=(.10, -.16, -.62), B=(-.02, -.14, -.86))[n[0]]; P.toe[n] = l["toe"] + A(l["side"] * d[0], y + .52 + d[1] + .05 * wave(t, .33, .13 * len(n) + a), z + d[2] - .10 * fast) * u; P.free[n] = u; P.foot[n] = rot((38 if n[0] != "F" else 26) * u)
        P.charge = num(t, (0, .1), (.34, .8), (OFF, 1.3), (2.4, 1.3)); return P
    def rise(rig, t):
        """The horn breaks the ground; then it climbs out of the hole on its forelegs and shakes its plates."""
        P = Pose(); y, z, nose = keys(t, (0, (-4.3, -1.0, -46)), (.55, (-3.0, -.9, -48), "out"), (.95, (-2.7, -.85, -46)), (1.70, (.18, .10, -12), "out"), (1.95, (-.16, .06, 4), "in"), (2.25, (.03, 0, -1)), (2.7, (0, 0, 0))); P.t = A(0, y, z); P.R = rot(nose, 0, 2.2 * wave(t, .28) * hump(.1, 1.8, t)); P.turn["Head"] = rot(num(t, (0, -14), (.55, -18), (1.2, 10), (1.7, -14), (1.96, 12, "in"), (2.7, 0)), 8 * wave(t, .5) * hump(.2, 1.6, t)); jaws(P, t, num(t, (0, 0), (1.7, 1.2), (2.7, .2)))
        cases(P, num(t, (0, 0), (1.9, .0), (2.12, 1.0, "out"), (2.4, .2), (2.7, .1)), 1.2 * wave(t, .09) * hump(1.95, 2.5, t)); orb(P, rig, num(t, (0, .4), (1.9, .5), (2.15, 1.5, "out"), (2.7, 1))); turrets(P, rig)
        for n, l in rig.legs.items(): a = dict(F=.80, M=1.28, B=1.55)[n[0]] + (.12 if l["side"] < 0 else 0); u = ramp(a, a + .40, t); low = l["hip"] + (l["toe"] - l["hip"]) * A(.55, 0, .7) + A(0, min(0, y) - .9, z); P.toe[n] = low * (1 - u) + l["toe"] * u + A(0, 1.15 * math.sin(math.pi * u), 0); P.foot[n] = rot(-24 * math.sin(math.pi * u))
        P.charge = num(t, (0, 1.2), (1.7, .9), (2.12, 1.1), (2.7, .1)); return P
    def die(rig, t):
        """A foreleg breaks, it goes down on that side; the wing cases burst open, the light leaves them, and it is a heap of stones."""
        P = Pose(); y, nose, lean = keys(t, (0, (0, 0, 0)), (.24, (.10, -9, -3), "out"), (.62, (-.60, 9, 9), "in"), (.74, (-.54, 8, 8)), (1.15, (-.60, 7, 7))); P.t = A(-.12 * ramp(.2, .62, t), y, .10 * ramp(.2, .6, t)); P.R = rot(nose, 0, lean); P.turn["Head"] = rot(num(t, (0, 0), (.24, -20), (.66, 14, "in"), (1.15, 10)), 9 * ramp(.1, .5, t)); jaws(P, t, 1.4 * hump(0, 1.1, t)); cases(P, num(t, (0, .1), (.60, .25), (.80, .3), (1.05, 2.3, "in"), (1.15, 2.5)), 1.6 * wave(t, .08) * hump(.6, 1.1, t)); orb(P, rig, num(t, (0, 1), (.8, 1.2), (1.05, 2.4, "in"), (1.12, 0., "even"))); turrets(P, rig, look=[8 * ring_out(t, .62, 5, 4)] * 5)
        for n, l in rig.legs.items(): a = dict(FL=.12, ML=.20, FR=.26, BL=.28, MR=.32, BR=.36)[n]; u = ramp(a, a + .34, t); P.toe[n] = l["toe"] + l["out"] * .48 * u + A(0, .18 * math.sin(math.pi * u), 0)
        P.charge = num(t, (0, .4), (.24, .9), (.8, .7), (1.08, 1.5, "in"), (1.15, 0)); return P
    return dict(stand=dict(seconds=6, loop=True, pose=stand), walk=dict(seconds=1, loop=True, frames=44, round=SPAN / DUTY, pose=go, steps=[(1 - v) % 1 for v in ORDER.values()]), bombard=dict(seconds=3.0, hits=[FIRE], pose=bombard), ram=dict(seconds=2.4, hits=list(RAM), pose=ram), volley=dict(seconds=2.1, hits=list(SHOTS), pose=volley), rise=dict(seconds=2.7, pose=rise), die=dict(seconds=4.6, pose=ends(1.15, die, 4.6, seed=3, blow=2.0, pull=12, gone=(1.9, 3.0), dust=("Body", "Fang"))),
        fly=dict(seconds=2.4, hits=[OFF], pose=fly), smash=dict(seconds=3.0, pose=ends(.034, lambda rig, t: fly(rig, OFF + .25 + t), 3.0, seed=9, blow=4.4, pull=15, gone=(1.3, 2.2), push=(0, 1.6, -3.4), dust=("Body", "Fang", "Hind", "Orb"))))


MOVES = dict(crystalling=crystalling, veilstinger=veilstinger, godsplinter=godsplinter)


def strip(kind, out, clip, count=8, turn_=140., high=25., metres=0., folder=None):
    """Moments of one clip side by side, two rows, each from the same place."""
    import peek
    from PIL import Image
    body = importlib.import_module(kind).build(); m = MOVES[kind]()[clip]; rig = Rig(body); thing = peek.Painted(kind, folder); part = np.load(f"{folder}/{kind}_model.npz")["part"][thing.who]; at = np.array([p.at for p in body.parts]); metres = metres or dict(crystalling=2.6, veilstinger=4.0, godsplinter=7.0)[kind]; S = 460; ppm = S / metres; Xv, Yv, _ = peek.view(turn_, high); mid = A(0, metres * .20, 0); px = (S / 2 - mid @ Xv * ppm, S / 2 - mid @ Yv * ppm); row = []
    for i in range(count):
        u = i / count if m.get("loop") else i / (count - 1); t = u if "round" in m else u * m["seconds"]; P = m["pose"](rig, t); W = P if isinstance(P, list) else rig.solve(P); R = np.array([w[0] * w[2] for w in W])[part]; p = np.array([w[1] for w in W])[part]; o = at[part]
        thing.charge = 0. if isinstance(P, list) else P.charge; im = thing.draw(turn_, high, ppm, px, (S, S), 2, pose=lambda T: np.einsum("nij,nkj->nki", R, T - o[:, None]) + p[:, None]); g = int(px[1]); im[max(0, min(S - 1, g))] = im[max(0, min(S - 1, g))] * .7 + .3 * A(.9, .5, .3); row.append(im)
    n = (count + 1) // 2; row += [row[-1] * 0] * (2 * n - count); Image.fromarray((np.clip(np.concatenate([np.concatenate(row[:n], 1), np.concatenate(row[n:], 1)], 0), 0, 1) * 255).astype(np.uint8)).save(out)


if __name__ == "__main__":
    import base64, json
    kind, where = sys.argv[1:3]
    if len(sys.argv) > 3: strip(kind, where, sys.argv[3], *[f(v) for f, v in zip((int, float, float, float), sys.argv[4:8])], folder=sys.argv[8] if len(sys.argv) > 8 else os.path.dirname(where) + "/../paint"); sys.exit()
    mod = importlib.import_module(kind); size, out = mod.SIZE, {}
    for name, m in bake(mod.build(), MOVES[kind]()).items():
        J = m["joints"] * np.array([-1, 1, 1, 1, -1, -1, 1, 1]) * np.array([size] * 3 + [1] * 5); far = float(np.abs(J[..., :3]).max()); q = np.concatenate([J[..., :3] / far, J[..., 3:7], J[..., 7:] / 4], 2)                 # x mirrored for the page's right-handed world
        out[name] = dict(frames=m["frames"], seconds=m["seconds"], loop=m["loop"], hits=[round(float(h), 3) for h in m["hits"]], steps=[round(float(h), 3) for h in m["steps"]], round=m["round"] * size, far=far, charge=[round(float(x), 2) for x in m["charge"]], at=base64.b64encode(np.round(np.clip(q, -1, 1) * 32767).astype(np.int16).tobytes()).decode())
    json.dump(out, open(os.path.join(where, kind + "_moves.json"), "w"), separators=(",", ":")); print("MOVES", kind, {k: v["frames"] for k, v in out.items()})
