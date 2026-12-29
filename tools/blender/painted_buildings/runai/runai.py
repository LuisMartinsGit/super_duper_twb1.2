"""The buildings of Runai as scenes, for scene9.py: heavy5's kit and the Fortress's own parts, without the Fortress's ruin."""
from kit_tv import *
import b_templeru, b_economy, b_halls
BUILD = dict(templeru=b_templeru.temple, **{n: getattr(b_economy, n) for n in ("tradepost", "pithead", "sanctuary", "waystation")}, **{n: getattr(b_halls, n) for n in ("routeguard", "arrowyard", "grazing", "wagonworks", "crossing")})
def scene_(k, st, L):
    heavy5.cnt.clear(); kit_ru_.RW.seed(101) if hasattr(kit_ru_, "RW") else None; col = bpy.data.collections.new(f"{k} {st} {L}"); bpy.context.scene.collection.children.link(col); begin(col); fort.MOVE.clear(); fort.FX.clear(); BUILD[st](L); return col
import kit_ru as kit_ru_
