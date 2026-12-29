"""What the breaking, the fires and the building work need to know about the last buildings of Feraldis: Temple, Fiendstone Keep, Blood Pool, Great Forge, Veilstone Mine, the wall's four pieces and the four sects'. The names mean what they mean in set/cfg9.py; TIMES is when each part of them goes up (plan_fh.py)."""
import os, math
B = os.environ.get("B0", "bloodtemple"); L = int(os.environ.get("L0", "1")); C = {}
def three(a, b, c, s=1.0):
    """Fires at three places: two when damaged, three when nearly gone, three in the rubble."""
    return (((*a, 1.0*s, 1), (*b, .70*s, 0)), ((*a, 1.35*s, 1), (*b, 1.05*s, 1), (*c, .80*s, 0)), ((*a, .85*s, 1), (*c, .70*s, 1), (*b, .50*s, 0)))
C["bloodtemple"] = dict(h=(4, 4), n=110, d1=((2.4, 1.6, 3.2, 1.0), (-2.6, .4, 3.0, .80)), d2=((2.2, 1.7, 3.2, 1.75), (-2.4, 1.0, 3.2, 1.50), (0, .1, 4.2, 1.1), (1.2, -2.8, 2.4, .8)), fires=three((2.2, 1.6), (-2.3, 1.5), (.3, 2.5), .95))
C["crownkeep"] = dict(h=(6, 6), n=230, d1=((4.4, 3.9, 5.0, 1.4), (-4.4, -2.0, 3.0, 1.1), (2.3, -.9, 8.6, 1.0)), d2=((4.3, 3.6, 4.6, 2.1), (-4.4, -1.6, 2.6, 1.7), (1.6, .2, 8.6, 1.9), (-2.2, 3.4, 8.4, 1.5), (3.6, -4.4, 3.4, 1.4)), fires=three((3.2, 2.6), (-3.3, -1.8), (.6, 1.2), 1.45))
C["bloodpool"] = dict(h=(4, 4), n=96, d1=((3.2, 3.2, 1.5, .9), (-3.2, .4, .8, .7)), d2=((3.1, 3.1, 1.3, 1.3), (.3, 3.4, 2.4, 1.1), (-3.2, -3.2, 1.2, 1.0), (-3.0, .8, .8, .9)), fires=three((2.9, 2.9), (-2.9, -2.8), (.5, 3.1), .80))
for l in (1, 2, 3):
    r, b = (5.7, 7.0, 8.1)[l-1], (3.6, 4.1, 4.4)[l-1]; C[f"greatforge{l}"] = dict(h=(5, 5), n=(165, 185, 205)[l-1], d1=((1.9, 1.6, b, 1.2), (-2.6, -2.4, 2.8, .9), (.6, .8, r, .9)), d2=((1.6, 1.4, b, 2.0), (-2.4, 2.2, 3.0, 1.5), (.2, .2, r, 1.7), (2.6, -2.6, 2.6, 1.0)), fires=three((1.6, 1.2), (-1.7, -1.0), (.3, 2.6), 1.30))
    C[f"shardmine{l}"] = dict(h=(2, 2), n=(56, 66, 80)[l-1], d1=((1.5, 1.5, 3.2, .70), (-.6, .6, 4.6, .45)), d2=((1.4, 1.4, 3.2, 1.10), (0, 0, 4.9, 1.0), (1.8, -1.8, 2.4, .8)), fires=(((1.45, 1.45, .62, 1), (1.5, -1.5, .40, 0)), ((1.45, 1.45, .85, 1), (1.5, -1.5, .66, 1), (-1.45, 1.45, .50, 0)), ((1.4, 1.4, .55, 1), (-1.4, 1.35, .42, 0), (1.45, -1.3, .36, 0))))
