"""Step 3: a hue path for every material. Lightness comes from step 2; colour only adds hue and saturation, so the greyscale stays what was approved."""
from values import *
from ab import swap                      # the chosen sails: dark cloth, light hems
M1 = np.array([[.4122214708, .5363325363, .0514459929], [.2119034982, .6806995451, .1073969566], [.0883024619, .2817188376, .6299787005]]); M2 = np.array([[.2104542553, .7936177850, -.0040720468], [1.9779984951, -2.4285922050, .4505937099], [.0259040371, .7827717662, -.8086757660]]); I1, I2 = np.linalg.inv(M1), np.linalg.inv(M2)
def ok2lin(L, C, h): a = np.radians(h); lab = np.stack([L, C*np.cos(a), C*np.sin(a)], -1); return ((lab @ I2.T)**3) @ I1.T
def lin2ok(rgb): lab = np.cbrt(np.maximum(np.asarray(rgb, float), 0) @ M1.T) @ M2.T; return lab
def row(stops, n=64):
    """[(lightness %, chroma, hue)] -> linear colours whose luminance is exactly the painted lightness."""
    V = np.linspace(0, 1, n); x = np.array([s[0] for s in stops])/100; C = np.interp(V, x, [s[1] for s in stops]); a = np.interp(V, x, [s[1]*math.cos(math.radians(s[2])) for s in stops]); b = np.interp(V, x, [s[1]*math.sin(math.radians(s[2])) for s in stops]); h = np.degrees(np.arctan2(b, a)); C = np.hypot(a, b); Y = G.v2a(V); out = np.zeros((n, 3))
    for i in range(n):
        c = C[i]*min(1, V[i]/.10)
        for _ in range(24):                                     # less chroma until the colour exists at this lightness
            lo, hi = 0.0, 1.05
            for _ in range(40):
                m = (lo+hi)/2; y = float(ok2lin(np.array(m), c, h[i]) @ G.LUM); lo, hi = (m, hi) if y < Y[i] else (lo, m)
            rgb = ok2lin(np.array((lo+hi)/2), c, h[i])
            if rgb.min() > -1e-4 and rgb.max() < 1.0: break
            c *= .90
        out[i] = np.maximum(rgb, 0)
    return out
# stops: lightness, chroma, hue. Shadows lean cool, lights lean warm.
STONE = dict(warm=[(10, .016, 300), (30, .020, 55), (48, .027, 74), (66, .030, 84), (90, .022, 92)], cool=[(10, .010, 285), (30, .012, 262), (48, .019, 248), (66, .018, 232), (90, .012, 205)])
RAMP = dict(moss=[(10, .040, 150), (30, .058, 128), (50, .075, 118), (75, .080, 112)], megadark=[(10, .012, 300), (30, .018, 60)], man=[(20, .02, 60), (50, .035, 60), (70, .03, 75)], dark=[(5, .012, 285), (30, .015, 285)],
    al=dict(wall=[(15, .025, 275), (45, .022, 268), (70, .012, 280), (82, .010, 85), (95, .016, 92)], lime=[(12, .022, 280), (38, .020, 285), (58, .020, 70), (74, .026, 82), (92, .022, 90)], merlon=[(15, .02, 270), (45, .014, 260), (65, .020, 85), (90, .020, 90)], trim=[(15, .02, 270), (50, .016, 80), (75, .024, 85), (92, .02, 92)], stone=[(15, .02, 270), (45, .020, 80), (65, .024, 85)], brass=[(10, .046, 24), (30, .083, 40), (50, .117, 55), (66, .131, 66), (82, .110, 76), (95, .063, 83)], plate=[(10, .018, 270), (30, .030, 258), (55, .028, 245), (80, .015, 230)], silver=[(15, .02, 265), (55, .016, 250), (90, .008, 230)], wood=[(10, .03, 40), (30, .055, 48), (60, .06, 60)]),
    ru=dict(sand=[(12, .034, 30), (35, .062, 52), (60, .078, 72), (80, .070, 82), (95, .036, 90)], adobe=[(12, .040, 26), (32, .064, 40), (52, .078, 54), (70, .078, 66), (92, .042, 82)], trim=[(12, .05, 28), (35, .088, 38), (55, .108, 50), (75, .095, 66), (92, .05, 82)], silk2=[(20, .030, 300), (45, .026, 330), (68, .024, 70), (84, .030, 86), (95, .024, 92)], silkl=[(20, .030, 300), (45, .026, 330), (68, .030, 74), (84, .036, 86), (95, .026, 92)], silver=[(12, .050, 22), (35, .100, 29), (55, .126, 38), (72, .112, 49), (90, .055, 66)], leaf=[(10, .045, 155), (30, .080, 136), (48, .105, 124), (70, .115, 114)], rug=[(10, .06, 290), (28, .115, 285), (45, .12, 280)], floor=[(25, .04, 45), (55, .052, 66), (75, .05, 78)], board=[(10, .03, 40), (30, .055, 54), (60, .065, 66)], wood=[(10, .03, 35), (28, .052, 46), (55, .062, 58)], silk=[(10, .06, 290), (28, .115, 285), (45, .12, 280)]),
    fe=dict(drock=[(10, .014, 310), (28, .013, 340), (42, .014, 40), (65, .018, 65)], dtim=[(10, .024, 30), (30, .046, 44), (46, .056, 54), (70, .055, 64)], iron=[(8, .012, 275), (22, .016, 262), (45, .020, 250), (70, .014, 240)], metal=[(15, .015, 265), (45, .016, 250), (75, .01, 230)], hide=[(12, .05, 25), (35, .085, 30), (52, .090, 38), (70, .07, 52)], slate=[(10, .014, 300), (30, .012, 330)]),
    age0=dict(thatch=[(12, .035, 45), (35, .062, 68), (55, .082, 82), (72, .085, 90), (90, .05, 96)], canvas=[(20, .02, 300), (60, .022, 75), (90, .026, 88)], cloth=[(20, .05, 30), (50, .08, 40)], board=[(10, .03, 45), (30, .05, 56), (60, .055, 68)], wood=[(10, .03, 40), (32, .05, 55), (60, .055, 68)], hide=[(20, .05, 45), (60, .07, 60)], stone=[(12, .015, 290), (35, .018, 60), (65, .026, 82)], trim=[(15, .03, 55), (55, .06, 72)], prop=[(15, .03, 45), (45, .06, 62)]), site={}, men={})
