// Enso Soundscapes (Unity port) — connects the synth to Unity's audio system.
//
// Each synth channel plays through its own AudioSource. The source's clip is just a
// steady 1, which Unity fades and pans by position, and SynthChannel multiplies the
// result by the synth's sound. (A streaming AudioClip would be simpler, but Unity
// fills those about half a second ahead, so notes you play would come that late.)
// A voice uses two mono sources, one either side of its orb, so a
// stereo voice keeps its width but still sounds like it comes from the orb.
// The room (delay/reverb/shimmer) plays as a non-spatial stereo source.
//
// For true binaural (HRTF) placement, install Steam Audio and choose it under
// Project Settings > Audio > Spatializer Plugin (see README). Without a
// spatializer plugin Unity still pans and attenuates by position.
using Enso.Audio;
using UnityEngine;

namespace Enso.UnityApp
{
    public static class EnsoAudio
    {
        public const float MaxDistance = 30f;

        /// <summary>
        /// How much of Enso's own music comes through, 0 to 1. Only for places away from the moon, which fade it out and
        /// back in. Your master volume is MasterBus.Level, and that works on the other places' music too.
        /// </summary>
        public static float Ambience { get => ambience; set => ambience = Mathf.Clamp01(value); }
        static volatile float ambience = 1;

        /// <summary>Gain vs. distance (meters) for the orb sources: full level within 0.5 m.</summary>
        public static float Rolloff(float d) => d <= 0.5f ? 1f : 1f / (1f + 0.4f * (d - 0.5f));

        static AnimationCurve rolloffCurve;
        public static AnimationCurve RolloffCurve
        {
            get
            {
                if (rolloffCurve == null)
                {
                    rolloffCurve = new AnimationCurve();
                    float[] ds = { 0, 0.5f, 1, 1.5f, 2, 3, 4, 6, 8, 12, 16, 22, 30 };
                    foreach (float d in ds) rolloffCurve.AddKey(d / MaxDistance, Rolloff(d));
                    for (int i = 0; i < rolloffCurve.length; i++) rolloffCurve.SmoothTangents(i, 0);
                }
                return rolloffCurve;
            }
        }

        static AudioClip ones;
        static AudioClip Ones(int sampleRate)
        {
            if (ones != null) return ones;
            var data = new float[sampleRate];
            for (int i = 0; i < data.Length; i++) data[i] = 1f;
            ones = AudioClip.Create("enso-ones", data.Length, 1, sampleRate, false);
            ones.SetData(data, 0);
            return ones;
        }

        public static bool HasSpatializer => !string.IsNullOrEmpty(AudioSettings.GetSpatializerPluginName());

        /// <summary>A mono, positioned source that plays one synth channel.</summary>
        public static AudioSource SpatialChannel(Transform parent, string name, EnsoSynth synth, int channel)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = Ones(synth.SampleRate);
            go.AddComponent<SynthChannel>().Play(synth, channel, channel);
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 1f;
            src.dopplerLevel = 0f;
            src.spread = 0f;
            src.rolloffMode = AudioRolloffMode.Custom;
            src.maxDistance = MaxDistance;
            src.SetCustomCurve(AudioSourceCurveType.CustomRolloff, RolloffCurve);
            src.spatialize = HasSpatializer;
            src.spatializePostEffects = HasSpatializer; // after SynthChannel has put the sound in
            return src;
        }

        /// <summary>The non-spatial stereo room sound.</summary>
        public static AudioSource RoomChannel(Transform parent, EnsoSynth synth)
        {
            var go = new GameObject("Room (reverb + delay)");
            go.transform.SetParent(parent, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = Ones(synth.SampleRate);
            go.AddComponent<SynthChannel>().Play(synth, EnsoSynth.RoomLeft, EnsoSynth.RoomRight);
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.dopplerLevel = 0f;
            return src;
        }
    }

    /// <summary>
    /// Puts one or two of the synth's channels into the AudioSource beside it, by multiplying what the
    /// source plays. Runs on Unity's audio thread.
    /// </summary>
    public sealed class SynthChannel : MonoBehaviour
    {
        EnsoSynth synth;
        int left, right;
        float[] l = new float[2048], r = new float[2048];
        float heard = 1; // the ambience at the end of the last round

        /// <summary>The same channel twice plays it in both ears.</summary>
        public void Play(EnsoSynth s, int leftChannel, int rightChannel)
        {
            left = leftChannel;
            right = rightChannel;
            synth = s; // last, because the audio thread starts when it sees this
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (synth == null) return;
            int frames = data.Length / channels;
            if (l.Length < frames) { l = new float[frames]; r = new float[frames]; }
            double now = AudioSettings.dspTime; // the same for every source in one round of mixing
            synth.ReadAt(now, left, l, frames);
            if (right != left) synth.ReadAt(now, right, r, frames);
            var second = right != left ? r : l;
            float gain = heard, step = (EnsoAudio.Ambience - heard) / frames; // glides there, so that it doesn't click
            for (int i = 0; i < frames; i++)
            {
                gain += step;
                for (int c = 0; c < channels; c++)
                    data[i * channels + c] *= gain * (channels == 1 ? 0.5f * (l[i] + second[i]) : (c & 1) == 0 ? l[i] : second[i]);
            }
            heard = gain;
        }
    }

    /// <summary>Sits on the AudioListener: master peak limiter and master volume for the whole mix.</summary>
    public sealed class MasterBus : MonoBehaviour
    {
        public EnsoSynth Synth;
        MasterLimiter limiter;

        const string LevelKey = "enso.masterVolume";
        const float LoudestGain = 2f;                       // at the top of the slider, 6 dB up; it starts at 1, no change
        static readonly float StartLevel = Mathf.Sqrt(1 / LoudestGain);
        static float level = StartLevel, saveAt = float.MaxValue;

        /// <summary>Your master volume, 0 to 1 along the slider. Kept for the next time you start.</summary>
        public static float Level
        {
            get => level;
            set
            {
                level = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(LevelKey, level);
                saveAt = Time.unscaledTime + 1f; // writing to storage can take a moment, so not while the slider moves
            }
        }

        /// <summary>Silences everything without moving the slider. Always off when the app starts.</summary>
        public static bool Muted { get; set; }

        void Awake()
        {
            level = Mathf.Clamp01(PlayerPrefs.GetFloat(LevelKey, StartLevel));
            Muted = false;
            saveAt = float.MaxValue;
            EnsoAudio.Ambience = 1;
            limiter = new MasterLimiter(AudioSettings.outputSampleRate) { UserGain = Gain };
        }

        // Squared, because the ear hears loudness that way: the lower half of the slider is useful too.
        static float Gain => Muted ? 0 : LoudestGain * level * level;

        void Update()
        {
            if (Synth != null) limiter.Volume = Synth.MasterVolume;
            limiter.UserGain = Gain;
            if (Time.unscaledTime > saveAt) { saveAt = float.MaxValue; PlayerPrefs.Save(); }
        }

        void OnAudioFilterRead(float[] data, int channels) => limiter.Process(data, channels);
    }
}
