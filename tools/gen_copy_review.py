"""Gather every piece of player-facing copy into one review file.

    python tools/gen_copy_review.py            # writes docs/Copy_Review.md

The game's English is scattered: names and descriptions on the content SOs,
labels authored into menu scenes and panel prefabs, loading-screen tips in
Resources/UI/LoadingTips.json, and hundreds of literals in C# (button text,
tooltips, notices) rendered through Loc.T. This script reads all of them and
writes one Markdown file, grouped by where the text lives, so copy can be
reviewed in one place. It is a VIEW: never hand-edit the output, fix the copy
at the source it names and re-run.

Each row carries a PT column: "yes" when the Portuguese table
(Assets/GameSystems/Core/Localization/Loc.Pt.*.cs) has an entry for that exact
English string.
"""

import json
import os
import re
import sys
from collections import OrderedDict, defaultdict

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "Assets")
OUT = os.path.join(ROOT, "docs", "Copy_Review.md")


def rel(path):
    return os.path.relpath(path, ROOT).replace("\\", "/")


def read(path):
    with open(path, encoding="utf-8-sig", errors="replace") as f:
        return f.read()


# ───────────────────────────── C# string scanner ─────────────────────────────

SIMPLE_ESC = {"n": "\n", "t": "\t", "r": "", "0": "", "\\": "\\", '"': '"',
              "'": "'", "a": "", "b": "", "f": "", "v": ""}


class CsScanner:
    """Walks C# source, skipping comments and chars, and records every string
    literal (interpolation holes kept as {expr}, nested literals recorded too)."""

    def __init__(self, src):
        self.s = src
        self.n = len(src)
        self.out = []  # (start, value, kind)

    def run(self):
        self.code(0, False)
        return self.out

    def code(self, i, in_hole):
        s, n = self.s, self.n
        depth = 0
        while i < n:
            c = s[i]
            if c == "/" and s.startswith("//", i):
                j = s.find("\n", i)
                i = n if j < 0 else j
                continue
            if c == "/" and s.startswith("/*", i):
                j = s.find("*/", i + 2)
                i = n if j < 0 else j + 2
                continue
            if c == "'":
                j = i + 1
                if j < n and s[j] == "\\":
                    j += 2
                else:
                    j += 1
                while j < n and s[j] != "'" and s[j] != "\n":
                    j += 1
                i = j + 1
                continue
            m = re.match(r'(\$@|@\$|\$|@)?"', s[i:i + 3])
            if m and (i == 0 or not (s[i - 1].isalnum() or s[i - 1] == "_")):
                prefix = m.group(1) or ""
                i = self.string(i, i + len(prefix), "$" in prefix, "@" in prefix)
                continue
            if in_hole:
                if c in "{([":
                    depth += 1
                elif c in "})]":
                    if depth == 0 and c == "}":
                        return i
                    depth -= 1
            i += 1
        return i

    def string(self, start, q, interp, verbatim):
        s, n = self.s, self.n
        if s.startswith('"""', q):  # raw string literal
            j = s.find('"""', q + 3)
            j = n if j < 0 else j
            self.out.append((start, s[q + 3:j].strip("\n"), "raw"))
            return j + 3
        i = q + 1
        buf = []
        while i < n:
            c = s[i]
            if verbatim:
                if c == '"':
                    if s.startswith('""', i):
                        buf.append('"'); i += 2; continue
                    break
            else:
                if c == "\\" and i + 1 < n:
                    e = s[i + 1]
                    if e == "u" and i + 5 < n:
                        try:
                            buf.append(chr(int(s[i + 2:i + 6], 16)))
                        except ValueError:
                            pass
                        i += 6; continue
                    if e == "x":
                        m = re.match(r"[0-9a-fA-F]{1,4}", s[i + 2:i + 6])
                        if m:
                            buf.append(chr(int(m.group(0), 16)))
                            i += 2 + len(m.group(0)); continue
                    buf.append(SIMPLE_ESC.get(e, e)); i += 2; continue
                if c == '"' or c == "\n":
                    break
            if interp and c == "{":
                if s.startswith("{{", i):
                    buf.append("{"); i += 2; continue
                end = self.code(i + 1, True)
                buf.append("{" + s[i + 1:end].strip() + "}")
                i = end + 1
                continue
            if interp and s.startswith("}}", i):
                buf.append("}"); i += 2; continue
            buf.append(c)
            i += 1
        self.out.append((start, "".join(buf), "interp" if interp else "plain", i + 1))
        return i + 1


