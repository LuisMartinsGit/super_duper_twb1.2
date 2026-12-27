"""Kit for Alanthor's Temple of Ridan and Vault of Almiérra: the Fortress's own parts (heavy5.py), and the few that are built to a larger order here.
The old stones are not made again: they come from the Age 0 building, corner for corner, so a stone never moves when a culture builds on it. Metres, z up, the front looks along -Y."""
import sys, os, json, math, random, subprocess; sys.path[:0] = [p for p in ("<work>/heavy", "<work>/age0", "<work>/shapes") if p not in sys.path]
import numpy as np, bpy, bmesh
import heavy5, kit5, kits2, kit_ol, bkit, fort
from kit5 import *
from al5 import staple, drum_cols, tower_post
from types import SimpleNamespace
raw = SimpleNamespace(**{n: heavy5.O[n] for n in "box bar tube cyl lathe annulus torus frus cloth gear rack tiled_hip tiled_cone pipe lantern".split()})          # the same parts at the size that is asked for
GREY.update(char=.04, whitehot=.95, bonelit=.85, suncr=.7, suncrd=.5, suncrh=.9, suncre=.95, sunray=.9, veilc=.5, veilcd=.3, veilch=.7, veilce=.8, holy=.90, goldc=.6, goldd=.4, goldh=.8, veilm=.50, veild=.30, veilh=.7, vdoor=.15, verdig=.16, oldbr=.12, fdark=.02, crack=.03, water=.10, coinm=.40, trodm=.16)
kits2.LAMP.update(veil=(.16, .85, 1.0), holy=(1.0, .70, .30), bone=(1.0, .90, .72)); HG = "<work>/data_heavy/geo/"

def old(name, want, swap={}):
    """The old stones of an Age 0 building: want(group, piece) says which pieces, swap what they are made of now."""
    fn = HG + f"A_{name}1"
    if not os.path.exists(fn + ".npz"): subprocess.run([sys.executable, "<work>/shapes/scene9.py", name + "1"], cwd="<work>/shapes", check=True, stdout=subprocess.DEVNULL)
    z = np.load(fn + ".npz"); T, U, P = z["T"].astype(float), z["U"].astype(float), z["P"]; g0 = ctx["grp"]
    for i, (mt, nm, g, b, sm) in enumerate(json.load(open(fn + ".json"))["pieces"]):
        if not want(g, nm): continue
        mt = swap.get(mt, mt)
        k = np.flatnonzero(P == i); v = T[k].reshape(-1, 3); q, first, inv = np.unique(np.round(v, 4), axis=0, return_index=True, return_inverse=True); f = [tuple(int(x) for x in t) for t in inv.reshape(-1, 3)]; ok = [len(set(t)) == 3 for t in f]; f = [t for t, o in zip(f, ok) if o]; uv = U[k][np.array(ok)].reshape(-1, 2)
        me = bpy.data.meshes.new(nm); me.from_pydata([tuple(map(float, p)) for p in v[first]], [], f); L = me.uv_layers.new(name="uv"); L.data.foreach_set("uv", uv.astype(np.float32).ravel()) if len(L.data)*2 == uv.size else None; me.materials.append(mat(mt)); me.polygons.foreach_set("use_smooth", [bool(sm)]*len(me.polygons)); group(g); o = bpy.data.objects.new(nm, me); ctx["sub"][g].objects.link(o); o["mat"] = mt; o["uvx"] = 1
    group(g0)

# ── what glows ──
def facet(name, P, m):
    """One flat face that looks the way its corners go round: bkit's obj() would turn a single face as it likes."""
    ob = obj(name, P, [tuple(range(len(P)))], m, 0); want = sum(((V(P[i])).cross(V(P[(i+1) % len(P)])) for i in range(len(P))), V()); ob.data.update()
    if ob.data.polygons[0].normal.dot(want) < 0: ob.data.flip_normals()
    return ob
