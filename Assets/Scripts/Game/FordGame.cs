using System;
using System.Collections.Generic;
using System.Globalization;
using HoldTheFord.Data;
using HoldTheFord.Game.CameraRig;
using HoldTheFord.Game.Hud;
using HoldTheFord.Game.Map;
using HoldTheFord.Game.Raiders;
using HoldTheFord.Game.Towers;
using HoldTheFord.Game.Visual;
using HoldTheFord.Systems.Combat;
using HoldTheFord.Systems.Economy;
using HoldTheFord.Systems.Lives;
using HoldTheFord.Systems.Waves;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace HoldTheFord.Game
{
    /// <summary>
    /// Hold the Ford's scene root: builds the light, the map and the camera, and
    /// runs the waves (design/game-brief.md, "Core loop" and "Goal &amp; fail state").
    /// Port of src/game/main.gd. Messages show on the HUD and go to the log. Keys
    /// (or the HUD buttons): 1 archer, 2 stone-thrower, 3 frost shrine, Space
    /// starts the wave; towers can be placed in Build and Wave.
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
    ///   --demo         place one tower of each kind and start the first wave by itself
    ///   --speed=&lt;x&gt;    game speed multiplier
    ///   --wave=&lt;n&gt;     start at wave n
    ///   --preview=&lt;1|2|3&gt; start placing that tower, its ghost by the ford (for screenshots)
    ///   --freeze=&lt;s&gt;     freeze the ford for s seconds at the start (for screenshots of the ice)
    ///   --lives=&lt;n&gt;    start with n lives (to reach the Victory panel for screenshots)
    ///   --hover=&lt;1-4&gt;    hold a simulated pointer over that bottom-bar button (for screenshots)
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
        [Tooltip("Base for see-through range discs and fading rings: a transparent URP Unlit material.")]
        [SerializeField] private Material ghostBase;
        [Tooltip("The dark inverted-hull outline: Assets/Materials/ToonOutline.mat.")]
        [SerializeField] private Material outlineBase;
        [Tooltip("Base for glowing parts (the frost crystal): URP Simple Lit with emission on.")]
        [SerializeField] private Material glowBase;
        [Tooltip("The HUD's UI Toolkit panel: Assets/UI/HudPanel.asset.")]
        [SerializeField] private PanelSettings hudPanel;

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
        /// <summary>Places towers with the mouse.</summary>
        public TowerPlacer Placer { get; private set; }
        /// <summary>The on-screen HUD.</summary>
        public FordHud Hud { get; private set; }

        private readonly List<Raider> _raiders = new List<Raider>();
        private readonly HashSet<string> _kindsSeen = new HashSet<string>();
        private readonly WaveRun _run = new WaveRun();
        private readonly List<Vector3> _shamans = new List<Vector3>();
        private Toon _toon;
        private Transform _raiderRoot;
        private Transform _effectRoot;
        private int _debugHover = -1;

        private void Awake()
        {
            if (tuning == null || litBase == null || unlitBase == null || ghostBase == null || outlineBase == null || glowBase == null || hudPanel == null)
            {
                Debug.LogError("[FordGame] tuning, litBase, unlitBase, ghostBase, outlineBase, glowBase and hudPanel must be assigned in the scene.");
                enabled = false;
                return;
            }
            Purse = new GoldPurse(tuning.StartGold);
            Lives = new VillageLives(DebugLives() ?? tuning.StartingLives);
            Plan = new WavePlan(tuning.WaveGroups, tuning.WaveHpGrowth, tuning.WaveBonusBase, tuning.WaveBonusPer);
            Lives.OnVillageFallen += VillageFallen;

            BuildEnvironment();
            _toon = new Toon(litBase, unlitBase, ghostBase, outlineBase, glowBase);
            Map = new GameObject("FordMap").AddComponent<FordMap>();
            Map.transform.SetParent(transform, false);
            Map.Build(_toon);
            _raiderRoot = new GameObject("Raiders").transform;
            _raiderRoot.SetParent(transform, false);
            var towerRoot = new GameObject("Towers").transform;
            towerRoot.SetParent(transform, false);
            _effectRoot = new GameObject("Effects").transform;
            _effectRoot.SetParent(transform, false);

            CameraRig = new GameObject("CameraRig").AddComponent<FordCameraRig>();
            CameraRig.transform.SetParent(transform, false);
            CameraRig.transform.position = FordMap.G(0, 0, 0.5f);
            CameraRig.Setup(tuning, CameraBounds);
            CameraRig.Camera.clearFlags = CameraClearFlags.SolidColor;
            CameraRig.Camera.backgroundColor = Sky;

            Placer = new GameObject("TowerPlacer").AddComponent<TowerPlacer>();
            Placer.transform.SetParent(transform, false);
            Placer.Setup(CameraRig.Camera, Purse, towerRoot, new TowerContext
            {
                Tuning = tuning, Map = Map, Raiders = _raiders, Effects = _effectRoot, Toon = _toon,
            });

            Hud = new GameObject("Hud").AddComponent<FordHud>();
            Hud.transform.SetParent(transform, false);
            Hud.Setup(hudPanel);
            Hud.OnTowerPressed += TowerPressed;
            Hud.OnStartWavePressed += StartWave;
            Hud.OnRestartPressed += Restart;
            Placer.PointerBlocked = Hud.IsOverHud;
            // The right-click that cancels placement does not also start a pan.
            CameraRig.PressClaimed = frame => frame == Placer.CancelPressFrame;
            Purse.OnGoldChanged += ShowGold;
            Lives.OnLivesChanged += Hud.SetLives;
            ShowGold(Purse.Current);
            Hud.SetLives(Lives.Current);
            Hud.SetWave(0, Plan.WaveCount);
            Say(HudText.Opening);
        }

        private void Start() => RunDebugOptions();

        private void Update()
        {
            var keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.spaceKey.wasPressedThisFrame)
                    StartWave();
                else if (keys.digit1Key.wasPressedThisFrame)
                    TowerPressed(TowerKind.Archer);
                else if (keys.digit2Key.wasPressedThisFrame)
                    TowerPressed(TowerKind.Stone);
                else if (keys.digit3Key.wasPressedThisFrame)
                    TowerPressed(TowerKind.Frost);
            }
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
            Hud.SetWave(wave, Plan.WaveCount);
            Hud.SetStartEnabled(false);
            Say($"Wave {wave}: the war horn sounds!");
        }

        /// <summary>Starts placing a tower of <paramref name="kind"/>, if the game is on and it is affordable.</summary>
        public void TowerPressed(TowerKind kind)
        {
            if (State == GameState.Won || State == GameState.Lost)
                return;
            if (!Purse.CanAfford(Placer.CostOf(kind)))
            {
                Say(HudText.NotEnoughGold);
                return;
            }
            Placer.Begin(kind);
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
                Hud.SetStartEnabled(true);
                Say($"Wave {wave} cleared! +{bonus} gold");
            }
            else
            {
                State = GameState.Won;
                FreezeAll();
                End(true, $"The ford holds! {Lives.Current} lives left");
            }
        }

        private void VillageFallen()
        {
            State = GameState.Lost;
            FreezeAll();
            End(false, $"The ford has fallen in wave {Plan.CurrentWave}");
        }

        // Stops everything moving once the game is over (Godot disables processing).
        private void FreezeAll()
        {
            Placer.Cancel();
            Placer.enabled = false;
            foreach (var raider in _raiders)
            {
                if (raider != null)
                    raider.enabled = false;
            }
            foreach (var tower in Placer.Towers)
                tower.enabled = false;
            foreach (var behaviour in _effectRoot.GetComponentsInChildren<MonoBehaviour>())
                behaviour.enabled = false;
        }

        private void Say(string message)
        {
            Debug.Log($"[FordGame] {message}");
            Hud.ShowMessage(message);
        }

        private void End(bool won, string text)
        {
            Debug.Log($"[FordGame] {HudText.EndTitle(won)} {text}");
            Hud.ShowEnd(won, text);
        }

        private void ShowGold(int gold) => Hud.SetGold(gold, tuning.ArcherCost, tuning.StoneCost, tuning.FrostCost);

        private void LateUpdate()
        {
            // --hover: queue a mouse position over the button every frame, through the
            // Input System, so the HUD sees a hover without the real cursor moving.
            if (_debugHover >= 0 && Mouse.current != null)
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(Mouse.current,
                    new UnityEngine.InputSystem.LowLevel.MouseState { position = Hud.BarButtonScreenCentre(_debugHover) });

            // The price floats above the placement ghost, as Godot's Label3D did.
            if (Placer.Active)
                Hud.ShowPrice(Placer.CostOf(Placer.Kind), Placer.Affordable, Placer.Spot + Vector3.up * 3f, CameraRig.Camera);
            else
                Hud.HidePrice();
        }

        private static void Restart()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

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

        // --lives=<n>: read in Awake, before the HUD and the lives counter are built.
        private static int? DebugLives()
        {
            foreach (var arg in Environment.GetCommandLineArgs())
            {
                if (arg.StartsWith("--lives=") && int.TryParse(arg.Substring(8), out var lives))
                    return Mathf.Max(lives, 1);
            }
            return null;
        }

        private void RunDebugOptions()
        {
            var args = Environment.GetCommandLineArgs();
            var startWave = 1;
            var demo = false;
            var preview = 0;
            foreach (var arg in args)
            {
                if (arg.StartsWith("--speed=") &&
                    float.TryParse(arg.Substring(8), NumberStyles.Float, CultureInfo.InvariantCulture, out var speed))
                    Time.timeScale = Mathf.Max(speed, 0.1f);
                else if (arg.StartsWith("--wave=") && int.TryParse(arg.Substring(7), out var wave))
                    startWave = Mathf.Clamp(wave, 1, Plan.WaveCount);
                else if (arg == "--demo")
                    demo = true;
                else if (arg.StartsWith("--preview=") && int.TryParse(arg.Substring(10), out var p))
                    preview = Mathf.Clamp(p, 1, 3);
                else if (arg.StartsWith("--hover=") && int.TryParse(arg.Substring(8), out var h))
                    _debugHover = Mathf.Clamp(h, 1, 4) - 1;
                else if (arg.StartsWith("--freeze=") &&
                         float.TryParse(arg.Substring(9), NumberStyles.Float, CultureInfo.InvariantCulture, out var freeze))
                    Map.IceState.Freeze(Mathf.Max(freeze, 0f));
            }
            if (startWave > 1)
            {
                Plan.SkipTo(startWave);
                Hud.SetWave(startWave - 1, Plan.WaveCount);
            }
            if (preview > 0)
            {
                TowerPressed((TowerKind)(preview - 1));
                Placer.PreviewAt(FordMap.G(3.3f, 0, -0.6f));
            }
            if (demo)
                RunDemo();
        }

        private void RunDemo()
        {
            // One spot per tower (Godot coordinates): a frost shrine beside the ford,
            // close enough to freeze it; a stone-thrower up the road; an archer past
            // the river. The demo is a camera run, not a balance test: it tops the
            // purse up to one tower of each kind.
            var plan = new[]
            {
                (TowerKind.Frost, FordMap.G(-2.3f, 0, 2.3f)),
                (TowerKind.Stone, FordMap.G(-3.4f, 0, -1.9f)),
                (TowerKind.Archer, FordMap.G(3.3f, 0, -0.6f)),
            };
            var needed = 0;
            foreach (var (kind, _) in plan)
                needed += Placer.CostOf(kind);
            if (needed > Purse.Current)
                Purse.Earn(needed - Purse.Current);
            foreach (var (kind, spot) in plan)
            {
                if (!Placer.PlaceAt(spot, kind))
                    Debug.LogWarning($"[FordGame] demo could not place {kind} at {spot}");
            }
            StartWave();
        }
    }
}
