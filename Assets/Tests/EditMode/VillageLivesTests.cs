using HoldTheFord.Systems.Lives;
using NUnit.Framework;

namespace HoldTheFord.Tests
{
    /// <summary>
    /// VillageLives: the leak and village-fallen rules (design/game-brief.md,
    /// "Challenge" and "Goal &amp; fail state"). Boundary values from the brief: 20
    /// starting lives, a raider leak costs 1, the war-troll costs 5.
    /// Port of tests/unit/lives/village_lives_test.gd.
    /// </summary>
    public class VillageLivesTests
    {
        private const int StartingLives = 20;
        private const int RaiderCost = 1;
        private const int TrollCost = 5;

        [Test]
        public void Leak_ReducesLivesByCost()
        {
            // Arrange
            var lives = new VillageLives(StartingLives);

            // Act
            lives.Leak(RaiderCost);

            // Assert
            Assert.That(lives.Current, Is.EqualTo(19));
        }

        [Test]
        public void TrollLeak_CostsFiveLives()
        {
            // Arrange
            var lives = new VillageLives(StartingLives);

            // Act
            lives.Leak(TrollCost);

            // Assert
            Assert.That(lives.Current, Is.EqualTo(15));
        }

        [Test]
        public void LeakPastZero_ClampsAtZero()
        {
            // Arrange
            var lives = new VillageLives(3);

            // Act
            lives.Leak(TrollCost);

            // Assert
            Assert.That(lives.Current, Is.EqualTo(0));
            Assert.That(lives.IsFallen, Is.True);
        }

        [Test]
        public void Village_FallsOnceAtZero()
        {
            // Arrange
            var lives = new VillageLives(2);
            var fallenCount = 0;
            lives.OnVillageFallen += () => fallenCount++;

            // Act
            lives.Leak(RaiderCost);
            var countBeforeZero = fallenCount;
            lives.Leak(RaiderCost);
            lives.Leak(RaiderCost);

            // Assert
            Assert.That(countBeforeZero, Is.EqualTo(0));
            Assert.That(fallenCount, Is.EqualTo(1));
        }
    }
}
