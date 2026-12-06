using System.Collections.Generic;
using HoldTheFord.Game.Visual;
using HoldTheFord.Systems.Combat;
using UnityEngine;

namespace HoldTheFord.Game.Map
{
    /// <summary>
    /// The river valley, built from primitives: grass, a river crossing the middle
    /// with a pale shallow ford, a dirt road from the forest on the left to the
    /// village on the right, trees and huts (design/game-brief.md, "Look").
    /// Port of src/game/map/ford_map.gd. Placement rules live in <see cref="FordGround"/>.
    /// </summary>
    public sealed class FordMap : MonoBehaviour
    {
        /// <summary>Half the road's width, in metres.</summary>
        public const float RoadHalfWidth = 0.7f;

        private static readonly Color Grass = new Color(0.44f, 0.68f, 0.3f);
        private static readonly Color Hill = new Color(0.36f, 0.6f, 0.27f);
        private static readonly Color Earth = new Color(0.66f, 0.5f, 0.3f);
        private static readonly Color Water = new Color(0.2f, 0.5f, 0.86f);
        private static readonly Color FordColor = new Color(0.62f, 0.82f, 0.86f);
        private static readonly Color Ripple = new Color(0.92f, 0.97f, 1f);
        private static readonly Color Ice = new Color(0.9f, 0.97f, 1f, 0.85f);
        private static readonly Color IceCrack = new Color(0.55f, 0.8f, 0.95f, 0.9f);
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color Trunk = new Color(0.45f, 0.3f, 0.18f);
        private static readonly Color Leaves = new Color(0.2f, 0.46f, 0.22f);
        private static readonly Color Wall = new Color(0.9f, 0.82f, 0.62f);
        private static readonly Color Thatch = new Color(0.8f, 0.6f, 0.25f);
        private static readonly Color MarkerGlow = new Color(1f, 0.55f, 0.15f);

        /// <summary>
        /// Godot map space to Unity map space: Godot is right-handed with +z toward the
        /// viewer, Unity left-handed with +z away, so z is negated. Literal positions
        /// below keep the Godot numbers so they can be checked against ford_map.gd.
        /// </summary>
        public static Vector3 G(float x, float y, float z) => new Vector3(x, y, -z);

        /// <summary>The road, the river and the obstacles: where towers may stand.</summary>
        public FordGround Ground { get; private set; }

        /// <summary>The raiders' path, start (forest edge) to end (village).</summary>
        public RoadPath Road => Ground.Road;

        /// <summary>The ford's ice; frost shrines freeze it, wading raiders read it.</summary>
        public FordIce IceState { get; } = new FordIce();

        /// <summary>Centre of the ford, where the road crosses the river.</summary>
        public Vector3 FordCenter { get; private set; }

        /// <summary>Where flyers enter: the left edge, north of the road.</summary>
        public Vector3 FlyStart { get; } = G(-17.5f, 0, -7.5f);

        /// <summary>Where flyers aim: the end of the road, in the village.</summary>
        public Vector3 FlyEnd { get; private set; }

        private Toon _toon;
        private GameObject _iceSheet;
        private Material _iceMaterial;
        private Material _crackMaterial;

        /// <summary>The road's control points (Godot coordinates, z negated).</summary>
        public static IReadOnlyList<Vector3> RoadPoints() => new[]
        {
            G(-16.5f, 0, -3.5f), G(-11f, 0, -5f), G(-6f, 0, -2f), G(-2.5f, 0, 0.5f),
            G(2.5f, 0, 1.5f), G(6.5f, 0, 4f), G(11f, 0, 2.5f), G(14.2f, 0, 0f),
        };

        /// <summary>Builds every piece of the map. Call once.</summary>
        public void Build(Toon toon)
        {
            _toon = toon;
            Ground = new FordGround(new RoadPath(RoadPoints()));
            FlyEnd = Road.SampleAt(Road.Length);
            BuildGround();
            BuildRiver();
            BuildRoad();
            BuildForest();
            BuildVillage();
            BuildEntranceMarker();
        }

        private void OnDestroy()
        {
            // The ice's see-through materials are its own (Toon.Ghost does not share).
            if (_iceMaterial != null)
                Destroy(_iceMaterial);
            if (_crackMaterial != null)
                Destroy(_crackMaterial);
        }

