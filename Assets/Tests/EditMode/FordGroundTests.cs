using HoldTheFord.Game.Map;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheFord.Tests
{
    /// <summary>
    /// FordGround: where towers may stand and where raiders wade
    /// (src/game/map/ford_map.gd, can_build_at and is_in_ford).
    /// </summary>
    public class FordGroundTests
    {
        // Tuning values from src/data/ford_tuning.tres.
        private const float RoadClearance = 1f;
        private const float TowerSpacing = 1.2f;

        // A spot well clear of the road, the river and the map edge.
        private static readonly Vector3 ClearSpot = new Vector3(-6f, 0f, 6f);

        private static readonly Vector3[] NoTowers = new Vector3[0];

        private static FordGround MakeGround() => new FordGround(new RoadPath(FordMap.RoadPoints()));

        [Test]
        public void ClearSpot_CanBeBuilt()
        {
            // Arrange
            var ground = MakeGround();

            // Act
            var ok = ground.CanBuildAt(ClearSpot, NoTowers, RoadClearance, TowerSpacing);

            // Assert
            Assert.That(ok, Is.True);
        }

        [Test]
        public void River_CannotBeBuilt()
        {
            // Arrange
            var ground = MakeGround();

            // Act
            var ok = ground.CanBuildAt(new Vector3(0f, 0f, 8f), NoTowers, RoadClearance, TowerSpacing);

            // Assert
            Assert.That(ok, Is.False);
        }

        [Test]
        public void RiverBankMargin_CannotBeBuilt()
        {
            // Arrange: just past the water, inside the bank margin.
            var ground = MakeGround();
            var bank = new Vector3(FordGround.RiverXMax + FordGround.RiverBankMargin * 0.5f, 0f, 8f);

            // Act
            var ok = ground.CanBuildAt(bank, NoTowers, RoadClearance, TowerSpacing);

            // Assert
            Assert.That(ok, Is.False);
        }

        [Test]
        public void OffTheMap_CannotBeBuilt()
        {
            // Arrange
            var ground = MakeGround();
            var edge = new Vector3(FordGround.HalfSize.x + 0.1f, 0f, 6f);

            // Act
            var ok = ground.CanBuildAt(edge, NoTowers, RoadClearance, TowerSpacing);

            // Assert
            Assert.That(ok, Is.False);
        }

        [Test]
        public void OnTheRoad_CannotBeBuilt()
        {
            // Arrange
            var ground = MakeGround();
            var onRoad = ground.Road.SampleAt(4f);

            // Act
            var ok = ground.CanBuildAt(onRoad, NoTowers, RoadClearance, TowerSpacing);

            // Assert
            Assert.That(ok, Is.False);
        }

        [Test]
        public void NextToABlocker_CannotBeBuilt()
        {
            // Arrange
            var ground = MakeGround();
            ground.AddBlocker(ClearSpot + new Vector3(0.5f, 0f, 0f), 0.8f);

            // Act
            var ok = ground.CanBuildAt(ClearSpot, NoTowers, RoadClearance, TowerSpacing);

            // Assert
            Assert.That(ok, Is.False);
        }

        [Test]
        public void TooCloseToATower_CannotBeBuilt()
        {
            // Arrange
            var ground = MakeGround();
            var towers = new[] { ClearSpot + new Vector3(TowerSpacing - 0.1f, 0f, 0f) };

            // Act
            var ok = ground.CanBuildAt(ClearSpot, towers, RoadClearance, TowerSpacing);

            // Assert
            Assert.That(ok, Is.False);
        }

        [Test]
        public void TowerSpacingApart_CanBeBuilt()
        {
            // Arrange
            var ground = MakeGround();
            var towers = new[] { ClearSpot + new Vector3(TowerSpacing + 0.1f, 0f, 0f) };

            // Act
            var ok = ground.CanBuildAt(ClearSpot, towers, RoadClearance, TowerSpacing);

            // Assert
            Assert.That(ok, Is.True);
        }

        [Test]
        public void PointInTheRiver_IsInTheFord()
        {
            Assert.That(FordGround.IsInFord(new Vector3(0.5f, 0f, -1f)), Is.True);
            Assert.That(FordGround.IsInFord(new Vector3(2f, 0f, -1f)), Is.False);
        }
    }
}
