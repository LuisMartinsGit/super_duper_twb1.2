"""What the breaking, the fires and the building work need to know about each production building (B0=garrison1 ...). The counterpart of set/cfg9.py for Alanthor's 8 x 8 m plots."""
import os, sys, math
B = os.environ.get("B0", "garrison1"); NAME, L = B[:-1], int(B[-1]); HX = HY = 4.0; H = 4.0; K = H/5.0; AREA = HX*HY/25.0; SMALL = False; FID = "al" + B + "1"
up = lambda z, *d: z + (0, *d)[L-1] if L > 1 else z
# d1, d2: what gives way first and when it is nearly gone: balls (x, y, z, radius). fires: (x, y, size, smoke) for damaged, critical, rubble.
# Nothing may lose what it stands on: a storey goes with all that is on it, a tower from its top down, an engine with its pipes.
def garrison():
    d1 = ((2.7, .9, 3.6, 1.15), (-2.9, .9, 3.2, .95), (-3.75, -2.6, .7, .8)); d2 = ((2.4, 1.3, 3.8, 1.9), (-2.7, 1.3, 3.5, 1.6), (0, -3.7, 2.4, 1.5)); f2 = (.2, 2.0, 1.10, 0)
    if L > 1: d1 += ((-1.6, 1.3, 5.3, .85),); d2 += ((1.5, 2.2, 5.4, 1.2),)
    if L == 1: d2 += ((0, 2.1, 4.95, 1.35),)
    if L == 2: d2 += ((0, 2.1, 6.3, 1.5), (2.0, 1.84, 6.0, 1.0), (-2.0, 1.84, 6.0, 1.0))
    if L == 3: d2 += ((3.05, 2.2, 4.9, .7),); f2 = (-1.5, 1.25, 1.00, 0)
    return dict(n=150 + 22*L, d1=d1, d2=d2, fires=(((2.5 if L < 2 else 3.0, 1.0, 1.10, 1), (-2.7, 1.1, .85, 1), (1.3, -3.6, .50, 0)), ((2.3, 1.3, 1.45, 1), (-2.5, 1.4, 1.30, 1), f2, (-1.3, -3.6, .62, 0)), ((1.5, 1.8, .95, 1), (-1.8, 2.0, .85, 1), (.2, .8, .60, 0), (-2.9, -2.6, .46, 0))))
def range_():
    z = 3.7 if L < 2 else 5.7; d1 = ((1.1, -2.5, 3.7, 1.10), (1.2, 2.3, z, .85), (-3.3, 3.1, 2.5, .80)); d2 = ((1.3, -2.1, 3.7, 1.75), (-2.9, 3.1, 2.4, 1.3), (-3.7, -1.0, .6, 1.0)); b = (2.6, 1.6, 1.30, 1)
    if L == 1: d2 += ((2.7, 1.9, 4.2, 1.8),)
    if L == 2: d2 += ((2.08, 1.7, 6.7, 1.7), (1.3, 1.2, 5.6, 1.2), (3.4, 1.8, 5.5, .9)); b = (1.9, 1.5, 1.30, 1)
    if L == 3: d2 += ((1.2, .9, 5.6, 1.20), (-1.56, 3.0, 4.62, .7)); b = (1.2, .9, 1.20, 1)
    return dict(n=150 + 20*L, d1=d1, d2=d2, fires=(((1.4, -2.2, 1.10, 1), (1.3, 2.4, .80, 1), (-3.2, 3.0, .55, 0)), ((1.5, -1.9, 1.40, 1), b, (-2.7, 3.0, .85, 1), (.9, .4 if L < 2 else -.7, .9, 0)), ((1.8, -1.6, .95, 1), (2.4, 1.6, .85, 1), (-2.2, 2.6, .55, 0), (1.0, .2, .46, 0))))
def stable():
    d1 = ((-3.0, 1.5, 3.1 if L < 2 else 3.0, 1.05 if L < 2 else .85), (2.6, -2.7, 3.0, 1.00), (3.0, 2.2, 3.6, .85) if L < 2 else (3.1, 1.8, 5.3, .80), (-3.75, -2.4, .6, .7)); d2 = ((2.5, -2.2, 3.0, 1.6), (-.4, -3.7, 1.2, 1.0), (2.92, -1.18, (4.3, 4.8, 5.2)[L-1], 1.05))
    if L == 1: d2 += ((-2.7, 1.9, 3.6, 1.75), (2.7, 2.3, 3.9, 1.5))
    if L == 2: d2 += ((-2.7, 2.2, 4.4, 2.0), (2.8, 2.0, 5.3, 1.15))
    if L == 3: d1 += ((-3.2, 1.6, 6.9, .75),); d2 += ((-2.62, 2.38, 6.3, 1.95), (-2.62, 2.4, 8.1, 1.2), (2.8, 2.0, 5.3, 1.15), (-1.5, 1.3, 3.5, .8))
    return dict(n=150 + 20*L, d1=d1, d2=d2, fires=(((-2.7, 1.8, 1.05, 1) if L < 3 else (-3.0, .9, .95, 1), (1.9, -2.7, .85, 1), (2.9, 2.2, .70, 0)), ((-2.5, 2.0, 1.40, 1), (2.3, -2.0, 1.15, 1), (2.6, 2.3, 1.15, 1), (.3 if L < 2 else 1.3, 1.9, .85, 0)), ((-1.9, 2.1, .95, 1), (1.9, -1.7, .75, 1), (1.7, 2.2, .75, 0), (-.2, 1.0, .46, 0))))
