// Enso Soundscapes (Unity port) — one class per instrument voice, each a port
// of the matching recipe in js/track-styles.js (synthesizeTrackVoice) and
// js/piano-sampler.js. A note renders itself into its voice's stereo buffer
// (after its own envelope and stereo pan) and adds its octave-up "shimmer"
// partial to the shimmer bus, exactly where the web version connects them.
using System;

namespace Enso.Audio
{
    /// <summary>Everything a note needs to know when it is created (copied, so later changes don't affect it).</summary>
    public struct NoteParams
    {
        public string VoiceId;
        public int Midi;
        public float Freq, Velocity, Pan, PeakGain, BaseGain;
        public float Attack, Sustain, Release; // effective seconds
        public float ShimmerScale, ShimmerCrossfade;
        public TrackStyle Style;
        public float SampleRate;
        public int FifthMidi;
    }

    public abstract class Note
    {
        public string VoiceId;
        public long StartSample;
        public int PitchClass;       // 0 = C .. 11 = B
        protected float peak;        // of Env
        public bool Done;
        public bool CutShort;        // fading out early to make room for newer notes
        public bool ByHand;          // you played it, so blends between tracks leave its release alone
        public double StopTime;      // seconds after start when the note's sources stop
        public float Headroom = 1f;  // piano polyphony headroom, set when the note starts
        public float FastFade = 1f;  // used when a voice has too many notes
        public readonly Envelope Env = new Envelope();
        public Envelope ShimEnv;     // null for piano
        protected float panL, panR;
        protected float sr, invSr;
        double shimPhase, shimInc;
        float shimFactor;
        protected double t;

        protected void InitCommon(NoteParams p, bool attackFromZero)
        {
            VoiceId = p.VoiceId;
            PitchClass = Js.Mod(p.Midi, 12);
            peak = Math.Max(0.0001f, p.PeakGain);
            sr = p.SampleRate;
            invSr = 1f / sr;
            double tAttackEnd = p.Attack, tSustainEnd = p.Attack + p.Sustain, tReleaseEnd = tSustainEnd + p.Release;
            if (attackFromZero)
            {
                Env.Begin(0.0001f);
                Env.LinearTo(p.PeakGain, tAttackEnd);
                Env.SetAt(tSustainEnd, p.PeakGain);
                Env.ExpTo(0.0001f, tReleaseEnd);
            }
            StopTime = tReleaseEnd + 0.1;

            // Equal-power stereo panner (Web Audio StereoPannerNode, mono input).
            double x = (Js.Clamp(p.Pan, -1, 1) + 1) * 0.5;
            panL = (float)Math.Cos(x * Math.PI / 2);
            panR = (float)Math.Sin(x * Math.PI / 2);
        }

        protected void InitShimmer(NoteParams p)
        {
            float peak = Math.Max(0.0001f, p.PeakGain * Math.Min(2.5f, p.BaseGain) * 0.28f * p.ShimmerScale);
            double tAttackEnd = p.Attack, tSustainEnd = p.Attack + p.Sustain, tReleaseEnd = tSustainEnd + p.Release;
            ShimEnv = new Envelope();
            ShimEnv.Begin(0.0001f);
            ShimEnv.LinearTo(peak, Math.Min(tSustainEnd, tAttackEnd + 0.3));
            ShimEnv.SetAt(tSustainEnd, peak);
            ShimEnv.ExpTo(0.0001f, tReleaseEnd);
            shimInc = p.Freq * 2.0 / p.SampleRate;
            shimFactor = p.ShimmerCrossfade;
        }

        public void RescheduleRelease(double now, float release)
        {
            Env.RescheduleRelease(now, 0.0001f, release);
            ShimEnv?.RescheduleRelease(now, 0.0001f, release);
            StopTime = Math.Min(StopTime, now + release + 0.15);
        }

        /// <summary>How far it is through its swell and fade: 1 at its loudest, 0 before it starts.</summary>
        public float Loudness(long now) => now < StartSample ? 0f : Math.Min(1f, Env.ValueAt(t) * FastFade / peak);

