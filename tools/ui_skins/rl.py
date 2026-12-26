"""Fine metalwork for the interface: outlines drawn as vectors, given height, lit in a dark room.
Pixels of a 1920 x 1080 screen, x to the right, y upwards; every picture is made at twice that size."""
import ctypes, math, numpy as np, cv2, cairocffi as cairo, os, subprocess
from paths import HERE, WORK, OUT
def _lib():
    """relief.c, built when it is newer than the last build."""
    src, so = os.path.join(HERE, "relief.c"), os.path.join(WORK, "relief.so")
    if not os.path.exists(so) or os.path.getmtime(so) < os.path.getmtime(src): subprocess.check_call([os.environ.get("CC", "gcc"), "-O3", "-march=native", "-ffast-math", "-fopenmp", "-shared", "-fPIC", "-o", so, src, "-lm"])
    return ctypes.CDLL(so)
LIB = _lib()
F3 = ctypes.c_float*3
class Mat(ctypes.Structure): _fields_ = [("f0", F3), ("alb", F3), ("pat", F3)] + [(n, ctypes.c_float) for n in ("metal", "rough", "grain", "scratch", "patk", "wear", "emit", "spec")]
def lin(h): h = h.lstrip("#"); c = np.array([int(h[i:i+2], 16)/255 for i in (0, 2, 4)]); return np.where(c <= .04045, c/12.92, ((c+.055)/1.055)**2.4)
MATS, IDX = [Mat()], {}
def mat(name, f0="#000000", alb="#000000", pat="#050403", metal=1., rough=.32, grain=.05, scratch=.05, patk=.8, wear=.5, emit=0., spec=1.): IDX[name] = len(MATS); MATS.append(Mat(F3(*lin(f0)), F3(*lin(alb)), F3(*lin(pat)), metal, rough, grain, scratch, patk, wear, emit, spec)); return name
mat("brass", "#c79a57", pat="#1d1209", rough=.30, patk=.85, wear=.55); mat("brassd", "#8a6636", pat="#150d06", rough=.42, patk=.95, wear=.45); mat("gold", "#e8bf78", pat="#2a1a0a", rough=.22, patk=.6, wear=.4)
mat("steel", "#8f9399", pat="#0c0b0c", rough=.34, grain=.07, scratch=.14, patk=.9, wear=.7); mat("iron", "#4a4a4f", pat="#070606", rough=.44, grain=.12, scratch=.16, patk=.9, wear=.9); mat("silver", "#d9dbdf", pat="#17161c", rough=.20, grain=.04, scratch=.05, patk=.75, wear=.35); mat("silverd", "#8f939b", pat="#100f16", rough=.32, patk=.85, wear=.4)
mat("bone", "#3a3630", "#b7a88c", "#2a2118", metal=0., rough=.55, grain=.10, scratch=.10, patk=.9, wear=.3, spec=.5); mat("ash", "#1c1a18", "#9c8f7c", "#1a1410", metal=0., rough=.8, grain=.22, scratch=.12, patk=.8, wear=.2, spec=.3)
mat("lacq", "#0c0d10", "#0a1119", "#030507", metal=0., rough=.42, grain=.012, scratch=.015, patk=.25, wear=.1, spec=.55); mat("lacqd", "#0a0b0d", "#060a10", "#020304", metal=0., rough=.50, grain=.012, scratch=.01, patk=.2, wear=.1, spec=.4)
mat("enam", "#101010", "#ffffff", "#000000", metal=0., rough=.18, grain=.01, scratch=.01, patk=.25, wear=.0, spec=.8); mat("ink", "#000000", "#ffffff", "#000000", metal=0., rough=.9, grain=0, scratch=0, patk=0, wear=0, spec=.0)
mat("glow", "#000000", "#ffffff", "#ffffff", metal=0., rough=.9, grain=0, scratch=0, patk=0, wear=0, emit=1.6, spec=0.)
KEY = (.30, .78, .55)
class R:
    def __init__(s, x0, y0, w, h, sc=2, ss=3):
        s.x0, s.y0, s.w, s.h, s.sc, s.ss = x0, y0, w, h, sc, ss; s.p = sc*ss; s.W, s.H = round(w*s.p), round(h*s.p); z = lambda *a: np.zeros((s.H, s.W, *a), np.float32); s.z, s.m, s.t, s.a = z(), np.zeros((s.H, s.W), np.uint8), np.ones((s.H, s.W, 3), np.float32), z(); s.g = z(3)
        s.X = (np.arange(s.W, dtype=np.float32)+.5)/s.p + x0; s.Y = y0 + h - (np.arange(s.H, dtype=np.float32)+.5)/s.p
    def mask(s, fn):
        """fn(ctx) draws in screen pixels, y upwards. Gives 0..1."""
        S = cairo.ImageSurface(cairo.FORMAT_A8, s.W, s.H); c = cairo.Context(S); c.scale(s.p, -s.p); c.translate(-s.x0, -(s.y0+s.h)); c.set_source_rgba(0, 0, 0, 1); c.set_line_join(cairo.LINE_JOIN_MITER); fn(c); S.flush(); return np.frombuffer(S.get_data(), np.uint8).reshape(s.H, S.get_stride())[:, :s.W].astype(np.float32)/255
    def dist(s, k): return cv2.distanceTransform((k > .5).astype(np.uint8), cv2.DIST_L2, cv2.DIST_MASK_PRECISE)/s.p
    def poly(s, pts, close=True):
        def f(c): c.move_to(*pts[0]); [c.line_to(*q) for q in pts[1:]]; close and c.close_path(); c.fill()
        return s.mask(f)
    def line(s, pts, w, close=False, cap=cairo.LINE_CAP_BUTT, join=cairo.LINE_JOIN_MITER):
        def f(c): c.set_line_width(w); c.set_line_cap(cap); c.set_line_join(join); c.move_to(*pts[0]); [c.line_to(*q) for q in pts[1:]]; close and c.close_path(); c.stroke()
        return s.mask(f)
    def lay(s, k, m, z=0., bw=1.0, bh=.8, prof="round", col=None, over=True, d=None):
        """Lays a piece on: k its mask, z where its foot stands, bh how high it swells over a rim bw wide."""
        on = k > .5
        if not on.any(): return s
        t = np.clip((s.dist(k) if d is None else d)/max(bw, 1e-3), 0, 1); f = np.sqrt(np.clip(1-(1-t)**2, 0, 1)) if prof == "round" else t if prof == "slope" else t*t*(3-2*t) if prof == "soft" else np.ones_like(t); v = z + bh*f; on = on if over else on & (v > s.z); s.z = np.where(on, v, s.z); s.m[on] = IDX[m]; s.t[on] = 1 if col is None else lin(col) if isinstance(col, str) else (col[on] if getattr(col, "ndim", 1) == 3 else col); s.a = np.maximum(s.a, k); return s
    def raw(s, on, v, m, col=None): s.z = np.where(on, v, s.z); s.m[on] = IDX[m]; s.t[on] = 1 if col is None else lin(col) if isinstance(col, str) else col; s.a = np.maximum(s.a, on.astype(np.float32)); return s
    def close(s, k, r):
        """Fills the inner corners of an outline with a round of radius r, so that joined shapes flow into each other."""
        e = int((r+3)*s.p); K = cv2.copyMakeBorder(k, e, e, e, e, cv2.BORDER_CONSTANT); K[-e:, e:-e] = k[-1:] if k[-1].any() else 0; K[e:-e, :e] = k[:, :1] if k[:, 0].any() else 0
        o = cv2.distanceTransform((K <= .5).astype(np.uint8), cv2.DIST_L2, cv2.DIST_MASK_PRECISE)/s.p; big = (o < r).astype(np.uint8); i = cv2.distanceTransform(big, cv2.DIST_L2, cv2.DIST_MASK_PRECISE)/s.p; q = np.clip((i-r)*s.p+.5, 0, 1).astype(np.float32)[e:-e, e:-e]; return np.maximum(q, k)
    def grid(s): return np.meshgrid(s.X, s.Y)
    def ring(s, cx, cy, r0, r1, m, z=1.2, bh=None, col=None, a0=0, a1=360, prof="round"):
        w = abs(r0-r1); k = s.mask(lambda c: (c.set_line_width(w), c.arc(cx, cy, (r0+r1)/2, math.radians(a0), math.radians(a1)), c.stroke())); return s.lay(k, m, z, w/2, w*.55 if bh is None else bh, prof, col)
    def dot(s, cx, cy, r, m, z=1.2, bh=None, col=None, prof="round"): return s.lay(s.mask(lambda c: (c.arc(cx, cy, r, 0, 7), c.fill())), m, z, r, r*.7 if bh is None else bh, prof, col)
    def cut(s, k, dep=.4, bw=.5, stain=None, al=.8):
        """Engraves: takes height away, and may leave colour in the groove."""
        t = np.clip(s.dist(k)/bw, 0, 1); s.z = s.z - dep*t*(k > .5)
        if stain is not None: w = (k*al)[..., None]; s.t = s.t*(1-w) + w*(lin(stain) if isinstance(stain, str) else stain)
        return s
    def tone(s, f, where=None): s.t = s.t*(f[..., None] if f.ndim == 2 else f) if where is None else np.where(where[..., None], s.t*(f[..., None] if f.ndim == 2 else f), s.t); return s
    def light(s, k, col, w=3., st=1.):
        """Something here shines: a soft light on what lies round it."""
        q = max(1, s.p//2); a = cv2.resize(k, None, fx=1/q, fy=1/q, interpolation=cv2.INTER_AREA); b = sum(cv2.GaussianBlur(a, (0, 0), w*m*s.p/q)*f for m, f in ((.45, .55), (1.4, .5), (3.6, .45))); s.g += cv2.resize(b, (s.W, s.H), interpolation=cv2.INTER_LINEAR)[..., None]*lin(col)*st; return s
    def done(s, name=None, shadow=.55, shw=7, sho=(0, -3), expo=1.0, op=1.0, thin=()):
        z = s.z.astype(np.float32); ao = np.ones_like(z); p = s.p
        for w, k in ((1.2, .55), (3.2, .70), (8., .55)):
            q = 1 if w < 2 else 2 if w < 5 else 4; a = z if q == 1 else cv2.resize(z, None, fx=1/q, fy=1/q, interpolation=cv2.INTER_AREA); b = cv2.GaussianBlur(a, (0, 0), w*p/q); b = b if q == 1 else cv2.resize(b, (s.W, s.H), interpolation=cv2.INTER_LINEAR); ao *= np.clip(1 - k*np.maximum(b-z, 0)/w*1.5, .12, 1)
        b = cv2.GaussianBlur(z, (0, 0), .55*p); cav = np.clip((b-z)*2.4, 0, 1).astype(np.float32); edge = np.clip((z-b)*2.2, 0, 1).astype(np.float32); out = np.zeros((s.H, s.W, 3), np.float32); fp = lambda a: np.ascontiguousarray(a, np.float32).ctypes.data_as(ctypes.POINTER(ctypes.c_float)); ar = (Mat*len(MATS))(*MATS); t = np.ascontiguousarray(s.t, np.float32); ao = ao.astype(np.float32)
        LIB.relief(s.W, s.H, fp(z), s.m.ctypes.data_as(ctypes.POINTER(ctypes.c_uint8)), fp(t), fp(ao), fp(cav), fp(edge), ar, ctypes.c_float(p), F3(*KEY), out.ctypes.data_as(ctypes.POINTER(ctypes.c_float)))
        c = (out + s.g)*expo; c = 1 - np.exp(-c*1.55); c = np.clip(c, 0, 1); a = np.clip(s.a, 0, 1); a = np.where(s.m > 0, a, 0)
        for nm, q in thin: a = np.where(s.m == IDX[nm], a*q, a)
        c *= a[..., None]; n = (round(s.w*s.sc), round(s.h*s.sc)); c = cv2.resize(c, n, interpolation=cv2.INTER_AREA); a = cv2.resize(a, n, interpolation=cv2.INTER_AREA)
        gl = cv2.resize(s.g, n, interpolation=cv2.INTER_AREA)*(1-a)[..., None]; ga = np.clip(gl.max(-1)*1.6, 0, .85); a = a*op
        if shadow: b = cv2.GaussianBlur(cv2.warpAffine(a, np.float32([[1, 0, sho[0]*s.sc], [0, 1, -sho[1]*s.sc]]), n), (0, 0), shw*s.sc*.5)*shadow; A = a + (1-a)*b
        else: A = a
        A2 = A + (1-A)*ga; C = (c*(op) + gl)/np.maximum(A2, 1e-4)[..., None]; C = np.where(C <= .0031308, C*12.92, 1.055*np.maximum(C, 1e-6)**(1/2.4)-.055); im = (np.clip(np.dstack([C, A2]), 0, 1)*255+.5).astype(np.uint8)
        if name: cv2.imwrite(OUT + name + ".png", cv2.cvtColor(im, cv2.COLOR_RGBA2BGRA), [cv2.IMWRITE_PNG_COMPRESSION, 4])
        return im
def view(im, col=(84, 92, 82), fn=None):
    a = im[..., 3:]/255.; o = (im[..., :3]*a + np.array(col)*(1-a)).astype(np.uint8)
    if fn: cv2.imwrite(fn, o[..., ::-1], [1, 92])
    return o
