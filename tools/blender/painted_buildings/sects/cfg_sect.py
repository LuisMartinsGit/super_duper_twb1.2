"""What the breaking, the fires and the building work need to know about each hall and ward (the part that ../economy/clip/cfg_eco.py plays for the economy). One per process: B0=stonehold."""
import math, os
B = KIND = os.environ["B0"]; L = 1; FID = "ag" + B + "1"
# h: half its plot. d1, d2: what gives way first and when it is nearly gone (balls: place and reach). fires: (x, y, size, smoke) damaged, critical, rubble. n: into how many parts it falls. mound: the heap in the middle. s: seconds it takes to go up
_ward = lambda **k: dict(dict(h=(1, 1), n=44, s=2.6, mound=(.62, .62, .10), fires=(((.42, -.30, .30, 0),), ((.45, -.30, .38, 1), (-.40, .35, .26, 0)), ((.30, -.25, .30, 1),))), **k)
# A sect's ward breaks at one blow (hp 1 on its asset): it is never seen hurt, so nothing of it comes down before the last stretch, and the two before that are over at once.
_blow = lambda **k: _ward(d1=(), d2=(), fires=((), (), ((.30, -.25, .30, 1),)), blow=True, **k)
C = dict(
    stonehold=dict(h=(4, 4), n=170, s=10., mound=(2.7, 2.7, .74), d1=((-2.6, -2.6, 2.6, 1.05), (1.0, -1.5, 8.6, 1.25), (-1.9, 1.2, 4.7, .7)), d2=((-2.4, -2.4, 2.9, 1.9), (.9, -1.4, 7.6, 2.1), (2.2, -2.2, 4.8, 1.0), (2.6, 2.4, 2.9, 1.3), (-1.3, .6, 6.9, 1.2)),
        fires=(((-2.4, -2.2, 1.05, 1), (2.3, 1.9, .80, 0)), ((-2.1, -2.0, 1.35, 1), (2.1, -2.2, 1.10, 1), (1.6, 2.2, .90, 0)), ((-1.7, -1.4, .90, 1), (1.7, 1.2, .74, 1), (1.9, -1.9, .56, 0)))),
    reliquary=dict(h=(4, 4), n=165, s=10., mound=(2.6, 2.6, .70), d1=((-2.5, -2.4, 2.9, 1.05), (.55, -.55, 7.9, .75), (2.4, 2.4, 2.8, .8)), d2=((-2.2, -2.2, 2.7, 1.8), (0, 0, 8.6, 1.5), (2.4, -2.3, 2.9, 1.3), (-1.2, 1.2, 5.2, 1.2), (2.4, 2.4, 2.8, 1.1)),
        fires=(((-2.3, -2.1, 1.00, 1), (2.2, 2.0, .80, 0)), ((-2.0, -1.9, 1.30, 1), (2.1, -2.0, 1.10, 1), (1.7, 2.1, .84, 0)), ((-1.6, -1.4, .88, 1), (1.6, 1.3, .74, 1), (1.9, -1.8, .54, 0)))),
    mendinghall=dict(h=(4, 4), n=165, s=10., mound=(2.5, 2.5, .55), d1=((-2.4, -2.0, 3.2, 1.15), (-.5, .9, 8.4, 1.1), (2.5, 1.8, 3.2, .8)), d2=((-2.2, -2.1, 3.1, 1.9), (-.7, .8, 7.4, 2.0), (2.4, -1.8, 3.2, 1.5), (1.4, 1.4, 5.2, 1.3), (-1.6, 2.4, 3.2, 1.0)),
        fires=(((-2.2, -1.8, 1.00, 1), (2.3, 1.7, .78, 0)), ((-2.0, -1.8, 1.30, 1), (2.2, -1.7, 1.05, 1), (-1.4, 2.3, .84, 0)), ((-1.6, -1.3, .86, 1), (1.6, 1.2, .72, 1), (1.8, -1.8, .54, 0)))),
    treasury=dict(h=(4, 4), n=165, s=10., mound=(2.6, 2.6, .72), d1=((-2.5, -2.4, 2.8, 1.05), (-1.6, -.5, 6.2, .9), (2.4, 2.3, 2.8, .8)), d2=((-2.2, -2.2, 2.6, 1.8), (-.4, -.4, 8.3, 1.5), (2.4, -2.3, 2.8, 1.3), (1.6, .8, 5.8, 1.1), (2.4, 2.4, 2.7, 1.1)),
        fires=(((-2.3, -2.1, 1.00, 1), (2.2, 2.0, .80, 0)), ((-2.0, -1.9, 1.30, 1), (2.1, -2.0, 1.10, 1), (1.7, 2.1, .84, 0)), ((-1.6, -1.4, .88, 1), (1.6, 1.3, .74, 1), (1.9, -1.8, .54, 0)))),
    wardcleanse=_ward(d1=((-.40, -.40, 1.38, .25),), d2=((.40, -.40, 1.38, .25), (-.40, .40, 1.38, .25))),
    wardheal=_blow(), wardlookout=_blow(), wardbounty=_blow(), wardrepair=_blow(),
    warddrum=_blow(), wardember=_blow(), wardrust=_blow(), wardgrudge=_blow())
