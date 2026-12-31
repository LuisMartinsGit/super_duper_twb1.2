# Art Direction

> **Status (2026-09-18): canonical truth source for the LOOK of the game** —
> mood, light, palette, where the player colour lives, and what every
> decorative element on the ground *means*. Written from a reference
> comp (dark-fantasy dusk, see §1) against the current build. §11 is the
> task breakdown and §12 the open questions. **Implemented so far
> (2026-09-18): Pass 1 tasks 1, 2, 6 and the interim half of 4, plus the
> crystal glow (13 and the well/pocket colour of 12)** — the grade and
> lighting live in `DayNightCycle.asset`, Hollow Table's terrain is remapped
> toward the ground palette, large buildings carry a warm lantern light,
> veilstone glows cyan and the curse glows purple. Verified on screen
> (quick skirmish capture, fog off): open moss 0.24–0.27 luminance, the
> §3.5 floor holds. The first cut of the recipe did NOT — see §3.2.
>
> **Supersedes:**
> - the "magic hour" recipe recorded in the header of
>   `Assets/GameSystems/World/DayNightCycle.cs` (warm sun, neutral ambient,
>   fog off) — it is the inverse of this document;
> - the building faction-colour rule 1 in
>   `BuildingFactionColorMarker.Apply` (`*roof*` → solid faction colour)
>   and the atlas-blue roofs it recolours — roofs are **dark slate** and
>   the player colour moves to **lantern/window glow and cloth** (§4);
> - the `Faction.Border` "icy cyan — veilstone aesthetic" comment in
>   `FactionColors.cs` as a description of the CURSE: cyan is
>   **veilstone the resource**, purple is **the curse** (§6.1).
>
> The locked culture palettes in
> [docs/Marketing/03_Art_Hiring_Brief.md](../Marketing/03_Art_Hiring_Brief.md)
> stand unchanged and are repeated in §3.3 so this file is complete on
> its own.

---

> **Buildings pop (2026-11-25, developer: "I need buildings to pop. the golden
> highlights look dull"; "do all three").** Supersedes the cool sun and the
> flat black ink wherever the text below still states them. Three changes:
> 1. **Coloured ink** - a line is its own surface's colour darkened
>    (`PencilOutline.asset` `surfaceInk` / `surfaceShade`); only silhouettes
>    keep dark ink (`silhouetteInk`). Black lines were as wide as the gold trim
>    and covered it.
> 2. **Warm key, cool shade** - the sun is warm and slightly stronger, shadows
>    are deeper, and bloom starts higher so bright ground no longer veils the
>    picture. The cool side of the dusk now lives in the ambient and the
>    shadows split-tone only. Values: `DayNightCycle.asset`.
> 3. **Gold glow** - the gold texels of the roof and prop textures carry a
>    baked emission (`Art/GoldGlow/`, menu *Waning Border > Art > Bake Gold
>    Glow*; run it again after re-importing Synty, whose folder is not in git).

## 1. The target in one paragraph

> **Superseded 2026-12-28 (decision 148):** the dusk is one hour of a day that lasts fifteen
> minutes, and there is weather: [Sky_And_Weather.md](Sky_And_Weather.md). What is below still
> says what the base has to look like under all of it, and what may glow.

A **stylized low-poly RTS at dusk**. Cool blue-teal ambient, one weak
cool key light, and every point of warmth on screen is *emitted* —
lantern-lit windows, torches, crystals, fissures — and blooms. The ground
is a dark, low-frequency, hand-painted moss with worn dirt paths and
stone paving around buildings; it stays **mid-value**, never black, so
units read on top of it at max zoom. The curse is the brightest thing on
the map: purple crystal growth on a cracked grey-violet crust with a
sickly green pool at each pocket and a crackling magenta boundary line.
Beyond the playable terrain the map falls away into a soft navy-purple
void, not a hard black circle. Same UI.

Reference comps, in order of weight: the dark-fantasy dusk comp this
document was written from; *Northgard* (building read, painterly ground);
*Battle Aces* (readability at zoom — the guardrail, §3.5).

## 2. Reference vs. current — the gap

| Layer | Current build | Target | Share of the look |
|---|---|---|---|
| **Atmosphere & grade** | warm sun `(1.0, 0.957, 0.878)` @ 1.5, bright neutral ambient, fog off, vignette off, saturation +10, bloom threshold 1.1 (nothing blooms) | cool weak sun, navy/teal ambient, blue-violet shadow split-tone, desaturated base, bloom on emissives, light vignette | ~40 % |
| **Buildings** | atlas roofs painted blue → recoloured solid faction colour; no emission maps; no local lights | slate roofs; faction colour on lantern/window glow + cloth; warm emissive windows; one warm point light per large building — except the HAND-LIT prefabs (Garrison, Archery Range, Watch Tower, Fortress since 2026-11-02; `BuildingLanternLight.asset` `excludedBuildingIds`, and any prefab that carries its own Light), whose lights are authored in the prefab | ~25 % |
| **Ground** | four photoreal Substance layers (GroundSubstance002, GrassSubstance001/002, RockSubstance003); curse overlay hue-shifts the grass | hand-painted dark moss / dirt path / worn stone / cliff rock; curse = cracked crust with emissive cracks; emissive veil seams and ember cracks | ~20 % |
| **Fog of war, map edge, borders** | unexplored = pure black, re-sharpened edge (the hard circle); flat-tinted territory ribbon | navy-purple drifting smoke, soft edge; HDR crackling border line; cliffs into void | ~10 % |
| **Density** | bare ground; curse pockets are purple spheres; well is a gem cluster | crystal clusters, bone piles, dead trees, mist, glowing fungi — each one a readout (§6.3) | ~5 % per screen, but it is what makes it feel finished |

Every row already has a home in the codebase. This is a retune-and-retexture
pass, not a new system; the one new piece of shader work is §5.2.

## 3. Light & palette

### 3.1 The one-tint rule (why the last attempt failed)

The previous "blue-volcanic" tuning went near-black and was reverted
because it **stacked** a tinted sun × tinted bloom × colour filter ×
white balance × negative exposure. The lesson is not "don't go dark". It
is:

- **Colour temperature comes from exactly two places:** the Trilight
  ambient and the shadows split-tone. Sun colour is *slightly* cool, not
  blue. Bloom tint, colour filter and white balance stay neutral.
- **Brightness comes from emissives, not from exposure.** `postExposure`
  stays 0. If the image is too dark, raise the ambient or the ground
  albedo, never the exposure; if it is too bright, lower the sun.
- **Saturation is taken from the base, given back by the emissives.** The
  global grade desaturates a little; the warm windows and the purple
  crystals are HDR and untouched by it.

### 3.2 Starting recipe (tune in Play mode, then commit to the asset)

> **Superseded 2026-12-28 for sun, ambient and fog colours:** they are a table of hours on the
> same asset now ([Sky_And_Weather.md § 1](Sky_And_Weather.md)). The hour maps are painted and
> judged at carries the values this table had come to. Grade, bloom and shadows stand.

These are the `DayNightCycle` fields. Per the component-config rule they
move out of code into `DayNightCycle.asset` (§11, Pass 1, task 1).

| Field | Now | Target start | Note |
|---|---|---|---|
| `sunPitch` / `sunHeading` | 50 / −30 | **42 / −35** | lower = longer shadows, more form on buildings |
| `sunColor` | `#FFF4E0` | **`#C8D4E6`** | **superseded 2026-11-25: warm, see the header.** cool, NOT saturated blue. `#8FA6C8` @ 0.75 was the first draft: on screen it was simply dark — night, not dusk — and desaturating the base on top of it left nothing to pop |
| `sunIntensity` | 1.5 | **1.45** | **superseded 2026-12-24: 2.7.** Eleven maps and both tutorials carried Unity's stock directional light beside the sun. It cast no shadows and washed the sun's out. It is gone, and the sun gives its share of the light too, so those maps measure as bright as before. The mood is in the COLOUR of the light, not its absence |
| `ambientSkyColor` | `#B3BFCC` | **`#4A5F88`** | navy |
| `ambientEquatorColor` | `#808080` | **`#335161`** | teal-navy; this is the colour of "night" |
| `ambientGroundColor` | `#4D4738` | **`#1A1C2A`** | |
| `fogColor` / `fogDensity` | — / 0 | **`#141A2E` / 0.0015** | ExpSq at 0.0015 is 2 % at 120 m, 12 % at 300 m — a horizon fade only. 0.005 was the value that ate the map |
| `saturation` | +10 | **+8** | NOT negative. The first cut (−15) flattened the base so far that a dark faction roof read as brown; colour has to stay on the base too |
| `contrast` | +15 | **+12** | |
| `smhShadowsTint` | `(0.92, 0.96, 1.05)` | **`(0.90, 0.94, 1.12)`** | blue-violet shadows |
| `smhHighlightsTint` | `(1.05, 1.00, 0.92)` | **`(1.08, 1.04, 0.96)`** | keep lantern light warm |
| `bloomIntensity` / `bloomThreshold` | 0.6 / 1.1 | **1.4 / 0.8** | scatter 0.7 unchanged. Only HDR (> 1) surfaces cross 0.8 |
| `vignetteIntensity` / smoothness | 0 / 0.4 | **0.12 / 0.5** | was disabled for GPU cost; measure again before keeping it |
| `postExposure` | 0 | **0** | never used to set mood (§3.1) |
| `filmGrainIntensity` | 0 | **0** | stays off; per-pixel cost for nothing the reference has |
| Tonemapping | ACES | ACES | unchanged |
| `voidColor` (camera clear) | black | **`#05060C`** | the void beyond the map (§7.2). Set by `DayNightCycle`, which already owns the camera's post-process flag |

Shadows: soft, strength 0.8, distance 120 m, 2 cascades — unchanged.

### 3.3 Palettes

**Ground (neutral, every map):**

| Use | Hex | Note |
|---|---|---|
| Moss (base) | `#3F5A3A` | the resting value of the map; luminance ≈ 0.30 before grade |
| Moss dark (edges / under canopy) | `#2E4430` | |
| Dirt path | `#5A4A3A` | worn trails between buildings and to resources |
| Worn stone (paving near buildings) | `#6E6C68` | |
| Cliff rock | `#4A4F58` | cool grey; the map-edge material |

> **These hexes are RENDERED colours, not albedos.** Under the §3.2 light
> (irradiance ≈ 0.5 on flat ground) a texture must sit about one step
> brighter than its hex to render AT the hex — moss albedo ≈ `#557850` renders
> as `#3F5A3A`. The Hollow Table remap multipliers (Pass 1, task 2) were
> derived that way from each source texture's measured mean.

**Curse ground and everything it takes (2026-12-24, §6.6):** crystal where no
light gets `#2D2540` (violet, `_CurseDeep`), crystal with light in it `#88A882`
(sickly green, `_CurseBody`), tips and cut edges `#F0F6DC` (`_CurseTip`), on
`Resources/Curse.mat`. **Curse nodes (2026-12-27, §6.12)** are amethyst: `#27163F`
where no light gets, `#6D3C8E` in the body, `#80A477` where light comes through,
`#DAE7CE` on cut edges, on `Cursed Crystal.mat`; their heart is `#CF3CFA`.
**Its creatures (2026-12-27, §6.13)** are labradorite: stone almost black where no light
gets (`#0A0D16`), slate in the body (`#4D5573`, the Godsplinter's `#42535C`), cut edges
`#E0F2F4`, and the colour in it, blue to teal with a little violet, comes and goes as they
turn. That is the paint; in the light of a match the two small ones read as pale opal and
only the Godsplinter as dark. Their light is `#66E6FF`, the Godsplinter's and the depth of the others' `#9957FF`,
on `CurseCreatures.asset`. (Until then they were purple, `#8E5CF0`.)
**Veilstone (resource):** `#5FD8E8` cyan. The two never share a hue.

**Fire (from [Fire.md](Fire.md)):** ember crack `#FF6A2A`, ash `#2A2A2C`.

**Cultures** — unchanged from the art brief:

| Culture | Stone / material | Cloth / banners | Roof | Magic |
|---|---|---|---|---|
| Alanthor | warm limestone `#737068`, foundations `#555550` | sage `#8CA680` | **dark slate** | arcane-machine, runic, cool white-blue glow |
| Runai | sandstone / cyan; copper domes | deep indigo, warm gold | sandstone / copper | light-blue, flowing |
| Feraldis | dark grey `#3A3A3A`, weathered wood `#5C3A21`, obsidian veining | crimson `#9E2A2B` | dark, angular | blood-red, eldritch |

### 3.4 The emissive ladder

Emission is `EmissionMap × EmissionColor`, EmissionColor in HDR. Anything
below ~1.0 does not bloom at threshold 0.9; that is deliberate, so the
ladder is the only thing that glows:

| Surface | Colour | HDR multiplier | Blooms |
|---|---|---|---|
| Building windows | `#FFB05A` | × 2.5 | yes, soft |
| Faction lanterns / sconces | faction *glow* colour (§4.2) | × 3.0 | yes |
| Veilstone outcropping crystals | `#5FD8E8` | × 3.0 | yes |
| Sanctum crystals (the landmark, §6.3) | `#FFE6A8` white-gold | × 1.5, **from inside** (rune inlay × 1.6) | yes, soft |
| Fortress crystals (the six floating over Fortress 4, with blue fire; never player colour) | `#2F7BFF` shell, `#A6D2FF` core | × 1.4 shell, × 4.0 core | yes |
| Unit skills, and the aether in the Siege Yard's engines and shots (§6.10, §6.11) | `#2889FF`, `#83C8FF` where it is hottest | × 1.35, × 2.0 | yes |
| Curse crystals (well) | `#B14BFF` | × 4.0 | yes, strongest static glow |
| The heart of a curse node (§6.12) | `#CF3CFA` | × 1.7; its light in the crystal round it × 0.7 | the heart, so that its facets are still seen |
| Curse pool | `#7FCB3A` | × 2.0 | faint |
| Curse shell (§6.6): the edge line, cut edges and tips of its crystal | `#C4FF95` | × 1.4, the edge line at 0.7 of it, all else far below | the edge line, softly |
| Veil seams (ground fissures near the curse) | `#3AD6FF` → `#8E5CF0` by proximity | × 3.0 | yes |
| Ember cracks (burning ground) | `#FF6A2A` | × 3.0 | yes, flickers |
| Territory border line, owned | owner glow colour | × 4.0 | yes |
| Territory border line, unclaimed | `#3A3F4A` | × 0 | no |
| Curse hold-radius ring | `#FF3AD6` | × 5.0 | the brightest line on the map |

Ability VFX keep their own authored intensities; they sit above this ladder.

The ladder's code home is `Assets/GameSystems/Rendering/Vfx/EmissiveLadder.cs`
(2026-09-18): every runtime visual that makes something glow reads its
colour there, so the rungs cannot drift apart across files.
The blue of the skills is on their materials instead, because no code paints it:
`Assets/GameData/Art/Skills/`, `Art/Arrows/` and `SiegeYard/Units/Materials/Siege_Aether.mat`.

### 3.5 Readability guardrails (checked before any pass is "done")

1. **Ground luminance.** A screenshot of open moss at default zoom, after
   grade, reads at ≥ 0.22 luminance (sRGB ~ `#3C3C3C`). Below that the
   map is night, not dusk, and units stop reading.
2. **Max zoom-out.** At the camera's far limit every unit is a lighter
   silhouette than the ground under it. If not, lift the ambient, not the
   exposure.
3. **All 12 swatches.** Every lobby colour is distinguishable on a lantern
   at default zoom (§4.2 solves Black / Brown / Maroon).
4. **Fog does not swallow the map.** At max zoom-out the far edge of the
   playable area is still visible through fog.

## 4. Where the player colour lives

### 4.1 The decision

> **Exception, 2026-10-02 — the castle set's roofs carry the player colour.**
> The stone wall's hoarding galleries, its hub and tower cones, and the
> Fortress's galleries, cones and inner-keep pyramid are tinted with the owner's
> colour. Tinted by MATERIAL — the gallery timber and the cone finials keep
> their own colours. (`WallModuleArt.IsRoofMaterial`,
> `BuildingFactionColorMarker.IsPlayerTintMaterial`.)
> Every other building keeps the rule below.
>
> **2026-11-02 — the tinted roof is VIVID, and the same for every colour.**
> The tile under the tint is the NEUTRAL `Castle_Roof_Player`
> (`Civs/Alanthor/Buildings/Art/Roof_Tile_Player.png`, the kit tile's
> luminance only), never the kit's teal `Castle_Roof_01`: teal × a swatch kept
> the teal's hue, so Blue looked right while Red went purple and Yellow green.
> `Waning Border > Art > Roofs > Castle_Roof_01 -> Castle_Roof_Player`
> re-points every slot in the Age 0 / Alanthor / sect prefabs; run it after
> authoring a building from kit roof pieces. The tint itself is the lobby
> swatch with its saturation pulled 75 % of the way to full and its value × 0.8
> (`BuildingFactionColorMarker.PlayerTint`; `PlayerTintSaturate` /
> `PlayerTintValue`) — the look the old teal-times-Blue Fortress had, now in
> every hue. It replaces the 30 % grey fade of 2026-11-01, which read as slate
> for everyone. The Alanthor theme's own teal pyramids (`Al_Tile`,
> Roof_Tile_04) are not player roofs and are left teal.

Roofs are **dark slate** (`#3B3E46` Alanthor; the culture roof material
otherwise). The player colour is carried by:

1. **Lantern / sconce / window glow** — emissive, HDR × 3, blooms. This is
   the primary read at night and at zoom.
2. **Cloth** — banners, awnings, tents (Runai). Diffuse, atlas-swapped as
   today.
3. **Selection ring, health bar, minimap** — unchanged.

Units are untouched: authored materials, ownership via ring / bar /
minimap, as the current rule already says.

### 4.2 The glow colour

A lantern painted Black, Brown or Maroon is a dead lantern. The emissive
uses the swatch's **hue** at a floor of saturation and value:

```
glow = HSV(hue(swatch), max(sat(swatch), 0.55), max(val(swatch), 0.85))
Silver (hue-less) → #DCE6FF   Black → #9AA6C8 (cold white-blue)
```

`FactionColors.GetGlow(faction)` is the single place this lives; every
emissive consumer (lanterns, border line, minimap glow if ever) reads it.
Cloth keeps the plain swatch.

### 4.3 What changes in the rule

`BuildingFactionColorMarker.Apply` today: (1) `*roof*` node → solid
faction colour; (2) `*stripe*` → tint; (3) atlas pixels in hue 190–260°
with sat > 0.20 → faction hue, value preserved. Rule 3 is what recolours
the blue-painted roofs in the shared atlases (`Assets/GameData/Art/Atlases/`).

- Rule 1 becomes `*roof*` → **slate**. (No roof-named nodes were found in
  the current variant prefabs; the rule stays as a guard for authored
  ones.)
- Rule 3 is unchanged in logic and **extended to `_EmissionMap`**: the same
  hue-band swap runs on the emission texture, and `_EmissionColor` is set
  to white × the ladder multiplier. One rule, two textures.
- The atlas is **repainted** so the rule finds the right pixels: roof
  regions leave the 190–260° band (slate), lantern / sconce / cloth
  regions enter it (marker blue), and a new `Texture_01_Emission.png`
  carries warm windows (`#FFB05A`) and marker-blue lanterns.
- **Interim, until the atlas is repainted:** rule 3 multiplies the swapped
  roof pixels by 0.45 and desaturates 40 %, so roofs read as dark faction
  colour instead of the current saturated slab. Removed when the repaint
  lands (task 5); it exists so Pass 1 is shippable without 2D work.
  Shipped 2026-09-18 as `InterimSwapValue` / `InterimSwapSaturation`.

**Rule 0 — the painted player-colour mask (2026-09-29).** A model whose
artist paints a player-colour mask takes the colour exactly where the mask
says, and that includes roofs: the mask overrides the slate rule for the
pixels it covers. The mask is a greyscale texture whose name contains
`PlayerColorMask`, placed in the URP Lit material's `_DetailMask` slot; white
= full faction colour (its hue and saturation, the albedo's own shading),
grey blends, black keeps the authored albedo. It runs before every other
rule, and a masked material never gets the atlas hue swap. First use: the
new house model's roof tiles (`Hut/Materials/Toit_texture.mat` +
`Hut/Textures/Toit_texture_PlayerColorMask.png`). The mask and the albedo
it recolours should be Read/Write enabled, or the recolour takes a GPU copy.

Culture variants (Lv1–Lv3 branches of the `*Variants.fbx` models)
reference all seven atlas materials; §12 Q1 is which one Age 0 actually
samples.

### 4.4 Local light

One warm point light per **large** building (Hall, Barracks, Archery
Range, Temple, culture halls): colour `#FFB05A`, range 14 m, intensity
4.5, 4 m above the pivot, **shadows off**, dark while under construction.
None on Huts, Gatherer's Huts or wall pieces — the rule is the shorter
footprint side ≥ 8 m (`BuildingLanternLight.asset`). The renderer is
Forward+ so the count is not a per-object limit, but the budget is a
design choice: light pools mark the *important* buildings. Placed in
WORLD units, not local: building roots carry an arbitrary authored scale.
A painted building (§6.8) brings lamps and fires of its own and gets none of
these.

## 5. Ground

### 5.1 Terrain layers

Each map's four Substance layers are replaced by four hand-painted,
low-frequency layers from the §3.3 ground palette — **Moss, MossDark,
DirtPath, Stone** — plus **CliffRock** on slopes. Tiling ~8 m; detail
comes from the splat *pattern* and from the **procedural road network**
([Roads.md](Roads.md)) — the map author paints no paths and no paving;
plazas and roads are generated from what is built and where. `Rock` and `NoWalk` currently point at the same Substance rock
and can share the new CliffRock.

Layers live in the map folder (`Assets/GameData/Scenes/Maps/<Map>/`) as
today; the root-level `Assets/*.terrainlayer` duplicates are removed once
no map references them. Hollow Table is the first map; the others follow
the same set.

### 5.2 Overlay channels (`TWBTerrainOverlays.hlsl`)

The overlay model — a 128² world-space mask sampled per pixel, edges eroded
through value noise — is kept exactly. What changes is what each channel
*draws*:

| Channel | Now | Target |
|---|---|---|
| `_TWB_CultureMask.A` | unused since 2026-12-24 | — (the curse left the mask: it is a field of its own, drawn from the cells that hurt, §6.6) |
| `_TWB_CultureMask.R` (Alanthor) | white slate bricks | unchanged texture, tint down to `#737068` limestone |
| `_TWB_CultureMask.G/.B` (Feraldis / Runai) | placeholder tints | Feraldis: ash + ember cracks via the Fire states; Runai: sand `#B59A6B` drift. Both are Pass 2+ and gated on those cultures' art |
| `_TWB_BloodMask.R` (blood) | spatters + puddles | unchanged |
| `_TWB_BloodMask.G` (region boundary) | darkening line, baked once | unchanged (the in-world border LINE is §8) |
| **`_TWB_BloodMask.B` — new: veil seams** | — | baked once at load like the boundary channel: a distance field from every well and veilstone outcropping, eroded by the same noise into branching fissures. Emissive `#3AD6FF` near outcroppings shading to `#8E5CF0` near wells, × 3. Static; costs one channel of a texture already sampled |

Ember cracks are **not** a new channel: they are the Burning ground state
from [Fire.md](Fire.md) and render through whatever that state's pass
becomes. Ash floor is that document's Ash state.

### 5.3 Wet & sparkle

Smoothness stays low everywhere (hand-painted look) except blood
(`_BloodSmoothness`, unchanged). The curse's crystal (§6.6) keeps to the same
0.30 ceiling: its faces catch the sun by a painted flash, whole face on or
off, never by a mirror highlight.

## 6. Curse & veilstone objects

### 6.1 Colour language

**Purple is the curse. Cyan is veilstone.** They are never mixed on one
object, but for the curse's creatures: they are its will in crystal of every colour, dark
and opal (§6.13), and what tells them from a vein of veilstone is that they move. The well is a *purple* crystal cluster growing over a *cyan* seam;
an outcropping is *cyan* only; once the curse has taken it, that light is out and
it is *purple* (§6.12). `Faction.Border` in `FactionColors` keeps its cyan for the minimap /
UI (where it denotes veilstone territory), and the in-world curse reads
purple from the terrain and crystals — "purple ground IS the scoreboard"
([Curse_And_Shardroot.md](Curse_And_Shardroot.md)). The ground and things it has
taken are violet in the depth and **sickly green in the light** (2026-12-24,
§6.6; fluorite is both): the violet says *curse*, the green says *taken*.

**Neon blue is a unit's skill** (2026-12-26, developer: *"Main color is Neon blue
on all"*). Whatever a soldier or an engine does beyond its normal attack is that
blue, for every owner and every culture that has the skill, and so is what the
Siege Yard's engines run on (§6.10, §6.11). It is deeper than veilstone's cyan and
is never on a thing that can be mined, so the two are not taken for each other. A
normal attack has no light at all.

### 6.2 Objects

| Object | Now | Target | Assets on hand |
|---|---|---|---|
| Well (LargeNode) | authored gem-cluster prefab, procedural spire fallback | purple crystal cluster (3–5 spires, HDR × 4) on a crust disc, mist at the base, ring of bone / dead growth | `Assets/MISC/SineVFX/TranslucentCrystals`, `Assets/Shaders/Crystal.shader`, Hovl "Magic effects pack" for mist |
| Curse node (SmallNode) | **since 2026-12-27 the resource node it grew on, taken: §6.12** | done; no pool and no mist | — |
| Veilstone outcropping | cyan gem cluster | unchanged shape, cyan HDR × 3, cyan veil seam radiating from it (§5.2) | existing prefab cache in `ResourceNodes/VeilstoneOutcropping/`. **Since 2026-12-25 painted, one of sixteen: §6.7** |
| Hold-radius ring (the "river") | — | see §8.2 | |
| Bone piles | — | scattered inside crust at pockets and wells | Synty FK `SM_Deadbody_Pile_01/02`, `SM_Dead_Guard_*` |

### 6.3 Every decoration is a readout

The reference is a painting and its decorations are free. In the game
each one must carry information, or it is noise at zoom:

| Element in the reference | What it means here | Source of truth |
|---|---|---|
| Crystal shell over the ground, ending in one bright cut line | cursed ground: **the line is where the damage starts** | `CurseGroundSystem`'s cells, Territory_Claims.md §6.9; §6.6 |
| Grass standing as crystal blades; rocks, shrubs and water sealed | the curse has this too | §6.6 |
| Purple crystals | a well, and its held state | Curse_And_Shardroot.md |
| A resource node in purple crystal, over it a glowing heart in claws and a beam of light | a **curse node**: the curse has this resource node and curses the ground round it; destroyed, it gives the node back | Territory_Claims.md §6.3; §6.12 |
| Threads of light between Crystallings | they are linked: each hits harder, and a blow on one is shared. A thread flashes when it carries one | Curse_And_Shardroot.md § Links; §6.13 |
| Beams from Veilstingers' lances to a star over their heads | a linked group fills its point. The larger and brighter the star, the sooner it shoots | Curse_And_Shardroot.md § Links; §6.13 |
| A bright shot with forks of light leaping on from where it lands | that point's shot: everybody a fork ends on was hit | Curse_And_Shardroot.md § Links; §6.13 |
| Crystals shooting up in a ring | one of the curse's creatures climbs out there: it strikes nobody until it is out | Curse_And_Shardroot.md § They break out of the ground |
| A violet lane from a Godsplinter with open wings to a building | it is about to fly along it into that building. Out of the lane one is safe; killed before it goes, it does not fly | Curse_And_Shardroot.md § Its one flight; §6.13 |
| Cyan crystals + cyan seams | veilstone, minable | ResourceNodes; §6.7 |
| Snow, wet, dust or ash on a resource node | the map's weather, nothing more: the node holds what it holds | §6.7 |
| White-gold crystal spires in a ring of standing stones, gold motes, a floating shard | a **Sanctum** — the territory whose holder earns Religion Points; the crystal marks the ground, not who holds it | Territory_Claims.md §11; §6.5 |
| Orange ember cracks | burning / burnt ground | Fire.md |
| Lava and glowing cracks on Forgefall | the map's volcanoes: scenery on ground nobody can walk on, never a hazard (2026-12-24) | [Maps/Compact_Maps.md](Maps/Compact_Maps.md) § Forgefall |
| Snow, icicles and green-grey ice on Broken Oath | winter, nothing more: ice is walked on, a pine stands only where nobody can walk, and none of it is ever cyan or purple (2026-12-25) | [Maps/Broken_Oath.md](Maps/Broken_Oath.md) § The look |
| Rose, smoke and milk crystals on Trine Hollow | scenery, nothing to mine: one looks a little way into them, warm in colour, without any light of their own. **They never glow and are never purple, cyan or gold**, which stay the curse's, the veilstone's and the Sanctum's (2026-12-28) | [Maps/Trine_Hollow.md](Maps/Trine_Hollow.md) § The look |
| Giant mushrooms on Palecap | trees of that land. Matte: glowing fungi are Wild ground | [Maps/Compact_Maps.md](Maps/Compact_Maps.md) § The look |
| Hoodoos and saguaros on Redmarch, blossom on Petalford, black pools on Sallowmere | scenery. A pool on Sallowmere's open ground is painted and walked through; only the moats stop anyone | [Maps/Compact_Maps.md](Maps/Compact_Maps.md) § The look |
| Magenta boundary river | the well's hold radius while a verb is in progress | Curse_And_Shardroot.md |
| Aurora veil along a border | this ground is the curse's — its edge, in place of a line | §6.4 |
| Bones | inside curse crust only | §6.2 |
| Dead twisted trees | Blighted nature region | Territory_And_Nature.md §2 |
| Glowing fungi | Wild nature region floor at night | Territory_And_Nature.md |
| Blue lanterns on buildings | the owning player | §4 |
| Warm windows | any complete building (dark = under construction / abandoned) | §4.3 |
| Earthen trails and plazas | sites joined within one territory; someone builds or walks here | Roads.md |
| Stone roads and paved plazas | an Age 1 culture holds this ground and the buildings are finished | Roads.md §5 |
| Rows of crops between channels of water, round a mill | a Farm's field: the ground they stand on is the free ground it is paid for | [Age_1_Alanthor.md § The field's look](Age_1_Alanthor.md) |
| Dust puffs at a building's foot | construction progressed (one Hovl puff per 5 % built; a painted building has its own dust, §6.8) | `BuildingEffectSystem.asset` |
| Grey smoke plume from a roof | a finished building below half health; it grows as health falls and fades once repaired above 60 % (Hovl "Smoke loop", URP material in `GameData/Art/Vfx/`) | `BuildingEffectSystem.asset` |
| A painted building broken down and on fire | less than half its health is left, or less than a fifth; repaired past that, it puts itself together again | `PaintedBuildingArt.asset`; §6.8 |
| Old stones standing in rubble | a Fortress stood here: the ruin under it never falls | §6.8 |
| Green rising crosses on a unit | that unit was just healed — any heal source, never building repair (Lana `Regeneration_health`) | `UnitHealVfx.asset` |
| An ability's own effect on its target | the ability landed; timed ones loop for their duration, passive auras loop on the carrier (each ability's `<Name>_Effect.prefab`, `AbilityDefSO.vfxPrefab`) | `AbilityVfxPlayer.asset` |
| Speed fog on an economy building | the Ledger has automated it (+30 % yield, 30 s) | Ledger `AutomateFacility_Effect` |
| Gold orbs / gold dome / hearts / slowing fog on King Lexor | King's Call aura / Liquid Courage / Life Cling / Veilshift Withdrawal | KingLexor `Abilities/` |
| Coins on the ground, and a coin turning over soldiers' heads | a Guildmaster's **Largesse**: whoever wears one is after the coins and neither fights nor obeys | `GuildmasterGold.asset`; §6.16 |
| The heap of golden cubes on a Guildmaster's back | his hero level: one cube at 1, nine at 10 | `GuildmasterHero`; §6.16 |
| Small golden cubes flying to him, or from him | a death has paid him; or he restocks or buys whoever they fly to | `GuildmasterGold.asset`; §6.16 |
| Green healing ring / green dome / leaf poof | Renewal: Hands of Plenty landing (+ regen loop at III) / Second Wind ward / Raise Anew | `SectPowerVfx.asset`, `RenewalVfx.asset` |
| A wave that runs over the ground from a crystal statue, and a faint edge where it ends | a Litharch's **ward** has just pulsed; the edge is how far it reaches. Its shape and colour say which ward: rings, green arms, a blue beam, gold squares, a toothed ring | §6.8; `WardPulseVfx.asset` |
| A wall of light along the curse's edge | a Cleansing Ward holds the line there. When it rears up, a pulse is pushing the curse back; a Cleanse Pulse does that once, out from where it lands. The crystal behind it is still cursed | §6.8; `WardPulseVfx.asset` |
| A green field on the ground and on the minimap, lighter where it is denser | **one's own dead, those who can be brought back**: drawn while Revive is aimed, and for some seconds after The Great Rewind where they stood up. The scale ends at the densest place, so the lightest green is always where most of them lie. Its owner alone sees it, and it never covers units or buildings (2026-12-30, decision 158) | `FallenMap.asset`; [Sects.md](Sects.md) § Sect of Renewal |
| Loot glow on the ground / flicker on a unit | the Shardroot lies here / this unit carries it (drop and pick-up bursts mark the change) | `ShardrootVfx.asset` |

