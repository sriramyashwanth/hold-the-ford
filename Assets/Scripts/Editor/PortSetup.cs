using System;
using System.IO;
using HoldTheFord.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HoldTheFord.Editor
{
    /// <summary>
    /// One-time project setup for the Unity port: turns URP on and imports the
    /// Godot tuning. Run from the "Hold the Ford" menu, or in batch mode with
    /// <c>-executeMethod HoldTheFord.Editor.PortSetup.RunAllBatch</c>, which exits 1
    /// on any problem so a failed step cannot read as a pass.
    /// </summary>
    public static class PortSetup
    {
        /// <summary>Where the URP pipeline asset is created.</summary>
        public const string UrpAssetPath = "Assets/Settings/HoldTheFordURP.asset";
        /// <summary>Where the URP renderer asset ends up.</summary>
        public const string UrpRendererPath = "Assets/Settings/HoldTheFordURP_Renderer.asset";
        /// <summary>The Godot tuning file, relative to the project root.</summary>
        public const string GodotTuningPath = "src/data/ford_tuning.tres";
        /// <summary>The tuning asset the game reads.</summary>
        public const string TuningAssetPath = "Assets/Data/FordTuning.asset";

        /// <summary>
        /// Switches the project to Linear colour space, as Godot renders. A project
        /// made with -createProject starts in Gamma, which lit everything about
        /// 1.6x too bright against the Godot screenshots (grass 235 green vs 186).
        /// </summary>
        [MenuItem("Hold the Ford/Use Linear Colour Space")]
        public static void UseLinearColorSpace()
        {
            if (PlayerSettings.colorSpace == ColorSpace.Linear)
            {
                Debug.Log("[PortSetup] colour space already Linear");
                return;
            }
            PlayerSettings.colorSpace = ColorSpace.Linear;
            if (PlayerSettings.colorSpace != ColorSpace.Linear)
                throw new InvalidOperationException("could not switch the colour space to Linear");
            Debug.Log("[PortSetup] colour space switched to Linear");
        }

        /// <summary>
        /// Creates a URP asset with the Universal Renderer and makes it the default
        /// render pipeline. Leaves an already-assigned URP asset alone.
        /// </summary>
        [MenuItem("Hold the Ford/Set Up URP")]
        public static void SetUpUrp()
        {
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset existing)
            {
                Debug.Log($"[PortSetup] URP already assigned: {AssetDatabase.GetAssetPath(existing)}");
                return;
            }

            EnsureFolder("Assets/Settings");
            var asset = UniversalRenderPipelineAsset.Create();
            AssetDatabase.CreateAsset(asset, UrpAssetPath);
            // Creates the Universal Renderer at a fixed path; move it beside the pipeline asset.
            asset.LoadBuiltinRendererData();
            var moveError = AssetDatabase.MoveAsset("Assets/UniversalRenderer.asset", UrpRendererPath);
            if (!string.IsNullOrEmpty(moveError))
                throw new InvalidOperationException($"could not move the URP renderer: {moveError}");

            GraphicsSettings.defaultRenderPipeline = asset;
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log($"[PortSetup] URP assigned as the default render pipeline: {UrpAssetPath}");
        }

        /// <summary>
        /// Imports src/data/ford_tuning.tres into Assets/Data/FordTuning.asset,
        /// creating the asset if needed. Throws when any value could not be ported.
        /// </summary>
        [MenuItem("Hold the Ford/Import Godot Tuning")]
        public static void ImportTuning()
        {
            if (!File.Exists(GodotTuningPath))
                throw new FileNotFoundException($"Godot tuning not found at {GodotTuningPath}");

            var parsed = GodotTuningImport.Parse(File.ReadAllText(GodotTuningPath));
            EnsureFolder("Assets/Data");
            var tuning = AssetDatabase.LoadAssetAtPath<FordTuning>(TuningAssetPath);
            var created = tuning == null;
            if (created)
                tuning = ScriptableObject.CreateInstance<FordTuning>();

            var problems = GodotTuningImport.Apply(parsed, tuning);
            if (problems.Count > 0)
                throw new InvalidOperationException("[PortSetup] tuning import problems:\n  " + string.Join("\n  ", problems));

            if (created)
                AssetDatabase.CreateAsset(tuning, TuningAssetPath);
            EditorUtility.SetDirty(tuning);
            AssetDatabase.SaveAssets();
            Debug.Log($"[PortSetup] tuning imported: {parsed.Scalars.Count} values, {parsed.Hints.Count} hints, " +
                      $"{parsed.Groups.Count} wave groups -> {TuningAssetPath}");
        }

        /// <summary>The URP Simple Lit base every matte part copies.</summary>
        public const string LitBasePath = "Assets/Materials/ToonLit.mat";
        /// <summary>The URP Unlit base for glows and markers.</summary>
        public const string UnlitBasePath = "Assets/Materials/ToonUnlit.mat";
        /// <summary>The transparent URP Unlit base for range discs and fading rings.</summary>
        public const string GhostBasePath = "Assets/Materials/ToonGhost.mat";
        /// <summary>The outline hull material, on Assets/Shaders/OutlineHull.shader.</summary>
        public const string OutlineBasePath = "Assets/Materials/ToonOutline.mat";
        /// <summary>The URP Simple Lit base with emission on, for glowing parts.</summary>
        public const string GlowBasePath = "Assets/Materials/ToonGlow.mat";
        /// <summary>The UI Toolkit runtime theme the HUD panel uses.</summary>
        public const string HudThemePath = "Assets/UI/HoldTheFordTheme.tss";
        /// <summary>The HUD's UI Toolkit panel settings.</summary>
        public const string HudPanelPath = "Assets/UI/HudPanel.asset";

        /// <summary>
        /// Creates the HUD's runtime theme (Unity's default) and its panel settings,
        /// scaled from a 1280x720 reference as the Godot window was. Leaves existing
        /// assets alone; fails if the panel has no theme, since it would not render.
        /// </summary>
        [MenuItem("Hold the Ford/Create HUD Panel")]
        public static void CreateHudPanel()
        {
            EnsureFolder("Assets/UI");
            // The theme imports Unity's default runtime theme and the HUD button styles (Assets/UI/HudButtons.uss).
            if (!File.Exists(HudThemePath))
            {
                File.WriteAllText(HudThemePath,
                    "@import url(\"unity-theme://default\");\n@import url(\"HudButtons.uss\");\n");
                AssetDatabase.ImportAsset(HudThemePath);
            }
            var theme = Require<UnityEngine.UIElements.ThemeStyleSheet>(HudThemePath);
            var panel = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.PanelSettings>(HudPanelPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<UnityEngine.UIElements.PanelSettings>();
                panel.themeStyleSheet = theme;
                panel.scaleMode = UnityEngine.UIElements.PanelScaleMode.ScaleWithScreenSize;
                panel.referenceResolution = new Vector2Int(1280, 720);
                panel.screenMatchMode = UnityEngine.UIElements.PanelScreenMatchMode.MatchWidthOrHeight;
                panel.match = 0.5f;
                AssetDatabase.CreateAsset(panel, HudPanelPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"[PortSetup] HUD panel created: {HudPanelPath}");
            }
            else
            {
                Debug.Log($"[PortSetup] HUD panel already exists: {HudPanelPath}");
            }
            var saved = Require<UnityEngine.UIElements.PanelSettings>(HudPanelPath);
            if (saved.themeStyleSheet == null)
                throw new InvalidOperationException($"{HudPanelPath} has no theme; the HUD would not render");
        }

        /// <summary>The game scene.</summary>
        public const string MainScenePath = "Assets/Scenes/Main.unity";

        /// <summary>Creates the five base materials if they are missing.</summary>
        [MenuItem("Hold the Ford/Create Base Materials")]
        public static void CreateBaseMaterials()
        {
            EnsureFolder("Assets/Materials");
            CreateMaterial(LitBasePath, "Universal Render Pipeline/Simple Lit");
            CreateMaterial(UnlitBasePath, "Universal Render Pipeline/Unlit");
            CreateGhostMaterial();
            CreateMaterial(OutlineBasePath, "HoldTheFord/OutlineHull");
            CreateGlowMaterial();
        }

        // Simple Lit with the _EMISSION keyword on, saved as an asset so the emissive
        // variant ships (runtime copies of ToonLit would not have it in a build).
        private static void CreateGlowMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(GlowBasePath);
            var created = mat == null;
            if (created)
            {
                var shader = Shader.Find("Universal Render Pipeline/Simple Lit")
                             ?? throw new InvalidOperationException("shader not found: Universal Render Pipeline/Simple Lit");
                AssetDatabase.CreateAsset(new Material(shader), GlowBasePath);
                mat = AssetDatabase.LoadAssetAtPath<Material>(GlowBasePath);
            }
            // URP's material import rewrites the keywords of a new material, so turn
            // emission on once the asset exists, save, force a reimport, and check.
            if (!mat.IsKeywordEnabled("_EMISSION"))
            {
                mat.SetColor("_EmissionColor", Color.white);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                mat.EnableKeyword("_EMISSION");
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(GlowBasePath, ImportAssetOptions.ForceUpdate);
            }
            var saved = AssetDatabase.LoadAssetAtPath<Material>(GlowBasePath);
            if (saved == null || !saved.IsKeywordEnabled("_EMISSION"))
                throw new InvalidOperationException($"{GlowBasePath} did not keep emission on after a reimport");
            Debug.Log($"[PortSetup] material {(created ? "created" : "checked")}: {GlowBasePath} (Simple Lit, emission on)");
        }

        // URP Unlit set to Transparent / Alpha blend, the values the material
        // inspector writes. Saved as an asset so the transparent variant ships.
        private static void CreateGhostMaterial()
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(GhostBasePath) != null)
            {
                Debug.Log($"[PortSetup] material already exists: {GhostBasePath}");
                return;
            }
            var shader = Shader.Find("Universal Render Pipeline/Unlit")
                         ?? throw new InvalidOperationException("shader not found: Universal Render Pipeline/Unlit");
            var mat = new Material(shader);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            AssetDatabase.CreateAsset(mat, GhostBasePath);
            var saved = AssetDatabase.LoadAssetAtPath<Material>(GhostBasePath);
            if (saved == null || saved.renderQueue != (int)RenderQueue.Transparent || !saved.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"))
                throw new InvalidOperationException($"{GhostBasePath} did not save as transparent");
            Debug.Log($"[PortSetup] material created: {GhostBasePath} (URP Unlit, transparent)");
        }

        /// <summary>
        /// Creates Assets/Scenes/Main.unity with a FordGame wired to the tuning and
        /// base materials, and makes it the only scene in the build. An existing
        /// scene is kept; only its empty FordGame references are filled, so edits
        /// made in the editor survive a re-run. The saved scene is read back, and any
        /// reference still empty fails the step.
        /// </summary>
        [MenuItem("Hold the Ford/Create Main Scene")]
        public static void CreateMainScene()
        {
            EnsureFolder("Assets/Scenes");
            var exists = File.Exists(MainScenePath);
            // Open or create the scene FIRST: a Single-mode scene change can unload
            // assets loaded before it, which leaves a dead reference that saves as empty.
            var scene = exists
                ? UnityEditor.SceneManagement.EditorSceneManager.OpenScene(MainScenePath,
                    UnityEditor.SceneManagement.OpenSceneMode.Single)
                : UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                    UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
                    UnityEditor.SceneManagement.NewSceneMode.Single);

            var game = UnityEngine.Object.FindFirstObjectByType<HoldTheFord.Game.FordGame>();
            if (game == null)
                game = new GameObject("FordGame").AddComponent<HoldTheFord.Game.FordGame>();

            var so = new SerializedObject(game);
            FillIfEmpty(so, "tuning", Require<FordTuning>(TuningAssetPath));
            FillIfEmpty(so, "litBase", Require<Material>(LitBasePath));
            FillIfEmpty(so, "unlitBase", Require<Material>(UnlitBasePath));
            FillIfEmpty(so, "ghostBase", Require<Material>(GhostBasePath));
            FillIfEmpty(so, "outlineBase", Require<Material>(OutlineBasePath));
            FillIfEmpty(so, "glowBase", Require<Material>(GlowBasePath));
            FillIfEmpty(so, "hudPanel", Require<UnityEngine.UIElements.PanelSettings>(HudPanelPath));
            so.ApplyModifiedPropertiesWithoutUndo();
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, MainScenePath))
                throw new InvalidOperationException($"could not save {MainScenePath}");

            // Read back what was saved: an empty reference here means the scene will not run.
            var reopened = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(MainScenePath,
                UnityEditor.SceneManagement.OpenSceneMode.Single);
            var saved = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<HoldTheFord.Game.FordGame>());
            foreach (var name in new[] { "tuning", "litBase", "unlitBase", "ghostBase", "outlineBase", "glowBase", "hudPanel" })
            {
                if (saved.FindProperty(name).objectReferenceValue == null)
                    throw new InvalidOperationException($"{MainScenePath}: FordGame.{name} is empty after saving");
            }
            Debug.Log($"[PortSetup] scene {(exists ? "checked" : "created")}, references verified: {reopened.path}");

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };
            PlayerSettings.productName = "Hold the Ford";
            Debug.Log($"[PortSetup] build scenes: {MainScenePath}");
        }

        private static void FillIfEmpty(SerializedObject so, string property, UnityEngine.Object value)
        {
            var p = so.FindProperty(property)
                    ?? throw new InvalidOperationException($"FordGame has no serialized field '{property}'");
            if (p.objectReferenceValue == null)
                p.objectReferenceValue = value;
        }

        /// <summary>Runs every setup step; for batch mode. Exits 0 on success, 1 on any failure.</summary>
        public static void RunAllBatch()
        {
            try
            {
                UseLinearColorSpace();
                SetUpUrp();
                ImportTuning();
                CreateBaseMaterials();
                CreateHudPanel();
                CreateMainScene();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"[PortSetup] FAILED: {e}");
                EditorApplication.Exit(1);
            }
        }

        private static void CreateMaterial(string path, string shaderName)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
            {
                Debug.Log($"[PortSetup] material already exists: {path}");
                return;
            }
            var shader = Shader.Find(shaderName);
            if (shader == null)
                throw new InvalidOperationException($"shader not found: {shaderName}");
            AssetDatabase.CreateAsset(new Material(shader), path);
            Debug.Log($"[PortSetup] material created: {path} ({shaderName})");
        }

        private static T Require<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
                throw new InvalidOperationException($"missing {typeof(T).Name} at {path}; run the earlier setup steps first");
            return asset;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
