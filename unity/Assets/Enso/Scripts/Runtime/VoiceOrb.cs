// Enso Soundscapes (Unity port) — one instrument, as a round metal orb in the room.
// Its sound plays from two sources placed either side of it (left and right
// channels), so moving the orb moves the instrument. Pull the trigger on the plates
// around its core to play a note, or hold it and drag to play each one you cross. The
// plates are a clock face of one octave: all twelve notes
// in order of pitch, rising counterclockwise with C at 12, or only the notes in the current
// key in the order of the circle of fifths, with its tonic at 12. The notes are tinted from
// dark red to light purple: from the lowest to the highest in order of pitch, and always from
// C to B in fifths. A white line marks where the octave starts.
// The notes that the music plays glow softly there for as long as they sound; yours flash.
// The core is the only control. Hold the trigger on it and drag sideways to roll the octave up or
// down, or drag up or down to fill it with light, which is the volume; empty is muted. A short pull
// switches between all twelve notes and the key. Its name and notes show above it while you point at it.
// Grip the core to move the orb. It faces you until the other hand's thumbstick tilts it,
// and turns back to you when that stick is pressed in.
using System.Collections.Generic;
using Enso.Audio;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class VoiceOrb : MonoBehaviour, IHoverPoint
    {
        public string VoiceId;
        public Color Color;
        public float Spread = 0.35f; // half-width of the stereo pair, meters
        public Grabbable Grab { get; private set; }

        EnsoSynth synth;
        Conductor conductor;
        AudioSource srcL, srcR;
        Transform plates, sign;
        Collider coreHit, plateHit;
        Material mat;
        TextMesh nameLabel, stateLabel;
        readonly TextMesh[] letters = new TextMesh[12];
        float level, pulse, flash, fill, aim;
        int hotRegion = -1, hotFrame = -1;
        float[] sounding;                             // by pitch class: how strongly the music's notes sound
        readonly float[] played = new float[12];      // by pitch class: 1 when you play it, then fading
        readonly Vector4[] glows = new Vector4[12], tints = new Vector4[12], oldTints = new Vector4[12]; // by region, for the shader
        readonly float[] heights = new float[12];     // by region: where its note is in the spectrum, 0 to 1
        int low, high;                                // the MIDI notes at the two ends
        bool freshNotes;
        float split, splitFrom, splitTo, splitMove = 1f; // where the white line is, in turns, and its latest swing
        int oldCount = 12;
        float wave = 1f;                              // how far the new plates have spread after a switch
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

            mat = InstrumentBody.Create(transform);
            Ui3D.SetColor(mat, Color);

            // What you point at: a ball for the core, and a flat square for the plates, whose corners do nothing.
            var ball = new GameObject("Core").AddComponent<SphereCollider>();
            ball.transform.SetParent(transform, false);
            ball.radius = InstrumentBody.CoreRadius;
            coreHit = ball;
            plates = new GameObject("Plates").transform;
            plates.SetParent(transform, false);
            plates.localPosition = new Vector3(0, 0, -InstrumentBody.PlateFront);
            var box = plates.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(InstrumentBody.Radius * 2, InstrumentBody.Radius * 2, 0.01f);
            plateHit = box;

            Grab = gameObject.AddComponent<Grabbable>();
            Grab.Handle = hit => hit.collider != plateHit;
            Grab.TurnsItself = true;
            Grab.Tilt = Tilt;
            sounding = synth.GetSounding(VoiceId);
            conductor.Prob.Voice(VoiceId).HandShift = PlayerPrefs.GetInt(ShiftPref, 6 * PlayerPrefs.GetInt(OldShiftPref, 0));
            inKeyOnly = PlayerPrefs.GetInt(InKeyPref, 0) != 0;
            LayOutNotes();
            split = splitFrom = splitTo;
            splitMove = 1f; // no swing at the start

            // Its name and notes, above it, for as long as you point at it.
            sign = new GameObject("Sign").transform;
            sign.SetParent(transform, false);
            nameLabel = Ui3D.Text(sign, def.Name, 0.032f, Ui3D.TextColor, new Vector3(0, 0.035f, 0));
            stateLabel = Ui3D.Text(sign, "", 0.024f, Ui3D.MutedText, Vector3.zero);
            for (int i = 0; i < 12; i++) letters[i] = Ui3D.Text(transform, "", 0.03f, Color.white, Vector3.zero);
            BuriedMarker.Create(Grab, def.Name, Color, InstrumentBody.Radius, 0.45f);

            srcL = EnsoAudio.SpatialChannel(transform.parent, def.Name + " L", synth, channelBase);
            srcR = EnsoAudio.SpatialChannel(transform.parent, def.Name + " R", synth, channelBase + 1);
            conductor.Prob.NotePlayed += OnNote;
        }

        string InKeyPref => "enso.inKeyOnly." + VoiceId;
        string ShiftPref => "enso.handSemitones." + VoiceId;
        string OldShiftPref => "enso.handShift." + VoiceId; // in half octaves, up to PR 37

        /// <summary>Follows the switch between all notes and the key, the key itself and the octave as they change.</summary>
        void LayOutNotes()
        {
            var scale = inKeyOnly ? conductor.CurrentScale : null;
            if (notes == null || scale != notesScale)
            {
                if (notes != null)
                {
                    oldCount = notes.Length;
                    tints.CopyTo(oldTints, 0);
                    wave = 0;
                }
                if (Rolling) drag = CoreDrag.Over; // it was measured in the old plates
                notesScale = scale;
                notes = Theory.ClockNotes(scale);
                strokes.Clear(); // the regions have moved
                freshNotes = true;
            }
            if (Rolling) return; // the line follows your hand
            float to = Theory.ClockSplit(notes, conductor.LowestByHand(VoiceId), scale != null);
            if (Mathf.Abs(Mathf.DeltaAngle(to * 360f, splitTo * 360f)) > 0.1f)
            {
                splitFrom = split;
                float way = Mathf.Repeat(to - split, 1f); // clockwise
                splitTo = split + (way <= 0.5f ? way : way - 1f);
                splitMove = 0;
            }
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
            pulse = 1f;
        }

        // ---------------- which way it faces ----------------

        const float TiltSpeed = 110f, ReturnSpeed = 240f; // degrees per second, with the stick all the way over
        const float StickDeadzone = 0.15f, StickCentered = 0.25f;
        const float SteepestTilt = 75f, FarthestTilt = 80f; // from level, and from facing you, so it never turns its back

        /// <summary>It stays at the angle you tilted it to, instead of facing you.</summary>
        public bool Tilted { get; set; }
        bool turning, stickReady = true;

        /// <summary>Turn back to face you, and keep facing you.</summary>
        public void FaceYou()
        {
            turning |= Tilted;
            Tilted = false;
        }

        /// <summary>
        /// The other hand's thumbstick while you grip the orb: its face turns the way you push, as you see it,
        /// faster the farther you push. Pressing the stick in turns it back to you.
        /// </summary>
        void Tilt(Vector2 stick, bool click)
        {
            float push = stick.magnitude;
            if (click)
            {
                FaceYou();
                stickReady = false; // a press often pushes the stick a little too, so wait until it is let go
                return;
            }
            if (push < StickCentered) stickReady = true;
            if (!stickReady || push < StickDeadzone) return;

            Vector3 toYou = (EnsoRig.HeadPosition - transform.position).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, -toYou).normalized, up = Vector3.Cross(-toYou, right);
            Vector3 way = (right * stick.x + up * stick.y) / push;
            float speed = TiltSpeed * Mathf.InverseLerp(StickDeadzone, 1f, push);
            Vector3 face = Quaternion.AngleAxis(speed * Time.unscaledDeltaTime, Vector3.Cross(toYou, way)) * -transform.forward;
            if (Vector3.Angle(face, toYou) > FarthestTilt) face = Vector3.RotateTowards(toYou, face, FarthestTilt * Mathf.Deg2Rad, 0);
            transform.rotation = Facing(face);
            Tilted = true;
            turning = false;
        }

        /// <summary>The rotation whose face looks this way, with 12 o'clock always at the top.</summary>
        static Quaternion Facing(Vector3 face)
        {
            float level = new Vector2(face.x, face.z).magnitude;
            float steep = Mathf.Clamp(Mathf.Atan2(face.y, level) * Mathf.Rad2Deg, -SteepestTilt, SteepestTilt);
            float around = Mathf.Atan2(-face.x, -face.z) * Mathf.Rad2Deg;
            return Quaternion.Euler(steep, around, 0);
        }

        void TurnToYou()
        {
            if (Tilted) return;
            Quaternion to = Facing(EnsoRig.HeadPosition - transform.position);
            transform.rotation = turning ? Quaternion.RotateTowards(transform.rotation, to, ReturnSpeed * Time.unscaledDeltaTime) : to;
            if (Quaternion.Angle(transform.rotation, to) < 0.5f) turning = false;
        }

        // ---------------- the core ----------------

        // How far to drag, in meters at an orb up to 2 m away. Farther off, the same turn of the wrist does the same.
        const float FullTurn = 0.45f, FullVolume = 0.3f, Slack = 0.02f, SameReach = 2f;
        const float MuteBelow = 0.03f, RollStrength = 0.3f, RollRumble = 0.35f, EndRumble = 0.6f;
        enum CoreDrag { Undecided, Octave, Volume, Over }
        Pointer rolling; // the ray whose trigger holds the core
        CoreDrag drag;
        Vector2 dragFrom;
        int rollFrom, rollNote = -1;
        float splitStart, fillStart, roll, rollStart;
        bool Rolling => rolling != null && drag == CoreDrag.Octave;

        /// <summary>
        /// How full of light the core is, 0 to 1, which is the volume. Loudness grows with its square, so that the quiet
        /// half isn't squeezed into the bottom of the ball. Empty is muted.
        /// </summary>
        float Fill
        {
            get => conductor.Prob.Voice(VoiceId).UserMuted ? 0 : Mathf.Sqrt(synth.GetVoiceVolume(VoiceId) / 2f);
            set
            {
                bool off = value < MuteBelow;
                conductor.Prob.Voice(VoiceId).UserMuted = off;
                synth.SetVoiceVolume(VoiceId, off ? 0 : value * value * 2f);
            }
        }

        /// <summary>Where a ray passes the orb, in meters right of and above its middle as you see it.</summary>
        bool Beside(Pointer p, out Vector2 at)
        {
            Vector3 view = (transform.position - EnsoRig.HeadPosition).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, view).normalized, up = Vector3.Cross(view, right);
            at = default;
            if (!new Plane(view, transform.position).Raycast(new Ray(p.Origin, p.Direction), out float far)) return false;
            Vector3 off = p.Origin + p.Direction * far - transform.position;
            at = new Vector2(Vector3.Dot(off, right), Vector3.Dot(off, up)) / Mathf.Max(1f, far / SameReach);
            return true;
        }

        void DragCore(Pointer p)
        {
            if (drag == CoreDrag.Over || !Beside(p, out Vector2 at)) return;
            Vector2 moved = at - dragFrom;
            if (drag == CoreDrag.Undecided)
            {
                if (moved.magnitude < Slack) return;
                drag = Mathf.Abs(moved.x) > Mathf.Abs(moved.y) ? CoreDrag.Octave : CoreDrag.Volume;
                dragFrom = at;
                rollFrom = conductor.LowestByHand(VoiceId);
                splitStart = split;
                rollStart = roll;
                fillStart = Fill;
                return;
            }
            if (drag == CoreDrag.Volume)
            {
                float was = Fill;
                Fill = Mathf.Clamp01(fillStart + moved.y / FullVolume);
                if (Fill != was && (Fill == 0 || Fill == 1f)) p.Rumble = EndRumble;
                return;
            }

            // Right is higher. That turns the line counterclockwise in order of pitch, and clockwise in fifths.
            bool fifths = notesScale != null;
            float turns = moved.x / FullTurn;
            int want = Mathf.RoundToInt(turns * notes.Length), steps = want;
            int low = Conductor.Roll(notes, rollFrom, fifths, ref steps);
            if (steps != want) turns = steps / (float)notes.Length; // as far as it goes
            roll = rollStart + turns;
            split = splitFrom = splitTo = splitStart + (fifths ? turns : -turns);
            splitMove = 1f;
            if (steps == 0) low = rollFrom;
            if (low == conductor.LowestByHand(VoiceId)) return;
            conductor.SetLowestByHand(VoiceId, low);
            rollNote = low % 12; // the new lowest note plays quietly, so you hear where you are
            p.Rumble = RollRumble;
        }

        void ReleaseCore()
        {
            if (drag == CoreDrag.Undecided)
            {
                inKeyOnly = !inKeyOnly;
                flash = 1f;
                PlayerPrefs.SetInt(InKeyPref, inKeyOnly ? 1 : 0);
            }
            else if (drag != CoreDrag.Volume) PlayerPrefs.SetInt(ShiftPref, conductor.Prob.Voice(VoiceId).HandShift);
            PlayerPrefs.Save();
            rolling = null;
        }

        // ---------------- the plates ----------------

        /// <summary>The region a ray hits, or -1 past the rim or from behind.</summary>
        int RegionAt(RaycastHit hit)
        {
            Vector2 at = plates.InverseTransformPoint(hit.point);
            bool on = hit.collider == plateHit && at.magnitude <= InstrumentBody.Radius && Vector3.Dot(hit.normal, plates.forward) < -0.5f;
            return on ? Theory.ClockRegion(at.x, at.y, notes.Length) : -1;
        }

        public void Hover(bool on) { }

        public void HoverAt(RaycastHit hit)
        {
            coreHover = hit.collider == coreHit;
            hotRegion = RegionAt(hit);
            if (coreHover || hotRegion >= 0) hotFrame = Time.frameCount;
        }

        public void Press(Pointer p, RaycastHit hit)
        {
            if (hit.collider == coreHit)
            {
                if (rolling != null || !Beside(p, out dragFrom)) return;
                rolling = p;
                drag = CoreDrag.Undecided;
                return;
            }
            int region = RegionAt(hit);
            if (region < 0) return;
            strokes[p] = new Stroke { At = plates.InverseTransformPoint(hit.point), Region = region };
            PlayNow(notes[region]);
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

        void PlayNow(int note, float strength = 0.75f)
        {
            played[note] = strength / 0.75f;
            conductor.PlayPitchClass(VoiceId, note, strength);
            nextNote = Time.unscaledTime + NoteGap;
        }

        public void Drag(Pointer p)
        {
            if (rolling == p) { DragCore(p); return; }
            if (!Physics.Raycast(p.Origin, p.Direction, out RaycastHit hit, 25f, ~0, QueryTriggerInteraction.Collide) || RegionAt(hit) < 0)
            {
                strokes.Remove(p); // over the core or past the rim: silent until you are back on the plates
                return;
            }
            hotFrame = Time.frameCount;
            hotRegion = -1; // the notes flash instead
            Vector2 to = plates.InverseTransformPoint(hit.point);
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

        public void Release(Pointer p)
        {
            strokes.Remove(p);
            if (rolling == p) ReleaseCore();
        }

        public void StartAudio(double dspTime)
        {
            srcL.PlayScheduled(dspTime);
            srcR.PlayScheduled(dspTime);
        }

        const float SwingSeconds = 0.6f, PlayedSeconds = 1.3f;

        void LateUpdate()
        {
            TurnToYou();

            // Keep the stereo pair either side of the orb as seen from where you are.
            Vector3 view = (transform.position - EnsoRig.HeadPosition).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, view).normalized;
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
            else if (rollNote >= 0 && Time.unscaledTime >= nextNote)
            {
                PlayNow(rollNote, RollStrength);
                rollNote = -1;
            }
            splitMove = Mathf.MoveTowards(splitMove, 1f, Time.deltaTime / SwingSeconds);
            split = Mathf.Lerp(splitFrom, splitTo, Mathf.SmoothStep(0, 1, splitMove));
            for (int i = 0; i < 12; i++) played[i] = Mathf.MoveTowards(played[i], 0, Time.deltaTime / PlayedSeconds);
            for (int i = 0; i < notes.Length; i++) glows[i] = new Vector4(sounding[notes[i]], played[notes[i]], 0, 0);
            TintNotes();
            wave = Mathf.MoveTowards(wave, 1f, Time.deltaTime / WaveSeconds);
            fill = Mathf.Lerp(fill, Fill, 1f - Mathf.Exp(-14f * Time.deltaTime));

            bool muted = IsMuted, pointedAt = hotFrame == Time.frameCount;
            bool busy = pointedAt || rolling != null || Grab.Grabbed;
            aim = Mathf.MoveTowards(aim, busy ? 1f : 0f, Time.deltaTime / (busy ? 0.15f : 0.8f));
            shownRoll = Mathf.MoveTowards(shownRoll, Rolling ? 1f : 0f, Time.deltaTime / 0.4f);
            Label(view, muted);

            Ui3D.SetColor(mat, muted ? new Color(0.42f, 0.43f, 0.46f) : Color);
            mat.SetFloat("_Fill", fill);
            mat.SetFloat("_Glow", muted ? 0 : Mathf.Clamp01(level * 0.8f + pulse * 0.3f));
            mat.SetFloat("_White", flash);
            mat.SetFloat("_Aim", pointedAt && coreHover || rolling != null ? 1f : 0f);
            mat.SetFloat("_Roll", roll);
            mat.SetFloat("_Rolling", shownRoll);
            mat.SetFloat("_Dim", muted ? 1f : 0f);
            mat.SetFloat("_Count", notes.Length);
            mat.SetFloat("_OldCount", oldCount);
            mat.SetFloat("_Wave", wave);
            mat.SetFloat("_Hot", pointedAt && !coreHover ? hotRegion : -1);
            mat.SetFloat("_Split", split);
            mat.SetFloat("_SplitGlow", Mathf.Max(shownRoll, Mathf.Sin(splitMove * Mathf.PI))); // wider while it swings
            mat.SetVectorArray("_Notes", glows);
            mat.SetVectorArray("_Tints", tints);
            mat.SetVectorArray("_OldTints", oldTints);
        }

        const float WaveSeconds = 0.7f;
        float shownRoll;
        int shownLow = -1, shownHigh = -1;
        string shownState;

        /// <summary>The words above the orb, and the letters on the plates.</summary>
        void Label(Vector3 view, bool muted)
        {
            sign.gameObject.SetActive(aim > 0.01f && !Grab.Marker.Hiding);
            if (sign.gameObject.activeSelf)
            {
                sign.SetPositionAndRotation(transform.position + Vector3.up * (InstrumentBody.Radius + 0.045f), Quaternion.LookRotation(view, Vector3.up));
                string state = conductor.Prob.Voice(VoiceId).UserMuted ? "Muted" : muted ? "Resting in this track"
                    : inKeyOnly ? conductor.CurrentScale.KeyLabel : "All 12 notes";
                if (state != shownState || low != shownLow || high != shownHigh)
                {
                    shownState = state;
                    shownLow = low;
                    shownHigh = high;
                    stateLabel.text = state + ",  " + Theory.MidiToNoteName(low) + " to " + Theory.MidiToNoteName(high);
                }
                nameLabel.color = Faded(Ui3D.TextColor, aim);
                stateLabel.color = Faded(Ui3D.MutedText, aim);
            }

            // A letter shows while its note sounds, and all of them do while you point here. Not at a slant, where they'd show through the core.
            bool facing = Vector3.Dot(view, transform.forward) > 0.6f && !Grab.Marker.Hiding && wave >= 1f;
            for (int i = 0; i < 12; i++)
            {
                float shown = facing && i < notes.Length ? Mathf.Max(aim * 0.9f, glows[i].x, glows[i].y) : 0;
                bool on = shown > 0.02f;
                if (letters[i].gameObject.activeSelf != on) letters[i].gameObject.SetActive(on);
                if (!on) continue;
                string letter = EnsoData.NoteNames[notes[i]];
                if (letters[i].text != letter) letters[i].text = letter;
                float a = i * 2 * Mathf.PI / notes.Length;
                letters[i].transform.localPosition = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0) * InstrumentBody.PlateRadius + Vector3.back * (InstrumentBody.PlateFront + 0.004f);
                bool bright = !muted && (heights[i] > 0.4f || glows[i].x > 0.5f || glows[i].y > 0.4f);
                letters[i].color = Faded(bright ? new Color(0.03f, 0.03f, 0.05f) : Color.white, shown);
            }
        }

        static Color Faded(Color c, float alpha) => new Color(c.r, c.g, c.b, Mathf.Clamp01(alpha));
    }
}
