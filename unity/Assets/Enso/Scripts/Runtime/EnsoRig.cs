// Enso Soundscapes (Unity port) — the player rig: head-tracked camera and two
// controller rays through Unity's built-in XR input (works with OpenXR on the
// Steam Frame, standalone or over SteamVR), plus a mouse preview in the Editor
// when no headset is running: left-click to use things, right-drag to look,
// G (or the middle button) for the grip and F for the bumper, mouse wheel
// while gripping to push/pull, WASD to walk, and in place of
// the thumbstick, Space (forward), Q and E (left and right) and X (back). I, J, K and L
// stand in for the other hand's thumbstick (while gripping, or in Smooth), and O for pressing it in.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.OpenXR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
// The Input System has its own InputDevice and CommonUsages; this file means the XR ones.
using CommonUsages = UnityEngine.XR.CommonUsages;
using InputDevice = UnityEngine.XR.InputDevice;

namespace Enso.UnityApp
{
    public sealed class EnsoRig : MonoBehaviour
    {
        public static EnsoRig Instance { get; private set; }
        public Camera Cam { get; private set; }
        public Transform Head => Cam.transform;
        public bool XrActive { get; private set; }
        public Locomotion Locomotion { get; private set; }
        public Pointer Left => left;
        public Pointer Right => right;
        /// <summary>Only in the desktop preview.</summary>
        public Pointer MousePointer => mouse;
        /// <summary>In the desktop preview, the keys that stand in for the other hand's thumbstick.</summary>
        public Pointer OffHand => offHand;
        public PassThrough PassThrough { get; private set; }

        /// <summary>
        /// What each controller reports: how hard its grip is squeezed, 0 to 1, with the most in the latest
        /// squeeze, and its bumper. Then which kind of controller the headset says it is, and in the APK
        /// whether the Steam Frame shows Enso's flat window too.
        /// </summary>
        public string ControllerReadout => XrActive
            ? "Left:  " + Numbers(left) + "\nRight:  " + Numbers(right) + "\n" + controllerName +
              (AndroidLaunch.FlatWindow == "" ? "" : "   " + AndroidLaunch.FlatWindow)
            : "Mouse:  " + Numbers(mouse);
        static string Numbers(Pointer p) =>
            "grip " + p.Grip.ToString("0.00") + " (most " + p.GripPeak.ToString("0.00") + "),  " + ButtonWords.Fit(p.Bumper ? "bumper PRESSED" : "bumper up");
        string controllerName = "";

        Transform origin;
        Pointer left, right, mouse;
        Pointer offHand; // in the desktop preview: only its thumbstick is used
        ControllerModel leftModel, rightModel;
        float yaw, pitch;
        bool floorChecked, floorKnown, headTracked;
        bool leftHasBumper, rightHasBumper;
        static readonly InputFeatureUsage<bool> BumperUsage = new InputFeatureUsage<bool>("ShoulderButton");
        /// <summary>
        /// On a PC, A and X always work as the bumper, in case SteamVR presents another headset's controllers as the Steam
        /// Frame's: those would report a bumper that nobody can press. In the APK, a controller with a bumper uses only that.
        /// </summary>
#if UNITY_STANDALONE || UNITY_EDITOR
        const bool FaceButtonToo = true;
#else
        const bool FaceButtonToo = false;
#endif
        static readonly List<XRInputSubsystem> subsystems = new List<XRInputSubsystem>();
        readonly Dictionary<InputDevice, (InputFeatureUsage<Vector3> pos, InputFeatureUsage<Quaternion> rot, bool aim)> poseUsages =
            new Dictionary<InputDevice, (InputFeatureUsage<Vector3>, InputFeatureUsage<Quaternion>, bool)>();

        public static EnsoRig Create()
        {
            var root = new GameObject("Enso Rig");
            var rig = root.AddComponent<EnsoRig>();
            rig.Build();
            return rig;
        }

