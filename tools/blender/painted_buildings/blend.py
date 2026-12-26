"""Painted buildings in Blender, with their paint as ordinary image textures.

    python3 blend.py BattleTower.blend battletower1 battletower2 battletower3      a file to open in Blender, the textures inside it
    python3 blend.py three.png battletower1 battletower2 battletower3              a picture of them, in the game's light and with its grading

Takes the models that lie in the project (after `make.py put`). About a minute and 1.5 GB a building. The game has no such textures: its shader
(TWBPaintedBuilding.hlsl, PB_LayOn) works the paint out from the brushwork, the land and the player's colour, wherever the building stands. Here the same is
worked out once, for a building that stands whole, point by point on a picture. Whoever changes the one changes the other.
SIZE=4096 of a texture; LAND=1 (0 dry, 1 forest, 2 winter, 3 volcano, 4 savannah); OWNER="0.2 0.549 1"; YAW, PITCH, RES, SAMPLES of the picture"""
import math, os, struct, sys, tempfile, zlib, numpy as np, cv2
HERE = os.path.dirname(os.path.abspath(__file__)); PROJECT = os.path.abspath(os.environ.get("TWB_PROJECT") or os.path.join(HERE, "..", "..", "..")); ART = os.path.join(PROJECT, "Assets/GameData/Art/PaintedBuildings/")
sys.dont_write_bytecode = True; sys.path.insert(0, os.path.join(HERE, "shapes")); import ingame as G
E = os.environ.get; LAND, SIZE, PAD, f32 = int(E("LAND", 1)), int(E("SIZE", 4096)), 2, np.float32
KIND = {"b": "<u1", "c": "<i1", "h": "<i2", "H": "<u2", "i": "<i4", "f": "<f4"}; PLAIN = {1: "u1", 2: "<u2", 4: "<u4"}