c = C[KIND]; HX, HY = c["h"]; H = max(HX, HY); K = H/5.0; AREA = HX*HY/25.0; SMALL = H < 3; D1, D2, FIRES, NC = c["d1"], c["d2"], c["fires"], c["n"]
BLOW = c.get("blow", False); START = (-HX*.72, -HY*.80); SK = 3. if BLOW else K**.5; MOUND = c["mound"]; SECONDS = c["s"]                 # SK: how slowly the breaking spreads from where the blow fell
LEN, N3 = ((16, 16, 104), {1: 2, 2: 2, 3: 76}) if BLOW else ((96, 112, 104), {1: 60, 2: 72, 3: 76})
LIKE, NAMED, DROP, HEAP = "al", {}, {}, "moo"
raw = lambda nm: nm.rsplit("#", 1)[0]; num = lambda nm: int(nm.rsplit("#", 1)[1]) if "#" in nm else -1; grp = lambda g: g.split("@")[0]
CRYSTAL = tuple(s + k for s in ("ant", "ren", "fort", "pros", "pure", "drm", "emb", "rst", "grd") for k in "dmhlge")
CLOTH = ("pflag", "pcloth")
SECT = dict(stonehold="fort", reliquary="ant", mendinghall="ren", treasury="pros", wardcleanse="pure", wardheal="ren", wardlookout="ant", wardbounty="pros", wardrepair="fort", warddrum="drm", wardember="emb", wardrust="rst", wardgrudge="grd")[KIND]
BITS = [(SECT + k, (.20, .62), (.11, .28), (.09, .22), w) for k, w in (("m", .20), ("h", .14), ("d", .10))]              # splinters of its crystal lie among the stones
def stays(g, nm, b):
    """What nothing brings down: the ground, low masonry, a ward's slab."""
    g, nm = grp(g), raw(nm); zt = b[5]
    if g in ("Underground base", "Court", "Ward slab", "Podium", "Ring of light"): return True
    if nm in ("plinth foot", "post foot", "door step", "gate step", "hall step", "stele foot"): return True
    if nm in ("wall block", "corner block", "hall wall", "door jamb"): return zt < .80
    if nm == "blade shoe": return True
    return False
