---
hero: Ledger
phase: 1
name: Silhouette
status: approved
round: 1
opened: 2026-12-23
sent: 2026-12-23
approved: 2026-12-23
seal: b40e57c13dd9
work: 
---
# Ledger, phase 1: Silhouette

## Goal
Find the shape. The hero is recognised, and its facing read, from the black outline alone.

## Carried in
- Five legs at 72 degrees look the same from every side. Something above them has to say where the front is.
- The crystal is large and stands where the camera sees it.
- He has to look like a computer, not like a spider with a gem.

## What I made
Four concepts in clay on one chassis, so that only the idea above the legs was compared. Every leg has three segments: hip at 0.44 m out and 1.16 m up, knee at 1.18 and 1.84, ankle at 1.78 and 0.78, foot at 1.98. The knees stand higher than the hips, that makes a spider of it.

- **A, Orrery:** the crystal in a ringed eye.
- **B, Engine:** number columns on a hunched barrel, the crystal at its prow.
- **C, Shard:** one huge crystal in a brass cup.
- **D, Open Ledger:** a book opened to show the machine, the crystal in its gutter, 3.7 m tall.

One arm is raised as if it tapped a floating display. With both held forward he looked like a sleepwalker.

![Four concepts in clay, from the game camera, in black beside a soldier, and in eight facings](sheets/1_silhouette.jpg)

## Decisions
- **Chosen:** D, the Open Ledger, because it looks like its name, its front and back are easy to tell apart, and it can show its state: shut while he shields himself, open while he works.
- **Chosen:** a ribbon that drapes backwards like a cape, because the book alone changed its outline least of all when it turned (31 %). The ribbon points away from the front and is a spot for the player's colour.
- **Turned down:** A, the most iconic outline of the four, but it looks least like a computer.
- **Turned down:** B and C, because their outline said neither book nor counting, however clear their facing was (40 % and 35 %).

## Checks
| Id | Check | Target | Result | Evidence | Verdict |
|---|---|---|---|---|---|
| S1 | Different ideas shown | 3 or more, each known by its own main shape | 4, one idea each: ring, barrel, shard, book | sheets/1_silhouette.jpg | pass |
| S2 | Outline that changes when it turns its back | 33 % or more, a person 45 % or more | 36 % (A 36, B 40, C 35) | numbers/1_silhouette.txt | pass |
| S3 | Height beside a soldier | as the brief says | 3.7 m, twice a soldier | sheets/1_silhouette.jpg | pass |
| S4 | Beside its neighbours in black | taken for none of them | no unit of the game has five legs or a book | sheets/1_silhouette.jpg | pass |
| S5 | Main shape at true game size | still clear in every facing | book, arms and ribbon are clear in all eight | sheets/1_silhouette.jpg | pass |
| S6 | Turning and working without hitting itself | 0 touches in the poses it needs | 0 of 60 angles, legs at rest, walking and lifted 30 cm | numbers/1_silhouette.txt | pass |

## Problems and fixes
- The favourite had the worst number: 31 % against 40 % for B. Looking at the eight outlines side by side showed why, a book is as wide from behind as from the front. Tilting it back like a lectern and the ribbon raised it to 36 %.
- Pages and shoulders cut into each other, and the turning body hit the knees in a step. Every concept was turned through 60 angles over legs at rest, walking and lifted until nothing touched.
- Seen straight on D is a box and the crystal is lost in it. Said openly, left to light and dark.

## Files
- `tools/blender/heroes/ledger/concepts/variants.py`: the four concepts
- `tools/blender/heroes/ledger/concepts/shapes_v1.py`: the shapes they were made of, before the kit had charts
- `numbers/1_silhouette.txt`: the measurements

## How to rebuild it
```
python tools/blender/heroes/make.py Ledger clay
```
The kit draws concepts that `hero.py` returns. These four are older than the kit and stay as they were. Four concepts take about four minutes.

## Questions for the developer
1. Which one goes on to light and dark, and what would you change about it? I would take D.

## His answer
Asked on 2026-12-23.

**Approved, 2026-12-23:**
> Do D

## Carried into phase 2
- D: book, crystal in the gutter, ribbon backwards, one hand raised.
- Straight on he is a box: the crystal has to stand out against what is behind it by light alone.
- The book must be able to fold round the crystal without touching the shoulders.

