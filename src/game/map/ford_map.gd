class_name FordMap
extends Node3D
## The river valley, built from primitives: grass, a river crossing the middle
## with a pale shallow ford, a dirt road from the forest on the left to the
## village on the right, trees and huts (design/game-brief.md, "Look").
## Also answers where towers may be built and where raiders wade.

## Half extents of the buildable ground, in metres (x, z).
const HALF_SIZE := Vector2(15.5, 10.5)
## The river runs north-south between these x values.
const RIVER_X_MIN := -1.6
const RIVER_X_MAX := 1.6
const ROAD_HALF_WIDTH := 0.7

const GRASS := Color(0.44, 0.68, 0.3)
const HILL := Color(0.36, 0.6, 0.27)
const EARTH := Color(0.66, 0.5, 0.3)
const WATER := Color(0.2, 0.5, 0.86)
const FORD := Color(0.62, 0.82, 0.86)
const TRUNK := Color(0.45, 0.3, 0.18)
const LEAVES := Color(0.2, 0.46, 0.22)
const WALL := Color(0.9, 0.82, 0.62)
const THATCH := Color(0.8, 0.6, 0.25)

## The raiders' path, start (forest edge) to end (village), in map space.
var road_curve: Curve3D
## The ford's ice; frost shrines freeze it, wading raiders read it.
var ice := FordIce.new()
## Centre of the ford, where the road crosses the river.
var ford_center := Vector3.ZERO
## Where flyers enter (the left edge, north of the road) and where they aim
## (the end of the road, in the village); they fly straight between the two,
## over the river and clear of the ford.
var fly_start := Vector3(-17.5, 0, -7.5)
var fly_end := Vector3.ZERO

## Static obstacles as [position, radius] pairs: trees and huts.
var _blockers: Array = []
var _ice_sheet: MeshInstance3D
var _ice_mat: StandardMaterial3D


func _process(delta: float) -> void:
	ice.tick(delta)
	# Fade the ice out over its last half second.
	var strength := clampf(ice.time_left() / 0.5, 0.0, 1.0)
	_ice_sheet.visible = strength > 0.0
	_ice_mat.albedo_color.a = 0.85 * strength


## Builds every piece of the map. Call once after adding the node to the tree.
func build() -> void:
	road_curve = _make_road_curve()
	fly_end = road_curve.sample_baked(road_curve.get_baked_length())
	_build_ground()
	_build_river()
	_build_road()
	_build_forest()
	_build_village()
	_build_entrance_marker()


## Returns true when a tower may stand at [param point]: on the ground, off the
## river and road, clear of trees, huts and every node in [param towers].
func can_build_at(point: Vector3, towers: Array, road_clearance: float,
		tower_spacing: float) -> bool:
	if absf(point.x) > HALF_SIZE.x or absf(point.z) > HALF_SIZE.y:
		return false
	if point.x > RIVER_X_MIN - 0.3 and point.x < RIVER_X_MAX + 0.3:
		return false
	if _flat_distance(point, road_curve.get_closest_point(point)) < road_clearance:
		return false
	for blocker: Array in _blockers:
		if _flat_distance(point, blocker[0]) < blocker[1]:
			return false
	for tower: Node in towers:
		if tower is Node3D and _flat_distance(point, (tower as Node3D).position) < tower_spacing:
			return false
	return true


## Returns true when [param point] is in the river, where the road fords it.
func is_in_ford(point: Vector3) -> bool:
	return point.x > RIVER_X_MIN and point.x < RIVER_X_MAX


func _flat_distance(a: Vector3, b: Vector3) -> float:
	return Vector2(a.x - b.x, a.z - b.z).length()


func _make_road_curve() -> Curve3D:
	var points: Array[Vector3] = [
		Vector3(-16.5, 0, -3.5), Vector3(-11.0, 0, -5.0), Vector3(-6.0, 0, -2.0),
		Vector3(-2.5, 0, 0.5), Vector3(2.5, 0, 1.5), Vector3(6.5, 0, 4.0),
		Vector3(11.0, 0, 2.5), Vector3(14.2, 0, 0.0),
	]
	var curve := Curve3D.new()
	curve.bake_interval = 0.2
	for i in points.size():
		var prev := points[maxi(i - 1, 0)]
		var next := points[mini(i + 1, points.size() - 1)]
		var handle := (next - prev) * 0.22
		curve.add_point(points[i], -handle, handle)
	return curve


