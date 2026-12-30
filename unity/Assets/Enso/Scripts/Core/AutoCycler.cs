// Enso Soundscapes (Unity port) — auto-cycler.
// Port of js/auto-cycler.js, except that every few minutes it moves to a random other track
// instead of the next one in circle-of-fifths order. The six tracks' key signatures are never
// more than two accidentals apart, so any two keys share at least five notes. During the blend,
// notes favor the pitches the two keys share and avoid the ones that differ.
using System;
using System.Collections.Generic;

namespace Enso
{
    public sealed class AutoCycler
    {
        sealed class Snapshot
        {
            public string PresetId, Scale;
            public GlobalParams Global;
            public float RotationSpeed, GlobalProb, DensityBias, MutationRate;
            public float[] DegreeWeights;
            public Dictionary<string, PresetVoice> Voices = new Dictionary<string, PresetVoice>();
        }

        public bool Enabled = true;
        public int TransitionMinutes = 8;
        public float TrackElapsedSec, BlendDurationSec = 45f;
        public bool Blending;
        public float BlendElapsedSec, BlendProgress, BlendAlpha;
        public string FromPresetId, ToPresetId, FromScaleId, ToScaleId;
        bool midpointSwitched, internalApplying;
        Snapshot from, to;

        public Conductor Conductor;

        public bool IsTransitioning => Blending && FromScaleId != null && ToScaleId != null;

        public float SecondsUntilNextTrack
        {
            get
            {
                float total = Math.Max(30, TransitionMinutes * 60);
                float blend = Js.Clamp((float)Math.Round(total * 0.10f), 12, 45);
                return Math.Max(0, total - blend - TrackElapsedSec);
            }
        }

        /// <summary>
        /// Seconds until the music changes over to the next track, which is halfway through a blend. Below 0 for the
        /// rest of the blend. Null while it stays on this track.
        /// </summary>
        public float? SecondsToSwitch
        {
            get
            {
                if (!Enabled) return null;
                if (Blending) return midpointSwitched ? -1f : Math.Max(0.01f, BlendDurationSec * 0.5f - BlendElapsedSec);
                return SecondsUntilNextTrack + Js.Clamp((float)Math.Round(Math.Max(30, TransitionMinutes * 60) * 0.10f), 12, 45) * 0.5f;
            }
        }

        string upcoming;

        /// <summary>The track that follows this one: any of the others, picked at random once and then kept, so that it can be announced.</summary>
        public string NextPresetId(string currentId)
        {
            if (upcoming == null || upcoming == currentId) upcoming = RandomPresetId(currentId);
            return upcoming;
        }

        /// <summary>Any track but this one. Null for any at all.</summary>
        public static string RandomPresetId(string exceptId)
        {
            var ids = new List<string>(EnsoData.Presets.Keys);
            if (ids.Count > 1) ids.Remove(exceptId);
            return ids[Rng.Range(0, ids.Count)];
        }

        int[] PitchClasses(string scaleId)
        {
            var sc = Theory.GetScale(scaleId);
            var pcs = new int[sc.Intervals.Length];
            for (int i = 0; i < pcs.Length; i++) pcs[i] = Js.Mod(sc.RootMidi + sc.Intervals[i], 12);
            return pcs;
        }

        HashSet<int> SharedPitchClasses(string a, string b)
        {
            var setB = new HashSet<int>(PitchClasses(b));
            var shared = new HashSet<int>();
            foreach (int pc in PitchClasses(a)) if (setB.Contains(pc)) shared.Add(pc);
            return shared;
        }

        public void SetEnabled(bool on)
        {
            Enabled = on;
            if (!on && Blending) CancelBlendAndRestore();
        }

        public void OnManualPresetChange(string presetId)
        {
            if (internalApplying) return;
            if (Blending) { Blending = false; BlendElapsedSec = 0; BlendProgress = 0; BlendAlpha = 0; }
            TrackElapsedSec = 0;
            FromPresetId = presetId;
        }

        public bool IsMidiInBlendedScales(int midi)
        {
            if (!Blending) return false;
            int pc = Js.Mod(midi, 12);
            return (FromScaleId != null && Array.IndexOf(PitchClasses(FromScaleId), pc) >= 0) ||
                   (ToScaleId != null && Array.IndexOf(PitchClasses(ToScaleId), pc) >= 0);
        }

        public int SnapMidiToSharedModalPivot(int midi)
        {
            if (!Blending || FromScaleId == null || ToScaleId == null) return midi;
            if (BlendProgress < 0.10f || BlendProgress > 0.90f) return midi;
            var shared = SharedPitchClasses(FromScaleId, ToScaleId);
            if (shared.Count >= 7 || shared.Count == 0) return midi;
            if (shared.Contains(Js.Mod(midi, 12))) return midi;
            for (int delta = 1; delta <= 2; delta++)
                foreach (int sign in new[] { -1, 1 })
                {
                    int cand = midi + sign * delta;
                    if (shared.Contains(Js.Mod(cand, 12))) return Math.Max(0, Math.Min(127, cand));
                }
            return midi;
        }

