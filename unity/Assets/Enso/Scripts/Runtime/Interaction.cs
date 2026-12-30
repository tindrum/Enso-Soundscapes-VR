// Enso Soundscapes (Unity port) — pointing at things with a controller ray (or
// the mouse): buttons, sliders, and grabbable objects. Same rules as the WebXR
// version, except that each control has one job. The trigger works buttons and
// sliders and plays notes, and never moves anything. The grip only moves things.
// The bumper works a sound orb's settings, brings up a tempo orb's menu and hides a pop-out panel. On the
// monolith it pauses the text instead. While
// gripping, push the thumbstick forward to send the thing farther away and pull
// back to bring it closer. Left and right roll a sound orb. The other hand's thumbstick turns a sound orb that you grip.
using System;
using UnityEngine;
using UnityEngine.Events;

namespace Enso.UnityApp
{
    public interface IPointerTarget
    {
        void Hover(bool on);
        void Press(Pointer p, RaycastHit hit);
        void Drag(Pointer p);
        void Release(Pointer p);
    }

    /// <summary>A target you can also use with the controller inside it, where its ray would miss it.</summary>
    public interface ITouchable : IPointerTarget { }

    /// <summary>A target that looks different depending on where you point at it. HoverAt comes every frame.</summary>
    public interface IHoverPoint : IPointerTarget { void HoverAt(Pointer p, RaycastHit hit); }

    /// <summary>
    /// Something the grip can hold. Every hold starts with Grip and ends with GripRelease, and
    /// GripMove comes every frame in between. While
    /// something is held, that controller's thumbstick belongs to it and doesn't move you.
    /// </summary>
    public interface IGrippable
    {
        bool CanGrip(RaycastHit hit);
        void Grip(Pointer p, RaycastHit hit);
        void GripMove(Pointer p);
        void GripRelease(Pointer p);
    }

    /// <summary>Something that the bumper shows or hides, or that has such a part, whether or not a grip is holding it.</summary>
    public interface ISwitchable { void Switch(Pointer p); }

    /// <summary>
    /// Something that the bumper can also be held on. Switch comes when it goes down, SwitchDrag every frame while it
    /// stays down, wherever the ray points by then, and SwitchRelease once when it is let go.
    /// </summary>
    public interface ISwitchHold : ISwitchable
    {
        void SwitchDrag(Pointer p);
        void SwitchRelease(Pointer p);
    }

    /// <summary>
    /// A sound orb: the trigger plays it without being stopped by it. While the trigger is held, PlayAt comes every frame
    /// for each one along the ray. first: it is the nearest. Nothing else behind one is reached. The trigger can also go down
    /// on nothing first, and then move onto one.
    /// </summary>
    public interface IPlayThrough : IPointerTarget { void PlayAt(Pointer p, RaycastHit hit, bool first); }

    /// <summary>
    /// A large thing that other things hang in front of and behind, such as the sun. The ray only stops at it when there is
    /// nothing to point at farther along, and notes play through it.
    /// </summary>
    public interface IBackdrop { }

    /// <summary>
    /// Something that this hand's thumbstick can also move while the trigger holds it. Then the stick does nothing else,
    /// until you let it spring back to the middle after letting go.
    /// </summary>
    public interface IStickTarget : IPointerTarget { bool UsesStick { get; } }

