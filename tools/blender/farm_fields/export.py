# python3 export.py models | paint [land,...] | ground : the crops and the ground they grow in as the game takes them (FBX, pictures, a list of sizes).
# Unity's axes from ours: x stays (along the row), z is up there as y, y runs to the back as z.
import sys, os, csv, time
from crops import *
import ready, colour, soil, where, cv2, light as Lt
HOME = where.PROJECT+'/Assets/GameData/TechTree/Civs/Alanthor/Buildings/Farm/Field/'; T = HOME+'Textures/'; PLAN = os.path.dirname(os.path.abspath(__file__))+'/fields.csv'
LAND = {'yiel': 'Savannah', 'forest': 'Forest', 'citadel': 'Citadel', 'hollow': 'Volcano'}
U = lambda p: np.stack([p[..., 0], p[..., 2], p[..., 1]], -1)
jpg = lambda p, a, q=95: cv2.imwrite(p, a if a.ndim == 2 else a[..., ::-1], [cv2.IMWRITE_JPEG_QUALITY, q, cv2.IMWRITE_JPEG_SAMPLING_FACTOR, cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444])
png = lambda p, a: cv2.imwrite(p, a[..., ::-1] if a.shape[2] == 3 else a[..., [2, 1, 0, 3]])


def models():
    import bpy
    from bpy_extras.io_utils import axis_conversion
    os.makedirs(HOME, exist_ok=True); rows = []
    for l in LAND:
        bpy.ops.wm.read_factory_settings(use_empty=True); names, M, uv, dens, s = ready.skinned(l)
        for v, n in enumerate(names):
            A, I = ready.arrays(s, v); P, N, J = U(A[:, :3]), U(A[:, 3:6].astype(np.float64)), U(A[:, 8:11]); N /= np.linalg.norm(N, axis=1, keepdims=True); me = bpy.data.meshes.new('%s %s' % (LAND[l], n)); me.from_pydata([tuple(map(float, p)) for p in P*np.array([-1, 1, 1])], [], [tuple(map(int, t)) for t in I])      # the file is right-handed: Unity turns x round on the way in
            me.polygons.foreach_set('use_smooth', np.ones(len(I), bool)); q = I.ravel()
            for name, w in (('UVMap', A[:, 6:8]), ('Joint', J[:, :2]), ('Grows', np.c_[J[:, 2], A[:, 11]])): me.uv_layers.new(name=name).data.foreach_set('uv', w[q].astype(np.float32).ravel())
            me.normals_split_custom_set([tuple(map(float, x)) for x in N[q]*np.array([-1, 1, 1])]); me.validate(); assert len(me.polygons) == len(I)
            o = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(o); o.matrix_world = axis_conversion(to_forward='-Z', to_up='Y').to_4x4().inverted(); rows.append([me.name]+['%.3f' % c for c in (*P.min(0), *P.max(0))]+[len(I), FIELD[l][n.startswith('Low')].__name__.rstrip('1')])
        p = HOME+LAND[l]+' Crops.fbx'; bpy.ops.export_scene.fbx(filepath=p, use_selection=False, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=False, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False); print(p, os.path.getsize(p)//1024, 'KB', flush=True)
    with open(PLAN, 'w', newline='') as h: w = csv.writer(h, lineterminator='\n'); w.writerow(['mesh', 'min x', 'min y', 'min z', 'max x', 'max y', 'max z', 'triangles', 'what it is']); w.writerows(rows)


def paint(lands):
    for l in lands:
        t = time.time(); s = ready.skinned(l)[4]; p = T+LAND[l]+'/'; os.makedirs(p, exist_ok=True); jpg(p+'Crops.jpg', s.picture(colour.paint(s, l))); jpg(p+'Crops Young.jpg', s.picture(colour.paint(s, l, True)))
        q, m, o = colour.snowed(s); g = s.picture_grey(o); jpg(p+'Crops Snow.jpg', s.picture(q), 92); jpg(p+'Crops Snow Lies.jpg', np.dstack([g, s.picture_grey(m), np.zeros_like(g)]), 94); print(l, '%.0fs' % (time.time()-t), flush=True)


def ground():
    for l in LAND: p = T+LAND[l]+'/'; os.makedirs(p, exist_ok=True); a, b, c = soil.pictures(l); jpg(p+'Soil.jpg', a); jpg(p+'Soil Shape.jpg', b); print('soil', l, flush=True)
    png(T+'Soil Snow.png', c); a, b = soil.channel_pictures(); jpg(T+'Channel.jpg', a); png(T+'Channel Shape.png', b)


if __name__ == '__main__': {'models': models, 'ground': ground}.get(sys.argv[1], lambda: paint(sys.argv[2].split(',') if len(sys.argv) > 2 else list(LAND)))()
