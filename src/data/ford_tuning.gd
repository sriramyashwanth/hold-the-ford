class_name FordTuning
extends Resource
## Every gameplay number for Hold the Ford's first playable, edited in
## assets/data/ford_tuning.tres. Starting values were carried over from the
## web prototype's tuning, converted at 50 prototype units = 1 m.

@export_group("Economy")
## Gold at the start.
@export var start_gold := 100
## Lives at the start (design/game-brief.md: 20).
@export var starting_lives := 20

@export_group("Archer")
@export var archer_cost := 50
## Range in metres.
@export var archer_range := 3.0
## Seconds between shots.
@export var archer_interval := 0.6
@export var archer_damage := 9
## Arrow speed in metres per second.
@export var arrow_speed := 13.0

@export_group("Stone-thrower")
@export var stone_cost := 80
## Range in metres.
@export var stone_range := 3.4
## Seconds between throws.
@export var stone_interval := 2.4
@export var stone_damage := 26
## Blast radius in metres.
@export var stone_splash := 1.1
## Seconds a stone is in the air; fast raiders outrun it.
@export var stone_flight := 0.9

@export_group("Frost shrine")
@export var frost_cost := 75
## Range in metres.
@export var frost_range := 2.3
## Seconds between pulses.
@export var frost_interval := 2.5
@export var frost_damage := 3
## Speed multiplier while chilled.
@export var frost_slow := 0.5
## Seconds a chill lasts.
@export var frost_slow_time := 2.0
## Seconds the ford stays frozen after a pulse reaches it.
@export var freeze_time := 3.5
## How far past its range a shrine still reaches the ford's centre, metres.
@export var freeze_reach := 0.5

@export_group("Goblin")
@export var goblin_hp := 30
## Damage removed from each non-stone hit (see CombatRules).
@export var goblin_armor := 0
## Walking speed in metres per second.
@export var goblin_speed := 1.1
## Gold paid for a kill.
@export var goblin_bounty := 7
## Lives lost when one reaches the village.
@export var goblin_lives_cost := 1

@export_group("Wolf-rider")
@export var wolf_hp := 28
@export var wolf_armor := 0
## Running speed in metres per second: fast enough to outrun a stone.
@export var wolf_speed := 2.3
@export var wolf_bounty := 8
@export var wolf_lives_cost := 1

@export_group("Armoured brute")
@export var brute_hp := 120
## Arrows lose this much damage per hit; stones ignore it.
@export var brute_armor := 6
@export var brute_speed := 0.72
@export var brute_bounty := 15
@export var brute_lives_cost := 1

@export_group("Raider hints")
## Shown the first time each raider kind appears, keyed by kind.
@export var raider_hints := {
	"wolf": "Wolf-riders! Fast: stones land where they were. Arrows and frost catch them.",
	"brute": "Armoured brute! Arrows barely scratch it. Stones crack armour.",
}

@export_group("Ford")
## Speed multiplier while wading the ford.
@export var ford_slow := 0.55
## Speed multiplier while wading the frozen ford.
@export var ford_frozen_slow := 0.25

@export_group("Waves")
## The scripted waves as spawn groups, run in turn within a wave. Each group:
## wave, kind ("goblin", "wolf", "brute"), count, gap (seconds between
## spawns), wait (seconds of pause before the group). See WavePlan.
@export var wave_groups: Array = []
## Raider hp growth per wave after the first (0.07 = +7%).
@export var wave_hp_growth := 0.07
## Gold for clearing a wave: base + per * wave number.
@export var wave_bonus_base := 40
@export var wave_bonus_per := 5

@export_group("Placement")
## Minimum distance from a tower to the road's centre line, in metres.
@export var road_clearance := 1.0
## Minimum distance between two towers, in metres.
@export var tower_spacing := 1.2

@export_group("Camera")
## Pan speed with the keys, metres per second.
@export var pan_speed := 12.0
## Closest and farthest camera distance from the ground point it looks at.
@export var zoom_min := 12.0
@export var zoom_max := 32.0
## Camera pitch in degrees below the horizon (design/game-brief.md: about 50).
@export var camera_pitch := 50.0


## The stats of raider [param kind] as a Dictionary: hp, armor, speed,
## bounty, lives_cost. Unknown kinds get the goblin's.
func raider_stats(kind: String) -> Dictionary:
	match kind:
		"wolf":
			return { "hp": wolf_hp, "armor": wolf_armor, "speed": wolf_speed,
					"bounty": wolf_bounty, "lives_cost": wolf_lives_cost }
		"brute":
			return { "hp": brute_hp, "armor": brute_armor, "speed": brute_speed,
					"bounty": brute_bounty, "lives_cost": brute_lives_cost }
	return { "hp": goblin_hp, "armor": goblin_armor, "speed": goblin_speed,
			"bounty": goblin_bounty, "lives_cost": goblin_lives_cost }
