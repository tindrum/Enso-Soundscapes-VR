// Enso Soundscapes (Unity port) — shared helpers: random numbers, note names,
// the scale registry (built-in scales plus a user-chosen key/mode), and a small
// main-thread scheduler standing in for the web version's setTimeout calls.
using System;
using System.Collections.Generic;

namespace Enso
{
    public static class Rng
    {
        static readonly Random R = new Random();
        /// <summary>Uniform in [0, 1), like Math.random().</summary>
        public static float Next() => (float)R.NextDouble();
        public static int Range(int minInclusive, int maxExclusive) => R.Next(minInclusive, maxExclusive);
    }

    public static class Theory
    {
        public static string MidiToNoteName(int midi)
        {
            int pc = Js.Mod(midi, 12);
            int octave = (int)Math.Floor(midi / 12.0) - 1;
            return EnsoData.NoteNames[pc] + octave;
        }

        public static float MidiToFreq(float midi) => 440f * (float)Math.Pow(2.0, (midi - 69f) / 12.0);

        // Semitones from one note of the clock face to the next. All twelve go down one at a time, so pitch
        // rises counterclockwise. The notes of a key go up by fifths, so neighbors sound good together.
        const int Chromatic = 11, Fifths = 7;

        /// <summary>
        /// Notes laid out round a clock face, clockwise from 12 o'clock (0 = C .. 11 = B).
        /// All twelve are in order of pitch: C, B, Bb, A (3 o'clock), Ab, G, F# (6), F, E, Eb (9), D, Db.
        /// Given a scale, only its notes, in the order of the circle of fifths, starting at its tonic.
        /// </summary>
        public static int[] ClockNotes(ScaleDef inKey = null)
        {
            var notes = new List<int>();
            int step = inKey == null ? Chromatic : Fifths;
            for (int i = 0; i < 12; i++)
            {
                int fromTonic = i * step % 12;
                if (inKey == null) notes.Add(fromTonic);
                else if (Array.IndexOf(inKey.Intervals, fromTonic) >= 0) notes.Add(Js.Mod(inKey.RootMidi + fromTonic, 12));
            }
            return notes.ToArray();
        }

        /// <summary>The lowest MIDI note with this pitch class that is no lower than a given one.</summary>
        public static int AtOrAbove(int lowest, int pitchClass) => lowest + Js.Mod(pitchClass - lowest, 12);

        /// <summary>
        /// Where the octave splits on a clock face of notes that starts from a lowest MIDI note, as a part of
        /// a turn clockwise from 12 o'clock. In order of pitch, that is between the lowest note and the highest. In
        /// fifths they aren't neighbors, so it is the edge that the lowest note's region starts from.
        /// </summary>
        public static float ClockSplit(int[] notes, int lowest, bool fifths)
        {
            int at = 0;
            for (int i = 1; i < notes.Length; i++)
                if (AtOrAbove(lowest, notes[i]) < AtOrAbove(lowest, notes[at])) at = i;
            return (at + (fifths ? -0.5f : 0.5f)) / notes.Length;
        }

        /// <summary>
        /// Rolls a clock face of notes round by some regions, and returns its new lowest MIDI note. In order of
        /// pitch each region is a semitone, so a whole turn is an octave. In fifths, each step up is to the
        /// next region's note above this one, so a whole turn of a seven-note key is four octaves. It stops before the
        /// lowest note would leave its limits; steps (positive is up) becomes how far it got.
        /// </summary>
        public static int RollLowest(int[] notes, int lowest, bool fifths, int min, int max, ref int steps)
        {
            int at = 0, way = Math.Sign(steps), made = 0;
            if (fifths)
            {
                for (int i = 1; i < notes.Length; i++)
                    if (AtOrAbove(lowest, notes[i]) < AtOrAbove(lowest, notes[at])) at = i;
                lowest = AtOrAbove(lowest, notes[at]);
            }
            while (made != steps)
            {
                int next = lowest + way;
                if (fifths)
                {
                    at = Js.Mod(at + way, notes.Length);
                    next = way > 0 ? AtOrAbove(next, notes[at]) : next - Js.Mod(next - notes[at], 12);
                }
                if (next < min || next > max) break;
                lowest = next;
                made += way;
            }
            steps = made;
            return lowest;
        }

        /// <summary>Which of a clock face's equal regions a position is in, the first one centered on 12 o'clock.</summary>
        public static int ClockRegion(float right, float up, int count) =>
            Js.Mod((int)Math.Round(Math.Atan2(right, up) * count / (2 * Math.PI)), count);

        /// <summary>The same, but staying in the region you were in (-1 for none) until you are some way past its edge.</summary>
        public static int ClockRegion(float right, float up, int count, int from, float past)
        {
            if (from >= 0)
            {
                double off = Math.Atan2(right, up) * count / (2 * Math.PI) - from;
                off -= count * Math.Round(off / count);
                if (Math.Abs(off) < 0.5 + past) return from;
            }
            return ClockRegion(right, up, count);
        }

