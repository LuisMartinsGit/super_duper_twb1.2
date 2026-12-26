"""What the breaking, the fires and the building work need to know about each piece of the wall. One piece per process: B0=wallseg1. It takes the place of set/cfg9.py (wenv.py)."""
import os, math
B = os.environ.get("B0", "wallseg1"); ALONE = B.startswith("battletower")                   # the Battle Tower: a gun tower of the wall on its own plot (al_tower.py)
ENGINE = B in ("wallballista", "wallcannon")               # a machine on its platform breaks and goes up by itself: the platform is its ground
KIND, LV = ("engine", 1 + (B == "wallcannon")) if ENGINE else ("tower" if ALONE else B[4:-1], int(B[-1])); TALL = LV == 3
MOUNT = KIND in ("bal", "can"); HEAD = (6.55, 9.24)[LV-2]                                    # an engine's tower, and how high its platform is
# half its plot, height, how many loose chunks, seconds of building work, half widths and height of the heap it leaves
T_ = {"seg": ((1.5, .95, 3.7, 26, 4., (1.45, .85, .42)), (1.5, 1.8, 6.0, 34, 5., (1.45, 1.5, .70)), (1.5, 3.0, 8.4, 46, 6.5, (1.45, 2.4, 1.05))),
      "hub": ((2.06, 2.06, 6.9, 66, 6., (1.5, 1.5, .60)), (2.6, 2.6, 10.8, 84, 8., (2.0, 2.0, .90)), (3.4, 3.4, 13.9, 112, 11., (2.6, 2.6, 1.25))),
      "tower": ((1.8, 2.06, 7.4, 62, 6.5, (1.5, 1.6, .60)), (2.1, 2.6, 10.5, 80, 8.5, (1.6, 2.0, .90)), (2.4, 3.4, 13.9, 104, 11., (1.8, 2.6, 1.25))),
      "alone": ((2.0, 2.0, 10.5, 84, 8., (1.5, 1.5, .80)), (2.0, 2.0, 10.5, 92, 9., (1.55, 1.55, .85)), (2.0, 2.0, 10.5, 98, 10., (1.55, 1.55, .90))),
      "gate": ((4.9, 2.06, 8.4, 120, 8., (4.1, 1.5, .55)), (5.2, 2.6, 10.7, 148, 10., (4.3, 2.0, .80)), (5.7, 3.5, 13.9, 184, 13., (4.7, 2.7, 1.15))),
      "engine": ((1.15, 1.25, 1.75, 24, 4., (.62, .70, .15)), (1.15, 1.25, 1.80, 28, 4.5, (.62, .70, .18))),
      "bal": (None, (2.1, 2.6, 7.7, 72, 8., (1.6, 2.0, .90)), (2.4, 3.4, 10.8, 92, 10., (1.8, 2.6, 1.20))), "can": (None, None, (2.4, 3.4, 10.8, 92, 10., (1.8, 2.6, 1.20)))}
