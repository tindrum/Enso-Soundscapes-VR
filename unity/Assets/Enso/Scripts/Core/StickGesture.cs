// Enso Soundscapes (Unity port) — what a hand means by pushing its thumbstick to get around: go forward, snap-turn
// left or right, or turn around. The first clear direction of a push decides, and that holds until the stick is back
// in the middle: a push forward can then wander any way, and a turn never becomes a walk. A push held on a turn makes
// one turn, or with repeats allowed, keeps turning, faster the farther it is pushed.
using System;

namespace Enso
{
    public sealed class StickGesture
    {
        public enum Kind { Waiting, Forward, Left, Right, Back }

        /// <summary>How a stick is read. Pushes are 0 (middle) to 1 (all the way).</summary>
        public sealed class Rule
        {
            public float Middle;        // closer to the middle than this counts as let go
            public float Start;         // a push this far acts at once
            public float LightTurn;     // with repeats allowed, so does a push this far, once it has been steady for a moment
            public float HalfAngle;     // degrees either side of straight forward, back, left and right that still count
        }

        /// <summary>Teleport: every direction means something, and it takes a firm push.</summary>
        public static readonly Rule Teleport = new Rule { Middle = 0.25f, Start = 0.6f, LightTurn = 0.6f, HalfAngle = 45f };
        /// <summary>Smooth, the hand that doesn't have the moving stick: slanted pushes do nothing.</summary>
        public static readonly Rule OffHand = new Rule { Middle = 0.05f, Start = 0.25f, LightTurn = 0.05f, HalfAngle = 15f };

        // Seconds between repeated turns, for the lightest push and for a full one.
        public const float SlowestRepeat = 1f, FastestRepeat = 0.1f;
        /// <summary>The first repeat waits at least this long, so that a quick flick is one turn.</summary>
        public const float FirstRepeat = 0.3f;
        const float SteadySeconds = 0.15f;
        /// <summary>Repeated turns never come faster than this, in seconds. For people whom a quickly changing view could hurt.</summary>
        public static float QuickestRepeat;

        Kind now, leaning;
        float steady, held, progress;

        /// <summary>Forget the push. The next one starts afresh.</summary>
        public void Reset()
        {
            now = leaning = Kind.Waiting;
            steady = held = progress = 0;
        }

        /// <summary>
        /// Call it every frame. Forward comes back on every frame of a push that began forward, whichever way it points
        /// by now. Left, Right and Back come back only on the frames that should turn you.
        /// </summary>
        public Kind Update(float x, float y, float dt, Rule rule, bool repeat)
        {
            float push = (float)Math.Sqrt(x * x + y * y);
            if (push < rule.Middle) { Reset(); return Kind.Waiting; }
            if (now == Kind.Forward) return now;

            Kind toward = Toward(x, y, rule.HalfAngle);
            if (now == Kind.Waiting)
            {
                if (toward != leaning) { leaning = toward; steady = 0; }
                else steady += dt;
                if (toward == Kind.Waiting) return toward;
                // The direction of a very light push is shaky at first, so give it a moment.
                bool light = repeat && toward != Kind.Forward && push >= rule.LightTurn && steady >= SteadySeconds;
                if (push < rule.Start && !light) return Kind.Waiting;
                return now = toward;
            }

            if (!repeat) return Kind.Waiting;
            held += dt;
            progress += dt / Math.Max(QuickestRepeat, RepeatSeconds(push, rule.LightTurn));
            if (progress < 1) return Kind.Waiting;
            if (held < FirstRepeat || toward == Kind.Waiting || toward == Kind.Forward)
            {
                progress = 1; // turn as soon as it may
                return Kind.Waiting;
            }
            progress = Math.Min(progress - 1, 1); // a slow frame doesn't add up to a burst of turns
            return toward;
        }

        /// <summary>
        /// Seconds between turns: 1 at the lightest push, 0.1 at a full one. It shortens evenly over the first half of
        /// the push, then levels off along a logarithm, so that the last bit of the push doesn't send you spinning.
        /// </summary>
        public static float RepeatSeconds(float push, float lightest)
        {
            double u = Math.Max(0, Math.Min(1, (push - lightest) / (1 - lightest)));
            // The logarithm carries on at the slope of the straight half, and ends at half that slope.
            double slope = 2 / (1 + Math.Log(2));
            double done = u <= 0.5 ? slope * u : slope * 0.5 * (1 + Math.Log(1 + (u - 0.5) * 2));
            return (float)(SlowestRepeat + (FastestRepeat - SlowestRepeat) * done);
        }

        static Kind Toward(float x, float y, float halfAngle)
        {
            double fromForward = Math.Atan2(Math.Abs(x), y) * 180 / Math.PI; // 0 forward, 90 sideways, 180 back
            if (fromForward <= halfAngle) return Kind.Forward;
            if (fromForward >= 180 - halfAngle) return Kind.Back;
            if (Math.Abs(fromForward - 90) > halfAngle) return Kind.Waiting;
            return x > 0 ? Kind.Right : Kind.Left;
        }
    }
}
