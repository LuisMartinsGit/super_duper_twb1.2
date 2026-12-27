"""What the new pieces of the Age 0 set are made of, on top of the fortress library's own table."""
import tx0
from tx0 import texs3
import numpy as np, real5 as R5
hx, TX, AVG, MAT = R5.hx, R5.TX, R5.AVG, R5.MAT
AVG.update({n: TX[texs3.IX[n]][-3:].astype(float) for n in ("daub", "wattle", "ore", "ears", "bark2", "trod")}); AVG.update(shield0=hx("#d6d6d6"), veil=np.ones(3))
MAT.update(daubm=("daub", "#a5835a", .05, 0, 0), wattlem=("wattle", "#8a6843", .08, 0, 0), awicker=("wattle", "#a98352", .08, 0, 0), orem=("ore", "#5f4a40", .26, .12, 0), oredm=("ore", "#4a3a33", .26, .12, 0), crag=("rock", "#7b6b5b", .06, 0, 0), alinen=("cloth0", "#d6cab0", .06, 0, 0), grainm=("ears", "#b98f4c", .06, 0, 0), asack=("cloth0", "#927551", .05, 0, 0), alogd=("bark", "#54402f", .08, 0, 0), pshield0=("shield0", "player", .12, 0, 0), flint=(None, "#4c5056", .40, 0, 0), berry=(None, "#54201c", .45, 0, 0), leek=(None, "#5d6a35", .15, 0, 0), waxm=(None, "#d9c79c", .35, 0, .10), coinm=(None, "#c4913e", .50, .45, .04), vdoor=("rock", "#6f675d", .22, .10, 0), atrunk=("wood", "#80624a", .10, 0, 0), atrunkd=("wood", "#5e4633", .10, 0, 0), blog=("bark2", "#7a604a", .08, 0, 0), blogd=("bark2", "#54402f", .08, 0, 0), trodm=("trod", "#75604a", .04, 0, 0), soilm=("trod", "#56422f", .04, 0, 0), rustm=("trod", "#6e4a35", .04, 0, 0), ashsoil=("trod", "#565254", .06, 0, 0), ringsand=("trod", "#a88c62", .04, 0, 0), verdig=(None, "#4d6457", .30, .20, 0), oldbr=(None, "#6b5334", .36, .35, 0), ironm=(None, "#73777e", .44, .30, 0), gourdm=(None, "#94652a", .20, 0, 0), vinem=(None, "#4e5d2c", .14, 0, 0), leaf0=(None, "#4c6130", .16, 0, 0), leaf1=(None, "#384a26", .16, 0, 0), maize=(None, "#d9a23c", .20, 0, 0), squash=(None, "#cf7420", .24, 0, 0), pepper=(None, "#a22c1c", .34, 0, 0), rustl=(None, "#94502a", .16, 0, 0))
import skin_fe
if skin_fe.ON: MAT.update(skin_fe.MATS); R5.DARKEST = dict(skin_fe.DARKEST)          # the smaller buildings of Feraldis: black stone and rusted metal
OWN0 = ("pshield0",)
GL0 = dict(veilm=.80, veild=.34, veilh=1.25, goldc=1.15, goldd=.62, goldh=1.7)                                              # veilstone: how strongly it shines
HOLY = (1.60, 1.22, .66)                                                       # the pale gold of the Litharch's staff
GEMS = dict(suncr=(1.06, .44, .055), suncrd=(.62, .19, .018), suncrh=(1.46, .84, .22), veilc=(.06, .56, .88), veilcd=(.03, .32, .60), veilch=(.28, 1.02, 1.30), suncre=(1.75, 1.24, .52), veilce=(.72, 1.42, 1.60))      # the great crystals of Alanthor's Temple and Vault: Ridan's captive sun and Almiérra's veilstone, every face as bright as it looks at the eye
WHITE = dict(whitehot=(1.75, 1.20, .62), bonelit=(1.25, 1.16, .98))                 # Ruinworks' crack, and the light of the Chain Altar
old = R5.rule
VAR = dict(daubm=.12, wattlem=.20, awicker=.28, orem=.26, oredm=.26, crag=.30, alinen=.10, grainm=.22, asack=.26, alogd=.30, pshield0=.18, flint=.3, vdoor=.10, coinm=.2, atrunk=.30, atrunkd=.30, blog=.38, blogd=.3, trodm=.08, soilm=.08, rustm=.08, ashsoil=.08, ironm=.24, oldbr=.22, verdig=.20, gourdm=.30, leaf0=.34, leaf1=.34, maize=.26, squash=.30, pepper=.30, rustl=.30)
def rule(mt, nm, L, b):
    if mt in GL0: g = GL0[mt]*(.86 + .28*R5.hs_(b)); return dict(tint=[.17, .11, .05] if mt[0] == "g" else [.03, .13, .17], tex="holyc" if mt[0] == "g" else "veil", smooth=.70, metal=-2, em=[g]*3, own=0, flow=0), 1.0
    if mt in GEMS: k = .91 + .06*int(R5.hs_(b)*3.999); return dict(tint=[.13, .065, .012] if mt[0] == "s" else [.012, .060, .085], tex=None, smooth=.70, metal=-1, em=[x*k for x in GEMS[mt]], own=0), 1.0
    if mt in WHITE: return dict(tint=[.4, .38, .34], tex=None, smooth=.3, metal=0, em=list(WHITE[mt]), own=0), 1.0
    if mt == "sunray": k = {"beam of light": .92, "altar light": 1.0, "lens": 1.05}.get(nm, .80); return dict(tint=[.42, .28, .08], tex=None, smooth=.5, metal=0, em=[1.62*k, .96*k, .32*k], own=0), 1.0
    if mt == "holy": k = {"altar light": 1.0, "candle flame": 1.3}.get(nm, .9); return dict(tint=[.5, .4, .2], tex=None, smooth=.5, metal=0, em=[x*k for x in HOLY], own=0), 1.0
    if mt == "emberm": return dict(tint=[.05, .02, .01], tex="coal", smooth=.1, metal=-2, em=[2.0]*3, own=0, flow=0), 1.0
    r, k = old(mt, nm, L, b)
    if mt in VAR: k = 1 - VAR[mt]/2 + VAR[mt]*R5.hs_(b)
    return r, k
R5.rule = rule
R5.LAMPC.update(veil=np.array((.12, .72, .85)), holy=np.array((1.0, .66, .26)), bone=np.array((1.0, .90, .72)))
R5.EMI.update(); R5.WAVE.update(alinen=.022)
