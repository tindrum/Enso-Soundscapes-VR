// Enso Soundscapes (Unity port) — the controls on the sides of a sound orb, worked with the trigger: a dial for the octave on
// its left, a slider for the volume on its right, and under the dial a switch with a blue cover. Off, the orb uses
// the octave and volume of the first orb in its stack. On, which takes an open cover, it uses its own. By itself or in front it always does.
// The dial and slider only ever show and set its own. The tip and the slider's panel glow blue while it uses those, wherever the switch is.
// While the trigger holds the dial or the slider, that hand's thumbstick moves it too.
// The shapes are objects in the Blender model, found by their names; see InstrumentBody.cs. VoiceOrb.cs does the work.
using System;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class OrbControls : MonoBehaviour
    {
        const float DialEnd = 135f;                     // degrees from the top, at the lowest and highest octave
        const float LeverTip = 22f, CoverOpen = 105f;   // degrees
        const float LeverSpeed = 400f, CoverSpeed = 500f, TipSeconds = 0.12f;
        const float ClickRumble = 0.6f;
        const float Padding = 0.05f;                    // around a part, in the orb's radius, so that it is easier to hit

        VoiceOrb orb;
        Control dial, slider, lever, cover;
        Material solid, clear;
        float middle, reach;                            // where the slider is at half volume, and how far it goes either way, in the orb's radius
        float leverAngle, coverAngle, tip;
        float grabbedAt;                                // where on the slider's cap you took hold

        public static OrbControls Create(VoiceOrb orb)
        {
            var go = new GameObject("Controls");
            go.transform.SetParent(orb.transform, false);
            go.transform.localScale = Vector3.one * InstrumentBody.Radius;
            var c = go.AddComponent<OrbControls>();
            c.Build(orb);
            return c;
        }

        void Build(VoiceOrb o)
        {
            orb = o;
            var shader = Resources.Load<Shader>("EnsoControl");
            if (shader == null) Debug.LogWarning("[Enso] EnsoControl shader not found, so the controls on the sound orbs are plain.");
            solid = shader != null ? new Material(shader) : Ui3D.Unlit(Color.gray);
            clear = shader != null ? new Material(shader) : Ui3D.Transparent(new Color(0.1f, 0.3f, 1f, 0.5f));
            clear.SetFloat("_Behind", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            clear.SetFloat("_Depth", 0);
            clear.SetFloat("_Sides", (float)UnityEngine.Rendering.CullMode.Off);
            clear.renderQueue = 3001;
            Ui3D.SetColor(solid, orb.Color);

            var still = InstrumentBody.ControlShape(InstrumentBody.StillControls);
            Draw(gameObject, still);
            // You can point at the panels between the controls, to grip the orb there or use the bumper.
            foreach (var panel in InstrumentBody.Panels)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                box.center = panel.center;
                box.size = panel.size;
            }

            dial = Part("Octave knob");
            dial.Pressed = (p, hit) => orb.DialPress(p);
            dial.Dragged = p => orb.DialDrag(p, dial.Aim.Right);
            dial.Released = p => orb.DialRelease(p);

            slider = Part("Volume slider");
            slider.Pressed = SliderPress;
            slider.Dragged = p => SliderHeld(p, slider.Aim.Up);
            Bounds slot = InstrumentBody.VolumeSlot, cap = slider.Shape.bounds;
            middle = slot.center.y;
            reach = Mathf.Max(0.01f, slot.extents.y - cap.extents.y);
            // You can also pull the trigger on the slot, and the slider comes to you.
            var track = new GameObject("Volume slot").AddComponent<BoxCollider>();
            track.transform.SetParent(transform, false);
            track.center = new Vector3(slider.Home.x + cap.center.x, middle, slider.Home.z);
            track.size = new Vector3(cap.size.x * 0.6f, slot.size.y, cap.size.z);
            var trackPart = track.gameObject.AddComponent<Control>();
            trackPart.Orb = orb;
            trackPart.Pressed = SliderPress;
            trackPart.Dragged = p => SliderHeld(p, trackPart.Aim.Up);
            trackPart.Glow = slider;

            lever = Part("Switch lever");
            lever.Pressed = (p, hit) => { orb.SetLocal(!orb.Settings.Local); p.Rumble = ClickRumble; };
            var halo = new GameObject("Switch glow");
            halo.transform.SetParent(lever.transform, false);
            Bounds rod = lever.Shape.bounds;
            halo.transform.localPosition = new Vector3(rod.center.x + Mathf.Sign(lever.Home.x) * rod.extents.x, 0, 0);
            Draw(halo, InstrumentBody.GlowBall);
            glow = halo.GetComponent<MeshRenderer>();

            cover = Part("Switch cover");
            cover.Pressed = (p, hit) => { orb.SetCover(!orb.Settings.CoverOpen); p.Rumble = ClickRumble; };

            leverAngle = LeverAngle;
            coverAngle = CoverAngle;
            tip = orb.OnItsOwn ? 1 : 0;
        }

        MeshRenderer glow;

        /// <summary>Two materials: the see-through parts have the second.</summary>
        void Draw(GameObject go, Mesh shape)
        {
            go.AddComponent<MeshFilter>().sharedMesh = shape;
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { solid, clear };
        }

        /// <summary>A part that moves, with something to point at round it.</summary>
        Control Part(string name)
        {
            var shape = InstrumentBody.ControlShape(name);
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = InstrumentBody.ControlPivot(name);
            Draw(go, shape);
            var box = go.AddComponent<BoxCollider>();
            box.center = shape.bounds.center;
            box.size = shape.bounds.size + new Vector3(0, Padding, Padding);
            var part = go.AddComponent<Control>();
            part.Orb = orb;
            part.Shape = shape;
            part.Home = go.transform.localPosition;
            part.Look = go.GetComponent<MeshRenderer>();
            return part;
        }

        /// <summary>
        /// Where along the slider's line you point: the spot on it that is nearest to the ray. Unlike a spot on
        /// the panel, that also works when you look at the panel almost from its edge. False if you look straight along the line.
        /// </summary>
        bool Along(Pointer p, out float at)
        {
            Vector3 from = transform.TransformPoint(new Vector3(slider.Home.x + slider.Shape.bounds.center.x, 0, slider.Home.z));
            Vector3 up = transform.up, ray = p.Direction.normalized, off = from - p.Origin;
            float b = Vector3.Dot(up, ray), across = 1f - b * b;
            at = 0;
            if (across < 0.02f) return false;
            at = (b * Vector3.Dot(ray, off) - Vector3.Dot(up, off)) / across / InstrumentBody.Radius;
            return true;
        }

        void SliderPress(Pointer p, RaycastHit hit)
        {
            sliderOnStick = false;
            grabbedAt = 0;
            if (Along(p, out float at))
            {
                float off = slider.transform.localPosition.y - at;
                if (Mathf.Abs(off) <= slider.Shape.bounds.extents.y + Padding / 2) grabbedAt = off; // on the cap, so it doesn't jump
            }
            SliderDrag(p);
        }

        void SliderDrag(Pointer p)
        {
            if (Along(p, out float at)) orb.SlideVolume(p, Mathf.Clamp01(((at + grabbedAt - middle) / reach + 1f) / 2f));
        }

        const float SliderSeconds = 1.5f;               // from one end to the other, with the stick all the way over
        bool sliderOnStick;                             // the stick has moved it in this pull, so where you point no longer counts
        float sliderAt;                                 // where the stick has it, 0 to 1

        void SliderHeld(Pointer p, float stick)
        {
            if (stick != 0 && !sliderOnStick)
            {
                sliderOnStick = true;
                sliderAt = orb.Volume;
            }
            if (!sliderOnStick) { SliderDrag(p); return; }
            if (stick == 0) return;
            sliderAt = Mathf.Clamp01(sliderAt + StickAim.Speed(stick, Control.Deadzone) / SliderSeconds * Time.unscaledDeltaTime);
            orb.SlideVolume(p, sliderAt);
        }

        float LeverAngle => orb.Settings.Local ? -LeverTip : LeverTip;
        float CoverAngle => orb.Settings.CoverOpen ? CoverOpen : 0;

        /// <summary>Called by the orb every frame. octave and volume: its own, 0 to 1, moving smoothly. turn: how far they have all slid round the rim.</summary>
        public void Show(float octave, float volume, float turn)
        {
            transform.localRotation = Quaternion.AngleAxis(-turn, Vector3.forward);
            dial.transform.localRotation = Quaternion.AngleAxis(-(octave * 2f - 1f) * DialEnd, Vector3.right);
            slider.transform.localPosition = new Vector3(slider.Home.x, middle + (volume * 2f - 1f) * reach, slider.Home.z);
            float dt = Time.unscaledDeltaTime;
            // The left side faces -x, so a positive turn tips a part down, or opens the cover outward.
            leverAngle = Mathf.MoveTowards(leverAngle, LeverAngle, LeverSpeed * dt);
            coverAngle = Mathf.MoveTowards(coverAngle, CoverAngle, CoverSpeed * dt);
            lever.transform.localRotation = Quaternion.AngleAxis(leverAngle, Vector3.forward);
            cover.transform.localRotation = Quaternion.AngleAxis(coverAngle, Vector3.forward);
            tip = Mathf.MoveTowards(tip, orb.OnItsOwn ? 1f : 0f, dt / TipSeconds);
            solid.SetFloat("_Tip", tip);
            clear.SetFloat("_Tip", tip);
            if (glow.enabled != tip > 0) glow.enabled = tip > 0;
        }

        /// <summary>Something on the orb that the trigger works. The grip and the bumper on it still belong to the orb.</summary>
        sealed class Control : MonoBehaviour, IHoverPoint, IStickTarget
        {
            public const float Deadzone = 0.15f;
            public readonly StickAim Aim = new StickAim();
            public bool UsesStick => Dragged != null;
            public VoiceOrb Orb;
            public Mesh Shape;
            public Vector3 Home;              // where it is in the model, in the orb's radius
            public MeshRenderer Look;
            public Control Glow;              // lights up in its place
            public Action<Pointer, RaycastHit> Pressed;
            public Action<Pointer> Dragged, Released;
            MaterialPropertyBlock lit;

            public void Hover(bool on)
            {
                if (Glow != null) { Glow.Hover(on); return; }
                if (lit == null)
                {
                    lit = new MaterialPropertyBlock();
                    lit.SetFloat("_Lit", 1f);
                }
                Look.SetPropertyBlock(on ? lit : null);
            }

            public void HoverAt(Pointer p, RaycastHit hit) => Orb.PointedAt();
            public void Press(Pointer p, RaycastHit hit) => Pressed?.Invoke(p, hit);
            public void Drag(Pointer p)
            {
                Orb.PointedAt();
                Aim.Move(p.ControlStick.x, p.ControlStick.y, Deadzone, VoiceOrb.SlantedDrags);
                Dragged?.Invoke(p);
            }
            public void Release(Pointer p) => Released?.Invoke(p);
        }
    }
}
