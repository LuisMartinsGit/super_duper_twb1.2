"""The skin of Feraldis' buildings, the Fortress with them (2026-12-27): black stone and rusted metal, no raw timber anywhere.
Their shapes keep the names of the Fortress's materials; what these names are painted as is said here, and only for the buildings in NAMES. SKIN=fe in the environment puts it on others: make.py sets it for the Fortress (fe1 to fe3)."""
import os
HALLS = ("bloodhall", "arrowhall", "wheelhall", "stonehall")
SIZE = dict(bloodhall=8, arrowhall=8, wheelhall=8, stonehall=8, slavehut=4, laborcamp=4, bloodmine=4, bloodtemple=8, crownkeep=12, bloodpool=8, greatforge=10, shardmine=4, stakeseg=3, stakehub=4.12, stakegate=9, staketower=3.7, musteryard=8, ashpyre=8, brokenarch=8, chainaltar=8)          # every one of them, by the length of its plot in metres; all other scripts take their names from here
LEVELS = {**{n: 3 for n in HALLS + ("slavehut", "laborcamp", "bloodmine", "greatforge", "shardmine")}}                # how many levels it has, if not one
ALL = [f"{n}{l}" for n in SIZE for l in range(1, LEVELS.get(n, 1) + 1)]
SIGNS = HALLS + ("crownkeep", "bloodpool", "greatforge")                    # with numbered pieces that the game shows or leaves out (kit_fh.sign)
UNDER = dict(bloodpool=lambda p: p[1] == "basin floor" or p[1] == "blood pool" and p[3][5] < .7, greatforge=lambda p: p[1] in ("walled mouth", "furnace mouth"))      # hidden by another sign in the whole model, bare in the game: never thrown away
CFG = dict(bloodhall="cfg_fh", arrowhall="cfg_ah", wheelhall="cfg_wh", stonehall="cfg_sh", slavehut="cfg_eco", laborcamp="cfg_eco", bloodmine="cfg_eco")                # what breaks and when it goes up; cfg_rest for all others
NAMES = tuple(SIZE)
ON = os.environ.get("B0") in NAMES or os.environ.get("SKIN") == "fe"
# material: (picture, colour, smooth, metal, the player's)
MATS = dict(
    dstone=("evil", "#302f35", .10, 0, 0), dbrick=("dung", "#323138", .10, 0, 0), dtrim=("rock", "#38363b", .12, 0, 0), dquoin=("rock", "#29282d", .12, 0, 0), mega=("rock", "#454248", .10, 0, 0),                   # black stone
    ftimber=(None, "#523831", .30, .30, 0), fwheel=(None, "#5c3d33", .30, .30, 0), fplank=(None, "#4a352f", .30, .30, 0), shingle=(None, "#302625", .30, .30, 0), rust=(None, "#6e4430", .30, .30, 0),                 # rusted girders, wheels, plates, roofs
    char=(None, "#1a1513", .10, 0, 0),                    # burnt wood
    fpale=(None, "#625c5c", .50, .55, 0))                                                                                                                                                                            # bare iron: points and worn ends
PAINT = dict(blackstone="dstone dbrick dtrim dquoin mega", rusted="ftimber fwheel rust", plated="fplank shingle", metal="fpale")
DARKEST = dict(shingle=.030, dquoin=.034, dstone=.036, dbrick=.036, dtrim=.038)
