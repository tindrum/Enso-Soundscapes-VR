// Enso Soundscapes (Unity port) — keeps the OpenXR features that Enso needs from Valve's
// package switched on, for PC and Android, so there is nothing to tick by hand: two for
// the controller models, and the Steam Frame's own controller profile. Without that profile
// the headset poses as Oculus Touch controllers, which have no bumpers. On a PC also the profile of
// the VIVE and VIVE Pro wands, whose menu button and touchpad Enso reads (see EnsoRig.cs).
using System.Linq;
using UnityEditor;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.XR.OpenXR.Features.Interactions;
using Valve.OpenXR.Utils;

namespace Enso.EditorTools
{
    public static class EnsoOpenXRFeatures
    {
        static readonly string[] Needed = { ValveOpenXRDisplayTimeFeature.featureId, ValveOpenXRRenderModelFeature.featureId, SteamFrameControllerProfile.featureId };
        static readonly string[] NeededOnPc = { HTCViveControllerProfile.featureId }; // it doesn't exist for Android

        [InitializeOnLoadMethod]
        static void OnLoad() => EditorApplication.delayCall += Enable; // the settings can't be read until Unity has finished loading

        public static void Enable()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            foreach (var group in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.Android })
            {
                foreach (var id in group == BuildTargetGroup.Standalone ? Needed.Concat(NeededOnPc) : Needed)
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
                    Debug.Log("[Enso] Switched on " + feature.name + ".");
                }
            }
        }
    }
}
