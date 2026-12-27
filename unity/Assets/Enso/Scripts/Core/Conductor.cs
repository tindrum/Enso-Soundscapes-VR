// Enso Soundscapes (Unity port) — the conductor: owns the generative engines,
// applies tracks (port of app.js applyPreset), runs play/stop, and lets you
// choose your own key and mode. Pure C#: no UnityEngine dependency, so the
// music logic can be read and tested on its own. Call Tick(dt) every frame.
using System;

namespace Enso
{
    public sealed class Conductor
    {
        public readonly ProbabilityEngine Prob = new ProbabilityEngine();
        public readonly PhraseEngine Phrase = new PhraseEngine();
        public readonly AutoCycler Cycler = new AutoCycler();
        public readonly Scheduler Timers = new Scheduler();
        public readonly ISynth Synth;

        public string ActivePresetId { get; private set; } = "thursday";
        public string ActiveStyleId { get; private set; } = "thursday";
        public bool IsPlaying => Prob.IsRunning;

        /// <summary>True while you've picked your own key/mode instead of the track's.</summary>
        public bool UsingCustomKey { get; private set; }
        public int CustomTonicPc { get; private set; }
        public int CustomModeIndex { get; private set; }

        /// <summary>Fired when the track changes (by you, or by the auto-cycler at a blend's midpoint).</summary>
        public event Action<string> TrackChanged;

        /// <summary>firstTrack: the track to start on.</summary>
        public Conductor(ISynth synth, string firstTrack = "thursday")
        {
            Synth = synth;
            Prob.Synth = synth;
            Prob.Phrase = Phrase;
            Prob.CurrentStyle = () => EnsoData.Styles.TryGetValue(ActiveStyleId, out var s) ? s : EnsoData.Styles["thursday"];
            Phrase.Prob = Prob;
            Phrase.Cycler = Cycler;
            Phrase.Timers = Timers;
            Cycler.Conductor = this;
            synth.DiatonicFifth = midi => Phrase.GetDiatonicFifthMidi(midi);
            ApplyPreset(firstTrack, false);
        }

        public PresetDef ActivePreset => EnsoData.Presets[ActivePresetId];
        public ScaleDef CurrentScale => Theory.GetScale(Prob.ScaleId);

        internal void SetActiveStyle(string styleId)
        {
            ActiveStyleId = EnsoData.Styles.ContainsKey(styleId) ? styleId : "thursday";
            Synth.SetTrackStyle(ActiveStyleId);
        }

        internal void RaiseTrackChanging(string presetId) => TrackChanged?.Invoke(presetId);

        /// <summary>Port of app.js applyPreset: set every engine to a track's settings.</summary>
        public void ApplyPreset(string presetId, bool triggerPreview)
        {
            if (!EnsoData.Presets.TryGetValue(presetId, out var preset)) return;
            SetActiveStyle(presetId);
            ActivePresetId = presetId;
            UsingCustomKey = false;

            Prob.SetScale(preset.ScaleId, true);
            Prob.CircadianMode = preset.Circadian ?? "off";

            var g = preset.Global;
            Synth.SetGlobalAttack(g.Attack);
            Synth.SetGlobalRelease(g.Release);
            Synth.SetGlobalSustain(g.Sustain);
            Synth.SetMasterVolume(g.MasterVolume);
            Synth.SetReverbMix(g.ReverbMix);
            Synth.SetReverbShimmer(g.ReverbShimmer);
            Synth.SetReverbDecay(g.ReverbDecay);
            Synth.SetReverbDamping(g.ReverbDamping);
            Synth.SetDelayMix(g.DelayMix);
            Synth.SetDelayTime(g.DelayTime);
            Synth.SetDelayFeedback(g.DelayFeedback);
            Synth.SetDelayWow(g.DelayWow);
            // (The master filter is switched off in every track, so it isn't ported.)

            var pr = preset.Probability;
            if (pr.VoiceOrder != null) Prob.VoiceOrder = (string[])pr.VoiceOrder.Clone();
            foreach (var kv in preset.Voices)
            {
                var v = Prob.Voice(kv.Key);
                if (v == null) continue;
                var cfg = kv.Value;
                v.Prob = Js.Clamp(cfg.Prob, 0, 1);
                v.Cycle = Js.Clamp(cfg.Cycle, 1.5f, 120f);
                v.Gain = Js.Clamp(cfg.Gain, 0, 5);
                v.Release = Js.Clamp(cfg.Release, 0.2f, 20f);
                v.OctaveOffset = Math.Max(-4, Math.Min(4, cfg.Octave));
                v.OctaveShiftProb = Js.Clamp(cfg.OctaveShiftProb, 0, 1);
                if (v.OctaveShiftProb <= 0) v.RoundOctaveShift = 0;
                v.Muted = cfg.Muted;
                Synth.SetVoiceRelease(kv.Key, v.Release);
            }
            Prob.SetActiveVoiceCount(pr.ActiveVoiceCount, pr.VoiceOrder);
            Prob.SetTimeStretch(pr.TimeStretch);
            Prob.SetRotationSpeed(pr.RotationSpeed);
            Prob.GlobalProbability = pr.GlobalProb;
            Prob.SetDensityBias(pr.DensityBias);
            Prob.SetMutationRate(pr.MutationRate);
            if (pr.DegreeWeights != null)
                for (int i = 0; i < pr.DegreeWeights.Length; i++) Prob.SetDegreeWeight(i, pr.DegreeWeights[i]);

            Phrase.SetPreset(presetId);
            Phrase.ApplyPhraseParams(preset.PhraseParams);

            Cycler.OnManualPresetChange(presetId);
            TrackChanged?.Invoke(presetId);
            if (triggerPreview && Prob.IsRunning) TriggerAmbientCluster();
        }

