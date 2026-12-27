"""The buildings of Feraldis as scenes, for scene9.py: heavy5's kit and the Fortress's own parts, without the Fortress's ruin."""
from kit_fh import *
import b_bloodhall, b_arrowhall, b_wheelhall, b_stonehall, b_slavehut, b_laborcamp, b_bloodmine
import importlib
BUILD = dict(bloodhall=b_bloodhall.bloodhall, arrowhall=b_arrowhall.arrowhall, wheelhall=b_wheelhall.wheelhall, stonehall=b_stonehall.stonehall, slavehut=b_slavehut.slavehut, laborcamp=b_laborcamp.laborcamp, bloodmine=b_bloodmine.bloodmine)
for n, f in dict(bloodtemple="b_bloodtemple", crownkeep="b_crownkeep", bloodpool="b_bloodpool", greatforge="b_greatforge", shardmine="b_shardmine", stakeseg="b_ironwall", stakehub="b_ironwall", stakegate="b_ironwall", staketower="b_ironwall", musteryard="b_sects", ashpyre="b_sects", brokenarch="b_sects", chainaltar="b_sects").items(): BUILD[n] = lambda L, n=n, f=f: getattr(importlib.import_module(f), n)(L)
def scene_(k, st, L):
    heavy5.cnt.clear(); kit_fe.RW.seed(101); col = bpy.data.collections.new(f"{k} {st} {L}"); bpy.context.scene.collection.children.link(col); begin(col); fort.MOVE.clear(); fort.FX.clear(); BUILD[st](L); return col
