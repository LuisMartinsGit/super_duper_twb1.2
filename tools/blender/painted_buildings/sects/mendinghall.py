"""The Mending Hall of the Sect of Renewal (8 x 8 m): what is broken is wound back to when it was whole. Six blades of green crystal grow back in a spiral, each a step further
than the one before, round a crystal that was broken and mended with gold; what still misses drifts towards it. Round them runs an open hall with beds for the hurt."""
from halls import *
Z, BAYS = .62, 10                                         # the floor of the hall; its columns
def podium():
    with group("Podium"):
        ngon((0, 0), 3.72, 3.68, .04, .32, 20, "ashlar", -90, "podium step"); ngon((0, 0), 3.36, 3.32, .32, Z, 20, "wstone", -90, "podium"); lathe([(3.40, 0), (3.40, .05), (0, .05)], 20, (0, 0, Z-.04), "stone2", "hall floor", 0, rz=9, caps=False)
        [block(1.70-.10*i, .36, .15, (0, -3.80+.24*i, .05+.14*i), 0, "stone2", .035, "hall step", back=True) for i in range(3)]
    with group("Ring of light"): ring((0, 0, Z+.02), 1.42, .035, "renl", 30, 4, name="floor light", smooth=0); ring((0, 0, Z+.02), 1.56, .045, "gold", 30, 4, name="floor ring", smooth=0)
def hall():
    r = 3.02; a = lambda i: -90 + 360*(i+.5)/BAYS
    with group("Hall columns"): [post(pc((0, 0), a(i), r, Z), 2.12, .150, 11) for i in range(BAYS)]
    with group("Hall beam"):
        for i in range(BAYS): p, q = pc((0, 0), a(i-1), r, Z+2.10), pc((0, 0), a(i), r, Z+2.10); bar(p, q, .20, .22, "red", "hall beam")
    with group("Hall walls"):
        for i in range(3, 8):                             # behind and to the right: the front and the player's side stay open
            b = -90 + 360*i/BAYS; w = 2*r*S(180/BAYS) - .36
            with place(at((0, 0, 0), b+90)):
                block(w, .26, .72, (0, -r+.02, Z), 0, "ashlar", .045, "hall wall"); box(w, .16, 1.14, (0, -r+.04, Z+.72), "cream", "hall panel"); box(w, .30, .07, (0, -r+.02, Z+.72), "gold", "wall line"); lattice((0, -r-.045, Z+.98), 0, .52, .62)
                box(w*.96, .06, .17, (0, -r-.06, Z+1.76), "player", "player band")
    with group("Hall roof"):
        cone_roof((0, 0), 3.62, Z+2.18, 2.30, Z+3.02, BAYS*2, -90 + 180/BAYS - 9, own=(2, 3, 7, 8, 12, 13, 17, 18)); ring((0, 0, Z+3.05), 2.29, .075, "gold", 30, 6, name="roof ring"); disc(at((0, 0, Z+2.92), rz=9), 2.34, 2.12, .20, "dkiron", n=20, name="roof throat", smooth=0)
def beds():
    with group("Beds"):
        for b in (-126, -162, -54, -18):
            with place(at(pc((0, 0), b, 2.38, Z), b+90)): box(.62, 1.22, .20, (0, 0, .10), "red", "bed frame"); box(.56, .30, .13, (0, .42, .29), "cream", "bed pillow"); frus(.60, .82, .54, .78, .13, (0, -.16, .29), "player", "bed cover"); [box(.09, .09, .34, (g*.28, k*.56, 0), "gold", "bed post") for g in (-1, 1) for k in (-1, 1)]
def blades():
    N = 6
    for i in range(N):
        a = 232 + 60*i; h = (2.7, 3.7, 4.9, 6.2, 7.5, 8.7)[i]; tw = -(12 + 9.5*i); P, W, D, side = [], [], [], []; T = (0, .20, .40, .58, .75, .90, 1.)
        for k, t in enumerate(T): q = a + tw*t; r = 1.62 + .42*math.sin(math.pi*min(1, t*1.02)) - (.10 + .245*i)*t**2.2; P.append(pc((0, 0), q, r, Z + h*t)); s = (.55 + .09*i); W.append(((1.18, 1.32, 1.30, 1.12, .84, .46, 0)[k])*min(1.12, .62 + .10*i)); D.append((.40, .38, .34, .29, .22, .14, 0)[k]); side.append(V(-S(q-13), C(q-13), 0))
        with group("Blade %d" % (i+1)):
            blade(P, W, D, side, "ren", "ddmmhh", edge=.014, ridge=.26)
            with place(at(pc((0, 0), a, 1.62, Z), a+90-13)): w = W[0]+.16; block(w, .66, .30, (0, 0, .02), 0, "dkiron", .04, "blade shoe", back=True); box(w+.06, .72, .07, (0, 0, .32), "gold", "shoe line"); [box(.10, .74, .22, (g*w*.30, 0, .10), "gold", "shoe clasp") for g in (-1, 1)]
def heart():
    c = 4.15
    with group("Mended crystal"):
        with moving("spin", (0, 0, c), turn=-46., bob=.07, beat=7.): prism((0, 0, c-1.95), 3.90, .72, "ren", 6, .36, 1., .95, 20, seed=2, wild=.05, tones="hmhmh", gap=.05, mend=.055, cut=((V(0, 0, c-.95), (.6, .2, 1)), (V(0, 0, c-.15), (-.5, .5, 1)), (V(0, 0, c+.62), (.2, -.6, 1)), (V(.2, 0, c+.2), (1, .3, .25))))
        prism((0, 0, c-1.2), 2.4, .26, "ren", 6, .5, 1., 1., 0, tones="l", cut=(), name="crystal heart")
    R = random.Random(9)
    for i in range(7):
        a, r, z, s = 360*i/7 + R.uniform(-15, 15), 1.12 + .10*(i % 3), c - 1.35 + .46*i, .26 + .05*(i % 3); p = pc((0, 0), a, r, z)
        with group("Drifting shards"):
            with moving("spin", p, unit(V(R.uniform(-.4, .4), R.uniform(-.4, .4), 1)), 11. + 2.3*i, bob=.09, beat=4.2 + .7*i): gem([p + V(*q)*s for q in ((-.55, -.2, -.5), (.35, -.35, -.62), (.5, .3, -.1), (-.3, .42, .1), (.05, -.1, .95), (.4, -.1, .45), (-.4, .0, .5))], "ren", "drifting shard", tones=("h", "m", "h")[i % 3], edge=.008)
    shine((0, 0, c-1.6), "ren", 2.4, 5.4); shine((0, 0, c+1.9), "ren", 1.8, 5.)
def mendinghall(L=1):
    court("ren", 9); podium(); hall(); beds(); blades(); heart()
    with group("Lanterns"): [lantern(pc((0, 0), a, 3.02, Z+2.02), .42, .115, .85) for a in (-90-36, -90+36, -90, 180, 0)]
    with group("Flags"): flagpole((3.66, -3.66, .06), 4.3, 135, .54, 1.30); flagpole((-3.66, 3.66, .06), 4.9, -45, .54, 1.30)
