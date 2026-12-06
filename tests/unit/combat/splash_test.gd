extends GdUnitTestSuite
## Unit tests for CombatRules — the stone-thrower's blast and the armour rule
## (design/game-brief.md, "Features": stone-thrower, slow splash, cracks armour).

const BLAST_RADIUS := 1.1
const STONE_DAMAGE := 26.0


func test_point_inside_radius_is_in_blast() -> void:
	# Arrange
	var center := Vector3(2, 0, 3)
	var raider := Vector3(2.5, 0, 3.5)

	# Act
	var hit := CombatRules.in_blast(center, BLAST_RADIUS, raider)

	# Assert
	assert_bool(hit).is_true()


func test_point_on_edge_is_in_blast() -> void:
	# Arrange
	var center := Vector3.ZERO
	var raider := Vector3(BLAST_RADIUS, 0, 0)

	# Act
	var hit := CombatRules.in_blast(center, BLAST_RADIUS, raider)

	# Assert
	assert_bool(hit).is_true()


func test_point_outside_radius_is_missed() -> void:
	# Arrange
	var center := Vector3.ZERO
	var raider := Vector3(0.9, 0, 0.9)

	# Act
	var hit := CombatRules.in_blast(center, BLAST_RADIUS, raider)

	# Assert
	assert_bool(hit).is_false()


func test_blast_ignores_height() -> void:
	# Arrange — a raider sunk in the ford or bobbing is still on the ground.
	var center := Vector3.ZERO
	var raider := Vector3(0.5, -0.4, 0)

	# Act
	var hit := CombatRules.in_blast(center, BLAST_RADIUS, raider)

	# Assert
	assert_bool(hit).is_true()


func test_armour_reduces_damage() -> void:
	# Arrange
	var armor := 6.0

	# Act
	var dealt := CombatRules.damage_after_armor(9.0, armor, false)

	# Assert
	assert_float(dealt).is_equal_approx(3.0, 0.0001)


func test_armour_never_drops_damage_below_quarter() -> void:
	# Arrange
	var armor := 20.0

	# Act
	var dealt := CombatRules.damage_after_armor(9.0, armor, false)

	# Assert
	assert_float(dealt).is_equal_approx(2.25, 0.0001)


func test_stone_ignores_armour() -> void:
	# Arrange
	var armor := 6.0

	# Act
	var dealt := CombatRules.damage_after_armor(STONE_DAMAGE, armor, true)

	# Assert
	assert_float(dealt).is_equal_approx(STONE_DAMAGE, 0.0001)


func test_brute_armour_cuts_an_arrow_to_a_third() -> void:
	# Arrange — brute armour 6, archer damage 9 (assets/data/ford_tuning.tres).
	var armor := 6.0

	# Act
	var dealt := CombatRules.damage_after_armor(9.0, armor, false)

	# Assert
	assert_float(dealt).is_equal_approx(3.0, 0.0001)


func test_brute_armour_floors_a_frost_pulse() -> void:
	# Arrange — frost damage 3 against armour 6 falls to the 25% floor.
	var armor := 6.0

	# Act
	var dealt := CombatRules.damage_after_armor(3.0, armor, false)

	# Assert
	assert_float(dealt).is_equal_approx(0.75, 0.0001)


func test_no_armour_deals_full_damage() -> void:
	# Arrange
	var armor := 0.0

	# Act
	var dealt := CombatRules.damage_after_armor(9.0, armor, false)

	# Assert
	assert_float(dealt).is_equal_approx(9.0, 0.0001)
