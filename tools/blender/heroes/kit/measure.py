"""measure.py: every number the phase documents ask for. The letters are the checks of tools/hero_gate.py."""
import itertools, math
import bpy, cv2
import numpy as np
from mathutils import Matrix, Vector
from . import mesh, stage
from .colour import CRYSTAL, PLAYERS, lin2lab, srgb_dec, srgb_enc
from .look import GREY, GROUNDS, Shot
from .shapes import CH

TONES = (.13, .26, .42, .62, .84)


def lab(pic): return lin2lab(np.clip(pic, 0, 1)).astype(np.float32)
def zone_of(hero, name): return next((z for z, k in hero.ZONES if name.startswith(tuple(k))), "rest")


# ---------------------------------------------------------------- phase 1
def turning(cover):
    """S2. Eight covers (0 to 1), 45 degrees apart: how much of the outline changes when it turns its back, and with one step."""
    m = [c > .5 for c in cover]; ch = lambda a, b: 1 - (a & b).sum() / max((a | b).sum(), 1); back = [ch(m[k], m[k + 4]) for k in range(4)]; step = [ch(m[k], m[(k + 1) % 8]) for k in range(8)]
    return dict(back=float(np.mean(back)), back_worst=float(min(back)), step=float(np.mean(step)), step_worst=float(min(step)))


def touches(hero, poses, clear=None):
    """S6, M3. hero.CLEAR lists what must never meet: (name, group, group), each group a test on a Part."""
    parts = hero.parts(); BN = hero.bones(); out = {}
    for name in poses:
        D = hero.pose(BN, name)
        for what, a, b in clear or hero.CLEAR:
            hit = mesh.touching([p for p in parts if a(p)], [p for p in parts if b(p)], D)
            if hit: out[name, what] = hit
    return out


def pokes(hero, poses=None, frames=None):
    """M3, R3 for clothes, which lie on each other and may touch. hero.LAYERS lists (what is below, what lies over it), beginnings of part names:
    how many corners of the lower one stand out through the upper one, by pose."""
    import bmesh
    from mathutils.bvhtree import BVHTree
    parts = hero.parts(); BN = hero.bones(); out = {}
    for name, D in (frames or {n: hero.pose(BN, n) for n in poses}).items():
        for low, up in hero.LAYERS:
            for c in (p for p in parts if p.name.startswith(up)):
                bm = bmesh.new(); vs = [bm.verts.new(v) for v in mesh.posed(c, D)]; fs = []
                for f in c.f:
                    try: fs.append(bm.faces.new([vs[i] for i in f]))
                    except ValueError: fs.append(None)          # two faces on the same corners
                bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.normal_update(); face = [f for f in fs[:c.hem] if f]; T = BVHTree.FromPolygons([v.co for v in bm.verts], [[v.index for v in f.verts] for f in face] if not bm.verts.index_update() else [])
                for p in (p for p in parts if p.name.startswith(low) and p is not c):
                    n = 0
                    for v in mesh.posed(p, D):
                        at, _, i, d = T.find_nearest(v, .05)
                        if at is not None and d > .002 and (v - at).normalized().dot(face[i].normal) > .7: n += 1
                    if n: out[name, f"{p.name} through {c.name}"] = n
                bm.free()
    return out


# ---------------------------------------------------------------- phase 2
def zones(hero):
    """V1, V4, M6. Average lightness and its spread by body zone, 0 to 100, every copy counted. What lies hidden under other clothes does not count, see hero.HIDDEN."""
    out, ID, ch, parts, copies = _painted(hero); acc = {}; ID = np.where(np.load(hero.atlas / "geo.npz")["AO"] >= hero.HIDDEN, ID, -1)
    for p in parts:
        if not p.rep: continue
        for c in set(p.ch): v = out[..., 0][ID == c]; w = copies[p.name] * len(v) / ch[c]["s"] ** 2; z = acc.setdefault(zone_of(hero, p.name), np.zeros(3)); z += w * np.array((1, v.mean() if len(v) else 0, (v ** 2).mean() if len(v) else 0))
    f = lambda z: (round(float(100 * z[1] / z[0]), 1), round(float(100 * math.sqrt(max(z[2] / z[0] - (z[1] / z[0]) ** 2, 0))), 1)); low = sum(z for n, z in acc.items() if n in hero.LOWER); up = sum(z for n, z in acc.items() if n not in hero.LOWER)
    return {n: f(z) for n, z in acc.items()} | {"LOWER": f(low), "UPPER": f(up)}


