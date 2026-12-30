// Enso Soundscapes (Unity port) — the Mandelbrot set is full of tiny copies of itself. This finds one near a place, with its
// size and slant, so that the ride on the monolith can arrive at it and go on as if it were the whole set again (MandelbrotRide.cs).
// How: near a copy, the point 0 comes back almost to 0 after some number of steps. That number goes into Newton's method, which finds
// the exact middle. The formulas for size and shape are well known: see Claude Heiland-Allen, https://mathr.co.uk/blog/.
using System;

namespace Enso
{
    /// <summary>A copy: a point w of the whole set is at Middle + (SizeX + i SizeY) * w.</summary>
    public sealed class MandelbrotCopy
    {
        public DeepNumber X, Y;
        public double SizeX, SizeY;
        public int Period;
        public double Size => Math.Sqrt(SizeX * SizeX + SizeY * SizeY);
        public double Slant => Math.Atan2(SizeY, SizeX);
    }

    public static class MandelbrotCopies
    {
        const int NewtonSteps = 40;

        /// <summary>
        /// The periods worth trying from here, the latest last: every time that 0 comes back closer than ever before.
        /// Returns how many there are, at most periods.Length. Older ones are dropped.
        /// </summary>
        public static int Periods(DeepNumber cx, DeepNumber cy, int mostSteps, int[] periods)
        {
            DeepNumber x = default, y = default;
            double closest = double.MaxValue;
            int found = 0;
            for (int n = 1; n <= mostSteps; n++)
            {
                Step(ref x, ref y, cx, cy);
                double zx = x.Value, zy = y.Value, r = zx * zx + zy * zy;
                if (r > 16) break;
                if (r >= closest) continue;
                closest = r;
                if (found == periods.Length) Array.Copy(periods, 1, periods, 0, --found);
                periods[found++] = n;
            }
            return found;
        }

        /// <summary>The copy with this period near here, or null if there is none within reach, or it is only a disc on the side of another.</summary>
        public static MandelbrotCopy Find(DeepNumber cx, DeepNumber cy, int period, double reach)
        {
            DeepNumber startX = cx, startY = cy;
            double step = double.MaxValue;
            for (int i = 0; i < NewtonSteps; i++)
            {
                DeepNumber x = default, y = default;
                double dx = 0, dy = 0;
                for (int n = 0; n < period; n++)
                {
                    double zx = 2 * x.Value, zy = 2 * y.Value, was = dx;
                    dx = zx * dx - zy * dy + 1;
                    dy = zx * dy + zy * was;
                    Step(ref x, ref y, cx, cy);
                    if (Math.Abs(x.Value) + Math.Abs(y.Value) > 8) return null;
                }
                double square = dx * dx + dy * dy, vx = x.Value, vy = y.Value;
                if (!(square > 0) || double.IsInfinity(square)) return null;
                double sx = (vx * dx + vy * dy) / square, sy = (vy * dx - vx * dy) / square;
                step = Math.Sqrt(sx * sx + sy * sy);
                if (!(step < 1)) return null;
                cx += -sx;
                cy += -sy;
                double offX = (cx - startX).Value, offY = (cy - startY).Value;
                if (offX * offX + offY * offY > reach * reach) return null;
                if (step < 1e-34) break;
            }
            var copy = Measure(cx, cy, period);
            return copy != null && step < copy.Size * 1e-4 ? copy : null;
        }

        static MandelbrotCopy Measure(DeepNumber cx, DeepNumber cy, int period)
        {
            DeepNumber x = cx, y = cy;
            Pair l = new Pair(1, 0), b = l;                       // for the size
            Pair dc = l, dz = l, dcdc = default, dcdz = default;  // for the shape
            for (int n = 1; n < period; n++)
            {
                var z = new Pair(2 * x.Value, 2 * y.Value);
                if (z.Square < 1e-60) return null; // it came back early, so its real period is shorter
                l = z * l;
                b += Pair.One / l;
                dcdc = z * dcdc + 2 * (dc * dc);
                dcdz = z * dcdz + 2 * (dc * dz);
                dc = z * dc + Pair.One;
                dz = z * dz;
                Step(ref x, ref y, cx, cy);
            }
            Pair size = Pair.One / (b * l * l);
            Pair shape = -1 * ((dcdc / (2 * dc) + dcdz / dz) / (dc * dz)); // near 0 for a copy, near 1 for a disc
            if (!(size.Square > 0) || double.IsInfinity(size.Square) || !(shape.X * 2 < 1)) return null;
            return new MandelbrotCopy { X = cx, Y = cy, SizeX = size.X, SizeY = size.Y, Period = period };
        }

        /// <summary>z becomes z² + c.</summary>
        public static void Step(ref DeepNumber x, ref DeepNumber y, DeepNumber cx, DeepNumber cy)
        {
            DeepNumber xy = x * y;
            x = x * x - y * y + cx;
            y = xy + xy + cy;
        }

        readonly struct Pair
        {
            public readonly double X, Y;
            public static readonly Pair One = new Pair(1, 0);
            public Pair(double x, double y) { X = x; Y = y; }
            public double Square => X * X + Y * Y;
            public static Pair operator +(Pair a, Pair b) => new Pair(a.X + b.X, a.Y + b.Y);
            public static Pair operator *(Pair a, Pair b) => new Pair(a.X * b.X - a.Y * b.Y, a.X * b.Y + a.Y * b.X);
            public static Pair operator *(double a, Pair b) => new Pair(a * b.X, a * b.Y);
            public static Pair operator /(Pair a, Pair b)
            {
                // Scaled first, because the numbers here get so large that their squares would not fit.
                double most = Math.Max(Math.Abs(b.X), Math.Abs(b.Y)), bx = b.X / most, by = b.Y / most, s = bx * bx + by * by;
                return new Pair((a.X * bx + a.Y * by) / s / most, (a.Y * bx - a.X * by) / s / most);
            }
        }
    }
}
