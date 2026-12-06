class_name Goblin
extends Node3D
## A goblin raider: walks the road to the village, wades slowly through the
## ford, dies to arrows (design/game-brief.md, "Features": goblin). Its stats
## are injected by setup() from FordTuning; nothing here is a balance value.

## Emitted once when hp reaches 0.
signal died(goblin: Goblin)
## Emitted once when it reaches the end of the road.
signal leaked(goblin: Goblin)

const SKIN := Color(0.78, 0.3, 0.17)
const TUNIC := Color(0.86, 0.66, 0.2)
## Drawn larger than life so raiders read at the default zoom.
const BODY_SCALE := 1.6

## Metres walked along the road; towers aim at the raider furthest along.
var progress := 0.0
## False once dead or leaked; dead raiders are ignored by towers.
var alive := true
var bounty := 0
var lives_cost := 1

var _hp := 1.0
var _max_hp := 1.0
var _speed := 1.0
var _ford_slow := 1.0
var _frozen_slow := 1.0
var _armor := 0.0
var _chill := Chill.new()
var _curve: Curve3D
var _map: FordMap
var _body: Node3D
var _bar: Node3D
var _bar_fill: MeshInstance3D
var _chill_ring: MeshInstance3D
var _time := 0.0


## Injects the road to walk and the raider's stats.
func setup(curve: Curve3D, map: FordMap, hp: int, speed: float, bounty_gold: int,
		leak_cost: int, ford_slow: float, frozen_slow: float, armor := 0) -> void:
	_armor = float(armor)
	_curve = curve
	_map = map
	_hp = float(hp)
	_max_hp = float(hp)
	_speed = speed
	bounty = bounty_gold
	lives_cost = leak_cost
	_ford_slow = ford_slow
	_frozen_slow = frozen_slow


func _ready() -> void:
	_build_body()
	_build_health_bar()
	_build_chill_ring()
	position = _curve.sample_baked(0.0)


func _process(delta: float) -> void:
	if not alive:
		return
	_time += delta
	_chill.tick(delta)
	_chill_ring.visible = _chill.is_active()
	var wading := _map.is_in_ford(position)
	var mult := _chill.speed_multiplier()
	if wading:
		mult *= _map.ice.wading_multiplier(_ford_slow, _frozen_slow)
	progress += _speed * mult * delta
	var length := _curve.get_baked_length()
	if progress >= length:
		alive = false
		leaked.emit(self)
		queue_free()
		return
	var here := _curve.sample_baked(progress)
	var ahead := _curve.sample_baked(minf(progress + 0.3, length))
	position = here
	var dir := ahead - here
	if dir.length_squared() > 0.0001:
		rotation.y = atan2(dir.x, dir.z)
	# Wading raiders sink into the shallows; walkers bob.
	_body.position.y = (-0.14 if wading else 0.0) + absf(sin(_time * 9.0)) * 0.05


## Slows the raider to [param multiplier] of its speed for [param duration]
## seconds (see Chill: the strongest chill wins).
func chill(multiplier: float, duration: float) -> void:
	if alive:
		_chill.apply(multiplier, duration)


## Deals [param amount] damage, reduced by armour unless the hit
## [param ignores_armor] (see CombatRules); emits [signal died] at 0 hp.
func take_damage(amount: float, ignores_armor := false) -> void:
	if not alive:
		return
	_hp -= CombatRules.damage_after_armor(amount, _armor, ignores_armor)
	_bar.visible = true
	_bar_fill.scale.x = clampf(_hp / _max_hp, 0.0, 1.0)
	if _hp <= 0.0:
		alive = false
		died.emit(self)
		_bar.visible = false
		var tween := create_tween()
		tween.tween_property(self, "scale", Vector3(1.3, 0.05, 1.3), 0.25)
		tween.tween_callback(queue_free)


func _build_body() -> void:
	_body = Node3D.new()
	_body.scale = Vector3.ONE * BODY_SCALE
	add_child(_body)
	var torso := CapsuleMesh.new()
	torso.radius = 0.17
	torso.height = 0.55
	Toon.part(_body, torso, TUNIC, Vector3(0, 0.3, 0))
	Toon.part(_body, Toon.sphere(0.17), SKIN, Vector3(0, 0.7, 0))
	# Sharp ears, the goblin silhouette.
	for side: float in [-1.0, 1.0]:
		var ear := Toon.part(_body, Toon.cylinder(0.0, 0.06, 0.26, 6), SKIN,
				Vector3(0.2 * side, 0.74, 0))
		ear.rotation.z = -side * deg_to_rad(70)
	# A crude club.
	var club := Toon.part(_body, Toon.cylinder(0.05, 0.03, 0.4, 6), Color(0.4, 0.26, 0.14),
			Vector3(0.22, 0.4, 0.08))
	club.rotation.x = deg_to_rad(-30)


func _build_chill_ring() -> void:
	# A pale frost ring at the feet while chilled.
	_chill_ring = MeshInstance3D.new()
	var ring := TorusMesh.new()
	ring.inner_radius = 0.32
	ring.outer_radius = 0.44
	_chill_ring.mesh = ring
	var mat := Toon.ghost(Color(0.5, 0.92, 1.0, 0.75))
	mat.emission_enabled = true
	mat.emission = Color(0.4, 0.85, 1.0)
	_chill_ring.material_override = mat
	_chill_ring.position.y = 0.05
	_chill_ring.scale.y = 0.25
	_chill_ring.visible = false
	add_child(_chill_ring)


func _build_health_bar() -> void:
	_bar = Node3D.new()
	_bar.position = Vector3(0, 1.55, 0)
	_bar.visible = false
	add_child(_bar)
	var back := MeshInstance3D.new()
	var quad := QuadMesh.new()
	quad.size = Vector2(0.55, 0.08)
	back.mesh = quad
	back.material_override = _bar_material(Color(0.1, 0.08, 0.08), 0)
	_bar.add_child(back)
	_bar_fill = MeshInstance3D.new()
	_bar_fill.mesh = quad
	_bar_fill.material_override = _bar_material(Color(0.4, 0.9, 0.3), 1)
	_bar.add_child(_bar_fill)


func _bar_material(color: Color, priority: int) -> StandardMaterial3D:
	var mat := Toon.ghost(color)
	mat.billboard_mode = BaseMaterial3D.BILLBOARD_ENABLED
	mat.no_depth_test = true
	mat.render_priority = priority
	return mat
