// Enso Soundscapes (Unity port) — piano phrases, per-track key locking and the
// single-instrument chord progression engine. Port of js/phrase-engine.js
// (the logic only; the web version's on-page phrase display is left out).
using System;
using System.Collections.Generic;

namespace Enso
{
    public sealed class CurrentChord
    {
        public string Numeral, Name, VoiceId;
        public int[] Notes, Degrees;
    }

    public sealed class PhraseEngine
    {
        const int TimerGroup = 1;

        public string ActivePresetId = "thursday", ScaleId = "thursday_g";
        public string PianoPhraseType = "longer_pattern", ChordProgInstrument = "choir";
        public int PianoCycleCount, ChordStepIndex;
        public CurrentChord CurrentChord;
        public float PhraseVariationChance = 0.55f, PhraseSkipChance = 0.15f, PhraseNoteGate = 0.22f, PhraseCompletionGate = 0.18f;
        public float NoteOctaveShiftChance = 0.03f, ChordOctaveShiftChance = 0.10f;
        public string LastPhraseOutcome = "full_phrase";

        public ProbabilityEngine Prob;
        public AutoCycler Cycler;
        public Scheduler Timers;

        TrackPattern Pattern => EnsoData.Patterns.TryGetValue(ActivePresetId, out var p) ? p : EnsoData.Patterns["reflection"];

        // ---------- key locking ----------

        public ScaleDef GetScale(string scaleId = null) => Theory.GetScale(scaleId ?? ScaleId);

        public int[] GetAllowedPitchClasses(string scaleId = null)
        {
            var sc = GetScale(scaleId);
            var pcs = new int[sc.Intervals.Length];
            for (int i = 0; i < pcs.Length; i++) pcs[i] = Js.Mod(sc.RootMidi + sc.Intervals[i], 12);
            return pcs;
        }

        static bool Contains(int[] a, int v) { foreach (var x in a) if (x == v) return true; return false; }

        public int QuantizeMidiToKey(int midi, string scaleId = null)
        {
            var allowed = GetAllowedPitchClasses(scaleId);
            if (Contains(allowed, Js.Mod(midi, 12))) return Math.Max(0, Math.Min(127, midi));
            int best = midi, minDiff = int.MaxValue;
            for (int delta = -2; delta <= 2; delta++)
            {
                if (delta == 0) continue;
                int cand = midi + delta;
                if (Contains(allowed, Js.Mod(cand, 12)) && Math.Abs(delta) < minDiff) { minDiff = Math.Abs(delta); best = cand; }
            }
            return Math.Max(0, Math.Min(127, best));
        }

        public int DegreeToMidi(int degreeIndex, int octaveOffset, string scaleId = null)
        {
            var sc = GetScale(scaleId);
            int len = sc.Intervals.Length;
            int oct = (int)Math.Floor(degreeIndex / (double)len) + octaveOffset;
            int idx = Js.Mod(degreeIndex, len);
            int raw = Math.Max(0, Math.Min(127, sc.RootMidi + oct * 12 + sc.Intervals[idx]));
            int q = QuantizeMidiToKey(raw, scaleId);
            return (Cycler != null && Cycler.IsTransitioning) ? Cycler.SnapMidiToSharedModalPivot(q) : q;
        }

        public int GetDiatonicFifthMidi(int midi)
        {
            int q = QuantizeMidiToKey(midi);
            var sc = GetScale();
            int rel = Js.Mod(Js.Mod(q, 12) - Js.Mod(sc.RootMidi, 12), 12);
            int degIdx = Array.IndexOf(sc.Intervals, rel);
            if (degIdx == -1) degIdx = 0;
            int octOfMidi = (int)Math.Floor((q - sc.RootMidi) / 12.0);
            return DegreeToMidi(degIdx + 4, octOfMidi);
        }

        // ---------- track ----------