        /// <summary>Add this note into the block. L/R are the voice's buffers; shim is the mono shimmer bus.</summary>
        public void Render(float[] L, float[] R, float[] shim, int frames, long blockStart)
        {
            int i0 = 0;
            if (StartSample > blockStart)
            {
                long off = StartSample - blockStart;
                if (off >= frames) return;
                i0 = (int)off;
            }
            const int K = 16; // envelopes are evaluated every 16 samples and interpolated
            int i = i0;
            while (i < frames)
            {
                if (t > StopTime) { Done = true; return; }
                int n = Math.Min(K, frames - i);
                float eA = Env.ValueAt(t) * Headroom * FastFade;
                float eB = Env.ValueAt(t + n * invSr) * Headroom * FastFade;
                float sA = 0, sB = 0;
                if (ShimEnv != null) { sA = ShimEnv.ValueAt(t) * shimFactor; sB = ShimEnv.ValueAt(t + n * invSr) * shimFactor; }
                float inv = 1f / n;
                for (int k = 0; k < n; k++)
                {
                    float f = k * inv;
                    float env = eA + (eB - eA) * f;
                    RenderSample(L, R, i + k, env);
                    if (ShimEnv != null)
                    {
                        shim[i + k] += Osc.Sin(shimPhase) * (sA + (sB - sA) * f);
                        shimPhase += shimInc;
                    }
                    t += invSr;
                }
                i += n;
            }
        }

        /// <summary>Render one sample (already multiplied by env) into L/R at index i.</summary>
        protected abstract void RenderSample(float[] L, float[] R, int i, float env);

        protected static float Ratio(float cents) => Osc.CentsToRatio(cents);
        /// <summary>2^(c/1200) for the few-cent wobbles used per sample (first-order is exact enough).</summary>
        protected static float SmallCents(float cents) => 1f + cents * 0.000577623f;
    }

    // ------------------------------------------------------------------ pad
    public sealed class PadNote : Note
    {
        Wave w1, w2;
        double p1, p2, pSub, p5, p11;
        float freq, startFreq, glideDur, r1, r2, oscG, subG, g5, g11;
        Biquad filt;

        public PadNote(NoteParams p)
        {
            InitCommon(p, true);
            InitShimmer(p);
            var ps = p.Style.Pad;
            float det = Js.Or(ps.DetuneCents, 7f);
            freq = p.Freq;
            bool glide = !float.IsNaN(ps.GlideRatio) && ps.GlideRatio != 0 && ps.GlideRatio != 1f;
            startFreq = glide ? freq * ps.GlideRatio : freq;
            glideDur = (startFreq != freq && !float.IsNaN(ps.GlideDurationSec) && ps.GlideDurationSec > 0) ? ps.GlideDurationSec : 0f;
            w1 = ps.Wave1; w2 = ps.Wave2;
            r1 = Ratio(-det); r2 = Ratio(det);
            oscG = Js.Nz(ps.OscGain, 1f);
            subG = Js.Nz(ps.SubGain, 0.4f);
            g5 = ps.FifthGain > 0.01f ? ps.FifthGain : 0f;
            g11 = ps.LydianSharp11Gain > 0.01f ? ps.LydianSharp11Gain : 0f;
            filt.Set(FilterType.Lowpass, Math.Min(14000f, freq * Js.Or(ps.FilterMult, 3.5f)), Js.Or(ps.FilterQ, 1.2f), 0, sr);
        }

        protected override void RenderSample(float[] L, float[] R, int i, float env)
        {
            float f = freq;
            if (glideDur > 0 && t < glideDur) f = startFreq * (float)Math.Pow(freq / startFreq, t / glideDur);
            else if (glideDur <= 0) f = startFreq;
            double d1 = f * r1 * invSr, d2 = f * r2 * invSr;
            float s = (Osc.Sample(w1, p1, d1) + Osc.Sample(w2, p2, d2)) * oscG + Osc.Sin(pSub) * subG;
            p1 += d1; p2 += d2; pSub += freq * 0.5 * invSr;
            if (g5 > 0) { s += Osc.Sin(p5) * g5; p5 += freq * 1.4983 * 1.0011559 * invSr; } // +2 cents
            if (g11 > 0) { s += Osc.Sin(p11) * g11; p11 += freq * 1.4142 * 0.9982686 * invSr; } // -3 cents
            s = filt.Process(s) * env;
            L[i] += s * panL; R[i] += s * panR;
        }
    }