def callee_before(src, pos):
    """Name of the call whose argument list encloses `pos`, or ''."""
    depth = 0
    i = pos - 1
    lo = max(0, pos - 600)
    while i >= lo:
        c = src[i]
        if c == ")":
            depth += 1
        elif c == "(":
            if depth == 0:
                m = re.search(r"([\w.]+)\s*(<[^<>()]*>)?\s*$", src[max(0, i - 120):i])
                return m.group(1) if m else ""
            depth -= 1
        elif c in ";{}" and depth == 0:
            return ""
        i -= 1
    return ""


NOTICE_CALLS = re.compile(
    r"(SimSignals|PlayerNotificationSystem)\.(Notify|NotifyError|Announce|Alert|Gain|Ping)$")
SKIP_CALLS = re.compile(
    r"(^|\.)(Log|LogWarning|LogError|LogException|LogFormat|Assert|Fail|Trace|WriteLine|Write"
    r"|Load|LoadAll|LoadAsync|Find|FindProperty|FindChild|Exists|GetComponent\w*|AddComponent"
    r"|Shader\.\w+|PropertyToID|StringToHash|NameToLayer|GetMask|GetString|GetInt|GetFloat"
    r"|SetString|SetInt|SetFloat|HasKey|DeleteKey|Combine|GetFullPath|ReadAllText|WriteAllText"
    r"|ReadAllLines|AppendAllText|StartsWith|EndsWith|Contains|IndexOf|Replace|Split|Equals"
    r"|CompareTag|GetAxis|GetButton\w*|SetTrigger|SetBool|SetFloat|SetInteger|GetBool"
    r"|LoadScene\w*|GetSceneByName|Profile\w*|BeginSample|ProfilerMarker|Unit|Building|Tech"
    r"|Ability|Has\w*|Get\w*Def|TryGet\w*|Sect\w*Id|EnableKeyword|DisableKeyword|SetColor"
    r"|SetTexture|SetVector|HasProperty|GetTexture|Parse|TryParse|Matches|Match|IsMatch"
    r"|Field|GetField|GetProperty|GetMethod|GetType|Invoke|SendMessage|StartCoroutine"
    r"|Dictionary|HashSet|ToString|Format_Inv|Command\w*|Child|transform\.Find)$")
SKIP_PRECEDING = re.compile(
    r"(new\s+[\w.]*Exception\s*\(\s*$|throw\s|case\s+$|==\s*$|!=\s*$|\[\s*$|nameof\s*\(\s*$"
    r"|\bid\s*=\s*$|Id\s*=\s*$|\bkey\s*=\s*$|Key\s*=\s*$|Path\s*=\s*$|path\s*=\s*$"
    r"|=>\s*$|\?\?\s*$)")


# Files whose prose-looking literals are developer output (AI decision logs,
# lockstep / desync traces, the headless harness, debug panels, art and test
# drivers). Their Loc.T and notice strings are still listed; only the
# "Unrouted?" guess is suppressed for them.
DEV_FILE = re.compile(
    r"(/AI/|/Multiplayer/Lockstep/|/Bootstrap/Headless/|/Core/Diagnostics/|/Core/Replay/"
    r"|/Navigation/|/World/Terrain/|/Abilities/Vfx/|/Rendering/|TechCatalog|Visual\.cs$"
    r"|RigBinder|TestDirector|TestDriver|WanderDriver|Probe|SandboxPanel|AIBudgetWindow"
    r"|DebugLog|Debug\w*\.cs$|Perf\w*\.cs$|Census|SpawnDelayHelper|PassabilityGrid)")
LOG_CALL = re.compile(r"(^|\.)\w*(Log|Trace|Warn|Dump|Append\w*)\w*$")


