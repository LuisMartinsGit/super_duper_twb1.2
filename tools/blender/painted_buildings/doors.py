"""The palisade gate's two leaves become moving parts of their own (kind 4 of TWBPaintedMachines.hlsl), in all three of its files: standing, falling, going up.
The leaves are found by where they are; nothing of them is changed. Run once after pack.py."""
import struct, zlib, sys, numpy as np
B = "<work>/files/bin/"; F = 16/32767; SIZE = dict(b=1, c=1, h=2, H=2, i=4, f=4)
def read(fn):
    b = open(fn, "rb").read(); assert b[:4] == b"TWBP"; v, n, l, L = struct.unpack("<4i", b[4:20]); p = 20; C = []
    for i in range(n): k = b[p]; name = b[p+1:p+1+k].decode(); p += 1+k; kind = chr(b[p]); d = b[p+1]; r, w, at = struct.unpack("<3i", b[p+2:p+14]); C.append([name, kind, d, r, w, at]); p += 14
    raw = zlib.decompress(b[p:], -15); return [[c[0], c[1], c[2], c[3], c[4], raw[c[5]:c[5] + SIZE[c[1]]*c[3]*c[4]]] for c in C]
def write(fn, C):
    h, body, at = b"", b"", 0
    for name, kind, d, r, w, by in C: h += struct.pack("<B", len(name)) + name.encode() + struct.pack("<cBiii", kind.encode(), d, r, w, at); body += by; at += len(by)
    c = zlib.compressobj(9, zlib.DEFLATED, -15); z = c.compress(body) + c.flush(); open(fn, "wb").write(b"TWBP" + struct.pack("<iiii", 1, len(C), len(h), at) + h + z)
def whole(c):
    _, k, d, r, w, by = c; s = SIZE[k]; a = np.frombuffer(by, "u1").reshape(s, w, r).astype("u4"); v = sum(a[i] << (8*i) for i in range(s)); v = np.cumsum(v, 1, dtype="u4") if d else v; return v.astype(dict(b="u1", c="i1", h="i2", H="u2", i="i4")[k]).T.astype("i8")
HINGE, SWING = 1.76, np.radians(88.0)
G = sys.argv[1] if len(sys.argv) > 1 else "palgate"                       # or stakegate, Feraldis' gate
for fn, col, part, pre in ((G + ".twbbuilding", "y", 1, ("",)), (G + "_fall.bytes", "z", 3, ("", "cloth.")), (G + "_build.bytes", "y", 2, ("",))):
    C = read(B + fn); at = {c[0]: c for c in C}; n = at["rows"][3]
    for q in pre:
        p = whole(at[q+"p"]) * F; id = whole(at[q+"id"]).ravel(); x = whole(at[q+"x"]).ravel() if q+"x" in at else None
        if x is not None: p = p + whole(at["mid"])[x]*F
        key = id if x is None else id*4096 + x; u, inv = np.unique(key, return_inverse=True); lo, hi = np.full((len(u), 3), 1e9), np.full((len(u), 3), -1e9); np.minimum.at(lo, inv, p); np.maximum.at(hi, inv, p); m = np.zeros(len(u), int)
        for k, g in ((1, -1), (2, 1)): a, b = (lo[:, 0], hi[:, 0]) if g > 0 else (-hi[:, 0], -lo[:, 0]); m[(a > -.012) & (b < 1.80) & (lo[:, 1] > -.30) & (hi[:, 1] < .30) & (lo[:, 2] > .05) & (hi[:, 2] < 3.0)] = k
        c = at[q+col]; y = np.frombuffer(c[5], "u1").reshape(c[4], c[3]).copy(); assert not c[2] and (y[part] == 0).all(); y[part] = m[inv]; c[5] = y.tobytes(); print(fn, q or "-", "pieces of the left and the right leaf", int((m == 1).sum()), int((m == 2).sum()), "corners", int((m[inv] > 0).sum()))
        if q == "": print("   from", np.round(lo[m > 0].min(0), 2), "to", np.round(hi[m > 0].max(0), 2))
    c = at["movers"]; assert c[3] == 0; c[3] = 2; c[5] = np.array([[-HINGE, 0, 0, 4, 0, 0, 1, 1, SWING, 0, 0, 0, 0, 0, 1, 0], [HINGE, 0, 0, 4, 0, 0, 1, 1, -SWING, 0, 0, 0, 0, 0, 1, 0]], "<f4").tobytes(); write(B + fn, C)
