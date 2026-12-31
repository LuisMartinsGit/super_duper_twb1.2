#!/usr/bin/env python3
"""hero_gate.py: the lock on the hero phases. Why and how: docs/Art/Hero_Blueprint.md

A hero is drawn in eight phases. Every phase has one document in docs/Art/Heroes/<Hero>/. The next phase
cannot be opened before that document is complete, saved, shown to the developer and answered by him.

    python tools/hero_gate.py start   <Hero> --assets <folder under Assets/>    begin a hero, writes 0_Brief.md
    python tools/hero_gate.py check   <Hero>          what the open document still lacks
    python tools/hero_gate.py send    <Hero>          lock the document in, before the developer sees the pictures
    python tools/hero_gate.py approve <Hero> "..."    his yes, in his own words (--covers N: it also counts for phases up to N)
    python tools/hero_gate.py redo    <Hero> "..."    he wants a change, in his own words (--phase N: in an earlier phase)
    python tools/hero_gate.py next    <Hero>          open the next phase, writes its empty document
    python tools/hero_gate.py status  [<Hero>]        where the heroes stand
    python tools/hero_gate.py checks  <N>             the checks of a phase and their targets
    python tools/hero_gate.py require <Hero> <N>      for scripts: fails unless phase N is open
    python tools/hero_gate.py install                 adds the hooks to .claude/settings.json, so Claude Code keeps the rules too
    python tools/hero_gate.py hook                    what those hooks call: reads the event from stdin

Standard library only, Python 3.8 or newer. Run it anywhere inside the project, or give --root <folder>.
"""
import argparse, hashlib, json, os, re, shlex, sys
from datetime import datetime
from pathlib import Path

HEROES = "docs/Art/Heroes"
SOURCES = "tools/blender/heroes"
PICTURES = (".png", ".jpg", ".jpeg", ".webp", ".gif", ".mp4")
SLACK = 2.0                                                  # seconds between saving a picture and saving the document

# The phases. A check is (id, what is checked, target). Change a target here, or for one hero in its brief.
PHASES = [
    dict(name="Brief", answer=False, goal="Know what the developer asked for, what the game already says about this hero, and what nobody may change.", checks=[], shows="", asks=""),
    dict(name="Silhouette", answer=True, options=True,
         goal="Find the shape. The hero is recognised, and its facing read, from the black outline alone.",
         shows="one sheet: every concept in clay from the hero angle and from the game camera, its black outline beside a soldier, its eight facings, and which one you would pick",
         asks="Which concept? What should change about it?",
         checks=[("S1", "Different ideas shown", "3 or more, each known by its own main shape"),
                 ("S2", "Outline that changes when it turns its back", "33 % or more, a person 45 % or more"),
                 ("S3", "Height beside a soldier", "as the brief says"),
                 ("S4", "Beside its neighbours in black", "taken for none of them"),
                 ("S5", "Main shape at true game size", "still clear in every facing"),
                 ("S6", "Turning and working without hitting itself", "0 touches in the poses it needs")]),
    dict(name="Values", answer=True, options=True,
         goal="Decide light and dark in grey. The eye goes to the focal point, the feet stay quiet, no colour hides a mistake.",
         shows="one sheet: the painted hero in grey, the same in five flat tones, lightness by body zone, front and back from the game camera, true size on dark, mid and light ground, and the open choice side by side",
         asks="The one open choice of light and dark. What is the glow's colour, or the main colour?",
         checks=[("V1", "Lightness climbs to the focal point", "feet < legs < body < focal point"),
                 ("V2", "Focal point against what surrounds it", "40 steps lighter or more (0 black, 100 white)"),
                 ("V3", "No pure black, no pure white", "everything between 8 and 92"),
                 ("V4", "Lower body quieter than the upper body", "smaller spread of lightness"),
                 ("V5", "Five flat tones", "still the same figure"),
                 ("V6", "True size on dark, mid and light ground", "every limb seen, or the loss named and carried on"),
                 ("V7", "Texture sheet", "2048, 300 texels a metre or more")]),
    dict(name="Colour", answer=True, options=True,
         goal="Add hue and strength of colour to the approved lightness. The player's colour is found at once, front and back.",
         shows="one sheet: the coloured hero large and close up, the three source colours, the same picture in grey, game camera front and back, dark ground, the open choice side by side, and all 12 player colours front and back",
         asks="The one open choice of colour. Does the glow lead, or shout?",
         checks=[("C1", "Lightness kept from phase 2", "average drift under 1"),
                 ("C2", "Source colours", "3: main, second, accent; the rest are blends of them"),
                 ("C3", "Colour strength from feet to top", "climbs, the top 3 times the feet or more"),
                 ("C4", "Player colour, share of the figure", "8 to 20 % from the front and from behind"),
                 ("C5", "Glow, share of the figure", "5 % or less from either side"),
                 ("C6", "The 12 players told apart, front and back", "closest pair 10 or more"),
                 ("C7", "Focal point in every player's colour", "20 steps lighter than what surrounds it"),
                 ("C8", "Head-room for the game's light", "no channel under 8 or over 243 of 255")]),
    dict(name="Model", answer=True, options=False,
         goal="Finish the model. Rich detail where the eye should stay, calm surfaces everywhere else, nothing that floats or cuts through.",
         shows="one sheet: the finished hero, four close-ups named by what they show, before and after, one calm area, and the map of where fine detail sits with its share by zone",
         asks="Is anything too busy or too plain? Is the focal point strong enough? One question for every addition he has not seen.",
         checks=[("M1", "Fine detail where the eye should go", "focal zones 35 % busy or more on average, resting zones under 30 %"),
                 ("M2", "Triangles, full model", "about 16,500 or fewer"),
                 ("M3", "Parts through parts", "0 in every pose, exceptions named"),
                 ("M4", "Everything is held by something", "an axle, hinge, strap or seam for every part"),
                 ("M5", "Looked at up close", "8 angles that are not on the sheet, every fault fixed or named"),
                 ("M6", "Lightness by zone", "within 6 of phase 2, or the reason named")]),
    dict(name="Battlefield", answer=True, options=False,
         goal="See it as the player will: true size, among soldiers, on every ground, by day and night, in every colour.",
         shows="one sheet: a battle at true 1080p size by day and by night, every ground enlarged with its number, eight facings, 12 players front and back, and the weakest case shown openly",
         asks="Does it stand out enough among the units, or too much? What to do about the weakest case?",
         checks=[("B1", "Outline that stands out from the ground", "90 % or more, on dark rock 75 % or more, day and night"),
                 ("B2", "Drawing the eye in its own army", "first or level in 9 of 10 scenes"),
                 ("B3", "The 12 players, front and back, day and night", "closest pair 10 or more"),
                 ("B4", "Eight facings at true size", "all told apart"),
                 ("B5", "Mistaken for something else on the map", "never: not curse, veilstone or a building's light"),
                 ("B6", "Seen in the game's own light and colour grading", "yes, on the project's real maps")]),
    dict(name="Motion", answer=True, options=False,
         goal="Make it move, and make the files Unity needs. Its weight and its character show in the walk.",
         shows="a video of every movement at full frame rate, and one sheet: the walk cycle picture by picture, every state, the two detail levels at game zoom, the skeleton",
         asks="Does the walk have the right weight and speed? Is any movement missing? Is any of them wrong?",
         checks=[("R1", "Every state and ability has a movement", "the list in the brief, none missing"),
                 ("R2", "Planted feet", "slide under 5 mm at every speed the unit can have"),
                 ("R3", "Parts through parts while moving", "under 5 % of the pictures, each one named"),
                 ("R4", "Looping clips", "gap under 1 mm"),
                 ("R5", "Arms and hands", "watched from four sides at full frame rate, every fault fixed"),
                 ("R6", "Light model", "about 6,900 triangles; 5 % of pixels or fewer differ at game zoom"),
                 ("R7", "The file read back in", "worst vertex under 0.1 mm at rest and in every clip"),
                 ("R8", "Scripts and shaders", "0 errors against the project's own versions")]),
    dict(name="In_Game", answer=True, options=False,
         goal="Put it into the game, see it in real matches, and leave the project tidy.",
         shows="a video or pictures from real matches on two maps, and the list of what was changed in the project",
         asks="Do the look and the movement feel right in the game? One question for every decision that is his: old files, sizes, sounds.",
         checks=[("G1", "Console", "no new error or warning"),
                 ("G2", "Real matches", "2 maps with different light: idle, run, turn, fight, every ability, death"),
                 ("G3", "Frame time", "no slower than the unit it replaces"),
                 ("G4", "Player colour", "the owner's, and the new owner's when that changes"),
                 ("G5", "Click box, ring, health bar, collision radius", "fit its real size"),
                 ("G6", "Death", "plays to the end, nothing left behind"),
                 ("G7", "Borders and rings on the ground", "not painted on its body"),
                 ("G8", "Play mode", "off again after the last test"),
                 ("G9", "Look written into the design docs", "Art_Direction.md and CHANGELOG.md name it"),
                 ("G10", "Old files", "listed for the developer, deleted only after his yes")]),
]
MENTIONS = {"G9": ("docs/Design/Art_Direction.md", "CHANGELOG.md")}          # these files must name the hero
LAST = len(PHASES) - 1
NOT_SAVED = " (Temp, Library and Logs do not count, Unity clears them)"
ANSWER = "His answer"