# the game's lobby colours, and how BuildingFactionColorMarker.PlayerTint wears them on a roof
POOL = dict(Blue=(.20, .55, 1.0), Red=(1.0, .20, .25), Green=(.20, .90, .35), Yellow=(1.0, .85, .20), Purple=(.80, .40, 1.0), Orange=(1.0, .55, .15), Teal=(.20, 1.0, .95), Silver=(.75, .75, .75), Pink=(1.0, .40, .70), Brown=(.60, .35, .15), Black=(.10, .10, .10), Maroon=(.55, 0, 0)); NAMES = list(POOL)
def tint(name, sat=.75, val=.8):
    import colorsys; h, s, v = colorsys.rgb_to_hsv(*POOL[name]); s = s if s < 1e-6 else 1-(1-s)*(1-sat); return np.array(colorsys.hsv_to_rgb(h, s, v*val))         # sRGB; a grey swatch stays grey
# which pieces wear the player's colour
OWN = dict(al={"dome", "cupola", "gate roof", "gate roof seam", "ring enamel", "banner"}, ru={("silk", n) for n in ("balloon gore", "silk canopy", "silk valance", "silk", "hung carpet", "wagon cover", "cushion", "bale")} | {("silkd", "silk canopy"), ("silkd", "balloon gore"), ("silkd", "curtain")}, fe={"gallery roof", "roof batten", "painted board", "war banner", "clan cloth"}, age0={"awning", "flag"}, site=set(), men=set())
owned = lambda st, mt, nm: nm in OWN[st] or (mt, nm) in OWN[st]
PLAN["al"].update(brass=(42, 64, .05, 1.3))          # and Alanthor's brass is burnished a little darker, clear of a yellow player
PLAN["ru"].update(silver=(42, 64, .06, 1.1), sand=(64, 84, .032, .9))          # step 3 lightness change: the balloon crowns turn from silver to copper
PV = dict(al=(82, 96, .05, .8), ru=(78, 95, .07, .45), fe=(74, 92, .11, .9), age0=(78, 94, .07, .5))                                           # the neutral texture under the player's colour
DEEP = (54, 74, .08, .5)                  # the sails: same tint over a darker cloth, so they stay dark for every player
MOSS = dict(site=1.0, age0=.80, al=(.42, .30, .22), ru=(.42, .30, .22), fe=(.34, .24, .18), men=0)
class Col(State):
    def __init__(s, st, L, player="Blue", stone="cool", **k): s.player, s.stone_ = player, stone; super().__init__(st, L, **k)
    def paint(s, plan, variant=None):
        # owned pieces: a pale neutral texture, the colour comes from the player
        if s.st == "ru" and not getattr(s, "sails", False): swap(s); s.sails = True
        s.own = np.array([owned(s.st, c[0], c[1]) for c in s.pc]); keep = [list(c) for c in s.pc]
        for c, o in zip(s.pc, s.own):
            if o: c[0] = "deep" if c[0] == "silkd" else "player"
        plan = {**plan, s.st: {**plan[s.st], "player": PV.get(s.st, (80, 94, .06, .6)), "deep": DEEP}}; super().paint(plan, variant); s.pc = keep; s.hues()
    def hues(s):
        rows = [row(RAMP["moss"]), row(STONE[s.stone_]), row(RAMP["megadark"]), row(RAMP["dark"]), row(RAMP["man"])]; key = dict(mega=1, megadark=2, dark=3, man=4); grey = np.repeat(G.v2a(np.linspace(0, 1, 64))[:, None], 3, 1)
        for m, st in RAMP[s.st].items(): key[m] = len(rows); rows.append(row(st))
        s.prow = len(rows); rows.append(grey.copy()); s.rows = np.array(rows, np.float32); s.wear(s.player); ri = np.array([s.prow if o else key.get(c[0], 1) for c, o in zip(s.pc, s.own)]); s.RI = i32(ri[s.P])
        z = s.T[:, :, 2]; nz = s.N[:, :, 2]; H = max(s.top, 6); old = np.isin(s.P, [i for i, c in enumerate(s.pc) if c[0] == "mega"])[:, None]; mo = MOSS[s.st]; mo = mo[s.L-1] if isinstance(mo, tuple) else mo; hs = np.array([(math.sin(c[3][0]*7.1 + c[3][1]*13.7 + c[3][2]*3.3)*9341.7) % 1 for c in s.pc])[s.P][:, None]
        sat = .80 + .32*sst(0, .85*H, z) + (hs-.5)*.16; sat = np.where(s.own[s.P][:, None], 1, sat); moss = old*mo*np.clip(.62*sst(.35, .95, nz) + .75*(1-sst(.2, 2.6, z)) + .55*(1-np.clip(s.AO, 0, 1)) - .10 + .5*(hs-.5), 0, 1); s.TI = f32(np.stack([sat, moss, np.zeros_like(sat)], 2))
    def wear(s, player):
        """Neutral texture x the player's tint, exactly as the *_Player roof materials do it."""
        s.player = player; s.rows[s.prow] = np.repeat(G.v2a(np.linspace(0, 1, 64))[:, None], 3, 1)*G.g2l(tint(player)); s.RP = f32(s.rows); return s
