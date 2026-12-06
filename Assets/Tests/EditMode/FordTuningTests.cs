using HoldTheFord.Data;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheFord.Tests
{
    /// <summary>
    /// FordTuning.RaiderStats: each kind's stats, with the shaman's aura and the
    /// bat's flight. Port of src/data/ford_tuning.gd raider_stats().
    /// </summary>
    public class FordTuningTests
    {
        private FordTuning _tuning;

        [SetUp]
        public void SetUp() => _tuning = ScriptableObject.CreateInstance<FordTuning>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_tuning);

        [Test]
        public void RaiderStats_TrollCostsItsOwnLives()
        {
            // Arrange
            _tuning.TrollLivesCost = 5;

            // Act
            var troll = _tuning.RaiderStats("troll");

            // Assert
            Assert.That(troll.LivesCost, Is.EqualTo(5));
            Assert.That(troll.Hp, Is.EqualTo(_tuning.TrollHp));
        }

        [Test]
        public void RaiderStats_OnlyTheShamanHasAnAura()
        {
            // Act
            var shaman = _tuning.RaiderStats("shaman");
            var goblin = _tuning.RaiderStats("goblin");

            // Assert
            Assert.That(shaman.Aura, Is.EqualTo(_tuning.ShamanAura));
            Assert.That(goblin.Aura, Is.EqualTo(0f));
        }

        [Test]
        public void RaiderStats_OnlyTheBatFlies()
        {
            // Act
            var bat = _tuning.RaiderStats("bat");
            var wolf = _tuning.RaiderStats("wolf");

            // Assert
            Assert.That(bat.Flying, Is.True);
            Assert.That(wolf.Flying, Is.False);
        }

        [Test]
        public void RaiderStats_UnknownKindGetsTheGoblins()
        {
            // Act
            var unknown = _tuning.RaiderStats("dragon");

            // Assert
            Assert.That(unknown.Hp, Is.EqualTo(_tuning.GoblinHp));
            Assert.That(unknown.Bounty, Is.EqualTo(_tuning.GoblinBounty));
        }
    }
}