def looks_like_prose(v):
    t = v.strip()
    if len(t) < 2 or not re.search(r"[A-Za-z]{2}", t):
        return False
    if re.search(r"[/\\]\w|\.(cs|asset|prefab|unity|png|json|mat|fbx|txt|csv|twbr)\b", t):
        return False
    if re.fullmatch(r"[\w.\-:#]+", t) and not re.fullmatch(r"[A-Z][a-z]+", t):
        return False  # identifiers, ids, keys, hex colours
    if re.fullmatch(r"[\s{}\d:FNP.,+\-%()x×/·|<>=#\w]*", t) and " " not in t:
        return False
    if t.startswith("<") and re.fullmatch(r"(</?[^>]+>|\{[^}]*\}|\s)+", t):
        return False  # tags and holes only
    if "_" in t and " " not in t:
        return False
    return " " in t or re.fullmatch(r"[A-Z][a-z]+[!?.:]?", t) is not None


def line_of(src, pos, cache):
    starts = cache.get("starts")
    if starts is None:
        starts = [0] + [m.end() for m in re.finditer("\n", src)]
        cache["starts"] = starts
    lo, hi = 0, len(starts)
    while lo < hi:
        mid = (lo + hi) // 2
        if starts[mid] <= pos:
            lo = mid + 1
        else:
            hi = mid
    return lo


def cs_files():
    roots = [os.path.join(ASSETS, "GameSystems"), os.path.join(ASSETS, "GameData")]
    for r in roots:
        for dp, dn, fn in os.walk(r):
            p = dp.replace("\\", "/")
            if "/Editor" in p or "/Localization" in p or "/Tests" in p:
                continue
            for f in fn:
                if f.endswith(".cs"):
                    yield os.path.join(dp, f)


# ───────────────────────────── Portuguese table ──────────────────────────────

def pt_keys():
    keys = set()
    d = os.path.join(ASSETS, "GameSystems", "Core", "Localization")
    for f in os.listdir(d):
        if f.startswith("Loc.") and f.endswith(".cs"):
            src = read(os.path.join(d, f))
            for start, val, kind, _ in CsScanner(src).run():
                pre = src[max(0, start - 4):start]
                if pre.endswith("t["):
                    keys.add(val)
    return keys


# ───────────────────────────── Unity YAML reader ─────────────────────────────

KEY_RE = re.compile(r"^(\s*)(- )?([A-Za-z_]\w*):(?: (.*))?$")


def unquote_double(raw):
    body = raw[1:]
    lines = body.split("\n")
    parts = []
    for k, ln in enumerate(lines):
        ln = ln if k == 0 else ln.strip()
        parts.append(ln)
    # fold: escaped line end joins directly, empty line = newline, else space
    out = ""
    for k, p in enumerate(parts):
        if k == 0:
            out = p
            continue
        if out.endswith("\\") and not out.endswith("\\\\"):
            out = out[:-1] + p
        elif p == "":
            out += "\n"
        else:
            out += ("" if out.endswith("\n") else " ") + p
    if out.endswith('"'):
        out = out[:-1]
    res, i = [], 0
    while i < len(out):
        c = out[i]
        if c == "\\" and i + 1 < len(out):
            e = out[i + 1]
            if e == "u":
                res.append(chr(int(out[i + 2:i + 6], 16))); i += 6; continue
            if e == "x":
                res.append(chr(int(out[i + 2:i + 4], 16))); i += 4; continue
            if e == "U":
                res.append(chr(int(out[i + 2:i + 10], 16))); i += 10; continue
            res.append({"n": "\n", "t": "\t", " ": " ", "/": "/", "_": "\u00a0",
                        "N": "\u0085", "0": ""}.get(e, e)); i += 2; continue
        res.append(c); i += 1
    return "".join(res)


def fold_plain(lines):
    out = ""
    for k, p in enumerate(lines):
        p = p.strip()
        if k == 0:
            out = p
        elif p == "":
            out += "\n"
        else:
            out += ("" if out.endswith("\n") or out == "" else " ") + p
    return out


def closed_double(raw):
    i = 1
    while i < len(raw):
        if raw[i] == "\\":
            i += 2; continue
        if raw[i] == '"':
            return True
        i += 1
    return False


