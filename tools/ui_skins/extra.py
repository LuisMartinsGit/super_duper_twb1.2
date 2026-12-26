"""What every look shares: the four formations, the three stores, the dark that rises from an edge."""
from look import *
from paths import HERE, ICONS
SHAPE = dict(box=[(x, y) for x in (-1, 0, 1) for y in (-1, 0, 1)], line=[(x*.8, y*.8) for x in (-2, -1, 0, 1, 2) for y in (-.5, .5)], wedge=[(0, 1.2), (-.65, .4), (.65, .4), (-1.3, -.4), (0, -.4), (1.3, -.4), (-1.95, -1.2), (-.65, -1.2), (.65, -1.2), (1.95, -1.2)], stagger=[(x+(.5 if y % 2 else 0)-.25, y*.9) for x in (-1.5, -.5, .5, 1.5) for y in (-1, 0, 1)])
for n, p in SHAPE.items():
    k = 8; w = 28; S = cairo.ImageSurface(cairo.FORMAT_A8, w*2*k, w*2*k); c = cairo.Context(S); c.scale(2*k, 2*k); [(c.new_path(), c.arc(14+5*a, 14-5.4*b, 1.6, 0, 7), c.fill()) for a, b in p]; S.flush(); a = np.frombuffer(S.get_data(), np.uint8).reshape(w*2*k, S.get_stride())[:, :w*2*k]; im = np.full((w*2, w*2, 4), 255, np.uint8); im[..., 3] = cv2.resize(a, (w*2, w*2), interpolation=cv2.INTER_AREA); save("all/form_"+n, im)
for n, f in (("res_Supplies", ICONS+"Resoueces/Supplies.png"), ("res_Iron", ICONS+"Resoueces/Iron.png"), ("res_Veilstone", HERE+"/src/veilstone.png")):
    im = cv2.imread(f, -1); print(n, im.shape); a = im[..., 3]; ys, xs = np.where(a > 8); q = max(ys.max()-ys.min(), xs.max()-xs.min())+1; cy, cx = (ys.max()+ys.min())//2, (xs.max()+xs.min())//2; h = q//2+2; b = cv2.copyMakeBorder(im, h, h, h, h, cv2.BORDER_CONSTANT); im = b[cy:cy+2*h, cx:cx+2*h]; f = im.astype(F); f[..., :3] *= f[..., 3:]/255; f = cv2.resize(f, (96, 96), interpolation=cv2.INTER_AREA); f[..., :3] = f[..., :3]/np.maximum(f[..., 3:]/255, 1e-3); cv2.imwrite(OUT+"all/"+n+".png", f.clip(0, 255).astype(np.uint8))
# darkness that rises from an edge and thins out: cut in nine, so that its ends stay whole however wide it is laid
t = np.linspace(0, 1, 256, dtype=F)[:, None]; im = np.full((256, 32, 4), 255, np.uint8); im[..., 3] = (t*t*(3-2*t)*255 + .5).astype(np.uint8); save("all/shade", im)
