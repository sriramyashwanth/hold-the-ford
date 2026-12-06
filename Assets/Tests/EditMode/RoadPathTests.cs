using HoldTheFord.Game.Map;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheFord.Tests
{
    /// <summary>
    /// RoadPath: the raiders' road through the map's control points, sampled by
    /// distance and queried for the closest point (src/game/map/ford_map.gd).
    /// </summary>
    public class RoadPathTests
    {
        private const float Tolerance = 0.001f;

        private static RoadPath MakeRoad() => new RoadPath(FordMap.RoadPoints());

        [Test]
        public void Road_StartsAndEndsAtItsEndPoints()
        {
            // Arrange
            var points = FordMap.RoadPoints();
            var road = MakeRoad();

            // Act
            var start = road.SampleAt(0f);
            var end = road.SampleAt(road.Length);

            // Assert
            Assert.That(Vector3.Distance(start, points[0]), Is.LessThan(Tolerance));
            Assert.That(Vector3.Distance(end, points[points.Count - 1]), Is.LessThan(Tolerance));
        }

        [Test]
        public void Road_IsAtLeastAsLongAsItsControlPolygon()
        {
            // Arrange: the curve passes through every control point, so it cannot be
            // shorter than the straight lines between them.
            var points = FordMap.RoadPoints();
            var polygon = 0f;
            for (var i = 0; i < points.Count - 1; i++)
                polygon += Vector3.Distance(points[i], points[i + 1]);

            // Act
            var road = MakeRoad();

            // Assert
            Assert.That(road.Length, Is.GreaterThanOrEqualTo(polygon - Tolerance));
            Assert.That(road.Length, Is.LessThan(polygon * 1.2f));
        }

        [Test]
        public void Road_PassesThroughEveryControlPoint()
        {
            // Arrange
            var road = MakeRoad();

            // Act + Assert
            foreach (var point in FordMap.RoadPoints())
                Assert.That(Vector3.Distance(road.ClosestPoint(point), point), Is.LessThan(Tolerance));
        }

        [Test]
        public void SampleAt_ClampsBeyondTheEnds()
        {
            // Arrange
            var road = MakeRoad();

            // Act
            var before = road.SampleAt(-5f);
            var after = road.SampleAt(road.Length + 5f);

            // Assert
            Assert.That(Vector3.Distance(before, road.SampleAt(0f)), Is.LessThan(Tolerance));
            Assert.That(Vector3.Distance(after, road.SampleAt(road.Length)), Is.LessThan(Tolerance));
        }

        [Test]
        public void ClosestPoint_OfAPointOffTheRoad_IsOnTheRoadAndNearer()
        {
            // Arrange: a point 2 m off the road's midpoint.
            var road = MakeRoad();
            var onRoad = road.SampleAt(road.Length * 0.5f);
            var off = onRoad + new Vector3(0, 0, 2f);

            // Act
            var closest = road.ClosestPoint(off);

            // Assert
            Assert.That(Vector3.Distance(off, closest), Is.LessThanOrEqualTo(2f + Tolerance));
            Assert.That(Vector3.Distance(road.ClosestPoint(closest), closest), Is.LessThan(Tolerance));
        }
    }
}
