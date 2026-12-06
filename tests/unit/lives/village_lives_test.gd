extends GdUnitTestSuite
## Unit tests for VillageLives — the leak and village-fallen rules from
## design/game-brief.md ("Challenge" and "Goal & fail state").

# Boundary values from the brief: 20 starting lives, a raider leak costs 1,
# the war-troll costs 5.
const STARTING_LIVES := 20
const RAIDER_COST := 1
const TROLL_COST := 5


func test_leak_reduces_lives_by_cost() -> void:
	# Arrange
	var lives := VillageLives.new(STARTING_LIVES)

	# Act
	lives.leak(RAIDER_COST)

	# Assert
	assert_int(lives.current).is_equal(19)


func test_troll_leak_costs_five_lives() -> void:
	# Arrange
	var lives := VillageLives.new(STARTING_LIVES)

	# Act
	lives.leak(TROLL_COST)

	# Assert
	assert_int(lives.current).is_equal(15)


func test_leak_past_zero_clamps_at_zero() -> void:
	# Arrange
	var lives := VillageLives.new(3)

	# Act
	lives.leak(TROLL_COST)

	# Assert
	assert_int(lives.current).is_equal(0)
	assert_bool(lives.is_fallen()).is_true()


func test_village_falls_once_at_zero() -> void:
	# Arrange
	var lives := VillageLives.new(2)
	var fallen_count := [0]
	lives.village_fallen.connect(func() -> void: fallen_count[0] += 1)

	# Act
	lives.leak(RAIDER_COST)
	var count_before_zero: int = fallen_count[0]
	lives.leak(RAIDER_COST)
	lives.leak(RAIDER_COST)

	# Assert
	assert_int(count_before_zero).is_equal(0)
	assert_int(fallen_count[0]).is_equal(1)
