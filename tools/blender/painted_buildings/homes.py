"""The Alanthor House made again, a level at a time, by the steps make.py takes for the buildings of Age 0.

    python3 homes.py                     its three levels: standing, breaking, going up
    python3 homes.py houseal2            this one
    python3 homes.py put houseal2        copy what was made into the project (also: put, for all three)"""
import os, shutil, sys, time
import make

HOMES = "houseal1 houseal2 houseal3".split()
TUMBLE = dict(houseal1=9)                                                                  # the falls in which its clockwork lands face up, inside the plot; 3 for the others


def home(s):
    it = dict(B0=s[:-1], L0=s[-1]); make.clean("ag" + s); make.run("scene9.py", s)         # the shape
    for step in (["frac"], ["sim", TUMBLE.get(s, 3)], ["geo"]): make.run("../set/run9.py", *step, **it)      # cut, dropped, and in the order it goes up
    make.run("../set/export_set.py", **it); make.pack(s, ("stand", "fall", "build"))


if __name__ == "__main__":
    what = sys.argv[1:]; put = what[:1] == ["put"]; what = what[put:] or HOMES; wrong = [s for s in what if s not in HOMES]
    if wrong: sys.exit(__doc__ + f"\n\nnot known: {' '.join(wrong)}")
    if put:
        for s in what:
            for a, b in make.files(s): shutil.copyfile(a, os.path.join(make.PROJECT, b)); print(b)
        sys.exit()
    print("work in", make.WORK, "for the project", make.PROJECT, flush=True); make.ready()
    for s in what: t = time.time(); print(s, flush=True); home(s); make.compare(s); print(f"   {time.time()-t:.0f} s in all", flush=True)
