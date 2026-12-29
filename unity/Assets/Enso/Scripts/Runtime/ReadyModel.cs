// Enso Soundscapes (Unity port) — a model of a well-known controller that comes with Enso, for
// a PC where SteamVR's own model can't be shown (see ControllerModel.cs). The models are from the
// WebXR Input Profiles: see Resources/EnsoControllers/SOURCES.txt. Their middle is the grip pose, the
// point in your palm that OpenXR reports, so they need no measuring. Each moving part has
// three nodes: _min and _max are its places when let go and pressed, and _value is the one to move.
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using GLTFast;
using GLTFast.Logging;
using UnityEngine;
using UnityEngine.XR.OpenXR;

namespace Enso.UnityApp
{
    public sealed class ReadyModel
    {
        const float PressSeconds = 0.06f; // the trigger only says pressed or not, so its movement is made up

        /// <summary>A moving part. How far it is pressed goes from 0 to 1.</summary>
        sealed class Mover
        {
            public Transform Value, Min, Max;

            public void Set(float t)
            {
                Value.localPosition = Vector3.Lerp(Min.localPosition, Max.localPosition, t);
                Value.localRotation = Quaternion.Slerp(Min.localRotation, Max.localRotation, t);
            }
        }

        /// <summary>The parts that do Enso's jobs, for lighting them up. Empty if the controller lacks it.</summary>
        public Renderer[] Settings = new Renderer[0], Trigger = new Renderer[0], Grip = new Renderer[0];
        /// <summary>The middle of the button that belongs to the headset or SteamVR, and takes you out of Enso.</summary>
        public Transform Exit { get; private set; }
        /// <summary>It is one of the long VIVE controllers, where that button is on the handle.</summary>
        public bool IsWand { get; private set; }
        public bool Loading { get; private set; } = true;
        public bool Loaded { get; private set; }

        Mover settings, trigger, grip, gripMirror, stickX, stickY;
        float pulled;
        GltfImport gltf;
        GameObject root;
        readonly CancellationTokenSource cancel = new CancellationTokenSource();

        /// <summary>Starts loading the model for the headset in use. Null if Enso has none.</summary>
        public static ReadyModel ForHeadset(Pointer p, bool isLeft, Transform parent, IDeferAgent budget)
        {
            string name = p.IsWand ? KnownHeadsets.ViveWand : Which(p.DeviceName);
            if (name == null) return null;
            string fileName = name + (name == KnownHeadsets.ViveWand ? "" : isLeft ? "-left" : "-right");
            var file = Resources.Load<TextAsset>("EnsoControllers/" + fileName);
            if (file == null)
            {
                Debug.LogWarning("[Enso] The controller model " + fileName + " is missing from Resources.");
                return null;
            }
            byte[] data = file.bytes;
            // Don't use it after this, not even its name. That works in the Editor, but in a build it is an error, and the controllers stay gray.
            Resources.UnloadAsset(file);
            var m = new ReadyModel { IsWand = name == KnownHeadsets.ViveWand };
            m.Load(data, fileName, name, isLeft, parent, budget, p.IsWand ? "menu" : isLeft ? "x_button" : "a_button");
            return m;
        }

        async void Load(byte[] data, string fileName, string name, bool isLeft, Transform parent, IDeferAgent budget, string settingsButton)
        {
            bool ok = false;
            try
            {
                gltf = new GltfImport(null, budget, new ControllerModel.ControllerMaterials(), new ConsoleLogger());
                ok = await gltf.Load(data, null, null, cancel.Token) && !cancel.IsCancellationRequested;
                if (ok)
                {
                    root = new GameObject(fileName);
                    root.SetActive(false);
                    root.transform.SetParent(parent, false);
                    var nodes = new ControllerModel.Nodes(gltf, root.transform);
                    ok = await gltf.InstantiateSceneAsync(nodes, gltf.DefaultSceneIndex ?? 0, cancel.Token) && !cancel.IsCancellationRequested;
                    if (ok)
                    {
                        settings = Part(nodes, settingsButton + "_pressed", ref Settings);
                        trigger = Part(nodes, "xr_standard_trigger_pressed", ref Trigger);
                        grip = Part(nodes, "xr_standard_squeeze_pressed", ref Grip);
                        var other = new Renderer[0];
                        gripMirror = Part(nodes, "xr_standard_squeeze_pressed_mirror", ref other); // the wands have a grip on both sides
                        if (other.Length > 0)
                        {
                            var both = new List<Renderer>(Grip);
                            both.AddRange(other);
                            Grip = both.ToArray();
                        }
                        stickX = Part(nodes, "xr_standard_thumbstick_xaxis_pressed", ref other);
                        stickY = Part(nodes, "xr_standard_thumbstick_yaxis_pressed", ref other);
                        Exit = FindExit(nodes, name, isLeft);
                        root.SetActive(true);
                    }
                }
            }
            catch (OperationCanceledException) { ok = false; }
            catch (Exception e) { ok = false; Debug.LogException(e); }
            Loaded = ok;
            Loading = false;
            if (!ok) Release();
        }

