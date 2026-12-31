# The Runai's Worker, the scouting balloon and the Fortress' button signs: how they are made

What they are and why they look so:
[Art_Direction.md § 6.15](../../../docs/Design/Art_Direction.md). What they do:
[Age_1_Runai.md § 6.7 and § 7.1](../../../docs/Design/Age_1_Runai.md).

Blender 5.1 without a window (`blender` below), and Python with numpy, scipy and pillow. `<work>` is any empty
folder, `<art>` the unit's `Art` folder under `Assets/GameData/TechTree/Civs/Runai/Buildings/Fortress/Units/`.

## The Worker (`worker/`)

The same man as the Alanthor's Worker, in the clothes of the desert: read back out of the game's own FBX, his cap
taken off, dressed again. Head, arms, hammer, boots, shirt and waistcoat stay as they are and keep their place on
the sheet; new are the cloth round his head, the sash, the wide trousers, the tails of the coat and the sling.

```
blender -b --factory-startup -P build.py -- <work>
python sling.py <work>
python paint.py <work> <art> body        # these two do not need each other: run both at once
python paint.py <work> <art> cloth
blender -b --factory-startup -P to_fbx.py -- <work> <art>/RunaiWorker.fbx
```

Then in Unity `Waning Border > Art > Units > Author Runai Worker`: materials, controller, prefab, portrait.

| File | What it does |
|---|---|
| `base.py` | the Alanthor's Worker taken apart: skeleton, clips, both meshes cut into their pieces |
| `cloth.py` | trousers and tails, hung on him by Blender's cloth |
| `wound.py` | what is wound round him: head cloth and sash |
| `build.py` | all of him at two weights (16,600 and 6,600 triangles), each part with the fine shape it was taken from |
| `moves.py`, `sling.py` | the four clips he shares, and `Attack`: a stone from a sling in his free left hand |
| `paint.py` | the two sheets: his own, and the cloth the player's colour dyes |
| `to_fbx.py` | the file |

**`RELEASE` in `sling.py` is the picture in which the stone leaves his hand.** The prefab's `UnitShotClip` has to say the
same; the author menu writes it. The sling has no size in any other clip, so a Worker shows none until he slings.

## The balloon (`balloon/`)

```
blender -b --factory-startup -P balloon.py -- <work>
python paint_balloon.py <work> <art>
blender -b --factory-startup -P to_fbx.py -- <work> <art>/ScoutBalloon.fbx
```

Then `Waning Border > Art > Units > Author Scouting Balloon`. It has no bones: three objects, `Basket`, `Envelope` (its
origin is its mouth, where the silk falls together when it is shot down) and `Rope` (one metre, stretched to the ground
for one that hangs). `ScoutBalloonView` moves them, by the numbers on `ScoutBalloonView.asset`.

## The signs (`icons.py`)

```
python icons.py <repo>/Assets/Resources/UI/Icons/Tech
```

Five white signs on nothing: the four techs and Send Balloon. `Assets/Resources/UI/` is not in git, like all the icons
there: after a fresh clone this puts them back.

**The player's colour** is what `*_Cloth.png` says it is: `UnitCoatDye.shader` prints every player's copy from it.