HX, HY, TOP, NC, SECONDS, MOUND = T_["alone" if ALONE else KIND][LV-1]
H = max(HX, HY); K = H/5.0; AREA = HX*HY/25.0; SMALL = H < 3; FID = "ag" + B + "1"
START = (-HX*.72, -HY*.80); SK = K**.5
ONE = NAME = B; LIKE = "al"                                                                 # whose dust, soot and splinters it leaves
NAMED, DROP, HEAP = {}, {}, "moa"                                                           # as in set/cfg9.py: no chunk of the wall gives way or is pushed by name; what the heap is made of
LEN, N3 = ((96, 112, 104), {1: 60, 2: 72, 3: 76}) if not TALL else ((112, 132, 122), {1: 68, 2: 84, 3: 88})
def _harm():
    """What gives way first and when it is nearly gone: balls (x, y, z, radius); fires: (x, y, size, smoke) for damaged, critical, rubble. In parts of its width, depth and height."""
    if KIND == "seg":
        z = (.86, .86, .80)[LV-1]*TOP; r = (.72, 1.0, 1.35)[LV-1]; y = HY*(.35, .45, .62)[LV-1]; d1 = ((-.85, -y, z, r), (.95, y, z*.97, r*.7)) + (((0, -2.14, 7.5, .9),) if LV == 3 else ()); d2 = ((-.75, -y*.7, z*.90, r*1.5), (.90, y*.7, z*.94, r*1.25)) if LV < 3 else ((-.70, -2.5, 5.0, 1.8), (.90, 2.4, 5.5, 1.5), (0, 2.14, 7.4, 1.0), (.3, -2.1, 6.9, 1.2))
        k = (.62, .85, 1.0)[LV-1]; return d1, d2, (((-.85, -y*.5, .60*k, 1),), ((-.75, -y*.4, .85*k, 1), (.85, y*.4, .66*k, 0)), ((-.45, 0, .52*k, 1), (.9, .2, .36*k, 0)))
    if KIND == "engine":
        d1 = (((1.05, -1.05, 1.25, .62),), ((.80, -.62, .85, .46),))[LV-1]; d2 = d1 + (((-1.05, -1.05, 1.25, .74), (0, .95, 1.15, .42), (.86, -1.25, 1.0, .5)), ((-.80, .66, .85, .56), (0, -1.45, 1.30, .52), (-.80, -.62, .85, .46)))[LV-1]
        return d1, d2, (((.45, -.45, .34, 1),), ((.42, -.40, .46, 1), (-.45, .40, .36, 0)), ((.05, .1, .32, 1),))
    k = (.92, 1.15, 1.5)[LV-1]
    if KIND == "gate": d1 = ((3.3, -HY*.4, .60*TOP, 1.15*k), (-.8, 0, .72*TOP, 1.0*k), (-3.4, -HY*.45, .42*TOP, .75*k)); d2 = ((3.2, -.4, .62*TOP, 1.85*k), (0, 0, .74*TOP, 1.75*k), (-3.3, -.4, .56*TOP, 1.5*k), (3.4, .6, .84*TOP, 1.4*k)); return d1, d2, (((3.3, -.5, .85*k, 1), (-.8, 0, .66*k, 0)), ((3.1, -.4, 1.15*k, 1), (-3.0, -.4, 1.05*k, 1), (.4, 0, .85*k, 0)), ((3.0, 0, .75*k, 1), (-3.1, .1, .68*k, 1), (.2, .1, .46*k, 0)))
    if ALONE:                                                                                 # so narrow that what the balls below leave of its head would stand on one column: first a corner of the roof gives way, with its column; then the turret and all that is in front; the back of the roof stays up on two columns
        d1 = ((1.3, -1.3, 7.9, 1.25), (-.5, -1.2, 4.2, .85)); d2 = ((0, -.9, 8.6, (2.1, 1.9, 2.1)[LV-1]), (.9, -1.1, 6.9, 1.2), (-1.3, -1.3, 6.8, 1.1), (-1.1, -1.2, 4.4, 1.2), (1.0, -.9, 5.5, 1.0)); return d1, d2, (((.95, -.95, 1.0, 1), (-.6, -.9, .72, 0)), ((.80, -.85, 1.35, 1), (-.85, -.55, 1.15, 1), (.2, .8, .85, 0)), ((.2, 0, 1.0, 1), (-.8, .4, .68, 0), (.8, -.6, .60, 0)))
    a, b = HX*.52, HY*.50
    if MOUNT:                                                                                 # its corners go, not what the engine stands on (holds)
        d1 = (a, -b, .66*TOP, k), (-a*1.15, -b*.6, .47*TOP, .72*k), (HX*.80, -HY*.74, HEAD+.4, .80*k); d2 = (HX*.68, -HY*.62, HEAD+.45, 1.40*k), (-a, -b*.5, .50*TOP, 1.28*k), (-HX*.78, HY*.72, HEAD+.6, .72*k), (a*.95, -b*.95, .64*TOP, 1.5*k), (0, -HY*.92, .34*TOP, .88*k)
        return d1, d2, (((HX*.62, -HY*.52, .72*k, 1), (-HX*.66, -HY*.40, .55*k, 0)), ((HX*.62, -HY*.52, .95*k, 1), (-HX*.68, -HY*.36, .80*k, 1), (HX*.12, HY*.66, .62*k, 0)), ((.2, 0, .68*k, 1), (-a*.8, b*.4, .46*k, 0), (a*.8, -b*.6, .40*k, 0)))
    d1 = ((a, -b, .66*TOP, 1.0*k), (-a*1.15, -b*.6, .47*TOP, .72*k)) + (((.4, -.5, .83*TOP, .75*k),) if LV > 1 and KIND in ("hub", "tower") else ()); d2 = ((a*.9, -b*.9, .66*TOP, 1.55*k), (-a, -b*.5, .50*TOP, 1.28*k), (.1, 0, .86*TOP, 1.25*k), (0, b*.6, .62*TOP, .8*k)); return d1, d2, (((a*.9, -b*.9, .72*k, 1), (-a, -b*.4, .55*k, 0)), ((a*.8, -b*.8, 1.0*k, 1), (-a*.9, -b*.3, .88*k, 1), (.2, b*.8, .66*k, 0)), ((.2, 0, .68*k, 1), (-a*.8, b*.4, .46*k, 0), (a*.8, -b*.6, .40*k, 0)))
