"""The game's own tileable textures, cropped so they repeat: what the Alanthor buildings in the screenshots are made of."""
import numpy as np, cv2, os
SY = "<project>/Assets/Synty/"; AL = "<project>/Assets/GameData/TechTree/Civs/Alanthor/Buildings/Art/"; TD = "<work>/data/tex3/"
S = 1024; FK = SY + "PolygonFantasyKingdom/Textures/"
SM_, AN = SY + "PolygonSamuraiEmpire/Textures/Building/", SY + "PolygonAncientEmpire/Textures/"
# name: file, crop (x0, y0, x1, y1) or None, metres one repeat covers (u, v)
SRC = dict(tile=(SM_ + "Roof_01_Gold_TGA.tga", (0, 236, 1392, 1598), (.93, .96)), wstone=(SM_ + "Stone_Wall_Texture_01.png", None, (2.7, 2.7)), ashlar=(AN + "BuildingAlts/Building_Large_Brick_01.png", None, (2.1, 2.1)), stone=(AN + "Misc/Stone_01.png", None, (2.4, 2.4)), stucco=(AN + "BuildingAlts/Stucco_White_01.png", None, (2.6, 2.6)), redp=(SM_ + "Planks_Painted_Red_01.png", None, (1.5, 1.5)), plank=(SM_ + "Roof_01_Gold_TGA.tga", (1452, 0, 1964, 1536), (.9, 1.5)), banner=(AL + "Banner_Samurai_Player.png", None, (1, 1)), rock=("", None, (2.6, 2.6)),
    evil=(FK + "Castle/Wall_Evil_01.png", None, (2.5, 2.5)), dung=(FK + "Castle/Wall_Dungeon_01.png", None, (3.1, 3.1)), pboard=(FK + "Alts/PolygonFantasyKingdom_04_B.png", (4, 1024, 1024, 2044), (2.6, 2.6)), shing=(FK + "Alts/PolygonFantasyKingdom_04_B.png", (3072, 1024, 4096, 2048), (1.25, 1.25)),
    wood=("", None, (2.2, .62)), hide=("", None, (1.5, 1.5)), shield=("", None, (1, 1)), bannerf=("", None, (1, 1)), blood=("", None, (1.7, 1.7)), coal=("", None, (1.25, 1.25)),
    rstuc=(FK + "Castle/Wall_Stucco_01.png", None, (2.6, 2.6)), rbrick=(FK + "Castle/Wall_Large_Brick_01.png", None, (1.9, 1.9)), rug1=(FK + "Alts/PolygonFantasyKingdom_01_C.png", (2629, 3220, 3072, 3870), (1, 1)), rug2=(FK + "Alts/PolygonFantasyKingdom_01_C.png", (2048, 3072, 2629, 3520), (1, 1)),
    tilew=("", None, (.88, .88)), silkr=("", None, (1.3, 1.3)), gore=("", None, (1, 1)), bannerr=("", None, (1, 1)), hsilver=("", None, (1.1, 1.1)), sandg=("", None, (1.3, 1.3)), jali=("", None, (.62, .62)),
    rockm=("", None, (2.6, 2.6)), rockw=("", None, (2.6, 2.6)), moss=("", None, (1.5, 1.5)), thatch=("", None, (1.1, .5)), cloth0=("", None, (1.9, 1.9)), banner0=("", None, (1, 1)), bark=("", None, (1.15, .62)), fur=("", None, (1.0, 1.0)), mud=(FK + "Ground/Mud_01.png", None, (3.0, 3.0)))
NAMES = list(SRC); IX = {n: i for i, n in enumerate(NAMES)}; METRES = np.array([SRC[n][2] for n in NAMES], np.float32)
def rd(fn):
    a = cv2.imread(fn, cv2.IMREAD_UNCHANGED)
    if a is None: from PIL import Image; a = np.asarray(Image.open(fn).convert("RGB"))[..., ::-1]
    return a[..., :3]