# ---------------------------------------------------------------- small things
def now(): return datetime.now().astimezone().replace(microsecond=0)
def stamp(t=None): return (t or now()).strftime("%Y-%m-%d %H:%M %z")
def when(s):
    for f in ("%Y-%m-%d %H:%M %z", "%Y-%m-%d"):
        try: t = datetime.strptime(s.strip(), f); return t if t.tzinfo else t.astimezone()
        except ValueError: pass
    return None
def day(s): return (s or "")[:16]
def title(n): return PHASES[n]["name"].replace("_", " ")
def filename(n): return f"{n}_{PHASES[n]['name']}.md"
def read(p): return Path(p).read_text(encoding="utf-8-sig").replace("\r\n", "\n")
def write(p, s): Path(p).parent.mkdir(parents=True, exist_ok=True); Path(p).write_bytes(s.encode("utf-8"))
def words(s): return len(re.findall(r"[^\W_]{2,}|\d[\d.,]*", re.sub(r"!?\[[^\]]*\]\([^)]*\)|`[^`]*`", " ", s)))


class Stop(Exception):
    """A reason why the gate stays shut."""


def find_root(given=None):
    if given: return Path(given).resolve()
    if os.environ.get("TWB_PROJECT"): return Path(os.environ["TWB_PROJECT"]).resolve()
    for start in (Path.cwd(), Path(__file__).resolve().parent):
        for d in (start, *start.parents):
            if (d / "docs").is_dir() and ((d / "Assets").is_dir() or (d / "tools").is_dir()): return d
    raise Stop("No project here. Run this inside the project, or give --root <folder>.")


