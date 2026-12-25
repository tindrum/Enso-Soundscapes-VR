// Enso Soundscapes (Unity port) — pointing at things with a controller ray (or
// the mouse): buttons, sliders, and grabbable objects. Same rules as the WebXR
// version, except that the trigger and the grip have separate jobs. The trigger
// works buttons and sliders and plays notes. The grip picks things up and moves
// them, and a quick squeeze or a deliberate hard one does a second action. While
// holding, push the thumbstick forward to send the thing farther away and pull
// back to bring it closer.
using System;
using UnityEngine;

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
    public interface IHoverPoint : IPointerTarget { void HoverAt(RaycastHit hit); }

    /// <summary>
    /// Something the grip can hold. Every hold starts with Grip and ends with GripRelease. In between,
    /// GripMove comes every frame, and GripAction at most once: see Pointer.UpdateGrip. While
    /// something is held, that controller's thumbstick belongs to it and doesn't move you.
    /// </summary>
    public interface IGrippable
    {
        bool CanGrip(RaycastHit hit);
        void Grip(Pointer p, RaycastHit hit);
        void GripMove(Pointer p);
        void GripAction(Pointer p);
        void GripRelease(Pointer p);
    }

    public enum GripStage { None, Light, Full }

    /// <summary>One ray: a controller, or the mouse in the desktop preview.</summary>
    public sealed class Pointer
    {
        public Vector3 Origin, Direction = Vector3.forward;
        public Vector2 Stick;         // thumbstick, -1..1 (right and forward = +1)
        public bool Tracked;          // the controller's position is known
        public bool StickFree;        // the stick has been let go since you last held something, so it may move you
        public bool Aiming;           // showing a warp arc instead of the ray
        public float WheelDelta;      // mouse wheel in the desktop preview
        public float Rumble;          // set by the thing being held, every frame it should be felt: 0..1
        public float Touch;           // rumble from what the empty hand is touching: 0..1
        public bool Pressed;          // the trigger
        public float Grip;            // how far the grip is squeezed, 0..1
        public GripStage Stage { get; private set; }
        public IGrippable Held { get; private set; }
        public IPointerTarget Hovered, Active;
        public bool HasHit;
        public Vector3 HitPoint;
        bool wasPressed;
        // Each stage lets go at a looser squeeze than it starts at, so it doesn't flicker in between.
        const float LightOn = 0.25f, LightOff = 0.15f, FullOn = 0.9f, FullOff = 0.7f;
        // What counts as the second action. In both cases the hand must have stayed where it was.
        const float QuickSqueeze = 0.35f;  // seconds, squeeze to release
        const float LightBeforeHard = 0.4f; // seconds of holding lightly before a hard squeeze counts
        const float SteadyAngle = 3f, SteadyDistance = 0.05f, SteadyStick = 0.25f;
        float gripStart;
        bool steady, acted;
        Vector3 gripOrigin, gripDirection;
        /// <summary>The hardest that the grip was squeezed in this squeeze, or the last one.</summary>
        public float GripPeak { get; private set; }
        static readonly Collider[] touching = new Collider[8];

        LineRenderer line;
        Transform cursor;
        public bool ShowRay = true;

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

        /// <summary>The touchable thing that the controller is inside, as a hit at no distance.</summary>
        bool TouchedThing(out RaycastHit hit)
        {
            int n = Physics.OverlapSphereNonAlloc(Origin, 0.02f, touching, ~0, QueryTriggerInteraction.Collide);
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

        GripStage NextStage()
        {
            if (Grip >= (Stage == GripStage.Full ? FullOff : FullOn)) return GripStage.Full;
            return Grip >= (Stage == GripStage.None ? LightOn : LightOff) ? GripStage.Light : GripStage.None;
        }

        /// <summary>
        /// Holds on to things, and notices the second action. That can't be a hard squeeze alone: on some
        /// controllers the grip is only on or off, or jumps to full at once, so every hold would set it
        /// off. There are two ways to do it. A quick squeeze and release works on any controller. A hard
        /// squeeze counts only after holding lightly for a moment, which takes a grip that feels the difference.
        /// </summary>
        void UpdateGrip(GripStage was)
        {
            GripPeak = was == GripStage.None && Stage != GripStage.None ? Grip : Mathf.Max(GripPeak, Stage != GripStage.None ? Grip : 0);
            if (Held == null) return;
            float held = Time.unscaledTime - gripStart;
            steady &= Vector3.Angle(gripDirection, Direction) < SteadyAngle && Vector3.Distance(gripOrigin, Origin) < SteadyDistance
                && Stick.magnitude < SteadyStick && WheelDelta == 0;
            bool letGo = Stage == GripStage.None;
            bool quick = letGo && Tracked && held < QuickSqueeze;
            bool hard = was == GripStage.Light && Stage == GripStage.Full && held > LightBeforeHard;
            if (!letGo) Held.GripMove(this);
            if (steady && !acted && (quick || hard)) { acted = true; Held.GripAction(this); }
            if (letGo) { Held.GripRelease(this); Held = null; }
        }

        void StartHold(IGrippable thing, RaycastHit hit)
        {
            Held = thing;
            gripStart = Time.unscaledTime;
            gripOrigin = Origin;
            gripDirection = Direction;
            steady = true;
            acted = false;
            thing.Grip(this, hit);
        }

        public void Update(float maxDistance = 25f)
        {
            Rumble = 0;
            bool down = Pressed && !wasPressed;
            if (Active != null)
            {
                if (Pressed) Active.Drag(this);
                else { Active.Release(this); Active = null; }
            }
            var was = Stage;
            Stage = NextStage();
            UpdateGrip(was);

            IPointerTarget target = null;
            IGrippable grippable = null;
            HasHit = TouchedThing(out RaycastHit hit) || Physics.Raycast(Origin, Direction, out hit, maxDistance, ~0, QueryTriggerInteraction.Collide);
            if (HasHit)
            {
                HitPoint = hit.point;
                target = hit.collider.GetComponentInParent<IPointerTarget>();
                grippable = hit.collider.GetComponentInParent<IGrippable>();
                if (grippable != null && !grippable.CanGrip(hit)) grippable = null;
            }
            if (was == GripStage.None && Stage != GripStage.None && Held == null && grippable != null)
                StartHold(grippable, hit);
            if (Active == null)
            {
                if (target != Hovered)
                {
                    Hovered?.Hover(false);
                    Hovered = target;
                    Hovered?.Hover(true);
                }
                if (target is IHoverPoint spot) spot.HoverAt(hit);
                if (down && target != null)
                {
                    Active = target;
                    target.Press(this, hit);
                }
            }
            wasPressed = Pressed;
            WheelDelta = 0;

            Vector3 end = HasHit ? HitPoint : Origin + Direction * 3f;
            line.SetPosition(0, Origin);
            line.SetPosition(1, end);
            var col = (Active != null || Held != null || target != null || grippable != null) ? new Color(0.655f, 0.78f, 0.98f, 0.9f) : new Color(1, 1, 1, 0.35f);
            line.startColor = col; line.endColor = col;
            cursor.position = end - Direction * 0.004f;
            cursor.gameObject.SetActive(ShowRay && HasHit && !Aiming);
            line.enabled = ShowRay && !Aiming;
        }
    }

    public sealed class Button3D : MonoBehaviour, IPointerTarget
    {
        public TextMesh Label;
        public Func<string> LabelFn;
        public Action OnPress;
        public Func<bool> IsActive;
        bool hover;
        Material mat;
        Color shown = new Color(-1, -1, -1);
        string shownText;

        void Awake() { mat = GetComponent<MeshRenderer>().material; }

        void Update()
        {
            bool active = IsActive != null && IsActive();
            Color c = active ? Ui3D.ActiveColor : (hover ? Ui3D.ButtonHover : Ui3D.ButtonColor);
            if (c != shown) { Ui3D.SetColor(mat, c); shown = c; }
            if (LabelFn != null)
            {
                string t = LabelFn();
                if (t != shownText) { Label.text = t; shownText = t; }
            }
            if (Label != null) Label.color = active ? Color.white : Ui3D.TextColor;
        }

        public void Hover(bool on) => hover = on;
        public void Press(Pointer p, RaycastHit hit) => OnPress?.Invoke();
        public void Drag(Pointer p) { }
        public void Release(Pointer p) { }
    }

    public sealed class Slider3D : MonoBehaviour, IPointerTarget
    {
        public float Width;
        public Func<float> Get;      // 0..1
        public Action<float> Set;    // 0..1
        public Transform Knob, Fill, Track;
        bool hover;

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
            Set?.Invoke(Mathf.Clamp01(x / Width + 0.5f));
        }

        public void Hover(bool on) => hover = on;
        public void Press(Pointer p, RaycastHit hit) => SetFromRay(p);
        public void Drag(Pointer p) => SetFromRay(p);
        public void Release(Pointer p) { }
    }

    /// <summary>Lets a grip pick up and move an object: the control panel, or an orb.</summary>
    public sealed class Grabbable : MonoBehaviour, IGrippable
    {
        public Action OnMoved;
        public Action OnAction;               // a quick squeeze, or a deliberate hard one
        public BuriedMarker Marker;           // set if it can be brought back from under the ground
        public Func<RaycastHit, bool> Handle; // which parts can be gripped; all of them if not set
        public bool HoldStill;                // stay put until clearly moved, so a quick squeeze doesn't nudge it
        public bool Grabbed => holder != null;

        const float StickSpeed = 1.6f, Deadzone = 0.15f, Nearest = 0.3f, Farthest = 8f;
        const float Slack = 0.03f, SlackPerMeter = 0.05f; // what HoldStill allows: about 3 degrees
        const float ActionRumble = 0.6f;
        Pointer holder;
        float dist, slack;
        bool moving, raised;
        Vector3 offset, gripPoint;

        public bool CanGrip(RaycastHit hit) => holder == null && (Handle == null || Handle(hit));

        public void Grip(Pointer p, RaycastHit hit)
        {
            holder = p;
            dist = hit.distance;
            gripPoint = hit.point;
            raised = Marker != null && Marker.Owns(hit.collider);
            if (raised) Marker.Raise();
            offset = transform.position - hit.point;
            slack = Slack + SlackPerMeter * hit.distance;
            moving = !HoldStill || raised;
        }

        public void GripMove(Pointer p)
        {
            float push = p.WheelDelta;
            if (Mathf.Abs(p.Stick.y) > Deadzone) push += p.Stick.y * StickSpeed * Time.unscaledDeltaTime;
            // Something picked up from outside these limits stays where it is until you push or pull it.
            if (push != 0) dist = Mathf.Clamp(dist + push, Nearest, Farthest);
            Vector3 target = p.Origin + p.Direction * dist;
            if (!moving)
            {
                if (push == 0 && Vector3.Distance(target, gripPoint) < slack) return;
                moving = true;
                offset = transform.position - target; // carry on from here, without a jump
            }
            transform.position = target + offset;
            EnsoRig.FaceViewer(transform);
        }

        public void GripAction(Pointer p)
        {
            if (OnAction == null || raised) return;
            OnAction();
            p.Rumble = ActionRumble;
        }

        public void GripRelease(Pointer p)
        {
            holder = null;
            if (moving) OnMoved?.Invoke();
        }
    }
}
