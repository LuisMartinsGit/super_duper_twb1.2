"""Every piece of the interface in the four looks: same places, same meaning, other hands.
al: an instrument of drawn brass   ag: hide, cord and scratched stone   fe: forged steel with a plait   ru: silver, repaired with gold
python look.py <look> [piece ...]"""
from geo import *
import sys, json
F = np.float32
# ── stuffs only some looks use ──
mat("hide", "#120e0b", "#1b130d", "#080503", metal=0., rough=.80, grain=.10, scratch=.05, patk=.55, wear=.2, spec=.30); mat("hided", "#0c0907", "#0e0a07", "#050302", metal=0., rough=.85, grain=.06, scratch=.02, patk=.4, wear=.1, spec=.22)
mat("raw", "#2a2018", "#8a6a48", "#2a1a0e", metal=0., rough=.62, grain=.14, scratch=.12, patk=.9, wear=.55, spec=.45); mat("rawd", "#1d1610", "#58422c", "#1a1008", metal=0., rough=.72, grain=.14, scratch=.10, patk=.9, wear=.35, spec=.35); mat("cord", "#221a12", "#a08258", "#2b1c0f", metal=0., rough=.7, grain=.10, scratch=.03, patk=.9, wear=.3, spec=.35)
mat("scr", "#15120f", "#84765f", "#3a2f22", metal=0., rough=.85, grain=.10, scratch=.05, patk=.7, wear=.1, spec=.2); mat("pig", "#141414", "#ffffff", "#5a5a5a", metal=0., rough=.8, grain=.10, scratch=.04, patk=.55, wear=.1, spec=.22); mat("bonel", "#3a3630", "#d9c9a8", "#4a3a28", metal=0., rough=.42, grain=.06, scratch=.06, patk=.8, wear=.4, spec=.7)
mat("oxb", "#0f0c0c", "#170b0b", "#060303", metal=0., rough=.48, grain=.02, scratch=.05, patk=.35, wear=.15, spec=.50); mat("oxd", "#0a0808", "#0c0606", "#030101", metal=0., rough=.55, grain=.02, scratch=.03, patk=.3, wear=.1, spec=.38); mat("steelb", "#c2c4c8", pat="#141213", rough=.24, grain=.05, scratch=.10, patk=.7, wear=.6); mat("steeld", "#5d5d62", pat="#0a0909", rough=.42, grain=.08, scratch=.12, patk=.95, wear=.7)
mat("ind", "#0d0c16", "#0f0c24", "#04030c", metal=0., rough=.34, grain=.008, scratch=.01, patk=.25, wear=.1, spec=.62); mat("indd", "#090811", "#090716", "#030208", metal=0., rough=.46, grain=.008, scratch=.01, patk=.2, wear=.1, spec=.42)

mat("copper", "#d08a58", pat="#1c0d07", rough=.26, grain=.04, scratch=.06, patk=.6, wear=.45)

class Q(R):
    """A sheet that also remembers where the player's colour lies: it leaves as a layer of its own, white, to be tinted in the game."""
    def __init__(s, *a, **k): super().__init__(*a, **k); s.pl = np.zeros((s.H, s.W), F)
    def out(s, name, split=True, **k):
        im = s.done(None, **k); n = im.shape[1], im.shape[0]
        if split and s.pl.max() > 0:
            p = np.clip(cv2.resize(s.pl, n, interpolation=cv2.INTER_AREA), 0, 1); c = im.copy(); c[..., 3] = (p*im[..., 3]).astype(np.uint8); g = c[..., :3].max(-1, keepdims=True); c[..., :3] = np.clip(g.astype(F)*1.12, 0, 255).astype(np.uint8); save(name+"_pl", c); q = p[..., None]; im = im.astype(F); im[..., :3] = im[..., :3]*(1-q) + im[..., :3]*q*.30; im = im.astype(np.uint8)
        save(name, im); return im
def save(name, im): os.makedirs(os.path.dirname(OUT+name), exist_ok=True); cv2.imwrite(OUT+name+".png", cv2.cvtColor(im, cv2.COLOR_RGBA2BGRA), [cv2.IMWRITE_PNG_COMPRESSION, 4])
def nz(r, px, seed=1):
    """Smooth noise in 0..1, its lumps px wide."""
    g = np.random.default_rng(seed); a = g.random((int(r.h/px)+4, int(r.w/px)+4)).astype(F); b = cv2.resize(a, (r.W, r.H), interpolation=cv2.INTER_CUBIC); return np.clip(b, 0, 1)
