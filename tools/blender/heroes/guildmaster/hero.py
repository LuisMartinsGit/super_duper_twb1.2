"""hero.py: the Guildmaster as the kit wants him: a merchant lord of the Alanthor who goes to war to do business, his Treasury on his back.

    model.py      his shape, his skeleton, the poses he has to hold          figure.py  the man of phase 1: his body, his stance, how cloth lies on him
    lines.py      what is drawn on him by hand, and his signs                gear.py    where the vault's pieces sit, the staff, the gold
    concepts.py   the four ideas of phase 1, phase1.py draws them again
"""
import math
import numpy as np
from mathutils import Matrix, Vector
import lines, model
from concepts import armed, balance, carrying, fan, hand, man, vault, way          # phase1.py asks for them here
from kit.colour import CLOTH, swatch
from kit.hero import Hero as Base
from kit.paint import smooth

# ---- light and dark: the lightness of every part at its lowest and its highest point, 0 black to 1 white. His feet are dark and quiet, his body climbs, the
# vault stays dark so that the gold on it is the lightest thing on the whole figure. The first beginning that fits a part's name counts
VALUES = [
    ("bootfoot", (.10, .17)), ("boot", (.11, .19)), ("sole", (.09, .12)), ("instep", (.24, .32)), ("trousers", (.12, .17)), ("greave", (.29, .43)), ("skirt", (.17, .27)), ("striptip", (.32, .42)), ("strip_", (.12, .17)),
    ("robe", (.15, .27)), ("lapel_over", (.64, .76)), ("lapel_under", (.32, .42)), ("neckband", (.56, .66)), ("strap", (.12, .18)), ("sash", (.10, .15)), ("cord", (.52, .62)), ("regulatorcase", (.50, .60)), ("regulatorcube", (.72, .82)), ("regulator", (.38, .52)),
    ("cloak", (.25, .47)), ("fur", (.58, .76)), ("claspgear", (.40, .52)), ("claspcube", (.74, .84)), ("clasp", (.52, .64)), ("chain", (.46, .56)), ("link", (.62, .76)), ("pendant", (.74, .85)), ("coin", (.66, .78)), ("string", (.14, .20)),
    ("eave_R", (.15, .25)), ("ridgeend", (.60, .72)), ("ridge", (.52, .68)), ("eavefront", (.50, .66)),
    ("face", (.48, .62)), ("eye", (.60, .72)), ("moustache", (.10, .15)), ("beard", (.10, .18)), ("hair", (.09, .16)), ("knotring", (.54, .66)), ("knot", (.10, .18)), ("wreath", (.48, .58)), ("leaf", (.60, .76)),
    ("hand", (.46, .60)), ("under", (.40, .52)), ("bracer", (.36, .54)), ("dial", (.60, .74)),
    ("staff_wood", (.17, .30)), ("staff_foot", (.32, .44)), ("staff_neck", (.54, .68)), ("staff_cog", (.36, .50)), ("staff_claw", (.42, .56)), ("staff_cube", (.72, .90)),
    ("room", (.10, .17)), ("post", (.20, .31)), ("band", (.28, .40)), ("lidplate", (.24, .34)), ("lid", (.18, .28)), ("seat", (.13, .22)), ("frame", (.20, .32)), ("well", (.09, .10)), ("doorhub", (.66, .80)), ("doorwheel", (.64, .80)), ("doorspoke", (.60, .74)), ("doorbolt", (.20, .32)), ("doorarm", (.34, .46)), ("doorgear", (.38, .52)), ("doorbar", (.34, .48)), ("door", (.42, .60)), ("hinge", (.36, .48)),
    ("hoard", (.62, .86)), ("drawerknob", (.58, .74)), ("drawerbox", (.18, .28)), ("drawer", (.17, .25)), ("flask", (.48, .68)), ("casering", (.30, .44)), ("case", (.12, .20)), ("backpad", (.13, .20)), ("yoke", (.24, .33)), ("hipframe", (.30, .44)), ("ramsleeve", (.28, .42)), ("ramfoot", (.34, .46)), ("ramhead", (.40, .54)), ("ram", (.32, .40)),
    ("spearhead", (.34, .54)), ("axehead", (.32, .50)), ("glaivehead", (.34, .54)), ("spearsleeve", (.32, .44)), ("axesleeve", (.32, .44)), ("glaivesleeve", (.32, .44)), ("spearshaft", (.16, .26)), ("axeshaft", (.16, .26)), ("glaiveshaft", (.16, .26)), ("gold_", (.70, .91))]
IRON = {}                                                     # the vault of dark iron
PALE = dict(room=(.62, .78), drawer=(.54, .66), case=(.46, .58), seat=(.50, .62), lid=(.60, .74), post=(.26, .38), frame=(.32, .44))                              # and of pale stone lacquer, like the houses of his people

