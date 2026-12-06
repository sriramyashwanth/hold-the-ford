extends GdUnitTestSuite
## Unit tests for the shaman's ward in CombatRules: raiders near a shaman take
## less damage, and the ward applies before armour (design/game-brief.md,
## "Challenge": a shaman in wave 8 shields those near him).

const WARD := 0.5
const AURA := 1.7


func test_warded_hit_is_halved_before_armour() -> void:
	# Arrange — arrow 9 on a brute (armour 6) inside a ward: 9 * 0.5 = 4.5,
	# minus 6 armour, floored at a quarter of 4.5.
	var armor := 6.0

	# Act
	var dealt := CombatRules.hit_damage(9.0, armor, false, true, WARD)

	# Assert
	assert_float(dealt).is_equal_approx(1.125, 0.0001)


func test_warded_stone_is_halved_but_ignores_armour() -> void:
	# Arrange
	var armor := 6.0

	# Act
	var dealt := CombatRules.hit_damage(26.0, armor, true, true, WARD)

	# Assert
	assert_float(dealt).is_equal_approx(13.0, 0.0001)


func test_unwarded_hit_only_loses_armour() -> void:
	# Arrange
	var armor := 2.0

	# Act
	var dealt := CombatRules.hit_damage(9.0, armor, false, false, WARD)

	# Assert
	assert_float(dealt).is_equal_approx(7.0, 0.0001)


func test_raider_inside_aura_is_warded() -> void:
	# Arrange
	var shamans: Array[Vector3] = [Vector3(5, 0, 5)]

	# Act
	var warded := CombatRules.is_warded(Vector3(6, 0, 5.5), shamans, AURA)

	# Assert
	assert_bool(warded).is_true()


func test_raider_on_aura_edge_is_warded() -> void:
	# Arrange
	var shamans: Array[Vector3] = [Vector3.ZERO]

	# Act
	var warded := CombatRules.is_warded(Vector3(0, 0, AURA), shamans, AURA)

	# Assert
	assert_bool(warded).is_true()


func test_raider_outside_every_aura_is_not_warded() -> void:
	# Arrange
	var shamans: Array[Vector3] = [Vector3(-5, 0, 0), Vector3(5, 0, 0)]

	# Act
	var warded := CombatRules.is_warded(Vector3.ZERO, shamans, AURA)

	# Assert
	assert_bool(warded).is_false()


func test_no_shamans_means_no_ward() -> void:
	# Arrange
	var shamans: Array[Vector3] = []

	# Act
	var warded := CombatRules.is_warded(Vector3.ZERO, shamans, AURA)

	# Assert
	assert_bool(warded).is_false()
