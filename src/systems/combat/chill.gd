class_name Chill
extends RefCounted
## A raider's chill from frost shrines: a speed multiplier that lasts a few
## seconds (design/game-brief.md, "Features": frost shrine slows). Chills do
## not stack: the strongest active one wins, and a new chill restarts the
## timer. Pure logic, no scene dependency.

var _multiplier := 1.0
var _time_left := 0.0


## Chills to [param multiplier] of normal speed for [param duration] seconds.
func apply(multiplier: float, duration: float) -> void:
	_multiplier = minf(_multiplier, multiplier) if is_active() else multiplier
	_time_left = duration


## Advances the chill by [param delta] seconds; it ends when time runs out.
func tick(delta: float) -> void:
	if not is_active():
		return
	_time_left -= delta
	if _time_left <= 0.0:
		_time_left = 0.0
		_multiplier = 1.0


## True while a chill is slowing the raider.
func is_active() -> bool:
	return _time_left > 0.0


## The raider's speed multiplier: 1.0 when not chilled.
func speed_multiplier() -> float:
	return _multiplier if is_active() else 1.0