D1, D2, FIRES = _harm()
FLAT = ("Underground base", "Threshold")
def stays(g, nm, b): return g in FLAT or ENGINE and nm in ("engine foot", "foot ring", "foot plate")                                                         # only what lies in the ground is left where it was
q_ = lambda v, s: int(round(v/s))
def whole(g, nm, c):
    """Things worth seeing fall in one piece."""
    side = "l" if c.x < 0 else "r"
    if ENGINE:
        if nm in ("bow arm", "arm band", "arm tip", "bow string"): return "bow arm " + side
        if nm.startswith("shield") or nm == "engine shield": return "shield " + side
        if nm in ("carriage cheek", "cheek foot", "axle cap", "elevation wheel"): return "cheek " + side
        if nm in ("bow frame", "frame lip", "spring glass") or nm == "coil" and g == "Bow": return "bow frame"
        if g in ("Winch", "Bolt"): return g.lower()
        if g == "Tanks": return "tank " + side
        if g == "Barrel": return "breech" if c.y > .30 else "barrel" if c.y < -.55 else "charge"
        return "axle" if nm == "axle" else None
    if g == "Turret" or ALONE and g == "Turntable": return "turret"
    if g.startswith("Clockwork"): return "clockwork " + g.split()[-1]
    if g.startswith("Door "): return g.lower()
    if g in ("Outer ring", "Inner ring", "Great wheel"): return g.lower()
    if g == "Core": return "core"
    if g == "Core mains": return "mains " + side
    if g in ("Coil engine", "Lantern"): return g.lower()
    if g == "Cap": return "cap"
    if g == "Flank engine" or g == "Flank roofs" and nm in ("engine roof", "hip rib", "toothed rim", "roof ring", "aerial", "aerial coil", "aerial lamp") or g == "Second roofs" and nm in ("engine roof", "hip rib", "toothed rim", "roof ring", "aerial", "aerial coil", "aerial lamp"): return "engine " + side
    if g == "Beacons": return f"beacon {side} {int(c.y > 0)}"
    if g in ("Aether tanks", "Stores"): return f"{'rack' if nm.startswith(('rack', 'bolt')) else 'tank'} {q_(c.x, .55)} {q_(c.y, .55 if g == 'Aether tanks' else .5)}" if not nm.startswith(("rack", "bolt")) else f"rack {side}"
    if nm in ("gate seal", "seal gear", "seal boss"): return f"seal {int(c.y > 0)}"
    if ALONE and (nm.startswith("shield") or nm in ("merlon", "merlon cap")): return f"merlon {q_(c.x, 1.3)} {q_(c.y, 1.3)}"      # one on each side
    if nm.startswith("shield") or nm in ("merlon", "merlon cap"): return f"merlon {q_(c.x, .62)} {q_(c.y, .75)} {q_(c.z, 2.)}"
    if nm in ("flag pole", "pole tip"): return "flag " + side
    if g == "Lift doors" and nm != "door frame": return f"lift door {q_(c.x, 1.5)} {q_(c.y, 1.5)}"
    if g == "Turn ring": return "turn ring"
    return None
