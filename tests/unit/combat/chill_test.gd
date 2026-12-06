extends GdUnitTestSuite
## Unit tests for Chill — the frost shrine's slow on a raider
## (design/game-brief.md, "Features": frost shrine slows).

const FROST_SLOW := 0.5
const SLOW_TIME := 2.0


func test_unchilled_raider_moves_at_full_speed() -> void:
	# Arrange
	var chill := Chill.new()

	# Act
	var mult := chill.speed_multiplier()

	# Assert
	assert_float(mult).is_equal_approx(1.0, 0.0001)
	assert_bool(chill.is_active()).is_false()


func test_chill_slows_until_it_wears_off() -> void:
	# Arrange
	var chill := Chill.new()
	chill.apply(FROST_SLOW, SLOW_TIME)

	# Act
	chill.tick(1.9)
	var during := chill.speed_multiplier()
	chill.tick(0.2)
	var after := chill.speed_multiplier()

	# Assert
	assert_float(during).is_equal_approx(0.5, 0.0001)
	assert_float(after).is_equal_approx(1.0, 0.0001)
	assert_bool(chill.is_active()).is_false()


func test_strongest_chill_wins() -> void:
	# Arrange
	var chill := Chill.new()
	chill.apply(0.4, SLOW_TIME)

	# Act
	chill.apply(FROST_SLOW, SLOW_TIME)

	# Assert
	assert_float(chill.speed_multiplier()).is_equal_approx(0.4, 0.0001)


func test_rechill_restarts_the_timer() -> void:
	# Arrange
	var chill := Chill.new()
	chill.apply(FROST_SLOW, SLOW_TIME)
	chill.tick(1.5)

	# Act
	chill.apply(FROST_SLOW, SLOW_TIME)
	chill.tick(1.5)

	# Assert
	assert_bool(chill.is_active()).is_true()
	assert_float(chill.speed_multiplier()).is_equal_approx(0.5, 0.0001)


func test_new_chill_after_expiry_takes_its_own_strength() -> void:
	# Arrange
	var chill := Chill.new()
	chill.apply(0.3, SLOW_TIME)
	chill.tick(SLOW_TIME + 0.1)

	# Act
	chill.apply(FROST_SLOW, SLOW_TIME)

	# Assert
	assert_float(chill.speed_multiplier()).is_equal_approx(0.5, 0.0001)
