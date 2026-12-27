"""Where things lie: the project these scripts are in, and a folder of work outside it (TWB_PROJECT and TWB_SECTS name others)."""
import os, tempfile
HERE = os.path.dirname(os.path.abspath(__file__)); TOOLS = os.path.dirname(HERE); ECONOMY = os.path.join(TOOLS, "economy")
PROJECT = os.path.abspath(os.environ.get("TWB_PROJECT") or os.path.join(TOOLS, "..", "..", ".."))
WORK = os.path.abspath(os.environ.get("TWB_SECTS") or os.path.join(tempfile.gettempdir(), "twb-sects"))
IDS = "stonehold reliquary mendinghall treasury wardcleanse wardheal wardlookout wardbounty wardrepair warddrum wardember wardrust wardgrudge".split()
at = lambda *p: os.path.join(WORK, *p)
def split(id): return id, 1