def yaml_strings(text, wanted):
    """Yield (path, value) for every key in `wanted`, path = parent keys."""
    lines = text.split("\n")
    stack = []  # (col, name)
    i = 0
    while i < len(lines):
        m = KEY_RE.match(lines[i])
        if not m:
            i += 1
            continue
        col = len(m.group(1)) + (2 if m.group(2) else 0)
        key, val = m.group(3), m.group(4)
        while stack and stack[-1][0] >= col:
            stack.pop()
        if val is None or val == "":
            # a block: mapping, list or empty scalar
            stack.append((col, key))
            i += 1
            continue
        j = i
        if key in wanted:
            if val.startswith('"'):
                raw = val
                while not closed_double(raw) and j + 1 < len(lines):
                    j += 1
                    raw += "\n" + lines[j]
                value = unquote_double(raw)
            elif val.startswith("'"):
                raw = val
                while (raw.count("'") - 2 * raw.count("''")) % 2 == 1 and j + 1 < len(lines):
                    j += 1
                    raw += "\n" + lines[j]
                inner = raw[1:raw.rfind("'")]
                value = fold_plain(inner.split("\n")).replace("''", "'")
            else:
                parts = [val]
                while j + 1 < len(lines):
                    nxt = lines[j + 1]
                    ind = len(nxt) - len(nxt.lstrip())
                    if nxt.strip() and (ind <= col - (2 if m.group(2) else 0) or KEY_RE.match(nxt)):
                        break
                    if not nxt.strip() and j + 2 < len(lines):
                        nn = lines[j + 2]
                        if len(nn) - len(nn.lstrip()) <= col:
                            break
                    parts.append(nxt)
                    j += 1
                value = fold_plain(parts)
            yield [s[1] for s in stack], key, value
        i = j + 1


# ───────────────────────────── content SOs ───────────────────────────────────

SO_TYPES = {
    "b6fc2bbfed21e12438424e2ff0b5dd06": ("Units", ["displayName"]),
    "b98b52f4032a91549814ef127e8e0bff": ("Buildings", ["displayName", "role", "description"]),
    "22ca33cd9934d11488e8d35e1d85f5b5": ("Building levels", ["displayName"]),
    "3d382254392e37abdaa41be769b9c36c": ("Research", ["displayName", "desc", "effect"]),
    "b3ecc1043fa62454ebb9521a55d0673d": ("Abilities", ["abilityName"]),
    "2f4e8a1b9c7d6e54a3b2f1c0d9e8b7a6": ("Sects", ["DisplayName", "Tagline", "Identity",
                                                   "LoreNote", "LeverName", "Description"]),
    "4d2f9c81a6e34b0f8d1c5a7e2b9f6034": ("Maps", ["DisplayName", "Description"]),
    "a015e30a3fce9d541aa7afda426b467f": ("Scenarios", ["DisplayName", "Description"]),
}
SO_ORDER = ["Units", "Buildings", "Building levels", "Research", "Abilities", "Sects",
            "Maps", "Scenarios"]


def branch_of(path):
    p = rel(path)
    m = re.search(r"TechTree/Civs/(\w+)/", p)
    if m:
        return m.group(1)
    for key, name in (("TechTree/Age0/", "Age 0"), ("TechTree/Sects/", "Sects"),
                      ("TechTree/Border/", "The curse"), ("TechTree/Monument/", "Monuments"),
                      ("/Maps/", "Maps"), ("Scenarios", "Scenarios")):
        if key in p:
            return name
    return "Other"


BRANCH_ORDER = ["Age 0", "Alanthor", "Feraldis", "Runai", "Sects", "The curse", "Monuments",
                "Maps", "Scenarios", "Other"]


