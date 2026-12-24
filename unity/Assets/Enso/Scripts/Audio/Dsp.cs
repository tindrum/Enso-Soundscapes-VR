// Enso Soundscapes (Unity port) — DSP building blocks that behave like the Web
// Audio nodes the original uses: BiquadFilterNode (same formulas, including the
// decibel-style Q of lowpass/highpass), OscillatorNode waves (band-limited saw
// and square), and AudioParam-style envelopes (linear and exponential ramps).
using System;

namespace Enso.Audio
{
    public enum FilterType { Lowpass, Highpass, Bandpass, Notch, Peaking, Highshelf }

    /// <summary>One channel of a Web Audio–style biquad (transposed direct form II).</summary>
    public struct Biquad
    {
        float b0, b1, b2, a1, a2, z1, z2;

        public void Set(FilterType type, float freq, float q, float gainDb, float sampleRate)
        {
            float nyq = sampleRate * 0.5f;
            freq = Math.Max(10f, Math.Min(freq, nyq * 0.995f));
            double w0 = 2 * Math.PI * freq / sampleRate;
            double cos = Math.Cos(w0), sin = Math.Sin(w0);
            double A = Math.Pow(10, gainDb / 40.0);
            double B0, B1, B2, A0, A1, A2;
            switch (type)
            {
                case FilterType.Lowpass:
                {
                    double alpha = sin / (2 * Math.Pow(10, q / 20.0));
                    B0 = (1 - cos) / 2; B1 = 1 - cos; B2 = (1 - cos) / 2;
                    A0 = 1 + alpha; A1 = -2 * cos; A2 = 1 - alpha;
                    break;
                }
                case FilterType.Highpass:
                {
                    double alpha = sin / (2 * Math.Pow(10, q / 20.0));
                    B0 = (1 + cos) / 2; B1 = -(1 + cos); B2 = (1 + cos) / 2;
                    A0 = 1 + alpha; A1 = -2 * cos; A2 = 1 - alpha;
                    break;
                }
                case FilterType.Bandpass:
                {
                    double alpha = sin / (2 * Math.Max(1e-4, q));
                    B0 = alpha; B1 = 0; B2 = -alpha;
                    A0 = 1 + alpha; A1 = -2 * cos; A2 = 1 - alpha;
                    break;
                }
                case FilterType.Notch:
                {
                    double alpha = sin / (2 * Math.Max(1e-4, q));
                    B0 = 1; B1 = -2 * cos; B2 = 1;
                    A0 = 1 + alpha; A1 = -2 * cos; A2 = 1 - alpha;
                    break;
                }
                case FilterType.Peaking:
                {
                    double alpha = sin / (2 * Math.Max(1e-4, q));
                    B0 = 1 + alpha * A; B1 = -2 * cos; B2 = 1 - alpha * A;
                    A0 = 1 + alpha / A; A1 = -2 * cos; A2 = 1 - alpha / A;
                    break;
                }
                default: // Highshelf, slope S = 1 (Web Audio ignores Q for shelves)
                {
                    double alpha = sin / 2 * Math.Sqrt(2);
                    double sA = 2 * Math.Sqrt(A) * alpha;
                    B0 = A * ((A + 1) + (A - 1) * cos + sA);
                    B1 = -2 * A * ((A - 1) + (A + 1) * cos);
                    B2 = A * ((A + 1) + (A - 1) * cos - sA);
                    A0 = (A + 1) - (A - 1) * cos + sA;
                    A1 = 2 * ((A - 1) - (A + 1) * cos);
                    A2 = (A + 1) - (A - 1) * cos - sA;
                    break;
                }
            }
            b0 = (float)(B0 / A0); b1 = (float)(B1 / A0); b2 = (float)(B2 / A0);
            a1 = (float)(A1 / A0); a2 = (float)(A2 / A0);
        }

        public float Process(float x)
        {
            float y = b0 * x + z1;
            z1 = b1 * x - a1 * y + z2;
            z2 = b2 * x - a2 * y;
            // flush denormals so silent tails don't cost CPU
            if (z1 > -1e-20f && z1 < 1e-20f) z1 = 0;
            if (z2 > -1e-20f && z2 < 1e-20f) z2 = 0;
            return y;
        }

        public void Reset() { z1 = z2 = 0; }
    }

    public static class Osc
    {
        const int TableSize = 4096;
        static readonly float[] SineTable = BuildSine();