LOW = ("Wall courses", "Tower courses", "Upper courses", "Wall head", "Walk", "Lift doors", "Main", "Wall band", "Gate head", "Banners", "Loops")
def holds(c, g):
    """What men walk on and what an engine stands on: it stays until the piece itself comes down, or they would stand in the air."""
    if MOUNT and g == "Platform" and not (c.x > .9 and c.y < -HY*.52): return "deck"
    if MOUNT and g == "Posts" and not (c.x > 0 > c.y): return "legs"
    if TALL and g in ("Walk", "Wall head", "Gate head") and 4.9 < c.z < 6.3 and (math.hypot(c.x, c.y) < 2.2 if KIND == "hub" else abs(c.y) < 1.72): return "walk"
def must(ch): return ch.get("reg") in ("deck", "legs", "walk") or MOUNT and ch["name"] == "turn ring"
def region(c, g):
    h = None if ENGINE or ALONE else holds(c, g)                                              # nobody walks on the Battle Tower
    if h: return h
    if ALONE and g == "Posts": return "posts " + "lr"[c.x > 0] + "fb"[c.y > 0]                # each of its columns breaks by itself, and each side of its battlements
    if ALONE and g == "Battlements": return "high " + ("lr"[c.x > 0] if abs(c.x) > abs(c.y) else "fb"[c.y > 0])
    a = "low" if g in LOW else "posts" if g == "Posts" else "roof" if "oof" in g or g in ("Ridge main", "Coping") else "high"
    if ALONE and a in ("roof", "high"): a += " front" if c.y < 0 else " back"                  # the front of its head falls, the back stays
    if (TALL or MOUNT) and not ALONE and a in ("roof", "high"): a = f"{g} {'f' if c.y < 0 else 'b'}{int(c.z > 7.6)}"      # what falls as one piece does not reach across a gap
    return a + ("" if KIND != "gate" else " l" if c.x < -1.9 else " r" if c.x > 1.9 else " m")
def place_of(c): return "all"
def dist0(c): return ((c[0]-START[0])**2 + (c[1]-START[1])**2)**.5
def firetime(q, x, y, i): return 8 + dist0((x, y))/SK*1.6 + 5*i if q < 3 else 44 + 5*i
def outside(x, y, m=1.0): return max(abs(x)-HX, abs(y)-HY) > m*(.55 + .8*K)
def spot(R):
    """Where a loose piece may come to lie when all has fallen: mostly inside, some along the foot."""
    if ENGINE: a, r = R.uniform(0, 6.283), 1.38*R.random()**.5; return r*math.cos(a), r*math.sin(a)     # nothing leaves the platform
    u = R.random()
    if u < .56: return R.uniform(-HX*.62, HX*.62), R.uniform(-HY*.62, HY*.62)
    if u < .70: return R.uniform(-HX*.98, HX*.98), R.uniform(-HY*.98, HY*.98)
    g = .02 + abs(R.gauss(0, .30 + .18*K)); p = HX/(HX+HY)
    if KIND == "seg": p = 1.                                                                  # its ends are the next section
    if R.random() < p: return R.uniform(-HX*1.04, HX*1.04), R.choice((-1, 1))*(HY + g)
    return R.choice((-1, 1))*(HX + g), R.uniform(-HY*1.04, HY*1.04)
_n = max(.10, AREA)**.62; NB = (max(5, round(26*_n*1.4)), max(12, round(66*_n*1.4)), max(26, round(170*_n*1.25))) if not ENGINE else (3, 8, 20)
BIT = max(.62, K**.42); SM = max(.50, K**.55)                                                  # smaller pieces and less smoke from what is small
SPOTS = {B: ("forest", 960, 700)}
