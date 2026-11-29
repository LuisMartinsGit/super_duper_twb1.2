"""Builds the public changelog poster (GitHub Pages) from CHANGELOG.md.

    python tools/gen_changelog_page.py <out_dir>

Writes <out_dir>/index.html: every released version since the record began,
newest first, grouped by month. Each plate is one version - its date, a
headline and the lead phrase of its first changes. The page is a digest: it
is generated, never hand edited, and links to the full CHANGELOG.md.
"""
import html
import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
REPO = "https://github.com/LuisMartinsGit/super_duper_twb1.2"
GENERIC = {"added", "changed", "fixed", "removed", "known issues", "notes"}
MAX_LINES = 5
MONTHS = ["", "January", "February", "March", "April", "May", "June", "July",
          "August", "September", "October", "November", "December"]


def clean(text):
    text = re.sub(r"`([^`]*)`", r"\1", text)
    text = re.sub(r"\[([^\]]+)\]\([^)]*\)", r"\1", text)
    text = text.replace("**", "").strip()
    return text.rstrip(".:").strip()


def lead(bullet):
    """The bold lead-in of a bullet, or its first sentence."""
    m = re.match(r"\*\*(.+?)\*\*", bullet)
    if m:
        return clean(m.group(1))
    first = re.split(r"(?<=[.!?])\s", bullet, maxsplit=1)[0]
    first = clean(first)
    return first if len(first) <= 110 else first[:107].rstrip() + "..."


def heading(text):
    text = re.sub(r"\s*\((?:decisions?[^)]*|\d{4}-\d{2}-\d{2}|[^)]*\d{4}-\d{2}-\d{2})\)\s*$", "", text)
    text = re.sub(r"^(Added|Changed|Fixed|Removed)\s*[—–-]\s*", "", text)
    return clean(text)


def parse(path):
    s = io.open(path, encoding="utf-8").read().replace("\r\n", "\n")
    out = []
    for part in re.split(r"(?m)^## \[", s)[1:]:
        m = re.match(r"([^\]]+)\]\s*[—–-]?\s*(\d{4}-\d{2}-\d{2})?", part)
        if not m or not m.group(2):
            continue                      # [Unreleased], or a line without a date
        version, date = m.group(1), m.group(2)
        # A descriptive heading is the headline. "Fixed - reported by
        # testers" is a category, not a headline: those are skipped and the
        # version is named by its first change instead.
        raw = re.findall(r"(?m)^### (.+)$", part)
        heads = [heading(h) for h in raw
                 if not re.match(r"(Added|Changed|Fixed|Removed|Known issues|Notes)\b", h)]
        heads = [h for h in heads if h]
        # A bullet can wrap over several lines: join them first.
        bullets = []
        for line in part.split("\n"):
            if line.startswith("- "):
                bullets.append(line[2:].strip())
            elif bullets and line.startswith("  ") and line.strip():
                bullets[-1] += " " + line.strip()
        leads = [l for l in (lead(b) for b in bullets) if l]
        if not leads and not heads:
            continue
        title = heads[0] if heads else leads[0]
        title = title[:1].upper() + title[1:]
        lines = [l for l in leads if l != title]
        out.append({"version": version, "date": date, "title": title,
                    "lines": lines[:MAX_LINES], "more": max(0, len(lines) - MAX_LINES)})
    return out


def render(versions):
    e = html.escape
    first, last = versions[-1], versions[0]

    def pretty(d):
        y, m, day = d.split("-")
        return "%d %s %s" % (int(day), MONTHS[int(m)][:3], y)

    body, month = [], None
    for v in versions:
        y, m, _ = v["date"].split("-")
        if (y, m) != month:
            if month is not None:
                body.append("</ol>")
            month = (y, m)
            n = sum(1 for x in versions if x["date"].startswith("%s-%s" % (y, m)))
            body.append('<h2 class="month"><span>%s %s</span><em>%d version%s</em></h2><ol class="spine">'
                        % (MONTHS[int(m)], y, n, "" if n == 1 else "s"))
        items = "".join("<li>%s</li>" % e(l) for l in v["lines"])
        more = '<div class="more">+ %d more</div>' % v["more"] if v["more"] else ""
        body.append(
            '<li class="release" id="v%s"><div class="stamp"><div class="ver">%s</div>'
            '<div class="date">%s</div></div><div class="plate"><h3>%s</h3>%s%s</div></li>'
            % (e(v["version"]), e(v["version"]), pretty(v["date"]).upper(), e(v["title"]),
               "<ul>%s</ul>" % items if items else "", more))
    body.append("</ol>")

    return PAGE % {
        "count": len(versions),
        "first": e(first["version"]), "last": e(last["version"]),
        "from": pretty(first["date"]), "to": pretty(last["date"]),
        "body": "\n".join(body), "repo": REPO,
    }


