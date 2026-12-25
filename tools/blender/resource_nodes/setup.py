# setup.py : one set (land + resource) made ready: models, unwrap, texels; kept on disk so that the paint can be tried again and again.
import pickle, os, time, numpy as np
import atlas, skin, where; from kits import *
CACHE = where.WORK


def ready(land, res, size=2048, fresh=False):
    p = '%s/%s_%s_%d.pkl' % (CACHE, land, res, size)
    if os.path.exists(p) and not fresh: return pickle.load(open(p, 'rb'))
    M = [atlas.trim(make(land, res, v)) for v in range(4)]; uv, dens = atlas.layout(M, size, 2); s = skin.Skin(M, uv, size); o = (M, uv, dens, s); pickle.dump(o, open(p, 'wb'), 4); return o