    /// <summary>One ray: a controller, or the mouse in the desktop preview.</summary>
    public sealed class Pointer
    {
        public Vector3 Origin, Direction = Vector3.forward;
        public Quaternion Rotation = Quaternion.identity; // of the hand. The mouse has the ray's
        public Vector3 GripOrigin;    // the middle of the controller's handle, in your palm
        public Quaternion GripRotation = Quaternion.identity; // and how the handle is turned
        public string DeviceName = ""; // what the headset software calls the controller
        /// <summary>It is one of the long controllers of the VIVE and VIVE Pro. This is Unity's name for them.</summary>
        public bool IsWand => DeviceName.IndexOf("Vive Controller", System.StringComparison.OrdinalIgnoreCase) >= 0;
        public readonly Touchpad Pad = new Touchpad(); // only used on those
        public Vector2 Stick;         // thumbstick, -1..1 (right and forward = +1)
        /// <summary>The thumbstick, for the control that the trigger holds. Zero until it has been in the middle, so a push that began earlier doesn't move it.</summary>
        public Vector2 ControlStick => stickFresh ? Stick : Vector2.zero;
        /// <summary>It belongs to a control that the trigger holds, or did when it was pushed.</summary>
        public bool StickTaken { get; private set; }
        bool stickFresh;
        const float StickCentered = 0.15f;
        public bool StickClick;       // the thumbstick is pressed in
        public Pointer Other;         // the other hand
        public bool Tracked;          // the controller's position is known
        public bool StickFree;        // the stick has been let go since you last held something, so it may move you
        public readonly StickGesture Gesture = new StickGesture(); // what a push of the stick means for moving you
        public bool Aiming;           // showing a teleport arc instead of the ray
        public float WheelDelta;      // mouse wheel in the desktop preview
        public float Rumble;          // set by the thing being held, every frame it should be felt: 0..1
        public float Touch;           // rumble from what the empty hand is touching: 0..1
        public float Event { get; private set; } // rumble from something happening elsewhere, whatever the hand is doing: 0..1
        public bool Pressed;          // the trigger
        public int Pulls { get; private set; } // how often it has gone down
        public bool IsLeft;           // the left hand's controller
        public float Grip;            // how far the grip is squeezed, 0..1
        public bool Bumper;
        public IGrippable Held { get; private set; }
        /// <summary>What the bumper is held on, if that is something that wants to know.</summary>
        public ISwitchHold Switching { get; private set; }
        public IPointerTarget Hovered, Active;
        public bool HasHit;
        public Vector3 HitPoint;
        bool wasPressed;
        bool sweeping;                // the trigger went down on nothing that uses it, so it plays the sound orbs it comes across
        const float GripOn = 0.25f, GripOff = 0.15f; // lets go at a looser squeeze than it takes hold, so it doesn't flicker
        /// <summary>The grip is squeezed hard enough to hold something.</summary>
        public bool Gripping => gripping;
        bool gripping, wasBumper;
        const float BumperSettle = 0.05f; // seconds that the bumper must stay up to count as let go, in case its switch bounces
        float bumperSeen = -1;
        /// <summary>The layers that rays and hands reach. Everything, except where most of it is out of sight: see Bedroom.</summary>
        public static int Sees = ~0;
        static readonly RaycastHit[] along = new RaycastHit[32];
        static readonly System.Collections.Generic.List<IPlayThrough> passed = new System.Collections.Generic.List<IPlayThrough>();
        /// <summary>The hardest that the grip was squeezed in this squeeze, or the last one.</summary>
        public float GripPeak { get; private set; }
        static readonly Collider[] touching = new Collider[8];

        /// <summary>While this is set, the rays reach nothing else, and go through everything in front of it. For when the rest can't be seen.</summary>
        public static Collider Only;

        /// <summary>What the other hand grips, if this thumbstick tilts it. Then it doesn't move you.</summary>
        public Grabbable Tilting =>
            Held == null && !StickTaken && Other != null && Other.Held is Grabbable g && g.Tilt != null ? g : null;

        /// <summary>Colors for the ray, from the thing it points at. Set it in every frame that they should show.</summary>
        public BeamColors Beam;
        LineRenderer line;
        readonly Gradient paint = new Gradient();
        readonly GradientColorKey[] paintKeys = new GradientColorKey[BeamColors.Points];
        static readonly GradientAlphaKey[] paintAlpha = { new GradientAlphaKey(0.9f, 0), new GradientAlphaKey(0.9f, 1) };
        bool painted;
        Transform cursor;
        public bool ShowRay = true;

