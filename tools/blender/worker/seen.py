"""seen.py - a sheet of the game (colours as SoldierGradeUndo stored them, cloth as UnitCoatDye reads it) as one sees it
in a match: what to_sheets.py does, the other way round. For pictures that set a soldier of the game beside the Worker."""
import sys
import numpy as np
import wpaths as paths, spearman
from grade import undo, dec, enc
import cloth as CL

_INV = None


def inverse():
    """Stored colour -> seen colour, both as written in a picture."""
    global _INV
    if _INV is None:
        from scipy.interpolate import LinearNDInterpolator, NearestNDInterpolator
        g = np.linspace(0, 1, 34); c = np.stack(np.meshgrid(g, g, g, indexing="ij"), -1).reshape(-1, 3); st = enc(np.clip(undo(dec(c)), 0, 1)); _INV = (LinearNDInterpolator(st, c), NearestNDInterpolator(st, c))
    return _INV


def lab2rgb(lab):
    L, a, b = lab[..., 0], lab[..., 1], lab[..., 2]; fy = (L + 16) / 116; fx = fy + a / 500; fz = fy - b / 200; d = 6 / 29; inv = lambda f: np.where(f > d, f ** 3, 3 * d * d * (f - 4 / 29))
    xyz = np.stack([inv(fx), inv(fy), inv(fz)], -1) * CL.W; return np.clip(xyz @ np.linalg.inv(CL.M).T, 0, 1)


def sheet(albedo, cloth=None, team=(0x2E / 255, 0x70 / 255, 0xE0 / 255)):
    """albedo, cloth: pictures of the game (0..1). Returns the colour sheet as seen, the cloth in a player's colour."""
    lin, near = inverse(); px = albedo.reshape(-1, 3).astype(float); c = lin(px); bad = np.isnan(c).any(1); c[bad] = near(px[bad]); c = c.reshape(albedo.shape)
    if cloth is not None:
        T = np.asarray(team, float); d = CL.lab(dec(T)); L = CL.game(T, cloth[..., 1].astype(float)); k = np.clip(L / max(d[0], 1e-6), 0, 2.2)[..., None]
        dyed = enc(lab2rgb(np.concatenate([L[..., None], np.broadcast_to(d[1:], L.shape + (2,)) * np.clip(k, .35, 1.25)], -1))); m = cloth[..., 0:1] > .5; c = np.where(m, dyed, c)
    return np.clip(c, 0, 1)


if __name__ == "__main__":
    from PIL import Image
    A = spearman.SHEETS
    a = np.asarray(Image.open(A + "Albedo.png").convert("RGB")) / 255.; c = np.asarray(Image.open(A + "Cloth.png").convert("RGBA")) / 255.; s = sheet(a, c); Image.fromarray((s * 255 + .5).astype(np.uint8)).save(paths.OUT + "spearman_seen.png"); print("written", s.shape, "cloth share", float((c[..., 0] > .5).mean()))
    # the way there and back: a seen colour, stored by to_sheets.py's rule and read again
    t = np.array([[.775, .56, .445], [.30, .20, .155], [.37, .43, .52], [.8, .765, .67]]); st = enc(np.clip(undo(dec(t)), 0, 1)); back = inverse()[0](st); print("there and back, greatest difference", float(np.abs(back - t).max()))
