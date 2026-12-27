// Enso Soundscapes (Unity port) — how brightly a sound orb's snap indication ring glows from moment to moment. Plain
// numbers, so it can be tested without a headset. SnapRing.cs draws it.
using System;

namespace Enso
{
    public sealed class SnapLight
    {
        public const float PulseSeconds = 0.9f;                 // one swell from dark to bright and back, in one color
        const float FadeSeconds = 0.2f;                         // the fastest it changes, other than in the flash
        const float FlashUp = 0.12f, FlashDown = 0.9f, FlashLight = 2.6f;

        /// <summary>0 is dark, 1 is a full glow. More than that is the flash when they have joined.</summary>
        public float Light { get; private set; }
        /// <summary>0 in the colors of the two orbs, 1 in gold.</summary>
        public float Gold { get; private set; }
        float flash = -1, flashFrom;                            // seconds since they joined, or -1

        /// <summary>The light of the pulses after so many seconds: a sine wave that starts dark and is dark between the pulses.</summary>
        public static float Pulse(float seconds) => 0.5f - 0.5f * (float)Math.Cos(seconds / PulseSeconds * 2 * Math.PI);
        /// <summary>Whether a pulse is in the second orb's color. They take turns, and change while it is dark.</summary>
        public static bool SecondColor(float seconds) => (int)(seconds / PulseSeconds) % 2 == 1;

        /// <summary>They have just joined.</summary>
        public void Join()
        {
            flash = 0;
            flashFrom = Light;
            Gold = 1;
        }

        /// <summary>Call it every frame. ready: they will snap together. Otherwise it glows as brightly as wanted.</summary>
        public void Move(float dt, bool ready, float wanted)
        {
            if (flash >= 0 && !ready)
            {
                flash += dt;
                float fade = Math.Max(0, 1 - (flash - FlashUp) / FlashDown);
                Light = flash < FlashUp ? flashFrom + (FlashLight - flashFrom) * flash / FlashUp : FlashLight * fade * fade;
                if (fade == 0) flash = -1;
                return;
            }
            flash = -1;
            float step = dt / FadeSeconds;
            Light = Toward(Light, ready ? 1 : wanted, step);
            if (ready) Gold = Toward(Gold, 1, step);
            else if (wanted > 0) Gold = Toward(Gold, 0, step); // if it only fades out, it keeps its color
            if (Light == 0) Gold = 0;
        }

        static float Toward(float from, float to, float step) => Math.Abs(to - from) <= step ? to : from + Math.Sign(to - from) * step;
    }
}
