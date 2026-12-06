using System.Collections.Generic;
using UnityEngine;

namespace HoldTheFord.Game.Map
{
    /// <summary>
    /// The raiders' road as a smooth curve through control points, baked to a
    /// polyline so it can be sampled by distance and queried for the closest
    /// point. Port of the Curve3D built in src/game/map/ford_map.gd: each point's
    /// handles are (next - previous) * <see cref="HandleScale"/>, a cubic Bezier
    /// per segment. Pure logic, no scene dependency.
    /// </summary>
    public sealed class RoadPath
    {
        /// <summary>Handle length as a share of the next-minus-previous span (Godot: 0.22).</summary>
        public const float HandleScale = 0.22f;

        private const int StepsPerSegment = 48;

        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<float> _distances = new List<float>();

        /// <summary>Total length of the road in metres.</summary>
        public float Length { get; }

        /// <summary>The control points the road was built from.</summary>
        public IReadOnlyList<Vector3> ControlPoints { get; }

        /// <summary>Builds the road through <paramref name="controlPoints"/> (at least two).</summary>
        public RoadPath(IReadOnlyList<Vector3> controlPoints)
        {
            ControlPoints = controlPoints;
            var count = controlPoints.Count;
            _points.Add(controlPoints[0]);
            _distances.Add(0f);
            for (var i = 0; i < count - 1; i++)
            {
                var p0 = controlPoints[i];
                var p3 = controlPoints[i + 1];
                var p1 = p0 + Handle(controlPoints, i);
                var p2 = p3 - Handle(controlPoints, i + 1);
                for (var s = 1; s <= StepsPerSegment; s++)
                {
                    var t = s / (float)StepsPerSegment;
                    var u = 1f - t;
                    var p = u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
                    _distances.Add(_distances[_distances.Count - 1] + Vector3.Distance(_points[_points.Count - 1], p));
                    _points.Add(p);
                }
            }
            Length = _distances[_distances.Count - 1];
        }

        /// <summary>The point <paramref name="distance"/> metres along the road, clamped to its ends.</summary>
        public Vector3 SampleAt(float distance)
        {
            if (distance <= 0f)
                return _points[0];
            if (distance >= Length)
                return _points[_points.Count - 1];
            var hi = _distances.BinarySearch(distance);
            if (hi >= 0)
                return _points[hi];
            hi = ~hi;
            var lo = hi - 1;
            var span = _distances[hi] - _distances[lo];
            var t = span > 0f ? (distance - _distances[lo]) / span : 0f;
            return Vector3.Lerp(_points[lo], _points[hi], t);
        }

        /// <summary>The point on the road closest to <paramref name="point"/>.</summary>
        public Vector3 ClosestPoint(Vector3 point)
        {
            var best = _points[0];
            var bestSq = float.MaxValue;
            for (var i = 0; i < _points.Count - 1; i++)
            {
                var a = _points[i];
                var ab = _points[i + 1] - a;
                var lengthSq = ab.sqrMagnitude;
                var t = lengthSq > 0f ? Mathf.Clamp01(Vector3.Dot(point - a, ab) / lengthSq) : 0f;
                var candidate = a + ab * t;
                var sq = (point - candidate).sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    best = candidate;
                }
            }
            return best;
        }

        private static Vector3 Handle(IReadOnlyList<Vector3> points, int i)
        {
            var prev = points[Mathf.Max(i - 1, 0)];
            var next = points[Mathf.Min(i + 1, points.Count - 1)];
            return (next - prev) * HandleScale;
        }
    }
}
