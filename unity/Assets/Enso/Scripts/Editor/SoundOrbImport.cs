// Enso Soundscapes (Unity port) — import settings for the sound orb, applied every
// time sound-orb.fbx is exported from Blender again.
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Enso.EditorTools
{
    public sealed class SoundOrbImport : AssetPostprocessor
    {
        public override uint GetVersion() => 1; // raise this when the settings below change, so that Unity imports the model again

        const string ShaderPath = "Assets/Enso/Shaders/MoonBase.shader";

        bool IsSoundOrb => assetPath.Replace('\\', '/').EndsWith("/EnsoInstrument/sound-orb.fbx");

        void OnPreprocessModel()
        {
            if (!IsSoundOrb) return;
            var importer = (ModelImporter)assetImporter;
            importer.isReadable = true;             // InstrumentBody.cs joins the parts into one mesh
            importer.useFileScale = true;
            importer.globalScale = 1;
            importer.bakeAxisConversion = false;    // InstrumentBody.cs turns the model itself
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; // for their names
        }

        /// <summary>Only the names of the materials matter in the app. A shader that is in the build anyway keeps an unused one out.</summary>
        void OnPreprocessMaterialDescription(MaterialDescription description, Material material, AnimationClip[] clips)
        {
            if (!IsSoundOrb) return;
            context.DependsOnArtifact(ShaderPath);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader != null) material.shader = shader;
        }
    }
}
