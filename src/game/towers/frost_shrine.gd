class_name FrostShrine
extends Node3D
## The frost shrine: a pulse that chills and lightly hurts every raider in
## range, and freezes the ford when the shrine stands near it
## (design/game-brief.md, "Features": frost shrine; "Hooks": freeze the ford
## to make it the killing ground). Its stats are injected by setup() from
## FordTuning.

const SLATE := Color(0.46, 0.5, 0.58)
const STONE := Color(0.62, 0.65, 0.72)
const FROST := Color(0.5, 0.91, 1.0)
const BANNER := Color(0.2, 0.42, 0.92)

var _range := 1.0
var _interval := 1.0
var _damage := 1.0
var _slow := 1.0
var _slow_time := 1.0
var _freeze_time := 0.0
var _reach := 0.0
var _map: FordMap
var _raiders: Node
var _effects: Node
var _cooldown := 0.0
var _crystal: Node3D
var _time := 0.0


## Injects the shrine's stats, the map (for the ford), and the nodes holding
## raiders and effects. [param freeze_reach] is how far past its range the
## shrine still reaches the ford's centre.
func setup(range_m: float, interval: float, damage: float, slow: float, slow_time: float,
		freeze_time: float, freeze_reach: float, map: FordMap, raiders: Node,
		effects: Node) -> void:
	_range = range_m
	_interval = interval
	_damage = damage
	_slow = slow
	_slow_time = slow_time
	_freeze_time = freeze_time
	_map = map
	_raiders = raiders
	_effects = effects
	_reach = freeze_reach


func _ready() -> void:
	_crystal = build_model(self)


func _process(delta: float) -> void:
	_time += delta
	_crystal.position.y = 1.55 + sin(_time * 2.0) * 0.08
	_crystal.rotation.y += delta * 1.2
	_cooldown -= delta
	if _cooldown > 0.0:
		return
	var targets := TowerKit.all_in_range(_raiders, global_position, _range)
	if targets.is_empty():
		return
	_cooldown = _interval
	for raider in targets:
		raider.chill(_slow, _slow_time)
		raider.take_damage(_damage)
	if CombatRules.in_blast(global_position, _range + _reach, _map.ford_center):
		_map.ice.freeze(_freeze_time)
	_pulse_ring()


## Plays the drop-and-thud landing when the tower is placed.
func drop() -> void:
	TowerKit.play_drop(self)


## Builds the shrine's look under [param root] and returns the floating
## crystal; the placement ghost reuses it.
static func build_model(root: Node3D) -> Node3D:
	Toon.part(root, Toon.cylinder(0.55, 0.62, 0.3, 8), SLATE, Vector3(0, 0.15, 0))
	Toon.part(root, Toon.cylinder(0.42, 0.48, 0.2, 8), STONE, Vector3(0, 0.4, 0))
	for i in 3:
		var angle := TAU * i / 3.0
		Toon.part(root, Toon.box(Vector3(0.14, 0.75, 0.14)), SLATE,
				Vector3(cos(angle) * 0.32, 0.85, sin(angle) * 0.32))
	# A four-sided sphere is an octahedron: the frost crystal.
	var gem := SphereMesh.new()
	gem.radius = 0.22
	gem.height = 0.6
	gem.radial_segments = 4
	gem.rings = 2
	var crystal := MeshInstance3D.new()
	crystal.mesh = gem
	var mat := Toon.material(FROST)
	mat.emission_enabled = true
	mat.emission = Color(0.35, 0.85, 1.0)
	mat.emission_energy_multiplier = 0.8
	crystal.material_override = mat
	crystal.position = Vector3(0, 1.55, 0)
	root.add_child(crystal)
	Toon.part(root, Toon.cylinder(0.025, 0.025, 0.6, 6), STONE, Vector3(0.5, 0.6, 0.0), false)
	Toon.part(root, Toon.box(Vector3(0.03, 0.22, 0.3)), BANNER, Vector3(0.5, 0.8, 0.16))
	return crystal


func _pulse_ring() -> void:
	var ring := MeshInstance3D.new()
	var torus := TorusMesh.new()
	torus.inner_radius = 0.92
	torus.outer_radius = 1.0
	torus.rings = 48
	ring.mesh = torus
	var mat := Toon.ghost(Color(0.6, 0.95, 1.0, 0.9))
	ring.material_override = mat
	_effects.add_child(ring)
	ring.global_position = global_position + Vector3(0, 0.12, 0)
	ring.scale = Vector3(0.3, 0.3, 0.3)
	var tween := ring.create_tween().set_parallel()
	tween.tween_property(ring, "scale", Vector3(_range, 0.3, _range), 0.45)
	tween.tween_property(mat, "albedo_color:a", 0.0, 0.6)
	tween.chain().tween_callback(ring.queue_free)
