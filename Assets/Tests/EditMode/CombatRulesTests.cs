using HoldTheFord.Systems.Combat;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheFord.Tests
{
    /// <summary>
    /// CombatRules: the stone-thrower's blast and the armour rule
    /// (design/game-brief.md, "Features": stone-thrower, slow splash, cracks armour).
    /// Port of tests/unit/combat/splash_test.gd.
    /// </summary>
    public class CombatRulesTests
    {
        private const float BlastRadius = 1.1f;
        private const float StoneDamage = 26f;
        private const float Tolerance = 0.0001f;

        [Test]
        public void PointInsideRadius_IsInBlast()
        {
            // Arrange
            var center = new Vector3(2, 0, 3);
            var raider = new Vector3(2.5f, 0, 3.5f);

            // Act
            var hit = CombatRules.InBlast(center, BlastRadius, raider);

            // Assert
            Assert.That(hit, Is.True);
        }

        [Test]
        public void PointOnEdge_IsInBlast()
        {
            // Arrange
            var raider = new Vector3(BlastRadius, 0, 0);

            // Act
            var hit = CombatRules.InBlast(Vector3.zero, BlastRadius, raider);

            // Assert
            Assert.That(hit, Is.True);
        }

        [Test]
        public void PointOutsideRadius_IsMissed()
        {
            // Arrange
            var raider = new Vector3(0.9f, 0, 0.9f);

            // Act
            var hit = CombatRules.InBlast(Vector3.zero, BlastRadius, raider);

            // Assert
            Assert.That(hit, Is.False);
        }

        [Test]
        public void Blast_IgnoresHeight()
        {
            // Arrange: a raider sunk in the ford or bobbing is still on the ground.
            var raider = new Vector3(0.5f, -0.4f, 0);

            // Act
            var hit = CombatRules.InBlast(Vector3.zero, BlastRadius, raider);

            // Assert
            Assert.That(hit, Is.True);
        }

        [Test]
        public void Armour_ReducesDamage()
        {
            // Act
            var dealt = CombatRules.DamageAfterArmor(9f, 6f, false);

            // Assert
            Assert.That(dealt, Is.EqualTo(3f).Within(Tolerance));
        }

        [Test]
        public void Armour_NeverDropsDamageBelowQuarter()
        {
            // Act
            var dealt = CombatRules.DamageAfterArmor(9f, 20f, false);

            // Assert
            Assert.That(dealt, Is.EqualTo(2.25f).Within(Tolerance));
        }

        [Test]
        public void Stone_IgnoresArmour()
        {
            // Act
            var dealt = CombatRules.DamageAfterArmor(StoneDamage, 6f, true);

            // Assert
            Assert.That(dealt, Is.EqualTo(StoneDamage).Within(Tolerance));
        }

        [Test]
        public void BruteArmour_FloorsAFrostPulse()
        {
            // Arrange: frost damage 3 against armour 6 falls to the 25% floor.
            // Act
            var dealt = CombatRules.DamageAfterArmor(3f, 6f, false);

            // Assert
            Assert.That(dealt, Is.EqualTo(0.75f).Within(Tolerance));
        }

        [Test]
        public void NoArmour_DealsFullDamage()
        {
            // Act
            var dealt = CombatRules.DamageAfterArmor(9f, 0f, false);

            // Assert
            Assert.That(dealt, Is.EqualTo(9f).Within(Tolerance));
        }
    }
}