func _build_ground() -> void:
	Toon.part(self, Toon.box(Vector3(36, 0.4, 26)), GRASS, Vector3(0, -0.2, 0), false)
	# Chunky rounded hills at the edges, clear of the road.
	var hills := [
		[Vector3(-11, 0, 9.5), Vector3(4.5, 1.2, 3.0)],
		[Vector3(8, 0, -10.5), Vector3(5.0, 1.4, 3.0)],
		[Vector3(-3.5, 0, -11), Vector3(3.5, 1.0, 2.5)],
		[Vector3(12.5, 0, 9.5), Vector3(4.0, 1.1, 3.0)],
		[Vector3(4.5, 0, 10.5), Vector3(3.0, 0.8, 2.0)],
	]
	for hill: Array in hills:
		var mound := Toon.part(self, Toon.sphere(1.0), HILL, hill[0], false)
		mound.scale = hill[1]


func _build_river() -> void:
	var width := RIVER_X_MAX - RIVER_X_MIN
	var water := Toon.part(self, Toon.box(Vector3(width, 0.1, 26)), WATER, Vector3(0, -0.02, 0), false)
	water.material_override.roughness = 0.2
	# Darker banks so the river edge reads.
	for x: float in [RIVER_X_MIN, RIVER_X_MAX]:
		Toon.part(self, Toon.box(Vector3(0.25, 0.12, 26)), EARTH.darkened(0.2), Vector3(x, 0.0, 0), false)
	# The ford: a pale shallow crossing where the road meets the river.
	var crossing := road_curve.get_closest_point(Vector3(0, 0, 1))
	ford_center = Vector3(0, 0, crossing.z)
	Toon.part(self, Toon.box(Vector3(width, 0.1, 3.0)), FORD, Vector3(0, 0.01, crossing.z), false)
	# Ripple stripes across the ford.
	for i in 4:
		var z := crossing.z - 1.2 + i * 0.8
		Toon.part(self, Toon.box(Vector3(width * 0.8, 0.02, 0.06)), Color(0.92, 0.97, 1.0),
				Vector3(0, 0.07, z), false)
	_build_ice(width, crossing.z)


func _build_ice(width: float, z: float) -> void:
	# The frozen ford: a pale crackled sheet over the crossing, shown while frozen.
	_ice_sheet = MeshInstance3D.new()
	_ice_sheet.mesh = Toon.box(Vector3(width + 0.2, 0.06, 3.4))
	_ice_mat = Toon.ghost(Color(0.9, 0.97, 1.0, 0.85))
	_ice_sheet.material_override = _ice_mat
	_ice_sheet.position = Vector3(0, 0.1, z)
	_ice_sheet.visible = false
	add_child(_ice_sheet)
	# Crack lines, children of the sheet so they show and hide with it.
	var rng := RandomNumberGenerator.new()
	rng.seed = 11
	for i in 7:
		var crack := MeshInstance3D.new()
		crack.mesh = Toon.box(Vector3(rng.randf_range(0.6, 1.6), 0.02, 0.04))
		crack.material_override = Toon.ghost(Color(0.55, 0.8, 0.95, 0.9))
		crack.position = Vector3(rng.randf_range(-1.0, 1.0), 0.04, rng.randf_range(-1.3, 1.3))
		crack.rotation.y = rng.randf_range(0.0, PI)
		_ice_sheet.add_child(crack)


func _build_road() -> void:
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	st.set_normal(Vector3.UP)
	var length := road_curve.get_baked_length()
	var step := 0.4
	var samples: Array[Vector3] = []
	var d := 0.0
	while d < length:
		samples.append(road_curve.sample_baked(d))
		d += step
	samples.append(road_curve.sample_baked(length))
	for i in samples.size() - 1:
		var a := samples[i]
		var b := samples[i + 1]
		var side_a := _road_side(samples, i)
		var side_b := _road_side(samples, i + 1)
		var y := Vector3(0, 0.03, 0)
		var la := a + side_a + y
		var ra := a - side_a + y
		var lb := b + side_b + y
		var rb := b - side_b + y
		for v: Vector3 in [la, lb, ra, ra, lb, rb]:
			st.add_vertex(v)
	var road := MeshInstance3D.new()
	road.mesh = st.commit()
	var mat := Toon.material(EARTH, false)
	mat.cull_mode = BaseMaterial3D.CULL_DISABLED
	road.material_override = mat
	add_child(road)


