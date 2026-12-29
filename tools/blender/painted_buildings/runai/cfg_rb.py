"""What the breaking, the fires and the building work need to know about Runai's smaller buildings (kit_rb.py). The names mean what they mean in set/cfg9.py.
What floats is what goes first: damaged, one of the lesser heads or its silk comes down; heavily damaged, the light fails and everything that hung in the air drops onto what stands under it."""
import math, os
B = os.environ.get("B0", "tradepost"); L = int(os.environ.get("L0", "1")); SMALL = B in ("tradepost", "pithead", "sanctuary", "waystation"); C = {}
def _c(name, n, d1, d2, f, h=4, up=0.):
    """d1, d2 = what is knocked out (x, y, z, radius), f = the fires (x, y, size)."""
    for l in (1, 2, 3): u = up*(l-1); z = lambda D_: tuple((x, y, z_+u, r) for x, y, z_, r in D_); a, b, c = f; C[f"{name}{l}"] = dict(h=(h, h), n=int(n*(.84 + .16*l)), d1=z(d1), d2=z(d2), fires=(((*a, 1), (b[0], b[1], b[2]*.8, 0)), ((a[0], a[1], a[2]*1.35, 1), (b[0], b[1], b[2]*1.3, 1), (c[0], c[1], c[2], 0)), ((a[0]*.7, a[1]*.7, a[2]*.85, 1), (b[0]*.8, b[1]*.8, b[2]*.8, 0), (c[0], c[1], c[2]*.7, 0))))
_c("tradepost", 84, ((1.0, -.7, 2.3, .70), (-1.2, .8, 2.0, .55)), ((.8, -.5, 2.9, 1.05), (-1.1, .9, 2.0, .85), (.9, 1.1, 2.2, .70)), ((.8, -.7, .62), (-.8, .8, .50), (.3, 1.0, .55)), 2, .1)
_c("pithead", 88, ((1.6, 1.5, 2.9, .75), (-1.6, -1.2, 2.7, .55)), ((1.5, 1.4, 2.6, 1.15), (-1.6, -1.4, 2.6, .90), (1.6, -1.5, 2.8, .70)), ((1.4, 1.4, .60), (-1.5, -1.3, .50), (-1.4, 1.4, .50)), 2, .1)
_c("sanctuary", 92, ((1.6, 1.4, 2.8, .75), (-1.6, -1.3, 2.8, .55)), ((1.5, 1.4, 2.5, 1.15), (-1.6, -1.4, 2.6, .85), (1.5, -1.6, 2.9, .65)), ((1.4, 1.4, .60), (-1.5, -1.3, .50), (-1.4, 1.4, .50)), 2, .1)
_c("waystation", 96, ((1.0, -.6, 1.9, .70), (-.7, .3, 2.9, .55)), ((.9, -.6, 1.9, 1.10), (-.5, .4, 3.0, .85), (-1.0, 1.2, 1.8, .70)), ((.9, -.8, .62), (-.8, .7, .52), (.3, 1.2, .55)), 2, .5)
_c("routeguard", 130, ((2.6, 2.6, 3.0, 1.25), (-3.2, -3.0, 2.2, .85)), ((2.2, 2.6, 3.2, 1.9), (-2.4, 2.6, 2.6, 1.4), (3.3, -2.8, 1.6, 1.2)), ((2.2, 2.4, 1.0), (-2.2, 2.5, .8), (.8, -2.9, .75)))
_c("arrowyard", 130, ((-2.2, -1.6, 3.0, 1.2), (3.6, 1.0, 1.2, .9)), ((-2.2, -1.2, 3.0, 1.9), (-2.6, 3.0, 2.8, 1.4), (2.6, 3.5, 1.4, 1.0)), ((-2.2, -1.2, 1.0), (-2.5, 2.6, .85), (1.9, 2.8, .70)))
_c("grazing", 134, ((2.9, -1.4, 2.6, 1.15), (-2.4, 3.0, 2.8, .9)), ((2.8, -1.1, 2.5, 1.8), (-2.6, 2.8, 2.7, 1.5), (-3.0, -2.0, 2.3, 1.1)), ((2.8, -1.0, .95), (-2.4, 2.7, .85), (-2.9, -1.4, .75)))
_c("wagonworks", 126, ((-2.6, 3.0, 3.0, 1.15), (-1.0, .5, 2.6, .8)), ((-2.4, 2.8, 2.9, 1.9), (-1.4, .5, 2.4, 1.2), (-3.6, 1.0, 2.4, 1.1)), ((-2.4, 2.4, 1.0), (1.8, 2.6, .75), (-1.4, .4, .75)))
_c("crossing", 170, ((2.3, 2.3, 4.0, 1.3), (-2.6, -1.0, 4.4, 1.0)), ((2.2, 2.0, 3.8, 2.1), (-2.4, -1.4, 3.8, 1.5), (1.0, -2.7, 4.4, 1.2)), ((2.0, 2.0, 1.15), (-2.2, -1.4, .95), (.6, -2.6, .85)))
MOUND = {"waystation": (1.1, 1.1, .34), "tradepost": (.6, .6, .20), "pithead": (.7, .7, .10), "sanctuary": (.7, .7, .10), "crossing": (2.4, 2.4, .62), "routeguard": (2.2, 1.5, .44)}.get(B, (1.9, 1.9, .42)); HEAP = "mor"
SECONDS = (6.5 + L if SMALL else 8.0 + 1.5*L if B != "crossing" else 14.0)
_first = {"tradepost": "b", "pithead": "b", "sanctuary": "b", "waystation": "-", "wagonworks": "b", "grazing": "c" if L > 1 else "a", "arrowyard": "b", "routeguard": "b", "crossing": "d"}[B]
NAMED = {1: tuple(f"{p} {_first}" for p in ("float", "ropes", "head stone")) + ("load",), 2: ("float", "ropes", "sail 0", "sail 1", "head stone", "rising ore", "sun crystal")}
DROP = {f"float {k}": v for k, v in dict(b=((-.6, -.5, 0), (.6, -.4, .1)), c=((.6, -.4, 0), (.4, .6, .1)), d=((.6, .5, 0), (-.6, .4, .1)), e=((-.6, .5, 0), (-.4, -.6, .1))).items()}; DROP["float a"] = ((.3, -.7, 0), (.45, .2, .1)); DROP["float s"] = ((.1, -.2, 0), (.05, .28, .05))
def stays(g, nm, b):
    if g in ("Underground base", "Court", "Drill ring", "Range"): return True
    if nm in ("tower foot", "pillar foot", "wall foot", "pier foot", "slip block"): return b[2] < .2
    return g == "Trough" and nm == "trough"