        /// <summary>Rumble from something happening elsewhere. Call it every frame it should be felt; the strongest wins.</summary>
        public void Feel(float strength) => Event = Mathf.Max(Event, strength);
        public void FeltEvent() => Event = 0;

        public Pointer(string name, Transform parent)
        {
            var go = new GameObject(name + " Ray");
            go.transform.SetParent(parent, false);
            line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.startWidth = 0.004f; line.endWidth = 0.002f;
            line.sharedMaterial = Ui3D.Transparent(new Color(1, 1, 1, 0.45f));
            line.numCapVertices = 2;
            var c = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            UnityEngine.Object.Destroy(c.GetComponent<Collider>());
            c.name = name + " Cursor";
            c.transform.SetParent(parent, false);
            c.transform.localScale = Vector3.one * 0.012f;
            c.GetComponent<MeshRenderer>().sharedMaterial = Ui3D.Unlit(Color.white);
            cursor = c.transform;
        }

        public void SetVisible(bool on)
        {
            if (line.enabled != on) line.enabled = on;
            if (cursor.gameObject.activeSelf != on) cursor.gameObject.SetActive(on);
        }

        void DrawBeam(Vector3 end)
        {
            const int points = BeamColors.Points;
            if (!painted) line.positionCount = points;
            painted = true;
            for (int i = 0; i < points; i++)
            {
                float along = i / (points - 1f);
                line.SetPosition(i, Vector3.Lerp(Origin, end, along));
                paintKeys[i] = new GradientColorKey(new Color(Beam.Rgb[3 * i], Beam.Rgb[3 * i + 1], Beam.Rgb[3 * i + 2]), along);
            }
            paint.SetKeys(paintKeys, paintAlpha);
            line.colorGradient = paint;
        }

        sealed class Nearest : System.Collections.Generic.IComparer<RaycastHit>
        {
            public static readonly Nearest First = new Nearest();
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }

        /// <summary>
        /// Plays every sound orb along the ray, up to the first other thing in the way.
        /// </summary>
        void PlayThrough()
        {
            int n = Physics.RaycastNonAlloc(Origin, Direction, along, 25f, Sees, QueryTriggerInteraction.Collide);
            Array.Sort(along, 0, n, Nearest.First);
            passed.Clear();
            for (int i = 0; i < n; i++)
            {
                RaycastHit hit = along[i];
                var thing = hit.collider.GetComponentInParent<IPointerTarget>();
                if (thing is IBackdrop) continue;
                if (!(thing is IPlayThrough orb)) return;
                if (passed.Contains(orb)) continue; // another part of the same one
                orb.PlayAt(this, hit, passed.Count == 0);
                passed.Add(orb);
            }
        }

        /// <summary>When the ray stops at a backdrop, moves the hit on to the first thing behind it that can be used, if there is one.</summary>
        void LookBehind(ref RaycastHit hit, float maxDistance)
        {
            if (!(hit.collider.GetComponentInParent<IPointerTarget>() is IBackdrop)) return;
            int n = Physics.RaycastNonAlloc(Origin, Direction, along, maxDistance, Sees, QueryTriggerInteraction.Collide);
            Array.Sort(along, 0, n, Nearest.First);
            for (int i = 0; i < n; i++)
            {
                var thing = along[i].collider.GetComponentInParent<IPointerTarget>();
                if (thing is IBackdrop || thing == null && along[i].collider.GetComponentInParent<IGrippable>() == null) continue;
                hit = along[i];
                return;
            }
        }

