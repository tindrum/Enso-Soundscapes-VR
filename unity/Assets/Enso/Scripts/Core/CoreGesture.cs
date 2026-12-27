// Enso Soundscapes (Unity port) — what a hand means by holding the bumper on a sound orb: a
// click, a drag sideways, or a drag up or down, or with Free, a slanted drag that is both. Plain numbers, so it can be tested without a headset.
using System;

namespace Enso
{
    public sealed class CoreGesture
    {
        public enum Kind
        {
            Waiting,     // too early to tell, or hardly moved
            Sideways, Upright,
            Both,        // slanted, when that is allowed
            Unclear,     // too slanted to be either, when it has to be one. Letting go here cancels it
            Click,       // only from End
            MissedClick  // only from End: as short as a click, but too far from where it started, or long without going anywhere
        }

        // Distances are in meters beside an orb up to 2 m away.
        public const float ClickSeconds = 0.3f, ClickRadius = 0.1f;
        public const float Slack = 0.03f;              // a drag starts to count after this much
        public const float Straight = 30f, Wobble = 4f; // degrees off level or upright that still count, and how much further once they do

        /// <summary>With Free: a drag this close to level or upright, in degrees, is still only that.</summary>
        public const float FreeStraight = 5f;
        static readonly float FreeEdge = (float)Math.Tan(FreeStraight * Math.PI / 180);

        /// <summary>Allows slanted drags that count both ways. Set it before Start.</summary>
        public bool Free;
        float seconds, x, y;
        public Kind Now { get; private set; }
        /// <summary>How far the drag goes, past the slack. 0 unless it is a drag that way, or both.</summary>
        public float Right { get; private set; }
        public float Up { get; private set; }

        public void Start()
        {
            seconds = x = y = Right = Up = 0;
            Now = Kind.Waiting;
        }

        /// <summary>Call it every frame while the bumper is down: how long it has been, and how far the ray is from where it started.</summary>
        public Kind Move(float heldSeconds, float right, float up)
        {
            seconds = heldSeconds;
            x = right;
            y = up;
            Right = Up = 0;
            if (seconds < ClickSeconds) return Now;
            if (Far < Slack)
            {
                if (Now == Kind.Unclear) Now = Kind.Waiting;
                return Now;
            }
            if (Free)
            {
                float counts = 1f - Slack / Far;
                Both(x * counts, y * counts, out float r, out float u);
                Right = r;
                Up = u;
                return Now = Up == 0 ? Kind.Sideways : Right == 0 ? Kind.Upright : Kind.Both;
            }
            Now = Aim(x, y, Now);
            if (Now == Kind.Sideways) Right = Past(x);
            if (Now == Kind.Upright) Up = Past(y);
            return Now;
        }

        public Kind End()
        {
            if (seconds < ClickSeconds) return Far <= ClickRadius ? Kind.Click : Kind.MissedClick;
            return Now == Kind.Waiting ? Kind.MissedClick : Now;
        }

        float Far => (float)Math.Sqrt(x * x + y * y);

        /// <summary>Whether a push is sideways, upright or too slanted to be either, given what it was until now.</summary>
        public static Kind Aim(float x, float y, Kind was)
        {
            float slant = (float)(Math.Atan2(Math.Abs(y), Math.Abs(x)) * 180 / Math.PI); // 0 = level, 90 = upright
            if (slant <= Limit(Kind.Sideways, was)) return Kind.Sideways;
            return 90 - slant <= Limit(Kind.Upright, was) ? Kind.Upright : Kind.Unclear;
        }
        static float Limit(Kind way, Kind was) => Straight + (was == way ? Wobble : was == Kind.Waiting ? 0 : -Wobble);

        /// <summary>With Free: how far a push goes each way. Each counts from the edge of the other's 5 degrees, so nothing jumps when you cross it.</summary>
        public static void Both(float x, float y, out float right, out float up)
        {
            right = Math.Sign(x) * Math.Max(0, Math.Abs(x) - Math.Abs(y) * FreeEdge);
            up = Math.Sign(y) * Math.Max(0, Math.Abs(y) - Math.Abs(x) * FreeEdge);
        }

        static float Past(float moved) => Math.Sign(moved) * Math.Max(0, Math.Abs(moved) - Slack);
    }
}