def crystal(p, d, L, r, seed=0, n=6, tip=.26, foot=.10, belly=.42, name="veilstone", set_=("veilcd", "veilc", "veilch"), turn=0.0, even=.10, shards=False, edge=.042):
    """A great cut crystal: a long point below, a short one above, every face a piece of its own so that each catches the light differently. p = its lower point.
    shards: it can break in three. Each part is closed towards the next one, and its pieces are named after it."""
    R = random.Random(seed*13 + 7); p, d = V(p), V(d).normalized(); s = V((1, 0, 0)) if abs(d.x) < .9 else V((0, 1, 0)); s = (s - d*s.dot(d)).normalized(); q = d.cross(s); aa = [turn + 360*(i + R.uniform(-even, even))/n for i in range(n)]; rr = [r*R.uniform(1-even, 1+even) for _ in range(n)]
    at_ = lambda i, k, z: p + (s*C(aa[i]) + q*Sn(aa[i]))*rr[i]*k + d*z; z1 = [L*belly*(1 + R.uniform(-.07, .07)) for _ in range(n)]; z2 = [L*(1-tip)*(1 + R.uniform(-.05, .05)) for _ in range(n)]; ap = p + d*L; o = R.uniform(0, 1)
    for i in range(n):
        j = (i+1) % n; u = o + i*.37; w = max(.10, (at_(i, 1, 0)-at_(j, 1, 0)).length/1.1); a = set_[(i*2 + seed) % 3]; b = set_[(i*2 + seed + 1) % 3]; e = set_[(i + seed) % 3]
        for nm, P, uv, m in ((name + (" foot" if shards else ""), [at_(i, foot, 0), at_(j, foot, 0), at_(j, 1, z1[j]), at_(i, 1, z1[i])], [(u, .98), (u+w*.2, .98), (u+w, .60), (u, .60)], a), (name + (" middle" if shards else ""), [at_(i, 1, z1[i]), at_(j, 1, z1[j]), at_(j, .86, z2[j]), at_(i, .86, z2[i])], [(u, .60), (u+w, .60), (u+w, .26), (u, .26)], b), (name + " point", [at_(i, .86, z2[i]), at_(j, .86, z2[j]), ap], [(u, .26), (u+w, .26), (u+w/2, .02)], e)):
            ob = facet(nm, P, m); ob["uvx"] = 1; L_ = ob.data.uv_layers.new(name="uv"); vi = [l.vertex_index for l in ob.data.loops]; [L_.data[k].__setattr__("uv", uv[x]) for k, x in enumerate(vi)]
        if shards:
            for nm, k, z, up in ((" foot", 1, z1, 1), (" middle", 1, z1, 0), (" middle", .86, z2, 1), (" point", .86, z2, 0)): facet(name + nm, [at_(i, k, z[i]), at_(j, k, z[j]), p + d*(sum(z)/n)][::1 if up else -1], set_[0])
            for nm, a, b in ((" foot", at_(i, foot, 0), at_(i, 1, z1[i])), (" middle", at_(i, 1, z1[i]), at_(i, .86, z2[i])), (" point", at_(i, .86, z2[i]), ap), (" middle", at_(i, 1, z1[i]), at_(j, 1, z1[j])), (" point", at_(i, .86, z2[i]), at_(j, .86, z2[j]))): raw.bar(a, b, edge, edge, set_[-1], name + nm)          # light along its edges
SUN, VEIL = ("suncrd", "suncr", "suncrh", "suncre"), ("veilcd", "veilc", "veilch", "veilce")
def inlay(a, b, w, z, m="sunray", name="light channel", t=.02):
    """A strip of light let into the paving, from a to b."""
    raw.bar((a[0], a[1], z), (b[0], b[1], z), w, t, m, name)
def inlay_ring(c, r, w, a0, a1, z, m="sunray", n=None, name="light channel", t=.02): return sector(r+w/2, r-w/2, t, at((*c, z)), a0, a1, m, n=n or max(3, round(abs(a1-a0)/9)), name=name, bevel=0)

# ── to a larger order ──
def upward(P, m, name, thick=.06):
    """A flat field that looks up, whichever way its corners go; its thickness lies below."""
    P = [V(p) for p in P]; n = (P[1]-P[0]).cross(P[2]-P[0]); return poly(P if n.z > 0 else P[::-1], m, name, thick)
