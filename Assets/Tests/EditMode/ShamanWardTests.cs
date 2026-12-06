using HoldTheFord.Systems.Combat;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheFord.Tests
{
    /// <summary>
    /// The shaman's ward in CombatRules: raiders near a shaman take less damage,
    /// and the ward applies before armour (design/game-brief.md, "Challenge").
    /// Port of tests/unit/combat/ward_test.gd.
    /// </summary>
    public class ShamanWardTests
    {
        private const float Ward = 0.5f;
        private const float Aura = 1.7f;
        private const float Tolerance = 0.0001f;

        [Test]
        public void WardedHit_IsHalvedBeforeArmour()
        {
            // Arrange: arrow 9 on a brute (armour 6) inside a ward: 9 * 0.5 = 4.5,
            // minus 6 armour, floored at a quarter of 4.5.
            // Act
            var dealt = CombatRules.HitDamage(9f, 6f, false, true, Ward);

            // Assert
            Assert.That(dealt, Is.EqualTo(1.125f).Within(Tolerance));
        }

        [Test]
        public void WardedStone_IsHalvedButIgnoresArmour()
        {
            // Act
            var dealt = CombatRules.HitDamage(26f, 6f, true, true, Ward);

            // Assert
            Assert.That(dealt, Is.EqualTo(13f).Within(Tolerance));
        }

        [Test]
        public void UnwardedHit_OnlyLosesArmour()
        {
            // Act
            var dealt = CombatRules.HitDamage(9f, 2f, false, false, Ward);

            // Assert
            Assert.That(dealt, Is.EqualTo(7f).Within(Tolerance));
        }

        [Test]
        public void RaiderInsideAura_IsWarded()
        {
            // Arrange
            var shamans = new[] { new Vector3(5, 0, 5) };

            // Act
            var warded = CombatRules.IsWarded(new Vector3(6, 0, 5.5f), shamans, Aura);

            // Assert
            Assert.That(warded, Is.True);
        }

        [Test]
        public void RaiderOnAuraEdge_IsWarded()
        {
            // Arrange
            var shamans = new[] { Vector3.zero };

            // Act
            var warded = CombatRules.IsWarded(new Vector3(0, 0, Aura), shamans, Aura);

            // Assert
            Assert.That(warded, Is.True);
        }

        [Test]
        public void RaiderOutsideEveryAura_IsNotWarded()
        {
            // Arrange
            var shamans = new[] { new Vector3(-5, 0, 0), new Vector3(5, 0, 0) };

            // Act
            var warded = CombatRules.IsWarded(Vector3.zero, shamans, Aura);

            // Assert
            Assert.That(warded, Is.False);
        }

        [Test]
        public void NoShamans_MeansNoWard()
        {
            // Act
            var warded = CombatRules.IsWarded(Vector3.zero, new Vector3[0], Aura);

            // Assert
            Assert.That(warded, Is.False);
        }
    }
}
