"""edge_rock.py [preview.jpg] - paints Assets/Shaders/Sky/World Edge Rock.png, the rock the cliffs at a map's edge
show (TWBWorldEdge.shader). Slabs with chamfered edges standing in courses, as the crags on the maps are made; it
repeats every SIDE metres both ways.
  r: how light the paint is (0.5 = the map's own cliff colour), g: how far the face looks to the side, b: how far it
  looks up (both 0.5 = straight out), a: how far it stands out of the cliff (cracks are 0)"""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

SIDE, PX, S = 28.0, 1024, 2             # metres of a tile, its pixels, painted at S times that
N = PX * S
OUT = "Assets/Shaders/Sky/World Edge Rock.png"
rng = np.random.default_rng(907)
m = (np.arange(N, dtype=np.float32) + .5) * SIDE / N      # rows go down the cliff

def wrap(d): return (d + SIDE / 2) % SIDE - SIDE / 2

def noise(beta, seed, sx=1., sy=1.):
    f = np.fft.fft2(np.random.default_rng(seed).normal(size=(N, N)))
    k = np.hypot(np.fft.fftfreq(N)[:, None] * N * sy, np.fft.fftfreq(N)[None] * N * sx); k[0, 0] = 1
    a = np.real(np.fft.ifft2(f / k ** beta * (1 - np.exp(-(k / 3) ** 4))))
    return (a - a.mean()) / a.std()

def around(middle, reach):
    n = min(int(np.ceil(2 * reach / SIDE * N)), N); return (np.arange(n) + int(middle / SIDE * N) - n // 2) % N

def slabs(courses, across, stand, seed, lean=.16):
    """Convex blocks in courses. Returns how far they stand out (m) and which one is seen where."""
    r = np.random.default_rng(seed)
    out, who, k = np.full((N, N), -9., np.float32), np.zeros((N, N), np.int32), 0
    high = SIDE / courses
    for c in range(courses):
        cuts = np.sort((np.arange(across) + r.uniform(-.33, .33, across)) * SIDE / across)
        for i in range(across):
            k += 1
            w = wrap(cuts[(i + 1) % across] - cuts[i]) % SIDE
            x0, y0 = cuts[i] + w / 2, (c + .5) * high + r.uniform(-.20, .20) * high
            xs, ys = around(x0, w * 1.1), around(y0, high * 1.3)                                      # nothing of it is seen farther off
            dx, dy = wrap(m[xs][None] - x0), wrap(m[ys][:, None] - y0)
            dx = dx + dy * r.uniform(-.24, .24)                                                     # none stands quite straight
            a = r.uniform(.25, 1.) * stand
            h = a + dx * r.uniform(-lean, lean) + dy * r.uniform(-.06, .10)                          # its face
            for s, reach in ((-1, w * r.uniform(.30, .52)), (1, w * r.uniform(.30, .52))):           # what broke off its sides
                h = np.minimum(h, a + (reach - s * dx + dy * r.uniform(-.10, .10)) * r.uniform(.8, 2.6))
            h = np.minimum(h, a + (dy + high * r.uniform(.42, .62) + dx * r.uniform(-.35, .35)) * r.uniform(.8, 1.8))   # its shoulder looks up
            h = np.minimum(h, a + (high * r.uniform(.48, .70) - dy + dx * r.uniform(-.25, .25)) * r.uniform(1.5, 3.5))  # and its foot down
            if r.random() < .55:                                                                    # a corner gone
                q = r.uniform(.5, 1.1) * r.choice((-1, 1)); h = np.minimum(h, a + (w * r.uniform(.25, .45) - (dx * np.cos(q) - dy * np.sin(q))) * r.uniform(.5, 1.1))
            at = np.ix_(ys, xs); before = out[at]; t = h > before
            out[at] = np.where(t, h, before); who[at] = np.where(t, k, who[at])
    return out, who

big, a = slabs(3, 8, 1.9, 11)
mid, b = slabs(6, 13, 1.5, 23)
small, c = slabs(12, 25, .62, 37)
h = np.maximum(big, mid - .35)
who = np.where(big >= mid - .35, a, 200 + b)
rubble = small - .30
who = np.where(rubble > h, 600 + c, who); h = np.maximum(h, rubble)
h = np.maximum(h, -.45)
h += noise(2.1, 3) * .016 + ndi.gaussian_filter(noise(1.5, 5, 1, .30), 3, mode="wrap") * .007       # its skin
step = SIDE / N
soft = ndi.gaussian_filter(h, 1.4, mode="wrap")
gy, gx = (np.roll(soft, -1, 0) - np.roll(soft, 1, 0)) / (2 * step), (np.roll(soft, -1, 1) - np.roll(soft, 1, 1)) / (2 * step)
side, up = -gx, gy                      # Y runs down: a face that comes out as it goes down looks up
long_ = np.sqrt(1 + side ** 2 + up ** 2)
side, up = side / long_, up / long_

# The paint: each stone its own tone, light on the edges that stand out, dark where stones meet, streaks of what ran down.
own = np.random.default_rng(3).normal(size=900)[who] * .062
bend = sum(w * (h - ndi.gaussian_filter(h, r, mode="wrap")) for r, w in ((3, 1.4), (9, .6), (26, .25)))
edge = np.clip(bend, 0, .16) * 1.15
hollow = np.clip(-bend, 0, .30) * 1.25
brush = ndi.gaussian_filter(noise(1.0, 7, .30, 1), (4, 1.1), mode="wrap"); brush /= brush.std()
veins = np.abs(noise(1.9, 13, .8, 1.5)); veins = np.exp(-(veins / .035) ** 2) * (noise(1.6, 17) > .2)
ran = noise(1.5, 19, .12, 1); ran = np.clip(ran - .5, 0, 1.6)
tone = .50 + own + edge - hollow + up * .16 + brush * .024 + noise(1.9, 29) * .034 - ndi.gaussian_filter(veins, 1, mode="wrap") * .05 - ran * .060
deep = np.clip((h + .45) / 2.35, 0, 1)
tone -= (1 - np.clip(deep / .22, 0, 1)) * .14
img = np.stack([tone, side * .5 + .5, up * .5 + .5, deep], -1).clip(0, 1)
img = img.reshape(PX, S, PX, S, 4).mean((1, 3))
Image.fromarray((img * 255 + .5).astype(np.uint8), "RGBA").save(OUT)
print(OUT, "tone %.2f..%.2f, mean %.3f" % (*np.percentile(img[..., 0], (1, 99)), img[..., 0].mean()))

if len(sys.argv) > 1:                   # two by one tiles in the light of the morning
    n = np.dstack([img[..., 1] * 2 - 1, img[..., 2] * 2 - 1]); n = np.dstack([n, np.sqrt(np.clip(1 - (n ** 2).sum(-1), 0, 1))])
    sun = np.array([-.45, .55, .70]); sun /= np.linalg.norm(sun)
    lit = np.clip(n @ sun, 0, 1)[..., None] * np.array([1.25, 1.17, 1.02]) + (.35 + .25 * n[..., 1:2]) * np.array([.75, .88, 1.1])
    look = np.array([.40, .37, .33]) ** 1 * (img[..., :1] * 2) * lit * 1.35
    Image.fromarray((np.tile(look, (1, 2, 1)).clip(0, 1) * 255).astype(np.uint8)).save(sys.argv[1], quality=90)
