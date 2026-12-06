class_name CombatRules
extends RefCounted
## Shared combat rules: who a blast hits and how armour reduces damage
## (design/game-brief.md, "Features": the stone-thrower's slow splash that
## cracks armour). Pure functions, no scene dependency.

## Least share of a hit that armour lets through.
const ARMOR_FLOOR := 0.25
## Slack at the blast edge, in metres. Vector3 holds 32-bit floats, so a point
## placed exactly on the edge can measure a hair outside it.
const EDGE_TOLERANCE := 0.001


## Returns true when [param point] is within [param radius] of the blast at
## [param center], measured on the ground (height is ignored); the edge counts.
static func in_blast(center: Vector3, radius: float, point: Vector3) -> bool:
	return Vector2(point.x - center.x, point.z - center.z).length() <= radius + EDGE_TOLERANCE


## Damage left after [param armor]: damage minus armour, but never below a
## quarter of the hit. A hit that [param ignores_armor] (a stone) deals it all.
static func damage_after_armor(damage: float, armor: float, ignores_armor: bool) -> float:
	if ignores_armor:
		return damage
	return maxf(damage * ARMOR_FLOOR, damage - armor)
