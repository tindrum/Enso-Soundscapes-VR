// Enso Soundscapes (Unity port) — one-click project setup.
// Menu: Enso > Configure Project
//   • creates the Enso scene and puts it first in Build Profiles / Build Settings
//   • creates the materials the app uses under Resources (so their shaders are kept in builds)
//   • sets Android player settings for the Steam Frame (IL2CPP, ARM64, Android 10+, linear color)
//   • picks the Steam Audio spatializer if it's installed
// XR itself (OpenXR) is turned on in Project Settings; see README.
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Enso.EditorTools
{
    public static class EnsoProjectSetup
    {
        const string ScenePath = "Assets/Enso/Scenes/Enso.unity";
        // 1.0 (the unity-port branch) is "Enso Soundscapes", com.tindrum.ensosoundscapes. 1.1 has its own name and ID, so
        // that both can be installed at once, each with its own saved settings. Don't copy these two lines to 1.0.
        const string AppName = "Enso 1.1";
        const string AndroidId = "com.tindrum.enso11"; // enso-start-fix.py looks for it too

        const string MaterialDir = "Assets/Enso/Resources/EnsoMaterials";

        [MenuItem("Enso/Configure Project", priority = 1)]
        public static void Configure()
        {
            CreateMaterials();
            ConfigurePlayer();
            ConfigureSpatializer();
            EnsoOpenXRFeatures.Enable();
            CreateScene();
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Enso Soundscapes",
                "Project configured.\n\nNext: Project Settings > XR Plug-in Management: install it, then tick OpenXR " +
                "for Android and for Windows/Linux, and add the controller interaction profiles (see README).\n\n" +
                "Press Play to try it with the mouse: left-click to use things, right-drag to look around.", "OK");
        }

        [MenuItem("Enso/Open Enso Scene", priority = 2)]
        public static void OpenScene()
        {
            if (System.IO.File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
            else CreateScene();
        }

        static void CreateMaterials()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Enso/Resources")) AssetDatabase.CreateFolder("Assets/Enso", "Resources");
            if (!AssetDatabase.IsValidFolder(MaterialDir)) AssetDatabase.CreateFolder("Assets/Enso/Resources", "EnsoMaterials");

            bool srp = GraphicsSettings.currentRenderPipeline != null;
            Shader unlit = srp ? (Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color")) : Shader.Find("Unlit/Color");
            Shader transparent = Shader.Find("Sprites/Default");
            MakeMaterial(MaterialDir + "/EnsoUnlit.mat", unlit);
            MakeMaterial(MaterialDir + "/EnsoTransparent.mat", transparent);
            MakeMaterial(MaterialDir + "/EnsoMoon.mat", Shader.Find("Enso/Moon Ground"));
            MakeMaterial(MaterialDir + "/EnsoMoonBase.mat", Shader.Find("Enso/Moon Base"));
            MakeMaterial(MaterialDir + "/EnsoMoonSuns.mat", Shader.Find("Enso/Moon Suns"));
            MakeMaterial(MaterialDir + "/EnsoController.mat", Shader.Find("Enso/Controller"));
        }

        static void MakeMaterial(string path, Shader shader)
        {
            if (shader == null) { Debug.LogWarning("[Enso] Shader not found for " + path); return; }
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) { existing.shader = shader; EditorUtility.SetDirty(existing); return; }
            AssetDatabase.CreateAsset(new Material(shader), path);
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = string.IsNullOrEmpty(PlayerSettings.companyName) || PlayerSettings.companyName == "DefaultCompany" ? "tindrum" : PlayerSettings.companyName;
            PlayerSettings.productName = AppName;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;

            var android = NamedBuildTarget.Android;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            if (PlayerSettings.Android.minSdkVersion < AndroidSdkVersions.AndroidApiLevel29)
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.SetApplicationIdentifier(android, AndroidId);
        }

        static void ConfigureSpatializer()
        {
            if (!string.IsNullOrEmpty(AudioSettings.GetSpatializerPluginName())) return;
            var names = AudioSettings.GetSpatializerPluginNames();
            var steam = names?.FirstOrDefault(n => n.ToLowerInvariant().Contains("steam audio"));
            if (steam != null)
            {
                AudioSettings.SetSpatializerPluginName(steam);
                Debug.Log("[Enso] Spatializer set to " + steam);
            }
            else
            {
                Debug.Log("[Enso] No Steam Audio spatializer installed; Unity's built-in 3D panning will be used. See README for HRTF.");
            }
        }

        static void CreateScene()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Enso/Scenes")) AssetDatabase.CreateFolder("Assets/Enso", "Scenes");
            if (!System.IO.File.Exists(ScenePath))
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                // Only the moon is in the scene, for decorating. EnsoApp builds everything else at startup.
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                RenderSettings.skybox = null; // no blue daylight: the moon has its own
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.1f, 0.1f, 0.12f);
                var moon = new GameObject("Moon", typeof(Enso.UnityApp.MoonGround));
                new GameObject("Decorations").transform.SetParent(moon.transform, false);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            else
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
            var others = EditorBuildSettings.scenes.Where(s => s.path != ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(others).ToArray();
        }
    }

    /// <summary>Piano samples must be decompressed on load so the synth can read them.</summary>
    public sealed class EnsoAudioImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/EnsoPiano/")) return;
            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = false;
            importer.loadInBackground = false;
            var s = importer.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.8f;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.preloadAudioData = false;
            importer.defaultSampleSettings = s;
        }
    }
}
