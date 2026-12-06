extends Node3D
## Hold the Ford — first playable: one map, archer, stone-thrower and frost shrine towers,
## ten waves of goblins, wolf-riders, armoured brutes, bat-riders, shamans
## and the war-troll,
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
##   --demo            place one tower of each kind and start the first wave by itself
##   --speed=<x>       game speed multiplier
##   --wave=<n>        start at wave n (the demo starts it by itself)
##   --shots=<dir>     save screenshots to <dir> during the demo, then quit
##   --shot-gap=<s>    game seconds between demo screenshots (default 1)
##   --shot-count=<n>  how many demo screenshots to take (default 24)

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
var _spawns: Array[Dictionary] = []
var _wave_time := 0.0
var _kinds_seen := {}


func _ready() -> void:
	if tuning == null:
		tuning = load(TUNING_PATH) as FordTuning
	_purse = GoldPurse.new(tuning.start_gold)
	_lives = VillageLives.new(tuning.starting_lives)
	_plan = WavePlan.new(tuning.wave_groups, tuning.wave_hp_growth,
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
	_wave_time += delta
	while not _spawns.is_empty() and float(_spawns[0]["time"]) <= _wave_time:
		_spawn_raider(String(_spawns.pop_front()["kind"]))
	_update_wards()
	if _spawns.is_empty() and _alive_raiders() == 0:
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
	_spawns = _plan.schedule(wave)
	_wave_time = 0.0
	_state = State.WAVE
	_hud.set_wave(wave, _plan.wave_count())
	_hud.set_start_enabled(false)
	_hud.show_message(tr("Wave %d: the war horn sounds!") % wave)


func _spawn_raider(kind: String) -> void:
	var raider := Raider.new()
	raider.setup(kind, tuning.raider_stats(kind), _map.road_curve, _map, tuning.ford_slow,
			tuning.ford_frozen_slow, _plan.hp_multiplier(_plan.current_wave))
	raider.died.connect(_on_raider_died)
	raider.leaked.connect(_on_raider_leaked)
	_raiders.add_child(raider)
	# The first time a new kind shows up, say how to beat it.
	if not _kinds_seen.has(kind):
		_kinds_seen[kind] = true
		if tuning.raider_hints.has(kind):
			_hud.show_message(tr(String(tuning.raider_hints[kind])))


## Marks every living raider inside a living shaman's ward
## (design/game-brief.md, "Challenge": the shaman shields those near him).
## Shamans themselves are never warded, not even by another shaman: he is
## the one to bring down first.
func _update_wards() -> void:
	var shamans: Array[Vector3] = []
	var others: Array[Raider] = []
	for child: Node in _raiders.get_children():
		var raider := child as Raider
		if raider == null or not raider.alive:
			continue
		if raider.aura > 0.0:
			shamans.append(raider.global_position)
			raider.warded = false
		else:
			others.append(raider)
	for raider in others:
		raider.warded = CombatRules.is_warded(raider.global_position, shamans, tuning.shaman_aura)


func _alive_raiders() -> int:
	var count := 0
	for child: Node in _raiders.get_children():
		var raider := child as Raider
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


func _on_raider_died(raider: Raider) -> void:
	_purse.earn(raider.bounty)


func _on_raider_leaked(raider: Raider) -> void:
	_lives.leak(raider.lives_cost)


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
	var start_wave := 1
	var shot_gap := 1.0
	var shot_count := 24
	for arg: String in args:
		if arg.begins_with("--speed="):
			Engine.time_scale = maxf(arg.get_slice("=", 1).to_float(), 0.1)
		elif arg.begins_with("--shots="):
			shots_dir = arg.get_slice("=", 1)
		elif arg.begins_with("--shot-gap="):
			shot_gap = maxf(arg.get_slice("=", 1).to_float(), 0.1)
		elif arg.begins_with("--shot-count="):
			shot_count = maxi(arg.get_slice("=", 1).to_int(), 1)
		elif arg.begins_with("--wave="):
			start_wave = clampi(arg.get_slice("=", 1).to_int(), 1, _plan.wave_count())
	if start_wave > 1:
		_plan.skip_to(start_wave)
		_hud.set_wave(start_wave - 1, _plan.wave_count())
	if "--demo" in args:
		_run_demo(shots_dir, start_wave, shot_gap, shot_count)


func _run_demo(shots_dir: String, wave: int, shot_gap: float, shot_count: int) -> void:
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
	for step: Array in plan:
		if not _placer.place_at(step[1], step[0]):
			push_warning("Demo could not place %s at %s" % [step[0], step[1]])
	_start_wave()
	for i in shot_count:
		await _shot(shots_dir, "wave-%d-%02d" % [wave, i], shot_gap)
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