def read(name):
    """A packed model (pack.py): name -> numbers."""
    b = open(ART + f"Models/{name}.twbbuilding", "rb").read(); _, count, listed, _ = struct.unpack_from("<iiii", b, 4); at, head, out = 20, [], {}
    for _ in range(count): n = b[at]; head.append((b[at+1:at+1+n].decode(), *struct.unpack_from("<cBiii", b, at+1+n))); at += 15 + n
    z = zlib.decompress(b[at:], -15)
    for key, kind, diff, rows, wide, at in head:
        k = kind.decode(); size = np.dtype(KIND[k]).itemsize; n = rows*wide
        if k == "f": out[key] = np.frombuffer(z, "<f4", n, at).reshape(rows, wide); continue
        a = np.frombuffer(z, np.uint8, n*size, at).reshape(size, n).T.copy().reshape(-1).view(PLAIN[size]).reshape(wide, rows).T.astype(np.int64); m = 1 << 8*size; a = (np.cumsum(a, 0) if diff else a) % m; out[key] = (a + m//2) % m - m//2 if k in "chi" else a
    return out


# ── the paint: TWBPaintedBuilding.hlsl, in its order and with its numbers (the lands: MAPS and LAND, as sheets.py writes them) ──
g2l = lambda x: np.where(x <= .04045, x/12.92, ((x+.055)/1.055)**2.4).astype(f32); l2s = lambda x: np.where(x <= .0031308, 12.92*x, 1.055*np.maximum(x, 1e-9)**(1/2.4) - .055)
A = lambda *r: np.array(r, f32); LUM = A(.2126, .7152, .0722); fr = lambda x: x - np.floor(x); c01 = lambda x: np.clip(x, 0, 1); dot = lambda a, b: (a*b).sum(-1)
ROCK, WOOD = A((1.02, 1, .96), (.96, 1, .97), (.84, .95, 1.17), (.9, .95, 1.03), (1.08, .98, .88))[LAND], A((1, 1, 1), (.97, 1, .97), (.86, .95, 1.1), (.93, .97, 1.02), (1, 1, 1))[LAND]
LEDGE = [(11, .92, .95, 1.02, 11.5), (14, 1.25, 1.2, 1.15, 9), (18, 1.12, 1.12, 1.1, 12), (23, 1.42, 1.36, 1.3, 11), (27, .95, .93, .92, 9)][LAND]; FOOT = [(11, .86, .85, .88, 11.5), (15, 1, 1, 1, 8), (18, 1.02, 1.02, 1.02, 12), (23, 1, .97, .95, 11), (28, 1, 1, 1, 8)][LAND]
LIES, BLOWN = [(.66, .62, .88, .1), (.52, .66, .92, .02), (.98, .34, .6, .2), (.86, .56, .86, .16), (.56, .62, .9, .08)][LAND], [(.95, .8, 1), (.7, .8, 1), (.5, .92, 2.4), (.8, .72, 1.35), (.8, .66, 1.15)][LAND]


def ss(a, b, x): t = c01((x-a)/(b-a)); return t*t*(3-2*t)
def mix(a, b, t): return a + (b-a)*t
def mix3(a, b, t): return a + (b-a)*t[:, None]
def sheet(f, across, down): im = g2l(cv2.imread(ART + "Textures/" + f)[..., ::-1]/255.); s = im.shape[1]//across; return np.stack([im[i//across*s:i//across*s+s, i%across*s:i%across*s+s] for i in range(across*down)])
def hashed(x, y): a, b = fr(x*.1031), fr(y*.1030); d = a*(b+33.33) + b*(a+33.33); a, b = a+d, b+d; return fr((a+b)*a)
def noise(x, y): i, j = np.floor(x), np.floor(y); u, v = x-i, y-j; u, v = u*u*(3-2*u), v*v*(3-2*v); return mix(mix(hashed(i, j), hashed(i+1, j), u), mix(hashed(i, j+1), hashed(i+1, j+1), u), v)
def fbm(x, y): return .5 + (noise(x, y)*.6 + noise(x*2.03+17.7, y*2.03+17.7)*.4 - .5)*.85
def look(S, k, u, v):
    """Tile k of a sheet, repeated. v grows upwards, the pictures lie with their top first."""
    n = S.shape[1]; x, y = fr(u)*n - .5, fr(-v)*n - .5; i, j = np.floor(x).astype(np.int32), np.floor(y).astype(np.int32); a, b = (x-i)[:, None].astype(f32), (y-j)[:, None].astype(f32); k = np.broadcast_to(np.asarray(k, np.int32), i.shape); i1, j1 = (i+1) % n, (j+1) % n; i, j = i % n, j % n
    return (S[k, j, i]*(1-a) + S[k, j, i1]*a)*(1-b) + (S[k, j1, i]*(1-a) + S[k, j1, i1]*a)*b
def over(S, k, p, across, down, m, o=0., q=0.): return look(S, k, dot(p, across)/m + o, -dot(p, down)/m + q)
def owner(srgb):
    """A colour of the lobby as a building wears it (PB_Owner)."""
    c = np.array(srgb, float); hi, lo = c.max(), c.min(); s = (hi-lo)/max(hi, 1e-4); c = hi - (hi-c)*(1-(1-s)*.25)/s if s > 1e-3 else c; c = g2l(c*.8); return (c*(1 + .55*c.min()/max(c.max(), 1e-6)*min(1., float(c @ LUM)/.2))).astype(f32)
OWN = owner([float(x) for x in E("OWNER", ".2 .549 1").split()])


def paint(R, p, n, flat, away, edge, sky, uv, top, pixel, BR, PI, turned):
    """Colour before any light, and what shines by itself. For each point: the nine rows of its piece, place, normal, its face's normal, metres to the four worn edges and which way they look, open sky, place on its picture."""
    code = (R[:, 8, 3]+.5).astype(int); stuff = (code >> 5) & 3; own = (code & 16) != 0; al = R[:, 0, :3].copy(); al[own] *= OWN; light = np.zeros_like(al); sky = sky*mix(.60, 1., c01(p[:, 2]*2.5+1)); g = (R[:, 4, 1]+.5).astype(int) == 2
    if g.any():                                                                             # windows and aether
        e, s = R[g, 6], R[g, 7]; li = e[:, :3].copy(); how = e[:, 3]; o = .16 + .84*sky[g]; pic = s[:, 0] > -.5; h = how < -1.5
        if pic.any(): d = look(PI, np.maximum(s[:, 0]+.5, 0), uv[g, 0], -uv[g, 1]); al[g] = np.where(pic[:, None], al[g]*d, al[g]); li = np.where((pic & h)[:, None], li*d, li)
        light[g] = li*np.where(h, .72+.34*o, np.where(how < -.5, .85, .50+.62*np.minimum(1, o*1.25)))[:, None]
    q = ~g; w = own & q; y = dot(al, LUM); al[w] = np.maximum(0, y[w, None] + (al[w]-y[w, None])*.95); y = np.maximum(1e-4*R[:, 8, 1], dot(al, LUM)); least = np.where((code & 128) != 0, .028*R[:, 8, 1], 0); al[w] *= (np.sqrt(y*y + least*least)/y)[w, None]
    for s, k in ((1, ROCK), (2, .84*ROCK**.8), (3, WOOD)): al[q & (stuff == s)] *= k.astype(f32)
    done = al.copy(); grain = fbm(p[:, 0]*.9 + p[:, 2]*.37, p[:, 1]*.9 + p[:, 2]*.37)
    way = (R[:, 4, 2]+.5).astype(int); h = np.where(way == 2, 0, R[:, 3, 0]*6.283); lie = (way == 2) | (way == 0) & (np.abs(flat[:, 2]) > .965); a = np.where(lie[:, None], np.c_[np.cos(h), np.sin(h), 0*h], np.where((way == 1)[:, None], R[:, 5, :3], np.c_[-flat[:, 1], flat[:, 0], 0*h])); a = a - flat*dot(a, flat)[:, None]      # which way the brush went
    a = np.where((dot(a, a) < 1e-4)[:, None], np.where((np.abs(flat[:, 1]) > .99)[:, None], A(1, 0, 0), np.c_[flat[:, 2], 0*h, -flat[:, 0]]), a); a = a/np.maximum(np.linalg.norm(a, axis=1, keepdims=True), 1e-9); b = np.cross(flat, a); b = np.where(((way == 0) & (b[:, 2] < 0))[:, None], -b, b)
    m = np.maximum(R[:, 2, 3], .05); stroke = over(BR, R[:, 0, 3]+.5, p, a, -b, m, R[:, 3, 0]*171.3/m, -R[:, 3, 0]*93.1/m)*3.33333; al = al*(1 + (stroke-1)*R[:, 5, 3:4]); k = R[:, 8, 0] > 0
    if k.any(): al[k] *= 1 + (look(PI, R[k, 7, 0]+.5, uv[k, 0], -uv[k, 1])*1.18 - 1)*R[k, 8, 0:1]
    up = c01((p[:, 2]-R[:, 3, 2])/np.maximum(.05, R[:, 3, 3])); high = ss(0, .85, p[:, 2]/top); broad = ss(.35, .65, fbm((p[:, 0]+p[:, 2]*.6)*.30+5, (p[:, 1]+p[:, 2]*.35)*.30)); s = np.minimum(1, R[:, 3, 3]/.8)*.13; plain = np.where(own, .75, 1.)[:, None]
    al = al*(1 - s + 2*s*up)[:, None]; al = al*(1 + (mix3(A(.80, .79, .85), A(1.13, 1.10, 1.04), high)-1)*plain); al = al*(1 + (mix3(A(.86, .87, .92), A(1.12, 1.09, 1.03), broad)-1)*plain); al = al*(1 + R[:, 4, 3]*(n[:, 2]*.62-.10))[:, None]
    al = mix3(al, A(.05, .05, .06), R[:, 2, 2]*ss(.56, .74, fbm((p[:, 0]+p[:, 1]*.83)*1.3, p[:, 2]*.16))*(1-ss(.1, .5, n[:, 2])))                                                                                                      # streaks
    width = R[:, 1, 0]*(.68 + .64*fr(R[:, 3, 0]*13.7)); px = pixel*.85; lit, dark, joint = (np.zeros(len(p), f32) for _ in range(3)); wobble = .72 + .56*noise(p[:, 0]*6.1+p[:, 2]*4.3, p[:, 1]*6.1-p[:, 2]*3.7); near = lambda d, w: c01((w-d)/np.maximum(px, w*.45)+.5)*c01(w/px)
    for j in range(4):                                                                      # worn edges: light above, dark below
        on = (width > 0) & (away[:, j] <= width*2.2+px); d = np.maximum(0, away[:, j])*wobble; e = edge[:, j, 3]; under = e < -.5; dark = np.where(on & under, np.maximum(dark, .55*near(d, width*.7)), dark); e = np.where(turned, .6, e); k = near(d, width); v = on & ~under
        lit = np.where(v, np.maximum(lit, k*ss(.52, .95, e)), lit); dark = np.where(v, np.maximum(dark, k*(1-ss(.12, .48, e))), dark); joint = np.where(v, np.maximum(joint, near(d, .016)), joint)
    al = mix3(al, np.minimum(1, al*A(1.95, 1.86, 1.68)), lit*R[:, 1, 1]); al = mix3(al, A(.020, .019, .028), np.maximum(dark*R[:, 1, 2], joint*R[:, 1, 3]*(1-.6*lit))*(.30 + .70*c01(dot(al, LUM)/.13)))
    foot = BLOWN[1]*R[:, 2, 1]*(1-ss(0, 1, p[:, 2]/(BLOWN[0]*(.7+.6*grain))))*ss(.24, .60, grain + .25*(1-c01(p[:, 2]/BLOWN[0]))); k = foot > .01                                                                                      # the ground it stands in
    if k.any(): al[k] = mix3(al[k], over(BR, FOOT[0], p[k], A(1, .3, 0), A(0, -1, -1), FOOT[4])*A(*FOOT[1:4]), foot[k])
    hold = np.where(own, R[:, 2, 0], np.minimum(1, R[:, 2, 0]*BLOWN[2])); ledge = LIES[0]*hold*ss(LIES[1], LIES[2], n[:, 2]+(grain-.5)*.55); deep = grain*.70 + (1.25-stroke.sum(1)*.3333)*.55; k = ledge > .01                       # what lies on its ledges
    if k.any(): al[k] = mix3(al[k], over(BR, LEDGE[0], p[k], A(1, 0, 0), A(0, -1, 0), LEDGE[4])*A(*LEDGE[1:4]), ledge[k]*(.42+.58*ss(.30, .62, deep[k]+LIES[3]))*(1-.35*lit[k]))
    return np.where(g[:, None], done, al), light


# ── a place on the picture for every face ──
def unwrap(V, I, piece):
    """Every flat side of every piece by itself, all at one scale, what is under the ground at a quarter of it: places (points of the picture), side of each triangle, points a metre, corner and size of each side's box."""
    T = V[I]; g = np.cross(T[:, 1]-T[:, 0], T[:, 2]-T[:, 0]); g = g/np.maximum(np.linalg.norm(g, axis=1), 1e-12)[:, None]; low = T[..., 2].max(1) < -.05; _, side = np.unique(np.c_[piece, np.round(g*50), np.round((T[:, 0]*g).sum(1)*250), low].astype(np.int64), axis=0, return_inverse=True); side = side.ravel(); n = side.max()+1
    ed = np.roll(T, -1, 1)-T; L = np.linalg.norm(ed, axis=2); o = np.lexsort((L.max(1), side)); b = o[np.r_[np.flatnonzero(np.diff(side[o])), len(o)-1]]; q = T - T[b, 0][side][:, None]; pick = np.full(n, np.inf); X, Y = np.zeros((n, 3)), np.zeros((n, 3))
    for c in range(3):                                                                      # it lies along that edge of its largest triangle with which it takes the least room
        x = ed[b, c]/np.maximum(L[b, c], 1e-12)[:, None]; y = np.cross(g[b], x); y /= np.maximum(np.linalg.norm(y, axis=1, keepdims=True), 1e-12); room = np.ones(n)
        for a in (x, y): v = (q*a[side][:, None]).sum(2); lo, hi = np.full(n, 1e9), np.full(n, -1e9); np.minimum.at(lo, side, v.min(1)); np.maximum.at(hi, side, v.max(1)); room *= hi-lo+.02
        m = room < pick*.98; pick[m] = room[m]; X[m], Y[m] = x[m], y[m]
    U = np.stack([(q*X[side][:, None]).sum(2), (q*Y[side][:, None]).sum(2)], 2)*np.where(low, .25, 1.)[:, None, None]
    def box(): lo, hi = np.full((n, 2), 1e9), np.full((n, 2), -1e9); np.minimum.at(lo, side, U.min(1)); np.maximum.at(hi, side, U.max(1)); return lo, hi-lo
    _, wh = box(); m = (wh[:, 1] > wh[:, 0])[side]; U[m] = np.stack([U[m][..., 1], -U[m][..., 0]], 2); lo, wh = box(); order = np.lexsort((-wh[:, 0], -wh[:, 1])); size = lambda d: np.ceil(wh*d).astype(int) + 2*PAD + 1
    def shelves(d):
        s = size(d); at = np.zeros((n, 2), int); x = y = h = 0
        for i in order:
            if x + s[i, 0] > SIZE: x, y, h = 0, y+h, 0
            if s[i, 0] > SIZE: return None, 1 << 30
            at[i] = x, y; x += s[i, 0]; h = max(h, s[i, 1])
        return at, y+h
    a, b = 1., 900.
    if shelves(a)[1] > SIZE: sys.exit(f"{n} sides do not fit on a picture of {SIZE} points: a greater SIZE")
    for _ in range(16): d = (a+b)/2; a, b = (d, b) if shelves(d)[1] <= SIZE else (a, d)
    at = shelves(a)[0]; return (U - lo[side][:, None])*a + (at[side] + PAD + .5)[:, None], side, a, at, size(a)


def skin(name, folder):
    """Writes <name>.npz (its mesh, with places on the pictures), <name> colour.png and <name> light.png."""
    c = read(name); V = c["p"]*(16/32767); I = c["i"].reshape(-1, 3); N = c["n"].astype(float); N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9); f = np.cross(V[I[:, 1]]-V[I[:, 0]], V[I[:, 2]]-V[I[:, 0]])
    turned = (f*N[I].sum(1)).sum(1) < 0; _, inv, two = np.unique(np.sort(I, 1), axis=0, return_inverse=True, return_counts=True); keep = ~(turned & (two[inv.ravel()] > 1)) & (np.linalg.norm(f, axis=1) > 1e-9); I, turned, f = I[keep], turned[keep], f[keep]; f /= np.linalg.norm(f, axis=1, keepdims=True)      # what is seen from both sides is here once
    piece = c["id"][I[:, 0], 0]; X, side, d, at, wh = unwrap(V, I, piece); whose, best = np.full((SIZE, SIZE), -1, np.int32), np.full((SIZE, SIZE), -2.6, f32); cross = lambda a, b: a[:, 0]*b[:, 1] - a[:, 1]*b[:, 0]; det = cross(X[:, 1]-X[:, 0], X[:, 2]-X[:, 0]); det = np.where(np.abs(det) < 1e-9, 1e-9, det)
    ed = np.roll(X, -1, 1)-X; ed /= np.maximum(np.linalg.norm(ed, axis=2, keepdims=True), 1e-9); nx, ny = -ed[..., 1]*np.sign(det)[:, None], ed[..., 0]*np.sign(det)[:, None]; lo, hi = np.maximum(np.floor(X.min(1)-2.5).astype(int), at[side]), np.minimum(np.ceil(X.max(1)+2.5).astype(int), at[side]+wh[side])
    for t in range(len(I)):                                                                 # whose is each point; two points of margin round every side
        (x0, y0), (x1, y1) = lo[t], hi[t]; gx, gy = np.arange(x0, x1)+.5, (np.arange(y0, y1)+.5)[:, None]; s = np.minimum.reduce([(gx-X[t, j, 0])*nx[t, j] + (gy-X[t, j, 1])*ny[t, j] for j in range(3)]); B = best[y0:y1, x0:x1]; m = s > B; B[m] = s[m]; whose[y0:y1, x0:x1][m] = t
    ys, xs = np.nonzero(whose >= 0); col, lig = np.zeros((SIZE, SIZE, 3), np.uint8), np.zeros((SIZE, SIZE, 3), np.uint8); BR, PI = sheet("Painted Brushwork.png", 8, 4), sheet("Painted Pictures.png", 4, 4); top = float(c["top"].ravel()[0]); R = c["rows"].reshape(-1, 9, 4).astype(f32); D, O, UV, ED = (x.astype(f32) for x in (c["d"]/1024, c01(c["y"][:, 0]/255), c["u"]/800, c["edges"][c["e"][I[:, 0]]]/127)); V, N = V.astype(f32), N.astype(f32)
    for k in range(0, len(ys), 400000):
        y, x = ys[k:k+400000], xs[k:k+400000]; t = whose[y, x]; r = np.c_[x+.5, y+.5]-X[t, 0]; b, e = cross(r, X[t, 2]-X[t, 0])/det[t], cross(X[t, 1]-X[t, 0], r)/det[t]; w = np.stack([1-b-e, b, e], 1).astype(f32); at_ = lambda a: (a[I[t]]*(w[:, :, None] if a.ndim > 1 else w)).sum(1); n = at_(N)*np.where(turned[t], -1, 1)[:, None]; n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
        a, l = paint(R[piece[t]], at_(V), n, f[t].astype(f32), at_(D), ED[t], at_(O), at_(UV), top, 1./d, BR, PI, turned[t]); col[y, x] = (l2s(c01(a))*255+.5).astype(np.uint8); lig[y, x] = (l2s(c01(l/2))*255+.5).astype(np.uint8)
    for im, what in ((col, "colour"), (lig, "light")): cv2.imwrite(f"{folder}/{name} {what}.png", im[..., ::-1])
    np.savez(f"{folder}/{name}.npz", V=V, I=I, N=N[I]*np.where(turned, -1, 1)[:, None, None].astype(f32), UV=np.stack([X[..., 0], SIZE-X[..., 1]], 2).astype(f32)/SIZE); print(f"{name}: {len(I)} triangles, {len(wh)} sides, {d:.0f} points a metre", flush=True)