def so_entries():
    found = defaultdict(lambda: defaultdict(list))  # kind -> branch -> rows
    for dp, dn, fn in os.walk(os.path.join(ASSETS, "GameData")):
        for f in fn:
            if not f.endswith(".asset"):
                continue
            path = os.path.join(dp, f)
            try:
                with open(path, encoding="utf-8", errors="replace") as fh:
                    head = fh.read(4000)
            except OSError:
                continue
            m = re.search(r"m_Script: \{fileID: \d+, guid: ([0-9a-f]{32})", head)
            if not m or m.group(1) not in SO_TYPES:
                continue
            kind, fields = SO_TYPES[m.group(1)]
            text = read(path)
            idm = re.search(r"^  (?:id|SectId|buildingId|SceneName): (.+)$", text, re.M)
            ident = idm.group(1).strip() if idm else os.path.splitext(f)[0]
            if kind == "Building levels":
                lv = re.search(r"^  level: (\d+)", text, re.M)
                ident = f"{ident} L{lv.group(1)}" if lv else os.path.splitext(f)[0]
            rows = []
            for parents, key, value in yaml_strings(text, set(fields)):
                parents = [x for x in parents if x != "MonoBehaviour"]
                if kind != "Sects" and parents:
                    continue  # top-level fields only
                if not value.strip():
                    continue
                label = key
                if kind == "Sects" and parents:
                    tail = [p for p in parents if p not in ("MonoBehaviour", "Levels")]
                    label = " > ".join(tail + [key])
                rows.append((label, value))
            if kind == "Sects":
                # number the per-level descriptions in order
                counts = defaultdict(int)
                numbered = []
                for label, value in rows:
                    if label.endswith("> Description"):
                        counts[label] += 1
                        label = label.replace("> Description", f"> Level {counts[label]}")
                    numbered.append((label, value))
                rows = numbered
            if rows:
                found[kind][branch_of(path)].append((ident, rel(path), rows))
    return found


# ───────────────────────────── authored labels ───────────────────────────────

def authored_labels():
    roots = [os.path.join(ASSETS, "GameData", "Scenes", "Menus"),
             os.path.join(ASSETS, "Resources", "Lobby"),
             os.path.join(ASSETS, "Resources", "UI")]
    found = OrderedDict()
    for r in roots:
        for dp, dn, fn in os.walk(r):
            if "synty" in dp.lower():
                continue
            for f in sorted(fn):
                if not (f.endswith(".prefab") or f.endswith(".unity")):
                    continue
                path = os.path.join(dp, f)
                text = read(path)
                vals = []
                for parents, key, value in yaml_strings(text, {"m_text", "m_Text", "value"}):
                    vals.append((key, value))
                # 'value' rows only count right after a propertyPath: m_text
                keep = []
                lines = text.split("\n")
                override_vals = set()
                for k, ln in enumerate(lines):
                    if re.match(r"^\s+propertyPath: m_[tT]ext\s*$", ln) and k + 1 < len(lines):
                        mm = re.match(r"^\s+value: ?(.*)$", lines[k + 1])
                        if mm:
                            j = k + 1
                            sub = "  value: " + mm.group(1)
                            # gather continuation lines for multi-line scalars
                            while j + 1 < len(lines) and not re.match(r"^\s+(objectReference|- target):", lines[j + 1]):
                                j += 1
                                sub += "\n" + lines[j]
                            for _, _, v in yaml_strings(sub, {"value"}):
                                override_vals.add(v)
                for key, value in vals:
                    if key == "value" and value not in override_vals:
                        continue
                    keep.append(value)
                seen, rows = set(), []
                for v in keep:
                    t = v.strip().replace("\u200b", "")
                    if not t or v in seen:
                        continue
                    if re.fullmatch(r"[\d\s.,:/%+\-()×x]*", t) or len(t) <= 1:
                        continue
                    seen.add(v)
                    rows.append(v)
                if rows:
                    found[rel(path)] = rows
    return found


# ───────────────────────────── code strings ──────────────────────────────────

def joined_literals(src):
    """Scanner output with `"a" + "b"` runs merged into one string, so text
    split across source lines reads as the sentence it renders as."""
    toks = sorted(CsScanner(src).run())
    merged = []
    for start, val, kind, end in toks:
        if merged:
            ps, pv, pk, pe = merged[-1]
            gap = src[pe:start]
            if pe <= start and re.fullmatch(r"\s*\+\s*", gap):
                merged[-1] = (ps, pv + val, "interp" if "interp" in (pk, kind) else pk, end)
                continue
        merged.append((start, val, kind, end))
    return merged