# ---------------------------------------------------------------- one document
class Doc:
    def __init__(s, path):
        s.path = Path(path); t = read(path); m = re.match(r"---\n(.*?)\n---\n", t, re.S)
        if not m: raise Stop(f"{s.path.name} has lost the lines between --- at its top. Put them back from its last saved version.")
        s.head = dict((k.strip(), v.strip()) for k, _, v in (l.partition(":") for l in m[1].split("\n") if ":" in l)); s.body = t[m.end():]

    def __getitem__(s, k): return s.head.get(k, "")
    @property
    def n(s): return int(s["phase"])
    @property
    def status(s):
        """An approval counts only with his words under it."""
        return "sent" if s["status"] == "approved" and s.n and "**Approved, " not in s.sections().get(ANSWER, "") else s["status"]
    @property
    def round(s): return int(s["round"] or 1)

    def save(s): write(s.path, "---\n" + "\n".join(f"{k}: {v}" for k, v in s.head.items()) + "\n---\n" + s.body)

    def sections(s):
        o, cur, code = {}, None, False
        for l in s.body.split("\n"):
            if l.startswith("```"): code = not code
            if l.startswith("## ") and not code: cur = l[3:].strip(); o[cur] = []
            elif cur is not None: o[cur].append(l)
        return {k: "\n".join(v).strip() for k, v in o.items()}

    def put(s, section, text):
        """Replace a section's text."""
        a, sep, b = s.body.partition(f"## {section}\n")
        if not sep: s.body = s.body.rstrip() + f"\n\n## {section}\n{text}\n"; return
        k = re.search(r"^## ", b, re.M); s.body = a + sep + text.strip() + "\n\n" + (b[k.start():] if k else "")


class Hero:
    def __init__(s, root, name):
        s.root, s.name = root, name; s.dir = root / HEROES / name
        if not re.fullmatch(r"[A-Z][A-Za-z0-9]*", name): raise Stop("Write the hero's name as the game's folders do: one word, capitals inside, like ArchivistOfHours.")

    def path(s, n): return s.dir / filename(n)
    def doc(s, n): return Doc(s.path(n)) if s.path(n).exists() else None
    @property
    def docs(s): return [d for d in (s.doc(n) for n in range(LAST + 1)) if d]
    @property
    def current(s):
        """The phase in hand: the first that is not approved, or the last one."""
        d = s.docs
        if not d: raise Stop(f"{s.name} has not been started. Run: start {s.name} --assets <its folder under Assets/>")
        return next((x for x in d if x.status != "approved"), d[-1])
    @property
    def sources(s): return s.root / (s.docs[0]["sources"] if s.docs else f"{SOURCES}/{s.name.lower()}")
    @property
    def assets(s): return s.root / s.docs[0]["assets"] if s.docs and s.docs[0]["assets"] else None

    def targets(s, n):
        """The phase's checks, with the targets the brief changes for this hero."""
        t = {i: g for i, _, g in PHASES[n]["checks"]}; d = s.doc(0)
        for r in table(d.sections().get("Targets changed for this hero", "")) if d else []:
            if len(r) >= 2 and r[0] in t: t[r[0]] = r[1]
        return [(i, w, t[i]) for i, w, _ in PHASES[n]["checks"]]

    def work(s):
        """Everything made for this hero outside the documents, newest first."""
        o = []
        for base in (s.sources, s.dir / "sheets", s.dir / "numbers"):
            for d, dirs, files in os.walk(base):
                dirs[:] = [x for x in dirs if x not in ("__pycache__", "out", "cache", ".git")]
                o += [(os.path.getmtime(p), Path(p)) for p in (os.path.join(d, f) for f in files if not f.endswith((".pyc", ".blend1", ".tmp")))]
        return sorted(o, reverse=True)

    def print_of(s, files, text=""):
        """A short fingerprint of files and text. Line endings do not count, git changes them."""
        k = hashlib.sha1(text.encode("utf-8"))
        for q in sorted(files, key=str):
            b = q.read_bytes() if q.stat().st_size < 40_000_000 else str(q.stat().st_size).encode(); k.update(s.show(q).encode("utf-8")); k.update(b if b"\0" in b[:4096] else b.replace(b"\r\n", b"\n"))
        return k.hexdigest()[:12]

    def seal(s, d):
        """The document as the developer was asked about it, with its pictures. His answer and what follows from it come later and do not count."""
        S = d.sections(); own = {k: v for k, v in S.items() if k != ANSWER and not k.startswith("Carried into")}; pics = [q for q in map(s.exists, re.findall(r"!\[[^\]]*\]\(([^)]+)\)", S.get("What I made", ""))) if q]
        return s.print_of(pics, json.dumps(own, ensure_ascii=False, sort_keys=True))

    def lock(s, d): d.head["seal"] = s.seal(d); d.head["work"] = s.print_of([q for _, q in s.work()])

    def show(s, p):
        try: return Path(p).resolve().relative_to(s.root).as_posix()
        except ValueError: return str(p)

    def exists(s, ref):
        """A path as the documents write it: from the project's root or from the hero's own folder."""
        ref = ref.strip().strip("`").strip()
        for q in (s.dir / ref, s.root / ref) if ref else ():
            if q.exists() and s.root in (q.resolve(), *q.resolve().parents) and s.show(q).split("/")[0] not in ("Temp", "Library", "Logs"): return q
        return None


def table(text):
    rows = [[c.strip() for c in l.strip().strip("|").split("|")] for l in text.split("\n") if l.strip().startswith("|")]
    return [r for r in rows[1:] if not all(re.fullmatch(r":?-+:?", c) for c in r)] if rows else []


# ---------------------------------------------------------------- the empty documents
def head(hero, n, extra=()):
    k = [("hero", hero), ("phase", n), ("name", title(n)), ("status", "open"), ("round", 1), ("opened", stamp()), ("sent", ""), ("approved", ""), ("seal", ""), ("work", ""), *extra]
    return "---\n" + "\n".join(f"{a}: {b}" for a, b in k) + "\n---\n"


