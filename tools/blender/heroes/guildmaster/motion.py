"""motion.py: how he moves. hero.clips() hands these to the kit, 30 pictures a second.

    CLIPS                   what there is and how long: Idle, Trade, Run, Attack, Throw, Bounty, Restock, Seize, Death
    clip(name)              its pictures, each a pose {bone: matrix from rest} in the metres he is drawn in, everything whole
    python phase6.py ...    looks at them, measures them, films them

A movement is written down as a few key poses. A key names only what changes at that picture, so his hips may go first, his chest after them, his hand last.
Between two keys everything runs on a smooth curve that never overshoots. From those numbers body() stands him up: feet on their places first, then the fist on
the staff and the left hand where it is wanted, and last of all what hangs on him swings after it.

Metres of the 1.80 m man, front on -Y, his left on +X, degrees. Forward, down and to his right are the positive ways to lean, nod and twist.
"""
import functools, math
import bpy                                                    # first, it brings mathutils along
import numpy as np
from mathutils import Matrix, Quaternion, Vector
import figure as F, gear as G, model as M
from figure import V, ease, lerp
from kit import mesh, shapes as K

FPS, G9 = 30, 9.81
R, UP = F.R, V(0, 0, 1)
TOE, HEEL, ANKLE = V(0, -.249, -.073), V(0, .102, -.073), .073      # the two edges his boots roll over, from the ankle
# what a pose is made of, and what it is as he stands: exactly the approved stance, WORK["hero"] in model.py
STILL = dict(hips=(0, 0, 0), pitch=0, roll=0, yaw=0, lean=2, side=0, twist=0, look=10, nod=0, tilt=0, shrug=0, shrug_L=0, reach_=0,
             fist=M.WORK["hero"]["right"][0], line=M.WORK["hero"]["right"][1], bow=M.WORK["hero"]["right"][2], grip=M.OVER, wrist=M.HIP[0], fingers=M.HIP[1], palm=M.HIP[2], elbow=M.HIP[3], open=0, open_R=0,
             foot_R=(-.125, .050, 0), out_R=-22, tip_R=0, knee_R=(-.25, -1, 0), foot_L=(.190, -.165, 0), out_L=30, tip_L=0, knee_L=(.35, -1, 0),
             belt=1, coins=0, toss=0, flip=0, loose=0, wrist_R=(-.40, -1.0, .06), fingers_R=(0, -1, 0), palm_R=(.7, -.2, -.7), elbow_R=(-.85, .45, -.20), slump=0, drawers=0, door=0, arms=0, wind=0, aside=0)


# ------------------------------------------------------------------ from key poses to numbers for every picture
def slopes(t, y, loop):
    """The slope at every key: none at a turning point, else between the two sides, so that the curve never overshoots (Fritsch and Carlson)."""
    n = len(t); h = np.diff(t); d = np.diff(y) / h; m = np.zeros(n)
    if n == 1: return m
    def mid(h0, h1, d0, d1): return 0. if d0 * d1 <= 0 else 3 * (h0 + h1) / ((2 * h1 + h0) / d0 + (h1 + 2 * h0) / d1)
    for i in range(1, n - 1): m[i] = mid(h[i - 1], h[i], d[i - 1], d[i])
    if loop: m[0] = m[-1] = mid(h[-1], h[0], d[-1], d[0])
    return m


def curve(keys, n, loop):
    """A number (or several) for pictures 0 to n. keys: [(picture, value or values[, slopes a picture])]."""
    keys = sorted(keys, key=lambda k: k[0]); t = np.array([k[0] for k in keys], float); Y = np.array([np.atleast_1d(np.array(k[1], float)) for k in keys]); x = np.arange(n + 1.)
    if loop and t[-1] < n: t = np.append(t, t[0] + n); Y = np.vstack([Y, Y[:1]]); keys = keys + [keys[0]]
    if loop and t[0] > 0: x = np.where(x < t[0], x + n, x)
    x = np.clip(x, t[0], t[-1]); o = np.empty((n + 1, Y.shape[1])); i = np.clip(np.searchsorted(t, x, "right") - 1, 0, max(len(t) - 2, 0))
    if len(t) == 1: return np.repeat(Y, n + 1, 0)
    for c in range(Y.shape[1]):
        y = Y[:, c]; m = slopes(t, y, loop)
        for k, q in enumerate(keys):
            if len(q) > 2: m[k] = np.atleast_1d(q[2])[c]
        h = t[i + 1] - t[i]; u = (x - t[i]) / h; o[:, c] = (2 * u ** 3 - 3 * u ** 2 + 1) * y[i] + (u ** 3 - 2 * u ** 2 + u) * h * m[i] + (-2 * u ** 3 + 3 * u ** 2) * y[i + 1] + (u ** 3 - u ** 2) * h * m[i + 1]
    return o


def numbers(poses, n, loop=False, base=None):
    """poses: [(picture, {what: value})]. A value that is a tuple of two tuples carries its slope. [{what: value}] for every picture."""
    base = {**STILL, **(base or {})}; K_ = {k: [] for k in base}
    for f, p in poses:
        for k, v in p.items(): K_[k] = [q for q in K_[k] if q[0] != f] + [(f, *v) if isinstance(v, list) else (f, v)]                                                   # said twice, the last word counts
    o = [dict() for _ in range(n + 1)]
    for f_, p_ in (("fingers", "palm"), ("fingers_R", "palm_R")):                             # a hand turns over as a whole. Its two directions apart would pass through nothing when it goes from palm down to palm up
        t = sorted({q[0] for k in (f_, p_) for q in K_[k]}); near = lambda keys, x, b: max((q for q in keys if q[0] <= x), key=lambda q: q[0], default=(0, b))[1]; Q = []
        for x in t: q = F.basis(near(K_[f_], x, base[f_]), near(K_[p_], x, base[p_])).to_quaternion(); Q.append((x, tuple(-q if Q and sum(a * b for a, b in zip(Q[-1][1], q)) < 0 else q)))
        if Q:
            c = curve(Q, n, loop); T = [Quaternion(tuple(r)).normalized().to_matrix() for r in c]; K_[f_] = K_[p_] = None
            for f in range(n + 1): o[f][f_], o[f][p_] = tuple(T[f].col[0]), tuple(T[f].col[1])
    for k, keys in K_.items():
        if keys is None: continue
        if not keys: keys = [(0, base[k])]
        elif not loop and min(q[0] for q in keys) > 0: keys = [(0, base[k])] + keys
        c = curve(keys, n, loop); one = np.ndim(base[k]) == 0
        for f in range(n + 1): o[f][k] = float(c[f, 0]) if one else tuple(float(q) for q in c[f])
    return o


