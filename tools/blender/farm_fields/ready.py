# ready.py : a land's crops laid out on one picture with the light on them. Kept on disk, so that the paint can be tried again and again.
import os, pickle
from crops import *
import atlas, skin, where
SIZE = 1024


def skinned(land, fresh=False, size=SIZE):
    """Names, models, unwrap, texels a metre, texels."""
    p = '%s/crops_%s_%d.pkl' % (where.WORK, land, size)
    if not fresh and os.path.exists(p) and os.path.getmtime(p) > os.path.getmtime(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'crops.py')): return pickle.load(open(p, 'rb'))
    L = plants(land); M = [m for _, m in L]; uv, d = atlas.layout(M, size, 2); s = skin.Skin(M, uv, size); o = ([n for n, _ in L], M, uv, d, s); pickle.dump(o, open(p, 'wb'), 4); return o


def arrays(s, v):
    """Of the v-th model, its corners welded: place, normal, uv, joint, late; triangles."""
    f = np.nonzero(s.fpart == v)[0]; F = s.F[f]; P = s.V[F].reshape(-1, 3); N = s.cn[f].reshape(-1, 3); U = s.uv[f].reshape(-1, 2); c = np.repeat(s.fcomp[f], 3); J = np.array([s.comps[k]['joint'] for k in c]); late = np.array([s.comps[k]['late'] for k in c]); A = np.c_[P, N, U, J, late].astype('f4')
    q = np.round(A*np.array([1e4]*3+[200]*3+[8192]*2+[1e4]*3+[1e3])).astype(np.int64); _, first, inv = np.unique(q, axis=0, return_index=True, return_inverse=True); return A[first], inv.reshape(-1, 3).astype(np.int32)