def rock(seed=5):
    """Hewn old stone: flat patches a shade lighter or darker, a few cracks and pits, drawn the way the pack draws its stones. Repeats in both directions."""
    R = np.random.default_rng(seed); a = np.full((S, S, 3), (150, 163, 172), np.float32)[..., ::1]; a = a*0 + np.array([94, 108, 120], np.float32)
    def tiled(fn):
        for ox in (-S, 0, S):
            for oy in (-S, 0, S): fn(ox, oy)
    def blob(cx, cy, r, k, col=None, n=7, sq=.55):
        an = np.sort(R.uniform(0, 2*np.pi, n)); rr = r*R.uniform(.55, 1.1, n); P = np.stack([cx + rr*np.cos(an)*1.35, cy + rr*np.sin(an)*sq], 1)
        def f(ox, oy):
            m = np.zeros((S, S), np.uint8); cv2.fillPoly(m, [np.round((P + [ox, oy])*8).astype(np.int32)], 255, cv2.LINE_AA, 3); w = (m/255.)[..., None].astype(np.float32); a[:] = a*(1-w) + w*((a*k) if col is None else (a*.45 + np.array(col, np.float32)*.55))
        tiled(f)
    for _ in range(26): blob(*R.uniform(0, S, 2), R.uniform(90, 230), R.choice([.93, .95, 1.05, 1.08]), n=6)
    for _ in range(46): blob(*R.uniform(0, S, 2), R.uniform(14, 48), R.choice([.86, .90, 1.10]), n=5)
    for _ in range(5): blob(*R.uniform(0, S, 2), R.uniform(24, 60), 1, (90, 116, 124), n=8, sq=.8)                       # lichen
    for _ in range(9):                                                                                                       # cracks
        p = R.uniform(0, S, 2); d = R.uniform(-.5, .5) + (0 if R.random() < .6 else 1.4); P = [p]
        for _ in range(R.integers(3, 6)): d += R.normal(0, .45); p = p + R.uniform(40, 105)*np.array([np.cos(d), np.sin(d)]); P.append(p)
        def f(ox, oy, P=np.array(P)):
            for i in range(len(P)-1): cv2.line(a, tuple(np.round((P[i] + [ox, oy])*8).astype(int)), tuple(np.round((P[i+1] + [ox, oy])*8).astype(int)), (50, 57, 64), max(1, 5-i), cv2.LINE_AA, 3)
        tiled(f)
    for _ in range(70): blob(*R.uniform(0, S, 2), R.uniform(3, 9), .72, n=5, sq=.9)
    return np.clip(a, 0, 255).astype(np.uint8)
def build(only=None):
    out = {}
    for n, (fn, cr, _) in SRC.items():
        if only and n not in only: continue
        if n == "rock": out[n] = rock(); continue
        if not fn: import tex_fe, tex_ru, tex_ol; out[n] = {**tex_fe.PROC, **tex_ru.PROC, **tex_ol.PROC}[n](); continue
        a = rd(fn)
        if n == "banner":                                      # white cloth with the clan's emblem, 1 x 2, a thin dark border
            em = a[640:1020, 6:386]; h, w = 1024, 512; bg = np.median(em[:20].reshape(-1, 3), 0); c = np.tile(bg.astype(np.uint8), (h, w, 1)); e = cv2.resize(em, (400, 400), interpolation=cv2.INTER_AREA); c[150:550, 56:456] = e; cv2.rectangle(c, (16, 16), (w-17, h-17), (70, 66, 62), 7); a = cv2.resize(c, (S, S), interpolation=cv2.INTER_AREA); out[n] = a; continue
        if cr: a = a[cr[1]:cr[3], cr[0]:cr[2]]
        if n == "rug2": a = np.concatenate([a[:, ::-1], a], 1).transpose(1, 0, 2)        # the pack draws half of this carpet
        out[n] = cv2.resize(a, (S, S), interpolation=cv2.INTER_AREA)
    for n, a in out.items(): cv2.imwrite(TD + n + ".png", a)
    if only: return out
    import tex_fe; cv2.imwrite(TD + "fire.png", tex_fe.fire(seed=12, W=208, H=250, w0=36, buoy=1.0, cool=.028, curl=.12)[0]); return out
def flames():
    """The flame pictures as planar linear colour with smaller copies, for the picture maker."""
    a = cv2.imread(TD + "fire.png")[..., ::-1]/255.; m = [np.where(a <= .04045, a/12.92, ((a+.055)/1.055)**2.4).astype(np.float32)]
    while m[-1].shape[0] > 64: m.append(cv2.resize(m[-1], (m[-1].shape[1]//2, m[-1].shape[0]//2), interpolation=cv2.INTER_AREA))
    return np.ascontiguousarray(np.concatenate([x.transpose(2, 0, 1).ravel() for x in m]), np.float32), np.array([0] + list(np.cumsum([x.size for x in m])), np.int64), m[0].shape[0], len(m)
def linear():
    """[texture][mip] -> planar linear colour, all levels in one flat array with offsets."""
    g = lambda x: np.where(x <= .04045, x/12.92, ((x+.055)/1.055)**2.4); L = []
    for n in NAMES:
        a = cv2.imread(TD + n + ".png")[..., ::-1]/255.; a = g(a).astype(np.float32); m = [a]
        while m[-1].shape[0] > 1: m.append(cv2.resize(m[-1], (m[-1].shape[1]//2, m[-1].shape[0]//2), interpolation=cv2.INTER_AREA))
        L.append(np.concatenate([x.transpose(2, 0, 1).ravel() for x in m]))
    return np.ascontiguousarray(np.stack(L), np.float32)
if __name__ == "__main__":
    o = build(); sheet = np.concatenate([np.concatenate([cv2.resize(np.tile(o[n], (2, 2, 1)), (480, 480), interpolation=cv2.INTER_AREA) for n in NAMES[i:i+4]], 1) for i in range(0, 16, 4)], 0); cv2.imwrite('/tmp/rock.png', np.tile(o['rock'], (2, 2, 1))[::2, ::2]); cv2.imwrite("/tmp/tx3.png", sheet)
    A = linear(); print(A.shape, {n: "#%02x%02x%02x" % tuple(int(v) for v in o[n].reshape(-1, 3).mean(0)[::-1]) for n in NAMES})