        void Build()
        {
            Instance = this;
            ButtonWords.Now = ButtonWords.Kind.Bumper; // until a controller says otherwise
            origin = transform;
            Cam = Camera.main;
            if (Cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                Cam = camGo.AddComponent<Camera>();
            }
            if (Cam.GetComponent<AudioListener>() == null) Cam.gameObject.AddComponent<AudioListener>();
            Cam.transform.SetParent(origin, false);
            Cam.transform.localPosition = new Vector3(0, 1.6f, 0);
            Cam.transform.localRotation = Quaternion.identity;
            Cam.nearClipPlane = 0.03f;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color(0.035f, 0.04f, 0.05f);

            left = new Pointer("Left", origin) { IsLeft = true };
            right = new Pointer("Right", origin);
            mouse = new Pointer("Mouse", origin) { ShowRay = false };
            offHand = new Pointer("Off Hand", origin) { ShowRay = false };
            offHand.SetVisible(false);
            left.Other = right;
            right.Other = left;
            offHand.Other = mouse;
            leftModel = ControllerModel.CreateLeft(origin);
            rightModel = ControllerModel.CreateRight(origin);
            Locomotion = new Locomotion(origin, Head);
            PassThrough = new PassThrough(this);
            Application.onBeforeRender += UpdateHeadPose;
        }

        void OnDestroy()
        {
            Application.onBeforeRender -= UpdateHeadPose;
            foreach (var s in subsystems) s.trackingOriginUpdated -= OnTrackingOriginUpdated;
        }

        /// <summary>
        /// How high your eyes are above the floor, in meters. Null while that isn't known, and until a
        /// controller is tracked: before that, Steam's launch screen may still be in front of you.
        /// </summary>
        public float? EyeHeight =>
            XrActive && floorKnown && headTracked && (left.Tracked || right.Tracked) ? Cam.transform.localPosition.y : (float?)null;

        void OnTrackingOriginUpdated(XRInputSubsystem s) => Locomotion.TrackingOriginChanged();

        public static Vector3 HeadPosition => Instance != null ? Instance.Head.position : new Vector3(0, 1.6f, 0);

        /// <summary>Turn an object to face the viewer (rotating around the vertical axis only).</summary>
        public static void FaceViewer(Transform t)
        {
            Vector3 d = t.position - HeadPosition;
            d.y = 0;
            if (d.sqrMagnitude > 1e-4f) t.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        }

        void EnsureFloorOrigin()
        {
            if (floorChecked) return;
            SubsystemManager.GetSubsystems(subsystems);
            if (subsystems.Count == 0) return;
            floorChecked = true;
            bool floor = false;
            foreach (var s in subsystems) s.trackingOriginUpdated += OnTrackingOriginUpdated;
            foreach (var s in subsystems)
                if (s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor)) floor = true;
            floorKnown = floor;
            // Without floor tracking, the origin is at your eyes: lift the rig to standing height.
            origin.position = new Vector3(origin.position.x, floor ? 0f : 1.6f, origin.position.z);
        }

        void UpdateHeadPose()
        {
            headTracked = false;
            if (!XrActive) return;
            var head = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
            if (!head.isValid) head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (head.isValid)
            {
                if (head.TryGetFeatureValue(CommonUsages.centerEyePosition, out Vector3 p) ||
                    head.TryGetFeatureValue(CommonUsages.devicePosition, out p))
                {
                    Cam.transform.localPosition = p;
                    headTracked = !head.TryGetFeatureValue(CommonUsages.trackingState, out InputTrackingState state) ||
                                  (state & InputTrackingState.Position) != 0;
                }
                if (head.TryGetFeatureValue(CommonUsages.centerEyeRotation, out Quaternion r) ||
                    head.TryGetFeatureValue(CommonUsages.deviceRotation, out r))
                    Cam.transform.localRotation = r;
            }
        }

        bool TryGetPointerPose(InputDevice dev, out Vector3 pos, out Quaternion rot)
        {
            pos = default; rot = Quaternion.identity;
            if (!poseUsages.TryGetValue(dev, out var u))
            {
                // Prefer the "aim"/pointer pose if the runtime exposes one; otherwise use the grip pose.
                var list = new List<InputFeatureUsage>();
                dev.TryGetFeatureUsages(list);
                InputFeatureUsage<Vector3> posU = CommonUsages.devicePosition;
                InputFeatureUsage<Quaternion> rotU = CommonUsages.deviceRotation;
                bool aim = false;
                foreach (var f in list)
                {
                    string n = f.name.ToLowerInvariant();
                    if (n.Contains("pointer") && n.Contains("position") && f.type == typeof(Vector3)) { posU = new InputFeatureUsage<Vector3>(f.name); aim = true; }
                    if (n.Contains("pointer") && n.Contains("rotation") && f.type == typeof(Quaternion)) rotU = new InputFeatureUsage<Quaternion>(f.name);
                }
                u = (posU, rotU, aim);
                poseUsages[dev] = u;
            }
            if (!dev.TryGetFeatureValue(u.pos, out pos) || !dev.TryGetFeatureValue(u.rot, out rot)) return false;
            if (!u.aim) rot *= Quaternion.Euler(35f, 0, 0); // grip poses point along the handle; tilt toward where you aim
            return true;
        }

