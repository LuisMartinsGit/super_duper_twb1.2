"""What only the menus have: the banner of the main menu and the name of the game, in the hand of a look.
python menuart.py <look> [banner|title]"""
from look import *
from PIL import Image, ImageDraw, ImageFont
from paths import FONTS as FD; FACE = dict(al="Cinzel-SemiBold", ag="IMFellEnglishSC-Regular", fe="Texturina-Medium", ru="ElMessiri-Medium")
W, FOOT, MID, HEAD, PAD = 372, 168, 44, 92, 24                               # points: the banner's width, its pointed foot, the piece that repeats, its head
def banner(s):
    """Hangs from the upper edge of the screen: a rod, a long field, a foot drawn to a point. Cut in three, one above the other; only the middle repeats."""
    H = FOOT+MID+HEAD; r = Q(-PAD, 0, W+2*PAD, H); X, Y = r.grid(); c = W/2; tip, side = 20, 92; n = 40
    def foot(t): return tip + (side-tip)*(1-(1-t)**2.1)*.86 + (side-tip)*.14*t**6                       # t: 0 at the point, 1 at the side
    o = [(c+c*i/n, foot(i/n)) for i in range(-n, n+1) for i in (i,)]; o = [(c+c*i/n, foot(abs(i)/n)) for i in range(-n, n+1)]
    k = r.poly(o + [(W, H-34), (0, H-34)]); k = np.maximum(k, r.poly([(0, H-40), (W, H-40), (W, H-22), (0, H-22)]))
    k = r.close(k, 3); D = r.dist(k); r.lay(k, s.FI, 0, 1, .1); r.m[(k > .5) & (D > 9)] = IDX[s.FI]
    U = np.where(np.minimum(X, W-X) < 14, Y-FOOT, X-c); s.trim(r, k, D, U=U)
    # an inner line that follows the foot, and the light in the point
    D2 = np.where((D > 15) & (D <= 15.8) & (k > .5) & (Y < FOOT), 1., 0.).astype(F)
    if s.k != "ag": r.lay(D2, s.ED, .06, .4, .35)
    s.gem(r, c, tip+17, 5.0, 1.3); [s.end(r, c+d*15, tip+25.5, 2.2, 3.6, s.E) for d in (-1, 1)]
    for d, x in ((-1, 0), (1, W)): s.end(r, x-d*2.6, side-2, 3.0, 9, s.E); s.gem(r, x-d*2.6, side+1, 2.6)
    # the rod, and what it hangs by
    for x in (18, W-18): r.lay(r.line([(x-3.2, H-20), (x-1.1, H+2)], 1.5), s.ED if s.k != "ag" else "cord", .8, .75, .8); r.lay(r.line([(x+3.2, H-20), (x+1.1, H+2)], 1.5), s.E if s.k != "ag" else "cord", .9, .75, .8)
    y = H-24; r.lay(r.line([(-13, y), (W+13, y)], 11), s.E, 1.6, 5.5, 4.4); r.lay(r.line([(-13, y), (W+13, y)], 1.2), s.ED, 6.1, .5, .3)
    for x in (18, W-18, c-64, c+64): r.lay(r.line([(x, y-8), (x, y+8)], 9), s.EL if s.k != "ag" else "cord", 2.2, 2.2, 5.4); r.lay(r.line([(x-3.4, y-8), (x-3.4, y+8)], .8), s.ED, 5.2, .3, .3); r.lay(r.line([(x+3.4, y-8), (x+3.4, y+8)], .8), s.ED, 5.2, .3, .3)
    for d, x in ((-1, -13), (1, W+13)): r.dot(x, y, 7.4, s.E, 1.8, 5.0); s.gem(r, x, y, 3.0) if s.k != "ag" else None
    r.out(f"{s.k}/banner", shadow=.75, shw=14, sho=(0, -6), thin=((s.FI, .955),))
def letters(r, text, face, size, cx, base, track=0.):
    """Words as a mask, in the sheet's own fineness."""
    f = ImageFont.truetype(FD+face+".ttf", int(size*r.p)); w = [f.getlength(ch) for ch in text]; T = sum(w)+track*r.p*(len(text)-1); im = Image.new("L", (r.W, r.H), 0); d = ImageDraw.Draw(im); x = (cx-r.x0)*r.p-T/2; y = (r.y0+r.h-base)*r.p
    for ch, a in zip(text, w): d.text((x, y), ch, font=f, fill=255, anchor="ls"); x += a+track*r.p
    return np.asarray(im, np.float32)/255, T/r.p
def blade(root, tip, bend, w, n=30, tail=.0):
    """A feather: a blade that leaves the root, bends upwards, and ends in a point. Returns its outline."""
    (x0, y0), (x1, y1) = root, tip; dx, dy = x1-x0, y1-y0; L = math.hypot(dx, dy); nx, ny = -dy/L, dx/L; q = (x0+dx*.52+nx*bend, y0+dy*.52+ny*bend); up, lo = [], []
    for i in range(n+1):
        t = i/n; x = (1-t)**2*x0+2*t*(1-t)*q[0]+t*t*x1; y = (1-t)**2*y0+2*t*(1-t)*q[1]+t*t*y1; tx = 2*(1-t)*(q[0]-x0)+2*t*(x1-q[0]); ty = 2*(1-t)*(q[1]-y0)+2*t*(y1-q[1]); m = math.hypot(tx, ty) or 1; ux, uy = -ty/m, tx/m; g = w*(min(1, .55+t*1.5))*(1-t**2.6)**.8; up.append((x+ux*g*.42, y+uy*g*.42)); lo.append((x-ux*g*.58, y-uy*g*.58))
    return up + lo[::-1]
