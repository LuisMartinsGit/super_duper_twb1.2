"""tumbles.py <id> "name,name" 3 4 5 ..: where the named pieces come to rest in each of these falls. Run production.py for the building first; the fall to keep goes into TUMBLE there."""
import os, sys; os.environ["B0"] = sys.argv[1]; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); import production as R; WORK = R.WORK
sys.path[:0] = [HERE, WORK + "/set", WORK + "/shapes", WORK + "/paint"]; sys.path += [WORK + "/age0", WORK + "/heavy"]; os.chdir(WORK + "/shapes")
from env import *
import numpy as np
for sd in sys.argv[3:]:
    sim6.fall(Q.FID, int(sd)); z = np.load(sim6.W6D + f"{Q.FID}_sim.npz"); w = sim6.Wreck(Q.FID)
    for k, x in enumerate(w.ch):
        if x["name"].split("#")[0] in sys.argv[2].split(","):
            key = [q for q in z.files if q.lower().startswith("l") and z[q].ndim == 3]; print("SEED", sd, x["name"], "stage", int(z["stage"][k]), {q: np.round(z[q][-1, k], 2).tolist() for q in key}, flush=True)
    if sd == sys.argv[3]: print("arrays", {q: z[q].shape for q in z.files})
