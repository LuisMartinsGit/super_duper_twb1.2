"""The Temple and the Vault of Alanthor as scenes, for scene9.py: heavy5's kit without the fortress's ruin."""
from kit_tv import *
import b_templeal, b_vaultal
BUILD = dict(templeal=b_templeal.temple, vaultal=b_vaultal.vault)
def scene_(k, st, L):
    heavy5.cnt.clear(); col = bpy.data.collections.new(f"{k} {st} {L}"); bpy.context.scene.collection.children.link(col); begin(col); fort.MOVE.clear(); fort.FX.clear(); BUILD[st](L); return col
