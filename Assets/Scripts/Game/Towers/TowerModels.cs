using HoldTheFord.Game.Visual;
using UnityEngine;

namespace HoldTheFord.Game.Towers
{
    /// <summary>
    /// The three towers' looks, built from flat-coloured parts; the placement ghost
    /// reuses them. Ported from the build_model functions in src/game/towers/,
    /// keeping Godot's local numbers (each tower is symmetric enough that the
    /// flipped z axis only moves a banner to the other side).
    /// </summary>
    public static class TowerModels
    {
        private static readonly Color Stone = new Color(0.5f, 0.52f, 0.58f);
        private static readonly Color ArcherWood = new Color(0.62f, 0.43f, 0.25f);
        private static readonly Color Roof = new Color(0.3f, 0.34f, 0.42f);
        private static readonly Color Banner = new Color(0.2f, 0.42f, 0.92f);
        private static readonly Color ThrowerWood = new Color(0.72f, 0.5f, 0.28f);
        private static readonly Color Rock = new Color(0.52f, 0.5f, 0.48f);
        private static readonly Color Slate = new Color(0.46f, 0.5f, 0.58f);
        private static readonly Color ShrineStone = new Color(0.62f, 0.65f, 0.72f);
        private static readonly Color Frost = new Color(0.5f, 0.91f, 1f);
        private static readonly Color FrostGlow = new Color(0.35f, 0.85f, 1f);
        private const float FrostGlowEnergy = 0.8f;

        /// <summary>The stone-thrower is drawn a little larger so its squat frame reads.</summary>
        public const float StoneModelScale = 1.3f;
        /// <summary>The throwing arm's resting pitch, degrees (bucket low at the back).</summary>
        public const float ArmRest = 35f;

        /// <summary>Builds the tower of <paramref name="kind"/> under <paramref name="root"/>; returns its moving part (arm or crystal), or null.</summary>
        public static Transform Build(TowerKind kind, Transform root, Toon toon) => kind switch
        {
            TowerKind.Stone => BuildStoneThrower(root, toon),
            TowerKind.Frost => BuildFrostShrine(root, toon),
            _ => BuildArcher(root, toon),
        };

        /// <summary>The archer tower: stone base, wooden room, slate spire and a banner.</summary>
        public static Transform BuildArcher(Transform root, Toon toon)
        {
            toon.Part(root, "Base", toon.Frustum(0.48f, 0.58f, 0.5f, 10), Stone, new Vector3(0, 0.25f, 0), Vector3.one);
            toon.Box(root, "Room", new Vector3(0.72f, 0.8f, 0.72f), ArcherWood, new Vector3(0, 0.9f, 0));
            toon.Part(root, "Roof", toon.Frustum(0f, 0.62f, 0.55f, 4), Roof, new Vector3(0, 1.58f, 0), Vector3.one);
            toon.Part(root, "Pole", toon.Frustum(0.025f, 0.025f, 0.6f, 6), ArcherWood, new Vector3(0, 2.05f, 0), Vector3.one, outline: false);
            toon.Box(root, "Banner", new Vector3(0.03f, 0.22f, 0.3f), Banner, new Vector3(0, 2.2f, 0.16f));
            return null;
        }

        /// <summary>The stone-thrower: a squat frame with a throwing arm; returns the arm's hinge.</summary>
        public static Transform BuildStoneThrower(Transform root, Toon toon)
        {
            var parent = new GameObject("Model").transform;
            parent.SetParent(root, false);
            parent.localScale = Vector3.one * StoneModelScale;
            toon.Part(parent, "Base", toon.Frustum(0.55f, 0.62f, 0.45f, 10), Stone, new Vector3(0, 0.22f, 0), Vector3.one);
            foreach (var side in new[] { -1f, 1f })
                toon.Box(parent, "Post", new Vector3(0.12f, 0.8f, 0.12f), ThrowerWood, new Vector3(0.3f * side, 0.85f, 0));
            toon.Box(parent, "Axle", new Vector3(0.72f, 0.1f, 0.1f), ThrowerWood, new Vector3(0, 1.2f, 0));
            var arm = new GameObject("Arm").transform;
            arm.SetParent(parent, false);
            arm.localPosition = new Vector3(0, 1.2f, 0);
            // A pitch keeps its sign from Godot to Unity: +x tips +z downward in both.
            arm.localRotation = Quaternion.Euler(ArmRest, 0, 0);
            toon.Box(arm, "Beam", new Vector3(0.09f, 0.09f, 1.2f), ThrowerWood, new Vector3(0, 0, 0.35f));
            toon.Part(arm, "Bucket", toon.Frustum(0.2f, 0.13f, 0.15f, 8), ThrowerWood, new Vector3(0, 0.08f, 0.9f), Vector3.one);
            toon.Part(arm, "Rock", toon.Sphere, Rock, new Vector3(0, 0.2f, 0.9f), Vector3.one * 0.3f);
            toon.Part(parent, "Pole", toon.Frustum(0.025f, 0.025f, 0.7f, 6), ThrowerWood, new Vector3(0.42f, 1.05f, 0.3f), Vector3.one, outline: false);
            toon.Box(parent, "Banner", new Vector3(0.03f, 0.22f, 0.3f), Banner, new Vector3(0.42f, 1.3f, 0.46f));
            return arm;
        }

        /// <summary>The frost shrine: a slate plinth, three pillars and a floating crystal; returns the crystal.</summary>
        public static Transform BuildFrostShrine(Transform root, Toon toon)
        {
            toon.Part(root, "Plinth", toon.Frustum(0.55f, 0.62f, 0.3f, 8), Slate, new Vector3(0, 0.15f, 0), Vector3.one);
            toon.Part(root, "Step", toon.Frustum(0.42f, 0.48f, 0.2f, 8), ShrineStone, new Vector3(0, 0.4f, 0), Vector3.one);
            for (var i = 0; i < 3; i++)
            {
                var angle = Mathf.PI * 2f * i / 3f;
                toon.Box(root, "Pillar", new Vector3(0.14f, 0.75f, 0.14f), Slate,
                    new Vector3(Mathf.Cos(angle) * 0.32f, 0.85f, Mathf.Sin(angle) * 0.32f));
            }
            // Godot's 4-sided, 2-ring sphere is an octahedron: two square cones.
            var crystal = new GameObject("Crystal").transform;
            crystal.SetParent(root, false);
            crystal.localPosition = new Vector3(0, 1.55f, 0);
            // Lit frost with its own glow, and outlined, as Godot's Toon.material(FROST)
            // with emission (0.35, 0.85, 1) at 0.8.
            var glow = toon.Glowing(Frost, FrostGlow, FrostGlowEnergy);
            var cone = toon.Frustum(0f, 0.22f, 0.3f, 4);
            toon.Part(crystal, "Top", cone, glow, new Vector3(0, 0.15f, 0), Vector3.one, outline: true);
            var bottom = toon.Part(crystal, "Bottom", cone, glow, new Vector3(0, -0.15f, 0), Vector3.one, outline: true);
            bottom.transform.localRotation = Quaternion.Euler(180f, 0, 0);
            toon.Part(root, "Pole", toon.Frustum(0.025f, 0.025f, 0.6f, 6), ShrineStone, new Vector3(0.5f, 0.6f, 0), Vector3.one, outline: false);
            toon.Box(root, "Banner", new Vector3(0.03f, 0.22f, 0.3f), Banner, new Vector3(0.5f, 0.8f, 0.16f));
            return crystal;
        }
    }
}
