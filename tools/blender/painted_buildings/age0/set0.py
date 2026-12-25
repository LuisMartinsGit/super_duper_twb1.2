from reg0 import SET, INFO
import importlib, os
import nodes0
for n in "house store mine veilmine lookout palisade barracks temple vault".split():
    if os.path.exists(f"<work>/age0/b_{n}.py"): importlib.import_module("b_" + n)
