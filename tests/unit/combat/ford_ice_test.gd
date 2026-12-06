extends GdUnitTestSuite
## Unit tests for FordIce — frost shrines freeze the ford, and wading raiders
## crawl while it is frozen (design/game-brief.md, "Hooks").

const FREEZE_TIME := 3.5
const FORD_SLOW := 0.55
const FROZEN_SLOW := 0.25


func test_new_ford_is_not_frozen() -> void:
	# Arrange
	var ice := FordIce.new()

	# Act
	var mult := ice.wading_multiplier(FORD_SLOW, FROZEN_SLOW)

	# Assert
	assert_bool(ice.is_frozen()).is_false()
	assert_float(mult).is_equal_approx(FORD_SLOW, 0.0001)


func test_frozen_ford_uses_frozen_slow() -> void:
	# Arrange
	var ice := FordIce.new()

	# Act
	ice.freeze(FREEZE_TIME)

	# Assert
	assert_bool(ice.is_frozen()).is_true()
	assert_float(ice.wading_multiplier(FORD_SLOW, FROZEN_SLOW)).is_equal_approx(FROZEN_SLOW, 0.0001)


func test_ford_thaws_after_freeze_time() -> void:
	# Arrange
	var ice := FordIce.new()
	ice.freeze(FREEZE_TIME)

	# Act
	ice.tick(3.4)
	var still_frozen := ice.is_frozen()
	ice.tick(0.2)

	# Assert
	assert_bool(still_frozen).is_true()
	assert_bool(ice.is_frozen()).is_false()


func test_refreeze_restarts_the_timer() -> void:
	# Arrange
	var ice := FordIce.new()
	ice.freeze(FREEZE_TIME)
	ice.tick(3.0)

	# Act
	ice.freeze(FREEZE_TIME)
	ice.tick(3.0)

	# Assert
	assert_bool(ice.is_frozen()).is_true()
