using HoldTheFord.Data;
using HoldTheFord.Game.CameraRig;
using HoldTheFord.Game.Map;
using HoldTheFord.Game.Visual;
using UnityEngine;
using UnityEngine.Rendering;

namespace HoldTheFord.Game
{
    /// <summary>
    /// Hold the Ford's scene root: builds the light, the map and the camera from
    /// the tuning. Port of the scene-building half of src/game/main.gd; raiders,
    /// towers, waves and the HUD are wired in by later slices.
    /// </summary>
    public sealed class FordGame : MonoBehaviour
    {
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
        private static readonly Color Sun = new Color(1f, 0.95f, 0.85f);

        /// <summary>The map, once built.</summary>
        public FordMap Map { get; private set; }

        /// <summary>The camera rig, once built.</summary>
        public FordCameraRig CameraRig { get; private set; }

        private void Awake()
        {
            if (tuning == null || litBase == null || unlitBase == null)
            {
                Debug.LogError("[FordGame] tuning, litBase and unlitBase must be assigned in the scene.");
                enabled = false;
                return;
            }
            BuildEnvironment();
            Map = new GameObject("FordMap").AddComponent<FordMap>();
            Map.transform.SetParent(transform, false);
            Map.Build(new Toon(litBase, unlitBase));

            CameraRig = new GameObject("CameraRig").AddComponent<FordCameraRig>();
            CameraRig.transform.SetParent(transform, false);
            CameraRig.transform.position = FordMap.G(0, 0, 0.5f);
            CameraRig.Setup(tuning, CameraBounds);
            CameraRig.Camera.clearFlags = CameraClearFlags.SolidColor;
            CameraRig.Camera.backgroundColor = Sky;
        }

        private void BuildEnvironment()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Ambient * 0.7f;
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
    }
}