        private void Update()
        {
            if (_iceSheet == null)
                return;
            IceState.Tick(Time.deltaTime);
            // Fade the sheet out over the ice's last half second. As in Godot, only
            // the sheet fades: the cracks stay until the ice is gone.
            var strength = IceState.Strength;
            _iceSheet.SetActive(strength > 0f);
            var c = Ice;
            c.a = Ice.a * strength;
            _iceMaterial.SetColor(BaseColor, c);
        }

        private void BuildGround()
        {
            _toon.Box(transform, "Grass", new Vector3(36, 0.4f, 26), Grass, new Vector3(0, -0.2f, 0), false, outline: false);
            // Chunky rounded hills at the edges, clear of the road: (centre, radii).
            var hills = new[]
            {
                (G(-11, 0, 9.5f), new Vector3(4.5f, 1.2f, 3f)),
                (G(8, 0, -10.5f), new Vector3(5f, 1.4f, 3f)),
                (G(-3.5f, 0, -11), new Vector3(3.5f, 1f, 2.5f)),
                (G(12.5f, 0, 9.5f), new Vector3(4f, 1.1f, 3f)),
                (G(4.5f, 0, 10.5f), new Vector3(3f, 0.8f, 2f)),
            };
            foreach (var (centre, radii) in hills)
                _toon.Part(transform, "Hill", _toon.Sphere, Hill, centre, radii * 2f, false, outline: false);
        }

        private void BuildRiver()
        {
            var width = FordGround.RiverXMax - FordGround.RiverXMin;
            _toon.Box(transform, "River", new Vector3(width, 0.1f, 26), Water, new Vector3(0, -0.02f, 0), false, outline: false);
            // Darker banks so the river edge reads.
            foreach (var x in new[] { FordGround.RiverXMin, FordGround.RiverXMax })
                _toon.Box(transform, "Bank", new Vector3(0.25f, 0.12f, 26), Toon.Darkened(Earth, 0.2f), new Vector3(x, 0, 0), false, outline: false);
            // The ford: a pale shallow crossing where the road meets the river.
            var crossing = Road.ClosestPoint(G(0, 0, 1));
            FordCenter = new Vector3(0, 0, crossing.z);
            _toon.Box(transform, "Ford", new Vector3(width, 0.1f, 3f), FordColor, new Vector3(0, 0.01f, crossing.z), false, outline: false);
            // Ripple stripes across the ford.
            for (var i = 0; i < 4; i++)
            {
                var z = crossing.z - 1.2f + i * 0.8f;
                _toon.Box(transform, "Ripple", new Vector3(width * 0.8f, 0.02f, 0.06f), Ripple, new Vector3(0, 0.07f, z), false, outline: false);
            }
            BuildIce(width, crossing.z);
        }

        private void BuildIce(float width, float z)
        {
            // The frozen ford: a pale, see-through, crackled sheet over the crossing,
            // shown while frozen. Unlit and see-through, as Godot's Toon.ghost.
            // An unscaled parent, so the cracks are not stretched by the sheet's size.
            _iceSheet = new GameObject("Ice");
            _iceSheet.transform.SetParent(transform, false);
            _iceSheet.transform.localPosition = new Vector3(0, 0.1f, z);
            _iceMaterial = _toon.Ghost(Ice);
            _toon.Part(_iceSheet.transform, "Sheet", _toon.Cube, _iceMaterial, Vector3.zero, new Vector3(width + 0.2f, 0.06f, 3.4f), false);
            var crackMaterial = _crackMaterial = _toon.Ghost(IceCrack);
            var rng = new System.Random(11);
            for (var i = 0; i < 7; i++)
            {
                var crack = new GameObject("Crack").transform;
                crack.SetParent(_iceSheet.transform, false);
                crack.localPosition = new Vector3(Range(rng, -1f, 1f), 0.04f, Range(rng, -1.3f, 1.3f));
                crack.localRotation = Quaternion.Euler(0, Range(rng, 0f, 180f), 0);
                _toon.Part(crack, "Line", _toon.Cube, crackMaterial, Vector3.zero, new Vector3(Range(rng, 0.6f, 1.6f), 0.02f, 0.04f), false);
            }
            _iceSheet.SetActive(false);
        }