def brief(hero, assets, sources):
    return head(hero, 0, (("assets", assets), ("sources", sources))) + f"""# {hero}, phase 0: Brief

## Goal
{PHASES[0]['goal']}

## What the developer asked for
[[His words, copied exactly, as a quote: > ... With the date. Then one line: what you take it to mean.]]

## What the game says
[[Five facts or more, each a bullet that ends with the file it came from in backticks: role, abilities, culture, story, how it fights, where it is trained, what it is seen beside.]]

## Must keep
[[Everything nobody may change: size, palette, what other units already own (shapes, colours, glows), what the engine needs, what the developer has ruled out.]]

## Where it will be seen
[[Camera, true height in pixels, the maps and their light, the units beside it. Numbers come from the project, not from memory.]]

## Movements it needs
[[A bullet for every state and every ability: idle, run, turn, attack, each ability by name, death. Say which are clips and which are code.]]

## Targets changed for this hero
None

## Assumptions
[[What you had to assume. The developer sees this list together with phase 1.]]

## Files
[[A bullet for every file you read that the next session needs too, with its path in backticks.]]

## Carried into phase 1
[[What the silhouette must respect. One bullet for each point.]]
"""


def empty(hero, n, targets, carried):
    p = PHASES[n]; o = "\n".join(f"| {i} | {w} | {t} | [[result]] | [[file]] | [[pass, fail or accepted]] |" for i, w, t in targets)
    down = "\n- **Turned down:** [[what, and why it lost. One bullet for each option that was not taken.]]" if p.get("options") else ""
    after = f"\n## Carried into phase {n + 1}\n[[After his answer: what the next phase must respect, one bullet for each point. His answer comes first.]]\n" if n < LAST else ""
    return head(hero, n) + f"""# {hero}, phase {n}: {title(n)}

## Goal
{p['goal']}

## Carried in
{carried.strip() or 'Nothing.'}

## What I made
[[Forty words or more: what was built or painted, with the numbers somebody needs to make it again. Then the pictures, each with a line on what it shows: ![what it shows](sheets/{n}_{p['name'].lower()}.jpg)
The developer is shown {p['shows']}.]]

## Decisions
- **Chosen:** [[what, and why. One bullet for each decision.]]{down}

## Checks
| Id | Check | Target | Result | Evidence | Verdict |
|---|---|---|---|---|---|
{o}

## Problems and fixes
[[What went wrong, how it was found, what fixed it. The next hero learns from this section.]]

## Files
[[A bullet for every file the next session needs, with its path in backticks and what it is.]]

## How to rebuild it
[[The commands, in a code block, and how long they take.]]

## Questions for the developer
[[Numbered, one decision each, with what you recommend. {p['asks']}]]

## {ANSWER}
Not asked yet.
{after}"""


# ---------------------------------------------------------------- what a document must hold
def lacks(h, d):
    """Every reason why this document is not complete. An empty list means it may be sent."""
    n, p, S, bad = d.n, PHASES[d.n], d.sections(), []
    skip = {ANSWER, f"Carried into phase {n + 1}"} if n else set()
    want = re.findall(r"^## (.+)$", brief("X", "", "") if n == 0 else empty("X", n, h.targets(n), ""), re.M)
    for w in want:
        if w not in S: bad.append(f'"{w}": the section is missing'); continue
        if w in skip: continue
        if "[[" in S[w]: bad.append(f'"{w}": still holds the empty form\'s text'); continue
        if not S[w]: bad.append(f'"{w}": is empty')
    ok = lambda w: w in S and S[w] and "[[" not in S[w]
    def files(w, least, what):
        refs = [r for r in re.findall(r"`([^`\n]+)`", S[w]) if "/" in r or re.search(r"\.\w{1,6}$", r)]
        for r in refs:
            if not h.exists(r): bad.append(f'"{w}": {r} is not saved in the project{NOT_SAVED}')
        if len(refs) < least: bad.append(f'"{w}": {what}')
        return [q for q in map(h.exists, refs) if q]

    if n == 0:
        if ok("What the developer asked for") and not re.search(r"^> *\S", S["What the developer asked for"], re.M): bad.append('"What the developer asked for": quote his own words, on lines that begin with >')
        if ok("What the game says"):
            files("What the game says", 3, "name the file each fact came from, in backticks, three files or more")
            if len(re.findall(r"^\s*[-*] ", S["What the game says"], re.M)) < 5: bad.append('"What the game says": five facts or more, a bullet each')
        if ok("Files"): files("Files", 1, "name the files, with their paths in backticks")
        if ok("Movements it needs") and len(re.findall(r"^\s*[-*] ", S["Movements it needs"], re.M)) < 3: bad.append('"Movements it needs": a bullet for every state and ability')
        if not d["assets"]: bad.append("the line assets: at the top is empty. It names the hero's folder under Assets/")
        return bad

    if ok("What I made"):
        t = S["What I made"]; pics = re.findall(r"!\[([^\]]*)\]\(([^)]+)\)", t)
        if words(t) < 40: bad.append('"What I made": too short to work from, forty words or more')
        if not pics: bad.append('"What I made": no picture. Save the sheet the developer will see in sheets/ and show it here')
        for alt, src in pics:
            q = h.exists(src)
            if not q: bad.append(f'"What I made": the picture {src} is not saved in the project{NOT_SAVED}')
            elif q.suffix.lower() not in PICTURES or q.stat().st_size < 10_000: bad.append(f'"What I made": {src} is not a real picture')
            if not alt.strip(): bad.append(f'"What I made": say what {src} shows')
        if d.round > 1 and not re.search(rf"^### Round {d.round}\b", t, re.M): bad.append(f'"What I made": add "### Round {d.round}" and what changed since he answered')
    if ok("Decisions"):
        for w, need in (("Chosen", True), ("Turned down", p.get("options"))):
            b = re.findall(rf"^\s*[-*] \*\*{w}:?\*\*:?(.*)$", S["Decisions"], re.M)
            if need and not b: bad.append(f'"Decisions": no bullet that begins with **{w}:**')
            if any(words(x) < 6 for x in b): bad.append(f'"Decisions": a **{w}:** without its reason')
    if ok("Checks") or "Checks" in S:
        rows = {r[0]: r for r in table(S["Checks"])}
        said = S.get("Problems and fixes", "") + S.get("Questions for the developer", "")
        for i, w, target in h.targets(n):
            r = rows.get(i)
            if not r or len(r) < 6: bad.append(f'"Checks": the row {i} ({w}) is missing or not whole'); continue
            if any("[[" in c for c in r): continue
            if r[2] != target: bad.append(f'"Checks": the target of {i} was changed. It is "{target}". A target changes in the brief, with its reason')
            if not r[3]: bad.append(f'"Checks": {i} has no result')
            refs = [x for x in re.split(r"[,;]", r[4]) if x.strip()]
            if not refs: bad.append(f'"Checks": {i} names no evidence: the picture or the file with the measurement')
            for x in refs:
                q = h.exists(x)
                if not q: bad.append(f'"Checks": the evidence for {i}, {x.strip()}, is not saved in the project{NOT_SAVED}')
            v = r[5].lower().strip("* ")
            if v not in ("pass", "accepted"): bad.append(f'"Checks": {i} is "{r[5]}". Fix it, or make it accepted and name {i} with the reason under "Problems and fixes" or "Questions for the developer"')
            if v == "accepted" and not re.search(rf"\b{i}\b", said): bad.append(f'"Checks": {i} is accepted without a reason. Name {i} under "Problems and fixes" or "Questions for the developer"')
            for f in MENTIONS.get(i, ()):
                q = h.root / f; spaced = re.sub(r"(?<=[a-z])(?=[A-Z])", " ", h.name)
                if not q.exists() or not re.search(rf"{h.name}|{spaced}", read(q), re.I): bad.append(f'"Checks": {i}: {f} does not name {spaced}')
    if ok("Problems and fixes") and words(S["Problems and fixes"]) < 6: bad.append('"Problems and fixes": say what went wrong, or how you looked and found nothing')
    if ok("Files"):
        got = files("Files", 2, "two files or more, with their paths in backticks"); base = h.assets if n == LAST else h.sources
        if base and not any(base.resolve() in (q.resolve(), *q.resolve().parents) for q in got): bad.append(f'"Files": nothing from {h.show(base)}/. Save the scripts and models there, they are part of the work')
    if ok("How to rebuild it") and not re.search(r"```.*?\n.*?\S.*?\n```", S["How to rebuild it"], re.S): bad.append('"How to rebuild it": the commands belong in a code block')
    if ok("Questions for the developer") and not re.search(r"^\s*1[.)] ", S["Questions for the developer"], re.M): bad.append('"Questions for the developer": number them, he answers by number')
    return bad + stale(h, d)


