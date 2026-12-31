"""skeleton.py - the bones and clips the sculpted Worker hangs on: the review page's Worker, with a man's proportions
and wrists that follow the hammer's shaft (riders_and_workers/worker_bones.py). Made once, then kept."""
import os, pickle
import wpaths as paths


def unit():
    f = paths.WORK + "bones.pkl"
    if not os.path.exists(f):
        import worker_bones; pickle.dump(worker_bones.made(), open(f, "wb"), 4)
    return pickle.load(open(f, "rb"))
