"""spearman.py - the Spearman of the game, whose build and painting the Worker follows: his model read out of the
project's own FBX (riders_and_workers/soldier_heads.py), and where his sheets are."""
import os, pickle
import wpaths as paths

SHEETS = paths.ROOT + "Assets/GameData/TechTree/Civs/Alanthor/Buildings/Garrison/Units/Spearman/Art/Spearman_L1_"      # + Albedo.png, Normal.png, Cloth.png


def model(body="Body_L1"):
    """(his mesh with weights, his bones' names, where each bone begins): metres, Y up, he looks along +Z."""
    f = paths.WORK + "spearman.pkl"
    if not os.path.exists(f):
        import soldier_heads; pickle.dump(soldier_heads.bodies("Spearman"), open(f, "wb"), 4)
    o, bones, head = pickle.load(open(f, "rb")); return o[body], bones, head