        static float[] BuildSine()
        {
            var t = new float[TableSize + 1];
            for (int i = 0; i <= TableSize; i++) t[i] = (float)Math.Sin(2 * Math.PI * i / TableSize);
            return t;
        }

        /// <summary>Sine of a phase in cycles (0..1).</summary>
        public static float Sin(double phase)
        {
            double p = phase - Math.Floor(phase);
            double idx = p * TableSize;
            int i = (int)idx;
            float frac = (float)(idx - i);
            return SineTable[i] + (SineTable[i + 1] - SineTable[i]) * frac;
        }

        static float PolyBlep(double t, double dt)
        {
            if (t < dt) { t /= dt; return (float)(t + t - t * t - 1.0); }
            if (t > 1.0 - dt) { t = (t - 1.0) / dt; return (float)(t * t + t + t + 1.0); }
            return 0f;
        }

        /// <summary>Band-limited sample of a wave. phase in cycles (0..1), dt = freq / sampleRate.</summary>
        public static float Sample(Wave w, double phase, double dt)
        {
            double p = phase - Math.Floor(phase);
            switch (w)
            {
                case Wave.Sine: return Sin(p);
                case Wave.Triangle: return (float)(p < 0.25 ? 4 * p : (p < 0.75 ? 2 - 4 * p : 4 * p - 4));
                case Wave.Sawtooth:
                    return (float)(2.0 * p - 1.0) - PolyBlep(p, Math.Min(0.5, dt));
                default: // square
                {
                    double d = Math.Min(0.5, dt);
                    float v = p < 0.5 ? 1f : -1f;
                    v += PolyBlep(p, d);
                    double p2 = p + 0.5; p2 -= Math.Floor(p2);
                    v -= PolyBlep(p2, d);
                    return v;
                }
            }
        }

        public static float CentsToRatio(float cents) => (float)Math.Pow(2.0, cents / 1200.0);
    }

    /// <summary>
    /// An AudioParam-like envelope built from the same events the web version schedules:
    /// a start value, then linear or exponential ramps and holds. Times are seconds from note start.
    /// </summary>
    public sealed class Envelope
    {
        struct Seg { public double T0, T1; public float V0, V1; public bool Exp; }
        readonly Seg[] segs = new Seg[6];
        int count;
        float startValue;

        public void Begin(float v) { count = 0; startValue = v; }

        float LastValue => count == 0 ? startValue : segs[count - 1].V1;
        double LastTime => count == 0 ? 0 : segs[count - 1].T1;

        /// <summary>Hold the current value until time t (setValueAtTime of the same value).</summary>
        public void HoldUntil(double t) => Add(LastTime, t, LastValue, LastValue, false);
        public void SetAt(double t, float v)
        {
            if (t > LastTime) HoldUntil(t);
            Add(t, t, v, v, false);
        }
        public void LinearTo(float v, double t) => Add(LastTime, t, LastValue, v, false);
        public void ExpTo(float v, double t) => Add(LastTime, t, Math.Max(1e-6f, LastValue), Math.Max(1e-6f, v), true);

        void Add(double t0, double t1, float v0, float v1, bool exp)
        {
            if (count >= segs.Length) return;
            segs[count++] = new Seg { T0 = t0, T1 = Math.Max(t0, t1), V0 = v0, V1 = v1, Exp = exp };
        }

        public double EndTime => LastTime;

        public float ValueAt(double t)
        {
            if (count == 0 || t <= segs[0].T0) return count == 0 ? startValue : (segs[0].T0 > 0 ? startValue : segs[0].V0);
            for (int i = 0; i < count; i++)
            {
                var s = segs[i];
                if (t < s.T1)
                {
                    if (t < s.T0) return s.V0;
                    double span = s.T1 - s.T0;
                    if (span <= 0) return s.V1;
                    double f = (t - s.T0) / span;
                    return s.Exp ? (float)(s.V0 * Math.Pow(s.V1 / s.V0, f)) : (float)(s.V0 + (s.V1 - s.V0) * f);
                }
            }
            return LastValue;
        }

        /// <summary>Like the web version's release re-timing: cancel everything and ramp from the current value.</summary>
        public void RescheduleRelease(double now, float toValue, double duration)
        {
            float cur = Math.Max(0.0001f, ValueAt(now));
            count = 0;
            startValue = cur;
            Add(now, now, cur, cur, false);
            ExpTo(toValue, now + duration);
        }
    }
}
