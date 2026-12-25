"""New textures for Runai, drawn in the flat manner of the game's packs: glazed tiles, brocade silk, balloon cloth, banner, hammered silver, glowing sand, lit lattice. The walls and carpets are the game's own pictures."""
import numpy as np, cv2, math
from tex_fe import noise, samp, UV, rep, poly, ramp, g2s, S
star = lambda cx, cy, r, k=.765, n=8, a0=0.0: [(cx + (r if i % 2 == 0 else r*k)*math.cos(math.radians(a0 + i*180/n)), cy + (r if i % 2 == 0 else r*k)*math.sin(math.radians(a0 + i*180/n))) for i in range(2*n)]
def shade_(a, k): return np.clip(a, 0, 255).astype(np.uint8) if k is None else np.clip(a*k[..., None], 0, 255).astype(np.uint8)
def tilew(seed=5):
    """Glazed mosaic: eight-pointed stars and crosses, every piece its own shade, pale joints, a few chips where the glaze has gone. 4 x 4 stars a repeat."""
    R = np.random.default_rng(seed); G = (150, 176, 190); a = np.full((S, S, 3), G, np.float32); n = 4; c = S/n; teal = [(128, 132, 24), (142, 148, 32), (112, 118, 18), (150, 160, 44), (122, 140, 40)]; purp = [(104, 38, 78), (118, 46, 90), (92, 32, 66)]; cream = [(168, 200, 216), (154, 188, 206), (176, 208, 224)]
    for i in range(n):
        for j in range(n):
            x, y = (i+.5)*c, (j+.5)*c; q = c*.5
            P = [(x + c/2 + dx, y + c/2 + dy) for dx, dy in ((-.085*c, -.36*c), (0, -.445*c), (.085*c, -.36*c), (.10*c, -.10*c), (.36*c, -.085*c), (.445*c, 0), (.36*c, .085*c), (.10*c, .10*c), (.085*c, .36*c), (0, .445*c), (-.085*c, .36*c), (-.10*c, .10*c), (-.36*c, .085*c), (-.445*c, 0), (-.36*c, -.085*c), (-.10*c, -.10*c))]; poly(a, P, np.array(teal[R.integers(5)])*R.uniform(.86, 1.12)); poly(a, star(x + c/2, y + c/2, c*.085, .7), cream[R.integers(3)])
            poly(a, star(x, y, c*.425, .765, 8, 22.5), np.array(cream[R.integers(3)])*R.uniform(.92, 1.03)); poly(a, star(x, y, c*.365, .765, 8, 22.5), np.array(purp[R.integers(3)] if (i+j) % 2 else teal[R.integers(5)])*R.uniform(.85, 1.15)); poly(a, star(x, y, c*.205, .60, 8, 0), cream[R.integers(3)]); poly(a, star(x, y, c*.105, .8, 4, 0), np.array(teal[R.integers(5)] if (i+j) % 2 else purp[R.integers(3)]))
    for _ in range(26): x, y = R.uniform(0, S, 2); r = R.uniform(8, 30); q = np.sort(R.uniform(0, 6.28, 6)); poly(a, np.stack([x + r*np.cos(q)*1.3, y + r*np.sin(q)], 1), (112, 150, 176), .9)
    return shade_(a, .90 + .18*noise(S, 5, 5, seed+1, 3))
def silkr(seed=7):
    """Brocade silk, near white so that a colour can be laid on it: soft folds along v, a fine weave, a woven border band across it once a repeat."""
    u, v = UV; w = u + .035*np.sin(2*np.pi*v) + .02*np.sin(2*np.pi*(2*v + .3)); fold = .5 + .5*np.sin(2*np.pi*4*w + 1.2*np.sin(2*np.pi*3*u)); k = .80 + .15*fold + .05*noise(S, 3, 9, seed, 3); k *= .985 + .015*np.sign(np.sin(2*np.pi*160*u)); a = np.full((S, S, 3), 228, np.float32)*k[..., None]
    def band(y0, h, val, al): poly(a, [(0, y0*S), (S, y0*S), (S, (y0+h)*S), (0, (y0+h)*S)], (val,)*3, al)
    band(.070, .012, 255, .55); band(.205, .012, 255, .55)
    for i in range(8): x = (i+.5)*S/8; poly(a, star(x, .144*S, S*.050, .62, 4, 0), (255,)*3, .60); poly(a, star(x + S/16, .144*S, S*.020, .62, 4, 0), (255,)*3, .55)
    for i in range(16): x = (i+.5)*S/16; poly(a, [(x - S/40, .245*S), (x + S/40, .245*S), (x, .285*S)], (255,)*3, .45)
    for j in range(3):                                                         # small sprigs scattered over the field
        for i in range(4): x, y = (i + .5*(j % 2) + .25)*S/4, (.42 + .20*j)*S; poly(a, star(x, y, S*.030, .45, 4, 45), (255,)*3, .34); poly(a, star(x, y, S*.013, .8, 4, 0), (150,)*3, .5)
    return shade_(a, None)