def _painted(hero):
    d = np.load(hero.atlas / "layers.npz"); ID = np.load(hero.atlas / "geo.npz")["ID"]; ch = hero.charts(); parts = hero.parts(); CH[:] = ch; n = {}
    for p in parts:                                           # how many parts wear the same painted charts
        for c in set(p.ch): n.setdefault(c, set()).add(p.name)
    return d["out"], ID, ch, parts, {p.name: max(len(n[c]) for c in set(p.ch)) for p in parts}


def tones(hero):
    """V5. Every chart in the nearest of five flat greys, lines and glow left out."""
    out, ID, ch, _, _ = _painted(hero); v = out[..., 0].copy(); v[(out[..., 1] > .15) | (out[..., 2] > .3) | (out[..., 3] > .3)] = np.nan; of = {}
    for c in ch: q = v[ID == c["id"]]; m = float(np.nanmedian(q)) if np.isfinite(q).any() else .2; of[c["id"]] = int(np.argmin([abs(m - t) for t in TONES]))
    return TONES, of


# ---------------------------------------------------------------- phase 3
def drift(C):
    """C1. How far the colours moved the lightness, outside glow and player areas."""
    L = lin2lab(C.lin)[..., 0]; m = C.on & (C.core < .05) & (C.halo < .08) & (C.team < .02); return round(float(np.abs(L[m] - C.V[m] * 100).mean()), 2)


def strength(hero, C):
    """C3. Strength of colour (chroma) by body zone."""
    ID = C.idx; o = {}; names = {c["id"]: zone_of(hero, c["part"]) for c in C.CH}; ab = np.hypot(*np.moveaxis(lin2lab(C.lin)[..., 1:], -1, 0)); ok = C.on & (C.core < .05) & (C.halo < .1) & (C.team < .02)
    for z in dict.fromkeys(names.values()): q = ok & np.isin(ID, [i for i, n in names.items() if n == z]); o[z] = round(float(ab[q].mean())) if q.any() else None
    return o


def shares(shot, C, w=760, h=720):
    """C4, C5. Share of the visible hero that carries the player's colour, and that glows."""
    from .look import image
    shot.te.image = shot.te2.image = image("emi", np.stack([(C.team > .5) * .9, (C.core > .3) * .9 * (C.team < .5), C.on * .9], -1).astype(np.float32)); o = {}; sc = bpy.context.scene; wd = sc.world
    for v in ("front", "back"):
        az, pi, tz, di, fo = shot.V[v]; stage.aim(shot.cam, (0, .1 * shot.hero.HEIGHT / 3.9, tz), az, pi, di, fo); shot.ground.hide_render = True; shot.ob.data.materials[0] = shot.me; [setattr(q, "hide_render", True) for q, _ in shot.extras]; sc.world = None; m = shot.raw(w, h, 6, False); sc.world = wd
        t = max((m[..., 2] > .4).sum(), 1); o[v] = dict(player=round(float((m[..., 0] > .4).sum() / t) * 100, 1), glow=round(float((m[..., 1] > .4).sum() / t) * 100, 1))
    return o


def pairs(pics):
    """C6, B3. pics: {player: picture of the hero as light}. The closest pairs, by what changes with the player."""
    L = {n: lab(p) for n, p in pics.items()}; st = np.stack(list(L.values())); m = np.linalg.norm(st.std(0), axis=2) > 6
    if m.sum() < 20: return [], int(m.sum())
    return sorted((round(float(np.linalg.norm(L[a][m] - L[b][m], axis=1).mean()), 1), a, b) for a, b in itertools.combinations(L, 2)), int(m.sum())


