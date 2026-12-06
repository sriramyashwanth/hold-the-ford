using System;
using System.Collections.Generic;
using HoldTheFord.Game.Visual;
using HoldTheFord.Systems.Economy;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HoldTheFord.Game.Towers
{
    /// <summary>
    /// Places towers with the mouse: while active, a ghost of the chosen tower and its
    /// range follow the pointer over the ground; left-click places it if the spot is
    /// open and affordable, right-click or Esc cancels (design/game-brief.md,
    /// "Features": range circle, snap-and-thud placement).
    /// Port of src/game/placement/tower_placer.gd. The price above the ghost is
    /// drawn by the HUD from <see cref="Spot"/> and <see cref="Affordable"/>.
    /// </summary>
    public sealed class TowerPlacer : MonoBehaviour
    {
        private static readonly Color OkColor = new Color(0.85f, 1f, 0.85f, 0.28f);
        private static readonly Color BadColor = new Color(1f, 0.3f, 0.25f, 0.32f);
        private static readonly Color RimColor = new Color(1f, 1f, 1f, 0.8f);
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        /// <summary>Raised after a tower is placed and paid for.</summary>
        public event Action<Tower> OnPlaced;

        /// <summary>True while the player is choosing where to place a tower.</summary>
        public bool Active { get; private set; }
        /// <summary>The tower being placed.</summary>
        public TowerKind Kind { get; private set; }
        /// <summary>Where the preview stands, on the ground.</summary>
        public Vector3 Spot => _spot;
        /// <summary>True when the tower being placed can be paid for.</summary>
        public bool Affordable => _purse.CanAfford(CostOf(Kind));
        /// <summary>
        /// Asked with the pointer's screen position before a preview move or a click;
        /// true means the pointer is over the HUD, so placement ignores it.
        /// </summary>
        public Func<Vector2, bool> PointerBlocked { get; set; }

        /// <summary>The frame a right-click cancelled placement, or -1; the camera skips that press.</summary>
        public int CancelPressFrame { get; private set; } = -1;

        /// <summary>Every tower placed so far.</summary>
        public IReadOnlyList<Tower> Towers => _towers;

        private readonly List<Tower> _towers = new List<Tower>();
        private readonly List<Vector3> _towerSpots = new List<Vector3>();
        private readonly Dictionary<TowerKind, GameObject> _ghosts = new Dictionary<TowerKind, GameObject>();
        private readonly Dictionary<TowerKind, Mesh> _rims = new Dictionary<TowerKind, Mesh>();
        private TowerContext _context;
        private Camera _camera;
        private GoldPurse _purse;
        private Transform _towerRoot;
        private Transform _preview;
        private Transform _disc;
        private Material _discMaterial;
        private MeshFilter _rim;
        private Material _rimMaterial;
        private Vector3 _spot;

        /// <summary>Injects everything placement needs; placed towers go under <paramref name="towerRoot"/>.</summary>
        public void Setup(Camera viewer, GoldPurse purse, Transform towerRoot, TowerContext context)
        {
            _camera = viewer;
            _purse = purse;
            _towerRoot = towerRoot;
            _context = context;
            var toon = context.Toon;

            _preview = new GameObject("Preview").transform;
            _preview.SetParent(transform, false);
            // A unit-radius disc scaled to the range, and a thin rim at its edge.
            _discMaterial = toon.Ghost(OkColor);
            _disc = toon.Part(_preview, "RangeDisc", toon.Frustum(1f, 1f, 0.02f, 48), _discMaterial,
                new Vector3(0, 0.06f, 0), Vector3.one, false).transform;
            _rimMaterial = toon.Ghost(RimColor);
            _rim = toon.Part(_preview, "RangeRim", toon.Cube, _rimMaterial, new Vector3(0, 0.07f, 0), Vector3.one, false)
                .GetComponent<MeshFilter>();
            foreach (TowerKind kind in Enum.GetValues(typeof(TowerKind)))
            {
                var ghost = new GameObject($"Ghost ({kind})");
                ghost.transform.SetParent(_preview, false);
                TowerModels.Build(kind, ghost.transform, toon);
                _ghosts[kind] = ghost;
            }
            _preview.gameObject.SetActive(false);
        }

        /// <summary>Gold cost of a tower of <paramref name="kind"/>.</summary>
        public int CostOf(TowerKind kind) => TowerRules.Cost(_context.Tuning, kind);

        /// <summary>Starts choosing a spot for a new tower of <paramref name="kind"/>.</summary>
        public void Begin(TowerKind kind)
        {
            Kind = kind;
            Active = true;
            _preview.gameObject.SetActive(true);
            foreach (var pair in _ghosts)
                pair.Value.SetActive(pair.Key == kind);
            var range = TowerRules.Range(_context.Tuning, kind);
            _disc.localScale = new Vector3(range, 1f, range);
            if (!_rims.TryGetValue(kind, out var rim))
                _rims[kind] = rim = MeshFactory.Ring(range - 0.04f, range, 0.02f, 64);
            _rim.sharedMesh = rim;
            Refresh();
        }

        /// <summary>Stops choosing without placing.</summary>
        public void Cancel()
        {
            Active = false;
            _preview.gameObject.SetActive(false);
        }

        /// <summary>Moves the preview to <paramref name="point"/> on the ground.</summary>
        public void PreviewAt(Vector3 point)
        {
            _spot = new Vector3(point.x, 0f, point.z);
            _preview.position = _spot;
            Refresh();
        }

        /// <summary>
        /// Places and pays for a tower of <paramref name="kind"/> at <paramref name="point"/>
        /// if the spot is open and the gold is there. Returns true when a tower was placed.
        /// </summary>
        public bool PlaceAt(Vector3 point, TowerKind kind)
        {
            var spot = new Vector3(point.x, 0f, point.z);
            if (!CanPlace(spot) || !_purse.Spend(CostOf(kind)))
                return false;
            var go = new GameObject($"Tower ({kind})");
            go.transform.SetParent(_towerRoot, false);
            go.transform.position = spot;
            Tower tower = kind switch
            {
                TowerKind.Stone => go.AddComponent<StoneThrower>(),
                TowerKind.Frost => go.AddComponent<FrostShrine>(),
                _ => go.AddComponent<ArcherTower>(),
            };
            tower.Setup(_context);
            tower.Drop();
            _towers.Add(tower);
            _towerSpots.Add(spot);
            OnPlaced?.Invoke(tower);
            return true;
        }

        private void Update()
        {
            if (!Active)
                return;
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            if (mouse != null && mouse.rightButton.wasPressedThisFrame)
            {
                CancelPressFrame = Time.frameCount;
                Cancel();
                return;
            }
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                Cancel();
                return;
            }
            if (mouse == null)
                return;
            var screen = mouse.position.ReadValue();
            if (PointerBlocked != null && PointerBlocked(screen))
                return;
            // Follow the pointer only when it moves (Godot reacts to motion events),
            // so a preview set by code stays put under a still mouse.
            var moved = mouse.delta.ReadValue() != Vector2.zero;
            var click = mouse.leftButton.wasPressedThisFrame;
            if ((!moved && !click) || !GroundPoint(screen, out var ground))
                return;
            PreviewAt(ground);
            if (click && PlaceAt(ground, Kind))
                Cancel();
        }

        private bool GroundPoint(Vector2 screen, out Vector3 point)
        {
            var ray = _camera.ScreenPointToRay(screen);
            if (new Plane(Vector3.up, 0f).Raycast(ray, out var distance))
            {
                point = ray.GetPoint(distance);
                return true;
            }
            point = default;
            return false;
        }

        private bool CanPlace(Vector3 spot) =>
            _context.Map.Ground.CanBuildAt(spot, _towerSpots, _context.Tuning.RoadClearance, _context.Tuning.TowerSpacing);

        private void Refresh()
        {
            var ok = CanPlace(_spot) && _purse.CanAfford(CostOf(Kind));
            _discMaterial.SetColor(BaseColor, ok ? OkColor : BadColor);
        }
    }
}
