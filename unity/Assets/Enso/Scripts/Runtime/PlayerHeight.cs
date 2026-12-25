// Enso Soundscapes (Unity port) — works out how tall you are from where the headset is
// above the floor. It waits for a second in which your head stays at about one height, so
// that putting the headset on, or bending down for a controller, doesn't count.
using UnityEngine;

namespace Enso.UnityApp
{
    public struct PlayerHeight
    {
        const float Lowest = 0.9f, Highest = 2.2f; // meters: sitting on a low chair, to very tall
        const float Steady = 0.04f, SteadySeconds = 1f;

        float low, high, seconds;

        /// <summary>
        /// Call every frame with the height of the eyes above the floor, or null while it isn't known.
        /// True once it is sure, and then eyeHeight is the answer.
        /// </summary>
        public bool Measure(float? eyes, float dt, out float eyeHeight)
        {
            eyeHeight = 0;
            if (!(eyes is float now) || now < Lowest || now > Highest) { seconds = 0; return false; }
            if (seconds <= 0 || Mathf.Max(high, now) - Mathf.Min(low, now) > Steady) { low = high = now; seconds = 0; }
            low = Mathf.Min(low, now);
            high = Mathf.Max(high, now);
            seconds += dt;
            eyeHeight = high;
            return seconds >= SteadySeconds;
        }
    }
}