        void UpdateController(Pointer p, XRNode node, ref bool hasBumper)
        {
            var dev = InputDevices.GetDeviceAtXRNode(node);
            if (!dev.isValid || !TryGetPointerPose(dev, out Vector3 pos, out Quaternion rot))
            {
                p.SetVisible(false);
                p.ShowRay = false;
                p.Tracked = false;
                p.Stick = Vector2.zero;
                p.StickClick = false;
                if (p.Active != null || p.Held != null || p.Switching != null) { p.Pressed = false; p.Grip = 0; p.Bumper = false; p.Update(); }
                p.Grip = 0;
                p.Bumper = false;
                return;
            }
            p.ShowRay = true;
            p.Tracked = true;
            p.Origin = origin.TransformPoint(pos);
            p.Rotation = origin.rotation * rot;
            p.Direction = p.Rotation * Vector3.forward;
            bool palm = dev.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 gripAt) & dev.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion gripTurned);
            p.GripOrigin = palm ? origin.TransformPoint(gripAt) : p.Origin;
            p.GripRotation = palm ? origin.rotation * gripTurned : p.Rotation;
            bool trig = false;
            if (dev.TryGetFeatureValue(CommonUsages.triggerButton, out bool tb)) trig = tb;
            if (!trig && dev.TryGetFeatureValue(CommonUsages.trigger, out float tv)) trig = tv > 0.55f;
            p.Pressed = trig;
            p.Grip = dev.TryGetFeatureValue(CommonUsages.grip, out float squeeze) ? squeeze : 0;
            // Only the Steam Frame's own profile has bumpers. Without one, A on the right hand and X on the left do its job.
            hasBumper = dev.TryGetFeatureValue(BumperUsage, out bool bumper);
            p.Bumper = bumper;
            if (!hasBumper || FaceButtonToo) p.Bumper |= dev.TryGetFeatureValue(CommonUsages.primaryButton, out bool a) && a;
            controllerName = p.DeviceName = dev.name;
            p.Stick = dev.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 stick) ? stick : Vector2.zero;
            p.StickClick = dev.TryGetFeatureValue(CommonUsages.primary2DAxisClick, out bool click) && click;
            if (p.IsWand)
            {
                // A VIVE wand has neither a thumbstick nor A or X, but a touchpad and a menu button.
                p.Pad.Update(p.Stick.x, p.Stick.y, p.StickClick);
                p.Stick = new Vector2(p.Pad.X, p.Pad.Y);
                p.StickClick = p.Pad.Click;
                p.Bumper |= dev.TryGetFeatureValue(CommonUsages.menuButton, out bool menu) && menu;
            }
            p.Update();
            // Each pulse outlasts a frame, so together they feel continuous, and stop soon after you let go.
            float rumble = p.Rumble > 0 ? p.Rumble : p.Held == null && p.Active == null && p.Switching == null ? p.Touch : 0;
            rumble = Mathf.Max(rumble, p.Event);
            p.FeltEvent();
            if (rumble > 0) dev.SendHapticImpulse(0, rumble, 0.05f);
        }

#if UNITY_STANDALONE || UNITY_EDITOR
        static string StereoWas => " (the project's setting: " + (PcStereo.Was ?? "unknown") + ")";
#else
        const string StereoWas = "";
