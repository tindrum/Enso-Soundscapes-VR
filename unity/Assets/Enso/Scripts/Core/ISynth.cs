// Enso Soundscapes (Unity port) — what the music logic needs from the sound engine.
// Mirrors the AudioEngine methods the web version's generators call.
namespace Enso
{
    public interface ISynth
    {
        /// <summary>
        /// Play a note. delaySec schedules it slightly later (chord rolls); 0 = now. fifthMidi is the note the
        /// drone voice adds above it; -1 = the key's diatonic fifth.
        /// </summary>
        void TriggerVoice(string voiceId, int midi, float velocity, float pan, float voiceGain, float delaySec = 0f, int fifthMidi = -1);

        /// <summary>
        /// While true, notes are ones you are playing yourself: they start promptly instead of swelling
        /// in over seconds, and a blend between tracks doesn't cut them off.
        /// </summary>
        bool PlayingByHand { set; }

        void SetTrackStyle(string styleId);
        void SetGlobalAttack(float sec);
        void SetGlobalSustain(float sec);
        /// <summary>Also re-times the release of every sounding note, as the web version does.</summary>
        void SetGlobalRelease(float sec);
        /// <summary>Also re-times the release of that voice's sounding notes, as the web version does.</summary>
        void SetVoiceRelease(string voiceId, float sec);
        void SetCircadian(CircadianDef c);
        void SetMasterVolume(float v);
        void SetReverbMix(float v);
        void SetReverbDecay(float sec);
        void SetReverbShimmer(float v);
        void SetReverbDamping(float hz);
        void SetDelayMix(float v);
        void SetDelayTime(float sec);
        void SetDelayFeedback(float v);
        void SetDelayWow(float v);
        void ReleaseAll(float fastReleaseSec);
        /// <summary>The drone voice needs the key's diatonic fifth above each note.</summary>
        System.Func<int, int> DiatonicFifth { set; }
    }
}
