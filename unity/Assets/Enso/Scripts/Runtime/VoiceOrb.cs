// Enso Soundscapes (Unity port) — one instrument as a glowing orb in the room.
// Its sound plays from two sources placed either side of it (left and right
// channels), so moving the orb moves the instrument. Pull the trigger on the halo
// around its core to play one note. The halo is a clock face laid out as the circle
// of fifths: all twelve notes with C at 12, or only the notes in the current key with
// its tonic at 12, as set on the card under the orb. The core itself is silent and just
// flashes. Grip the core or the card to move the orb.
// Press the bumper anywhere on the orb to show or hide the card.
using Enso.Audio;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class VoiceOrb : MonoBehaviour, IHoverPoint, ISwitchable
    {
        public string VoiceId;
        public Color Color;
        public float Spread = 0.35f; // half-width of the stereo pair, meters
        public Grabbable Grab { get; private set; }

        EnsoSynth synth;
        Conductor conductor;
        AudioSource srcL, srcR;
        Transform core, glow, haloHit, ui;
        Collider coreHit, haloBox;
        Material coreMat, glowMat;
        TextMesh noteLabel;
        float level, pulse, flash, lit;
        int litRegion = -1, hotRegion = -1, hotFrame = -1;
        bool coreHover, inKeyOnly;
        int[] notes;          // clockwise from 12 o'clock
        ScaleDef notesScale;  // the key they were laid out for, or null for all twelve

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
            core = sphere.transform;
            // Its collider is what you point at. Naming the type here matters: a build leaves out parts of
            // Unity that no script mentions, and CreatePrimitive then makes a sphere without a collider.
            if (!sphere.TryGetComponent(out SphereCollider ball)) ball = sphere.AddComponent<SphereCollider>();
            ball.radius = 0.5f;
            coreHit = ball;

            var halo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            halo.name = "Glow";
            Destroy(halo.GetComponent<Collider>());
            halo.transform.SetParent(transform, false);
            glowMat = Ui3D.PearlHalo();
            halo.GetComponent<MeshRenderer>().sharedMaterial = glowMat;
            glow = halo.transform;

            // The halo's clickable area is flat and just behind the card, so a big halo never covers the card's controls.
            haloHit = new GameObject("Halo Hit").transform;
            haloHit.SetParent(transform, false);
            haloHit.localPosition = new Vector3(0, 0, 0.02f);
            var box = haloHit.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(1, 1, 0.01f);
            haloBox = box;

            Grab = gameObject.AddComponent<Grabbable>();
            Grab.Handle = hit => hit.collider != haloBox;
            inKeyOnly = PlayerPrefs.GetInt(InKeyPref, 0) != 0;
            LayOutNotes();

            // Label and controls on a small card under the orb.
            ui = new GameObject("Card").transform;
            ui.SetParent(transform, false);
            ui.localPosition = new Vector3(0, -0.2f, 0);
            Ui3D.Quad(ui, "Card", new Vector2(0.36f, 0.23f), Ui3D.PanelColor, new Vector3(0, -0.08f, 0.002f), true);
            Ui3D.Text(ui, def.Name, 0.03f, Ui3D.TextColor, new Vector3(0, 0.012f, -0.004f));
            noteLabel = Ui3D.Text(ui, "", 0.022f, Ui3D.MutedText, new Vector3(0, -0.022f, -0.004f));
            Ui3D.Slider(ui, 0.2f, new Vector3(-0.06f, -0.075f, 0),
                () => synth.GetVoiceVolume(VoiceId) / 2f,
                v => synth.SetVoiceVolume(VoiceId, v * 2f));
            Ui3D.Button(ui, new Vector2(0.09f, 0.04f), new Vector3(0.12f, -0.075f, 0),
                () => IsMuted ? "Muted" : "Mute",
                () => { var vs = conductor.Prob.Voice(VoiceId); vs.UserMuted = !vs.UserMuted; },
                () => IsMuted, 0.02f);
            BreakerButton.Create(ui, "Re-space", new Vector3(0.15f, -0.1225f, 0),
                () => conductor.Prob.Voice(VoiceId).Orbit.Uneven, () => conductor.Prob.Voice(VoiceId).Orbit.Respace());
            Ui3D.Text(ui, "volume", 0.016f, Ui3D.MutedText, new Vector3(-0.06f, -0.12f, -0.004f));
            Ui3D.Button(ui, new Vector2(0.33f, 0.035f), new Vector3(0, -0.168f, 0),
                () => inKeyOnly ? "Notes: only " + conductor.CurrentScale.KeyLabel : "Notes: all 12",
                () =>
                {
                    inKeyOnly = !inKeyOnly;
                    PlayerPrefs.SetInt(InKeyPref, inKeyOnly ? 1 : 0);
                    PlayerPrefs.Save();
                },
                () => inKeyOnly, 0.02f);
            ui.gameObject.SetActive(PlayerPrefs.GetInt(CardPref, 1) != 0);
            BuriedMarker.Create(Grab, def.Name, Color, 0.08f, 0.45f); // comes up high enough to clear the card

            srcL = EnsoAudio.SpatialChannel(transform.parent, def.Name + " L", synth, channelBase);
            srcR = EnsoAudio.SpatialChannel(transform.parent, def.Name + " R", synth, channelBase + 1);
            conductor.Prob.NotePlayed += OnNote;
        }

        string InKeyPref => "enso.inKeyOnly." + VoiceId;
        string CardPref => "enso.card." + VoiceId;

        /// <summary>The card with the name, volume and switches under the orb. Remembered between runs.</summary>
        public bool CardShown
        {
            get => ui.gameObject.activeSelf;
            set
            {
                ui.gameObject.SetActive(value);
                PlayerPrefs.SetInt(CardPref, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Follows the switch on the card, and the key as it changes.</summary>
        void LayOutNotes()
        {
            var scale = inKeyOnly ? conductor.CurrentScale : null;
            if (notes != null && scale == notesScale) return;
            notesScale = scale;
            notes = Theory.ClockNotes(scale);
            litRegion = -1;
        }

        void OnDestroy() { if (conductor != null) conductor.Prob.NotePlayed -= OnNote; }

        bool IsMuted { get { var v = conductor.Prob.Voice(VoiceId); return v != null && (v.UserMuted || v.Muted); } }

        void OnNote(string voiceId, int midi)
        {
            if (voiceId != VoiceId) return;
            noteLabel.text = Theory.MidiToNoteName(midi);
            pulse = 1f;
        }

        // ---------------- the bumper ----------------

        const float SwitchRumble = 0.6f;

        public void Switch(Pointer p)
        {
            if (Grab.Marker.Hiding) return; // the orb is under the ground, and only its circle can be seen
            CardShown = !CardShown;
            p.Rumble = SwitchRumble;
        }

        // ---------------- the trigger ----------------

        int RegionAt(RaycastHit hit)
        {
            Vector3 at = haloHit.InverseTransformPoint(hit.point);
            return Theory.ClockRegion(at.x, at.y, notes.Length);
        }

        public void Hover(bool on) { }

        public void HoverAt(RaycastHit hit)
        {
            coreHover = hit.collider == coreHit;
            hotRegion = hit.collider == haloBox ? RegionAt(hit) : -1;
            hotFrame = Time.frameCount;
        }

        public void Press(Pointer p, RaycastHit hit)
        {
            if (hit.collider == coreHit) flash = 1f;
            else if (hit.collider == haloBox)
            {
                litRegion = RegionAt(hit);
                lit = 1f;
                conductor.PlayPitchClass(VoiceId, notes[litRegion]);
            }
        }

        public void Drag(Pointer p) { }
        public void Release(Pointer p) { }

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
            flash = Mathf.MoveTowards(flash, 0, Time.deltaTime * 4f);
            lit = Mathf.MoveTowards(lit, 0, Time.deltaTime * 1.5f);
            LayOutNotes();
            bool muted = IsMuted;
            float s = 0.16f * (1f + level * 0.5f + pulse * 0.12f);
            core.localScale = Vector3.one * s;
            float haloSize = s * (1.8f + level * 1.2f);
            glow.localScale = Vector3.one * haloSize;
            // The clickable area stands upright. Seen from above or below it would look squashed, so stretch it to match the round halo.
            Vector3 view = transform.position - EnsoRig.HeadPosition;
            float upright = Mathf.Max(0.3f, new Vector2(view.x, view.z).magnitude / Mathf.Max(0.01f, view.magnitude));
            haloHit.localScale = new Vector3(haloSize, haloSize / upright, 1);
            Color c = muted ? new Color(0.42f, 0.43f, 0.46f) : Color.Lerp(Color * 0.75f, Color.white, Mathf.Clamp01(level * 0.6f + pulse * 0.3f));
            bool pointedAt = hotFrame == Time.frameCount;
            Ui3D.SetColor(coreMat, Color.Lerp(c, Color.white, Mathf.Max(flash, pointedAt && coreHover ? 0.35f : 0)));

            Ui3D.SetColor(glowMat, c);
            glowMat.SetFloat("_Strength", muted ? 0.35f : 0.8f + level * 1.2f);
            glowMat.SetFloat("_Core", s / haloSize);
            glowMat.SetFloat("_Count", notes.Length);
            glowMat.SetFloat("_Hot", pointedAt ? hotRegion : -1);
            glowMat.SetFloat("_Lit", litRegion);
            glowMat.SetFloat("_LitAmount", lit);
            glowMat.SetFloat("_White", flash);
            glowMat.SetVector("_Facing", view);
        }
    }
}
