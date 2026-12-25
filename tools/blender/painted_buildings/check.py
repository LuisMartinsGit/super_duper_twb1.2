"""What every painted building must keep, measured on the models make.py has worked out: python3 check.py [names]
Its plot, its height, how deep its base goes, and in a Fortress how many stones of the ruin stand where they stood before."""
import json, os, sys, tempfile, numpy as np
WORK = os.path.abspath(os.environ.get("TWB_WORK") or os.path.join(tempfile.gettempdir(), "twb-painted-buildings")); GEO = os.path.join(WORK, "data_heavy", "geo", "A_%s.%s")
# plot (m), greatest height, how deep the base has to go for the steepest slope the game lets it stand on, and the ruin's own stones to be found in it
KEEP = dict(house=(4, 4, 6.5, 1.75), lookout=(4, 4, 6.5, 1.75), barracks=(8, 8, 9, 3.3), temple=(8, 8, 9, 3.3), vault=(8, 8, 9, 3.3), palsection=(3, 1.24, 6, .95), palhub=(4.12, 4.12, 6, 1.8), palgate=(9, 3, 6, 1.6)); FORTRESS = (10, 10, 99, 4.0)
STONES = dict(age=141, al=75, fe=79, ru=79)
ALL = "site1 age01 al1 al2 al3 fe1 fe2 fe3 ru1 ru2 ru3".split() + list(KEEP); file = lambda f, e: GEO % (f if f[-1].isdigit() else f + "1", e)


def load(f): return np.load(file(f, "npz"))["T"].reshape(-1, 3, 3), json.load(open(file(f, "json")))["pieces"]


def old(pieces): return {(p[1], tuple(np.round(p[3], 2))) for p in pieces if p[2].startswith("Old stones")}


if __name__ == "__main__":
    bad = 0; ruin = old(load("site1")[1])
    for f in sys.argv[1:] or [f for f in ALL if os.path.exists(file(f, "npz"))]:
        T, P = load(f); x, y, high, deep = KEEP.get(f, FORTRESS); w = 2*np.abs(T[..., :2]).max((0, 1)); top, low = T[..., 2].max(), -T[..., 2].min(); n = len(old(P) & ruin) if f not in KEEP else 0
        say = [s for s, no in (("WIDER THAN ITS PLOT", w[0] > x + .01 or w[1] > y + .01), ("TOO HIGH", top > high), ("BASE NOT DEEP ENOUGH", low < deep - .005), ("STONES OF THE RUIN MOVED OR MISSING", n < STONES.get(f[:-1], 0))) if no]; bad += bool(say)
        print(f"{f:11s}{w[0]:5.2f} x {w[1]:5.2f} m of {x:g} x {y:g}   top {top:5.2f}   base {low:4.2f} deep" + (f"   stones of the ruin {n}" if n else "") + ("   " + ", ".join(say) if say else ""))
    sys.exit(bool(bad))
