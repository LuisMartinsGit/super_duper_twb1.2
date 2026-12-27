"""What the small economy buildings of Feraldis share (4 x 4 m: Hut, Labor Camp, Mine): the halls' kit at half the size, and parts of rusted iron. Black stone below, riveted plates above, nothing of raw timber (age0/skin_fe.py)."""
from kit_fh import *
from fe5 import treadwheel, chute
from dug0 import hollow0, lumps0
girder = lambda a, b, w=.15, h=None, up=(0, 0, 1), name="girder": beam(a, b, w, h or w*1.15, name=name, up=up)
def plates(x0, x1, y0, y1, z, t=.09, name="iron deck", n=.95):
    """A floor of iron plates, a few pieces, so that it comes apart in plates."""
    kx, ky = max(1, round((x1-x0)/n)), max(1, round((y1-y0)/n)); wx, wy = (x1-x0)/kx, (y1-y0)/ky; [box(wx-.012, wy-.012, t, (x0+wx*(i+.5), y0+wy*(j+.5), z-t), "fplank", 0, name) for i in range(kx) for j in range(ky)]
def tread(p, s, k=3):
    """The treadwheel at s times its size, standing at p. k = 3: its axle along x, else along y."""
    M_ = ctx["T"]; ctx["T"] = M_ @ Matrix.Translation(V(p)) @ Matrix.Scale(s, 4); treadwheel((0, 0), 0, k); ctx["T"] = M_
def ironbin(p, r=.26, h=.32, fill="maize", n=6, s=.11, seed=0, name="iron bin"):
    """A riveted bucket, heaped."""
    x, y, z = p; RAW["lathe"]([(r*.74, 0), (r, h), (r*.86, h), (r*.80, h*.66), (0, h*.62)], 9, p, "rust", name=name, smooth=0); [RAW["lathe"]([(r*k, h*q-.03), (r*k+.022, h*q), (r*k, h*q+.03)], 9, p, "firon", name="bin hoop", smooth=0) for q, k in ((.94, 1.0), (.30, .84))]; R = random.Random(seed*5+1)
    lumps0("bin fill", [(x + (r*.55*C(360*i/(n-1)) if i < n-1 else 0), y + (r*.55*Sn(360*i/(n-1)) if i < n-1 else 0), z + h*.88 + (s*.7 if i == n-1 else 0), s*R.uniform(.88, 1.12)) for i in range(n)], fill, 6)
def ladder(a, b, w=.36, side=(1, 0, 0), n=None):
    """Two iron rails and their rungs."""
    a, b, s = V(a), V(b), V(side).normalized()*w/2; [RAW["bar"](a+s*g, b+s*g, .055, .075, "firon", "ladder rail", tuple(s)) for g in (-1, 1)]; n = n or max(3, round((b-a).length/.30)); [RAW["bar"](a.lerp(b, (i+.6)/(n+.2))-s, a.lerp(b, (i+.6)/(n+.2))+s, .05, .05, "rust", "ladder rung") for i in range(n)]
def tripod_bell(p, h=1.0, s=1.0):
    """A bell of dark iron in its frame: work begins and ends when it says so."""
    x, y, z = p; [girder((x+g*.34*s, y, z), (x+g*.24*s, y, z+h), .085*s, name="bell post", up=(0, 1, 0)) for g in (-1, 1)]; girder((x-.40*s, y, z+h), (x+.40*s, y, z+h), .10*s, name="bell beam"); [spike5((x+g*.40*s, y, z+h+.02), (g*.4, 0, 1), .22*s, .045*s) for g in (-1, 1)]
    RAW["lathe"]([(.235*s, -.50*s), (.20*s, -.42*s), (.145*s, -.24*s), (.12*s, -.12*s), (.05*s, -.04*s), (0, -.03*s)], 10, (x, y, z+h-.03), "bronze", name="bell", smooth=0); RAW["lathe"]([(.25*s, -.52*s), (.262*s, -.47*s), (.215*s, -.43*s)], 10, (x, y, z+h-.03), "firon", name="bell rim", smooth=0); RAW["box"](.05*s, .05*s, .14*s, (x, y, z+h-.62*s), "fsteel", 0, "bell tongue")
def smallroof(x0, x1, y0, y1, ze, zr, seed, along="x", dragons=(1, 1), s=.42): gabled(x0, x1, y0, y1, ze, zr, seed, along, s=s, dragons=dragons, gable=.14)
