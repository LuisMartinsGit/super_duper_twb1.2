"""look_head.py - faces to choose from: the Spearman's, and the base man's with different targets, at one scale."""
import sys, numpy as np, wpaths as paths, pose, human as H, raster, lowpoly, compare

FACES = {
    "plain": {},
    "sturdy": {"head/head-square": .5, "head/head-scale-horiz-incr": .25, "chin/chin-width-incr": .6, "chin/chin-bones-incr": .4, "nose/nose-scale-horiz-incr": .45, "nose/nose-volume-incr": .5, "eyebrows/eyebrows-trans-down": .4, "neck/neck-scale-horiz-incr": .4},
    "broad": {"head/head-square": .8, "head/head-scale-horiz-incr": .5, "chin/chin-width-incr": 1., "chin/chin-bones-incr": .7, "chin/chin-prominent-incr": .3, "nose/nose-scale-horiz-incr": .8, "nose/nose-volume-incr": .9, "nose/nose-scale-vert-incr": .2, "nose/nose-scale-depth-incr": .3, "eyebrows/eyebrows-trans-down": .6, "neck/neck-scale-horiz-incr": .6, "forehead/forehead-temple-incr": .3},
}
if __name__ == "__main__":
    bg = (.42, .44, .46); T = H.tris(H.faces()); S = [compare.spearman()]; rows = []; base = dict(pose.DETAILS)
    views = lambda M: [raster.shoot(M, (0, 1.66, .04), yaw, 0, 3, 440, 500, bg=bg, ortho=.50) for yaw in (0, 40, 90)]
    rows += views(S)
    for name in sys.argv[1:] or FACES:
        pose.DETAILS = dict(base, **FACES[name]); V = pose.standing().astype(np.float32); M = [(V, T, lowpoly.normals(V, T), (.80, .64, .55))]
        for g in ("helper-l-eye", "helper-r-eye"): e = V[H.group(g)]; c = e.mean(0); M.append(compare.ball(c, float(np.linalg.norm(e - c, axis=1).mean())))
        rows += views(M); print(name, "head wide", round(float(np.ptp(V[H.weights()["head"][0]][:, 0])), 3))
    raster.sheet(rows, 3, paths.OUT + "faces.png")