# ---- colour: (lightness, green to red, blue to yellow) in Lab. Three source colours: the gold of his sect, the brown of strong tea in which his clothes are
# dyed, and the cyan of the Ledger's holograms. Shadows lean to midnight, lights to pale gold, like the Ledger's.
RAMPS = dict(
    guild=[(.08, 6, -2), (.20, 11, 16), (.33, 14, 34), (.47, 19, 46), (.56, 23, 54), (.62, 24, 58), (.68, 23, 62), (.72, 20, 64), (.76, 14, 62), (.80, 7, 60), (.83, 1, 60), (.86, -2, 59), (.90, -5, 45)],     # the Treasury's gold, see gold() in phase3.py: deep amber below, bright yellow on top, that is what makes it shine
    tea=[(.08, 3, -4), (.15, 7, 4), (.24, 10, 12), (.38, 11, 20), (.56, 8, 23), (.74, 3, 19), (.90, 0, 12)],
    hide=[(.08, 4, -3), (.16, 9, 7), (.27, 14, 18), (.42, 16, 28), (.62, 10, 29), (.84, 2, 20)],
    brass=[(.08, 3, -4), (.18, 7, 9), (.32, 10, 24), (.48, 10, 36), (.62, 8, 44), (.76, 5, 46), (.90, 0, 36)],
    black=[(.08, 2, -5), (.18, 1, -5), (.32, 1, -4), (.50, 1, 1), (.80, 0, 8)],
    greave=[(.08, 3, -4), (.18, 7, 8), (.32, 11, 24), (.48, 10, 36), (.66, 5, 42), (.86, 0, 32)],
    slate=[(.08, 2, -7), (.18, 0, -8), (.32, -2, -7), (.52, -2, -3), (.80, 0, 5)],
    silver=[(.08, 3, -4), (.24, 3, 0), (.44, 2, 2), (.62, 1, 5), (.78, 0, 6), (.92, 0, 4)])

of = lambda *n: (lambda p: p.name.startswith(n))
no = lambda *n: (lambda p: not p.name.startswith(n))
GOLD, CHEST = ("gold_",), ("room", "post", "band", "lid", "seat", "frame", "well", "door", "hinge", "hoard", "drawer", "flask", "case", "backpad", "hipframe", "ram", "spear", "axe", "glaive")
LEG = ("boot", "greave", "sole", "instep")