        public void SetPreset(string presetId)
        {
            ActivePresetId = presetId;
            var pat = Pattern;
            ScaleId = pat.ScaleId;
            PianoPhraseType = pat.DefaultPianoPhraseType;
            ChordProgInstrument = pat.DefaultChordProgInstrument;
            PianoCycleCount = 0;
            ChordStepIndex = 0;
            LastPhraseOutcome = "full_phrase";
            ClearPhraseTimers();
            PhraseVariationChance = pat.DefaultVariationChance;
            PhraseSkipChance = pat.DefaultSkipChance;
            PhraseNoteGate = pat.DefaultNoteGate;
            PhraseCompletionGate = pat.DefaultCompletionGate;
            NoteOctaveShiftChance = Js.Nz(pat.DefaultNoteOctaveShiftChance, 0.03f);
            ChordOctaveShiftChance = Js.Nz(pat.DefaultChordOctaveShiftChance, 0.10f);
        }

        public void ApplyPhraseParams(PhraseParams pp)
        {
            if (pp == null) return;
            PhraseCompletionGate = pp.PhraseCompletionGate;
            PhraseNoteGate = pp.PhraseNoteGate;
            PhraseSkipChance = pp.PhraseSkipChance;
            PhraseVariationChance = pp.PhraseVariationChance;
            NoteOctaveShiftChance = pp.NoteOctaveShiftChance;
            ChordOctaveShiftChance = pp.ChordOctaveShiftChance;
        }

        /// <summary>Drops the notes that the piano's phrase still has to come.</summary>
        public void ClearPhraseTimers() { Timers?.Cancel(TimerGroup); PhrasesCut++; }
        /// <summary>Counts how often that happened. A phrase that is still playing when this goes up is over.</summary>
        public int PhrasesCut { get; private set; }

        static int RollOctaveShift(ref Dice dice, float prob)
        {
            float p = Js.Clamp(prob, 0, 1);
            if (p <= 0) return 0;
            if (dice.Next() < p) return dice.Next() < 0.5f ? 1 : -1;
            return 0;
        }

        PhraseDef GetActivePianoPhrase()
        {
            var pat = Pattern;
            return pat.Phrases.TryGetValue(PianoPhraseType, out var ph) ? ph : pat.Phrases["chord_progression"];
        }

        /// <summary>Phrase-length LFO (Sunlit Atrium): phrases shorten and lengthen over a slow cycle.</summary>
        int CurtailedLength(int totalSteps, float secondsAhead, out bool enabled)
        {
            var cfg = Pattern.PhraseLengthLfo;
            enabled = cfg != null && cfg.Enabled;
            if (!enabled) return totalSteps;
            float elapsed = Prob != null && Prob.ListenedSeconds > 0 ? Prob.ListenedSeconds + secondsAhead : secondsAhead;
            float period = cfg.PeriodSec > 0 ? cfg.PeriodSec : 180f;
            float phase = (((elapsed % period) + period) % period) / period;
            float wave = 0.5f * (1f + (float)Math.Cos(2 * Math.PI * phase));
            float lengthRatio = cfg.MinRatio + (cfg.MaxRatio - cfg.MinRatio) * wave;
            int minSteps = Math.Min(totalSteps, Math.Max(1, (int)Math.Round(totalSteps * cfg.MinRatio)));
            return Math.Max(minSteps, Math.Min(totalSteps, (int)Math.Round(totalSteps * lengthRatio)));
        }

        public void OnPhraseGateRest() => LastPhraseOutcome = "skipped_whole_phrase";

        // ---------- what a turn will play ----------

