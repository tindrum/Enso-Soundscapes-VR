// Enso Soundscapes (Unity port) — THE STARGATE. The light show that starts when you have been inside the
// monolith for 30 seconds, after the end of "2001: A Space Odyssey". This is the place to play with it.
//
// The world fades to black and its music fades out. Then, one after another:
//   Bars, blocks and outlines of shapes rush past on both sides, in three planes a side, and turn into wisps.
//   Suddenly the planes are above and below you, with jagged flags.
//   Suddenly there are stars all around you.
//   Pictures of nebulae appear wherever you look, and grow. Galaxies and remnants of stars show up beside them.
//   White light fills everything.
// On the planes, hold the trigger to drop things that ride along, four a second. "Other stick" is the one on the hand that isn't dropping:
//   Bars and staves     whole and half notes in neon colors
//   Blocks              circles of cyan, magenta and dark orange, like colored glass
//   Outlines            stick: up squares, right triangles, down hexagons, left plus signs. Other stick: the color, round the color wheel
//   Wisps               circles that ripple, like a hand trailing in the water beside a boat
//   Flags               solid black triangles. Stick: up larger, down smaller. Other stick: the way they point
//
// Without writing any code you can change, in Resources/EnsoStargate:
//   Nebulae and Wonders   any square picture you put in these folders joins the show. Black is see-through
//   palette.png           the colors: a row each for bars, blocks, outlines, wisps and flags
//   wisps.png             the shapes of the wisps
//   white-threads.png     the threads in the white light
//   Walls, Flags, Stars, Nebula, White, Dark    materials, with distances, sizes and brightness
//   stargate-music.ogg    the music. Tools/stargate_music.py makes it, or use your own
//
// Monolith.cs starts it: StargateShow.Begin(way you look, what to do afterward).
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Enso.UnityApp
{
    public sealed class StargateShow : MonoBehaviour
    {
        // ================= things to play with =================

        /// <summary>For trying things out: starts this many seconds into the show. 0 = at the beginning.</summary>
        static readonly float StartAt = 0f;

        // When each part begins, in seconds. The music has the same times in Tools/stargate_music.py.
        const float MusicAt = 4f;
        const float BarsAt = 7f;       // the world has gone by now
        const float BlocksAt = 37f;
        const float OutlinesAt = 57f;
        const float WispsAt = 82f;
        const float FlagsAt = 106f;
        const float StarsAt = 130f;
        const float NebulaeAt = 146f;
        const float WhiteAt = 186f;    // the light starts to grow
        const float AllWhiteAt = 202f; // only its threads are left to see
        const float EndAt = 208f;      // completely white: what comes next takes over
        const float MusicEndsAt = 211f;

        // How fast everything rushes at you, meters per second, from one of these times to the next.
        static readonly Vector2[] Speed =
        {
            new Vector2(BarsAt, 15), new Vector2(BlocksAt, 22), new Vector2(OutlinesAt, 20), new Vector2(WispsAt, 15), new Vector2(FlagsAt, 17), new Vector2(StarsAt, 24)
        };

        const float MusicVolume = 0.85f;

        // The nebulae. A new one comes where you look when you have turned this far from the last one, or after a while.
        const float TurnForNew = 45f, NewAfter = 4.5f, NotBefore = 0.8f; // degrees, seconds, seconds
        const float FadeInSeconds = 2f, StaySeconds = 3.5f, FadeOutSeconds = 3.5f;
        const float NebulaDistance = 24f, NebulaSize = 42f;     // meters, and degrees from its middle to its edge
        const float Growth = 0.055f;                            // how much larger it gets in each second
        const int WondersEach = 2;                              // galaxies and remnants that come with each nebula
        const float WonderDistance = 32f, SmallestWonder = 5f, LargestWonder = 13f; // meters, degrees, degrees

        const int StarCount = 8000;
        const float StarsReach = 45f;  // meters
        const float StarsSpread = 0.02f; // how much farther apart they get in each second

        // What the trigger drops on the planes, whatever it is.
        const float DropEvery = 0.25f;                          // seconds, while you hold the trigger
        const float DropsChange = 2.5f;                         // seconds after a part begins that you drop its own things: by then most of what you see has changed
        // Notes: half the height of a note's head. Outlines: from the middle to a corner. Both in meters, and how much more or less that can be.
        const float NoteSize = 0.42f, ShapeSize = 0.9f, SizeSpread = 0.3f;
        static readonly Color[] GelColors = { new Color(0, 1, 1), new Color(1, 0, 1), new Color(1, 0.55f, 0) };
        const float GelWidth = 1.8f, GelGrowth = 0.8f;          // meters across, and how much it gains each second
        // Black triangles: from the middle to a corner, in meters, and how fast the stick changes that (1 = 2.7 times as large in a second).
        const float TriangleSize = 2f, SmallestTriangle = 0.3f, LargestTriangle = 6f, TriangleGrowth = 1.3f;
        const float StickChooses = 0.45f, StickDeadzone = 0.2f; // how far a stick must be pushed
        // The circles for the wisps. They ripple and change the colors under them.
        const float DropWidth = 0.5f, DropSpread = 0.4f;        // meters across at first, and how much more or less that can be, as a part of it
        const float DropGrowth = 2.5f;                          // meters across that it gains each second
        const float DropSeconds = 5f, DropFades = 2f;           // how long it lasts, and how much of that it takes to fade out
        const float RippleSpeed = 9f, RippleStrength = 0.16f;
        const float DropRumble = 0.35f;                         // 0 to 1

        // While "Photosensitive safe" is checked, the planes come slowly and dimly, so that nothing on them flashes.
        // From black to CalmBright counts as too little to be a flash: keep it at 0.35 or less.
        const float CalmSpeed = 0.1f;                           // as a part of the speeds above
        const float CalmFar = 35f;                              // meters to where things come out of the dark
        const float CalmBright = 0.35f, CalmWisps = 0.6f;       // the wisps have no hard edges, so they can be brighter
        const float CalmNebulae = 0.7f;
        const float CalmLead = 9f;                              // seconds by which new shapes set off sooner, because they take longer to arrive
        const float CalmDropEvery = 0.5f, CalmDropAppears = 0.4f, CalmRipples = 0.45f; // seconds, seconds, and a part of RippleSpeed

        const float LeaveSeconds = 2f; // after Cancel

        // =================== how it works ======================

        const string Folder = "EnsoStargate/";
        const int ShowLayer = 30;      // only this is drawn while the show covers the world
        const int ClosingQueue = 3990; // after everything else in the show, and before the green light

        const int DropsEach = 16, Planes = 3; // the most circles on one plane, and planes on a side. The same in Stargate.cginc

        static StargateShow current;
        /// <summary>It is on, until everything is white or it has been canceled.</summary>
        public static bool Running => current != null && !current.over;

        /// <summary>The thumbsticks steer what you drop now, so they don't move or turn you.</summary>
        public static bool TakesSticks => Running && current.leaving < 0 && current.time >= BarsAt && current.time < StarsAt;

        static readonly int TravelId = Shader.PropertyToID("_Travel"), BlurId = Shader.PropertyToID("_Blur"), WispyId = Shader.PropertyToID("_Wispy"),
            TurnsId = Shader.PropertyToID("_Turns"), CrowdingId = Shader.PropertyToID("_Crowding"), AmountId = Shader.PropertyToID("_Amount"),
            ThreadId = Shader.PropertyToID("_Thread"), ClockId = Shader.PropertyToID("_Clock"), ShownId = Shader.PropertyToID("_Shown"),
            GrownId = Shader.PropertyToID("_Grown"), PictureId = Shader.PropertyToID("_MainTex"),
            DropsId = Shader.PropertyToID("_Drops"), DropLooksId = Shader.PropertyToID("_DropLooks"), DropCountsId = Shader.PropertyToID("_DropCounts"),
            NearestId = Shader.PropertyToID("_Nearest"), GapId = Shader.PropertyToID("_Gap"), FarId = Shader.PropertyToID("_Far"), BrightId = Shader.PropertyToID("_Bright"), ShimmerId = Shader.PropertyToID("_Shimmer"), CalmId = Shader.PropertyToID("_Calm"),
            HeadId = Shader.PropertyToID("_StargateHead"), RightId = Shader.PropertyToID("_StargateRight");

        /// <summary>One picture in the sky.</summary>
        sealed class Sight
        {
            public MeshRenderer Picture;
            public float Age, FadeAt, Size;
            public bool Large;
            public bool On => Picture.enabled;
        }

        // What a drop is. The same numbers in Stargate.cginc. 0 to 3 are the circles that ripple.
        const int Ripples = 4, WholeNote = 4, HalfNote = 5, Gel = 6, Square = 7, Triangle = 8, Hexagon = 9, Plus = 10, BlackTriangle = 11;

        /// <summary>Something you dropped, on the plane whose list it is in. Radius: of a circle that has all of it inside. Color: for the black triangle, the way it points.</summary>
        sealed class Drop
        {
            public float Along, Across, Radius, Growth, Age, Strength;
            public int Look;
            public Vector3 Color;
        }

        /// <summary>What a hand drops, as the thumbsticks have set it. They stay set after you let go of them.</summary>
        sealed class Dropper
        {
            public float Since;            // seconds since its last drop, or less than 0 while the trigger is up
            public int Shape = Square;
            public float Hue = 0.5f, Size = TriangleSize;
            public Vector2 Way = Vector2.up; // as the stick is pushed: up is away from you
        }

        readonly List<Drop>[] drops = new List<Drop>[Planes * 2]; // left or below from near to far, then the other side
        readonly Vector4[] dropPlaces = new Vector4[Planes * 2 * DropsEach], dropLooks = new Vector4[Planes * 2 * DropsEach], dropCounts = new Vector4[Planes * 2];
        readonly Dictionary<Pointer, Dropper> droppers = new Dictionary<Pointer, Dropper>();
        Pointer lastDropper;
        int nextPlane, nextLook, lastGel;
        float lastHue;
        bool droppedOnFlags;

        Action done;
        float time, leaving = -1, darkAtLeave;
        bool over, covering, leftFromDark;
        bool calm;                     // stays as it was when the show began
        int maskBefore;
        readonly List<(GameObject thing, int layer)> moved = new List<(GameObject, int)>();
        MeshRenderer dark, walls, flags, stars, white, closing;
        Material closingMat, rayMat;
        readonly List<Sight> sights = new List<Sight>();
        Texture2D[] nebulae, wonders;
        int nextNebula, nextWonder;
        Vector3 lastLook;
        float sinceLast;
        AudioSource music;
        ResourceRequest musicFile;
        Transform exit;                // the green light
        LineRenderer leftRay, rightRay;
        MaterialPropertyBlock block;
        Mesh box, starField, sheet;

        /// <summary>
        /// Starts the show around your head. look: level, the way to the vanishing point. done is called once, in the frame in which
        /// everything is white and the world is back behind it: cover it before you return. The ambient music stays off then.
        /// </summary>
        public static void Begin(Vector3 look, Action done)
        {
            if (Running) return;
            if (current != null) Destroy(current.gameObject); // the last sounds of an earlier one
            look.y = 0;
            if (look.sqrMagnitude < 1e-4f) look = Vector3.forward;
            var go = new GameObject("Stargate Show");
            go.transform.SetPositionAndRotation(EnsoRig.HeadPosition, Quaternion.LookRotation(look));
            current = go.AddComponent<StargateShow>();
            current.done = done;
        }

        /// <summary>Leaves the show before its end, back to the world and its music. done is not called.</summary>
        public static void Cancel()
        {
            if (!Running || current.leaving >= 0) return;
            current.leaving = 0;
            current.darkAtLeave = current.Darkness;
            current.leftFromDark = current.covering;
        }

        void Awake()
        {
            block = new MaterialPropertyBlock();
            calm = Photosensitive.Safe;
            for (int i = 0; i < drops.Length; i++) drops[i] = new List<Drop>();
            box = Box();
            starField = StarField();
            sheet = Sheet();
            dark = Part("Dark", box, "Dark");
            walls = Part("Walls", box, "Walls");
            flags = Part("Flags", box, "Flags");
            stars = Part("Stars", starField, "Stars");
            white = Part("White", box, "White");
            closing = Part("Closing", box, "Dark");
            if (closing.sharedMaterial != null) closing.sharedMaterial = closingMat = new Material(closing.sharedMaterial) { renderQueue = ClosingQueue };
            for (int i = 0; i < 8 + 8 * WondersEach; i++) sights.Add(new Sight { Picture = Part("Sight", sheet, "Nebula"), Large = i < 8 });

            nebulae = Shuffled("Nebulae");
            wonders = Shuffled("Wonders");
            musicFile = Resources.LoadAsync<AudioClip>(Folder + "stargate-music");
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.spatialBlend = 0;
            music.volume = MusicVolume;
            music.priority = 0;

            rayMat = Ui3D.Transparent(Color.white);
            rayMat.renderQueue = ClosingQueue + 5;
            leftRay = Ray("Left");
            rightRay = Ray("Right");

            // The hatch that the monolith came out of is the nearest one.
            float nearest = float.MaxValue;
            foreach (var dome in EnsoApp.Instance.World.GetComponentsInChildren<HatchDome>())
            {
                float away = (dome.transform.position - EnsoRig.HeadPosition).sqrMagnitude;
                if (away < nearest) { nearest = away; exit = dome.transform; }
            }
            time = StartAt;
            Application.onBeforeRender += FollowHead;
        }

        void OnDestroy()
        {
            Application.onBeforeRender -= FollowHead;
            Uncover();
            if (!over) EnsoAudio.Ambience = 1;
            if (current == this) current = null;
            Destroy(box);
            Destroy(starField);
            Destroy(sheet);
            Destroy(closingMat);
            Destroy(rayMat);
            foreach (var list in new[] { nebulae, wonders })
                foreach (var picture in list) Resources.UnloadAsset(picture);
            if (musicFile != null && musicFile.isDone && musicFile.asset != null) Resources.UnloadAsset(musicFile.asset);
        }

        // ---------------- every frame ----------------

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (leaving >= 0) { Leave(dt); return; }
            time += dt;
            PlayMusic(dt);
            if (over)
            {
                if (time > MusicEndsAt) Destroy(gameObject);
                return;
            }
            EnsoAudio.Ambience = Mathf.Min(EnsoAudio.Ambience, 1 - Mathf.Clamp01(time / BarsAt));
            if (time >= EndAt) { End(); return; }
            if (time >= BarsAt) Cover();
            Show(dt);
        }

        /// <summary>How much of the world is hidden, 0 to 1, while it fades away.</summary>
        float Darkness => Mathf.SmoothStep(0, 1, time / (BarsAt - 1));

        void Show(float dt)
        {
            bool onWalls = time >= BarsAt && time < FlagsAt, onFlags = time >= FlagsAt && time < StarsAt, onStars = time >= StarsAt;
            dark.enabled = !onWalls && !onFlags; // those two cover everything themselves
            block.Clear();
            block.SetFloat(AmountId, Darkness);
            dark.SetPropertyBlock(block);

            walls.enabled = onWalls;
            flags.enabled = onFlags;
            if (onWalls || onFlags)
            {
                MoveDrops(onFlags, dt);
                block.Clear();
                block.SetVectorArray(DropsId, dropPlaces);
                block.SetVectorArray(DropLooksId, dropLooks);
                block.SetVectorArray(DropCountsId, dropCounts);
                block.SetFloat(TravelId, TravelAt(time));
                block.SetFloat(BlurId, SpeedAt(time) / 72);
                float lead = calm ? CalmLead : 0;
                block.SetVector(TurnsId, new Vector4(TravelAt(BlocksAt - 8 - lead), TravelAt(BlocksAt + 2 - lead), TravelAt(OutlinesAt - 8 - lead), TravelAt(OutlinesAt + 1 - lead)));
                block.SetVector(CrowdingId, new Vector4(TravelAt(BarsAt - lead), TravelAt(BarsAt + 18 - lead)));
                block.SetFloat(WispyId, Wispy);
                if (calm)
                {
                    block.SetFloat(CalmId, 1);
                    block.SetFloat(FarId, CalmFar);
                    block.SetFloat(BrightId, onWalls ? Mathf.Lerp(CalmBright, CalmWisps, Wispy) : CalmBright);
                    block.SetFloat(ShimmerId, 0); // both eyes see the same
                }
                (onWalls ? walls : flags).SetPropertyBlock(block);
            }

            stars.enabled = onStars;
            if (onStars)
            {
                float since = time - StarsAt;
                block.Clear();
                block.SetFloat(ClockId, since);
                block.SetFloat(GrownId, 1 + StarsSpread * since);
                block.SetFloat(ShownId, Mathf.Lerp(1, 0.45f, Mathf.InverseLerp(NebulaeAt - 4, NebulaeAt + 3, time)));
                stars.SetPropertyBlock(block);
            }

            if (time >= NebulaeAt && time < AllWhiteAt) FollowGaze(dt);
            foreach (var s in sights) Grow(s, dt);

            white.enabled = time > WhiteAt;
            block.Clear();
            block.SetFloat(AmountId, Mathf.Pow(Mathf.InverseLerp(WhiteAt, AllWhiteAt, time), 1.8f));
            block.SetFloat(ThreadId, Mathf.InverseLerp(EndAt - 0.5f, AllWhiteAt + 1, time));
            block.SetFloat(ClockId, time);
            white.SetPropertyBlock(block);

            AimHelp(leftRay, EnsoRig.Instance.Left, onWalls || onFlags);
            AimHelp(rightRay, EnsoRig.Instance.Right, onWalls || onFlags);
        }

        void PlayMusic(float dt)
        {
            if (music.clip == null)
            {
                if (musicFile.isDone && musicFile.asset is AudioClip clip) music.clip = clip;
                return;
            }
            float at = time - MusicAt;
            if (!music.isPlaying)
            {
                if (at < 0 || at > music.clip.length - 0.5f) return;
                music.time = at;
                music.Play();
                return;
            }
            // The picture keeps to the music, also after the headset has been asleep.
            float off = music.time - at;
            if (Mathf.Abs(off) > 1) time += off;
            else if (Mathf.Abs(off) > 0.05f) time += off * Mathf.Min(1, dt * 2);
        }

        void End()
        {
            over = true;
            Hide();
            Uncover();
            var next = done;
            done = null;
            next?.Invoke();
        }

        /// <summary>To black first, unless the world still shows, and then back to the world.</summary>
        void Leave(float dt)
        {
            leaving += dt;
            float t = leaving / LeaveSeconds;
            music.volume = MusicVolume * Mathf.Clamp01(1 - t * 1.4f);
            EnsoAudio.Ambience = Mathf.Max(EnsoAudio.Ambience, t);
            if (t >= 1) { over = true; Destroy(gameObject); return; }
            const float black = 0.35f; // of that time
            float amount = t / black;
            if (!leftFromDark || t >= black)
            {
                Uncover();
                Hide();
                amount = leftFromDark ? Mathf.InverseLerp(1, black, t) : darkAtLeave * (1 - t);
            }
            closing.enabled = true;
            block.Clear();
            block.SetFloat(AmountId, amount);
            closing.SetPropertyBlock(block);
        }

        void Hide()
        {
            foreach (var part in GetComponentsInChildren<Renderer>()) part.enabled = false;
        }

        // ---------------- the world behind it ----------------

        /// <summary>Stops drawing the world, now that nobody can see it. That leaves the headset's strength for the show.</summary>
        void Cover()
        {
            if (covering) return;
            covering = true;
            if (exit != null)
                foreach (var part in exit.GetComponentsInChildren<Transform>(true))
                {
                    moved.Add((part.gameObject, part.gameObject.layer));
                    part.gameObject.layer = ShowLayer;
                }
            maskBefore = EnsoRig.Instance.Cam.cullingMask;
            EnsoRig.Instance.Cam.cullingMask = 1 << ShowLayer;
        }

        void Uncover()
        {
            if (!covering) return;
            covering = false;
            if (EnsoRig.Instance != null && EnsoRig.Instance.Cam != null) EnsoRig.Instance.Cam.cullingMask = maskBefore;
            foreach (var (thing, layer) in moved) if (thing != null) thing.layer = layer;
            moved.Clear();
        }

        /// <summary>Your controllers are gone with the rest. Their rays show while there are planes to touch, and turn red near the way out.</summary>
        void AimHelp(LineRenderer ray, Pointer hand, bool planes)
        {
            float near = 0, length = 4;
            if (exit != null && hand.Tracked)
            {
                near = Mathf.InverseLerp(25, 8, Vector3.Angle(hand.Direction, exit.position - hand.Origin));
                length = Mathf.Lerp(length, Vector3.Distance(hand.Origin, exit.position), near);
            }
            float touch = planes ? hand.Pressed ? 0.6f : 0.22f : 0;
            ray.enabled = hand.Tracked && Mathf.Max(near, touch) > 0;
            if (!ray.enabled) return;
            ray.SetPosition(0, hand.Origin);
            ray.SetPosition(1, hand.Origin + hand.Direction * length);
            Color plain = new Color(0.8f, 0.92f, 1);
            if (planes && OnOutlines) plain = Color.HSVToRGB(Of(hand).Hue, 0.75f, 1); // the color that it drops
            Color color = Color.Lerp(plain, new Color(1, 0.12f, 0.08f), near);
            color.a = Mathf.Max(near * 0.6f, touch);
            ray.startColor = color;
            color.a = near * 0.9f; // the other rays fade away toward the planes
            ray.endColor = color;
        }

        /// <summary>Right before drawing, when the headset has told us exactly where you are.</summary>
        void FollowHead()
        {
            if (EnsoRig.Instance == null) return;
            Shader.SetGlobalVector(HeadId, EnsoRig.Instance.Head.position);
            Shader.SetGlobalVector(RightId, EnsoRig.Instance.XrActive ? EnsoRig.Instance.Head.right : Vector3.zero);
        }

        // ---------------- rushing ----------------

        float SpeedAt(float t) => FullSpeedAt(t) * (calm ? CalmSpeed : 1);

        static float FullSpeedAt(float t)
        {
            if (t <= Speed[0].x) return Speed[0].y;
            for (int i = 1; i < Speed.Length; i++)
                if (t < Speed[i].x) return Mathf.Lerp(Speed[i - 1].y, Speed[i].y, Mathf.InverseLerp(Speed[i - 1].x, Speed[i].x, t));
            return Speed[Speed.Length - 1].y;
        }

        /// <summary>Meters traveled by then, since the first bars.</summary>
        float TravelAt(float t) => FullTravelAt(t) * (calm ? CalmSpeed : 1);

        static float FullTravelAt(float t)
        {
            float sum = 0;
            for (int i = 1; i < Speed.Length; i++)
            {
                float until = Mathf.Min(t, Speed[i].x);
                if (until > Speed[i - 1].x) sum += (until - Speed[i - 1].x) * (Speed[i - 1].y + FullSpeedAt(until)) / 2;
            }
            return sum + Mathf.Max(0, t - Speed[Speed.Length - 1].x) * Speed[Speed.Length - 1].y - Mathf.Max(0, Speed[0].x - t) * Speed[0].y;
        }

        /// <summary>How far the shapes have turned into wisps, 0 to 1.</summary>
        float Wispy => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(WispsAt - 4, WispsAt + 8, time));

        // ---------------- what you drop on the planes ----------------

        void MoveDrops(bool onFlags, float dt)
        {
            if (onFlags != droppedOnFlags) foreach (var list in drops) list.Clear(); // those planes are gone
            droppedOnFlags = onFlags;

            var rig = EnsoRig.Instance;
            if (rig.XrActive)
            {
                HoldTrigger(rig.Left, onFlags, dt);
                HoldTrigger(rig.Right, onFlags, dt);
            }
            else HoldTrigger(rig.MousePointer, onFlags, dt);

            for (int i = 0; i < drops.Length; i++)
            {
                // Each plane has its own speed, as in the shaders.
                int plane = i % Planes;
                float speed = SpeedAt(time) * (onFlags ? 1 + 0.2f * plane : Mathf.Lerp(1 + 0.17f * plane, 0.8f + 0.25f * plane, Wispy));
                var list = drops[i];
                for (int k = list.Count - 1; k >= 0; k--)
                {
                    list[k].Age += dt;
                    list[k].Along -= speed * dt;
                    if (list[k].Age >= DropSeconds) list.RemoveAt(k);
                }
                dropCounts[i] = new Vector4(list.Count, 0);
                for (int k = 0; k < list.Count; k++)
                {
                    var d = list[k];
                    float there = Mathf.Clamp01(d.Age / (calm ? CalmDropAppears : 0.08f)) * Mathf.Clamp01((DropSeconds - d.Age) / DropFades);
                    dropPlaces[i * DropsEach + k] = new Vector4(d.Along, d.Across, 1 / (d.Radius + d.Growth * d.Age), there);
                    dropLooks[i * DropsEach + k] = d.Look < Ripples ? new Vector4(d.Look, d.Age * RippleSpeed * (calm ? CalmRipples : 1), d.Strength * RippleStrength)
                        : new Vector4(d.Look, d.Color.x, d.Color.y, d.Color.z);
                }
            }
        }

        Dropper Of(Pointer hand)
        {
            if (!droppers.TryGetValue(hand, out var d)) droppers[hand] = d = new Dropper { Since = -1 };
            return d;
        }

        /// <summary>One right away, and then one after another for as long as you hold it.</summary>
        void HoldTrigger(Pointer hand, bool onFlags, float dt)
        {
            var d = Of(hand);
            bool dropping = hand.Tracked && hand.Pressed && !(hand.Hovered is HatchDome) && !(hand.Active is HatchDome); // the way out comes first
            if (dropping) lastDropper = hand;
            // With both triggers up, the sticks belong to the hand that dropped something last.
            if (dropping || lastDropper == hand && (hand.Other == null || !hand.Other.Pressed)) Steer(d, hand.Stick, OtherStick(hand), onFlags, dt);
            if (!dropping) { d.Since = -1; return; }
            float every = calm ? CalmDropEvery : DropEvery;
            d.Since = d.Since < 0 ? every : d.Since + dt;
            if (d.Since < every) return;
            d.Since = Mathf.Min(d.Since - every, every);
            if (Let(hand, d, onFlags)) hand.Feel(DropRumble);
        }

        static Vector2 OtherStick(Pointer hand)
        {
            var other = hand.Other ?? EnsoRig.Instance.OffHand; // the mouse has the keys I, J, K and L
            return other != null ? other.Stick : Vector2.zero;
        }

        bool OnOutlines => time >= OutlinesAt + DropsChange && time < WispsAt + DropsChange;

        void Steer(Dropper d, Vector2 own, Vector2 other, bool onFlags, float dt)
        {
            if (onFlags)
            {
                if (Mathf.Abs(own.y) > StickDeadzone) d.Size = Mathf.Clamp(d.Size * Mathf.Exp(own.y * TriangleGrowth * dt), SmallestTriangle, LargestTriangle);
                if (other.magnitude > StickChooses) d.Way = other.normalized;
            }
            else if (OnOutlines)
            {
                if (own.magnitude > StickChooses)
                    d.Shape = Mathf.Abs(own.y) >= Mathf.Abs(own.x) ? own.y > 0 ? Square : Hexagon : own.x > 0 ? Triangle : Plus;
                if (other.magnitude > StickChooses) d.Hue = Mathf.Repeat(Mathf.Atan2(other.x, other.y) / (2 * Mathf.PI), 1); // red is up
            }
        }

        static float Varied(float size) => size * Random.Range(1 - SizeSpread, 1 + SizeSpread);

        static Vector3 Neon(float hue)
        {
            var c = Color.HSVToRGB(hue, 0.88f, 1);
            return new Vector3(c.r, c.g, c.b);
        }

        /// <summary>Something new for the part of the show that you are in.</summary>
        Drop Make(Dropper d, bool onFlags)
        {
            if (onFlags)
            {
                // Away from you is where you look now, on the planes above you and below you alike.
                Transform head = EnsoRig.Instance.Head;
                Vector3 ahead = head.forward;
                if (Mathf.Abs(ahead.y) > 0.95f) ahead = head.up * -Mathf.Sign(ahead.y); // straight up or down
                ahead = transform.InverseTransformDirection(ahead);
                var forward = new Vector2(ahead.x, ahead.z).normalized;
                Vector2 way = forward * d.Way.y + new Vector2(forward.y, -forward.x) * d.Way.x; // x is to the right, y along
                return new Drop { Look = BlackTriangle, Radius = d.Size / 0.95f, Color = new Vector3(way.y, way.x, 0) };
            }
            if (time < BlocksAt + DropsChange)
            {
                lastHue = Mathf.Repeat(lastHue + Random.Range(0.2f, 0.8f), 1); // never nearly the same twice in a row
                return new Drop { Look = Random.value < 0.5f ? WholeNote : HalfNote, Radius = Varied(NoteSize) * 3.1f, Color = Neon(lastHue) };
            }
            if (time < OutlinesAt + DropsChange)
            {
                lastGel = (lastGel + Random.Range(1, GelColors.Length)) % GelColors.Length;
                var c = GelColors[lastGel];
                return new Drop { Look = Gel, Radius = Varied(GelWidth) / 2, Growth = GelGrowth / 2, Color = new Vector3(c.r, c.g, c.b) };
            }
            if (OnOutlines) return new Drop { Look = d.Shape, Radius = Varied(ShapeSize) * 1.6f, Color = Neon(d.Hue) };
            nextLook = (nextLook + Random.Range(1, 4)) % Ripples; // never the same twice in a row
            return new Drop { Look = nextLook, Radius = DropWidth / 2 * Random.Range(1 - DropSpread, 1 + DropSpread), Growth = DropGrowth / 2, Strength = Random.Range(0.5f, 1.5f) };
        }

        /// <summary>Drops something where the ray goes through one of the planes, any of the three.</summary>
        bool Let(Pointer hand, Dropper dropper, bool onFlags)
        {
            Vector3 from = transform.InverseTransformPoint(hand.Origin), way = transform.InverseTransformDirection(hand.Direction).normalized;
            if (onFlags) // these lie flat: up and down is the way to them
            {
                from = new Vector3(from.y, from.x, from.z);
                way = new Vector3(way.y, way.x, way.z);
            }
            var material = (onFlags ? flags : walls).sharedMaterial;
            if (material == null) return false;
            float side = way.x < 0 ? -1 : 1, slope = Mathf.Max(Mathf.Abs(way.x), 1e-4f);
            float reach = (material.GetFloat(NearestId) + material.GetFloat(GapId) * nextPlane - from.x * side) / slope;
            float along = from.z + way.z * reach, across = from.y + way.y * reach;
            if (Mathf.Abs(along) > (calm ? CalmFar : material.GetFloat(FarId)) * 0.8f) { nextPlane = 0; return false; } // into the dark at the end

            var list = drops[nextPlane + (side > 0 ? Planes : 0)];
            if (list.Count >= DropsEach) list.RemoveAt(0);
            var d = Make(dropper, onFlags);
            d.Along = along;
            d.Across = across;
            list.Add(d);
            nextPlane = d.Look < Ripples ? (nextPlane + 1) % Planes : Random.Range(0, Planes);
            return true;
        }

        // ---------------- nebulae ----------------

        void FollowGaze(float dt)
        {
            sinceLast += dt;
            Vector3 look = EnsoRig.Instance.Head.forward;
            bool first = lastLook == Vector3.zero, turned = !first && Vector3.Angle(look, lastLook) > TurnForNew;
            if (!first && !(turned && sinceLast > NotBefore) && sinceLast < NewAfter) return;
            Vector3 at = first || turned ? look : Aside(look, 22);
            lastLook = look;
            sinceLast = 0;

            // Only a few large ones at a time: the oldest one makes room.
            Sight oldest = null;
            int fresh = 0;
            foreach (var s in sights)
                if (s.Large && s.On && s.Age < s.FadeAt)
                {
                    fresh++;
                    if (oldest == null || s.Age > oldest.Age) oldest = s;
                }
            if (fresh >= 3) oldest.FadeAt = oldest.Age;

            Appear(true, at, NebulaSize, NebulaDistance, nebulae, ref nextNebula);
            for (int i = 0; i < WondersEach; i++)
                Appear(false, Aside(at, Random.Range(38f, 65f)), Random.Range(SmallestWonder, LargestWonder), WonderDistance * Random.Range(0.6f, 1.2f), wonders, ref nextWonder);
        }

        /// <summary>This many degrees away, to any side.</summary>
        static Vector3 Aside(Vector3 way, float degrees) =>
            Quaternion.AngleAxis(Random.Range(0f, 360f), way) * Quaternion.AngleAxis(degrees, Vector3.Cross(way, Mathf.Abs(way.y) > 0.9f ? Vector3.right : Vector3.up)) * way;

        void Appear(bool large, Vector3 way, float degrees, float distance, Texture2D[] pictures, ref int next)
        {
            if (pictures.Length == 0) return;
            var s = sights.Find(x => x.Large == large && !x.On);
            if (s == null) return;
            var t = s.Picture.transform;
            t.position = EnsoRig.HeadPosition + way * distance;
            t.rotation = Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.95f ? Vector3.forward : Vector3.up) * Quaternion.Euler(0, 0, Random.Range(-35f, 35f));
            s.Size = distance * Mathf.Tan(degrees * Mathf.Deg2Rad);
            s.Age = 0;
            s.FadeAt = FadeInSeconds + StaySeconds;
            s.Picture.enabled = true;
            block.Clear();
            block.SetTexture(PictureId, pictures[next++ % pictures.Length]);
            block.SetFloat(CalmId, calm ? 1 : 0);
            s.Picture.SetPropertyBlock(block);
        }

        void Grow(Sight s, float dt)
        {
            if (!s.On) return;
            s.Age += dt;
            float shown = Mathf.SmoothStep(0, 1, s.Age / FadeInSeconds) * Mathf.SmoothStep(1, 0, (s.Age - s.FadeAt) / FadeOutSeconds);
            if (s.Age > s.FadeAt + FadeOutSeconds) { s.Picture.enabled = false; return; }
            float size = s.Size * (1 + Growth * s.Age);
            s.Picture.transform.localScale = new Vector3(size, size, size);
            s.Picture.GetPropertyBlock(block);
            block.SetFloat(ShownId, calm ? shown * CalmNebulae : shown);
            s.Picture.SetPropertyBlock(block);
        }

        static Texture2D[] Shuffled(string folder)
        {
            var all = Resources.LoadAll<Texture2D>(Folder + folder);
            if (all.Length == 0) Debug.LogWarning("[Enso] No pictures found in Resources/" + Folder + folder + ".");
            for (int i = all.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (all[i], all[j]) = (all[j], all[i]);
            }
            return all;
        }

        // ---------------- parts ----------------

        MeshRenderer Part(string name, Mesh mesh, string material)
        {
            var go = new GameObject(name) { layer = ShowLayer };
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Resources.Load<Material>(Folder + material);
            if (r.sharedMaterial == null) Debug.LogWarning("[Enso] Resources/" + Folder + material + ".mat not found, so a part of the light show is missing.");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.enabled = false;
            return r;
        }

        LineRenderer Ray(string name)
        {
            var line = new GameObject(name + " Aim") { layer = ShowLayer }.AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.positionCount = 2;
            line.startWidth = 0.004f;
            line.endWidth = 0.003f;
            line.sharedMaterial = rayMat;
            line.enabled = false;
            return line;
        }

        /// <summary>All around your head. The shaders move it along with you, so Unity must never think it is out of sight.</summary>
        static Mesh Box()
        {
            var corners = new Vector3[8];
            for (int i = 0; i < 8; i++) corners[i] = new Vector3(i % 2 * 2 - 1, i / 2 % 2 * 2 - 1, i / 4 * 2 - 1) * 5;
            return new Mesh
            {
                name = "All Around", vertices = corners, bounds = new Bounds(Vector3.zero, Vector3.one * 1000),
                triangles = new[] { 0, 1, 3, 0, 3, 2, 4, 7, 5, 4, 6, 7, 0, 4, 5, 0, 5, 1, 2, 3, 7, 2, 7, 6, 0, 2, 6, 0, 6, 4, 1, 5, 7, 1, 7, 3 }
            };
        }

        /// <summary>Stars at random places, but one in every little box of a grid, so that no part of the sky is empty or crowded.</summary>
        static Mesh StarField()
        {
            var places = new List<Vector3>(StarCount * 4);
            var corners = new List<Vector3>(StarCount * 4);
            var triangles = new List<int>(StarCount * 6);
            var random = new System.Random(2001);
            float cell = StarsReach * Mathf.Pow(4 * Mathf.PI / 3 / StarCount, 1f / 3);
            int half = Mathf.CeilToInt(StarsReach / cell);
            for (int x = -half; x < half; x++)
                for (int y = -half; y < half; y++)
                    for (int z = -half; z < half; z++)
                    {
                        var p = new Vector3(x + (float)random.NextDouble(), y + (float)random.NextDouble(), z + (float)random.NextDouble()) * cell;
                        float number = (float)random.NextDouble();
                        if (p.magnitude > StarsReach || p.magnitude < 1.2f) continue;
                        int v = places.Count;
                        for (int i = 0; i < 4; i++)
                        {
                            places.Add(p);
                            corners.Add(new Vector3(i % 2 * 2 - 1, i / 2 * 2 - 1, number));
                        }
                        triangles.AddRange(new[] { v, v + 2, v + 3, v, v + 3, v + 1 });
                    }
            var mesh = new Mesh { name = "Stars" };
            mesh.SetVertices(places);
            mesh.SetUVs(0, corners);
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000);
            return mesh;
        }

        /// <summary>From -1 to 1 each way, in many small pieces, so that a picture can bulge.</summary>
        static Mesh Sheet()
        {
            const int n = 48;
            var places = new List<Vector3>();
            var triangles = new List<int>();
            for (int y = 0; y <= n; y++)
                for (int x = 0; x <= n; x++)
                {
                    places.Add(new Vector3(x * 2f / n - 1, y * 2f / n - 1, 0));
                    if (x == n || y == n) continue;
                    int v = places.Count - 1;
                    triangles.AddRange(new[] { v, v + n + 1, v + n + 2, v, v + n + 2, v + 1 });
                }
            var mesh = new Mesh { name = "Sight" };
            mesh.SetVertices(places);
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4);
            return mesh;
        }
    }
}