    // ------------------------------------------------------------------ bell (FM)
    public sealed class BellNote : Note
    {
        readonly Envelope mod1Env = new Envelope(), mod2Env;
        double pc, pm1, pm2;
        float freq, m1Freq, m2Freq, carrierG;

        public BellNote(NoteParams p)
        {
            InitCommon(p, true);
            InitShimmer(p);
            var bs = p.Style.Bell;
            freq = p.Freq;
            carrierG = Js.Nz(bs.CarrierGain, 1f);
            m1Freq = freq * Js.Or(bs.Mod1Ratio, 2.76f);
            float peakMod1 = Math.Max(1f, freq * Js.Or(bs.Mod1Index, 2.2f) * p.Velocity);
            double tReleaseEnd = p.Attack + p.Sustain + p.Release;
            if (bs.AttackBloomSec > 0.02f)
            {
                mod1Env.Begin(peakMod1 * 0.15f);
                mod1Env.LinearTo(peakMod1, bs.AttackBloomSec);
                mod1Env.ExpTo(0.02f, tReleaseEnd);
            }
            else
            {
                mod1Env.Begin(peakMod1);
                mod1Env.ExpTo(0.02f, tReleaseEnd);
            }
            bool hasMod2 = !float.IsNaN(bs.Mod2Ratio) && bs.Mod2Ratio != 0 && bs.Mod2Index > 0.01f;
            if (hasMod2)
            {
                m2Freq = freq * bs.Mod2Ratio * 1.0017344f; // +3 cents
                mod2Env = new Envelope();
                mod2Env.Begin(Math.Max(1f, freq * bs.Mod2Index * p.Velocity));
                mod2Env.ExpTo(0.01f, Math.Max(0.25, tReleaseEnd * 0.55));
            }
        }

        protected override void RenderSample(float[] L, float[] R, int i, float env)
        {
            float dev = Osc.Sin(pm1) * mod1Env.ValueAt(t);
            pm1 += m1Freq * invSr;
            if (mod2Env != null) { dev += Osc.Sin(pm2) * mod2Env.ValueAt(t); pm2 += m2Freq * invSr; }
            float s = Osc.Sin(pc) * carrierG * env;
            pc += (freq + dev) * invSr;
            L[i] += s * panL; R[i] += s * panR;
        }
    }

    // ------------------------------------------------------------------ choir (additive)
    public sealed class ChoirNote : Note
    {
        readonly Wave[] types;
        readonly float[] incs, gains;
        readonly double[] phases;
        double vibPhase;
        float vibHz, vibCents;
        Biquad filt;

        public ChoirNote(NoteParams p)
        {
            InitCommon(p, true);
            InitShimmer(p);
            var cs = p.Style.Choir;
            int n = cs.Partials != null ? cs.Partials.Length : 0;
            types = new Wave[n]; incs = new float[n]; gains = new float[n]; phases = new double[n];
            for (int k = 0; k < n; k++)
            {
                var sp = cs.Partials[k];
                types[k] = sp.Type;
                incs[k] = p.Freq * sp.R * Ratio(sp.Det) * invSr;
                gains[k] = sp.G;
            }
            bool vib = Js.Or(cs.VibratoHz, 0) != 0 && Js.Or(cs.VibratoCents, 0) != 0;
            vibHz = vib ? cs.VibratoHz : 0; vibCents = vib ? cs.VibratoCents : 0;
            filt.Set(FilterType.Lowpass, Math.Min(14000f, p.Freq * Js.Or(cs.FilterMult, 3.4f)), Js.Or(cs.FilterQ, 0.9f), 0, sr);
        }

        protected override void RenderSample(float[] L, float[] R, int i, float env)
        {
            float vr = 1f;
            if (vibHz > 0) { vr = SmallCents(Osc.Sin(vibPhase) * vibCents); vibPhase += vibHz * invSr; }
            float s = 0;
            for (int k = 0; k < types.Length; k++)
            {
                double inc = incs[k] * vr;
                s += Osc.Sample(types[k], phases[k], inc) * gains[k];
                phases[k] += inc;
            }
            s = filt.Process(s) * env;
            L[i] += s * panL; R[i] += s * panR;
        }
    }

