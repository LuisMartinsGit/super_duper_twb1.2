"""compare.py [name] - the Spearman of the game beside the man the Worker is modelled on, at one scale, in clay."""
import sys
import numpy as np
import wpaths as paths, spearman as SPM
import raster, lowpoly, body, human as H


def spearman(body_name="Body_L1", dx=0.):
    m, bones, head = SPM.model(body_name); return (m.pos.astype(np.float32) + np.float32([dx, 0, 0]), m.idx, m.nrm.astype(np.float32), (.72, .70, .66))


def man(dx=0.):
    import man as M
    from sdf import volume, surface
    b = body.get(); s = b["s1"]; V = s["V"].astype(np.float32) + np.float32([dx, 0, 0]); out = [(V, s["T"], lowpoly.normals(V, s["T"]), (.80, .64, .55))]
    fn, (lo, hi), h, col = M.PART["hammer"]; HV, HT, _ = surface(*volume(fn, lo, hi, .004)); HV = HV + np.float32([dx, 0, 0]); out.append((HV, HT, lowpoly.normals(HV, HT), (.5, .5, .55)))
    for k in "lr": c, r = b["eyes"][k]; out.append(ball(np.asarray(c) + [dx, 0, 0], r))
    return out


def ball(c, r, n=24):
    th = np.linspace(0, np.pi, n // 2 + 1); ph = np.linspace(0, 2 * np.pi, n, endpoint=False); P = np.array([[np.sin(t) * np.cos(q), np.cos(t), np.sin(t) * np.sin(q)] for t in th for q in ph]); T = []
    for i in range(n // 2):
        for j in range(n): a = i * n + j; b = i * n + (j + 1) % n; T += [[a, b, a + n], [b, b + n, a + n]]
    ang = np.arccos(np.clip(P @ np.array([0, 0, 1.]), -1, 1)); col = np.where(ang[:, None] < .22, (.05, .04, .04), np.where(ang[:, None] < .50, (.36, .27, .18), (.93, .92, .90)))
    return (c + r * P).astype(np.float32), np.array(T, np.int32), P.astype(np.float32), col.astype(np.float32)


if __name__ == "__main__":
    name = sys.argv[1] if len(sys.argv) > 1 else "build"; bg = (.42, .44, .46); S = [spearman()]; M = man(); ims = []
    for yaw in (0, 90, 180): ims += [raster.shoot(S, (.12, .95, .03), yaw, 0, 6, 520, 760, bg=bg, ortho=2.0), raster.shoot(M, (0, .95, .03), yaw, 0, 6, 520, 760, bg=bg, ortho=2.0)]
    raster.sheet(ims, 6, paths.OUT + f"{name}_whole.png"); ims = []
    for yaw in (0, 40, 90): ims += [raster.shoot(S, (0, 1.66, .04), yaw, 0, 3, 520, 560, bg=bg, ortho=.52), raster.shoot(M, (0, 1.66, .04), yaw, 0, 3, 520, 560, bg=bg, ortho=.52)]
    raster.sheet(ims, 6, paths.OUT + f"{name}_head.png")
    ims = [raster.shoot(S, (-.53, .98, .09), yaw, 8, 3, 520, 520, bg=bg, ortho=.42) for yaw in (-70, 20)] + [raster.shoot(M, (-.43, .90, .10), yaw, 8, 3, 520, 520, bg=bg, ortho=.42) for yaw in (-70, 20, 200)]
    raster.sheet(ims, 5, paths.OUT + f"{name}_hand.png")
