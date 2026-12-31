"""spec.py: the skeleton with hinge axes and mounts, the numbers the walking code needs, and its poses brought back to Blender."""
import json, math
from mathutils import Quaternion
from model import *
C3 = Matrix(((1, 0, 0), (0, 0, 1), (0, -1, 0)))                      # Blender to Y-up, facing +Z


def full_bones():
    """name -> (parent, head, tail, hinge axis X), Blender space."""
    b = bones(); out = {}; X = Vector((1, 0, 0)); S, E, WR, aim = arm_joints(); n = (E - S).cross(WR - E).normalized(); up = Vector((0, 0, 1)); lat = up.cross(aim).normalized()
    for k, (p, h, t) in b.items():
        if k == "root": t = Vector((0, 0, .3))                           # points up, so the bone carries no rotation in Unity
        if k.startswith("leg"): a = LEGA[int(k[3])]; x = rot("Z", a).to_3x3() @ Vector((0, 1, 0))
        elif k.startswith("wheel"): x = Vector((0, 0, 1))
        elif k.startswith(("upperarm", "forearm")): x = Vector((n.x, n.y, n.z)) if k.endswith("_L") else Vector((-n.x, n.y, n.z)) * -1
        elif k.startswith(("hand", "fing", "thumb")): x = Vector((lat.x, lat.y, lat.z)) if k.endswith("_L") else Vector((-lat.x, lat.y, lat.z)) * -1
        else: x = X
        out[k] = (p, h, t, x)
    H, K, A, F = solve(*REST)
    for i, a in enumerate(LEGA): R = rot("Z", a); f = R @ F; o = R.to_3x3() @ Vector((1, 0, 0)); out[f"foot{i}"] = (f"leg{i}_tarsus", f, f + o * .1, R.to_3x3() @ Vector((0, 1, 0)))
    G = U @ tr(0, -.34, 1.18) @ rot("X", -4); c = G @ Vector((0, 0, .42)); out["socket_core"] = ("crystal", c, c + Vector((0, 0, .1)), X)
    for sg, s in (("L", 1), ("R", -1)): p = WR + aim * .20; p = Vector((p.x * s, p.y, p.z)); out[f"socket_palm_{sg}"] = (f"hand_{sg}", p, p + Vector((aim.x * s, aim.y, aim.z)) * .1, X)
    s = U @ Vector((0, -1.62, 1.42)); out["socket_screen"] = ("torso", s, s + Vector((0, 0, .1)), X); return out


def spec():
    B = full_bones(); r = lambda v: [round(float(x), 6) for x in C3 @ Vector(v)]; H, K, A, F = solve(*REST); S, E, WR, aim = arm_joints(); poses = {}
    for nm in ("reach", "tap"):
        A_ = ARMS[nm]; Et, Wt = U @ Vector(A_["E"]), U @ Vector(A_["W"]); E1 = S + (Et - S).normalized() * L_UP; W1 = E1 + (Wt - E1).normalized() * L_FO; poses[nm] = dict(E=r(E1), W=r(W1), aim=r(Vector(A_["aim"]).normalized()))
    up = Vector((0, 0, 1)); lat = up.cross(aim).normalized(); ax = (BM.to_3x3() @ Vector((0, 0, 1))).normalized()
    return dict(bones=[dict(n=k, p=p, h=r(h), t=r(t), x=r(x)) for k, (p, h, t, x) in B.items()], leg=dict(ang=LEGA, hip=[HIP[0], HIP[1]], knee=[K.x, K.z], ankle=[A.x, A.z], foot=[F.x, F.z], lean=REST[2]), up=UP, book_axis=r(ax),
                arm=dict(S=r(S), E=r(E), W=r(WR), aim=r(aim), lat=r(lat), up=L_UP, fore=L_FO, **poses), cogs=dict(cogb=13 / 8, cogc=13 / 6), runes=None)


C4 = C3.to_4x4(); CI = C4.inverted(); HEAD = {}


def matrices(out):
    """One picture of rig.js (a turn and a place for every bone) as {bone: matrix from the rest pose}, in Blender's space."""
    if not HEAD: HEAD.update({k: C3 @ Vector(q[1]) for k, q in full_bones().items()})
    return {n: CI @ (tr(*o["p"]) @ Quaternion((o["q"][3], *o["q"][:3])).to_matrix().to_4x4() @ tr(*-HEAD[n])) @ C4 for n, o in out.items()}
