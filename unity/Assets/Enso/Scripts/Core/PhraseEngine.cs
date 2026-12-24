// Enso Soundscapes (Unity port) — piano phrases, per-track key locking and the
// single-instrument chord progression engine. Port of js/phrase-engine.js
// (the logic only; the web version's on-page phrase display is left out).
using System;
using System.Collections.Generic;

namespace Enso
{
    public struct PhraseResult
    {
        public int FirstMidi;
        public string FirstNoteName, PhraseName, Outcome;
        public int StepCount, Played;
    }

    public struct ChordResult
    {
        public int FirstMidi;
        public string ChordName;
        public int[] MidiNotes;
    }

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

        public void ClearPhraseTimers() => Timers?.Cancel(TimerGroup);

        int RollNoteOctaveShift(float prob)
        {
            float p = Js.Clamp(prob, 0, 1);
            if (p <= 0) return 0;
            if (Rng.Next() < p) return Rng.Next() < 0.5f ? 1 : -1;
            return 0;
        }

        int RollChordOctaveShift(float prob)
        {
            float p = Js.Clamp(prob, 0, 1);
            if (p <= 0) return 0;
            if (Rng.Next() < p) return Rng.Next() < 0.5f ? 1 : -1;
            return 0;
        }

        PhraseDef GetActivePianoPhrase()
        {
            var pat = Pattern;
            return pat.Phrases.TryGetValue(PianoPhraseType, out var ph) ? ph : pat.Phrases["chord_progression"];
        }

        /// <summary>Phrase-length LFO (Sunlit Atrium): phrases shorten and lengthen over a slow cycle.</summary>
        int CurtailedLength(int totalSteps, out bool enabled)
        {
            var cfg = Pattern.PhraseLengthLfo;
            enabled = cfg != null && cfg.Enabled;
            if (!enabled) return totalSteps;
            float elapsed = Prob != null && Prob.ListenedSeconds > 0 ? Prob.ListenedSeconds : 0f;
            float period = cfg.PeriodSec > 0 ? cfg.PeriodSec : 180f;
            float phase = (((elapsed % period) + period) % period) / period;
            float wave = 0.5f * (1f + (float)Math.Cos(2 * Math.PI * phase));
            float lengthRatio = cfg.MinRatio + (cfg.MaxRatio - cfg.MinRatio) * wave;
            int minSteps = Math.Min(totalSteps, Math.Max(1, (int)Math.Round(totalSteps * cfg.MinRatio)));
            return Math.Max(minSteps, Math.Min(totalSteps, (int)Math.Round(totalSteps * lengthRatio)));
        }

        public void OnPhraseGateRest() => LastPhraseOutcome = "skipped_whole_phrase";

        // ---------- piano phrases ----------

