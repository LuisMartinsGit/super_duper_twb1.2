# Sky, weather and water

> **2026-12-28, developer (decision 148):** "I expect all maps to have this quality [Yiel
> Lymwérra's and Fiendstone Pass's]. Maps should have: translucent reflective water with waves
> and foam; current should follow the river, in case it is a river. Skyboxes. Sun, cloud shadows,
> day/night cycle (1 day = 15 mins). Volumetric fog. Wind, dust, and weather effects. Probability
> of the sky being overcast, rainy, cloudy or clear, with transitions between them. In snow maps
> replace rain with snow."
>
> **Supersedes:** the one fixed dusk light ([Art_Direction.md](Art_Direction.md) § 1 and § 3.2: it
> is now what a clear day looks like, not all there is), "no skybox" (§ 7.2 there), and every
> sentence in the map documents that says the water mirrors nothing.

**None of it is a rule of the game.** Night, rain and wind change what a match looks like and
nothing else: no unit sees less far, walks slower or shoots worse. The simulation never reads any of
it. It is still the same for everybody: day and weather follow from the match's seed and its clock,
so both sides of a multiplayer match stand in the same rain, and a replay or a loaded game has the
weather the match had.

## 1. The day

- **A day lasts fifteen minutes**, a match begins in the morning. The night is the shorter part of it.
- **The sun goes over the map from east to west** and its shadows with it. It never stands so low
  that shadows cross half the screen: before that its light goes out and the moon's comes on, from
  its own side of the sky.
- **By day the light is the one the maps were painted for.** Morning and evening warm it, the blue
  hour and the night cool it. Colour temperature still comes from the light of the hour and from
  nowhere else (Art_Direction.md § 3.1). Moonlight is all but white: the grade turns dark tones blue
  by itself, and a blue moon on top of it makes neon of snow.
- **The shade of morning and evening is grey and rose, never violet**: violet ground is the curse's.
- **What the ground throws back follows the hour too.** The warm light on the foot of walls, crags and
  trunks is the sun's, thrown up by the ground: at night there is next to none of it.
- **Night is dark, not black.** Units and team colours read on the ground at every hour, at every
  zoom; the darkest hour has a floor for that, and it is measured, not guessed (§ 7).
- **Every map's nights are equally dark on the screen, not in their moonlight.** Sand, snow and carved
  stone throw back so much of the moon that they get less of it (the climate of the map, on
  `Weather.asset`).

## 2. The sky

- **One field of clouds** drifts over the map. The same clouds are seen in the sky, throw the
  shadows that travel over the ground, take the sun off the units under them, and are mirrored in
  the water.
- **Sun, moon and stars** stand where the light comes from.
- **Beyond the map's edge there is no black any more**: the land ends in a sea of mist that reaches
  to the horizon and takes the colour of the hour. The cliff it ends in is painted rock in the map's own
  colour, with snow on its ledges where it snows. Where the map ends in open sea, the sea goes on.
  What stands in the mist has no contour: the ink outlines fade out on the cliff's way down.
  It is seen where the player has explored the edge; behind unexplored ground it stays as dark as
  that ground, or the shape of the map would show. Past a short explored piece of the edge it is lost
  in the dark after a few steps, and at the end of a long one it fades: never a strip to the horizon.
- **What the player's camera sees of it.** It looks down, never up, so the open sky itself is seen in
  the water, and its lower part past the edge.

## 3. The weather

Four kinds of sky: **clear, cloudy, overcast, rain**. Each lasts some minutes and turns into the
next one slowly; rain comes out of an overcast sky and goes back into one.

- **Every map has its own chances** (the climate of its row on `Weather.asset`): the savannah and the
  red canyon are mostly clear, the swamp is mostly not.
- **On a snow map it snows instead of raining.** Broken Oath is the one there is.
- Under clouds the light is flatter and cooler and the shadows are softer. In rain the ground
  darkens, the water is full of rings, the mist thickens; afterwards the ground dries slowly, and the
  puddles left in its hollows mirror the sky until they are gone.
- The curse is not weather: its look, light and edge are the same in every sky.

## 4. Wind

**One wind for the whole map.** It turns a little and it rises and falls with the weather: a breath
under a clear sky, gusts in rain. Grass, crops and trees, drifting mist, falling rain and everything
in the air go with it, and the water runs before it where it has no current. What drives close over the
ground, dust and snow, is drawn out the way the wind blows.

**What it carries depends on the land:**

| Map | In the air |
|---|---|
| Yiel Lymwérra | dust, in low sheets over the dry ground |
| Fiendstone Pass | dust on the dry bank, flakes the wind takes off the trees on the snowy one |
| Redmarch | red dust, much of it |
| Highfold | falling leaves |
| Petalford | blossom petals |
| Moatwatch, Stillspan | seeds |
| Sallowmere | midges by day, glow-worms at night |
| Palecap | spores |
| Trine Hollow | glittering crystal dust |
| Broken Oath | driven snow, close over the ground |
| Forgefall | ash, and embers over the melt |

**It keeps to where it comes from.** On a map of two lands each has its own; dust stops at the water.
And it drifts over the ground one looks at: over a plateau as much as over the low ground.

