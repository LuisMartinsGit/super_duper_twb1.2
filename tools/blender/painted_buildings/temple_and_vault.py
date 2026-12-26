"""Alanthor's Temple of Ridan and Vault of Almiérra made again, by the steps make.py takes for the buildings of Age 0.

    python3 temple_and_vault.py                  the Temple (templeal) and the Vault's three levels (vaultal1 to vaultal3)
    python3 temple_and_vault.py vaultal2         this one
    python3 temple_and_vault.py put vaultal2     copy what was made into the project (also: put, for all four)"""
import os, shutil, sys, time
import make

BOTH = "templeal vaultal1 vaultal2 vaultal3".split()
TUMBLE = dict(templeal=7, vaultal1=8, vaultal2=8, vaultal3=13)                              # the falls in which the crystals, the rings and the lid come to rest on the plot (temple_vault/tumble.py tried them)
make.CODE["temple_vault"] = "temple_vault"


def one(s):
    k, l = (s[:-1], s[-1]) if s[-1].isdigit() else (s, "1"); it = dict(B0=k, L0=l); make.clean("al" + k[:-2] + l); make.run("scene9.py", k + l)      # the shape
    for step in (["frac"], ["sim", TUMBLE[s]], ["geo"]): make.run("../set/run9.py", *step, **it)      # cut, dropped, and in the order it goes up
    make.run("../set/export_set.py", **it); make.pack(s, ("stand", "fall", "build"))


if __name__ == "__main__":
    what = sys.argv[1:]; put = what[:1] == ["put"]; what = what[put:] or BOTH; wrong = [s for s in what if s not in BOTH]
    if wrong: sys.exit(__doc__ + f"\n\nnot known: {' '.join(wrong)}")
    if put:
        for s in what:
            for a, b in make.files(s): shutil.copyfile(a, os.path.join(make.PROJECT, b)); print(b)
        sys.exit()
    os.makedirs(make.at("temple_vault"), exist_ok=True); print("work in", make.WORK, "for the project", make.PROJECT, flush=True); make.ready()
    for s in what: t = time.time(); print(s, flush=True); one(s); make.compare(s); print(f"   {time.time()-t:.0f} s in all", flush=True)
