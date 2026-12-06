class_name TowerPlacer
extends Node3D
## Places towers with the mouse: while active, a ghost of the chosen tower, its
## range ring and its price follow the pointer over the ground; left-click
## places it if the spot is open and affordable, right-click or Esc cancels
## (design/game-brief.md, "Features": range circle and price preview, snap-and-
## thud placement).

## Emitted after a tower is placed and paid for.
signal placed(tower: Node3D)

## The towers the player can build.
enum Kind { ARCHER, STONE, FROST }

const OK_COLOR := Color(0.85, 1.0, 0.85, 0.28)
const BAD_COLOR := Color(1.0, 0.3, 0.25, 0.32)

## True while the player is choosing where to place a tower.
var active := false
## The tower being placed.
var kind := Kind.ARCHER

var _camera: Camera3D
var _map: FordMap
var _tuning: FordTuning
var _purse: GoldPurse
var _towers: Node3D
var _raiders: Node3D
var _effects: Node3D
var _disc: MeshInstance3D
var _rim: MeshInstance3D
var _disc_mat: StandardMaterial3D
var _models := {}
var _price: Label3D
var _spot := Vector3.ZERO


## Injects everything placement needs.
func setup(camera: Camera3D, map: FordMap, tuning: FordTuning, purse: GoldPurse,
		towers: Node3D, raiders: Node3D, effects: Node3D) -> void:
	_camera = camera
	_map = map
	_tuning = tuning
	_purse = purse
	_towers = towers
	_raiders = raiders
	_effects = effects


func _ready() -> void:
	visible = false
	# A unit-radius disc and rim, scaled to the chosen tower's range.
	_disc = MeshInstance3D.new()
	_disc.mesh = Toon.cylinder(1.0, 1.0, 0.02, 48)
	_disc_mat = Toon.ghost(OK_COLOR)
	_disc.material_override = _disc_mat
	_disc.position.y = 0.06
	add_child(_disc)
	_rim = MeshInstance3D.new()
	var torus := TorusMesh.new()
	torus.inner_radius = 0.985
	torus.outer_radius = 1.0
	torus.ring_segments = 8
	torus.rings = 64
	_rim.mesh = torus
	_rim.material_override = Toon.ghost(Color(1, 1, 1, 0.8))
	_rim.position.y = 0.07
	add_child(_rim)
	var archer := Node3D.new()
	add_child(archer)
	ArcherTower.build_model(archer)
	var stone := Node3D.new()
	add_child(stone)
	StoneThrower.build_model(stone)
	var frost := Node3D.new()
	add_child(frost)
	FrostShrine.build_model(frost)
	_models = { Kind.ARCHER: archer, Kind.STONE: stone, Kind.FROST: frost }
	_price = Label3D.new()
	_price.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	_price.no_depth_test = true
	_price.font_size = 64
	_price.outline_size = 16
	_price.pixel_size = 0.014
	_price.position = Vector3(0, 3.0, 0)
	add_child(_price)


## Gold cost of a tower of [param tower_kind].
func cost_of(tower_kind: Kind) -> int:
	match tower_kind:
		Kind.STONE:
			return _tuning.stone_cost
		Kind.FROST:
			return _tuning.frost_cost
	return _tuning.archer_cost


## Range in metres of a tower of [param tower_kind].
func range_of(tower_kind: Kind) -> float:
	match tower_kind:
		Kind.STONE:
			return _tuning.stone_range
		Kind.FROST:
			return _tuning.frost_range
	return _tuning.archer_range


## Starts choosing a spot for a new tower of [param tower_kind].
func begin(tower_kind: Kind) -> void:
	kind = tower_kind
	active = true
	visible = true
	for k: Kind in _models:
		(_models[k] as Node3D).visible = k == kind
	var r := range_of(kind)
	_disc.scale = Vector3(r, 1, r)
	_rim.scale = Vector3(r, 0.2 / r, r)
	_price.text = "%dg" % cost_of(kind)
	_refresh()


## Stops choosing without placing.
func cancel() -> void:
	active = false
	visible = false


## Moves the preview to [param point] on the ground (used by the mouse and by
## the demo run).
func preview_at(point: Vector3) -> void:
	_spot = Vector3(point.x, 0, point.z)
	position = _spot
	_refresh()


## Places and pays for a tower of [param tower_kind] at [param point] if the
## spot is open and the gold is there. Returns true when a tower was placed.
func place_at(point: Vector3, tower_kind: Kind) -> bool:
	var spot := Vector3(point.x, 0, point.z)
	if not _can_place(spot) or not _purse.spend(cost_of(tower_kind)):
		return false
	var tower: Node3D
	match tower_kind:
		Kind.STONE:
			var thrower := StoneThrower.new()
			thrower.setup(_tuning.stone_range, _tuning.stone_interval, _tuning.stone_damage,
					_tuning.stone_splash, _tuning.stone_flight, _raiders, _effects)
			tower = thrower
		Kind.FROST:
			var shrine := FrostShrine.new()
			shrine.setup(_tuning.frost_range, _tuning.frost_interval, _tuning.frost_damage,
					_tuning.frost_slow, _tuning.frost_slow_time, _tuning.freeze_time,
					_tuning.freeze_reach, _map, _raiders, _effects)
			tower = shrine
		_:
			var archer := ArcherTower.new()
			archer.setup(_tuning.archer_range, _tuning.archer_interval, _tuning.archer_damage,
					_tuning.arrow_speed, _raiders, _effects)
			tower = archer
	_towers.add_child(tower)
	tower.position = spot
	TowerKit.play_drop(tower)
	placed.emit(tower)
	return true


func _unhandled_input(event: InputEvent) -> void:
	if not active:
		return
	if event is InputEventMouseMotion:
		var ground: Variant = _ground_point((event as InputEventMouseMotion).position)
		if ground != null:
			preview_at(ground)
	elif event is InputEventMouseButton and (event as InputEventMouseButton).pressed:
		var button := (event as InputEventMouseButton).button_index
		if button == MOUSE_BUTTON_LEFT:
			var ground: Variant = _ground_point((event as InputEventMouseButton).position)
			if ground != null and place_at(ground, kind):
				cancel()
			get_viewport().set_input_as_handled()
		elif button == MOUSE_BUTTON_RIGHT:
			cancel()
			get_viewport().set_input_as_handled()
	elif event is InputEventKey and (event as InputEventKey).pressed \
			and (event as InputEventKey).keycode == KEY_ESCAPE:
		cancel()
		get_viewport().set_input_as_handled()


func _ground_point(screen: Vector2) -> Variant:
	var origin := _camera.project_ray_origin(screen)
	var direction := _camera.project_ray_normal(screen)
	return Plane(Vector3.UP, 0.0).intersects_ray(origin, direction)


func _can_place(spot: Vector3) -> bool:
	return _map.can_build_at(spot, _towers.get_children(), _tuning.road_clearance,
			_tuning.tower_spacing)


func _refresh() -> void:
	var affordable := _purse.can_afford(cost_of(kind))
	_disc_mat.albedo_color = OK_COLOR if _can_place(_spot) and affordable else BAD_COLOR
	_price.modulate = Color(1, 0.9, 0.4) if affordable else Color(1, 0.4, 0.35)
