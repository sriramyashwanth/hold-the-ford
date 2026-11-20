# Game Brief: Hold the Ford

## In your words
make me a game
1. Pitch: Hold the Ford

**Pitch:** Goblin raiders march along a river road toward your village; place archers, stone-throwers and frost shrines beside the path and hold the ford for 10 waves. *(from your pick)*

**Genre:** tower defense

**Controls:** mouse: click a tower in the bottom bar, then click open ground to place it (range circle and price shown first); click a placed tower to upgrade or sell it; drag or WASD to pan, wheel to zoom; space calls the next wave early. *(guessed)*

**Question:** does placing three kinds of tower against a mix of raiders make 10 waves of real decisions? *(guessed)*

**Hooks:** a river crosses the map, and the road fords it at a shallow crossing where raiders wade and slow; frost shrines can freeze the water around them, so the ford is where you build your killing ground. *(guessed)*

**Intent:**

## Look and references
- Look: saturated 2.5D cartoon *(provisional)*: a green river valley seen at an angle, chunky rounded hills, a dirt road winding to a thatched village on the right, a blue river cutting across the middle with the pale shallow ford. Towers stubby and toylike with bold dark outlines; goblins small, sharp-eared, rust-red and mustard, readable silhouettes. Palette roles: grass and earth muted greens and ochres (ground), raiders warm red-orange (threat), towers wood and slate with team-blue banners (player), gold coins and frost-cyan shrines (accent). Shadows cool blue-green, lights warm. Detail on towers and raiders; background soft. Signature: wading raiders leave ripples and splashes at the ford, and frozen water goes crackled white. Every figure drawn, no emoji, no plain circles.
- References: Kingdom Rush (towers beside a set path, chunky cartoon look), Bloons TD 6 (saturated readability). Not their art, names or characters.
- View: 2.5D · Camera: angled top-down, about 50 degrees, with pan and zoom *(provisional)*

## First minute
The village sits on the right; a dirt road comes from the left forest across the ford. A glowing marker sits at the forest edge, and an arrow on the archer button pulses: 100 gold. You click it, a range circle follows the pointer, and you drop an archer beside the ford with a thud. A second. The war horn sounds and wave 1, five plain goblins, wades in; they slow in the water, arrows thunk, coins fly into your counter. The wave ends with a short fanfare; you can afford a stone-thrower, and wave 2 brings the first armoured goblin that shrugs off arrows until the rock lands.

## Challenge
First real trouble at wave 3-4: fast wolf-riders outrun archer aim and armoured brutes shrug off arrows, so one tower type is no longer enough. Wave 6 brings bat-riders that fly over the river, skipping the ford's slowdown; a shaman in wave 8 shields those near him; wave 10 ends with a war-troll boss. 20 lives; each leak costs 1 (the troll costs 5). Lives at 0: game over, restart from wave 1 *(provisional)*.

## Core loop
- Place or upgrade towers with gold, using range previews and snap placement
- Start the wave (or call it early for bonus gold) and watch it break on your defence
- Kills pay flying coins; leaks cost lives
- Spot the gap the wave found; rebuild, upgrade or sell before the next

## Goal & fail state
- Win: survive all 10 waves, including the war-troll at the end of wave 10.
- Lose: lives reach 0; restart from wave 1.

## Features
- [x] One map: winding road, the river and its ford slowdown, open ground to build on, the village goal
- [x] 3 towers, each with 2 upgrades and sell-back for most of the cost: archer (fast, single target, hits flyers), stone-thrower (slow splash, cracks armour), frost shrine (slows; freezes the ford water)
- [x] 5 raider kinds plus a boss, each a different look and answer: goblin, wolf-rider (fast), brute (armoured), bat-rider (flies over), shaman (shields others), war-troll (boss)
- [x] 10 scripted waves with an entrance marker and horn before, a fanfare after, and an early-call button
- [x] Gold from kills as flying coins; lives and wave count always on screen
- [x] Range circle and price preview under the pointer; snap-and-thud placement
- [x] Win and lose screens with restart

## Keep
-

## Avoid
- Kingdom Rush's and Bloons' names, art, characters and UI

## Out of scope
- Upgrade trees with several branches per tower: add it as a feature
- A campaign of maps: grow it
- A hero who levels up across maps: grow it
- Co-op defence on one screen: change it after play
- Endless mode with a shared leaderboard: needs a server: not built yet

## Build order
1. The slice: the map, all 3 towers with upgrades and selling, all 6 raider kinds and 10 waves, gold and lives, win and lose: one full session from first tower to war-troll.

---
**Kill condition:** if by wave 5 a single tower type still handles everything after two tuning rounds. *(guessed)*

**Who it's for / what they feel:** strategy-curious players who want a calm 15-minute plan-and-watch session. *(guessed)*

**Games you love / don't:**
