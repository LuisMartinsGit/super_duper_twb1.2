"""The halls of Feraldis (Hall of Blood, Hall of Arrows, Hall of Wheels, Hall of Stones), by the steps make.py takes for the buildings of Age 0.

    python3 blood_hall.py                    all of them, three levels each
    python3 blood_hall.py bloodhall2         this one
    python3 blood_hall.py shape bloodhall2   only the shape, and a picture of it with its paint, to try things out
    python3 blood_hall.py build bloodhall2   only how it goes up, after plan_fh.py changed
    python3 blood_hall.py put bloodhall2     copy what was made into the project (also: put, for all)"""
import os, shutil, sys, time
import make

sys.path.insert(0, os.path.join(make.HERE, "age0")); import skin_fe; ALL = skin_fe.ALL
make.CODE["temple_vault"] = "temple_vault"; make.CODE["feraldis"] = "feraldis"

TUMBLE = {}                                                              # the fall that keeps the great pieces on the plot, if not number 3


def one(s, only=None):
    it = dict(B0=s[:-1], L0=s[-1])
    if only != "build": make.clean("ag" + s); make.run("scene9.py", s)                     # the shape
    if only != "build": [make.run("../set/run9.py", *step, **it) for step in (["frac"], ["sim", TUMBLE.get(s, 3)], ["geo"])]      # cut, dropped, and in the order it goes up
    make.run("../set/export_set.py", *(["build"] if only == "build" else []), **it); make.pack(s, ("build",) if only == "build" else ("stand", "fall", "build"))
    if s == "stakegate1": make.run("../unity/doors.py", s)                                  # its two leaves turn


if __name__ == "__main__":
    what = sys.argv[1:]; how = what.pop(0) if what[:1] and what[0] in ("put", "shape", "build") else None; what = what or ALL; wrong = [s for s in what if s not in ALL]
    if wrong: sys.exit(__doc__ + f"\n\nnot known: {' '.join(wrong)}")
    if how == "put":
        for s in what:
            for a, b in make.files(s): shutil.copyfile(a, os.path.join(make.PROJECT, b)); print(b)
        sys.exit()
    make.ready()
    for s in what:
        t = time.time(); print(s, flush=True)
        if how == "shape": make.run("scene9.py", s); make.run("../feraldis/view.py", s, B0=s[:-1], L0=s[-1])
        else: one(s, how); make.compare(s)
        print(f"   {time.time()-t:.0f} s in all", flush=True)
