using System;
using System.Collections.Generic;
using System.Globalization;
using HoldTheFord.Data;
using HoldTheFord.Game.CameraRig;
using HoldTheFord.Game.Map;
using HoldTheFord.Game.Raiders;
using HoldTheFord.Game.Visual;
using HoldTheFord.Systems.Combat;
using HoldTheFord.Systems.Economy;
using HoldTheFord.Systems.Lives;
using HoldTheFord.Systems.Waves;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace HoldTheFord.Game
{
    /// <summary>
    /// Hold the Ford's scene root: builds the light, the map and the camera, and
    /// runs the waves (design/game-brief.md, "Core loop" and "Goal &amp; fail state").
    /// Port of src/game/main.gd; towers and the HUD are wired in by later slices,
    /// so messages go to the log for now.
    ///
    /// Game states and transitions:
    ///
    /// | From  | Event                                    | To    |
    /// |-------|------------------------------------------|-------|
    /// | Build | start wave (Space), waves left           | Wave  |
    /// | Wave  | all spawned and none alive, waves left   | Build |
    /// | Wave  | all spawned and none alive, last wave    | Won   |
    /// | Wave  | lives reach 0                            | Lost  |
    ///
    /// Debug run options on the player's command line:
    ///   --demo         start the first wave by itself
    ///   --speed=&lt;x&gt;    game speed multiplier
    ///   --wave=&lt;n&gt;     start at wave n
    /// </summary>
    public sealed class FordGame : MonoBehaviour
    {
        /// <summary>The game's states; see the class description.</summary>
        public enum GameState { Build, Wave, Won, Lost }

        /// <summary>The ground rectangle (x, z) the camera's look point stays inside.</summary>
        public static readonly Rect CameraBounds = new Rect(-14, -9, 28, 18);

        [Tooltip("Gameplay numbers: Assets/Data/FordTuning.asset.")]
        [SerializeField] private FordTuning tuning;
        [Tooltip("Base for every matte part: a URP Simple Lit material.")]
        [SerializeField] private Material litBase;
        [Tooltip("Base for glows and markers: a URP Unlit material.")]
        [SerializeField] private Material unlitBase;

        private static readonly Color Sky = new Color(0.56f, 0.78f, 0.95f);
        private static readonly Color Ambient = new Color(0.62f, 0.72f, 0.8f);
        private const float AmbientEnergy = 0.7f;
        private static readonly Color Sun = new Color(1f, 0.95f, 0.85f);

        /// <summary>The map, once built.</summary>
        public FordMap Map { get; private set; }
        /// <summary>The camera rig, once built.</summary>
        public FordCameraRig CameraRig { get; private set; }
        /// <summary>The current game state.</summary>
        public GameState State { get; private set; } = GameState.Build;
        /// <summary>The player's gold.</summary>
        public GoldPurse Purse { get; private set; }
        /// <summary>The village's lives.</summary>
        public VillageLives Lives { get; private set; }
        /// <summary>The scripted waves.</summary>
        public WavePlan Plan { get; private set; }

        private readonly List<Raider> _raiders = new List<Raider>();
        private readonly HashSet<string> _kindsSeen = new HashSet<string>();
        private readonly WaveRun _run = new WaveRun();
        private readonly List<Vector3> _shamans = new List<Vector3>();
        private Toon _toon;
        private Transform _raiderRoot;

        private void Awake()
        {
            if (tuning == null || litBase == null || unlitBase == null)
            {
                Debug.LogError("[FordGame] tuning, litBase and unlitBase must be assigned in the scene.");
                enabled = false;
                return;
            }
            Purse = new GoldPurse(tuning.StartGold);
            Lives = new VillageLives(tuning.StartingLives);
            Plan = new WavePlan(tuning.WaveGroups, tuning.WaveHpGrowth, tuning.WaveBonusBase, tuning.WaveBonusPer);
            Lives.OnVillageFallen += VillageFallen;

            BuildEnvironment();
            _toon = new Toon(litBase, unlitBase);
            Map = new GameObject("FordMap").AddComponent<FordMap>();
            Map.transform.SetParent(transform, false);
            Map.Build(_toon);
            _raiderRoot = new GameObject("Raiders").transform;
            _raiderRoot.SetParent(transform, false);

            CameraRig = new GameObject("CameraRig").AddComponent<FordCameraRig>();
            CameraRig.transform.SetParent(transform, false);
            CameraRig.transform.position = FordMap.G(0, 0, 0.5f);
            CameraRig.Setup(tuning, CameraBounds);
            CameraRig.Camera.clearFlags = CameraClearFlags.SolidColor;
            CameraRig.Camera.backgroundColor = Sky;

            Say($"Gold {Purse.Current}, lives {Lives.Current}, {Plan.WaveCount} waves. Press Space to start the wave.");
        }

        private void Start() => RunDebugOptions();

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                StartWave();
            if (State != GameState.Wave)
                return;
            foreach (var kind in _run.Tick(Time.deltaTime))
                SpawnRaider(kind);
            UpdateWards();
            _raiders.RemoveAll(r => r == null || !r.Alive);
            if (_run.AllSpawned && _raiders.Count == 0)
                WaveCleared();
        }

        /// <summary>Starts the next wave, if building and a wave remains.</summary>
        public void StartWave()
        {
            if (State != GameState.Build || !Plan.HasNextWave)
                return;
            var wave = Plan.StartNextWave();
            _run.Start(Plan.Schedule(wave));
            State = GameState.Wave;
            Say($"Wave {wave} of {Plan.WaveCount}: the war horn sounds!");
        }

        private void SpawnRaider(string kind)
        {
            var raider = new GameObject($"Raider ({kind})").AddComponent<Raider>();
            raider.transform.SetParent(_raiderRoot, false);
            raider.Setup(kind, tuning.RaiderStats(kind), Plan.HpMultiplier(Plan.CurrentWave), Map, tuning.FordSlow,
                tuning.FordFrozenSlow, _toon, CameraRig.Camera);
            raider.OnDied += r => Purse.Earn(r.Bounty);
            raider.OnLeaked += r => Lives.Leak(r.LivesCost);
            _raiders.Add(raider);
            // The first time a new kind shows up, say how to beat it.
            if (_kindsSeen.Add(kind))
            {
                var hint = tuning.HintFor(kind);
                if (hint != null)
                    Say(hint);
            }
        }

        // Marks every living raider inside a living shaman's ward
        // (design/game-brief.md, "Challenge"). Shamans are never warded themselves.
        private void UpdateWards()
        {
            _shamans.Clear();
            foreach (var raider in _raiders)
            {
                if (raider != null && raider.Alive && raider.Aura > 0f)
                    _shamans.Add(raider.transform.position);
            }
            foreach (var raider in _raiders)
            {
                if (raider == null || !raider.Alive)
                    continue;
                raider.SetWarded(raider.Aura <= 0f && CombatRules.IsWarded(raider.transform.position, _shamans, tuning.ShamanAura));
            }
        }

        private void WaveCleared()
        {
            var wave = Plan.CurrentWave;
            var bonus = Plan.ClearBonus(wave);
            Purse.Earn(bonus);
            if (Plan.HasNextWave)
            {
                State = GameState.Build;
                Say($"Wave {wave} cleared! +{bonus} gold (gold {Purse.Current}, lives {Lives.Current})");
            }
            else
            {
                State = GameState.Won;
                Say($"The ford holds! {Lives.Current} lives left");
            }
        }

        private void VillageFallen()
        {
            State = GameState.Lost;
            Say($"The ford has fallen in wave {Plan.CurrentWave}");
            foreach (var raider in _raiders)
            {
                if (raider != null)
                    raider.enabled = false;
            }
        }

        private static void Say(string message) => Debug.Log($"[FordGame] {message}");

        private void BuildEnvironment()
        {
            // URP lights the scene from RenderSettings.ambientProbe, not ambientLight,
            // so set the probe itself too: Godot's ambient colour times its energy.
            // (The scene was too bright because the project was in Gamma colour
            // space; PortSetup.UseLinearColorSpace fixes that, not this.)
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Ambient * AmbientEnergy;
            var probe = new SphericalHarmonicsL2();
            probe.AddAmbientLight(Ambient.linear * AmbientEnergy);
            RenderSettings.ambientProbe = probe;
            RenderSettings.skybox = null;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(transform, false);
            sun.type = LightType.Directional;
            sun.color = Sun;
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
            // Godot's sun basis (pitch -55, yaw -35) points along (0.329, -0.819, -0.470);
            // with z negated for Unity space:
            sun.transform.rotation = Quaternion.LookRotation(new Vector3(0.329f, -0.819f, 0.470f));
        }

        private void RunDebugOptions()
        {
            var args = Environment.GetCommandLineArgs();
            var startWave = 1;
            var demo = false;
            foreach (var arg in args)
            {
                if (arg.StartsWith("--speed=") &&
                    float.TryParse(arg.Substring(8), NumberStyles.Float, CultureInfo.InvariantCulture, out var speed))
                    Time.timeScale = Mathf.Max(speed, 0.1f);
                else if (arg.StartsWith("--wave=") && int.TryParse(arg.Substring(7), out var wave))
                    startWave = Mathf.Clamp(wave, 1, Plan.WaveCount);
                else if (arg == "--demo")
                    demo = true;
            }
            if (startWave > 1)
                Plan.SkipTo(startWave);
            if (demo)
                StartWave();
        }
    }
}
