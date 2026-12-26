"""Where everything stands on the screen, the same in every look (1920 x 1080, y upwards).
One rule runs through all of it: what lies flat on the panel is there to be read, what sits in a sunk tray can be pressed."""
from rl import *
cs = lambda a: math.cos(math.radians(a)); sn = lambda a: math.sin(math.radians(a))
TOP = 250; X1, X2 = 132, 452                                               # stores | who is selected (read) | trays (press)
TA = (460, 10, 292, 216); TB = (762, 10, 172, 216); XE = 949; XA = 767       # tray A: skills, or what a building makes; tray B: controls, or the sects' buildings. XE / XA: where the dock ends with both, with A alone
POR = (190, 190); PR = 47                                                  # the portrait
CELL = 48; CX = [TA[0]+60+24+53*i for i in range(4)]; CY = [TA[1]+TA[3]-8-24-53*j + 3 for j in range(4)]; QX = TA[0]+27; SCX = [TB[0]+9+24+52*i for i in range(3)]
MAP = (1920-160, 160); MR = 138; SIG = [(MAP[0]+172*cs(a), MAP[1]+172*sn(a)) for a in (146, 166, 186)]
FX, FT, FW = 1572, 984, 348                                                # faith hangs from FT; how long it is depends on what is in it
CANVAS = dict(dock=(-12, -4, 990, 314), dockA=(-12, -4, 810, 314), map=(1520, -4, 400, 372), faith=(1540, 480, 380, 540), crest=(10, 1000, 76, 76), clock=(860, 1010, 200, 70))
TINT = dict(green="#3f9a55", red="#c2402e", blue="#3f86c9", brown="#b0773c", violet="#8a55c4", gold="#e0a83a", dark="#6f7f8f")