        /// <summary>The touchable thing that the controller is inside, as a hit at no distance.</summary>
        bool TouchedThing(out RaycastHit hit)
        {
            int n = Physics.OverlapSphereNonAlloc(Origin, 0.02f, touching, Sees, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
                if (touching[i].GetComponentInParent<IPointerTarget>() is ITouchable &&
                    touching[i].Raycast(new Ray(Origin - Direction * 5f, Direction), out hit, 6f))
                {
                    hit.distance = 0;
                    hit.point = Origin;
                    return true;
                }
            hit = default;
            return false;
        }

        public void Update(float maxDistance = 25f)
        {
            Rumble = 0;
            Beam = null;
            bool down = Pressed && !wasPressed, centered = Stick.magnitude < StickCentered;
            if (down) Pulls++;
            bool onControl = Active is IStickTarget held && held.UsesStick;
            stickFresh = onControl && (stickFresh || centered);
            StickTaken = onControl || StickTaken && !centered;
            if (Active != null)
            {
                if (Pressed)
                {
                    Active.Drag(this);
                    if (Active is IPlayThrough) PlayThrough();
                }
                else
                {
                    Active.Release(this);
                    Active = null;
                }
            }
            bool wasGripping = gripping;
            gripping = Grip >= (wasGripping ? GripOff : GripOn);
            if (gripping) GripPeak = wasGripping ? Mathf.Max(GripPeak, Grip) : Grip;
            if (Held != null)
            {
                if (gripping) Held.GripMove(this);
                else { Held.GripRelease(this); Held = null; }
            }

            if (Bumper) bumperSeen = Time.unscaledTime;
            bool bumper = Bumper || wasBumper && Tracked && Time.unscaledTime - bumperSeen < BumperSettle;
            IPointerTarget target = null;
            IGrippable grippable = null;
            ISwitchable switchable = null;
            RaycastHit hit;
            HasHit = Only != null ? Only.Raycast(new Ray(Origin, Direction), out hit, maxDistance)
                : TouchedThing(out hit) || Physics.Raycast(Origin, Direction, out hit, maxDistance, Sees, QueryTriggerInteraction.Collide);
            if (HasHit)
            {
                LookBehind(ref hit, maxDistance);
                HitPoint = hit.point;
                target = hit.collider.GetComponentInParent<IPointerTarget>();
                grippable = hit.collider.GetComponentInParent<IGrippable>();
                if (grippable != null && !grippable.CanGrip(hit)) grippable = null;
                switchable = hit.collider.GetComponentInParent<ISwitchable>();
            }
            if (gripping && !wasGripping && Held == null && grippable != null)
            {
                Held = grippable;
                Held.Grip(this, hit);
            }
            if (Switching != null)
            {
                if (bumper) Switching.SwitchDrag(this);
                else { Switching.SwitchRelease(this); Switching = null; }
            }
            if (bumper && !wasBumper)
            {
                if (Held is Component thing) switchable = thing.GetComponent<ISwitchable>();
                Switching = switchable as ISwitchHold;
                switchable?.Switch(this);
            }
            wasBumper = bumper;
            if (Active == null)
            {
                if (target != Hovered)
                {
                    Hovered?.Hover(false);
                    Hovered = target;
                    Hovered?.Hover(true);
                }
                if (target is IHoverPoint spot) spot.HoverAt(this, hit);
                // Pulling it also cancels a warp or closes a menu. Then it does only that.
                if (down) sweeping = target == null && !Aiming && !OrbitMenu.AnyOpen;
                if (!Pressed) sweeping = false;
                if (down && target != null || sweeping && target is IPlayThrough)
                {
                    sweeping = false;
                    Active = target;
                    target.Press(this, hit);
                    if (target is IPlayThrough) PlayThrough();
                }
            }
            wasPressed = Pressed;
            WheelDelta = 0;

            Vector3 end = HasHit ? HitPoint : Origin + Direction * 3f;
            if (Beam != null) DrawBeam(end);
            else
            {
                if (painted) { line.positionCount = 2; line.colorGradient = new Gradient(); }
                painted = false;
                line.SetPosition(0, Origin);
                line.SetPosition(1, end);
            }
            var col = (Active != null || Held != null || target != null || grippable != null) ? new Color(0.655f, 0.78f, 0.98f, 0.9f) : new Color(1, 1, 1, 0.35f);
            if (Beam == null) { line.startColor = col; line.endColor = col; }
            cursor.position = end - Direction * 0.004f;
            cursor.gameObject.SetActive(ShowRay && HasHit && !Aiming);
            line.enabled = ShowRay && !Aiming;
        }
    }