# ------------------------------------------------------------------ from numbers to a pose
def stands():
    """Where his feet stand in the approved stance. The left one was asked for 13 mm further than his leg is long, so it is read from the pose and not from the numbers."""
    F.RIGHT[0] = M.FIST; BN, D = M.stance(); o = {}
    for S in "RL": q = D[f"foot_{S}"] @ Vector(BN[f"foot_{S}"][1]); o[f"foot_{S}"] = (q.x, q.y, q.z - ANKLE)
    return o


def foot(P, S):
    """Where an ankle stands: the boot rolls over its toe when the heel lifts, over its heel when the toe lifts."""
    x, y, up = P[f"foot_{S}"]; tip = P[f"tip_{S}"]; Z = R("Z", P[f"out_{S}"]); T = Z @ R("X", tip); e = TOE if tip > 0 else HEEL; return V(x, y, ANKLE + up) + Z @ e - T @ e, T


STILL.update(stands())


def fist(BN, D, P, near=None, turn=None):
    """His right hand round the staff. Of all turns about the shaft it takes the one that bends the wrist least, near the one before. Gives that turn; with turn= it is given and he takes it."""
    b = F.figure(); g, ax, _ = F.grip(M.FIST); line = Vector(P["line"]).normalized(); base = ax.rotation_difference(line).to_matrix(); w = Vector(BN["hand_R"][1]); own = (Vector(BN["hand_R"][2]) - w).normalized(); H = D["upperarm_R"] @ Vector(BN["upperarm_R"][1]); p = Vector(P["fist"]); bow = Vector(P["bow"])
    a = (Vector(BN["forearm_R"][1]) - Vector(BN["upperarm_R"][1])).length; c = (Vector(BN["forearm_R"][2]) - Vector(BN["forearm_R"][1])).length; far = (a + c) * .9985
    def wrist(t):
        T = Matrix.Rotation(t, 3, line) @ base; q = p - T @ (g - w); d = q - H; l = d.length
        if l > far * .97: q = H + d * (far * (.97 + .03 * (1 - math.exp(-(l / far - .97) / .03))) / l)              # out of reach he comes as near as he can, softly
        return T, q
    def bent(t):
        T, q = wrist(t); d = q - H; l = d.length; d = d / l; x = (a * a - c * c + l * l) / (2 * l); s = (bow - d * bow.dot(d)).normalized(); E = H + d * x + s * math.sqrt(max(a * a - x * x, 0)); return (T @ own).angle(q - E)
    if turn is None:
        many = [k / 96 * math.tau for k in range(96)] if near is None else [near + math.radians(k) for k in range(-24, 25, 3)]; t = min(many, key=bent); lo, hi = t - .07, t + .07
        for _ in range(22):
            m, n = lo + (hi - lo) * .382, lo + (hi - lo) * .618
            if bent(m) < bent(n): hi = n
            else: lo = m
        return (lo + hi) / 2
    T, q = wrist(turn); mesh.turned(BN, D, "hand_R", T); mesh.reach(BN, D, "upperarm_R", "forearm_R", q, bow); return math.degrees(bent(turn))


def twist_of(BN, D, S):
    """How far a hand is turned about the forearm it hangs on, in radians."""
    ax = (Vector(BN[f"forearm_{S}"][2]) - Vector(BN[f"forearm_{S}"][1])).normalized(); q = (D[f"forearm_{S}"].to_3x3().transposed() @ D[f"hand_{S}"].to_3x3()).to_quaternion(); w = 2 * math.atan2(Vector((q.x, q.y, q.z)).dot(ax), q.w); return (w + math.pi) % math.tau - math.pi, ax


def skeleton(P):
    """Hips, back, head, collarbones and legs, as figure.stand() sets them, with more ways to move."""
    b = F.figure(); BN = b.bones(); tw = P["twist"]
    D = mesh.fk(BN, {"hips": R("Z", -4 + P["yaw"]) @ R("Y", -3.5 + P["roll"]) @ R("X", P["pitch"]), "spine": R("Y", 4 + P["side"] * .5) @ R("X", P["lean"]) @ R("Z", -2 - tw * .4), "chest": R("Y", 2.5 + P["side"] * .5) @ R("X", P["lean"]) @ R("Z", -3 - tw * .6),
                     "neck": R("X", -2 + P["nod"] * .4) @ R("Z", 3 + tw * .5), "head": R("X", -3 + P["nod"] * .6) @ R("Y", P["tilt"]) @ R("Z", P["look"] + tw * .5), "clavicle_R": R("Y", P["shrug"] - 2), "clavicle_L": R("Y", 2 - P["shrug_L"]) @ R("Z", -P["reach_"])}, V(-.030, .010, -.022) + Vector(P["hips"]))
    J = lambda n: Vector(BN[n][1]); down = 0.                 # his left leg is stretched as he stands. Where a movement would need it longer, his hips give way instead of the foot
    for _ in range(4):
        for S in "RL":
            H = D[f"thigh_{S}"] @ J(f"thigh_{S}"); q = foot(P, S)[0]; l = ((J(f"shin_{S}") - J(f"thigh_{S}")).length + (J(f"foot_{S}") - J(f"shin_{S}")).length) * .99995; flat = V(H.x - q.x, H.y - q.y, 0).length_squared; over = H.z - down - q.z - math.sqrt(max(l * l - flat, 1e-4)); down += max(over, 0)
    if down > 1e-6: X = Matrix.Translation((0, 0, -down)); D = {b: X @ T for b, T in D.items()}
    for S in "RL": p, T = foot(P, S); mesh.turned(BN, D, f"foot_{S}", T); mesh.reach(BN, D, f"thigh_{S}", f"shin_{S}", p, P[f"knee_{S}"])
    return BN, D


@functools.lru_cache
def stance():
    """What the approved stance says about his right hand: how far its turn is from the easiest one, how the forearm lies under it, how the staff lies in it."""
    F.RIGHT[0] = M.FIST; _, D0 = M.stance(); D0 = M.rest_of_him({b: q.copy() for b, q in D0.items()}, "hero", whole=True); BN, D = skeleton(STILL); g, ax, _ = F.grip(M.FIST); line = Vector(STILL["line"]).normalized(); T = D0["hand_R"].to_3x3() @ ax.rotation_difference(line).to_matrix().transposed(); q = T.to_quaternion(); t0 = 2 * math.atan2(Vector((q.x, q.y, q.z)).dot(line), q.w)
    t = fist(BN, D, STILL, t0); return dict(off=t0 - t, start=t, wring=twist_of(BN, D0, "R")[0], staff=D0["hand_R"].inverted() @ D0["staff"], ax=ax if ax.z > 0 else -ax, D=D0)


