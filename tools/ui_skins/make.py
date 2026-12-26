"""Draws the looks of the interface and packs them for Unity. See README.md.

make.py                      everything (about five minutes on two cores)
make.py al                   one look: ag Age 0, al Alanthor, fe Feraldis, ru Runai
make.py al dock btn          only these pieces of a look (their names are the functions of the look in look.py)
make.py --pack [folder]      only cut the sheets and write the assets, from what was drawn last"""
import subprocess, sys, os
here = os.path.dirname(os.path.abspath(__file__)); a = sys.argv[1:]
def run(*c): print(">", *c, flush=True); subprocess.check_call([sys.executable, os.path.join(here, c[0]), *c[1:]], cwd=here, env=dict(os.environ, OMP_NUM_THREADS=os.environ.get("OMP_NUM_THREADS", "2")))
if a[:1] != ["--pack"]:
    looks = [a[0]] if a else ["ag", "al", "fe", "ru"]
    if len(a) < 2: run("look.py", "all"); run("extra.py"); run("newpicto.py")
    for l in looks:
        run("look.py", l, *a[1:])
        if len(a) < 2: run("menuart.py", l); run("icons.py", l)
run("pack.py", *(a[1:2] if a[:1] == ["--pack"] else []))