        /// <summary>
        /// Works out what this turn's dice mean, unless that is still the same as before. playsBefore: how many turns of the same voice will play
        /// before it. secondsAhead: how long until it comes. forceFull: a whole phrase, without leaving anything out.
        /// </summary>
        public void Plan(Turn turn, VoiceState voice, CircadianDef circadian, int playsBefore, float secondsAhead, bool forceFull)
        {
            var from = new TurnInputs { Passes = turn.Passes };
            bool piano = voice.Id == "piano", chord = !piano && voice.Id == ChordProgInstrument;
            if (turn.Passes)
            {
                from.Preset = ActivePresetId;
                from.Scale = GetScale();
                from.Circadian = circadian;
                from.Octave = voice.OctaveOffset;
                from.Gate = PhraseNoteGate;
                if (Cycler != null && Cycler.IsTransitioning) from.Blend = 1 + (int)(Cycler.BlendProgress * 10);
                if (piano)
                {
                    from.Kind = PianoPhraseType;
                    from.Step = PianoCycleCount + playsBefore == 0 ? 0 : 1;
                    from.Length = CurtailedLength(1000, secondsAhead, out _) / 10; // in hundredths, to notice when it moves
                    from.Speed = Prob != null && Prob.RotationSpeed != 0 ? Prob.RotationSpeed : 1f;
                    from.Variation = PhraseVariationChance;
                    from.Skip = PhraseSkipChance;
                    from.Completion = PhraseCompletionGate;
                }
                else if (chord)
                {
                    from.Kind = ChordProgInstrument;
                    from.Step = (ChordStepIndex + playsBefore) % Pattern.TrackChords.Length;
                }
                else from.Chord = CurrentChord;
            }
            if (from.Equals(turn.Made) && !forceFull) return;
            turn.Made = from;
            if (!turn.Passes) turn.Plan = TurnPlan.Rest;
            else if (piano) turn.Plan = PlanPianoPhrase(new Dice(turn.Seed), voice, circadian, from.Step == 0, secondsAhead, forceFull);
            else if (chord) turn.Plan = PlanChord(new Dice(turn.Seed), voice, circadian, from.Step);
            else
            {
                int midi = SelectKeyLockedSinglePitch(voice, circadian, Prob, 0, new Dice(turn.Seed));
                turn.Plan = new TurnPlan { Notes = new[] { new PlannedNote { Midi = midi } } };
            }
        }

        /// <summary>The MIDI note of a planned one, when the whole turn is moved by some octaves.</summary>
        int MidiOf(in PlannedNote n, VoiceState voice, CircadianDef circadian, int roundShift)
        {
            int net = Math.Max(-1, Math.Max(-1, roundShift) + (circadian != null ? circadian.OctaveBias : 0) + n.Shift);
            return DegreeToMidi(n.Degree, n.Octave + (voice != null ? voice.OctaveOffset : 0) + net);
        }

        // ---------- piano phrases ----------