def spread(BN, D, S, k):
    """Opens the fingers of a hand: 0 as the body was made, 1 flat, below 0 a fist."""
    if abs(k) < 1e-6: return
    ax = Vector(F.figure().grip[S][1]) * (1 if S == "L" else -1)
    for b, a in ((f"fing1_{S}", 62), (f"fing2_{S}", 100)): mesh.turned(BN, D, b, D[b].to_3x3() @ Matrix.Rotation(math.radians(-a * .42 * k), 3, ax))


def wring(BN, D):
    """Half of what his right hand turns about its forearm is done by the forearm, bracer and all. As he stands it is none."""
    w, ax = twist_of(BN, D, "R"); w = (w - stance()["wring"] + math.pi) % math.tau - math.pi; A = D["forearm_R"].to_3x3(); H = D["hand_R"].copy(); mesh.turned(BN, D, "forearm_R", A @ Matrix.Rotation(w * .5, 3, ax)); mesh.turned(BN, D, "hand_R", H.to_3x3())


def body(P, turn):
    """The whole man in a pose. turn: of his fist about the staff, from fist()."""
    BN, D = skeleton(P); s = stance(); fist(BN, D, P, turn=turn + s["off"]); wring(BN, D)
    H, k = D["hips"] @ s["D"]["hips"].inverted(), P["belt"]; go = lambda v: Vector(v).lerp(H @ Vector(v), k); to = lambda v: Vector(v).normalized().lerp(H.to_3x3() @ Vector(v).normalized(), k); F.hand(BN, D, "L", go(P["wrist"]), to(P["fingers"]), to(P["palm"]), to(P["elbow"]))          # on his belt it goes along with his hips
    spread(BN, D, "L", P["open"]); spread(BN, D, "R", P["open_R"])
    x = {b: tuple(c * P["aside"] for c in q) for b, q in M.WORK["coin throw"]["cloak"].items()}
    M.WORK["~"] = dict(right=(P["fist"], P["line"], P["bow"]), grip=P["grip"], vault=(P["drawers"], P["door"], P["arms"]), coins=P["coins"], wind=P["wind"], cloak=x); M.rest_of_him(D, "~", whole=True)
    D["staff"] = D["hand_R"] @ Matrix.Translation(s["ax"] * (M.OVER - P["grip"])) @ s["staff"]
    if P["slump"]:                                            # the vault tips over his shoulders, with all that is in it and on it
        C = D["chest"] @ s["D"]["chest"].inverted(); q = V(0, .20, 1.440); X = C @ Matrix.Translation(q) @ (R("X", P["slump"]) @ R("Y", -.55 * P["slump"])).to_4x4() @ Matrix.Translation(-q) @ C.inverted()
        for b in D:
            if b == "vault" or b == "hoard" or b.startswith(("door", "drawer", "gold")) or b in ("arm0", "arm1", "arm2"): D[b] = X @ D[b]
    if P["toss"] or P["flip"]: h = D["palm"] @ Vector(M.bones_()["palm"][1]); D["palm"] = Matrix.Translation(h + UP * P["toss"]) @ R("Y", P["flip"]).to_4x4() @ Matrix.Translation(-h) @ D["palm"]
    return D


def let_go(BN, D, P, t, at, staff):
    """From picture to picture after his fist has opened: the right hand goes where P["wrist_R"] says, the staff falls by itself. t: 0 when it leaves the hand, 1 when it lies.
    at: his hand in that moment, its place, its turn and its elbow. staff: where the staff was then and where it comes to rest, each (its foot, its line)."""
    for b in ("upperarm_R", "forearm_R", "hand_R", "thumb1_R", "thumb2_R", "fing1_R", "fing2_R"): D[b] = D["clavicle_R"].copy()                                        # from the start: body() has reached for a staff that is not there any more
    k = ease(0, 1, P["loose"]); T = at[1].slerp((F.basis(P["fingers_R"], P["palm_R"]) @ F.basis(*F.palm("R")).transposed()).to_quaternion(), k).to_matrix(); mesh.turned(BN, D, "hand_R", T); mesh.reach(BN, D, "upperarm_R", "forearm_R", at[0].lerp(Vector(P["wrist_R"]), k), Vector(at[2]).normalized().lerp(Vector(P["elbow_R"]).normalized(), k)); wring(BN, D); spread(BN, D, "R", P["open_R"])
    (p0, l0), (p1, l1) = staff; s = min(max(t, 0), 1) ** 2; D["staff"] = lies(p0.lerp(p1, min(max(t, 0), 1)), l0.lerp(l1, s) if l0.dot(l1) > -.5 else l1); return D


def lies(foot_, line):
    """The staff with its foot at a place and its line along another one."""
    s = stance(); l0 = Vector(STILL["line"]).normalized(); p0 = Vector(STILL["fist"]) - l0 * M.OVER; return Matrix.Translation(foot_) @ l0.rotation_difference(Vector(line).normalized()).to_matrix().to_4x4() @ Matrix.Translation(-p0) @ s["D"]["staff"]


def poses(rows, loop=False):
    """A pose for every picture. His fist's turn about the staff is found for all of them first and smoothed, so that nothing jumps."""
    F.RIGHT[0] = M.FIST; t = None; turns = []
    for P in rows: BN, D = skeleton(P); t = fist(BN, D, P, stance()["start"] if t is None else t); turns.append(t)
    a = np.array(turns); n = len(a) - 1
    for _ in range(3): b = np.concatenate([[a[-2] if loop else a[0]], a, [a[1] if loop else a[-1]]]); a = b[:-2] * .25 + b[1:-1] * .5 + b[2:] * .25
    if not loop: a[0], a[-1] = turns[0], turns[-1]
    return [body(P, float(t)) for P, t in zip(rows, a)]


# ------------------------------------------------------------------ what hangs on him: his cloak and the strings of coins
ROPES = (("cloak_F",), ("cloak_L1", "cloak_L2"), ("cloak_B1", "cloak_B2"), ("cloak_C1", "cloak_C2"), ("coins1", "coins2"))
LENGTH = {"cloak_F": .30, "cloak_L1": .36, "cloak_L2": .36, "cloak_B1": .31, "cloak_B2": .31, "cloak_C1": .31, "cloak_C2": .31, "coins1": .125, "coins2": .125}
STAYS, BELT = .75, dict(B=.2, C=.6)
HELD = {"cloak_F": .35, "cloak_B1": .5, "cloak_C1": .85}                            # how much of its swing a string may show: the flap before his arm is short, and what hangs behind is pinned under the vault's edge
ASIDE = {b: q for b, q in M.WORK["coin throw"]["cloak"].items() if b not in ("cloak_L1", "cloak_L2")}
DRAG = {"cloak": 3.4, "coins": 1.1, "cloak_L1": 2.3}          # how strongly the air holds them, a second
STIFF = {"cloak": .994, "coins": .990}                        # what a swing keeps from one small step to the next: coins rub on each other
yaw = lambda T: math.atan2(T[1][0], T[0][0])


