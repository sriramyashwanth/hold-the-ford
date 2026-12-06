class_name StoneThrower
extends Node3D
## The stone-thrower: slow, lobbed stones that blast every ground raider in a
## radius and ignore armour (design/game-brief.md, "Features": stone-thrower).
## Its stats are injected by setup() from FordTuning.

const STONE := Color(0.5, 0.52, 0.58)
const WOOD := Color(0.72, 0.5, 0.28)
## Drawn a little larger than the archer so the squat frame reads.
const MODEL_SCALE := 1.3
const ROCK := Color(0.52, 0.5, 0.48)
const BANNER := Color(0.2, 0.42, 0.92)

var _range := 1.0
var _interval := 1.0
var _damage := 1.0
var _splash := 1.0
var _flight := 1.0
var _raiders: Node
var _effects: Node
var _cooldown := 0.0
var _arm: Node3D


## Injects the tower's stats and the nodes holding raiders and stones.
func setup(range_m: float, interval: float, damage: float, splash: float, flight: float,
		raiders: Node, effects: Node) -> void:
	_range = range_m
	_interval = interval
	_damage = damage
	_splash = splash
	_flight = flight
	_raiders = raiders
	_effects = effects


func _ready() -> void:
	_arm = build_model(self)


func _process(delta: float) -> void:
	_cooldown -= delta
	if _cooldown > 0.0:
		return
	# Ground only: a lobbed stone cannot reach a flyer.
	var target := TowerKit.pick_furthest(_raiders, global_position, _range, false)
	if target == null:
		return
	# Aim at where the target is now: it may have moved on when the stone lands.
	var stone := Stone.new()
	stone.setup(global_position + Vector3(0, 1.9, 0), target.global_position, _flight,
			_damage, _splash, _raiders)
	_effects.add_child(stone)
	_cooldown = _interval
	_swing_arm(target.global_position)


## Plays the drop-and-thud landing when the tower is placed.
func drop() -> void:
	TowerKit.play_drop(self)


## Builds the tower's look under [param root] and returns the throwing arm;
## the placement ghost reuses it.
static func build_model(root: Node3D) -> Node3D:
	var parent := Node3D.new()
	parent.scale = Vector3.ONE * MODEL_SCALE
	root.add_child(parent)
	Toon.part(parent, Toon.cylinder(0.55, 0.62, 0.45, 10), STONE, Vector3(0, 0.22, 0))
	for side: float in [-1.0, 1.0]:
		Toon.part(parent, Toon.box(Vector3(0.12, 0.8, 0.12)), WOOD, Vector3(0.3 * side, 0.85, 0))
	Toon.part(parent, Toon.box(Vector3(0.72, 0.1, 0.1)), WOOD, Vector3(0, 1.2, 0))
	var arm := Node3D.new()
	arm.position = Vector3(0, 1.2, 0)
	arm.rotation.x = deg_to_rad(35)
	parent.add_child(arm)
	Toon.part(arm, Toon.box(Vector3(0.09, 0.09, 1.2)), WOOD, Vector3(0, 0, 0.35))
	Toon.part(arm, Toon.cylinder(0.2, 0.13, 0.15, 8), WOOD, Vector3(0, 0.08, 0.9))
	Toon.part(arm, Toon.sphere(0.15), ROCK, Vector3(0, 0.2, 0.9))
	Toon.part(parent, Toon.cylinder(0.025, 0.025, 0.7, 6), WOOD, Vector3(0.42, 1.05, 0.3), false)
	Toon.part(parent, Toon.box(Vector3(0.03, 0.22, 0.3)), BANNER, Vector3(0.42, 1.3, 0.46))
	return arm


func _swing_arm(toward: Vector3) -> void:
	var to := toward - global_position
	rotation.y = atan2(-to.x, -to.z)
	var tween := create_tween()
	tween.tween_property(_arm, "rotation:x", deg_to_rad(-110), 0.14)
	tween.tween_property(_arm, "rotation:x", deg_to_rad(35), 0.6)
