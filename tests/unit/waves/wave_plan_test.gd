extends GdUnitTestSuite
## Unit tests for WavePlan — wave order, sizes, hp growth and clear bonus
## (design/game-brief.md, "Core loop" and "Goal & fail state").

# The first playable's three goblin waves, from assets/data/ford_tuning.tres.
const SIZES := [5, 8, 12]
const GAPS := [1.5, 1.2, 1.0]
const HP_GROWTH := 0.07
const BONUS_BASE := 40
const BONUS_PER := 5


func _make_plan() -> WavePlan:
	return WavePlan.new(
		PackedInt32Array(SIZES), PackedFloat32Array(GAPS),
		HP_GROWTH, BONUS_BASE, BONUS_PER)


func test_new_plan_has_no_current_wave() -> void:
	# Arrange
	var plan := _make_plan()

	# Act
	var current := plan.current_wave

	# Assert
	assert_int(current).is_equal(0)
	assert_int(plan.wave_count()).is_equal(3)
	assert_bool(plan.has_next_wave()).is_true()


func test_start_next_wave_advances_in_order() -> void:
	# Arrange
	var plan := _make_plan()

	# Act
	var first := plan.start_next_wave()
	var second := plan.start_next_wave()

	# Assert
	assert_int(first).is_equal(1)
	assert_int(second).is_equal(2)
	assert_int(plan.current_wave).is_equal(2)


func test_start_after_last_wave_returns_zero() -> void:
	# Arrange
	var plan := _make_plan()
	for i in SIZES.size():
		plan.start_next_wave()

	# Act
	var next := plan.start_next_wave()

	# Assert
	assert_int(next).is_equal(0)
	assert_int(plan.current_wave).is_equal(3)
	assert_bool(plan.has_next_wave()).is_false()


func test_size_and_gap_follow_wave_number() -> void:
	# Arrange
	var plan := _make_plan()

	# Act
	var size_3 := plan.size_of(3)
	var gap_2 := plan.gap_of(2)

	# Assert
	assert_int(size_3).is_equal(12)
	assert_float(gap_2).is_equal_approx(1.2, 0.0001)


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


func test_out_of_range_wave_has_zero_size() -> void:
	# Arrange
	var plan := _make_plan()

	# Act
	var size_0 := plan.size_of(0)
	var size_4 := plan.size_of(4)

	# Assert
	assert_int(size_0).is_equal(0)
	assert_int(size_4).is_equal(0)
