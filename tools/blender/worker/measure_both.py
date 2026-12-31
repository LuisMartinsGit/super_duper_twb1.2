"""measure_both.py - the Spearman's build beside the Worker's: what every part measures."""
import sys
import numpy as np
import wpaths as paths, spearman
import unit as U


def parts(pos, ji, jw, bones, head, names):
    """names: part -> (bone names). Returns part -> places mostly moved by those bones."""
    out = {}
    for part, bs in names.items():
        ids = [bones.index(b) for b in bs if b in bones]; w = sum((jw * (ji == i)).sum(1) for i in ids); out[part] = pos[w > .55]
    return out


def rad(p, a, b, lo=.15, hi=.85):
    ab = b - a; t = (p - a) @ ab / (ab @ ab); k = (t > lo) & (t < hi); d = np.linalg.norm(p[k] - a - t[k, None] * ab, axis=1); return (np.percentile(d, 50), np.percentile(d, 90), np.percentile(d, 99)) if k.sum() > 5 else (0, 0, 0)


def report(name, pos, ji, jw, bones, head, N, side="R"):
    J = lambda b: head[bones.index(N[b])]; say = lambda *a: print("  ", *a)
    print(name, "top", round(float(pos[:, 1].max()), 3), "widest x", round(float(pos[:, 0].min()), 3), round(float(pos[:, 0].max()), 3))
    P = parts(pos, ji, jw, bones, head, {k: v for k, v in N["parts"].items()})
    for limb, (a, b) in dict(upper_arm=("upper", "fore"), forearm=("fore", "hand"), thigh=("thigh", "shin"), shin=("shin", "foot")).items():
        r = rad(P[limb], J(a), J(b)); say(f"{limb:10s} long {np.linalg.norm(J(b) - J(a)):.3f}  radius 50/90/99 %: {r[0]:.3f} {r[1]:.3f} {r[2]:.3f}")
    h = P["head"]; say("head      box x", np.round([h[:, 0].min(), h[:, 0].max()], 3), "y", np.round([h[:, 1].min(), h[:, 1].max()], 3), "z", np.round([h[:, 2].min(), h[:, 2].max()], 3), "joint", np.round(J("head"), 3), "neck", np.round(J("neck"), 3))
    for y in np.arange(1.50, 1.90, .03):
        k = np.abs(h[:, 1] - y) < .015
        if k.sum() > 3: say(f"   head at {y:.2f}: wide {h[k, 0].max() - h[k, 0].min():.3f}  deep {h[k, 2].max() - h[k, 2].min():.3f}  z {h[k, 2].min():.3f}..{h[k, 2].max():.3f}")
    hd = P["hand"]; c = hd.mean(0); _, s, vt = np.linalg.svd(hd - c); e = (hd - c) @ vt.T; say("hand      extents along its own axes", np.round(e.max(0) - e.min(0), 3), "places", len(hd), "box", np.round(hd.max(0) - hd.min(0), 3))
    ft = P["foot"]; say("foot      long", round(float(ft[:, 2].max() - ft[:, 2].min()), 3), "wide", round(float(ft[:, 0].max() - ft[:, 0].min()), 3), "high", round(float(ft[:, 1].max()), 3), "z", np.round([ft[:, 2].min(), ft[:, 2].max()], 3))
    tr = P["trunk"]
    for y in (1.42, 1.36, 1.30, 1.24, 1.18, 1.12, 1.06, 1.00, .94, .88):
        k = np.abs(tr[:, 1] - y) < .02
        if k.sum() > 3: say(f"   trunk at {y:.2f}: wide {tr[k, 0].max() - tr[k, 0].min():.3f}  deep {tr[k, 2].max() - tr[k, 2].min():.3f}")
    nk = P["neck"]
    if len(nk) > 5: say("neck      wide", round(float(nk[:, 0].max() - nk[:, 0].min()), 3), "deep", round(float(nk[:, 2].max() - nk[:, 2].min()), 3))
    say("shoulder joints", np.round(J("upper"), 3), "elbow", np.round(J("fore"), 3), "wrist", np.round(J("hand"), 3), "hip", np.round(J("thigh"), 3), "knee", np.round(J("shin"), 3), "ankle", np.round(J("foot"), 3))
    return P


SP = dict(upper="upper.R", fore="fore.R", hand="hand.R", thigh="thigh.R", shin="shin.R", foot="foot.R", head="head", neck="neck",
          parts=dict(upper_arm=("upper.R",), forearm=("fore.R", "twist.R"), thigh=("thigh.R",), shin=("shin.R",), head=("head",), hand=("hand.R",), foot=("foot.R", "toe.R"), trunk=("hips", "spine", "chest", "skirt.FR", "skirt.FL", "skirt.BR", "skirt.BL"), neck=("neck",)))
WK = dict(upper="k_uarm_R", fore="k_farm_R", hand="k_hand_R", thigh="k_thigh_R", shin="k_shin_R", foot="k_foot_R", head="k_head", neck="k_neck",
          parts=dict(upper_arm=("k_uarm_R",), forearm=("k_farm_R",), thigh=("k_thigh_R",), shin=("k_shin_R",), head=("k_head",), hand=("k_hand_R",), foot=("k_foot_R",), trunk=("k_pelvis", "k_spine", "k_chest", "apron1", "apron2", "apron"), neck=("k_neck",)))

if __name__ == "__main__":
    for b in ("Body_L1", "Body_L3"): m, bones, head = spearman.model(b); report("Spearman " + b, m.pos, m.ji, m.jw, bones, head, SP)
    import build, man
    for look in ("alanthor", "ragged"):
        u, pt = build.kept(look + "_unit"); m = U.Mesh.join(*[pt[n] for n in pt if n != "hammer"]); print(sorted(pt)); report("Worker " + look, m.pos, m.ji, m.jw, u.bones, u.head, WK)
