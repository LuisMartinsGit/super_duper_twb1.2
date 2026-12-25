"""Textures and materials that the Age 0 set adds to the fortress library: daub on wattle, woven rods, iron ore, veilstone, a painted shield, ears of grain. Import this before real5."""
import sys, os; sys.path.insert(0, "<work>/shapes")
import numpy as np, cv2, math
import texs3, dump5tex
from tex_fe import noise, samp, UV, S
def poly(a, P, col, al=1.0):
    """A flat patch that wraps round the edges; only the pixels under it are touched."""
    P = np.asarray(P, float); lo, hi = P.min(0), P.max(0)
    for ox in (-S, 0, S):
        for oy in (-S, 0, S):
            x0, y0, x1, y1 = int(max(0, lo[0]+ox-2)), int(max(0, lo[1]+oy-2)), int(min(S, hi[0]+ox+3)), int(min(S, hi[1]+oy+3))
            if x1 <= x0 or y1 <= y0: continue
            m = np.zeros((y1-y0, x1-x0), np.uint8); cv2.fillPoly(m, [np.round((P + [ox-x0, oy-y0])*8).astype(np.int32)], 255, cv2.LINE_AA, 3); w = (m*(al/255.)).astype(np.float32)[..., None]; a[y0:y1, x0:x1] = a[y0:y1, x0:x1]*(1-w) + w*np.array(col, np.float32)
rgb = lambda r, g, b: np.array([b, g, r], np.float32); TD = texs3.TD

def wattle(seed=31):
    """Rods woven round upright stakes, seen square on: over one, under the next. Repeats both ways."""
    R = np.random.default_rng(seed); u, v = UV; nx, ny = 6, 16; a = np.full((S, S, 3), 0, np.float32); a[:] = rgb(40, 28, 18); col = [rgb(142, 106, 68), rgb(120, 88, 56), rgb(160, 122, 80), rgb(104, 76, 50), rgb(132, 98, 66)]
    fine = noise(S, 6, 220, seed, 2); W = noise(S, 4, 9, seed+1, 3); vv = v + .010*(W-.5)
    for j in range(ny):                                                        # each rod is a band whose brightness swells where it passes in front of a stake
        ph = (vv*ny - j) % ny; ph = np.where(ph > ny/2, ph-ny, ph); y = ph - .5; ins = np.abs(y) < .47; s = np.cos(np.pi*(u*nx + j % 2)); prof = np.sqrt(np.clip(1-(y/.47)**2, 0, 1)); k = (.34 + .66*prof)*(.74 + .34*s); c = col[R.integers(len(col))]*R.uniform(.86, 1.12); m = ins[..., None]; a = np.where(m, c*(k*(.86 + .30*fine))[..., None], a)
        x = R.uniform(0, 1); d = np.abs(((u-x+.5) % 1)-.5); q = np.clip(1-d*S/7, 0, 1)*ins*(s < 0); a = a*(1-.75*q[..., None])                # where one rod ends and the next begins
    for i in range(nx):                                                        # the stakes show between the rods that pass behind them
        x = (i+.5)/nx; d = np.abs(((u-x+.5) % 1)-.5)*S; 
        for j in range(ny):
            ph = (vv*ny - j) % ny; ph = np.where(ph > ny/2, ph-ny, ph); beh = np.cos(np.pi*(x*nx + j % 2)) < 0
            if beh: w = np.clip((17-d)/3, 0, 1)*(np.abs(ph-.5) < .5); a = a*(1-w[..., None]) + w[..., None]*rgb(112, 84, 56)*(.62 + .5*np.sqrt(np.clip(1-(d/17)**2, 0, 1)))[..., None]
    return np.clip(a, 0, 255).astype(np.uint8)