def title(s):
    """The game's own sign, forged: wings round a red shard, and the border running through the name, whole on the left and waning to the right."""
    w, h = 452, 300; r = Q(-6, -6, w+12, h+12); c = w/2; low = s.k in ("fe", "ru"); a, b = ("Waning", "Border") if low else ("WANING", "BORDER"); fc = FACE[s.k]; q = dict(al=74, ag=88, fe=92, ru=92)[s.k]; cap = dict(al=.70, ag=.69, fe=.70, ru=.66)[s.k]
    X, Y = r.grid(); y1, y0 = 116, 20; yw = y1+q*cap+4; WG, WD = ("silver", "silverd") if s.k in ("al", "ru") else ("bonel", "raw") if s.k == "ag" else ("steelb", "steeld")
    # the wings: seven feathers a side, the lowest first, so that each lies over the one below it
    F_ = [((44, 1), (104, -1), -3, 6.6), ((45, 6), (133, 9), -5, 7.6), ((44, 11), (160, 25), -8, 8.4), ((41, 17), (184, 47), -12, 9.2), ((37, 23), (204, 76), -17, 10), ((31, 31), (217, 113), -25, 10.8)]; soft = lambda k: cv2.GaussianBlur(r.dist(k), (0, 0), .42*r.p)*(k > .5)
    for i, (p, t, bd, z) in enumerate(F_):
        for d in (-1, 1):
            o = [(c+d*x, yw+y) for x, y in blade(p, t, -bd, z)]; k = r.poly(o); D = r.dist(k); r.lay(k, WG, .4+i*.5, z*.40, 2.5, "slope", d=soft(k)); g = np.clip(np.abs(X-c)/215, 0, 1); r.tone(np.where(k > .5, .50+.62*g, 1)[..., None].astype(F)); r.lay(band(D, k, 0, .55), WD, .6+i*.5, .4, .3)
    # the two horns: a bowl that holds the first word, drawn up into points
    def horn(d):
        def f(c_):
            P = lambda x, y: (c+d*x, yw+y); c_.move_to(*P(9.4, 122)); c_.curve_to(*P(12, 76), *P(15, 50), *P(28, 37)); c_.curve_to(*P(41, 27), *P(49, 16), *P(51, -1)); c_.line_to(*P(40, -7)); c_.curve_to(*P(39, 8), *P(33, 19), *P(23, 25)); c_.curve_to(*P(11, 33), *P(8.6, 60), *P(9.4, 122)); c_.close_path(); c_.fill()
        return r.mask(f)
    for d in (-1, 1): k = horn(d); D = r.dist(k); r.lay(k, WG, 4.0, 5.4, 4.0, "slope", d=soft(k)); r.tone(np.where(k > .5, .86, 1)[..., None].astype(F)); r.lay(band(D, k, 0, .8), s.E, 4.6, .5, .6)
    r.lay(r.poly([(c-41, yw-5.6), (c+41, yw-5.6), (c+37, yw-3.2), (c-37, yw-3.2)]), s.E, 3.6, 1.1, 1.2)
    tr = lambda t: (338-letters(r, t, fc, q, c, 0)[1])/(len(t)-1)
    for t, y in ((a, y1), (b, y0)):
        m, T = letters(r, t, fc, q, c, y, tr(t)); r.lay(m, s.E, 6.5, 2.6, 2.4); g = np.clip((Y-y)/(q*cap), 0, 1); r.tone(np.where(m > .5, .74+.46*g, 1)[..., None].astype(F))
    m, T = letters(r, "THE" if not low else "the", fc, 19 if not low else 24, c, yw+4.5, 2.6); r.lay(m, s.E, 9.5, 1.2, 1.2)
    yb = (y1+y0+q*cap)/2                                              # the border
    r.lay(r.poly([(c-169, yb-.6), (c-20, yb-1.5), (c-20, yb+1.5), (c-169, yb+.6)]), s.EL, .5, 1.0, 1.1); x = c+20
    for l, gp, t in ((34, 5, 1.4), (26, 7, 1.25), (17, 9, 1.1), (10, 11, .95), (6, 12, .8), (3.4, 0, .7)): r.lay(r.poly([(x, yb-t), (x+l, yb-t*.9), (x+l, yb+t*.9), (x, yb+t)]), s.EL, .5, t*.8, 1.0*t/1.4); x += l+gp
    # the shard: a long splinter, standing
    p = [(c, yb+31), (c+8.6, yb+8), (c+6.2, yb-13), (c, yb-29), (c-6.2, yb-13), (c-8.6, yb+8)]; o = r.poly(p); red = lin("#c81d28"); r.lay(o, "enam", 8.2, 5.0, 5.2, "slope"); f = np.where(X < c, np.where(Y > yb+8, 1.25, .92), np.where(Y > yb+8, .72, .5))
    r.t = np.where((o > .5)[..., None], red*f[..., None]*1.15, r.t); r.g += (o*(.10+.16*np.exp(-((X-c+2)/3.2)**2-((Y-yb)/16)**2)))[..., None]*lin("#ff4a3a"); r.light(o, "#ff3b30", 7, .34); r.lay(r.line([(c, yb+31), (c, yb-29)], .5), "enam", 13.2, .2, .2, col="#ff9a8a"); r.lay(band(r.dist(o), o, 0, .7), "gold", 8.4, .5, .4) if s.k in ("al", "ru") else None
    r.out(f"{s.k}/title", split=False, shadow=.85, shw=7, sho=(0, -3))
if __name__ == "__main__":
    from look import LOOKS as L
    k = sys.argv[1]; [globals()[n](L[k]() if isinstance(L[k], type) else L[k]) for n in sys.argv[2:] or ("banner", "title")]; print(k, "ok")
