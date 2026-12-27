// Enso Soundscapes (Unity port) — what a hand means by pushing its thumbstick while it grips a sound orb: roll it, or
// send it farther or closer, or with free, both. The dial and slider on its sides use it too. The limits are the ones for drags, in CoreGesture.cs.
using System;

namespace Enso
{
    public sealed class StickAim
    {
        CoreGesture.Kind now = CoreGesture.Kind.Waiting;
        /// <summary>How far the stick counts as pushed each way, -1..1.</summary>
        public float Right { get; private set; }
        public float Up { get; private set; }

        /// <summary>How fast a push moves something, -1..1: slow for a small push, so that you can set it finely.</summary>
        public static float Speed(float push, float deadzone)
        {
            float past = Math.Max(0, Math.Min(1, (Math.Abs(push) - deadzone) / (1 - deadzone)));
            return Math.Sign(push) * past * past;
        }

        /// <summary>Call it every frame while the orb is held. Pushes shorter than the dead zone do nothing.</summary>
        public void Move(float x, float y, float deadzone, bool free)
        {
            Right = Up = 0;
            if (Math.Sqrt(x * x + y * y) < deadzone)
            {
                now = CoreGesture.Kind.Waiting;
                return;
            }
            if (free)
            {
                CoreGesture.Both(x, y, out float right, out float up);
                Right = right;
                Up = up;
                return;
            }
            now = CoreGesture.Aim(x, y, now);
            if (now == CoreGesture.Kind.Sideways) Right = x;
            if (now == CoreGesture.Kind.Upright) Up = y;
        }
    }
}
