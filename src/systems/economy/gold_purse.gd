class_name GoldPurse
extends RefCounted
## The player's gold: spent on towers, earned from kills and wave clears
## (design/game-brief.md, "Core loop"). Pure logic, no scene dependency.

## Emitted whenever the gold total changes, with the new total.
signal gold_changed(current: int)

## Gold held. Never below 0.
var current: int:
	get:
		return _current

var _current: int


## Creates the purse holding [param starting_gold] (clamped to at least 0).
func _init(starting_gold: int) -> void:
	_current = maxi(starting_gold, 0)


## Returns true when [param cost] can be paid from the current gold.
func can_afford(cost: int) -> bool:
	return cost >= 0 and cost <= _current


## Pays [param cost] if affordable and returns true; otherwise changes nothing
## and returns false.
func spend(cost: int) -> bool:
	if not can_afford(cost):
		return false
	_current -= cost
	gold_changed.emit(_current)
	return true


## Adds [param amount] gold. Non-positive amounts are ignored.
func earn(amount: int) -> void:
	if amount <= 0:
		return
	_current += amount
	gold_changed.emit(_current)
