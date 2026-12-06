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


## The damage a hit finally deals: a [param warded] raider (near a shaman)
## takes [param ward_multiplier] of it first, then armour applies unless the
## hit [param ignores_armor].
static func hit_damage(damage: float, armor: float, ignores_armor: bool, warded: bool,
		ward_multiplier: float) -> float:
	var hit := damage * ward_multiplier if warded else damage
	return damage_after_armor(hit, armor, ignores_armor)


## Returns true when [param point] is within [param aura] of any of the
## [param shamans] (measured on the ground; the edge counts). The caller leaves
## a shaman out of his own list: a shaman does not ward himself.
static func is_warded(point: Vector3, shamans: Array[Vector3], aura: float) -> bool:
	for shaman in shamans:
		if in_blast(shaman, aura, point):
			return true
	return false