def gore(seed=11):
    """Cloth of one balloon field, near white so that it takes the player's colour. Upper half: a plain field, sewn along its sides, a patch or two. Lower half: a woven field with a star and two bands."""
    R = np.random.default_rng(seed); u, v = UV; k = .84 + .16*np.sin(np.pi*u)**.6 + .08*(noise(S, 3, 6, seed, 4)-.5); a = np.full((S, S, 3), 214, np.float32)*k[..., None]
    P = lambda x0, y0, x1, y1: [(x0*S, y0*S), (x1*S, y0*S), (x1*S, y1*S), (x0*S, y1*S)]
    for y in (.17, .33): poly(a, P(0, y-.004, 1, y+.004), (96,)*3, .55); [poly(a, P(x/16+.012, y+.007, x/16+.040, y+.013), (110,)*3, .45) for x in range(16)]
    for x, y, w, h in ((.58, .20, .24, .09), (.14, .37, .20, .08)): poly(a, P(x, y, x+w, y+h), (255,)*3, .22); [poly(a, P(x + w*q, y-.004, x + w*q + .012, y+.005), (96,)*3, .6) for q in np.linspace(0, .92, 7)]
    c = (.5*S, .75*S); q = lambda r, k_, n=8, a0=0: [(c[0] + (x-c[0])*1.0, c[1] + (y-c[1])*.62) for x, y in star(c[0], c[1], r*S, k_, n, a0)]
    [poly(a, P(0, y, 1, y+h), (255,)*3, .90) for y, h in ((.535, .022), (.943, .022))]; [poly(a, P(0, y, 1, y+.008), (84,)*3, .5) for y in (.569, .924)]
    poly(a, q(.36, .70), (255,)*3, .92); poly(a, q(.255, .72, 8, 22.5), (118,)*3, .92); poly(a, q(.150, .55), (255,)*3, .92)
    for x in (0, 1): [poly(a, [(x*S, y0*S), ((x + (.13 if x == 0 else -.13))*S, (y0+.05)*S), (x*S, (y0+.10)*S)], (255,)*3, .80) for y0 in (.60, .70, .80)]
    for x0, x1 in ((0, .014), (.986, 1)): poly(a, P(x0, 0, x1, 1), (70,)*3, .7)
    return shade_(a, None)
def bannerr():
    """Caravan banner: a lifted sun over dunes inside an eight-pointed star, a zigzag hem. White takes the player's colour. 1 wide, 2 tall."""
    h, w = 2048, 1024; a = np.full((h, w), 226, np.float32); u, v = np.meshgrid(np.arange(w)/w, np.arange(h)/h); a *= .92 + .10*samp(noise(S, 6, 3, 31, 3), u, v) + .03*np.sin(u*26*np.pi)
    def F(P, val, al=1.0): m = np.zeros((h, w), np.uint8); cv2.fillPoly(m, [np.round(np.asarray(P, float)*8).astype(np.int32)], 255, cv2.LINE_AA, 3); q = m/255.*al; a[:] = a*(1-q) + q*val
    D_, L_ = 40, 255; cx, cy = w/2, 700; F(star(cx, cy, 390, .765, 8, 22.5), D_); F(star(cx, cy, 335, .765, 8, 22.5), 226); ring = lambda r, a0=0, a1=360, n=48: [(cx + r*math.cos(math.radians(a0 + (a1-a0)*i/n)), cy-50 + r*math.sin(math.radians(a0 + (a1-a0)*i/n))) for i in range(n+1)]
    F(ring(92), D_); [F([(cx + r0*math.cos(t-w0), cy-50 + r0*math.sin(t-w0)), (cx + r1*math.cos(t), cy-50 + r1*math.sin(t)), (cx + r0*math.cos(t+w0), cy-50 + r0*math.sin(t+w0))], D_) for i in range(12) for t, w0, r0, r1 in ((math.radians(i*30), .10, 112, 190 if i % 2 else 158),)]
    for y, d in ((150, 46), (212, 40)): F([(cx-250+(y-150)*.5, cy+y), (cx-110, cy+y-d), (cx+10, cy+y+8), (cx+130, cy+y-d), (cx+250-(y-150)*.5, cy+y), (cx+200-(y-150)*.5, cy+y+34), (cx+120, cy+y-d+40), (cx+10, cy+y+44), (cx-110, cy+y-d+40), (cx-200+(y-150)*.5, cy+y+34)], D_)
    for y in (1250, 1700): F([(0, y), (w, y), (w, y+30), (0, y+30)], D_)
    for i in range(6): x = (i+.5)*w/6; F([(x-w/12, 1310), (x+w/12, 1310), (x, 1470)], D_); F([(x-w/12, 1670), (x+w/12, 1670), (x, 1510)], D_, .55)
    for x in (0, w-40): F([(x, 0), (x+40, 0), (x+40, h), (x, h)], 66)
    return np.repeat(np.clip(cv2.resize(a, (S, S), interpolation=cv2.INTER_AREA), 0, 255)[..., None], 3, 2).astype(np.uint8)
