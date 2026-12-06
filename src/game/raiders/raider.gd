class_name Raider
extends Node3D
## A raider of any kind: walks the road to the village, wades slowly through
## the ford, can be chilled, and dies to towers (design/game-brief.md,
## "Features": raider kinds). Its kind picks its look (RaiderModels); its
## stats are injected by setup() from FordTuning; nothing here is a balance
## value.

## Emitted once when hp reaches 0.
signal died(raider: Raider)
## Emitted once when it reaches the end of the road.
signal leaked(raider: Raider)

## The raider kind: "goblin", "wolf", "brute", "bat", "shaman" or "troll".
var kind := "goblin"
## Metres travelled along its route (the road, or the flight line).
var progress := 0.0
## False once dead or leaked; dead raiders are ignored by towers.
var alive := true
var bounty := 0
var lives_cost := 1
## True for flyers: they skip the road and ford, and stones cannot hit them.
var flying := false
## The shaman's ward radius in metres; 0 for every other kind.
var aura := 0.0
## True while inside another shaman's ward (set by the game each frame).
var warded := false:
	set(value):
		warded = value
		if _ward_ring:
			_ward_ring.visible = value and alive

var _hp := 1.0
var _ward_multiplier := 1.0
var _fly_height := 0.0
var _ward_ring: MeshInstance3D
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
var _gait := 9.0


## Injects the raider's kind, its [param stats] (see FordTuning.raider_stats),
## the road to walk, the ford's wading multipliers and the wave's
## [param hp_multiplier].
func setup(raider_kind: String, stats: Dictionary, curve: Curve3D, map: FordMap,
		ford_slow: float, frozen_slow: float, hp_multiplier := 1.0) -> void:
	kind = raider_kind
	_curve = curve
	_map = map
	_hp = roundf(float(stats.get("hp", 1)) * hp_multiplier)
	_max_hp = _hp
	_armor = float(stats.get("armor", 0))
	_speed = float(stats.get("speed", 1.0))
	bounty = int(stats.get("bounty", 0))
	lives_cost = int(stats.get("lives_cost", 1))
	_ward_multiplier = float(stats.get("ward_multiplier", 1.0))
	flying = bool(stats.get("flying", false))
	_fly_height = float(stats.get("fly_height", 0.0))
	aura = float(stats.get("aura", 0.0))
	_ford_slow = ford_slow
	_frozen_slow = frozen_slow


func _ready() -> void:
	_body = Node3D.new()
	add_child(_body)
	var look := RaiderModels.build(kind, _body)
	_gait = look["gait"]
	_build_health_bar(look["bar_height"], look["bar_width"])
	_chill_ring = _foot_ring(look["ring_radius"], Color(0.5, 0.92, 1.0, 0.75))
	_ward_ring = _foot_ring(look["ring_radius"] + 0.1, Color(1.0, 0.82, 0.3, 0.8))
	if aura > 0.0:
		_build_aura()
	position = _route_point(0.0)


func _process(delta: float) -> void:
	if not alive:
		return
	_time += delta
	_chill.tick(delta)
	_chill_ring.visible = _chill.is_active()
	var wading := not flying and _map.is_in_ford(position)
	var mult := _chill.speed_multiplier()
	if wading:
		mult *= _map.ice.wading_multiplier(_ford_slow, _frozen_slow)
	progress += _speed * mult * delta
	var length := route_length()
	if progress >= length:
		alive = false
		leaked.emit(self)
		queue_free()
		return
	var here := _route_point(progress)
	var ahead := _route_point(minf(progress + 0.3, length))
	position = here
	var dir := ahead - here
	if dir.length_squared() > 0.0001:
		rotation.y = atan2(dir.x, dir.z)
	if flying:
		# Flyers drift up and down; their wings beat in the model.
		position.y += sin(_time * 1.3) * 0.25
		RaiderModels.flap(_body, _time)
	else:
		# Wading raiders sink into the shallows; walkers bob in step.
		_body.position.y = (-0.14 if wading else 0.0) + absf(sin(_time * _gait)) * 0.05


## Length in metres of this raider's route: the road, or the flight line.
func route_length() -> float:
	if flying:
		return _map.fly_start.distance_to(_map.fly_end)
	return _curve.get_baked_length()


## How far along its route the raider is, from 0 (start) to 1 (the village).
## Towers compare this, so a flyer and a walker are judged fairly.
func progress_ratio() -> float:
	return progress / maxf(route_length(), 0.001)


func _route_point(distance: float) -> Vector3:
	if flying:
		var t := distance / maxf(route_length(), 0.001)
		var p := _map.fly_start.lerp(_map.fly_end, t)
		p.y = _fly_height
		return p
	return _curve.sample_baked(distance)


## Slows the raider to [param multiplier] of its speed for [param duration]
## seconds (see Chill: the strongest chill wins).
func chill(multiplier: float, duration: float) -> void:
	if alive:
		_chill.apply(multiplier, duration)


## Deals [param amount] damage: halved-or-so inside a shaman's ward, then
## reduced by armour unless the hit [param ignores_armor] (see
## CombatRules.hit_damage); emits [signal died] at 0 hp.
func take_damage(amount: float, ignores_armor := false) -> void:
	if not alive:
		return
	_hp -= CombatRules.hit_damage(amount, _armor, ignores_armor, warded, _ward_multiplier)
	_bar.visible = true
	_bar_fill.scale.x = clampf(_hp / _max_hp, 0.0, 1.0)
	if _hp <= 0.0:
		alive = false
		warded = false
		died.emit(self)
		_bar.visible = false
		var tween := create_tween()
		tween.tween_property(self, "scale", Vector3(1.3, 0.05, 1.3), 0.25)
		tween.tween_callback(queue_free)


func _foot_ring(radius: float, color: Color) -> MeshInstance3D:
	# A thin ring at the feet: frost-cyan while chilled, gold while warded.
	var ring_node := MeshInstance3D.new()
	var ring := TorusMesh.new()
	ring.inner_radius = radius - 0.12
	ring.outer_radius = radius
	ring_node.mesh = ring
	ring_node.material_override = Toon.ghost(color)
	ring_node.position.y = 0.05
	ring_node.scale.y = 0.25
	ring_node.visible = false
	add_child(ring_node)
	return ring_node


func _build_aura() -> void:
	# The shaman's ward: a dashed gold circle on the ground, the ward's size.
	var dashes := 18
	for i in dashes:
		var angle := TAU * i / dashes
		var dash := MeshInstance3D.new()
		dash.mesh = Toon.box(Vector3(0.05, 0.02, aura * TAU / dashes * 0.55))
		dash.material_override = Toon.ghost(Color(1.0, 0.82, 0.35, 0.8))
		dash.position = Vector3(cos(angle) * aura, 0.06, sin(angle) * aura)
		dash.rotation.y = -angle
		add_child(dash)


func _build_health_bar(height: float, width: float) -> void:
	_bar = Node3D.new()
	_bar.position = Vector3(0, height, 0)
	_bar.visible = false
	add_child(_bar)
	var back := MeshInstance3D.new()
	var quad := QuadMesh.new()
	quad.size = Vector2(width, 0.08 * width / 0.55)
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
