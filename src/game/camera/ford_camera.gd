class_name FordCamera
extends Node3D
## The angled top-down camera (design/game-brief.md: about 50 degrees, with pan
## and zoom). This node is the ground point the camera looks at; WASD or the
## arrow keys and right-drag move it, the mouse wheel zooms.

## The camera itself, for picking the ground under the mouse.
var camera: Camera3D

var _tuning: FordTuning
var _bounds := Rect2()
var _distance := 1.0


## Injects the camera settings and the ground rectangle (x, z) the look point
## stays inside.
func setup(tuning: FordTuning, bounds: Rect2) -> void:
	_tuning = tuning
	_bounds = bounds
	_distance = lerpf(tuning.zoom_min, tuning.zoom_max, 0.85)


func _ready() -> void:
	camera = Camera3D.new()
	camera.fov = 40.0
	add_child(camera)
	camera.current = true
	_apply()


func _process(delta: float) -> void:
	var move := Vector2.ZERO
	if Input.is_key_pressed(KEY_A) or Input.is_key_pressed(KEY_LEFT):
		move.x -= 1
	if Input.is_key_pressed(KEY_D) or Input.is_key_pressed(KEY_RIGHT):
		move.x += 1
	if Input.is_key_pressed(KEY_W) or Input.is_key_pressed(KEY_UP):
		move.y -= 1
	if Input.is_key_pressed(KEY_S) or Input.is_key_pressed(KEY_DOWN):
		move.y += 1
	if move != Vector2.ZERO:
		_pan(move.normalized() * _tuning.pan_speed * delta)


func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and (event as InputEventMouseButton).pressed:
		var button := (event as InputEventMouseButton).button_index
		if button == MOUSE_BUTTON_WHEEL_UP:
			_zoom(-1.5)
		elif button == MOUSE_BUTTON_WHEEL_DOWN:
			_zoom(1.5)
	elif event is InputEventMouseMotion:
		var motion := event as InputEventMouseMotion
		if motion.button_mask & (MOUSE_BUTTON_MASK_RIGHT | MOUSE_BUTTON_MASK_MIDDLE):
			_pan(-motion.relative * _distance * 0.0016)


func _pan(by: Vector2) -> void:
	position.x = clampf(position.x + by.x, _bounds.position.x, _bounds.end.x)
	position.z = clampf(position.z + by.y, _bounds.position.y, _bounds.end.y)


func _zoom(by: float) -> void:
	_distance = clampf(_distance + by, _tuning.zoom_min, _tuning.zoom_max)
	_apply()


func _apply() -> void:
	var pitch := deg_to_rad(_tuning.camera_pitch)
	camera.position = Vector3(0, sin(pitch) * _distance, cos(pitch) * _distance)
	camera.rotation = Vector3(-pitch, 0, 0)
