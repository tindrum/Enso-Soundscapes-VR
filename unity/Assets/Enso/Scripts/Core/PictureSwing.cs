// Enso Soundscapes (Unity port) — how a picture on a nail swings: a pendulum that scrapes along the wall. The scraping
// stops it after a few swings, wherever that is, so it often comes to rest a little off level. Plain math, in degrees.
using System;

namespace Enso
{
    public sealed class PictureSwing
    {
        public const float Most = 165f;             // as far as it can be pushed aside: nearly upside down, clear of what is behind it
        public const float Level = 2f;              // closer to level than this, a hand sets it exactly level
        const double Pull = 14, Drag = 1.3;         // of its weight, and of the air and the string, per second
        const double Scrape = 0.75;                 // of the wall. Scrape / Pull is the steepest slant it can rest at: 3 degrees
        const double Step = 1 / 240.0;
        const double ToRadians = Math.PI / 180;
        const float Fastest = 260f;                 // degrees per second, however hard it is thrown

        public float Angle { get; private set; }
        public float Speed { get; private set; }    // degrees per second
        public bool Resting { get; private set; } = true;
        double left;                                // time not yet worked out

        /// <summary>A hand holds it at this angle. Returns the angle it takes: exactly level when it is close.</summary>
        public float Hold(float angle)
        {
            Angle = Math.Abs(angle) < Level ? 0 : Math.Min(Math.Max(angle, -Most), Most);
            Speed = 0;
            Resting = true;
            return Angle;
        }

        /// <summary>The hand lets go while moving this fast. One that was just set level, and is held still, stays level.</summary>
        public void LetGo(float speed)
        {
            if (Angle == 0 && Math.Abs(speed) < 15) return;
            Speed = Math.Min(Math.Max(speed, -Fastest), Fastest);
            Resting = false;
            left = 0;
        }

        public void Move(float seconds)
        {
            if (Resting) return;
            double a = Angle * ToRadians, v = Speed * ToRadians;
            for (left += Math.Min(seconds, 0.1f); left >= Step && !Resting; left -= Step)
            {
                double pull = -Pull * Math.Sin(a);
                double next = v + (pull - Drag * v) * Step, scrape = Scrape * Step;
                if (Math.Abs(next) > scrape) v = next - Math.Sign(next) * scrape;
                else
                {
                    v = 0;
                    Resting = Math.Abs(pull) <= Scrape;
                }
                a += v * Step;
                if (Math.Abs(a) > Most * ToRadians) { a = Math.Sign(a) * Most * ToRadians; v *= -0.2; }
            }
            Angle = (float)(a / ToRadians);
            Speed = (float)(v / ToRadians);
        }
    }
}
