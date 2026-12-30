// Enso Soundscapes (Unity port) — one instrument, as a round metal orb in the room.
// Its sound plays from two sources placed either side of it (left and right
// channels), so moving the orb moves the instrument. Pull the trigger on the plates, from the front or the back,
// around its core to play a note, or hold it and drag to play every other one you cross. The trigger
// also plays any sound orbs behind it. The
// plates are a clock face of one octave: all twelve notes
// in order of pitch, rising counterclockwise with C at 12, or only the notes in the current
// key in the order of the circle of fifths, with its tonic at 12. Every note has its own color, from
// red for C to light violet for B, darker in the low octaves and lighter in the high ones.
// A white line marks where the octave starts.
// The notes that the music plays glow softly there for as long as they sound; yours flash.
// The bumper works the rest. Hold it anywhere on the orb and drag right for a higher octave or left for a
// deeper one, or drag up or down for the volume; all the way down is muted. The core in the middle shows both, like an
// airplane's artificial horizon: more ground is louder, more sky is quieter, and it banks with the octave. A click
// switches between all twelve notes and the key. CoreGesture.cs tells these apart. The core
// turns see-through while a drag is too slanted to be either, and for a moment after a missed click.
// The dial and the slider on its sides (OrbControls.cs) set the same two things with the trigger. In a stack, an orb
// uses and shows the octave and volume of the first one, unless its own switch says otherwise (OrbSettings.cs). Its dial
// and slider keep its own meanwhile.
// Its name and notes show above it while you point at it.
// The notes are like colored gel in light: you can see other orbs through them.
// Grip it anywhere, the notes too, to move the orb. It faces you until the other hand's
// thumbstick turns it, and turns back to you when that stick is pressed in. OrbStack.cs stacks them.
using System.Collections.Generic;
using Enso.Audio;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class VoiceOrb : MonoBehaviour, IHoverPoint, IPlayThrough, ISwitchHold
    {
        public string VoiceId;
        public Color Color;
        public float Spread = 0.35f; // half-width of the stereo pair, meters
        public Grabbable Grab { get; private set; }
        /// <summary>They light up on the edges where it will meet another orb.</summary>
        public SnapRing FrontRing { get; private set; }
        public SnapRing BackRing { get; private set; }

        /// <summary>Its own volume and octave, and its switch.</summary>
        public OrbSettings Settings { get; } = new OrbSettings();
        /// <summary>The orb whose volume and octave it uses: itself, or the first in its stack.</summary>
        VoiceOrb Source => Settings.From(Stack.Front.Settings) == Settings ? this : Stack.Front;
        /// <summary>It uses its own settings: it is by itself or first in its stack, or its switch is on.</summary>
        public bool OnItsOwn => Source == this;
        VoiceOrb lastSource;
        OrbControls controls;
        /// <summary>How far those have slid round the rim.</summary>
        public ControlTurn Controls { get; } = new ControlTurn();

        EnsoSynth synth;
        Conductor conductor;
        AudioSource srcL, srcR;
        Transform plates, sign;
        Collider coreHit, plateHit, wallHit;
        Material[] mats; // the metal and the core, and the notes
        TextMesh nameLabel, stateLabel;
        readonly TextMesh[] letters = new TextMesh[12];
        const float CalmFlash = 0.15f, CalmGlowSpeed = 0.6f; // while "Photosensitive safe" is checked: of the core's flash, and per second
        // And of the notes, in seconds from dark to fully lit and back. A note that comes again before it has faded just stays lit.
        const float CalmRise = 0.15f, CalmMusicRise = 0.3f, CalmFade = 2f;
        float level, glow, pulse, flash, fill, bank, aim, ownFill, ownOctave = 0.5f;
        int hotRegion = -1, hotFrame = -1;
        float[] sounding;                             // by pitch class: how strongly the music's notes sound
        readonly float[] played = new float[12];      // by pitch class: 1 when you play it, then fading
        readonly float[] musicLit = new float[12], playedLit = new float[12]; // the light of those two
        readonly Vector4[] glows = new Vector4[12], tints = new Vector4[12], oldTints = new Vector4[12]; // by region, for the shader
        readonly float[] octaves = new float[12];     // by region: which octave its note is in, 0 for the lowest there is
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

            mats = InstrumentBody.Create(transform);
            foreach (var mat in mats) Ui3D.SetColor(mat, Color);
            FrontRing = SnapRing.Create(transform, true, Color);
            BackRing = SnapRing.Create(transform, false, Color);

            // What you point at: a small disc for the core, a thin one for the plates just behind it, and a thick one for the wall.
            coreHit = InstrumentBody.Disc(transform, "Core", InstrumentBody.CoreRadius, -InstrumentBody.PlateFront - 0.012f, -InstrumentBody.PlateFront);
            plateHit = InstrumentBody.Disc(transform, "Plates", InstrumentBody.Radius, -InstrumentBody.PlateFront - 0.005f, -InstrumentBody.PlateFront + 0.005f);
            plates = plateHit.transform;
            wallHit = InstrumentBody.Disc(transform, "Wall", InstrumentBody.Radius, -InstrumentBody.PlateFront + 0.006f, InstrumentBody.WallBack);

            Grab = gameObject.AddComponent<Grabbable>();
            Grab.TurnsItself = true;
            Grab.Tilt = Tilt;
            Grab.Roll = Roll;
            Grab.Gripped = () => rollsBackward = SeenFromBehind;
            Grab.Dropped = () => Stack.LetGo(this);
            Stack = new OrbStack(this);
            sounding = synth.GetSounding(VoiceId);
            Settings.Shift = PlayerPrefs.GetInt(ShiftPref, 6 * PlayerPrefs.GetInt(OldShiftPref, 0));
            conductor.Prob.Voice(VoiceId).HandShift = Settings.Shift;
            Settings.Fill = Fill;
            Settings.SetCover(PlayerPrefs.GetInt(CoverPref, 0) != 0);
            Settings.SetLocal(PlayerPrefs.GetInt(LocalPref, 0) != 0);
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
            controls = OrbControls.Create(this);
            BuriedMarker.Create(Grab, def.Name, Color, InstrumentBody.Radius, 0.45f);

            srcL = EnsoAudio.SpatialChannel(transform.parent, def.Name + " L", synth, channelBase);
            srcR = EnsoAudio.SpatialChannel(transform.parent, def.Name + " R", synth, channelBase + 1);
            conductor.Prob.NotePlayed += OnNote;
        }

        /// <summary>False only stops drawing it. It keeps playing, and stays where it is.</summary>
        public bool Shown
        {
            set
            {
                if (!value) Grab.Drop();
                foreach (var part in GetComponentsInChildren<Renderer>(true)) part.forceRenderingOff = !value;
            }
        }

        string InKeyPref => "enso.inKeyOnly." + VoiceId;
        string ShiftPref => "enso.handSemitones." + VoiceId;
        string CoverPref => "enso.switchCover." + VoiceId;
        string LocalPref => "enso.localSettings." + VoiceId;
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
                if (Rolling) over = true; // it was measured in the old plates
                notesScale = scale;
                notes = Theory.ClockNotes(scale);
                strokes.Clear(); // the regions have moved
                strums.Clear();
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
        /// Colors each region by its note, whichever way they are laid out. Rolling the octave only makes
        /// them darker or lighter.
        /// </summary>
        void TintNotes()
        {
            int lowest = conductor.LowestByHand(VoiceId);
            low = int.MaxValue;
            high = 0;
            for (int i = 0; i < notes.Length; i++)
            {
                int midi = Theory.AtOrAbove(lowest, notes[i]);
                low = Mathf.Min(low, midi);
                high = Mathf.Max(high, midi);
                float octave = midi / 12 - LowestOctave;
                octaves[i] = freshNotes ? octave : Mathf.MoveTowards(octaves[i], octave, Time.deltaTime / ShadeSeconds);
                shown[i] = NoteColor(notes[i], octaves[i]);
                tints[i] = QualitySettings.activeColorSpace == ColorSpace.Linear ? shown[i].linear : shown[i];
            }
            freshNotes = false;
        }
        readonly Color[] shown = new Color[12]; // by region
        const int LowestOctave = 2;             // MIDI 24 to 35, C1 to B1
        const float MiddleOctave = 2.5f, ShadeSeconds = 0.3f, MostDark = 0.42f, MostLight = 0.5f;

        /// <summary>The color of this MIDI note, as on the sound orbs.</summary>
        public static Color NoteColor(int midi) => NoteColor(Js.Mod(midi, 12), midi / 12 - LowestOctave);

        /// <summary>A note's own color, darker below the middle octaves and whiter above them.</summary>
        static Color NoteColor(int note, float octave)
        {
            Color c = PitchColor(note / 11f);
            float up = Mathf.Clamp((octave - MiddleOctave) / MiddleOctave, -1f, 1f);
            c = up < 0 ? c * (1f + up * MostDark) : Color.Lerp(c, Color.white, up * MostLight);
            c.a = 1f;
            return c;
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

        void OnDestroy()
        {
            if (conductor != null) conductor.Prob.NotePlayed -= OnNote;
            OrbStack.Forget(this);
        }

        bool IsMuted { get { var v = conductor.Prob.Voice(VoiceId); return v != null && (v.UserMuted || v.Muted); } }

        void OnNote(string voiceId, int midi)
        {
            if (voiceId != VoiceId) return;
            pulse = 1f;
        }

        // ---------------- which way it faces ----------------

        const float TiltSpeed = 110f, ReturnSpeed = 240f; // degrees per second, with the stick all the way over
        const float StickDeadzone = 0.15f, StickCentered = 0.25f;
        const float SteepestFacing = 75f;    // from level, when it turns to face you
        const float BodyBelowEyes = 0.45f;   // the bottom of the ribs, in meters

        /// <summary>The orbs that it moves with. Never null while the app runs, even if it is by itself.</summary>
        public OrbStack Stack { get; set; }
        /// <summary>How far it has slid into its place in the stack, 0 to 1.</summary>
        public float Settled { get; set; } = 1f;
        /// <summary>It stays at the angle you turned it to, instead of facing you.</summary>
        public bool Tilted { get; private set; }
        /// <summary>The way it wants to face. In a stack, only the lead's counts.</summary>
        public Quaternion Way { get; private set; } = Quaternion.identity;
        /// <summary>How far its notes are turned from upright round its own middle, in degrees clockwise as you look at its front.</summary>
        public float Spin { get; set; }
        /// <summary>Whether it shows only the notes in the key, and how many notes that makes.</summary>
        public bool InKeyOnly => inKeyOnly;
        public int NoteCount => notes.Length;
        bool turning, stickReady = true;

        public void ShowKey(bool on)
        {
            if (inKeyOnly == on) return;
            inKeyOnly = on;
            flash = 1f;
            PlayerPrefs.SetInt(InKeyPref, on ? 1 : 0);
            LayOutNotes();
        }

        /// <summary>Level, and straight away from your body toward the orb. Seen from your body and not from your eyes, so looking up or down makes no difference.</summary>
        Vector3 Ahead()
        {
            Vector3 ahead = transform.position - (EnsoRig.HeadPosition + Vector3.down * BodyBelowEyes);
            ahead.y = 0;
            if (ahead.magnitude < 0.1f) // straight above or below you
            {
                ahead = Stack.Lead.Way * Vector3.forward;
                ahead.y = 0;
            }
            return ahead.sqrMagnitude > 1e-6f ? ahead.normalized : Vector3.forward;
        }

        /// <summary>
        /// The thumbstick of the hand that grips the orb rolls it like a wheel, whichever way it faces: on its own Z axis (the blue
        /// arrow in Unity), which runs through the middle of the knurled ring without touching it. Right is clockwise as you saw it when you gripped it, and
        /// stays that way until you let go, even if you see its other side by then.
        /// </summary>
        void Roll(float stick)
        {
            float turn = Mathf.Sign(stick) * TiltSpeed * Mathf.InverseLerp(StickDeadzone, 1f, Mathf.Abs(stick)) * Time.unscaledDeltaTime;
            Stack.Roll(rollsBackward ? -turn : turn);
        }
        bool rollsBackward;
        bool SeenFromBehind => Vector3.Dot(transform.position - EnsoRig.HeadPosition, transform.forward) < 0;

        /// <summary>
        /// How far its controls must be turned from its own upright, clockwise as you look at its front, for the dial to be at the left end of
        /// the level line through its middle and the slider at the right end. An orb that lies flat has no such line, so there it is your left and right.
        /// </summary>
        public float LevelAt(Quaternion facing)
        {
            Vector3 back = facing * Vector3.forward, up = Vector3.up;
            float lean = Vector3.Angle(back, Vector3.up);
            if (Mathf.Min(lean, 180f - lean) < FlatWithin) up = back.y > 0 ? -Ahead() : Ahead(); // face down, or face up
            up = Quaternion.Inverse(facing) * up;
            return Mathf.Atan2(up.x, up.y) * Mathf.Rad2Deg;
        }

        /// <summary>Turn back to face you, and keep facing you.</summary>
        public void FaceYou()
        {
            turning |= Tilted;
            Tilted = false;
            Stack.Level(this);
        }

        public void FaceLike(VoiceOrb other)
        {
            Tilted = other.Tilted;
            turning = other.turning;
            Way = other.Way;
        }

        /// <summary>From now on it wants to face this way. It stays so only if it is tilted.</summary>
        public void TurnTo(Quaternion way) => Way = way;

        /// <summary>Puts it back where it was in the last run.</summary>
        public void Restore(Vector3 at, Quaternion way, bool tilted, float spin, float controlsAt)
        {
            Controls.Put(controlsAt);
            transform.SetPositionAndRotation(at, way);
            Spin = spin;
            Way = way;
            Tilted = tilted;
        }

        /// <summary>
        /// The other hand's thumbstick while you grip the orb turns it like a gimbal, without end. Up and down turn it on an axis
        /// that runs the way your arms do when you hold them straight out: up tips its top away from you, down toward you.
        /// Left and right turn it on an upright axis. Pressing the stick in turns it back to face you.
        /// </summary>
        void Tilt(Vector2 stick, bool click)
        {
            var orb = Stack.Lead; // the whole stack turns with it
            float push = stick.magnitude;
            if (click)
            {
                orb.FaceYou();
                stickReady = false; // a press often pushes the stick a little too, so wait until it is let go
                return;
            }
            if (push < StickCentered) stickReady = true;
            if (!stickReady || push < StickDeadzone) return;

            Vector3 arms = Vector3.Cross(Vector3.up, Ahead());
            float turn = TiltSpeed * Mathf.InverseLerp(StickDeadzone, 1f, push) * Time.unscaledDeltaTime / push;
            orb.Way = Quaternion.Normalize(Quaternion.AngleAxis(-stick.x * turn, Vector3.up) * Quaternion.AngleAxis(stick.y * turn, arms) * orb.Way);
            orb.Tilted = true;
            orb.turning = false;
        }

        /// <summary>The rotation whose face looks this way, with 12 o'clock always at the top.</summary>
        static Quaternion Facing(Vector3 face)
        {
            float level = new Vector2(face.x, face.z).magnitude;
            float steep = Mathf.Clamp(Mathf.Atan2(face.y, level) * Mathf.Rad2Deg, -SteepestFacing, SteepestFacing);
            float around = Mathf.Atan2(-face.x, -face.z) * Mathf.Rad2Deg;
            return Quaternion.Euler(steep, around, 0);
        }

        /// <summary>Unless you turned it another way, it faces you.</summary>
        public void TurnToYou()
        {
            if (Tilted) return;
            Quaternion to = Facing(EnsoRig.HeadPosition - transform.position);
            Way = turning ? Quaternion.RotateTowards(Way, to, ReturnSpeed * Time.unscaledDeltaTime) : to;
            if (Quaternion.Angle(Way, to) < 0.5f) turning = false;
        }

        // ---------------- the core ----------------

        // How far to drag, in meters at an orb up to 2 m away. Farther off, the same turn of the wrist does the same.
        const float FullTurn = 0.45f, FullVolume = 0.3f, SameReach = 2f;
        const float MuteBelow = 0.03f, RollStrength = 0.3f, RollRumble = 0.35f, EndRumble = 0.6f;
        const float MissedSeconds = 0.25f, GhostIn = 0.06f, GhostOut = 0.2f;
        readonly CoreGesture gesture = new CoreGesture();
        Pointer rolling;      // the ray whose bumper holds the orb
        bool over;            // the notes changed under your hand, so the rest of this drag does nothing
        Vector2 dragFrom;
        float dragStart, missedUntil, ghost;
        int rollFrom, rollNote = -1;
        float splitStart, fillStart;
        bool Dragging(CoreGesture.Kind way) => rolling != null && !over && gesture.Now == way;
        bool Rolling => dialing != null && !over && OnItsOwn || Dragging(CoreGesture.Kind.Sideways) || Dragging(CoreGesture.Kind.Both);

        const string SlantedPref = "enso.slantedDrags";
        static int slanted = -1; // not read yet
        /// <summary>The advanced setting: one slanted drag changes the octave and the volume together, and one slanted push of the gripping hand's stick rolls and moves the orb.</summary>
        public static bool SlantedDrags
        {
            get
            {
                if (slanted < 0) slanted = PlayerPrefs.GetInt(SlantedPref, 0);
                return slanted > 0;
            }
            set
            {
                slanted = value ? 1 : 0;
                PlayerPrefs.SetInt(SlantedPref, slanted);
                PlayerPrefs.Save();
            }
        }

        /// <summary>
        /// The volume that it plays at, 0 to 1. Loudness grows with its square, so that the quiet
        /// half isn't squeezed into the bottom of the gauge. 0 is muted.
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

        // The bumper changes what you hear and what the core shows, so on an orb that follows it changes the first orb, and with it all that
        // follow. The dial and the slider are always the orb's own. While it follows, they only change what it goes back to.

        /// <summary>Plays at the volume and in the octave of its source.</summary>
        void UseSettings()
        {
            var from = Source;
            if (from != lastSource) over = true; // a drag that is under way was for the other settings
            lastSource = from;
            if (Mathf.Abs(Fill - from.Settings.Fill) > 1e-4f) Fill = from.Settings.Fill;
            int lowest = conductor.LowestByHand(from.VoiceId, from.Settings.Shift);
            if (conductor.LowestByHand(VoiceId) != lowest) conductor.SetLowestByHand(VoiceId, lowest);
        }

        void ChangeVolume(Pointer p, float to) => ChangeVolume(p, to, Source.Settings);

        void ChangeVolume(Pointer p, float to, OrbSettings whose)
        {
            if (to < MuteBelow) to = 0;
            float was = whose.Fill;
            whose.Fill = to;
            UseSettings();
            if (to != was && (to == 0 || to == 1f)) p.Rumble = EndRumble;
        }

        void ChangeLowest(int midi)
        {
            var from = Source;
            conductor.SetLowestByHand(from.VoiceId, midi);
            from.Settings.Shift = conductor.Prob.Voice(from.VoiceId).HandShift;
            UseSettings();
        }

        void SaveOctave()
        {
            PlayerPrefs.SetInt(ShiftPref, Settings.Shift);
            if (!OnItsOwn) PlayerPrefs.SetInt(Source.ShiftPref, Source.Settings.Shift);
            PlayerPrefs.Save();
        }

        // ---------------- the controls on its sides ----------------

        const float DialTravel = 0.6f; // meters of dragging sideways, at an orb up to 2 m away, from the lowest octave to the highest
        Pointer dialing;               // the ray whose trigger holds the dial
        Vector2 dialFrom;
        const float DialSpeed = 15f;   // semitones per second, with the stick all the way over
        bool dialOnStick;              // the stick has turned it in this pull, so moving your hand no longer counts
        float dialTurn;                // semitones, since the pull began

        /// <summary>A ray is on one of its controls, so its name and notes show.</summary>
        public void PointedAt()
        {
            hotFrame = Time.frameCount;
            hotRegion = -1;
            coreHover = false;
        }

        public void DialPress(Pointer p)
        {
            if (dialing != null || rolling != null || !Beside(p, out dialFrom)) return;
            dialing = p;
            dialOnStick = false;
            dialTurn = 0;
            StartRoll();
            rollFrom = OwnLowest;
        }

        /// <summary>stick: how far that hand's thumbstick is pushed right, -1 to 1.</summary>
        public void DialDrag(Pointer p, float stick)
        {
            if (dialing != p || over) return;
            float turn = notesScale != null ? 48f : 12f;
            if (stick != 0)
            {
                dialOnStick = true;
                // One slice past the ends, so that it surely gets there, but turns back at once.
                float slice = turn / notes.Length;
                dialTurn = Mathf.Clamp(dialTurn + StickAim.Speed(stick, StickDeadzone) * DialSpeed * Time.unscaledDeltaTime,
                    Conductor.LowestStart - rollFrom - slice, Conductor.HighestStart - rollFrom + slice);
            }
            else if (!dialOnStick)
            {
                if (!Beside(p, out Vector2 at)) return;
                dialTurn = (at.x - dialFrom.x) / DialTravel * (Conductor.HighestStart - Conductor.LowestStart);
            }
            if (OnItsOwn) RollTo(p, dialTurn / turn); else Preset(p, dialTurn / turn); // a full turn of the notes is four octaves in fifths, and one in order of pitch
        }

        int OwnLowest => conductor.LowestByHand(VoiceId, Settings.Shift);

        /// <summary>Turns the dial of an orb that follows: silent, and nothing but the dial moves.</summary>
        void Preset(Pointer p, float turns)
        {
            int steps = Mathf.RoundToInt(turns * notes.Length);
            int low = Conductor.Roll(notes, rollFrom, notesScale != null, ref steps);
            if (steps == 0) low = rollFrom;
            if (low == OwnLowest) return;
            Settings.Shift = conductor.ShiftFor(VoiceId, low);
            p.Rumble = RollRumble;
        }

        public void DialRelease(Pointer p)
        {
            if (dialing != p) return;
            dialing = null;
            SaveOctave();
        }

        /// <summary>Its own volume, 0 to 1.</summary>
        public float Volume => Settings.Fill;
        public void SlideVolume(Pointer p, float to) => ChangeVolume(p, to, Settings);

        public void SetCover(bool open)
        {
            Settings.SetCover(open);
            SaveSwitch();
        }

        public void SetLocal(bool on)
        {
            Settings.SetLocal(on);
            SaveSwitch();
        }

        void SaveSwitch()
        {
            over = true; // a drag that is under way was for the other settings
            PlayerPrefs.SetInt(CoverPref, Settings.CoverOpen ? 1 : 0);
            PlayerPrefs.SetInt(LocalPref, Settings.Local ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>A drag that changes the octave starts here.</summary>
        void StartRoll()
        {
            over = false;
            rollFrom = conductor.LowestByHand(VoiceId);
            splitStart = splitTo;
        }

        // The core and the letters are always upright, however the orb is rolled. On an orb that lies flat there is no
        // up, so there it means away from you, for how they are drawn and for the bumper.
        const float FlatWithin = 10f, FlatUntil = 13f, NorthSpeed = 500f; // degrees, and degrees per second
        bool flat;
        float north, dragUp; // north: the way up, in degrees clockwise from the orb's own 12 o'clock

        void FindNorth()
        {
            float lean = Vector3.Angle(transform.forward, Vector3.up); // 0 or 180 when it lies flat
            flat = Mathf.Min(lean, 180f - lean) < (flat ? FlatUntil : FlatWithin);
            Vector3 up = transform.InverseTransformDirection(flat ? Ahead() : Vector3.up);
            north = Mathf.MoveTowardsAngle(north, Mathf.Atan2(up.x, up.y) * Mathf.Rad2Deg, NorthSpeed * Time.unscaledDeltaTime);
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

        public void Switch(Pointer p)
        {
            if (rolling != null || dialing != null || !Beside(p, out dragFrom)) return;
            // Above your eyes, away from you is lower down.
            dragUp = flat && transform.position.y > EnsoRig.HeadPosition.y ? -1f : 1f;
            rolling = p;
            StartRoll();
            gesture.Free = SlantedDrags;
            gesture.Start();
            dragStart = Time.unscaledTime;
            fillStart = Fill;
        }

        public void SwitchDrag(Pointer p)
        {
            // Once the bumper is up, it's only waiting to see whether that was a bounce.
            if (rolling != p || over || !p.Bumper || !Beside(p, out Vector2 at)) return;
            var way = gesture.Move(Time.unscaledTime - dragStart, at.x - dragFrom.x, (at.y - dragFrom.y) * dragUp);
            // What it does depends only on where you are now, so one that turns out to be slanted or the other way undoes itself.
            if (way == CoreGesture.Kind.Upright || way == CoreGesture.Kind.Both)
                ChangeVolume(p, Mathf.Clamp01(fillStart + gesture.Up / FullVolume));
            else if (Mathf.Abs(Fill - fillStart) > 1e-4f) ChangeVolume(p, fillStart);
            if (Rolling) RollTo(p, gesture.Right / FullTurn);
            else if (conductor.LowestByHand(VoiceId) != rollFrom)
            {
                ChangeLowest(rollFrom);
                rollNote = -1;
            }
        }

        /// <summary>Right is higher and left is deeper, like the keys of a piano. In order of pitch, higher turns the white line counterclockwise; in fifths, clockwise.</summary>
        void RollTo(Pointer p, float turns)
        {
            bool fifths = notesScale != null;
            int want = Mathf.RoundToInt(turns * notes.Length), steps = want;
            int low = Conductor.Roll(notes, rollFrom, fifths, ref steps);
            if (steps != want) turns = steps / (float)notes.Length; // as far as it goes
            split = splitFrom = splitTo = splitStart + (fifths ? turns : -turns);
            splitMove = 1f;
            if (steps == 0) low = rollFrom;
            if (low == conductor.LowestByHand(VoiceId)) return;
            ChangeLowest(low);
            rollNote = low % 12; // the new lowest note plays quietly, so you hear where you are
            p.Rumble = RollRumble;
        }

        public void SwitchRelease(Pointer p)
        {
            if (rolling != p) return;
            rolling = null;
            if (!over)
                switch (gesture.End())
                {
                    case CoreGesture.Kind.Click:
                        Stack.ShowKey(!inKeyOnly);
                        break;
                    case CoreGesture.Kind.MissedClick:
                        missedUntil = Time.unscaledTime + MissedSeconds;
                        break;
                }
            SaveOctave();
        }

        // ---------------- the plates ----------------

        /// <summary>The region a ray hits, and where, or -1 past the rim or on the core. From behind, the ray goes in through the open back.</summary>
        int RegionAt(Pointer p, RaycastHit hit, out Vector2 at)
        {
            at = plates.InverseTransformPoint(hit.point);
            float facing = Vector3.Dot(hit.normal, plates.forward);
            bool on = hit.collider == plateHit && facing < -0.5f;
            if (hit.collider == wallHit && facing > 0.5f)
            {
                Vector3 from = plates.InverseTransformPoint(p.Origin), way = plates.InverseTransformDirection(p.Direction);
                if (way.z > -0.01f) return -1;
                at = from + way * ((-InstrumentBody.PlateFront - from.z) / way.z);
                on = at.magnitude > InstrumentBody.CoreRadius;
            }
            return on && at.magnitude <= InstrumentBody.Radius ? Theory.ClockRegion(at.x, at.y, notes.Length) : -1;
        }

        public void Hover(bool on) { }

        public void HoverAt(Pointer p, RaycastHit hit)
        {
            coreHover = hit.collider == coreHit;
            hotRegion = RegionAt(p, hit, out _);
            hotFrame = Time.frameCount;
        }

        // The trigger only plays notes, and PlayAt does that.
        public void Press(Pointer p, RaycastHit hit) { }
        public void Drag(Pointer p) { }
        public void Release(Pointer p) => strokes.Remove(p);

        // Dragging plays the regions you cross, even those passed between two frames, but none right next to the one
        // before it on this orb (Strum.cs). A fast sweep is
        // spread out a little so that it can be heard as separate notes. If you get too far ahead of the
        // sound, it skips some, but always plays the one you end on.
        const float NoteGap = 0.045f;  // seconds between notes at the fastest
        const int MostWaiting = 4;
        const float PastSeam = 0.1f;   // of a region: how far past a seam counts, so a shaky hand doesn't trill
        const int PathSteps = 24;

        struct Stroke { public Vector2 At; public int Region, Frame; } // Region: the last one crossed
        readonly Dictionary<Pointer, Stroke> strokes = new Dictionary<Pointer, Stroke>();
        readonly Dictionary<Pointer, Strum> strums = new Dictionary<Pointer, Strum>();
        readonly List<int> waiting = new List<int>();
        float nextNote;

        void PlayNow(int note, float strength = 0.75f)
        {
            played[note] = strength / 0.75f;
            conductor.PlayPitchClass(VoiceId, note, strength);
            nextNote = Time.unscaledTime + NoteGap;
        }

        public void PlayAt(Pointer p, RaycastHit hit, bool first)
        {
            int region = RegionAt(p, hit, out Vector2 to);
            if (first)
            {
                hotFrame = Time.frameCount;
                hotRegion = -1; // the notes flash instead
                coreHover = false;
            }
            if (region < 0)
            {
                strokes.Remove(p); // on the core or the wall: silent until you are back on the plates
                return;
            }
            if (!strums.TryGetValue(p, out Strum strum)) strums[p] = strum = new Strum();
            strum.On(p.Pulls, Time.unscaledTime);
            if (!strokes.TryGetValue(p, out Stroke s) || s.Frame < Time.frameCount - 1)
            {
                s = new Stroke { Region = region };
                if (!strum.Plays(region, notes.Length)) { }
                else if (Time.unscaledTime >= nextNote && waiting.Count == 0) PlayNow(notes[region]); else PlayNext(notes[region]);
            }
            else for (int i = 1; i <= PathSteps; i++)
            {
                Vector2 at = Vector2.Lerp(s.At, to, i / (float)PathSteps);
                int next = Theory.ClockRegion(at.x, at.y, notes.Length, s.Region, PastSeam);
                if (next == s.Region) continue;
                s.Region = next;
                if (strum.Plays(next, notes.Length)) PlayNext(notes[next]);
            }
            s.At = to;
            s.Frame = Time.frameCount;
            strokes[p] = s;
        }

        void PlayNext(int note)
        {
            if (waiting.Count >= MostWaiting) waiting.RemoveAt(waiting.Count - 1);
            waiting.Add(note);
        }

        public void StartAudio(double dspTime)
        {
            srcL.PlayScheduled(dspTime);
            srcR.PlayScheduled(dspTime);
        }

        const float SwingSeconds = 0.6f, PlayedSeconds = 1.3f;

        void LateUpdate()
        {
            OrbStack.PlaceAll();
            UseSettings();
            FindNorth();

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
            LightNotes();
            for (int i = 0; i < notes.Length; i++) glows[i] = new Vector4(musicLit[notes[i]], playedLit[notes[i]], 0, 0);
            TintNotes();
            wave = Mathf.MoveTowards(wave, 1f, Time.deltaTime / WaveSeconds);
            float follow = 1f - Mathf.Exp(-14f * Time.deltaTime);
            fill = Mathf.Lerp(fill, Fill, follow);
            // Level at the middle of the range.
            float octave = Mathf.InverseLerp(Conductor.LowestStart, Conductor.HighestStart, conductor.LowestByHand(VoiceId));
            bank = Mathf.Lerp(bank, (1f - octave * 2f) * MostBank, follow); // a deeper octave turns the horizon counterclockwise
            // The dial and the slider show its own settings, so they part from the core while it follows.
            ownFill = Mathf.Lerp(ownFill, Settings.Fill, follow);
            ownOctave = Mathf.Lerp(ownOctave, Mathf.InverseLerp(Conductor.LowestStart, Conductor.HighestStart, OwnLowest), follow);
            Controls.Move(Time.unscaledDeltaTime);
            controls.Show(ownOctave, ownFill, Controls.Now);

            bool muted = IsMuted, pointedAt = hotFrame == Time.frameCount;
            bool busy = pointedAt || rolling != null || Grab.Grabbed;
            aim = Mathf.MoveTowards(aim, busy ? 1f : 0f, Time.deltaTime / (busy ? 0.15f : 0.8f));
            bool unclear = Dragging(CoreGesture.Kind.Unclear) || Time.unscaledTime < missedUntil;
            ghost = Mathf.MoveTowards(ghost, unclear ? 1f : 0f, Time.unscaledDeltaTime / (unclear ? GhostIn : GhostOut));
            shownRoll = Mathf.MoveTowards(shownRoll, Rolling ? 1f : 0f, Time.deltaTime / 0.4f);
            Label(view, muted);

            mats[0].renderQueue = ghost > 0 ? AfterSky : -1; // so that there is something to see through the core
            float glowTo = Mathf.Clamp01(level * 0.8f + pulse * 0.3f);
            glow = Photosensitive.Safe ? Mathf.MoveTowards(glow, glowTo, CalmGlowSpeed * Time.deltaTime) : glowTo;
            foreach (var mat in mats)
            {
                Ui3D.SetColor(mat, muted ? new Color(0.42f, 0.43f, 0.46f) : Color);
                mat.SetFloat("_Fill", fill);
                mat.SetFloat("_Glow", muted ? 0 : glow);
                mat.SetFloat("_White", Photosensitive.Safe ? flash * CalmFlash : flash);
                mat.SetFloat("_Ghost", ghost);
                mat.SetFloat("_Aim", pointedAt && coreHover || rolling != null ? 1f : 0f);
                mat.SetFloat("_Bank", bank * Mathf.Deg2Rad);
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
                mat.SetVector("_North", new Vector4(Mathf.Sin(north * Mathf.Deg2Rad), Mathf.Cos(north * Mathf.Deg2Rad), 0, 0));
            }
        }

        const int AfterSky = 2600;
        const float WaveSeconds = 0.7f;
        const float MostBank = 60f; // degrees, at the lowest and highest octave. Instrument.cginc has it too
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
                if (Source != this) state = "Follows " + Source.nameLabel.text + ",  " + state;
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

            // A letter shows while its note sounds, and all of them do while you point here. Not at a slant, where they'd show through the core, or behind another orb in a stack.
            bool facing = Stack.Front == this && Vector3.Dot(view, transform.forward) > 0.6f && !Grab.Marker.Hiding && wave >= 1f;
            for (int i = 0; i < 12; i++)
            {
                float seen = facing && i < notes.Length ? Mathf.Max(aim * 0.9f, glows[i].x, glows[i].y) : 0;
                bool on = seen > 0.02f;
                if (letters[i].gameObject.activeSelf != on) letters[i].gameObject.SetActive(on);
                if (!on) continue;
                string letter = EnsoData.NoteNames[notes[i]];
                if (letters[i].text != letter) letters[i].text = letter;
                float a = i * 2 * Mathf.PI / notes.Length;
                letters[i].transform.localPosition = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0) * InstrumentBody.PlateRadius + Vector3.back * (InstrumentBody.PlateFront + 0.004f);
                letters[i].transform.localRotation = Quaternion.AngleAxis(-north, Vector3.forward);
                bool bright = !muted && (glows[i].x > 0.5f || glows[i].y > 0.4f); // otherwise you see the dark through it
                letters[i].color = Faded(bright ? new Color(0.03f, 0.03f, 0.05f) : Color.white, seen);
            }
        }

        /// <summary>The light follows the notes exactly, or while "Photosensitive safe" is checked, slowly enough that no note flashes.</summary>
        void LightNotes()
        {
            bool calm = Photosensitive.Safe;
            for (int i = 0; i < 12; i++)
            {
                musicLit[i] = calm ? Eased(musicLit[i], sounding[i], CalmMusicRise) : sounding[i];
                playedLit[i] = calm ? Eased(playedLit[i], played[i], CalmRise) : played[i];
            }
        }

        static float Eased(float now, float to, float rise) => Mathf.MoveTowards(now, to, Time.deltaTime / (to > now ? rise : CalmFade));

        static Color Faded(Color c, float alpha) => new Color(c.r, c.g, c.b, Mathf.Clamp01(alpha));
    }
}
