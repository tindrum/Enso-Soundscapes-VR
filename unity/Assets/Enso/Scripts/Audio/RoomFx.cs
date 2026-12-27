// Enso Soundscapes (Unity port) — the "room": tape delay, long reverb and the
// octave-up shimmer feedback loop. Port of audio-engine.js _buildStemDsp.
//
// In VR this bus plays as non-spatial ambience around you, while each voice's
// dry sound comes from its orb. That split is what makes the voices locatable.
//
// The web version's reverb is a convolution with generated decaying noise.
// Convolving 10–30 s impulses is too heavy for a headset, so this uses a
// feedback delay network with the same decay rate, flat (undamped) tone and,
// by calibration, the same overall loudness the Web Audio convolver gives.
using System;

namespace Enso.Audio
{
    sealed class DelayLine
    {
        readonly float[] buf;
        int w;
        public DelayLine(int length) { buf = new float[Math.Max(4, length)]; }
        public int Length => buf.Length;
        public void Write(float v) { buf[w] = v; w = (w + 1) % buf.Length; }
        /// <summary>Read d samples back from the most recent write (fractional).</summary>
        public float Read(double d)
        {
            d = Math.Max(1, Math.Min(buf.Length - 2, d));
            double rp = w - d;
            while (rp < 0) rp += buf.Length;
            int i = (int)rp;
            float f = (float)(rp - i);
            int j = (i + 1) % buf.Length;
            return buf[i] + (buf[j] - buf[i]) * f;
        }
        public float ReadInt(int d)
        {
            int i = w - d;
            while (i < 0) i += buf.Length;
            return buf[i];
        }
    }

    sealed class Allpass
    {
        readonly DelayLine line;
        readonly int d;
        readonly float g;
        public Allpass(int samples, float gain) { line = new DelayLine(samples + 2); d = samples; g = gain; }
        public float Process(float x)
        {
            float delayed = line.ReadInt(d);
            float v = x + g * delayed;
            line.Write(v);
            return delayed - g * v;
        }
    }

    /// <summary>8-line feedback delay network with a Hadamard mixing matrix (one per channel).</summary>
    sealed class Fdn
    {
        const int N = 8;
        readonly DelayLine[] lines = new DelayLine[N];
        readonly int[] lengths = new int[N];
        readonly float[] gains = new float[N];
        readonly float[] o = new float[N];
        readonly Allpass[] diffusers;
        float outGain;
        readonly float sampleRate;

        public Fdn(float sampleRate, float[] delaysMs, float[] diffuserMs)
        {
            this.sampleRate = sampleRate;
            for (int i = 0; i < N; i++)
            {
                lengths[i] = (int)(delaysMs[i] * 0.001f * sampleRate);
                lines[i] = new DelayLine(lengths[i] + 2);
            }
            diffusers = new Allpass[diffuserMs.Length];
            for (int i = 0; i < diffuserMs.Length; i++) diffusers[i] = new Allpass((int)(diffuserMs[i] * 0.001f * sampleRate), 0.6f);
        }

        /// <summary>Match the web version: noise impulse with amplitude e^(-3.6 t / dur), Web Audio–normalized.</summary>
        public void SetDecay(float decaySec)
        {
            float dur = Js.Clamp(decaySec, 1.5f, 18f);
            float rt60 = dur * 6.9078f / 3.6f;  // time to fall 60 dB at that decay rate
            double meanG2 = 0;
            for (int i = 0; i < N; i++)
            {
                gains[i] = (float)Math.Pow(10, -3.0 * lengths[i] / (rt60 * sampleRate));
                meanG2 += gains[i] * gains[i];
            }
            meanG2 /= N;
            // Web Audio's convolver normalization makes the impulse energy dur * (0.00125*44100)^2 / fs.
            double targetEnergy = dur * Math.Pow(0.00125 * 44100, 2) / sampleRate;
            // An FDN fed with gain 1 into every line has energy ≈ c² · N / (1 - g²).
            outGain = (float)Math.Sqrt(targetEnergy * (1 - meanG2) / N);
        }

