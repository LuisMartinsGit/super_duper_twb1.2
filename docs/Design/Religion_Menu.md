# The Religion Menu

**Status: canonical for the in-match religion interface, rewritten 2026-12-26.**
The rules it shows are [Religion.md](Religion.md) and [Sects.md](Sects.md); this
doc says only how they are presented and operated. How it looks is
[UI_Skins.md](UI_Skins.md).

> **2026-12-26: IN WORDS** (developer: "The religion points menu is confusing and
> needs to be thought through"). The font, the pipes and the vessels of decision 66
> are gone, because they had to be explained before they could be read. The menu
> now says it: how far the next point is, who shares it, what every sect brings
> next and **in how many points**, and the one thing to do now. The choice of a
> sect is a window of its own. Casting has not changed.

Religion has three parts on the screen, and each does one thing:

| Part | Where | What for |
|---|---|---|
| **The menu** | right edge, below the scores; **R** | to see where you stand. It casts nothing |
| **The cast column** | left edge, always there | to cast |
| **The choice of a sect** | a window over the match | the one decision that is for good |

---

## 1. The menu

From top to bottom:

1. **The next point**: a bar with its percentage; under it who the points go to
   ("Shared by 3 sects"). Beside it **Buy a point** (the Tithe), with the price in
   its hint. With the Temple down that button reads **Rebuild Temple**, in red, and
   does that.
2. **One row a sect**, in the order of the F keys:
   - its sign (a click goes to its building), the key, the name and the level;
   - **five coins, its five steps**: first power, second power, level II with its
     hero, strongest power, level III. A coin it has is gold, the next one is
     ringed, and the line before it fills;
   - **what comes next and in how many points**: "Heal Circle in 4 points". Those
     are points the player still has to earn at the present sharing;
   - at the end **the one thing to do now**: Build / Rebuild its building (with
     "planned" and the percentage while it is under way), then Recruit / Revive its
     hero. When there is nothing to do there is no button. A living hero stands
     there instead, with their level; a click goes to them.
3. **Adopt a sect**, while a slot is free: how many of the six are used, that it is
   free and final, and between how many the points will be shared after it.
4. **The set**: the bonus the faction has, or the one it is nearest to and can still
   reach, with a mark for every sect of it, and what is missing ("Adopt Fortitude
   to complete the set").

- **It never lies on the minimap.** When the sects outgrow the room between the
  scores and the map, it first rises into the corner (the scores step aside), then
  draws itself smaller.
- **Nothing is bought here but the point.** Powers and levels come by themselves
  (Religion.md, decision 63).
- The balance the player can spend is on the dock and on the menu's tab. Spending
  takes nothing from a sect; the bar's hint says so.
- Hovering any part shows the shared hint: a power's radius, target, cast time,
  recharge and duration; a unit's or hero's abilities; every set of the edition.

## 2. The choice of a sect

One card a sect, in a column a culture (an edition with one culture shows its four
two by two): its sign, what it is good at, and **its three powers in the order it
brings them**. The player's own culture is marked. A card whose sect would
complete a set is gold and says which. An adopted sect is dimmed.

- The head says that it is free and for good, and how the points will be shared.
- **A click adopts**, with no second question (developer, 2026-11-15: "most actions
  require 2 clicks and should require only one"). Esc, or a click beside the
  window, closes it.
- The match goes on behind it.

## 3. The cast column

Developer, 2026-11-19: "Sect powers must be always visible, add a column to the
left side with buttons for all the available powers. When they are in cooldown,
show the remaining cooldown time clearly, when a power becomes available, it
flashes twice so the user gets called to it. Left side column = cast, right side
religion menu = track progress."

- **One row a sect**, in the menu's order, led by its sign and its key; the powers
  it has, in the order it got them. A power it does not have yet is not here.
- **A click casts, or the key**: **F1-F6** the first power of that row, with
  **Shift** the second, with **Ctrl** the strongest. The digits stay the control
  groups. The pointer then carries the power's radius; a left-click on the ground
  casts, a right-click or Esc lets go.
- **Recharging**: a dark dial over the button and the time left in large figures.
- **Ready**: the moment a power is ready again, or first there, its button **flashes
  twice**. One already ready when the column first appears (a loaded game) does not.
- **With the Temple down** every button is dim and does nothing.

## 4. States

| State | What the player sees |
|---|---|
| Age 0 | only a tab on the right edge, dim: "R / Age 1". It and R open nothing; R says "Religion unlocks in Age 1.". A Temple finished in Age 0 already pays its points |
| Age 1 or later, no standing Temple and no sect | the same tab: "R / Temple"; R says to build one. A Temple under construction does not count |
| Unlocked | the menu opens by itself the first time. **R**, its cross or its tab hide and show it; the tab shows the points to spend |
| Temple destroyed | everything the faction has, the red **Rebuild Temple** button, no Build / Rebuild on the rows, a dim cast column, no adopting |
| Six of six sects | no Adopt button |
| Spectating | nothing of religion |

## 5. Notices

The shared line says every point earned and what for, that the Temple has fallen, and
why something could not be done.

## 6. Code

`Scenes/Menus/GameUI/Religion/`: `ReligionPanelBinder.cs` (what the three share:
state, clicks, keys, hints), `.Menu.cs`, `.Choice.cs`, `.CastBar.cs`,
`.Placement.cs`. The signs of the sects and powers are named in
`UI/Ingame/Dock/SectSigns.cs`; none of them may be the sign of a real faith
(UI_Skins.md § 2). Every purchase, adoption and cast goes through `CommandRouter`.

## 7. What was before

2026-10-15: a quick menu of slots, prices and level bars, and a full-screen tree
(T). 2026-11-15, decision 63: powers and levels unlock by themselves, the tree is
retired; decision 66: the power reserves. 2026-11-18: locked until Age 1.
2026-11-19: casting moved to its own column. 2026-12-26: this one.
