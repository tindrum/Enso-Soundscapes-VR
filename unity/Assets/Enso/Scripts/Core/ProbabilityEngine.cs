// Enso Soundscapes (Unity port) — aleatoric probability engine.
// Port of js/probability-engine.js: each voice runs on its own (roughly prime)
// loop cycle; every time it comes round (see VoiceOrbit), a dice roll against its gate
// probability decides whether it plays (and what) or rests.
using System;
using System.Collections.Generic;

namespace Enso
{
    public sealed class VoiceState
    {
        public string Id, Name, Hue;
        public int DefaultOctave, OctaveOffset;
        public float OctaveShiftProb = 0.10f, NoteOctaveShiftProb = 0.03f, ChordOctaveShiftProb = 0.10f;
        public int RoundOctaveShift;
        public float StayShiftedProb = 0.30f, TwoOctaveRatio = 0.20f;
        public float PanSpread, Prob, Cycle, Gain, Release;
        /// <summary>Muted by the current track (preset voice count / mute flags).</summary>
        public bool Muted;
        /// <summary>Muted by you in VR; survives track changes.</summary>
        public bool UserMuted;
        public bool Solo;
        /// <summary>Half octaves that the notes you play yourself are moved up (or down, below 0); see Conductor.</summary>
        public int HandShift;
        /// <summary>When this voice's next dice rolls come: an orb reaching the start line is one roll.</summary>
        public VoiceOrbit Orbit;
        public string LastOutcome = "IDLE", LastNote = "—";
        public int PassCount, RestCount;
    }

    public sealed class ProbabilityEngine
    {
        static readonly float[] InitialPhases = { 0.15f, 0.82f, 0.45f, 0.30f, 0.65f, 0.92f };

        public readonly List<VoiceState> Voices = new List<VoiceState>();
        public bool IsRunning;
        public string ScaleId = "reflection_eb";
        public string CircadianMode = "off";
        public float DensityBias, MutationRate = 0.35f, TimeStretch = 1f, RotationSpeed = 1f, GlobalProbability = 0.63f;
        public int ActiveVoiceCount = 6;
        public string[] VoiceOrder = { "pad", "piano", "bell", "choir", "tape", "drone" };
        public float[] DegreeWeights;
        public float ListenedSeconds;
        public int TotalRolls, TotalPasses, TotalRests;

        public ISynth Synth;
        public PhraseEngine Phrase;
        /// <summary>Returns the active track style (for fixed stereo pans).</summary>
        public Func<TrackStyle> CurrentStyle;
        /// <summary>Raised for every note a voice plays: (voiceId, midi).</summary>
        public event Action<string, int> NotePlayed;

        public ProbabilityEngine()
        {
            int idx = 0;
            foreach (var v in EnsoData.Voices)
            {
                Voices.Add(new VoiceState
                {
                    Id = v.Id, Name = v.Name, Hue = v.Hue,
                    DefaultOctave = v.DefaultOctave, OctaveOffset = v.OctaveOffset,
                    OctaveShiftProb = Js.Nz(v.DefaultOctaveShiftProb, 0.10f),
                    NoteOctaveShiftProb = Js.Nz(v.DefaultNoteOctaveShiftProb, 0.03f),
                    ChordOctaveShiftProb = Js.Nz(v.DefaultChordOctaveShiftProb, 0.10f),
                    PanSpread = Js.Nz(v.PanSpread, 0.4f),
                    Prob = Js.Nz(v.DefaultProb, 0.6f),
                    Cycle = Js.Nz(v.DefaultPrimeCycle, 15f),
                    Gain = Js.Nz(v.DefaultGain, 0.7f),
                    Release = Js.Nz(v.DefaultRelease, 7f),
                    Orbit = new VoiceOrbit(InitialPhases[idx % InitialPhases.Length])
                });
                idx++;
            }
            DegreeWeights = (float[])Theory.GetScale("reflection_eb").DefaultWeights.Clone();
        }

        public VoiceState Voice(string id) => Voices.Find(v => v.Id == id);

        public void Start() => IsRunning = true;
        public void Stop() => IsRunning = false;

        public CircadianDef GetEffectiveCircadian()
        {
            var modes = EnsoData.Circadian;
            if (CircadianMode == "auto")
            {
                int h = DateTime.Now.Hour;
                string key = "night";
                if (h >= 6 && h < 12) key = "morning";
                else if (h >= 12 && h < 18) key = "afternoon";
                else if (h >= 18 && h < 24) key = "evening";
                return modes[key];
            }
            return modes.TryGetValue(CircadianMode ?? "off", out var c) ? c : modes["off"];
        }

        public void Tick(float dt)
        {
            if (dt <= 0) return;
            if (!IsRunning)
            {
                foreach (var voice in Voices) voice.Orbit.Advance(0, dt); // you can still move orbs by hand, silently
                return;
            }
            ListenedSeconds += dt;
            var circadian = GetEffectiveCircadian();
            Synth?.SetCircadian(circadian);

            float speed = Js.Clamp(RotationSpeed == 0 ? 1f : RotationSpeed, 0.15f, 3.5f);
            foreach (var voice in Voices)
            {
                if (voice.Muted || voice.UserMuted) continue;
                float cycleDuration = Math.Max(1.5f, voice.Cycle / speed);
                for (int n = voice.Orbit.Advance(dt / cycleDuration, dt); n > 0; n--)
                    voice.Orbit.Rolled(EvaluateVoiceGate(voice));
            }
        }

