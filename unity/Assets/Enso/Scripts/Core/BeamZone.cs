// Enso Soundscapes (Unity port) — tells when a beam that turns slowly around the middle of the
// room comes near something that stands still, such as the monolith.
using System;

namespace Enso
{
    public readonly struct BeamZone
    {
        /// <summary>The bearings between which the beam is too close, clockwise from From to Until. Degrees clockwise from straight ahead.</summary>
        public readonly double From, Until;

        /// <summary>
        /// corners: the outline of the thing on the ground, x and z in turn, in meters from the middle of the room.
        /// around: about where it stands, as a bearing. clearance: how far the beam has to stay from it, in meters.
        /// </summary>
        public BeamZone(double[] corners, double around, double clearance)
        {
            double from = 0, until = 0;
            for (int i = 0; i < corners.Length; i += 2)
            {
                double x = corners[i], z = corners[i + 1];
                double aside = Turn(around, Math.Atan2(x, z) * 180 / Math.PI);
                double room = Math.Asin(Math.Min(1, clearance / Math.Sqrt(x * x + z * z))) * 180 / Math.PI;
                from = Math.Min(from, aside - room);
                until = Math.Max(until, aside + room);
            }
            From = around + from;
            Until = around + until;
        }

        public bool Holds(double bearing) => Clockwise(From, bearing) <= Until - From;

        /// <summary>Seconds until the beam gets here: 0 while it is here, and infinite if it isn't turning.</summary>
        public double SecondsUntil(double bearing, double degreesPerSecond)
        {
            if (Holds(bearing)) return 0;
            if (degreesPerSecond == 0) return double.PositiveInfinity;
            return degreesPerSecond > 0 ? Clockwise(bearing, From) / degreesPerSecond : Clockwise(Until, bearing) / -degreesPerSecond;
        }

        /// <summary>Degrees from one bearing to another, going clockwise: 0 to 360.</summary>
        static double Clockwise(double from, double to)
        {
            double d = (to - from) % 360;
            return d < 0 ? d + 360 : d;
        }

        /// <summary>The shorter way from one bearing to another: -180 to 180, clockwise if above 0.</summary>
        static double Turn(double from, double to)
        {
            double d = Clockwise(from, to);
            return d > 180 ? d - 360 : d;
        }
    }
}