def daub(seed=5):
    """Clay and chopped straw smeared over woven rods: hand-wide patches, drying cracks, and a few places where it has come off."""
    R = np.random.default_rng(seed); u, v = UV; n1, n2 = noise(S, 5, 5, seed, 4), noise(S, 13, 9, seed+1, 3); a = np.ones((S, S, 3), np.float32)*rgb(168, 140, 104); a *= (.80 + .22*np.floor(n1*7)/7 + .20*n2)[..., None]
    for _ in range(60):                                                        # sweeps of the hand
        x, y = R.uniform(0, S, 2); L, w, d = R.uniform(90, 210), R.uniform(18, 46), R.normal(0, .35); c, s_ = math.cos(d), math.sin(d); P = [(-L/2, 0), (-L*.3, -w*.5), (L*.3, -w*.45), (L/2, w*.1), (L*.25, w*.5), (-L*.3, w*.42)]; poly(a, [(x+p*c-q*s_, y+p*s_+q*c) for p, q in P], rgb(168, 140, 104)*R.choice([.86, .92, 1.07, 1.12]), .45)
    for _ in range(520): x, y = R.uniform(0, S, 2); d = R.uniform(0, 3.14); L = R.uniform(9, 26); cv2.line(a, (int(x*8), int(y*8)), (int((x+L*math.cos(d))*8), int((y+L*math.sin(d))*8)), [float(q) for q in rgb(206, 174, 116)*R.uniform(.8, 1.05)], int(R.choice([1, 2])), cv2.LINE_AA, 3)
    n = 26; P = R.random((n, 2)); w1, w2 = noise(S, 9, 9, seed+5, 3), noise(S, 9, 9, seed+6, 3); uu, vv = (u + .05*(w1-.5)) % 1, (v + .05*(w2-.5)) % 1; b = np.full((2, S, S), 9., np.float32)
    for i in range(n): dx, dy = np.abs(uu-P[i, 0]), np.abs(vv-P[i, 1]); d = np.hypot(np.minimum(dx, 1-dx), np.minimum(dy, 1-dy)).astype(np.float32); q = d < b[0]; b[1] = np.where(q, b[0], np.minimum(b[1], d)); b[0] = np.where(q, d, b[0])
    g = (b[1]-b[0])*S; open_ = noise(S, 4, 4, seed+9, 2); a *= (1 - .62*np.clip((4.2*np.clip((open_-.36)*4, 0, 1) - g)/2.2, 0, 1))[..., None]
    f = samp(noise(S, 6, 5, seed+12, 3), u + .03*(w1-.5), v + .03*(w2-.5)); t = np.quantile(f, .93); m = np.clip((f-t)*55, 0, 1)[..., None]; rim = np.clip(1-np.abs(f-t+.006)*70, 0, 1)[..., None]; wt = wattle().astype(np.float32); wt = cv2.resize(np.tile(wt, (3, 3, 1)), (S, S), interpolation=cv2.INTER_AREA); a = a*(1-.28*rim); a = a*(1-m) + m*wt*.86
    return np.clip(a, 0, 255).astype(np.uint8)
def ore(seed=12):
    """Rock full of iron: near black, rusty where water has run, and seams of bare grey metal that branch through it."""
    R = np.random.default_rng(seed); a = texs3.rock(seed).astype(np.float32); g = a.mean(2, keepdims=True); a = g*rgb(.70, .60, .55)/1.0; u, v = UV; n1 = noise(S, 6, 4, seed, 4); w = noise(S, 11, 11, seed+2, 3); f = samp(n1, u + .06*(w-.5), v + .10*(w-.5)); t = np.quantile(f, .54); m = np.clip((f-t)*26, 0, 1)*.82; q = np.floor(np.clip((f-t)*16, 0, 2.99)); C = np.stack([rgb(98, 58, 38), rgb(122, 72, 44), rgb(146, 92, 58)]); a = a*(1-m[..., None]) + C[q.astype(int)]*(g/112)*m[..., None]
    s1 = samp(noise(S, 2, 3, seed+20, 2), u + .06*(np.floor(w*9)/9-.5), v + .06*(np.floor(w*9)/9-.5)); d = np.abs(s1-np.quantile(s1, .5)); wd = -.004 + .030*np.clip((noise(S, 4, 4, seed+22, 2)-.44)*4, 0, 1); k = np.clip((wd-d)*160, 0, 1); rim = np.clip((wd+.008-d)*160, 0, 1); a = a*(1-.62*rim[..., None]); fl = noise(S, 40, 40, seed+24, 2); fl = np.floor(fl*7)/7; met = rgb(150, 154, 160)*(.58 + .72*fl)[..., None]; a = a*(1-k[..., None]) + met*k[..., None]
    for _ in range(46):
        x, y = R.uniform(0, S, 2); r = R.uniform(4, 13); an = np.sort(R.uniform(0, 6.283, 5)); poly(a, [(x + r*1.3*math.cos(t_), y + r*.8*math.sin(t_)) for t_ in an], rgb(146, 150, 156)*R.uniform(.62, 1.05), .85)
    return np.clip(a, 0, 255).astype(np.uint8)