        /// <summary>On these controllers Enso can't use it, so it only gets a label. HTC's has it as a part; on the others it is only painted on.</summary>
        Transform FindExit(ControllerModel.Nodes nodes, string name, bool isLeft)
        {
            if (name == KnownHeadsets.ViveFocus3) return nodes.Find(isLeft ? "menu_pressed_value" : "HomeButton_pressed_value");
            var at = new GameObject("Exit Button").transform;
            at.SetParent(root.transform, false);
            // Measured on the models, in meters. glTFast mirrors X.
            at.localPosition = name == KnownHeadsets.Quest3 ? new Vector3(isLeft ? 0.014f : -0.014f, 0.009f, -0.0176f) : new Vector3(0, 0.0149f, 0.0176f);
            return at;
        }

        static Mover Part(ControllerModel.Nodes nodes, string name, ref Renderer[] looks)
        {
            var m = new Mover { Value = nodes.Find(name + "_value", true), Min = nodes.Find(name + "_min", true), Max = nodes.Find(name + "_max", true) };
            if (m.Value == null || m.Min == null || m.Max == null) return null;
            looks = m.Value.GetComponentsInChildren<Renderer>(true);
            return m;
        }

        /// <summary>Puts it in your hand. Call every frame while it shows.</summary>
        public void Show(Pointer p)
        {
            // glTFast mirrors X where OpenXR mirrors Z: half a turn apart (see ControllerModel.cs).
            root.transform.SetPositionAndRotation(p.GripOrigin, p.GripRotation * Quaternion.Euler(0, 180, 0));
            pulled = Mathf.MoveTowards(pulled, p.Pressed ? 1 : 0, Time.unscaledDeltaTime / PressSeconds);
            settings?.Set(p.Bumper ? 1 : 0);
            trigger?.Set(pulled);
            grip?.Set(p.Grip);
            gripMirror?.Set(p.Grip);
            stickX?.Set((1 + p.Stick.x) / 2);
            stickY?.Set((1 - p.Stick.y) / 2); // the model's axis points toward you
        }

        public void Release()
        {
            Loaded = false;
            if (Loading) cancel.Cancel(); // Load then comes back here
            if (root != null) UnityEngine.Object.Destroy(root);
            root = null;
            gltf?.Dispose();
            gltf = null;
        }

        // ---------------- which headset ----------------

#if UNITY_STANDALONE || UNITY_EDITOR
        // The few lines of SteamVR's files that matter here. The names are SteamVR's.
#pragma warning disable 0649
        [Serializable] sealed class Paths { public string[] config; }
        [Serializable] sealed class SteamVrSettings { public LastHeadset LastKnown; }
        [Serializable] sealed class LastHeadset { public string ActualHMDDriver, HMDManufacturer, HMDModel; }
#pragma warning restore 0649

        static bool looked;
        static string found;

        /// <summary>
        /// SteamVR keeps the headset it last started with in its settings file, which this only reads. OpenXR itself
        /// gives no more than the name of SteamVR's driver, and that is the same for every headset that streams with Steam Link.
        /// </summary>
        static string Which(string controller)
        {
            // Others, such as the Steam Frame's and the Index's, don't fit any of these models whatever the headset is.
            if (controller.IndexOf("Touch", StringComparison.OrdinalIgnoreCase) < 0) return null;
            if (looked) return found;
            looked = true;
            if (OpenXRRuntime.name.IndexOf("SteamVR", StringComparison.OrdinalIgnoreCase) < 0) return null;
            try
            {
                string list = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "openvr", "openvrpaths.vrpath");
                var last = JsonUtility.FromJson<SteamVrSettings>(Read(Path.Combine(JsonUtility.FromJson<Paths>(Read(list)).config[0], "steamvr.vrsettings"))).LastKnown;
                found = KnownHeadsets.ModelFor(last.ActualHMDDriver, last.HMDManufacturer, last.HMDModel);
                Debug.Log("[Enso] SteamVR's headset: driver '" + last.ActualHMDDriver + "', maker '" + last.HMDManufacturer + "', model '" + last.HMDModel +
                    "'. Controller model: " + (found ?? "none that fits, so a gray one") + ".");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Enso] Can't tell which headset SteamVR has, so the controllers are gray ones: " + e.Message);
            }
            return found;
        }

        internal static string Read(string path)
        {
            using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) // SteamVR may be writing it
            using (var reader = new StreamReader(file)) return reader.ReadToEnd();
        }
#else
        static string Which(string controller) => null;
#endif
    }
}
