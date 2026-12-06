class_name WavePlan
extends RefCounted
## The scripted waves: how many raiders each wave sends and how fast, how much
## tougher each wave is, and the gold for clearing it (design/game-brief.md,
## "Core loop"). Waves are numbered from 1. Pure logic, no scene dependency.

## The wave in progress or last started; 0 before the first wave.
var current_wave: int:
	get:
		return _current_wave

var _sizes: PackedInt32Array
var _gaps: PackedFloat32Array
var _hp_growth: float
var _bonus_base: int
var _bonus_per: int
var _current_wave := 0


## [param sizes] and [param gaps] hold each wave's raider count and seconds
## between spawns, in order. Raider hp grows by [param hp_growth] per wave after
## the first; clearing wave n pays [param bonus_base] + [param bonus_per] * n.
func _init(sizes: PackedInt32Array, gaps: PackedFloat32Array, hp_growth: float,
		bonus_base: int, bonus_per: int) -> void:
	_sizes = sizes
	_gaps = gaps
	_hp_growth = hp_growth
	_bonus_base = bonus_base
	_bonus_per = bonus_per


## Number of waves in the plan.
func wave_count() -> int:
	return _sizes.size()


## Returns true while a wave remains to be started.
func has_next_wave() -> bool:
	return _current_wave < wave_count()


## Starts the next wave and returns its number, or returns 0 (and changes
## nothing) when every wave has been started.
func start_next_wave() -> int:
	if not has_next_wave():
		return 0
	_current_wave += 1
	return _current_wave


## Raiders sent by wave [param wave]; 0 for a wave outside the plan.
func size_of(wave: int) -> int:
	if wave < 1 or wave > _sizes.size():
		return 0
	return _sizes[wave - 1]


## Seconds between spawns in wave [param wave]; the last gap for a wave beyond
## the gap list, 1.0 when there is none.
func gap_of(wave: int) -> float:
	if _gaps.is_empty():
		return 1.0
	return _gaps[clampi(wave - 1, 0, _gaps.size() - 1)]


## Raider hp multiplier for wave [param wave]: 1.0 at wave 1, growing linearly.
func hp_multiplier(wave: int) -> float:
	return 1.0 + _hp_growth * float(maxi(wave - 1, 0))


## Gold paid for clearing wave [param wave].
func clear_bonus(wave: int) -> int:
	return _bonus_base + _bonus_per * wave
