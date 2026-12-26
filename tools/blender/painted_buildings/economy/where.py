"""Where things lie: the project these scripts are in, and a folder of work outside it (TWB_PROJECT and TWB_WORK name others)."""
import os, tempfile
HERE = os.path.dirname(os.path.abspath(__file__)); TOOLS = os.path.dirname(HERE)
PROJECT = os.path.abspath(os.environ.get("TWB_PROJECT") or os.path.join(TOOLS, "..", "..", ".."))
WORK = os.path.abspath(os.environ.get("TWB_ECONOMY") or os.path.join(tempfile.gettempdir(), "twb-economy"))
IDS = "guild1 guild2 guild3 mine1 mine2 mine3 veilmine1 veilmine2 veilmine3 farm1 farm2 farm3 market".split()
at = lambda *p: os.path.join(WORK, *p)
def split(id): return (id[:-1], int(id[-1])) if id[-1] in "123" else (id, 1)