### 6.4 The curse veil (2026-09-18)

> **Not drawn at present.** It stands along territories the curse holds, and
> since 2026-10-16 the curse holds none (Territory_Claims.md §6.9.4). The edge
> of cursed ground is the crystal shell's (§6.6).

**The edge of cursed ground is not a line — it is a standing veil.** Every
territory the curse holds gets, along the same traced boundary curve the
decal renderer uses, an **aurora rising from the ground**: a translucent
double arch (feet on both sides of the boundary, peak over it, so it is
never edge-on to the RTS camera) whose brightness drifts along the line in
slow curtains, with vertical rays streaming upward and bursts that leave
the feet and climb, in emissive dark cyan and purple; wisps of the same two
colours drift up off it. Player and unclaimed borders keep their decal
lines. **Cursed territories draw no purple line at all** — the veil is the
border.

This is the one place cyan and purple meet on one object: the veil is
where veilstone and the curse touch. §6.1 stands everywhere else.

Built from `TerritoryBorderCurves`' loops when the curse takes a
territory, torn down when it loses one (`CurseBarrierVfx`, config in
`CurseBarrierVfx.asset`; shaders `TWB/CurseBarrier` and `TWB/CurseWisp`,
materials in `Resources/CurseBarrier/`). Textures are the purchased packs'
(UNI noise, Hovl smoke); their materials and shaders could not be reused —
Hovl's are built-in-pipeline, UNI's are VFX Graph beams.

Tuned live with the developer on 2026-09-18: first cut too thick and too
bright; now arch half-width 1.1 m, height 3.2 m, wisp intensity 0.9, body
0.06, and "getting better" — expect more passes.

### 6.5 The Sanctum crystal (2026-10-18)

Every Sanctum territory carries one landmark: a cluster of tall faceted
crystal spires (the main one about 8 m) rising from a weathered two-tier
stone plinth, ringed by leaning grey standing stones (one fallen), a broken
rune inlay glowing faintly in the plinth, a shard turning slowly above the
spires, drifting gold motes and one soft warm point light that breathes.

**Colour: white-gold `#FFE6A8`** (the `Sanctum` rung of the ladder). It
means sanctity, so it must never read as either reserved crystal colour —
not cyan (veilstone, §6.1), not purple (the curse) — and it sits whiter and
cooler than the orange `#FFB05A` windows so it does not read as a building.
It says *this ground is a Sanctum*; it shows no owner (no player colour) —
the border line says who holds it.

**It is clear, and its light is inside it (2026-12-28).** One looks into the
spires (`TWBCitadelCrystal.shader`, the picture inside is
`SanctumCrystal_Inside.jpg`), the light stands at their foot and fades towards
the tips, and the facets keep their edges. Before, the whole cluster shone
evenly and burnt out to a white shape at every zoom.

It is placed at load on every Sanctum, authored or resolved from the seed
(`SanctumCrystal.LayAll`, called by `TerritoryResources.Spawn`): near the
territory's centre on node-legal ground with a walkable ring around it, and
it blocks a node-sized 4 × 4 m square so units walk round it and nothing is
built on it. It changes no rule. Art is generated, not Synty
(`Waning Border > Art > Author Sanctum Crystal`, `SanctumCrystalAuthor.cs`;
previews via `Render Sanctum Crystal Preview`); prefab, materials and the
`SanctumCrystalVisual.asset` tunables live in
`Assets/GameData/TechTree/ResourceNodes/SanctumCrystal/`. Only transforms and
the light move per frame — the crystal material stays static (§10).

### 6.6 The crystal shell (2026-12-24)

Developer: *"The curse should look less chemical and more crystal-like. It is
supposed to be reality encasing itself in crystal, engulfing everything it
touches."* and: *"There must be a CLEAR edge to the crystal curse (this is
important for gameplay because units inside take damage)"*, *"no grass inside
curse (but it can appear crystallized in tall blade-like crystals)"*, *"cell
field is the truth source"*; and of the first try, whose crystals were painted
on the ground: *"I am concerned about 3D looking crystals stamped flat on the
curse. It should look more natural, more like a continuous 3D crystal layer and
not so much as a flat texture."*

