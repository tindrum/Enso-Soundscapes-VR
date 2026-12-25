// Enso Soundscapes (Unity port) — see your real room through the headset's
// cameras, in place of the black sky and the moon.
//
// The app never touches the camera pictures. It asks the headset, through OpenXR,
// to blend by transparency: wherever our image is see-through, the headset fills in
// the room. This works the same in the APK and when streaming from SteamVR.
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.NativeTypes;

namespace Enso.UnityApp
{
    public sealed class PassThrough
    {
        /// <summary>
        /// Unity only lets OpenXR features change the blend mode. This one exists just to reach that call,
        /// so there is nothing to tick in Project Settings.
        /// </summary>
        sealed class Blend : OpenXRFeature
        {
            public static void Set(XrEnvironmentBlendMode mode) => SetEnvironmentBlendMode(mode);
            public static XrEnvironmentBlendMode Current => GetEnvironmentBlendMode();
        }

        readonly EnsoRig rig;
        readonly Color sky;
        readonly bool hdr;
        Coroutine check;

        /// <summary>Always off when the app starts.</summary>
        public bool On { get; private set; }
        /// <summary>Why the room isn't showing although it is switched on, or null.</summary>
        public string Problem { get; private set; }

        public PassThrough(EnsoRig rig)
        {
            this.rig = rig;
            sky = rig.Cam.backgroundColor;
            hdr = rig.Cam.allowHDR;
        }

        public void Set(bool on)
        {
            if (on == On) return;
            On = on;
            Problem = null;
            MoonGround.Shown = !on;
            rig.Cam.backgroundColor = on ? Color.clear : sky;
            rig.Cam.allowHDR = hdr && !on; // some HDR image formats can't store transparency

            if (check != null) rig.StopCoroutine(check);
            check = null;
            if (!rig.XrActive) { if (on) Problem = "The real room only shows in a headset."; return; }
            try
            {
                Blend.Set(on ? XrEnvironmentBlendMode.AlphaBlend : XrEnvironmentBlendMode.Opaque);
                if (on) check = rig.StartCoroutine(CheckBlend());
            }
            catch (Exception e) { Fail(e.Message); }
        }

        /// <summary>A headset that can't do it stays opaque without raising an error, so look a moment later.</summary>
        IEnumerator CheckBlend()
        {
            yield return new WaitForSecondsRealtime(0.5f);
            check = null;
            if (!On || !rig.XrActive) yield break;
            var mode = Blend.Current;
            if (mode == XrEnvironmentBlendMode.AlphaBlend) Debug.Log("[Enso] Pass-through is on.");
            else Fail("blend mode is " + mode);
        }

        void Fail(string why)
        {
            Debug.LogWarning("[Enso] Pass-through isn't available: " + why);
            if (On) Problem = "The headset didn't offer its camera view.";
        }
    }
}