def focal(hero, C):
    """C7, V2. Lightness of the focal point against what surrounds it, for every player."""
    z = {c["id"]: zone_of(hero, c["part"]) for c in C.CH}; f = np.isin(C.idx, [i for i, n in z.items() if n == hero.FOCAL_POINT]) & C.on; r = np.isin(C.idx, [i for i, n in z.items() if n == hero.AROUND]) & C.on & (C.core < .05); o = {}
    for n, h in PLAYERS: a, e = C.tint(h); q = np.clip(a + e * .5, 0, 1); o[n] = (round(float(lin2lab(a[f])[..., 0].mean())), round(float(lin2lab(a[r])[..., 0].mean())))
    return o


def limits(C):
    """C8, V3. The darkest and the lightest channel of the painted colours, 0 to 255."""
    q = srgb_enc(C.lin[C.on]) * 255; return int(round(q.min())), int(round(q.max()))


# ---------------------------------------------------------------- phase 4
def detail(hero, C, w=1000, h=940):
    """M1. Where the eye finds fine contrast on screen: the share of each zone that is busy, and the map of it."""
    S = Shot(hero, samples=24); S.wear(C, PLAYERS[0][1]); extras, S.extras = S.extras, []; [setattr(o, "hide_render", True) for o, _ in extras]; pic = {}
    for v in ("front", "back"): rgb, a, _ = S.take(v, w, h, 24, None); pic[v] = (rgb, a[..., 0])
    names = [z for z, _ in hero.ZONES] + ["rest"]; bpy.data.objects.remove(S.ob); S.ob = mesh.build(S.parts, S.D, {str(i): stage.flat(f"z{i}", ((i + 1) / 16,) * 3) for i in range(len(names))}, lambda p: str(names.index(zone_of(hero, p.name)))); S.ground.hide_render = True; bpy.context.scene.world = None; stage.no_lights(); out, maps = {}, {}
    for v in ("front", "back"):
        az, pi, tz, di, fo = S.V[v]; stage.aim(S.cam, (0, .1 * hero.HEIGHT / 3.9, tz), az, pi, di, fo); z = S.raw(w, h, 4, True); rgb, a = pic[v]; L = lab(rgb)[..., 0]; on = cv2.erode((a > .98).astype(np.uint8), np.ones((5, 5))) > 0
        g = lambda x: cv2.GaussianBlur(x, (0, 0), 3.0); k = on.astype(np.float32); W = g(k) + 1e-6; mu = g(L * k) / W; sd = np.sqrt(np.maximum(g(L * L * k) / W - mu * mu, 0)); zi = np.rint(srgb_dec(z[..., 0]) * 16 - 1).astype(int); zi[~on] = -1; maps[v] = (sd, on)
        out[v] = {n: (round(100 * float((zi == i).sum() / on.sum()), 1), round(100 * float((sd[zi == i] > 9).mean()))) for i, n in enumerate(names) if (zi == i).sum() > 60}
    return out, maps


def heat(sd, on):
    """The map of fine detail: dark blue is calm, pale yellow is busy."""
    t = np.clip((sd - 2) / 18, 0, 1); c = np.array([(38, 52, 82), (44, 120, 150), (242, 196, 92), (255, 246, 214)], float); x = t * 3; i = np.clip(x.astype(int), 0, 2); f = (x - i)[..., None]; im = np.zeros((*sd.shape, 4), np.uint8); im[..., :3] = (c[i] * (1 - f) + c[i + 1] * f).astype(np.uint8); im[..., 3] = on * 255; return im


def thin(parts, scale=1.0):
    """Parts that are less than two pixels wide on a player's screen: they shimmer, the light model drops them."""
    k = stage.pixels_per_metre() * scale; o = []
    for p in parts: v = np.array([tuple(q) for q in p.v]); c = v - v.mean(0); vt = np.linalg.svd(c, full_matrices=False)[2]; e = np.sort(np.ptp(c @ vt.T, axis=0))[::-1]; o.append((round(float(e[1] * k), 1), p.name))
    return sorted(q for q in o if q[0] < 2)