    /// <summary>A button on a panel. On Click in the Inspector shows the method it calls.</summary>
    public sealed class Button3D : MonoBehaviour, IPointerTarget
    {
        public UnityEvent OnClick = new UnityEvent();
        public TextMesh Label;
        public Func<string> LabelFn;
        public Func<bool> IsActive;
        public GameObject[] Marks;    // only there while it is active: the tick of a checkbox
        bool hover;
        Material mat;
        Color shown = new Color(-1, -1, -1);
        string shownText;

        // In the Editor the method is stored in OnClick by name, as if you had picked it in the Inspector, so that it shows there.
        public Button3D Calls(UnityAction method)
        {
#if UNITY_EDITOR
            UnityEditor.Events.UnityEventTools.AddPersistentListener(OnClick, method);
#else
            OnClick.AddListener(method);
#endif
            return this;
        }

        public Button3D Calls(UnityAction<int> method, int value)
        {
#if UNITY_EDITOR
            UnityEditor.Events.UnityEventTools.AddIntPersistentListener(OnClick, method, value);
#else
            OnClick.AddListener(() => method(value));
#endif
            return this;
        }

        public Button3D Calls(UnityAction<string> method, string value)
        {
#if UNITY_EDITOR
            UnityEditor.Events.UnityEventTools.AddStringPersistentListener(OnClick, method, value);
#else
            OnClick.AddListener(() => method(value));
#endif
            return this;
        }

        void Awake() { mat = GetComponent<MeshRenderer>().material; }

        void Update()
        {
            bool active = IsActive != null && IsActive();
            Color c = active ? Ui3D.ActiveColor : (hover ? Ui3D.ButtonHover : Ui3D.ButtonColor);
            if (c != shown) { Ui3D.SetColor(mat, c); shown = c; }
            if (Marks != null) foreach (var m in Marks) if (m.activeSelf != active) m.SetActive(active);
            if (LabelFn != null)
            {
                string t = LabelFn();
                if (t != shownText) { Label.text = t; shownText = t; }
            }
            if (Label != null) Label.color = active ? Color.white : Ui3D.TextColor;
        }

        public void Hover(bool on) => hover = on;
        public void Press(Pointer p, RaycastHit hit) => OnClick.Invoke();
        public void Drag(Pointer p) { }
        public void Release(Pointer p) { }
    }

    /// <summary>A slider on a panel. On Slide in the Inspector shows the method it calls, with where you put the knob, 0 to 1.</summary>
    public sealed class Slider3D : MonoBehaviour, IPointerTarget
    {
        [Serializable] public sealed class SlideEvent : UnityEvent<float> { }
        public SlideEvent OnSlide = new SlideEvent();
        public float Width;
        public Func<float> Get;      // 0..1
        public Transform Knob, Fill, Track;
        bool hover;

        public Slider3D Calls(UnityAction<float> method)
        {
#if UNITY_EDITOR
            UnityEditor.Events.UnityEventTools.AddPersistentListener(OnSlide, method);
#else
            OnSlide.AddListener(method);
#endif
            return this;
        }

        void Update()
        {
            float v = Mathf.Clamp01(Get != null ? Get() : 0);
            Knob.localPosition = new Vector3((v - 0.5f) * Width, 0, -0.008f);
            Fill.localScale = new Vector3(Mathf.Max(0.001f, Width * v), 0.012f, 1);
            Fill.localPosition = new Vector3((v - 1f) * Width * 0.5f, 0, -0.006f);
            Knob.localScale = Vector3.one * (hover ? 0.038f : 0.03f);
        }

        void SetFromRay(Pointer p)
        {
            var plane = new Plane(transform.forward, transform.position);
            if (!plane.Raycast(new Ray(p.Origin, p.Direction), out float d)) return;
            Vector3 local = transform.parent.InverseTransformPoint(p.Origin + p.Direction * d);
            float x = local.x - transform.localPosition.x;
            OnSlide.Invoke(Mathf.Clamp01(x / Width + 0.5f));
        }

