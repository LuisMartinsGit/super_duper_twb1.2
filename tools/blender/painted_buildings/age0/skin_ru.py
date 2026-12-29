"""The smaller buildings of Runai, by the length of their plot in metres: every other script takes their names from here (as skin_fe.py does for Feraldis). They wear the materials of the Fortress as they are."""
SIZE = dict(templeru=8, tradepost=4, pithead=4, sanctuary=4, waystation=4, routeguard=8, arrowyard=8, grazing=8, wagonworks=8, crossing=8)          # no name of a smaller building may begin with ru, al, fe, age or site: PaintedBuildingModel.OnRuin
NAMES = tuple(SIZE); LEVELS = {n: 3 for n in SIZE if n not in ("templeru", "crossing")}
ALL = [f"{n}{l}" for n in SIZE for l in range(1, LEVELS.get(n, 1) + 1)]
