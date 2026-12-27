// Enso Soundscapes (Unity port) — lets you turn Planet X in place. Squeeze the grip on it and
// turn your hand: it turns the same way, twice as far. That hand's thumbstick turns it too: left and
// right roll it like a wheel, and forward and back tip it over. When you let go, it goes on spinning
// round its own axis, wherever that points now. Lay the axis flat, and it rolls along like Uranus.
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class PlanetXGrip : MonoBehaviour, IGrippable
    {
        const float Gain = 2f;             // how much farther it turns than your hand
        const float StickSpeed = 70f;      // degrees per second at full push
        const float Deadzone = 0.15f, HoldRumble = 0.15f;

        Transform planet;
        SphereCollider ball;
        float radius;
        Pointer holder;
        Quaternion hand; // where the hand was turned to in the last frame

        public bool Held => holder != null;

        /// <summary>radius: how far from its middle you can grip it, at least.</summary>
        public static PlanetXGrip Create(Transform parent, Transform planet, float radius)
        {
            var go = new GameObject("Planet X Grip");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = planet.localPosition;
            var g = go.AddComponent<PlanetXGrip>();
            g.planet = planet;
            g.radius = radius;
            g.ball = go.AddComponent<SphereCollider>();
            g.ball.radius = radius;
            return g;
        }

        // From afar it is easier to point at than it looks: about 4 degrees wide.
        void Update() => ball.radius = Mathf.Max(radius, Vector3.Distance(transform.position, EnsoRig.HeadPosition) * 0.035f);

        public bool CanGrip(RaycastHit hit) => holder == null;

        public void Grip(Pointer p, RaycastHit hit)
        {
            holder = p;
            hand = p.Rotation;
        }

        public void GripMove(Pointer p)
        {
            if (holder != p) return;
            (p.Rotation * Quaternion.Inverse(hand)).ToAngleAxis(out float angle, out Vector3 axis);
            hand = p.Rotation;
            if (angle > 180f) angle -= 360f;
            if (Mathf.Abs(angle) > 0.001f) planet.rotation = Quaternion.AngleAxis(angle * Gain, axis) * planet.rotation;

            Vector2 stick = p.StickTaken ? Vector2.zero : p.Stick;
            if (stick.magnitude > Deadzone)
            {
                Vector3 away = (transform.position - EnsoRig.HeadPosition).normalized, right = Vector3.Cross(Vector3.up, away).normalized;
                float turn = StickSpeed * Time.unscaledDeltaTime;
                planet.rotation = Quaternion.AngleAxis(-stick.x * turn, away) * Quaternion.AngleAxis(stick.y * turn, right) * planet.rotation;
            }
            p.Rumble = HoldRumble;
        }

        public void GripRelease(Pointer p) { if (holder == p) holder = null; }
    }
}
