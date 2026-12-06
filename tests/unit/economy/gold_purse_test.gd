extends GdUnitTestSuite
## Unit tests for GoldPurse — spending and earning gold (design/game-brief.md,
## "Core loop": place towers with gold, kills pay gold).

const START_GOLD := 100
const ARCHER_COST := 50


func test_spend_affordable_cost_deducts_gold() -> void:
	# Arrange
	var purse := GoldPurse.new(START_GOLD)

	# Act
	var spent := purse.spend(ARCHER_COST)

	# Assert
	assert_bool(spent).is_true()
	assert_int(purse.current).is_equal(50)


func test_spend_unaffordable_cost_keeps_gold() -> void:
	# Arrange
	var purse := GoldPurse.new(40)

	# Act
	var spent := purse.spend(ARCHER_COST)

	# Assert
	assert_bool(spent).is_false()
	assert_int(purse.current).is_equal(40)


func test_spend_exact_balance_leaves_zero() -> void:
	# Arrange
	var purse := GoldPurse.new(ARCHER_COST)

	# Act
	var spent := purse.spend(ARCHER_COST)

	# Assert
	assert_bool(spent).is_true()
	assert_int(purse.current).is_equal(0)


func test_earn_adds_gold_and_signals_new_total() -> void:
	# Arrange
	var purse := GoldPurse.new(START_GOLD)
	var reported := [-1]
	purse.gold_changed.connect(func(total: int) -> void: reported[0] = total)

	# Act
	purse.earn(7)

	# Assert
	assert_int(purse.current).is_equal(107)
	assert_int(reported[0]).is_equal(107)


func test_earn_non_positive_amount_is_ignored() -> void:
	# Arrange
	var purse := GoldPurse.new(START_GOLD)

	# Act
	purse.earn(0)
	purse.earn(-5)

	# Assert
	assert_int(purse.current).is_equal(START_GOLD)
