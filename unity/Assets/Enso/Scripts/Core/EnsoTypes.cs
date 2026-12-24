// Enso Soundscapes (Unity port) — data types for the generative system.
// The values themselves live in EnsoData.cs, generated from the web version's
// presets.js, phrase-engine.js and track-styles.js so the two stay identical.
//
// A float.NaN in the data means "not set in the original"; Js.Or / Js.Nz below
// reproduce JavaScript's `x || fallback` and `x ?? fallback` so defaults match.
using System;
using System.Collections.Generic;

namespace Enso
{
    public enum Wave { Sine, Triangle, Sawtooth, Square }

    public static class Js
    {
        /// <summary>JavaScript `v || d`: falls back when v is missing (NaN) or 0.</summary>
        public static float Or(float v, float d) => (float.IsNaN(v) || v == 0f) ? d : v;
        /// <summary>JavaScript `v ?? d`: falls back only when v is missing (NaN).</summary>
        public static float Nz(float v, float d) => float.IsNaN(v) ? d : v;
        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : (v > hi ? hi : v);
        public static int Mod(int a, int m) => ((a % m) + m) % m;
    }

    public sealed class ScaleDef
    {
        public string Id, Name, Album, Tonic, ModeName, KeyLabel, ParentKeySignature;
        public int KeySigFifths, RootMidi;
        public int[] Intervals;
        public float[] DefaultWeights;

        public ScaleDef Clone() => (ScaleDef)MemberwiseClone();
    }

    public sealed class VoiceDef
    {
        public string Id, Name, Role, Hue;
        public int OctaveOffset, DefaultOctave;
        public float DefaultPrimeCycle, DefaultProb, DefaultGain, DefaultCutoff, DefaultResonance,
            DefaultReverb, DefaultDelay, PanSpread, DefaultRelease,
            DefaultOctaveShiftProb, DefaultNoteOctaveShiftProb, DefaultChordOctaveShiftProb;
    }

    public sealed class CircadianDef
    {
        public string Id, Name;
        public bool AutoOctave; // "auto" mode picks one of the others by local time
        public int OctaveBias;
        public float CutoffMultiplier, DensityOffset, AttackMultiplier, ReleaseMultiplier, ShimmerBoost;
    }

    public sealed class GlobalParams
    {
        public float Attack, Release, Sustain, Cutoff, Resonance, FilterDrift,
            ReverbMix, ReverbDecay, ReverbShimmer, ReverbDamping,
            DelayMix, DelayTime, DelayFeedback, DelayWow, MasterVolume, PianoCrossfade;
        public bool MasterFilterEnabled;
        public string EnvelopeMode, FilterType;
    }

    public sealed class ProbabilityParams
    {
        public int ActiveVoiceCount;
        public float RotationSpeed, GlobalProb, DensityBias, MutationRate, TimeStretch;
        public string[] VoiceOrder;
        public float[] DegreeWeights;
    }

    public sealed class PresetVoice
    {
        public float Prob, Cycle, Gain, Release, OctaveShiftProb;
        public int Octave;
        public bool Muted;
    }

    public sealed class PhraseParams
    {
        public float ChordProgCycle, ChordProgGate, PhraseCompletionGate, PhraseGateProb, PhraseLoopCycle,
            PhraseNoteGate, PhraseSkipChance, PhraseVariationChance, NoteOctaveShiftChance, ChordOctaveShiftChance;
    }

    public sealed class PresetDef
    {
        public string Id, Name, Album, Hue, Summary, ScaleId, KeyLabel, PianoPhraseType, PianoPhraseName,
            ChordProgInstrument, Circadian;
        public float NoteOctaveShiftChance, ChordOctaveShiftChance;
        public GlobalParams Global;
        public ProbabilityParams Probability;
        public Dictionary<string, PresetVoice> Voices;
        public PhraseParams PhraseParams; // null when the preset has none
    }

    public sealed class PhraseStep
    {
        public int[] Degrees, Octaves;
        public float DelayMs, Vel, RollMs; // RollMs NaN = default 35 ms
        public string Label;
    }

    public sealed class PhraseDef
    {
        public string Name, TypeLabel, Description;
        public PhraseStep[] Primary, Variant;
    }

    public sealed class ChordDef
    {
        public string Numeral, Name;
        public int[] Degrees, Octaves;
    }

    public sealed class LengthLfo
    {
        public bool Enabled;
        public float PeriodSec, MinRatio, MaxRatio;
    }

    public sealed class TrackPattern
    {
        public string PresetId, ScaleId, KeyLabel, DefaultPianoPhraseType, DefaultChordProgInstrument,
            MelodicFallbackType, AltChordInstrument;
        public LengthLfo PhraseLengthLfo; // null = no phrase-length LFO
        public float DefaultVariationChance, DefaultSkipChance, DefaultNoteGate, DefaultCompletionGate,
            DefaultNoteOctaveShiftChance, DefaultChordOctaveShiftChance;
        public ChordDef[] TrackChords;
        public Dictionary<string, PhraseDef> Phrases;
    }

    public sealed class PadSynth
    {
        public Wave Wave1, Wave2;
        public float DetuneCents, OscGain, SubGain, FifthGain, LydianSharp11Gain, FilterMult, FilterQ,
            GlideRatio, GlideDurationSec;
    }

    public sealed class BellSynth
    {
        public float Mod1Ratio, Mod1Index, Mod2Ratio, Mod2Index, AttackBloomSec, CarrierGain;
    }

    public sealed class ChoirPartial
    {
        public Wave Type;
        public float R, Det, G;
    }

    public sealed class ChoirSynth
    {
        public ChoirPartial[] Partials;
        public float FilterMult, FilterQ, VibratoHz, VibratoCents;
    }

    public sealed class TapeSynth
    {
        public float TriGain, SawGain, SquareGain, WowHz, WowCents, FlutterHz, FlutterCents, FilterHz, FilterQ,
            GlideRatio, GlideDurationSec;
    }

    public sealed class DroneSynth
    {
        public float RootGain, FifthGain, OctaveGain, SubOctaveGain, FilterMult, FilterQ;
    }

    public sealed class TrackStyle
    {
        public string Id, Name;
        public Dictionary<string, float> VoiceTrim;
        public PadSynth Pad;
        public BellSynth Bell;
        public ChoirSynth Choir;
        public TapeSynth Tape;
        public DroneSynth Drone;
        public float ShimmerBaseOctaveGain;
        public Dictionary<string, float> StereoFixedPans; // null = random pans
    }
}
