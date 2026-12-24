// Enso Soundscapes (Unity port) — connects the synth to Unity's audio system.
//
// Each synth channel plays through its own AudioSource, fed by a streaming
// AudioClip. A voice uses two mono sources, one either side of its orb, so a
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

        public static bool HasSpatializer => !string.IsNullOrEmpty(AudioSettings.GetSpatializerPluginName());

        /// <summary>A mono, positioned source that plays one synth channel.</summary>
        public static AudioSource SpatialChannel(Transform parent, string name, EnsoSynth synth, int channel)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var src = go.AddComponent<AudioSource>();
            int sr = synth.SampleRate;
            src.clip = AudioClip.Create("enso-" + name, sr * 10, 1, sr, true, data => synth.Read(channel, data));
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 1f;
            src.dopplerLevel = 0f;
            src.spread = 0f;
            src.rolloffMode = AudioRolloffMode.Custom;
            src.maxDistance = MaxDistance;
            src.SetCustomCurve(AudioSourceCurveType.CustomRolloff, RolloffCurve);
            src.spatialize = HasSpatializer;
            return src;
        }

        /// <summary>The non-spatial stereo room sound.</summary>
        public static AudioSource RoomChannel(Transform parent, EnsoSynth synth)
        {
            var go = new GameObject("Room (reverb + delay)");
            go.transform.SetParent(parent, false);
            var src = go.AddComponent<AudioSource>();
            int sr = synth.SampleRate;
            float[] l = new float[4096], r = new float[4096];
            src.clip = AudioClip.Create("enso-room", sr * 10, 2, sr, true, data =>
            {
                int frames = data.Length / 2;
                if (l.Length != frames) { l = new float[frames]; r = new float[frames]; }
                synth.Read(EnsoSynth.RoomLeft, l);
                synth.Read(EnsoSynth.RoomRight, r);
                for (int i = 0; i < frames; i++) { data[i * 2] = l[i]; data[i * 2 + 1] = r[i]; }
            });
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.dopplerLevel = 0f;
            return src;
        }
    }

    /// <summary>Sits on the AudioListener: master peak limiter and master volume for the whole mix.</summary>
    public sealed class MasterBus : MonoBehaviour
    {
        public EnsoSynth Synth;
        MasterLimiter limiter;

        void Awake() => limiter = new MasterLimiter(AudioSettings.outputSampleRate);
        void Update() { if (Synth != null) limiter.Volume = Synth.MasterVolume; }
        void OnAudioFilterRead(float[] data, int channels) => limiter.Process(data, channels);
    }
}
