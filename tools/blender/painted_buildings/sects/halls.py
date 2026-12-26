"""What the sects' four halls share: the paved court with the sect's sign round it, and Alanthor's own way of building a vault: dressed stone, red columns, a skirt of
black tile with a toothed gold eave, the owner's bands and banners."""
from crystal import *
from signs import shine, sign
P = 3.97                                                  # half the plot
def court(m, seed=7):
    foundation(P, P, 3.3, 5, -.02, seed=seed)
    with group("Court"): pave(-P+.02, -P+.02, P-.02, P-.02, 7, 7, -.02, .10, seed, "stone2", wild=.012); sign(m, 3.72, .40, .085, .088, True)
def square(h): return [(-h, -h), (h, -h), (h, h), (-h, h)]                                 # its sides run front, right, back, left, the outside on their right
def sides(h): q = square(h); return list(zip(q, q[1:] + q[:1]))
def vault(w, h, eave, rise, ring_, door=1.5, top=2.05, m="ashlar", seed=11, rows=3, bands=True, windows=((1, 0), (2, 0), (3, 0)), own=()):
    """A square house, w half its side, h high, a doorway in its front; round its head a skirt of tile from eave (half) up to ring_ (half), where what it carries begins."""
    q = sides(w)
    with group("Vault walls"):
        box(2*w-.62, 2*w-.62, h-.06, (0, 0, .04), "dstone", "wall core")
        for i, (a, b) in enumerate(q): courses(a, b, .06, h, rows, 1.12, .36, m, seed+i, skip=((w-door/2, w+door/2, 0, top),) if i == 0 and door else ())
        box(2*w+.10, 2*w+.10, .12, (0, 0, h), "wstone", "string course"); box(2*w-.06, 2*w-.06, .24, (0, 0, h+.12), "dkiron", "upper wall")
    with group("Vault columns"):
        for x, y in square(w+.10): post((x, y, .06), h+.18, .165, 11)
        for i in range(4):
            with place(Rz(90*i)): [post((g*x, -w-.10, .06), h+.18, .135, 10) for x in ((door/2+.32,) if i == 0 and door else (w*.36,)) for g in (-1, 1)]
    with group("Vault bands"):
        for i, (a, b) in enumerate(q):
            a, b = V(a), V(b); u = unit(b-a); L = np.linalg.norm(b-a)
            if bands: [band(a+u*s, a+u*e, h-.42, .20, .075, 0, .0) for s, e in (((.30, w-door/2-.52), (w+door/2+.52, L-.30)) if i == 0 and door else ((.30, w*.64-.16), (w*.64+.16, w*1.36-.16), (w*1.36+.16, L-.30)))]
            for k, x in windows:
                if k == i:
                    with place(Rz(90*i)): lattice((x, -w-.004, 1.0), 0, .60, .78)
    with group("Vault eaves"): [brackets(a, b, h+.14, 9, .26, .14, -.02) for a, b in q]
    with group("Vault roof"): hip_roof((0, 0), eave, eave, ring_, ring_, h+.34, h+.34+rise, .52, ridge=False, own=own)
def portal(w, m, door=1.5, top=2.05, y=None):
    """The doorway: stone jambs and lintel, two red leaves bound in iron, on them a seal of the sect's crystal. Steps before it."""
    y = -w if y is None else y
    with group("Portal"):
        [block(.30, .50, top+.05, (g*(door/2+.02), y+.12, .06), 0, "wstone", .04, "door jamb", back=True) for g in (-1, 1)]; block(door+.62, .58, .34, (0, y+.10, top+.02), 0, "wstone", .045, "door lintel", back=True); box(door+.68, .10, .07, (0, y-.20, top+.32), "gold", "lintel line")
        [block(door+.30-.30*i, .34, .11, (0, y-.52+.26*i, .05+.10*i), 0, "stone2", .03, "door step", back=True) for i in range(2)]
    with group("Door"):
        box(door-.20, .10, top-.10, (0, y+.26, .08), "dkiron", "door frame")
        for g in (-1, 1): box(door/2-.16, .09, top-.22, (g*(door/4-.035), y+.19, .12), "red", "door leaf"); [box(door/2-.18, .05, .11, (g*(door/4-.035), y+.13, z), "dkiron", "door strap") for z in (.34, 1.42)]; [box(.09, .05, .09, (g*x, y+.11, z), "gold", "door stud") for x in (door*.18, door*.36) for z in (.35, 1.43)]
        T = at((0, y+.12, .98), 0, 90); lathe([(.34, 0), (.34, .05), (.28, .08)], 12, m="gold", T=T, name="seal ring", smooth=0); gem([V(.26*C(60*k+30), .26*S(60*k+30), .05) for k in range(6)] + [V(.12*C(60*k), .12*S(60*k), .16) for k in range(6)], m, "seal", T, tones="h")
def banners(w, h, xs, l=1.35, wd=.60):
    with group("Banners"): [banner((x, -w-.17, h-.05), (1, 0, 0), wd, l) for x in xs]
def drum(h, z, m="wstone", t=.50, plate=True):
    """The stone seat on the roof that carries the sculpture: a gold line, the owner's plates."""
    with group("Drum"):
        frus(2*h+.16, 2*h+.16, 2*h, 2*h, t, (0, 0, z), m, "drum stone"); box(2*h+.14, 2*h+.14, .075, (0, 0, z+t), "gold", "drum line"); block(2*h+.06, 2*h+.06, .16, (0, 0, z+t+.075), 0, m, .05, "drum head", back=True)
        if plate:
            for i in range(4):
                with place(Rz(90*i)): box(h*.92, .07, t*.52, (0, -h-.06, z+t*.22), "player", "drum plate"); [box(.09, .10, t*.68, (g*h*.48, -h-.065, z+t*.14), "gold", "plate end") for g in (-1, 1)]
    return z + t + .235
