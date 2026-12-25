"""One file per fortress state, standing: the page's own exporter, one state at a time."""
import sys; sys.path[:0] = ["<work>/shapes", "<work>/paint"]
import export9 as X
X.OUT = "<work>/files/stand/"
for f in sys.argv[1:]:
    X.SETS[f] = ("stand_" + f, [f]); X._R.clear(); X.plain(f)
