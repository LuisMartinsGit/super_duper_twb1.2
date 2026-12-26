# The light of the unit skills, and the arrows: how they are made

What each of them is for: [Art_Direction.md § 6.9 and § 6.11](../../../docs/Design/Art_Direction.md).
Blender 5.1, no window, no add-on, a few seconds each:

```
blender -b --factory-startup --python meshes.py -- <out folder> [look]    # Unit Skills.fbx, an object a shape
blender -b --factory-startup --python arrow.py  -- <out folder> [look]    # Arrow.fbx: Arrow and Bolt
blender -b --factory-startup --python marks.py  -- <out folder>           # Skill Marks.png: the circles on the ground
```

(`look` also takes a picture.) `Unit Skills.fbx` and `Skill Marks.png` belong in `Assets/GameData/Art/Skills/`,
`Arrow.fbx` in `Assets/GameData/Art/Arrows/`. Then, in Unity, `Waning Border > Art > Units > Author Skill Effects
And Arrows`: it makes the materials that are missing and enters meshes and materials in `UnitSkillVfx.asset` and
`ProjectileVisualSystem.asset`. Materials that are there keep their numbers.

**The meshes are not things, they are what the shaders draw light on** (`Assets/Shaders/Skills/`). Their UVs say
where in its tile a corner is, when the tile comes and where it flies to; the heads of `meshes.py` and of
the two shaders list them. A new shape needs an object here, a name at the END of `SkillShape` (`SkillLight.cs`)
and a row in `Shapes` of `SkillArtAuthor.cs`.

**The colours of an arrow are in the corners of its mesh,** and its shader draws it thicker and longer the
farther the camera is, with a dark line round it: an arrow is read in some sixty pixels.