**The crystal is a thing, not a picture.** Over all cursed ground lies one
continuous sheet of grown crystal in real facets, ten centimetres to nearly a
metre thick: broad and glassy here, crowding into points there, thicker and
thinner in wide drifts, so that no tile is seen to repeat. No light, shadow or
crystal is ever painted on: every face is lit by the way it lies, and through it
one sees more facets, deeper down, that slide against it as the camera moves. The
facets are big enough to be told apart at default zoom: any finer, and the sheet
reads as gravel.

**The world is still there, caught inside.** Nothing is repainted: the ground,
the roads and the blood on them are seen through the layer, drained of colour
and bent by its facets; clear where it is thin, lost where it is thick.

| What it takes | What it becomes |
|---|---|
| Open ground, roads, paving | sealed under the layer |
| Water | the same layer, lower, on water that lies still: no drift, no waves, no glints |
| Grass, tall or billboard | gone, up to a step outside the edge; inside, clusters of tall straight blades with cut tips, leaning downwind as the grass did, and in drifts as grass grows: tall and close here, low and thin there |
| Bare ground | low shards growing out of the layer, sparse |
| Cliffs and outcrops | sealed from the foot up as far as the curse climbs (11 m from cursed ground), dark violet under pale cut edges, with druses breaking out of them |
| Shrubs | still, dark, and burst open by shards |
| Trees, bushes, boulders and cliffs of the maps that are not a savannah | turned to crystal themselves, face by face, as the curse climbs them, with clusters breaking out of the ground round the foot |
| Buildings, resource nodes, the monument | yards and walls sealed from the foot up: a foot high at the edge, 2.5 m from 8 m inside on, with clusters round the foot. Roofs, banners and the player's colour stay clear, so one can always tell what it is and whose. A curse node has no skin: it is crystal itself (§6.12) |
| Units | never: a pattern that belongs to the ground would crawl over them |

**The edge is the rule everything else gives way to.**

- **It runs along the sides of `CurseGroundSystem`'s triangles, the same ones
  that hurt** (2026-12-26; squares of 2 m before, and the curse looked like a
  grid). They are irregular, so the edge breaks at every angle like the crystal
  behind it, and nothing of it lies along the map's axes. Only the very corners
  come out a little rounded: a hand's breadth on average, never half a metre
  off the true border. One exception: a hole of one or two clean triangles is
  drawn sealed, there being no room in it to stand clear.
- It reads as **one hard bright line** at every zoom (never thinner than a
  pixel), the lit cut edge of the layer, which rises from it as a solid pale
  lip about a metre wide, with shards leaning out over it. On the clean side a
  dark contour runs along it: on snow and pale sand that is what tells it apart.
  No haze, no feathering, no noise-eaten front.
- Grass stops short of it, so nothing hides it. Along ground nobody can cross
  (a cliff foot, deep water) there is no line: there is nothing to warn about.
- When the cells change, the front glides to its new place in 0.8 s. A new patch
  grows out of its middle in that time, and one that goes dies back to it; nothing
  is there or gone at a stroke. Ground that a
  Cleansing Ward or a Cleanse Pulse has just cleaned is shown clean a moment later:
  its crystal stands until the wall of light has come to it, a second at most, and
  the edge is right at that wall as long as it moves (§6.8). So after a pulse the
  line warns a moment too long.

**Colour: violet where no light gets, sickly green where it does**, pale at
tips and edges (§3.3). One mineral all over: the colour follows how thick the
crystal has grown, never a face's whim, or the layer falls apart into shards.
Never acid, never slime, no neon: it is a mineral. The ground under units stays
darker than they are (§3.5).

**Crystal keeps out of the game's way.** Nothing stands on roads, plazas or under
buildings, and the layer sinks where units stand, as tall grass does, and round
every node, taken or not (2026-12-27: it buried what is low on them); the
ground's decals (selection rings, spell marks) are drawn over the layer and the
small crystal. Neither is inked (PencilOutline): it would be a scribble under
every unit. Big clusters stand only where nobody can walk, and against things that
are in the way already.

How it is built:

| Part | Where |
|---|---|
| The triangles, the same for every match on a map | `Border/CurseGround/CurseLattice.cs` |
| The field: metres to the edge, how far it climbs, kept by one Burst job | `Rendering/Curse/CurseField.cs` |
| The layer: four kinds of tile whose borders all match, on a fixed grid, set on the ground by the shader | `Rendering/Curse/CurseLayer.cs`, `TWBCurseLayer.shader`; its height on `Curse Layer.mat` (land) and `Curse Layer Water.mat`; how coarse it is, `CurseField.TileSize` (16 m a tile) |
| Standing crystal, planted per 48 m square, drawn instanced, sized by the shader | `Rendering/Curse/CurseGrowth.cs`, numbers and meshes in `CurseGrowth.asset` |
| The skin over trees and buildings, and the clusters round their feet: their own meshes drawn once more, no prefab or material touched | `Rendering/Curse/CurseSkin.cs`; how high it climbs and how thick it is on `Curse Skin.mat`, the clusters in `CurseSkin.asset` |
| Billboard grass that leaves the curse's ground: Unity's own shader with that one thing added | `TWBCurseBillboardGrass`, set in the URP Global Settings by the Import Kit menu (they are not in git: run it once on a new machine) |
| The look, one copy for terrain, water, rock, crystal and shell | `Assets/Shaders/Curse/` (`TWBCurseLook`, `TWBCurseGround`, `TWBCurseField`, `TWBCurseLayer`, `TWBCurseCrystal`, `TWBCurseSkin`) |
| **The material to tune**, live in Play mode | `Resources/Curse.mat` |
| Meshes, and the layer as a flat map for what has no room for the real thing | `Assets/GameData/Art/Curse/`, made by `tools/blender/curse/` (`build_layer.py`, `build_crystals.py`), brought in by `Waning Border > Art > Curse Crystal: Import Kit` |
| Checks | `Waning Border > Debug > Report Curse Cells vs Drawn Edge`, `Curse Look Probe` |

What it costs, with the curse filling the view (Yiel Lymwerra, in the Editor,
2026-12-24): about 3 ms of the main thread and 1.6 ms of the GPU a frame, for all
the layer, the standing crystal and the skins together. The probe's `turn` and
`perf` orders measure it.

Retired with it: the curse channel of the culture mask with its widened halo,
and the raised crystal shelf (`CurseShelfRenderer`). They were two systems with
two different edges, and neither was the damage edge.

### 6.7 Resource nodes (2026-12-25)

Developer: *"Create resource node assets that match the maps. Add variants for
different weather's, also make 3-4 versions of each so they don't all look the
same"*, *"Use blender and the dota 2 character design guide (like you did in the
units and buildings)"*; of the result: *"I like them all"*, and *"Replace the
resource nodes on every map with this set."*

**A node belongs to the land it stands in.** Supplies, iron and veilstone are made
once for each land the painted maps consist of, in four versions each: 48 models,
all in one hand.

| Land | Supplies | Iron | Veilstone breaks out of |
|---|---|---|---|
| **Savannah** | prickly pear, melons, sorghum, aloe | beds of red sandstone, dark iron between them | the cracked crust of the ground |
| **Forest** | fallen trunks, berry bushes, mushrooms | mossy grey crags, rusty iron in their gaps | mossy rocks |
| **Citadel** | wheat in raised beds, storage jars, gourds | a quarry's steps, a fallen iron gate | the ruins: a wall, the paving, a column |
| **Volcano** | vines behind dry walls of lava stone | basalt columns round a heart of iron, a cracked lava bomb | basalt columns that turn to crystal |

**What it is shows by its outline alone**, before any colour and at the default
zoom, as in the Dota 2 guide. Supplies lie low, in an open ring round the spot
where the Gatherer's Hut goes. Iron is one heavy dark block. Veilstone is a fan of
blades, the tallest of the three and the only one that gives light: cyan, on the
`Veilstone` rung (§3.4). The land changes the rest, never this.

**The ground comes with it.** Every node lies on a bed of its own soil, 7 m wide,
that fades into whatever ground the map has there. Grass and undergrowth keep 3 m
clear of the nodes the player sees. A node in the fog clears nothing: the gap would
tell where it is.

**Weather belongs to the map** and is only a look. Rain, snow, dust and ash are
each a second painting of every node and its ground, with the order in which they
get there, so any amount between none and all of it can be shown. Today a map has
one weather, fixed:

| Map | Land | Weather |
|---|---|---|
| Yiel Lymwérra, Redmarch | Savannah | clear |
| Fiendstone Pass | Forest north of the river, Citadel south of it | snow, as much as the painted ground has at that spot |
| Forgefall | Volcano | clear |
| Trine Hollow | Savannah on the steppe, Citadel on the slate heights | clear |
| Broken Oath | Forest | deep snow |
| Highfold | Forest | snow where the ground has it |
| Every other map, scenario and tutorial | Forest | clear |

A weather that comes and goes needs one number: `ResourceNodeArt.WeatherShare`,
0 to 1, how much of its map's weather is there at the moment.

**A spent node** sinks into the ground in under two seconds, with the sounds it had
before, and the ground closes over it.

**What stays as it was.** The curse's wells and the Sanctum crystal (§6.5) are not
resources of this set. A curse node is one of these nodes, taken, and each of the 48 has
its own (§6.12, 2026-12-27). The rules have not changed either: where the
nodes stand, the 4 x 4 m they block and what they hold.

**The buildings on them** are made for the nodes, and leave them in sight (§6.8): the
Gatherer's Hut and both mines of Age 0, Alanthor's Guild, Mine and Veilstone Mine,
Feraldis' Labor Camp and both mines (2026-12-27), and Runai's Trading Post, Mine and
Sanctuary (2026-12-28).

How it is built (paths from `Assets/GameData/TechTree/ResourceNodes/` where no
other is given):

| Part | Where |
|---|---|
| **Which map wears what** | `ResourceNodeVisual.asset`, a row a map; a new map needs one only if it is not a clear forest (`otherMaps`). A row changed in Play mode shows at once |
| A node's view: its version and turn (from its network id and place, so the same for every player and after loading), its slope, its ground, its end | `ResourceNodeVisual.cs`, called from the three `PresentationSpawnSystem.<Node>.cs` |
| The land and weather at a place, their materials | `ResourceNodeArt.cs`; the sets in `Resources/ResourceNodes/`. A map loads only its own lands and its own weather |
| Shaders | `Assets/Shaders/ResourceNodes/` |
| Models and paintings | `Art/`, brought in by `Waning Border > Art > Resource Nodes: Import Art And Build Sets`, which checks every size against `tools/blender/resource_nodes/nodes.csv` |
| Checks | the `Curse Look Probe`'s orders `nodes`, `node`, `spend` and `dress` (all nodes in another land or weather) |

If a land's set is missing from the project, its nodes are drawn with the models of
before, which are still there.

### 6.8 Painted buildings (2026-12-25)

Developer: *"I think the building art style does not match the map style."* Of the
levels: *"The number of towers should not be the giveaway for the building tier, but
the height of the building and the amount of tech in it."* Of the old stones: *"The
starting monolith never gets destroyed."* Of damage: *"right now it seems to snap,
between 3 states then crumble."* And of the result: *"they look fine as they are.
stop changing them and apply them to Unity."* **So the look is approved: what comes
after follows it, and these are not retuned.**

**What is painted so far:** the Fortress from the bare ruin to level 3 of each culture,
eleven states in all, and of Age 0 the House, the Gatherer's Hut, the Mine, the Veilstone
Mine, the Barracks, the Watch Tower, the Temple
of Ridan, the Vault of Almiérra (made, but not shown any more: below) and the palisade
(fence, hub, gate). Of Alanthor also
the House, the Guild, the Mine, the Veilstone Mine, the Farm, the Garrison, the Archery Range, the Royal
Stable, the Siege Yard and the Vault of Almiérra, levels 1 to 3, the Temple of Ridan and
the Market (below), the stone wall, the Battle Tower at levels 1 to 3, the four sects'
buildings and the Litharchs' five wards. Every other building wears the look of §13 until it is made anew in this one.

**Painted as the maps are.** Few and heavy parts; brushwork laid on along every piece;
edges worn light on top and dark below, dark in the gaps. The colours are those the
game's buildings had before.

**One old building stands under every Fortress.** It is raised on the ruins of a
megalithic one, and the stones of the ruin are the same ones, in the same place, in
all eleven states: survivors build a shelter into them, a culture repairs them and
builds on. Nothing in a match moves them, neither damage nor the collapse. They stand
in the rubble, and the next Fortress goes up on them.

**A level is height and machinery**, never one more corner tower and never a wider
plot. Whatever else it is, it reads as a fortress. (The Battle Tower is the exception: its
levels are all equally tall, see below.)

| Culture | What it makes of the ruin |
|---|---|
| **Alanthor** | tinkerers first, Roman and Japanese second: clockwork, lenses, a coil, an aether light at the very top; thick red columns that reach the ground |
| **Feraldis** | an industry that runs on blood: dark rough stone, dark timber, deep red glow and fire, a great wheel that works the bellows; not a chimney in every corner |
| **Runai** | a place to trade and to rest from the sun: **awnings, drapes and floating pieces of the building are its core** (2026-12-27); desert magic holds the pieces up. A balloon is a rare extra, long and never a ball, and most buildings have none |

Developer, of Runai: *"Dial down on the hot air balloons and zeppelins. They don't have
to be everywhere. The core should be awnings, drapes and floating building sections."*

**Runai's Fortress** (redone 2026-12-27 by that rule; it hung from three balloons before)
is a tent whose top is a floating house. The upper house stands on a piece of the old
building, torn out of the ground, over a well of sand that runs upwards. Three **great
awnings** in the player's colour run from posts on the wall walk up to its rim; **drapes**
hang from its corners, drawn aside from the light; and **pieces of the same building float
beside it**, each on its own stones: a tent of rest and a room with its own dome. Level 2
adds a loggia, a ring of light, a minaret on a stone of its own, a cargo lift under the tent,
and the domes of the two gate turrets let go of their posts; at level 3 the great dome leaves
its tower and a tea pavilion hangs under the room. Heavily damaged it loses the room, an
awning and the domes; the tent, the minaret and the rest of the house hold to the end.

**Runai's Temple of Ridan** (2026-12-27, a plot of 8 m) keeps the people's circle, great
stone, ring stone and altar where they stand; the cracks in the old stones are healed
with gold. The golden crystal stands over the altar in a climb of glowing sand. Round the
back half runs a sandstone arcade, closed by two towers. **Awnings** in the player's colour
stretch from the old stones up to the dome; **drapes** hang in the arches and in a canopy
under the dome; **and pieces of the temple float with nothing under them but rising sand**:
the great dome, the heads of both towers, a tent of rest over the west wing. No balloon.
When the temple is nearly lost the light fails and all that floated comes down, the dome on
the altar. It goes up without scaffold: the blocks climb out of the sand, the floating
pieces are put together low, and once the light wakes they rise to their places.

**The rest of Runai** (2026-12-28) follows the Temple: sandstone with dark courses and
glazed tiles, player-coloured sails and awnings, purple drapes, and on every one of them a
piece that hangs in the air over a gap wide enough to be seen in a match, on a climb of
glowing sand. No balloon anywhere. **At level 1 a round tent floats, from level 2 a silver
dome;** levels add storeys, towers with floating heads and drapes, never width.

| Building | Plot | What it is |
|---|---|---|
| Trading Post | 4 m, over a supplies node | a round market deck on one pillar, a stall to each side; a crane from level 2, two lamps at 3 |
| Mine | 4 m, over an iron node | four piers and a gallery; the ore climbs out of the ground by itself in a whirl of sand |
| Sanctuary | 4 m, over a veilstone outcrop | four open arches under a dome of **teal glaze**, the only one that is not silver; minarets from level 2 |
| Waystation | 4 m | a gatehouse and a tower whose lantern burns under the floating dome; its shots leave from the lantern |
| Route Guard | 8 m | a drill court behind a gate, a hall at its back |
| Arrowyard | 8 m | a colonnade along a range with butts, and the archers' tower |
| Grazing Grounds | 8 m | stables on three sides of a paddock with water, palms and hay |
| Wagonworks | 8 m | a Sky Barge hangs over its slip under a crane, the smiths' hall beside it |
| Thessara's Crossing | 8 m, one level | a market hall with a great gate to each side, four minarets, and the greatest dome of the desert over it |

Damaged, a tower loses its head; nearly lost, the light fails and all that floats comes down.
They go up as the Temple does.

**Feraldis' Hall of Blood** (2026-12-26, levels 1 to 3, a plot of 8 m) follows the Feraldis
Fortress and grows out of the Barracks: its three old stones, its yard and its gate stay.
Developer, of the roof: *"darker"*: **charred shingles, near black; only the Fortress
keeps the red-brown ones.** In the yard a dead champion's armour is filled with blood.
Level 1 is a low hall with the armour in chains on a slab; level 2 adds a fighting storey,
a blood wheel and a raised vat; level 3 a tower, and the armour stands. **The path its
champion follows is shown on the ridge**: two crossed axes (Butcher) or a tower shield
(Bulwark), and nothing before one is chosen. Both signs are in the model, numbered, and the
shader leaves out all but one (`PaintedBuildingBody.Path`).

**Feraldis' Hall of Arrows** (2026-12-27, levels 1 to 3, a plot of 8 m) stands on new ground
and is told apart by its outline: it turns its gable to the yard, and before the gable **ten
bows of horn spread like a tail from one iron hub**, a great arrow laid on each. A lane runs
beside the hall to a butt of black stone with bloodied targets. Level 1 is a low hall with a
hand winch; level 2 adds the fighting storey, the fan goes up with it, and Slaves walk in a
treadwheel that winds it; level 3 a tower with a second fan of red-hot heads, and a trough of
fire where they are dipped. **The path stands on the butt**: a great quiver (Rain), three hooked
heads (Barbs) or a cauldron of pitch (Pitch). Roof, stone and flags as the Hall of Blood.

**Feraldis' Hall of Wheels** (2026-12-27, levels 1 to 3, a plot of 8 m) is told apart by **two
bladed wheels taller than a man on one axle**, hung in a cradle over the ramp before its gate and
turning slowly. Level 1 is an open shed, half of its roof still bare rafters; level 2 adds the
fighting storey, a forge chimney and a grindstone that the wheels drive; at level 3 the wheels
hang high between horned posts and a finished hull waits under them. **The path stands on the
block at the back on the left**: a war drum between banners (War Banner), an iron censer full of
embers (Dread) or an iron ram's head (Juggernaut). A sign never has a fire of its own: fires
belong to the building and would burn on every path's sign.

**Feraldis' Hall of Stones** (2026-12-27, levels 1 to 3, a plot of 8 m) is told apart by **one
throwing arm with an iron claw** on a bastion of black stone, held down by chains: an engine of
war, not a crane. A small roofed hall stands beside it. At level 1 the arm lies low over a heap
of cut stones, its claw open; at level 2 it stands half raised with a stone in its claw, a
capstan pulls it and a sledge on rollers brings stones; at level 3 it stands upright between two
horns and **the stone it holds burns**. **The path lies on the block in the front corner**: a
great dressed stone bound in iron (Breaker) or a basket of red-hot shot (Harvester).