def changed(h, d):
    """What is not as the developer saw it. d is a document that was sent."""
    o = [f"{d.path.name} or a picture in it"] if d["seal"] and d["seal"] != h.seal(d) else []
    if d["work"] and d.n == h.current.n and d["work"] != h.print_of([q for _, q in h.work()]): o.append(f"the work behind it, newest {h.show(h.work()[0][1])}")
    return o


def stale(h, d):
    """Work that is newer than the open document."""
    if d.status != "open": return []
    w = h.work()
    if w and w[0][0] > d.path.stat().st_mtime + SLACK:
        return [f"{h.show(w[0][1])} was saved after {d.path.name}. Write down what changed, then save the document"]
    return []


# ---------------------------------------------------------------- status pages, written by the gate only
def step(h):
    d = h.current; n = d.n; r = f"python tools/hero_gate.py"
    if d.status == "recheck": return f"phase {n} ({title(n)}) has to be measured again after the change before it: {r} next {h.name}"
    if d.status == "open":
        k = len(lacks(h, d)); return f"phase {n} ({title(n)}) is open. " + (f"Its document lacks {k} thing{'s' if k > 1 else ''}: {r} check {h.name}" if k else f"Its document is complete: {r} " + ("next " if n == 0 else "send ") + h.name)
    if d.status == "sent": return f"phase {n} ({title(n)}) waits for the developer since {day(d['sent'])}"
    if n == LAST: return "finished" + (f", but changed since: {'; '.join(changed(h, d))}. {r} redo {h.name} \"his words\" --phase N" if changed(h, d) else "")
    return f"phase {n} ({title(n)}) is approved. Fill in \"Carried into phase {n + 1}\", then: {r} next {h.name}"


def pages(root):
    base = root / HEROES; rows = []
    for q in sorted(base.iterdir()) if base.is_dir() else []:
        if not (q / filename(0)).exists(): continue
        h = Hero(root, q.name); o = []
        for n in range(LAST + 1):
            d = h.doc(n); o.append(f"| {n} | " + (f"[{title(n)}]({filename(n)})" if d else title(n)) + " | " + (" | ".join((d.status + (", changed since" if d.status in ("sent", "approved") and changed(h, d) else ""), str(d.round), day(d["sent"]), day(d["approved"]))) if d else "locked |  |  | ") + " |")
        text = f"# {h.name}: where the work stands\n\n<!-- Written by tools/hero_gate.py. Do not edit. -->\n\n| Phase | Document | Status | Round | Shown to the developer | Answered |\n|---|---|---|---|---|---|\n" + "\n".join(o) + f"\n\n**Now:** {step(h)}\n"
        if not (q / "STATUS.md").exists() or read(q / "STATUS.md") != text: write(q / "STATUS.md", text)
        rows.append(f"| [{h.name}]({h.name}/STATUS.md) | {step(h)} |")
    if rows:
        text = "# The heroes and where they stand\n\n<!-- Written by tools/hero_gate.py. Do not edit. -->\n\nHow a hero is drawn: [Hero_Blueprint.md](../Hero_Blueprint.md)\n\n| Hero | Now |\n|---|---|\n" + "\n".join(rows) + "\n"
        if not (base / "README.md").exists() or read(base / "README.md") != text: write(base / "README.md", text)
    return rows