def whole(g, nm, c):
    """Things worth seeing fall in one piece."""
    if g.startswith("Float "): return g.lower().removesuffix(" silk")
    if g.startswith("Tent "): return g.lower().removesuffix(" silk")
    if g.startswith("Sand "): return "ropes " + g[-1].lower()                                # sand and light go out with what they held up
    if g == "Rising sand": return "ropes a" if B != "wagonworks" or c.y > .8 else "ropes s"
    if nm == "burning heart": return "ropes a"
    if nm.startswith("sun-stone"): return f"head stone {_near(c)}"
    if g == "Sun crystal": return "sun crystal"
    if g == "Rising ore": return f"rising ore {round(c.z*3)}"
    if g == "Moorings": return f"ropes m{int(c.x > 0)}{int(c.y > 0)}"
    if g == "Awnings" and nm in ("shade sail", "sail hem", "tassel"): return f"sail {int(c.x > 0) + 2*int(c.y > 0)}" if SMALL else f"sail {int(c.x > .2)}"
    if g == "Bay silk": return "sail 0"
    if g == "Load": return "load"
    if g == "Palms": return f"palm {int(c.x > 0)}"
    if g == "Wheels": return f"wheel {round(c.y*4)}"
    if g == "Drill posts": return f"drill post {round(c.x)}"
    if g == "Targets": return f"target {round(c.x/1.2)}"
    if g == "Fire bowls": return f"bowl {int(c.x > 0)}"
    if nm.startswith("lantern"): return f"lantern {int(c.x > 0)}{int(c.y > 0)}"
    if nm in ("glazed pot", "bush leaf"): return f"pot {round(c.x)} {round(c.y)}"
    if nm in ("jar", "jar band"): return f"jar {round(c.x*2.5)} {round(c.y*2.5)} {round(c.z)}"
    if nm in ("crate", "crate edge"): return f"crate {round(c.x*1.6)} {round(c.y*1.6)}"
def _near(c):
    if abs(c.x) < 1.0 and abs(c.y) < 1.0: return "a"
    return ("b" if c.x < 0 else "c") if c.y < 0 else ("d" if B in ("sanctuary", "crossing") else "c") if c.x > 0 else ("e" if B in ("sanctuary", "crossing") else "d")
def region(c, g):
    if g.startswith("Tower "): return g.lower()
    if g in ("Upper hall", "Upper arcade", "Drum", "Watch", "Bay"): return "top"
    if g in ("Gate", "Gatehouse"): return f"gate {int(c.x > 1.6) - int(c.x < -1.6)}{int(c.y > 1.6)}"
    if g in ("Walls", "Wings"): return f"side {int(c.x > 0)}"
    if g == "Crane": return "crane"
    if g in ("Piers", "Arches", "Gallery"): return f"corner {int(c.x > 0)}{int(c.y > 0)}"
    return "body"
UNITS = ()