        public PhraseResult TriggerPianoPhrase(VoiceState voice, CircadianDef circadian, bool forceFull, int roundOctaveShift)
        {
            ClearPhraseTimers();
            var phrase = GetActivePianoPhrase();
            PianoCycleCount++;

            bool isPrimary = PianoCycleCount <= 1 || Rng.Next() < 0.5f;
            var steps = isPrimary ? phrase.Primary : (phrase.Variant ?? phrase.Primary);
            float speed = Prob != null && Prob.RotationSpeed != 0 ? Prob.RotationSpeed : 1f;

            int lfoLen = CurtailedLength(steps.Length, out bool lfoEnabled);
            bool applyLfo = lfoEnabled && !forceFull && PianoCycleCount > 1;
            int lfoCutoff = applyLfo ? lfoLen : steps.Length;
            var state = new string[steps.Length];
            for (int i = 0; i < steps.Length; i++) state[i] = i < lfoCutoff ? "play" : "truncated";
            LastPhraseOutcome = lfoCutoff < steps.Length ? "lfo_curtailed" : "full_phrase";

            // On generative cycles, maybe vary the phrase: skip it, play only its start, or omit notes.
            bool shouldRoll = !forceFull && PianoCycleCount > 1;
            if (shouldRoll && lfoCutoff >= 2 && Rng.Next() < PhraseVariationChance)
            {
                float wSkip = Math.Max(0, PhraseSkipChance), wOmit = Math.Max(0, PhraseNoteGate), wStart = Math.Max(0, PhraseCompletionGate);
                float wSum = wSkip + wOmit + wStart;
                if (wSum <= 0.0001f) { wSkip = 1; wOmit = 1; wStart = 1; wSum = 3; }
                float pick = Rng.Next() * wSum;
                if (pick < wSkip)
                {
                    LastPhraseOutcome = "skipped_whole_phrase";
                    for (int i = 0; i < steps.Length; i++) state[i] = "skipped";
                }
                else if (pick < wSkip + wStart && lfoCutoff >= 3)
                {
                    int minDice = Math.Min(2, lfoCutoff);
                    int maxDice = Math.Max(minDice, lfoCutoff - 1);
                    int cutoff = minDice + (int)Math.Floor(Rng.Next() * (maxDice - minDice + 1));
                    LastPhraseOutcome = "start_only";
                    for (int i = cutoff; i < steps.Length; i++) state[i] = "truncated";
                }
                else
                {
                    LastPhraseOutcome = "notes_omitted";
                    int maxToOmit = lfoCutoff >= 6 ? (1 + (int)Math.Floor(Rng.Next() * 2)) : 1;
                    var candidates = new List<int>();
                    for (int i = 1; i < lfoCutoff; i++) candidates.Add(i);
                    for (int k = 0; k < maxToOmit && candidates.Count > 0 && (lfoCutoff - (k + 1)) >= 2; k++)
                    {
                        int c = (int)Math.Floor(Rng.Next() * candidates.Count);
                        state[candidates[c]] = "omitted";
                        candidates.RemoveAt(c);
                    }
                }
            }

            int roundShift = Math.Max(-1, roundOctaveShift);
            int vOct = voice != null ? voice.OctaveOffset : 0;
            int cOct = circadian != null ? circadian.OctaveBias : 0;
            float noteProb = voice != null ? voice.NoteOctaveShiftProb : NoteOctaveShiftChance;
            float chordProb = voice != null ? voice.ChordOctaveShiftProb : ChordOctaveShiftChance;

            var result = new PhraseResult { FirstMidi = 60, FirstNoteName = "—", PhraseName = phrase.Name, StepCount = steps.Length };
            for (int sIdx = 0; sIdx < steps.Length; sIdx++)
            {
                var step = steps[sIdx];
                var degrees = step.Degrees ?? new[] { 0 };
                bool isChordStep = degrees.Length > 1 || PianoPhraseType == "chord_progression";
                int chordShift = isChordStep ? Math.Max(-1, RollChordOctaveShift(chordProb)) : 0;
                var midis = new int[degrees.Length];
                for (int d = 0; d < degrees.Length; d++)
                {
                    int noteShift = Math.Max(-1, RollNoteOctaveShift(noteProb));
                    int net = Math.Max(-1, roundShift + cOct + chordShift + noteShift);
                    int baseOct = step.Octaves != null && d < step.Octaves.Length ? step.Octaves[d] : 0;
                    midis[d] = DegreeToMidi(degrees[d], baseOct + vOct + net);
                }
                if (sIdx == 0)
                {
                    result.FirstMidi = midis[0];
                    result.FirstNoteName = Theory.MidiToNoteName(midis[0]);
                }
                if (state[sIdx] != "play") continue;
                result.Played++;

                float delaySec = step.DelayMs / 1000f / Math.Max(0.2f, speed);
                var stepCopy = step;
                Action fire = () => FirePianoStep(voice, stepCopy, midis);
                if (delaySec <= 0.005f) fire();
                else Timers?.After(delaySec, fire, TimerGroup);
            }
            result.Outcome = LastPhraseOutcome;
            return result;
        }

