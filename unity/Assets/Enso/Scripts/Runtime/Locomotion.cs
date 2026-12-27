// Enso Soundscapes (Unity port) — moving around the room with either thumbstick.
//   • Teleport (the default): push the stick forward and a circle appears on
//     the floor where the controller points; let go and you are standing there.
//     Pull the trigger while aiming to cancel. Push the stick left or right for
//     a snap turn, or pull it back to turn around.
//   • Smooth: one stick, left or right as you choose, glides you around,
//     relative to where you look. The other one walks you if you push it
//     forward first, and snap-turns you left, right or around.
// One push is one turn, unless repeats are allowed; see StickGesture.cs.
// While a controller's trigger is pulled, or its bumper or grip holds something, its stick
// belongs to that (see Grabbable), so it never moves you; let the stick spring back to the
// middle before it moves you again. The same goes while it tilts what the other hand grips.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class Locomotion
    {
        const string SmoothKey = "enso.pushToMove", LeftStickKey = "enso.leftStickMoves", SnapAngleKey = "enso.snapAngle",
            RepeatKey = "enso.snapRepeat", AboutFaceKey = "enso.aboutFace";
        const float GlideFrom = 0.25f;                      // pushes shorter than this don't glide you
        public const int MaxSnapAngle = 90, SnapStep = 5;   // degrees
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
        bool smooth, leftStickMoves, allowRepeat, aboutFace;
        int snapAngle;
        bool moved, centered, centeredWithControllers;

        /// <summary>
        /// Keeps you away from things, or inside them. It is asked where the thumbsticks may take you: it gets where your head
        /// is and where a step or a teleport would put it, and gives back where you may go. Whoever sets another one for a while puts
        /// this one back afterward. Your own steps in the real room are never limited.
        /// </summary>
        public Func<Vector3, Vector3, Vector3> Limit;

        /// <summary>How far from the middle of the moon base you can get, in meters.</summary>
        public float Reach = MaxFromCenter;

        /// <summary>The height of the ground at this x and z, for the teleport circle. Null for the moon's.</summary>
        public Func<float, float, float> GroundAt;

        /// <summary>The arc and circle of a teleport.</summary>
        public IEnumerable<Renderer> Lines => new Renderer[] { arc, circle };

        /// <summary>The way you get around: false for Teleport, true for Smooth.</summary>
        public bool Smooth
        {
            get => smooth;
            set { smooth = value; StopAiming(); Save(SmoothKey, value); }
        }

        /// <summary>In Smooth, the stick that glides you: true for the left one, false for the right. The other one walks and turns.</summary>
        public bool LeftStickMoves
        {
            get => leftStickMoves;
            set { leftStickMoves = value; Save(LeftStickKey, value); }
        }

        /// <summary>How far one snap turn goes, in degrees. At 0, pushing left or right does nothing.</summary>
        public int SnapAngle => snapAngle;

        /// <summary>For the arrows beside the angle: 1 for the next larger one, -1 for the next smaller one.</summary>
        public void StepSnapAngle(int direction)
        {
            snapAngle = Mathf.Clamp(snapAngle + direction * SnapStep, 0, MaxSnapAngle);
            PlayerPrefs.SetInt(SnapAngleKey, snapAngle);
            PlayerPrefs.Save();
        }

        /// <summary>Holding the stick on a turn keeps turning you.</summary>
        public bool AllowRepeat
        {
            get => allowRepeat;
            set { allowRepeat = value; Save(RepeatKey, value); }
        }

        /// <summary>Pulling the stick back turns you around.</summary>
        public bool AboutFace
        {
            get => aboutFace;
            set { aboutFace = value; Save(AboutFaceKey, value); }
        }

        static bool Load(string key, bool usual) => PlayerPrefs.GetInt(key, usual ? 1 : 0) != 0;

        static void Save(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }

        public Locomotion(Transform origin, Transform head)
        {
            this.origin = origin;
            this.head = head;
            smooth = Load(SmoothKey, false);
            leftStickMoves = Load(LeftStickKey, true);
            allowRepeat = Load(RepeatKey, false);
            aboutFace = Load(AboutFaceKey, true);
            snapAngle = Mathf.Clamp(PlayerPrefs.GetInt(SnapAngleKey, 45), 0, MaxSnapAngle);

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

        /// <summary>Call once per frame for each pointer, before the pointers update. In Smooth, movesYou tells which one glides you.</summary>
        public void Tick(Pointer p, float dt, bool movesYou)
        {
            var rule = smooth ? StickGesture.OffHand : StickGesture.Teleport;
            bool glides = smooth && movesYou;
            float push = p.Stick.magnitude;
            if (Busy(p) || StargateShow.TakesSticks)
            {
                p.StickFree = false;
                p.Gesture.Reset();
                if (aiming == p) StopAiming();
                return;
            }
            if (push < (glides ? GlideFrom : rule.Middle))
            {
                p.StickFree = true;
                p.Gesture.Reset();
                if (aiming == p) { StandAt(target); moved = true; StopAiming(); }
                return;
            }
            if (!p.StickFree || aiming != null && aiming != p) return;

            if (glides) { Walk(p.Stick, push, dt); return; }
            switch (p.Gesture.Update(p.Stick.x, p.Stick.y, dt, rule, allowRepeat))
            {
                case StickGesture.Kind.Forward:
                    if (!smooth) { aiming = p; p.Aiming = true; Aim(p); }
                    // Both sticks pushed at once don't add up to double speed.
                    else if (p.Other == null || Busy(p.Other) || p.Other.Stick.magnitude < GlideFrom) Walk(p.Stick, push, dt);
                    break;
                case StickGesture.Kind.Left: Turn(-snapAngle); break;
                case StickGesture.Kind.Right: Turn(snapAngle); break;
                case StickGesture.Kind.Back: if (aboutFace) Turn(180); break;
            }
        }

        /// <summary>The hand is doing something else, so its stick doesn't move you.</summary>
        static bool Busy(Pointer p) =>
            !p.Tracked || p.Pressed || p.Active != null || p.Held != null || p.Switching != null || p.Tilting != null;

        /// <summary>Drop any warp in progress without moving.</summary>
        public void StopAiming()
        {
            if (aiming != null) aiming.Aiming = false;
            aiming = null;
            arc.enabled = circle.enabled = false;
        }

        /// <summary>Turn on the spot: the tracked space swings around your head, so you don't shift sideways.</summary>
        void Turn(float degrees)
        {
            if (degrees == 0) return;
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

        /// <summary>Puts your head above this spot, looking along this level direction. Limit has no say in it.</summary>
        public void MoveTo(Vector3 spot, Vector3 look)
        {
            Vector3 now = OnFloor(Vector2.up, head);
            Turn(Vector3.SignedAngle(now, new Vector3(look.x, 0, look.z), Vector3.up));
            StopAiming();
            StandAt(spot);
            moved = true;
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
            float speed = WalkSpeed * Mathf.InverseLerp(GlideFrom, 1f, push);
            StandAt(Allowed(head.position + OnFloor(stick, head) / push * (speed * dt)));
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
            time = FallTime(from.y - Height(target.x, target.z), v.y);
            target = Allowed(InsideRoom(from + v * time));
            // Lay the circle flat on the highest thing under it, so that roofs don't hide parts of it.
            var landing = new Vector3(target.x, Height(target.x, target.z), target.z);
            foreach (var edge in circleEdge) landing.y = Mathf.Max(landing.y, Height(target.x + edge.x, target.z + edge.z));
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

        float Height(float x, float z) => GroundAt == null ? MoonGround.HeightAt(x, z) : GroundAt(x, z);

        Vector3 Allowed(Vector3 spot) => Limit == null ? spot : Limit(head.position, spot);

        Vector3 InsideRoom(Vector3 spot)
        {
            spot.y = 0;
            return Vector3.ClampMagnitude(spot, Reach);
        }
    }
}