C["stakeseg"] = dict(h=(1.5, .5), n=26, d1=((-.9, 0, 2.3, .50), (1.0, 0, 2.2, .40)), d2=((-.8, 0, 2.0, .90), (.9, 0, 2.1, .75)), fires=(((-.9, 0, .50, 1),), ((-.8, 0, .68, 1), (.8, 0, .50, 0)), ((-.4, 0, .44, 1), (.9, .1, .32, 0))))
C["stakehub"] = dict(h=(2.06, 2.06), n=70, d1=((1.1, -1.1, 3.0, .75), (-1.5, -.4, 2.9, .55)), d2=((1.0, -1.1, 2.7, 1.25), (-1.3, -.5, 2.6, 1.10), (.3, .5, 3.8, .7)), fires=(((.9, -1.0, .66, 1), (-1.2, -.4, .50, 0)), ((.9, -.9, .90, 1), (-1.1, -.3, .80, 1), (.2, 1.0, .60, 0)), ((.2, .0, .62, 1), (-1.0, .5, .42, 0), (1.0, -.8, .36, 0))))
C["stakegate"] = dict(h=(4.5, 1.5), n=104, d1=((3.5, -.7, 3.2, .80), (-.9, -.1, 3.4, .70), (-3.6, -.7, 3.2, .50)), d2=((3.2, -.6, 2.9, 1.40), (0, 0, 3.4, 1.50), (-3.2, -.6, 3.1, 1.15)), fires=(((3.2, -.5, .78, 1), (-.8, 0, .60, 0)), ((3.1, -.4, 1.0, 1), (-3.0, -.4, .95, 1), (.4, 0, .75, 0)), ((3.0, 0, .66, 1), (-3.1, .1, .60, 1), (.2, .1, .42, 0))))
C["staketower"] = dict(h=(1.85, 1.95), n=84, d1=((1.1, -1.1, 4.8, .9), (-1.3, .6, 3.0, .6)), d2=((.9, -.9, 4.7, 1.4), (-1.0, .8, 4.6, 1.2), (1.2, .6, 2.4, .8)), fires=(((.8, -.9, .66, 1), (-1.0, .5, .50, 0)), ((.8, -.8, .92, 1), (-.9, .5, .80, 1), (.2, .9, .60, 0)), ((.2, .0, .62, 1), (-.9, .6, .42, 0), (.9, -.8, .36, 0))))
C["musteryard"] = dict(h=(4, 4), n=96, d1=((1.7, .6, 3.4, 1.0), (-3.3, .8, 2.0, .9)), d2=((1.2, .6, 3.2, 1.6), (-1.5, .2, 3.0, 1.3), (-3.2, .4, 2.0, 1.4), (2.4, 2.6, 2.6, 1.3)), fires=three((1.2, 1.0), (-1.6, .8), (2.6, 2.2), .90))
C["ashpyre"] = dict(h=(4, 4), n=110, d1=((2.0, 1.4, 4.2, 1.1), (-2.2, .4, 3.0, .8)), d2=((1.8, 1.0, 4.0, 1.7), (-1.9, .6, 3.6, 1.5), (0, 0, 4.9, 1.2)), fires=three((.9, .8), (-1.0, .6), (.3, -1.0), 1.15))
C["brokenarch"] = dict(h=(4, 4), n=104, d1=((1.4, .5, 4.9, .9), (3.4, -.6, 2.4, .8)), d2=((1.1, .5, 4.8, 1.5), (-1.4, .5, 4.8, 1.2), (-3.2, 2.6, 4.4, 1.0), (3.2, 1.2, 2.4, 1.0)), fires=three((2.2, .9), (-2.4, 1.0), (.3, 1.9), .90))
C["chainaltar"] = dict(h=(4, 4), n=100, d1=((2.9, 2.9, 4.6, 1.0), (0, 0, 3.4, .6)), d2=((2.9, 2.8, 4.2, 1.6), (-2.9, 2.9, 4.6, 1.3), (0, 0, 2.6, 1.3), (2.9, -2.9, 3.0, .9)), fires=three((2.5, 2.4), (-2.5, 2.4), (.6, 1.6), .85))
C = {k if k[-1].isdigit() else k + "1": v for k, v in C.items()}
W = B.startswith("stake")
MOUND = dict(crownkeep=(4.2, 4.0, 1.15), greatforge=(3.0, 3.0, .95), bloodtemple=(2.2, 2.2, .42), bloodpool=(2.6, 2.6, .34), shardmine=(.7, .7, .18), stakeseg=(1.35, .42, .22), stakehub=(1.5, 1.5, .42), stakegate=(3.9, .95, .42), staketower=(1.4, 1.5, .48)).get(B, (2.4, 2.3, .48)); HEAP = "mof"
SECONDS = dict(crownkeep=15., greatforge=(11., 12.5, 14.)[L-1], shardmine=(6.5, 7.5, 8.5)[L-1], stakeseg=4., stakehub=6., stakegate=7., staketower=6.5).get(B, 10.)
NAMED = {2: ("dragon", "cage", "ball", "great sword")}; DROP = {}
GROUND = ("Underground base", "Yard ground", "Ring stone", "Basin floor", "Ring curb")
def stays(g, nm, b):
    if g in GROUND: return True
    z1 = b[5]; x, y = (b[0]+b[3])/2, (b[1]+b[4])/2
    if B == "bloodtemple": return g == "Old stones: great stone" or g == "Old stones: circle" and nm == "standing stone" and not (x*.8 - y*.6 > 1.9 or -x*.9 - y*.44 > 2.3) or nm in ("altar stone", "path stone", "basin stone", "ring curb", "claw foot")
    if B == "crownkeep": return nm == "quoin" and z1 < 1.15 or nm == "gate arch stone" and z1 < 1.0
    if B == "bloodpool": return nm in ("rim step",) or nm == "rim stone" and not (x > 1.5 and y > 0)
    if B == "shardmine": return nm == "pier stone" and not (x > 0 and y > 0)
    if B == "greatforge": return nm in ("apron stone", "anvil stone") or nm == "quoin" and z1 < .85
    if W: return nm == "threshold stone" or nm == "foot stone" and x < .2 and B in ("stakeseg", "stakehub")
    return nm in ("plinth stone", "plinth step", "plinth core", "spear stone", "stair stone", "chain stone", "shore stone", "gallows stone", "pylon foot", "pit rim", "hammer stone") or g == "Fallen stones"