def ragged(r, k, amp, px=7, seed=3):
    """An edge nobody drew with a ruler."""
    X, Y = np.meshgrid(np.arange(r.W, dtype=F), np.arange(r.H, dtype=F)); a = amp*r.p; dx = ((nz(r, px, seed)-.5)*2 + (nz(r, px*.38, seed+7)-.5)*.9)*a; dy = ((nz(r, px, seed+1)-.5)*2 + (nz(r, px*.38, seed+9)-.5)*.9)*a; return cv2.remap(k, X+dx, Y+dy, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
def band(D, k, a, b): return ((D > a) & (D <= b) & (k > .5)).astype(F)
def along(r, D):
    """How far along the edge a point lies: x where the edge runs across, y where it runs up."""
    X, Y = r.grid(); s = cv2.GaussianBlur(D, (0, 0), 2*r.p); gx = np.abs(cv2.Sobel(s, cv2.CV_32F, 1, 0)); gy = np.abs(cv2.Sobel(s, cv2.CV_32F, 0, 1)); return np.where(gy >= gx, X, Y)
def rrect(r, x, y, w, h, q): return r.mask(lambda c: (c.new_path(), c.arc(x+w-q, y+h-q, q, 0, math.pi/2), c.arc(x+q, y+h-q, q, math.pi/2, math.pi), c.arc(x+q, y+q, q, math.pi, 1.5*math.pi), c.arc(x+w-q, y+q, q, 1.5*math.pi, 2*math.pi), c.close_path(), c.fill()))
def scoop(r, x, y, w, h, q): return r.mask(lambda c: (c.new_path(), c.move_to(x+q, y), c.line_to(x+w-q, y), c.arc_negative(x+w, y, q, math.pi, math.pi/2), c.line_to(x+w, y+h-q), c.arc_negative(x+w, y+h, q, 1.5*math.pi, math.pi), c.line_to(x+q, y+h), c.arc_negative(x, y+h, q, 0, -math.pi/2), c.line_to(x, y+q), c.arc_negative(x, y, q, math.pi/2, 0), c.close_path(), c.fill()))
def chamf(x, y, w, h, c, d=None): d = c if d is None else d; return [(x+d, y), (x+w-c, y), (x+w, y+c), (x+w, y+h-d), (x+w-d, y+h), (x+c, y+h), (x, y+h-c), (x, y+d)]
def disc(r, x, y, q): return r.mask(lambda c: (c.arc(x, y, q, 0, 7), c.fill()))
def strokes(r, ls, dots=()):
    """Many strokes with one pen: ls = [(points, width)], dots = [(x, y, r)]."""
    def f(c):
        c.set_line_cap(cairo.LINE_CAP_ROUND); c.set_line_join(cairo.LINE_JOIN_ROUND)
        for p, w in ls: c.set_line_width(w); c.new_path(); c.move_to(*p[0]); [c.line_to(*q) for q in p[1:]]; c.stroke()
        for x, y, q in dots: c.new_path(); c.arc(x, y, q, 0, 7); c.fill()
    return r.mask(f)

class Look:
    """Alanthor, and what the others change."""
    k = "al"; FI, FD = "lacq", "lacqd"; E, ED, EL, EN = "brass", "brassd", "gold", "enam"; SEG = ("silver", "silverd"); LIGHT = "#58c8ff"; GEM = ("#2f9fe0", "#c8f2ff"); HOT = "#ffc860"; SWON = "#f0b443"; SEGLIT = "#bcd3e6"; STEP = "gold"; LIFT, POW = 9, 2.7; PER = 4.4; THIN = .955
    ## the edge
    def top(s, x0, x1, y, lift=None, n=36): L = s.LIFT if lift is None else lift; return [(x0+(x1-x0)*i/n, y + L*s.rise(abs(2*i/n-1))) for i in range(n+1)]
    def rise(s, t): return t**s.POW
    def shape(s, r, k): return k
    def enam(s, r, m, z=.2, bw=.5, bh=.3): r.lay(m, s.EN, z, bw, bh, col="#ffffff"); r.pl = np.maximum(r.pl, m)
    def trim(s, r, k, D, U=None, pl=True, deep=True):
        """The edge every panel wears; the line between its two mouldings is the player's."""
        b = lambda a, c: band(D, k, a, c); r.lay(b(0, 2.3), "brass", .35, 1.15, 1.25); (s.enam(r, b(2.3, 4.0)) if pl else None); r.lay(b(4.0, 4.9) if pl else b(3.4, 4.0), "brassd", .3, .45, .5)
        if deep: U = along(r, D) if U is None else U; r.lay(b(8.2, 8.8), "brassd", .06, .3, .28); r.lay(b(4.9, 6.6)*(np.mod(U, s.PER) < 2.0), "brassd", .06, .5, .42)
    def field(s, r, k, z=0): r.lay(k, s.FI, z, 1, .1)
    def pattern(s, r, k, D, cx, cy, far=170, st=1.0, seed=0):
        """The engine-turned face of a watch, only just there."""
        X, Y = r.grid(); q = np.hypot(X-cx, Y-cy); t = np.arctan2(Y-cy, X-cx); g = np.sin(q + 1.6*np.sin(t*16)); l = np.clip((g-.74)/.26, 0, 1)*(k > .5)*(D > 9)*np.exp(-(q/far)**2); r.z -= .09*l; r.t *= (1 + 1.15*st*l)[..., None]
    ## small things
    def end(s, r, x, y, a, b, m=None): r.lay(r.poly([(x-a, y), (x, y+b), (x+a, y), (x, y-b)]), m or s.ED, .5, a*.8, 1.2, "slope")
    def rule(s, r, x0, x1, y): r.lay(r.line([(x0, y), (x1, y)], .7), s.ED, .05, .35, .35); [s.end(r, x, y, 1.6, 2.6) for x in (x0, x1)]
    def vrule(s, r, x, y0, y1): r.lay(r.line([(x, y0), (x, y1)], 1.0), s.ED, .05, .5, .5); [s.end(r, x, y, 1.9, 3.4) for y in (y0, y1)]
    def gem(s, r, x, y, a, st=1.0):
        r.ring(x, y, a*1.75, a*1.15, s.E, 1.4, a*.55); r.dot(x, y, a*1.15, "glow", 1.7, a*.5, lin(s.GEM[0])*.8); r.dot(x-a*.2, y+a*.25, a*.55, "glow", 2.1, a*.2, lin(s.GEM[1])*1.2); r.light(disc(r, x, y, a), s.LIGHT, a*.9, 1.1*st)
    def joint(s, r, x, y, h=15, g=2.4):
        """A slender point where two spans meet, a drop of light in its foot."""
        p = [(x-4.4, y-1), (x-3.4, y+h*.18), (x-2.3, y+h*.40), (x-1.2, y+h*.68), (x, y+h), (x+1.2, y+h*.68), (x+2.3, y+h*.40), (x+3.4, y+h*.18), (x+4.4, y-1)]; r.lay(r.poly(p), s.E, 1.0, 1.9, 1.7); r.lay(r.poly([(x-5, y-2.2), (x+5, y-2.2), (x+4, y+.6), (x-4, y+.6)]), s.E, 1.4, 1.2, 1.2); s.gem(r, x, y-6, g)
    def spur(s, x, y): return []                                  # what breaks the outline beside a joint: polygons
    def trayrim(s, r, k, D): r.lay(band(D, k, 0, 1.1), s.ED, .0, .55, .45)
    def trayshape(s, r, x, y, w, h): return r.poly(chamf(x, y, w, h, 7))
    def tray(s, r, x, y, w, h):
        """Sunk into the panel: everything in here can be pressed."""
        k = s.trayshape(r, x, y, w, h); D = r.dist(k); r.lay(k, s.FD, -1.6, 2.6, .05, "soft"); s.trayrim(r, k, D); X, Y = r.grid(); r.tone(np.where((k > .5) & (D > 1.1), .52 + .30*np.clip((y+h-Y)/h, 0, 1), 1)[..., None].astype(F))
    def portrait(s, r, cx, cy, R0=PR):
        """The ring round whoever is selected; readiness runs in its dark track (R0+2.6 .. R0+6.1)."""
        r.ring(cx, cy, R0+14, R0+11.6, "brass", .9, 1.1); r.ring(cx, cy, R0+10.6, R0+7.0, "lacqd", .4, .1, prof="flat")
        for i in range(60): a = i*6; l = 3.4 if i % 5 == 0 else 1.8; r.lay(r.line([(cx+(R0+10.4)*cs(a), cy+(R0+10.4)*sn(a)), (cx+(R0+10.4-l)*cs(a), cy+(R0+10.4-l)*sn(a))], .9 if i % 5 == 0 else .55), "brassd", .55, .3, .3)
        r.ring(cx, cy, R0+7.0, R0+6.1, "brassd", .7, .4); s.track(r, cx, cy, R0)
    def track(s, r, cx, cy, R0): r.ring(cx, cy, R0+6.1, R0+2.6, s.FD, .1, .05, prof="flat"); r.ring(cx, cy, R0+2.6, R0, s.E, .8, 1.0); r.dot(cx, cy, R0, s.FD, -.6, .05, prof="flat")
    ## buttons
    def plate(s, r, k, cx, cy, h, tint, lit, off):
        """The dark inside of a button: a breath of colour from below says what kind of thing it is."""
        X, Y = r.grid(); r.lay(k, s.FD, -.35, 1, .05, "flat"); c = lin(TINT[tint]); g = np.clip(1 - np.hypot((X-cx)/1.25, Y-(cy-h*1.02))/(h*1.75), 0, 1)**1.9*(k > .5); v = np.clip(1.15 - np.hypot(X-cx, Y-cy)/(h*1.5), .2, 1); q = (0 if off else .40 if lit else .24)*(.5 if tint == "dark" else 1); r.g += (g*q)[..., None]*c; r.tone(np.where(k > .5, (.5+1.1*v)*(.6 if off else 1), 1)[..., None].astype(F))
    def cellshape(s, r, x, y, h): c = 5; return r.poly([(x-h+c, y-h), (x+h-c, y-h), (x+h, y-h+c), (x+h, y+h-c), (x+h-c, y+h), (x-h+c, y+h), (x-h, y+h-c), (x-h, y-h+c)])
    def skillshape(s, r, x, y, h): return rrect(r, x-h, y-h, 2*h, 2*h, h*.46)
    def segshape(s, r, x, y, h): return r.poly(chamf(x-h, y-h, 2*h, 2*h, 3))
    def rim(s, r, k, D, lit, off, w=1.7): r.lay(band(D, k, 0, w), s.EL if lit else s.ED if off else s.E, .5, w*.5, .9)
    def rim2(s, r, k, D, w=1.7): r.lay(band(D, k, w, w+.8), s.FD, -.3, .3, .02, "flat"); r.lay(band(D, k, w+.8, w+1.3), s.ED, .1, .25, .2)
    def ember(s, r, x, y, h, tint, lit): e = r.poly([(x-10, y-h+1.4), (x+10, y-h+1.4), (x+8.4, y-h+3.1), (x-8.4, y-h+3.1)]); r.lay(e, "glow", .3, .8, .3, "flat", lin(TINT[tint])*(1.0 if lit else .62)); r.light(e, TINT[tint], 3, .30 if lit else .16)
    def ringrim(s, r, x, y, q, lit, off):
        r.ring(x, y, q+.4, q-1.4, s.EL if lit else s.ED if off else s.E, .5, .95)
        if not off: r.ring(x, y, q-2.8, q-3.3, s.ED, .1, .2); [s.end(r, x+(q-.5)*cs(a), y+(q-.5)*sn(a), 1.7, 2.4, s.E) for a in (90, 270)]
    def emblem(s, r, cx, cy, q):
        r.ring(cx, cy, q, q*.90, s.E, .6, q*.055); k = q*.27
        for x, y in ((0, 1), (0, -1), (1, 0), (-1, 0)): a, b = cx+x*q*.37, cy+y*q*.37; o = r.poly([(a-k, b), (a, b+k), (a+k, b), (a, b-k)]); r.lay(band(r.dist(o), o, 0, q*.085), s.E, .6, q*.042, q*.055)
    def crestrim(s, r, cx, cy): [r.lay(r.line([(cx+36*cs(a), cy+36*sn(a)), (cx+32*cs(a), cy+32*sn(a))], 2.4), s.E, .4, 1.1, .9) for a in range(0, 360, 15)]
    def mapring(s, r, cx, cy, q): [r.lay(r.line([(cx+(q+6.6)*cs(a), cy+(q+6.6)*sn(a)), (cx+(q+6.6-l)*cs(a), cy+(q+6.6-l)*sn(a))], .8 if i % 10 == 0 else .5), "brassd", .3, .25, .3) for i in range(120) for a, l in ((i*3, 3.2 if i % 10 == 0 else 1.7),) if not 140 < a < 192]

    # ── the pieces ──
    def dock(s, name, xe, trays, who=True):
        c = CANVAS["dock"]; w = xe+46; r = Q(c[0], c[1], w, c[3]); xs = [-14, X1, X2, xe] if xe > X2 else [-14, X1, xe] if xe > X1 else [-14, xe]; o = [(-40, -40), (-40, TOP+s.LIFT)]
        for a, b in zip(xs, xs[1:]): o += s.top(a, b, TOP)
        k = r.poly(o + [(xe, -40)]); jo = [x for x in xs[1:] if not (who and x == X1)]
        if who: k = np.maximum(k, disc(r, *POR, PR+23))
        k = r.close(k, 9)
        for x in jo:
            for p in s.spur(x, TOP+s.LIFT): k = np.maximum(k, r.poly(p)) if max(q[0] for q in p) < xe-4 else k
        k = s.shape(r, k); D = r.dist(k); s.field(r, k); s.pattern(r, k, D, *(POR if who else (60, 120)), 230 if who else 120); s.trim(r, k, D); [s.tray(r, *q) for q in trays]
        if who: s.vrule(r, X1, 14, 116); s.portrait(r, *POR); s.gem(r, POR[0], POR[1]+PR+23.5, 3.2); s.rule(r, 150, 440, 104); s.rule(r, 150, 440, 54)
        s.rule(r, 18, 116, 184); [s.joint(r, x-(4 if x == xe else 0), TOP+s.LIFT, 18 if x == xe else 15) for x in jo]; r.out(f"{s.k}/{name}", thin=((s.FI, s.THIN),)); return w, c[3]
    def docks(s): s.dock("dock0", X1+8, (), False); s.dock("dock1", X2+6, ()); s.dock("dock2", XA, (TA,)); s.dock("dock3", XE, (TA, TB))
    def map(s):
        r = Q(*CANVAS["map"]); cx, cy = MAP; k = disc(r, cx, cy, MR+14)
        for x, y in SIG: k = np.maximum(k, disc(r, x, y, 21))
        k = s.shape(r, r.close(k, 10)); D = r.dist(k); s.field(r, k); X, Y = r.grid(); th = np.degrees(np.arctan2(Y-cy, X-cx)); s.trim(r, k, D, U=th*(MR+8)*math.pi/180); q = np.hypot(X-cx, Y-cy)
        r.ring(cx, cy, MR+3.2, MR, s.E, .8, 1.2); r.dot(cx, cy, MR, s.FD, -.8, .05, prof="flat"); s.pattern(r, disc(r, cx, cy, MR), MR-q+8, cx, cy, 200, .8, 5); s.mapring(r, cx, cy, MR)
        for (x, y), c in zip(SIG, ("#d9a531", "#cf4433", "#3d8fd6")): r.ring(x, y, 15.6, 13.4, s.E, .8, 1.0); r.ring(x, y, 13.4, 12.2, "enam", .4, .2, col=c); r.dot(x, y, 12.2, s.FD, -.3, .05, prof="flat")
        s.gem(r, cx, cy+MR+13, 5.2, 1.6); [s.end(r, cx+(MR+13)*cs(a), cy+(MR+13)*sn(a), 3, 3.6, s.E) for a in (0, 45, 225, 270, 315)]; r.out(f"{s.k}/map", thin=((s.FI, s.THIN), (s.FD, .90)))
    def crest(s): r = Q(0, 0, 84, 84); r.dot(42, 42, 31, s.FI, 0, .1, prof="flat"); X, Y = r.grid(); s.pattern(r, disc(r, 42, 42, 31), 40-np.hypot(X-42, Y-42), 42, 42, 60, .8, 9); r.ring(42, 42, 32, 29.8, s.E, .6, 1.1); m = r.mask(lambda c: (c.set_line_width(1.5), c.arc(42, 42, 29.1, 0, 7), c.stroke())); s.enam(r, m, .3, .7, .25); r.ring(42, 42, 28.4, 27.7, s.ED, .4, .3); s.crestrim(r, 42, 42); s.emblem(r, 42, 42, 21); r.out(f"{s.k}/crest")
    def clock(s):
        r = Q(0, 0, 200, 40); y = 18
        for d in (-1, 1): r.lay(r.line([(100+d*9, y), (100+d*78, y)], 1.0), s.E, .3, .5, .6); r.lay(r.line([(100+d*14, y-3), (100+d*58, y-3)], .6), s.ED, .2, .3, .3); s.end(r, 100+d*80, y, 2.4, 3.6)
        s.gem(r, 100, y, 2.8); r.out(f"{s.k}/clock", shadow=.7, shw=5)
    C = 72                                                         # a window's corner; its middle is 44 wide, a whole number of teeth, stitches, plaits or beads
    def win(s):
        """A window over the game, cut in nine: the corners carry the rise of the top edge and its points."""
        P, M = 26, 44; w = 2*s.C+M; r = Q(-P, -P, w+2*P, w+2*P); n = 24; L = s.LIFT; t = [(0+s.C*i/n, w + L*s.rise(1-i/n)) for i in range(n+1)]; o = [(w, 14), (w-14, 0), (14, 0), (0, 14)] + t + [(w-x, y) for x, y in t[::-1]]; k = r.close(r.poly(o), 4)
        for x in (0, w):
            for p in s.spur(x, w+L): k = np.maximum(k, r.poly(p)) if 0 < min(q[0] for q in p) and max(q[0] for q in p) < w else k
        k = s.shape9(r, k, w); D = r.dist(k); r.lay(k, s.FI, 0, 1, .1); r.m[(k > .5) & (D > 9)] = IDX[s.FI]; s.trim(r, k, D, U=s.u9(r, w)); [s.joint(r, x, w+L, 17) for x in (4, w-4)]; r.out(f"{s.k}/win", shadow=.8, shw=16, sho=(0, -8), thin=((s.FI, .97),))
    def shape9(s, r, k, w): return k
    def u9(s, r, w):
        X, Y = r.grid(); return np.where(np.minimum(Y, w-Y) < np.minimum(X, w-X), X-s.C, Y-s.C)
    def tip(s):
        """The quiet frame: hints, notices, the hero's card."""
        r = Q(-14, -14, 92, 92); k = s.trayshape(r, 0, 0, 64, 64); D = r.dist(k); r.lay(k, s.FI, 0, 1, .1); r.lay(band(D, k, 0, 1.3), s.E, .3, .65, .7); r.lay(band(D, k, 3.0, 3.5), s.ED, .05, .25, .25); r.out(f"{s.k}/tip", shadow=.75, shw=9, sho=(0, -4), thin=((s.FI, .965),))
    def sunk(s):
        r = Q(-4, -4, 56, 56); s.tray(r, 0, 0, 48, 48); X, Y = r.grid(); r.out(f"{s.k}/tray", shadow=0)
    def gemtop(s): r = Q(-14, -14, 28, 28); s.gem(r, 0, 0, 3.4); r.out(f"{s.k}/gem", shadow=0)
    def lines(s): r = Q(0, 0, 60, 12); s.rule(r, 5, 55, 6); r.out(f"{s.k}/rule", shadow=.4, shw=2, sho=(0, -1)); r = Q(0, 0, 14, 60); s.vrule(r, 7, 6, 54); r.out(f"{s.k}/vrule", shadow=.4, shw=2, sho=(0, -1))
    def pat(s):
        """The pattern alone, to lie softly in the middle of a window."""
        r = Q(-160, -160, 320, 320); k = np.ones((r.H, r.W), F); D = np.full_like(k, 50); r.lay(k, s.FI, 0, 1, 0, "flat", d=D); a = r.done(None, shadow=0)[..., :3].astype(F).mean(-1); s.pattern(r, k, D, 0, 0, 105, 1.6, 11); b = r.done(None, shadow=0)[..., :3].astype(F); X, Y = np.meshgrid(np.linspace(-1, 1, b.shape[1]), np.linspace(-1, 1, b.shape[0])); d = np.clip((b.mean(-1)-a)/26, 0, 1)*np.clip(1.15-np.hypot(X, Y), 0, 1); c = (b*1.6+18).clip(0, 255); save(f"{s.k}/pat", np.dstack([c, d*255]).astype(np.uint8))
    def cells(s):
        for t in TINT:
            for j in range(3):
                r = Q(0, 0, 62, 62); lit, off = j == 1, j == 2; k = s.cellshape(r, 31, 31, 25); D = r.dist(k); s.plate(r, k, 31, 31, 25, t, lit, off); s.rim(r, k, D, lit, off); None if off else (s.rim2(r, k, D), s.ember(r, 31, 31, 25, t, lit)); r.light(band(D, k, 0, 1.7), s.HOT, 1.7, .17) if lit else None; r.out(f"{s.k}/kit/cell_{t}_{j}", shadow=.5, shw=4, sho=(0, -1.5))
    def hexshape(s, r, x, y, h): return r.poly([(x+h*cs(a), y+h*sn(a)) for a in range(0, 360, 60)])
    def hexes(s):
        """The button that stands over a place in the world: six sides, so that nobody takes it for one of the panel's."""
        for t in TINT:
            if t == "dark": continue
            for j in range(3):
                r = Q(0, 0, 88, 80); lit, off = j == 1, j == 2; k = s.hexshape(r, 44, 40, 37); D = r.dist(k); s.plate(r, k, 44, 40, 32, t, lit, off); s.rim(r, k, D, lit, off, 2.6); None if off else (r.lay(band(D, k, 4.4, 5.1), s.ED, .1, .35, .25), [s.end(r, 44+35.6*cs(a), 40+35.6*sn(a), 3.4, 4.4, s.E) for a in (0, 180)]); r.light(band(D, k, 0, 2.6), s.HOT, 2.6, .24) if lit else None; r.out(f"{s.k}/kit/hex_{t}_{j}", shadow=.6, shw=6, sho=(0, -2.5))
    def skills(s):
        """A skill: a rounded field in a double rim. Drawn large, so that it can stand alone in the tray as well."""
        for j in range(3):
            r = Q(0, 0, 92, 92); lit, off = j == 1, j == 2; k = s.skillshape(r, 46, 46, 36); D = r.dist(k); s.plate(r, k, 46, 46, 36, "red", False, off); s.rim(r, k, D, lit, off, 2.8); r.lay(band(D, k, 4.5, 5.3), s.ED, .1, .4, .3); r.light(band(D, k, 0, 2.8), s.HOT, 2.8, .26) if lit else None; r.out(f"{s.k}/kit/skill_{j}", shadow=.5, shw=5, sho=(0, -2))
        for j in range(2):
            r = Q(0, 0, 52, 26); on = j == 1; k = rrect(r, 6, 6, 40, 14, 7); r.lay(k, s.FD, -.3, .8, .05, "flat"); D = r.dist(k); r.lay(band(D, k, 0, 1.4), s.EL if on else s.ED, .4, .7, .6); kx = 38.5 if on else 13.5
            if on: g = rrect(r, 9.5, 9.7, 26, 6.6, 3.3); r.lay(g, "glow", .1, 1, .1, "flat", lin(s.SWON)*.75); r.light(g, s.SWON, 2.0, .30)
            r.dot(kx, 13, 5.3, s.EL if on else s.SEG[1], .6, 2.4); r.out(f"{s.k}/kit/switch_{j}", shadow=.4, shw=3, sho=(0, -1))
    def segs(s):
        """Controls every unit has: plain fields side by side, one of them chosen."""
        for j in range(3):
            r = Q(0, 0, 46, 46); lit = j == 1; k = s.segshape(r, 23, 23, 18); D = r.dist(k); s.plate(r, k, 23, 23, 18, "dark", lit, not lit); r.lay(band(D, k, 0, 1.0), s.SEG[0] if lit else s.SEG[1], .3, .5, .5 if j < 2 else .2)
            if lit: e = r.poly([(9, 5.6), (37, 5.6), (35.5, 7.4), (10.5, 7.4)]); r.lay(e, "glow", .3, .8, .3, "flat", lin(s.SEGLIT)*.8); r.light(e, s.SEGLIT, 3, .22)
            r.out(f"{s.k}/kit/seg_{j}", shadow=.4, shw=3, sho=(0, -1))
    def rounds(s):
        for t in TINT:
            for j in range(3): r = Q(0, 0, 56, 56); lit, off = j == 1, j == 2; k = disc(r, 28, 28, 21); s.plate(r, k, 28, 28, 21, t, lit, off); s.ringrim(r, 28, 28, 21, lit, off); r.light(r.mask(lambda c: (c.set_line_width(1.8), c.arc(28, 28, 20.5, 0, 7), c.stroke())), s.HOT, 1.7, .17) if lit else None; r.out(f"{s.k}/kit/round_{t}_{j}", shadow=.5, shw=4, sho=(0, -1.5))
        for j, (m, st, tn) in enumerate(((s.E, 0, "dark"), (s.EL, 1, "dark"), (s.ED, 0, "dark"), (s.E, 0, "red"))): r = Q(0, 0, 48, 48); k = disc(r, 24, 24, 19); s.plate(r, k, 24, 24, 19, tn, st, j == 2); r.ring(24, 24, 19.2, 17.8, m, .5, .8); r.light(r.mask(lambda c: (c.set_line_width(1.6), c.arc(24, 24, 18.5, 0, 7), c.stroke())), s.HOT, 1.6, .17) if st else None; r.out(f"{s.k}/kit/coin_{j}", shadow=.45, shw=3, sho=(0, -1.2))
        for j in range(3):                                          # the five steps of a sect: reached, next, still to come
            r = Q(0, 0, 32, 32); X, Y = r.grid(); r.dot(16, 16, 11, s.STEP if j == 0 else s.FD, .3, .9 if j == 0 else .05, prof="round" if j == 0 else "flat"); r.ring(16, 16, 11.6, 10.4, (s.E, s.EL, s.ED)[j], .5, .7); r.light(disc(r, 16, 16, 10), s.HOT, 1.5, .10) if j == 0 else None; r.out(f"{s.k}/kit/step_{j}", shadow=.45, shw=2.5, sho=(0, -1))
    def btnshape(s, r, x, y, w, h): return s.trayshape(r, x, y, w, h)
    def buttons(s):
        """Buttons with words on them, cut in nine. quiet, under the pointer, pressed or chosen, not now."""
        for kind, tn in (("btn", "dark"), ("red", "red"), ("main", "gold")):
            for j in range(4):
                r = Q(0, 0, 100, 60); lit, off = j in (1, 2), j == 3; k = s.btnshape(r, 8, 8, 84, 44); D = r.dist(k); X, Y = r.grid(); r.lay(k, s.FD, -.35, 1, .05, "flat"); g = np.clip(1-(Y-8)/44, 0, 1)**1.5*(k > .5); q = (0 if off else .30 if j == 2 else .19 if j == 1 else .085)*(1.15 if kind != "btn" else .55); r.g += (g*q)[..., None]*lin(TINT[tn] if kind != "btn" else s.SEGLIT); r.tone(np.where(k > .5, .8 if off else 1.25, 1)[..., None].astype(F))
                s.rim(r, k, D, lit, off, 1.6); None if off else r.lay(band(D, k, 3.0, 3.5), s.ED, .1, .25, .2); r.light(band(D, k, 0, 1.6), s.HOT, 1.8, .16 if j == 1 else .10) if lit else None; r.out(f"{s.k}/kit/{kind}_{j}", shadow=.5, shw=4, sho=(0, -1.5))
        for j in range(3): r = Q(0, 0, 52, 36); k = rrect(r, 6, 6, 40, 24, 12); D = r.dist(k); r.lay(k, s.FD, -.2, 1, .05, "flat"); r.tone(np.where(k > .5, 1.0+.5*(j == 1), 1)[..., None].astype(F)); r.lay(band(D, k, 0, 1.1), (s.E, s.EL, s.ED)[j], .3, .55, .6); r.light(band(D, k, 0, 1.1), s.HOT, 1.5, .12) if j == 1 else None; r.out(f"{s.k}/kit/pill_{j}", shadow=.35, shw=3, sho=(0, -1))
        for j in range(2):                                          # a tab, a field to type or choose in, a box to tick
            r = Q(0, 0, 76, 52); k = r.poly([(6, 4), (70, 4), (70, 38), (63, 46), (13, 46), (6, 38)]); D = r.dist(k); r.lay(k, s.FI if j else s.FD, 0, 1, .05, "flat"); e = band(D, k, 0, 1.4); X, Y = r.grid(); e = e*(Y > 6); r.lay(e, s.E if j else s.ED, .3, .7, .7); r.light(e*(Y > 40), s.HOT, 2, .2) if j else None; r.out(f"{s.k}/kit/tab_{j}", shadow=0)
            r = Q(0, 0, 40, 40); k = s.segshape(r, 20, 20, 12); D = r.dist(k); r.lay(k, s.FD, -.4, 1, .05, "flat"); r.lay(band(D, k, 0, 1.3), s.EL if j else s.ED, .3, .65, .7)
            if j: m = r.line([(14.5, 20.5), (18.5, 16), (26, 25.5)], 2.6, cap=cairo.LINE_CAP_ROUND, join=cairo.LINE_JOIN_ROUND); r.lay(m, "glow", .3, 1.2, .4, col=lin(s.SWON)*.95); r.light(m, s.SWON, 2, .2)
            r.out(f"{s.k}/kit/check_{j}", shadow=.35, shw=3, sho=(0, -1))
            r = Q(0, 0, 60, 44); k = rrect(r, 5, 5, 50, 34, 4); D = r.dist(k); r.lay(k, s.FD, -.8, 1.6, .05, "soft"); r.tone(np.where(k > .5, .62, 1)[..., None].astype(F)); r.lay(band(D, k, 0, 1.0), s.E if j else s.ED, .1, .5, .45); r.out(f"{s.k}/kit/field_{j}", shadow=0)
        r = Q(0, 0, 40, 40); r.dot(20, 20, 9, s.E, .6, 2.6); r.ring(20, 20, 11, 9, s.ED, .3, .6); r.dot(20, 20, 3, "glow", 3.0, .3, lin(s.GEM[0])*.7); r.out(f"{s.k}/kit/knob", shadow=.6, shw=4, sho=(0, -2))
        r = Q(0, 0, 28, 28); r.lay(r.poly([(7, 18), (21, 18), (14, 9)]), s.E, .3, 2.2, 1.2, "slope"); r.out(f"{s.k}/kit/arrow", shadow=.4, shw=2.5, sho=(0, -1))
        r = Q(0, 0, 32, 14); k = rrect(r, 3, 3, 26, 8, 4); r.lay(k, s.FD, -.5, 1.5, .05, "soft"); D = r.dist(k); r.tone(np.where(k > .5, .5, 1)[..., None].astype(F)); r.lay(band(D, k, 0, .7), s.ED, .1, .3, .3); r.out(f"{s.k}/kit/bar", shadow=0)
    def bars(s):
        im = np.zeros((16, 48, 4), F); r = Q(0, 0, 24, 8); k = cv2.resize(rrect(r, 1, 1, 22, 6, 3), (48, 16), interpolation=cv2.INTER_AREA); y = np.linspace(1, 0, 16)[:, None]; v = .60 + .40*np.clip(1-np.abs(y-.66)/.34, 0, 1)**.8; im[..., :3] = (v*255)[..., None]; im[..., 3] = k*255; save(f"{s.k}/kit/fill", im.astype(np.uint8))
    ALL = "docks map crest clock win tip sunk gemtop lines pat cells hexes skills segs rounds buttons bars".split()

class Age0(Look):
    k = "ag"; FI, FD = "hide", "hided"; E, ED, EL, EN = "bone", "rawd", "bonel", "pig"; SEG = ("bonel", "rawd"); LIGHT = "#ff9a3c"; GEM = ("#c8701c", "#ffd9a0"); HOT = "#ffb060"; SWON = "#d98a36"; SEGLIT = "#e0cfae"; STEP = "bonel"; LIFT, POW = 7, 1.7; PER = 44/6; THIN = .965
    def shape(s, r, k): return ragged(r, k, .95, 8, 5)
    def shape9(s, r, k, w):
        """Torn as well, but the same tear at both ends of the middle, so that it can be laid again and again."""
        X, Y = r.grid(); e = lambda a: np.sin(a*2*math.pi/44)*.55 + np.sin(a*4*math.pi/44+1.3)*.35 + np.sin(a*10*math.pi/44+.4)*.22; gx, gy = np.meshgrid(np.arange(r.W, dtype=F), np.arange(r.H, dtype=F)); return cv2.remap(k, gx+(e(Y-s.C)*r.p).astype(F), gy+(e(X-s.C+9)*r.p).astype(F), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
    def trim(s, r, k, D, U=None, pl=True, deep=True):
        """A scraped rim, a line rubbed on in the player's colour, stitches of cord, and a scratch beside them."""
        U = along(r, D) if U is None else U; w = lambda a, b: 2*math.pi*a/44*U+b; n = (np.sin(w(1, .3))+np.sin(w(3, 1.7))*.7+np.sin(w(7, .9))*.5).astype(F); D = D + .22*n; b = lambda a, c: band(D, k, a, c); r.lay(b(0, 1.9), "raw", .3, 1.0, 1.0)
        if pl: s.enam(r, b(2.7, 4.5)*(np.sin(w(5, .2))+np.sin(w(11, 2.1))*.8 > -1.55), .06, .5, .18)
        if deep: t = np.mod(U + (D-7.4)*.8, s.PER); r.lay(b(5.8, 8.9)*(t < 2.5), "cord", .1, 1.05, .95); r.lay(b(10.6, 11.2)*(np.sin(w(2, 2.2))+np.sin(w(9, .5))*.6 > -.95), "scr", .0, .3, .12)
    def pattern(s, r, k, D, cx, cy, far=170, st=1.0, seed=0):
        """What was scratched into the hide by the fire: rings round rings, cups, a herd walking."""
        g = np.random.default_rng(40+seed); S, O = [], []; L = lambda p, w=.9: S.append((p, w))
        def rings(x, y, q, n=3):
            for i in range(n): a = g.uniform(0, 360); L([(x+(q*(i+1)/n)*cs(a+t*8), y+(q*(i+1)/n)*sn(a+t*8)) for t in range(41)])
            O.append((x, y, 1.3))
        def beast(x, y, z, d=1):
            for p in ([(-9, 3), (-6, 5.2), (-1, 6.4), (4, 5), (8, 5.4), (10.5, 3.2)], [(-9, 3), (-9.6, -.5)], [(-7, 1), (-2, 0), (4, .6), (7.6, 2)], [(-6.6, 1), (-7.4, -5)], [(-4.8, .6), (-4.4, -5)], [(4.2, .8), (3.4, -5)], [(5.8, 1.2), (6.6, -4.8)], [(9.2, 5), (11.4, 7.4), (10.6, 9.4)], [(9.6, 5.2), (13, 6.4), (13.6, 8.6)]): L([(x+a*z*d, y+b*z) for a, b in p], .85)
        for i in range(34):
            a, q = g.uniform(0, 360), far*1.4*math.sqrt(g.uniform(.03, 1)); x, y = cx+q*cs(a)*1.5, cy+q*sn(a); t = g.random()
            if t < .36: rings(x, y, g.uniform(9, 19))
            elif t < .66: beast(x, y, g.uniform(.9, 1.5), g.choice((-1, 1)))
            elif t < .86: O.extend((x+j*6, y+math.sin(j)*2, 1.25) for j in range(int(g.integers(3, 8))))
            else: L([(x+j*5, y+(3.6 if j % 2 else -3.6)) for j in range(int(g.integers(5, 10)))])
        m = strokes(r, S, O)
        X, Y = r.grid(); m = ragged(r, m, .35, 3, 8)*(k > .5)*(D > 13)*np.exp(-(np.hypot(X-cx, Y-cy)/(far*1.5))**2)*(.45+.55*nz(r, 5, 21)); r.z -= .12*m; r.t = r.t*(1 + 3.4*st*m)[..., None]
    def end(s, r, x, y, a, b, m=None): r.dot(x, y, (a+b)*.42, m or "scr", .1, .5)
    def rule(s, r, x0, x1, y): k = ragged(r, r.line([(x0, y), (x1, y)], .95, cap=cairo.LINE_CAP_ROUND), .28, 4, 6); r.lay(k*(nz(r, 6, 12) > .09), "scr", .02, .4, .15); [s.end(r, x, y, 1.2, 1.8) for x in (x0, x1)]
    def vrule(s, r, x, y0, y1): r.lay(ragged(r, r.line([(x, y0), (x, y1)], 1.1), .35, 5, 6)*(nz(r, 6, 13) > .08), "scr", .02, .4, .16); [s.end(r, x, y0+(y1-y0)*i/6, 1.1, 1.5) for i in range(0)]; [s.end(r, x, y, 1.5, 2.2) for y in (y0, y1)]
    def gem(s, r, x, y, a, st=1.0):
        """A bead of amber, wound in cord."""
        r.dot(x, y, a*1.6, "rawd", .8, a*.5); [r.lay(r.line([(x+a*1.7*cs(t), y+a*1.7*sn(t)), (x+a*1.15*cs(t+22), y+a*1.15*sn(t+22))], a*.34), "cord", 1.0, a*.2, .5) for t in range(0, 360, 36)]; r.dot(x, y, a*1.08, "glow", 1.6, a*.5, lin(s.GEM[0])*.62); r.dot(x-a*.25, y+a*.3, a*.42, "glow", 2.1, a*.2, lin(s.GEM[1])*.9); r.light(disc(r, x, y, a), s.LIGHT, a*.9, .55*st)
    def joint(s, r, x, y, h=15, g=2.4):
        """A tine of antler, bound on."""
        h = h*1.25; q = [(x-3.2+1.7*(t**2)*2.2-(0), y-7+(h+7)*t) for t in np.linspace(0, 1, 14)]; w = [2.7*(1-t)**.75+.35 for t in np.linspace(0, 1, 14)]; p = [(a-b, c) for (a, c), b in zip(q, w)] + [(a+b, c) for (a, c), b in zip(q[::-1], w[::-1])]; r.lay(r.poly(p), "bonel", .8, 2.2, 2.0); r.lay(r.poly([(q[6][0], q[6][1]-1.4), (q[6][0]+4.6, q[6][1]+4.6), (q[6][0]+.6, q[6][1]+1.8)]), "bonel", 1.2, 1.0, 1.0); [r.lay(r.line([(x-6.0, y-6.4+2.0*i), (x+1.6, y-5.4+2.0*i)], 1.5, cap=cairo.LINE_CAP_ROUND), "cord", 1.7, .75, .9) for i in range(4)]
    def trayrim(s, r, k, D): r.lay(band(D, k, 0, 1.0), "rawd", .0, .5, .3); r.lay(band(D, k, 0, 1.0)*(nz(r, 11, 31) > .24), "scr", .0, .5, .3)
    def trayshape(s, r, x, y, w, h): return ragged(r, rrect(r, x, y, w, h, 8), .45, 8, 11)
    def portrait(s, r, cx, cy, R0=PR):
        """Three rings, scratched one round the other, and a ring of cups."""
        r.lay(ragged(r, disc(r, cx, cy, R0+14), .5, 7, 4), "rawd", .3, 2.2, .8); r.lay(ragged(r, disc(r, cx, cy, R0+11.6), .4, 7, 14), "hided", .2, .8, .05, "flat"); [r.dot(cx+(R0+9.4)*cs(a), cy+(R0+9.4)*sn(a), 1.25 if a % 45 else 1.9, "scr", .25, .25) for a in range(0, 360, 9)]
        r.lay(ragged(r, r.mask(lambda c: (c.set_line_width(.9), c.arc(cx, cy, R0+6.9, 0, 7), c.stroke())), .3, 5, 3), "scr", .3, .4, .2); s.track(r, cx, cy, R0)
    def track(s, r, cx, cy, R0): r.ring(cx, cy, R0+6.1, R0+2.6, s.FD, .1, .05, prof="flat"); r.lay(ragged(r, r.mask(lambda c: (c.set_line_width(2.0), c.arc(cx, cy, R0+1.3, 0, 7), c.stroke())), .22, 6, 22), "bone", .7, 1.0, .9); r.dot(cx, cy, R0, s.FD, -.6, .05, prof="flat")
    def cellshape(s, r, x, y, h): return ragged(r, rrect(r, x-h, y-h, 2*h, 2*h, 8), .55, 7, 17)
    def skillshape(s, r, x, y, h): return ragged(r, rrect(r, x-h, y-h, 2*h, 2*h, h*.62), .7, 9, 19)
    def hexshape(s, r, x, y, h): return ragged(r, r.close(Look.hexshape(s, r, x, y, h), 3), .42, 7, 29)
    def segshape(s, r, x, y, h): return ragged(r, rrect(r, x-h, y-h, 2*h, 2*h, 5), .35, 6, 23)
    def rim(s, r, k, D, lit, off, w=1.7): r.lay(band(D, k, 0, w), "bonel" if lit else "rawd" if off else "bone", .3, w*.5, .8)
    def rim2(s, r, k, D, w=1.7): pass
    def ember(s, r, x, y, h, tint, lit):
        """A smear of pigment instead of a light."""
        e = ragged(r, r.line([(x-10, y-h+3.0), (x+10, y-h+3.2)], 2.4, cap=cairo.LINE_CAP_ROUND), .6, 3, 33); r.lay(e, "glow", .1, 1.0, .1, "flat", lin(TINT[tint])*(.85 if lit else .5)); r.light(e, TINT[tint], 3, .22 if lit else .10)
    def ringrim(s, r, x, y, q, lit, off):
        r.lay(ragged(r, r.mask(lambda c: (c.set_line_width(1.8), c.arc(x, y, q-.4, 0, 7), c.stroke())), .35, 6, 41), "bonel" if lit else "rawd" if off else "bone", .4, .9, .85); None if off else [r.dot(x+(q-3.2)*cs(a), y+(q-3.2)*sn(a), .6, "scr", .1, .15) for a in range(0, 360, 20)]
    def emblem(s, r, cx, cy, q):
        """A beast painted on the rock, head down, walking."""
        z = q/14.5; x, y = cx-.4*z, cy-1.2*z; P = lambda *p: [(x+a*z, y+b*z) for a, b in p]
        k = r.poly(P((-12, 2.2), (-11, 5.4), (-7.4, 7.2), (-3.6, 7.0), (-.4, 9.6), (3.4, 9.2), (6.6, 6.6), (10.2, 4.6), (12.6, 1.6), (12.0, -.6), (9.4, -.2), (6.8, 1.2), (4.8, -.6), (1.6, -1.8), (-3.4, -1.6), (-7.0, -.4), (-9.6, -.8), (-11.4, .4)))
        k = np.maximum(k, strokes(r, [(P((-9.8, .4), (-10.4, -4), (-9.6, -7.6)), 2.1*z), (P((-6.6, .2), (-6.2, -4), (-7.0, -7.6)), 1.9*z), (P((3.6, -.6), (3.0, -4.4), (3.6, -7.8)), 2.0*z), (P((6.0, .4), (6.6, -3.8), (5.8, -7.8)), 1.8*z), (P((-11.6, 4.4), (-13.6, 1.8), (-13.2, -1.0)), 1.1*z), (P((9.4, 4.6), (11.6, 7.6), (10.4, 10.2)), 1.2*z), (P((8.4, 5.4), (9.0, 8.6), (7.2, 10.8)), 1.1*z)]))
        r.lay(ragged(r, k, .3, 4, 51), "scr", .1, .7, .25); e = strokes(r, [(P((-7.6, 4.6), (-3.4, 4.2), (.6, 5.8), (4.0, 5.4)), .8*z), (P((-6.4, 2.4), (-2.2, 1.8), (2.4, 2.6)), .7*z)], [(x+9.6*z, y+2.6*z, .8*z)]); r.cut(e, .3, .4, "#2a1e14", .75)
    def crestrim(s, r, cx, cy): [r.dot(cx+34.4*cs(a), cy+34.4*sn(a), 1.5 if a % 45 else 2.3, "bone", .3, 1.0) for a in range(0, 360, 15)]
    def mapring(s, r, cx, cy, q): [r.dot(cx+(q+5.6)*cs(a), cy+(q+5.6)*sn(a), .75 if a % 30 else 1.3, "scr", .1, .2) for a in range(0, 360, 5) if not 140 < a < 192]

class Feraldis(Look):
    k = "fe"; FI, FD = "oxb", "oxd"; E, ED, EL, EN = "steel", "steeld", "steelb", "enam"; SEG = ("steelb", "steeld"); LIGHT = "#ff5a1f"; GEM = ("#ff5a18", "#ffd0a0"); HOT = "#ff8a3c"; SWON = "#ff7a2e"; SEGLIT = "#ff9a66"; STEP = "copper"; LIFT, POW = 10, 5.0; PER = 22; THIN = .96
    def rise(s, t): return .16*t**2 + .84*t**6
    def plait(s, r, D, k, U, c0, m="steeld", amp=1.75, w=1.05, per=22, n=3, z=.1):
        """Three bands woven along the edge."""
        o = np.zeros((r.H, r.W), F); q = (np.abs(D-c0) < amp+w+.2)&(k > .5); fp = lambda a: np.ascontiguousarray(a, F).ctypes.data_as(ctypes.POINTER(ctypes.c_float)); u, v, g = np.ascontiguousarray(U, F), np.ascontiguousarray(D-c0, F), np.ascontiguousarray(q, F); f = ctypes.c_float
        LIB.strands(r.W, r.H, fp(u), fp(v), fp(g), n, f(per), f(amp), f(w), f(.55), f(.75), o.ctypes.data_as(ctypes.POINTER(ctypes.c_float))); on = (o > 0)&q; r.raw(on, z+o, m)
    def spur(s, x, y):
        """Thorns: they come without warning, and only beside a joint."""
        h = lambda d, a, l, t: [(x+d*(a-1), y-18), (x+d*(a+1), y-1.5), (x+d*(a+t), y+l), (x+d*(a+5.5), y-.5), (x+d*(a+10), y-18)]; return [h(-1, 13, 6.5, 1.4), h(1, 13, 6.5, 1.4), h(-1, 25, 3.6, 1.6), h(1, 25, 3.6, 1.6)]
    def trim(s, r, k, D, U=None, pl=True, deep=True):
        """A hammered edge, the player's line let into it, and a plait beside a thread of blood."""
        b = lambda a, c: band(D, k, a, c); r.lay(b(0, 2.5), "steel", .3, 1.0, 1.35, "slope"); (s.enam(r, b(2.7, 4.3), .1) if pl else None); r.lay(b(4.3, 5.0) if pl else b(3.2, 3.8), "steeld", .25, .35, .5)
        if deep: U = along(r, D) if U is None else U; r.lay(b(5.0, 11.4), "oxd", -.25, .5, .02, "flat"); s.plait(r, D, k, U, 8.2); r.lay(b(11.5, 12.0), "enam", .05, .25, .18, col="#7a1a14")
    def pattern(s, r, k, D, cx, cy, far=170, st=1.0, seed=0):
        """The flow of pattern-welded steel, in the dark."""
        X, Y = r.grid(); w = nz(r, 74, 60+seed)*3.0 + nz(r, 31, 61+seed)*1.15 + nz(r, 13, 62+seed)*.28; g = np.abs(np.mod(w*5.2 + X*.012, 1)-.5)*2; l = np.clip((g-.70)/.30, 0, 1)**1.4*(k > .5)*(D > 13)*np.exp(-(np.hypot(X-cx, Y-cy)/(far*1.25))**2); r.z -= .07*l; r.t *= (1 + 1.5*st*l)[..., None]
    def end(s, r, x, y, a, b, m=None): r.lay(r.poly([(x-a*.8, y-b), (x+a*.8, y-b*.1), (x+a*.8, y+b), (x-a*.8, y+b*.1)]), m or "steeld", .4, a*.6, 1.0, "slope")
    def gem(s, r, x, y, a, st=1.0):
        """A slit with the forge behind it."""
        o = lambda q: [(x, y+a*2.5*q), (x+a*1.25*q, y+a*.2*q), (x, y-a*2.5*q), (x-a*1.25*q, y-a*.2*q)]; r.lay(r.poly(o(1.32)), "steel", 1.3, a*.7, a*.6); r.lay(r.poly(o(.86)), "glow", 1.4, a*.4, .3, "flat", lin(s.GEM[0])*.95); r.lay(r.poly(o(.40)), "glow", 1.8, a*.3, .2, "flat", lin(s.GEM[1])*1.1); r.light(r.poly(o(.8)), s.LIGHT, a*1.0, .95*st)
    def joint(s, r, x, y, h=15, g=2.4):
        """A barbed head."""
        h = h*1.42; p = [(-2.0, -8), (-2.4, 1), (-6.6, -2.2), (-5.0, 4.0), (-3.0, h*.48), (0, h), (3.0, h*.48), (5.0, 4.0), (6.6, -2.2), (2.4, 1), (2.0, -8)]; r.lay(r.poly([(x+a, y+b) for a, b in p]), "steel", .9, 2.0, 2.0, "slope"); e = r.poly([(x, y+h*.60), (x+.95, y+h*.26), (x, y+1.2), (x-.95, y+h*.26)]); r.lay(e, "glow", 2.3, .5, .1, "flat", lin("#ff6a20")*.95); r.light(e, s.LIGHT, 2.0, .7)
    def trayrim(s, r, k, D): r.lay(band(D, k, 0, 1.1), "steeld", .0, .55, .5); r.lay(band(D, k, 2.4, 2.8), "enam", -1.4, .2, .1, col="#571310")
    def trayshape(s, r, x, y, w, h): return r.poly(chamf(x, y, w, h, 13, 4))
    def portrait(s, r, cx, cy, R0=PR):
        X, Y = r.grid(); q = np.hypot(X-cx, Y-cy); k = disc(r, cx, cy, R0+15); r.ring(cx, cy, R0+15, R0+12.4, "steel", .8, 1.2, prof="slope"); r.ring(cx, cy, R0+12.4, R0+6.9, "oxd", .2, .02, prof="flat"); s.plait(r, R0+12.4-q, k, np.degrees(np.arctan2(Y-cy, X-cx))*(18*22/360), 2.85, "steeld", 1.6, 1.0, 22, 3, .3)
        r.ring(cx, cy, R0+7.0, R0+6.1, "steeld", .7, .5); s.track(r, cx, cy, R0); [r.lay(r.poly([(cx+(R0+14)*cs(a-3.4), cy+(R0+14)*sn(a-3.4)), (cx+(R0+20.5)*cs(a+t), cy+(R0+20.5)*sn(a+t)), (cx+(R0+14)*cs(a+3.4), cy+(R0+14)*sn(a+3.4))]), "steel", .9, 1.5, 1.4, "slope") for a, t in ((45, 2.5), (135, -2.5), (225, 2.5), (315, -2.5))]
    def cellshape(s, r, x, y, h): return r.poly(chamf(x-h, y-h, 2*h, 2*h, 9, 2.5))
    def skillshape(s, r, x, y, h): return r.close(r.poly(chamf(x-h, y-h, 2*h, 2*h, h*.44, h*.16)), 2)
    def segshape(s, r, x, y, h): return r.poly(chamf(x-h, y-h, 2*h, 2*h, 6, 1.5))
    def rim(s, r, k, D, lit, off, w=1.7): r.lay(band(D, k, 0, w), "steelb" if lit else "steeld" if off else "steel", .4, w*.62, 1.0, "slope")
    def rim2(s, r, k, D, w=1.7): r.lay(band(D, k, w+.7, w+1.15), "enam", .05, .2, .1, col="#6a1712")
    def ringrim(s, r, x, y, q, lit, off): r.ring(x, y, q+.6, q-1.5, "steelb" if lit else "steeld" if off else "steel", .5, 1.0, prof="slope"); None if off else [r.lay(r.poly([(x+(q-1)*cs(a-6), y+(q-1)*sn(a-6)), (x+(q+3.6)*cs(a+4), y+(q+3.6)*sn(a+4)), (x+(q-1)*cs(a+6), y+(q-1)*sn(a+6))]), "steel", .7, 1.0, 1.0, "slope") for a in (45, 135, 225, 315)]
    def emblem(s, r, cx, cy, q):
        """A crystal struck in two, and the forge in the break."""
        z = q/14; P = lambda d, *p: [(cx+(a+d)*z, cy+b*z) for a, b in p]; L = P(-.9, (-1.2, 13.6), (-5.6, 7.4), (-5.0, -7.2), (-1.0, -13.4), (.6, -9.0), (-1.8, -5.0), (1.2, -1.4), (-1.6, 2.6), (1.0, 6.2), (-.6, 9.6)); Z = P(1.5, (2.2, 12.2), (5.8, 6.6), (5.2, -6.6), (1.4, -12.0), (1.6, -8.4), (-.6, -4.8), (2.4, -1.2), (-.4, 2.8), (2.2, 6.4), (.6, 9.4))
        g = r.poly(P(.2, (-2.2, 10.4), (2.0, 10.4), (2.6, 0), (2.0, -10), (-1.8, -10), (-2.4, 0))); r.lay(g, "glow", .1, 1, .1, "flat", lin("#ff5a18")*.85); r.light(g, s.LIGHT, 2.2, .8)
        for k in (L, Z): m = r.poly(k); r.lay(m, "steel", .7, 2.6*z, 1.7, "slope"); r.lay(r.line([k[1], k[2]], .5), "steelb", 1.2, .25, .5)
    def crestrim(s, r, cx, cy): [r.lay(r.poly([(cx+31*cs(a-4), cy+31*sn(a-4)), (cx+38.5*cs(a+3), cy+38.5*sn(a+3)), (cx+31*cs(a+4), cy+31*sn(a+4))]), "steel", .4, 1.4, 1.3, "slope") for a in range(0, 360, 30)]
    def mapring(s, r, cx, cy, q): pass

class Runai(Look):
    k = "ru"; FI, FD = "ind", "indd"; E, ED, EL, EN = "silver", "silverd", "gold", "enam"; SEG = ("silver", "silverd"); LIGHT = "#ffc24d"; GEM = ("#e8a83a", "#fff0cc"); HOT = "#ffd070"; SWON = "#e9b94e"; SEGLIT = "#cfc6f0"; LIFT, POW = 11, 3; PER = 44/12; THIN = .95
    def rise(s, t): return t**2*(.30 + .70*t**7)
    def beads(s, r, D, k, U, c0, q=.95, m="silver", z=.12): u = (np.mod(U, s.PER)-s.PER/2); d = np.hypot(u, D-c0)/q; on = (d < 1)&(k > .5); r.raw(on, z+q*.85*np.sqrt(np.clip(1-d*d, 0, 1)), m)
    def rope(s, r, v, U, k, amp, w, per, m, z=.3):
        """Two cords laid round each other."""
        o = np.zeros((r.H, r.W), F); q = (np.abs(v) < amp+w+.2)&(k > .5); fp = lambda a: np.ascontiguousarray(a, F).ctypes.data_as(ctypes.POINTER(ctypes.c_float)); f = ctypes.c_float; LIB.strands(r.W, r.H, fp(U), fp(v), fp(q), 2, f(per), f(amp), f(w), f(.5), f(.7), o.ctypes.data_as(ctypes.POINTER(ctypes.c_float))); r.raw((o > 0)&q, z+o, m)
    def cracks(s, r, k, D, seed, n):
        """It broke once. It was mended with gold, and nobody hid it."""
        g = np.random.default_rng(seed); S = []; on = np.argwhere((D > 9)&(D < 10)&(k > .5))
        for i in range(n):
            y, x = on[g.integers(len(on))]; px, py = r.X[x], r.Y[y]; w = D[max(0, y-6):y+7, max(0, x-6):x+7]; gx = cv2.Sobel(w, cv2.CV_32F, 1, 0).mean(); gy = -cv2.Sobel(w, cv2.CV_32F, 0, 1).mean(); st = [(px, py, math.degrees(math.atan2(gy, gx)) + g.uniform(-40, 40), g.uniform(34, 76), .95)]
            while st:
                x0, y0, a, l, w = st.pop(); q = [(x0, y0)]; go = 0
                while go < l:
                    d = g.uniform(4, 10); a += g.uniform(-21, 21); go += d; q.append((q[-1][0]+d*cs(a), q[-1][1]+d*sn(a)))
                    if w > .6 and g.random() < .13: st.append((*q[-1], a+g.choice((-1, 1))*g.uniform(35, 70), l*.4, w*.62))
                S.append((q, w))
        r.lay(strokes(r, S)*(k > .5)*(D > 8.4), "gold", .06, .45, .42)
    def trim(s, r, k, D, U=None, pl=True, deep=True):
        b = lambda a, c: band(D, k, a, c); r.lay(b(0, 1.9), "silver", .3, .95, 1.1); (s.enam(r, b(1.9, 3.6)) if pl else None); r.lay(b(3.6, 4.2) if pl else b(3.0, 3.5), "silverd", .25, .3, .4)
        if deep: U = along(r, D) if U is None else U; s.beads(r, D, k, U, 6.1); r.lay(b(8.3, 8.8), "gold", .05, .25, .25)
    def pattern(s, r, k, D, cx, cy, far=170, st=1.0, seed=0):
        """Dunes behind dunes, and the ripples the wind left on them."""
        g = np.random.default_rng(70+seed); X, Y = r.grid(); l = np.zeros((r.H, r.W), F); y0, y1 = r.y0-10, r.y0+r.h+30; t = y1; n = 0
        while t > y0:                                               # from the farthest to the nearest: a nearer dune hides what lies behind it
            A, w, f, B, v, h = g.uniform(7, 15), g.uniform(150, 250), g.uniform(0, 6.28), g.uniform(2, 5), g.uniform(60, 95), g.uniform(0, 6.28); c = t + A*np.sin(X/w*6.28+f) + B*np.sin(X/v*6.28+h); d = c - Y; under = d > 0; l[under] = 0; m = np.clip(1.25-np.abs(d-.6)*1.3, 0, 1)
            for q, a in ((4.6, .62), (9.6, .42), (15.4, .28), (22, .16)): m = np.maximum(m, a*np.clip(1.15-np.abs(d - q - 1.7*np.sin(X/w*12.6+f*2+q*.16))*1.4, 0, 1))
            l = np.where(under, np.maximum(l, m), l); t -= g.uniform(24, 36); n += 1
        l = l*(k > .5)*(D > 12)*np.exp(-(np.hypot((X-cx)*.8, Y-cy)/(far*1.05))**2); l = l.astype(F); r.z -= .06*l; r.t *= (1 + 1.75*st*l)[..., None]
    def end(s, r, x, y, a, b, m=None): q = max(a, b)*.52; r.dot(x, y, q, m or "silverd", .4, q*.8)
    def rule(s, r, x0, x1, y): r.lay(r.line([(x0, y), (x1, y)], .65), "silverd", .05, .33, .33); [(s.end(r, x, y, 3.2, 3.2, "gold"), r.dot(x+d*3.4, y, .8, "silverd", .3, .6)) for x, d in ((x0, 1), (x1, -1))]
    def vrule(s, r, x, y0, y1): r.lay(r.line([(x, y0), (x, y1)], .9), "silverd", .05, .45, .45); [(s.end(r, x, y, 4, 4, "gold"), r.dot(x, y+d*4.2, .95, "silverd", .3, .7)) for y, d in ((y0, 1), (y1, -1))]
    def gem(s, r, x, y, a, st=1.0):
        """A small lamp behind a silver lip."""
        r.ring(x, y, a*1.7, a*1.12, "silver", 1.4, a*.55); r.dot(x, y, a*1.12, "glow", 1.7, a*.5, lin(s.GEM[0])*.85); r.dot(x-a*.2, y+a*.25, a*.5, "glow", 2.1, a*.2, lin(s.GEM[1])*1.1); r.light(disc(r, x, y, a), s.LIGHT, a*.9, .85*st)
    def joint(s, r, x, y, h=15, g=2.4):
        """The lantern of a caravan on its pole."""
        z = h/15; P = lambda *p: [(x+a*z, y+b*z) for a, b in p]; r.lay(r.poly(P((-1.0, -7), (-1.0, 3), (1.0, 3), (1.0, -7))), "silverd", .9, .9, .9); w = r.poly(P((-2.5, 4.4), (-3.5, 7.6), (-2.3, 11.2), (2.3, 11.2), (3.5, 7.6), (2.5, 4.4))); r.lay(w, "glow", 1.1, 2.0*z, .8, "round", lin("#f0a030")*.80); r.light(w, s.LIGHT, 2.6, 1.0)
        for a in (-1.15, 1.15): r.lay(r.line(P((a, 4.4), (a*1.5, 7.6), (a, 11.2)), .62*z), "silver", 1.9, .35, .5)
        r.lay(r.poly(P((-3.4, 2.6), (-3.0, 4.6), (3.0, 4.6), (3.4, 2.6))), "silver", 1.6, 1.0, 1.0); r.lay(r.poly(P((-3.6, 10.8), (-1.2, 13.6), (0, 14.4), (1.2, 13.6), (3.6, 10.8))), "silver", 1.6, 1.4, 1.3); r.ring(x, y+15.7*z, 1.7*z, .9*z, "gold", 1.4, .5)
    def trayrim(s, r, k, D): r.lay(band(D, k, 0, 1.0), "silverd", .0, .5, .45); r.lay(band(D, k, 2.3, 2.7), "gold", -1.4, .2, .15)
    def trayshape(s, r, x, y, w, h): return scoop(r, x, y, w, h, 8)
    def portrait(s, r, cx, cy, R0=PR):
        """A rope laid round the glass, as round a load, with four lamps on it."""
        X, Y = r.grid(); q = np.hypot(X-cx, Y-cy); a = np.degrees(np.arctan2(Y-cy, X-cx)); k = disc(r, cx, cy, R0+16); r.ring(cx, cy, R0+15.4, R0+14.0, "silver", .7, .8); r.ring(cx, cy, R0+14.0, R0+8.4, "indd", .3, .05, prof="flat"); s.rope(r, (q-(R0+11.2)).astype(F), (a*(44*7/360)).astype(F), k, 1.15, 1.15, 7, "silverd", .4); r.ring(cx, cy, R0+8.4, R0+7.0, "silver", .8, .7); r.ring(cx, cy, R0+7.0, R0+6.1, "gold", .6, .3); s.track(r, cx, cy, R0)
        for t in (45, 135, 225, 315): x, y = cx+(R0+11.2)*cs(t), cy+(R0+11.2)*sn(t); r.ring(x, y, 3.5, 2.2, "silver", 1.6, .8); r.dot(x, y, 2.2, "glow", 1.8, .5, lin(s.GEM[0])*.7); r.light(disc(r, x, y, 2), s.LIGHT, 1.5, .4)
    def cellshape(s, r, x, y, h): return scoop(r, x-h, y-h, 2*h, 2*h, 5.5)
    def skillshape(s, r, x, y, h): return rrect(r, x-h, y-h, 2*h, 2*h, h*.40)
    def segshape(s, r, x, y, h): return scoop(r, x-h, y-h, 2*h, 2*h, 3.5)
    def rim(s, r, k, D, lit, off, w=1.7): r.lay(band(D, k, 0, w), "gold" if lit else "silverd" if off else "silver", .5, w*.5, .85)
    def rim2(s, r, k, D, w=1.7): r.lay(band(D, k, w+.9, w+1.3), "gold", .1, .2, .15)
    def ringrim(s, r, x, y, q, lit, off): r.ring(x, y, q+.4, q-1.3, "gold" if lit else "silverd" if off else "silver", .5, .9); None if off else (r.ring(x, y, q-2.7, q-3.1, "gold", .1, .15), [r.dot(x, y+d*(q-.4), 1.7, "silver", .7, 1.1) for d in (-1, 1)])
    def emblem(s, r, cx, cy, q):
        """The wayfinder's needle on its dial."""
        r.ring(cx, cy, q, q*.91, "silver", .6, q*.055); r.ring(cx, cy, q*.80, q*.775, "silverd", .3, .2); [r.lay(r.line([(cx+q*.76*cs(a), cy+q*.76*sn(a)), (cx+q*.66*cs(a), cy+q*.66*sn(a))], .8), "silverd", .3, .3, .3) for a in range(15, 360, 30)]
        t = 58; n = lambda a, b: (cx+q*(a*cs(t)-b*sn(t)), cy+q*(a*sn(t)+b*cs(t))); r.lay(r.poly([n(.70, 0), n(0, .17), n(-.0, -.17)]), "gold", .8, 1.6, 1.6, "slope"); r.lay(r.poly([n(-.70, 0), n(0, -.17), n(0, .17)]), "silver", .8, 1.6, 1.6, "slope"); r.dot(cx, cy, q*.105, "silverd", 2.2, .8)
    def crestrim(s, r, cx, cy): [r.dot(cx+34.2*cs(a), cy+34.2*sn(a), 1.9 if a % 90 == 0 else 1.2, "gold" if a % 90 == 0 else "silver", .4, 1.1) for a in range(0, 360, 15)]
    def mapring(s, r, cx, cy, q): X, Y = r.grid(); d = np.hypot(X-cx, Y-cy); a = np.degrees(np.arctan2(Y-cy, X-cx)); s.beads(r, d, ((a < 140)|(a > 192)|(a < -168)).astype(F)*(disc(r, cx, cy, q+12) > .5), a*(240*s.PER/360), q+5.4, .85, "silver", .2)
    def field(s, r, k, z=0):
        super().field(r, k, z); D = r.dist(k); s.cracks(r, k, D, 11+int(r.w), 6 if r.w > 600 else 4 if r.w > 300 else 2)
LOOKS = dict(al=Look, ag=Age0, fe=Feraldis, ru=Runai)
def shared():
    """White shapes the game tints itself: rings of light, the glass over a portrait, a round window to cut pictures with, a soft shade."""
    def shape(n, w, h, fn, k=4): S = cairo.ImageSurface(cairo.FORMAT_A8, w*2*k, h*2*k); c = cairo.Context(S); c.scale(2*k, 2*k); c.set_source_rgba(0, 0, 0, 1); fn(c); S.flush(); a = np.frombuffer(S.get_data(), np.uint8).reshape(h*2*k, S.get_stride())[:, :w*2*k]; a = cv2.resize(a, (w*2, h*2), interpolation=cv2.INTER_AREA); im = np.full((h*2, w*2, 4), 255, np.uint8); im[..., 3] = a; save("all/"+n, im)
    ring = lambda q, r, w: (lambda c: (c.set_line_width(w), c.arc(q, q, r, 0, 7), c.stroke()))
    shape("arc", 116, 116, ring(58, PR+4.35, 2.8)); shape("arc_s", 48, 48, ring(24, 17.4, 2.4)); shape("disc", 60, 60, lambda c: (c.arc(30, 30, 29, 0, 7), c.fill())); shape("box", 24, 24, lambda c: (c.arc(18, 18, 4, 0, math.pi/2), c.arc(6, 18, 4, math.pi/2, math.pi), c.arc(6, 6, 4, math.pi, 1.5*math.pi), c.arc(18, 6, 4, 1.5*math.pi, 2*math.pi), c.close_path(), c.fill()))
    shape("lozenge", 10, 10, lambda c: (c.move_to(5, .7), c.line_to(9.3, 5), c.line_to(5, 9.3), c.line_to(.7, 5), c.close_path(), c.fill())); shape("lozenge_o", 10, 10, lambda c: (c.set_line_width(1.1), c.move_to(5, 1.3), c.line_to(8.7, 5), c.line_to(5, 8.7), c.line_to(1.3, 5), c.close_path(), c.stroke())); shape("dot", 8, 8, lambda c: (c.arc(4, 4, 3.2, 0, 7), c.fill()))
    n = 200; X, Y = np.meshgrid((np.arange(n)+.5)/n*2-1, (np.arange(n)+.5)/n*2-1); q = np.hypot(X, Y)*50/48.2; a = np.clip((q-.70)/.30, 0, 1)**2*.62 + np.clip((Y-.15)/.85, 0, 1)**1.6*.62; a = np.clip(a, 0, .92)*np.clip((1.0-q)*48+.5, 0, 1); im = np.zeros((n, n, 4), np.uint8); im[..., 3] = (a*255).astype(np.uint8); im[..., :3] = (8, 6, 5); save("all/glass", im)
    n = 256; X, Y = np.meshgrid((np.arange(n)+.5)/n*2-1, (np.arange(n)+.5)/n*2-1); a = np.clip(1-np.hypot(X, Y), 0, 1); a = a*a*(3-2*a); im = np.full((n, n, 4), 255, np.uint8); im[..., 3] = (a*255).astype(np.uint8); save("all/soft", im)
    n = 64; im = np.full((n, n, 4), 255, np.uint8); im[..., 3] = (np.linspace(0, 1, n)**1.4*255)[None, :].astype(np.uint8); save("all/fade", im)
if __name__ == "__main__":
    import time
    if sys.argv[1] == "all": shared(); sys.exit()
    l = LOOKS[sys.argv[1]]()
    for f in sys.argv[2:] or l.ALL: t = time.time(); getattr(l, f)(); print(l.k, f, round(time.time()-t, 1), "s", flush=True)
