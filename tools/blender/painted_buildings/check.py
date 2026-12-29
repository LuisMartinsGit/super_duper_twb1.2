"""What every painted building must keep, measured on the models make.py has worked out: python3 check.py [names]
Its plot, its height, how deep its base goes, and how many of the old stones stand where they stood before: the ruin's in a Fortress, those of the people's Temple and Vault in Alanthor's."""
import json, os, sys, tempfile, numpy as np
WORK = os.path.abspath(os.environ.get("TWB_WORK") or os.path.join(tempfile.gettempdir(), "twb-painted-buildings")); GEO = os.path.join(WORK, "data_heavy", "geo", "A_%s.%s")
# plot (m), greatest height, how deep the base has to go for the steepest slope the game lets it stand on, and the ruin's own stones to be found in it
KEEP = dict(house=(4, 4, 6.5, 1.75), gatherer=(4, 4, 6.5, 1.75), ironpit=(4, 4, 6.5, 1.75), veilpit=(4, 4, 6.5, 1.75), lookout=(4, 4, 6.5, 1.75), barracks=(8, 8, 9, 3.3), temple=(8, 8, 9, 3.3), vault=(8, 8, 9, 3.3), palsection=(3, 1.24, 6, .95), palhub=(4.12, 4.12, 6, 1.8), palgate=(9, 3, 6, 1.6), houseal1=(4, 4, 6.5, 1.75), houseal2=(4, 4, 6.5, 1.75), houseal3=(4, 4, 6.5, 1.75),
            battletower1=(4, 4, 10.60, 1.75), battletower2=(4, 4, 10.60, 1.75), battletower3=(4, 4, 10.60, 1.75), templeal=(8, 8, 10.60, 3.3), vaultal1=(8, 8, 10.60, 3.3), vaultal2=(8, 8, 11.99, 3.3), vaultal3=(8, 8, 14.07, 3.3), arrowhall1=(8, 8, 10.85, 3.3), arrowhall2=(8, 8, 12.4, 3.3), arrowhall3=(8, 8, 13.9, 3.3), wheelhall1=(8, 8, 10.85, 3.3), wheelhall2=(8, 8, 12.4, 3.3), wheelhall3=(8, 8, 13.9, 3.3), stonehall1=(8, 8, 10.85, 3.3), stonehall2=(8, 8, 12.4, 3.3), stonehall3=(8, 8, 13.9, 3.3), bloodhall1=(8, 8, 10.85, 3.3), bloodhall2=(8, 8, 12.4, 3.3), bloodhall3=(8, 8, 13.9, 3.3), **{f"{b}{l}": (4, 4, 6.6, 1.75) for b in ("slavehut", "laborcamp", "bloodmine", "shardmine") for l in (1, 2, 3)}, **{f"greatforge{l}": (10, 10, (10.85, 13.09, 14.27)[l-1], 4.0) for l in (1, 2, 3)}, crownkeep1=(12, 12, 13.09, 4.0), stakeseg1=(3, 1.24, 6, .95), stakehub1=(4.12, 4.12, 6, 1.8), stakegate1=(9, 3.3, 6, 1.6), staketower1=(3.7, 4, 10.6, 1.5), **{f"{b}1": (8, 8, 10.85, 3.3) for b in ("bloodtemple", "bloodpool", "musteryard", "ashpyre", "brokenarch", "chainaltar")}, templeru1=(8, 8, 10.60, 3.3), crossing1=(8, 8, 12.4, 3.3), **{f"waystation{l}": (4, 4, 10.75, 1.75) for l in (1, 2, 3)}, **{f"{b}{l}": (4, 4, 6.6, 1.75) for b in ("tradepost", "pithead", "sanctuary") for l in (1, 2, 3)}, **{f"{b}{l}": (8, 8, (10.85, 12.4, 13.9)[l-1], 3.3) for b in ("routeguard", "arrowyard", "grazing", "wagonworks") for l in (1, 2, 3)},
            **{f"wall{k}{l}": v for l, d in ((1, dict(seg=(3.1, 1.92, 3.8, 1.5), hub=(4.12, 4.12, 10.60, 1.75), tower=(3.7, 4.14, 10.60, 1.5), gate=(9.82, 4.15, 10.60, 1.55))), (2, dict(seg=(3.1, 3.56, 6.3, 1.5), hub=(5.2, 5.2, 11.99, 1.75), tower=(4.2, 5.2, 11.99, 1.5), gate=(10.4, 5.2, 11.99, 1.55), bal=(4.22, 5.2, 11.99, 1.5))),
                                                         (3, dict(seg=(3.02, 6.0, 8.7, 1.5), hub=(6.94, 6.94, 14.07, 1.75), tower=(4.94, 7.0, 14.07, 1.5), gate=(11.46, 7.14, 14.07, 1.55), bal=(4.8, 7.0, 14.07, 1.5), can=(4.8, 7.0, 14.07, 1.5)))) for k, v in d.items()}); FORTRESS = (10, 10, 99, 4.0)          # nothing of Alanthor's is taller than its Fortress of the same level
