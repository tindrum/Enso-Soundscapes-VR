// Enso Soundscapes (Unity port) — what a planet will bring when it reaches the start line, known ahead of time so
// that it can be shown: nothing (a bare planet), one note (a planet with a ring), or several (a moon for each).
//
// The dice are thrown when a planet sets off for its next round, and then kept. What they mean is worked out again whenever
// something they depend on changes, such as the song, its key or how often an instrument plays. So a planet
// always brings what the settings ask for at the moment it arrives, exactly as if the dice were thrown there.
using System;

namespace Enso
{
    /// <summary>One note that a planet will play.</summary>
    public struct PlannedNote
    {
        /// <summary>Which step of the piano's phrase it belongs to; 0 for the other instruments.</summary>
        public int Step;
        /// <summary>Its place in the scale, the octave it is written in, and the octaves that chance adds.</summary>
        public int Degree, Octave, Shift;
        /// <summary>Seconds after the planet reaches the start line.</summary>
        public float Delay;
        /// <summary>The note as things are now. An instrument sometimes moves a whole turn up or down by octaves at the last moment, and that isn't in here.</summary>
        public int Midi;
    }

    /// <summary>Everything that one planet will play. It never changes; a planet gets another one instead.</summary>
    public sealed class TurnPlan
    {
        public static readonly TurnPlan Rest = new TurnPlan();
        /// <summary>In the order they sound. None for a rest.</summary>
        public PlannedNote[] Notes = Array.Empty<PlannedNote>();
        /// <summary>What it is made from: a phrase on the piano, or a chord. Both are null for a single note.</summary>
        public PhraseStep[] Steps;
        public ChordDef Chord;
        /// <summary>What became of the piano's phrase, as PhraseEngine.LastPhraseOutcome.</summary>
        public string Outcome;

        /// <summary>It sounds the same notes in the same order, though perhaps faster or slower.</summary>
        public bool SameNotes(TurnPlan other)
        {
            if (other.Notes.Length != Notes.Length) return false;
            for (int i = 0; i < Notes.Length; i++)
                if (other.Notes[i].Midi != Notes[i].Midi || other.Notes[i].Step != Notes[i].Step) return false;
            return true;
        }
    }

    /// <summary>The dice that a planet carries, and what they mean now.</summary>
    public sealed class Turn
    {
        public readonly float Roll = Rng.Next();
        public readonly int Seed = Rng.Range(1, int.MaxValue);
        /// <summary>The instrument gets to play. A phrase can still turn out to be all rests.</summary>
        public bool Passes;
        public TurnPlan Plan = TurnPlan.Rest;
        internal TurnInputs Made;
    }

    /// <summary>Everything that decides what the dice mean. As long as it stays the same, so does the plan.</summary>
    internal struct TurnInputs : IEquatable<TurnInputs>
    {
        public bool Passes;
        public object Preset, Kind, Scale, Circadian, Chord;
        /// <summary>Which chord of the progression, or whether this is the piano's first phrase.</summary>
        public int Step;
        public int Length, Octave, Blend;
        public float Speed, Variation, Skip, Gate, Completion;

        public bool Equals(TurnInputs o) =>
            Passes == o.Passes && ReferenceEquals(Preset, o.Preset) && ReferenceEquals(Kind, o.Kind) && ReferenceEquals(Scale, o.Scale) &&
            ReferenceEquals(Circadian, o.Circadian) && ReferenceEquals(Chord, o.Chord) && Step == o.Step && Length == o.Length &&
            Octave == o.Octave && Blend == o.Blend && Speed == o.Speed && Variation == o.Variation && Skip == o.Skip && Gate == o.Gate && Completion == o.Completion;
        public override bool Equals(object o) => o is TurnInputs t && Equals(t);
        public override int GetHashCode() => Step;
    }

    /// <summary>Dice that fall the same way every time they start from the same seed (xorshift).</summary>
    public struct Dice
    {
        uint state;
        public Dice(int seed)
        {
            state = (uint)seed * 2654435769u;
            if (state == 0) state = 1;
            Next(); Next();
        }
        /// <summary>Uniform in [0, 1).</summary>
        public float Next()
        {
            state ^= state << 13; state ^= state >> 17; state ^= state << 5;
            return (state >> 8) * (1f / 16777216f);
        }
    }
}
