// Enso Soundscapes (Unity port) — makes a thumbstick out of the round touchpad on a VIVE wand. Only pressing it
// counts, so a resting thumb doesn't move you. Press near the edge to push that way, and slide to change
// direction. Press the middle for what pressing a thumbstick in does. Plain numbers, so it can be tested without a headset.
using System;

namespace Enso
{
    public sealed class Touchpad
    {
        public const float Middle = 0.4f; // a press that starts closer to the middle than this presses the stick in
        public const float Full = 0.75f;  // this far out is a full push

        bool wasDown;
        public bool Click { get; private set; }
        public float X { get; private set; }
        public float Y { get; private set; }

        /// <summary>Call every frame: where the thumb is, -1 to 1 each way, and whether the pad is pressed down.</summary>
        public void Update(float x, float y, bool down)
        {
            float far = (float)Math.Sqrt(x * x + y * y);
            if (!down) Click = false;
            else if (!wasDown) Click = far < Middle; // and stays so until you let go
            wasDown = down;
            float push = down && !Click ? 1 / Math.Max(Full, far) : 0;
            X = x * push;
            Y = y * push;
        }
    }
}
