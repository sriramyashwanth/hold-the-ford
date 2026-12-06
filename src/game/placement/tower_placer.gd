class_name TowerPlacer
extends Node3D
## Places archer towers with the mouse: while active, a ghost tower, its range
## ring and its price follow the pointer over the ground; left-click places it
## if the spot is open and affordable, right-click or Esc cancels
## (design/game-brief.md, "Features": range circle and price preview, snap-and-
## thud placement).

## Emitted after a tower is placed and paid for.
signal placed(tower: ArcherTower)

const OK_COLOR := Color(0.85, 1.0, 0.85, 0.28)
const BAD_COLOR := Color(1.0, 0.3, 0.25, 0.32)

## True while the player is choosing where to place a tower.
var active := false

var _camera: Camera3D
var _map: FordMap
var _tuning: FordTuning
var _purse: GoldPurse
var _towers: Node3D
var _raiders: Node3D
var _effects: Node3D
var _disc_mat: StandardMaterial3D
var _price: Label3D
var _spot := Vector3.ZERO
var _spot_ok := false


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
	var disc := MeshInstance3D.new()
	disc.mesh = Toon.cylinder(_tuning.archer_range, _tuning.archer_range, 0.02, 48)
	_disc_mat = Toon.ghost(OK_COLOR)
	disc.material_override = _disc_mat
	disc.position.y = 0.06
	add_child(disc)
	var rim := MeshInstance3D.new()
	var torus := TorusMesh.new()
	torus.inner_radius = _tuning.archer_range - 0.05
	torus.outer_radius = _tuning.archer_range
	torus.ring_segments = 8
	torus.rings = 64
	rim.mesh = torus
	rim.material_override = Toon.ghost(Color(1, 1, 1, 0.8))
	rim.position.y = 0.07
	rim.scale.y = 0.2
	add_child(rim)
	var model := Node3D.new()
	add_child(model)
	ArcherTower.build_model(model)
	_price = Label3D.new()
	_price.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	_price.no_depth_test = true
	_price.font_size = 64
	_price.outline_size = 16
	_price.pixel_size = 0.014
	_price.position = Vector3(0, 3.0, 0)
	add_child(_price)


## Starts choosing a spot for a new archer tower.
func begin() -> void:
	active = true
	visible = true
	_price.text = "%dg" % _tuning.archer_cost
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


## Places and pays for a tower at [param point] if the spot is open and the
## gold is there. Returns true when a tower was placed.
func place_at(point: Vector3) -> bool:
	var spot := Vector3(point.x, 0, point.z)
	if not _can_place(spot) or not _purse.spend(_tuning.archer_cost):
		return false
	var tower := ArcherTower.new()
	tower.setup(_tuning.archer_range, _tuning.archer_interval, _tuning.archer_damage,
			_tuning.arrow_speed, _raiders, _effects)
	_towers.add_child(tower)
	tower.position = spot
	tower.drop()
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
			if ground != null and place_at(ground):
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
	_spot_ok = _can_place(_spot) and _purse.can_afford(_tuning.archer_cost)
	_disc_mat.albedo_color = OK_COLOR if _spot_ok else BAD_COLOR
	_price.modulate = Color(1, 0.9, 0.4) if _purse.can_afford(_tuning.archer_cost) \
			else Color(1, 0.4, 0.35)