# ── Blender ──
def model(folder, name):
    import bpy; d = np.load(f"{folder}/{name}.npz"); me = bpy.data.meshes.new(name); me.from_pydata(d["V"].tolist(), [], d["I"].tolist()); me.uv_layers.new(name="paint").data.foreach_set("uv", d["UV"].reshape(-1)); me.shade_smooth(); me.normals_split_custom_set(d["N"].reshape(-1, 3).tolist())
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]; b.inputs["Roughness"].default_value = .85; b.inputs["Specular IOR Level"].default_value = .12; b.inputs["Emission Strength"].default_value = 2.
    for k, (what, to) in enumerate((("colour", "Base Color"), ("light", "Emission Color"))): t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(f"{folder}/{name} {what}.png"); t.interpolation = "Cubic"; t.location = (-420, 260-320*k); nt.links.new(t.outputs[0], b.inputs[to])
    me.materials.append(m); return bpy.data.objects.new(name, me), d["V"][d["V"][:, 2] > -.05]


def stage(sc, yaw, pitch, P):
    """The game's sun and sky, a piece of ground, and a camera that sees all of the points P."""
    import bpy; add = sc.collection.objects.link; l = bpy.data.lights.new("Sun", "SUN"); l.energy = math.pi*2.7; l.angle = .012; l.color = [float(x) for x in G.SUN_COL]; o = bpy.data.objects.new("Sun", l); o.rotation_euler = (math.radians(90-G.PITCH), 0, math.radians(yaw-50)); add(o)
    w = bpy.data.worlds.new("Sky"); w.use_nodes = True; nt = w.node_tree; c, x, h, r = (nt.nodes.new("ShaderNode" + k) for k in ("TexCoord", "SeparateXYZ", "MapRange", "ValToRGB")); h.inputs["From Min"].default_value = -1; nt.links.new(c.outputs["Generated"], x.inputs[0]); nt.links.new(x.outputs["Z"], h.inputs[0]); nt.links.new(h.outputs[0], r.inputs[0]); nt.links.new(r.outputs[0], nt.nodes["Background"].inputs[0])
    e = r.color_ramp.elements; e.new(.52); colour = lambda c, k: (*[float(q)*k for q in c], 1); sc.world = w
    for i, (at, c) in enumerate(((.40, colour((.55, .50, .39), 1.25)), (.52, colour(G.EQU, 1.1)), (1., colour(G.SKY, 1.15)))): e[i].position, e[i].color = at, c
    g = bpy.data.meshes.new("Ground"); g.from_pydata([(-70, -70, 0), (70, -70, 0), (70, 70, 0), (-70, 70, 0)], [], [(0, 1, 2, 3)]); m = bpy.data.materials.new("Ground"); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (.105, .098, .058, 1); b.inputs["Roughness"].default_value = 1; b.inputs["Specular IOR Level"].default_value = 0; g.materials.append(m); o = bpy.data.objects.new("Ground", g); o.visible_diffuse = False; add(o)
    y, p = math.radians(yaw), math.radians(pitch); axes = np.array([[math.cos(y), math.sin(y), 0], [-math.sin(y)*math.sin(p), math.cos(y)*math.sin(p), math.cos(p)], [math.sin(y)*math.cos(p), -math.cos(y)*math.cos(p), math.sin(p)]]); q = P @ axes.T; lo, hi = q.min(0), q.max(0); wide, high = (hi-lo)[:2]*1.02 + .06*(hi-lo)[:2].max()
    c = bpy.data.cameras.new("Camera"); c.type = "ORTHO"; c.sensor_fit = "HORIZONTAL"; c.ortho_scale = wide; o = bpy.data.objects.new("Camera", c); o.location = np.array([(lo[0]+hi[0])/2, (lo[1]+hi[1])/2, hi[2]+40]) @ axes; o.rotation_euler = (math.pi/2-p, 0, y); add(o); sc.camera = o; sc.render.resolution_x = int(E("RES", 1500)); sc.render.resolution_y = int(sc.render.resolution_x*high/wide)