# ---------------------------------------------------------------- the commands
def start(root, a):
    h = Hero(root, a.hero)
    if h.docs: raise Stop(f"{h.name} has been started already: {step(h)}")
    assets = (a.assets or "").replace("\\", "/").strip("/"); sources = (a.sources or f"{SOURCES}/{h.name.lower()}").replace("\\", "/").strip("/")
    if not assets.startswith("Assets/"): raise Stop("Give the hero's folder: --assets Assets/GameData/TechTree/.../Units/<Hero>")
    write(h.path(0), brief(h.name, assets, sources))
    for d in (h.dir / "sheets", h.dir / "numbers", root / sources): d.mkdir(parents=True, exist_ok=True)
    print(f"Started. Fill in {h.show(h.path(0))}, then: check {h.name}")


def check(root, a):
    h = Hero(root, a.hero); d = h.current; bad = lacks(h, d) if d.status != "approved" else []
    if bad: print(f"{h.show(d.path)} is not complete:"); [print("  - " + b) for b in bad]; return 1
    print(f"{h.name}: {step(h)}"); return 0


def send(root, a):
    h = Hero(root, a.hero); d = h.current; again = d.status == "sent" and changed(h, d)
    if d.n == 0: raise Stop(f"The brief is not sent by itself. Open phase 1: next {h.name}")
    if d.status != "open" and not again: raise Stop(f"Nothing to send: {step(h)}")
    bad = lacks(h, d)
    if bad: raise Stop(f"{h.show(d.path)} is not complete, so the developer cannot be shown anything yet:\n  - " + "\n  - ".join(bad))
    S = d.sections(); first = "**" not in S[ANSWER] and not again; d.head["status"] = "sent"; d.head["sent"] = stamp(); d.put(ANSWER, f"Asked on {day(d['sent'])}." if first else S[ANSWER] + f"\n\nAsked again on {day(d['sent'])}."); h.lock(d); d.save()
    print("The document is locked in. Now send the developer:")
    for _, src in re.findall(r"!\[([^\]]*)\]\(([^)]+)\)", S["What I made"]): print("  picture  " + h.show(h.exists(src)))
    print(f"  document {h.show(d.path)}"); print("and ask him:"); print("  " + S["Questions for the developer"].replace("\n", "\n  "))
    if d.n == 1: print("Show him the brief's assumptions as well:\n  " + h.doc(0).sections()["Assumptions"].replace("\n", "\n  "))
    print("Then stop. His answer goes in with approve or redo, in his own words.")


def quote(d, kind, text):
    old = d.sections().get(ANSWER, ""); old = "" if old == "Not asked yet." else old + "\n\n"
    d.put(ANSWER, old + f"**{kind}, {day(stamp())}:**\n> " + text.strip().replace("\n", "\n> "))


def approve(root, a):
    h = Hero(root, a.hero); d = h.current
    if d.status != "sent": raise Stop(f"There is nothing to approve: {step(h)}")
    if changed(h, d): raise Stop(f"Since he was asked, this has changed: {'; '.join(changed(h, d))}. His yes was for something else. Put it back, or show him what is there now: send {h.name}")
    text = " ".join(a.words).strip()
    if not text:
        c = next((x for x in reversed(h.docs) if x["covers"] and int(x["covers"]) >= d.n and x.n < d.n), None)
        if not c: raise Stop('Give his own words: approve ' + h.name + ' "..."')
        text = f"(covered by his answer in phase {c.n}, see {c.path.name})"
    quote(d, "Approved", text); d.head["status"] = "approved"; d.head["approved"] = stamp()
    if a.covers: d.head["covers"] = str(a.covers)
    d.save(); print(f"{h.name}: {step(h)}")


def redo(root, a):
    h = Hero(root, a.hero); d = h.doc(a.phase) if a.phase else h.current; text = " ".join(a.words).strip()
    if not text: raise Stop('Give his own words: redo ' + h.name + ' "..."')
    if not d or d.n == 0 or d.status not in ("sent", "approved"): raise Stop("There is no answered or sent phase to open again: " + step(h))
    quote(d, "Change wanted", text); d.head.update(status="open", round=str(d.round + 1), approved="", seal="", work=""); d.save()
    later = [x for x in h.docs if x.n > d.n]
    for x in later: x.head.update(status="recheck", approved="", seal="", work=""); x.save()
    print(f"Phase {d.n} ({title(d.n)}) is open again, round {d.round}. Add \"### Round {d.round}\" under \"What I made\", measure again, then send.")
    if later: print("To be checked again afterwards: " + ", ".join(f"phase {x.n}" for x in later))


def next_(root, a):
    h = Hero(root, a.hero); d = h.current
    if d.n == 0 and d.status == "open":
        bad = lacks(h, d)
        if bad: raise Stop(f"{h.show(d.path)} is not complete:\n  - " + "\n  - ".join(bad))
        d.head["status"] = "approved"; d.head["approved"] = stamp(); d.save()
    if d.status == "recheck":                               # an earlier phase was opened again and is settled now
        before = h.doc(d.n - 1); d.put("Carried in", before.sections().get(f"Carried into phase {d.n}", "")); d.head.update(status="open", round=str(d.round + 1)); d.save()
        print(f"Phase {d.n} is open again, round {d.round}: measure it against what changed before it."); return
    if d.status != "approved": raise Stop(f"Phase {d.n + 1} stays shut: {step(h)}")
    if d.n == LAST: raise Stop(f"{h.name} is finished.")
    carried = d.sections().get(f"Carried into phase {d.n + 1}", "")
    if "[[" in carried or not re.search(r"^\s*[-*] \S", carried, re.M): raise Stop(f'Phase {d.n + 1} stays shut: "Carried into phase {d.n + 1}" in {d.path.name} is empty. Write down what his answer means for the next phase, a bullet each')
    if changed(h, d): raise Stop(f"Phase {d.n + 1} stays shut. Since the developer approved phase {d.n} this has changed: {'; '.join(changed(h, d))}. Put it back, or ask him: redo {h.name} \"his words\"")
    n = d.n + 1; write(h.path(n), empty(h.name, n, h.targets(n), carried)); print(f"Phase {n} ({title(n)}) is open: {h.show(h.path(n))}\nGoal: {PHASES[n]['goal']}\nThe developer will be shown {PHASES[n]['shows']}.")


