// Enso Soundscapes (Unity port) — one instrument as a glowing orb in the room.
// Its sound plays from two sources placed either side of it (left and right
// channels), so moving the orb moves the instrument. Tap the orb to play a
// note, grab it to move it, and use the volume slider and Mute button under it.
using Enso.Audio;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class VoiceOrb : MonoBehaviour
    {
        public string VoiceId;
        public Color Color;
        public float Spread = 0.35f; // half-width of the stereo pair, meters
        public Grabbable Grab { get; private set; }

        EnsoSynth synth;
        Conductor conductor;
        AudioSource srcL, srcR;
        Transform core, glow, ui;
        Material coreMat, glowMat;
        TextMesh noteLabel;
        float level, pulse;
        bool hover;

        public static readonly System.Collections.Generic.Dictionary<string, Color> Hues = new System.Collections.Generic.Dictionary<string, Color>
        {
            { "blue", new Color(0.541f, 0.706f, 0.973f) }, { "teal", new Color(0.310f, 0.820f, 0.773f) },
            { "purple", new Color(0.773f, 0.541f, 0.976f) }, { "green", new Color(0.506f, 0.788f, 0.584f) },
            { "orange", new Color(0.965f, 0.682f, 0.420f) }, { "yellow", new Color(0.992f, 0.839f, 0.388f) }
        };

        public static VoiceOrb Create(Transform parent, VoiceDef def, EnsoSynth synth, Conductor conductor, int channelBase)
        {
            var go = new GameObject("Orb " + def.Name);
            go.transform.SetParent(parent, false);
            var orb = go.AddComponent<VoiceOrb>();
            orb.Build(def, synth, conductor, channelBase);
            return orb;
        }

        void Build(VoiceDef def, EnsoSynth s, Conductor c, int channelBase)
        {
            VoiceId = def.Id;
            synth = s;
            conductor = c;
            Color = Hues.TryGetValue(def.Hue, out var col) ? col : Color.white;
            Spread = 0.2f + (float.IsNaN(def.PanSpread) ? 0.3f : def.PanSpread) * 0.5f;

            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "Core";
            sphere.transform.SetParent(transform, false);
            sphere.transform.localScale = Vector3.one * 0.16f;
            coreMat = Ui3D.Unlit(Color);
            sphere.GetComponent<MeshRenderer>().sharedMaterial = coreMat;
            core = sphere.transform; // its SphereCollider is the grab handle

            var halo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            halo.name = "Glow";
            Destroy(halo.GetComponent<Collider>());
            halo.transform.SetParent(transform, false);
            glowMat = Ui3D.Transparent(new Color(Color.r, Color.g, Color.b, 0.18f));
            halo.GetComponent<MeshRenderer>().sharedMaterial = glowMat;
            glow = halo.transform;

            Grab = gameObject.AddComponent<Grabbable>();
            Grab.OnTap = () => conductor.PluckVoice(VoiceId);
            Grab.OnHoverChanged = on => hover = on;

            // Label and controls on a small card under the orb.
            ui = new GameObject("Card").transform;
            ui.SetParent(transform, false);
            ui.localPosition = new Vector3(0, -0.2f, 0);
            Ui3D.Quad(ui, "Card", new Vector2(0.36f, 0.19f), Ui3D.PanelColor, new Vector3(0, -0.06f, 0.002f), true);
            Ui3D.Text(ui, def.Name, 0.03f, Ui3D.TextColor, new Vector3(0, 0.012f, -0.004f));
            noteLabel = Ui3D.Text(ui, "", 0.022f, Ui3D.MutedText, new Vector3(0, -0.022f, -0.004f));
            Ui3D.Slider(ui, 0.2f, new Vector3(-0.06f, -0.075f, 0),
                () => synth.GetVoiceVolume(VoiceId) / 2f,
                v => synth.SetVoiceVolume(VoiceId, v * 2f));
            Ui3D.Button(ui, new Vector2(0.09f, 0.04f), new Vector3(0.12f, -0.075f, 0),
                () => IsMuted ? "Muted" : "Mute",
                () => { var vs = conductor.Prob.Voice(VoiceId); vs.UserMuted = !vs.UserMuted; },
                () => IsMuted, 0.02f);
            Ui3D.Text(ui, "volume", 0.016f, Ui3D.MutedText, new Vector3(-0.06f, -0.12f, -0.004f));

            srcL = EnsoAudio.SpatialChannel(transform.parent, def.Name + " L", synth, channelBase);
            srcR = EnsoAudio.SpatialChannel(transform.parent, def.Name + " R", synth, channelBase + 1);
            conductor.Prob.NotePlayed += OnNote;
        }

        void OnDestroy() { if (conductor != null) conductor.Prob.NotePlayed -= OnNote; }

        bool IsMuted { get { var v = conductor.Prob.Voice(VoiceId); return v != null && (v.UserMuted || v.Muted); } }

        void OnNote(string voiceId, int midi)
        {
            if (voiceId != VoiceId) return;
            noteLabel.text = Theory.MidiToNoteName(midi);
            pulse = 1f;
        }

        public void StartAudio(double dspTime)
        {
            srcL.PlayScheduled(dspTime);
            srcR.PlayScheduled(dspTime);
        }

        void LateUpdate()
        {
            if (!Grab.Grabbed) EnsoRig.FaceViewer(transform);

            // Keep the stereo pair either side of the orb as seen from where you are.
            Vector3 right = transform.right;
            srcL.transform.position = transform.position - right * Spread;
            srcR.transform.position = transform.position + right * Spread;

            // Scaled so an orb glows as strongly at the quiet starting volume as at the track's full level.
            float target = Mathf.Clamp01(synth.GetLevel(VoiceId) * 5f / EnsoSynth.StartVolume);
            level = target > level ? Mathf.Lerp(level, target, 0.5f) : Mathf.Lerp(level, target, 0.05f);
            pulse = Mathf.MoveTowards(pulse, 0, Time.deltaTime * 1.5f);
            bool muted = IsMuted;
            float s = 0.16f * (1f + level * 0.5f + pulse * 0.12f);
            core.localScale = Vector3.one * s;
            glow.localScale = Vector3.one * s * (1.8f + level * 1.2f);
            Color c = muted ? new Color(0.42f, 0.43f, 0.46f) : Color.Lerp(Color * 0.75f, Color.white, Mathf.Clamp01(level * 0.6f + pulse * 0.3f));
            Ui3D.SetColor(coreMat, hover ? Color.Lerp(c, Color.white, 0.35f) : c);
            Ui3D.SetColor(glowMat, new Color(c.r, c.g, c.b, muted ? 0.05f : 0.12f + level * 0.25f));
        }
    }
}