    // ------------------------------------------------------------------ tape loop
    public sealed class TapeNote : Note
    {
        double pTri, pSaw, pSq, pWow, pFlut;
        float freq, startFreq, glideDur, triG, sawG, sqG, wowHz, wowCents, flutHz, flutCents, sqDet;
        Biquad filt;

        public TapeNote(NoteParams p)
        {
            InitCommon(p, true);
            InitShimmer(p);
            var ts = p.Style.Tape;
            freq = p.Freq;
            bool glide = !float.IsNaN(ts.GlideRatio) && ts.GlideRatio != 0 && ts.GlideRatio != 1f;
            startFreq = glide ? freq * ts.GlideRatio : freq;
            glideDur = (startFreq != freq && !float.IsNaN(ts.GlideDurationSec) && ts.GlideDurationSec > 0) ? ts.GlideDurationSec : 0f;
            triG = Js.Nz(ts.TriGain, 0.75f);
            sawG = Js.Nz(ts.SawGain, 0.35f);
            sqG = ts.SquareGain > 0.01f ? ts.SquareGain : 0f;
            sqDet = Ratio(-2f);
            wowHz = Js.Or(ts.WowHz, 0.55f); wowCents = Js.Or(ts.WowCents, 4f);
            flutHz = Js.Or(ts.FlutterHz, 4.2f); flutCents = Js.Or(ts.FlutterCents, 4.5f);
            filt.Set(FilterType.Lowpass, Js.Or(ts.FilterHz, 2400f), Js.Or(ts.FilterQ, 0.8f), 0, sr);
        }

        protected override void RenderSample(float[] L, float[] R, int i, float env)
        {
            float wobble = SmallCents(Osc.Sin(pWow) * wowCents + Osc.Sin(pFlut) * flutCents);
            pWow += wowHz * invSr; pFlut += flutHz * invSr;
            float f = startFreq;
            if (glideDur > 0) f = t < glideDur ? startFreq * (float)Math.Pow(freq / startFreq, t / glideDur) : freq;
            double inc = f * wobble * invSr;
            float s = Osc.Sample(Wave.Triangle, pTri, inc) * triG + Osc.Sample(Wave.Sawtooth, pSaw, inc) * sawG;
            pTri += inc; pSaw += inc;
            if (sqG > 0)
            {
                double sqInc = startFreq * sqDet * wobble * invSr;
                s += Osc.Sample(Wave.Square, pSq, sqInc) * sqG;
                pSq += sqInc;
            }
            s = filt.Process(s) * env;
            L[i] += s * panL; R[i] += s * panR;
        }
    }

    // ------------------------------------------------------------------ drone
    public sealed class DroneNote : Note
    {
        double p1, p5, p8, pSub;
        float inc1, inc5, inc8, incSub, g1, g5, g8, gSub;
        Biquad filt;

        public DroneNote(NoteParams p)
        {
            InitCommon(p, true);
            InitShimmer(p);
            var ds = p.Style.Drone;
            float fifthFreq = Theory.MidiToFreq(p.FifthMidi);
            inc1 = p.Freq * invSr; inc5 = fifthFreq * invSr; inc8 = p.Freq * 2 * invSr; incSub = p.Freq * 0.5f * invSr;
            g1 = Js.Nz(ds.RootGain, 0.88f); g5 = Js.Nz(ds.FifthGain, 0.42f); g8 = Js.Nz(ds.OctaveGain, 0.24f);
            gSub = (ds.SubOctaveGain > 0.01f && p.Freq * 0.5f >= 24f) ? ds.SubOctaveGain : 0f;
            filt.Set(FilterType.Lowpass, Math.Min(11000f, p.Freq * Js.Or(ds.FilterMult, 2.8f)), Js.Or(ds.FilterQ, 0.7f), 0, sr);
        }

        protected override void RenderSample(float[] L, float[] R, int i, float env)
        {
            float s = Osc.Sin(p1) * g1 + Osc.Sin(p5) * g5 + Osc.Sin(p8) * g8;
            p1 += inc1; p5 += inc5; p8 += inc8;
            if (gSub > 0) { s += Osc.Sample(Wave.Triangle, pSub, incSub) * gSub; pSub += incSub; }
            s = filt.Process(s) * env;
            L[i] += s * panL; R[i] += s * panR;
        }
    }

