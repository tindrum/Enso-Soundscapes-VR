// Enso Soundscapes (Unity port) — closes SteamVR's menu when it is in front of Enso at launch, in a Windows build.
//
// SteamVR only hides its menu by itself for apps that it launches itself. Started any other way (from Steam as a
// non-Steam game, or by a double-click), Enso opens behind the menu's "Resume" page, and gets no controllers until
// someone clicks that. SteamVR comes with a command that does the same as the click: vrcmd --hidedashboard.
// The Steam Frame has no such command within reach of an app, so there a helper does it: SteamFrame/enso-start-fix.py.
//
// It stops for good once the controllers work, so it doesn't close a menu that you open later.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.OpenXR;
using Debug = UnityEngine.Debug;

namespace Enso.UnityApp
{
    static class SteamMenu
    {
        const float FirstTry = 0.5f, Between = 1.5f, Settled = 2; // seconds
        const int MostTries = 8; // your controllers may just be off
        const int Patience = 5000; // milliseconds for the command to finish

        [Serializable] sealed class Paths { public string[] runtime = null; }

        static bool done;
        static float next = FirstTry, working;
        static int tries;
        static string command;
        static volatile bool running;

        /// <summary>Call every frame while VR runs.</summary>
        public static void Tick()
        {
            if (done || running) return;
            working = Works(XRNode.LeftHand) || Works(XRNode.RightHand) ? working + Time.unscaledDeltaTime : 0;
            next -= Time.unscaledDeltaTime;
            if (tries > 0 && working > Settled) { done = true; return; }
            if (next > 0 || tries > 0 && working > 0) return;
            if (tries == MostTries) { done = true; Debug.Log("[Enso] Stopped closing SteamVR's menu: still no controllers."); return; }
            if (command == null && (command = Find()) == null) { done = true; return; }
            tries++; // the first one even if the controllers seem to work: without a menu it does nothing
            next = Between;
            running = true;
            ThreadPool.QueueUserWorkItem(_ => Hide());
        }

        /// <summary>SteamVR gives no controllers to an app that is behind its menu.</summary>
        static bool Works(XRNode hand) => InputDevices.GetDeviceAtXRNode(hand).TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && tracked;

        static string Find()
        {
            if (OpenXRRuntime.name.IndexOf("SteamVR", StringComparison.OrdinalIgnoreCase) < 0) return null;
            try
            {
                string list = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "openvr", "openvrpaths.vrpath");
                foreach (var folder in JsonUtility.FromJson<Paths>(ReadyModel.Read(list)).runtime)
                {
                    string file = Path.Combine(folder, "bin", "win64", "vrcmd.exe");
                    if (File.Exists(file)) return file;
                }
                Debug.LogWarning("[Enso] Can't close SteamVR's menu: SteamVR's vrcmd.exe wasn't found.");
            }
            catch (Exception e) { Debug.LogWarning("[Enso] Can't close SteamVR's menu: " + e.Message); }
            return null;
        }

        /// <summary>Not on the main thread, because the command can take seconds.</summary>
        static void Hide()
        {
            try
            {
                var start = new ProcessStartInfo(command, "--hidedashboard")
                {
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, WorkingDirectory = Path.GetDirectoryName(command),
                };
                using (var p = Process.Start(start))
                {
                    if (p.WaitForExit(Patience)) Debug.Log("[Enso] Asked SteamVR to close its menu: " + p.StandardOutput.ReadToEnd().Trim() + " (exit code " + p.ExitCode + ")");
                    else
                    {
                        p.Kill();
                        Debug.LogWarning("[Enso] SteamVR's vrcmd didn't finish closing the menu.");
                    }
                }
            }
            catch (Exception e)
            {
                done = true;
                Debug.LogWarning("[Enso] Can't close SteamVR's menu: " + e.Message);
            }
            finally { running = false; }
        }
    }
}
#endif
