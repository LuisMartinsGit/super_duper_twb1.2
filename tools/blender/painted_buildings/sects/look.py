"""How the sects' buildings and wards are painted: the economy's table (../economy/look.py) and a few stuffs of their own."""
import importlib.util, os, where
_s = importlib.util.spec_from_file_location("economy_look", os.path.join(where.ECONOMY, "look.py")); _m = importlib.util.module_from_spec(_s); _s.loader.exec_module(_m)
globals().update({k: v for k, v in vars(_m).items() if not k.startswith("__")})
# a sculpture's stone: paler than a wall's, the brush goes up and down its body, and block differs from block by little
FAM.update(hewn=F(0, 3.4, 1, .055, .85, .72, .60, .85, 1., .30, .14, 0, 1.05, cls=1, wet=1.))
MAT.update(marble=("hewn", (.4300, .3950, .3480)), marbled=("hewn", (.3350, .3020, .2600)))
CALM = dict(marble=.35, marbled=.35)                                                      # how much of the usual difference from piece to piece
# Feraldis' four are not of that codex: the drum's crimson, embers in black glass, rusted iron that broke and is white-hot there, bone.
# the crystal of each sect, by the colours of the Alanthor Sect Codex: Antiquity blue, Fortitude steel, Prosperity gold; Renewal the green of young leaves (red is Feraldis' blood, yellow-green the curse); clear for the Litharch who serves none.
# d deep, m middle, h light: painted, with the brush, light on their worn edges and a sheen; then the light in it: l bright (hearts, gaps), g low (panes), e along its edges
SECT = dict(ant=((.010, .046, .185), (.026, .125, .400), (.085, .270, .600), (.115, .420, 1.150)), ren=((.007, .068, .034), (.018, .180, .078), (.115, .390, .180), (.180, .740, .230)), fort=((.022, .035, .064), (.050, .080, .138), (.108, .156, .245), (.430, .640, 1.000)),
    pros=((.135, .052, .006), (.275, .132, .022), (.420, .262, .080), (.920, .520, .145)), pure=((.150, .195, .240), (.310, .385, .445), (.520, .610, .670), (.740, .920, 1.050)),
    drm=((.052, .004, .005), (.180, .011, .012), (.400, .042, .034), (1.200, .095, .060)), emb=((.026, .012, .008), (.120, .034, .009), (.460, .150, .022), (1.500, .440, .060)), rst=((.050, .015, .009), (.150, .044, .022), (.300, .112, .062), (.780, .270, .130)), grd=((.090, .086, .082), (.250, .240, .228), (.480, .468, .448), (.900, .860, .800)))
FAM.update(gem=F(10, 2.1, 1, .044, .80, .42, .10, .10, .25, .0, .20, .55, 1.25, wet=0.))
for _n, (_d, _m, _h, _e) in SECT.items():
    for _k, _c in (("d", _d), ("m", _m), ("h", _h)): MAT[_n + _k] = ("gem", _c); 
    GLOW[_n + "l"] = (tuple(x*.25 for x in _m), (*_e, 0.)); GLOW[_n + "g"] = (tuple(x*.45 for x in _m), (*[x*.34 for x in _e], 0.)); GLOW[_n + "e"] = (tuple(x*.30 for x in _h), (*[x*.62 for x in _e], -1.))
CALM.update({n + k: .45 for n in SECT for k in "dmh"}); LIT = {n + k: c[3] for n, c in SECT.items() for k in "dmh"}     # LIT: the light a painted crystal gives while its ward pulses (_Beat in TWBPaintedBuilding.hlsl)
_row = row
def row(i, m, P):
    T = _row(i, m, P)
    if m in CALM: num = T[3, 0]; k = CALM[m]; w = frac(num*7.31); a = (.78 + .44*num)*(np.array([.93, .98, 1.08])*(1-w) + np.array([1.09, 1.01, .91])*w); T[0, :3] *= (1 + (a-1)*k)/a; T[5, :3] = 0, 0, 1
    if m in LIT: T[6, :3] = LIT[m]
    return T