**The skin of Feraldis' buildings: dark stone and rusted metal** (2026-12-27, asked for by the
user). Every Feraldis building wears it, the Fortress at all three levels too (the user, the
same day; its shape stayed as it was): black stone below, and above it
girders, plates and wheels of dark iron eaten by rust. **There is no raw timber anywhere.** Rust
lies in patches and never runs along a beam, or the beam would read as wood. Points, chains and
wheel rims are bare iron; roofs are riveted plates with a band in the player's colour.

**Feraldis' Hut, Labor Camp and Mine** (2026-12-27, levels 1 to 3, plots of 4 m). The camp and
the mine stand round their resource node, fit every version of it at every turn, and leave it
in sight.

| Building | Level 1 | Level 2 adds | Level 3 adds |
|---|---|---|---|
| **Hut** | a squat lodge, and before it the grated pit the Slaves are hoisted out of | a storey leaning out over the pit, a treadwheel, shields | cages hung from the beams, a chimney that burns |
| **Labor Camp** | an iron store on one stone pillar, the master's bell on its roof | a turning wheel of iron flails | another storey, a blood wheel and its tank |
| **Mine** | one iron fang hung over the ore, hauled by a treadwheel | a second fang, a blood wheel, horned posts | a furnace and glowing bars |

**The rest of Feraldis** (2026-12-27). Four of them show their state, so both sides can read it
from the game camera (`PaintedSigns.cs`):

| Building | Plot | What it looks like | What it shows |
|---|---|---|---|
| **Temple of Ridan** | 8 m | the people's stones, roofed in riveted iron, a basin of blood at the altar | |
| **Fiendstone Keep** | 12 m | **a castle** (redone 2026-12-28; it was a stepped tower before): crenellated curtain walls, four round corner towers, a gatehouse with portcullis and drawbridge, and in the middle a tall square donjon with its four turrets; the empty throne stands on the donjon's roof, two great swords before the gate. Dark stone and rusted iron, no timber; it looks so from Age 0 on | a red fire burns on the throne **while the Crowned is dead** |
| **Blood Pool** | 8 m | a low basin of black stone, a chute from each corner, a skull-headed spout | **the blood stands as high as the pool is full**: the basin is a bowl, so a little blood is a small puddle at its bottom; full, it seethes and the marks on the rim light up |
| **Great Forge**, levels 1 to 3 | 10 m | a square furnace with four mouths; then a blood wheel and a trip hammer, then a taller stack | a mouth is **walled up until its bay is bought** and **glows while the bay runs** |
| **Veilstone Mine**, levels 1 to 3 | 4 m | legs round the outcrop and a chained hook, then two hooks, then iron jaws and a crate of shards | |
| **The wall** (section, hub, gate, tower) | as the palisade | dark iron stakes in a foot of black stone; the gate has dragon heads | |
| **Muster Yard, Ash Pyre, Ruinworks, Chain Altar** | 8 m | a drill yard under banners; a pyre; a broken arch among breaking tools; an altar held by chains | |

Only the Muster Yard of the four sects' buildings can be built so far. A tower cannot be raised
on a wall of Feraldis yet; its model is ready.

**Alanthor's Garrison, Archery Range, Royal Stable and Siege Yard** (plots of 8 m) follow
the Alanthor Fortress: dressed stone, black tile roofs with toothed gold eaves, thick red
columns, clockwork, and aether light. Each is told apart by its outline and by what
stands in its yard, at every level:

| Building | Level 1 | Level 2 adds | Level 3 adds |
|---|---|---|---|
| **Garrison** | a hall behind a walled drill yard, a clockwork lantern on its roof | a second storey and a coil engine | a gun turret on a turntable, where its shots leave from |
| **Archery Range** | a hall beside three open lanes, targets under a roof at their far end | an upper gallery, crossbows on stands, a steel man to shoot at | the great target over it all, a range-finder on the roof |
| **Royal Stable** | arched stalls round a paddock, the farrier's blue gable with a gold horseshoe | rooms over both ends, an engine that drives the forge | a clock tower with a golden horse |
| **Siege Yard** | low works on an open yard, an armoured ram, a hoist turned by a great wheel | a trip hammer and its flywheel, a taller hoist | the great trebuchet, the furnace at full blast |

The Garrison grows out of the Barracks and keeps its plan: the hall, the three old stones
as its door, the yard, the gate, and every thing in the yard stand where they stood.

Developer: *"Alanthor buildings should not have palisade wall elements or unfinished
timber."* **That holds for every building of Alanthor's.** Of these four: *"No modern
cranes on the siege yard"*, *"No carrossel in the Royal stables"*, and instead of a
factory's sawtooth *"a normal roof like in the other buildings"*. **The four were approved on
2026-12-26 and are not retuned either.**

**The Alanthor House grows out of the Age 0 one** (a plot of 4 m) and keeps its plan. The
old stones stay where they are; the clay wall becomes eight sides between red posts, the
straw over the door an arch in the player's colour, the cooking fire a brass stove, the
firewood jars of aether, the chopping block an anvil. Where there was a cone of straw
there is machinery:

| Level | What it adds |
|---|---|
| 1 | eight tiled blades with lit glass between them, and the clockwork that moves them behind a window in the roof |
| 2 | a vaulted storey, pushed up through the roof on pistons, and the tall jar of aether that feeds it |
| 3 | a glass lantern with a ring and a globe round it, and an aether light as its highest point |

It goes up without a crane: posts push up, the upper storey is put together low and
jacked up, the roof opens like a fan. Its pipes are iron and its rods are gold, because
brass in the shade passes for raw timber.

**Alanthor's Temple of Ridan and Vault of Almiérra** (plots of 8 m) show who commands the
magic. Developer: *"These Must have monumental architecture that showcases Alanthor's
dominion over magic."* Each is built over the people's own building of Age 0: the old
stones, the altar and the wheel door stay where they are. Nothing of theirs is taller
than the Fortress of the same level.

**The Vault is Alanthor's from its first stone, in Age 0 already** (2026-12-26).
Developer: *"On age 1 the vault of Almiérra must already have the Alanthor look. It is the
monument that causes the rest of the age up, so it must be the teaser of what's to come."* So Age 0
builds the model of level 1 (`vaultal1`): it goes up between the people's huts, and when
it is finished it stays as it is while the rest of the base changes to its look. The
people's own Vault (`vault`) lies in the project, and nothing shows it.

| Building | What magic does there, and what holds it |
|---|---|
| **Temple of Ridan** | a crystal of golden light, as tall as a house, hangs over the old altar. It wants to rise: an iron collar, five gold chains and two turning rings hold it. Its light runs through the paving and lifts the lintel over the gate. Behind it stand two curved halls on red columns, and on the great stone a sun wheel |
| **Vault, level 1** | liquid aether in four glass columns under the gable, each in five parts, as the Vault has four bars; a round strongroom of steel, whose lid is built like the old wheel door |
| **Vault, level 2** | the lid is raised on six pistons, over a nest of veilstones |
| **Vault, level 3** | the lid stands high on red columns, over one great veilstone that floats between two turning lock rings |

What is magic comes last when they go up, and does the heavy work: the crystal climbs out
of the altar on its own light and is caught, the lid is set down shut and then driven up.
When they fall, the crystals go dark and break in three.

**Alanthor's Guild, Mine, Farm and Market** (2026-12-26) are made for what they stand on.
Developer: *"The farm and the guild must be designed in a way that incorporates the resource
nodes into their design and enhances them. Beware that the same resource node may have more
than one appearance."* The Guild stands on a supplies node and the Mine on an iron one, and
neither covers it. A Farm can never stand on a node: it is made for the field round it.

| Building | Level 1 | Level 2 adds | Level 3 adds |
|---|---|---|---|
| **Guild** | a walled garden whose beds are the node itself. On the two sides the camera looks from there is only a low kerb; on the two far ones walls with lit round windows, and sprinklers under their eaves. The house stands over the far corner, on red columns and on the glass main that draws the water up | a glass house, water mains along the walls, growing lenses | an aether sun between mirrors that shines on the beds |
| **Mine** | a rig on four red columns that straddles the rock; its screw goes down through it, whatever its shape | a second coil, a smelter and its stamp | a screw edged with aether, four burning lenses, a crystal under a red crown |
| **Farm** | a mill with cloth sails that waters its field: a basin with four sluices, corn on its terrace as there is round it | a storey more, wind jars on the sails, a glass water screw | a lens over the roof that gathers the sun for the corn |
| **Market** (plot of 6 m, one level) | a hall under a working balance: supplies in one pan, iron in the other, and on its pivot veilstone, the money; two clocks for the two prices, two striped stalls | | |

