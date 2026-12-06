using HoldTheFord.Systems.Waves;
using NUnit.Framework;

namespace HoldTheFord.Tests
{
    /// <summary>
    /// WavePlan: scripted waves built from spawn groups, hp growth and the clear
    /// bonus (design/game-brief.md, "Core loop" and "Challenge").
    /// Port of tests/unit/waves/wave_plan_test.gd.
    /// </summary>
    public class WavePlanTests
    {
        private const float HpGrowth = 0.07f;
        private const int BonusBase = 40;
        private const int BonusPer = 5;
        private const float Tolerance = 0.0001f;

        // Three short waves: one group, then a pause and a second kind, then two groups.
        private static WaveGroup[] Groups() => new[]
        {
            new WaveGroup(1, "goblin", 3, 1.5f, 0f),
            new WaveGroup(2, "goblin", 2, 1.0f, 0f),
            new WaveGroup(2, "brute", 1, 1.0f, 2f),
            new WaveGroup(3, "wolf", 2, 0.5f, 0f),
        };

        private static WavePlan MakePlan() => new WavePlan(Groups(), HpGrowth, BonusBase, BonusPer);

        [Test]
        public void WaveCount_IsTheHighestWaveInTheGroups()
        {
            // Arrange
            var plan = MakePlan();

            // Act
            var count = plan.WaveCount;

            // Assert
            Assert.That(count, Is.EqualTo(3));
            Assert.That(plan.CurrentWave, Is.EqualTo(0));
        }

        [Test]
        public void StartNextWave_AdvancesInOrder()
        {
            // Arrange
            var plan = MakePlan();

            // Act
            var first = plan.StartNextWave();
            var second = plan.StartNextWave();

            // Assert
            Assert.That(first, Is.EqualTo(1));
            Assert.That(second, Is.EqualTo(2));
        }

        [Test]
        public void StartAfterLastWave_ReturnsZero()
        {
            // Arrange
            var plan = MakePlan();
            for (var i = 0; i < 3; i++)
                plan.StartNextWave();

            // Act
            var next = plan.StartNextWave();

            // Assert
            Assert.That(next, Is.EqualTo(0));
            Assert.That(plan.HasNextWave, Is.False);
        }

        [Test]
        public void Schedule_SpacesOneGroupByItsGap()
        {
            // Arrange
            var plan = MakePlan();

            // Act
            var spawns = plan.Schedule(1);

            // Assert
            Assert.That(spawns.Count, Is.EqualTo(3));
            Assert.That(spawns[0].Time, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(spawns[2].Time, Is.EqualTo(3f).Within(Tolerance));
        }

        [Test]
        public void Schedule_RunsGroupsInTurnWithTheirWait()
        {
            // Arrange: two goblins at 0 and 1; the brute waits 2 s after the gap: 4.
            var plan = MakePlan();

            // Act
            var spawns = plan.Schedule(2);

            // Assert
            Assert.That(spawns.Count, Is.EqualTo(3));
            Assert.That(spawns[2].Kind, Is.EqualTo("brute"));
            Assert.That(spawns[2].Time, Is.EqualTo(4f).Within(Tolerance));
        }

        [Test]
        public void Schedule_IsInTimeOrder()
        {
            // Arrange
            var plan = MakePlan();

            // Act
            var spawns = plan.Schedule(2);

            // Assert
            for (var i = 0; i < spawns.Count - 1; i++)
                Assert.That(spawns[i].Time, Is.LessThanOrEqualTo(spawns[i + 1].Time));
        }

        [Test]
        public void WaveOutsideThePlan_HasNoSpawns()
        {
            // Arrange
            var plan = MakePlan();

            // Act
            var none = plan.Schedule(9);

            // Assert
            Assert.That(none, Is.Empty);
        }

        [Test]
        public void HpMultiplier_GrowsFromOneAtWaveOne()
        {
            // Arrange
            var plan = MakePlan();

            // Act
            var wave1 = plan.HpMultiplier(1);
            var wave3 = plan.HpMultiplier(3);

            // Assert
            Assert.That(wave1, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(wave3, Is.EqualTo(1.14f).Within(Tolerance));
        }

        [Test]
        public void ClearBonus_IsBasePlusPerWave()
        {
            // Arrange
            var plan = MakePlan();

            // Act
            var bonus2 = plan.ClearBonus(2);

            // Assert
            Assert.That(bonus2, Is.EqualTo(50));
        }
    }
}
