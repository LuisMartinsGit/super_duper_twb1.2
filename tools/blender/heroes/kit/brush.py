"""brush.py: loads brush.c, building it the first time. Any C compiler does; without one: pip install ziglang"""
import ctypes, importlib.util, os, shutil, subprocess, sys, tempfile
from pathlib import Path

SRC = Path(__file__).with_name("brush.c"); WIN = os.name == "nt"


def _library():
    out = Path(tempfile.gettempdir()) / f"twb_brush_{int(SRC.stat().st_mtime)}{'.dll' if WIN else '.so'}"
    if not out.exists():
        cc = next(([c] for c in ("gcc", "clang", "cc") if shutil.which(c)), None) or ([sys.executable, "-m", "ziglang", "cc"] if importlib.util.find_spec("ziglang") else None)
        if not cc: sys.exit("The painter needs a C compiler: gcc or clang, or simply  pip install ziglang")
        tmp = out.with_name(out.stem + "_new" + out.suffix); subprocess.run([*cc, "-O3", "-march=native", "-ffast-math", "-shared", *([] if WIN else ["-fPIC"]), str(SRC), "-o", str(tmp), *([] if WIN else ["-lm"])], check=True); os.replace(tmp, out)
    return ctypes.CDLL(str(out))


LIB = _library()
F = lambda a: a.ctypes.data_as(ctypes.POINTER(ctypes.c_float))
I = lambda a: a.ctypes.data_as(ctypes.POINTER(ctypes.c_int))