        /// <summary>Single-note choice during a blend. Returns -1 if not blending.</summary>
        public int SelectBlendedSinglePitch(PhraseEngine pe, VoiceState voice, CircadianDef circadian, ProbabilityEngine prob, int roundOctaveShift, Dice dice)
        {
            if (!Blending || pe == null) return -1;
            float alpha = Js.Clamp(BlendAlpha, 0, 1);
            string chosenScale = dice.Next() < alpha ? (ToScaleId ?? pe.ScaleId) : (FromScaleId ?? pe.ScaleId);
            var sc = Theory.GetScale(chosenScale);
            var ivs = sc.Intervals;
            var shared = SharedPitchClasses(FromScaleId ?? chosenScale, ToScaleId ?? chosenScale);
            bool inCore = BlendProgress >= 0.10f && BlendProgress <= 0.90f;
            float pivotBoost = 1f + 0.65f * (float)Math.Sin(Math.PI * Js.Clamp(BlendProgress, 0, 1));
            var baseW = prob != null && prob.DegreeWeights != null && prob.DegreeWeights.Length == ivs.Length ? prob.DegreeWeights : sc.DefaultWeights;

            var weights = new float[ivs.Length];
            float sum = 0;
            for (int i = 0; i < ivs.Length; i++)
            {
                float w = baseW[i];
                int pc = Js.Mod(sc.RootMidi + ivs[i], 12);
                if (shared.Contains(pc)) w *= pivotBoost;
                else if (inCore && shared.Count >= 5) w = 0f; // avoid the one note the keys disagree on
                if (pe.CurrentChord != null && pe.CurrentChord.Degrees != null && Array.IndexOf(pe.CurrentChord.Degrees, i) >= 0) w *= 1.25f;
                weights[i] = Math.Max(0, w);
                sum += weights[i];
            }
            int chosen = 0;
            if (sum > 0)
            {
                float target = dice.Next() * sum;
                for (int i = 0; i < weights.Length; i++)
                {
                    target -= weights[i];
                    if (target <= 0) { chosen = i; break; }
                }
            }
            int vOct = voice != null ? voice.OctaveOffset : 0;
            int cOct = circadian != null ? circadian.OctaveBias : 0;
            int roundShift = Math.Max(-1, roundOctaveShift);
            int raw = pe.DegreeToMidi(chosen, vOct + Math.Max(-1, cOct + roundShift), chosenScale);
            return SnapMidiToSharedModalPivot(raw);
        }

        Snapshot Capture(string presetId)
        {
            if (!EnsoData.Presets.TryGetValue(presetId, out var p)) p = EnsoData.Presets["thursday"];
            var sc = Theory.GetScale(p.ScaleId);
            var snap = new Snapshot
            {
                PresetId = p.Id,
                Scale = p.ScaleId ?? "thursday_g",
                Global = p.Global,
                RotationSpeed = p.Probability.RotationSpeed,
                GlobalProb = p.Probability.GlobalProb,
                DensityBias = p.Probability.DensityBias,
                MutationRate = p.Probability.MutationRate,
                DegreeWeights = (float[])(p.Probability.DegreeWeights ?? sc.DefaultWeights).Clone()
            };
            foreach (var dv in EnsoData.Voices)
            {
                p.Voices.TryGetValue(dv.Id, out var pv);
                snap.Voices[dv.Id] = new PresetVoice
                {
                    Prob = pv != null ? pv.Prob : dv.DefaultProb,
                    Cycle = pv != null ? pv.Cycle : dv.DefaultPrimeCycle,
                    Gain = pv != null ? pv.Gain : dv.DefaultGain,
                    Release = pv != null ? pv.Release : dv.DefaultRelease,
                    Octave = pv != null ? pv.Octave : dv.DefaultOctave,
                    Muted = pv != null && pv.Muted
                };
            }
            return snap;
        }

        public bool StartTransition(string targetPresetId, float durationSec)
        {
            var c = Conductor;
            string current = c.ActivePresetId ?? "thursday";
            string next = targetPresetId ?? NextPresetId(current);
            if (next == null || next == current) return false;
            FromPresetId = current;
            ToPresetId = next;
            from = Capture(current);
            to = Capture(next);
            FromScaleId = c.UsingCustomKey ? Theory.CustomScaleId : from.Scale;
            ToScaleId = to.Scale;
            Blending = true;
            BlendElapsedSec = 0; BlendProgress = 0; BlendAlpha = 0;
            midpointSwitched = false;
            BlendDurationSec = durationSec > 0 ? durationSec : Js.Clamp((float)Math.Round(TransitionMinutes * 60 * 0.10f), 12, 45);
            foreach (var v in c.Prob.Voices)
                if (from.Voices[v.Id].Muted && !to.Voices[v.Id].Muted) v.Muted = false;
            return true;
        }