# ---------------------------------------------------------------- phase 5
def true_view(turn, height, px):
    """A view in which one pixel is one pixel of the player's screen."""
    g = stage.GAME; return (turn, g["pitch"], height * .42, g["dist"], 2 * math.degrees(math.atan(px / stage.pixels_per_metre() / 2 / g["dist"])))


def outline(pic, cover):
    """B1. Share of the hero's outline that differs from the ground just outside it by 12 or more."""
    on = cover > .5; k3 = np.ones((3, 3), np.uint8); edge = on & ~(cv2.erode(on.astype(np.uint8), k3) > 0); far = ~(cv2.dilate((cover > .02).astype(np.uint8), np.ones((5, 5), np.uint8)) > 0); L = lab(pic); w = far.astype(np.float32)
    G = cv2.boxFilter(np.where(far[..., None], L, 0).astype(np.float32), -1, (13, 13), normalize=False) / np.maximum(cv2.boxFilter(w, -1, (13, 13), normalize=False), 1e-3)[..., None]
    d = np.where(on, np.linalg.norm(L - G, axis=2), 0).astype(np.float32); d = cv2.dilate(d, k3); return round(100 * float((d[edge] > 12).mean()))


def pull(pic, cover, spots):
    """B2. How strongly the hero draws the eye, and how strongly the strongest soldier does. spots: where the soldiers stand, in pixels."""
    L = lab(pic); d = np.linalg.norm(cv2.GaussianBlur(L, (0, 0), 5) - cv2.GaussianBlur(L, (0, 0), 34), axis=2); on = cv2.dilate((cover > .5).astype(np.uint8), np.ones((5, 5))) > 0; h, w = on.shape
    men = [d[max(0, int(y) - 20):int(y) + 20, max(0, int(x) - 20):int(x) + 20].max() for x, y in spots if 20 < x < w - 20 and 20 < y < h - 20]; return round(float(d[on].max())), round(float(max(men))) if men else 0


# ---------------------------------------------------------------- phase 6
def moving(hero, clips):
    """R3. Every third picture of every clip: which groups of hero.CLEAR meet."""
    parts = hero.parts(); o = {}
    for name, c in clips.items():
        fr = c["frames"][::3]; bad = {}
        for D in fr:
            for what, a, b in hero.CLEAR:
                hit = mesh.touching([p for p in parts if a(p)], [p for p in parts if b(p)], D)
                if hit: k = next(iter(hit)); bad.setdefault(what, []).append(k)
        o[name] = (len(fr), {w: (len(v), max(set(v), key=v.count)) for w, v in bad.items()})
    return o


def slides(hero, clips):
    """R2. How far (mm) a foot drifts over the ground between touching it and lifting again, in clips that say their speed (m/s, straight
    ahead, played on the spot). hero.FEET gives {bone: its sole in the rest pose}."""
    o = {}
    for n, c in clips.items():
        if not c.get("speed") or not hero.FEET: continue
        worst = 0; back = Vector((0, c["speed"] / 30, 0))     # on the spot the ground runs backward under the hero
        for b, at in hero.FEET.items():
            p = [D[b] @ Vector(at) for D in c["frames"]]; low = min(q.z for q in p) + .012; start = None
            for i, q in enumerate(p):
                if q.z > low: start = None; continue
                q = q - back * i; start = start or q; worst = max(worst, math.hypot(q.x - start.x, q.y - start.y))
        o[n] = round(1000 * worst, 1)
    return o


def closes(clips):
    """R4. The widest gap (mm) between the last and the first picture of a looping clip, over the bones that do not spin."""
    o = {}
    for n, c in clips.items():
        if c.get("loop"): a, b = c["frames"][0], c["frames"][-1]; o[n] = round(1000 * max((a[k].translation - b[k].translation).length for k in a if not k.startswith(tuple(c.get("spins", ("none",))))), 2)
    return o
