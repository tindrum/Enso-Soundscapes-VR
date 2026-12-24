// Enso Soundscapes (Unity port) — Salamander Grand Piano sample zones.
// Port of js/piano-sampler.js: 30 zones three semitones apart (A0..C8, the
// "v1" soft layer), each note uses the nearest zone pitched by playback rate,
// plus the key-release "mechanical" noises. Samples are stored as 16-bit to
// keep memory down (~80 MB for the full set instead of ~165 MB as floats).
using System;
using System.Collections.Generic;

namespace Enso.Audio
{
    public sealed class PianoSample
    {
        readonly short[] data; // interleaved stereo
        public readonly int Frames, SampleRate;
        readonly float scale;

        /// <param name="interleaved">Samples as Unity's AudioClip.GetData returns them.</param>
        /// <param name="normalizeForMidi">Zone MIDI note to normalize like the web version, or -1 for none.</param>
        public PianoSample(float[] interleaved, int channels, int sampleRate, int normalizeForMidi)
        {
            SampleRate = sampleRate;
            Frames = interleaved.Length / Math.Max(1, channels);
            data = new short[Frames * 2];
            float peak = 0;
            for (int i = 0; i < interleaved.Length; i++) { float a = Math.Abs(interleaved[i]); if (a > peak) peak = a; }
            for (int f = 0; f < Frames; f++)
            {
                float l = interleaved[f * channels];
                float r = channels > 1 ? interleaved[f * channels + 1] : l;
                data[f * 2] = (short)(Js.Clamp(l, -1, 1) * 32767);
                data[f * 2 + 1] = (short)(Js.Clamp(r, -1, 1) * 32767);
            }
            float gain = 1f;
            if (normalizeForMidi >= 0 && peak > 0.0001f)
            {
                float target = normalizeForMidi <= 72 ? 0.82f : Math.Max(0.68f, 0.82f - ((normalizeForMidi - 72) / 36f) * 0.14f);
                gain = Math.Min(28f, Math.Max(1f, target / peak));
            }
            scale = gain / 32767f;
        }

        public void Read(double pos, out float l, out float r)
        {
            int i = (int)pos;
            float f = (float)(pos - i);
            int a = i * 2, b = a + 2;
            l = (data[a] + (data[b] - data[a]) * f) * scale;
            r = (data[a + 1] + (data[b + 1] - data[a + 1]) * f) * scale;
        }

        /// <summary>The web version's stand-in tone, used until the real samples have loaded.</summary>
        public static PianoSample MakeFallback(int midi, int sampleRate)
        {
            int len = (int)(sampleRate * 4.0);
            var buf = new float[len * 2];
            double freq = 440 * Math.Pow(2, (midi - 69) / 12.0);
            for (int i = 0; i < len; i++)
            {
                double t = i / (double)sampleRate;
                double env = Math.Exp(-t * 1.4) * (1 - Math.Exp(-t * 120));
                double thump = Math.Exp(-t * 48) * Math.Sin(2 * Math.PI * 115 * t) * 0.18;
                double sig = (Math.Sin(2 * Math.PI * freq * t) +
                              0.32 * Math.Sin(2 * Math.PI * freq * 2.0006 * t) * Math.Exp(-t * 2.2) +
                              0.12 * Math.Sin(2 * Math.PI * freq * 3.0018 * t) * Math.Exp(-t * 3.8)) * env + thump;
                buf[i * 2] = buf[i * 2 + 1] = (float)(sig * 0.5);
            }
            return new PianoSample(buf, 2, sampleRate, midi);
        }
    }

    public sealed class PianoBank
    {
        public struct Zone { public int Midi; public string Prefix; }

        /// <summary>The 30 Salamander zones (file names like "C4v1").</summary>
        public static readonly Zone[] Zones = BuildZones();
        public static readonly string[] MechNames = { "rel24", "rel40", "rel56", "pedalD1" };

        static Zone[] BuildZones()
        {
            string[] names = { "A0", "C1", "Ds1", "Fs1", "A1", "C2", "Ds2", "Fs2", "A2", "C3", "Ds3", "Fs3", "A3", "C4", "Ds4", "Fs4",
                               "A4", "C5", "Ds5", "Fs5", "A5", "C6", "Ds6", "Fs6", "A6", "C7", "Ds7", "Fs7", "A7", "C8" };
            var z = new Zone[names.Length];
            for (int i = 0; i < names.Length; i++) z[i] = new Zone { Midi = 21 + i * 3, Prefix = names[i] };
            return z;
        }

        // Copy-on-write so the audio thread can read while samples are still loading.
        volatile int[] zoneMidis = new int[0];
        volatile PianoSample[] zoneSamples = new PianoSample[0];
        readonly Dictionary<string, PianoSample> mech = new Dictionary<string, PianoSample>();
        readonly object gate = new object();
        readonly PianoSample fallback;

        public int LoadedZones => zoneMidis.Length;

        public PianoBank(int outputSampleRate)
        {
            fallback = PianoSample.MakeFallback(60, outputSampleRate);
        }

        public void AddZone(int midi, PianoSample s)
        {
            lock (gate)
            {
                var m = new List<int>(zoneMidis);
                var ss = new List<PianoSample>(zoneSamples);
                m.Add(midi); ss.Add(s);
                zoneMidis = m.ToArray();
                zoneSamples = ss.ToArray();
            }
        }

        public void AddMech(string name, PianoSample s)
        {
            lock (gate) mech[name] = s;
        }

        public PianoSample FindClosest(int midi, out int zoneMidi)
        {
            var m = zoneMidis;
            var s = zoneSamples;
            if (m.Length == 0 || s.Length != m.Length) { zoneMidi = 60; return fallback; }
            int best = 0, bestDist = int.MaxValue;
            for (int i = 0; i < m.Length; i++)
            {
                int d = Math.Abs(midi - m[i]);
                if (d < bestDist) { bestDist = d; best = i; }
            }
            zoneMidi = m[best];
            return s[best];
        }

        public PianoSample Mech(string name)
        {
            lock (gate)
            {
                if (mech.TryGetValue(name, out var s)) return s;
                return mech.TryGetValue("pedalD1", out var p) ? p : null;
            }
        }
    }
}
