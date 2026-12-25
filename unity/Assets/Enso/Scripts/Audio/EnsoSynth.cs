// Enso Soundscapes (Unity port) — the synth: six voice buses plus the room bus.
// Port of audio-engine.js (triggerVoice, envelopes, per-voice filters, gains,
// release re-timing, shimmer send).
//
// Output is split into 14 mono channels so Unity can place them in space:
//   channel 2v / 2v+1  = left / right of voice v (dry), played from either side of its orb
//   channel 12 / 13    = left / right of the room (delay + reverb + shimmer), played non-spatially
// Each channel is read by its own AudioSource; ReadAt() renders as needed.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace Enso.Audio
{
    public sealed class EnsoSynth : ISynth
    {
        public static readonly string[] VoiceIds = { "pad", "piano", "bell", "choir", "tape", "drone" };
        public const int ChannelCount = 14;
        public const int RoomLeft = 12, RoomRight = 13;
        const int Block = 256;
        const int RingSize = 1 << 16;
        const int MaxNotesPerVoice = 32, MaxNotesByHand = 12;

        // Defaults from audio-engine.js
        static readonly float[] DefaultCutoff = { 5200, 12000, 9500, 6400, 4200, 1800 };
        static readonly float[] DefaultResonance = { 1.2f, 0.8f, 1.4f, 1.2f, 1.6f, 1.8f };
        static readonly float[] InstrumentTrim = { 0.395f, 0.271f, 0.635f, 0.485f, 0.655f, 0.510f };
        static readonly float[] BaseGain = { 0.65f, 2.0f, 0.65f, 0.65f, 0.65f, 0.65f };
        const float PianoCrossfade = -0.62f; // the same in every track

        /// <summary>
        /// The web version re-times the release of every sounding note whenever a release
        /// setting changes. During auto-cycler blends that happens every frame, which mutes
        /// synth notes that start mid-blend. True keeps that original behavior; false lets
        /// notes keep their own envelopes.
        /// </summary>
        public bool FaithfulTransitionReleases = true;

        /// <summary>Gain applied to the dry orb channels (set by the Unity layer to offset distance rolloff).</summary>
        public volatile float DirectMakeup = 1f;

        public readonly int SampleRate;
        public readonly PianoBank Piano;
        public readonly RoomFx Room;

        // ---- parameters, written on the main thread ----
        float attack = 2.4f, sustain = 1.8f;
        readonly float[] voiceRelease = { 8.5f, 4.5f, 5.2f, 9.5f, 6.2f, 11f };
        /// <summary>Where every instrument's volume starts: 1 = the track's full level, 2 = the top of the slider.</summary>
        public const float StartVolume = 1f / 3f;
        readonly float[] userVolume = { StartVolume, StartVolume, StartVolume, StartVolume, StartVolume, StartVolume };
        CircadianDef circ;
        TrackStyle style = EnsoData.Styles["thursday"];
        Func<int, int> diatonicFifth = m => m + 7;
        float reverbShimmer = 0.48f;

        // ---- audio-thread state ----
        sealed class Voice
        {
            public readonly List<Note> Notes = new List<Note>();
            public Biquad FiltL, FiltR;
            public readonly float[] L = new float[Block], R = new float[Block];
            public volatile float Level;
            public readonly float[] Sounding = new float[12];
        }
        readonly Voice[] voices = new Voice[6];
        readonly ConcurrentQueue<Action> commands = new ConcurrentQueue<Action>();
        readonly float[] roomInL = new float[Block], roomInR = new float[Block], shim = new float[Block], voiceShim = new float[Block];
        readonly float[] roomOutL = new float[Block], roomOutR = new float[Block];
        readonly float[][] ring = new float[ChannelCount][];
        readonly float[] sounding = new float[12];
        long rendered;
        readonly object renderLock = new object();

        public EnsoSynth(int sampleRate)
        {
            SampleRate = sampleRate;
            Piano = new PianoBank(sampleRate);
            Room = new RoomFx(sampleRate);
            for (int v = 0; v < 6; v++)
            {
                var vc = new Voice();
                vc.FiltL.Set(FilterType.Lowpass, DefaultCutoff[v], DefaultResonance[v], 0, sampleRate);
                vc.FiltR = vc.FiltL;
                voices[v] = vc;
            }
            for (int c = 0; c < ChannelCount; c++) ring[c] = new float[RingSize];
            circ = EnsoData.Circadian["off"];
        }

        static int IndexOf(string voiceId) => Array.IndexOf(VoiceIds, voiceId);

        // ================= ISynth (main thread) =================

        public Func<int, int> DiatonicFifth { set { diatonicFifth = value ?? (m => m + 7); } }

        public void SetTrackStyle(string styleId)
        {
            if (EnsoData.Styles.TryGetValue(styleId, out var s)) style = s;
        }

        public void SetGlobalAttack(float sec) => attack = Js.Clamp(sec, 0.05f, 12f);
        public void SetGlobalSustain(float sec) => sustain = Js.Clamp(sec, 0.1f, 10f);

        public void SetGlobalRelease(float sec)
        {
            // Notes always use their voice's release; changing the global one only re-times them.
            if (FaithfulTransitionReleases) QueueRelease(-1);
        }

        public void SetVoiceRelease(string voiceId, float sec)
        {
            int v = IndexOf(voiceId);
            if (v < 0) return;
            voiceRelease[v] = Js.Clamp(sec, 0.2f, 20f);
            if (FaithfulTransitionReleases) QueueRelease(v);
        }

        void QueueRelease(int voiceIndex)
        {
            float relMult = circ != null ? circ.ReleaseMultiplier : 1f;
            var rels = (float[])voiceRelease.Clone();
            commands.Enqueue(() =>
            {
                for (int v = 0; v < 6; v++)
                {
                    if (voiceIndex >= 0 && v != voiceIndex) continue;
                    float eff = Math.Max(0.15f, rels[v] * relMult);
                    foreach (var n in voices[v].Notes) if (!n.ByHand) n.RescheduleRelease(NoteTime(n), eff);
                }
            });
        }

        public void SetCircadian(CircadianDef c)
        {
            circ = c ?? EnsoData.Circadian["off"];
            Room.ShimmerAmount = Math.Min(1f, reverbShimmer + circ.ShimmerBoost);
        }

        public void SetMasterVolume(float v) => MasterVolume = Js.Clamp(v, 0, 1.5f);
        /// <summary>Read by the Unity layer's master limiter.</summary>
        public float MasterVolume { get; private set; } = 0.84f;

        public void SetReverbMix(float v) => Room.ReverbMix = Js.Clamp(v, 0, 1);
        public void SetReverbDecay(float sec) => Room.SetDecay(sec);
        public void SetReverbShimmer(float v)
        {
            reverbShimmer = Js.Clamp(v, 0, 1);
            Room.ShimmerAmount = Math.Min(1f, reverbShimmer + (circ != null ? circ.ShimmerBoost : 0));
        }
        public void SetReverbDamping(float hz) => Room.SetDamping(hz);
        public void SetDelayMix(float v) => Room.DelayMix = Js.Clamp(v, 0, 1);
        public void SetDelayTime(float sec) => Room.DelayTime = Js.Clamp(sec, 0.12f, 2.4f);
        public void SetDelayFeedback(float v) => Room.DelayFeedback = Js.Clamp(v, 0, 0.92f);
        public void SetDelayWow(float v) => Room.DelayWow = Js.Clamp(v, 0, 1);

        public void ReleaseAll(float fastReleaseSec)
        {
            float dur = Math.Max(0.05f, fastReleaseSec);
            commands.Enqueue(() =>
            {
                foreach (var vc in voices)
                    foreach (var n in vc.Notes) n.RescheduleRelease(NoteTime(n), dur);
            });
        }

        /// <summary>Your per-voice volume (1 = the track's level).</summary>
        public void SetVoiceVolume(string voiceId, float multiplier)
        {
            int v = IndexOf(voiceId);
            if (v >= 0) userVolume[v] = Js.Clamp(multiplier, 0, 2);
        }

        public float GetVoiceVolume(string voiceId)
        {
            int v = IndexOf(voiceId);
            return v >= 0 ? userVolume[v] : 1f;
        }

        /// <summary>Recent output level of a voice (RMS of its dry sound), for visuals.</summary>
        public float GetLevel(string voiceId)
        {
            int v = IndexOf(voiceId);
            return v >= 0 ? voices[v].Level : 0f;
        }

        /// <summary>
        /// How strongly each note (0 = C .. 11 = B) of a voice is sounding, 0 to 1, whatever its octave and
        /// volume. Follows the notes the music plays through their swell and fade, and leaves out yours.
        /// </summary>
        public float[] GetSounding(string voiceId) => voices[IndexOf(voiceId)].Sounding;

        public bool PlayingByHand { get; set; }
        const float ByHandAttack = 0.03f; // seconds: sounds at once, without a click

        public void TriggerVoice(string voiceId, int midi, float velocity, float pan, float voiceGain, float delaySec = 0f, int fifthMidi = -1)
        {
            int v = IndexOf(voiceId);
            if (v < 0) return;
            bool isPiano = voiceId == "piano";
            var c = circ ?? EnsoData.Circadian["off"];
            float effAttack = isPiano ? 0f : Math.Max(0.04f, attack * c.AttackMultiplier);
            if (PlayingByHand) effAttack = Math.Min(effAttack, ByHandAttack);
            float effRelease = Math.Max(0.15f, voiceRelease[v] * c.ReleaseMultiplier);
            float effSustain = Math.Max(0.05f, sustain);

            float baseGain = BaseGain[v];
            // A chord voicing passes a lower gain (×0.68); that scales its notes, as in triggerVoice().
            float noteGainScale = (Math.Abs(voiceGain - baseGain) > 0.01f) ? Js.Clamp(voiceGain / baseGain, 0.2f, 1.5f) : 1f;
            float styleTrim = style.VoiceTrim != null && style.VoiceTrim.TryGetValue(voiceId, out float tr) ? tr : 1f;
            float peakGain = Math.Max(0.0001f, velocity * 0.82f * noteGainScale * styleTrim * InstrumentTrim[v]);

            float otherMult = Math.Max(0, 1f + PianoCrossfade);
            float shimScale = !float.IsNaN(style.ShimmerBaseOctaveGain) ? style.ShimmerBaseOctaveGain / 0.28f : 1f;

            var p = new NoteParams
            {
                VoiceId = voiceId,
                Midi = midi,
                Freq = Theory.MidiToFreq(midi),
                Velocity = velocity,
                Pan = pan,
                PeakGain = peakGain,
                BaseGain = baseGain,
                Attack = effAttack,
                Sustain = effSustain,
                Release = effRelease,
                ShimmerScale = shimScale,
                ShimmerCrossfade = isPiano ? 1f : otherMult,
                Style = style,
                SampleRate = SampleRate,
                FifthMidi = fifthMidi >= 0 ? fifthMidi : voiceId == "drone" ? diatonicFifth(midi) : midi + 7
            };

            Note note;
            switch (voiceId)
            {
                case "pad": note = new PadNote(p); break;
                case "piano": note = new PianoNote(p, Piano); break;
                case "bell": note = new BellNote(p); break;
                case "choir": note = new ChoirNote(p); break;
                case "tape": note = new TapeNote(p); break;
                default: note = new DroneNote(p); break;
            }
            note.ByHand = PlayingByHand;
            long delaySamples = (long)(Math.Max(0, delaySec) * SampleRate);
            commands.Enqueue(() => StartNote(v, note, delaySamples));
        }

        // ================= audio thread =================

        double NoteTime(Note n) => Math.Max(0, (rendered - n.StartSample) / (double)SampleRate);

        void StartNote(int v, Note note, long delaySamples)
        {
            note.StartSample = rendered + delaySamples;
            var list = voices[v].Notes;
            if (note is PianoNote)
            {
                int recent = 0;
                long window = (long)(0.25 * SampleRate);
                foreach (var n in list) if (note.StartSample - n.StartSample < window) recent++;
                note.Headroom = 1f / (float)Math.Pow(Math.Max(1, recent + 1), 0.16);
            }
            // Too many overlapping notes: let the oldest that isn't already on its way out fade quickly. Yours make
            // room for each other sooner, so that dragging over many doesn't cut off the music or overload the headset.
            int yours = 0;
            foreach (var n in list) if (n.ByHand && !n.CutShort) yours++;
            bool own = note.ByHand && yours >= MaxNotesByHand;
            if (own || list.Count >= MaxNotesPerVoice)
            {
                var oldest = list.Find(n => !n.CutShort && (n.ByHand || !own));
                if (oldest != null)
                {
                    oldest.CutShort = true;
                    oldest.RescheduleRelease(NoteTime(oldest), 0.3f);
                }
            }
            list.Add(note);
        }

        void RenderBlock()
        {
            while (commands.TryDequeue(out var cmd)) cmd();

            Array.Clear(roomInL, 0, Block);
            Array.Clear(roomInR, 0, Block);
            Array.Clear(shim, 0, Block);
            float makeup = DirectMakeup;
            int ringIdx = (int)(rendered & (RingSize - 1));

            for (int v = 0; v < 6; v++)
            {
                var vc = voices[v];
                Array.Clear(vc.L, 0, Block);
                Array.Clear(vc.R, 0, Block);
                Array.Clear(voiceShim, 0, Block);
                for (int k = vc.Notes.Count - 1; k >= 0; k--)
                {
                    var n = vc.Notes[k];
                    n.Render(vc.L, vc.R, voiceShim, Block, rendered);
                    if (n.Done) vc.Notes.RemoveAt(k);
                }
                Array.Clear(sounding, 0, 12);
                foreach (var n in vc.Notes)
                    if (!n.ByHand) sounding[n.PitchClass] = Math.Max(sounding[n.PitchClass], n.Loudness(rendered));
                Array.Copy(sounding, vc.Sounding, 12);

                float vol = userVolume[v];
                float bus = BaseGain[v] * vol;
                // The shimmer follows the volume down, but never goes above the track's level.
                float shimVol = Math.Min(1f, vol);
                float sum = 0;
                var ringL = ring[v * 2];
                var ringR = ring[v * 2 + 1];
                for (int i = 0; i < Block; i++)
                {
                    float l = vc.FiltL.Process(vc.L[i]) * bus;
                    float r = vc.FiltR.Process(vc.R[i]) * bus;
                    roomInL[i] += l; roomInR[i] += r;
                    shim[i] += voiceShim[i] * shimVol;
                    sum += l * l + r * r;
                    ringL[ringIdx + i] = l * makeup;
                    ringR[ringIdx + i] = r * makeup;
                }
                vc.Level = (float)Math.Sqrt(sum / (2 * Block));
            }

            Room.Process(roomInL, roomInR, shim, roomOutL, roomOutR, Block);
            Array.Copy(roomOutL, 0, ring[RoomLeft], ringIdx, Block);
            Array.Copy(roomOutR, 0, ring[RoomRight], ringIdx, Block);
            rendered += Block;
        }

        double clockStart = double.NaN;

        /// <summary>
        /// Fill data with one channel's sound from this moment on Unity's audio clock. Called from Unity's
        /// audio thread. Going by the clock keeps the channels in step, whichever of them are asked for.
        /// </summary>
        public void ReadAt(double dspTime, int channel, float[] data, int frames)
        {
            lock (renderLock)
            {
                if (double.IsNaN(clockStart)) clockStart = dspTime;
                long pos = (long)Math.Round((dspTime - clockStart) * SampleRate);
                // After a pause, or if the clock was set back, carry on from here instead of catching up.
                if (pos - rendered > RingSize / 2 || pos < rendered - RingSize + Block)
                {
                    pos = rendered;
                    clockStart = dspTime - rendered / (double)SampleRate;
                }
                while (rendered < pos + frames) RenderBlock();
                var src = ring[channel];
                for (int i = 0; i < frames; i++) data[i] = src[(int)((pos + i) & (RingSize - 1))];
            }
        }
    }
}