        /// <summary>Choose a track yourself (resets any custom key).</summary>
        public void SelectTrack(string presetId) => ApplyPreset(presetId, true);

        public void SetPlaying(bool play)
        {
            if (play == Prob.IsRunning) return;
            if (play)
            {
                Prob.Start();
                TriggerAmbientCluster();
            }
            else
            {
                Prob.Stop();
                Phrase.ClearPhraseTimers();
                Synth.ReleaseAll(0.5f);
            }
        }

        public void TogglePlaying() => SetPlaying(!IsPlaying);

        /// <summary>The little opening bloom when you press Play: drone, pad, piano, bell.</summary>
        public void TriggerAmbientCluster()
        {
            string[] ids = { "drone", "pad", "piano", "bell" };
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                Timers.After(i * 0.14, () => Prob.TriggerVoiceManual(id));
            }
        }

        // ---------- notes you play yourself ----------

        // The lowest note you can play goes from C1 (33 Hz) to C6, so the highest is B6 (1976 Hz). Notes
        // much lower are more felt than heard, and much higher ones are shrill with their overtones.
        public const int LowestStart = 24, HighestStart = 84;

        /// <summary>The lowest MIDI note you play on a voice; the octave above it goes round the halo.</summary>
        public int LowestByHand(string voiceId) => LowestByHand(voiceId, Prob.Voice(voiceId).HandShift);

        /// <summary>The same if it were shifted by this many semitones.</summary>
        public int LowestByHand(string voiceId, int shift)
        {
            var v = Prob.Voice(voiceId);
            // Unshifted, the same register as the scales: their roots sit between MIDI 48 (C3) and 59 (B3).
            return Math.Max(LowestStart, Math.Min(HighestStart, 48 + 12 * v.OctaveOffset + shift));
        }

        /// <summary>Choose the lowest note you play on a voice. The music's own notes stay.</summary>
        public void SetLowestByHand(string voiceId, int midi)
        {
            Prob.Voice(voiceId).HandShift = ShiftFor(voiceId, midi);
        }

        /// <summary>The shift, in semitones, that makes this the lowest note you play on a voice.</summary>
        public int ShiftFor(string voiceId, int midi) =>
            Math.Max(LowestStart, Math.Min(HighestStart, midi)) - 48 - 12 * Prob.Voice(voiceId).OctaveOffset;

        /// <summary>
        /// The lowest note after rolling a voice's notes round by some regions from a given lowest note. Positive goes
        /// up. Stops at the last note you can start from; steps becomes how far it really went.
        /// </summary>
        public static int Roll(int[] notes, int lowest, bool fifths, ref int steps) =>
            Theory.RollLowest(notes, lowest, fifths, LowestStart, HighestStart, ref steps);

        /// <summary>Play this note (0 = C .. 11 = B) on a voice right now, in the octave you play it in, whatever the key.</summary>
        public void PlayPitchClass(string voiceId, int pitchClass, float strength = 0.75f)
        {
            var v = Prob.Voice(voiceId);
            if (v == null) return;
            int midi = Theory.AtOrAbove(LowestByHand(voiceId), pitchClass);
            Synth.PlayingByHand = true;
            // The key's own fifth could be a tritone, or belong to a neighboring note, so use a perfect one.
            try { Prob.PlayNote(voiceId, midi, strength, 0f, v.Gain, 0f, midi + 7); }
            finally { Synth.PlayingByHand = false; }
        }

        // ---------- your own key and mode ----------

        /// <summary>
        /// Use your own key and mode. Phrases and chords are written in scale degrees,
        /// so they follow the new key automatically. Turns the auto-cycler off,
        /// because it would otherwise move you on to the next track's key.
        /// </summary>
        public void SetCustomKey(int tonicPc, int modeIndex)
        {
            CustomTonicPc = Js.Mod(tonicPc, 12);
            CustomModeIndex = Math.Max(0, Math.Min(Theory.ModeNames.Length - 1, modeIndex));
            Cycler.SetEnabled(false);
            Theory.SetCustomScale(CustomTonicPc, CustomModeIndex, Prob.DegreeWeights);
            Prob.SetScale(Theory.CustomScaleId, false);
            Phrase.ScaleId = Theory.CustomScaleId;
            UsingCustomKey = true;
            TrackChanged?.Invoke(ActivePresetId);
        }

        /// <summary>The key/mode currently in use, as (tonic pitch class, mode index or -1).</summary>
        public void CurrentKey(out int tonicPc, out int modeIndex)
        {
            var sc = CurrentScale;
            tonicPc = Js.Mod(sc.RootMidi, 12);
            modeIndex = Theory.ModeIndexOf(sc.Intervals);
        }

        public void Tick(float dt)
        {
            if (dt <= 0) return;
            dt = Math.Min(dt, 0.25f);
            Timers.Advance(dt);
            Prob.Tick(dt);
            if (Prob.IsRunning) Cycler.Tick(dt);
        }
    }
}
