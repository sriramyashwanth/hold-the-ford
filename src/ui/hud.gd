class_name Hud
extends CanvasLayer
## The on-screen HUD: gold, lives and wave always visible; a button per tower
## and the start-wave button; short messages; the win and lose panel with
## restart (design/game-brief.md, "Features"). It shows what it is told and
## reports button presses as signals; it holds no game state.

signal archer_pressed
signal stone_pressed
signal frost_pressed
signal start_wave_pressed
signal restart_pressed

const PANEL_BG := Color(0.1, 0.12, 0.16, 0.82)
const GOLD_COLOR := Color(1.0, 0.84, 0.3)
const LIVES_COLOR := Color(1.0, 0.55, 0.5)
const WAVE_COLOR := Color(0.75, 0.88, 1.0)

var _gold: Label
var _lives: Label
var _wave: Label
var _archer: Button
var _stone: Button
var _frost: Button
var _start: Button
var _message: Label
var _end_panel: PanelContainer
var _end_title: Label
var _end_text: Label
var _message_tween: Tween


func _ready() -> void:
	var root := Control.new()
	root.set_anchors_preset(Control.PRESET_FULL_RECT)
	root.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(root)

	var stats := HBoxContainer.new()
	stats.add_theme_constant_override("separation", 28)
	_gold = _label(GOLD_COLOR, 26)
	_lives = _label(LIVES_COLOR, 26)
	_wave = _label(WAVE_COLOR, 26)
	for l: Label in [_gold, _lives, _wave]:
		stats.add_child(l)
	var top := _panel(stats)
	root.add_child(top)
	top.position = Vector2(16, 16)

	var bar := HBoxContainer.new()
	bar.add_theme_constant_override("separation", 16)
	_archer = _button(tr("Archer"))
	_archer.pressed.connect(archer_pressed.emit)
	_stone = _button(tr("Stone-thrower"))
	_stone.pressed.connect(stone_pressed.emit)
	_frost = _button(tr("Frost shrine"))
	_frost.pressed.connect(frost_pressed.emit)
	_start = _button(tr("Start wave  [Space]"))
	_start.pressed.connect(start_wave_pressed.emit)
	bar.add_child(_archer)
	bar.add_child(_stone)
	bar.add_child(_frost)
	bar.add_child(_start)
	var bottom := _panel(bar)
	root.add_child(bottom)
	bottom.set_anchors_and_offsets_preset(Control.PRESET_CENTER_BOTTOM,
			Control.PRESET_MODE_MINSIZE, 16)

	_message = _label(Color.WHITE, 30)
	_message.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_message.add_theme_constant_override("outline_size", 8)
	_message.add_theme_color_override("font_outline_color", Color(0, 0, 0, 0.8))
	root.add_child(_message)
	_message.set_anchors_and_offsets_preset(Control.PRESET_CENTER_TOP,
			Control.PRESET_MODE_MINSIZE, 90)
	_message.grow_horizontal = Control.GROW_DIRECTION_BOTH
	_message.modulate.a = 0.0

	var end_box := VBoxContainer.new()
	end_box.alignment = BoxContainer.ALIGNMENT_CENTER
	end_box.add_theme_constant_override("separation", 14)
	_end_title = _label(Color.WHITE, 44)
	_end_title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_end_text = _label(Color(0.9, 0.9, 0.9), 24)
	_end_text.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	var restart := _button(tr("Play again"))
	restart.pressed.connect(restart_pressed.emit)
	end_box.add_child(_end_title)
	end_box.add_child(_end_text)
	end_box.add_child(restart)
	_end_panel = _panel(end_box, 36)
	_end_panel.visible = false
	root.add_child(_end_panel)
	_end_panel.set_anchors_and_offsets_preset(Control.PRESET_CENTER,
			Control.PRESET_MODE_MINSIZE)
	_end_panel.grow_horizontal = Control.GROW_DIRECTION_BOTH
	_end_panel.grow_vertical = Control.GROW_DIRECTION_BOTH


## Shows the gold total; each tower button greys out when it cannot be paid.
func set_gold(gold: int, archer_cost: int, stone_cost: int, frost_cost: int) -> void:
	_gold.text = tr("Gold  %d") % gold
	_archer.text = tr("[1] Archer  %dg") % archer_cost
	_archer.disabled = gold < archer_cost
	_stone.text = tr("[2] Stone-thrower  %dg") % stone_cost
	_stone.disabled = gold < stone_cost
	_frost.text = tr("[3] Frost shrine  %dg") % frost_cost
	_frost.disabled = gold < frost_cost


## Shows the lives remaining.
func set_lives(lives: int) -> void:
	_lives.text = tr("Lives  %d") % lives


## Shows wave [param current] of [param total].
func set_wave(current: int, total: int) -> void:
	_wave.text = tr("Wave  %d / %d") % [current, total]


## Enables or disables the start-wave button.
func set_start_enabled(enabled: bool) -> void:
	_start.disabled = not enabled


## Shows [param text] at the top centre for a few seconds.
func show_message(text: String) -> void:
	_message.text = text
	if _message_tween:
		_message_tween.kill()
	_message.modulate.a = 1.0
	_message_tween = create_tween()
	_message_tween.tween_interval(2.5)
	_message_tween.tween_property(_message, "modulate:a", 0.0, 0.6)


## Shows the end panel: a win when [param won], else a loss, with [param text].
func show_end(won: bool, text: String) -> void:
	_end_title.text = tr("Victory!") if won else tr("Defeat")
	_end_title.add_theme_color_override("font_color",
			Color(1.0, 0.86, 0.35) if won else Color(1.0, 0.45, 0.4))
	_end_text.text = text
	_end_panel.visible = true
	_archer.disabled = true
	_stone.disabled = true
	_frost.disabled = true
	_start.disabled = true


func _label(color: Color, size: int) -> Label:
	var l := Label.new()
	l.add_theme_color_override("font_color", color)
	l.add_theme_font_size_override("font_size", size)
	return l


func _button(text: String) -> Button:
	var b := Button.new()
	b.text = text
	b.focus_mode = Control.FOCUS_NONE
	b.custom_minimum_size = Vector2(200, 52)
	b.add_theme_font_size_override("font_size", 22)
	return b


func _panel(content: Control, padding := 14) -> PanelContainer:
	var panel := PanelContainer.new()
	var style := StyleBoxFlat.new()
	style.bg_color = PANEL_BG
	style.set_corner_radius_all(10)
	style.set_content_margin_all(padding)
	panel.add_theme_stylebox_override("panel", style)
	panel.add_child(content)
	return panel
