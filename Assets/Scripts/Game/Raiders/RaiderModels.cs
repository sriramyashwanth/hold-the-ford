using System.Collections.Generic;
using HoldTheFord.Game.Visual;
using UnityEngine;

namespace HoldTheFord.Game.Raiders
{
    /// <summary>Where a raider model puts its health bar and rings, and how fast it bobs.</summary>
    public struct RaiderLayout
    {
        /// <summary>Health bar height above the feet, in metres.</summary>
        public float BarHeight;
        /// <summary>Health bar width, in metres.</summary>
        public float BarWidth;
        /// <summary>Radius of the chill and ward rings at the feet.</summary>
        public float RingRadius;
        /// <summary>Bob frequency while walking; 0 for flyers.</summary>
        public float Gait;
        /// <summary>The bat-rider's wing hinges and their side (-1 or 1), for flapping.</summary>
        public List<(Transform hinge, float side)> Wings;
    }

    /// <summary>
    /// The look of each raider kind, built from primitives in the brief's palette:
    /// raiders warm rust-red and mustard with readable silhouettes
    /// (design/game-brief.md, "Look"). Models face +z, the way the raider walks.
    /// Port of src/game/raiders/raider_models.gd; positions and sizes are the
    /// Godot numbers (Godot capsule/sphere radius r becomes Unity scale 2r).
    /// </summary>
    public static class RaiderModels
    {
        private static readonly Color Skin = new Color(0.78f, 0.3f, 0.17f);
        private static readonly Color Tunic = new Color(0.86f, 0.66f, 0.2f);
        private static readonly Color Club = new Color(0.4f, 0.26f, 0.14f);
        private static readonly Color BruteSkin = new Color(0.58f, 0.22f, 0.14f);
        private static readonly Color Plate = new Color(0.42f, 0.45f, 0.52f);
        private static readonly Color Fur = new Color(0.5f, 0.48f, 0.46f);
        private static readonly Color FurDark = new Color(0.34f, 0.32f, 0.31f);
        private static readonly Color Wing = new Color(0.37f, 0.16f, 0.23f);
        private static readonly Color WingLight = new Color(0.58f, 0.25f, 0.3f);
        private static readonly Color Robe = new Color(0.82f, 0.44f, 0.16f);
        private static readonly Color RobeDark = new Color(0.62f, 0.31f, 0.1f);
        private static readonly Color Orb = new Color(1f, 0.82f, 0.35f);
        private static readonly Color Bone = new Color(0.94f, 0.89f, 0.77f);
        private static readonly Color Troll = new Color(0.66f, 0.4f, 0.24f);
        private static readonly Color TrollDark = new Color(0.49f, 0.27f, 0.16f);
        private static readonly Color Moss = new Color(0.44f, 0.54f, 0.23f);

        /// <summary>Drawn larger than life so raiders read at the default zoom.</summary>
        public const float BodyScale = 1.6f;
        /// <summary>The war-troll is drawn this much larger than the other raiders.</summary>
        public const float TrollScale = 1.9f;

        /// <summary>Builds the model of raider <paramref name="kind"/> under <paramref name="body"/> and returns its layout.</summary>
        public static RaiderLayout Build(string kind, Transform body, Toon toon)
        {
            body.localScale = Vector3.one * BodyScale;
            var m = new Builder(toon);
            switch (kind)
            {
                case "wolf":
                    WolfRider(m, body);
                    return Layout(1.6f, 0.55f, 0.6f, 16f);
                case "brute":
                    Brute(m, body);
                    return Layout(2.2f, 0.7f, 0.6f, 6f);
                case "bat":
                    var layout = Layout(1.2f, 0.55f, 0.5f, 0f);
                    layout.Wings = BatRider(m, body);
                    return layout;
                case "shaman":
                    Shaman(m, body);
                    return Layout(1.9f, 0.6f, 0.5f, 7f);
                case "troll":
                    body.localScale = Vector3.one * (BodyScale * TrollScale);
                    TrollModel(m, body);
                    return Layout(4f, 1.4f, 1.1f, 4f);
                default:
                    Goblin(m, body, Vector3.zero, 1f);
                    return Layout(1.55f, 0.55f, 0.44f, 9f);
            }
        }

        /// <summary>Beats a bat-rider's wings; <paramref name="time"/> is the raider's clock in seconds.</summary>
        public static void Flap(RaiderLayout layout, float time)
        {
            if (layout.Wings == null)
                return;
            var beat = Mathf.Sin(time * 11f) * 0.6f;
            foreach (var (hinge, side) in layout.Wings)
                hinge.localRotation = Quaternion.Euler(0, 0, side * (0.25f + beat) * Mathf.Rad2Deg);
        }

