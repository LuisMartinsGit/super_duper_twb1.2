"""worker_bones.py - the Worker's skeleton and clips, as tools/blender/worker hangs its sculpted man on them.

The review page's Worker with a man's proportions and a hammer for his pick (worker.py), and wrists: his hand bones
moved to where a hand bends, his clips set again so that both fists hold the shaft (dress.rehand). His mesh is the
page's and is not used."""
import paths
import worker
from dress import rehand, Scout


def made():
    old, u = worker.build(lambda *a: None, True); rehand(u, Scout("Ragged")); return u
