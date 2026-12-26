"""dump.py ids: a building's own pieces, as the breaking and building tools take them, and what its standing file says of every one of them."""
import os, sys, pickle, importlib, numpy as np; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
from kit import K
import where
OUT = where.at("clip", ""); os.makedirs(OUT, exist_ok=True)
def model(id):
    n, L = id.rstrip("123"), int(id[-1]) if id[-1] in "123" else 1; K.clear(); getattr(importlib.import_module(n), n)(L); pcs = [p for p in K.pieces if p is not None]
    return dict(id=id, pieces=[dict(m=p["m"], nm=p["name"], gp=p["grp"], mv=p["mv"], sm=int(p["sm"]), T=np.asarray(p["T"], float), N=np.asarray(p["N"], float), U=np.asarray(p["U"], float)) for p in pcs], movers=[dict(kind=e["kind"], pivot=[float(x) for x in e["pivot"]], axis=[float(x) for x in e["axis"]], turn=float(e["turn"]), tilt=float(e["tilt"]), bob=float(e["bob"]), beat=float(e["beat"])) for e in K.movers], lamps=[[float(x) for x in l] for l in K.lamps], flames=[[float(x) for x in l] for l in K.flames])
if __name__ == "__main__":
    for id in sys.argv[1].split(","): d = model(id); pickle.dump(d, open(OUT + id + ".pkl", "wb")); print(id, len(d["pieces"]), "pieces", len(d["movers"]), "movers", len(d["lamps"]), "lamps")
