"""What the three Age 0 resource buildings share. Each stands over one of the game's resource nodes (ResourceNodeVisual.cs draws them, sixteen of a kind), and the node stays to be seen under it,
so nothing here lays a yard over its ground, and what stands on the ground keeps to the places the nodes leave free: the middle for supplies, the four corners for iron and veilstone."""
from kit0 import *
GREY.update(veilc=.5, veilcd=.3, veilch=.7)
def hollow0(h=2, deep=1.75, seed=0, L=1.05, H=.56, t=.36, inset=.05):
    """Courses of old stones into the ground, for slopes, as base() lays them, but open in the middle: the node's own ground stays in sight."""
    group("Underground base"); R = random.Random(seed*3 + 9); n = max(2, round((deep-.04)/H)); q = (deep-.04)/n
    for j in range(n):
        z = -.04 - q*(j+1)
        for i, ((dx, dy), rz) in enumerate((((0, -1), 0), ((1, 0), 90), ((0, 1), 180), ((-1, 0), 270))):
            u0, u1 = (-h+inset, h-inset-t) if j % 2 else (-h+inset+t, h-inset); k = max(1, round((u1-u0)/L)); us = [u0] + [u0 + (u1-u0)*(e + R.uniform(-.15, .15))/k for e in range(1, k)] + [u1]; tv, ov = V((-dy, dx, 0)), V((dx, dy, 0))
            for e in range(k): c = ov*(h-inset-t/2) + tv*(us[e]+us[e+1])/2; fit(us[e+1]-us[e]-.015, t, q-.012, (c.x, c.y, z), seed*300 + 900 + j*40 + i*10 + e, "mega", "base stone", rz, chips=0, worn=.03, wear=.018, rough=.008, taper=1.0)
def lumps0(name, C_, m, n=7, flat=.85):
    """Many round things as one piece: C_ = (x, y, z, r) of each."""
    v, f = [], []; R = random.Random(len(C_)*7 + 1); prof = ((.0, -.92*flat), (.78, -.50*flat), (1.0, .06), (.74, .58*flat), (.0, .90*flat))
    for x, y, z, r in C_:
        a0 = R.uniform(0, 360); k = len(v); v += [V((x + r*q*C(a0 + 360*i/n), y + r*q*Sn(a0 + 360*i/n), z + r*h)) for q, h in prof[1:4] for i in range(n)] + [V((x, y, z + r*prof[0][1])), V((x, y, z + r*prof[4][1]))]
        f += [(k+j*n+i, k+j*n+(i+1) % n, k+(j+1)*n+(i+1) % n, k+(j+1)*n+i) for j in range(2) for i in range(n)] + [(k+(i+1) % n, k+i, k+3*n) for i in range(n)] + [(k+2*n+i, k+2*n+(i+1) % n, k+3*n+1) for i in range(n)]
    return obj(name, v, f, m, 60)
def tub0(p, r=.26, h=.32, heap=(), seed=0, ears=2, m="awicker"):
    """Big woven basket, heaped: heap = (material, how many, how big) from below upwards. ears: rope handles."""
    x, y, z = p; R = random.Random(seed*5 + 1); lathe([(r*.70, 0), (r*.93, h*.42), (r*1.0, h*.90), (r*1.0, h), (r*.86, h), (r*.80, h*.70), (0, h*.66)], 10, p, m, name="basket", smooth=0); [torus((x, y, z+h*q), r*k, .017, None, "aplankd", 10, 4, name="basket rim") for q, k in ((.97, .97), (.42, .92))]
    top = 0
    for mm, n, s in heap:
        P = []
        for i in range(n):
            a = 360*(i + R.uniform(-.2, .2))/max(1, n-1); q = 0 if i == n-1 else r*.56; P.append((x + q*C(a), y + q*Sn(a), z + h*.90 + top + (s*.75 if i == n-1 else 0), s*R.uniform(.88, 1.12)))
        lumps0("basket fill", P, mm); top += s*.55
def bunch0(p, L=.42, m="maize", n=6, r=.052, seed=0, leaves="leek"):
    """What was picked, tied by its stalks and hung up to dry: p = where it hangs from."""
    R = random.Random(seed*7 + 3); x, y, z = p; q = z - .10; v, f, k = [], [], 5; tube([V((x, y, z)), V((x, y, q-.02))], .013, "arope", 4, "rope", cap=False, smooth=0)
    for i in range(n):
        a = 360*i/(n-1) + R.uniform(-12, 12); o = 0 if i == n-1 else 1; l = L*R.uniform(.82, 1.06)*(1.08 if not o else 1); d = V((C(a)*.30*o, Sn(a)*.30*o, -1)).normalized(); b = V((x + .022*C(a)*o, y + .022*Sn(a)*o, q)); s = side_of(d); t = d.cross(s); u = len(v)
        for e, w in ((.16, .55), (.38, 1.0), (.72, .92), (.94, .45)): v += [b + d*l*e + (s*C(72*j) + t*Sn(72*j))*r*w for j in range(k)]
        v += [b + d*l*.10, b + d*l]; f += [(u+j*k+g, u+j*k+(g+1) % k, u+(j+1)*k+(g+1) % k, u+(j+1)*k+g) for j in range(3) for g in range(k)] + [(u+(g+1) % k, u+g, u+4*k) for g in range(k)] + [(u+3*k+g, u+3*k+(g+1) % k, u+4*k+1) for g in range(k)]
    vol = sum(v[g[0]].dot(v[g[1]].cross(v[g[2]])) for g in f); f = f if vol > 0 else [g[::-1] for g in f]; obj("hung harvest", v, f, m, 40); lathe([(.035, 0), (.075, -.05), (.055, -.13), (.0, -.13)][::-1], 7, (x, y, q+.03), leaves, name="harvest tie", smooth=0)
def cut0(p, d, L, r, seed=0): crystal0(p, d, L, r, seed, "veilc", set_=("veilcd", "veilc", "veilch"))      # veilstone that has been cut: the colours of the great crystals in Alanthor's Temple and Vault
def slung0(w, d, h, p, top, seed=0, rz=0):
    """A great old stone in a rope harness: p = the middle of its foot, top = where the ropes meet."""
    oldstone(w, d, h, p, seed, rz, chips=3, worn=.12, taper=.90, name="great stone"); T = at(p, rz=rz); q = lambda x, y, z: T @ V((x, y, z)); e = .022; t = V(top)
    for a, b, s in ((w, d, 0), (d, w, 1)):                                              # one loop each way round it, and up from the four places where they leave its top
        u = lambda y, z: q(0, y, z) if not s else q(y, 0, z); g = b/2
        tube([u(-g*.90-e+.10, h+e*.4), u(-g*.90-e, h-.13), u(-g-e, .12), u(-g+.10, -e), u(g-.10, -e), u(g+e, .12), u(g*.90+e, h-.13), u(g*.90+e-.10, h+e*.4)], .024, "arope", 5, "stone rope", cap=False, smooth=0); [tube([u(k*(g*.90+e-.10), h+e*.4), t], .024, "arope", 5, "stone rope", cap=False, smooth=0) for k in (-1, 1)]
def pegged0(a, b, n=6, r=.095, w=.23, side=(1, 0, 0)):
    """A trunk with pegs through it to climb by."""
    a, b = V(a), V(b); trunk(a, b, r, r*.82, 8, "blog", "climbing trunk", (0, 1)); s = V(side).normalized(); [log(a.lerp(b, (i+.7)/(n+.35)) - s*w, a.lerp(b, (i+.7)/(n+.35)) + s*w, .027, .024, 5, "apole", "climbing peg") for i in range(n)]