def order(p, z0, z1, r=.22, n=12, foot=True, bands=(.42, .50), parts=1):
    """The Fortress's red post as a colossal column: stone foot on the ground, black bands between gold rings, a gold cap under the beam."""
    x, y = p; za = z0
    if foot: raw.lathe([(r*1.55, z0), (r*1.55, z0+.14), (r*1.24, z0+.24)], n, (x, y, 0), "stone2", name="post foot", smooth=0); za = z0+.22
    [raw.cyl(r, (z1-za)/parts, (x, y, za + (z1-za)*i/parts), "red", n, name="lacquer post") for i in range(parts)]; [raw.cyl(r*1.18, .10, (x, y, za + (z1-za)*i/parts - .05), "gold", n, name="post ring") for i in range(1, parts)]
    for zz in ((za + bands[0], z1 - bands[1]) if bands else ()): raw.cyl(r*1.07, .20, (x, y, zz-.10), "black", n, name="post band"); raw.cyl(r*1.18, .070, (x, y, zz+.10), "gold", n, name="post ring")
    raw.lathe([(r*1.06, z1-.20), (r*1.42, z1-.06), (r*1.42, z1)], n, (x, y, 0), "gold", name="post cap", smooth=0)
def arc_wall(c, R, t, a0, a1, z0, z1, m, name, n=None): return sector(R, R-t, z1-z0, at((*c, (z0+z1)/2)), a0, a1, m, n=n or max(2, round(abs(a1-a0)/10)), name=name, bevel=0)
def arc_roof(c, a0, a1, n, r0, z0, r1, z1, eave=0, ends=(1, 1), rib=.036, name="tile roof", mid=0, shoe=True):
    """One slope of a curved roof, in n flat fields of black tile from radius r0 up (or down) to r1. The toothed gold edge runs along its lower rim (eave = 0: at r0, 1: at r1)."""
    P = lambda i, r, z: pc(c, a0 + (a1-a0)*i/n, r, z)
    for i in range(n):
        o = poly([P(i, r0, z0), P(i+1, r0, z0), P(i+1, r1, z1), P(i, r1, z1)], "tile", name, .06); o["uvc"] = 1; a, b = (P(i, r0, z0), P(i+1, r0, z0)) if eave == 0 else (P(i, r1, z1), P(i+1, r1, z1)); up = ((P(i, r1, z1)+P(i+1, r1, z1)) - (P(i, r0, z0)+P(i+1, r0, z0)))*(1 if eave == 0 else -1); out = V((-up.x, -up.y, 0)).normalized()
        rack(a + out*.03 + V((0, 0, .03)), b + out*.03 + V((0, 0, .03)))
        for j in range(mid): t = (j+1)/(mid+1); p, q = P(i, r0, z0).lerp(P(i+1, r0, z0), t), P(i, r1, z1).lerp(P(i+1, r1, z1), t); raw.bar(p + V((0, 0, .03)), q + V((0, 0, .03)), rib*2, rib*2, "tilep", "tile rib")
    for i in range(n+1):
        e = i in (0, n); k = 1.9 if e else 1.0
        if e and not ends[0 if i == 0 else 1]: continue
        p, q = (P(i, r0, z0), P(i, r1, z1)) if eave == 0 else (P(i, r1, z1), P(i, r0, z0)); u = (q-p).normalized(); raw.bar(p + V((0, 0, .035)), q + V((0, 0, .035)), rib*2.2*k, rib*2.2*k, "tilep", "verge" if e else "hip rib")
        if shoe: raw.bar(p - u*.04 + V((0, 0, .04)), p + u*(.20 if e else .13) + V((0, 0, .04)), rib*3.0*k, rib*2.9*k, "gold", "hip shoe")
def arc_ridge(c, a0, a1, n, r, z, w=.17, h=.20, ends=(1, 1)):
    P = lambda i: pc(c, a0 + (a1-a0)*i/n, r, z)
    [raw.bar(P(i), P(i+1), w, h, "tilep", "roof ridge") for i in range(n)]
    for i, q in ((0, 0), (n, 1)):
        if ends[q]: d = (P(1)-P(0) if i == 0 else P(n)-P(n-1)).normalized()*(1 if i else -1); raw.bar(P(i) - d*.10, P(i) + d*.12, w*1.55, h*1.45, "gold", "ridge cap")