E.update(b_vat=(.75, .012, .010), b_hot=(2.0, .060, .032), b_low=(.42, .007, .006), s_big=(2.6, 1.22, .24), s_mid=(1.55, .66, .10), s_low=(.85, .32, .038), s_dim=(.42, .155, .018), a_dim=(.62, .265, .062), a_faint=(.34, .135, .028))
VV_ = sys.modules['values']; VV_.LIQ = [(.14, .003, .003), (.52, .008, .007), (1.25, .022, .016), (2.3, .075, .042), (3.0, .26, .13)]
def shot(s, w, h, tz=6.2, fov=28.41, ground=None, gV=.40, ns=3, dist=37.5, az=-45, **k): cam, tv = look((0, 0, tz), az, TILT(dist), dist, fov); return picture(s, cam, tv, w, h, ground, ns, pxs(h, tv), dist, gV=gV, colour=True, **k)
if __name__ == "__main__":
    pl = sys.argv[2] if len(sys.argv) > 2 else "Blue"; r = []
    for a in sys.argv[1].split(","): s = Col(a[:-1], int(a[-1]), pl); r.append(shot(s, 760, 912, ground=terrain("grass"))["img"])
    n = 2 if len(r) > 1 else 1; r += [np.zeros_like(r[0])]*((-len(r)) % n); save(S2 + "col.png", np.concatenate([np.concatenate(r[i:i+n], 1) for i in range(0, len(r), n)], 0))
