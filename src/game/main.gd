extends Node3D
## Hold the Ford — first playable: one map, archer, stone-thrower and frost shrine towers,
## three goblin waves,
## gold and lives, win and lose (design/game-brief.md, "Core loop" and
## "Goal & fail state"). Builds the scene and wires the systems together.
##
## Game states and transitions:
##
## | From  | Event                                   | To    |
## |-------|-----------------------------------------|-------|
## | BUILD | start wave (button or Space), waves left | WAVE  |
## | WAVE  | all spawned and none alive, waves left   | BUILD |
## | WAVE  | all spawned and none alive, last wave    | WON   |
## | WAVE  | lives reach 0                            | LOST  |
## | WON   | restart                                  | (reload) BUILD |
## | LOST  | restart                                  | (reload) BUILD |
##
## Towers can be placed in BUILD and WAVE. Gameplay numbers come from
## assets/data/ford_tuning.tres.
##
## Debug run options, after `--` on the command line:
##   --demo            place one tower of each kind and start wave 1 by itself
##   --speed=<x>       game speed multiplier
##   --shots=<dir>     save screenshots to <dir> during the demo, then quit

enum State { BUILD, WAVE, WON, LOST }

const TUNING_PATH := "res://assets/data/ford_tuning.tres"

## Gameplay numbers; loaded from TUNING_PATH when left empty.
@export var tuning: FordTuning

var _state := State.BUILD
var _purse: GoldPurse
var _lives: VillageLives
var _plan: WavePlan
var _map: FordMap
var _camera: FordCamera
var _placer: TowerPlacer
var _hud: Hud
var _raiders: Node3D
var _towers: Node3D
var _effects: Node3D
var _to_spawn := 0
var _spawn_timer := 0.0


func _ready() -> void:
	if tuning == null:
		tuning = load(TUNING_PATH) as FordTuning
	_purse = GoldPurse.new(tuning.start_gold)
	_lives = VillageLives.new(tuning.starting_lives)
	_plan = WavePlan.new(tuning.wave_sizes, tuning.wave_gaps, tuning.wave_hp_growth,
			tuning.wave_bonus_base, tuning.wave_bonus_per)

	_build_environment()
	_map = FordMap.new()
	add_child(_map)
	_map.build()
	_raiders = _add_group("Raiders")
	_towers = _add_group("Towers")
	_effects = _add_group("Effects")

	_camera = FordCamera.new()
	_camera.setup(tuning, Rect2(-14, -9, 28, 18))
	add_child(_camera)
	_camera.position = Vector3(0, 0, 0.5)

	_placer = TowerPlacer.new()
	_placer.setup(_camera.camera, _map, tuning, _purse, _towers, _raiders, _effects)
	add_child(_placer)

	_hud = Hud.new()
	add_child(_hud)
	_hud.archer_pressed.connect(_on_tower_pressed.bind(TowerPlacer.Kind.ARCHER))
	_hud.stone_pressed.connect(_on_tower_pressed.bind(TowerPlacer.Kind.STONE))
	_hud.frost_pressed.connect(_on_tower_pressed.bind(TowerPlacer.Kind.FROST))
	_hud.start_wave_pressed.connect(_start_wave)
	_hud.restart_pressed.connect(_restart)

	_purse.gold_changed.connect(_on_gold_changed)
	_lives.lives_changed.connect(_hud.set_lives)
	_lives.village_fallen.connect(_on_village_fallen)
	_on_gold_changed(_purse.current)
	_hud.set_lives(_lives.current)
	_hud.set_wave(0, _plan.wave_count())
	_hud.show_message(tr("Place an archer by the ford, then start the wave"))

	_run_debug_options()


func _process(delta: float) -> void:
	if _state != State.WAVE:
		return
	if _to_spawn > 0:
		_spawn_timer -= delta
		if _spawn_timer <= 0.0:
			_spawn_goblin()
			_to_spawn -= 1
			_spawn_timer = _plan.gap_of(_plan.current_wave)
	elif _alive_raiders() == 0:
		_wave_cleared()


func _unhandled_input(event: InputEvent) -> void:
	var key := event as InputEventKey
	if key == null or not key.pressed or key.echo:
		return
	if key.keycode == KEY_SPACE:
		_start_wave()
		get_viewport().set_input_as_handled()
	elif key.keycode == KEY_1:
		_on_tower_pressed(TowerPlacer.Kind.ARCHER)
		get_viewport().set_input_as_handled()
	elif key.keycode == KEY_2:
		_on_tower_pressed(TowerPlacer.Kind.STONE)
		get_viewport().set_input_as_handled()
	elif key.keycode == KEY_3:
		_on_tower_pressed(TowerPlacer.Kind.FROST)
		get_viewport().set_input_as_handled()


func _start_wave() -> void:
	if _state != State.BUILD or not _plan.has_next_wave():
		return
	var wave := _plan.start_next_wave()
	_to_spawn = _plan.size_of(wave)
	_spawn_timer = 0.0
	_state = State.WAVE
	_hud.set_wave(wave, _plan.wave_count())
	_hud.set_start_enabled(false)
	_hud.show_message(tr("Wave %d: the war horn sounds!") % wave)