class Hero(Base):
    name, title, HEIGHT, PICK = "Guildmaster", "Guildmaster", 3.2, "D"
    ZONES = [("feet", ("boot", "sole", "instep")), ("legs", ("trousers", "greave", "skirt", "strip")), ("gold", GOLD), ("vault", CHEST), ("staff", ("staff",)), ("arms", ("hand", "under", "bracer", "dial", "palmcoin")),
             ("head", ("face", "eye", "moustache", "beard", "hair", "knot", "wreath", "leaf", "neckband")), ("body", ("robe", "lapel", "strap", "sash", "cord", "regulator", "cloak", "fur", "clasp", "chain", "link", "pendant", "coin", "string", "eave", "ridge", "yoke"))]
    LOWER, CLIMB, FOCAL_POINT, AROUND = ("feet", "legs"), ("feet", "legs", "body", "gold"), "gold", "vault"
    FOCAL, QUIET, HIDDEN = ("gold", "head", "vault"), ("legs", "feet"), .25
    EDGE = dict(mantle=(.09, .014), cloth2=(.07, .010), fur=(.06, .010), skin=(.03, .006), hair=(.05, .006))
    EDGE_PARTS = {"boot_L": 1.6, "bootfoot_L": 2.0, "greave_L": 1.25, "sole_L": 1.6, "skirt": 1.6, "gold_0": .55, "staff_wood": .5, "coin_00": .6}                     # dark legs need a lighter rim to hold on dark ground, the gold needs none
    CALM, NOT_ROUND, CLIMBS = ("cloak", "robe", "case"), (), (.15, 2.6)
    POSES = ("hero", "coin throw", "restock", "seize", "raise", "strike", "run")                                                                                           # the bind pose is no pose of his: nobody ever sees it
    CLEAR = [("staff into him or the vault", of("staff"), no("staff", "hand_R")), ("vault into him", of(*GOLD, *CHEST), no(*GOLD, *CHEST, "staff", "regulator", "yoke")),                                                                               # the frame is bolted to the gear on his belt, the two straps are riveted to the wall and go in under his fur ("right arm into the rest", of("hand_R", "under_R", "bracer", "dial"), no("hand_R", "under_R", "bracer", "dial", "staff", "robe")),
             ("left hand into the rest", of("hand_L"), no("hand_L", "under_L", "palmcoin")), ("left arm into the rest", of("under_L"), no("hand_L", "under_L", "robe")), ("door into the vault", of("door"), of("room", "post", "band", "lid", "drawer", "flask", "case")),
             ("drawers into the vault", of("drawer", "flask"), of("door", "case", "hipframe", "ram", "post_1", "post_3")), ("arms into the vault", of("spear", "axe", "glaive"), of("lid", "seat", "room", "post", "band", *GOLD)),
             ("leg into leg", lambda p: p.name.endswith("_L") and p.name.startswith(LEG), lambda p: p.name.endswith("_R") and p.name.startswith(LEG)), ("legs into the skirt", of("boot", "greave"), of("skirt", "strip", "cloak")), ("coins into the rest", of("coin_", "string"), of("hand", "under", "regulator", "cloak")), ("straps into head or chain", of("yoke"), of("face", "hair", "knot", "beard", "wreath", "leaf", "chain", "link"))]
    LAYERS = [("robe", "cloak"), ("under", "cloak"), ("skirt", "cloak"), ("strip", "cloak"), ("trousers", "skirt"), ("boot", "skirt"), ("greave", "skirt"), ("robe", "sash"), ("robe", "fur"), ("cloak", "fur"), ("sash", "cord"), ("lapel", "sash")]
    # phase 1, see phase1.py
    PICKED, VIEW, MIDDLE = "Your pick", 2.75, {"A": (-.62, .02), "B": (-.10, .05), "C": (-.24, .02), "D": (-.12, .10)}
    CLAY = dict(fur=.66, cloth=.15, cloth2=.09, mantle=.27, linen=.33, ivory=.60, leather=.11, gold=.52, brass=.32, steel=.23, board=.12, hair=.06, skin=.46, wood=.17)

    # ---- what the developer is asked, your pick first
    chest = IRON
    VALUE_CHOICE = [("1  Dark iron", "The gold jumps out, and his own outline stands before a dark wall.", {}), ("2  Pale stone", "Related to the houses of his people, but the gold has to share the light.", dict(chest=PALE))]

    # ---- the finished model, phase 4: what each close-up shows, turn, pitch, target, distance, lens. The last one is the calm area
    CLOSEUPS = [("The gold, struck like coins", -35, 20, (.02, .42, 2.60), 4.8, 18), ("The man under the laurel", -20, 13, (.0, -.06, 1.93), 2.6, 17), ("The round door, a dial of gold", 180, 10, (.02, .90, 1.60), 4.0, 19),
                ("What carries the vault", -104, 14, (-.32, .10, 1.52), 4.0, 19), ("Calm: his cloak", 104, 12, (.30, .05, 1.22), 4.6, 20)]

    def concepts(s):
        return {"A": ("The Great Hand", "What his own hand does, the brass hand does.", hand), "B": ("The Fan", "A folding fan on his back. Every rib is a weapon.", fan),
                "C": ("The Balance", "Gold in front, arms behind, one pole on his shoulder.", balance), "D": ("The Vault", "He carries the Treasury. Its gold grows as he earns.", vault)}

    def model(s): return model.build()
    def bones(s): return model.bones()
    def pose(s, BN, name="hero", grown=3): return model.pose(name, grown)

    # ---- movement, phase 6: motion.py
    FEET = {f"foot_{S}": (x * model.DRAWN, -.255 * model.DRAWN, 0) for S, x in (("L", .195), ("R", -.195))}          # the front edge of each sole: he rolls over it, so it is what must not slide

    def clips(s):
        """A bone that leaves its place in one picture needs a key for its place in every picture, or the FBX lets it drift in between: "moves" names them."""
        import motion
        BN = s.bones(); far = lambda D, b, p: ((D[p].inverted() @ D[b]) @ Vector(BN[b][1]) - Vector(BN[b][1])).length; o = {}
        for n in motion.CLIPS: c = motion.made(n); o[n] = {**{k: q for k, q in c.items() if k != "rows"}, "moves": tuple(b for b, (p, _, _) in BN.items() if not p or any(far(D, b, p) > 1e-6 for D in c["frames"]))}
        return o

    # ---- light and dark
    def value(s, c):
        q = c["part"]; own = next((v for k, v in s.chest.items() if q.startswith(k) and not q.startswith(("lidplate", "drawerknob", "drawerbox", "casering"))), None); lo, hi = own or next(v for k, v in VALUES if q.startswith(k))
        return (lo + .10, hi) if c["tag"] == "up" else (lo - .06, hi - .14) if c["tag"] == "down" else (lo, hi)                                                       # a cube on its corner: the sides that look up are lighter

    def shade(s, c):
        q = c["part"]
        if q.startswith(("hoard", "flask", "drawerbox", "well", "doorgear", "doorbar")): return 0          # shut away as he stands, and seen when it opens
        if q.startswith(("under", "hand_L", "spearshaft", "axeshaft", "glaiveshaft")): return .30                # they come out from under the cloak or out of the case
        if q.startswith("coin"): return .20
        if q.startswith("lapel_over"): return .16                # cream linen: in deeper shade it turned to wood
        return .40 if q.startswith(("fur", "face", "gold", "pendant", "staff_cube")) else .52 if c["mat"] in ("cloth", "mantle", "linen", "cloth2") else Base.shade(s, c)

    def surface(s, q): return lines.surface(s, q)
    def art(s, A, C): lines.draw(A, C)

    # ---- colour
    RAMPS, INLAY, PATINA = RAMPS, "guild", ("brass",)
    GLOW = (73.6, -30.9, -20.5)                              # the cyan of the Ledger's holograms to the digit: _NeonColor (.201, .776, .852) of LedgerRunes.mat
    bullion, top = ("gold_", "hoard", "staff_cube", "pendant", "claspcube", "regulatorcube"), .68               # the cubes of gold, and how much of their lightness above .78 they keep
    enamel, lift = ("door", "lid"), .20                       # where the player's colour is on the vault, and how much lighter than its iron the enamel of the lid is
    PALETTE = [("The gold of his sect", [swatch(81, 9, 54)]), ("Strong tea", [swatch(20, 8, 8)]), ("The Ledger's cyan", [swatch(*GLOW)]), ("Blends: brass, hide, iron, slate, fur, ivory", [swatch(*q) for q in ((52, 10, 38), (27, 14, 18), (20, 1, -5), (32, -2, -7), (66, 1, 5), (80, 1, 17))])]

    COLOUR_CHOICE = [("1  Lid and door", "Known at once from every side.", {}), ("2  Door alone", "The lid stays iron. From behind some players look alike.", dict(enamel=("door",))),
                     ("3  Cloak alone", "All iron. From behind hardly anything says whose he is.", dict(enamel=()))]
    dim = {"door": .72, "staff_neck": .8, "regulatorcase": .8}                     # lines of light that sit back: the ring on the door stands in the middle of the enamel and must not dye it, the two on him must not lead

    def ramp(s, c):
        q, m = c["part"], c["mat"]
        if m == "brass": return "greave" if q.startswith(("greave", "instep")) else "brass"
        if m in ("steel", "iron"): return "steel" if q.startswith(("axe", "glaive", "spear", "ram")) else "black"
        if q.startswith("under"): return "linen"
        return dict(gold="guild", cloth="tea", cloth2="tea", linen="tea", mantle="tea", leather="hide", board="slate", fur="silver").get(m, m)

    def player(s, c): return CLOTH if c["part"] == "cloak" else 0
    def inlaid(s, c): return c["mat"] in ("mantle", "cloth", "cloth2", "linen", "board", "leather") or c["part"] in ("lid",)

    def recolour(s, C, c, m, a, b, ramp):
        """The enamel of the vault: on its round door the disc under the wheel and the ring round it, and its lid, which is the roof of this small Treasury.
        Whatever is drawn in light lines on the player's colour is gold thread or gold inlay, never a mixture of both."""
        if not c: return
        q = m & False
        if c["part"].startswith(s.bullion): v = C.V[m]; v = np.where(v > .78, .78 + (v - .78) * s.top, v); C.V[m] = v; a[m], b[m] = ramp("guild", v)          # above .85 no gold keeps its colour, and in the light it turned to cream
        if c["name"] == "door.side": k = m & (C.across(c) > c["v"][5]); a[k], b[k] = ramp("black", C.V[k])         # its inside is iron and grows no patina
        if c["part"] == "doorgear": a[m], b[m] = ramp("brass", C.V[m])                                               # shut away as he stands: no patina either, it is oiled
        if c["part"] == "cloak": q = m
        if c["name"] == "door.side" and "door" in s.enamel: v = C.across(c); q = m & ((v < c["v"][1] - .030) | ((v > c["v"][2] + .004) & (v < c["v"][3] - .012)))
        if c["part"] == "lid" and c["tag"] != "under" and "lid" in s.enamel: q = m; C.V[q] = np.clip(C.V[q] + s.lift, 0, .915)
        if not q.any(): return
        t = smooth(.10, .40, C.light[q]); ga, gb = ramp(s.INLAY, C.V[q]); a[q] += (ga - a[q]) * t; b[q] += (gb - b[q]) * t; C.team[q] = (1 - t) * (1 - np.clip(C.neon[q] * 3, 0, 1)); C.kind[q] = CLOTH; C.light[q] = 0

    def quieter(s, C, core):
        for c in C.CH:
            if c["part"] in s.dim: core[C.idx == c["id"]] *= s.dim[c["part"]]
