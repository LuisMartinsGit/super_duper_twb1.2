"""wpaths.py - where things are: the base human beside these scripts, work that can be made again, the riders' tools
(whose skeleton, FBX writer and sheets these scripts use), and the project."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)) + "/"
HUMAN = HERE + "human/"                                    # mh_extract.py writes here
WORK = HERE + "work/"                                      # every stage keeps its work here
OUT = WORK + "out/"                                        # pictures to look at
RIDERS = os.path.normpath(HERE + "../riders_and_workers") + "/"
ROOT = os.path.normpath(HERE + "../../..") + "/"
for d in (HUMAN, WORK, OUT): os.makedirs(d, exist_ok=True)
if RIDERS not in sys.path: sys.path.insert(0, RIDERS)