        void FirePianoStep(VoiceState voice, PhraseStep step, int[] midis)
        {
            float chordScale = midis.Length > 1 ? 1f / (float)Math.Pow(midis.Length, 0.16) : 1f;
            float vel = Math.Min(1f, Js.Or(step.Vel, 0.76f) * 1.15f * chordScale);
            float pan = (Rng.Next() * 2 - 1) * 0.40f;
            var pv = voice ?? Prob?.Voice("piano");
            float gain = pv != null ? pv.Gain : 2.0f;
            float roll = Js.Or(step.RollMs, 35f) / 1000f;
            for (int i = 0; i < midis.Length; i++)
                Prob.PlayNote("piano", midis[i], vel, pan, gain, i * roll);
        }

        // ---------- chord progressions on another instrument ----------

        public ChordResult TriggerInstrumentChordProgression(VoiceState voice, CircadianDef circadian, int roundOctaveShift)
        {
            var chords = Pattern.TrackChords;
            var chord = chords[ChordStepIndex % chords.Length];
            ChordStepIndex = (ChordStepIndex + 1) % chords.Length;

            int vOct = voice != null ? voice.OctaveOffset : 0;
            int cOct = circadian != null ? circadian.OctaveBias : 0;
            int roundShift = Math.Max(-1, roundOctaveShift);

            var degrees = new List<int>(chord.Degrees);
            var octaves = new List<int>(chord.Octaves);
            if (degrees.Count >= 4 && Rng.Next() < PhraseNoteGate)
            {
                int omit = 1 + (int)Math.Floor(Rng.Next() * (degrees.Count - 2));
                degrees.RemoveAt(omit);
                octaves.RemoveAt(omit);
            }

            float chordProb = voice != null ? voice.ChordOctaveShiftProb : ChordOctaveShiftChance;
            float noteProb = voice != null ? voice.NoteOctaveShiftProb : NoteOctaveShiftChance;
            int chordShift = Math.Max(-1, RollChordOctaveShift(chordProb));
            var midiNotes = new int[degrees.Count];
            for (int i = 0; i < degrees.Count; i++)
            {
                int noteShift = Math.Max(-1, RollNoteOctaveShift(noteProb));
                int net = Math.Max(-1, roundShift + cOct + chordShift + noteShift);
                midiNotes[i] = DegreeToMidi(degrees[i], (i < octaves.Count ? octaves[i] : 0) + vOct + net);
            }

            const float vel = 0.65f;
            float pan = (Rng.Next() * 2 - 1) * 0.35f;
            float gain = voice != null ? voice.Gain : 0.70f;
            for (int i = 0; i < midiNotes.Length; i++)
                Prob.PlayNote(voice.Id, midiNotes[i], vel * 0.85f, pan, gain * 0.68f, i * 0.028f);

            CurrentChord = new CurrentChord { Numeral = chord.Numeral, Name = chord.Name, Notes = midiNotes, Degrees = chord.Degrees, VoiceId = voice.Id };
            return new ChordResult { FirstMidi = midiNotes[0], ChordName = chord.Name, MidiNotes = midiNotes };
        }

        // ---------- single notes ----------

        public int SelectKeyLockedSinglePitch(VoiceState voice, CircadianDef circadian, ProbabilityEngine prob)
        {
            if (Cycler != null && Cycler.IsTransitioning)
            {
                int blended = Cycler.SelectBlendedSinglePitch(this, voice, circadian, prob);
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
            float target = Rng.Next() * sum;
            int chosen = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                target -= weights[i];
                if (target <= 0) { chosen = i; break; }
            }

            int vOct = voice != null ? voice.OctaveOffset : 0;
            int cOct = circadian != null ? circadian.OctaveBias : 0;
            int roundShift = voice != null ? Math.Max(-1, voice.RoundOctaveShift) : 0;
            return DegreeToMidi(chosen, vOct + Math.Max(-1, cOct + roundShift));
        }
    }
}
