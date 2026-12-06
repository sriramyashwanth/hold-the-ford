class_name FordIce
extends RefCounted
## The ford's ice: frost shrines near the ford freeze its water for a few
## seconds, and raiders wading through frozen water crawl
## (design/game-brief.md, "Hooks": the ford is the killing ground). A new
## freeze restarts the timer. Pure logic, no scene dependency.

var _time_left := 0.0


## Freezes the ford for [param duration] seconds.
func freeze(duration: float) -> void:
	_time_left = duration


## Advances the thaw by [param delta] seconds.
func tick(delta: float) -> void:
	_time_left = maxf(_time_left - delta, 0.0)


## True while the ford is frozen.
func is_frozen() -> bool:
	return _time_left > 0.0


## Seconds of ice left; 0 when thawed.
func time_left() -> float:
	return _time_left


## Wading speed multiplier: [param frozen_slow] while frozen, else
## [param ford_slow].
func wading_multiplier(ford_slow: float, frozen_slow: float) -> float:
	return frozen_slow if is_frozen() else ford_slow
