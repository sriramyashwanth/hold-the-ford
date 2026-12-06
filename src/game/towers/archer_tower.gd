class_name ArcherTower
extends Node3D
## The archer tower: fast single-target shots at the raider furthest along the
## road within range (design/game-brief.md, "Features": archer). Its stats are
## injected by setup() from FordTuning.

const STONE := Color(0.5, 0.52, 0.58)
const WOOD := Color(0.62, 0.43, 0.25)
const ROOF := Color(0.3, 0.34, 0.42)
const BANNER := Color(0.2, 0.42, 0.92)

var _range := 1.0
var _interval := 1.0
var _damage := 1.0
var _arrow_speed := 1.0
var _raiders: Node
var _effects: Node
var _cooldown := 0.0


## Injects the tower's stats and the nodes holding raiders and arrows.
func setup(range_m: float, interval: float, damage: float, arrow_speed: float,
		raiders: Node, effects: Node) -> void:
	_range = range_m
	_interval = interval
	_damage = damage
	_arrow_speed = arrow_speed
	_raiders = raiders
	_effects = effects


func _ready() -> void:
	build_model(self)


func _process(delta: float) -> void:
	_cooldown -= delta
	if _cooldown > 0.0:
		return
	var target := _pick_target()
	if target == null:
		return
	var arrow := Arrow.new()
	arrow.setup(target, _damage, _arrow_speed)
	_effects.add_child(arrow)
	arrow.global_position = global_position + Vector3(0, 1.55, 0)
	_cooldown = _interval


## Plays the drop-and-thud landing when the tower is placed.
func drop() -> void:
	position.y = 1.4
	scale = Vector3(0.85, 1.2, 0.85)
	var tween := create_tween().set_parallel()
	tween.tween_property(self, "position:y", 0.0, 0.22).set_ease(Tween.EASE_IN)
	tween.tween_property(self, "scale", Vector3.ONE, 0.35).set_delay(0.22) \
			.set_trans(Tween.TRANS_BOUNCE).set_ease(Tween.EASE_OUT)


## Builds the tower's look under [param parent]; the placement ghost reuses it.
static func build_model(parent: Node3D) -> void:
	Toon.part(parent, Toon.cylinder(0.48, 0.58, 0.5, 10), STONE, Vector3(0, 0.25, 0))
	Toon.part(parent, Toon.box(Vector3(0.72, 0.8, 0.72)), WOOD, Vector3(0, 0.9, 0))
	Toon.part(parent, Toon.cylinder(0.0, 0.62, 0.55, 4), ROOF, Vector3(0, 1.58, 0))
	Toon.part(parent, Toon.cylinder(0.025, 0.025, 0.6, 6), WOOD, Vector3(0, 2.05, 0), false)
	Toon.part(parent, Toon.box(Vector3(0.03, 0.22, 0.3)), BANNER, Vector3(0, 2.2, 0.16))


func _pick_target() -> Goblin:
	var best: Goblin = null
	for child: Node in _raiders.get_children():
		var raider := child as Goblin
		if raider == null or not raider.alive:
			continue
		var offset := raider.global_position - global_position
		if Vector2(offset.x, offset.z).length() > _range:
			continue
		if best == null or raider.progress > best.progress:
			best = raider
	return best