        public float Process(float x)
        {
            for (int k = 0; k < diffusers.Length; k++) x = diffusers[k].Process(x);
            float y = 0;
            for (int i = 0; i < N; i++)
            {
                o[i] = lines[i].ReadInt(lengths[i]);
                y += (i & 1) == 0 ? o[i] : -o[i];
                o[i] *= gains[i];
            }
            // fast Walsh-Hadamard transform, normalized
            for (int h = 1; h < N; h <<= 1)
                for (int i = 0; i < N; i += h << 1)
                    for (int j = i; j < i + h; j++)
                    {
                        float a = o[j], b = o[j + h];
                        o[j] = a + b; o[j + h] = a - b;
                    }
            const float norm = 0.35355339f; // 1/sqrt(8)
            for (int i = 0; i < N; i++)
            {
                float v = o[i] * norm + x;
                if (v > -1e-20f && v < 1e-20f) v = 0;
                lines[i].Write(v);
            }
            return y * outGain;
        }
    }

    public sealed class RoomFx
    {
        readonly float sr;

        // parameters (set from the main thread)
        public volatile float ReverbMix = 0.64f, DelayMix = 0.38f, DelayTime = 0.68f, DelayFeedback = 0.52f, DelayWow = 0.28f;
        public volatile float ShimmerAmount = 0.48f; // reverbShimmer + circadian boost
        float decay = 8.5f, damping = 5200f, appliedDecay = -1, appliedDamping = -1;

        readonly DelayLine tape;
        Biquad tapeLpL, tapeLpR, dampL, dampR, shimBpL, shimBpR, shimHpL, shimHpR;
        float fbL, fbR, shimFbL, shimFbR;
        double wowPhase, chorusPhase;
        readonly DelayLine shimPreL, shimPreR;
        readonly Fdn revL, revR;

        public RoomFx(float sampleRate)
        {
            sr = sampleRate;
            tape = new DelayLine((int)(sampleRate * 5.2f));
            shimPreL = new DelayLine((int)(sampleRate * 0.2f));
            shimPreR = new DelayLine((int)(sampleRate * 0.2f));
            tapeLpL.Set(FilterType.Lowpass, 3200, 1f, 0, sr); tapeLpR = tapeLpL;
            shimBpL.Set(FilterType.Bandpass, 1800, 1f, 0, sr); shimBpR = shimBpL;
            shimHpL.Set(FilterType.Highpass, 1200, 1f, 0, sr); shimHpR = shimHpL;
            revL = new Fdn(sr, new[] { 29.7f, 37.1f, 41.1f, 43.7f, 53.3f, 59.9f, 67.7f, 73.1f }, new[] { 4.7f, 3.6f, 12.7f, 9.3f });
            revR = new Fdn(sr, new[] { 31.3f, 35.9f, 39.7f, 47.1f, 51.1f, 61.3f, 65.9f, 76.3f }, new[] { 5.3f, 3.1f, 11.9f, 8.7f });
            SetDecay(decay);
            SetDamping(damping);
        }

        public void SetDecay(float sec) => decay = Js.Clamp(sec, 0.5f, 20f);
        public void SetDamping(float hz) => damping = Js.Clamp(hz > 1 ? hz : 800 + hz * 13200, 800, 14000);

        void ApplyParams()
        {
            if (decay != appliedDecay) { revL.SetDecay(decay); revR.SetDecay(decay); appliedDecay = decay; }
            if (damping != appliedDamping) { dampL.Set(FilterType.Lowpass, damping, 1f, 0, sr); dampR = dampL; appliedDamping = damping; }
        }