def status(root, a):
    rows = pages(root)
    if a.hero: h = Hero(root, a.hero); h.current; print(read(h.dir / "STATUS.md")); return
    print("\n".join(re.sub(r"\[([^\]]+)\]\([^)]+\)", r"\1", r).strip("| ").replace(" | ", ": ") for r in rows) or "No hero has been started.")


def checks(root, a):
    for i, w, t in PHASES[int(a.hero)]["checks"]: print(f"{i:4} {w}: {t}")


def require(hero, phase, root=None):
    """Called by the drawing scripts. Raises Stop unless this phase (or a later one) is open."""
    h = Hero(find_root(root), hero); d = h.current
    if d.n < int(phase): raise Stop(f"Phase {phase} ({title(int(phase))}) of {hero} is locked: {step(h)}")
    if d.n == int(phase) and d.status != "open": raise Stop(f"Nothing may be drawn in phase {phase} of {hero} now: {step(h)}" + (f". If he wants a change: redo {hero} \"his words\"" if d.status == "sent" else ""))
    return h


# ---------------------------------------------------------------- Claude Code hooks: the same rules, applied from outside
def shut(root, path):
    """Why a file may not be written now, or None."""
    p = Path(path if os.path.isabs(path) else root / path); base = root / HEROES
    try: rel = p.resolve().relative_to(base.resolve())
    except ValueError: rel = None
    if rel and (rel.name in ("STATUS.md", "README.md")): return f"{rel.name} is written by tools/hero_gate.py only."
    for q in base.iterdir() if base.is_dir() else []:
        if not (q / filename(0)).exists(): continue
        h = Hero(root, q.name); d = h.current; inside = lambda b: b and b.resolve() in (p.resolve(), *p.resolve().parents)
        if rel and rel.parts[0] == h.name and re.fullmatch(r"\d_\w+\.md", rel.name):
            n = int(rel.name[0])
            if n > d.n or not h.path(n).exists(): return f"Phase {n} of {h.name} is locked: {step(h)}"
            if n < d.n: return f"{rel.name} is approved and closed. If the developer wants it changed: python tools/hero_gate.py redo {h.name} \"his words\" --phase {n}"
        if inside(h.sources) and d.n == 0: return f"Nothing is drawn before the brief is written: {step(h)}"
        if inside(h.sources) and d.status == "approved": return f"No phase of {h.name} is open: {step(h)}" + (f". For a change the developer wants: python tools/hero_gate.py redo {h.name} \"his words\" --phase N" if d.n == LAST else "")
        if inside(h.sources) and d.status == "sent": return f"{h.name} may not change while the developer decides: {step(h)}. For a change he wants: python tools/hero_gate.py redo {h.name} \"his words\""
        if h.assets and inside(h.assets / "Art") and d.n < LAST: return f"{h.name} goes into the game in phase {LAST}: {step(h)}"
    return None


def answer_in(command):
    """The words a command passes to approve or redo, as (hero, words), or None."""
    for part in re.split(r"&&|;(?=\s*\S*python)", command):
        try: t = shlex.split(part)
        except ValueError: continue
        i = next((k for k, x in enumerate(t) if x.replace("\\", "/").endswith("hero_gate.py")), None)
        if i is None or not {"approve", "redo"} & set(t[i + 1:]): continue
        o, skip = [], False
        for x in t[i + 1:]:
            if skip: skip = False
            elif x in ("--root", "--covers", "--phase"): skip = True
            elif not x.startswith("--"): o.append(x)
        return (o[1] if len(o) > 1 else ""), " ".join(o[2:])
    return None


def said(transcript, text):
    """Is this in what the developer wrote in this session, or picked in a question? True as well when nothing of his can be read."""
    his, asked = [], set(); plain = lambda t: " ".join(re.findall(r"\w+", t.lower()))
    for l in transcript.split("\n"):
        try: e = json.loads(l)
        except ValueError: continue
        c = (e.get("message") or {}).get("content") if isinstance(e, dict) else None
        if e.get("type") == "assistant": asked |= {x.get("id") for x in c or [] if isinstance(x, dict) and x.get("name") == "AskUserQuestion"}
        elif e.get("type") == "user" and not e.get("isMeta"):
            for x in [{"type": "text", "text": c}] if isinstance(c, str) else c or []:
                if x.get("type") == "text": his.append(x.get("text", ""))
                elif x.get("type") == "tool_result" and x.get("tool_use_id") in asked: his.append(json.dumps(x.get("content"), ensure_ascii=False))
    return not his or plain(text) in plain(" ".join(his))


def worked_on(transcript):
    """Paths this session wrote and commands it ran, from Claude Code's own transcript."""
    o = []
    def walk(x):
        if isinstance(x, dict):
            if x.get("type") == "tool_use" and x.get("name") in ("Write", "Edit", "MultiEdit", "NotebookEdit", "Bash", "PowerShell"): o.append(json.dumps(x.get("input") or {}, ensure_ascii=False))
            for v in x.values(): walk(v)
        elif isinstance(x, list): [walk(v) for v in x]
    for l in transcript.split("\n"):
        if "tool_use" in l:
            try: walk(json.loads(l))
            except ValueError: pass
    return "\n".join(o)