def veil(seed=3):
    """The light inside one side of a crystal, from its point (top) to its foot (bottom): pale and full of streaks above, deep and dark where it leaves the rock. Drawn bright; used as light, not as paint. Repeats sideways only."""
    R = np.random.default_rng(seed); u, v = UV; n1, n2 = noise(S, 7, 3, seed, 4, .55), noise(S, 24, 3, seed+1, 3); k = .30 + .55*n1 + .30*(n2-.5); k = np.floor(k*8)/8*.65 + k*.35; g = np.clip(1.10 - 1.02*v**.85, .05, 1.1); k = k*(.30 + .95*g); a = np.zeros((S, S, 3), np.float32); C = [rgb(5, 24, 44), rgb(10, 92, 114), rgb(58, 188, 198), rgb(204, 252, 250)]; q = np.clip(k/.98, 0, .999)*3; i = q.astype(int); f = (q-i)[..., None]; C = np.stack(C); a = C[i]*(1-f) + C[np.minimum(i+1, 3)]*f; a = a.astype(np.float32)
    for _ in range(30): x, y = R.uniform(0, S), R.uniform(0, .75)*S; L, w, d = R.uniform(150, 520), R.uniform(8, 40), R.normal(0, .10); L = min(L, S-y-4); c = a[int(min(S-1, y+L/2)), int(x) % S]; poly(a, [(x-w/2, y), (x+w/2, y+L*.1), (x+w*.3+L*d, y+L), (x-w*.3+L*d, y+L*.92)], c*R.choice([.62, .75, 1.30, 1.55]), .75)
    for _ in range(13): x, y = R.uniform(0, S), R.uniform(0, .55)*S; L, d = R.uniform(160, 460), R.normal(0, .12); poly(a, [(x-1.4, y), (x+1.4, y), (x+1.0+L*d, y+L), (x-1.0+L*d, y+L)], rgb(214, 252, 255), .65)
    return np.clip(a, 0, 255).astype(np.uint8)
def holyc():
    """The Litharchs' crystal: the same light as veilstone, turned to pale gold."""
    a = veil(11).astype(np.float32); k = a.max(2)/255.; C = np.stack([rgb(58, 38, 22), rgb(176, 134, 78), rgb(238, 212, 156), rgb(255, 252, 236)]); q = np.clip(k, 0, .999)*3; i = q.astype(int); f = (q-i)[..., None]; return np.clip(C[i]*(1-f) + C[np.minimum(i+1, 3)]*f, 0, 255).astype(np.uint8)
def bark2():
    """The same bark with less black in it: thick trunks are seen from close by."""
    a = cv2.imread(TD + "bark.png").astype(np.float32); m = a.reshape(-1, 3).mean(0); return np.clip(m + (a-m)*.50, 0, 255).astype(np.uint8)