def nail(D, b, P):
    """Where a string is nailed to him in pose D."""
    h = Vector(M.bones_()[b][1]); D0 = stance()["D"]; p = D[M.bones_()[b][0]] @ h
    if b == "cloak_L1": p = p.lerp(D["chest"] @ D0["chest"].inverted() @ D0["cloak_A"] @ h, STAYS)                                                                    # an arm that reaches out draws the cloth after it, but not all of it: the long side stays with his shoulder
    if b in ("cloak_B1", "cloak_C1"): p = p.lerp(D["hips"] @ D0["hips"].inverted() @ D0["chest"] @ h, BELT[b[6]])                                                          # behind him it runs between the vault's frame and his hips, and those do not turn as far as his chest
    return p + V(*(c * P["aside"] for c in ASIDE.get(b, (0,) * 3)[:3]))


def hanging(D, Q, P):
    """The bones of the cloak and of the coins in pose D, each swung out of its plumb line by Q[bone]. Without Q they hang as in the approved poses."""
    B, D0 = M.bones_(), stance()["D"]; turn = yaw(D["chest"].to_3x3()) - yaw(D0["chest"].to_3x3()); low = yaw(D["hips"].to_3x3()) - yaw(D0["hips"].to_3x3()); R0 = D0["chest"].to_3x3(); I3 = Matrix.Identity(3)
    for b in ("cloak_F", "cloak_L1", "cloak_L2", "cloak_B1", "cloak_B2", "cloak_C1", "cloak_C2"):
        q = [c * P["aside"] for c in ASIDE.get(b, (0,) * 6)[3:]]; Z = Matrix.Rotation(lerp(turn, low, BELT.get(b[6], 0)), 3, "Z"); D[b] = Matrix.Translation(nail(D, b, P)) @ (R("Z", q[0]) @ R("Y", q[1]) @ R("X", q[2]) @ Q.get(b, I3) @ Z @ R0).to_4x4() @ Matrix.Translation(-Vector(B[b][1]))
    for b in ("coins1", "coins2"): D[b] = Matrix.Translation(nail(D, b, P)) @ (Q.get(b, I3) @ Matrix.Rotation(turn * .4, 3, "Z") @ D0["hips"].to_3x3()).to_4x4() @ Matrix.Translation(-Vector(B[b][1]))
    return D


GEAR, HEELS, ARMS = V(0, -.215, 1.068), (("foot_L", "heel_L", .075), ("foot_R", "heel_R", .075)), (("upperarm_L", "forearm_L", .090), ("forearm_L", "hand_L", .078))          # the gear on his belt; and what else of him a cloth meets that falls over him
LIMBS = {"coins1": (("thigh_L", "shin_L", .150), ("hand_L", "fing2_L", .092), ("gear", "gear", .098)), "cloak_B1": (("thigh_L", "shin_L", .125), ("shin_L", "foot_L", .085), ("thigh_R", "shin_R", .125), ("shin_R", "foot_R", .085)), "cloak_C1": (("thigh_R", "shin_R", .125), ("shin_R", "foot_R", .085), ("thigh_L", "shin_L", .125), ("shin_L", "foot_L", .085)), "cloak_L1": (("thigh_L", "shin_L", .150), ("shin_L", "foot_L", .085))}          # what a string cannot swing through: from joint to joint, how thick


def swing(rows, Ds, loop=False, speed=0., rounds=6, steps=12, lying=False, skirt=0., takes=()):
    """Lets the cloak and the coins swing after him: two weights on a string each, pulled by gravity and by the air, kept off his legs. speed: how fast he runs, in
    the metres he is drawn in. A loop is run through several times until it closes. lying: he falls, and the cloth comes to rest on the ground. skirt: how much
    further than usual his pleats stand off his legs. takes: from which picture to which his hand is at the coins and they do not give way to it."""
    n = len(Ds) - 1; B = M.bones_(); dt = 1 / FPS / steps; out = [dict() for _ in Ds]; wind = Vector((0, speed / M.DRAWN, 0)); down = V(0, 0, -1); joint = lambda D, b: D[b] @ Vector(B[b][1]) if b in B else D["foot_" + b[-1]] @ (Vector(B["foot_" + b[-1]][1]) + V(0, .070, -.030)) if b[:4] == "heel" else D["hips"] @ GEAR; H0 = stance()["D"]["hips"].inverted(); hips = [D["hips"] @ H0 for D in Ds]
    def off(p, limbs):                                        # out of a leg, the shortest way
        for a, b, r in limbs: d = b - a; q = a + d * min(max((p - a).dot(d) / max(d.length_squared, 1e-9), 0), 1); e = p - q; l = e.length; p = q + e * (r / l) if 1e-6 < l < r else p
        return p
    for rope in ROPES:
        coins = rope[0] == "coins1"; at = [nail(D, rope[0], P) for D, P in zip(Ds, rows)]; ls = [LENGTH[b] for b in rope]; k = DRAG.get(rope[0], DRAG["coins" if coins else "cloak"]); keeps = STIFF["coins" if coins else "cloak"]; ps = []; q = at[0]
        for l in ls: q = q + down * l; ps.append([q.copy(), Vector((0, 0, 0))])
        thick = lambda r, f: r + (skirt if r > .1 and not coins else 0) if not lying or coins else lerp(r, .285 if r > .1 else .14, ease(8, 30, f))                          # who lies wears the skirt round his legs, and the cloth comes to rest on it
        legs = [[(joint(D, a), joint(D, b), thick(r, f)) for a, b, r in LIMBS.get(rope[0], ()) + ((("hips", "chest", .10), *HEELS, *ARMS) if lying and not coins else ()) if not (a == "hand_L" and any(q0 <= f <= q1 for q0, q1 in takes))] for f, D in enumerate(Ds)]
        rests = [(q.x - .006, q.y - .003) for b in rope for q in [H0 @ stance()["D"]["hips"] @ stance()["D"][b] @ Vector(B[b][2])]]
        for r in range(rounds if loop else 1):
            for f in range(n + (0 if loop else 1)):
                a0, a1 = at[f - 1 if f else (n - 1 if loop else 0)], at[f]
                for s in range(steps):
                    u = (s + 1) / steps; up_ = a0.lerp(a1, u)
                    for i, (p, v) in enumerate(ps):
                        gust = wind * (1 + .22 * math.sin((f + u) / 8 * math.tau - i * 1.9 - .9 * p.x * 6)) if speed else wind; v = v + (down * G9 + (gust - v) * k * (1. if i else .8)) * dt
                        free = p + v * dt; d = free - up_; free = up_ + d * (ls[i] / max(d.length, 1e-6)); new = off(free, legs[f]) if legs[f] else free
                        if lying: new = V(new.x, new.y, max(new.z, .030))                          # what lies on him or on the ground stays there
                        if rope[0] == "cloak_L1": q_ = hips[f].inverted() @ new; new = hips[f] @ V(max(q_.x, .347 + .006 * i), q_.y, q_.z)                          # it lies outside on the skirt, not in it
                        if rope[0] in ("cloak_B1", "cloak_C1") and not lying: q_ = hips[f].inverted() @ new; new = hips[f] @ V(q_.x if rope[0] == "cloak_B1" else max(q_.x, rests[i][0]), max(q_.y, rests[i][1]), q_.z)                      # and behind him it does not swing forward into his legs, nor out through the frame at his right hip
                        hit = (new - free).length > 1e-6; d = new - up_
                        if not lying and d.z > -.25 * ls[i]: d.z = -.25 * ls[i]; hit = True             # cloth of this weight does not fly up over him
                        new = up_ + d * (ls[i] / max(d.length, 1e-6)); v = (new - p) / dt * ((.55 if lying else .80) if hit else keeps); ps[i] = [new, v if v.length < 5 else v * (5 / v.length)]; up_ = new
                if r == (rounds - 1 if loop else 0):
                    up_ = a1
                    for i, b in enumerate(rope): q = down.rotation_difference((ps[i][0] - up_).normalized()); out[f][b] = (q if lying or b not in HELD else Quaternion().slerp(q, HELD[b])).to_matrix(); up_ = ps[i][0]
    if loop: out[n] = {b: q.copy() for b, q in out[0].items()}
    return [hanging(D, Q, P) for D, Q, P in zip(Ds, out, rows)]


