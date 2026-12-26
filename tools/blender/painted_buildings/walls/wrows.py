"""The numbers of every piece, with the place of those that the game may leave out where another wall arrives (wkit.gap). Import after export9."""
import json, os
import export9 as X
_rows = X.rows_of
def rows_of(o, L):
    s = _rows(o, L); g = o.meta.get("gaps") if isinstance(getattr(o, "meta", None), dict) else None
    if g: s.cls = s.cls + X.np.array([4*(q+1) if q >= 0 else 0 for q in g] + [0]*(len(o.pc)-len(g)))      # what comes later in the list (rubble, small bits) stands in nobody's way
    return s
X.rows_of = rows_of
def broken(B, wreck):
    """The insides of a piece that breaks go with it. For the falling story, whose list of pieces begins with the wreck's."""
    _for = B.rows_for
    def rows_for(m, f):
        R = _for(m, f); g = json.load(open(wreck + f + ".json")).get("gaps", [])
        for i in range(len(g)):
            if g[i] >= 0 and m.to[i] < 0: R.cls[i] = (int(R.cls[i]) & 3) + 4*(g[i]+1)
        return R
    B.rows_for = rows_for
