using System;
using System.Collections;
using HoldTheFord.Data;
using HoldTheFord.Game.Map;
using HoldTheFord.Game.Towers;
using HoldTheFord.Game.Visual;
using UnityEngine;

namespace HoldTheFord.Game.Raiders
{
    /// <summary>
    /// A raider of any kind on the map: walks the road to the village, wades
    /// slowly through the ford, flies straight if it is a bat-rider, shows its
    /// health, chill and ward, and squashes when it dies. Its rules are in
    /// <see cref="RaiderState"/>; its stats come from <see cref="FordTuning"/>.
    /// Port of src/game/raiders/raider.gd.
    /// </summary>
    public sealed class Raider : MonoBehaviour, ITowerTarget
    {
        private static readonly Color BarBack = new Color(0.1f, 0.08f, 0.08f);
        private static readonly Color BarFill = new Color(0.4f, 0.9f, 0.3f);
        private static readonly Color ChillRing = new Color(0.5f, 0.92f, 1f);
        private static readonly Color WardRing = new Color(1f, 0.82f, 0.3f);
        private static readonly Color AuraDash = new Color(1f, 0.82f, 0.35f);

        /// <summary>Raised once when hit points reach 0.</summary>
        public event Action<Raider> OnDied;
        /// <summary>Raised once when it reaches the end of its route.</summary>
        public event Action<Raider> OnLeaked;

        /// <summary>The raider kind: "goblin", "wolf", "brute", "bat", "shaman" or "troll".</summary>
        public string Kind { get; private set; }
        /// <summary>The raider's rules: hit points, progress, chill, ward.</summary>
        public RaiderState State { get; private set; }
        /// <summary>Gold paid for the kill.</summary>
        public int Bounty { get; private set; }
        /// <summary>Lives lost when it reaches the village.</summary>
        public int LivesCost { get; private set; }
        /// <summary>True for flyers: they skip the road and ford, and stones cannot hit them.</summary>
        public bool Flying { get; private set; }
        /// <summary>The shaman's ward radius in metres; 0 for every other kind.</summary>
        public float Aura { get; private set; }
        /// <summary>False once dead or leaked.</summary>
        public bool Alive => State != null && State.Alive;
        /// <summary>World position (towers aim here).</summary>
        public Vector3 Position => transform.position;
        /// <summary>Share of the route covered, 0 to 1.</summary>
        public float ProgressRatio => State.ProgressRatio;

        private FordMap _map;
        private Camera _camera;
        private float _fordSlow;
        private float _frozenSlow;
        private float _flyHeight;
        private RaiderLayout _layout;
        private Transform _body;
        private Transform _bar;
        private Transform _barFill;
        private GameObject _chillRing;
        private GameObject _wardRing;
        private float _time;

        /// <summary>
        /// Builds the raider of <paramref name="kind"/> with <paramref name="stats"/>,
        /// the wave's <paramref name="hpMultiplier"/>, on <paramref name="map"/>.
        /// The health bar turns to face <paramref name="viewer"/>.
        /// </summary>
        public void Setup(string kind, RaiderStats stats, double hpMultiplier, FordMap map, float fordSlow,
            float frozenSlow, Toon toon, Camera viewer)
        {
            Kind = kind;
            _map = map;
            _camera = viewer;
            _fordSlow = fordSlow;
            _frozenSlow = frozenSlow;
            Bounty = stats.Bounty;
            LivesCost = stats.LivesCost;
            Flying = stats.Flying;
            Aura = stats.Aura;
            _flyHeight = stats.FlyHeight;
            State = new RaiderState(stats, hpMultiplier, RouteLength());

            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);
            _layout = RaiderModels.Build(kind, _body, toon);
            BuildHealthBar(toon);
            _chillRing = FootRing(toon, _layout.RingRadius, ChillRing);
            _wardRing = FootRing(toon, _layout.RingRadius + 0.1f, WardRing);
            if (Aura > 0f)
                BuildAura(toon);
            transform.position = RoutePoint(0f);
        }

        /// <summary>Slows the raider to <paramref name="multiplier"/> for <paramref name="duration"/> seconds.</summary>
        public void Chill(float multiplier, float duration) => State.ApplyChill(multiplier, duration);

        /// <summary>Marks the raider as inside (or outside) another shaman's ward; shown as a gold ring.</summary>
        public void SetWarded(bool warded)
        {
            State.Warded = warded && State.Alive;
            _wardRing.SetActive(State.Warded);
        }