# ------------------------------------------------------------------ in the metres he is drawn in
def drawn(D): S, T = Matrix.Scale(M.DRAWN, 4), Matrix.Scale(1 / M.DRAWN, 4); return {b: S @ q @ T for b, q in D.items()}


# ------------------------------------------------------------------ the clips
def wave(f, n, top, size=1., mid=0.): return mid + size * math.cos(math.tau * (f - top) / n)          # a cosine of n pictures, highest at picture `top`


SPEED = 7.0                                                   # metres a second, from Guildmaster.asset
STRIDE, DOWN = 16, 5                                          # pictures of two steps, and for how many of them a foot stands on the ground


def run():
    """Two steps in 16 pictures, 3.73 m. He carries his Treasury: short steps, low over the ground, knees never straight. The foot that touches down goes back with
    the ground, to the hundredth of a millimetre, until it lifts."""
    n = STRIDE; go = SPEED / M.DRAWN / FPS; first = -.300; rows = []
    tips = [(0, -7, 5), (1.2, 0, 2), (2.4, 2, 5), (DOWN, 50, 15), (7.2, 66), (9.6, 44), (12.4, 6), (14.6, -12), (n, -7, 5)]
    out_ = V(0, first + go * DOWN, 0) + TOE - R("X", 50) @ TOE                                                                                                    # the ankle in the moment the toe lifts
    path = [(DOWN, (out_.y, ANKLE + out_.z), (go * .86, .055)), (7, (.548, .366)), (9, (.312, .375)), (11, (-.075, .262)), (13, (-.375, .176)), (14.6, (-.438, .130)), (n, (first, ANKLE), (go, -.026))]
    tip = curve(tips, n, False)[:, 0]; air = curve(path, n, False)
    for f in range(n + 1):
        P = dict(STILL)
        for S, late in (("R", 0), ("L", n / 2)):
            t = (f + late) % n if (f, late) != (n, 0) else 0; t = int(round(t)); a = tip[t]; x, out = (-.088, -9) if S == "R" else (.088, 11); T = R("X", a); e = TOE if a > 0 else HEEL; wide = 0 if t <= DOWN else .030 * math.sin((t - DOWN) / (n - DOWN) * math.pi)
            if t <= DOWN: P[f"foot_{S}"] = (x, first + go * t, 0)
            else: off = e - T @ e; P[f"foot_{S}"] = (x + math.copysign(wide, x), air[t, 0] - off.y, air[t, 1] - ANKLE - off.z)
            P[f"out_{S}"], P[f"tip_{S}"] = 0, a; P[f"knee_{S}"] = (.16 if S == "L" else -.16, -1, 0)
        P.update(hips=(.030 - wave(f, n, 2.5, .012), -.020 + wave(f, 8, .6, .010), -.063 - wave(f, 8, 2.6, .025)), yaw=4 + wave(f, n, -1, 8), roll=3.5 + wave(f, n, 2.5, 3), side=-wave(f, n, 2.5, 3.4) - 6.5, twist=-3 + wave(f, n, -.4, 11.5), lean=6.6 + wave(f, 8, 2.2, 1.0),
                 look=1 - wave(f, n, -.4, 1.2), nod=-9 - wave(f, 8, 2.4, 1.6), shrug=1 + wave(f, 8, 3.2, 1.2), fist=(-.520, -.040 + wave(f, n, .2, .125), 1.005 - wave(f, 8, 2.8, .012) + wave(f, n, 1.5, .018)), line=(-.10 + wave(f, n, .8, .03), -.97, .17 - wave(f, n, 1.8, .075)), bow=(-.85, .45, .05), grip=.70,
                 wrist=(.345, -.150, 1.092), fingers=(-.698, -.660, -.230), palm=(-.404, .247, -.813), elbow=(.943, .473, .101))
        rows.append(P)
    Ds = poses(rows, True); return dict(rows=rows, frames=swing(rows, Ds, True, SPEED, skirt=.10), loop=True, speed=SPEED)


def idle():
    """He leans on his staff and breathes, one breath in four seconds. The staff stands where it stands, his cloak hangs. His eyes go over the field."""
    n = 120; k = [(0, dict(lean=2, shrug=0, shrug_L=0, look=10, nod=0, tilt=0, hips=(0, 0, 0), roll=0, side=0, twist=0)), (30, dict(look=10.5, hips=(-.004, .001, .001), roll=-.35, side=.4)), (46, dict(lean=.9, shrug=1.6, shrug_L=1.6)), (56, dict(lean=.9, shrug=1.6, shrug_L=1.6, look=19, nod=-1.2, tilt=1.0, twist=-1.0)), (74, dict(look=18, nod=-.6)), (90, dict(hips=(.004, -.001, -.001), roll=.3, side=-.35, look=6, nod=1.6, tilt=-.6, twist=.8)), (104, dict(look=6.5, nod=1.4))]
    rows = numbers(k, n, True); Ds = poses(rows, True); return dict(rows=rows, frames=swing(rows, Ds, True), loop=True)


