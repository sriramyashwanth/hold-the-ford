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

@export_group("Ford")
## Speed multiplier while wading the ford.
@export var ford_slow := 0.55

@export_group("Waves")
## Goblins per wave, in order.
@export var wave_sizes := PackedInt32Array([5, 8, 12])
## Seconds between spawns, per wave.
@export var wave_gaps := PackedFloat32Array([1.5, 1.2, 1.0])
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
