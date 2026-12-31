"""human.py - the basic human every part of the Worker is modelled from: MakeHuman's base mesh hm08 (CC0), shaped by
its own targets into one man. Metres, Y up, he looks along +Z, his left is +X. mh_extract.py wrote the arrays read here."""
import os, pickle
import numpy as np

import wpaths as paths
HERE = paths.HERE
RAW = pickle.load(open(paths.HUMAN + "raw.pkl", "rb"))
F32 = np.float32
NBODY = RAW["vgroups"]["body"][0][1] + 1                                   # the body's own places come first; helpers and joint cubes follow
BODY_FACES = np.array([RAW["groups"][g] == "body" for g in RAW["FG"]])


def group(name):
    """The places of one of the base mesh's groups."""
    return np.concatenate([np.arange(a, b + 1) for a, b in RAW["vgroups"][name]])


def components(**m):
    """What each of the macro sliders is made of: for instance age .6 is .8 young and .2 old."""
    out = {}
    for name, d in RAW["macro"]["macrotargets"].items():
        v = m.get(name, .5); out[name] = []
        for part in d["parts"]:
            if part["lowest"] < v < part["highest"]:
                hi = (v - part["lowest"]) / (part["highest"] - part["lowest"])
                if part["low"]: out[name].append((part["low"], 1 - hi))
                if part["high"]: out[name].append((part["high"], hi))
    race = m.get("race", dict(caucasian=1.)); s = sum(race.values()); out["race"] = [(k, v / s) for k, v in race.items() if v > 0]
    return out


def stack(**m):
    """The targets a man of these sliders is the sum of, each with its share."""
    c = components(**m); out = {}
    def walk(names, prefix, done, w):
        if not names: return [(prefix + "-".join(done), w)]
        return [x for label, k in c[names[0]] for x in walk(names[1:], prefix, done + [label], w * k)]
    for combo, prefix in (("racegenderage", "macrodetails/"), ("genderagemuscleweight", "macrodetails/universal-"), ("genderagemuscleweightproportions", "macrodetails/proportions/"), ("genderagemuscleweightheight", "macrodetails/height/")):
        names = RAW["macro"]["combinations"][combo]
        if any(not c[n] for n in names): continue
        for name, w in walk(names, prefix, [], 1.):
            if w > 1e-4 and name in RAW["targets"]: out[name] = out.get(name, 0) + w
    return out


def shaped(details=None, **m):
    """The base mesh's places for this man, in metres."""
    V = RAW["V"].astype(np.float64).copy(); st = stack(**m)
    for name, w in list(st.items()) + list((details or {}).items()):
        idx, off = RAW["targets"][name]; V[idx] += off * w
    return (V * .1).astype(np.float64)


def joint(V, e):
    """Where one end of a bone is: the middle of its joint cube, or of the places it names."""
    if e["strategy"] == "CUBE": return V[group(e["cube_name"])].mean(0)
    if e["strategy"] == "MEAN": return V[e["vertex_indices"]].mean(0)
    if e["strategy"] == "VERTEX": return V[e["vertex_index"]]
    raise ValueError(e["strategy"])


def skeleton(V, rig="game_engine"):
    """name -> (head, tail, parent) of the rig, on these places."""
    return {n: (joint(V, b["head"]), joint(V, b["tail"]), b["parent"]) for n, b in RAW["rigs"][rig].items()}


def weights(rig="game_engine", n=None):
    """bone -> (places, shares)."""
    return {b: (np.array([i for i, _ in w], np.int64), np.array([x for _, x in w], np.float64)) for b, w in RAW["weights"][rig].items() if w}


def faces(mask=None):
    """The body's faces (quads) - or those of them a mask of faces picks."""
    m = BODY_FACES if mask is None else (BODY_FACES & mask); return RAW["F"][m]


def tris(Q):
    q = np.asarray(Q); t = np.concatenate([q[:, [0, 1, 2]], q[:, [0, 2, 3]]]); return t[t[:, 1] != t[:, 2]]


if __name__ == "__main__":
    import sys; sys.path.insert(0, HERE)
    import raster
    V = shaped(gender=1., age=.6, muscle=.65, weight=.5); B = V[:NBODY]; print("stands", B[:, 1].min(), "to", B[:, 1].max(), "=", np.ptp(B[:, 1]), "m; arms to", np.abs(B[:, 0]).max())
    sk = skeleton(V)
    for n in ("pelvis", "spine_01", "spine_02", "spine_03", "neck_01", "head", "clavicle_l", "upperarm_l", "lowerarm_l", "hand_l", "thigh_l", "calf_l", "foot_l", "ball_l", "index_01_l", "thumb_01_l"):
        h, t, p = sk[n]; print(f"{n:12s} {np.round(h - [0, B[:, 1].min(), 0], 3)} -> {np.round(t - [0, B[:, 1].min(), 0], 3)}  ({p})  {RAW['rigs']['game_engine'][n]['head'].get('cube_name')} {RAW['rigs']['game_engine'][n]['tail'].get('cube_name')}")
    w = weights(); cov = np.zeros(len(V)); 
    for b, (i, x) in w.items(): cov[i] += x
    print("weights cover", (cov[:NBODY] > .5).mean(), "of the body; sums", cov[:NBODY].min(), cov[:NBODY].max(), "; helpers covered", (cov[NBODY:] > .5).mean())
    print(sorted(stack(gender=1., age=.6, muscle=.65, weight=.5).items()))