        TurnPlan PlanPianoPhrase(Dice dice, VoiceState voice, CircadianDef circadian, bool first, float secondsAhead, bool forceFull)
        {
            var phrase = GetActivePianoPhrase();
            bool isPrimary = first || dice.Next() < 0.5f;
            var steps = isPrimary ? phrase.Primary : (phrase.Variant ?? phrase.Primary);
            float speed = Prob != null && Prob.RotationSpeed != 0 ? Prob.RotationSpeed : 1f;

            int lfoLen = CurtailedLength(steps.Length, secondsAhead, out bool lfoEnabled);
            bool applyLfo = lfoEnabled && !forceFull && !first;
            int lfoCutoff = applyLfo ? lfoLen : steps.Length;
            var state = new string[steps.Length];
            for (int i = 0; i < steps.Length; i++) state[i] = i < lfoCutoff ? "play" : "truncated";
            string outcome = lfoCutoff < steps.Length ? "lfo_curtailed" : "full_phrase";

            // On generative cycles, maybe vary the phrase: skip it, play only its start, or omit notes.
            bool shouldRoll = !forceFull && !first;
            if (shouldRoll && lfoCutoff >= 2 && dice.Next() < PhraseVariationChance)
            {
                float wSkip = Math.Max(0, PhraseSkipChance), wOmit = Math.Max(0, PhraseNoteGate), wStart = Math.Max(0, PhraseCompletionGate);
                float wSum = wSkip + wOmit + wStart;
                if (wSum <= 0.0001f) { wSkip = 1; wOmit = 1; wStart = 1; wSum = 3; }
                float pick = dice.Next() * wSum;
                if (pick < wSkip)
                {
                    outcome = "skipped_whole_phrase";
                    for (int i = 0; i < steps.Length; i++) state[i] = "skipped";
                }
                else if (pick < wSkip + wStart && lfoCutoff >= 3)
                {
                    int minDice = Math.Min(2, lfoCutoff);
                    int maxDice = Math.Max(minDice, lfoCutoff - 1);
                    int cutoff = minDice + (int)Math.Floor(dice.Next() * (maxDice - minDice + 1));
                    outcome = "start_only";
                    for (int i = cutoff; i < steps.Length; i++) state[i] = "truncated";
                }
                else
                {
                    outcome = "notes_omitted";
                    int maxToOmit = lfoCutoff >= 6 ? (1 + (int)Math.Floor(dice.Next() * 2)) : 1;
                    var candidates = new List<int>();
                    for (int i = 1; i < lfoCutoff; i++) candidates.Add(i);
                    for (int k = 0; k < maxToOmit && candidates.Count > 0 && (lfoCutoff - (k + 1)) >= 2; k++)
                    {
                        int c = (int)Math.Floor(dice.Next() * candidates.Count);
                        state[candidates[c]] = "omitted";
                        candidates.RemoveAt(c);
                    }
                }
            }

            float noteProb = voice != null ? voice.NoteOctaveShiftProb : NoteOctaveShiftChance;
            float chordProb = voice != null ? voice.ChordOctaveShiftProb : ChordOctaveShiftChance;
            var notes = new List<PlannedNote>();
            for (int sIdx = 0; sIdx < steps.Length; sIdx++)
            {
                var step = steps[sIdx];
                var degrees = step.Degrees ?? new[] { 0 };
                bool isChordStep = degrees.Length > 1 || PianoPhraseType == "chord_progression";
                int chordShift = isChordStep ? RollOctaveShift(ref dice, chordProb) : 0;
                float start = step.DelayMs / 1000f / Math.Max(0.2f, speed);
                for (int d = 0; d < degrees.Length; d++)
                {
                    var note = new PlannedNote
                    {
                        Step = sIdx, Degree = degrees[d], Octave = step.Octaves != null && d < step.Octaves.Length ? step.Octaves[d] : 0,
                        Shift = chordShift + RollOctaveShift(ref dice, noteProb), Delay = start + d * RollSeconds(step)
                    };
                    if (state[sIdx] != "play") continue;
                    note.Midi = MidiOf(note, voice, circadian, 0);
                    notes.Add(note);
                }
            }
            return new TurnPlan { Notes = notes.ToArray(), Steps = steps, Outcome = outcome };
        }

        static float RollSeconds(PhraseStep step) => Js.Or(step.RollMs, 35f) / 1000f;

        /// <summary>Plays the phrase, instead of what is left of the one before. Returns the name of its first note.</summary>
        public string PlayPianoPhrase(TurnPlan plan, VoiceState voice, CircadianDef circadian, int roundOctaveShift)
        {
            ClearPhraseTimers();
            PianoCycleCount++;
            LastPhraseOutcome = plan.Outcome;
            string firstName = "—";
            for (int i = 0; i < plan.Notes.Length;)
            {
                int from = i, sIdx = plan.Notes[i].Step;
                while (i < plan.Notes.Length && plan.Notes[i].Step == sIdx) i++;
                var midis = new int[i - from];
                for (int d = 0; d < midis.Length; d++) midis[d] = MidiOf(plan.Notes[from + d], voice, circadian, roundOctaveShift);
                if (from == 0) firstName = Theory.MidiToNoteName(midis[0]);
                var step = plan.Steps[sIdx];
                Action fire = () => FirePianoStep(voice, step, midis);
                if (plan.Notes[from].Delay <= 0.005f) fire();
                else Timers?.After(plan.Notes[from].Delay, fire, TimerGroup);
            }
            return firstName;
        }

        void FirePianoStep(VoiceState voice, PhraseStep step, int[] midis)
        {
            float chordScale = midis.Length > 1 ? 1f / (float)Math.Pow(midis.Length, 0.16) : 1f;
            float vel = Math.Min(1f, Js.Or(step.Vel, 0.76f) * 1.15f * chordScale);
            float pan = (Rng.Next() * 2 - 1) * 0.40f;
            var pv = voice ?? Prob?.Voice("piano");
            float gain = pv != null ? pv.Gain : 2.0f;
            float roll = RollSeconds(step);
            for (int i = 0; i < midis.Length; i++)
                Prob.PlayNote("piano", midis[i], vel, pan, gain, i * roll);
        }