**The Farm's field belongs to it**, and is made with the nodes' own tools: two crops in rows,
each land's own, parted by four stone channels that start at the mill's sluices
([Age_1_Alanthor.md § The field's look](Age_1_Alanthor.md)).

**The Gatherer's Hut, the Mine and the Veilstone Mine of Age 0** (2026-12-26). Developer:
*"the resource buildings for age 0 are still using old assets. remake them."* They are made of
what the rest of Age 0 is made of (old stones, round trunks, lashings, thatch), and what each
is for can be seen in it:

| Building | What it is |
|---|---|
| **Gatherer's Hut** | a slatted store full of corn on a stump of old stones, so that what grows on the node goes on below and round it. The harvest hangs from its eaves, a basket goes up on a pole, a notched trunk is the way up |
| **Mine** | a deck on three trunks along the two far sides of the rock. Over the middle a great stone hangs from three trunks lashed together: let go, it breaks the ore, and a rope wheel hauls it up again |
| **Veilstone Mine** | a thatched loft in one corner, and in the other a long sweep with a stone on its tail, that plucks the cut crystals out of the cluster in a net |

What Alanthor builds there later keeps their places: the Mine its corners, wheel, flag and ore,
the Veilstone Mine the house on its left and the hook on its right.

**Alanthor's Veilstone Mine** (the same day). Developer: *"Alanthor veilstone mines are still
using the old prefab, even though a mine asset exists (if the exiting one doesnt fit the
crystals, make a new one.)"* The Mine does not fit them: crystals lean out as far as the plot's
edge, and in seven of eight versions and turns they reach into its rig. So this one stands round
them, and nothing but its crown goes over them: a great toothed ring on four red columns turns round the cluster, and
the saws that ride on it cut the crystals free.

| Level | What it adds |
|---|---|
| 1 | the ring with two saws, a drive house, a hook with a crystal in its claw, cut prisms in a stack |
| 2 | the engine as a second storey, a third saw, jars of aether |
| 3 | aether on the ring and on the saws, and a crown in which the greatest crystal of all turns |

**What is built round a node has to fit all of them**, four versions in each of four lands
and at every turn. For supplies that leaves free no more than the middle, for iron the four
corners and what is higher than two metres, for veilstone the four corners, and over the
crystals only what is higher than three and a half metres. `python3 economy/make.py check` (Alanthor) and
`python3 check.py` (Age 0) put every version into the building at every turn: nothing may reach
into one by more than 20 cm, and what does is masonry at the foot, or a post among leaves. When
the node is spent it sinks away, and what is left shows it: an empty garden, a screw in an open
shaft. A Veilstone Mine falls with its outcrop ([Territory_Claims.md](Territory_Claims.md)).

**Alanthor's stone wall** (2026-12-26) is made of the Fortress's parts: dressed stone, red
columns on stone piers, black tile with gold eaves, clockwork and aether. Developer: *"I want
the slanted walls like in the current design"*, *"Level 1 wall should be thin (like the
palisade)"*, *"Emplacements should look like towers above the walls, not below"*, *"The
gatehouse must feel grandiose and monumental at level 3, so do the towers and hubs."* Every
level is taller, deeper and has more machinery than the one before
([Age_1_Alanthor.md § The stone wall](Age_1_Alanthor.md) has the sizes):

| Piece | Level 1 | Level 2 | Level 3 |
|---|---|---|---|
| **Section** | a slanted wall under a tiled roof | a gallery under the roof, a glass main of aether along the ridge | an open walk between battlements with the owner's shields, a beacon on every section |
| **Hub** | an eight-sided tower with one roof | a lantern storey over it | open columns round the walk, a storey of loopholes, a turning core |
| **Tower** | a square tower | a clockwork gun turret on its roof | the walk runs through it; two storeys over it and the turret |
| **Gatehouse** | one roof with clockwork in it, two flags | flank towers | two towers of three storeys, a great wheel between them |
| **Ballista tower, cannon tower** | | the ballista's: a platform over the wall | both, on red columns; the walk goes through beneath |

**The Battle Tower stands by itself and matches the wall** (2026-12-26). It has a plot of
its own (4 m) and is made of the wall's parts by the same tools: at each level it has the
wall's courses and slant, its red columns on stone piers, its roofs and its turret. All four
sides are alike, with the owner's banner on each, but for the door in front, where its
garrison goes in.

Developer, of a first version that grew with the wall: *"level 1 tower is a cube, it must be a
tower. in stead of growing taller every level, it can grow more ornate and keep height
constant."* **So a level of the Battle Tower is ornament and machinery, never height.** All
three have one outline (a tall slanted shaft, a head, a roof, a gun turret) and stand a
little lower than the level 1 Fortress. The wall's own towers still grow with the wall: beside
a wall of level 1 the Battle Tower is by far the taller one, beside a wall of level 3 it is not.

| Level | What it adds |
|---|---|
| 1 | the shaft with its loopholes, four red columns from the ground to the eaves, a lit storey, a gun turret on a tiled roof |
| 2 | a ledge with jars of aether round the shaft, the owner's enamel on the roof, coils on the gun and an aether light over it |
| 3 | battlements with the owner's shields, an engine of aether in the open where the storey was, columns that go up through the roof and end in aether lights, two barrels |

All of them break, fall and go up like every painted building. So do **the two engines, by
themselves**: hurt, they come apart on their platform, their wreck lies there until it is
cleared away, a new one is put together while Replace Equipment runs, and they come down
with their tower. They turn to what they aim at and recoil. **What men and engines stand on
holds to the end:** a wall that is nearly gone still has its walk, and an engine's tower its
platform, until the piece itself falls.

**The sects' buildings and the Litharchs' wards** (2026-12-26). Developer: *"they must look
like statues"*, *"no animal statues, use crystal sculptures and abstract shapes in teh colors
that represent the sect"*, *"these runes must be grid aligned"*, *"adn take up one tile"*, and
*"The renewal one should be green (not to be confused with feraldis blood mechanics)"*. **So
every sect has one crystal sculpture, and carries it twice:** large on its building, small on
its ward.

| Sect, crystal | Building (plot of 8 m) | Ward (one build cell) |
|---|---|---|
| **Fortitude**, steel | **Stonehold**: four slabs locked round a charge, held by an iron clamp, over a blockhouse without windows | **Repair Ward**: the same block, clenched in its clamp |
| **Antiquity**, blue | **Reliquary**: a pile of plates like the leaves of one book, a slab of runes at every corner | **Celestar Lookout**: the pile, with a lens on top |
| **Renewal**, green | **Mending Hall**: blades that grow back in a spiral round a crystal mended with gold, over a round hall with beds for the hurt | **Healing Ward**: the blades and the mended crystal |
| **Prosperity**, gold | **Treasury**: cubes grown out of one another, over a strongroom with a round door | **Bounty Ward**: the cubes, the last one hanging free |
| none, clear | | **Cleansing Ward**: a drop over a bowl of clear water, between four points |
| **War**, **Ash**, **Ruin**, **Wrath** | Muster Yard, Ash Pyre, Ruinworks, Chain Altar (Feraldis buildings, above) | **War Drum**, **Ember Ward**, **Rust Ward**, **Grudge Ward**: each its sect's crystal on black stone, held in rusted iron |

- **No animals and no figures**: crystal and plain shapes only. A ward is known by its outline
  before its colour.
- **A sect's colour is never the curse's or a people's.** Renewal is the green of leaves: not
  red, which is Feraldis' blood, and not the yellow-green of the curse. The Lookout's blue keeps
  away from veilstone's cyan, and from violet, which is the curse's.
- **A ward fills its cell and stands square to the build grid.** Its slab is the whole cell, and
  nothing of it is wider ([Build_Grid.md § Buildings raised by abilities](Build_Grid.md)).
- The owner's colour is on the plates of a ward's plinth and on a building's shields, bands,
  banners and roof panels. The crystal never takes it.
- **A sect's ward breaks at one blow, and looks it**: it has no damaged states and shatters where
  it stands. The Cleansing Ward stands more, and breaks in stages like a building.

**A ward's pulse** (the same day). Developer: *"This redesign must also contemplate the pulse
animation and sfx"*, *"And vfx"*. A ward that is planted grows out of the ground, though to the
match it stands at once. At every pulse light climbs its crystal and the sculpture draws
together, then it opens, flares and sinks back; a wave runs over the ground to the edge of its
circle and throws up a few small crystals; and it has a sound of its own
([Sound_Effects.md](Sound_Effects.md)). Every ward has a hand of its own, so that it is known by
its pulse alone, also by someone who cannot tell the colours apart:

| Ward | The wave | What it throws up |
|---|---|---|
| Cleansing | rings on still water | drops |
| Healing | seven soft arms that turn inward | leaves that drift to the ward |
| Lookout | a measured circle with its ticks, and a beam that looks once all round | pages, out of the lens |
| Bounty | squares of gold, one in every build cell | cubes; a fountain of them when it has paid |
| Repair | a toothed ring, and cracks that close behind it | slabs that lock into place, sparks off the clamp |

**A common pulse is calm, and stays so.** It comes again and again as long as the ward stands,
and the burst of before was *"too polluting"* (developer, 2026-11-18). Only a ward that has just
been raised, or has paid, pulses at full strength. Between two pulses the edge of the circle
stands there, faintly. Of all wards of one kind only the one nearest to the camera is heard. On
snow light is lost, so there the ward's own colour carries the wave. Nothing is seen or heard of
a ward the player does not see. A Cleanse Pulse is the Cleansing Ward's wave, once, where it
lands.

**Where the wave meets the curse stands a wall of light that pushes it back** (the same day).
Developer: *"There should be a visual effects where the ward pulses meet the curse"*, and of a first
version with a flare, cracks and flying splinters: *"I don't like this. The effect should look like an
energy wall pushing back the curse"*. The wall is a sheet of light in the ward's colour that one looks
through, made of panes, with strands of light that climb in it and a bright line along its head and its
foot. It stands right before the crystal wherever the curse is in the ward's reach: one smooth line that
goes from point to point of it and bridges the gaps between them.

- **A pulse drives it on.** It rears up, leans over the curse and runs outward, fast at first and then
  slower, and the edge of the curse goes with it. The crystal before it slides on, crowds together and
  is heaped up against it, and shines in its light. Nothing breaks and nothing flies.
- **Between two pulses it holds.** When it has come to rest the crystal settles, and the wall sinks to a
  low, dim one. Where the curse creeps on, the wall gives way, until the next pulse.
- **What has grown inside the circle goes with the wave.** A patch that curse units have laid there stands
  until the front of the wave is over it. The wall keeps to the line and does not bend round such a patch.
- **A Cleanse Pulse drives one out from where it lands**, once, and it is gone when it has come to rest.
- **Where the circles of wards overlap** only the nearest one shows its wall, so that there is one line.
- It belongs to those two alone: the other wards do nothing to the curse. And a common pulse pushes less
  hard to look at than a Cleanse Pulse, for it comes again and again.
- There is no wall where nobody can walk, for there is no edge there either (§6.6).

**On water the wave runs over the water**, and the wall stands on it. The decal of
the ground lies on the bed, so a second sheet carries it on top wherever there is water in a ward's
circle.

**The foundation goes into the ground**, deep enough for the steepest slope a building
may stand on: a view is lifted until no corner is buried (`BuildingAnchors`), and what
shows on the low side is masonry. Round the foot lies trodden earth of the land's own
kind that fades into the map; a fire leaves it burnt.

**A building wears its map.** Sand, moss, snow or ash lies on its ledges and against
its foot, by the same row of `ResourceNodeVisual.asset` as the nodes (§6.7): **a new
map needs one row there for both.** Where snow lies in patches, a building has as much
of it as there is round about.

**The player's colour** is on cloth, shields, bands and a few painted panels, and only
where it is painted so (§4.1). It is made vivid by the rule of the tinted roofs.

**Plain flags** (2026-12-26). Developer: *"Remove the four civ flags altogether"*, and then:
*"I meant the flag symbols, not the flags themselves."* The flags hang where they always did,
on walls and on poles, in the player's colour, with their seams, stripes and hems. The four
signs are gone from the cloth: the rings of Age 0, Alanthor's four stones in a circle,
Feraldis' horned wheel and Runai's sun in a star. The cloths themselves are drawn without
them, so a flag on a new building is plain too. The seal over Runai's gate is two rings of
light, without the eight-pointed star it had (§9).

**What there is to see, and what it means:**

| To be seen | It means |
|---|---|
| Braziers, lamps, a forge's smoke on a whole building | it is finished, nothing more |
| A part of it down, the first fires | less than half its health |
| Nearly gone, and burning | less than a fifth |
| It puts itself together again | it was repaired past that limit |
| Half a building that keeps still | a site nobody works on: a piece comes only when the work has got that far |
| Rubble | it fell here. A keystone's stays until it is rebuilt on it; any other sinks into the ground after a while |
| A wave from a ward to the edge of its circle | what the ward does has just been done to everything inside |
| Gold cubes that leap out of a Bounty Ward | it has paid |
| Dark splinters that fly out of a Grudge Ward | an enemy has just been hurt for a kill |

There is no cut anywhere in this. From whole to rubble is one story, which runs
backwards for a repair; a site goes up piece by piece at any level, and on its own
rubble it takes in the old stones and sweeps up the rest. Under fog a building stays
as it was last seen. The limits are on `PaintedBuildingArt.asset`.

**The palisade follows its line.** Every cell of the fence has a section of its own,
which bends with the line, reaches half way to its neighbours, goes up and down with
the ground, and is built, breaks and falls by itself. When a gate is put into a
standing fence, it goes up right there while the sections it replaces sink away.
**So does the stone wall**, and its towers, hubs and emplacements go up in place too. Where the
line turns, its sections reach into each other, and they run into the gatehouse, whose foot is
wider than its head (`WallShape.GateHalf`): no slit may stay open between two pieces. On a
level 3 wall the battlements that would stand across the walk are left out: a piece can carry
a number, and the shader leaves out the numbers it is told (`PaintedWallGaps.cs`, `_Gaps`).

How it is built (scripts in `Assets/GameSystems/Rendering/PaintedBuildings/` where no
other place is given). All of it only shows the match and never touches it:

| Part | Where |
|---|---|
| The prefabs, each next to the one of before | `<name>_Painted.prefab`, named by the SOs like any other |
| The view of one building, and the form it has right now | `PaintedBuilding.cs`, `PaintedBuildingBody.cs` |
| How it breaks, how it goes up, what remains | `PaintedBuildingFall.cs`, `PaintedBuildingRise.cs`, `PaintedRemains.cs` |
| The fence and the stone wall, and whatever is put into them | `PaintedWallRun.cs`, `PaintedBend.cs`, `PaintedWallGaps.cs`; `WallCurveVisual` lays it instead of baking |
| The engines on a wall: aim, recoil, damage; a new one going up | `PaintedEngine.cs`, `PaintedEngineSite.cs` |
| Smoke, dust and fires of all of them together | `PaintedAir.cs` |
| The ground round the foot, and the lamps' light on it | `PaintedFooting.cs` |
| A ward's pulse: its clock, the sculpture, the wave, the small crystals, the sound | `WardPulseVfx.cs` in `Sects/Shared/LitharchWards/`; the simulation tells it what happens (`SimSignals.Ward`) and hears nothing back |
| **The pulse's colours, strengths and times** (`commonPulse` is how calm a common one is, `commonPush` how hard it pushes the curse; `wallLow`, `wallHigh` and `wallHolds` are the wall) | `WardPulseVfx.asset` beside it |
| How each wave is drawn, and the wall of light (`WardWall`) | `TWBWardLook.hlsl` in `Assets/Shaders/Wards/`; on the ground by `TWBWardPulse.shader`, on water by `TWBWardPulseWater.shader` |
| Where the wall stands: each column of its mesh looks for the curse's edge as it is drawn at that moment | `TWBWardWall.shader` |
| The curse's crystal waits for the wall, and is shoved and heaped before it | `CurseField.Push`; `TWBC_FieldAt` and `TWBC_PushAt` in `TWBCurseField.hlsl` (§6.6) |
| Which land lies where | `PaintedBuildingArt.cs` |
| **Limits of damage, how long rubble stays, the materials** | `PaintedBuildingArt.asset` |
| The paint | `Assets/Shaders/PaintedBuildings/` |
| Models and brushwork | `Assets/GameData/Art/PaintedBuildings/`; how each one falls and goes up in `Resources/PaintedBuildings/`, read when the first of its kind is hit or founded |
| The build menu's pictures | `PaintedBuildingIcons.cs` (editor), called by `Render Building Icons`; `Open` there names the buildings that are taken from the match camera's side, and the node that is put into them |

**There is no texture atlas and no second model for damage.** A mesh knows which stone,
beam or strip of cloth each of its triangles belongs to and how far it is from a worn
edge; a small table says how each of these pieces is painted; the shader lays the
paint on. So a building that comes apart keeps its paint, and one mesh serves every
land, every owner and every state of ruin. The price: the models are files of their
own kind, not FBX (§13), written by `tools/blender/painted_buildings/`.

What it costs: a building is one mesh and one material, from 7,000 triangles (Veilstone Mine of
Age 0; the House 8,000, the Alanthor one 10,000 to 14,000) to 98,000 (Runai Fortress, level 3), a sect's
building 16,000 to 26,000, a section of
the fence 2,400, a ward 1,400 to 5,300. With a base in view
a frame took 5.5 to 9 ms in the Editor (films of real matches, 1280 x 720). After a
change to a shader the Editor shows buildings in plain cyan for a few seconds while it
compiles; a build never does.

**A new one:** put its three files into the two folders, give it a row in `States` of
`PaintedBuildingPass.cs` (its plot, prefab, SO, and where its shots leave from; `#Alanthor` behind the SO
means the look that culture gives a building without levels, `@hub` that slot of a wall's
level; an engine gets a row in `Machines`), then
run the steps of `Waning Border > Art > Painted Buildings` in order: `1` makes the
prefab, `2` has the SOs use it, `4` draws its icon. `3` goes back to the models of
before; draw the icons again after it (`Render Building Icons`). **Mind its name:** one
that begins with `age`, `al`, `fe`, `ru` or `site` is taken for a Fortress on the old
stones (`PaintedBuildingModel.OnRuin`), and its rubble never sinks.

**To check one**, enter Play mode and run `Film: Launch`, then `Film: Run`. It plays the
shot list of `Temp/painted-film/film.json` in a real match, saves the pictures, and
always leaves Play mode again; the orders are in the head of `PaintedBuildingFilm.cs`. Wards,
Cleanse Pulses, cursed ground, dying soldiers, a match that runs faster or slower than the film, and
the list of moments at which a ward is heard (for the sound of a video) are in
`PaintedBuildingFilm.Wards.cs`.

### 6.9 Arrows (2026-12-26)

Developer: *"Arrows are barely visible when the game is zoomed out, I mostly see
them because of their shadow - Which is too large!"*

**An arrow never gets thinner than a few pixels.** The arrow and the crossbow's
bolt are models of their own (`Assets/GameData/Art/Arrows/Arrow.fbx`): an ash
shaft, a broad steel head, pale feathers with a dark band, both larger than real
ones. Close by they are drawn in their own size. Farther off the shader
(`TWB/Units/Arrow`) draws them thicker, so that the shaft keeps at least a set
share of the picture's height, and longer with it. Head and feathers grow less than
the shaft does, or an arrow would turn into a stick with a block at its end. The large
bolt of a ballista (level 3 of the watch tower, the ballistas on a wall and on the
Keep) is drawn by the same shader and stays the largest of them at every zoom.

**Bowmen and buildings shoot arrows, crossbowmen bolts.** What a building shoots flies
as flat as a bolt does, and is an arrow all the same.

**A dark line runs round it,** as wide on the screen from near as from afar: a pale
arrow is lost on snow without it, a dark one on dark earth. The line is the arrow's
own. The ink of the picture (the post effect that outlines everything else) leaves
arrows out: from afar nothing would be left of them but that.

**The shadow is a streak as thin as the arrow.** A texel of the sun's shadow map is
as wide as a man, which made a blot of every arrow. So an arrow casts no shadow
there. A thin dark streak lies on the ground where its shadow falls
(`TWB/Units/ArrowShadow`), as long and as thick as that arrow is drawn just then and
turned as it is turned, and fades the higher the arrow flies.

**A normal shot has no light and no trail** (rule of 2026-11-25). Only a shot made
with a skill shines and leaves one, and it says itself which skill it was
(`SkillShot` on the projectile): Double Shot, Arrow Shower, Charged Shot,
Choreographed Volleys, Ranging Shot. A trail stays in the air until it has faded,
after its arrow has landed. The shots of the Siege Yard's engines and of the cannon
on a wall shine too (§6.10).

How thin an arrow may get, how much longer it is drawn and its dark line are on
`Arrow.mat`, `Bolt.mat` and `Ballista Bolt.mat`; the streak, the trails and the light
of every kind of shot are on `ProjectileVisualSystem.asset`. Code:
`Rendering/Vfx/ProjectileVisualSystem.Arrows.cs`. The models come from
`tools/blender/unit_skills/arrow.py`, the ballista's bolt is made in code
(`BallistaBoltVisual`).

### 6.10 The Siege Yard's engines (2026-12-26)

Developer: *"Author the siege equipments, replace the trebuchet by a canon. They MUST
appear magical"*.

**One family with the cannon on the wall:** red lacquer, dark iron, brass and gold,
plates enamelled in the player's colour, and glass full of **aether**, a neon-blue
light that swirls. Aether does the work that rope and weights would do, and on each
engine something heavy hangs in the air:

| Engine | What makes it magical | What it does when it strikes |
|---|---|---|
| **Battering Ram** | its beam hangs in two hoops of runes and touches nothing, below a roof of dark tiles in gold with an eye in its gable | the beam is drawn back before the blow and thrown at the wall in the moment the blow lands; ring, flash and splinters at its head |
| **Catapult** | two drums of aether wind the arm; the stone floats between the four claws at its end, in a ring of runes | the arm goes over the top and strikes the bar; what lay on it is what flies, and the next one is there when the arm has been drawn back |
| **Cannon** (`Alanthor_Trebuchet`) | a crystal heart hangs over the breech between claws that do not hold it; a ring of runes turns before the muzzle | the barrel sinks after a shot and rises again as the engine reloads: raised, it is loaded; a shot breaks out of the muzzle in a burst of light and throws barrel and carriage back |

**The light is the reload.** It is low after a shot, gathers as the engine reloads,
and flares when it shoots. What floats turns the faster the more light there is.
Wheels roll over the ground they cover, the outer ones faster in a turn.

**What they shoot is light as well:** the Cannon a ball of aether, the Catapult the
stone, iron ball or crystal that lies on its arm, wrapped in it. Both draw a comet's
tail. Where a shot lands, a filled disc as large as the engine's `aoeRadius` shows
who was hit, with a wave, a flash and splinters over it. The cannon on the wall
keeps its model (§6.8) and its muzzle smoke; its ball and its blast are these now.

**Their looks follow the faction** (`UnitAgeKit`):

| Step | Ram | Catapult | Cannon |
|---|---|---|---|
| Siege Yard level 2 | a pennant of the player's colour | the same | (trained from level 3) |
| level 3 | two, crystals along the ridge, lamps at the eaves | two, crystals on its cheeks and its bar | complete from the start |
| shot techs: rough stone, dressed stone in gold bands, iron with aether in its seams, veilstone | - | on the arm | three in the cradles of its trail |
| plating techs: steel, with crystals, gilt with spikes | along both sides | the sides and the front | fenders over the wheels, a plate in front |
| one tech each | Iron-Shod Ram: an iron crown about a crystal for a head | Torsion Arms: toothed rings about the drums | Focusing Rings: a second, larger ring of runes |
| Siege Screens | two rods in front that throw the screen (§6.11) | - | - |

The three models with their two sheets each (`Paint`, and `Enamel` for what takes
the player's colour) are in the `Art/` folder of each engine. They are made by
`tools/blender/siege_engines/`; `Waning Border > Art > Units > Author Alanthor Siege
Engines` puts a new export into the prefabs, `Render Alanthor Siege Engine Icons`
draws their icons, `Check Alanthor Siege Engines` takes pictures of every level
(`Temp/siege/`). Movement and light: `SiegeYard/Units/AetherEngine.cs`, numbers on
`AetherEngine.asset`. The glass is `TWB/Units/Aether`, one material for all three.

### 6.11 Unit skills (2026-12-26)

Developer: *"every unit has a special attack/skill. Author them. [...] Main color is
Neon blue on all"*. What each skill DOES is in [Age_1_Alanthor.md](Age_1_Alanthor.md)
and on its SO; this is what is seen of it. (Asked for: those in *italics*. The rest
is ours.)

| Skill | Unit | What is seen |
|---|---|---|
| *Charge* | Spearman | a curved wall of hexagon tiles forms before each man, runs with him, and flies apart in the blow he lands |
| *Parry* | Swordsman | a half-transparent ball of hexagons closes round him while he is ready and somebody stands before him; the blow it catches shatters it from where it came |
| Shield Wall | Spearman | a tower shield of light stands before each man |
| Reckless Attack | Swordsman | a blade of light goes once round, as far as the blow reaches |
| *Double Shot* | Archer | both arrows shine and leave a trail |
| *Arrow Shower* | Archer | a circle with signs fills on the ground for the second of its warning; then arrows with trails pelt it, and stand in the ground for a while |
| *Charged Shot* | Crossbowman | light draws in to the crossbow while he aims; what leaves it is a lance, longer and brighter than any arrow, with a ring where it broke out |
| Pavise | Crossbowman | a pavise of light stands before him |
| *Choreographed Volleys* | Longbowman | a sign turns under every bowman, and every arrow he shoots shines and leaves a trail, while it lasts |
| Deploy Stakes | Longbowman | a circle of signs and a small wave where the stake goes in |
| Charge, Galloping, Full Gallop | riders | a bow wave of light about the horse |
| War Horn | riders | rings run out from the one who blew it |
| Iron-Shod Ram | Battering Ram | a bow wave of light before it while it rolls up |
| Incendiary Shot | Catapult | the ground burns where the stone burst, with ordinary fire |
| Ranging Shot | Catapult | a sight lies on the ground round what the next shot is aimed at; that shot is larger |
| *Shrapnel* | Cannon | a fan of light with splinters in it breaks out of the muzzle, as wide and as long as what it hits (2026-12-28) |
| *Rapid Fire* | Cannon | its light gathers and its runes turn faster for as long as the warning lasts; the balls that follow shine brighter than an ordinary one |
| Siege Screens | Battering Ram | a sail of hexagons bends over the engine |

A blow landed in a charge throws a burst of the same blue from its victim (before
2026-12-26 it was a fireball).

**Many at once** (developer, 2026-11-29: *"There will be multiple instances on
screen at once"*). Three rules keep an army readable:

1. A guard (Shield Wall, Pavise, Siege Screens) is seen when it comes up, and from
   then on only while there is fighting round its unit. A line that waits is no wall
   of light.
2. From a certain number on, the more of a kind there are, the fainter each is
   (`crowd`, `crowdStrength`).
3. What a hostile faction does is seen only on ground in your sight.

**It has to be seen on snow.** Light that only adds to what is behind it vanishes on
a white ground. So every shape also covers a part of it with a deep blue: over dark
ground it glows, over snow it is a blue glass with a bright edge.

Nothing here is an object, except the circles on the ground (a pool of projectors
with one material). The shapes are seventeen small meshes drawn instanced
(`SkillLight`), in as few draw calls as there are kinds in view. Sizes, times and
strengths are on `UnitSkillVfx.asset`; code in `Abilities/UnitSkills/UnitSkillVfx/`;
shaders in `Assets/Shaders/Skills/`; meshes, the arrow and the signs from
`tools/blender/unit_skills/`. After a new export: `Waning Border > Art > Units >
Author Skill Effects And Arrows`. The powers of heroes, sect units and Litharchs are
not unit skills and keep their own effects.

### 6.12 Cursed nodes (2026-12-27)

Developer: *"The nodes should be crystalized corrupted versions of the resource nodes
that originated them"*; of the drafts: *"cursed nodes are approved"*.

**A curse node is the resource node it grew on, taken.** It has that node's land, version,
place, turn and slope (§6.7), so one sees what the curse has got hold of. Its body is cut
again into flat facets of amethyst that keep a trace of the colour each spot had, and
crystal breaks out of it the way its kind breaks:

| Kind | What the curse has done to it |
|---|---|
| **Iron** | the rock is split: a few great straight spires stand in the cracks they opened |
| **Supplies** | what lived is run through by thorns that bend upward |
| **Veilstone** | it was crystal before: its own blades, their cyan light gone out, and smaller ones crowding round their feet |

**Over each hangs its heart**, held by claws that rise out of the middle. It is the only
thing on it that gives light, and the same on all 48: the heart says *curse node*, what
is under it says which.

**It takes the node, and gives it back.** When the curse raises one, crystal goes out over
the node from the middle and eats it away as it goes; the heart lights up last, after
about two seconds. Destroyed, it falls to pieces, and the resource node stands there as
it was.

**On bare ground** (a blight pocket, a scenario) there is no node to be: there it is a
taken veilstone of that land, smaller.

**It is the dark thing on a pale ground**, deep amethyst on the sage of the crystal shell
(§6.6), and stands out from it at the default zoom. The drafts were judged on a dark
ground and in another light. To look the same in a match it needed this, and without it
the look is lost again:

- The sky lends the crystal its strength and hardly any of its hue (`TWBCH_Sky`): the
  blue of the dusk made sapphire of amethyst.
- The colours are a little less rich than in the drafts (`_Rich`), because the grade adds
  to them, and the sun reaches round the facets (`_Through`), because here it stands
  beside the camera and not behind it.
- The heart is bright enough to bloom and no brighter (§3.4): any more, and claws and
  facets drown in it.
- The crystal layer lies low round it (`TallGrassMask`, the second channel of the cut
  mask; how low is `_Trodden` on the layer's material). The node stands in a dark hollow
  that sets it off from the pale ground, and one sees all of what was taken.

**What the player may know decides what is seen**
([Last_Seen_Buildings.md](Last_Seen_Buildings.md)). Where a curse node has not been seen
yet, the fog shows the resource node one remembers. One that has been seen stays, even
if it is destroyed out of sight, until the place is seen again.

**The beam over it** (`CurseBeaconVfx`) rises from the tip of the heart and leaves the
heart to be seen. It has no hard edge on any side, and is gone when the node breaks. Where
the fog hides the node, it stands on the ground.

How it is built (paths from `Assets/GameData/TechTree/Border/SmallNode/` where no other
is given):

| Part | Where |
|---|---|
| The view: finds the resource node's view, stands in its place, hides it while it is shown itself, grows, breaks. The two entities stand a cell apart, so outline, bar, click and beam ask the view where the node is seen | `CursedNodeVisual.cs`; times, sizes and sounds on `CursedNodeVisual.asset` |
| The taken nodes of a land, and the heart | `CursedNodeSet`, in `Resources/ResourceNodes/Cursed <Land>.asset`; a map loads only its own lands |
| The look | `TWBCurseHewn.hlsl` and `TWBCurseNode.shader` in `Assets/Shaders/Curse/`; the numbers on `Art/Materials/` |
| How the node is eaten away before it | `_Took` in `TWBResourceNode.shader` |
| Models | `Art/`, made by `tools/blender/curse/nodes.py`, brought in by `Waning Border > Art > Cursed Nodes: Import Art And Build Sets`, which checks each against `tools/blender/curse/cursed_nodes.csv` |
| Checks | the `Curse Look Probe`'s orders `take`, `break`, `pocket`, `pick`, `click`, `hover` and `cursed` |

**A new land or version of a resource node needs its taken one.** A land without a set is
drawn with the purple gem of before.

What it costs (Forgefall, in the Editor): about 13,000 triangles a node over all
passes, seven or eight draw calls; no difference in frame time that could be measured with
four in view.

### 6.13 The curse's creatures (2026-12-27)

After the developer's own concept sheet
(`tools/blender/curse/concept/creatures_2026-12-27.png`): *"Use this as the basis to
create the crystalling creatures. like all other assets: follow the DOTA 2 character design
guide"*; of the drafts: *"The looks - approved."* **Do not retune them, and do not make
them animals or people again**: earlier drafts of both kinds were turned down.

They are the will of the man inside the curse to get out
([Curse_And_Shardroot.md](Curse_And_Shardroot.md)), in what the curse is made of. Nothing
on them is flesh, and no part of them is a human one. They are painted as **labradorite**,
whose colours come and go as it turns. In a match the two small ones read as pale opal on
dark legs, the Godsplinter as a dark shell full of green and blue. They hold their own on
grass, on snow and on ash.

| Creature | How one tells it from above | What its light says |
|---|---|---|
| **Crystalling** | small and low, two scythes ahead of it, a cone behind | streaks where a scythe has just cut; threads to the ones it is linked to |
| **Veilstinger** | one long lance over thin legs | the tip gathers light, then the dart leaves; linked, a beam goes up to the point |
| **Godsplinter** | a great dome with a horn, five prisms and an open ball of light on its back | the ball grows before it is thrown; a prism flares before its dart; its horn draws light through the air when it rams; with its wings open, a lane on the ground shows where it will fly |

**The light always comes before the blow.** Each motion was made for the attack it belongs
to and is played by the simulation's clock, so what one sees gathering is really about to
come, and as soon as one sees it.

**They come out of the ground and end as splinters.** Crystals shoot up in a ring, and it
climbs out from between; at its end it breaks, and the pieces lie for a moment. A
Godsplinter that has flown into a building breaks there, and its shell goes far.

**The Godsplinter's body burns violet between its plates** while it gathers and while it
flies. That light has a ramp of its own in the shader: drawn like the rest it turned pink
in a match, because the game lays no film curve over the picture as the review page does.

How it is built (paths from `Assets/GameData/TechTree/Border/Units/`):

| Part | Where |
|---|---|
| What each is doing, by the clock of the system that fights for it, and the light about it | `CreatureLook/CurseCreatureView.cs`, `.Acts.cs` |
| The driver, what they throw, what links them | `CreatureLook/CurseCreatures.cs`, `.Shots.cs`, `.Links.cs`; every number on `CurseCreatures.asset` |
| Motions: thirty poses a second, mixed on the worker threads, written into one small picture the shader reads | `CurseCreatureMoves.cs`, `CurseCreaturePoses.cs` |
| Splinters, bursts of crystal, streaks, dust, glows, the lane | `CurseAir.cs`, `CurseLights.cs` |
| The looks | `TWBCurseCreature.shader`, `TWBCurseLight.shader` in `Assets/Shaders/Curse/`; numbers on the materials in each `Art/Materials/` |
| Models, paint, motions | each creature's `Art/`, from `tools/blender/curse/` ([CREATURES.md](../../tools/blender/curse/CREATURES.md)), brought in by `Waning Border > Art > Curse Creatures: Import Art`; portraits by `Render Icons` beside it |
| Looking at them without anyone at the keyboard | the `Curse Look Probe`: `CurseLookProbe.Fights.cs` (fights and proofs of the rules in numbers), `.Film.cs` (films with sound) |

- **A creature is one renderer and one mesh.** There are no bones and no Animator: a corner
  knows its part, and a table says where each part is. All of a kind share one material.
- **What flies and shines is no object.** Darts, balls, splinters and light are written down
  anew each frame and drawn instanced. Each dart is the projectile the simulation flies; it
  leaves the tip one sees.
- **What hangs over them asks them how high they are** (`CurseCreatureView.TryTop`): health
  bars and the numbers of a hit. One is as low as a dog, one as high as a house.
- **What one clicks on is their body**, not the box round the mesh, which holds limbs and
  folded wings (`click` on `CurseCreatures.asset`).
- In the fog a creature is not drawn, and neither is anything that links it to another.
- It is presentation: it reads the simulation and writes nothing.

What it costs (Forgefall, in the Editor, 2756 x 1329): a hundred Crystallings add 3.9 ms
to a frame, a hundred Swordsmen 4.4; twenty Godsplinters no more than the measurement
wavers. A horde of 190 of all three kinds adds 11 ms, of which the view's own work on the main
thread is under 3.

### 6.14 The riders, the Litharch and the Workers (2026-12-29)

Developer, about models he had made himself (the page "Model review"): *"Implement the units
from the artifact into the game (cavalry litharch and workers)"*. About the Worker among
them: *"I don't like the worker looking like a dwarf, he should look like the other units.
Also he should have a hammer and not a pickaxe"*, *"lose the cowel entirely, and recolor his
clothes. In the age 0 worker, the clothes are tattered and the hair is disheveled, while in
the Alanthor worker, he has a tailored look and a hat"*. About a first Worker, put together
from the Scouts' pieces: *"Use blender. These look like rubbish. I expect the same LOD as in
the ledger"*. About a second, modelled freehand: *"character looks cartoonish. and has swolen
cheeks/lips, strange ears"*, *"lookup a basic human shape, and model from there"*. About a
third, a man of true proportions on that basic shape, once he stood among the soldiers:
*"make it match the spearman"*.

| Unit | Known by | The player's colour |
|---|---|---|
| **Outrider** | a dun horse, an open helmet, a pennant on his lance | scarf, pennant, reins, the cloth on the horse's back |
| **Cataphract** | a horse of teal crystal under steel and gold, a great helmet with a crest of crystal, a kite shield | the horse's skirt, the reins, the shield |
| **Litharch** (Alanthor) | a tall white mitre, a crystal in a stone arch on his staff | cope and stole |
| **Worker** (Age 0) | a tattered, patched tunic with torn sleeves, a rope for a belt, torn breeches, wrapped feet, unkempt hair, a hammer of black iron | the tunic, faded and grimed |
| **Worker** (Alanthor) | a waistcoat with brass buttons over a linen shirt with rolled sleeves, a leather half apron, a peaked cap, tall boots, a steel hammer bound in brass | waistcoat and cap |

- **Both Workers are one man** with one hammer and the same movements. **No cowl, no beard, no
  pickaxe.** He builds and digs with the same blow.
- **He has the Spearman's build, on a real human figure.** The base is MakeHuman's base mesh
  (public domain, CC0), shaped by its own targets into a strong working man of about forty,
  held against `Spearman.fbx` part by part (`tools/blender/worker/measure_both.py`) and
  brought into the Worker's rest pose with real hands shut round the shaft: a head 1.22 times
  a real man's, a deep chest carried over his hips, thick arms, large hands and a hammer as
  heavy as they are, thighs, shins and boots as thick as the Spearman's, his height. His
  head, forearms and hands (and the Age 0 man's shins) are that mesh; everything he wears is
  modelled on that body, cut as the soldiers are: thick cloth, heavy edges, large buttons and
  buckles. **His face is the base mesh's own** (a broad jaw, a strong nose, a low brow): one
  drawn freehand read as a cartoon. A Worker of true proportions was built before this one;
  among the soldiers he looked thin and small-headed.
- **He is as heavy as the Ledger** (`LedgerHeroAuthor.cs`): two meshes under one `LODGroup`, the
  full one of about 16,400 triangles (Alanthor 16,521, Age 0 16,414) and a second of about
  6,830, changing at the Ledger's steps (0.7 and 0.005 of the screen's height). Two sheets,
  both with normal maps baked from the sculpture: what is painted once for all players
  (2048) and the player's cloth (1024; every player's dyed copy is 512).
- **Painted by the Dota 2 character art guide** the developer pointed to: darkest at his
  boots, lightest and strongest in colour high on him, the player's colour on his upper body,
  detail where it matters and quiet elsewhere. **And with the Spearman's hand** (measured on
  `Spearman_L1_Albedo.png`): broad strokes in place of fine thread, a light from above and
  ahead painted into every surface, deep shade where one piece lies on another, edges rubbed
  pale; weathered skin, mid-brown leather, steel that leans to blue.
- **A rider and his horse are one model**, one skeleton with one Animator. Only King Lexor still
  is two (`MountedRider`); he and the Litharch of Age 0 are the last ones mixed from the kits.
- **Their looks follow the faction** (`UnitAgeKit`):

| Step | Outrider | Cataphract |
|---|---|---|
| Royal Stable level 2 and 3 | a steel cuirass; gilt shoulders, thigh plates and a crest in the player's colour | one look |
| lance techs: wood, then stone, steel, crystal | the head of his lance | the head of his lance |
| barding techs | plates on head and breast; mail on the neck; plates on neck and croup | more plates on the flanks; mail on the neck; plates and crystals on the croup |

- **The lance comes down in a charge.** `UnitAnimationSync` tells an Animator that knows the word
  `IsCharging` when its rider sprints (Full Gallop), when his charge goes in and when he has come
  up to a gallop. The Cataphract has a clip for it.
- **They die as the soldiers do**, forward onto the ground, and what they held lies beside them. A
  rider goes down with his horse.

The models and their sheets are in the `Art/` folder of each unit, what both riders gain on one
sheet in `RoyalStable/Units/Art/`. Riders and Litharch are made by
`tools/blender/riders_and_workers/`, the Workers by `tools/blender/worker/` (on the bones and
clips the riders' tool keeps for them);
`Waning Border > Art > Units > Author Riders, Litharch and Workers` puts a new export into the
prefabs, `Render Rider, Litharch and Worker Icons` draws their icons, `Check Riders, Litharch and
Workers` takes pictures of every look and movement (`Temp/riders/`). The Worker of Age 0 has a
controller of his own (`WorkerRagged.controller`): `Worker.controller` beside it still drives the
Slave and the Tinker.

### 6.15 The Runai's Worker and the scouting balloon (2026-12-29)

Developer, about the Runai's Fortress: *"Worker (same as alanthor, different skin)"*, *"Same as
Alanthor, can send a baloon in one direction to scout"*, *"the scout leaces a baloon behind"*.

| | Known by | The player's colour |
|---|---|---|
| **Worker** (Runai) | a cloth wound round his head in the place of the cap, a sash, wide trousers gathered at the calf, the tails of a coat, soft shoes | head cloth, waistcoat, tails |
| **Scouting balloon** | a tall pointed drop of silk with a scalloped hem and a silver crown, a wicker basket under it with a spyglass and a carpet over its rim | all of the silk |

- **He is the Alanthor's man (§ 6.14), dressed again**: the same face, hands, hammer, movements and
  weight. What the Runai buildings wear, he wears: the player's cloth with cream piping, teal, a
  little silver. After Desert Trials he slings a stone with his free left hand; the sling is only
  seen while he does.
- **The Scout is the Alanthor's Scout**, in every colour and movement.
- **The balloon is pointed like the domes of the Runai and never a ball**, so that it is not taken
  for a Sky Barge. What lifts it is a **sun-stone**, a warm light and no fire. A small light, never
  neon blue: that means a unit's skill (§ 6.11).
- **One that hangs is tied to the ground by a rope; one that is on its way has none** and leans
  into its flight. Shot down, the silk falls together over the basket and it comes down; one
  whose time is over drifts off upwards. It throws a shadow, by which its place on the ground is read.

Both are made by `tools/blender/runai_units/` (README there), put into the game by `Waning Border >
Art > Units > Author Runai Worker` and `Author Scouting Balloon`. The balloon has no bones:
`ScoutBalloonView` moves its three parts by the numbers on `ScoutBalloonView.asset`.

### 6.16 The Guildmaster (2026-12-30)

Developer: *"The Guildmaster is able to turn any battlefield into profit and he can make sure
that soldiers are equipped to their best"*, *"Alanthor is a medieval/japanese/roman
artherpunk society. take this into account"*, *"The key as a weapon belongs to kingdom hearts.
His weapon must be a sword or a walking staff"*. He chose the man with the strongroom on his
back, and the cyan of the Ledger's holograms for its light.

| | Known by | The player's colour |
|---|---|---|
| **Guildmaster** | his Treasury on his back, taller than he is, and on it a heap of golden cubes; a walking staff; a case of arms at his side | cloak, lid and round door of the vault |

- **At first sight a man who does business here**, no soldier, no wizard, no king: a merchant of
  about forty, laurel on his head, fur and a chain of office, a Roman skirt under a robe that
  closes the Japanese way, greaves, coins with a square hole on strings at his belt. His clothes
  are brown and almost black, so that three things stand out: the player's colour, gold, and a
  thin line of cyan (`#33c6d9`) that frames the gold. **Never a key anywhere on him.**
- **The gold tells his hero level.** One cube at level 1, more grow out of it, nine at level 10:
  2.67 m to 3.24 m over the ground. When he falls it breaks off and rolls away.
- **A real man of a soldier's height** (§ 14), drawn larger as every hero is. As heavy as the Ledger:
  16,496 triangles and 6,992, one sheet of 2048, `LedgerBody.shader`. A corpse in that shader dissolves in
  its own colours.
- **He shows what he does.** A skill below level 10 needs his left arm only, for it comes in the middle
  of a run or a fight; standing, all of him makes it. He throws with an open hand; the staff strikes the
  ground, and drawers and blades come out of the vault; its round door opens on the gold.
- **Whatever is gold in the air is his trade and no magic:**

| What one sees | What it means |
|---|---|
| a handful of coins on its way, then on the ground, and a golden ring that runs out from it | **Largesse**: how far the coins draw enemies |
| a coin that turns over a soldier's head | he is after the coins: he neither fights nor obeys. After **Seize**: he has just been bought |
| small cubes that spring from a dead soldier into the gold on the vault | **Bounty**: this death has paid |
| a cyan ring from his staff, and a cube to every soldier round him | **Restock**: who has got something |
| a wide golden ring, and cubes out of the open vault | **Seize**: who changes sides |

The model, its paint and its movements are made by `tools/blender/heroes/guildmaster/` (every step with
its pictures: `docs/Art/Heroes/Guildmaster/`) and put into the game by `Waning Border > Art > Units >
Author Guildmaster`. `GuildmasterHero` moves him, `GuildmasterGold` draws what flies; how large, how
many and how bright is on `GuildmasterGold.asset`.

## 7. Fog of war & the void

### 7.1 Fog of war

`FogOfWarShader.shader` keeps its two-channel visible/revealed model. The
look changes are parameters plus one extra sample:

- `_Tint` black → **`#0B0E1C`** navy-purple.
- `_HiddenA` **stays 1.0.** Unexplored ground is fully opaque by design (the
  shape of the map must not be readable before scouting). The void colour
  is what makes it read as mist instead of a hole.
- `_Softness` 1 → **2**, `_ExploredA` 0.65 → **0.55**.
- **Drifting noise**: multiply the alpha by a scrolling low-frequency
  cloud texture (0.7–1.0 range) so the boundary breathes. One extra
  texture sample; the projector cloud texture `DayNightCycle` already
  generates at runtime is the obvious source.

### 7.2 The void beyond the map

> **Superseded 2026-12-28:** past its edge the land breaks off into a sea of mist that reaches to a
> sky with clouds, sun, moon and stars ([Sky_And_Weather.md § 2](Sky_And_Weather.md)). It is seen
> where the player has explored the edge.

~~Camera clear colour `#05060C`; no skybox. Each map's terrain falls off at
its edge into CliffRock at slope, then to the clear colour — authored per
map, not a system. Fog (§3.2) does the rest.~~

## 8. Territory borders

### 8.1 Owned / unclaimed lines

`TerritoryBorderCurves` stays the renderer (vector curve → AA outline
texture → `GroundDecals` projector). Changes: the owned tint becomes the
owner's **glow colour × 4 (HDR)** so the line blooms; a scrolling crackle
texture (thin bright filaments along the curve, 0.5 m period) is
multiplied in for owned lines only. Unclaimed lines stay the thin dark
grey, non-emissive.

**A line lies on ground, not on walls of rock** (2026-12-29): it fades out where
the ground is as steep as a cliff and goes on behind it. Drawn down a cliff's
face it was a slab of the owner's colour as tall as the cliff.

### 8.2 The curse hold ring

While a verb (destroy / pacify / purify) runs on a well, its hold radius
draws a `#FF3AD6` × 5 ring with the same crackle, plus sparks
(`ProceduralBorderParticleGenerator` already owns curse particles). It is
the brightest line on the map because it is the clock the whole match
runs on. Removed when the hold ends; the territory line takes over.

## 9. Density & props

Follows the author-once substitution model in
[Territory_And_Nature.md](Territory_And_Nature.md) §8: the map is built
mint (Wild) and each nature region's owner swaps prototypes.

- **Wild:** dark, sparse temperate trees; a few `#7FCB3A`-glowing fungi
  (× 1.5, faint) at the floor.
- **Blighted:** dead twisted trunks, crystal buds at the roots, bone piles.
- **Cultivated / Stilled / Ashen:** per that document; art gated on the
  culture passes.

Rocks, stumps and fallen logs are Synty FK. **Dead trees are the one asset
gap** — FK has none (§12 Q3).

**No sign of a real faith on anything** (developer, 2026-12-26; the rule for
the interface is in [UI_Skins.md](UI_Skins.md) § 2): no cross, no star of
David, no crescent with a star, no shrine gate, on a building, a unit or a
prop. The bought packs are full of them. In Synty's Fantasy Kingdom
`Prop_Cross_01`, `Gravestone_02` and `Gravestone_03` are crosses
(`Gravestone_01`, `_04` and `_05` are plain), and every `Torii_Gate` of
Samurai Empire is a shrine gate. A gate is two posts with a lantern on each
(`GatePosts` in `AlanthorKitAuthor.cs`).

## 10. Performance guardrails

- Bloom, vignette and the extra fog sample are full-screen; the 2026-08-31
  GPU pass is the baseline to measure against (vignette and grain were
  turned off there for cost, and grain stays off).
- Point lights: Forward+, shadows off, large buildings only (§4.4).
- No new terrain layers beyond the five; the overlays are shader channels
  on masks already sampled.
- Emissive crystals are static meshes with an HDR material — no per-frame
  material writes. Flicker (embers) is a shader time term, not a script.

## Stylised look (2026-09-21) — the post pass

> **This supersedes the grade numbers earlier in this document**, and moves
> the target from filmic dusk toward the readable, saturated look of DOTA 2
> and League of Legends. The PALETTE is unchanged — purple is still curse,
> cyan still veilstone, the sky is still dusk. What changed is how it is lit
> and graded: high-key instead of moody, colour-true instead of filmic.

**Post-processing is about a fifth of this look, and it is worth saying so.**
DOTA 2's is a character shader — a diffuse warp ramp, a Fresnel rim, specular
exponent masks. League paints its lighting into the albedo. Neither uses
outline post-effects. The grade below gets the frame out of the way; the rest
is shading and texture authoring (§ What the grade cannot do).

### What changed

| | Was | Now | Why |
|---|---|---|---|
| Tonemapping | ACES, hard-coded | **Neutral**, from `DayNightCycle.asset` | ACES is a filmic curve for photographic realism and desaturates bright colour toward white. Saturation pushed below it was being eaten in the highlights |
| Colour LUT | none | `TWB_Stylised.png` at 0.85 | one bake carries the shadow lift, the hue shifts and the saturation; swapping the texture A/Bs a whole look |
| Shadow strength | 0.80 | **0.55** | a cartoon look keeps shadows light and coloured, never holes |
| Ambient sky / equator / ground | 0.29/0.37/0.53, 0.20/0.32/0.38, 0.10/0.11/0.17 | 0.42/0.50/0.63, 0.34/0.42/0.46, **0.24/0.25/0.29** | the ground bounce was near black. High ambient is what stops unlit faces going dead |
| Fog | navy 0.078/0.102/0.18 @ 0.0015 | lighter 0.16/0.20/0.30 @ **0.0006** | the playfield reads clear; the mist survives as depth, not as a veil |
| Bloom | threshold 0.80, scatter 0.70 | **0.55 / 0.82** | catches mid-bright emissives and spreads soft, the way stylised VFX glow |
| Saturation / contrast | +8 / +12 | **+22 / +8** | saturation can go further once ACES is not eating it; contrast comes down because the LUT supplies the S-curve |
| MSAA (PC) | off | **4x** | flat high-contrast shading shows crawling edges badly, and crawl is deeply anti-cartoon |
| Material reflectance | uncapped | **smoothness <= 0.30, metallic <= 0.30** | specular and metal response are what the eye reads as photographic |

Unchanged and deliberately so: SSAO stays on (contact shadows ground units in
a top-down view), film grain stays at 0, depth of field and motion blur stay
off. Grain and defocus are realism cues.

### The LUT

`Assets/GameData/Art/LUTs/TWB_Stylised.png` — a 1024 x 32 unrolled strip, 32
slices of 32 x 32. It lifts black to a cool ~0.06, tints shadows cool and
highlights warm, and raises saturation most in the mid-tones where readable
colour lives, easing off at both ends so brights do not clip to neon.

`TWB_Neutral.png` sits beside it: the identity strip, to be opened in an image
editor, graded with adjustment layers and saved as a new look. That is the
intended way to iterate — not by editing the generator.

A lookup texture is DATA: **no mipmaps, no compression, clamp wrap, bilinear**.
Mips average unrelated colour slices together and compression becomes banding.
The import settings are in its `.meta` and must not be "fixed".

### Material reflectance

The ceiling is enforced in two places, both of which are the single place for
their half:

- `ProceduralMaterialHelper.MaxSmoothness` / `MaxMetallic` clamp every
  procedural visual, so the ~200 call sites keep saying what they mean
  ("iron is shinier than timber") and simply top out lower.
- Authored `.mat` assets under `GameData/`, `GameSystems/`, `Shaders/` and
  `Resources/` were clamped in place — 51 of 96.

**Water is exempt.** It is a specular plane rather than a painted surface, and
flattening it makes a river read as poured concrete. Third-party packs
(Synty, Tools, MISC) are untouched.

### What the grade cannot do

The remaining four fifths, in order of impact:

1. **Rim / Fresnel light on units.** The single biggest "DOTA feel" change and
   the one that matters most at RTS zoom, where silhouette separation is
   readability. Needs a shader, not a volume.
2. **A diffuse ramp** — lighting quantised through an artist-painted gradient
   instead of smooth PBR falloff. Also a shader.
3. **Albedo authoring.** Mid-value, saturated, low-frequency, with lighting
   hinted into the texture and hue-shifted shadows. Noise and grain read as
   realism; big painted value shapes read as stylised.
4. **Palette discipline** — strong hue separation between terrain, factions
   and VFX, so nothing has to rely on brightness alone to read.

### Experiment: pencil ink outlines (2026-09-25) — ON by default again since 2026-10-27

**2026-10-27: the developer re-enabled the pass by default** ("reenable the
cartoon tracing filter"): `PencilOutline.asset` `enabled` is 1 again, so
every player who has not chosen in Settings > Visuals sees the ink. The A/B
below is still open — the DOTA paragraph above has not been rewritten — so
treat this as the current default, not a final adoption.

A Borderlands-style ink pass is being **prototyped for an A/B**, against the
statement above that the DOTA / League target uses no outline post-effect.
Until this section says otherwise the DOTA direction stands: the asset is
checked in with the pass ON so it can be looked at, and it must be switched
**off** before any release build unless it has been adopted.

- **What it is:** one full-screen pass after opaques and before transparents.
  It finds edges in the depth + normals buffers and draws them as dark
  pencil strokes: widths wobble and pressure breaks up, the lines "boil" at a
  low frame rate, and they thin and fade with camera distance so the RTS zoom
  does not turn to scribble. Grass (no depth-normals pass), water, VFX and fog
  of war (Overlay queue, drawn over the lines) are left un-inked by
  construction. **Neither is what stands in the sea of mist past a map's edge
  (2026-12-29):** the cliff turns into the mist on its way down, and the ink
  goes with it, or its foot draws a line through the mist. A building mid level-up is inked like any other (2026-10-30):
  `BuildingLitDissolve.shader` carries its own DepthNormals / DepthOnly /
  ShadowCaster passes, each clipped at the wave — URP never takes them from
  a Fallback, and without them both halves of a dissolving building dropped
  out of the ink, the shadows and the SSAO for the two seconds of the swap.
  (The progressive damage shader, which had the same passes, was removed
  from the game on 2026-10-30: it turned buildings white. Damage shows
  through the collapse alone - except on the painted buildings, which break
  down and burn on the way there since 2026-12-25, §6.8.)
- **Cost:** requesting normals makes URP run a depth-normals prepass that the
  PC renderer does not run today (SSAO is off on it). Measure before adopting.
- **Where:** `Assets/GameSystems/Rendering/PencilOutline/`. Every value is in
  `PencilOutline.asset`, and `enabled` there is the A/B switch; it can be
  edited live in Play mode.
- **Player setting (2026-09-27):** Settings > Visuals > **Ink Outlines**
  turns the pass on or off, saved in settings.json. Until a player chooses,
  the asset's `enabled` decides, so the A/B switch is still the default.
- **To adopt:** capture Hollow Table at default and max zoom (§3.5) with the
  pass on and off, then either rewrite the opening paragraph of this
  "Stylised look" section and delete this subsection, or delete the folder.

## 11. Implementation plan

Each pass ends with the §3.5 screenshots taken on Hollow Table at default
and max zoom and attached to its task.

### Pass 1 — atmosphere, buildings, fog (code + data; one 2D task)

| # | Task | Files | Done when |
|---|---|---|---|
| 1 | **DONE 2026-09-18.** `DayNightCycle` values → `DayNightCycleConfig` + `DayNightCycle.asset` beside the class (the `CameraController` pattern); no field initialisers; retuned to §3.2; header rewritten; catalog row added (run `Waning Border > Component Config > Rebuild Catalog` once to confirm the naming check passes) | `Assets/GameSystems/World/DayNightCycle.cs`, `DayNightCycleConfig.cs`, `DayNightCycle.asset` | grade matches §3.2; guardrails 1, 2, 4 pass **(not yet checked on screen)** |
| 2 | **DONE 2026-09-18 — a STOPGAP until Pass 2 task 8.** Hollow Table's five Substance layers keep their textures but get a per-channel `m_DiffuseRemapMax` (the terrain shader honours it) derived from each texture's measured mean so it lands on the §3.3 albedo: Grass → `#557850`, Meadow → `#446446`, Dirt → `#6E5C4A`, Rock / NoWalk → `#606670`. Photoreal frequency stays; the colour lands | `Assets/GameData/Scenes/Maps/Hollow Table/*.terrainlayer` | open moss reads ≥ 0.22 luminance after grade **(not yet checked on screen)** |
| 3 | `FactionColors.GetGlow` (§4.2) | `Assets/GameSystems/Core/Settings/FactionColors.cs` | 12 swatches → 12 distinct glow colours |
| 4 | Roof rule. **Interim half DONE 2026-09-18:** rule 1 → slate (`RoofSlate`), and the atlas swap darkens every pixel it recolours (`InterimSwapValue` 0.65, saturation kept — a 0.6 saturation cut made Blue's trim read as brown). **Finding from the capture:** the Hall's roof BODY is already authored dark-neutral in the atlas; only the trim/rim is marker-blue. So the atlas repaint (task 5) is smaller than planned — lanterns/cloth into the band and the emission mask, no roof work. **Still to do:** extend rule 3 to `_EmissionMap` + `_EmissionColor` × ladder, then delete the interim knobs | `Assets/GameSystems/Rendering/Buildings/BuildingFactionColorMarker.cs` | no saturated roof slab on any building; upgrade / damage / variant paths re-apply correctly (they all funnel through `Apply`) |
| 5 | Atlas repaint + emission mask (the one 2D task): roof → slate, lanterns / cloth → marker blue, `Texture_01_Emission.png`; assign on the atlas material(s) Age 0 samples | `Assets/GameData/Art/Atlases/` | windows warm, lanterns faction glow, roofs slate; interim multiplier removed |
| 6 | **DONE 2026-09-18.** Warm point light on large buildings (§4.4) — attached at spawn on both visual paths rather than authored per prefab, so every current and future large building gets one from a single rule | `Assets/GameSystems/Rendering/Buildings/BuildingLanternLight.cs` + `Config.cs` + `.asset`; `PresentationSpawnSystem.cs` (two `Attach` calls) | pool visible on the Hall's front wall and steps in the capture; no shadow cost |
| 7 | Fog of war tint / softness / drift (§7.1); camera clear colour (§7.2) | `Assets/GameSystems/World/FogOfWar/FogOfWarShader.shader`, `FogOfWarManager.cs`, `CameraController.cs` | no hard black circle; unexplored still opaque |

### Pass 2 — ground

| # | Task | Files |
|---|---|---|
| 8 | Five hand-painted terrain layers for Hollow Table; repaint splats (paths, paving) | `Assets/GameData/Scenes/Maps/Hollow Table/*.terrainlayer`, terrain data |
| 9 | Curse crust: `_CurseAlbedo` / `_CurseNormal` textures, new `_CurseEmission`, pool ring from the green pole | `Assets/Shaders/Terrain/TWBTerrainOverlays.hlsl`, `Assets/GameSystems/Influence/InfluenceMaskTexture.cs` (property binding) |
| 10 | Veil seams channel (`_TWB_BloodMask.B`), baked once at load from wells + outcroppings | same shader; bake beside the region-boundary bake in `RegionMap` / `InfluenceMaskTexture` |
| 11 | Alanthor overlay tint to limestone | shader material values |

### Pass 3 — density

| # | Task | Files |
|---|---|---|
| 12 | Well and pocket visuals per §6.2 (crystal clusters, green pool decal, mist). **Colour half DONE 2026-09-18:** both are the cyan gem prefab hue-shifted a quarter turn to purple with the Curse rung of `EmissiveLadder` (they were cyan — a §6.1 violation). Shapes, pool and mist still to do | `Assets/GameData/TechTree/Border/LargeNode/PresentationSpawnSystem.LargeNode.cs`, `Border/SmallNode/`, `Assets/GameSystems/Rendering/Border/` |
| 13 | **DONE 2026-09-18.** Veilstone outcropping HDR cyan (`EmissiveLadder.Veilstone`) | `Assets/GameData/TechTree/ResourceNodes/VeilstoneOutcropping/` |
| 14 | Wild / Blighted prototype sets + fungi + bones via nature regions | `Assets/GameSystems/World/MapMarkers/NatureRegion*.cs`, map scenes |

### Pass 4 — lines and edges

| # | Task | Files |
|---|---|---|
| 15 | HDR owned border line + crackle scroll | `Assets/GameSystems/Rendering/Border/TerritoryBorderCurves.cs`, `Vfx/GroundDecals.cs` |
| 16 | Curse hold ring (§8.2) | `Rendering/Border/`, `TechTree/Border/LargeNode/` verb systems for the hold state |
| 17 | Map-edge falloff on every shipped map | map scenes; `MapSceneSync` ship gate unchanged |

## 13. One SO, one FBX, one .blend per building level (2026-10-20)

Developer: "For every building and building level there must be a distinct SO,
FBX, .BLEND. eg: Hut_Age_0, alanthor_House_lv1, alanthor_House_lv2,
alanthor_House_lv3, with separate SO, FBX and .blend files for each." —
"presentation layer should ONLY accept the prefabs through the SO, no
exception. if something breaks, author a new SO, FBX and .blend."

> **Painted buildings (2026-12-25, §6.8).** The Fortress in all its forms, the
> Age 0 House, Barracks, Watch Tower, Temple of Ridan and Vault of Almiérra,
> and the palisade are painted now. For them "one FBX, one .blend" below reads
> "one `.twbbuilding` file", written by `tools/blender/painted_buildings/`. All
> else of the rule holds: the SO names the prefab (`<name>_Painted.prefab`, next
> to the one of before), and the game takes it from nowhere else. What this
> section says about how those buildings LOOK is history.

**The rule.**

- Every building's **base form** (its BuildingDefSO — the Age 0 form of an
  Age 0 building, the construction form of a building that only exists after
  age-up) and **every level** of it (its BuildingLevelDefSO, per culture) has
  its own model: one FBX exported from one .blend, referenced by that SO's
  `prefab` field and by nothing else. Wall pieces (hub, curtain, gate, tower,
  mount), emplacements, sect buildings and the Raise Anew structures follow
  the same rule — no procedural geometry is left.
- **The presentation layer takes a building's visual ONLY from its SO**: the
  base SO's prefab while it stands at level 0 (an Age 0 building, or a site
  of a faction with no culture yet), its level SO's prefab at level N. **A
  cultured faction's construction SITE rises as the finished look too**
  (2026-10-30, developer: "both the preview and the building animation must
  show the current research level prefab" — it used to rise as the base form
  and swap on completion), so the ghost, the plan, the rising site and the
  finished building are one model — all four read the faction-wide level
  of the type (`FactionBuildingLevels`), never a building's own level stamp,
  which the sim writes a tick after construction ends: a Barracks finished
  after the type reached L2 is L2 from its first frame, with no swap. No multi-variant prefab branches, no
  procedural builders, no Resources ladder, no shared prefab between levels.
  A missing prefab is a loud error (logged once per SO at spawn, and listed
  by the binder's audit), never a fallback — if something breaks, a new SO,
  FBX and .blend are authored.
- **Names**: `<BuildingId>_Age_0` for the base form, `<culture>_<CulturedName>_lv<N>`
  for a level (`Hut_Age_0`, `alanthor_House_lv1`). The FBX and .blend carry
  the name; both live in the building's own `Art/` folder beside its SO.
  (The Garrison's levels are the hand-authored `Garrison_1..3.prefab` beside
  their level SOs since 2026-10-30; the kit author no longer rebuilds it.)
- **One scale for the whole ladder (2026-10-30).** Developer: "the parts
  that are common to all phases don't get resized on level up — the last
  level prefab dictates footprint and scale." The footprint fit — the
  uniform scale that fits a model inside its `BuildingSize` — is measured on
  the ladder's TOP level and shared by every level, the ghost, the plan and
  the site (`PresentationSpawnSystem.ComputeBuildingViewScale`,
  FootprintFit.cs), so a piece the levels share never resizes on a level-up;
  a level wider than the top one overhangs rather than shrinks. The pivot
  offset that centres the model on its cell and stands it on the ground is
  the top level's too, so a piece at the same local coordinates in every
  level stays PUT through every level-up. That requires the levels to be
  authored in ONE frame: a corner piece at the origin, the rest in 0.25 m
  steps from it (the Garrison: x in [-15, 0], floor at y = 0, z in
  [0, 18]; two of its three prefabs had drifted by a constant offset and
  were re-based on 2026-10-30). A building with no ladder is fitted on its
  own model. The construction rise orders pieces by the `N_` group they sit
  under — a LEADING number only; a Synty piece's trailing catalogue number
  is not a step — or bottom-to-top when a prefab has no groups.
- **Style**: the Alanthor House's hand-painted kit (House_1/House_2 meshes and
  textures), kitbashed by slice-and-repeat so tiles and bricks repeat instead
  of stretching (`tools/blender/alanthor/`, the Garrison is the worked
  example). **Age 0 forms carry no culture look** (Regions.md): the same
  plaster, stone and timber, but plank roofs instead of the teal tiles — the
  tiles arrive with the culture at age-up.
- **Tracked in Git LFS**: the per-level FBX, .blend and the House textures
  (`.gitattributes`); the vendor packs stay untracked.
- **Order**: edition A (Age 0 + Alanthor) first, then Feraldis, then Runai;
  the SO-only switch turns on per culture as its art lands.
- **Former exception — the Hut kept its prefab** (developer, 2026-10-20:
  "Huts should keep the prefab they had before"): the Age 0 Hut's base SO
  stayed on `HutAge0.prefab` until 2026-10-27, when the developer applied the
  Synty-built `Hut_Age_0.fbx` (bullet above). No building keeps a prefab now;
  the Shelter (next bullet) is the last.
- **Age 0, Alanthor, the sect buildings and both wall sets are EDITABLE
  PREFABS of Synty pieces, Synty-only (2026-10-27).** Developer: "I need to
  have the houses as prefabs in a way that I can tweak the positions of the
  components", "it must be build 100% from Synty assets meshes and textures",
  then "Delete all buildings (including placement previews). Create all
  buildings again, following the themes" — scoped to Age 0 + Alanthor (+ the
  sect buildings and the palisade / stone wall); Feraldis and Runai keep
  their kit prefabs. So, for that set, the one-FBX-per-level rule above is
  replaced: every base form (`<Id>_Age_0.prefab`), level
  (`alanthor_<Name>_lv<N>.prefab`), culture look
  (`alanthor_TempleOfRidan_lv1.prefab`) and wall part
  (`Palisade_<Part>_L0.prefab`, `alanthor_StoneWall_<Part>_L<n>.prefab`,
  each beside its `WallPieceArtSO`) is a prefab of NESTED Synty Fantasy
  Kingdom piece instances under numbered rise groups (`1_Ground`,
  `2_Walls`, `3_Cap` / `3_Thatch`, `4_Loft`, `5_LoftCap`, `6_Props`), every
  wall, column, lamp and bush a child to move in the Editor; no FBX or
  .blend remains for them (the Blender House-kit scripts for these are
  retired; `tools/blender/alanthor/` keeps only what Feraldis / Runai may
  still reuse). The placement ghost draws the same finished prefab
  (`ResolveFinishedVisual`), so there is no separate preview art.
  Authors: **Waning Border > Art > Author House Line** (`HouseKitAuthor.cs`,
  the Hut and the House — the two idioms' reference pieces) and **Waning
  Border > Art > Author Age 0 + Alanthor Art (Synty)**
  (`AlanthorKitAuthor.cs`, everything else; both are partials of the
  Feraldis kit author), which wire the SOs, delete retired FBX / .blend,
  run the binder and render `Temp/house-kit-previews/` and
  `Temp/alanthor-kit-previews/` (level comparisons at the in-game camera,
  wall assembly). Re-running an author REBUILDS its prefabs, so hand tweaks
  are folded back into the author or kept out of its way.
  **The themes.** Age 0 (dark ages, no culture look): mud yards, plank
  hoarding walls on beam posts, thatch gables, post-and-rail fences with a
  gate, a player-colour pennant — materials `Syn_Atlas`, `Age0_Mud`,
  `Age0_DarkStone`, `Age0_Slate`. Alanthor: white stucco castle walls with
  arched doors and windows, red Roman columns at every corner, teal tile
  pyramids and gables, stone platforms inside a low stone wall with a stair,
  two red lantern posts at the stair, red masts with player-colour flags
  — materials `Al_Stucco`, `Al_Stone`, `Al_Tile`, `Al_Red`, `Al_Gold`,
  `Al_PlayerColor_Cloth`. A level grows tiers, wings, towers and props
  INSIDE the same plot, never the plot: every model fills its footprint edge
  to edge (fit 1.0) and pieces are placed by their MEASURED bounds. The
  stone wall: stucco modules with battlements (L1), teal hoods on red posts
  (L2), lanterns (L3); stucco gatehouse towers under teal caps; the palisade
  is plank hoarding on a dark core with stakes and torches. Rules the pieces
  obey: the roof tile is `Roof_Tile_04` (teal) because the faction-colour
  pass hue-swaps atlas pixels in the 190-260 band; no node is named "roof"
  because the same pass paints such nodes slate; no blue cloth prop
  (awnings, stalls) because it reads as the Blue player. **Waning Border >
  Art > Build House Lineup Scene** (`HouseLineupScene.cs`) still lays the
  four houses side by side in `Scenes/Debug/HouseLineup.unity`.
- **Former exception — the Hut kept its prefab** (developer, 2026-10-20:
  "Huts should keep the prefab they had before"): the Age 0 Hut's base SO
  stayed on `HutAge0.prefab` until 2026-10-27, when the developer applied the
  Synty-built `Hut_Age_0.fbx` (bullet above). No building keeps a prefab now;
  the Shelter (next bullet) is the last.
- **The Hut line is EDITABLE PREFABS of Synty pieces, Synty-only (2026-10-27).**
  Developer: "I need to have the houses as prefabs in a way that I can tweak
  the positions of the components" and "it must be build 100% from Synty
  assets meshes and textures". So, for this line, the one-FBX-per-level rule
  above is replaced: `Hut_Age_0.prefab` and `alanthor_House_lv1..3.prefab`
  (in each building's `Art/`) are prefabs of NESTED Synty Fantasy Kingdom
  piece instances under numbered rise groups (`1_Ground`, `2_Walls`,
  `3_Cap`/`3_Thatch`, `4_Loft`, `5_LoftCap`, `6_Props`), every wall, post,
  lamp and bush a child to move in the Editor; no FBX or .blend exists for
  them. They are authored by **Waning Border > Art > Author House Line (Hut +
  Alanthor House)** (`HouseKitAuthor.cs`, a partial of the Feraldis kit
  author, which also wires the SOs and renders `Temp/house-kit-previews/`);
  re-running it REBUILDS the prefabs, so hand tweaks are either kept out of
  its way or folded back into the author. Six materials, each BuildingLit over
  one Synty texture: `Syn_Atlas`, `Age0_Mud` under the Hut; `Al_Stucco`,
  `Al_Stone`, `Al_Tile`, `Al_Red` under the House. The Hut is a 2 x 2-cell
  building (Build_Grid.md): every level fills exactly 4 m x 4 m including
  eaves (footprint fit 1.0) and every spare metre is fenced. The four read as
  a progression: the Hut is plank hoarding walls on beam posts under a thatch
  gable, on a mud yard behind a post-and-rail fence (dark-ages timber, no
  culture look; thatch supersedes the plank-roof rule above for the Hut
  alone); L1 is white stucco castle walls with an arched door and windows,
  red Roman columns at the corners and a teal tile pyramid, on a stone
  platform inside a low stone wall; L2 adds a roofed loft tier, lamps both
  sides of the door and street lamps at the gate; L3 a pagoda top tier and a
  pair of red lantern posts at the stair. Two rules the pieces obey:
  the roof tile is `Roof_Tile_04` (teal) because the faction-colour pass
  hue-swaps atlas pixels in the 190-260 band, and no node is named "roof"
  because the same pass paints such nodes slate. **Waning Border > Art >
  Build House Lineup Scene** (`HouseLineupScene.cs`) puts the four side by
  side on a 2 m grid in `Scenes/Debug/HouseLineup.unity` and captures each
  from four sides and above into `Temp/house-lineup/`.
- **Former exception — the Hut kept its prefab** (developer, 2026-10-20:
  "Huts should keep the prefab they had before"): the Age 0 Hut's base SO
  stayed on `HutAge0.prefab` until 2026-10-27, when the developer applied the
  Synty-built `Hut_Age_0.fbx` (bullet above). No building keeps a prefab now;
  the Shelter (next bullet) is the last.
- **The Hut line fills its plot and is Synty-only (2026-10-27).** The Hut is a
  2 x 2-cell building (Build_Grid.md), so `Hut_Age_0` and
  `alanthor_House_lv1..3` (`tools/blender/alanthor/build_house_family.py`
  over `syntykit.py`) are authored at exactly 4 m x 4 m including the roof
  eaves — the footprint fit is 1.0 and nothing is scaled at spawn — and every
  piece of ground the building itself does not stand on is at least fenced.
  **No House-kit mesh or texture is used**: every piece is a Synty POLYGON
  Fantasy Kingdom mesh and every texture a Synty atlas or castle texture,
  six named materials bound by name (`Syn_Atlas`, `Age0_Mud` under the Hut;
  `Al_Stucco`, `Al_Stone`, `Al_Tile`, `Al_Red` under the House — BuildingLit
  over one Synty texture each, tinted). The four are one shape family that
  reads as a progression: the Hut is plank hoarding walls on beam posts under
  a thatch gable, on a mud yard behind a post-and-rail fence (dark-ages
  timber, no culture look; thatch supersedes the plank-roof rule above for
  the Hut alone); L1 is white stucco castle walls with an arched door and
  windows, red Roman columns at the corners and a teal tile pyramid roof, on a
  stone platform inside a low stone wall; L2 adds a roofed loft tier, lamps
  both sides of the door and street lamps at the gate; L3 a pagoda top tier
  and two red lantern posts at the stair. The roof tile is
  `Roof_Tile_04` (teal): the faction-colour pass hue-swaps atlas pixels in the
  190-260 band, so a bluer tile would turn player-coloured in game.
  **Waning Border > Art > Build House Lineup Scene** (`HouseLineupScene.cs`)
  makes the materials, remaps the FBX, puts the four side by side on a 2 m
  grid in `Scenes/Debug/HouseLineup.unity` and captures each from four sides
  and above into `Temp/house-lineup/` — the check that every face has a wall.
  The Hut's prefab exception (next bullet) was lifted the same day: `Hut.asset`
  binds `Hut_Age_0.fbx` like every other base form.
- **The Shelter keeps its prefab too; the Fortress levels are new** (developer,
  2026-10-20: "fortress is growing when upgraded" — the old castle art stood
  nearly twice the Shelter's height at age-up and 30 % taller again by L3).
  `alanthor_Fortress_lv1-3` (`tools/blender/alanthor/build_fortress.py`) stand
  on one walled terrace of the footprint's size: L1 about the Shelter's
  height, L2 the hall's upper roof tier and rear towers, L3 a third storey on
  the towers — a level grows a little, never a size class.
- **Walls are per PART per WALL LEVEL**, not per building level: the curtain
  module, hub, gatehouse, wall tower and ballista / trebuchet mounts each have
  one model per level in `Age0/Buildings/Wall/WallModuleArt.asset` (index 0
  palisade, 1-3 the Stone Wall's levels), the only place wall art comes from.
  Stone: `alanthor_StoneWall_<Part>_L1..3` in `Civs/Alanthor/Buildings/Wall/Art/`
  (`tools/blender/alanthor/build_walls.py`, authored at game size: a 3 m ×
  4 m module with its walk at 3 m, a 4.2 m hub, a 9 m gatehouse whose leaves
  are named DoorLeft / DoorRight, mounts with a "Deck" empty; L2 adds
  battlement hoods, L3 posts and lanterns). Palisade: its curtain, hub and
  gate keep their timber prefabs (the part SOs'); its tower and mounts are
  `Palisade_<Part>_L0` in `Age0/Buildings/Palisade/Art/`. An empty slot draws
  nothing and logs `[Wall] no art for …` — the procedural wall builders and
  the swept cross-section (`WallCurveMesh`) are deleted. The Feraldis log
  wall stays a `cultureSets` entry (edition B).

**The machinery (2026-10-20).**

- `PresentationSpawnSystem.TryResolveBuildingVisual` is the one answer to
  "which model does this building show now" (base SO at level 0 / under
  construction, the culture's level SO at level N, `culturePrefabs` on the
  base SO for a building with no ladder, `ChapelArt.asset` for chapels). The
  spawn, `BuildingPrefabSwapSystem` (re-checks every 0.5 s and replaces the
  view with the dissolve on any change — level-up, age-up, a site finishing)
  use it. The gold level-up nova that burst on top was removed from the game
  on 2026-10-30.
- **The placement ghost and the plan show the FINISHED look** (2026-10-21):
  `PresentationSpawnSystem.ResolveFinishedVisual` — the faction's completed
  culture at its faction-wide level of the type, a chapel's ChapelArt. The
  plan used to show the level-0 base form, so an Age 1 ghost turned into the
  Age 0 building the moment it was placed. A construction SITE rises as that
  finished look too (2026-10-30); only an Age 0 site, with no culture yet,
  rises from the base form. The wall hub ghost is the hub art at the faction's
  wall level (`CreateWallHubPreview`); a missing model is the footprint
  cube, never a hand-picked `Resources` prefab.
- **Waning Border > Art > Bind Building Art (SO only)**
  (`GameSystems/Editor/PrefabAuthoring/BuildingArtBinder.cs`) binds every Art/
  FBX by its name, remaps the House materials, fills the wall slots and
  writes an audit to `Temp/building-art-binder.txt`. Re-run after every
  Blender export. It replaces Bind Wall Art and Author Castle Prefabs (the
  Synty castle compositions, retired).
- **Dropped with the multi-variant prefabs**: tech "Upgrades" visual groups
  (a researched tech no longer adds props to a building).
- **Not yet done**: Feraldis and Runai levels are split per-level prefabs
  (one per SO, so the SO-only rule holds) but have no FBX / .blend of their
  own yet; their art passes come with editions B and C.

### The Alanthor oriental kit and the Garrison (2026-11-10)

Alanthor reads as a **Japanese / Roman blend**: Roman in plan and masonry
(stone walls, a paved court with a statue, colonnades on stone bases), Japanese
in everything that stands on it (tiled roofs with a concave slope and upturned
corners, a heavy ridge with gilt ends, gables set back over a pent eave, red
lacquer columns with gilt and black bands).

The pieces for that are a kit of their own, re-shaped from Synty's castle kit
and saved as new FBX files in `Civs/Alanthor/Buildings/Art/Oriental/`; Synty's
files are untouched.

- **Source:** `tools/blender/alanthor/build_oriental_kit.py` (the profile
  numbers are its constants). It writes the FBX, the flat-colour palette the
  lacquer faces sample, and a manifest of material slots.
- **Binding:** `Waning Border > Art > Bind Oriental Kit` makes one prefab per
  FBX with the materials on by slot name. The tile slot is `Castle_Roof_Player`,
  so roofs take the player colour exactly as the castle kit's do.
- **Pieces:** `SM_Bld_Kawara_*` are roofs - slopes for a 7.5 m span (`M`) and a
  5 m span (`S`), each with a plain piece, a half piece, two `Tip` pieces whose
  eave lifts toward one end, a bargeboard (`Hafu`), a gable wall and a hip
  `Corner`; `Eave` pieces are the pent eave of a storey line or a gable wall,
  with its corner; `Ridge` and `Ridge_End`. `SM_Bld_Lacquer_*` are the columns,
  tie beams and the gate beam. `SM_Bld_Shoji_Wall_*` are timber-framed paper
  walls with the castle kit's wall sizes and pivots (5 x 5 m, a 2.5 m and a
  1.25 m width, a 2.5 m high one, and one with an open sliding doorway); their
  panes are the `Paper` slot, `Al_Shoji_Paper`, which glows at the window rung
  of the emissive ladder (§3.4). No piece is named *roof*: the faction-colour
  rule paints every non-tile part of such a node slate.
- **Buildings are composed by hand** from these prefabs, like the rest of the
  Alanthor set. At yaw 0 a slope or eave runs +X from its pivot with the eave
  toward +Z; a ridge end faces -X. The ridge line sits 3.25 m over the wall top
  on the `M` slopes and 2.35 m on the `S` slopes.

### Unit-scale Alanthor buildings (2026-11-11)

How to make an Alanthor building by hand is in
[Alanthor_Building_Authoring.md](Alanthor_Building_Authoring.md).

Alanthor buildings made from 2026-11-11 on follow the unit-scale rules of
that guide: composed 1 : 1 on a ground patch the size of the footprint (fit
1.0, no paved slab), door leaves at soldier height, thin edges, roofs taking
half the height. Their roofs are **verdigris copper tile** (matte, never
glowing, never player-coloured), and the player colour moves to **a painted
wall band at chest height and cloth**. The approved example is the test
Fortress, `Civs/Alanthor/Buildings/Fortress/ProportionTest/Fortress_PT3_Lvl1..3`.
Buildings not yet remade keep the rules above (§4.1, §13) until they are.

## 12. Open questions

1. **Which atlas does Age 0 sample?** The `*Variants.fbx` models reference
   all seven materials in `Assets/GameData/Art/Atlases/`; the repaint (task
   5) should start with the one the Lv0 meshes actually use and the culture
   variants follow with their culture passes.
2. **Menus.** Answered 2026-12-26: the menus are the interface's own stage in the
   Alanthor look, drawn by the canvas alone ([UI_Skins.md](UI_Skins.md) § 4). Their
   scenes hold a camera, an EventSystem and the screen's script, no lights and no
   grade.
3. **Dead-tree asset source** for Blighted regions (Synty FK has none).
4. **Runai at dusk.** Sandstone and copper under a navy ambient — needs a
   comp before Runai's overlay and buildings are tuned, so its warmth does
   not read as another faction's orange.
5. **One preset or per-map?** `DayNightCycle` is a single static preset by
   design (no cycle). This document assumes one global look. A per-map
   override (e.g. a colder northern map) would be a second config asset and
   a `MapInfo` field — not planned, noted so it is not done ad hoc.

## 14. One body size for every unit on foot (2026-11-14)

Every unit that is a man on foot stands as tall as the Spearman: his body
(the top of the skinned meshes, weapons left out) is the reference, and each
other unit prefab carries the ROOT scale that makes its body the same height
(`UnitHeightPass.cs`, menu `Waning Border > Art > Scale > Units: Body Heights -
Match The Spearman`; `Units: Measure Sizes` lists them). A mounted unit is
matched by its rider's torso when the rider is a humanoid rig; the Outrider and the
Cataphract are one mesh with their horse and stand as tall as King Lexor's
(`RiderAndWorkerAuthor.HorseScale`). Engines, wagons,
the Ledger and code-built visuals are not men and keep their own size. How
large units are DRAWN is still one factor for all of them, `UnitWorldScale.asset`;
speed and collision radius on the unit SOs were scaled with it. Buildings take
their root scale from `tools/art/footprint-scale.txt` (`FootprintScalePass.cs`):
the Watch Tower's three levels and its Age 0 form fit their 2 x 2 cell footprint.