def code_strings(pt):
    by_file = OrderedDict()
    for path in sorted(cs_files()):
        src = read(path)
        if "\"" not in src:
            continue
        cache = {}
        dev = bool(DEV_FILE.search(rel(path)))
        rows = OrderedDict()  # value -> [kind, lines]
        for start, val, kind, _ in joined_literals(src):
            if not val.strip():
                continue
            callee = callee_before(src, start)
            pre = src[max(0, start - 80):start]
            if re.search(r"\bLoc\.T\(\s*$", pre) or callee == "Loc.T":
                tag = "UI"
            elif NOTICE_CALLS.search(callee):
                tag = "Notice"
            elif val in pt:
                tag = "UI"
            else:
                if dev or SKIP_CALLS.search(callee) or LOG_CALL.search(callee)                         or SKIP_PRECEDING.search(pre):
                    continue
                if re.search(r"Debug\.\w+\(\s*$|Exception\(\s*\$?$", pre):
                    continue
                if not looks_like_prose(val):
                    continue
                tag = "Unrouted?"
            if kind == "interp" and tag == "UI" and callee == "Loc.T":
                tag = "UI (interpolated - cannot translate)"
            ln = line_of(src, start, cache)
            if val in rows:
                rows[val][1].append(ln)
                if rows[val][0] == "Unrouted?" and tag != "Unrouted?":
                    rows[val][0] = tag
            else:
                rows[val] = [tag, [ln]]
        if rows:
            by_file[rel(path)] = rows
    return by_file


def code_area(path):
    p = path.replace("Assets/", "")
    if p.startswith("GameData/Scenes/Menus/GameUI/"):
        return "In-match panels"
    if p.startswith("GameData/Scenes/Menus/"):
        return "Menus and front end"
    if p.startswith("GameSystems/Presentation/"):
        return "In-match interface (UI / input)"
    if p.startswith("GameSystems/Tutorial") or "/Tutorial/" in p:
        return "Tutorial"
    if p.startswith("GameData/TechTree/"):
        return "Content code (units, buildings, research, abilities, sects)"
    if p.startswith("GameData/Bootstrap/Scenarios"):
        return "Scenario drivers (test scenarios)"
    if p.startswith("GameSystems/AI/"):
        return "AI"
    return "Game systems"


AREA_ORDER = ["Menus and front end", "In-match panels", "In-match interface (UI / input)",
              "Tutorial", "Content code (units, buildings, research, abilities, sects)",
              "Game systems", "AI", "Scenario drivers (test scenarios)"]


# ───────────────────────────── Markdown output ───────────────────────────────

def cell(text):
    t = text.replace("\\", "\\\\").replace("|", "\\|").replace("\r", "")
    t = t.replace("\n", "<br>")
    t = t.replace("<", "&lt;").replace("&lt;br>", "<br>")
    return t or " "


def anchor(title):
    return re.sub(r"[^a-z0-9 -]", "", title.lower()).strip().replace(" ", "-")


