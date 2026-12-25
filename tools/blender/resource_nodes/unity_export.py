# python3 unity_export.py models | paint [land,...] | beds : the 48 nodes as the game takes them (FBX, pictures, a list of sizes).
# Unity's axes from ours: x stays, z is up there as y, y runs north as z.
import sys, os, csv, time
import numpy as np, cv2
import setup, where, weather as we, light as Lt, paint as pt, ground as gr
from kits import *
R = where.ART; T = R+'Textures/'; PLAN = where.PLAN
LAND = {'yiel': 'Savannah', 'forest': 'Forest', 'citadel': 'Citadel', 'hollow': 'Volcano'}; KIND = {'supply': 'Supplies', 'iron': 'Iron', 'veilstone': 'Veilstone'}; WNAME = {'rain': 'Rain', 'snow': 'Snow', 'dust': 'Dust', 'ash': 'Ash'}
U = lambda p: np.stack([p[..., 0], p[..., 2], p[..., 1]], -1)      # our metres to Unity's
b8 = lambda a: (np.clip(a, 0, 1)*255+.5).astype(np.uint8)
small = lambda a, n: cv2.resize(a, (n, n), interpolation=cv2.INTER_AREA)
jpg = lambda p, a, q: cv2.imwrite(p, a if a.ndim == 2 else a[..., ::-1], [cv2.IMWRITE_JPEG_QUALITY, q, cv2.IMWRITE_JPEG_SAMPLING_FACTOR, cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444])


def models():
    import bpy
    from bpy_extras.io_utils import axis_conversion
    os.makedirs(R, exist_ok=True); os.makedirs(PLAN, exist_ok=True); rows = []
    for l in LANDS:
        for r in RES:
            bpy.ops.wm.read_factory_settings(use_empty=True); M, uv, dens, s = setup.ready(l, r); we.places(s); lift = np.concatenate([(we.lifted(s, m, v, 1.)-m.arrays()[0])[:, 2] for v, m in enumerate(M)]); assert len(lift) == len(s.V); nm = '%s %s' % (LAND[l], KIND[r])
            for v in range(4):
                f = s.fpart == v; F = s.F[f]; used, I = np.unique(F, return_inverse=True); I = I.reshape(-1, 3); P = U(s.V[used]); N = U(s.cn[f].astype(np.float64)); N /= np.linalg.norm(N, axis=-1, keepdims=True)
                me = bpy.data.meshes.new('%s %s' % (nm, 'ABCD'[v])); B = P*np.array([-1, 1, 1])                                  # the file is right-handed: Unity turns x round on the way in
                me.from_pydata([tuple(map(float, p)) for p in B], [], [tuple(map(int, t[::1])) for t in I]); me.polygons.foreach_set('use_smooth', np.ones(len(I), bool))
                a = me.uv_layers.new(name='UVMap'); a.data.foreach_set('uv', s.uv[f].astype(np.float32).ravel()); b = me.uv_layers.new(name='Lift'); q = np.zeros((len(I)*3, 2), np.float32); q[:, 0] = np.clip(lift[F].ravel(), 0, 1); b.data.foreach_set('uv', q.ravel())
                me.normals_split_custom_set([tuple(map(float, n)) for n in (N.reshape(-1, 3)*np.array([-1, 1, 1]))]); assert len(me.polygons) == len(I); me.validate(); assert len(me.polygons) == len(I)
                o = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(o); o.matrix_world = axis_conversion(to_forward='-Z', to_up='Y').to_4x4().inverted()
                rows.append([me.name]+['%.3f' % c for c in (*P.min(0), *P.max(0))]+[len(I), NAMES[l, r][v]])
            bpy.ops.export_scene.fbx(filepath=R+nm+'.fbx', use_selection=False, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=False, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False, use_custom_props=False)
            print(nm, os.path.getsize(R+nm+'.fbx')//1024, 'KB', flush=True)
    with open(PLAN+'nodes.csv', 'w', newline='') as h: w = csv.writer(h); w.writerow(['mesh', 'min x', 'min y', 'min z', 'max x', 'max y', 'max z', 'triangles', 'what it is']); w.writerows(rows)


def paint(lands):
    for l in lands:
        os.makedirs(T+LAND[l], exist_ok=True)
        for r in RES:
            t = time.time(); M, uv, d, s = setup.ready(l, r); c, g = pt.paint(s, l, r); we.places(s); shine = g.max() > 0; p = T+LAND[l]+'/'+KIND[r]; jpg(p+'.jpg', s.picture(c), 95)
            if shine: jpg(p+' Glow.jpg', small(s.picture_grey(g), 1024), 95)
            for w in we.WX[1:]:
                F, G, o = we.weathered(s, l, r, w, c, g); jpg(p+' %s.jpg' % WNAME[w], small(s.picture(F), 1024), 94); o = small(s.picture_grey(o), 1024); jpg(p+' %s Arrival.jpg' % WNAME[w], np.dstack([o, small(s.picture_grey(G), 1024), np.zeros_like(o)]) if shine else o, 95)
            print(l, r, '%.0fs' % (time.time()-t), flush=True)


def beds():
    import bed
    for l in LANDS:
        os.makedirs(T+LAND[l], exist_ok=True)
        for w in we.WX:
            c, t, g, a, o = bed.sheet(l, w, 1024 if w == 'clear' else 1024); p = T+LAND[l]+'/Bed'; k = b8(Lt.l2s(c))
            if w == 'clear': jpg(p+'.jpg', k, 95); q = [cv2.resize(b8(v), (1024, 1024), interpolation=cv2.INTER_AREA) for v in (t[..., 0]*.5+.5, t[..., 1]*.5+.5, g[..., 0], a[..., 0])]; cv2.imwrite(p+' Shape.png', np.dstack([q[2], q[1], q[0], q[3]]))
            else: jpg(p+' %s.jpg' % WNAME[w], small(k, 1024), 94); jpg(p+' %s Arrival.jpg' % WNAME[w], np.dstack([small(b8(o[..., 0]), 1024), small(b8(g[..., 0]), 1024), np.zeros((1024, 1024), np.uint8)]) if g.max() > 0 else small(b8(o[..., 0]), 1024), 92)
        print('bed', l, flush=True)


if __name__ == '__main__': {'models': models, 'beds': beds}.get(sys.argv[1], lambda: paint(sys.argv[2].split(',') if len(sys.argv) > 2 else list(LANDS)))()