def trod(seed=6):
    """Earth that many feet have pressed flat: lighter where it is dry, footprints, a few pebbles, chopped straw."""
    R = np.random.default_rng(seed); u, v = UV; n1, n2, n3 = noise(S, 3, 3, seed, 5), noise(S, 11, 11, seed+1, 3), noise(S, 60, 60, seed+2, 2); k = .74 + .34*np.floor(n1*6)/6 + .20*n2 + .10*(n3-.5); a = rgb(120, 96, 70)*k[..., None]; a = a.astype(np.float32)
    for _ in range(46):                                                        # feet, always in pairs of heel and ball
        x, y = R.uniform(0, S, 2); d = R.uniform(0, 6.283); s = R.uniform(.85, 1.1); dx, dy = math.cos(d), math.sin(d); el = lambda cx, cy, rx, ry: [(cx + rx*math.cos(t)*dx - ry*math.sin(t)*dy, cy + rx*math.cos(t)*dy + ry*math.sin(t)*dx) for t in np.linspace(0, 6.283, 10)[:-1]]; al = R.uniform(.25, .5); poly(a, el(x, y, 34*s, 20*s), rgb(82, 64, 46), al); poly(a, el(x-dx*52*s, y-dy*52*s, 20*s, 15*s), rgb(82, 64, 46), al); poly(a, el(x+dx*38*s, y+dy*38*s, 9*s, 19*s), rgb(142, 116, 86), al*.7)
    for _ in range(70): x, y = R.uniform(0, S, 2); r = R.uniform(4, 13); an = np.sort(R.uniform(0, 6.283, 6)); c = rgb(134, 120, 102)*R.uniform(.75, 1.2); poly(a, [(x + r*1.2*math.cos(t)+2, y + r*.9*math.sin(t)+3) for t in an], rgb(58, 44, 32), .6); poly(a, [(x + r*1.2*math.cos(t), y + r*.9*math.sin(t)) for t in an], c, .95)
    for _ in range(150): x, y = R.uniform(0, S, 2); d = R.uniform(0, 3.14); L = R.uniform(14, 44); poly(a, [(x-1.6*math.sin(d), y+1.6*math.cos(d)), (x+1.6*math.sin(d), y-1.6*math.cos(d)), (x+L*math.cos(d), y+L*math.sin(d))], rgb(196, 160, 98)*R.uniform(.7, 1.1), .9)
    return np.clip(a, 0, 255).astype(np.uint8)
def shield0(seed=8):
    """Round shield of split planks, the old builders' rings painted on it by hand. White takes the player's colour."""
    R = np.random.default_rng(seed); u, v = UV; w = noise(S, 5, 90, seed, 3); a = np.full((S, S, 3), 214, np.float32)*(.80 + .34*w.T)[..., None]; r = np.hypot(u-.5, v-.5)*2; x = 0
    while x < S: d = R.uniform(120, 190); a[:, int(x):int(x+d)] *= R.uniform(.84, 1.06); poly(a, [(x-4, 0), (x+4, 0), (x+3, S), (x-5, S)], (38, 40, 46), .85); x += d
    n1 = noise(S, 6, 6, seed+3, 3); an = np.arctan2(v-.5, u-.5); rr = r + .02*np.sin(3*an+1) + .035*(n1-.5); dry = noise(S, 60, 60, seed+4, 2); ink = np.zeros((S, S), np.float32)
    for r0, t in ((.80, .050), (.53, .045), (.28, .040)): ink = np.maximum(ink, np.clip((t-np.abs(rr-r0))*70 + .5, 0, 1))
    ink *= np.where(dry > .62, .45, 1); a = a*(1-.86*ink[..., None]) + 34*.86*ink[..., None]
    for _ in range(26): x, y = R.uniform(60, S-60, 2); d, L, t = R.uniform(0, 3.14), R.uniform(36, 130), R.uniform(2, 6); dx, dy = math.cos(d), math.sin(d); poly(a, [(x, y), (x+dx*L*.5-dy*t, y+dy*L*.5+dx*t), (x+dx*L, y+dy*L), (x+dx*L*.5+dy*t, y+dy*L*.5-dx*t)], (70, 84, 100), .75)
    return np.clip(a, 0, 255).astype(np.uint8)
