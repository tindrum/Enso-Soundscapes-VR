// Enso Soundscapes (Unity port) — import settings for Moonbase Alpha, applied every
// time moonbase-alpha.fbx is exported from Blender again.
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Enso.EditorTools
{
    public sealed class MoonBaseImport : AssetPostprocessor
    {
        public override uint GetVersion() => 2; // raise this when the settings below change, so that Unity imports the model again

        const string ShaderPath = "Assets/Enso/Shaders/MoonBase.shader";

        bool IsMoonBase => assetPath.Replace('\\', '/').EndsWith("/EnsoMoon/moonbase-alpha.fbx");

        void OnPreprocessModel()
        {
            if (!IsMoonBase) return;
            var importer = (ModelImporter)assetImporter;
            importer.isReadable = true;             // MoonBase.cs works out shadows and roof heights from the mesh
            importer.useFileScale = true;
            importer.globalScale = 1;
            importer.bakeAxisConversion = false;    // MoonBase.cs turns the model itself
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        }

        /// <summary>Shows the new files on the moon in the open scene.</summary>
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (System.Array.Exists(imported, path => path.Contains("/Resources/EnsoMoon/"))) EditorApplication.delayCall += Enso.UnityApp.MoonGround.RefreshPreview;
        }

        /// <summary>Keeps each material's base color, in the app's own shader so that no unused one ends up in the build.</summary>
        void OnPreprocessMaterialDescription(MaterialDescription description, Material material, AnimationClip[] clips)
        {
            if (!IsMoonBase) return;
            context.DependsOnArtifact(ShaderPath);  // on a fresh copy of the project, import the shader first
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader != null) material.shader = shader;
            Color color = description.TryGetProperty("DiffuseColor", out Vector4 linear) ? new Color(linear.x, linear.y, linear.z, 1) : Color.white;
            material.SetColor("_Color", color.gamma); // Blender writes linear colors
            // Told by name, because the picture itself is found by the app and not through the model.
            material.SetFloat("_Painted", description.materialName.StartsWith("Moon base") ? 1 : 0);
        }
    }
}
