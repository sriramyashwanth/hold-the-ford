class_name WavePlan
extends RefCounted
## The scripted waves: which raiders each wave sends and when, how much
## tougher each wave is, and the gold for clearing it (design/game-brief.md,
## "Core loop" and "Challenge"). Waves are numbered from 1. Pure logic, no
## scene dependency.
##
## A wave is a list of spawn groups, run in turn. Each group is a Dictionary:
##   wave  — the wave it belongs to
##   kind  — the raider kind ("goblin", "wolf", "brute")
##   count — how many to send
##   gap   — seconds between spawns (the next group starts one gap after the
##           group's last spawn)
##   wait  — seconds of pause before the group's first spawn

## The wave in progress or last started; 0 before the first wave.
var current_wave: int:
	get:
		return _current_wave

var _groups: Array
var _hp_growth: float
var _bonus_base: int
var _bonus_per: int
var _wave_count := 0
var _current_wave := 0


## Builds the plan from [param groups] (see the class description). Raider hp
## grows by [param hp_growth] per wave after the first; clearing wave n pays
## [param bonus_base] + [param bonus_per] * n.
func _init(groups: Array, hp_growth: float, bonus_base: int, bonus_per: int) -> void:
	_groups = groups
	_hp_growth = hp_growth
	_bonus_base = bonus_base
	_bonus_per = bonus_per
	for group: Dictionary in groups:
		_wave_count = maxi(_wave_count, int(group.get("wave", 0)))


## Number of waves in the plan.
func wave_count() -> int:
	return _wave_count


## Returns true while a wave remains to be started.
func has_next_wave() -> bool:
	return _current_wave < _wave_count


## Starts the next wave and returns its number, or returns 0 (and changes
## nothing) when every wave has been started.
func start_next_wave() -> int:
	if not has_next_wave():
		return 0
	_current_wave += 1
	return _current_wave


## Skips ahead so that the next wave started is [param wave] (for test and
## demo runs). Clamped to the plan.
func skip_to(wave: int) -> void:
	_current_wave = clampi(wave - 1, 0, _wave_count)


## The spawns of wave [param wave] in time order, each a Dictionary with
## "time" (seconds from the wave's start) and "kind". Empty for a wave outside
## the plan.
func schedule(wave: int) -> Array[Dictionary]:
	var spawns: Array[Dictionary] = []
	var time := 0.0
	for group: Dictionary in _groups:
		if int(group.get("wave", 0)) != wave:
			continue
		time += float(group.get("wait", 0.0))
		for i in int(group.get("count", 0)):
			spawns.append({ "time": time, "kind": String(group.get("kind", "goblin")) })
			time += float(group.get("gap", 1.0))
	return spawns


## Raider hp multiplier for wave [param wave]: 1.0 at wave 1, growing linearly.
func hp_multiplier(wave: int) -> float:
	return 1.0 + _hp_growth * float(maxi(wave - 1, 0))


## Gold paid for clearing wave [param wave].
func clear_bonus(wave: int) -> int:
	return _bonus_base + _bonus_per * wave
