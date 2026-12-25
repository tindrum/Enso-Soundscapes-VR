// Enso Soundscapes (Unity port) — starting and quitting as an APK.
//
// Quitting: Steam offers Play again only once Enso's Android process has ended. Unity
// can leave that process running after VR has closed, and Steam then says Resume. So
// when Enso is told to quit, this ends the process itself.
//
// Starting: tells whether the Steam Frame is showing Enso's flat Android window as well
// as VR, which can leave Steam's menu in front of Enso at launch.
//
// It does nothing in the Editor or in a PC build.
using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.XR.OpenXR;

namespace Enso.UnityApp
{
    public static class AndroidLaunch
    {
        /// <summary>For the bottom of the control panel. Empty when not running on a Steam Frame.</summary>
        public static string FlatWindow { get; private set; } = "";

        /// <summary>Set once VR has been running, so that a slow start isn't taken for the end of VR.</summary>
        public static bool VrHasRun;

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>How long Unity gets to close VR tidily, in milliseconds.</summary>
        const int Patience = 3000;

        static int waiting;

        [DllImport("c")] static extern void _exit(int status);
        [DllImport("c")] static extern int __system_property_get(string name, byte[] value);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            OpenXRRuntime.wantsToQuit += () => { ExitSoon("the headset asked Enso to quit"); return true; };

            // When the headset ends VR without asking to quit, Unity would wait for it to come back.
            OpenXRRuntime.wantsToRestart += () =>
            {
                if (!VrHasRun) return true;
                ExitSoon("VR ended");
                return false; // quit instead
            };

            // Unity's last word before it shuts down. VR is closed by now.
            Application.quitting += () =>
            {
                Debug.Log("[Enso] Quitting: ending the process.");
                PlayerPrefs.Save();
                _exit(0);
            };

            FlatWindow = ReadFlatWindow();
            Debug.Log("[Enso] Started. " + (FlatWindow == "" ? "Not on a Steam Frame, or it doesn't say how it shows Enso." : FlatWindow));
        }

        /// <summary>Ends the process even if Unity gets stuck on the way out.</summary>
        static void ExitSoon(string why)
        {
            Debug.Log("[Enso] Quitting: " + why + ".");
            PlayerPrefs.Save();
            if (Interlocked.Exchange(ref waiting, 1) != 0) return;
            new Thread(() => { Thread.Sleep(Patience); _exit(0); }) { IsBackground = true }.Start();
        }

        /// <summary>The Frame's Android layer notes at launch whether it shows the flat window.</summary>
        static string ReadFlatWindow()
        {
            try
            {
                var value = new byte[92]; // Android's limit for a property
                int length = __system_property_get("lepton.headless", value);
                switch (Encoding.ASCII.GetString(value, 0, Math.Max(length, 0)))
                {
                    case "true": return "Flat window: hidden";
                    case "false": return "Flat window: SHOWN";
                }
            }
            catch (Exception e) { Debug.LogWarning("[Enso] Couldn't read how the headset shows Enso: " + e.Message); }
            return "";
        }
#endif
    }
}
