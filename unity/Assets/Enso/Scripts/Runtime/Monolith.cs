// Enso Soundscapes (Unity port) — the guide. A green dome pulses on Hatch 6, behind where you
// start. The trigger or the bumper on it calls up a black monolith beyond the hatch, and
// the guide scrolls up its face. The bumper on the monolith pauses the text and starts it again.
// Hold the trigger on it and drag to move the text by hand; that never moves the monolith.
// The trigger or the bumper on the hatch puts it away.
// It comes and goes in a barrier of blue light, one unit of its 1 x 4 x 9 to a square.
// When the energy beams from the sun to Planet X come around, it leaves by itself, slowly: the squares
// stay on it and turn from blue to yellow, orange and red first. The hatch goes dark until they are past.
//
// You can't walk or teleport up against it. If it is built around you, you are held inside, where it is dark and only
// bright things show through. Stay there for a minute and a journey begins, once in every run: the light show
// (StargateShow.cs), then the bedroom (Bedroom.cs), and out through its doorway to where the monolith stands,
// which has no text until it is put away and brought back. Until then the Mandelbrot set is on its front, zooming in without
// end (MonolithFractal.cs). Hold the trigger on it to steer. The bumper stops it, and then it only moves while you steer.
// Steer so far into the black that it fills most of the front, and there is no way back: it goes on until all is black, and the monolith is plain from then on.
// For now, SetFirst below puts the Mandelbrot set there from the start instead of the guide.
// The words are in Resources/EnsoGuide/monolith-guide.txt.
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class Monolith : MonoBehaviour, IHoverPoint, ISwitchable
    {
        /// <summary>
        /// For now, the Mandelbrot set takes the place of the guide: it starts each time the monolith has arrived, without the journey, and only the back answers
        /// a shot with the shield. Set this to false to have the guide back: then the set comes only after the journey, and every other side has the shield.
        /// The guide's words wait in Resources/EnsoGuide/monolith-guide.txt.
        /// </summary>
        public static readonly bool SetFirst = true;

        // The sides are 1 : 4 : 9, the squares of 1, 2 and 3, as in Arthur C. Clarke's novel. It is as tall as the
        // film's, 10 feet 9 inches. The film's was thinner.
        const float Height = 3.28f, Unit = Height / 9, Width = 4 * Unit, Depth = Unit;
        // Where it stands, seen from the middle of the room: between the third ring and the fourth, so that no
        // planet flies through it. It is turned far enough to show a little of one side from there.
        const float Bearing = 180f, FromMiddle = 3.95f, Turned = 24f; // degrees, meters, degrees
        /// <summary>The middle of its place on the floor, and which way its width runs. The ground has craters there (MoonGround.cs).</summary>
        public static Vector3 Place => Quaternion.Euler(0, Bearing, 0) * Vector3.forward * FromMiddle;
        public static Vector3 Along => Quaternion.Euler(0, Bearing + Turned, 0) * Vector3.right;
        const float Buried = 0.1f;                              // meters of it below the ground

        // The barrier's timing, seconds. What happens in between is in Monolith.cginc.
        const float ArriveSeconds = 4.4f, LeaveSeconds = 4.7f;
        const float SolidAt = 2.7f;                             // the monolith is complete, or completely covered
        const float SolidFrom = 1.2f, GoneFrom = 3f;            // it starts to fill in, or its cover to blink out

        // Making way for the energy beams. Its cover waits, and changes color, before it blinks out.
        const float StayBlue = 120f, ToYellow = 60f, ToRed = 60f, StayRed = 30f; // seconds
        const float CoverSeconds = StayBlue + ToYellow + ToRed + StayRed;
        const float CoverFrom = 2.9f;                           // when the wait starts: covered, and not blinking out yet
        // Tools/monolith_sound.py makes the sound of its shield giving way, and has the same time for the strain before that.
        const float Strain = 1.5f, StrainHeat = 1.95f;          // seconds, and how red the cover must be for the sound
        const float BreakLoudness = 0.8f, BreakNear = 4f, BreakFar = 40f; // full volume up to BreakNear meters away
        const float BeamClearance = 1f;                         // meters between the beams and its nearest corner: as far as orbs explode
        const float Spare = 10f;                                // seconds left over, in case it was still arriving

        // Around it and inside it.
        const float KeepAway = 0.3f;                            // meters from its sides that you can walk or teleport to
        const float SideRoom = 0.13f, FaceRoom = 0.12f;         // the same from inside: to its narrow sides, and to its front and back
        const float DarkFrom = 2.5f, DarkAt = 4.2f;             // seconds: when it gets dark inside, as the squares clear
        const float JourneyAfter = 30f;                         // seconds inside

        // ---- the text, in meters, with heights from the foot of the monolith ----
        const float LetterSize = 0.07f, Margin = 0.1f;
        const float WindowBottom = 0.66f, WindowTop = 3.16f, FadeOver = 0.2f;
        const float StartTop = 2.6f;                            // the top of the text when it starts
        const float EndBottom = 1.5f;                           // and its bottom when it stops
        const float ScrollSpeed = 0.035f;                       // meters per second
        const float WaitFirst = 2f, TextIn = 0.6f, TextOut = 0.3f; // seconds
        const float FootSize = 0.044f, FootFirst = 0.48f, FootSecond = 0.39f;

        const float Knock = 0.7f, KnockSeconds = 0.1f, Crackle = 0.45f;

        enum State { In, Arriving, Out, Leaving }
        State state = State.In;
        enum Journey { None, Lights, Room }
        Journey journey = Journey.None;
        bool travelled;     // there is one journey in every run
        bool blank;         // no text, since the journey
        bool held;          // it was built around you, so you can't get out
        bool confined;      // only the way out is left to use
        float insideFor;    // seconds
        SlabLimits limits;
        MonolithFractal fractal;
        Vector2 steerAt;    // on the front, in meters from its middle
        MeshRenderer slab, barrier, shield, inside;
        BoxCollider box;
        Material slabMat, barrierMat, shieldMat, insideMat;
        Mesh cube;
        GuideLetters page, playing, pausedLine, below;
        HatchDome dome;
        AudioSource breaking;
        BeamZone zone;
        float cover;        // how long the cover waits this time, seconds: 0 when you put the monolith away
        float age, shown, read, longest, wait, knockUntil;
        ButtonWords.Kind written; // which words the text uses, see ButtonWords
        bool paused;
        Pointer dragger;
        float dragHeight, dragged;

        // Where it was shot: the middle of the square, in units, and how far the shield is up there, 0 to 1. See Struck in Monolith.cginc.
        const int Hits = 8;                                     // at once; as in Monolith.cginc
        const float ShieldRises = 0.25f, ShieldStays = 0.6f, ShieldFalls = 1.1f; // seconds. Slow enough that fast shooting doesn't make it flash
        const float IsDrag = 0.05f;                             // meters along the face that make a pull a drag, not a shot
        static readonly Vector3 Units = new Vector3(4, 9, 1);
        readonly Vector4[] hits = new Vector4[Hits];
        readonly float[] stays = new float[Hits];               // seconds until each starts to go
        int lastHit, dragHit;                                   // the latest, and the one that a drag began with

        static readonly int PlaceId = Shader.PropertyToID("_Monolith"), ShadeId = Shader.PropertyToID("_MonolithShade"),
            AgeId = Shader.PropertyToID("_Age"), HeatId = Shader.PropertyToID("_Heat"), ClockId = Shader.PropertyToID("_Clock"),
            InsideId = Shader.PropertyToID("_Inside"), DarkId = Shader.PropertyToID("_Dark"), LeavingId = Shader.PropertyToID("_Leaving"), HitsId = Shader.PropertyToID("_Hits");

        public static Monolith Create(Transform parent)
        {
            var go = new GameObject("Monolith");
            go.transform.SetParent(parent, false);
            var m = go.AddComponent<Monolith>();
            m.Build(parent);
            return m;
        }

        void Build(Transform parent)
        {
            Vector3 outward = Quaternion.Euler(0, Bearing, 0) * Vector3.forward, at = outward * FromMiddle;
            transform.rotation = Quaternion.Euler(0, Bearing + Turned, 0);
            // Sunk below the lowest ground under its corners, so that none of its foot shows.
            at.y = float.MaxValue;
            var corners = new double[8];
            for (int i = 0; i < 4; i++)
            {
                Vector3 corner = at + transform.rotation * new Vector3(i % 2 == 0 ? Width / 2 : -Width / 2, 0, i < 2 ? Depth / 2 : -Depth / 2);
                corners[2 * i] = corner.x;
                corners[2 * i + 1] = corner.z;
                at.y = Mathf.Min(at.y, MoonGround.LandAt(corner.x, corner.z));
            }
            at.y -= Buried;
            zone = new BeamZone(corners, Bearing, BeamClearance);
            transform.position = at;

            cube = Cube();
            slabMat = Load("EnsoMonolith", "the monolith is plain black") ?? Ui3D.Unlit(Color.black);
            slab = Box("Slab", slabMat);
            barrierMat = Load("EnsoMonolithBarrier", "the monolith comes and goes without its barrier");
            if (barrierMat != null)
            {
                barrier = Box("Barrier", barrierMat);
                shieldMat = new Material(barrierMat);
                shieldMat.SetFloat("_Shield", 1);
                shield = Box("Shield", shieldMat);
                shield.enabled = false;
            }

            insideMat = Load("EnsoMonolithInside", "it isn't dark inside the monolith");
            if (insideMat != null) inside = Box("Inside", insideMat);
            limits = new SlabLimits(at.x, at.z, transform.right.x, transform.right.z, Width / 2, Depth / 2);
            EnsoRig.Instance.Locomotion.Limit = Limit;

            box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0, Height / 2, 0);
            box.size = new Vector3(Width, Height, Depth);

            fractal = MonolithFractal.Create(transform, Width, Height, Depth);
            page = Letters("Guide", -Column / 2, 0);
            playing = Letters("Playing", 0, FootFirst);
            pausedLine = Letters("Paused", 0, FootFirst);
            below = Letters("Below", 0, FootSecond);
            Write();
            page.Material.SetVector("_Window", new Vector4(at.y + WindowBottom, at.y + WindowTop, FadeOver, 0));

            breaking = slab.gameObject.AddComponent<AudioSource>();
            breaking.clip = Resources.Load<AudioClip>("EnsoMonolithBreak");
            breaking.playOnAwake = false;
            breaking.spatialBlend = 1;
            breaking.dopplerLevel = 0;
            breaking.volume = BreakLoudness;
            breaking.minDistance = BreakNear;
            breaking.maxDistance = BreakFar;

            dome = HatchDome.Create(parent, "Hatch 6 Dome", MoonGround.GuideHatch, Toggle);
            Draw();
        }

        static Material Load(string shaderName, string without)
        {
            var shader = Resources.Load<Shader>(shaderName);
            if (shader != null) return new Material(shader);
            Debug.LogWarning("[Enso] " + shaderName + " shader not found, so " + without + ".");
            return null;
        }

        MeshRenderer Box(string name, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0, Height / 2, 0);
            go.transform.localScale = new Vector3(Width, Height, Depth);
            go.AddComponent<MeshFilter>().sharedMesh = cube;
            var shape = go.AddComponent<MeshRenderer>();
            shape.sharedMaterial = material;
            material.SetVector("_Size", new Vector4(Width, Height, Depth, 0));
            return shape;
        }

        GuideLetters Letters(string name, float x, float y)
        {
            var g = GuideLetters.Create(transform, name);
            g.transform.localPosition = new Vector3(x, y, -Depth / 2 - 0.002f);
            return g;
        }

        const float Column = Width - 2 * Margin;

        /// <summary>Sets all the text, naming the buttons that your controllers have.</summary>
        void Write()
        {
            written = ButtonWords.Now;
            var file = Resources.Load<TextAsset>("EnsoGuide/monolith-guide");
            if (file == null) Debug.LogWarning("[Enso] monolith-guide.txt is missing from Resources/EnsoGuide, so the monolith is blank.");
            var text = new GuideText(file != null ? ButtonWords.Fit(file.text) : "", LetterSize, Column, GuideLetters.Advance);
            page.Set(text.Letters);
            longest = Mathf.Max(0, text.Height - (StartTop - EndBottom));
            read = Mathf.Min(read, longest);
            void Foot(GuideLetters g, string line) => g.Set(GuideText.OneLine(line, FootSize, Ink.Small, GuideLetters.Advance));
            Foot(playing, text.Playing);
            Foot(pausedLine, text.Paused);
            Foot(below, text.Below);
        }

        void OnDestroy()
        {
            Destroy(cube);
            Destroy(slabMat);
            if (barrierMat != null) Destroy(barrierMat);
            if (shieldMat != null) Destroy(shieldMat);
            if (insideMat != null) Destroy(insideMat);
            Confine(false);
            Shader.SetGlobalVector(ShadeId, Vector4.zero);
        }

        // ---------------- coming and going ----------------

        void Toggle(Pointer p)
        {
            if (state == State.In)
            {
                state = State.Arriving;
                read = 0;
                wait = WaitFirst;
                paused = false;
                blank = SetFirst;
                if (fractal != null) fractal.BeginAnew();
                held = HeadInside;
            }
            else if (state == State.Out)
            {
                if (journey == Journey.Lights) StargateShow.Cancel(); // the green light is the way out of the show too
                journey = Journey.None;
                state = State.Leaving;
            }
            else if (Waiting) { HurryUp(); return; }
            else return;
            cover = 0;
            age = 0;
            dragger = null;
            knockUntil = Time.time + KnockSeconds;
        }

        // ---------------- around it and inside it ----------------

        static Vector3 Head => EnsoRig.HeadPosition;
        bool HeadInside => limits.Distance(Head.x, Head.z) == 0 && Head.y < transform.position.y + Height;

        /// <summary>Where the thumbsticks may take you while it is there.</summary>
        Vector3 Limit(Vector3 from, Vector3 to)
        {
            if (state == State.In || journey == Journey.Room) return to;
            var (x, z) = held ? limits.KeepIn(to.x, to.z, SideRoom, FaceRoom) : limits.KeepOut(from.x, from.z, to.x, to.z, KeepAway);
            return new Vector3(x, to.y, z);
        }

        /// <summary>You are held in there, and it is closed: the squares cover everything whenever this begins or ends.</summary>
        bool Confined => held && (state == State.Out || state == State.Arriving && age >= SolidAt || state == State.Leaving && Stage <= CoverFrom);

        /// <summary>Leaves you nothing to use but the way out: hides the instruments, the decorations, the panels and the other hatches' lights.</summary>
        void Confine(bool on)
        {
            if (confined == on) return;
            confined = on;
            Pointer.Only = on ? dome.Ball : null;
            HatchDome.Alone = on ? dome : null;
            PanelHatch.AllAway = on;
            MoonGround.DecorationsShown = !on;
            if (EnsoApp.Instance != null) EnsoApp.Instance.InstrumentsShown = !on;
        }

        void StayInside()
        {
            if (state == State.In || journey == Journey.None && limits.Distance(Head.x, Head.z) > KeepAway) held = false; // or you stepped out in your real room
            if (!held || state != State.Out || journey != Journey.None) { insideFor = 0; return; }
            if (HeadInside) insideFor += Time.deltaTime;
            if (insideFor >= JourneyAfter && !travelled) StartJourney();
        }

        /// <summary>In the Editor, right-click the component's title while the monolith is out to go without waiting.</summary>
        [ContextMenu("Start The Journey Now")]
        void StartJourney()
        {
            if (state != State.Out || journey != Journey.None) return;
            var you = EnsoRig.Instance;
            Vector3 look = Locomotion.OnFloor(Vector2.up, you.Head);
            if (!HeadInside) you.Locomotion.MoveTo(transform.position, look);
            held = true;
            journey = Journey.Lights;
            dragger = null;
            Confine(true);
            PopOutPanel.PutAllAway(); // for good: their hatches bring them back
            Bedroom.Prepare();
            StargateShow.Begin(look, EnterRoom);
        }

        /// <summary>The show is over, and still covers everything in white.</summary>
        void EnterRoom()
        {
            if (journey != Journey.Lights) return;
            travelled = true;
            Bedroom.Begin(this);
        }

        /// <summary>
        /// For Bedroom: the room opens in its place. From here on it counts as standing there, even if it was in its hatch, on its way or gone
        /// for the beams, so that it is there when you come out, however you got in. Until then the room is where it stands.
        /// </summary>
        public void MakeRoom()
        {
            if (journey == Journey.Lights && !travelled) StargateShow.Cancel(); // you didn't come by the end of the show
            state = State.Out;
            journey = Journey.Room;
            held = false;
            cover = age = 0;
            dragger = null;
            breaking.Stop();
            Confine(false);
            Draw();
        }

        /// <summary>For Bedroom: you are out on the moon again, and it stands where the room was.</summary>
        public void StandAgain()
        {
            if (journey != Journey.Room) return;
            journey = Journey.None;
            GoBlank();
        }

        void GoBlank()
        {
            if (fractal != null) fractal.BeginAnew();
            blank = true;
            paused = false;
            dragger = null;
            shown = 0;
            Draw();
        }

        /// <summary>In the Editor, choose Enso > Go To Blank Monolith to see it as it is after the journey. That doesn't use up the journey.</summary>
        [ContextMenu("Go Blank Now")]
        public void GoBlankNow()
        {
            if (journey != Journey.None) return;
            state = State.Out;
            held = false;
            cover = age = 0;
            breaking.Stop();
            EnsoRig.Instance.Locomotion.MoveTo(transform.position - transform.forward * 2.5f, transform.forward);
            GoBlank();
        }

        // ---------------- making way for the beams ----------------

        /// <summary>Its cover is on, and waits for the beams to come closer.</summary>
        bool Waiting => state == State.Leaving && age >= CoverFrom && age < CoverFrom + cover;

        /// <summary>Lets the cover blink out now, in the color it has.</summary>
        void HurryUp()
        {
            if (state != State.Leaving) return;
            cover = Mathf.Clamp(age - CoverFrom, 0, cover);
            if (breaking.isPlaying && breaking.time < Strain) breaking.time = Strain;
        }

        /// <summary>The red cover gives way with a sound. If you or the beams are early, the sound starts at the break.</summary>
        void SoundOfBreaking(float before)
        {
            float left = CoverFrom + cover - age;
            if (state != State.Leaving || left > Strain || Heat < StrainHeat || breaking.isPlaying || breaking.clip == null) return;
            if (before > CoverFrom + cover + 0.05f) return; // it began to go earlier
            breaking.time = Mathf.Clamp(Strain - left, 0, breaking.clip.length - 0.1f);
            breaking.Play();
        }

        /// <summary>The age that the pictures go by. It stands still while the cover waits.</summary>
        float Stage => age - Mathf.Clamp(age - CoverFrom, 0, state == State.Leaving ? cover : 0);

        /// <summary>The color of the cover: 0 is blue, 1 yellow and 2 red.</summary>
        float Heat
        {
            get
            {
                float waited = state == State.Leaving ? Mathf.Clamp(age - CoverFrom, 0, cover) - StayBlue : 0;
                return Mathf.Clamp01(waited / ToYellow) + Mathf.Clamp01((waited - ToYellow) / ToRed);
            }
        }

        /// <summary>Leaves in time for the beams. True from then until they are clear of its place.</summary>
        bool MakeWay()
        {
            if (journey != Journey.None) return false; // they pass unseen meanwhile
            double left = zone.SecondsUntil(OrbitArray.BeamAngle, OrbitArray.BeamSpeed);
            if (left > CoverFrom + CoverSeconds + (LeaveSeconds - CoverFrom) + Spare) return false;
            LeaveSlowly();
            if (left <= 0) HurryUp(); // they are here already, as when the headset wakes up
            return true;
        }

        /// <summary>In the Editor, right-click the component's title while the monolith is out to see this without waiting for the beams.</summary>
        [ContextMenu("Leave As If The Beams Were Coming")]
        void LeaveSlowly()
        {
            if (state != State.Out) return;
            state = State.Leaving;
            age = 0;
            cover = CoverSeconds;
            dragger = null;
            knockUntil = Time.time + KnockSeconds;
        }

        void Update()
        {
            if (written != ButtonWords.Now) Write();
            bool beams = MakeWay();
            StayInside();
            bool resting = state == State.In || state == State.Out;
            if (!resting)
            {
                float before = age;
                age += Time.deltaTime;
                if (state == State.Arriving && before < SolidAt && age >= SolidAt) knockUntil = Time.time + KnockSeconds;
                SoundOfBreaking(before);
                if (Stage >= (state == State.Arriving ? ArriveSeconds : LeaveSeconds)) state = state == State.Arriving ? State.Out : State.In;
            }
            shown = Mathf.MoveTowards(shown, state == State.Out && !blank ? 1 : 0, Time.deltaTime / (state == State.Out ? TextIn : TextOut));
            if (state == State.Out && !blank && !paused && dragger == null)
            {
                if (wait > 0) wait -= Time.deltaTime;
                else read = Mathf.Min(read + ScrollSpeed * Time.deltaTime, longest);
            }
            Confine(Confined);
            dome.Dark = beams && state == State.In;
            dome.Pulsing = state == State.In && !beams;
            dome.Usable = dome.Pulsing || state == State.Out && journey != Journey.Room || Waiting;
            dome.Hurry = journey == Journey.None && !travelled ? insideFor / JourneyAfter : 0;
            dome.Beacon = dome.Usable && state != State.In && (held || HeadInside);
            MoveShield();
            if (fractal != null) ShowFractal();
            if (!resting || state == State.Out) Draw();

            float strength = Time.time < knockUntil ? Knock : resting || Waiting ? 0 : Rumble();
            EnsoRig.Instance.Left.Feel(strength);
            EnsoRig.Instance.Right.Feel(strength);
        }

        /// <summary>The Mandelbrot set is there, and you haven't steered into the black yet.</summary>
        bool Steerable => fractal != null && !fractal.Over;

        /// <summary>The Mandelbrot set, on its front while it is blank.</summary>
        void ShowFractal()
        {
            if (!blank || state == State.In || state == State.Arriving) fractal.StopRide();
            else fractal.Move(slab.enabled && !HeadInside, !paused && state == State.Out, dragger != null, steerAt / Height);
        }

        /// <summary>A crackle while the blue light spreads, and again while it breaks up.</summary>
        float Rumble()
        {
            float age = Stage;
            float swell = state == State.Arriving ? Mathf.Clamp01(age / SolidAt) * (age < SolidAt ? 1 : Mathf.InverseLerp(ArriveSeconds, SolidAt, age) * 0.5f)
                : age < GoneFrom ? 0.6f * Mathf.Clamp01(age) : Mathf.InverseLerp(LeaveSeconds, GoneFrom, age);
            return Random.value * Crackle * swell;
        }

        void Draw()
        {
            float age = Stage;
            bool arriving = state == State.Arriving, leaving = state == State.Leaving;
            // Whenever this appears or disappears, the barrier hides it or looks just like it.
            bool gone = journey == Journey.Room, within = !gone && state != State.In && HeadInside;
            slab.enabled = state == State.Out && !gone || arriving && age >= SolidAt || leaving && age < SolidAt;
            box.enabled = state == State.Out && !gone && !held && !within; // it would be in the way of your own rays
            if (inside != null)
            {
                float black = arriving ? Mathf.InverseLerp(DarkFrom, DarkAt, age) : leaving ? Mathf.InverseLerp(SolidAt, SolidFrom, age) : 1;
                inside.enabled = within && black > 0;
                insideMat.SetFloat(DarkId, black);
            }
            if (barrier != null)
            {
                barrier.enabled = arriving || leaving;
                barrierMat.SetFloat(AgeId, age);
                barrierMat.SetFloat(LeavingId, leaving ? 1 : 0);
                barrierMat.SetFloat(HeatId, Heat);
                barrierMat.SetFloat(ClockId, Time.time);
                barrierMat.SetFloat(InsideId, within ? 1 : 0);
            }

            if (shield != null) DrawShield(slab.enabled && !within);

            // Its shadow on the moon (see MoonLight.cginc) is always full size. It fades in as the monolith
            // fills in, and out as the squares go.
            float dark = arriving ? Mathf.InverseLerp(SolidFrom, SolidAt, age)
                : leaving ? Mathf.InverseLerp(LeaveSeconds, GoneFrom, age) : state == State.Out && !gone ? 1 : 0;
            Vector3 at = transform.position, right = transform.right;
            Shader.SetGlobalVector(PlaceId, new Vector4(at.x, at.z, Width / 2, Depth / 2));
            Shader.SetGlobalVector(ShadeId, new Vector4(right.x, right.z, at.y + Height, dark));

            bool lit = shown > 0 && !gone && !within;
            page.transform.localPosition = new Vector3(page.transform.localPosition.x, StartTop + read, page.transform.localPosition.z);
            page.gameObject.SetActive(lit);
            below.gameObject.SetActive(lit);
            playing.gameObject.SetActive(lit && !paused);
            pausedLine.gameObject.SetActive(lit && paused);
            foreach (var g in new[] { page, playing, pausedLine, below }) g.Material.SetFloat("_Shown", shown);
        }

        // ---------------- pointing at the monolith ----------------

        /// <summary>The bumper.</summary>
        public void Switch(Pointer p)
        {
            if (state != State.Out || blank && !Steerable) return;
            paused = !paused;
            wait = 0;
            p.Rumble = 0.6f;
        }

        public void Hover(bool on) { }

        public void HoverAt(Pointer p, RaycastHit hit)
        {
            if (state == State.Out && blank && fractal != null && IsFront(hit) && OnFace(p, out Vector2 at)) fractal.Paint(p, at / Height);
        }

        bool IsBack(RaycastHit hit) => transform.InverseTransformDirection(hit.normal).z > 0.5f;
        bool IsFront(RaycastHit hit) => transform.InverseTransformDirection(hit.normal).z < -0.5f;

        public void Press(Pointer p, RaycastHit hit)
        {
            if (state != State.Out) return;
            if (blank && Steerable && IsFront(hit))
            {
                // On the front it steers, and the shield stays down. The hand that pulled last steers.
                if (!OnFace(p, out steerAt)) return;
                dragger = p;
                dragged = 0;
                p.Rumble = 0.3f;
                return;
            }
            if (SetFirst && !IsBack(hit)) return;
            Strike(hit);
            p.Rumble = 0.6f;
            if (blank || dragger != null || !OnFace(p, out Vector2 at)) return;
            dragHeight = at.y;
            dragger = p;
            dragged = 0;
            dragHit = lastHit;
            wait = 0;
        }

        public void Drag(Pointer p)
        {
            if (dragger != p || !OnFace(p, out Vector2 at)) return;
            if (blank)
            {
                steerAt = at;
                if (fractal != null) fractal.Paint(p, at / Height);
                return;
            }
            float height = at.y;
            read = Mathf.Clamp(read + height - dragHeight, 0, longest);
            dragged += Mathf.Abs(height - dragHeight);
            dragHeight = height;
        }

        public void Release(Pointer p)
        {
            if (dragger == p) dragger = null;
        }

        // ---------------- the shield where it is shot ----------------

        /// <summary>Raises the shield in the squares around a hit, on any side.</summary>
        void Strike(RaycastHit hit)
        {
            Vector3 at = transform.InverseTransformPoint(hit.point), n = transform.InverseTransformDirection(hit.normal);
            at = Vector3.Scale(new Vector3(at.x / Width + 0.5f, at.y / Height, at.z / Depth + 0.5f), Units);
            for (int i = 0; i < 3; i++)
                at[i] = Mathf.Abs(n[i]) > 0.5f ? (n[i] > 0 ? Units[i] : 0) : Mathf.Clamp(Mathf.Floor(at[i]), 0, Units[i] - 1) + 0.5f;
            // The same square again only keeps it up. Otherwise it takes the place of the one that is most nearly gone.
            int same = -1, least = 0;
            for (int i = 0; i < Hits; i++)
            {
                if (hits[i].w > 0 && (Vector3)hits[i] == at) same = i;
                if (hits[i].w + stays[i] < hits[least].w + stays[least]) least = i;
            }
            lastHit = same >= 0 ? same : least;
            hits[lastHit] = new Vector4(at.x, at.y, at.z, same >= 0 ? hits[same].w : 0);
            stays[lastHit] = ShieldRises + ShieldStays;
        }

        void MoveShield()
        {
            // You are dragging the text, not shooting: the squares clear off it early.
            if (dragger != null && dragged > IsDrag) stays[dragHit] = 0;
            for (int i = 0; i < Hits; i++)
            {
                stays[i] = Mathf.Max(stays[i] - Time.deltaTime, 0);
                hits[i].w = stays[i] > 0 ? Mathf.Min(hits[i].w + Time.deltaTime / ShieldRises, 1) : Mathf.Max(hits[i].w - Time.deltaTime / ShieldFalls, 0);
            }
        }

        void DrawShield(bool there)
        {
            bool any = false;
            foreach (var hit in hits) any |= hit.w > 0;
            shield.enabled = there && any;
            if (!shield.enabled) return;
            shieldMat.SetVectorArray(HitsId, hits);
            shieldMat.SetFloat(ClockId, Time.time);
        }

        /// <summary>Where on the monolith's front this points, in meters from its middle. Off its ends, it counts as the end.</summary>
        bool OnFace(Pointer p, out Vector2 at)
        {
            at = default;
            var face = new Plane(transform.forward, transform.position - transform.forward * (Depth / 2));
            if (!face.Raycast(new Ray(p.Origin, p.Direction), out float distance)) return false;
            Vector3 there = transform.InverseTransformPoint(p.Origin + p.Direction * distance);
            at = new Vector2(Mathf.Clamp(there.x, -Width / 2, Width / 2), Mathf.Clamp(there.y - Height / 2, -Height / 2, Height / 2));
            return true;
        }

        /// <summary>A cube 1 across. Made here because a build may leave out Unity's own.</summary>
        static Mesh Cube()
        {
            var verts = new Vector3[24];
            var normals = new Vector3[24];
            var tris = new int[36];
            for (int face = 0; face < 6; face++)
            {
                Vector3 n = Vector3.zero, a = Vector3.zero;
                n[face / 2] = face % 2 == 0 ? 1 : -1;
                a[(face / 2 + 1) % 3] = 1;
                Vector3 b = Vector3.Cross(n, a);
                int v = face * 4, t = face * 6;
                for (int i = 0; i < 4; i++)
                {
                    verts[v + i] = (n + a * (i == 0 || i == 3 ? -1 : 1) + b * (i < 2 ? -1 : 1)) / 2;
                    normals[v + i] = n;
                }
                tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
                tris[t + 3] = v; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
            }
            return new Mesh { name = "Monolith", vertices = verts, normals = normals, triangles = tris };
        }
    }
}