func _spawn_goblin() -> void:
	var goblin := Goblin.new()
	var hp := roundi(tuning.goblin_hp * _plan.hp_multiplier(_plan.current_wave))
	goblin.setup(_map.road_curve, _map, hp, tuning.goblin_speed, tuning.goblin_bounty,
			tuning.goblin_lives_cost, tuning.ford_slow, tuning.ford_frozen_slow,
			tuning.goblin_armor)
	goblin.died.connect(_on_goblin_died)
	goblin.leaked.connect(_on_goblin_leaked)
	_raiders.add_child(goblin)


func _alive_raiders() -> int:
	var count := 0
	for child: Node in _raiders.get_children():
		var raider := child as Goblin
		if raider != null and raider.alive:
			count += 1
	return count


func _wave_cleared() -> void:
	var wave := _plan.current_wave
	var bonus := _plan.clear_bonus(wave)
	_purse.earn(bonus)
	if _plan.has_next_wave():
		_state = State.BUILD
		_hud.set_start_enabled(true)
		_hud.show_message(tr("Wave %d cleared! +%d gold") % [wave, bonus])
	else:
		_state = State.WON
		_freeze()
		_hud.show_end(true, tr("The ford holds! %d lives left") % _lives.current)


func _on_goblin_died(goblin: Goblin) -> void:
	_purse.earn(goblin.bounty)


func _on_goblin_leaked(goblin: Goblin) -> void:
	_lives.leak(goblin.lives_cost)


func _on_village_fallen() -> void:
	_state = State.LOST
	_freeze()
	_hud.show_end(false, tr("The ford has fallen in wave %d") % _plan.current_wave)


func _on_gold_changed(gold: int) -> void:
	_hud.set_gold(gold, tuning.archer_cost, tuning.stone_cost, tuning.frost_cost)


func _on_tower_pressed(kind: TowerPlacer.Kind) -> void:
	if _state == State.WON or _state == State.LOST:
		return
	if not _purse.can_afford(_placer.cost_of(kind)):
		_hud.show_message(tr("Not enough gold"))
		return
	_placer.begin(kind)


func _freeze() -> void:
	_placer.cancel()
	_raiders.process_mode = Node.PROCESS_MODE_DISABLED
	_towers.process_mode = Node.PROCESS_MODE_DISABLED
	_effects.process_mode = Node.PROCESS_MODE_DISABLED


func _restart() -> void:
	get_tree().reload_current_scene()


func _add_group(group_name: String) -> Node3D:
	var node := Node3D.new()
	node.name = group_name
	add_child(node)
	return node


func _build_environment() -> void:
	var env := Environment.new()
	env.background_mode = Environment.BG_COLOR
	env.background_color = Color(0.56, 0.78, 0.95)
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.62, 0.72, 0.8)
	env.ambient_light_energy = 0.7
	var world := WorldEnvironment.new()
	world.environment = env
	add_child(world)
	var sun := DirectionalLight3D.new()
	sun.rotation = Vector3(deg_to_rad(-55), deg_to_rad(-35), 0)
	sun.light_color = Color(1.0, 0.95, 0.85)
	sun.light_energy = 1.1
	sun.shadow_enabled = true
	add_child(sun)


# --- Debug run options (see the header) -----------------------------------

func _run_debug_options() -> void:
	var args := OS.get_cmdline_user_args()
	var shots_dir := ""
	for arg: String in args:
		if arg.begins_with("--speed="):
			Engine.time_scale = maxf(arg.get_slice("=", 1).to_float(), 0.1)
		elif arg.begins_with("--shots="):
			shots_dir = arg.get_slice("=", 1)
	if "--demo" in args:
		_run_demo(shots_dir)


func _run_demo(shots_dir: String) -> void:
	# One spot per tower: a frost shrine beside the ford (close enough to
	# freeze it), a stone-thrower up the road, an archer past the river.
	var plan: Array = [
		[TowerPlacer.Kind.FROST, Vector3(-2.3, 0, 2.3)],
		[TowerPlacer.Kind.STONE, Vector3(-3.4, 0, -1.9)],
		[TowerPlacer.Kind.ARCHER, Vector3(3.3, 0, -0.6)],
	]
	await get_tree().process_frame
	# The demo is a camera run, not a balance test: it starts with enough gold
	# for one tower of each kind.
	var needed := 0
	for step: Array in plan:
		needed += _placer.cost_of(step[0])
	_purse.earn(needed - _purse.current)
	_placer.begin(TowerPlacer.Kind.FROST)
	_placer.preview_at(plan[0][1])
	await _shot(shots_dir, "08-placing-frost-shrine", 0.6)
	_placer.cancel()
	for step: Array in plan:
		if not _placer.place_at(step[1], step[0]):
			push_warning("Demo could not place %s at %s" % [step[0], step[1]])
	_start_wave()
	await _shot(shots_dir, "09-wave-1-advancing", 15.0)
	for i in 24:
		await _shot(shots_dir, "10-frost-%02d" % i, 0.5)
	if shots_dir != "":
		get_tree().quit()


func _shot(dir: String, label: String, after_game_seconds: float) -> void:
	await get_tree().create_timer(after_game_seconds).timeout
	if dir == "":
		return
	await RenderingServer.frame_post_draw
	DirAccess.make_dir_recursive_absolute(dir)
	var image := get_viewport().get_texture().get_image()
	image.save_png(dir.path_join(label + ".png"))
