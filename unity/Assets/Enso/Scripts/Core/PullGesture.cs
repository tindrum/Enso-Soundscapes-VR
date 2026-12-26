// Enso Soundscapes (Unity port) — tells a quick yank from ordinary carrying. The hand may rest as long
// as it likes first: what counts is how fast it gets away from the point where it last rested.
// Plain numbers, so it can be tested without a headset.
using System;

namespace Enso
{
    public sealed class PullGesture
    {
        // Distances in meters, speeds in m/s.
        const float RestSpeed = 0.4f;                          // slower than this is resting
        const float Away = 0.13f, AwaySeconds = 0.11f;         // this far from the resting point within this time is a yank
        const float FastAnyway = 2.2f;                         // and so is this speed, however it started
        const float SpeedSeconds = 0.04f;                      // the speed is evened out over this long

        float x, y, z, restX, restY, restZ, speed;

        /// <summary>Seconds since the hand left its resting point; 0 while it rests.</summary>
        public float SinceRest { get; private set; }
        public bool Yanked { get; private set; }

        public void Start(float atX, float atY, float atZ)
        {
            restX = x = atX;
            restY = y = atY;
            restZ = z = atZ;
            speed = SinceRest = 0;
            Yanked = false;
        }

        /// <summary>Call it every frame with where the hand is now.</summary>
        public void Move(float seconds, float atX, float atY, float atZ)
        {
            seconds = Math.Max(seconds, 0.001f);
            float now = Far(atX - x, atY - y, atZ - z) / seconds;
            speed += (now - speed) * (1f - (float)Math.Exp(-seconds / SpeedSeconds));
            if (speed < RestSpeed)
            {
                restX = atX;
                restY = atY;
                restZ = atZ;
                SinceRest = 0;
            }
            else SinceRest += seconds;
            x = atX;
            y = atY;
            z = atZ;
            Yanked = speed > FastAnyway || SinceRest > 0 && SinceRest <= AwaySeconds && Far(x - restX, y - restY, z - restZ) >= Away;
        }

        static float Far(float a, float b, float c) => (float)Math.Sqrt(a * a + b * b + c * c);
    }
}
