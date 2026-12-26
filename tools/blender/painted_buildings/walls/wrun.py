"""One piece of the wall through the breaking and building tools. usage: B0=<piece> wrun.py frac|sim [seed]|geo|plain|story|build"""
import sys; sys.path.insert(0, "<work>/walls")
from wenv import *
if __name__ == "__main__":
    a = sys.argv[1]
    if a == "frac": frac6.crack(Q.FID, target=Q.NC)
    elif a == "sim": sim6.fall(Q.FID, int(sys.argv[2]) if len(sys.argv) > 2 else 3)
    elif a == "geo": geo8.parts(Q.FID)
    else:
        import wplan; sys.modules["site8"] = wplan.site8
        import export9 as X, wrows
        OUT = "<work>/out/viewset/"; os.makedirs(OUT, exist_ok=True); X.OUT = OUT; f = Q.FID; X.ALIAS[f] = Q.B + "1"; X.SETS[Q.B] = ("set_" + Q.B, [f]); X.HV = plate.HV
        if a == "plain": X.plain(Q.B); sys.exit()
        import export9b as E; E.OUT = OUT; E.rows_of = wrows.rows_of
        if a == "story": wrows.broken(E, "<work>/data/wreck/"); E.story(f)
        else: E.build(f, wplan.plan)
