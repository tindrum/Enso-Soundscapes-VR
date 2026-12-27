// Enso Soundscapes (Unity port) — how far the dial, slider and switch of a sound orb have slid round its rim. They
// line up when orbs are stacked; OrbStack.cs says where. Plain numbers, so it can be tested without a headset.
using System;

namespace Enso
{
    public sealed class ControlTurn
    {
        const float Seconds = 0.9f;
        const float Tie = 0.05f; // degrees: this close to half a turn, both ways are as far

        /// <summary>Degrees clockwise from where the model has them, as you look at the orb's front: now, and where they are going.</summary>
        public float Now { get; private set; }
        public float Goal { get; private set; }
        float from, way, done = 1f;

        /// <summary>The shortest way round, clockwise if positive. For half a turn, it is counterclockwise.</summary>
        public static float Way(float from, float to)
        {
            float way = (to - from) % 360f;
            if (way < 0) way += 360f;
            return way >= 180f - Tie ? way - 360f : way;
        }

        public void SlideTo(float goal)
        {
            if (Math.Abs(Way(Goal, goal)) < 0.01f) return; // already going there
            from = Now;
            way = Way(from, goal);
            Goal = goal;
            done = 0;
        }

        /// <summary>Puts them there at once.</summary>
        public void Put(float at)
        {
            Now = Goal = at;
            done = 1f;
        }

        public void Move(float seconds)
        {
            if (done >= 1f) return;
            done = Math.Min(1f, done + seconds / Seconds);
            Now = done >= 1f ? Goal : from + way * done * done * (3f - 2f * done);
        }
    }
}
