class_name Arrow
extends Node3D
## An arrow flying from an archer tower to a raider. Follows the target and
## deals its damage on arrival; if the target dies first it flies to where the
## target was and vanishes.

var _target: Raider
var _damage := 0.0
var _speed := 1.0
var _aim := Vector3.ZERO


## Injects the target, the damage dealt on hit and the flight speed (m/s).
func setup(target: Raider, damage: float, speed: float) -> void:
	_target = target
	_damage = damage
	_speed = speed
	_aim = target.global_position + Vector3(0, 0.45, 0)


func _ready() -> void:
	Toon.part(self, Toon.box(Vector3(0.035, 0.035, 0.5)), Color(0.5, 0.36, 0.2), Vector3.ZERO, false)
	Toon.part(self, Toon.box(Vector3(0.07, 0.07, 0.1)), Color(0.85, 0.85, 0.9),
			Vector3(0, 0, -0.27), false)


func _process(delta: float) -> void:
	if is_instance_valid(_target) and _target.alive:
		_aim = _target.global_position + Vector3(0, 0.45, 0)
	var to_aim := _aim - global_position
	var step := _speed * delta
	if to_aim.length() <= step:
		if is_instance_valid(_target) and _target.alive:
			_target.take_damage(_damage)
		queue_free()
		return
	global_position += to_aim.normalized() * step
	if to_aim.length() > 0.05:
		look_at(_aim, Vector3.UP)
