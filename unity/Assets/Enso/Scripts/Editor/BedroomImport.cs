// Enso Soundscapes (Unity port) — import settings for the bedroom's models, pictures and sounds, applied every time one
// of them is saved again, and menu items to see the room, and the blank
// monolith after it, without the journey that leads there.
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Enso.EditorTools
{
    public sealed class BedroomImport : AssetPostprocessor
    {
        public override uint GetVersion() => 2; // raise this when the settings below change, so that Unity imports the files again

        const string ShaderPath = "Assets/Enso/Shaders/MoonBase.shader";

        string Path => assetPath.Replace('\\', '/');
        bool In(string folder) => Path.Contains("/EnsoBedroom/" + folder + "/");

        [MenuItem("Enso/Go To Bedroom", priority = 20)]
        static void GoToBedroom()
        {
            var monolith = Object.FindAnyObjectByType<Enso.UnityApp.Monolith>();
            if (monolith != null) Enso.UnityApp.Bedroom.Begin(monolith, () => Debug.Log("[Enso] You left the bedroom."));
        }

        [MenuItem("Enso/Go To Bedroom", validate = true)]
        static bool CanGoToBedroom() => Application.isPlaying;

        [MenuItem("Enso/Go To Blank Monolith", priority = 21)]
        static void GoToBlankMonolith()
        {
            var monolith = Object.FindAnyObjectByType<Enso.UnityApp.Monolith>();
            if (monolith != null) monolith.GoBlankNow();
        }

        [MenuItem("Enso/Go To Blank Monolith", validate = true)]
        static bool CanGoToBlankMonolith() => Application.isPlaying;

        void OnPreprocessModel()
        {
            if (!In("Models")) return;
            var importer = (ModelImporter)assetImporter;
            importer.isReadable = false;
            importer.useFileScale = true;
            importer.globalScale = 1;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; // for their names
        }

        /// <summary>Only the names of the materials matter: Bedroom.cs swaps in the ones from the Materials folder. A shader that is in the build anyway keeps an unused one out.</summary>
        void OnPreprocessMaterialDescription(MaterialDescription description, Material material, AnimationClip[] clips)
        {
            if (!In("Models")) return;
            context.DependsOnArtifact(ShaderPath);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader != null) material.shader = shader;
        }

        void OnPreprocessTexture()
        {
            if (!In("Textures")) return;
            var importer = (TextureImporter)assetImporter;
            string name = System.IO.Path.GetFileNameWithoutExtension(Path);
            if (name.EndsWith("-normal")) importer.textureType = TextureImporterType.NormalMap;
            // Said outright, because Unity takes a bare .meta file to mean a cube map, which the shader sees as plain white.
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.maxTextureSize = 4096;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 8;
            importer.filterMode = FilterMode.Trilinear;
            importer.wrapMode = name.EndsWith("-shadow") || name.StartsWith("painting-") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        }

        void OnPreprocessAudio()
        {
            if (!In("Sounds")) return;
            var importer = (AudioImporter)assetImporter;
            bool music = Path.EndsWith("/blue-danube.ogg");
            var s = importer.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.6f;
            s.preloadAudioData = !music; // or the first sound of a door handle comes late
            importer.defaultSampleSettings = s;
        }
    }
}
