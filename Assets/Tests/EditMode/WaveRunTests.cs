using HoldTheFord.Systems.Waves;
using NUnit.Framework;

namespace HoldTheFord.Tests
{
    /// <summary>WaveRun: hands out each scheduled spawn when its time comes (src/game/main.gd).</summary>
    public class WaveRunTests
    {
        private static Spawn[] Schedule() => new[]
        {
            new Spawn(0f, "goblin"),
            new Spawn(1.5f, "goblin"),
            new Spawn(4f, "brute"),
        };

        [Test]
        public void Start_HandsOutTheFirstSpawnAtTimeZero()
        {
            // Arrange
            var run = new WaveRun();
            run.Start(Schedule());

            // Act
            var due = run.Tick(0f);

            // Assert
            Assert.That(due, Is.EqualTo(new[] { "goblin" }));
            Assert.That(run.AllSpawned, Is.False);
        }

        [Test]
        public void LongTick_HandsOutEveryDueSpawnInOrder()
        {
            // Arrange
            var run = new WaveRun();
            run.Start(Schedule());

            // Act
            var due = run.Tick(5f);

            // Assert
            Assert.That(due, Is.EqualTo(new[] { "goblin", "goblin", "brute" }));
            Assert.That(run.AllSpawned, Is.True);
        }

        [Test]
        public void SpawnIsHeldUntilItsTime()
        {
            // Arrange
            var run = new WaveRun();
            run.Start(Schedule());
            run.Tick(0f);

            // Act
            var early = run.Tick(1.4f);
            var onTime = run.Tick(0.1f);

            // Assert
            Assert.That(early, Is.Empty);
            Assert.That(onTime, Is.EqualTo(new[] { "goblin" }));
        }

        [Test]
        public void Restart_ClearsTheOldWave()
        {
            // Arrange
            var run = new WaveRun();
            run.Start(Schedule());

            // Act
            run.Start(new[] { new Spawn(0f, "wolf") });
            var due = run.Tick(10f);

            // Assert
            Assert.That(due, Is.EqualTo(new[] { "wolf" }));
            Assert.That(run.Time, Is.EqualTo(10f));
        }
    }
}