        /// <summary>The seven church modes offered by the key/mode picker.</summary>
        public static readonly string[] ModeNames = { "Ionian (Major)", "Dorian", "Phrygian", "Lydian", "Mixolydian", "Aeolian (Minor)", "Locrian" };
        public static readonly int[][] ModeIntervals =
        {
            new[] { 0, 2, 4, 5, 7, 9, 11 },
            new[] { 0, 2, 3, 5, 7, 9, 10 },
            new[] { 0, 1, 3, 5, 7, 8, 10 },
            new[] { 0, 2, 4, 6, 7, 9, 11 },
            new[] { 0, 2, 4, 5, 7, 9, 10 },
            new[] { 0, 2, 3, 5, 7, 8, 10 },
            new[] { 0, 1, 3, 5, 6, 8, 10 }
        };
        /// <summary>How each mode's parent major key relates in fifths (for key-signature labels).</summary>
        static readonly int[] ModeFifthsOffset = { 0, -2, -4, 1, -1, -3, -5 };
        static readonly int[] PcToFifths = { 0, -5, 2, -3, 4, -1, 6, 1, -4, 3, -2, 5 };

        public static int ModeIndexOf(int[] intervals)
        {
            for (int m = 0; m < ModeIntervals.Length; m++)
            {
                bool same = intervals.Length == 7;
                for (int i = 0; same && i < 7; i++) same = intervals[i] == ModeIntervals[m][i];
                if (same) return m;
            }
            return -1;
        }

        /// <summary>Key signature (sharps positive, flats negative) of a tonic + mode.</summary>
        public static int KeySignatureFifths(int tonicPc, int modeIndex)
        {
            int f = PcToFifths[Js.Mod(tonicPc, 12)] + ModeFifthsOffset[modeIndex];
            while (f > 6) f -= 12;
            while (f < -6) f += 12;
            return f;
        }

        public static string KeySignatureLabel(int fifths)
        {
            if (fifths == 0) return "no sharps or flats";
            return fifths > 0 ? fifths + "♯" : (-fifths) + "♭";
        }

        // ---- scale registry ----
        static readonly Dictionary<string, ScaleDef> scales = BuildScales();
        public const string CustomScaleId = "custom";

        static Dictionary<string, ScaleDef> BuildScales()
        {
            var d = new Dictionary<string, ScaleDef>();
            foreach (var kv in EnsoData.Scales) d[kv.Key] = kv.Value;
            return d;
        }

        public static ScaleDef GetScale(string id)
        {
            if (id != null && scales.TryGetValue(id, out var s)) return s;
            return scales["reflection_eb"];
        }

        public static bool HasScale(string id) => id != null && scales.ContainsKey(id);

        /// <summary>Create (or replace) the user's custom key/mode scale, keeping the given degree weights.</summary>
        public static ScaleDef SetCustomScale(int tonicPc, int modeIndex, float[] weights)
        {
            tonicPc = Js.Mod(tonicPc, 12);
            // Same register as the built-in scales: roots sit between MIDI 48 (C3) and 59 (B3).
            int root = 48 + tonicPc;
            string tonic = EnsoData.NoteNames[tonicPc];
            string mode = ModeNames[modeIndex];
            var sc = new ScaleDef
            {
                Id = CustomScaleId,
                Name = tonic + " " + mode,
                Album = "Custom key",
                Tonic = tonic,
                ModeName = mode,
                KeyLabel = tonic + " " + mode.Split(' ')[0],
                KeySigFifths = KeySignatureFifths(tonicPc, modeIndex),
                RootMidi = root,
                Intervals = (int[])ModeIntervals[modeIndex].Clone(),
                DefaultWeights = (float[])weights.Clone()
            };
            sc.ParentKeySignature = KeySignatureLabel(sc.KeySigFifths);
            scales[CustomScaleId] = sc;
            return sc;
        }
    }

    /// <summary>Runs callbacks after a delay on the main thread (the web version's setTimeout).</summary>
    public sealed class Scheduler
    {
        struct Item { public double Due; public Action Fn; public int Group; }
        readonly List<Item> items = new List<Item>();
        double now;

        public double Now => now;

        public void After(double seconds, Action fn, int group = 0)
        {
            items.Add(new Item { Due = now + Math.Max(0, seconds), Fn = fn, Group = group });
        }

        /// <summary>Drop every pending callback in a group (like clearTimeout on a list of timers).</summary>
        public void Cancel(int group)
        {
            items.RemoveAll(i => i.Group == group);
        }

        public void Advance(double dt)
        {
            now += dt;
            // Run due items in time order; callbacks may schedule more.
            for (int guard = 0; guard < 1000; guard++)
            {
                int best = -1;
                for (int i = 0; i < items.Count; i++)
                    if (items[i].Due <= now && (best < 0 || items[i].Due < items[best].Due)) best = i;
                if (best < 0) break;
                var fn = items[best].Fn;
                items.RemoveAt(best);
                fn();
            }
        }
    }
}
