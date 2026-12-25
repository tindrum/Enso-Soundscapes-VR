// Enso Soundscapes (Unity port) — moving around the room with either thumbstick.
//   • Warp (the default): push the stick and a circle appears on the floor where
//     the controller points; let go and you are standing there. Pull the trigger
//     while aiming to cancel.
//   • Push to move: the stick glides you around, relative to where you look.
// While a controller's trigger is held, its stick belongs to the thing being
// held (see Grabbable), so it never moves you; let the stick spring back to the
// middle before it moves you again.
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class Locomotion
    {
        const string PrefKey = "enso.pushToMove";
        const float StickCentered = 0.25f, StickPushed = 0.6f;
        const float WalkSpeed = 1.5f;                       // meters per second
        const float ThrowSpeed = 7f, Gravity = 9.81f;       // shape of the aiming arc
        const float MaxFromCenter = MoonGround.FloorRadius - 1f;
        const float CircleRadius = 0.35f, CircleHeight = 0.03f;
        const int ArcPoints = 24, CirclePoints = 48;

        readonly Transform origin, head;
        readonly LineRenderer arc, circle;
        readonly Vector3[] circleEdge = new Vector3[CirclePoints];
        Pointer aiming;
        Vector3 target;
        bool pushToMove;
        bool moved, centered, centeredWithControllers;

        public bool PushToMove
        {
            get => pushToMove;
            set
            {
                pushToMove = value;
                StopAiming();
                PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public Locomotion(Transform origin, Transform head)
        {
            this.origin = origin;
            this.head = head;
            pushToMove = PlayerPrefs.GetInt(PrefKey, 0) != 0;

            arc = Line("Warp Arc", ArcPoints, 0.008f, 0.6f);
            circle = Line("Warp Circle", CirclePoints, 0.03f, 0.9f);
            circle.loop = true;
            circle.alignment = LineAlignment.TransformZ; // lie flat on the ground
            circle.transform.rotation = Quaternion.Euler(90, 0, 0);
            for (int i = 0; i < CirclePoints; i++)
            {
                float a = i * Mathf.PI * 2 / CirclePoints;
                circleEdge[i] = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * CircleRadius;
            }
        }

        static LineRenderer Line(string name, int points, float width, float alpha)
        {
            var lr = new GameObject(name).AddComponent<LineRenderer>();
            lr.positionCount = points;
            lr.widthMultiplier = width;
            lr.sharedMaterial = Ui3D.Transparent(new Color(Ui3D.Accent.r, Ui3D.Accent.g, Ui3D.Accent.b, alpha));
            lr.sharedMaterial.renderQueue = 3100; // over anything else drawn on the ground
            lr.enabled = false;
            return lr;
        }

        /// <summary>Call once per frame for each pointer, before the pointers update.</summary>
        public void Tick(Pointer p, float dt)
        {
            float push = p.Stick.magnitude;
            if (!p.Tracked || p.Pressed || p.Active != null)
            {
                p.StickFree = false;
                if (aiming == p) StopAiming();
                return;
            }
            if (push < StickCentered)
            {
                p.StickFree = true;
                if (aiming == p) { StandAt(target); moved = true; StopAiming(); }
                return;
            }
            if (!p.StickFree) return;

            if (pushToMove) Walk(p.Stick, push, dt);
            else if (aiming == null && push > StickPushed) { aiming = p; p.Aiming = true; }
            if (aiming == p) Aim(p);
        }

        /// <summary>Drop any warp in progress without moving.</summary>
        public void StopAiming()
        {
            if (aiming != null) aiming.Aiming = false;
            aiming = null;
            arc.enabled = circle.enabled = false;
        }

        /// <summary>Stand in the middle of the room, where the default layout is around you.</summary>
        public void ReturnToMiddle() => StandAt(Vector3.zero);

        /// <summary>
        /// Start in the middle of the room, wherever in your play space you are standing. Call every
        /// frame. It centers you once when the headset is first tracked, and once more when a controller
        /// is: those only reach the app after Steam's launch screen is dismissed, and you may have
        /// stepped aside by then. It never moves you again after you have used the thumbstick to move.
        /// </summary>
        public void CenterAtStart(bool headTracked, bool controllerTracked)
        {
            if (moved || !headTracked) return;
            if (centered && (centeredWithControllers || !controllerTracked)) return;
            ReturnToMiddle();
            centered = true;
            centeredWithControllers |= controllerTracked;
        }

        /// <summary>The headset's idea of the room's origin changed, so the start position needs centering again.</summary>
        public void TrackingOriginChanged() => centered = false;

        void Walk(Vector2 stick, float push, float dt)
        {
            // "Forward" is where you look, flattened onto the floor. Looking almost straight up or
            // down leaves no forward to flatten, so use the top of the head instead.
            Vector3 f = head.forward;
            if (Mathf.Abs(f.y) > 0.95f) f = head.up * (f.y < 0 ? 1 : -1);
            f.y = 0;
            f.Normalize();
            var right = new Vector3(f.z, 0, -f.x);
            float speed = WalkSpeed * Mathf.InverseLerp(StickCentered, 1f, push);
            StandAt(head.position + (right * stick.x + f * stick.y) / push * (speed * dt));
            moved = true;
        }

        void Aim(Pointer p)
        {
            Vector3 from = p.Origin, v = p.Direction * ThrowSpeed;
            // Time until something thrown from the controller at this angle reaches the ground. The
            // ground's height depends on where it lands, so work that out on level ground first.
            float time = FallTime(from.y, v.y);
            target = InsideRoom(from + v * time);
            time = FallTime(from.y - MoonGround.HeightAt(target.x, target.z), v.y);
            target = InsideRoom(from + v * time);
            // Lay the circle flat on the highest thing under it, so that roofs don't hide parts of it.
            var landing = new Vector3(target.x, MoonGround.HeightAt(target.x, target.z), target.z);
            foreach (var edge in circleEdge) landing.y = Mathf.Max(landing.y, MoonGround.HeightAt(target.x + edge.x, target.z + edge.z));
            landing.y += CircleHeight;
            for (int i = 0; i < CirclePoints; i++) circle.SetPosition(i, landing + circleEdge[i]);
            for (int i = 0; i < ArcPoints; i++)
            {
                float s = i / (ArcPoints - 1f), t = s * time;
                Vector3 at = Vector3.Lerp(from, landing, s); // sideways, always ends at the circle
                at.y = Mathf.Max(landing.y, from.y + v.y * t - 0.5f * Gravity * t * t);
                arc.SetPosition(i, at);
            }
            arc.enabled = circle.enabled = true;
        }

        static float FallTime(float height, float upSpeed) =>
            (upSpeed + Mathf.Sqrt(upSpeed * upSpeed + 2 * Gravity * Mathf.Max(0, height))) / Gravity;

        /// <summary>Move the whole tracked space so your head is above this spot; your height doesn't change.</summary>
        void StandAt(Vector3 spot)
        {
            Vector3 move = InsideRoom(spot) - head.position;
            move.y = 0;
            origin.position += move;
        }

        static Vector3 InsideRoom(Vector3 spot)
        {
            spot.y = 0;
            return Vector3.ClampMagnitude(spot, MaxFromCenter);
        }
    }
}