def owed(root, seen):
    """What this session still has to write down before it may end."""
    o = []; base = root / HEROES
    for q in sorted(base.iterdir()) if base.is_dir() else []:
        if not (q / filename(0)).exists(): continue
        h = Hero(root, q.name)
        if not re.search(rf"heroes[\\/]+{h.name}\b|hero_gate\.py\S*\s+(start|send|approve|redo|next)\s+{h.name}\b", seen, re.I): continue          # another session's hero
        d = h.current; w = h.work(); t = when(d["opened"])
        if stale(h, d): o.append(f"{h.name}: {stale(h, d)[0]} ({h.show(d.path)}).")
        elif d.status in ("sent", "approved") and changed(h, d): o.append(f"{h.name}: phase {d.n} is closed, but this has changed since: {'; '.join(changed(h, d))}. Put it back, or open the phase with his words (redo) and write the change down.")
        elif d.status == "open" and d.n and w and t and w[0][0] > t.timestamp() + 60 and "[[" in d.sections().get("What I made", "[["): o.append(f"{h.name}: there is new work in phase {d.n} ({title(d.n)}) and nothing about it in {h.show(d.path)}. Fill in what you made, decided and measured so far, and save it.")
    return o


def hook(root):
    try: ev = json.loads(sys.stdin.read() or "{}")
    except ValueError: return 0
    kind = ev.get("hook_event_name")
    if kind == "PreToolUse":
        i = ev.get("tool_input") or {}; path = i.get("file_path") or i.get("notebook_path"); a = answer_in(i.get("command") or "")
        why = shut(root, path) if path else None
        if a and a[1]:
            try: log = Path(os.path.expanduser(ev.get("transcript_path", ""))).read_text(encoding="utf-8", errors="replace")
            except OSError: log = ""
            if not said(log, a[1]): why = f'"{a[1][:80]}" is not in what the developer wrote in this session. Only he can approve a phase or send it back: copy his message word for word, or ask him and wait.'
        if why: print(json.dumps({"hookSpecificOutput": {"hookEventName": "PreToolUse", "permissionDecision": "deny", "permissionDecisionReason": why}}))
    elif kind == "Stop":
        try: seen = worked_on(Path(os.path.expanduser(ev.get("transcript_path", ""))).read_text(encoding="utf-8", errors="replace"))
        except OSError: return 0
        o = owed(root, seen)
        if o: print(json.dumps({"decision": "block", "reason": "The hero's document is behind the work. " + " ".join(o) + " Then you may stop."}))
    elif kind == "SessionStart":
        rows = [r for r in pages(root) if not r.endswith("finished |")]
        if rows: print("Heroes being drawn (docs/Art/Hero_Blueprint.md, phases locked by tools/hero_gate.py):\n" + "\n".join(re.sub(r"\[([^\]]+)\]\([^)]+\)", r"\1", r).strip("| ").replace(" | ", ": ") for r in rows))
    return 0


def install(root, a):
    """Merges the hooks into .claude/settings.json. Running it again changes nothing."""
    p = root / ".claude/settings.json"; c = json.loads(read(p)) if p.exists() else {}; old = json.dumps(c, sort_keys=True); hooks = c.setdefault("hooks", {})
    run = {"type": "command", "command": "python", "args": ["${CLAUDE_PROJECT_DIR}/tools/hero_gate.py", "hook"], "timeout": 20}
    for event, matcher, only in (("SessionStart", None, None), ("PreToolUse", "Write|Edit|NotebookEdit", None), ("PreToolUse", "Bash", "Bash(*hero_gate.py*)"), ("PreToolUse", "PowerShell", "PowerShell(*hero_gate.py*)"), ("Stop", None, None)):
        e = {**({"matcher": matcher} if matcher else {}), "hooks": [{**run, **({"if": only} if only else {})}]}
        if e not in hooks.setdefault(event, []): hooks[event].append(e)
    if json.dumps(c, sort_keys=True) == old: print("The hooks are there already."); return
    write(p, json.dumps(c, indent=2, ensure_ascii=False) + "\n"); print(f"Added to {p.relative_to(root).as_posix()}: at the start of a session it hears which heroes are open; no file of a locked phase can be written; approve and redo take only the developer's own words; no session ends while a hero's document is behind the work. New sessions use them.")


def main(argv=None):
    for s in (sys.stdout, sys.stderr):
        if hasattr(s, "reconfigure"): s.reconfigure(encoding="utf-8", errors="replace")
    if sys.platform == "win32" and hasattr(sys.stdin, "reconfigure"): sys.stdin.reconfigure(encoding="utf-8", errors="replace")
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("command", choices="start check send approve redo next status checks require install hook".split()); ap.add_argument("hero", nargs="?"); ap.add_argument("words", nargs="*")
    ap.add_argument("--assets"); ap.add_argument("--sources"); ap.add_argument("--covers", type=int); ap.add_argument("--phase", type=int); ap.add_argument("--root")
    a = ap.parse_intermixed_args(argv)
    try:
        if a.command == "hook":                             # never stands in the way of other work
            try: return hook(find_root(a.root or os.environ.get("CLAUDE_PROJECT_DIR")))
            except Exception as e: print(f"hero_gate hook: {e}", file=sys.stderr); return 0
        root = find_root(a.root)
        if a.command not in ("status", "install") and not a.hero: raise Stop("Name the hero.")
        if a.command == "require": require(a.hero, (a.words or ["1"])[0], root); return 0
        r = dict(start=start, check=check, send=send, approve=approve, redo=redo, next=next_, status=status, checks=checks, install=install)[a.command](root, a) or 0
        pages(root); return r
    except Stop as e: print(e, file=sys.stderr); return 1


if __name__ == "__main__": sys.exit(main())
