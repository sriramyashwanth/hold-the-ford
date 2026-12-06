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

        /// <summary>Runs every setup step; for batch mode. Exits 0 on success, 1 on any failure.</summary>
        public static void RunAllBatch()
        {
            try
            {
                SetUpUrp();
                ImportTuning();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"[PortSetup] FAILED: {e}");
                EditorApplication.Exit(1);
            }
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