ON_BELT = dict(wrist=M.HIP[0], fingers=M.HIP[1], palm=M.HIP[2], elbow=M.HIP[3], belt=1)
AT_PURSE = dict(wrist=(.215, -.262, 1.020), fingers=(-.42, -.48, -.77), palm=(-.45, .86, -.20), elbow=(.90, .30, .10), belt=1)                                        # at the strings of coins


def trade():
    """The second idle, four and a half seconds: he takes a few coins from his belt, throws them up twice and catches them in his open hand, nods and puts them away."""
    n = 135; at = lambda z: (.190, -.455, z); show = dict(wrist=at(1.275), fingers=(-.30, -.95, .06), palm=(.10, -.03, .99), elbow=(.66, .45, -.60), belt=0)
    def hop(f, up, low, long, turns):                         # up from the palm and back into it: a true throw, so it takes twice the root of 2h/g
        m = [(f - 4, dict(wrist=at(1.275 - low))), (f, dict(wrist=at(1.315), toss=0)), (f + 5, dict(wrist=at(1.285)))]
        for x in range(1, long): t = x / long; m.append((f + x, dict(toss=up * 4 * t * (1 - t) + .02, flip=turns * 360 * t)))
        return m + [(f + long, dict(wrist=at(1.290), toss=0, flip=turns * 360)), (f + long + 3, dict(wrist=at(1.275 - low * .8))), (f + long + 9, dict(wrist=at(1.275)))]
    k = [(0, dict(ON_BELT, open=0, look=10, nod=0, tilt=0, lean=2, shrug_L=0, twist=0, toss=0, flip=0, reach_=0, aside=0)), (6, dict(look=14, nod=4)), (11, dict(AT_PURSE, open=.25, nod=15, look=20, lean=3.4)), (15, dict(open=-.5)), (17, dict(AT_PURSE, open=-.55)), (17, dict(aside=0)), (30, dict(show, open=-.35, nod=10, look=20, tilt=2, lean=2.2, twist=-2, shrug_L=2, aside=.55)), (35, dict(open=.80)),
         *hop(43, .20, .045, 12, 1), (43, dict(nod=10)), (49, dict(nod=3)), (56, dict(nod=11)), *hop(66, .31, .060, 15, 2), (66, dict(nod=10, look=20)), (73, dict(nod=-1, look=19)), (82, dict(nod=12)), (90, dict(open=.80)), (95, dict(open=-.55, look=17)), (97, dict(show, nod=14, tilt=0, aside=.55)), (102, dict(nod=6)), (107, dict(nod=13, look=14)), (113, dict(AT_PURSE, open=-.5, twist=0, aside=0)), (117, dict(AT_PURSE, open=.1, nod=9, lean=2.8)), (n, dict(ON_BELT, open=0, look=10, nod=0, lean=2, shrug_L=0, reach_=0, aside=0))]
    k = [(f, {q: (v if q != "flip" else v + (360 if f > 58 else 0)) for q, v in p.items()}) for f, p in k]; k.append((63, dict(flip=360)))
    rows = numbers(sorted(k, key=lambda q: q[0]), n); Ds = poses(rows); return dict(rows=rows, frames=swing(rows, Ds, takes=((5, 24), (106, 126))), loop=False, coins=(13, 115))


def attack():
    """One blow, 24 pictures: MeleeCombatSystem keeps him on his feet for .8 s. The damage falls when it begins, so the staff is up already, stands there for a tenth of
    a second and lands on the sixth picture. Then it goes back up, because the next one may follow."""
    n = 24; up = dict(fist=(-.50, -.17, 1.545), line=(-.44, .56, .70), bow=(-.80, .30, -.45), grip=.40); hit = dict(fist=(-.315, -.470, 1.085), line=(.13, -.95, .30), bow=(-.80, .25, -.40), grip=.40); guard = dict(fist=(-.50, -.27, 1.36), line=(-.34, .10, .93), bow=(-.75, .45, -.45), grip=.44)
    k = [(0, dict(up, wrist=(.300, -.126, 1.062), twist=19, lean=-1.5, side=-3, shrug=15, hips=(-.012, .030, -.016), yaw=-5, pitch=-2, look=4, nod=2, tip_R=0, foot_L=STILL["foot_L"])), (2, dict(up, twist=22, lean=-3.0, hips=(-.014, .036, -.020))), (4, dict(twist=6, hips=(.004, -.030, -.040), yaw=2, fist=(-.44, -.36, 1.45), line=(-.22, -.30, .93))), (6, dict(hit, twist=-13, lean=9.5, side=3, shrug=2, hips=(.014, -.062, -.062), yaw=7, pitch=4, look=8, nod=-6, tip_R=13)),
         (8, dict(fist=(-.300, -.475, 1.030), line=(.15, -.97, .17), twist=-16, lean=11, hips=(.016, -.068, -.068), tip_R=16)), (11, dict(fist=(-.310, -.465, 1.045), line=(.14, -.97, .20), twist=-14, lean=10)), (18, dict(guard, twist=4, lean=2.5, side=-1, shrug=8, hips=(-.004, .004, -.020), yaw=0, pitch=0, look=9, nod=-1, tip_R=0)), (n, dict(guard, twist=8, lean=1.5, side=-1.5, shrug=9, hips=(-.006, .010, -.018), yaw=-2))]
    rows = numbers(k, n); Ds = poses(rows); return dict(rows=rows, frames=swing(rows, Ds), loop=False)


def throw():
    """A handful of coins, 34 pictures: from his belt across his chest and out to his left with an open hand, as one sows. They leave it at picture 11."""
    n = 34; T = M.WORK["coin throw"]; out_ = dict(wrist=T["left"][0], fingers=T["left"][1], palm=T["left"][2], elbow=T["left"][3], belt=0)
    k = [(0, dict(ON_BELT, open=0, look=10, nod=0, twist=0, reach_=0, lean=2, hips=(0, 0, 0), aside=0, shrug_L=0)), (3, dict(AT_PURSE, open=-.4, look=14, nod=4)), (7, dict(wrist=(.075, -.395, 1.165), fingers=(-.80, -.50, .25), palm=(.10, .35, .92), elbow=(.75, .05, -.62), belt=0, open=-.55, twist=9, look=22, lean=2.5, hips=(-.010, .008, -.010), aside=.15)), (11, dict(wrist=(.500, -.395, 1.425), fingers=(.45, -.86, .22), palm=(.05, .10, .98), elbow=(.45, .55, -.72), open=.3, twist=-6, reach_=9, look=28, nod=4, lean=4, aside=.75)),
         (14, dict(out_, open=.95, twist=-9, reach_=5, lean=3.4, hips=(.010, -.010, -.012), aside=1, look=29, nod=3)), (19, dict(out_, open=.85, twist=-7, reach_=4, look=28)), (27, dict(wrist=(.400, -.215, 1.180), fingers=(-.30, -.90, -.30), palm=(-.45, .20, -.60), elbow=(.90, .40, -.10), belt=.6, open=.3, aside=.35, twist=-2)), (n, dict(ON_BELT, open=0, look=10, nod=0, twist=0, reach_=0, lean=2, hips=(0, 0, 0), aside=0))]
    rows = numbers(k, n); Ds = poses(rows); return dict(rows=rows, frames=swing(rows, Ds, takes=((1, 6),)), loop=False, coins=(3, 11))