        static float Lerp(float a, float b, float t) => a + (b - a) * t;
        static float ExpLerp(float a, float b, float t)
        {
            float sa = Math.Max(40, a), sb = Math.Max(40, b);
            return sa * (float)Math.Pow(sb / sa, t);
        }

        void ApplyBlendAtProgress(float progress)
        {
            var c = Conductor;
            float p = Js.Clamp(progress, 0, 1);
            float alpha = 0.5f - 0.5f * (float)Math.Cos(Math.PI * p);
            BlendProgress = p;
            BlendAlpha = alpha;

            GlobalParams a = from.Global, b = to.Global;
            var s = c.Synth;
            // Same parameters (and order) the web version slides between; delay time switches at the midpoint.
            s.SetGlobalAttack(Lerp(a.Attack, b.Attack, alpha));
            s.SetGlobalRelease(Lerp(a.Release, b.Release, alpha));
            s.SetGlobalSustain(Lerp(a.Sustain, b.Sustain, alpha));
            s.SetMasterVolume(Lerp(a.MasterVolume, b.MasterVolume, alpha));
            s.SetReverbMix(Lerp(a.ReverbMix, b.ReverbMix, alpha));
            s.SetReverbShimmer(Lerp(a.ReverbShimmer, b.ReverbShimmer, alpha));
            s.SetReverbDecay(Lerp(a.ReverbDecay, b.ReverbDecay, alpha));
            s.SetReverbDamping(ExpLerp(a.ReverbDamping, b.ReverbDamping, alpha));
            s.SetDelayMix(Lerp(a.DelayMix, b.DelayMix, alpha));
            s.SetDelayFeedback(Lerp(a.DelayFeedback, b.DelayFeedback, alpha));
            s.SetDelayWow(Lerp(a.DelayWow, b.DelayWow, alpha));

            var prob = c.Prob;
            prob.SetRotationSpeed((float)Math.Round(Lerp(from.RotationSpeed, to.RotationSpeed, alpha), 2));
            prob.GlobalProbability = Lerp(from.GlobalProb, to.GlobalProb, alpha);
            prob.SetDensityBias(Lerp(from.DensityBias, to.DensityBias, alpha));
            prob.SetMutationRate(Lerp(from.MutationRate, to.MutationRate, alpha));
            int len = Math.Min(from.DegreeWeights.Length, to.DegreeWeights.Length);
            for (int i = 0; i < len; i++) prob.SetDegreeWeight(i, Lerp(from.DegreeWeights[i], to.DegreeWeights[i], alpha));

            foreach (var v in prob.Voices)
            {
                var va = from.Voices[v.Id];
                var vb = to.Voices[v.Id];
                v.Prob = Js.Clamp(Lerp(va.Prob, vb.Prob, alpha), 0, 1);
                v.Cycle = Js.Clamp(Lerp(va.Cycle, vb.Cycle, alpha), 1.5f, 120f);
                float rel = Js.Clamp(Lerp(va.Release, vb.Release, alpha), 0.2f, 20f);
                v.Release = rel;
                s.SetVoiceRelease(v.Id, rel);
            }

            if (p >= 0.5f && !midpointSwitched)
            {
                midpointSwitched = true;
                s.SetDelayTime(b.DelayTime);
                c.SetActiveStyle(ToPresetId);
                prob.SetScale(ToScaleId, false);
                c.Phrase.SetPreset(ToPresetId);
                c.RaiseTrackChanging(ToPresetId);
            }
        }

        void CompleteTransition()
        {
            string target = ToPresetId ?? NextPresetId(Conductor.ActivePresetId);
            Blending = false;
            BlendElapsedSec = 0; BlendProgress = 0; BlendAlpha = 0;
            midpointSwitched = false;
            TrackElapsedSec = 0;
            internalApplying = true;
            try { Conductor.ApplyPreset(target, false); }
            finally { internalApplying = false; }
        }

        void CancelBlendAndRestore()
        {
            string restore = FromPresetId ?? Conductor.ActivePresetId ?? "thursday";
            Blending = false;
            BlendElapsedSec = 0; BlendProgress = 0; BlendAlpha = 0;
            midpointSwitched = false;
            internalApplying = true;
            try { Conductor.ApplyPreset(restore, false); }
            finally { internalApplying = false; }
        }

        public void Tick(float dt)
        {
            if (dt <= 0) return;
            TrackElapsedSec += dt;
            float total = Math.Max(30, TransitionMinutes * 60);
            float blendSec = Js.Clamp((float)Math.Round(total * 0.10f), 12, 45);
            BlendDurationSec = blendSec;
            if (!Enabled) return;
            if (!Blending && TrackElapsedSec >= total - blendSec) StartTransition(NextPresetId(Conductor.ActivePresetId), blendSec);
            if (Blending)
            {
                BlendElapsedSec += dt;
                float prog = Js.Clamp(BlendElapsedSec / Math.Max(1, BlendDurationSec), 0, 1);
                ApplyBlendAtProgress(prog);
                if (prog >= 1f) CompleteTransition();
            }
        }
    }
}
