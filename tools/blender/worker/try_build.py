"""try_build.py - what the base man's sliders and targets do to his measures (bare body, as he stands)."""
import numpy as np, human as H, pose


def measures(V):
    sk = H.skeleton(V); W = H.weights(); out = {}
    def rad(bone, lo=.3, hi=.7):
        i, w = W[bone]; p = V[i[w > .6]]; a, b = sk[bone][:2]; ab = b - a; t = (p - a) @ ab / (ab @ ab); k = (t > lo) & (t < hi); return float(np.median(np.linalg.norm(p[k] - a - t[k, None] * ab, axis=1)))
    out["upper"] = rad("upperarm_r"); out["fore_hi"] = rad("lowerarm_r", .1, .4); out["fore_lo"] = rad("lowerarm_r", .6, .9); out["thigh"] = rad("thigh_r"); out["calf"] = rad("calf_r", .2, .5); out["neck"] = rad("neck_01", .2, .8)
    B = V[:H.NBODY]; tr = np.abs(B[:, 0]) < .16
    for name, y in (("chest", 1.30), ("waist", 1.12), ("hip", .96)):
        k = tr & (np.abs(B[:, 1] - y) < .012); out[name + "_z"] = (float(B[k, 2].min()), float(B[k, 2].max())); k2 = (np.abs(B[:, 1] - y) < .012) & (np.abs(B[:, 0]) < .23) if name != "chest" else k; out[name + "_x"] = float(np.abs(B[k2, 0]).max())
    hd = sk["head"][0]; i, w = W["head"]; p = V[i[w > .9]]; p = p[p[:, 1] > hd[1] - .08]; p = p[np.isin(i[w > .9], np.arange(H.NBODY))[:len(p)]] if False else p
    out["head_w"] = float(np.ptp(p[:, 0])); out["head_top"] = float(B[:, 1].max()); out["sh_x"] = float(sk["upperarm_r"][0][0]); out["stand"] = float(B[:, 1].max() - B[:, 1].min())
    i, w = W["hand_r"]; out["hand_len"] = float(np.linalg.norm(sk["middle_03_r"][1] - sk["hand_r"][0])); out["foot_len"] = float(np.ptp(V[np.concatenate([W["foot_r"][0], W["ball_r"][0]])][:, 2]))
    return out


def show(label, m):
    print(f"{label:38s} upper {m['upper']:.3f} fore {m['fore_hi']:.3f}/{m['fore_lo']:.3f} thigh {m['thigh']:.3f} calf {m['calf']:.3f} neck {m['neck']:.3f} | chest z {m['chest_z'][0]:+.3f}..{m['chest_z'][1]:+.3f} x {m['chest_x']:.3f} | waist z {m['waist_z'][0]:+.3f}..{m['waist_z'][1]:+.3f} x {m['waist_x']:.3f} | hip z {m['hip_z'][0]:+.3f}..{m['hip_z'][1]:+.3f} x {m['hip_x']:.3f} | head {m['head_w']:.3f} top {m['head_top']:.3f} sh {m['sh_x']:.3f} hand {m['hand_len']:.3f} foot {m['foot_len']:.3f}")


def man(details=None, **macro):
    V = H.shaped(details or {}, **macro); V[:, 1] += pose.LIFT - V[:H.NBODY, 1].min(); V[:, 2] += pose.AHEAD; return V


if __name__ == "__main__":
    base = dict(gender=1., age=.575, muscle=.65, weight=.5); show("now", measures(man(**base)))
    for mu, we in ((.8, .5), (1., .5), (.65, .65), (.8, .65), (1., .7), (.9, .8), (1., 1.)):
        show(f"muscle {mu} weight {we}", measures(man(**dict(base, muscle=mu, weight=we))))
    for t in ("torso/torso-scale-depth-incr", "torso/measure-frontchest-dist-incr", "torso/measure-bust-circ-incr", "torso/torso-muscle-dorsi-incr", "torso/torso-muscle-pectoral-incr", "torso/torso-scale-horiz-incr", "torso/measure-shoulder-dist-incr", "torso/torso-vshape-incr", "torso/measure-waist-circ-incr", "torso/torso-trans-backward",
              "arms/r-upperarm-muscle-incr", "arms/r-upperarm-fat-incr", "arms/r-upperarm-shoulder-muscle-incr", "arms/measure-upperarm-circ-incr", "arms/r-lowerarm-muscle-incr", "arms/r-lowerarm-fat-incr", "hands/measure-wrist-circ-incr", "hands/r-hand-scale-incr", "hands/r-hand-fingers-diameter-incr", "neck/measure-neck-circ-incr", "neck/neck-scale-horiz-incr", "neck/neck-scale-depth-incr",
              "head/head-scale-horiz-incr", "head/head-square", "feet/r-foot-scale-incr", "feet/r-foot-scale-horiz-incr", "legs/r-lowerleg-muscle-incr", "legs/measure-calf-circ-incr"):
        show(t.split("/")[1], measures(man({t: 1.}, **base)))