PAGE = """<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>The Waning Border - every version</title>
<meta name="description" content="Every released version of The Waning Border, newest first, summarised from the changelog.">
<link rel="preconnect" href="https://fonts.googleapis.com">
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Cinzel:wght@500;700;900&family=Alegreya+Sans:wght@400;500;700&family=JetBrains+Mono:wght@500&display=swap">
<style>
/* A tall poster in the game's dusk: slate ground, lantern gold. Every version
   newest-first down a gold spine, grouped by month. One look only, by choice. */
:root {
  color-scheme: dark;
  --ground: #12161f; --plate: #1b2230; --plate-edge: #2c3648;
  --ink: #ece6d6; --ink-soft: #a9a593; --gold: #e3b451; --veil: #5fd6e6;
  --display: "Cinzel", "Trajan Pro", Georgia, serif;
  --body: "Alegreya Sans", "Segoe UI", system-ui, sans-serif;
  --mono: "JetBrains Mono", ui-monospace, Consolas, monospace;
}
* { box-sizing: border-box; }
html { background: var(--ground); }
body { margin: 0; background: var(--ground); color: var(--ink); font-family: var(--body); font-size: 17px; line-height: 1.45; }
a { color: var(--veil); }
a:focus-visible { outline: 2px solid var(--gold); outline-offset: 2px; }
.poster { max-width: 1040px; margin: 0 auto; padding: 40px max(16px, env(safe-area-inset-right, 0px)) 56px max(16px, env(safe-area-inset-left, 0px)); }
header { border-bottom: 1px solid var(--plate-edge); padding-bottom: 28px; }
.eyebrow { font-family: var(--mono); font-size: 12px; letter-spacing: .14em; text-transform: uppercase; color: var(--veil); }
h1 { font-family: var(--display); font-weight: 900; text-wrap: balance; font-size: clamp(2.3rem, 7vw, 4.4rem); line-height: 1.03; margin: 10px 0 14px; }
h1 span { color: var(--gold); }
.lede { max-width: 64ch; color: var(--ink-soft); margin: 0; font-size: 1.1rem; }
.span { display: flex; flex-wrap: wrap; gap: 10px 28px; margin-top: 22px; font-family: var(--mono); font-size: 13px; color: var(--ink-soft); }
.span b { color: var(--gold); font-weight: 500; font-variant-numeric: tabular-nums; }
.month { display: flex; align-items: baseline; gap: 14px; margin: 44px 0 16px; font-family: var(--display); font-weight: 700; font-size: 1.5rem; color: var(--ink); }
.month em { font-family: var(--mono); font-style: normal; font-size: 12px; color: var(--ink-soft); letter-spacing: .06em; text-transform: uppercase; }
.spine { list-style: none; margin: 0; padding: 0; display: flex; flex-direction: column; gap: 14px; }
.release { display: grid; grid-template-columns: 148px minmax(0, 1fr); gap: 0 22px; }
.stamp { text-align: right; padding: 14px 22px 0 0; border-right: 2px solid var(--gold); position: relative; }
.stamp::after { content: ""; position: absolute; right: -7px; top: 21px; width: 12px; height: 12px; background: var(--ground); border: 2px solid var(--gold); transform: rotate(45deg); }
.ver { font-family: var(--display); font-weight: 700; font-size: 1.55rem; color: var(--gold); font-variant-numeric: tabular-nums; line-height: 1; }
.date { font-family: var(--mono); font-size: 12px; color: var(--ink-soft); margin-top: 6px; letter-spacing: .04em; }
.plate { background: var(--plate); border: 1px solid var(--plate-edge); border-radius: 4px; padding: 14px 20px; min-width: 0; }
.plate h3 { font-family: var(--display); font-weight: 700; font-size: 1.12rem; margin: 0; text-wrap: balance; letter-spacing: .01em; }
.plate ul { margin: 8px 0 0; padding-left: 1.1em; display: flex; flex-direction: column; gap: 3px; color: var(--ink-soft); }
.plate li::marker { color: var(--gold); }
.more { margin-top: 8px; font-family: var(--mono); font-size: 12px; color: var(--ink-soft); letter-spacing: .04em; }
footer { margin-top: 44px; padding-top: 20px; border-top: 1px solid var(--plate-edge); color: var(--ink-soft); font-size: .95rem; }
@media (max-width: 640px) {
  .release { grid-template-columns: minmax(0, 1fr); gap: 8px; }
  .stamp { text-align: left; border-right: 0; border-left: 2px solid var(--gold); padding: 0 0 0 14px; display: flex; align-items: baseline; gap: 12px; }
  .stamp::after { display: none; }
  .date { margin-top: 0; }
}
</style>
</head>
<body>
<div class="poster">
  <header>
    <div class="eyebrow">The Waning Border &middot; changelog digest</div>
    <h1>Every version, <span>%(first)s</span> to <span>%(last)s</span></h1>
    <p class="lede">Every released version since the record began, newest first. Each plate is one version: its date, a headline and the first changes it made. The full text of every entry is in the <a href="%(repo)s/blob/develop/CHANGELOG.md">changelog</a>.</p>
    <div class="span">
      <span><b>%(count)d</b> versions</span>
      <span><b>%(from)s &ndash; %(to)s</b></span>
    </div>
  </header>
%(body)s
  <footer>Generated from CHANGELOG.md. A line is the lead phrase of a change, not its full description.</footer>
</div>
</body>
</html>
"""


def main():
    out_dir = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "Build", "changelog-page")
    versions = parse(os.path.join(ROOT, "CHANGELOG.md"))
    os.makedirs(out_dir, exist_ok=True)
    io.open(os.path.join(out_dir, "index.html"), "w", encoding="utf-8", newline="\n").write(render(versions))
    print("%d versions -> %s" % (len(versions), os.path.join(out_dir, "index.html")))


if __name__ == "__main__":
    main()