def ears(seed=4):
    """Ripe grain seen from outside a sheaf: stalks below, heavy ears above. v runs down from the tips."""
    R = np.random.default_rng(seed); u, v = UV; a = np.ones((S, S, 3), np.float32)*rgb(136, 98, 46); a *= (.74 + .44*noise(S, 90, 3, seed, 2))[..., None]
    for i in range(900): x, y = R.uniform(0, S), R.uniform(.30, .72)*S; d = R.normal(0, .06); c = rgb(208, 164, 92)*R.uniform(.70, 1.12); cv2.line(a, (int(x*8), int(y*8)), (int((x+d*(S-y))*8), S*8), [float(q) for q in c], int(R.choice([2, 3, 4])), cv2.LINE_AA, 3)
    for i in range(420):
        x, y = R.uniform(0, S), R.uniform(-.02, .50)*S; d = R.normal(0, .16); c = rgb(226, 182, 98)*R.uniform(.72, 1.14)
        for k in range(7):
            t = k*13; X, Y = x + d*t, y + t
            for g in (-1, 1): poly(a, [(X, Y), (X+g*11, Y+3), (X+g*8, Y+15), (X, Y+13)], c*(1.0 if g < 0 else .84), .95)
        cv2.line(a, (int(x*8), int(y*8)), (int((x-d*30)*8), int((y-34)*8)), [float(q) for q in rgb(232, 200, 130)], 1, cv2.LINE_AA, 3)
    return np.clip(a, 0, 255).astype(np.uint8)
PROC = dict(daub=daub, wattle=wattle, ore=ore, veil=veil, shield0=shield0, ears=ears, bark2=bark2, trod=trod, holyc=holyc)
SRC0 = dict(daub=("", None, (2.2, 1.9)), wattle=("", None, (.95, .66)), ore=("", None, (2.2, 2.2)), veil=("", None, (1.1, 1.6)), shield0=("", None, (1, 1)), ears=("", None, (.85, 1)), bark2=("", None, (1.15, .62)), trod=("", None, (2.6, 2.6)), holyc=("", None, (1.1, 1.6)))
def make(only=None):
    for n, f in PROC.items():
        if (only and n in only) or not os.path.exists(TD + n + ".png"): cv2.imwrite(TD + n + ".png", f())
make()
texs3.SRC.update(SRC0); texs3.NAMES[:] = list(texs3.SRC); texs3.IX.update({n: i for i, n in enumerate(texs3.NAMES)}); texs3.METRES = np.array([texs3.SRC[n][2] for n in texs3.NAMES], np.float32)
TEX0 = dict(daubm="daub", wattlem="wattle", orem="ore", oredm="ore", crag="rock", veilm="veil", veild="veil", pshield0="shield0", alinen="cloth0", grainm="ears", asack="cloth0", alogd="bark", awicker="wattle", vdoor="rock", atrunk="wood", atrunkd="wood", blog="bark2", blogd="bark2", trodm="trod", soilm="trod", rustm="trod", ashsoil="trod", ringsand="trod", veilh="veil", goldc="holyc", goldd="holyc", goldh="holyc")
dump5tex.TEX.update(TEX0); dump5tex.SC.update({n: SRC0[n][2] for n in SRC0})
def into(mod): mod.TEX.update(TEX0); mod.SC.update({n: SRC0[n][2] for n in SRC0})
if __name__ == "__main__":
    make(PROC); q = lambda a, t=1: cv2.resize(np.tile(a, (t, t, 1)), (470, 470), interpolation=cv2.INTER_AREA); L = [cv2.imread(TD + n + ".png") for n in PROC]; cv2.imwrite("/tmp/tx0.png", np.concatenate([np.concatenate([q(L[0]), q(L[1]), q(L[2])], 1), np.concatenate([q(L[3]), q(L[4]), q(L[5])], 1)], 0))
