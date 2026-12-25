"""Runai sails: light silk (A) against dark silk (B), same model, same light."""
from values import *
import copy
def plan_b():
    p = copy.deepcopy(PLAN); return p
def swap(s):
    """B: the sails turn dark with light hems; the balloons keep their stripes."""
    for i, (mt, nm, gp, b, sm) in enumerate(s.pc):
        if nm in ("silk canopy", "silk border", "silk hem", "side hem", "hem rope") and gp in ("Silk", "L2 Silk", "L3 Silk"): s.pc[i] = [{"silk2": "silkd", "silk": "silkl", "trim": "silkl"}.get(mt, mt), nm, gp, b, sm]
    return s
PLAN["ru"].update(silkd=(24, 38, .09, .6), silkl=(68, 82, .06, .5))
if __name__ == "__main__":
    ims = []
    for v in "AB":
        for L in (1, 3):
            s = State("ru", L)
            if v == "B": swap(s); s.paint(PLAN)
            cam, tv = look((0, 0, 6.3), -45, TILT(37.5), 37.5, 28.41); q = picture(s, cam, tv, 620, 769, ns=3, px=1.4, gV=.40); print(v, L, zones(s, q)); ims.append(q["img"])
    save(S2 + "ab.png", np.concatenate([np.concatenate(ims[:2], 1), np.concatenate(ims[2:], 1)], 0))