def siegeyard():
    d1 = ((3.0, 1.5, 3.3, 1.05), (-.3, 1.2, 3.1, .90), (-3.75, -.9, .5, .8)); d2 = ((2.6, 1.8, 3.5, 1.70 if L < 2 else 1.45), (-.1, 1.7, 3.6, 1.45), (.1, -3.7, 1.6, .9), (3.01, 3.0, (4.5, 5.2, 5.7)[L-1], 1.35))
    if L == 2: d2 += ((1.2, 2.28, 6.0, 1.7),)
    if L == 3: d2 += ((1.2, 2.28, 6.4, 2.0),)
    return dict(n=145 + 18*L, d1=d1, d2=d2, fires=(((2.8, 1.7, 1.05, 1), (-.1, 1.5, .80, 1), (-1.6, -1.4, .50, 0)), ((2.5, 1.9, 1.40, 1), (.1, 1.8, 1.20, 1), (-1.6, -1.6, .85, 1), (1.4, 2.4, .85, 0)), ((2.1, 1.9, .95, 1), (.5, 1.9, .80, 1), (-1.6, -1.5, .55, 0), (-2.4, 1.6, .42, 0))))
C = dict(garrison=garrison, range=range_, stable=stable, siegeyard=siegeyard)[NAME]()
D1, D2, FIRES, NC = C["d1"], C["d2"], C["fires"], C["n"]
START = (-HX*.72, -HY*.80); SK = K**.5; MOUND = (2.5, 2.1, .50 + .08*(L-1)); LEN, N3 = (96, 112, 104), {1: 60, 2: 72, 3: 76}; SECONDS = 9.0 + .8*L
g0 = lambda g: g.split("#")[0]
FLOOR = ("Underground base", "Yard ground", "Lanes", "Causeway", "Paving")
def stays(g, nm, b):
    """The ground, what lies flat on it, and in the Garrison the stones that already stood in the Barracks."""
    g = g0(g)
    if g in FLOOR or nm == "room floor" and b[5] < .3 or nm in ("trodden ground", "paving slab", "lane", "lane kerb", "door step", "foot stone"): return True
    if g == "Firing step" and b[5] < .30: return True
    if g == "Drill floor" and nm == "drill floor": return True
    if g == "Old stones: doorway": return nm == "door stone"
    return b[5] < .10
