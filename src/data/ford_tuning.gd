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

@export_group("Bat-rider")
@export var bat_hp := 36
@export var bat_armor := 0
## Flying speed in metres per second, straight from the left edge to the village.
@export var bat_speed := 1.36
@export var bat_bounty := 9
@export var bat_lives_cost := 1
## Flying height in metres; stones cannot reach a flyer.
@export var fly_height := 1.6

@export_group("Shaman")
@export var shaman_hp := 80
@export var shaman_armor := 2
@export var shaman_speed := 0.84
@export var shaman_bounty := 18
@export var shaman_lives_cost := 1
## Share of damage a raider inside a shaman's ward takes (0.5 = half).
@export var shaman_ward := 0.5
## Ward radius in metres.
@export var shaman_aura := 1.7

@export_group("War-troll")
@export var troll_hp := 1500
@export var troll_armor := 5
@export var troll_speed := 0.52
@export var troll_bounty := 150
## Lives lost when the troll reaches the village (design/game-brief.md: 5).
@export var troll_lives_cost := 5

@export_group("Raider hints")
## Shown the first time each raider kind appears, keyed by kind.
@export var raider_hints := {
	"wolf": "Wolf-riders! Fast: stones land where they were. Arrows and frost catch them.",
	"brute": "Armoured brute! Arrows barely scratch it. Stones crack armour.",
	"bat": "Bat-riders fly straight over the river. Only Archers and Frost Shrines reach them.",
	"shaman": "A shaman wards the raiders around him: they take half damage. Bring him down first.",
	"troll": "THE WAR-TROLL! It costs 5 lives if it reaches the village.",
}

@export_group("Ford")
## Speed multiplier while wading the ford.
@export var ford_slow := 0.55
## Speed multiplier while wading the frozen ford.
@export var ford_frozen_slow := 0.25

@export_group("Waves")
## The scripted waves as spawn groups, run in turn within a wave. Each group:
## wave, kind ("goblin", "wolf", "brute", "bat", "shaman", "troll"), count,
## gap (seconds between spawns), wait (seconds of pause before the group).
## See WavePlan.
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
## bounty, lives_cost, ward_multiplier (damage taken inside a shaman's ward),
## flying and fly_height (bat-riders), aura (the shaman's ward radius; 0 for
## every other kind). Unknown kinds get the goblin's.
func raider_stats(kind: String) -> Dictionary:
	var stats: Dictionary
	match kind:
		"wolf":
			stats = { "hp": wolf_hp, "armor": wolf_armor, "speed": wolf_speed,
					"bounty": wolf_bounty, "lives_cost": wolf_lives_cost }
		"brute":
			stats = { "hp": brute_hp, "armor": brute_armor, "speed": brute_speed,
					"bounty": brute_bounty, "lives_cost": brute_lives_cost }
		"bat":
			stats = { "hp": bat_hp, "armor": bat_armor, "speed": bat_speed,
					"bounty": bat_bounty, "lives_cost": bat_lives_cost }
		"shaman":
			stats = { "hp": shaman_hp, "armor": shaman_armor, "speed": shaman_speed,
					"bounty": shaman_bounty, "lives_cost": shaman_lives_cost }
		"troll":
			stats = { "hp": troll_hp, "armor": troll_armor, "speed": troll_speed,
					"bounty": troll_bounty, "lives_cost": troll_lives_cost }
		_:
			stats = { "hp": goblin_hp, "armor": goblin_armor, "speed": goblin_speed,
					"bounty": goblin_bounty, "lives_cost": goblin_lives_cost }
	stats["ward_multiplier"] = shaman_ward
	stats["flying"] = kind == "bat"
	stats["fly_height"] = fly_height
	stats["aura"] = shaman_aura if kind == "shaman" else 0.0
	return stats
