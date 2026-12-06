class_name RaiderModels
extends RefCounted
## The look of each raider kind, built from primitives in the brief's palette:
## raiders warm rust-red and mustard with readable silhouettes
## (design/game-brief.md, "Look"). Models face +z, the way the raider walks.

const SKIN := Color(0.78, 0.3, 0.17)
const TUNIC := Color(0.86, 0.66, 0.2)
const CLUB := Color(0.4, 0.26, 0.14)
const BRUTE_SKIN := Color(0.58, 0.22, 0.14)
const PLATE := Color(0.42, 0.45, 0.52)
const FUR := Color(0.5, 0.48, 0.46)
const FUR_DARK := Color(0.34, 0.32, 0.31)
## Drawn larger than life so raiders read at the default zoom.
const BODY_SCALE := 1.6


## Builds the model of raider [param kind] under [param body] and returns its
## layout: "bar_height" (health bar, metres), "ring_radius" (chill ring) and
## "gait" (bob frequency).
static func build(kind: String, body: Node3D) -> Dictionary:
	body.scale = Vector3.ONE * BODY_SCALE
	match kind:
		"wolf":
			_wolf_rider(body)
			return { "bar_height": 1.6, "ring_radius": 0.6, "gait": 16.0 }
		"brute":
			_brute(body)
			return { "bar_height": 2.2, "ring_radius": 0.6, "gait": 6.0 }
	_goblin(body, Vector3.ZERO, 1.0)
	return { "bar_height": 1.55, "ring_radius": 0.44, "gait": 9.0 }


static func _goblin(body: Node3D, at: Vector3, size: float) -> void:
	var torso := CapsuleMesh.new()
	torso.radius = 0.17 * size
	torso.height = 0.55 * size
	Toon.part(body, torso, TUNIC, at + Vector3(0, 0.3, 0) * size)
	Toon.part(body, Toon.sphere(0.17 * size), SKIN, at + Vector3(0, 0.7, 0) * size)
	# Sharp ears, the goblin silhouette.
	for side: float in [-1.0, 1.0]:
		var ear := Toon.part(body, Toon.cylinder(0.0, 0.06 * size, 0.26 * size, 6), SKIN,
				at + Vector3(0.2 * side, 0.74, 0) * size)
		ear.rotation.z = -side * deg_to_rad(70)
	var club := Toon.part(body, Toon.cylinder(0.05 * size, 0.03 * size, 0.4 * size, 6), CLUB,
			at + Vector3(0.22, 0.4, 0.08) * size)
	club.rotation.x = deg_to_rad(-30)


static func _wolf_rider(body: Node3D) -> void:
	# The wolf: a long low body, head and snout forward, pointed ears, a tail.
	var trunk := CapsuleMesh.new()
	trunk.radius = 0.16
	trunk.height = 0.75
	var torso := Toon.part(body, trunk, FUR, Vector3(0, 0.3, 0))
	torso.rotation.x = deg_to_rad(90)
	Toon.part(body, Toon.sphere(0.14), FUR, Vector3(0, 0.4, 0.38))
	var snout := Toon.part(body, Toon.cylinder(0.04, 0.08, 0.18, 6), FUR_DARK,
			Vector3(0, 0.37, 0.52))
	snout.rotation.x = deg_to_rad(90)
	for side: float in [-1.0, 1.0]:
		Toon.part(body, Toon.cylinder(0.0, 0.05, 0.14, 5), FUR_DARK,
				Vector3(0.08 * side, 0.55, 0.36))
		for z: float in [-0.22, 0.22]:
			Toon.part(body, Toon.cylinder(0.035, 0.035, 0.24, 5), FUR_DARK,
					Vector3(0.09 * side, 0.12, z), false)
	var tail := Toon.part(body, Toon.cylinder(0.02, 0.06, 0.3, 5), FUR, Vector3(0, 0.38, -0.44))
	tail.rotation.x = deg_to_rad(-60)
	# A small goblin rider on its back.
	_goblin(body, Vector3(0, 0.36, -0.04), 0.7)


static func _brute(body: Node3D) -> void:
	# A big goblin in slate armour: broad body, chest plate, helmet, heavy club.
	var torso := CapsuleMesh.new()
	torso.radius = 0.27
	torso.height = 0.8
	Toon.part(body, torso, BRUTE_SKIN, Vector3(0, 0.42, 0))
	Toon.part(body, Toon.box(Vector3(0.5, 0.42, 0.18)), PLATE, Vector3(0, 0.5, 0.16))
	for side: float in [-1.0, 1.0]:
		Toon.part(body, Toon.sphere(0.13), PLATE, Vector3(0.3 * side, 0.68, 0))
	Toon.part(body, Toon.sphere(0.2), BRUTE_SKIN, Vector3(0, 0.95, 0))
	var helm := SphereMesh.new()
	helm.radius = 0.22
	helm.height = 0.22
	helm.is_hemisphere = true
	Toon.part(body, helm, PLATE, Vector3(0, 1.0, 0))
	for side: float in [-1.0, 1.0]:
		var ear := Toon.part(body, Toon.cylinder(0.0, 0.07, 0.28, 6), BRUTE_SKIN,
				Vector3(0.24 * side, 0.97, 0))
		ear.rotation.z = -side * deg_to_rad(70)
	var club := Toon.part(body, Toon.cylinder(0.09, 0.05, 0.6, 6), CLUB, Vector3(0.34, 0.5, 0.1))
	club.rotation.x = deg_to_rad(-30)