func _road_side(samples: Array[Vector3], i: int) -> Vector3:
	var a := samples[maxi(i - 1, 0)]
	var b := samples[mini(i + 1, samples.size() - 1)]
	var tangent := (b - a)
	tangent.y = 0
	return tangent.normalized().cross(Vector3.UP) * ROAD_HALF_WIDTH


func _build_forest() -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = 7
	var placed := 0
	var tries := 0
	while placed < 34 and tries < 600:
		tries += 1
		# Dense on the left (the forest the raiders come from), sparse elsewhere.
		var x := rng.randf_range(-17.5, -9.0) if placed < 22 else rng.randf_range(-17.5, 17.5)
		var z := rng.randf_range(-12.0, 12.0)
		var p := Vector3(x, 0, z)
		if p.x > RIVER_X_MIN - 0.8 and p.x < RIVER_X_MAX + 0.8:
			continue
		if _flat_distance(p, road_curve.get_closest_point(p)) < 1.8:
			continue
		if p.x > 10.5 and absf(p.z) < 5.0:
			continue  # leave the village clear
		_add_tree(p, rng.randf_range(0.8, 1.25))
		placed += 1


func _add_tree(p: Vector3, size: float) -> void:
	var tree := Node3D.new()
	tree.position = p
	tree.scale = Vector3.ONE * size
	add_child(tree)
	Toon.part(tree, Toon.cylinder(0.12, 0.15, 0.6, 8), TRUNK, Vector3(0, 0.3, 0))
	Toon.part(tree, Toon.cylinder(0.0, 0.6, 1.2, 10), LEAVES, Vector3(0, 1.05, 0))
	Toon.part(tree, Toon.cylinder(0.0, 0.45, 0.9, 10), LEAVES.lightened(0.1), Vector3(0, 1.55, 0))
	_blockers.append([p, 0.8 * size])


func _build_village() -> void:
	var huts: Array[Vector3] = [
		Vector3(14.0, 0, -2.6), Vector3(15.6, 0, 1.4), Vector3(12.6, 0, 3.0),
		Vector3(16.0, 0, -1.0),
	]
	for p in huts:
		var hut := Node3D.new()
		hut.position = p
		hut.rotation.y = p.x * 0.7
		add_child(hut)
		Toon.part(hut, Toon.box(Vector3(1.3, 0.8, 1.1)), WALL, Vector3(0, 0.4, 0))
		var roof := PrismMesh.new()
		roof.size = Vector3(1.6, 0.8, 1.3)
		Toon.part(hut, roof, THATCH, Vector3(0, 1.2, 0))
		Toon.part(hut, Toon.box(Vector3(0.3, 0.45, 0.05)), TRUNK, Vector3(0, 0.23, 0.56))
		_blockers.append([p, 1.2])
	# Gate posts where the road enters the village.
	var gate := road_curve.sample_baked(road_curve.get_baked_length() - 1.2)
	for dz: float in [-1.0, 1.0]:
		Toon.part(self, Toon.cylinder(0.1, 0.12, 1.2, 8), TRUNK, gate + Vector3(0, 0.6, dz))


func _build_entrance_marker() -> void:
	# The glowing marker at the forest edge where raiders appear.
	var start := road_curve.sample_baked(1.0)
	var ring := TorusMesh.new()
	ring.inner_radius = 0.55
	ring.outer_radius = 0.75
	var glow := StandardMaterial3D.new()
	glow.albedo_color = Color(1.0, 0.55, 0.15)
	glow.emission_enabled = true
	glow.emission = Color(1.0, 0.5, 0.1)
	glow.emission_energy_multiplier = 1.5
	var marker := MeshInstance3D.new()
	marker.mesh = ring
	marker.material_override = glow
	marker.position = start + Vector3(0, 0.08, 0)
	marker.scale = Vector3(1, 0.3, 1)
	add_child(marker)
