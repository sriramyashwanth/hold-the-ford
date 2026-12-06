class_name Stone
extends Node3D
## A thrown stone: arcs to a fixed spot on the ground, then every ground raider
## within the blast radius takes full damage, ignoring armour (design/game-brief.md,
## "Features": stone-thrower). It lands where its target was when thrown, so a
## fast raider can outrun it.

const ROCK := Color(0.52, 0.5, 0.48)
const DUST := Color(0.85, 0.75, 0.55, 0.55)
## Peak height of the arc above the straight line, in metres.
const ARC_HEIGHT := 2.2

var _from := Vector3.ZERO
var _to := Vector3.ZERO
var _flight := 1.0
var _damage := 0.0
var _radius := 1.0
var _raiders: Node
var _t := 0.0
var _rock: MeshInstance3D


## Injects the throw: start and landing spots, seconds in the air, the blast's
## damage and radius, and the node holding the raiders it can hit.
func setup(from: Vector3, to: Vector3, flight: float, damage: float, radius: float,
		raiders: Node) -> void:
	_from = from
	_to = Vector3(to.x, 0.05, to.z)
	_flight = maxf(flight, 0.05)
	_damage = damage
	_radius = radius
	_raiders = raiders


func _ready() -> void:
	_rock = Toon.part(self, Toon.sphere(0.17), ROCK)
	global_position = _from


func _process(delta: float) -> void:
	_t += delta / _flight
	if _t >= 1.0:
		_land()
		return
	var p := _from.lerp(_to, _t)
	p.y += sin(_t * PI) * ARC_HEIGHT
	global_position = p
	_rock.rotation.x += delta * 8.0


func _land() -> void:
	for child: Node in _raiders.get_children():
		var raider := child as Raider
		if raider != null and raider.alive and not raider.flying \
				and CombatRules.in_blast(_to, _radius, raider.global_position):
			raider.take_damage(_damage, true)
	set_process(false)
	_rock.visible = false
	global_position = _to
	# A dust ring the size of the blast, fading out.
	var ring := MeshInstance3D.new()
	ring.mesh = Toon.cylinder(_radius, _radius, 0.05, 32)
	var mat := Toon.ghost(DUST)
	ring.material_override = mat
	add_child(ring)
	ring.scale = Vector3(0.3, 1, 0.3)
	var tween := create_tween().set_parallel()
	tween.tween_property(ring, "scale", Vector3.ONE, 0.18)
	tween.tween_property(mat, "albedo_color:a", 0.0, 0.45)
	tween.chain().tween_callback(queue_free)