        // ---------- chord progressions on another instrument ----------

        /// <summary>Seconds from each note of a chord to the next.</summary>
        const float ChordRoll = 0.028f;

        TurnPlan PlanChord(Dice dice, VoiceState voice, CircadianDef circadian, int index)
        {
            var chord = Pattern.TrackChords[index];
            var degrees = new List<int>(chord.Degrees);
            var octaves = new List<int>(chord.Octaves);
            if (degrees.Count >= 4 && dice.Next() < PhraseNoteGate)
            {
                int omit = 1 + (int)Math.Floor(dice.Next() * (degrees.Count - 2));
                degrees.RemoveAt(omit);
                octaves.RemoveAt(omit);
            }

            int chordShift = RollOctaveShift(ref dice, voice.ChordOctaveShiftProb);
            var notes = new PlannedNote[degrees.Count];
            for (int i = 0; i < notes.Length; i++)
            {
                notes[i] = new PlannedNote
                {
                    Degree = degrees[i], Octave = i < octaves.Count ? octaves[i] : 0,
                    Shift = chordShift + RollOctaveShift(ref dice, voice.NoteOctaveShiftProb), Delay = i * ChordRoll
                };
                notes[i].Midi = MidiOf(notes[i], voice, circadian, 0);
            }
            return new TurnPlan { Notes = notes, Chord = chord };
        }

        /// <summary>Plays the chord and moves the progression on. Returns its name.</summary>
        public string PlayChord(TurnPlan plan, VoiceState voice, CircadianDef circadian, int roundOctaveShift)
        {
            var chord = plan.Chord;
            ChordStepIndex = (ChordStepIndex + 1) % Pattern.TrackChords.Length;
            var midiNotes = new int[plan.Notes.Length];
            for (int i = 0; i < midiNotes.Length; i++) midiNotes[i] = MidiOf(plan.Notes[i], voice, circadian, roundOctaveShift);

            const float vel = 0.65f;
            float pan = (Rng.Next() * 2 - 1) * 0.35f;
            for (int i = 0; i < midiNotes.Length; i++)
                Prob.PlayNote(voice.Id, midiNotes[i], vel * 0.85f, pan, voice.Gain * 0.68f, i * ChordRoll);

            CurrentChord = new CurrentChord { Numeral = chord.Numeral, Name = chord.Name, Notes = midiNotes, Degrees = chord.Degrees, VoiceId = voice.Id };
            return chord.Name;
        }

        // ---------- single notes ----------

        public int SelectKeyLockedSinglePitch(VoiceState voice, CircadianDef circadian, ProbabilityEngine prob, int roundOctaveShift, Dice dice)
        {
            if (Cycler != null && Cycler.IsTransitioning)
            {
                int blended = Cycler.SelectBlendedSinglePitch(this, voice, circadian, prob, roundOctaveShift, dice);
                if (blended >= 0) return blended;
            }
            var sc = GetScale();
            var ivs = sc.Intervals;
            var baseW = prob != null && prob.DegreeWeights != null && prob.DegreeWeights.Length == ivs.Length
                ? prob.DegreeWeights : sc.DefaultWeights;

            var weights = new float[ivs.Length];
            float sum = 0;
            for (int i = 0; i < ivs.Length; i++)
            {
                float w = Js.Or(baseW[i], 0.5f);
                if (CurrentChord != null && CurrentChord.Degrees != null && Array.IndexOf(CurrentChord.Degrees, i) >= 0) w *= 1.35f;
                weights[i] = Math.Max(0.01f, w);
                sum += weights[i];
            }
            float target = dice.Next() * sum;
            int chosen = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                target -= weights[i];
                if (target <= 0) { chosen = i; break; }
            }

            int vOct = voice != null ? voice.OctaveOffset : 0;
            int cOct = circadian != null ? circadian.OctaveBias : 0;
            int roundShift = Math.Max(-1, roundOctaveShift);
            return DegreeToMidi(chosen, vOct + Math.Max(-1, cOct + roundShift));
        }
    }
}
