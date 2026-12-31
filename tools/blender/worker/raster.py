"""raster.py - pictures of meshes without a graphics card: a depth buffer, and light worked out from normals."""
import numpy as np
from numba import njit
F = np.float32


@njit(cache=True)
def _fill(X, Y, Z, T, W, H):
    ids = np.full((H, W), -1, np.int32); zb = np.full((H, W), np.inf, np.float32); bc = np.zeros((H, W, 2), np.float32)
    for t in range(len(T)):
        i, j, k = T[t]; x0, y0, x1, y1, x2, y2 = X[i], Y[i], X[j], Y[j], X[k], Y[k]; ar = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0)
        if ar == 0: continue
        xa = max(int(np.floor(min(x0, x1, x2))), 0); xb = min(int(np.ceil(max(x0, x1, x2))), W - 1); ya = max(int(np.floor(min(y0, y1, y2))), 0); yb = min(int(np.ceil(max(y0, y1, y2))), H - 1)
        for y in range(ya, yb + 1):
            for x in range(xa, xb + 1):
                px = x + .5; py = y + .5; w1 = ((px - x0) * (y2 - y0) - (x2 - x0) * (py - y0)) / ar; w2 = ((x1 - x0) * (py - y0) - (px - x0) * (y1 - y0)) / ar; w0 = 1 - w1 - w2
                if w0 < 0 or w1 < 0 or w2 < 0: continue
                z = w0 * Z[i] + w1 * Z[j] + w2 * Z[k]
                if z < zb[y, x]: zb[y, x] = z; ids[y, x] = t; bc[y, x, 0] = w1; bc[y, x, 1] = w2
    return ids, zb, bc


def camera(target, yaw, pitch, dist):
    """Looks at target from yaw degrees round him (0: from ahead) and pitch above the level."""
    y, p = np.radians(yaw), np.radians(pitch); back = np.array([np.sin(y) * np.cos(p), np.sin(p), np.cos(y) * np.cos(p)]); eye = np.asarray(target, float) + back * dist
    right = np.cross([0, 1, 0], back); right /= np.linalg.norm(right); up = np.cross(back, right); return eye, right, up, back


def shoot(meshes, target, yaw=20, pitch=8, dist=3., w=480, h=600, fov=24, light=(-.45, .75, .5), flat=None, bg=(.33, .39, .21), ortho=None, want="rgb"):
    """meshes: [(corners, faces, normals, colour (3,) or per corner (n, 3) or None)]. A clay picture, or with want='buf' what lies behind it."""
    eye, right, up, back = camera(target, yaw, pitch, dist); V = []; T = []; N = []; C = []; o = 0
    for v, f, n, c in meshes:
        V.append(v); T.append(f + o); N.append(n); C.append(np.broadcast_to(np.asarray((.74, .72, .70) if c is None else c, F), (len(v), 3))); o += len(v)
    V = np.concatenate(V).astype(F); T = np.concatenate(T).astype(np.int32); N = np.concatenate(N).astype(F); C = np.concatenate(C).astype(F); q = V - eye.astype(F); x = q @ right.astype(F); y = q @ up.astype(F); z = -(q @ back.astype(F))
    if ortho: s = h / ortho; X = w / 2 + x * s; Y = h / 2 - y * s
    else: s = (h / 2) / np.tan(np.radians(fov) / 2); X = w / 2 + x / z * s; Y = h / 2 - y / z * s
    ids, zb, bc = _fill(X.astype(F), Y.astype(F), z.astype(F), T, w, h); hit = ids >= 0; t = T[np.maximum(ids, 0)]; w1, w2 = bc[..., 0:1], bc[..., 1:2]; w0 = 1 - w1 - w2
    n = N[t[..., 0]] * w0 + N[t[..., 1]] * w1 + N[t[..., 2]] * w2; n /= np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-9); c = C[t[..., 0]] * w0 + C[t[..., 1]] * w1 + C[t[..., 2]] * w2
    if want == "buf": return dict(hit=hit, n=n, c=c, z=zb, ids=ids, bc=bc)
    from scipy.ndimage import gaussian_filter
    l = np.asarray(light, float); l = (l[0] * right + l[1] * up + l[2] * back); l /= np.linalg.norm(l); key = np.clip(n @ l.astype(F), 0, 1); fill = np.clip(n @ (-.6 * right + .2 * up + .5 * back).astype(F), 0, 1); sky = .5 + .5 * (n @ np.array([0, 1, 0], F))
    rim = np.clip(1 - n @ back.astype(F), 0, 1) ** 3; zf = np.where(hit, zb, np.nan); zm = np.where(hit, zb, np.nanmax(zf) if hit.any() else 0)
    cav = np.clip((gaussian_filter(zm, 5) - zm) * (40 / max(dist, .3)) * 3, -.42, .12) + np.clip((gaussian_filter(zm, 1.6) - zm) * (40 / max(dist, .3)) * 5, -.25, .10)
    sh = (.20 + .62 * key + .16 * fill + .22 * sky) * (1 + cav) + .10 * rim
    img = (c if flat is None else np.asarray(flat, F)) * sh[..., None]; img = np.where(hit[..., None], img, np.asarray(bg, F)); return np.clip(img, 0, 1) ** (1 / 1.0)


def sheet(images, cols, path):
    from PIL import Image
    h = max(i.shape[0] for i in images); w = max(i.shape[1] for i in images); rows = -(-len(images) // cols); o = np.zeros((rows * h, cols * w, 3), np.uint8)
    for k, i in enumerate(images): o[k // cols * h:k // cols * h + i.shape[0], k % cols * w:k % cols * w + i.shape[1]] = (np.clip(i, 0, 1) * 255 + .5).astype(np.uint8)
    Image.fromarray(o).save(path)