def main():
    pt = pt_keys()
    tips_path = os.path.join(ASSETS, "Resources", "UI", "LoadingTips.json")
    tips = json.loads(read(tips_path)).get("tips", [])
    sos = so_entries()
    labels = authored_labels()
    code = code_strings(pt)

    def ptmark(v):
        return "yes" if v in pt else ""

    out = []
    w = out.append
    n_so = sum(len(r[2]) for k in sos.values() for b in k.values() for r in b)
    n_lab = sum(len(v) for v in labels.values())
    n_code = sum(len(v) for v in code.values())
    n_unrouted = sum(1 for v in code.values() for t in v.values() if t[0] == "Unrouted?")

    w("# The Waning Border - Copy Review")
    w("")
    w("> **Generated by `python tools/gen_copy_review.py` - do not edit by hand.** Every line")
    w("> names the file the text lives in; fix copy THERE, then re-run the script. The game")
    w("> keys its Portuguese table by the exact English text, so changing English here")
    w("> also means updating the matching entry in `Assets/GameSystems/Core/Localization/Loc.Pt.*.cs`.")
    w("")
    w(f"Totals: {len(tips)} loading tips, {n_so} name/description fields on content assets, "
      f"{n_lab} authored labels, {n_code} unique strings in code "
      f"(of which {n_unrouted} flagged *Unrouted?*).")
    w("")
    w("**Columns.** *PT* = `yes` when the Portuguese table has an entry for that exact text. "
      "In code tables, *Kind* is `UI` (rendered through `Loc.T`, or a known table key), "
      "`Notice` (an in-match message posted from the simulation), `UI (interpolated - cannot "
      "translate)` (a `Loc.T($\"...\")` call, which can never match the table), or "
      "`Unrouted?` (prose-looking text that does not visibly pass through `Loc.T` - may be "
      "copy that is never translated, or may be a false positive such as a debug label). "
      "Text in `{braces}` is a runtime value. Tags such as `<b>` or `<color=...>` are "
      "TextMeshPro rich text.")
    w("")
    w("## Contents")
    w("")
    sections = ["Loading screen tips", "Names and descriptions (content assets)",
                "Authored labels (menu scenes and panel prefabs)", "Strings in code"]
    for s in sections:
        w(f"- [{s}](#{anchor(s)})")
    w("")

    # 1. tips
    w("## Loading screen tips")
    w("")
    w(f"Source: `{rel(tips_path)}` (shown one at a time, ~5 s each, single line).")
    w("")
    w("| # | Tip | PT |")
    w("|---|-----|----|")
    for k, t in enumerate(tips, 1):
        w(f"| {k} | {cell(t)} | {ptmark(t)} |")
    w("")

    # 2. SO
    w("## Names and descriptions (content assets)")
    w("")
    w("Read from the ScriptableObjects (units, buildings, building levels, research, "
      "abilities, maps, scenarios). Research shows `desc`; the in-game tooltip falls "
      "back to `effect` when `desc` is empty. Sect names, powers and their descriptions "
      "are written in code (`SectInfo.cs`, `SectLeverEffects.*.cs`) and are listed under "
      "*Strings in code > Content code*.")
    w("")
    for kind in SO_ORDER:
        if kind not in sos:
            continue
        w(f"### {kind}")
        w("")
        for branch in BRANCH_ORDER:
            rows = sos[kind].get(branch)
            if not rows:
                continue
            w(f"#### {kind} - {branch}")
            w("")
            if kind == "Sects":
                for ident, path, fields in sorted(rows):
                    w(f"**{ident}** - `{path}`")
                    w("")
                    w("| Field | Text | PT |")
                    w("|-------|------|----|")
                    for label, value in fields:
                        w(f"| {cell(label)} | {cell(value)} | {ptmark(value)} |")
                    w("")
                continue
            w("| Id | Field | Text | PT | Asset |")
            w("|----|-------|------|----|-------|")
            for ident, path, fields in sorted(rows, key=lambda r: (r[1])):
                for k, (label, value) in enumerate(fields):
                    w(f"| {cell(ident) if k == 0 else ''} | {label} | {cell(value)} | "
                      f"{ptmark(value)} | {('`' + path + '`') if k == 0 else ''} |")
            w("")

    # 3. authored labels
    w("## Authored labels (menu scenes and panel prefabs)")
    w("")
    w("Text typed into the scene or prefab. Many in-match labels are placeholders that a "
      "panel overwrites at runtime (e.g. `Option A`, `Sect`, `Empty slot`); they still show "
      "for a frame and in the editor.")
    w("")
    for path, rows in labels.items():
        w(f"**`{path}`**")
        w("")
        w("| Text | PT |")
        w("|------|----|")
        for v in rows:
            w(f"| {cell(v)} | {ptmark(v)} |")
        w("")

    # 4. code
    w("## Strings in code")
    w("")
    w("Button text, tooltips, panel text, notices and everything else written as a C# "
      "literal. Grouped by area, then file; *Lines* are where the text appears.")
    w("")
    areas = defaultdict(list)
    for path, rows in code.items():
        areas[code_area(path)].append((path, rows))
    for area in AREA_ORDER:
        if area not in areas:
            continue
        w(f"### {area}")
        w("")
        for path, rows in areas[area]:
            w(f"**`{path}`**")
            w("")
            w("| Text | Kind | Lines | PT |")
            w("|------|------|-------|----|")
            for v, (tag, lines) in rows.items():
                ls = ", ".join(str(x) for x in lines[:6]) + (" ..." if len(lines) > 6 else "")
                w(f"| {cell(v)} | {tag} | {ls} | {ptmark(v)} |")
            w("")

    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(out) + "\n")
    print(f"wrote {rel(OUT)}: {len(tips)} tips, {n_so} SO fields, {n_lab} labels, "
          f"{n_code} code strings ({n_unrouted} unrouted?)")


if __name__ == "__main__":
    sys.exit(main())
