# layout.py — STILLSPAN, the four-player map of bridges, 640 x 640 m.
#
# Run:  python tools/maps/stillspan/layout.py [--table] [--export]
# Writes natural.png and preview.png beside this file; --export also writes
# heights.r16, the masks, layout.json and decks.json. Shared machinery:
# tools/maps/layoutkit.py (ground) and tools/maps/spankit.py (bridges).
#
# Four vast plateaus of six territories each stand in a sea of mist, one per
# player, with room to build and nothing rich on them. EACH HAS ONE BRIDGE,
# four in all (the owner's call, 2026-12-25: the first plan had 36 bridges,
# some of them 230 m long). Everything else happens on the small islands in
# the round chasm between them, joined by short bridges:
#   THRESHOLDS   the crossroads at the foot of each main bridge. From here a
#                high bridge goes to either neighbour's Threshold, and a way
#                goes down to the middle
#   STILLPOINT   the Sanctum, in the middle
#   VEILFOOTS    cursed and rich in veilstone, between two Thresholds and far
#                below them: the HIGH BRIDGES FLY OVER THEM, and the low road
#                from the Stillpoint passes underneath
#   IRONFOOTS    rich in iron, at the end of the low road, between two plateaus
# So the high square and the low cross are woven through each other, and two
# armies can pass at the same place without meeting.
#
# Every island is one step lower than the one before it: 23 m, 18.5 m, 14 m,
# 9.5 m. The map is one quarter turned four times, so every seat has exactly
# the same ground.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from spankit import *

HERE = os.path.dirname(os.path.abspath(__file__))
P = SpanPlan("Stillspan", 640, 640, group_rotation(4, 225.0), HERE, seed=11, warp=(6.0, 2.2))
P.relief = {1: 0.2, 2: 0.25, 3: 0.2, 4: 2.1}  # flat islands, gently rolling plateaus

HIGH, STEP, MID, DEEP = 4, 3, 2, 1    # 23 m, 18.5 m, 14 m, 9.5 m
ARM = 64.0                            # half the chasm between two plateaus
EDGE = 308.0                          # the plateaus end 12 m inside the map
BASIN = 163.0                         # the round chasm in the middle
A = 70.0                              # the Thresholds stand at (-A, -A)
GATE_R, STILL_R = 27.5, 27.0          # radius of a Threshold, of the Stillpoint
r2 = np.sqrt(0.5)
def slab(cx, cz, ux, uz, along, across):
    """A rectangle along (ux, uz): the straight edge a bridge lands on."""
    return lambda X, Z, E: (np.abs((X - cx) * ux + (Z - cz) * uz) < along) & (np.abs(-(X - cx) * uz + (Z - cz) * ux) < across)

P.terrain_paint("water", everywhere())                 # the chasm

# ── the islands ──
P.paint_exact("Stillpoint", MID, "Sanctum", disc(0, 0, STILL_R, 0), shared=True)      # these five are built, not grown:
P.paint_exact("Threshold", STEP, "Empty", disc(-A, -A, GATE_R, 0))                    # exact circles, walled round
P.built += [(disc(0, 0, STILL_R + 0.5, 0), 0.10), (disc(-A, -A, GATE_R + 0.5, 0), 0.10)]
P.region_paint("Veil", DEEP, "VeilstoneRich", OR(blob(0, -110, 48, 30, 0, 0.05, 'b', rough=0.03),
                                                 rbox(-20.5, -108, 20.5, -54.0, 13, 1.0)))
P.region_paint("Iron", MID, "IronRich", blob(0, -216, 37, 46, 0, 0.06, 'c', rough=0.03))

# ── the plateau ──
plateau = AND(rbox(-EDGE, -EDGE, -ARM, -ARM, 30, 2.4), NOT(disc(0, 0, BASIN, 2.4)))
P.terrain_paint("land", plateau)
def landing(c, u):
    c, u = np.array(c, float), np.array(u, float)
    q = c - 9 * u
    P.land_exact(slab(*q, *u, 9, 11.5))
    P.flat.append((*q, 26.0))
landing((-(BASIN - 2) * r2, -(BASIN - 2) * r2), (r2, r2))

P.region_paint("Home", HIGH, "Start", AND(blob(-248, -248, 76, 76, 0, 0.03, rough=0.02), plateau), start=(-236.0, -236.0))
P.void_exact(lambda A_, B, E: np.maximum(np.abs(A_), np.abs(B)) + 1.6 * E > 310)   # mist all round
SEEDS = [(-116, -278), (-112, -202), (-146, -146), (-202, -112), (-278, -116)]
KIND = ["Normal", "NormalIron", "Empty", "Normal", "NormalIron"]
def plateau_types(seeds):
    return [(KIND[min(range(5), key=lambda i: np.hypot(SEEDS[i][0] - s[0], SEEDS[i][1] - s[1]))], None) for s in seeds]
P.split("Field", HIGH, AND(rbox(-EDGE - 12, -EDGE - 12, -ARM + 12, -ARM + 12, 20, 0), lambda A_, B, E: A_ + B < -190), 5,
        plateau_types, init=SEEDS, iters=0)

# ── the bridges ──
MAIN, SPAN, ROAD = 8.0, 7.0, 6.0                       # half the walking width
P.deck("Main bridge", (-(BASIN + 12) * r2, -(BASIN + 12) * r2), (-A, -A), MAIN)
P.deck("High bridge", (-A, -A), (A, -A), SPAN, over=[((0, -A), 34.0)])
P.deck("Descent", (-A, -A), (-8, -8), ROAD)
P.deck("Low road", (0, -10), (0, -A - 10), ROAD)
P.deck("Iron road", (0, -112), (0, -216), ROAD)

P.forest_cover = 9.0                           # no forest: the plateaus are for building
P.pin_curse = True                             # a turned map would re-deal the curse unfairly

SIDE = ["Southwest", "Southeast", "Northeast", "Northwest"]
AXIS = ["South", "East", "North", "West"]
FIELD = ["Low Field", "Long Field", "Bridgehead", "Wind Field", "Far Field"]
def display(rec):
    c, k = rec["canon"], rec["k"]
    if c == "Stillpoint": return "The Stillpoint"
    if c == "Threshold": return f"{SIDE[k]} Threshold"
    if c == "Veil": return f"{AXIS[k]} Veilfoot"
    if c == "Iron": return f"{AXIS[k]} Ironfoot"
    if c == "Home": return f"{SIDE[k]} Landing"
    return f"{SIDE[k]} {FIELD[int(c[5:])]}"

if __name__ == "__main__":
    P.finish("Stillspan", display, notes=[
        "Four plateaus of six territories, ONE",
        "bridge each. Every island is a step",
        "lower: 23, 18.5, 14 and 9.5 m. The high",
        "bridges fly over the Veilfoots, where",
        "the low road passes below them.",
    ])
    np.savez_compressed(os.path.join(HERE, "_plan.npz"), h=P.h, land=P.land, water=P.water, region=P.region,
                        deck_h=P.deck_h, deck_id=P.deck_id, under=P.under, mount=P.mount, pier=P.pier, level=P.level)
