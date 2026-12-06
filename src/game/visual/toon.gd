class_name Toon
extends RefCounted
## Shared look helpers: flat-coloured materials with the bold dark outline the
## brief asks for ("towers stubby and toylike with bold dark outlines").

const OUTLINE_COLOR := Color(0.12, 0.1, 0.1)


## A matte material of [param color]; with [param outline], a second pass draws
## an inverted-hull outline [param outline_width] metres thick.
static func material(color: Color, outline := true, outline_width := 0.045) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.roughness = 0.9
	if outline:
		var hull := StandardMaterial3D.new()
		hull.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
		hull.albedo_color = OUTLINE_COLOR
		hull.cull_mode = BaseMaterial3D.CULL_FRONT
		hull.grow = true
		hull.grow_amount = outline_width
		mat.next_pass = hull
	return mat


## A see-through unshaded material, for previews and rings.
static func ghost(color: Color) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	mat.albedo_color = color
	return mat


## Adds a MeshInstance3D of [param mesh] coloured [param color] under
## [param parent] at [param pos], and returns it.
static func part(parent: Node3D, mesh: Mesh, color: Color, pos := Vector3.ZERO,
		outline := true) -> MeshInstance3D:
	var inst := MeshInstance3D.new()
	inst.mesh = mesh
	inst.material_override = material(color, outline)
	inst.position = pos
	parent.add_child(inst)
	return inst


## A box mesh of [param size].
static func box(size: Vector3) -> BoxMesh:
	var m := BoxMesh.new()
	m.size = size
	return m


## A cylinder (or cone, with [param top] = 0) mesh.
static func cylinder(top: float, bottom: float, height: float, segments := 12) -> CylinderMesh:
	var m := CylinderMesh.new()
	m.top_radius = top
	m.bottom_radius = bottom
	m.height = height
	m.radial_segments = segments
	return m


## A sphere mesh of [param radius].
static func sphere(radius: float) -> SphereMesh:
	var m := SphereMesh.new()
	m.radius = radius
	m.height = radius * 2.0
	m.radial_segments = 16
	m.rings = 8
	return m