# groups that fall, and come, in one piece
ONE = ("Trip hammer", "Blood wheel", "Second wheel", "Bellows A", "Bellows B", "Hook", "Turning beam", "Jaws", "Hub", "War drum", "Left hammer", "Right hammer", "Ball", "Hanging altar", "Throne horn", "Great skull", "Gate skull", "Spout skull", "Claw A", "Claw B", "Claw C", "Collar"); SAME = {"Wheel blood": "blood wheel", "Second wheel blood": "second wheel"}
def whole(g, nm, c):
    """Things worth seeing fall in one piece."""
    if g in ("Pool blood",): return f"path sign {min(4, round(c.z*5.5))}"
    if B == "greatforge" and nm in ("furnace mouth", "mouth bar", "furnace glow", "iron ingot"): return f"path sign {'nesw'[int(((math.degrees(math.atan2(c.y, c.x))+360+45) % 360)//90)]}"
    if B == "crownkeep" and nm in ("throne coals", "throne flame", "throne crack"): return "path sign"
    if g in SAME: return SAME[g]
    if g in ONE: return g.lower()
    if nm.startswith("great sword"): return f"great sword {round(c.x*1.2)} {round(c.y*1.2)}"
    if g == "Cages": return f"cage {round(c.x)}"
    if g == "Shards": return "bin of shards"
    if g == "Stores": return f"bin {round(c.x)} {round(c.y)}"
    if g == "Spears": a = math.degrees(math.atan2(c.y, c.x)); return f"arms {round(a/15.7)}"
    if g == "Urns": return f"bin {round(c.x*2)}"
    if g == "Jacks": return f"capstan {int(c.x > 0)}"
    if nm == "leg" or nm == "leg band": return f"arch {int(c.x > 0)}{int(c.y > 0)}"
    if nm.startswith("basket rib"): return f"arch {round(math.degrees(math.atan2(c.y, c.x))/60)}"
    if nm in ("basket leg", "basket bar", "basket hoop", "basket coals", "basket foot") or nm == "iron spike" and g in ("Yard fires", "Keep fires", "Deck fire", "Pier fires", "Watch fire", "Fire and flag", "Left deck", "Right deck"): return f"basket {round(c.x)} {round(c.y)} {round(c.z/3)}"
    if nm in ("war shield", "shield rim", "shield boss"): return f"shield {round(c.x*2)} {round(c.y*2)} {round(c.z/2)}"
    if nm in ("dragon head", "dragon eye", "dragon tooth"): return f"dragon {round(c.x)} {round(c.y)}"
    return None
