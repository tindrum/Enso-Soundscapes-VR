// Enso Soundscapes (Unity port) — a number between -128 and 128 with 36 decimal places, for zooming far into the
// Mandelbrot set. A double has about 16, which would end the zoom after a minute or two. It is kept as whole numbers, so every
// processor gets the same answer, and it makes no garbage.
using System;

namespace Enso
{
    public readonly struct DeepNumber
    {
        // Two's complement, 128 bits: 8 before the point and 120 after it.
        readonly long high;
        readonly ulong low;

        DeepNumber(long high, ulong low) { this.high = high; this.low = low; }

        const double Two56 = 72057594037927936.0, Two64 = 18446744073709551616.0;

        public static DeepNumber From(double v)
        {
            if (v < 0) return -From(-v); // so that tiny ones keep all their digits
            double scaled = v * Two56, whole = Math.Floor(scaled);
            return new DeepNumber((long)whole, (ulong)((scaled - whole) * Two64));
        }

        /// <summary>The nearest double. Exact enough for tiny differences too, because it is taken after the leading zeros.</summary>
        public double Value
        {
            get
            {
                if (high < 0) return -(-this).Positive;
                return Positive;
            }
        }

        double Positive => ((ulong)high * Two64 + low) / (Two56 * Two64);

        public static DeepNumber operator +(DeepNumber a, DeepNumber b)
        {
            ulong low = unchecked(a.low + b.low);
            return new DeepNumber(unchecked(a.high + b.high + (low < a.low ? 1 : 0)), low);
        }

        public static DeepNumber operator -(DeepNumber a) => new DeepNumber(unchecked(~a.high + (a.low == 0 ? 1 : 0)), unchecked(~a.low + 1));
        public static DeepNumber operator -(DeepNumber a, DeepNumber b) => a + -b;
        public static DeepNumber operator +(DeepNumber a, double b) => a + From(b);

        public static DeepNumber operator *(DeepNumber a, DeepNumber b)
        {
            bool negative = a.high < 0 != b.high < 0;
            if (a.high < 0) a = -a;
            if (b.high < 0) b = -b;
            Multiply(a.low, b.low, out ulong r1, out _);
            Multiply(a.low, (ulong)b.high, out ulong h1, out ulong l1);
            Multiply((ulong)a.high, b.low, out ulong h2, out ulong l2);
            Multiply((ulong)a.high, (ulong)b.high, out ulong r3, out ulong r2);
            unchecked
            {
                ulong carry = 0, more = 0;
                Add(ref r1, l1, ref carry);
                Add(ref r1, l2, ref carry);
                Add(ref r2, carry, ref more);
                Add(ref r2, h1, ref more);
                Add(ref r2, h2, ref more);
                r3 += more;
                // The product has 240 bits after the point: drop the last 120.
                var product = new DeepNumber((long)(r3 << 8 | r2 >> 56), r2 << 8 | r1 >> 56);
                return negative ? -product : product;
            }
        }

        /// <summary>z becomes z² + c.</summary>
        public static void Step(ref DeepNumber x, ref DeepNumber y, DeepNumber cx, DeepNumber cy)
        {
            DeepNumber xy = x * y;
            x = x * x - y * y + cx;
            y = xy + xy + cy;
        }

        static void Add(ref ulong to, ulong v, ref ulong carry)
        {
            unchecked { to += v; }
            if (to < v) carry++;
        }

        static void Multiply(ulong a, ulong b, out ulong high, out ulong low)
        {
            unchecked
            {
                ulong a0 = (uint)a, a1 = a >> 32, b0 = (uint)b, b1 = b >> 32;
                ulong p00 = a0 * b0, p01 = a0 * b1, p10 = a1 * b0;
                ulong mid = (p00 >> 32) + (uint)p01 + (uint)p10;
                low = mid << 32 | (uint)p00;
                high = a1 * b1 + (p01 >> 32) + (p10 >> 32) + (mid >> 32);
            }
        }
    }
}