        /// <summary>
        /// inL/inR: the dry mix of every voice. shim: the notes' octave-up partials (mono).
        /// Writes only the wet sound (delay + reverb) to outL/outR; the dry sound comes from the orbs.
        /// </summary>
        public void Process(float[] inL, float[] inR, float[] shim, float[] outL, float[] outR, int frames)
        {
            ApplyParams();
            float delayMix = DelayMix, revMix = ReverbMix, fb = Js.Clamp(DelayFeedback, 0, 0.92f);
            float tL = Js.Clamp(DelayTime, 0.12f, 2.4f) * sr, tR = tL * 1.18f;
            float wowDepth = DelayWow * 0.0008f * sr;
            float shimGain = Math.Min(1f, ShimmerAmount) * 0.65f;
            double wowInc = 0.55 / sr, chorusInc = 0.8 / sr;
            float preBase = 0.09f * sr, chorusDepth = 0.0005f * sr;

            for (int i = 0; i < frames; i++)
            {
                float l = inL[i], r = inR[i];

                // Tape delay: a mono line (sum of L+R and the feedback) tapped at t and 1.18·t.
                tape.Write(0.5f * (l + r) + 0.5f * (fbL + fbR));
                float wow = Osc.Sin(wowPhase) * wowDepth;
                wowPhase += wowInc;
                float yL = tapeLpL.Process(tape.Read(tL + wow));
                float yR = tapeLpR.Process(tape.Read(tR + wow));
                fbL = yL * fb; fbR = yR * fb;

                // Shimmer bus: note partials + octave-doubled reverb feedback → bandpass → 90 ms pre-delay.
                float sbL = (shim[i] + shimFbL) * shimGain, sbR = (shim[i] + shimFbR) * shimGain;
                shimPreL.Write(shimBpL.Process(sbL));
                shimPreR.Write(shimBpR.Process(sbR));
                float pre = preBase + Osc.Sin(chorusPhase) * chorusDepth;
                chorusPhase += chorusInc;
                float shimInL = shimPreL.Read(pre), shimInR = shimPreR.Read(pre);

                // Reverb input: dry + 35% of the delay, through the damping lowpass; shimmer joins after it.
                float rL = revL.Process(dampL.Process(l + yL * 0.35f) + shimInL);
                float rR = revR.Process(dampR.Process(r + yR * 0.35f) + shimInR);

                // Octave doubler (waveshaper curve 2x²-1) on the high-passed reverb, fed back at 0.16.
                float hL = Js.Clamp(shimHpL.Process(rL), -1, 1), hR = Js.Clamp(shimHpR.Process(rR), -1, 1);
                shimFbL = (2 * hL * hL - 1) * 0.16f;
                shimFbR = (2 * hR * hR - 1) * 0.16f;

                outL[i] = yL * delayMix + rL * revMix;
                outR[i] = yR * delayMix + rR * revMix;
            }
        }
    }

    /// <summary>The master peak limiter (DynamicsCompressor: -1 dB, ratio 20, 2 ms / 50 ms) and master volume.</summary>
    public sealed class MasterLimiter
    {
        public volatile float Volume = 0.84f;
        /// <summary>Your master volume, 1 = as the track sets it. Comes before the limiter, so turning it up can't overload the output.</summary>
        public volatile float UserGain = 1f;
        float env, gliding;
        readonly float att, rel, glide;
        const float Threshold = 0.891251f; // -1 dBFS
        const float Makeup = 1.068f;        // Web Audio compressor's automatic makeup at these settings

        public MasterLimiter(float sampleRate)
        {
            att = 1f - (float)Math.Exp(-1.0 / (0.002 * sampleRate));
            rel = 1f - (float)Math.Exp(-1.0 / (0.050 * sampleRate));
            glide = 1f - (float)Math.Exp(-1.0 / (0.020 * sampleRate));
        }

        public void Process(float[] data, int channels)
        {
            float vol = Volume, user = UserGain;
            for (int i = 0; i < data.Length; i += channels)
            {
                gliding += glide * (user - gliding); // so that moving the slider or muting never clicks
                if (gliding < 1e-6f) gliding = 0;
                float peak = 0;
                for (int c = 0; c < channels; c++) { data[i + c] *= gliding; float a = Math.Abs(data[i + c]); if (a > peak) peak = a; }
                env += (peak > env ? att : rel) * (peak - env);
                float gain = 1f;
                if (env > Threshold)
                {
                    float overDb = 20f * (float)Math.Log10(env / Threshold);
                    float reducedDb = overDb / 20f; // ratio 20:1
                    gain = (float)Math.Pow(10, (reducedDb - overDb) / 20f);
                }
                gain *= Makeup * vol;
                for (int c = 0; c < channels; c++) data[i + c] *= gain;
            }
        }
    }
}
