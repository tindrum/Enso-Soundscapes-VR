// Enso Soundscapes (Unity port) — moving around the room with either thumbstick.
//   • Warp (the default): push the stick forward and a circle appears on the
//     floor where the controller points; let go and you are standing there. Pull
//     the trigger while aiming to cancel. Push the stick left or right to turn
//     45 degrees, or pull it back to turn around: one turn per push.
//   • Push to move: the stick glides you around, relative to where you look.
// While a controller's trigger is pulled, or its bumper or grip holds something, its stick
// belongs to that (see Grabbable), so it never moves you; let the stick spring back to the
// middle before it moves you again. The same goes while it tilts what the other hand grips.
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class Locomotion
    {
        const string PrefKey = "enso.pushToMove";
        const float StickCentered = 0.25f, StickPushed = 0.6f;
        const float SnapTurn = 45f;                         // degrees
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
            if (!p.Tracked || p.Pressed || p.Active != null || p.Held != null || p.BumperHeld != null || p.Tilting != null)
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
            else if (aiming == null && push > StickPushed)
            {
                // Which way the stick was first pushed decides what this push does, so it can wander
                // while you aim without turning you.
                float turn = TurnFor(p.Stick);
                if (turn == 0) { aiming = p; p.Aiming = true; }
                else { Turn(turn); p.StickFree = false; }
            }
            if (aiming == p) Aim(p);
        }

        /// <summary>Drop any warp in progress without moving.</summary>
        public void StopAiming()
        {
            if (aiming != null) aiming.Aiming = false;
            aiming = null;
            arc.enabled = circle.enabled = false;
        }

        /// <summary>Degrees to turn for a push of the stick: 0 within 45 degrees of forward, 180 within 45 degrees of back.</summary>
        static float TurnFor(Vector2 stick)
        {
            float side = Mathf.Abs(stick.x);
            if (stick.y >= side) return 0;
            if (-stick.y >= side) return 180;
            return stick.x > 0 ? SnapTurn : -SnapTurn;
        }

        /// <summary>Turn on the spot: the tracked space swings around your head, so you don't shift sideways.</summary>
        void Turn(float degrees)
        {
            origin.RotateAround(head.position, Vector3.up, degrees);
            moved = true;
        }

        /// <summary>
        /// Stand in the middle of the room, where the default layout is around you, with any thumbstick
        /// turns undone so that the control panel isn't left behind you.
        /// </summary>
        public void ReturnToMiddle()
        {
            origin.rotation = Quaternion.identity;
            StandAt(Vector3.zero);
        }

        /// <summary>
        /// Start in the middle of the room, wherever in your play space you are standing. Call every
        /// frame. It centers you once when the headset is first tracked, and once more when a controller
        /// is: those only reach the app after Steam's launch screen is dismissed, and you may have
        /// stepped aside by then. It never moves you again after you have used the thumbstick to move or turn.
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
            float speed = WalkSpeed * Mathf.InverseLerp(StickCentered, 1f, push);
            StandAt(head.position + OnFloor(stick, head) / push * (speed * dt));
            moved = true;
        }

        /// <summary>The way the stick points across the floor, as you see it: forward is where you look.</summary>
        public static Vector3 OnFloor(Vector2 stick, Transform head)
        {
            // Looking almost straight up or down leaves no forward to flatten, so use the top of the head instead.
            Vector3 f = head.forward;
            if (Mathf.Abs(f.y) > 0.95f) f = head.up * (f.y < 0 ? 1 : -1);
            f.y = 0;
            f.Normalize();
            return new Vector3(f.z, 0, -f.x) * stick.x + f * stick.y;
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
