"""through.py <script of ../economy/clip> args: runs it for a building of ours. What it asks for by name (shapes, paint, settings, the order of the work) is ours then."""
import importlib, os, runpy, sys
HERE = os.path.dirname(os.path.abspath(__file__)); script = sys.argv[1]; sys.argv = sys.argv[1:]
if os.path.basename(script) == "breakit.py":                                                # the Fortress's tools have a look.py and a kit of their own: nothing but our settings goes in here
    sys.path.insert(0, HERE); sys.modules["cfg_eco"] = importlib.import_module("cfg_sect"); sys.path.pop(0)
    if sys.argv[1] == "plan": sys.modules["rise"] = type(sys)("rise"); sys.modules["rise"].run = lambda Q, D, OUT: (sys.path.insert(0, HERE), importlib.import_module("rise_sect").run(Q, D, OUT))
else:
    sys.path[:0] = [HERE, os.path.join(os.path.dirname(HERE), "economy"), os.path.dirname(script)]; [importlib.import_module(m) for m in ("where", "look")]; import shapes
    [sys.modules.__setitem__(id, shapes) for id in sys.modules["where"].IDS]
runpy.run_path(script, run_name="__main__")
