"""Sheets for weather, ground, damage and the fall."""
import os, sys
os.environ.setdefault("GEO5", "<work>/data/geo5t/")
from dress6 import *
import decal6
from sheets2 import *
O = "<work>/out/s6/"; os.makedirs(O, exist_ok=True); NS = int(os.environ.get("NS", 4)); LOOK = {"al": "alanthor", "fe": "feraldis", "ru": "runai", "ag": "age0", "si": "ruin"}; _C = {}
BK = {0: 0, 1: .35, 2: .65, 3: .85}
def deck(f, w="clear", s=0):
    """The ground picture for a state: its look in this weather, burnt over when it is damaged."""
    a, h = decal6.load(f"Fortress_ground_{LOOK[f[:2]]}_{w}")
    if s: b, _ = decal6.load("Fortress_ground_burnt"); ba = b[..., 3:]*BK[s]; ca = a[..., 3:]*(1-ba); A = ba+ca; a = np.concatenate([(b[..., :3]*ba + a[..., :3]*ca)/np.maximum(A, 1e-4), A], 2).astype(np.float32)
    return a, h
def model(f, s=0, men=False):
    k = (f, s, men)
    if k not in _C:
        if len(_C) > 3: _C.pop(next(iter(_C)))
        _C[k] = Real6(f, data=(make(f, s, cut=False) if os.environ.get("RAW") else load_state(f, s))) if s else Real6(f, men=men)
    return _C[k]
def pic(name, f, s, w, W_, H_, view, ground=None, player="Blue", men=False, deco=True, **k):
    """view: x, y, z, fov, azimuth, pitch, distance."""
    q = model(f, s, men).wear(player); im = shot6(q, W_, H_, view[2], view[3], view[4], view[6], NS, ground, view[5], view[0], view[1], weather=w, decal=deck(f, w, s) if deco else None, **k)["img"]; save(O + name + ".png", im); return im
GAME = lambda z=4.6, fov=27.0, az=-45: (0, 0, z, fov, az, 47, 37.5)
def grid(items, cols, w, h, cap=54, size=36):
    """items: (picture, caption). Rounded pictures with a line of text under each."""
    P = 14; rows = -(-len(items)//cols); im = Image.new("RGB", (cols*w + (cols-1)*P, rows*(h+cap) + (rows-1)*P), PAGE); d = ImageDraw.Draw(im)
    for i, (n, t) in enumerate(items):
        x, y = (i % cols)*(w+P), (i//cols)*(h+cap+P); a = Image.open(O + n + ".png").convert("RGB").resize((w, h), Image.LANCZOS); rounded(im, a, x, y); d.text((x+4, y+h+6), t, font=font("Medium", size), fill=INK); assert d.textlength(t, font=font("Medium", size)) < w, (t, w)
    return im
def sheet(title, blocks, out, W_=1664, M_=32):
    H = 150 + sum((76 if t else 0) + b.height + 30 for t, b in blocks) + 10; im = Image.new("RGB", (W_, H), PAGE); d = ImageDraw.Draw(im); d.text((M_+2, 32), title, font=font("Bold", 70), fill=INK); y = 146
    for t, b in blocks:
        if t: d.text((M_+4, y+4), t, font=font("Bold", 48), fill=INK); y += 76
        im.paste(b, (M_, y)); y += b.height + 30
    im.save(out, quality=90, subsampling=0); print(out, im.size, round(os.path.getsize(out)/1e6, 2), "MB")
if __name__ == "__main__":
    w = sys.argv[1:]
    if "first" in w:
        for n, f, s, we, z, fov in () if "again" in w else (("f1", "ru3", 0, "rain", 5.4, 30), ("f2", "al3", 0, "snow", 5.0, 29), ("f3", "age01", 0, "dust", 3.9, 26), ("f4", "fe3", 0, "ash", 5.2, 30), ("f5", "fe3", 0, "clear", 5.2, 30), ("f6", "fe3", 1, "clear", 5.2, 30), ("f7", "fe3", 2, "clear", 5.2, 30), ("f8", "fe3", 3, "clear", 5.2, 30)): t = time.time(); pic(n, f, s, we, 900, 900, GAME(z, fov)); print(n, round(time.time()-t, 1), "s", flush=True)
        w_ = 793; sheet("Weather and damage, first look", [("Four weathers, each with its own ground", grid([("f1", "Rain: Runai 3"), ("f2", "Snow: Alanthor 3"), ("f3", "Dust: Age 0"), ("f4", "Ash: Feraldis 3")], 2, w_, w_)), ("Damage to rubble, Feraldis 3", grid([("f5", "Whole"), ("f6", "Damaged"), ("f7", "Badly damaged"), ("f8", "Rubble round the old stones")], 2, w_, w_))], "<work>/out/Fortress_weather_damage_look.jpg")