        public int EvaluateRoundOctaveShift(VoiceState voice)
        {
            float p1 = Js.Clamp(voice.OctaveShiftProb, 0, 1);
            if (p1 <= 0) { voice.RoundOctaveShift = 0; return 0; }
            int current = Math.Max(-1, voice.RoundOctaveShift);
            if (current != 0)
            {
                if (Rng.Next() < voice.StayShiftedProb) { voice.RoundOctaveShift = current; return current; }
                voice.RoundOctaveShift = 0;
                return 0;
            }
            float p2 = Math.Min(Math.Max(0, 1 - p1), p1 * voice.TwoOctaveRatio);
            float r = Rng.Next();
            int dir = Rng.Next() < 0.5f ? 1 : -1;
            int next = 0;
            if (r < p2) next = dir > 0 ? 2 : -1;
            else if (r < p2 + p1) next = dir;
            next = Math.Max(-1, next);
            voice.RoundOctaveShift = next;
            return next;
        }

        public bool EvaluateVoiceGate(VoiceState voice, bool forcePass = false)
        {
            bool anySolo = Voices.Exists(v => v.Solo);
            bool isMuted = voice.Muted || voice.UserMuted || (anySolo && !voice.Solo);
            var circadian = GetEffectiveCircadian();
            float effectiveProb = Js.Clamp(voice.Prob + DensityBias + circadian.DensityOffset, 0, 1);

            float roll = Rng.Next();
            TotalRolls++;
            bool passed = forcePass || (!isMuted && roll <= effectiveProb);

            if (passed)
            {
                var style = CurrentStyle?.Invoke();
                float pan = (Rng.Next() * 2 - 1) * voice.PanSpread;
                if (style != null && style.StereoFixedPans != null && style.StereoFixedPans.TryGetValue(voice.Id, out float fixedPan))
                    pan = Js.Clamp(fixedPan + (Rng.Next() - 0.5f) * 0.08f, -0.85f, 0.85f);
                float velocity = 0.55f + Rng.Next() * 0.35f;
                int roundShift = EvaluateRoundOctaveShift(voice);

                string noteName;
                if (Phrase != null && voice.Id == "piano")
                {
                    var res = Phrase.TriggerPianoPhrase(voice, circadian, forcePass, roundShift);
                    noteName = res.FirstNoteName;
                }
                else if (Phrase != null && voice.Id == Phrase.ChordProgInstrument && voice.Id != "piano")
                {
                    var res = Phrase.TriggerInstrumentChordProgression(voice, circadian, roundShift);
                    noteName = res.ChordName;
                }
                else
                {
                    int midi = Phrase.SelectKeyLockedSinglePitch(voice, circadian, this);
                    noteName = Theory.MidiToNoteName(midi);
                    PlayNote(voice.Id, midi, velocity, pan, voice.Gain, 0f);
                }

                voice.LastOutcome = "PASS";
                voice.LastNote = noteName;
                voice.PassCount++;
                TotalPasses++;
            }
            else
            {
                voice.LastOutcome = "REST";
                voice.RestCount++;
                TotalRests++;
                if (voice.Id == "piano") Phrase?.OnPhraseGateRest();
            }
            return passed;
        }

        /// <summary>Every note goes through here so listeners (the orbs) can react.</summary>
        public void PlayNote(string voiceId, int midi, float velocity, float pan, float gain, float delaySec, int fifthMidi = -1)
        {
            Synth?.TriggerVoice(voiceId, midi, velocity, pan, gain, delaySec, fifthMidi);
            NotePlayed?.Invoke(voiceId, midi);
        }

        public bool TriggerVoiceManual(string voiceId)
        {
            var v = Voice(voiceId);
            return v != null && EvaluateVoiceGate(v, true);
        }

        public void SetScale(string scaleId, bool resetWeights)
        {
            if (!Theory.HasScale(scaleId)) return;
            ScaleId = scaleId;
            if (resetWeights) DegreeWeights = (float[])Theory.GetScale(scaleId).DefaultWeights.Clone();
            if (Phrase != null) Phrase.ScaleId = scaleId;
        }

        public void SetDensityBias(float v) => DensityBias = Js.Clamp(v, -0.5f, 0.5f);
        public void SetMutationRate(float v) => MutationRate = Js.Clamp(v, 0, 1);

        public void SetTimeStretch(float v)
        {
            TimeStretch = Js.Clamp(v == 0 ? 1f : v, 0.25f, 3f);
            RotationSpeed = (float)Math.Round(1.0 / TimeStretch, 2);
        }

        public void SetRotationSpeed(float v)
        {
            RotationSpeed = Js.Clamp(v == 0 ? 1f : v, 0.15f, 3.5f);
            TimeStretch = (float)Math.Round(1.0 / RotationSpeed, 2);
        }

        public void SetActiveVoiceCount(int count, string[] order)
        {
            int c = Math.Max(1, Math.Min(6, count));
            ActiveVoiceCount = c;
            if (order != null && order.Length > 0) VoiceOrder = (string[])order.Clone();
            var active = new HashSet<string>();
            for (int i = 0; i < c && i < VoiceOrder.Length; i++) active.Add(VoiceOrder[i]);
            foreach (var v in Voices) v.Muted = !active.Contains(v.Id);
        }

        public void SetDegreeWeight(int index, float w)
        {
            if (index >= 0 && index < DegreeWeights.Length) DegreeWeights[index] = Js.Clamp(w, 0, 1);
        }
    }
}
