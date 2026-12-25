// Enso Soundscapes (Unity port) — pointing at things with a controller ray (or
// the mouse): buttons, sliders, and grabbable objects. Same rules as the WebXR
// version: pull the trigger on a control to use it; grab a panel's header (or
// an orb) to move it; while holding, push the thumbstick forward to send it
// farther away and pull back to bring it closer; a quick click without moving
// counts as a tap.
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

    /// <summary>One ray: a controller, or the mouse in the desktop preview.</summary>
    public sealed class Pointer
    {
        public Vector3 Origin, Direction = Vector3.forward;
        public Vector2 Stick;         // thumbstick, -1..1 (right and forward = +1)
        public bool Tracked;          // the controller's position is known
        public bool StickFree;        // the stick has been let go since the trigger was last held, so it may move you
        public bool Aiming;           // showing a warp arc instead of the ray
        public float WheelDelta;      // mouse wheel in the desktop preview
        public float Rumble;          // set by the thing being held, every frame it should be felt: 0..1
        public bool Pressed;
        public IPointerTarget Hovered, Active;
        public bool HasHit;
        public Vector3 HitPoint;
        bool wasPressed;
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
        bool Touch(out RaycastHit hit)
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

        public void Update(float maxDistance = 25f)
        {
            Rumble = 0;
            bool down = Pressed && !wasPressed;
            if (Active != null)
            {
                if (Pressed) Active.Drag(this);
                else { Active.Release(this); Active = null; }
            }

            IPointerTarget target = null;
            HasHit = Touch(out RaycastHit hit) || Physics.Raycast(Origin, Direction, out hit, maxDistance, ~0, QueryTriggerInteraction.Collide);
            if (HasHit)
            {
                HitPoint = hit.point;
                target = hit.collider.GetComponentInParent<IPointerTarget>();
            }
            if (Active == null)
            {
                if (target != Hovered)
                {
                    Hovered?.Hover(false);
                    Hovered = target;
                    Hovered?.Hover(true);
                }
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
            var col = (Active != null || target != null) ? new Color(0.655f, 0.78f, 0.98f, 0.9f) : new Color(1, 1, 1, 0.35f);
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

    /// <summary>Lets a pointer pick up and move an object (a panel by its header, or an orb).</summary>
    public sealed class Grabbable : MonoBehaviour, IPointerTarget
    {
        public Action OnTap, OnMoved;
        public Action<RaycastHit> OnPress; // the moment the trigger is pulled
        public Action<bool> OnHoverChanged;
        public bool FaceViewer = true;
        public bool HoldStill;             // stay put until clearly dragged, so playing an orb doesn't nudge it
        public bool Grabbed { get; private set; }

        const float TapSeconds = 0.45f, TapMove = 0.03f, StickSpeed = 1.6f, Deadzone = 0.15f;
        const float HoldStillSlope = 0.05f; // HoldStill allows this much more movement per meter of distance (about 3 degrees)
        float dist, t0, maxMove, tapMove;
        bool moving;
        Vector3 offset, startPos, grabPoint;
        Quaternion startRot;

        public void Hover(bool on) => OnHoverChanged?.Invoke(on);

        public void Press(Pointer p, RaycastHit hit)
        {
            Grabbed = true;
            dist = hit.distance;
            grabPoint = hit.point;
            offset = transform.position - hit.point;
            startPos = transform.position;
            startRot = transform.rotation;
            t0 = Time.unscaledTime;
            maxMove = 0;
            tapMove = TapMove + (HoldStill ? HoldStillSlope * hit.distance : 0);
            moving = !HoldStill;
            OnPress?.Invoke(hit);
        }

        public void Drag(Pointer p)
        {
            if (Mathf.Abs(p.Stick.y) > Deadzone) { dist += p.Stick.y * StickSpeed * Time.unscaledDeltaTime; maxMove = float.MaxValue; }
            if (p.WheelDelta != 0) { dist += p.WheelDelta; maxMove = float.MaxValue; }
            dist = Mathf.Clamp(dist, 0.3f, 8f);
            Vector3 target = p.Origin + p.Direction * dist;
            maxMove = Mathf.Max(maxMove, Vector3.Distance(target, grabPoint));
            if (!moving)
            {
                if (maxMove < tapMove) return;
                moving = true;
                offset = transform.position - target; // carry on from here, without a jump
            }
            transform.position = target + offset;
            if (FaceViewer) EnsoRig.FaceViewer(transform);
        }

        public void Release(Pointer p)
        {
            Grabbed = false;
            if (maxMove < tapMove && Time.unscaledTime - t0 < TapSeconds)
            {
                transform.SetPositionAndRotation(startPos, startRot);
                OnTap?.Invoke();
            }
            else if (moving) OnMoved?.Invoke();
        }
    }
}
