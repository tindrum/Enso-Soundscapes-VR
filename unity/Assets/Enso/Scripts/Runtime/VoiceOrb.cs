// Enso Soundscapes (Unity port) — one instrument as a glowing orb in the room.
// Its sound plays from two sources placed either side of it (left and right
// channels), so moving the orb moves the instrument. Pull the trigger on the halo
// around its core to play a note, or hold it and drag to play each one you cross. The
// halo is a clock face of one octave, as set on the card beside the orb: all twelve notes
// in order of pitch, rising counterclockwise with C at 12, or only the notes in the current
// key in the order of the circle of fifths, with its tonic at 12. The notes are tinted from
// dark red to light purple: from the lowest to the highest in order of pitch, and always from
// C to B in fifths. A white line marks where the octave starts, and swings round when the arrows on the card move it.
// The notes that the music plays glow softly there for as long as they sound; yours flash.
// The core itself is silent and just flashes. Grip the core or the card to move the orb.
// Press the bumper anywhere on the orb to show or hide the card.
using System.Collections.Generic;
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
        float level, pulse, flash;
        int hotRegion = -1, hotFrame = -1;
        float[] sounding;                             // by pitch class: how strongly the music's notes sound
        readonly float[] played = new float[12];      // by pitch class: 1 when you play it, then fading
        readonly Vector4[] glows = new Vector4[12], tints = new Vector4[12]; // by region, for the shader
        readonly float[] heights = new float[12];     // by region: where its note is in the spectrum, 0 to 1
        int low, high;                                // the MIDI notes at the two ends
        bool freshNotes;
        float split, splitFrom, splitTo, splitMove = 1f; // where the white line is, in turns, and its latest swing
        int splitWay;                                 // the way round it must swing next, or 0 for the shorter
        TextMesh rangeLabel;
        bool coreHover, inKeyOnly;
        int[] notes;          // clockwise from 12 o'clock
        ScaleDef notesScale;  // the key they were laid out for, or null for all twelve

        public static readonly Dictionary<string, Color> Hues = new Dictionary<string, Color>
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

            // The halo's clickable area is flat.
            haloHit = new GameObject("Halo Hit").transform;
            haloHit.SetParent(transform, false);
            haloHit.localPosition = new Vector3(0, 0, 0.02f);
            var box = haloHit.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(1, 1, 0.01f);
            haloBox = box;

            Grab = gameObject.AddComponent<Grabbable>();
            Grab.Handle = hit => hit.collider != haloBox;
            sounding = synth.GetSounding(VoiceId);
            conductor.Prob.Voice(VoiceId).HandShift = PlayerPrefs.GetInt(ShiftPref, 0);
            inKeyOnly = PlayerPrefs.GetInt(InKeyPref, 0) != 0;
            LayOutNotes();
            split = splitFrom = splitTo;
            splitMove = 1f; // no swing at the start

            // Label and controls on a small card to the right of the orb, clear of the halo at its biggest, so that
            // the card is never in the way of the notes. A stripe in the orb's color shows what it belongs to.
            ui = new GameObject("Card").transform;
            ui.SetParent(transform, false);
            ui.localPosition = new Vector3(0.62f, 0.1025f, 0);
            Ui3D.Quad(ui, "Card", new Vector2(0.36f, 0.275f), Ui3D.PanelColor, new Vector3(0, -0.1025f, 0.002f), true);
            Ui3D.Quad(ui, "Stripe", new Vector2(0.006f, 0.275f), Color, new Vector3(-0.183f, -0.1025f, 0.002f), false);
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
            ArrowButton.Create(ui, -1, new Vector3(-0.14f, -0.212f, 0), () => conductor.CanShiftHand(VoiceId, -1), () => ShiftOctave(-1));
            rangeLabel = Ui3D.Text(ui, "", 0.02f, Ui3D.TextColor, new Vector3(0, -0.212f, -0.004f));
            ArrowButton.Create(ui, 1, new Vector3(0.14f, -0.212f, 0), () => conductor.CanShiftHand(VoiceId, 1), () => ShiftOctave(1));
            ui.gameObject.SetActive(PlayerPrefs.GetInt(CardPref, 1) != 0);
            BuriedMarker.Create(Grab, def.Name, Color, 0.08f, 0.45f); // comes up high enough to clear the halo

            srcL = EnsoAudio.SpatialChannel(transform.parent, def.Name + " L", synth, channelBase);
            srcR = EnsoAudio.SpatialChannel(transform.parent, def.Name + " R", synth, channelBase + 1);
            conductor.Prob.NotePlayed += OnNote;
        }

        string InKeyPref => "enso.inKeyOnly." + VoiceId;
        string ShiftPref => "enso.handShift." + VoiceId;
        string CardPref => "enso.card." + VoiceId;

        /// <summary>The card with the name, volume and switches beside the orb. Remembered between runs.</summary>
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

        /// <summary>Follows the switch on the card, the key and the octave as they change.</summary>
        void LayOutNotes()
        {
            var scale = inKeyOnly ? conductor.CurrentScale : null;
            if (notes == null || scale != notesScale)
            {
                notesScale = scale;
                notes = Theory.ClockNotes(scale);
                strokes.Clear(); // the regions have moved
                freshNotes = true;
            }
            float to = Theory.ClockSplit(notes, conductor.LowestByHand(VoiceId), scale != null);
            if (Mathf.Abs(Mathf.DeltaAngle(to * 360f, splitTo * 360f)) > 0.1f)
            {
                splitFrom = split;
                float way = Mathf.Repeat(to - split, 1f); // clockwise
                splitTo = split + (splitWay > 0 || splitWay == 0 && way <= 0.5f ? way : way - 1f);
                splitMove = 0;
            }
            splitWay = 0;
        }

        /// <summary>Moves the notes you play here by half an octave, up or down.</summary>
        void ShiftOctave(int way)
        {
            conductor.ShiftHand(VoiceId, way);
            splitWay = inKeyOnly ? way : -way; // higher is counterclockwise in order of pitch, and clockwise in fifths
            PlayerPrefs.SetInt(ShiftPref, conductor.Prob.Voice(VoiceId).HandShift);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Colors each region by its note. In order of pitch, the colors run from the lowest note to the highest,
        /// and glide round with them when the octave moves. In fifths, every note keeps its own color.
        /// </summary>
        void TintNotes()
        {
            int lowest = conductor.LowestByHand(VoiceId);
            low = int.MaxValue;
            high = 0;
            foreach (int n in notes)
            {
                int midi = Theory.AtOrAbove(lowest, n);
                low = Mathf.Min(low, midi);
                high = Mathf.Max(high, midi);
            }
            for (int i = 0; i < notes.Length; i++)
            {
                float height = notesScale != null ? notes[i] / 11f : Mathf.InverseLerp(low, high, Theory.AtOrAbove(lowest, notes[i]));
                heights[i] = freshNotes ? height : Mathf.MoveTowards(heights[i], height, Time.deltaTime / SwingSeconds);
                Color c = PitchColor(heights[i]);
                tints[i] = QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;
            }
            freshNotes = false;
        }

        /// <summary>
        /// Round the spectrum from red for the longest sound waves to purple for the shortest, and steadily
        /// lighter on the way. The hues themselves aren't equally light, so each is darkened or whitened to fit.
        /// </summary>
        static Color PitchColor(float height)
        {
            Color c = Color.HSVToRGB(height * PurpleHue, 1f, 1f);
            float light = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            float want = Mathf.Lerp(Darkest, Lightest, Mathf.Pow(height, 0.75f));
            return want < light ? c * (want / light) : Color.Lerp(c, Color.white, (want - light) / (1f - light));
        }
        const float PurpleHue = 0.79f, Darkest = 0.2f, Lightest = 0.72f;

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
                strokes[p] = new Stroke { At = haloHit.InverseTransformPoint(hit.point), Region = RegionAt(hit) };
                PlayNow(notes[RegionAt(hit)]);
            }
        }

        // Dragging plays each region you cross, even those passed between two frames. A fast sweep is
        // spread out a little so that it can be heard as separate notes. If you get too far ahead of the
        // sound, it skips some, but always plays the one you end on.
        const float NoteGap = 0.045f;  // seconds between notes at the fastest
        const int MostWaiting = 4;
        const float PastSeam = 0.1f;   // of a region: how far past a seam counts, so a shaky hand doesn't trill
        const int PathSteps = 24;

        struct Stroke { public Vector2 At; public int Region; } // Region: the last one played, or -1
        readonly Dictionary<Pointer, Stroke> strokes = new Dictionary<Pointer, Stroke>();
        readonly List<int> waiting = new List<int>();
        float nextNote;

        void PlayNow(int note)
        {
            played[note] = 1f;
            conductor.PlayPitchClass(VoiceId, note);
            nextNote = Time.unscaledTime + NoteGap;
        }

        public void Drag(Pointer p)
        {
            if (!Physics.Raycast(p.Origin, p.Direction, out RaycastHit hit, 25f, ~0, QueryTriggerInteraction.Collide) || hit.collider != haloBox)
            {
                strokes.Remove(p); // over the core, the card or nothing: silent until you are back on the halo
                return;
            }
            Vector2 to = haloHit.InverseTransformPoint(hit.point);
            bool going = strokes.TryGetValue(p, out Stroke s);
            if (!going) s = new Stroke { At = to, Region = -1 };
            for (int i = 1; i <= PathSteps; i++)
            {
                Vector2 at = Vector2.Lerp(s.At, to, i / (float)PathSteps);
                int next = Theory.ClockRegion(at.x, at.y, notes.Length, s.Region, PastSeam);
                if (next == s.Region) continue;
                s.Region = next;
                if (waiting.Count >= MostWaiting) waiting.RemoveAt(waiting.Count - 1);
                waiting.Add(notes[next]);
            }
            s.At = to;
            strokes[p] = s;
        }

        public void Release(Pointer p) => strokes.Remove(p);

        public void StartAudio(double dspTime)
        {
            srcL.PlayScheduled(dspTime);
            srcR.PlayScheduled(dspTime);
        }

        const float SwingSeconds = 0.6f, PlayedSeconds = 1.3f;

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
            LayOutNotes();
            if (waiting.Count > 0 && Time.unscaledTime >= nextNote)
            {
                PlayNow(waiting[0]);
                waiting.RemoveAt(0);
            }
            splitMove = Mathf.MoveTowards(splitMove, 1f, Time.deltaTime / SwingSeconds);
            split = Mathf.Lerp(splitFrom, splitTo, Mathf.SmoothStep(0, 1, splitMove));
            for (int i = 0; i < 12; i++) played[i] = Mathf.MoveTowards(played[i], 0, Time.deltaTime / PlayedSeconds);
            for (int i = 0; i < notes.Length; i++) glows[i] = new Vector4(sounding[notes[i]], played[notes[i]], 0, 0);
            TintNotes();
            if (CardShown)
            {
                string range = "You play " + Theory.MidiToNoteName(low) + " to " + Theory.MidiToNoteName(high);
                if (rangeLabel.text != range) rangeLabel.text = range;
            }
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
            glowMat.SetVectorArray("_Notes", glows);
            glowMat.SetVectorArray("_Tints", tints);
            glowMat.SetFloat("_Tinted", muted ? 0.35f : 1f);
            glowMat.SetFloat("_Split", split);
            glowMat.SetFloat("_SplitGlow", Mathf.Sin(splitMove * Mathf.PI)); // brighter while it swings
            glowMat.SetFloat("_White", flash);
            glowMat.SetVector("_Facing", view);
        }
    }
}