    // ------------------------------------------------------------------ felt piano (samples)
    public sealed class PianoNote : Note
    {
        // Felt piano voicing from audio-engine.js feltPianoConfig.
        const float BodyHz = 240f, BodyDb = 3.2f, ShelfHz = 1850f, ShelfDb = -11.5f, Makeup = 1.55f, MechGain = 0.022f;

        readonly PianoSample sample, mech;
        readonly double rate, mechRate;
        readonly float makeup, mechLevel;
        readonly double mechStop;
        double pos, mechPos;
        Biquad bodyL, bodyR, shelfL, shelfR, mechLp;
        readonly float pLeft, pRight; // StereoPannerNode gains for stereo input
        readonly bool panLeftSide;

        public PianoNote(NoteParams p, PianoBank bank)
        {
            InitCommon(p, false);
            double tSustainEnd = p.Sustain, tReleaseEnd = tSustainEnd + p.Release;
            peak = Math.Max(0.0001f, p.PeakGain * 1.65f); // polyphony headroom is applied when the note starts
            Env.Begin(peak);
            Env.SetAt(tSustainEnd, peak);
            Env.ExpTo(0.0001f, tReleaseEnd);
            StopTime = tReleaseEnd + 0.15;

            int zoneMidi = p.Midi;
            sample = bank != null ? bank.FindClosest(p.Midi, out zoneMidi) : null;
            if (sample != null)
                rate = Math.Pow(2, (p.Midi - zoneMidi) / 12.0) * sample.SampleRate / p.SampleRate;
            float shelfCompDb = Math.Max(0, (-5f - Math.Min(0, ShelfDb)) * 0.36f);
            float shelfComp = (float)Math.Pow(10, Math.Min(5f, shelfCompDb) / 20f);
            float regLift = p.Midi >= 58 ? 1f + Math.Min(0.28f, (p.Midi - 58) * 0.008f) : 1f;
            makeup = Makeup * shelfComp * regLift;
            bodyL.Set(FilterType.Peaking, BodyHz, 0.85f, BodyDb, sr); bodyR = bodyL;
            shelfL.Set(FilterType.Highshelf, ShelfHz, 0.7f, ShelfDb, sr); shelfR = shelfL;

            mech = bank?.Mech(p.Midi < 48 ? "rel24" : (p.Midi < 68 ? "rel40" : "rel56"));
            if (mech != null)
            {
                mechRate = mech.SampleRate / (double)p.SampleRate;
                mechLevel = Math.Min(0.032f, MechGain * p.Velocity);
                mechStop = Math.Min(1.5, tReleaseEnd);
                mechLp.Set(FilterType.Lowpass, 1100f, 0.7f, 0, sr);
            }

            // Web Audio StereoPannerNode with a stereo input.
            float pan = Js.Clamp(p.Pan, -1, 1);
            panLeftSide = pan <= 0;
            double x = panLeftSide ? pan + 1 : pan;
            pLeft = (float)Math.Cos(x * Math.PI / 2);
            pRight = (float)Math.Sin(x * Math.PI / 2);
        }

        protected override void RenderSample(float[] L, float[] R, int i, float env)
        {
            float l = 0, r = 0;
            if (sample != null && pos < sample.Frames - 1)
            {
                sample.Read(pos, out l, out r);
                pos += rate;
                l = shelfL.Process(bodyL.Process(l)) * makeup;
                r = shelfR.Process(bodyR.Process(r)) * makeup;
            }
            if (mech != null && t < mechStop && mechPos < mech.Frames - 1)
            {
                mech.Read(mechPos, out float ml, out float mr);
                mechPos += mechRate;
                float m = mechLp.Process((ml + mr) * 0.5f) * mechLevel;
                l += m; r += m;
            }
            l *= env; r *= env;
            if (panLeftSide) { L[i] += l + r * pLeft; R[i] += r * pRight; }
            else { L[i] += l * pLeft; R[i] += r + l * pRight; }
        }
    }
}