NODE = dict(gatherer=("Supplies", 90), ironpit=("Iron", 15), veilpit=("Veilstone", 15), **{f"laborcamp{l}": ("Supplies", 90) for l in (1, 2, 3)}, **{f"bloodmine{l}": ("Iron", 15) for l in (1, 2, 3)}, **{f"shardmine{l}": ("Veilstone", 15) for l in (1, 2, 3)}, **{f"{b}{l}": n for b, n in (("tradepost", ("Supplies", 90)), ("pithead", ("Iron", 15)), ("sanctuary", ("Veilstone", 15))) for l in (1, 2, 3)})      # the resource node it stands round, and by how many degrees that may be turned (ResourceNodeVisual.cs)
STONES = dict(age=141, al=75, fe=79, ru=79, templeal=11, bloodtemple=11, templeru=11, vaultal=67, bloodhall=24); BEFORE = dict(templeal="temple", bloodtemple="temple", templeru="temple", vaultal="vault", bloodhall="barracks")                    # how many old stones there are, and what they stood in before, if not in the ruin
ALL = "site1 age01 al1 al2 al3 fe1 fe2 fe3 ru1 ru2 ru3".split() + list(KEEP); file = lambda f, e: GEO % (f if f[-1].isdigit() and not f.startswith(("wall", "battletower")) else f + "1", e)


def load(f): return np.load(file(f, "npz"))["T"].reshape(-1, 3, 3), json.load(open(file(f, "json")))["pieces"]


def old(pieces): return {(p[1], tuple(np.round(p[3], 2))) for p in pieces if p[2].startswith("Old stones")}


def node(f):
    """Its node in every version at every turn, by the checks of the economy: nothing may reach into the building by more than 20 cm."""
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "economy")); import checks
    T, P = load(f); own = np.load(file(f, "npz"))["P"].reshape(-1); parts = [dict(T=T[own == i].astype(float), grp=p[2].split(" | ")[-1], name=p[1]) for i, p in enumerate(P) if (own == i).any()]; kind, step = NODE[f]
    return checks.against(f, kind, range(0, 360, step), [p for p in parts if p["grp"] != "Underground base" and p["T"][..., 2].max() > .03])


if __name__ == "__main__":
    bad = 0
    for f in sys.argv[1:] or [f for f in ALL if os.path.exists(file(f, "npz"))]:
        T, P = load(f); x, y, high, deep = KEEP.get(f, FORTRESS); w = 2*np.abs(T[..., :2]).max((0, 1)); top, low = T[..., 2].max(), -T[..., 2].min(); k = f.rstrip("0123456789"); was = BEFORE.get(k) or ("" if f in KEEP else "site1"); n = len(old(P) & old(load(was)[1])) if was else 0
        say = [s for s, no in (("WIDER THAN ITS PLOT", w[0] > x + .01 or w[1] > y + .01), ("TOO HIGH", top > high), ("BASE NOT DEEP ENOUGH", low < deep - .005), ("OLD STONES MOVED OR MISSING", n < (STONES.get(k, 0) if was else 0))) if no]; bad += bool(say)
        print(f"{f:11s}{w[0]:5.2f} x {w[1]:5.2f} m of {x:g} x {y:g}   top {top:5.2f}   base {low:4.2f} deep" + (f"   old stones {n}" if n else "") + ("   " + ", ".join(say) if say else ""))
        if f in NODE: bad += node(f)
    sys.exit(bool(bad))