def arc_rim(c, a0, a1, n, r0, z0, r1, z1, f0=.10, f1=.34, up=.050, name="roof rim"):
    """The owner's colour along a curved eave, as the turrets of the Fortress wear it: a row of enamelled tiles between two shares of the slope."""
    P = lambda i, f: pc(c, a0 + (a1-a0)*i/n, r0 + (r1-r0)*f, z0 + (z1-z0)*f + up)
    for i in range(n): poly([P(i+.03, f0), P(i+.97, f0), P(i+.97, f1), P(i+.03, f1)], "player", name, .045)
def arc_band(c, R, a0, a1, z, h=.20, t=.06, n=None):
    """The player's band round a curved wall, between two gold lines."""
    n = n or max(2, round(abs(a1-a0)/10)); s = sector(R+t, R-.02, h, at((*c, z+h/2)), a0, a1, "player", n=n, name="player band", bevel=0)
    for q in (z-.02, z+h+.02): sector(R+t*1.5, R-.02, .055, at((*c, q)), a0, a1, "gold", n=n, name="band line", bevel=0)
    return s
def chain(a, b, s=.36, w=.19, r=.038, sag=.0, m="gold", name="great chain", n=None):
    """A chain of big flat-sided links, turned by turns."""
    a, b = V(a), V(b); L = (b-a).length; n = n or max(3, round(L/(s*.72))); Pt = lambda t: a.lerp(b, t) - V((0, 0, sag*4*t*(1-t)))
    for i in range(n):
        p, d = Pt((i+.5)/n), (Pt((i+1)/n)-Pt(i/n)); h = d.length*.70; d = d.normalized(); u = V((-d.y, d.x, 0)); u = u.normalized() if u.length > .05 else V((1, 0, 0)); q = d.cross(u); e, f_ = (u, q) if i % 2 else (q, u); k = w/2; ring_ = [(0, h), (k, h*.52), (k, -h*.52), (0, -h), (-k, -h*.52), (-k, h*.52)]; raw.tube([p + d*y + e*x for x, y in ring_ + ring_[:1]], r, m, 5, name, cap=False, smooth=0)
def emitter(p, r=.30, h=.34, m="sunray", nm="light cap", body="dkiron", k="holy", W=10):
    """A cap of iron with a lens of light in it: what holds a stone in the air, and what the light is led to."""
    x, y, z = p; raw.lathe([(r*1.25, 0), (r*1.25, h*.32), (r*1.02, h*.42), (r*1.02, h*.78), (r*1.16, h*.84), (r*1.16, h), (r*.84, h)], 10, p, body, name="cap", smooth=0); raw.lathe([(r*.84, h*.82), (r*.60, h*1.12), (0, h*1.26)], 10, p, m, name=nm, smooth=30); W and lamp((x, y, z+h*1.7), k, W)
def quarters(R, ri, t, T, m, name, teeth=0, depth=.1, n=7):
    """A ring in four quarters, or a gear when teeth > 0 (so many on each quarter): it can break, and nothing that hangs inside it is in its way when it falls."""
    [sector(R, ri, t, T, 90*k, 90*k+90, m, teeth=teeth, depth=depth, n=n, name=name, bevel=0) for k in range(4)]
def sungear(T, R, teeth, depth, t=.14, rim=.20, m="gold", name="sun gear"):
    """A gear whose teeth are the rays of a sun."""
    ang, rad = [], []
    for i in range(teeth): ang += [(i + q)*360/teeth for q in (0, .27, .5, .73)]; rad += [R-depth, R-depth*.86, R, R-depth*.86]
    N, ri = len(ang), R-depth-rim; v = [(q*C(a), q*Sn(a), z) for z in (-t/2, t/2) for q_ in (0, 1) for a, q in zip(ang, rad if q_ == 0 else [ri]*N)]; f = []
    for i in range(N): j = (i+1) % N; o0, i0, o1, i1 = 0, N, 2*N, 3*N; f += [(o1+i, o1+j, i1+j, i1+i), (o0+j, o0+i, i0+i, i0+j), (o0+i, o0+j, o1+j, o1+i), (i0+j, i0+i, i1+i, i1+j)]
    return obj(name, v, f, m, 0, T=T)