#endif

        /// <summary>
        /// Once per run, a few seconds after the headset is tracked: how VR is set up, for finding out why a headset
        /// shows something wrong. A right picture has both eyes, and eyes at your real height above the floor.
        /// </summary>
        void Report()
        {
            if (reported || !headTracked || (trackedFor += Time.unscaledDeltaTime) < ReportAfter) return;
            reported = true;
            Debug.Log("[Enso] VR: " + OpenXRRuntime.name + " " + OpenXRRuntime.version + ", headset " + InputDevices.GetDeviceAtXRNode(XRNode.Head).name +
                ", " + SystemInfo.graphicsDeviceType + ", " + XRSettings.stereoRenderingMode + StereoWas + ", " + BuiltFor +
                ". Floor " + (floorKnown ? "known" : "NOT known, so 1.6 m is assumed") + ", eyes " + Head.position.y.ToString("0.00") + " m above it. Controllers: " +
                (controllerName == "" ? "none yet" : controllerName) + ".");
        }

#if UNITY_ANDROID
        const string BuiltFor = "build target Android";
#else
        const string BuiltFor = "build target PC";
#endif
        const float ReportAfter = 5; // seconds
        float trackedFor;
        bool reported;

        static void Tilt(Pointer p) => p.Tilting?.Tilt(p.Stick, p.StickClick);

        void Update()
        {
            XrActive = XRSettings.isDeviceActive;
            Physics.SyncTransforms();
            if (XrActive)
            {
                AndroidLaunch.VrHasRun = true;
                EnsureFloorOrigin();
                UpdateHeadPose();
                Locomotion.CenterAtStart(headTracked, left.Tracked || right.Tracked);
                mouse.SetVisible(false);
                mouse.Tracked = false;
                Locomotion.Tick(mouse, 0, true);
                Locomotion.Tick(left, Time.unscaledDeltaTime, Locomotion.LeftStickMoves);
                Locomotion.Tick(right, Time.unscaledDeltaTime, !Locomotion.LeftStickMoves);
                UpdateController(left, XRNode.LeftHand, ref leftHasBumper);
                UpdateController(right, XRNode.RightHand, ref rightHasBumper);
                if (left.Tracked || right.Tracked) ButtonWords.Now =
                    left.Tracked && leftHasBumper || right.Tracked && rightHasBumper ? ButtonWords.Kind.Bumper :
                    left.Tracked && left.IsWand || right.Tracked && right.IsWand ? ButtonWords.Kind.Wand : ButtonWords.Kind.Letters;
                Report();
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                SteamMenu.Tick();
#endif
                Tilt(left);
                Tilt(right);
            }
            else
            {
                left.SetVisible(false); left.ShowRay = false;
                right.SetVisible(false); right.ShowRay = false;
                left.Tracked = right.Tracked = false;
                Locomotion.Tick(left, 0, true);
                Locomotion.Tick(right, 0, true);
                UpdateDesktop();
            }
            leftModel.Tick(left);
            rightModel.Tick(right);
        }

        // ---------------- desktop preview ----------------

        void UpdateDesktop()
        {
            Vector2 mp = DesktopInput.MousePosition;
            if (DesktopInput.RightHeld)
            {
                Vector2 d = DesktopInput.MouseDelta;
                yaw += d.x * 0.15f;
                pitch = Mathf.Clamp(pitch - d.y * 0.15f, -80, 80);
            }
            Vector3 move = Vector3.zero;
            if (DesktopInput.Key('W')) move += Vector3.forward;
            if (DesktopInput.Key('S')) move += Vector3.back;
            if (DesktopInput.Key('A')) move += Vector3.left;
            if (DesktopInput.Key('D')) move += Vector3.right;
            Cam.transform.localRotation = Quaternion.Euler(pitch, yaw, 0);
            if (move != Vector3.zero)
            {
                var flat = Quaternion.Euler(0, yaw, 0) * move.normalized;
                Cam.transform.localPosition += flat * 1.5f * Time.deltaTime;
            }

            Locomotion.Tick(mouse, Time.unscaledDeltaTime, true);
            // The other hand has no ray to aim a teleport with.
            offHand.Tracked = Locomotion.Smooth;
            Locomotion.Tick(offHand, Time.unscaledDeltaTime, false);
            var ray = Cam.ScreenPointToRay(mp);
            mouse.Origin = ray.origin;
            mouse.Direction = ray.direction;
            mouse.Rotation = Quaternion.LookRotation(ray.direction);
            mouse.Tracked = true;
            mouse.Pressed = DesktopInput.LeftHeld;
            mouse.Grip = DesktopInput.Key('G') || DesktopInput.MiddleHeld ? 1f : 0f;
            mouse.Bumper = DesktopInput.Key('F');
            mouse.Stick = DesktopInput.Stick;
            mouse.WheelDelta = DesktopInput.Wheel * 0.25f;
            mouse.Update();
            offHand.Stick = DesktopInput.OtherStick;
            offHand.StickClick = DesktopInput.Key('O');
            Tilt(offHand);
        }
    }

    /// <summary>Mouse/keyboard for the desktop preview, with either Unity input setting.</summary>
    static class DesktopInput
    {
        /// <summary>Keys that stand in for the thumbstick.</summary>
        public static Vector2 Stick => Key(' ') ? Vector2.up : Key('X') ? Vector2.down : Key('Q') ? Vector2.left : Key('E') ? Vector2.right : Vector2.zero;

        /// <summary>Keys that stand in for the other hand's thumbstick.</summary>
        public static Vector2 OtherStick => new Vector2((Key('L') ? 1 : 0) - (Key('J') ? 1 : 0), (Key('I') ? 1 : 0) - (Key('K') ? 1 : 0));

#if ENABLE_INPUT_SYSTEM
        public static Vector2 MousePosition => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        public static Vector2 MouseDelta => Mouse.current != null ? Mouse.current.delta.ReadValue() * 0.5f : Vector2.zero;
        public static bool LeftHeld => Mouse.current != null && Mouse.current.leftButton.isPressed;
        public static bool RightHeld => Mouse.current != null && Mouse.current.rightButton.isPressed;
        public static bool MiddleHeld => Mouse.current != null && Mouse.current.middleButton.isPressed;
        public static float Wheel => Mouse.current != null ? Mathf.Clamp(Mouse.current.scroll.ReadValue().y / 120f, -1, 1) : 0f;
        public static bool Key(char c)
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            switch (c)
            {
                case 'W': return kb.wKey.isPressed;
                case 'A': return kb.aKey.isPressed;
                case 'S': return kb.sKey.isPressed;
                case 'D': return kb.dKey.isPressed;
                case 'Q': return kb.qKey.isPressed;
                case 'E': return kb.eKey.isPressed;
                case 'X': return kb.xKey.isPressed;
                case 'F': return kb.fKey.isPressed;
                case 'G': return kb.gKey.isPressed;
                case 'I': return kb.iKey.isPressed;
                case 'J': return kb.jKey.isPressed;
                case 'K': return kb.kKey.isPressed;
                case 'L': return kb.lKey.isPressed;
                case 'O': return kb.oKey.isPressed;
                case ' ': return kb.spaceKey.isPressed;
                default: return false;
            }
        }
