---
hero: Guildmaster
phase: 0
name: Brief
status: approved
round: 1
opened: 2026-12-29 22:31 +0000
sent: 
approved: 2026-12-29 22:31 +0000
seal: 
work: 
assets: Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster
sources: tools/blender/heroes/guildmaster
---
# Guildmaster, phase 0: Brief

## Goal
Know what the developer asked for, what the game already says about this hero, and what nobody may change.

## What the developer asked for
2026-12-29, 22:22:
> Draw the Guildmaster by docs/Art/Hero_Blueprint.md
> Description:The Guildmaster is able to turn any battlefield into profit and he can make sure that soldiers are equipped to their best.
> Lvl 3 skill unlock: bounty - kills around the Guildmaster earn supplies (then iron, then veilstone)
> Lvl 6 skill unlock: restock - replenishes 30 HP and removes de buffs
> Lvl 10 skill unlock: sieze - take control of 20 enemy units.

2026-12-29, 22:25, about a first draft of phases 0 and 1 that another session had left in this folder:
> no, delete everuthing from this character and start over

2026-12-29, 22:38, while the first clothes were being made (a purely European merchant: fur-lined coat, soft cap):
> wait before proceeding.
> Alanthor is a medieval/japanese/roman artherpunk society. take this into account

2026-12-29, 22:54, after he was told in words how the four styles come together in one man (Japanese winged shoulders, crossed collar, sash and pleats; Roman cloak, clasp and gold wreath; medieval fur, chain of office and boots; a brass machine with his sect's gold):
> I like it

He had seen no picture at that point, so this settles the mix of styles and nothing else.

2026-12-29, 23:38, while four ideas stood in clay and before their sheet was finished:
> USe the vault version

That is concept D of phase 1, the man with a vault on his back, until then called the Strongroom. It settles which of the four is drawn. The other three stay in the record of phase 1 and are not taken further. What was added to D after this message (a weapon, the four steps of the gold) he had not seen when he wrote it.

2026-12-30, 00:14, after the man had been given the key of his vault, as long as a mace, to strike with:
> The key as a weapon belongs to kingdom hearts.  His weapon must be a sword or a walking staff

So no key, neither as a weapon nor as an ornament. Between the two he leaves the choice open. The staff is drawn, the sword stands beside it on the sheet, and phase 1 asks him.

2026-12-30, 08:23, his answer to phase 1:
> 1-staff
> 2 - ok
> 3 - he can throw coins to a point in his vicinity. Enemies are forcefully moved to the last point for 2 seconds

The staff stays and the vault is right. The third line is his skill for level 1, which his first message had left out: a handful of coins lures enemies away. I take it as thrown by the player at a point he picks, and "the last point" as the place where the last coins fell, if he throws more than once.

The first draft was deleted before this one was begun (seven files, none of them in git). Nothing here is taken from it.

What I take it to mean: a merchant lord who goes to war to do business. He takes (Bounty), he hands out (Restock), and in the end he takes over (Seize, spelled "sieze" in the message).

## What the game says
- He is a fast raider who makes fights pay, trained at the Treasury, one for each player: `docs/Design/Heroes.md` § 1
- He leads the Sect of Prosperity, the Guild: the Alanthor's workshops and counting rooms, whose engines make time run faster in a workshop: `docs/Design/Sects.md` § 4
- The sign of his sect is gold: cubes grown out of one another, over a strongroom with a round door. When a Bounty Ward pays, a fountain of small cubes leaves it: `docs/Design/Art_Direction.md` § 6.8
- Those cubes are pyrite, "work that has time enough grows of itself": `tools/blender/painted_buildings/sects/treasury.py`
- He fights hand to hand, one blow a second at 1.2 m, runs 7 m/s, wears light armour, and his collision radius is 0.55 m: `Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster/Guildmaster.asset`
- What casts itself and what the player casts: everything below level 10 fires by itself, level 10 is the player's: `docs/Design/Heroes.md` § 3
- The Alanthor's soldiers share one idea, a big brass arm that works the weapon, driven by a crystal tank on the back. The player's colour is their cloth: `docs/Design/Age_1_Alanthor.md`, "The soldiers' look"
- The Alanthor are "tinkerers first, Roman and Japanese second: clockwork, lenses, a coil, an aether light at the very top": `docs/Design/Art_Direction.md` § 6.8. Their roofs have a concave slope, upturned corners and a heavy ridge with gilt ends: § 13, "The Alanthor oriental kit"
- Today he is a mix of kit parts, a bearded man with a golden wreath, a sword and a short cape: `Assets/Resources/UI/icons/Units/Sect_Guildmaster_L0.png`
- **Two rules disagree.** The game's files give him Bounty at level 1, Stake at 3, Liquidate at 6 and Windfall at 10 (`docs/Design/Heroes.md`, `docs/Design/Sects.md`, the four abilities on his asset). The developer's message gives him Bounty at 3, Restock at 6 and Seize at 10. He is drawn for the message. The files were not touched. In the game every hero also has a skill at level 1, his list names none.

## Must keep
- **One sentence at first sight: this man does business here.** What he carries has to say trade, not war.
- **Medieval, Japanese, Roman and aetherpunk in one man,** his words. One garment made of all of them, not one piece from each: a plain European merchant is wrong, and so is a plain samurai or a plain senator.
- His three abilities need something on his body that does them: takes in, hands out, takes over.
- A real human figure with true proportions, as tall as a soldier. No larger head or hands, no freehand face, few and large folds, cloth that hangs when he stands (`docs/Art/Hero_Blueprint.md` § 7 and 8).
- Seizing must look like business. Chains, yokes and slaves are the Feraldis' (`docs/Design/Heroes.md`, the Drovemaster and the Penitent).
- Shapes that are taken. By units with new models: an open book and spider legs (Ledger), a lamp, a flying scarf and a telescope (Scout), the tall shield and the longest pole (Spearman), a closed helmet, a half-cape and a small round shield (Swordsman), a cap over two lenses (Archer), a wide-brimmed hat and a winding wheel (Crossbowman), a bow taller than its man and stakes on the back (Longbowman), a tall white mitre and a crystal staff (Litharch), a peaked cap, an apron and a hammer (Worker). By heroes that are still kit mixes: a horse and a crown (Lexor), a staff and a very tall hat (Archivist), a white mane and a mask (Surgeon), a great shield and a hammer (Warden), a staff with an ember (Cinderwife), a yoke and a whip (Drovemaster).
- No key anywhere on him, his words. A key as a weapon is the mark of Kingdom Hearts.
- His weapon is a sword or a walking staff, his words.
- Subjects that belong to others: books and counting machines to the Ledger, seals, pens and hours to the Archivist.
- Colours that are taken: violet is the curse, cyan is veilstone, blue is every unit's skill, green is the Sect of Renewal, red is Feraldis blood (`docs/Design/Art_Direction.md` § 3.4, 6.8, 6.11). Gold is his sect's own. The crystal of a sect never takes the player's colour, cloth does.
- No signs of real religions, nothing that looks Norse. That rules out a mast with a crossbeam behind a man, a disc behind his head, a crook, and a roofed box on his back that looks like a portable shrine.
- Awnings, canopies and flowing silk are the Runai's, who are traders as well (`docs/Design/Art_Direction.md` § 6.8). The Guildmaster trades with a workshop behind him, not with a tent.
- For the engine: one model, one skeleton, one 2048 sheet, about 16,500 triangles, front on -Y.

## Where it will be seen
- Camera when a match starts: 47 degrees down (35 zoomed in, 70 zoomed out), turned 45 degrees, 37.5 m away, lens 40, read again on 2026-12-29 from `Assets/GameSystems/Presentation/CameraRig/CameraController.asset`. One metre is 40 pixels on a 1080p screen.
- The body of every man on foot is 1.8 m (`docs/Design/Art_Direction.md` § 14), heroes are drawn 1.18 times larger (`Assets/GameSystems/Rendering/Units/UnitWorldScale/UnitWorldScale.asset`). So he stands 2.12 m tall in a match, about 85 pixels, without what he carries. The sheets show him at that size beside soldiers of 1.8 m.
- Beside him: the five soldiers, Scouts, Workers, the Litharch, riders, siege engines, the Bounty Hunters of his own sect.
- Ground: savannah, dark forest and ruins, snow, ash and lava rock, carved stone, and the curse's crystal. A day of 15 minutes with night, rain and snow (`docs/Design/Sky_And_Weather.md`).

## Movements it needs
- Idle, and a second idle that shows his trade. Clips
- Run, at 7 m/s and at what boosts make of it. Clip
- Turning on the spot. Code, the game turns the whole figure
- Attack, one blow a second. Clip that does not loop
- Coins (level 1): he takes a handful and throws it to the point the player picked, with the left hand, because the right one holds the staff. Clip on the upper body, so that he can throw while he walks. The flying and lying coins are an effect
- Bounty (level 3): somebody dies near him and it pays. A short gesture over whatever he is doing, clip on the upper body, the flying gold is an effect
- Restock (level 6): he hands out to the soldiers round him. Clip
- Seize (level 10): the great gesture, the one the player presses himself. Clip
- Death: forward onto the ground, what he carried beside him, no blood. Clip

## Targets changed for this hero
None

## Assumptions
- "Sieze" is Seize, taking possession: the 20 soldiers change sides because he has bought them, not because he is a sorcerer.
- Bounty is always on. It pays supplies first, iron at a higher level, veilstone at the highest.
- Restock gives the 30 HP to the soldiers round him, not only to himself.
- He stays with the Sect of Prosperity and its gold, and is trained at the Treasury as now. The message says nothing against it.
- He keeps a blow for close combat, because his asset has one. It is a walking staff, which he also leans on under his load.
- Seize shows as the vault opening: he pays, they come over. Nothing on him binds or threatens them.
- The coins he throws at level 1 are ordinary gold, not magic. Enemies run after them because they are greedy.
- He is a man of about fifty, as the kit mix is today.
- The four old skills in the game's files are replaced by his four when he goes into the game (phase 7). Until then the files stay as they are.

## Files
- `docs/Art/Hero_Blueprint.md`: the flow and the bar
- `docs/Art/Heroes/Ledger/1_Silhouette.md`: what a finished phase 1 looks like
- `docs/Design/Heroes.md`, `docs/Design/Sects.md`: what he is and does, with the old kit
- `docs/Design/Art_Direction.md`: light, palettes, what may glow, his sect's cubes, the sizes
- `docs/Design/Age_1_Alanthor.md`: how the soldiers beside him look
- `docs/Design/Sky_And_Weather.md`: the light he will be seen in
- `Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster/Guildmaster.asset`: his numbers in the game
- `Assets/GameSystems/Core/Settings/FactionColors.cs`: the 12 player colours, the same as in the drawing kit

## Carried into phase 1
- At first sight: this man does business here. A concept that says soldier, wizard or king is wrong.
- The camera looks down at him from 47 degrees, so what tells him apart stands above his shoulders and is large.
- Something points forward or hangs behind, so that his outline changes by 45 % or more when he turns his back.
- One man for all concepts: the same body, clothes, legs and stance, 2.12 m tall. Only the idea changes.
- His clothes are medieval, Japanese and Roman at once, his tools are aetherpunk, and each concept's machine is the largest thing on him.
- Every concept says how it takes in, hands out and takes over.
- None of the shapes, subjects and signs above that belong to others.
- Weight on one leg, nothing mirrored, not both arms forward.
