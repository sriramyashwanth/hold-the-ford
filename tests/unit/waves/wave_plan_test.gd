extends GdUnitTestSuite
## Unit tests for WavePlan — scripted waves built from spawn groups, hp growth
## and the clear bonus (design/game-brief.md, "Core loop" and "Challenge").

const HP_GROWTH := 0.07
const BONUS_BASE := 40
const BONUS_PER := 5


# Three short waves: one group, then a pause and a second kind, then two groups.
func _groups() -> Array:
	return [
		{ "wave": 1, "kind": "goblin", "count": 3, "gap": 1.5, "wait": 0.0 },
		{ "wave": 2, "kind": "goblin", "count": 2, "gap": 1.0, "wait": 0.0 },
		{ "wave": 2, "kind": "brute", "count": 1, "gap": 1.0, "wait": 2.0 },
		{ "wave": 3, "kind": "wolf", "count": 2, "gap": 0.5, "wait": 0.0 },
	]


func _make_plan() -> WavePlan:
	return WavePlan.new(_groups(), HP_GROWTH, BONUS_BASE, BONUS_PER)


func test_wave_count_is_the_highest_wave_in_the_groups() -> void:
	# Arrange
	var plan := _make_plan()

	# Act
	var count := plan.wave_count()

	# Assert
	assert_int(count).is_equal(3)
	assert_int(plan.current_wave).is_equal(0)


func test_start_next_wave_advances_in_order() -> void:
	# Arrange
	var plan := _make_plan()

	# Act
	var first := plan.start_next_wave()
	var second := plan.start_next_wave()

	# Assert
	assert_int(first).is_equal(1)
	assert_int(second).is_equal(2)


func test_start_after_last_wave_returns_zero() -> void:
	# Arrange
	var plan := _make_plan()
	for i in 3:
		plan.start_next_wave()

	# Act
	var next := plan.start_next_wave()

	# Assert
	assert_int(next).is_equal(0)
	assert_bool(plan.has_next_wave()).is_false()


func test_schedule_spaces_one_group_by_its_gap() -> void:
	# Arrange
	var plan := _make_plan()

	# Act
	var spawns := plan.schedule(1)

	# Assert
	assert_int(spawns.size()).is_equal(3)
	assert_float(spawns[0]["time"]).is_equal_approx(0.0, 0.0001)
	assert_float(spawns[2]["time"]).is_equal_approx(3.0, 0.0001)


func test_schedule_runs_groups_in_turn_with_their_wait() -> void:
	# Arrange — two goblins at 0 and 1; the brute waits 2 s after the gap: 4.
	var plan := _make_plan()

	# Act
	var spawns := plan.schedule(2)

	# Assert
	assert_int(spawns.size()).is_equal(3)
	assert_str(spawns[2]["kind"]).is_equal("brute")
	assert_float(spawns[2]["time"]).is_equal_approx(4.0, 0.0001)


func test_schedule_is_in_time_order() -> void:
	# Arrange
	var plan := _make_plan()

	# Act
	var spawns := plan.schedule(2)

	# Assert
	for i in spawns.size() - 1:
		assert_bool(spawns[i]["time"] <= spawns[i + 1]["time"]).is_true()


func test_wave_outside_the_plan_has_no_spawns() -> void:
	# Arrange
	var plan := _make_plan()

	# Act
	var none := plan.schedule(9)

	# Assert
	assert_int(none.size()).is_equal(0)


func test_hp_multiplier_grows_from_one_at_wave_one() -> void:
	# Arrange
	var plan := _make_plan()

	# Act
	var wave_1 := plan.hp_multiplier(1)
	var wave_3 := plan.hp_multiplier(3)

	# Assert
	assert_float(wave_1).is_equal_approx(1.0, 0.0001)
	assert_float(wave_3).is_equal_approx(1.14, 0.0001)


func test_clear_bonus_is_base_plus_per_wave() -> void:
	# Arrange
	var plan := _make_plan()

	# Act
	var bonus_2 := plan.clear_bonus(2)

	# Assert
	assert_int(bonus_2).is_equal(50)