def hsilver(seed=17):
    """Hammered silver sheet: small flat dents, a riveted seam across, a little tarnish. Near white."""
    R = np.random.default_rng(seed); a = np.full((S, S, 3), 222, np.float32)
    for _ in range(520): x, y = R.uniform(0, S, 2); r = R.uniform(16, 38); q = np.sort(R.uniform(0, 6.28, 7)); poly(a, np.stack([x + r*np.cos(q), y + r*np.sin(q)], 1), (255,)*3 if R.random() < .5 else (188,)*3, .20)
    for y in (0, .5): poly(a, [(0, y*S-4), (S, y*S-4), (S, y*S+4), (0, y*S+4)], (96, 90, 84), .8); [poly(a, star(x*S/12 + 20, y*S + 22, 7, .92, 6), (250,)*3, .8) for x in range(12)]
    t = np.clip(noise(S, 4, 4, seed+2, 4)*2.4 - 1.35, 0, 1)[..., None]; a = a*(1 - t*.40) + t*.40*np.array([92, 98, 104]); return shade_(a, None)
def sandg(seed=23):
    """Sand that glows: grains drawn out along v in fine threads, white-hot where they crowd together, dark amber between. Brightness is the light it gives."""
    R = np.random.default_rng(seed); u, v = UV; w = u + .035*np.sin(2*np.pi*(v + .4*np.sin(2*np.pi*u))); f = samp(noise(S, 9, 2, seed, 3, .6), w, v); h = samp(noise(S, 44, 4, seed+1, 3, .65), w, v); m = np.clip((.55*f + .45*h - .33)*2.5, 0, 1)**1.35; gr = R.random((S//3+1, S//3+1)); gr = cv2.resize((gr > .955).astype(np.float32), (S, S), interpolation=cv2.INTER_NEAREST); gr = cv2.GaussianBlur(gr, (0, 0), .9); m = np.clip(m*.88 + .60*gr*np.clip(f*1.7-.2, 0, 1), 0, 1)
    c = ramp(m, [(0, (.110, .026, .002)), (.28, (.36, .110, .010)), (.58, (.80, .33, .042)), (.82, (1.0, .62, .16)), (1, (1.0, .86, .46))]); return np.clip(g2s(c)*255, 0, 255).astype(np.uint8)[..., ::-1]
def jali(seed=29):
    """Pierced screen with lamp light behind it: stone lattice of stars, glowing holes. 3 x 3 stars a repeat."""
    R = np.random.default_rng(seed); lat = np.array([24, 40, 58], np.float32); a = np.full((S, S, 3), lat, np.float32); n = 3; c = S/n; glow = lambda k: np.array([70, 176, 255])*k
    for i in range(n):
        for j in range(n):
            x, y = (i+.5)*c, (j+.5)*c; poly(a, star(x, y, c*.30, .60, 8, 0), glow(R.uniform(.86, 1.0))); poly(a, star(x, y, c*.115, .80, 8, 22.5), lat*1.1)
            for k in range(8): t = math.radians(45*k + 22.5); d, q = np.array([math.cos(t), math.sin(t)]), np.array([-math.sin(t), math.cos(t)]); o = np.array([x, y]); poly(a, [o + d*c*.255, o + d*c*.33 + q*c*.062, o + d*c*.41, o + d*c*.33 - q*c*.062], glow(R.uniform(.74, .95)))
            poly(a, star(x + c/2, y + c/2, c*.155, .66, 4, 0), glow(R.uniform(.80, .98)))
    return shade_(a, None)
PROC = dict(tilew=tilew, silkr=silkr, gore=gore, bannerr=bannerr, hsilver=hsilver, sandg=sandg, jali=jali)