def side(c): return ("n" if c.x < 0 else "p") + ("n" if c.y < 0 else "p")
def quarter(c): return "fblr"[(0 if c.y < 0 else 1) if abs(c.y) >= abs(c.x) else (2 if c.x < 0 else 3)]
around = lambda c, n: int(((math.degrees(math.atan2(c.y, c.x)) + 360) % 360)/(360/n))
def whole(g, nm, c):
    """Things worth seeing fall in one piece."""
    i = num(nm); mv = g.split("@")[1] if "@" in g else None; g, nm = grp(g), raw(nm)
    if nm == "banner": return f"cloth {i}"
    if g == "Flags": return "pole " + side(c)
    if g == "Lanterns": return f"lamp {round(c.x)} {round(c.y)}"
    if g == "Steles": return "stele " + side(c)
    if g == "Beds": return f"bed {around(c, 10)}"
    if g == "Shields": return f"shield {quarter(c)} {round(c.x)} {round(c.y)}"
    if g == "Young cubes": return "young cubes " + side(c)
    if g in ("Drifting shards", "Free cube", "Lens", "Spindle", "Newest page"): return g.lower() + " " + (mv or "")
    if g == "Points": return "point " + side(c)
    if g == "Door" and nm in ("seal ring", "seal"): return "seal"
    if g == "Gate" and nm in ("seal ring", "seal"): return "seal"
    if g == "Strongroom door" and (mv or nm in ("strong door", "door bolt", "door gear")): return "strongroom door"
    if g.startswith("Page ") and g[5:] in "56789": return "page " + g[5:]
    if g in ("Plates", "Cubes") and mv: return f"part {mv}"
    if g == "Plates": return f"part {round((c.z-.89)/.215)}"                              # the light under a plate goes with it
    if g == "Cubes" and SMALL: return "great cube"
    if g == "Slabs": return f"slab {mv}"
    if g == "Blades": return f"blade {mv}"
    if g == "Mended crystal" and SMALL: return "mended crystal"
    if g == "Clamp" and SMALL: return "clamp " + quarter(c)
    if g == "Pistons": return "piston " + side(c)
    if g == "Bowl": return "bowl"
    if g in ("Yoke", "Claws", "Pylons"): return g.lower() + " " + side(c)
    if g in ("Drum of war", "Hanging crystal"): return g.lower()
    if g == "Chains": return "chain " + side(c)
    if g == "Arch": return f"arch {mv}"
    if g == "Plinth" and nm != "plinth head": return "plinth body"
    return None
def floats(name):
    """What hangs in the air by itself falls when its own time comes, not because nothing holds it."""
    return name.startswith(("hanging crystal", "chain", "spindle", "free cube", "newest page", "drifting shards", "mended crystal"))
def region(c, g):
    """Which part of the building a piece belongs to, so that no chunk ties a wall to what stands behind it."""
    g = grp(g)
    if g in ("Vault roof", "Roof"): return "roof " + quarter(c)
    if g in ("Hall roof", "Hall beam"): return f"ring {around(c, 5)}"
    if g in ("Hall columns", "Hall walls"): return f"hall {around(c, 10)}"
    if g in ("Vault columns",): return "columns " + side(c)
    if g.startswith(("Page ", "Blade ", "Slab ")) or g in ("Cubes", "Cube seat", "Drum", "Turntable", "Mended crystal", "Charge", "Seat", "Plinth"): return g.lower()
    if g == "Clamp": return "clamp " + quarter(c)
    if g == "Corner stones": return "corner " + side(c)
    return "wall " + quarter(c)
def place_of(c): return "all"
def dist0(c): return ((c[0]-START[0])**2 + (c[1]-START[1])**2)**.5
def firetime(q, x, y, i): return 8 + dist0((x, y))/SK*1.6 + 5*i if q < 3 else 44 + 5*i
def outside(x, y, m=1.0): return max(abs(x)-HX, abs(y)-HY) > m*(.55 + .8*K)
def spot(R):
    """Where a loose piece may come to lie when all has fallen: mostly inside, some along the foot."""
    u = R.random()
    if u < .56: return R.uniform(-HX*.62, HX*.62), R.uniform(-HY*.62, HY*.62)
    if u < .70: return R.uniform(-HX*.98, HX*.98), R.uniform(-HY*.98, HY*.98)
    g = .02 + abs(R.gauss(0, .30 + .18*K)); p = HX/(HX+HY)
    if R.random() < p: return R.uniform(-HX*1.04, HX*1.04), R.choice((-1, 1))*(HY + g)
    return R.choice((-1, 1))*(HX + g), R.uniform(-HY*1.04, HY*1.04)
_n = max(.10, AREA)**.62; NB = (max(5, round(26*_n*1.4)), max(12, round(66*_n*1.4)), max(26, round(170*_n*1.25)))
NB = (0, 0, NB[2]) if BLOW else NB; BIT, SM = max(.62, K**.42), max(.50, K**.55); SPOTS = {B: ("dry", 900, 560)}
def __getattr__(k):
    """What the tools ask of other buildings only: nothing of it here."""
    if k.startswith("__"): raise AttributeError(k)
    return {}