## 5. Mist

**It has a body**: it lies in hollows, over water and at the foot of cliffs, drifts with the wind,
and the sun shines through it in shafts between trees and clouds. There is most of it in the early
morning and in rain, least at noon.

**It never hides anything.** At its thickest a unit in it still reads at every zoom (how much of what
is behind it mist may take at most is a number on `GroundMist.asset`). It is not the
fog of war and never looks like it: that one is flat, dark and lies over everything; mist is pale,
moves and lies on the ground. Mist over ground the player has not explored is not drawn.

## 6. Water

- **It is see-through**: in the shallows one sees the bed and what wades there, in deep water the
  colour the map's water was painted in. The painted water stays what it is made of. The shallows
  mirror little of the blue sky: blue over brown mud is violet, and violet is the curse's.
- **It mirrors** the sky with its clouds, and the banks, trees and walls behind it.
- **It moves**: waves all over it, light dancing on the bed under them.
- **Foam** along the shore, round what stands in it, and on fast water.
- **A river runs.** Its current follows the bed from one edge of the map to the other, round islands
  and bends, faster where it is narrow or shallow: **fords are the rapids**. Foam and floating things
  go with it, and its foam is drawn out along the current in threads and lanes, never in clots.
- **The sea comes in**: waves roll towards the shore and break on it.
- **Ponds and pools lie still** and only shiver in the wind. So do the black pools painted on a
  swamp's ground: one walks through them, and they mirror the sky.
- **The sea does not end with the map.** Its colour out there follows the same rule it was painted by,
  the way to the shore: green over the bank, blue-grey from some twenty metres out. No line, no block of
  another blue, may tell where the map stops.
- Under the curse the water stops and seals, as before (Art_Direction.md § 6.6).
- Water is never cyan: that is veilstone.
- **Not every map has water.** Forgefall has lava, Stillspan a sea of mist, Broken Oath ice; Redmarch
  and Trine Hollow are dry.

How the current is found: `tools/maps/water_flow.py` lets the water run from where the river enters
the map to where it leaves it, through the bed as the layout makes it, and writes `Water Flow.png`
beside the map's water picture. After a change to a map's terrain it has to be run again.

## 7. What has to stay readable

Checked on pictures of a match, at noon, at sunset, at midnight, in rain and in snow, at the nearest
and at the farthest zoom:

1. Every unit is told from the ground, and its team colour from every other.
2. Veilstone, curse and skills are still the only things that glow in their colours.
3. Rain, snow and dust are seen without counting as things: no drop or flake is as bright or as large
   as an arrow.
4. What the pointer rests on is drawn lighter at every hour, and never burns out: by day it is lifted less
   than by night (`HoverTint.asset`).
5. The picture stays fast. Measured 2026-12-29 on the developer's laptop (RTX A3000, 2756 x 1329, rain):
   Petalford's river 10.1 ms of GPU time a frame, 0.8 of it the mist and at most 0.1 what falls; one of its
   homes, on high ground, 12.3 ms, with too little of either in it to measure; Fiendstone Pass 8.0 ms, 0.4
   of it the mist. Measure again when it changes (Curse Look Probe: `perf`, `turn mist off`).

Each of the costly ones can be switched off in Settings > General, Picture: **Mist** and **Weather effects**
(what falls and drifts). The light, the clouds and the water stay.

## 8. Where it lives

| What | Where |
|---|---|
| The hour, the light of the hour, the grade | `Assets/GameSystems/World/DayNightCycle.cs` + `.asset` |
| The weather, the climate of each map, the wind | `Assets/GameSystems/World/Weather.cs` + `.asset` |
| The sky and its clouds | `Assets/Shaders/Sky/` (`TWBSky.hlsl` is what sky, shadows and water all read) |
| Mist | `Assets/GameSystems/Rendering/Atmosphere/GroundMist.cs` + `.asset` |
| What falls and what drifts | `Assets/GameSystems/Rendering/Atmosphere/AirDrift.cs` + `.asset` |
| The edge of the world: the cliff the map stands on, the falls where its water ends | `Assets/GameSystems/Rendering/Atmosphere/WorldEdge.cs` + `.asset` |
| Water | `Assets/Shaders/Water/`: `TWBWater.hlsl` (what every water of ours is made of), `TWBWaves.hlsl` (its waves and rings), `TWBWetGround.hlsl` (puddles and pools on the ground); a map's own numbers are on its water material |
| The pictures all this is made of | `tools/sky/` (Blender and Python) into `Assets/Shaders/Sky/` and `Assets/Shaders/Water/` |

Everything is told to the shaders once a frame by names that begin with `_TWB`, so whatever is drawn
can take part: a new shader of ours that includes `TWBSavannahLit.hlsl` has cloud shadows, wind and
wet ground without another line.

**A new map** needs a row on `Weather.asset` (its chances, its wind, its mist, what is in its air);
without one it has the last row's quiet weather. If it has a river, its `Water Flow.png`.

**For pictures and tests** the hour and the weather can be held: `DayNightCycle.Hold(hour, weather)`.
