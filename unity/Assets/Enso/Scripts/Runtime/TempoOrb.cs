// Enso Soundscapes (Unity port) — makes the orbs that go round the rings
// something you can hold. Grip one to stop it, move along the ring to drag it
// forward or back, or steer it with the thumbstick, and let go to set it off again
// from there. Pull the trigger on one to show or hide its belt, and press the bumper for a
// menu to add or delete orbs, or space them evenly (OrbitMenu.cs).
// Stray too far above or below its ring and it slips out of your grip. While
// you hold one, a thin belt shaped like the Van Allen belts fades in to keep
// the next orbs at a distance.
using UnityEngine;

namespace Enso.UnityApp
{
    /// <summary>Orb number Index on one ring. OrbitArray moves it along with the orb you see.</summary>
    public sealed class TempoOrb : MonoBehaviour, ITouchable, IGrippable, ISwitchHold
    {
        // Rumble strength, 0 to 1.
        const float HoldRumble = 0.25f, BeltRumble = 0.55f, SlipRumble = 0.8f, SwitchRumble = 1f, SwitchSeconds = 0.12f;
        const float PlanetThrob = 0.75f, ThrobsPerSecond = 5f, TouchMargin = 0.02f;
        const float StickDeadzone = 0.15f;
        const float TouchDistance = 0.4f; // picked up closer than this, it follows your hand instead of the ray

        const float MenuByHand = 0.15f; // opened closer than this, the menu follows your hand likewise

        public OrbitMenu Menu;
        public System.Action<TempoOrb, Pointer, bool> OpenMenu;
        public OrbitRing Ring;
        public int Index;
        public bool Hovered { get; private set; }
        /// <summary>How far the hand is above or below the ring: 0 to 1, where it slips.</summary>
        public float Strain { get; private set; }

        /// <summary>The belt around it, while there is one to see.</summary>
        public OrbitBelt Belt;

        readonly BeltTouch[] touches = new BeltTouch[2]; // one for each hand
        Transform center;
        SphereCollider ball;
        Pointer holder;
        float reach;         // distance along the ray to the hand's hold, when it's close
        Vector3 hold;        // where the hand or ray is on the ring's wall, seen from the center
        float startHeight;
        float switchedAt = -1; // when the trigger last switched the belt

        public bool Held => holder != null;
        VoiceOrbit Orbit => Ring.Voice.Orbit;

        public static TempoOrb Create(Transform parent, OrbitRing ring, int index)
        {
            var go = new GameObject(ring.Voice.Name + " Orb " + (index + 1));
            go.transform.SetParent(parent, false);
            var orb = go.AddComponent<TempoOrb>();
            orb.Ring = ring;
            orb.Index = index;
            orb.center = parent;
            orb.ball = go.AddComponent<SphereCollider>();
            orb.ball.enabled = false;
            return orb;
        }

        /// <summary>Call every frame. Orbs that can't be seen can't be held.</summary>
        public void Follow()
        {
            bool exists = Index < Orbit.Count && !Orbit.Orbs[Index].Leaving && !Ring.Muted && !Ring.Moving;
            if (Held && !(exists && Orbit.Orbs[Index].Held)) LetGo();
            bool on = exists && (Held || Ring.Views[Index].Alpha > 0.3f);
            if (ball.enabled != on) ball.enabled = on;
            if (!exists) return;
            transform.localPosition = OrbitModel.PointAt(OrbitModel.StartAngle + Ring.PastDegrees(Index), Ring.Radius);
            // Easier to point at than it looks: never less than about 3 degrees wide.
            float far = Vector3.Distance(transform.position, EnsoRig.HeadPosition);
            ball.radius = Mathf.Max(OrbitModel.PlanetSize(Ring) * 0.7f, Ring.Views[Index].Size * 0.5f, far * 0.025f);
        }

        void OnDestroy() => LetGo();

        /// <summary>Slips out of the hand that holds it, if there is one.</summary>
        public void LetGo()
        {
            if (holder == null) return;
            holder = null;
            Strain = 0;
            if (Index < Orbit.Count) Orbit.Release(Index);
        }

        public void Hover(bool on) => Hovered = on;

        // The trigger shows or hides the belt, unless the orb is passing in front of an open menu and you point at that.
        public void Press(Pointer p, RaycastHit hit)
        {
            if (Menu.Takes(p)) return;
            SwitchBelt();
            switchedAt = Time.unscaledTime;
            p.Rumble = SwitchRumble; // for when nothing holds the orb, and GripMove doesn't come
        }
        public void Drag(Pointer p) => Menu.DragBy(p);
        public void Release(Pointer p) => Menu.LetGo(p);