def bounty():
    """Somebody dies near him and it pays: his open hand comes up, closes round what flies to it and goes back to his belt. 28 pictures, a gesture over whatever he is doing."""
    n = 28; show = dict(wrist=(.350, -.425, 1.350), fingers=(-.05, -.92, .38), palm=(.05, .38, .92), elbow=(.66, .45, -.60), belt=0)
    k = [(0, dict(ON_BELT, open=0, look=10, nod=0, aside=0)), (4, dict(nod=3, look=15)), (8, dict(show, open=.8, nod=5, look=20, aside=.60)), (11, dict(wrist=(.350, -.420, 1.318), open=.6)), (13, dict(open=-.6, nod=7)), (16, dict(wrist=(.325, -.395, 1.350), fingers=(-.35, -.78, .52), palm=(.0, .55, .83), nod=3, aside=.60)), (n, dict(ON_BELT, open=0, look=10, nod=0, aside=0))]
    rows = numbers(k, n); Ds = poses(rows); return dict(rows=rows, frames=swing(rows, Ds), loop=False, coins=(11, 24))


def restock():
    """He hands out: the staff goes up and comes down beside him with all his weight, and with the blow the drawers of his vault run out one after another and the
    blades rise out of their case. 54 pictures, the staff strikes the ground at picture 11."""
    n = 54; T = M.WORK["restock"]; there = dict(fist=T["right"][0], line=T["right"][1], bow=T["right"][2]); give = dict(wrist=(.500, -.360, 1.255), fingers=(.42, -.90, .08), palm=(.12, -.05, .99), elbow=(.55, .50, -.66), belt=0); mine = dict(fist=STILL["fist"], line=STILL["line"], bow=STILL["bow"])
    k = [(0, dict(mine, shrug=0, lean=2, twist=0, look=10, nod=0, hips=(0, 0, 0), side=0, drawers=0, arms=0, **ON_BELT, open=0, aside=0, reach_=0)), (7, dict(fist=(-.615, -.290, 1.455), line=(-.04, -.08, 1), bow=there["bow"], shrug=13, lean=-.5, side=-1.5, twist=3, hips=(-.006, .008, .003), nod=-4)), (11, dict(there, shrug=1, lean=5.5, side=1, twist=0, hips=(-.012, -.010, -.050), nod=8, drawers=0, arms=0)), (13, dict(drawers=.25, arms=.40)), (16, dict(arms=1.06, hips=(-.006, 0, -.016))), (17, dict(give, open=.8, look=22, reach_=6, aside=.5)), (19, dict(drawers=1.04, arms=.97, lean=1.5, nod=0, twist=-5)), (22, dict(arms=1, drawers=1, shrug=4, hips=(-.006, 0, -.010), side=0)),
         (30, dict(wrist=(.530, -.330, 1.235), look=26)), (36, dict(there, drawers=1, arms=1, open=.75, aside=.5, reach_=6, twist=-5, look=24, nod=0)), (44, dict(drawers=.10, arms=.05, fist=(-.605, -.290, 1.235), hips=(-.002, 0, -.003), look=14, lean=2)), (47, dict(drawers=0, arms=0)), (n, dict(mine, shrug=0, twist=0, look=10, nod=0, hips=(0, 0, 0), **ON_BELT, open=0, aside=0, reach_=0))]
    rows = numbers(sorted(k, key=lambda q: q[0]), n); Ds = poses(rows); return dict(rows=rows, frames=swing(rows, Ds), loop=False)


def seize():
    """The great gesture, 90 pictures. The round door behind him swings open on his gold, he steps forward, his left hand makes the offer and the staff goes over those he
    means, from his left to his right. At picture 32 they are his. The door falls shut, the staff comes down: the deal is closed."""
    n = 90; T = M.WORK["seize"]; still = dict(fist=STILL["fist"], line=STILL["line"], bow=STILL["bow"], grip=M.OVER); offer = dict(wrist=(.430, -.500, 1.270), fingers=(.12, -.98, .12), palm=(.10, .10, .98), elbow=(.60, .50, -.62), belt=0); here, there = STILL["foot_L"], (.205, -.400, 0)
    k = [(0, dict(still, **ON_BELT, open=0, door=0, shrug=0, lean=2, twist=0, pitch=0, look=10, nod=0, hips=(0, 0, 0), aside=0, reach_=0, tilt=0, side=0, foot_L=here, tip_L=0, tip_R=0)), (8, dict(fist=(-.545, -.330, 1.120), line=(.00, .02, 1), grip=1.10, lean=5, nod=7, hips=(-.008, .014, -.042), twist=5, shrug=1)), (14, dict(door=0)), (18, dict(foot_L=here, tip_L=0)), (19, dict(fist=(-.52, -.26, 1.52), line=(-.12, .16, .98), bow=(-.80, .35, -.45), grip=.72, lean=-2, nod=-8, hips=(-.010, .018, -.026), twist=11, shrug=16)),
         (23, dict(foot_L=(.200, -.300, .070), tip_L=-10, aside=.40)), (26, dict(door=.94)), (28, dict(foot_L=there, tip_L=0)), (29, dict(door=1.02)), (32, dict(door=1)), (30, dict(fist=(-.430, -.640, 1.405), line=(.16, -.66, .74), bow=T["right"][2], grip=.60, lean=6.5, twist=-9, nod=-5, hips=(.010, -.130, -.072), shrug=13, look=24, tip_R=10)), (32, dict(offer, open=.7, aside=.4, reach_=6)), (36, dict(fist=(-.435, -.650, 1.415), line=(.14, -.68, .72), look=25)),
         (54, dict(offer, fist=(-.560, -.590, 1.420), line=(-.26, -.66, .72), lean=6, twist=5, nod=-4, hips=(.004, -.124, -.068), look=-10, open=.75)), (58, dict(foot_L=there, tip_L=0, tip_R=10, bow=T["right"][2], grip=.60, shrug=12, door=1, aside=.4, reach_=6, look=-10)), (62, dict(wrist=(.400, -.440, 1.260), open=-.6, look=0)), (63, dict(door=.55)), (67, dict(door=.02)), (68, dict(door=0)), (65, dict(foot_L=(.198, -.275, .055), tip_L=8, tip_R=0)),
         (70, dict(foot_L=here, tip_L=0, fist=(-.545, -.330, 1.350), line=(-.01, -.10, .99), grip=1.12, shrug=8, lean=.5, nod=-2, hips=(-.002, .004, .002), twist=0)), (76, dict(still, lean=5, nod=7, hips=(-.006, .000, -.034), shrug=0, look=8)), (n, dict(still, **ON_BELT, open=0, lean=2, nod=0, look=10, hips=(0, 0, 0), aside=0, reach_=0))]
    rows = numbers(sorted(k, key=lambda q: q[0]), n); Ds = poses(rows); return dict(rows=rows, frames=swing(rows, Ds), loop=False)