HORSES = ("Stalled horses", "Paddock horse"); CAP = dict(stable=(4.05, 4.55, 4.95), siegeyard=(4.55, 5.25, 5.75)).get(NAME, (99.,)*3)[L-1]
def whole(g, nm, c):
    """Things worth seeing fall in one piece."""
    m = g.split("#")[1] if "#" in g else ""; g = g0(g); x, y = round(c.x*1.2), round(c.y*1.2)
    if g in HORSES: return None
    if g.endswith("standard"): return "standard cloth" if nm == "banner" else None
    if g == "Great target frame": return "target frame"
    if g == "Sparring machines": return f"figure {round(c.x*.95)} {round(c.y*.8)}"
    if g in ("War drum", "Garrison sign", "Roof works", "Gun turret", "Turntable", "Range finder", "Great target", "Steel man", "Range sign", "Horseshoe", "Golden horse", "Great wheel", "Flywheel", "Hoist load", "Wind tower", "Roof lantern", "Yard fire", "Upper sign", "Turning post", "Hoist motor"): return g.lower()
    if g in ("Coil engine",): return g.lower()
    if g == "Engine mains": return f"main {'l' if c.x < 0 else 'r'}"
    if g == "Gallery mains": return "gallery main" if nm in ("pipe", "flange") or nm.startswith("valve") else f"stack {round(c.x*3)}"
    if g == "Side engines": return f"side engine {'l' if c.x < 0 else 'r'}" if nm not in ("pipe", "flange") else None
    if g in ("Targets",): return f"target {m}"
    if g == "Bow stands": return f"bow stand {round(c.x/1.35)}"
    if g == "Clock": q = (c.x + 2.62, c.y - 2.38); w = int(abs(q[1]) > abs(q[0])); return f"clock {'xy'[w]}{'+' if q[w] > 0 else '-'}"      # a face with its hands and marks
    if g in ("Forge stack", "Forge chimney") and c.z > CAP: return "chimney cap"
    if g == "Battering ram" and nm.startswith("wheel "): return f"ram wheel {round(c.x*2)} {round(c.y)}"
    if g in ("Aether tanks", "Vents", "Door lanterns", "Saddle rack", "Hurdle"): return f"{g.lower()} {x} {y}"
    if g == "Trebuchet": return "trebuchet arm" if m or nm in ("sling",) else None
    if g == "Trip hammer" and m: return "hammer beam"
    if g == "Engine parts" and nm not in ("assembly floor",) and not nm.startswith("wheel") and nm not in ("wheel tyre", "wheel rim", "wheel spoke", "wheel hub"): return "engine part"
    if nm.startswith("wheel ") and g == "Engine parts": return f"spare wheel {round(c.y*2)}"
    if g == "Shot store": return f"shot {round(c.x*2.6)} {round(c.y*2.6)} {round(c.z*3)}" if nm == "shot" else None
    if g == "Lance rack" and nm in ("lance", "lance guard", "lance head", "pennon"): return f"lance {round(c.x*3.9)}"
    if g in ("Shoeing place",): return f"shoeing {round(c.y)}"
    if m: return f"machine {m}"
    if nm in ("shield", "shield rim", "shield boss"): return f"shield {round(c.x*2)} {round(c.y*2)}"
    if nm in ("arrow bin", "bin hoop"): return f"bin {x} {y}"
    if nm in ("merlon", "merlon slab"): return f"merlon {round(c.x*1.3)} {round(c.y*1.3)}"
    if nm.startswith("lantern") or nm.endswith(("lamp", "lamp foot")): return f"lamp {round(c.x*1.6)} {round(c.y*1.6)} {round(c.z)}"
    return None
YARD = ("Yard walls", "Yard gate", "Yard piers", "Railing", "Sparring machines", "Drill floor", "Turning post", "Weapon rack", "War drum", "Armourer's bench", "Yard fire", "War standard", "Bow stands", "Firing step", "Hurdle", "Trough", "Hay rack", "Saddle rack", "Lance rack", "Engine parts", "Shot store", "Aether tanks", "Tool rack", "Battering ram", "Trebuchet", "Hoist", "Lane rail", "Range standard", "Stable standard", "Shoeing place")
def region(c, g):
    g = g0(g)
    if g.endswith("standard"): return "standard"
    if g in YARD: return "yard" if g != "Hoist" else "hoist"
    if g.startswith("Forge") : return "forge"
    if g.startswith("Target"): return "targets"
    if "roof" in g.lower() or g in ("Royal gable", "Sign gable"): return "roof" + ("" if NAME != "stable" else " l" if c.x < 0 else " r")
    if g in ("Clock tower", "Clock", "Finder tower", "Upper storey", "Upper gallery", "Pattern loft", "Pavilion"): return "upper" + ("" if NAME != "stable" else " l" if c.x < 0 else " r")
    return "body"
NAMED = {"standard": 3, "great target": 2, "target frame": 2}                             # these go in this stretch, wherever the balls are: a flag stands until the collapse
def place_of(c): return "all"
def dist0(c): return ((c[0]-START[0])**2 + (c[1]-START[1])**2)**.5
def firetime(q, x, y, i): return 8 + dist0((x, y))/SK*1.6 + 5*i if q < 3 else 44 + 5*i
def outside(x, y, m=1.0): return max(abs(x)-HX, abs(y)-HY) > m*(.55 + .8*K)
def spot(R):
    u = R.random()
    if u < .56: return R.uniform(-HX*.62, HX*.62), R.uniform(-HY*.62, HY*.62)
    if u < .70: return R.uniform(-HX*.98, HX*.98), R.uniform(-HY*.98, HY*.98)
    g = .02 + abs(R.gauss(0, .30 + .18*K)); p = HX/(HX+HY)
    if R.random() < p: return R.uniform(-HX*1.04, HX*1.04), R.choice((-1, 1))*(HY + g)
    return R.choice((-1, 1))*(HX + g), R.uniform(-HY*1.04, HY*1.04)
_n = max(.10, AREA)**.62; NB = (max(5, round(26*_n*1.4)), max(12, round(66*_n*1.4)), max(26, round(170*_n*1.25))); BIT = max(.62, K**.42); SM = max(.50, K**.55); SPOTS = {B: ("dry", 900, 560)}