        private static RaiderLayout Layout(float barHeight, float barWidth, float ring, float gait) =>
            new RaiderLayout { BarHeight = barHeight, BarWidth = barWidth, RingRadius = ring, Gait = gait };

        private static void Goblin(Builder m, Transform body, Vector3 at, float size)
        {
            m.Capsule(body, 0.17f * size, 0.55f * size, Tunic, at + new Vector3(0, 0.3f, 0) * size);
            m.Sphere(body, 0.17f * size, Skin, at + new Vector3(0, 0.7f, 0) * size);
            // Sharp ears, the goblin silhouette.
            foreach (var side in new[] { -1f, 1f })
                m.Cone(body, 0f, 0.06f * size, 0.26f * size, 6, Skin, at + new Vector3(0.2f * side, 0.74f, 0) * size,
                    new Vector3(0, 0, -side * 70f));
            m.Cone(body, 0.05f * size, 0.03f * size, 0.4f * size, 6, Club, at + new Vector3(0.22f, 0.4f, 0.08f) * size,
                new Vector3(-30f, 0, 0));
        }

        private static void WolfRider(Builder m, Transform body)
        {
            // The wolf: a long low body, head and snout forward, pointed ears, a tail.
            m.Capsule(body, 0.16f, 0.75f, Fur, new Vector3(0, 0.3f, 0), new Vector3(90f, 0, 0));
            m.Sphere(body, 0.14f, Fur, new Vector3(0, 0.4f, 0.38f));
            m.Cone(body, 0.04f, 0.08f, 0.18f, 6, FurDark, new Vector3(0, 0.37f, 0.52f), new Vector3(90f, 0, 0));
            foreach (var side in new[] { -1f, 1f })
            {
                m.Cone(body, 0f, 0.05f, 0.14f, 5, FurDark, new Vector3(0.08f * side, 0.55f, 0.36f));
                foreach (var z in new[] { -0.22f, 0.22f })
                    m.Cone(body, 0.035f, 0.035f, 0.24f, 5, FurDark, new Vector3(0.09f * side, 0.12f, z));
            }
            m.Cone(body, 0.02f, 0.06f, 0.3f, 5, Fur, new Vector3(0, 0.38f, -0.44f), new Vector3(-60f, 0, 0));
            // A small goblin rider on its back.
            Goblin(m, body, new Vector3(0, 0.36f, -0.04f), 0.7f);
        }

        private static List<(Transform, float)> BatRider(Builder m, Transform body)
        {
            // A dark bat with broad wine-red wings, a small goblin astride it.
            var wings = new List<(Transform, float)>();
            m.Capsule(body, 0.13f, 0.45f, Wing, Vector3.zero, new Vector3(90f, 0, 0));
            m.Sphere(body, 0.11f, Wing, new Vector3(0, 0.05f, 0.24f));
            foreach (var side in new[] { -1f, 1f })
            {
                m.Cone(body, 0f, 0.04f, 0.12f, 5, WingLight, new Vector3(0.06f * side, 0.17f, 0.25f));
                // Each wing hinges at the body so it can beat.
                var hinge = new GameObject("WingHinge").transform;
                hinge.SetParent(body, false);
                hinge.localPosition = new Vector3(0.1f * side, 0.02f, 0);
                m.Box(hinge, new Vector3(0.6f, 0.03f, 0.32f), Wing, new Vector3(0.3f * side, 0, 0));
                m.Box(hinge, new Vector3(0.35f, 0.035f, 0.18f), WingLight, new Vector3(0.45f * side, 0.01f, -0.12f));
                wings.Add((hinge, side));
            }
            Goblin(m, body, new Vector3(0, 0.08f, -0.02f), 0.6f);
            return wings;
        }

        private static void Shaman(Builder m, Transform body)
        {
            // A goblin in a long orange robe with a bone mask and a glowing staff.
            m.Cone(body, 0.12f, 0.3f, 0.7f, 10, Robe, new Vector3(0, 0.35f, 0));
            m.Cone(body, 0.31f, 0.32f, 0.08f, 10, RobeDark, new Vector3(0, 0.04f, 0));
            m.Sphere(body, 0.17f, Skin, new Vector3(0, 0.82f, 0));
            m.Box(body, new Vector3(0.2f, 0.14f, 0.05f), Bone, new Vector3(0, 0.82f, 0.15f));
            m.Cone(body, 0f, 0.2f, 0.3f, 8, RobeDark, new Vector3(0, 1f, 0));
            foreach (var side in new[] { -1f, 1f })
                m.Cone(body, 0f, 0.06f, 0.26f, 6, Skin, new Vector3(0.2f * side, 0.85f, 0), new Vector3(0, 0, -side * 70f));
            m.Cone(body, 0.025f, 0.03f, 1.2f, 6, Club, new Vector3(0.28f, 0.6f, 0.05f));
            // The glowing orb: unlit, so it reads as a light source.
            m.Glow(body, 0.09f, Orb, new Vector3(0.28f, 1.25f, 0.05f));
        }

