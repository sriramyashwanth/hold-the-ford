class_name TowerKit
extends RefCounted
## Helpers every tower shares: choosing a target and the placement landing.


## The living raider under [param raiders] furthest along its route (as a
## share of the route, so flyers and walkers compare fairly) within
## [param range_m] of [param origin], measured on the ground, or null.
## Flyers are skipped unless [param include_air].
static func pick_furthest(raiders: Node, origin: Vector3, range_m: float,
		include_air := true) -> Raider:
	var best: Raider = null
	for child: Node in raiders.get_children():
		var raider := child as Raider
		if raider == null or not raider.alive or (raider.flying and not include_air):
			continue
		var offset := raider.global_position - origin
		if Vector2(offset.x, offset.z).length() > range_m:
			continue
		if best == null or raider.progress_ratio() > best.progress_ratio():
			best = raider
	return best


## Every living raider under [param raiders] within [param range_m] of
## [param origin], measured on the ground.
static func all_in_range(raiders: Node, origin: Vector3, range_m: float) -> Array[Raider]:
	var found: Array[Raider] = []
	for child: Node in raiders.get_children():
		var raider := child as Raider
		if raider != null and raider.alive \
				and CombatRules.in_blast(origin, range_m, raider.global_position):
			found.append(raider)
	return found


## Plays the drop-and-thud landing on a tower just placed at ground level.
static func play_drop(tower: Node3D) -> void:
	tower.position.y = 1.4
	tower.scale = Vector3(0.85, 1.2, 0.85)
	var tween := tower.create_tween().set_parallel()
	tween.tween_property(tower, "position:y", 0.0, 0.22).set_ease(Tween.EASE_IN)
	tween.tween_property(tower, "scale", Vector3.ONE, 0.35).set_delay(0.22) \
			.set_trans(Tween.TRANS_BOUNCE).set_ease(Tween.EASE_OUT)
