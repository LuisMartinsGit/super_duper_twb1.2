"""rig.py - which bones move what: every corner of the game mesh takes the weights of the base man's nearest places."""
import numpy as np
from scipy.spatial import cKDTree
from sdf import *


def spread(Vb, Wb, V, k=6):
    """The body's weights at other places."""
    d, i = cKDTree(Vb).query(V, k=k); w = 1 / (d * d + 1e-6); w /= w.sum(1, keepdims=True); return np.einsum("vk,vkb->vb", w, Wb[i]).astype(F)


def four(W):
    """The four strongest bones of each corner."""
    j = np.argsort(-W, 1)[:, :4]; w = np.take_along_axis(W, j, 1); w = np.where(w < .02, 0, w); w /= w.sum(1, keepdims=True); j = np.where(w > 0, j, 0); return j.astype(np.int32), w.astype(F)
