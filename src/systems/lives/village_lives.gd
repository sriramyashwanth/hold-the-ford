class_name VillageLives
extends RefCounted
## The village's lives: raiders that reach the village cost lives, and the
## village falls when lives reach 0 (design/game-brief.md, "Goal & fail state").
##
## Pure logic with no scene dependency. The starting value and each leak's
## cost are passed in by the caller, so balance values stay in data.

## Emitted whenever the lives count changes, with the new value.
signal lives_changed(current: int)
## Emitted once, when lives first reach 0.
signal village_fallen

## Lives remaining. Never below 0.
var current: int:
	get:
		return _current

var _current: int


## Creates the pool with [param starting_lives] lives (clamped to at least 0).
func _init(starting_lives: int) -> void:
	_current = maxi(starting_lives, 0)


## Removes [param cost] lives for a raider that reached the village, clamping
## at 0. Emits [signal lives_changed] on a change and [signal village_fallen]
## the first time lives reach 0. Does nothing once the village has fallen or
## when [param cost] is not positive.
func leak(cost: int) -> void:
	if is_fallen() or cost <= 0:
		return
	_current = maxi(_current - cost, 0)
	lives_changed.emit(_current)
	if _current == 0:
		village_fallen.emit()


## Returns true when no lives remain.
func is_fallen() -> bool:
	return _current == 0
