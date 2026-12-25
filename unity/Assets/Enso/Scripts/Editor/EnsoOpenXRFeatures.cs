// Enso Soundscapes (Unity port) — keeps the two OpenXR features that the controller
// models need switched on, for PC and Android, so there is nothing to tick by hand.
using UnityEditor;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using Valve.OpenXR.Utils;

namespace Enso.EditorTools
{
    public static class EnsoOpenXRFeatures
    {
        static readonly string[] Needed = { ValveOpenXRDisplayTimeFeature.featureId, ValveOpenXRRenderModelFeature.featureId };

        [InitializeOnLoadMethod]
        static void OnLoad() => EditorApplication.delayCall += Enable; // the settings can't be read until Unity has finished loading

        public static void Enable()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            foreach (var group in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.Android })
            {
                foreach (var id in Needed)
                {
                    var feature = FeatureHelpers.GetFeatureWithIdForBuildTarget(group, id);
                    if (feature == null)
                    {
                        FeatureHelpers.RefreshFeatures(group); // adds features from newly installed packages, switched off
                        feature = FeatureHelpers.GetFeatureWithIdForBuildTarget(group, id);
                    }
                    if (feature == null) { Debug.LogWarning("[Enso] OpenXR feature " + id + " not found for " + group + "."); continue; }
                    if (feature.enabled) continue;
                    feature.enabled = true;
                    EditorUtility.SetDirty(feature);
                    AssetDatabase.SaveAssetIfDirty(feature);
                    Debug.Log("[Enso] Switched on " + feature.name + ", for the controller models.");
                }
            }
        }
    }
}
