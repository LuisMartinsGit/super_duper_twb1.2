# where.py : where things lie, seen from this folder, and the two C helpers, built the first time they are needed.
import ctypes, os, subprocess, tempfile
HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.environ.get('TWB_PROJECT') or os.path.abspath(os.path.join(HERE, '..', '..', '..'))
MAPS = PROJECT + '/Assets/GameData/Scenes/Maps/'                                    # the painted maps: their grounds and rocks are what the nodes are painted with
LUT = PROJECT + '/Assets/GameData/Art/LUTs/TWB_Stylised.png'
ART = PROJECT + '/Assets/GameData/TechTree/ResourceNodes/Art/'
PLAN = PROJECT + '/tools/blender/resource_nodes/'                                   # nodes.csv
WORK = os.environ.get('TWB_WORK') or tempfile.gettempdir() + '/twb-resource-nodes'  # what is worth keeping between runs, 4.5 GB for all twelve sets
os.makedirs(WORK, exist_ok=True)


def lib(name):
    so = '%s/lib%s.so' % (WORK, name); src = '%s/%s.c' % (HERE, name)
    if not os.path.exists(so) or os.path.getmtime(so) < os.path.getmtime(src): subprocess.run(['gcc', '-O3', '-march=native', '-shared', '-fPIC', '-fopenmp', src, '-o', so, '-lm'], check=True)
    return ctypes.CDLL(so)