        private void BuildRoad()
        {
            var samples = new List<Vector3>();
            for (var d = 0f; d < Road.Length; d += 0.4f)
                samples.Add(Road.SampleAt(d));
            samples.Add(Road.SampleAt(Road.Length));
            var mesh = MeshFactory.Ribbon(samples, RoadHalfWidth, 0.03f);
            _toon.Part(transform, "Road", mesh, _toon.Matte(Earth, true), Vector3.zero, Vector3.one, false);
        }

        private void BuildForest()
        {
            var rng = new System.Random(7);
            var placed = 0;
            var tries = 0;
            while (placed < 34 && tries < 600)
            {
                tries++;
                // Dense on the left (the forest the raiders come from), sparse elsewhere.
                var x = placed < 22 ? Range(rng, -17.5f, -9f) : Range(rng, -17.5f, 17.5f);
                var p = new Vector3(x, 0, Range(rng, -12f, 12f));
                if (p.x > FordGround.RiverXMin - 0.8f && p.x < FordGround.RiverXMax + 0.8f)
                    continue;
                if (FordGround.FlatDistance(p, Road.ClosestPoint(p)) < 1.8f)
                    continue;
                if (p.x > 10.5f && Mathf.Abs(p.z) < 5f)
                    continue; // leave the village clear
                AddTree(p, Range(rng, 0.8f, 1.25f));
                placed++;
            }
        }

        private void AddTree(Vector3 position, float size)
        {
            var tree = new GameObject("Tree").transform;
            tree.SetParent(transform, false);
            tree.localPosition = position;
            tree.localScale = Vector3.one * size;
            _toon.Part(tree, "Trunk", MeshFactory.Frustum(0.12f, 0.15f, 0.6f, 8), Trunk, new Vector3(0, 0.3f, 0), Vector3.one);
            _toon.Part(tree, "Leaves", MeshFactory.Frustum(0f, 0.6f, 1.2f, 10), Leaves, new Vector3(0, 1.05f, 0), Vector3.one);
            _toon.Part(tree, "Crown", MeshFactory.Frustum(0f, 0.45f, 0.9f, 10), Toon.Lightened(Leaves, 0.1f),
                new Vector3(0, 1.55f, 0), Vector3.one);
            Ground.AddBlocker(position, 0.8f * size);
        }

        private void BuildVillage()
        {
            var huts = new[] { G(14f, 0, -2.6f), G(15.6f, 0, 1.4f), G(12.6f, 0, 3f), G(16f, 0, -1f) };
            var roof = MeshFactory.Prism(new Vector3(1.6f, 0.8f, 1.3f));
            foreach (var p in huts)
            {
                var hut = new GameObject("Hut").transform;
                hut.SetParent(transform, false);
                hut.localPosition = p;
                // Godot's rotation.y = x * 0.7 rad; the z flip reverses its sense.
                hut.localRotation = Quaternion.Euler(0, -p.x * 0.7f * Mathf.Rad2Deg, 0);
                _toon.Box(hut, "Walls", new Vector3(1.3f, 0.8f, 1.1f), Wall, new Vector3(0, 0.4f, 0));
                _toon.Part(hut, "Roof", roof, Thatch, new Vector3(0, 1.2f, 0), Vector3.one);
                _toon.Box(hut, "Door", new Vector3(0.3f, 0.45f, 0.05f), Trunk, new Vector3(0, 0.23f, -0.56f));
                Ground.AddBlocker(p, 1.2f);
            }
            // Gate posts where the road enters the village.
            var gate = Road.SampleAt(Road.Length - 1.2f);
            var post = MeshFactory.Frustum(0.1f, 0.12f, 1.2f, 8);
            foreach (var dz in new[] { -1f, 1f })
                _toon.Part(transform, "GatePost", post, Trunk, gate + new Vector3(0, 0.6f, dz), Vector3.one);
        }

        private void BuildEntranceMarker()
        {
            // The glowing marker at the forest edge where raiders appear.
            var start = Road.SampleAt(1f);
            _toon.Part(transform, "EntranceMarker", MeshFactory.Ring(0.55f, 0.75f, 0.06f, 32), _toon.Flat(MarkerGlow),
                start + new Vector3(0, 0.08f, 0), Vector3.one, false);
        }

        private static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
