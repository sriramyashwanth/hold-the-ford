using System.Collections.Generic;
using UnityEngine;

namespace HoldTheFord.Game.Map
{
    /// <summary>
    /// Where towers may stand and where raiders wade: the buildable ground, the
    /// river, the road and the trees and huts blocking it (design/game-brief.md,
    /// "Look"). Port of the rules in src/game/map/ford_map.gd. Pure logic: the
    /// map builder adds the blockers, the placer passes the towers.
    /// Positions are Unity map space (Godot z negated; see <see cref="FordMap.G"/>).
    /// </summary>
    public sealed class FordGround
    {
        /// <summary>Half extents of the buildable ground, in metres (x, z).</summary>
        public static readonly Vector2 HalfSize = new Vector2(15.5f, 10.5f);
        /// <summary>The river runs north-south between these x values.</summary>
        public const float RiverXMin = -1.6f;
        /// <summary>The river runs north-south between these x values.</summary>
        public const float RiverXMax = 1.6f;
        /// <summary>Extra margin either side of the river where no tower stands.</summary>
        public const float RiverBankMargin = 0.3f;

        private readonly List<(Vector3 position, float radius)> _blockers = new List<(Vector3, float)>();

        /// <summary>The raiders' road.</summary>
        public RoadPath Road { get; }

        /// <summary>Creates the ground around <paramref name="road"/>.</summary>
        public FordGround(RoadPath road)
        {
            Road = road;
        }

        /// <summary>Static obstacles added so far (trees and huts).</summary>
        public int BlockerCount => _blockers.Count;

        /// <summary>Marks a static obstacle of <paramref name="radius"/> metres at <paramref name="position"/>.</summary>
        public void AddBlocker(Vector3 position, float radius)
        {
            _blockers.Add((position, radius));
        }

        /// <summary>
        /// True when a tower may stand at <paramref name="point"/>: on the ground, off
        /// the river and road, clear of trees, huts and every position in
        /// <paramref name="towers"/>.
        /// </summary>
        public bool CanBuildAt(Vector3 point, IReadOnlyList<Vector3> towers, float roadClearance, float towerSpacing)
        {
            if (Mathf.Abs(point.x) > HalfSize.x || Mathf.Abs(point.z) > HalfSize.y)
                return false;
            if (point.x > RiverXMin - RiverBankMargin && point.x < RiverXMax + RiverBankMargin)
                return false;
            if (FlatDistance(point, Road.ClosestPoint(point)) < roadClearance)
                return false;
            foreach (var (position, radius) in _blockers)
            {
                if (FlatDistance(point, position) < radius)
                    return false;
            }
            foreach (var tower in towers)
            {
                if (FlatDistance(point, tower) < towerSpacing)
                    return false;
            }
            return true;
        }

        /// <summary>True when <paramref name="point"/> is in the river, where the road fords it.</summary>
        public static bool IsInFord(Vector3 point) => point.x > RiverXMin && point.x < RiverXMax;

        /// <summary>Distance between two points on the ground, ignoring height.</summary>
        public static float FlatDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }
}