        private static void TrollModel(Builder m, Transform body)
        {
            // A hulking mossy troll: thick legs, a broad hunched body, tusks, a log club.
            foreach (var side in new[] { -1f, 1f })
                m.Cone(body, 0.1f, 0.12f, 0.35f, 8, TrollDark, new Vector3(0.14f * side, 0.17f, 0));
            m.Capsule(body, 0.3f, 0.75f, Troll, new Vector3(0, 0.62f, 0), new Vector3(15f, 0, 0));
            m.Sphere(body, 0.2f, Moss, new Vector3(0, 0.9f, -0.15f));
            m.Sphere(body, 0.17f, Troll, new Vector3(0, 0.92f, 0.25f));
            foreach (var side in new[] { -1f, 1f })
            {
                m.Cone(body, 0f, 0.03f, 0.12f, 5, Bone, new Vector3(0.07f * side, 0.88f, 0.38f), new Vector3(-40f, 0, 0));
                m.Cone(body, 0.07f, 0.08f, 0.45f, 8, TrollDark, new Vector3(0.33f * side, 0.6f, 0.05f));
            }
            m.Cone(body, 0.1f, 0.06f, 0.75f, 8, Club, new Vector3(0.38f, 0.55f, 0.2f), new Vector3(-50f, 0, 0));
        }

        private static void Brute(Builder m, Transform body)
        {
            // A big goblin in slate armour: broad body, chest plate, helmet, heavy club.
            m.Capsule(body, 0.27f, 0.8f, BruteSkin, new Vector3(0, 0.42f, 0));
            m.Box(body, new Vector3(0.5f, 0.42f, 0.18f), Plate, new Vector3(0, 0.5f, 0.16f));
            foreach (var side in new[] { -1f, 1f })
                m.Sphere(body, 0.13f, Plate, new Vector3(0.3f * side, 0.68f, 0));
            m.Sphere(body, 0.2f, BruteSkin, new Vector3(0, 0.95f, 0));
            // The helmet: Godot's hemisphere (radius 0.22, height 0.22), as a squashed sphere.
            m.Scaled(body, m.Toon.Sphere, Plate, new Vector3(0, 1f, 0), new Vector3(0.44f, 0.22f, 0.44f));
            foreach (var side in new[] { -1f, 1f })
                m.Cone(body, 0f, 0.07f, 0.28f, 6, BruteSkin, new Vector3(0.24f * side, 0.97f, 0), new Vector3(0, 0, -side * 70f));
            m.Cone(body, 0.09f, 0.05f, 0.6f, 6, Club, new Vector3(0.34f, 0.5f, 0.1f), new Vector3(-30f, 0, 0));
        }

        /// <summary>Part helpers with Godot's mesh vocabulary; frustum meshes are cached per shape.</summary>
        private sealed class Builder
        {
            public readonly Toon Toon;
            private static readonly Dictionary<(float, float, float, int), Mesh> Frustums =
                new Dictionary<(float, float, float, int), Mesh>();

            public Builder(Toon toon)
            {
                Toon = toon;
            }

            public void Sphere(Transform parent, float radius, Color color, Vector3 at) =>
                Scaled(parent, Toon.Sphere, color, at, Vector3.one * (radius * 2f));

            public void Capsule(Transform parent, float radius, float height, Color color, Vector3 at, Vector3 euler = default)
            {
                var part = Toon.Part(parent, "Capsule", Toon.Capsule, color, at, new Vector3(radius * 2f, height * 0.5f, radius * 2f));
                part.transform.localRotation = Quaternion.Euler(euler);
            }

            public void Cone(Transform parent, float top, float bottom, float height, int segments, Color color, Vector3 at,
                Vector3 euler = default)
            {
                var key = (top, bottom, height, segments);
                if (!Frustums.TryGetValue(key, out var mesh) || mesh == null)
                    Frustums[key] = mesh = MeshFactory.Frustum(top, bottom, height, segments);
                var part = Toon.Part(parent, "Cone", mesh, color, at, Vector3.one);
                part.transform.localRotation = Quaternion.Euler(euler);
            }

            public void Box(Transform parent, Vector3 size, Color color, Vector3 at) =>
                Scaled(parent, Toon.Cube, color, at, size);

            public void Scaled(Transform parent, Mesh mesh, Color color, Vector3 at, Vector3 scale) =>
                Toon.Part(parent, mesh.name, mesh, color, at, scale);

            public void Glow(Transform parent, float radius, Color color, Vector3 at) =>
                Toon.Part(parent, "Glow", Toon.Sphere, Toon.Flat(color), at, Vector3.one * (radius * 2f), false);
        }
    }
}