        /// <summary>Deals <paramref name="amount"/> damage through the ward and armour rules; raises OnDied on the killing hit.</summary>
        public void TakeDamage(float amount, bool ignoresArmor = false)
        {
            if (!State.Alive)
                return;
            var killed = State.TakeDamage(amount, ignoresArmor);
            _bar.gameObject.SetActive(true);
            _barFill.localScale = new Vector3(State.HealthRatio, 1f, 1f);
            if (!killed)
                return;
            _bar.gameObject.SetActive(false);
            _wardRing.SetActive(false);
            _chillRing.SetActive(false);
            OnDied?.Invoke(this);
            StartCoroutine(Squash());
        }

        private void Update()
        {
            if (State == null || !State.Alive)
                return;
            _time += Time.deltaTime;
            var wading = !Flying && FordGround.IsInFord(transform.position);
            var wadingMultiplier = wading ? _map.IceState.WadingMultiplier(_fordSlow, _frozenSlow) : 1f;
            if (State.Advance(Time.deltaTime, wadingMultiplier))
            {
                OnLeaked?.Invoke(this);
                Destroy(gameObject);
                return;
            }
            _chillRing.SetActive(State.Chilled);

            var here = RoutePoint(State.Progress);
            var ahead = RoutePoint(Mathf.Min(State.Progress + 0.3f, State.RouteLength));
            var dir = ahead - here;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(dir);
            if (Flying)
            {
                // Flyers drift up and down; their wings beat.
                here.y += Mathf.Sin(_time * 1.3f) * 0.25f;
                RaiderModels.Flap(_layout, _time);
            }
            else
            {
                // Wading raiders sink into the shallows; walkers bob in step.
                _body.localPosition = new Vector3(0, (wading ? -0.14f : 0f) + Mathf.Abs(Mathf.Sin(_time * _layout.Gait)) * 0.05f, 0);
            }
            transform.position = here;
        }

        private void LateUpdate()
        {
            if (_bar != null && _camera != null)
                _bar.rotation = _camera.transform.rotation;
        }

        private float RouteLength() => Flying ? Vector3.Distance(_map.FlyStart, _map.FlyEnd) : _map.Road.Length;

        private Vector3 RoutePoint(float distance)
        {
            if (!Flying)
                return _map.Road.SampleAt(distance);
            var p = Vector3.Lerp(_map.FlyStart, _map.FlyEnd, distance / Mathf.Max(RouteLength(), 0.001f));
            p.y = _flyHeight;
            return p;
        }

        private IEnumerator Squash()
        {
            var start = transform.localScale;
            var end = new Vector3(1.3f, 0.05f, 1.3f);
            for (var t = 0f; t < 0.25f; t += Time.deltaTime)
            {
                transform.localScale = Vector3.Lerp(start, end, t / 0.25f);
                yield return null;
            }
            Destroy(gameObject);
        }

        private void BuildHealthBar(Toon toon)
        {
            // Hidden until first hit; turned to face the camera each frame.
            _bar = new GameObject("HealthBar").transform;
            _bar.SetParent(transform, false);
            _bar.localPosition = new Vector3(0, _layout.BarHeight, 0);
            var height = 0.08f * _layout.BarWidth / 0.55f;
            toon.Part(_bar, "Back", toon.Cube, toon.Flat(BarBack), Vector3.zero, new Vector3(_layout.BarWidth, height, 0.01f), false);
            _barFill = new GameObject("FillPivot").transform;
            _barFill.SetParent(_bar, false);
            _barFill.localPosition = new Vector3(0, 0, -0.01f);
            toon.Part(_barFill, "Fill", toon.Cube, toon.Flat(BarFill), Vector3.zero, new Vector3(_layout.BarWidth, height, 0.01f), false);
            _bar.gameObject.SetActive(false);
        }

        private GameObject FootRing(Toon toon, float radius, Color color)
        {
            // A thin ring at the feet: frost-cyan while chilled, gold while warded.
            var ring = toon.Part(transform, "Ring", MeshFactory.Ring(radius - 0.12f, radius, 0.03f, 24), toon.Flat(color),
                new Vector3(0, 0.05f, 0), Vector3.one, false);
            ring.SetActive(false);
            return ring;
        }

        private void BuildAura(Toon toon)
        {
            // The shaman's ward: a dashed gold circle on the ground, the ward's size.
            const int dashes = 18;
            for (var i = 0; i < dashes; i++)
            {
                var angle = Mathf.PI * 2f * i / dashes;
                var dash = toon.Part(transform, "AuraDash", toon.Cube, toon.Flat(AuraDash),
                    new Vector3(Mathf.Cos(angle) * Aura, 0.06f, Mathf.Sin(angle) * Aura),
                    new Vector3(0.05f, 0.02f, Aura * Mathf.PI * 2f / dashes * 0.55f), false);
                // Tangent to the circle; z-up-to-tangent in Unity's left-handed yaw.
                dash.transform.localRotation = Quaternion.Euler(0, -angle * Mathf.Rad2Deg, 0);
            }
        }
    }
}
