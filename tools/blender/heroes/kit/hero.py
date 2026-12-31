"""hero.py: what the kit asks of a hero. Copy ../ledger/hero.py or start from this class; override what is different.

    from kit.hero import Hero as Base
    class Hero(Base):
        name = "Cinderwife"; HEIGHT = 2.1
        def model(s): return [shapes.loft(...), shapes.lathe(...), ...]
        def bones(s): return {"root": (None, (0, 0, 0), (0, 0, .3)), "spine": ("root", (0, 0, 1), (0, 0, 1.4)), ...}
"""
import importlib.util, os, pickle, sys, tempfile
from pathlib import Path
from mathutils import Matrix, Vector
from . import shapes
from .colour import CLOTH, CRYSTAL, TRIM

HEROES = Path(__file__).resolve().parent.parent


class Hero:
    name = "Hero"                 # as the game's folders write it
    HEIGHT = 1.8                  # metres, with everything that is always there
    sheet_size = 2048

    # ---- who is where. ZONES: (zone, beginnings of part names), the first match counts
    ZONES = [("feet", ("boot",)), ("legs", ("leg",)), ("body", ("chest", "belly")), ("arms", ("arm", "hand")), ("head", ("head", "helm"))]
    LOWER = ("feet", "legs")      # the quiet half
    CLIMB = ("feet", "legs", "body", "head")         # lightness has to rise in this order
    FOCAL_POINT, AROUND = "head", "body"             # the one spot the eye goes to, and what surrounds it
    FOCAL, QUIET = ("head", "arms"), ("legs", "feet")                                   # where fine detail belongs, and where it does not

    CLAY = {}                     # how light a material is in clay, phase 1, see stage.CLAY

    # ---- light and dark
    HIDDEN = 0                    # .25 for somebody in clothes: spots more shaded than this (0 no light, 1 open) lie under others and are not counted
    EDGE, EDGE_PARTS = {}, {}     # lit edges: {material: (strength, width)}, {part: times}
    CALM = ()                     # big shells whose soft corners stay quiet
    NOT_ROUND = ()                # turned pieces that must not get the same light all the way round
    GLOW_VALUE = .70              # lightness under a glowing line

    # ---- colour
    RAMPS = {}                    # more ramps, or other ones, see colour.RAMP
    GLOW = (74, -28, -24)         # Lab: the accent that shines, here a cyan
    INLAY = "gold"                # light lines on enamel, page and cloth are this metal
    PATINA, PATINA_COLOUR = ("brass", "gold"), (-13, 1)                                 # what sits in the crevices of these metals
    TAKES_GLOW = dict(page=.84, board=.84, tab=.8, cloth=.8, linen=.7, skin=.5, leather=.3, wood=.3, brass=.09, gold=.14, bronze=.09, ivory=.16, steel=.42, iron=.46)       # how well the hero's own light shows on it

    LAMP_PARTS = ()               # parts that shine and are left out while their light is measured
    DROP = ()                     # parts the light model does without (names without _0, _L, _R)
    POSES = ("rest", "hero")      # every pose it has to hold: tested for parts that cut through parts
    CLEAR = []                    # what must never meet: (name, test on a Part, test on a Part)
    LAYERS = []                   # clothes: (what is below, what lies over it), beginnings of part names. The lower one may not stand out

    def __init__(s):
        s.dir = Path(sys.modules[type(s).__module__].__file__).resolve().parent; s.out = Path(os.environ.get("TWB_WORK", Path(tempfile.gettempdir()) / "twb_heroes")) / s.name; s.atlas = s.out / "atlas"; s.CLIMBS = getattr(s, "CLIMBS", (s.HEIGHT * .05, s.HEIGHT * .69))

    # ---- the model
    def model(s): raise NotImplementedError("model() returns the hero's Parts in the rest pose")
    def bones(s): raise NotImplementedError("bones() returns {name: (parent or None, head, tail)}")
    def parts(s): shapes.reset(); return s.model()
    def charts(s): return pickle.load(open(s.atlas / "charts.pkl", "rb"))["charts"]
    def pose(s, BN, name="hero", **kw):
        """{bone: matrix from the rest pose}. "rest" and "bake" move nothing."""
        return {b: Matrix() for b in BN}
    def axes(s): return {}        # {bone: hinge axis}, for clean joints in Unity
    def concepts(s): return {}    # phase 1: {"A": (name, one line about it, function that returns its Parts)}

    # ---- light and dark
    def value(s, c):
        """Lightness of a chart at its lowest and its highest point, 0 to 1. c["part"], c["tag"], c["mat"] say which."""
        raise NotImplementedError("value(chart) returns (low, high)")
    def shade(s, c): return dict(crystal=.22, neon=.22, ivory=.34, tab=.34, skin=.45, linen=.55).get(c["mat"], .66)         # how deep the shade between pieces is
    def surface(s, q): return {}  # q.V is the painting so far, change it for crystals, dials, folds. May return late= and edge= layers
    def edges(s, q, ks): pass     # ks: strength of every lit edge, change it in place
    def art(s, A, C): pass        # drawn lines, see paint.Art

    # ---- colour
    def ramp(s, c): return dict(cloth="gold", tab="ivory", board="midnight", bone="ivory").get(c["mat"], c["mat"])
    def player(s, c): return dict(crystal=CRYSTAL, cloth=CLOTH, tab=TRIM).get(c["mat"], 0)                                   # which charts carry the player's colour. A crystal that does not shines in GLOW
    def inlaid(s, c): return c["mat"] in ("board", "page", "cloth")
    def lower(s, c): return next((z for z, k in s.ZONES if c["part"].startswith(tuple(k))), "") in s.LOWER                   # the lower body takes none of the hero's own light
    def recolour(s, C, c, m, a, b, ramp): pass       # for one chart c (mask m), or once at the end with c = None: change hue fields a and b in place
    def quieter(s, C, core): pass                    # glowing lines that must sit back: change core in place

    # ---- glow and what floats
    def lamps(s, D): return []    # [(place, energy, softness), ...] of its own light in the bake pose D
    def extras(s, D): return []   # [(Blender object that only shines, strength), ...] in pose D

    # ---- the open choices: what the developer is asked, side by side. (title, one line, {attribute of the hero: value}), your pick first
    PICK = ""                     # phase 1: the letter of the concept you would take
    VALUE_CHOICE, COLOUR_CHOICE = [], []
    PALETTE = []                  # phase 3: [("Brass", ["#b08c36"]), ("Midnight", [...]), ("Aether cyan", [...]), ("Blends", [...])]
    TURNS = None                  # a test on a Part, for a walker that turns only its upper body; its pose() then takes yaw=

    # ---- pictures and files
    CLOSEUPS = []                 # phase 4: (title, turn, pitch, target, distance, lens), four that show the new detail, one calm area
    FEET = {}                     # {bone: place of its sole in the rest pose}, to test that planted feet stay where they are
    def clips(s): return {}       # {name: {"frames": [pose, ...] at 30 a second, "loop": bool, "speed": m/s of a walk on the spot, "spins": (bones that turn for ever,)}}
    def export_extras(s): return []


def load(name):
    """The hero of tools/blender/heroes/<name>/hero.py."""
    d = HEROES / name.lower(); f = d / "hero.py"
    if not f.exists(): sys.exit(f"There is no {f}. A hero's shapes, light and colours are written there: start from kit/hero.py")
    for p in (str(HEROES), str(d)):
        if p not in sys.path: sys.path.insert(0, p)
    sp = importlib.util.spec_from_file_location(f"hero_{name.lower()}", f); m = importlib.util.module_from_spec(sp); sys.modules[sp.name] = m; sp.loader.exec_module(m); return m.Hero()