#else
        public static Vector2 MousePosition => Input.mousePosition;
        public static Vector2 MouseDelta => new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 10f;
        public static bool LeftHeld => Input.GetMouseButton(0);
        public static bool RightHeld => Input.GetMouseButton(1);
        public static bool MiddleHeld => Input.GetMouseButton(2);
        public static float Wheel => Mathf.Clamp(Input.mouseScrollDelta.y, -1, 1);
        public static bool Key(char c)
        {
            switch (c)
            {
                case 'W': return Input.GetKey(KeyCode.W);
                case 'A': return Input.GetKey(KeyCode.A);
                case 'S': return Input.GetKey(KeyCode.S);
                case 'D': return Input.GetKey(KeyCode.D);
                case 'Q': return Input.GetKey(KeyCode.Q);
                case 'E': return Input.GetKey(KeyCode.E);
                case 'X': return Input.GetKey(KeyCode.X);
                case 'F': return Input.GetKey(KeyCode.F);
                case 'G': return Input.GetKey(KeyCode.G);
                case 'I': return Input.GetKey(KeyCode.I);
                case 'J': return Input.GetKey(KeyCode.J);
                case 'K': return Input.GetKey(KeyCode.K);
                case 'L': return Input.GetKey(KeyCode.L);
                case 'O': return Input.GetKey(KeyCode.O);
                case ' ': return Input.GetKey(KeyCode.Space);
                default: return false;
            }
        }
#endif
    }
}