if __name__ == "__main__":
    out, names = os.path.abspath(sys.argv[1]) if len(sys.argv) > 2 else "", sys.argv[2:]
    if not out.endswith((".blend", ".png")): sys.exit(__doc__)
    import bpy; bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; yaw, pitch = float(E("YAW", 28)), float(E("PITCH", 20)); right = np.array([math.cos(math.radians(yaw)), math.sin(math.radians(yaw)), 0]); made = []
    with tempfile.TemporaryDirectory() as folder:
        for name in names: skin(name, folder); made.append(model(folder, name)); sc.collection.objects.link(made[-1][0])
        apart = 2.1*max(np.abs(V @ right).max() for _, V in made); at = [right*apart*(i-(len(made)-1)/2) for i in range(len(made))]                                                  # side by side, straight across the view
        for (o, _), q in zip(made, at): o.location = q
        stage(sc, yaw, pitch, np.concatenate([V+q for (_, V), q in zip(made, at)])); r = sc.render; r.engine = "CYCLES"; sc.cycles.samples = int(E("SAMPLES", 24)); sc.cycles.use_denoising = True
        if out.endswith(".blend"):                                                          # opens on the textures, seen through the camera; the view transform stands for the game's own
            sc.view_settings.view_transform = "Khronos PBR Neutral"; sc.view_settings.exposure = -.55; spaces = [s for q in bpy.data.screens for a in q.areas for s in a.spaces if s.type == "VIEW_3D"]
            for s in spaces: s.shading.type = "MATERIAL"; s.shading.use_scene_lights = s.shading.use_scene_world = True; s.region_3d.view_perspective = "CAMERA"
            bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=out, compress=True)
        else:
            r.image_settings.file_format = "OPEN_EXR"; r.filepath = folder + "/view.exr"; bpy.ops.render.render(write_still=True); g = bpy.data.images.load(r.filepath); im = np.empty(g.size[0]*g.size[1]*g.channels, f32); g.pixels.foreach_get(im); im = im.reshape(g.size[1], g.size[0], g.channels)[::-1, :, :3]; cv2.imwrite(out, (G.final(im)*255+.5).astype(np.uint8)[..., ::-1])
    print(out)
