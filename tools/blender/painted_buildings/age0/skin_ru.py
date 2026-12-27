"""The smaller buildings of Runai, by the length of their plot in metres: every other script takes their names from here (as skin_fe.py does for Feraldis). They wear the materials of the Fortress as they are."""
SIZE = dict(templeru=8)
NAMES = tuple(SIZE); LEVELS = {}
ALL = [f"{n}{l}" for n in SIZE for l in range(1, LEVELS.get(n, 1) + 1)]
