using System.Collections.Generic;
using UnityEngine;

namespace HoldTheFord.Game.Visual
{
    /// <summary>
    /// Meshes Unity has no primitive for: cones and frustums (tree tiers, posts),
    /// a roof prism, a ring, and the road ribbon. Stand-ins for Godot's
    /// CylinderMesh, PrismMesh and TorusMesh used in src/game/visual/toon.gd.
    /// </summary>
    public static class MeshFactory
    {
        /// <summary>
        /// A capped frustum centred on its middle, <paramref name="height"/> tall;
        /// a cone when <paramref name="top"/> is 0.
        /// </summary>
        public static Mesh Frustum(float top, float bottom, float height, int segments)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var half = height * 0.5f;
            for (var i = 0; i < segments; i++)
            {
                var a0 = i * Mathf.PI * 2f / segments;
                var a1 = (i + 1) * Mathf.PI * 2f / segments;
                var b0 = new Vector3(Mathf.Cos(a0) * bottom, -half, Mathf.Sin(a0) * bottom);
                var b1 = new Vector3(Mathf.Cos(a1) * bottom, -half, Mathf.Sin(a1) * bottom);
                var t0 = new Vector3(Mathf.Cos(a0) * top, half, Mathf.Sin(a0) * top);
                var t1 = new Vector3(Mathf.Cos(a1) * top, half, Mathf.Sin(a1) * top);
                Quad(vertices, triangles, b0, t0, t1, b1);
                Tri(vertices, triangles, new Vector3(0, -half, 0), b0, b1);
                if (top > 0f)
                    Tri(vertices, triangles, new Vector3(0, half, 0), t1, t0);
            }
            return Build(vertices, triangles, "Frustum");
        }

        /// <summary>A triangular prism (a roof), <paramref name="size"/> wide, tall and deep, centred.</summary>
        public static Mesh Prism(Vector3 size)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            float x = size.x * 0.5f, y = size.y * 0.5f, z = size.z * 0.5f;
            var lf = new Vector3(-x, -y, -z);
            var rf = new Vector3(x, -y, -z);
            var tf = new Vector3(0, y, -z);
            var lb = new Vector3(-x, -y, z);
            var rb = new Vector3(x, -y, z);
            var tb = new Vector3(0, y, z);
            Tri(vertices, triangles, lf, tf, rf);
            Tri(vertices, triangles, rb, tb, lb);
            Quad(vertices, triangles, lb, tb, tf, lf);
            Quad(vertices, triangles, rf, tf, tb, rb);
            Quad(vertices, triangles, lf, rf, rb, lb);
            return Build(vertices, triangles, "Prism");
        }

        /// <summary>A flat ring between <paramref name="inner"/> and <paramref name="outer"/> radius, <paramref name="thickness"/> tall.</summary>
        public static Mesh Ring(float inner, float outer, float thickness, int segments)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var h = thickness * 0.5f;
            for (var i = 0; i < segments; i++)
            {
                var a0 = i * Mathf.PI * 2f / segments;
                var a1 = (i + 1) * Mathf.PI * 2f / segments;
                Vector3 P(float a, float r, float y) => new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                Quad(vertices, triangles, P(a0, inner, h), P(a1, inner, h), P(a1, outer, h), P(a0, outer, h));
                Quad(vertices, triangles, P(a0, outer, h), P(a1, outer, h), P(a1, outer, -h), P(a0, outer, -h));
                Quad(vertices, triangles, P(a0, inner, -h), P(a1, inner, -h), P(a1, inner, h), P(a0, inner, h));
            }
            return Build(vertices, triangles, "Ring");
        }

        /// <summary>
        /// A flat ribbon <paramref name="halfWidth"/> either side of <paramref name="centre"/>,
        /// lifted <paramref name="lift"/> metres, facing up.
        /// </summary>
        public static Mesh Ribbon(IReadOnlyList<Vector3> centre, float halfWidth, float lift)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var up = new Vector3(0, lift, 0);
            for (var i = 0; i < centre.Count - 1; i++)
            {
                var sa = Side(centre, i, halfWidth);
                var sb = Side(centre, i + 1, halfWidth);
                Quad(vertices, triangles, centre[i] - sa + up, centre[i + 1] - sb + up, centre[i + 1] + sb + up, centre[i] + sa + up);
            }
            return Build(vertices, triangles, "Ribbon");
        }

        private static Vector3 Side(IReadOnlyList<Vector3> centre, int i, float halfWidth)
        {
            var tangent = centre[Mathf.Min(i + 1, centre.Count - 1)] - centre[Mathf.Max(i - 1, 0)];
            tangent.y = 0f;
            return Vector3.Cross(Vector3.up, tangent.normalized) * halfWidth;
        }

        // Unity front faces wind clockwise seen from outside: a -> b -> c.
        private static void Tri(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c)
        {
            var start = v.Count;
            v.Add(a);
            v.Add(b);
            v.Add(c);
            t.Add(start);
            t.Add(start + 1);
            t.Add(start + 2);
        }

        private static void Quad(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Tri(v, t, a, b, c);
            Tri(v, t, a, c, d);
        }

        private static Mesh Build(List<Vector3> vertices, List<int> triangles, string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