def death():
    """He is hit, one knee gives way under his load, and it carries him forward onto the ground: he lies under his own Treasury, its round door to the sky, the staff
    beside him. 72 pictures, his knee strikes the ground at 18, he at 37. What the gold does then is GuildmasterHero's: the cubes break off and roll."""
    n = 72; go = 24; flat = dict(fingers=(-.15, -.98, -.05), palm=(0, -.05, -1), elbow=(.90, .35, .25), belt=0)
    k = [(0, dict(ON_BELT, open=0, aside=0, look=10, nod=0, tilt=0, lean=2, pitch=0, roll=0, side=0, twist=0, yaw=0, hips=(0, 0, 0), fist=STILL["fist"], line=STILL["line"], bow=STILL["bow"], grip=M.OVER, foot_R=STILL["foot_R"], tip_R=0, foot_L=STILL["foot_L"], tip_L=0, knee_R=STILL["knee_R"], knee_L=STILL["knee_L"], shrug=0, shrug_L=0)),
         (4, dict(lean=-5, nod=-13, twist=7, hips=(-.012, .030, -.030), shrug=5, shrug_L=5, look=2)), (6, dict(wrist=(.300, -.300, 1.180), fingers=(-.45, -.70, .55), palm=(-.30, -.60, -.70), elbow=(.90, .35, -.25), belt=0, open=.5)),
         (11, dict(lean=6, nod=8, twist=3, hips=(-.020, -.040, -.170), pitch=8, look=4, foot_R=(-.160, .090, 0), tip_R=24, fist=(-.545, -.410, 1.110), line=(-.07, .05, 1), grip=1.13, aside=.5)), (18, dict(hips=(-.010, -.170, -.448), pitch=22, lean=11, nod=20, foot_R=(-.250, .230, 0), tip_R=66, knee_R=(-.30, -1, -.55), fist=(-.560, -.540, .900), line=(-.16, .01, .98), grip=.98, shrug=9, shrug_L=3, roll=-3)),
         (18, dict(wrist=(.380, -.560, .760), fingers=(-.20, -.90, -.30), palm=(-.15, -.35, -.92), elbow=(.90, .20, .30))), (21, dict(hips=(-.010, -.190, -.440), pitch=23, nod=12)), (go, dict(hips=(-.010, -.215, -.455), pitch=30, lean=11, nod=6, fist=(-.560, -.640, .800), line=(-.19, .08, .97), grip=.90, tip_L=0, foot_L=STILL["foot_L"], open_R=0)),
         (31, dict(hips=(-.010, -.330, -.640), pitch=62, lean=8, nod=-14, look=16, foot_L=(.280, .020, .010), tip_L=38, knee_L=(.45, -1, -.45), wrist=(.420, -.900, .300), fingers=(-.12, -.98, .15), palm=(0, -.25, -.97), elbow=(.85, .40, .35))), (37, dict(hips=(-.010, -.420, -.815), pitch=83, lean=2.5, nod=-6, look=34, tilt=0, roll=-6, foot_R=(-.300, .400, .020), tip_R=84, knee_R=(-.26, -1, -.9), foot_L=(.320, .250, .015), tip_L=74, knee_L=(.35, -1, -.7), **flat, wrist=(.470, -.990, .062), open=.35, shrug=4, shrug_L=8)),
         (34, dict(slump=0)), (39, dict(slump=5.5)), (43, dict(slump=3.8)), (48, dict(slump=4.6)), (n, dict(slump=5)), (40, dict(hips=(-.010, -.424, -.800), pitch=82, nod=-10)), (44, dict(hips=(-.012, -.428, -.818), pitch=83.5, nod=-4, look=48, roll=-8, foot_R=(-.305, .420, .022), foot_L=(.325, .310, .018), tip_L=80)), (54, dict(look=54, nod=-3, tilt=3, hips=(-.012, -.430, -.820), wrist=(.475, -.985, .058), open=.15, shrug_L=6)), (n, dict(look=55, nod=-3, tilt=4, hips=(-.012, -.430, -.821), roll=-8.5, open=.05, aside=.5)),
         (go, dict(loose=0, open_R=0)), (27, dict(open_R=.8)), (33, dict(loose=1)), (24, dict(wrist_R=(-.460, -1.020, .360))), (31, dict(wrist_R=(-.470, -1.080, .330), palm_R=(.70, -.20, -.68))), (37, dict(wrist_R=(-.480, -1.150, .066), fingers_R=(-.18, -.98, -.04), palm_R=(.52, -.05, -.85), elbow_R=(-.92, .38, .02))), (54, dict(wrist_R=(-.485, -1.150, .060), open_R=.35))]
    rows = numbers(sorted(k, key=lambda q: q[0]), n); Ds = poses(rows[:go + 1]); D = Ds[-1]; BN = F.figure().bones(); s = stance(); X = D["staff"] @ s["D"]["staff"].inverted(); l0 = Vector(STILL["line"]).normalized(); line = X.to_3x3() @ l0; foot_ = X @ (Vector(STILL["fist"]) - l0 * M.OVER); at = (D["hand_R"] @ Vector(BN["hand_R"][1]), D["hand_R"].to_3x3().to_quaternion(), rows[go]["bow"])
    for f in range(go + 1, n + 1): D = body(rows[f], s["start"]); BN = F.figure().bones(); Ds.append(let_go(BN, D, rows[f], (f - go) / 13, at, ((foot_, line), (V(-.760, -.120, .028), V(-.24, -.97, .052)))))
    return dict(rows=rows, frames=swing(rows, Ds, lying=True), loop=False)


CLIPS = {"Idle": idle, "Trade": trade, "Run": run, "Attack": attack, "Throw": throw, "Bounty": bounty, "Restock": restock, "Seize": seize, "Death": death}



@functools.lru_cache
def made(name): c = CLIPS[name](); c["frames"] = [drawn(D) for D in c["frames"]]; return c
