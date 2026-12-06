using HoldTheFord.Game.Visual;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheFord.Tests
{
    /// <summary>
    /// MeshFactory: frustum sides are smooth, as Godot's CylinderMesh is, so the
    /// outline hull pushed out along them stays closed (Assets/Shaders/OutlineHull.shader).
    /// </summary>
    public class MeshFactoryTests
    {
        private const float Tolerance = 0.001f;

        [Test]
        public void CylinderSides_HaveRadialNormals()
        {
            // Arrange: a 6-sided cylinder, radius 1, height 2.
            var mesh = MeshFactory.Frustum(1f, 1f, 2f, 6);

            try
            {
                // Act
                var vertices = mesh.vertices;
                var normals = mesh.normals;

                // Assert: every vertex on the side wall (not on a cap centre) whose
                // normal is horizontal points straight out from the axis through it.
                var sideVertices = 0;
                for (var i = 0; i < vertices.Length; i++)
                {
                    if (Mathf.Abs(normals[i].y) > Tolerance)
                        continue;
                    sideVertices++;
                    var radial = new Vector3(vertices[i].x, 0f, vertices[i].z).normalized;
                    Assert.That(Vector3.Distance(normals[i], radial), Is.LessThan(Tolerance),
                        $"vertex {i} at {vertices[i]} has normal {normals[i]}, expected {radial}");
                }
                Assert.That(sideVertices, Is.EqualTo(6 * 6), "6 side quads of 6 vertices each");
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void ConeSides_TiltUpByTheSlope()
        {
            // Arrange: a cone of radius 1 and height 1 leans at 45 degrees.
            var mesh = MeshFactory.Frustum(0f, 1f, 1f, 8);

            try
            {
                // Act
                var vertices = mesh.vertices;
                var normals = mesh.normals;

                // Assert: a rim vertex's normal is half out, half up.
                var checkedRim = 0;
                for (var i = 0; i < vertices.Length; i++)
                {
                    if (vertices[i].y > -0.49f || normals[i].y < -0.5f)
                        continue; // only bottom-rim vertices of the side wall
                    var flat = new Vector3(vertices[i].x, 0f, vertices[i].z);
                    if (flat.magnitude < 0.5f)
                        continue;
                    var expected = (flat.normalized + Vector3.up).normalized;
                    Assert.That(Vector3.Distance(normals[i], expected), Is.LessThan(Tolerance),
                        $"rim vertex {i} at {vertices[i]} has normal {normals[i]}");
                    checkedRim++;
                }
                Assert.That(checkedRim, Is.GreaterThan(0));
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }
    }
}
