// Enso Soundscapes (Unity port) — on a PC, always draws each eye on its own (Unity calls it Multi-pass). With single
// pass, which draws both at once, the HTC Vive XR Elite showed an edge-on moon in the left eye only, and why isn't known.
// The project's setting for it is easily lost, so this doesn't rely on it. The Frame's APK keeps single pass.
#if UNITY_STANDALONE || UNITY_EDITOR
using UnityEngine;
using UnityEngine.XR.OpenXR;

namespace Enso.UnityApp
{
    static class PcStereo
    {
        /// <summary>What it was before, for the Console. Null if VR isn't set up.</summary>
        public static string Was { get; private set; }

        // The earliest moment there is: VR itself starts right after it.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void BeforeVr()
        {
            Was = null;
            Set();
        }

        // Again once VR runs, in case the settings weren't loaded yet or VR started some other way.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Set()
        {
            var settings = OpenXRSettings.Instance; // in the Editor these are the PC's, whichever platform is active
            if (settings == null) return;
            if (Was == null) Was = settings.renderMode.ToString();
            if (settings.renderMode != OpenXRSettings.RenderMode.MultiPass) settings.renderMode = OpenXRSettings.RenderMode.MultiPass;
        }
    }
}
#endif
