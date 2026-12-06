using System.Collections.Generic;
using HoldTheFord.Data;
using HoldTheFord.Game.Towers;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheFord.Tests
{
    /// <summary>TowerRules and ShotClock: targeting, the stone arc, costs and reload (src/game/towers/).</summary>
    public class TowerRulesTests
    {
        private const float Tolerance = 0.0001f;

        private sealed class FakeTarget : ITowerTarget
        {
            public bool Alive { get; set; } = true;
            public bool Flying { get; set; }
            public Vector3 Position { get; set; }
            public float ProgressRatio { get; set; }
        }

        private static FakeTarget At(float x, float z, float ratio, bool flying = false, bool alive = true) =>
            new FakeTarget { Position = new Vector3(x, flying ? 1.6f : 0f, z), ProgressRatio = ratio, Flying = flying, Alive = alive };

        [Test]
        public void PickFurthest_ChoosesTheMostAdvancedInRange()
        {
            // Arrange
            var near = At(1f, 0f, 0.2f);
            var ahead = At(0f, 2f, 0.6f);
            var outOfRange = At(5f, 0f, 0.9f);
            var targets = new List<FakeTarget> { near, ahead, outOfRange };

            // Act
            var picked = TowerRules.PickFurthest(targets, Vector3.zero, 3f);

            // Assert
            Assert.That(picked, Is.SameAs(ahead));
        }

        [Test]
        public void PickFurthest_SkipsDeadAndMeasuresOnTheGround()
        {
            // Arrange: the flyer is 2.9 m away on the ground though 1.6 m up.
            var dead = At(0f, 1f, 0.9f, alive: false);
            var flyer = At(2.9f, 0f, 0.5f, flying: true);
            var targets = new List<FakeTarget> { dead, flyer };

            // Act
            var picked = TowerRules.PickFurthest(targets, Vector3.zero, 3f);

            // Assert
            Assert.That(picked, Is.SameAs(flyer));
        }

        [Test]
        public void PickFurthest_GroundOnly_IgnoresFlyers()
        {
            // Arrange
            var flyer = At(0f, 1f, 0.9f, flying: true);
            var walker = At(1f, 0f, 0.1f);
            var targets = new List<FakeTarget> { flyer, walker };

            // Act
            var picked = TowerRules.PickFurthest(targets, Vector3.zero, 3f, includeAir: false);

            // Assert
            Assert.That(picked, Is.SameAs(walker));
        }

        [Test]
        public void PickFurthest_NothingInRange_ReturnsNull()
        {
            // Arrange
            var targets = new List<FakeTarget> { At(10f, 0f, 0.5f) };

            // Act
            var picked = TowerRules.PickFurthest(targets, Vector3.zero, 3f);

            // Assert
            Assert.That(picked, Is.Null);
        }

        [Test]
        public void AllInRange_GroundOnly_ReturnsLivingWalkersInTheBlast()
        {
            // Arrange
            var inside = At(1f, 0f, 0f);
            var edge = At(0f, 1.1f, 0f);
            var outside = At(1.3f, 0f, 0f);
            var flyer = At(0.5f, 0f, 0f, flying: true);
            var dead = At(0.2f, 0f, 0f, alive: false);
            var targets = new List<FakeTarget> { inside, edge, outside, flyer, dead };

            // Act
            var hit = TowerRules.AllInRange(targets, Vector3.zero, 1.1f, includeAir: false);

            // Assert
            Assert.That(hit, Is.EqualTo(new[] { inside, edge }));
        }

        [Test]
        public void StoneAt_PeaksMidFlightAndLandsOnTheSpot()
        {
            // Arrange
            var from = new Vector3(0f, 1.9f, 0f);
            var to = new Vector3(4f, 0.05f, 0f);

            // Act
            var start = TowerRules.StoneAt(from, to, 0f);
            var middle = TowerRules.StoneAt(from, to, 0.5f);
            var end = TowerRules.StoneAt(from, to, 1f);

            // Assert
            Assert.That(Vector3.Distance(start, from), Is.LessThan(Tolerance));
            Assert.That(middle.x, Is.EqualTo(2f).Within(Tolerance));
            Assert.That(middle.y, Is.EqualTo((1.9f + 0.05f) / 2f + TowerRules.StoneArcHeight).Within(Tolerance));
            Assert.That(Vector3.Distance(end, to), Is.LessThan(0.001f));
        }

        [Test]
        public void CostAndRange_ComeFromTheTuning()
        {
            // Arrange
            var tuning = ScriptableObject.CreateInstance<FordTuning>();
            tuning.ArcherCost = 11;
            tuning.StoneCost = 22;
            tuning.FrostCost = 33;
            tuning.ArcherRange = 1.5f;
            tuning.StoneRange = 2.5f;
            tuning.FrostRange = 3.5f;

            try
            {
                // Act / Assert
                Assert.That(TowerRules.Cost(tuning, TowerKind.Archer), Is.EqualTo(11));
                Assert.That(TowerRules.Cost(tuning, TowerKind.Stone), Is.EqualTo(22));
                Assert.That(TowerRules.Cost(tuning, TowerKind.Frost), Is.EqualTo(33));
                Assert.That(TowerRules.Range(tuning, TowerKind.Archer), Is.EqualTo(1.5f));
                Assert.That(TowerRules.Range(tuning, TowerKind.Stone), Is.EqualTo(2.5f));
                Assert.That(TowerRules.Range(tuning, TowerKind.Frost), Is.EqualTo(3.5f));
            }
            finally
            {
                Object.DestroyImmediate(tuning);
            }
        }

        [Test]
        public void ShotClock_WaitsTheIntervalThenStaysReady()
        {
            // Arrange
            var clock = new ShotClock();
            var firstReady = clock.Tick(0.01f);
            clock.Fired(0.6f);

            // Act
            var early = clock.Tick(0.5f);
            var due = clock.Tick(0.2f);
            var stillReady = clock.Tick(5f);

            // Assert
            Assert.That(firstReady, Is.True);
            Assert.That(early, Is.False);
            Assert.That(due, Is.True);
            Assert.That(stillReady, Is.True);
        }
    }
}