        public bool CanGrip(RaycastHit hit) => !Held && ball.enabled;

        public void Grip(Pointer p, RaycastHit hit)
        {
            holder = p;
            reach = hit.distance < TouchDistance ? hit.distance : -1;
            hold = center.InverseTransformPoint(hit.point);
            hold = Reach(p);
            startHeight = hold.y;
            Orbit.Grab(Index);
        }

        /// <summary>Where the hand or ray is on the ring's wall now.</summary>
        Vector3 Reach(Pointer p)
        {
            Vector3 from = center.InverseTransformPoint(p.Origin), dir = center.InverseTransformDirection(p.Direction);
            return reach >= 0 ? from + dir * reach : OrbitModel.OnWall(from, dir, Ring.Radius, hold);
        }

        public void GripMove(Pointer p)
        {
            if (holder != p) return; // it slipped, or the other hand has it
            Vector3 now = Reach(p);
            // While the stick steers, the hand is free to rise and fall.
            if (Steer(p.Stick)) startHeight = now.y;
            // How far the hand may stray grows with distance, because a small turn of the wrist moves a far orb a lot.
            float allowed = Mathf.Max(OrbitModel.PlanetSize(Ring) * 1.6f, 0.09f * Vector3.Distance(center.InverseTransformPoint(p.Origin), now));
            Strain = Mathf.Abs(now.y - startHeight) / allowed;
            if (Strain >= 1f) { LetGo(); return; }

            float moved = Mathf.DeltaAngle(OrbitModel.AngleOf(hold), OrbitModel.AngleOf(now));
            hold = now;
            Orbit.Drag(Index, moved / Ring.StepDegrees);
            p.Rumble = Mathf.Max(Mathf.Lerp(HoldRumble, BeltRumble, Ring.Views[Index].Belt), SlipRumble * Mathf.InverseLerp(0.6f, 1f, Strain));
            if (Time.unscaledTime - switchedAt < SwitchSeconds) p.Rumble = SwitchRumble; // a short, clear knock
        }

        /// <summary>The stick points across the floor as you see it. The part of that along the ring moves the orb.</summary>
        bool Steer(Vector2 stick)
        {
            if (stick.magnitude < StickDeadzone) return false;
            Vector3 push = center.InverseTransformDirection(Locomotion.OnFloor(stick, EnsoRig.Instance.Head));
            float along = OrbitModel.Along(push, OrbitModel.StartAngle + Ring.PastDegrees(Index));
            float speed = 1f + 0.5f * Ring.Radius; // meters per second at full push: faster on the big rings
            Orbit.Drive(Index, along * speed * Time.unscaledDeltaTime / Ring.Radius * Mathf.Rad2Deg / Ring.StepDegrees);
            return true;
        }

        // The bumper opens a menu, which then follows that pointer until the bumper is let go.
        public void Switch(Pointer p)
        {
            if (!Menu.Takes(p)) OpenMenu(this, p, Vector3.Distance(p.Origin, transform.position) < Ring.Views[Index].Size * 0.5f + MenuByHand);
        }
        public void SwitchDrag(Pointer p) => Menu.DragBy(p);
        public void SwitchRelease(Pointer p) => Menu.LetGo(p);

        /// <summary>Turns its belt on or off. One that is off still shows by itself near other planets.</summary>
        public void SwitchBelt()
        {
            ref var v = ref Ring.Views[Index];
            v.BeltOn = !v.BeltOn;
            v.BeltSwitched = true;
        }

        /// <summary>
        /// What an empty hand feels, 0 to 1: a short punch as it goes into the belt and as it comes out, and a
        /// strong throb on the planet itself. hand: 0 = left, 1 = right.
        /// </summary>
        public float Feel(int hand, Vector3 at)
        {
            Vector3 from = center.InverseTransformPoint(at) - transform.localPosition;
            float edge = touches[hand].Feel(ball.enabled ? Belt : null, from, Time.unscaledTime);
            if (!ball.enabled || from.magnitude >= Ring.Views[Index].Size * 0.5f + TouchMargin) return edge;
            return Time.unscaledTime * ThrobsPerSecond % 1f < 0.5f ? PlanetThrob : PlanetThrob * 0.3f;
        }

        /// <summary>Call instead of Feel while it isn't known where that hand is.</summary>
        public void LoseHand(int hand) => touches[hand] = default;

        public void GripRelease(Pointer p) { if (holder == p) LetGo(); }
    }
}
