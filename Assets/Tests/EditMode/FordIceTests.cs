using HoldTheFord.Systems.Combat;
using NUnit.Framework;

namespace HoldTheFord.Tests
{
    /// <summary>
    /// FordIce: frost shrines freeze the ford, and wading raiders crawl while it is
    /// frozen (design/game-brief.md, "Hooks"). Port of tests/unit/combat/ford_ice_test.gd.
    /// </summary>
    public class FordIceTests
    {
        private const float FreezeTime = 3.5f;
        private const float FordSlow = 0.55f;
        private const float FrozenSlow = 0.25f;
        private const float Tolerance = 0.0001f;

        [Test]
        public void Strength_StaysFullUntilTheLastHalfSecond()
        {
            // Arrange
            var ice = new FordIce();
            ice.Freeze(FreezeTime);

            // Act
            var start = ice.Strength;
            ice.Tick(FreezeTime - 0.5f);
            var fadeStarts = ice.Strength;
            ice.Tick(0.25f);
            var halfway = ice.Strength;
            ice.Tick(1f);
            var thawed = ice.Strength;

            // Assert
            Assert.That(start, Is.EqualTo(1f));
            Assert.That(fadeStarts, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(halfway, Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(thawed, Is.EqualTo(0f));
        }

        [Test]
        public void NewFord_HasNoIceToShow()
        {
            // Arrange / Act
            var ice = new FordIce();

            // Assert
            Assert.That(ice.Strength, Is.EqualTo(0f));
        }

        [Test]
        public void NewFord_IsNotFrozen()
        {
            // Arrange
            var ice = new FordIce();

            // Act
            var mult = ice.WadingMultiplier(FordSlow, FrozenSlow);

            // Assert
            Assert.That(ice.IsFrozen, Is.False);
            Assert.That(mult, Is.EqualTo(FordSlow).Within(Tolerance));
        }

        [Test]
        public void FrozenFord_UsesFrozenSlow()
        {
            // Arrange
            var ice = new FordIce();

            // Act
            ice.Freeze(FreezeTime);

            // Assert
            Assert.That(ice.IsFrozen, Is.True);
            Assert.That(ice.WadingMultiplier(FordSlow, FrozenSlow), Is.EqualTo(FrozenSlow).Within(Tolerance));
        }

        [Test]
        public void Ford_ThawsAfterFreezeTime()
        {
            // Arrange
            var ice = new FordIce();
            ice.Freeze(FreezeTime);

            // Act
            ice.Tick(3.4f);
            var stillFrozen = ice.IsFrozen;
            ice.Tick(0.2f);

            // Assert
            Assert.That(stillFrozen, Is.True);
            Assert.That(ice.IsFrozen, Is.False);
        }

        [Test]
        public void Refreeze_RestartsTheTimer()
        {
            // Arrange
            var ice = new FordIce();
            ice.Freeze(FreezeTime);
            ice.Tick(3f);

            // Act
            ice.Freeze(FreezeTime);
            ice.Tick(3f);

            // Assert
            Assert.That(ice.IsFrozen, Is.True);
        }
    }
}