        public void Hover(bool on) => hover = on;
        public void Press(Pointer p, RaycastHit hit) => SetFromRay(p);
        public void Drag(Pointer p) { if (isActiveAndEnabled) SetFromRay(p); } // not once it is hidden
        public void Release(Pointer p) { }
    }

    /// <summary>Lets a grip pick up and move an object: a panel, or an orb.</summary>
    public sealed class Grabbable : MonoBehaviour, IGrippable
    {
        public Action OnMoved;
        public BuriedMarker Marker;           // set if it can be brought back from under the ground
        public Action<Vector2, bool> Tilt;    // set if the other hand's thumbstick tilts it: the stick, and whether it is pressed in
        public Action<float> Roll;            // set if this hand's thumbstick rolls it: how far the stick is pushed right, -1..1
        public bool TurnsItself;              // it sees to which way it faces, so a grip only moves it
        public Action Gripped;                // a hold has just begun
        public Action Dropped;                // the hold has just ended; comes before OnMoved
        public bool Grabbed => holder != null;
        /// <summary>The hand that holds it, or null.</summary>
        public Pointer Holder => holder;
        /// <summary>That hand has just yanked or flicked it away.</summary>
        public bool Yanked => holder != null && pull.Yanked;
        /// <summary>How many seconds ago that hand last rested.</summary>
        public float SinceRest => pull.SinceRest;

        const float StickSpeed = 1.6f, Deadzone = 0.15f, Nearest = 0.3f, Farthest = 8f;
        Pointer holder;
        float dist;
        Vector3 offset;
        const float Forearm = 0.5f; // the pull is measured this far ahead of the hand, so that a flick of the wrist counts too
        readonly PullGesture pull = new PullGesture();
        readonly StickAim stick = new StickAim();

        /// <summary>Something else has moved it, so hold it where it is now.</summary>
        public void HoldHere() { if (holder != null) offset = transform.position - holder.Origin - holder.Direction * dist; }

        public bool CanGrip(RaycastHit hit) => holder == null;

        public void Grip(Pointer p, RaycastHit hit)
        {
            holder = p;
            dist = hit.distance;
            if (Marker != null && Marker.Owns(hit.collider)) Marker.Raise();
            offset = transform.position - hit.point;
            Vector3 at = p.Origin + p.Direction * Forearm;
            pull.Start(at.x, at.y, at.z);
            Gripped?.Invoke();
        }

        public void GripMove(Pointer p)
        {
            if (holder != p) return; // it was dropped
            Vector3 at = p.Origin + p.Direction * Forearm;
            pull.Move(Time.unscaledDeltaTime, at.x, at.y, at.z);
            float push = p.WheelDelta;
            Vector2 pushed = p.StickTaken ? Vector2.zero : p.Stick;
            float away = pushed.y;
            if (Roll != null)
            {
                stick.Move(pushed.x, pushed.y, Deadzone, VoiceOrb.SlantedDrags);
                if (Mathf.Abs(stick.Right) > Deadzone) Roll(stick.Right);
                away = stick.Up;
            }
            if (Mathf.Abs(away) > Deadzone) push += away * StickSpeed * Time.unscaledDeltaTime;
            // Something picked up from outside these limits stays where it is until you push or pull it.
            if (push != 0) dist = Mathf.Clamp(dist + push, Nearest, Farthest);
            transform.position = p.Origin + p.Direction * dist + offset;
            if (!TurnsItself) EnsoRig.FaceViewer(transform);
        }

        public void GripRelease(Pointer p) { if (holder == p) Drop(); }

        /// <summary>Ends the hold, if there is one, even while the grip is still squeezed.</summary>
        public void Drop()
        {
            if (holder == null) return;
            holder = null;
            Dropped?.Invoke();
            OnMoved?.Invoke();
        }
    }
}
