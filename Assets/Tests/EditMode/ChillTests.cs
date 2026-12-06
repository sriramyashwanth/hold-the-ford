using HoldTheFord.Systems.Combat;
using NUnit.Framework;

namespace HoldTheFord.Tests
{
    /// <summary>
    /// Chill: the frost shrine's slow on a raider (design/game-brief.md,
    /// "Features": frost shrine slows). Port of tests/unit/combat/chill_test.gd.
    /// </summary>
    public class ChillTests
    {
        private const float FrostSlow = 0.5f;
        private const float SlowTime = 2f;
        private const float Tolerance = 0.0001f;

        [Test]
        public void UnchilledRaider_MovesAtFullSpeed()
        {
            // Arrange
            var chill = new Chill();

            // Act
            var mult = chill.SpeedMultiplier;

            // Assert
            Assert.That(mult, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(chill.IsActive, Is.False);
        }

        [Test]
        public void Chill_SlowsUntilItWearsOff()
        {
            // Arrange
            var chill = new Chill();
            chill.Apply(FrostSlow, SlowTime);

            // Act
            chill.Tick(1.9f);
            var during = chill.SpeedMultiplier;
            chill.Tick(0.2f);
            var after = chill.SpeedMultiplier;

            // Assert
            Assert.That(during, Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(after, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(chill.IsActive, Is.False);
        }

        [Test]
        public void StrongestChill_Wins()
        {
            // Arrange
            var chill = new Chill();
            chill.Apply(0.4f, SlowTime);

            // Act
            chill.Apply(FrostSlow, SlowTime);

            // Assert
            Assert.That(chill.SpeedMultiplier, Is.EqualTo(0.4f).Within(Tolerance));
        }

        [Test]
        public void Rechill_RestartsTheTimer()
        {
            // Arrange
            var chill = new Chill();
            chill.Apply(FrostSlow, SlowTime);
            chill.Tick(1.5f);

            // Act
            chill.Apply(FrostSlow, SlowTime);
            chill.Tick(1.5f);

            // Assert
            Assert.That(chill.IsActive, Is.True);
            Assert.That(chill.SpeedMultiplier, Is.EqualTo(0.5f).Within(Tolerance));
        }

        [Test]
        public void NewChillAfterExpiry_TakesItsOwnStrength()
        {
            // Arrange
            var chill = new Chill();
            chill.Apply(0.3f, SlowTime);
            chill.Tick(SlowTime + 0.1f);

            // Act
            chill.Apply(FrostSlow, SlowTime);

            // Assert
            Assert.That(chill.SpeedMultiplier, Is.EqualTo(0.5f).Within(Tolerance));
        }
    }
}
