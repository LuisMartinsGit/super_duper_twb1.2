"""Compile the game's own assemblies without Unity, from the files on disk.

Unity's generated .csproj files list every source file by path, so they go stale
the moment a file moves. This rebuilds each project's file list from the
.asmdef / .asmref layout (a .cs belongs to the nearest folder above it holding
one) and keeps everything else from Unity's csproj: references, defines and the
Entities source generators.

    python tools/compile_check.py            # Runtime, Presentation, Bootstrap, Editor
    python tools/compile_check.py Runtime    # one assembly (and what it references)

Needs Unity's csproj files to exist once (open the C# project from the Editor).
Writes _cc.<Assembly>.csproj beside them; outputs go to Temp/cc/.
"""
import json, os, re, subprocess, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "Assets")
# CC_TAG=x keeps parallel runs apart: _ccx.*.csproj, outputs under Temp/ccx/.
TAG = os.environ.get("CC_TAG", "")
PRE = f"_cc{TAG}."
OURS = ["TheWaningBorder.Runtime", "TheWaningBorder.Presentation",
        "TheWaningBorder.Bootstrap", "TheWaningBorder.Editor",
        "TheWaningBorder.Tests.EditMode", "TheWaningBorder.Tests.PlayMode"]


def assembly_roots():
    """folder -> assembly name, for every asmdef / asmref under Assets."""
    guid_to_name, roots, refs = {}, {}, []
    for dp, dns, fns in os.walk(ASSETS):
        for f in fns:
            p = os.path.join(dp, f)
            if f.endswith(".asmdef"):
                name = json.load(open(p, encoding="utf-8-sig"))["name"]
                roots[dp] = name
                meta = p + ".meta"
                if os.path.exists(meta):
                    m = re.search(r"guid: (\w+)", open(meta).read())
                    if m: guid_to_name[m.group(1)] = name
            elif f.endswith(".asmref"):
                refs.append((dp, json.load(open(p, encoding="utf-8-sig"))["reference"]))
    for dp, r in refs:
        roots[dp] = guid_to_name.get(r[5:], r) if r.startswith("GUID:") else r
    return roots


def owner(path, roots):
    d = os.path.dirname(path)
    while d.startswith(ASSETS):
        if d in roots: return roots[d]
        d = os.path.dirname(d)
    return None


def sources(roots):
    out = {}
    for dp, dns, fns in os.walk(ASSETS):
        for f in fns:
            if f.endswith(".cs"):
                p = os.path.join(dp, f)
                a = owner(p, roots)
                if a: out.setdefault(a, []).append(os.path.relpath(p, ROOT))
    return out


def write_project(name, files):
    src = os.path.join(ROOT, name + ".csproj")
    text = open(src, encoding="utf-8").read()
    text = re.sub(r'\s*<Compile Include="[^"]*" />', "", text)
    items = "\n".join(f'    <Compile Include="{f}" />' for f in sorted(files))
    cut = text.rindex("</Project>")
    text = text[:cut] + f"  <ItemGroup>\n{items}\n  </ItemGroup>\n" + text[cut:]
    for other in OURS:
        text = text.replace(f'Include="{other}.csproj"', f'Include="{PRE}{other}.csproj"')
    out = f"Temp\\cc{TAG}\\{name}\\"
    text = re.sub(r"<OutputPath>[^<]*</OutputPath>",
                  lambda m: f"<OutputPath>{out}</OutputPath><IntermediateOutputPath>{out}obj\\</IntermediateOutputPath>", text)
    text = re.sub(r"<AssemblyName>[^<]*</AssemblyName>", f"<AssemblyName>{name}</AssemblyName>", text)
    open(os.path.join(ROOT, f"{PRE}{name}.csproj"), "w", encoding="utf-8").write(text)


def main():
    want = [a if a.startswith("TheWaningBorder.") else "TheWaningBorder." + a for a in sys.argv[1:]] or OURS
    roots = assembly_roots()
    src = sources(roots)
    for name in OURS:
        write_project(name, src.get(name, []))
    bad = False
    for name in want:
        r = subprocess.run(["dotnet", "build", f"{PRE}{name}.csproj", "-nologo", "-v", "q", "-clp:NoSummary"],
                           cwd=ROOT, capture_output=True, text=True)
        errs = sorted({l.strip() for l in r.stdout.splitlines() if ": error " in l})
        print(f"{name}: {len(src.get(name, []))} files, {'OK' if r.returncode == 0 else f'{len(errs)} errors'}")
        for e in errs[:60]:
            print("   ", e.replace(ROOT + os.sep, ""))
        bad |= r.returncode != 0
    sys.exit(1 if bad else 0)


if __name__ == "__main__":
    main()