def region(c, g):
    if W: return g if g.startswith(("Left", "Right", "Door", "Gate", "Crown")) else "wall"
    if B == "crownkeep": return "throne" if g == "Throne" else g if g.startswith(("Tower", "Spire", "Turret", "Gate")) else "donjon low" if c.z < 4.2 and abs(c.x) < 3 and c.y > -1.6 else "donjon high" if abs(c.x) < 3 and c.y > -1.6 else "front wall" if c.y < -3.6 else "back wall" if c.y > 3.9 else "left wall" if c.x < 0 else "right wall"
    if B == "greatforge": return "roof" if g in ("Crown", "Crown fire") else "tower" if g == "Neck" else "hall" if g in ("Furnace", "Mouths") else g
    return g
UNITS = tuple(k.lower() for k in ONE) + ("great sword", "arch", "arms", "path sign")
T_ = dict(
    bloodtemple={"Old stones: circle": (.02, .20), "Old stones: great stone": (.06, .16), "Great mark": (.17, .20), "Altar": (.16, .26), "Path": (.10, .18), "Spring": (.10, .16), "Blood ring": (.20, .34), "Trough": (.28, .34), "Claw feet": (.30, .42), "Sun crystal": (.42, .52), "Claw A": (.54, .60), "Claw B": (.59, .65), "Claw C": (.64, .70), "Collar": (.70, .74), "Claw chains": (.74, .82), "Stone iron": (.46, .62), "Great skull": (.62, .66), "Cages": (.72, .80), "Bones": (.76, .82), "Yard fires": (.80, .86), "Banners": (.88, .95), "Ring blood": (.92, .97), "Blood falls": (.94, .97)},
    crownkeep={"Curtain walls": (.02, .26), "Tower 1": (.05, .32), "Tower 2": (.08, .35), "Tower 3": (.11, .40), "Tower 4": (.14, .43), "Gatehouse": (.12, .36), "Gate": (.34, .42), "Drawbridge": (.40, .46), "Wall teeth": (.28, .46), "Gate teeth": (.36, .46), "Donjon": (.24, .60), "Great window": (.54, .60), "Turret 1": (.52, .64), "Turret 2": (.54, .66), "Turret 3": (.56, .70), "Turret 4": (.58, .72), "Donjon teeth": (.62, .74), "Blood basin": (.44, .50), "Spire 3": (.48, .58), "Spire 4": (.52, .62), "Lit slits": (.66, .72), "Gate skull": (.62, .66), "Throne": (.72, .84), "Great swords": (.70, .78), "Keep fires": (.80, .86), "Shields": (.80, .87), "Banners": (.88, .95), "Blood falls": (.94, .97)},
    bloodpool={"Rim": (.06, .36), "Corner blocks": (.24, .48), "Spout": (.30, .52), "Spout skull": (.56, .60), "Blood chutes": (.52, .66), "Corner spikes": (.60, .72), "Bones": (.70, .78), "Yard fires": (.76, .82), "War standard": (.78, .88), "Banners": (.88, .94), "Pool blood": (.92, .97), "Blood falls": (.94, .97)},
    greatforge={"Furnace": (.03, .30), "Corner piers": (.10, .34), "Aprons": (.22, .32), "Mouths": (.26, .44), "Neck": (.36, .56), "Crown": (.54, .68), "Crown fire": (.70, .74), "Pier fires": (.72, .80), "Bellows A bed": (.40, .46), "Bellows A": (.56, .62), "Bellows B bed": (.42, .48), "Bellows B": (.60, .66), "Hammer frame": (.46, .56), "Trip hammer": (.62, .68), "Wheel frame": (.46, .56), "Blood wheel": (.58, .64), "Second wheel": (.62, .68), "Second pipe": (.68, .72), "Blood tank": (.56, .68), "Blood chutes": (.68, .74), "Rune table": (.50, .60), "Table hood": (.60, .72), "Stores": (.74, .80), "Shields": (.80, .87), "War standard": (.78, .88), "Banners": (.88, .95), "Wheel blood": (.94, .97), "Second wheel blood": (.94, .97), "Blood falls": (.94, .97)},
    shardmine={"Piers": (.03, .26), "Legs": (.28, .52), "Hub": (.52, .58), "Hub post": (.58, .62), "Hook": (.64, .70), "Turning beam": (.66, .74), "Jaws": (.74, .82), "Shards": (.78, .86), "Deck fire": (.76, .82), "Banners": (.88, .95)},
    musteryard={"Plinth": (.04, .34), "Spear stones": (.24, .42), "Drum cradle": (.34, .52), "War drum": (.54, .62), "Left hammer": (.64, .69), "Right hammer": (.67, .72), "Spears": (.46, .78), "Shields": (.80, .87), "Yard fires": (.76, .82), "Banners": (.88, .95)},
    ashpyre={"Plinth": (.04, .32), "Stair": (.26, .36), "Basket legs": (.34, .54), "Basket": (.50, .64), "Embers": (.62, .72), "Pyre logs": (.68, .84), "Pyre fire": (.84, .86), "Ash": (.60, .68), "Urns": (.70, .78), "Banners": (.88, .95)},
    brokenarch={"Arch feet": (.04, .24), "Shores": (.20, .36), "Jacks": (.30, .42), "Arch left": (.24, .56), "Arch right": (.30, .60), "Arch bands": (.54, .64), "Wedges": (.62, .70), "Fallen stones": (.10, .22), "Wrecking ball": (.46, .62), "Ball": (.66, .72), "White crack": (.90, .95), "Yard fires": (.74, .80), "War standard": (.78, .88), "Banners": (.88, .95)},
    chainaltar={"Pylons": (.04, .38), "Pit": (.18, .34), "Pylon iron": (.38, .58), "Hanging altar": (.62, .70), "Great chains": (.70, .82), "Bones": (.76, .82), "Yard fires": (.78, .84), "Banners": (.88, .95)})
WALL = {"Foot": (.02, .30), "Hub stones": (.20, .48), "Left tower": (.10, .42), "Right tower": (.16, .48), "Tower wall": (.08, .52), "Left deck": (.44, .54), "Right deck": (.48, .58), "Tower deck": (.52, .60), "Deck": (.50, .60), "Stakes": (.34, .70), "Crown": (.56, .78), "Rails": (.66, .80), "Props": (.72, .84), "Spikes": (.76, .86), "Dragon posts": (.44, .60), "Gate beam": (.58, .68), "Door left": (.66, .76), "Door right": (.70, .80), "Lit slits": (.70, .76), "Watch fire": (.78, .84), "Fire and flag": (.76, .88), "Shields": (.82, .90), "Banners": (.88, .95)}
TIMES = WALL if W else T_[B] if B in T_ else {}
PUFFS = [dict(greatforge=(0, 0, 5.0), crownkeep=(0, 1.8, 7.0), ashpyre=(0, 0, 3.0)).get(B, (0, 0, 1.2))]
