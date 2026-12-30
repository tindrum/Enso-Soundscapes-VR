// Enso Soundscapes (Unity port) — the bedroom beyond the monolith: a room as for Louis XIV, plain pale blue walls, and light
// from nowhere. You find yourself in it when the light show ends. A waltz plays. The only way out is a doorway without a
// door, and through it you see the moon, from the place where the monolith stood. The tempo orbs out there
// are in sight too, but not the ones that pass through the room. Those, and Enso's own music, come back when you are through it.
//
// The room is where the ground, the hills and the outer planets are too. EnsoBedroomMask.shader keeps those out of it, so
// nothing on the moon has to be hidden, and the view through the doorway is the real one.
//
// Every piece is a model of its own in Resources/EnsoBedroom/Models, made in Blender from Models/Bedroom, and gets its
// materials by name from Resources/EnsoBedroom/Materials. Layout, below, says where each one stands.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class Bedroom : MonoBehaviour
    {
        /// <summary>
        /// The song that is playing when you step out, by its name on the control panel: Sunlit Atrium, Luminous Drift, Cathedral Glass,
        /// Weightless Orbit, Felt & Mist or Moss & Reel. It starts, unheard, when you first come near the doorway.
        /// </summary>
        const string SongOutside = "Felt & Mist";

        // The room, in meters. It is 18 feet high. The circles on the walls are 0.3 m apart, 27 to a short wall and 44 to a long one, so
        // that one goes on round every corner. For another size, change the model of the room too.
        const float Width = 8.1f, Length = 13.2f, Height = 5.486f;
        const float DoorWall = 0.18f;               // from the middle of the monolith to the wall with the doorway
        const float FarWall = DoorWall + Length;
        const float DoorWidth = 0.95f, DoorHeight = 2.1f;
        const float StartsAt = FarWall - 3.75f;     // where you find yourself: 1 m before the ottoman
        const float Middle = DoorWall + Length / 2; // the star in the floor, with the sofa on one side and the closet on the other
        const float DeskAt = 2.3f;

        /// <summary>Where a piece stands: x to the right and z into the room as you come in, y up, and which way it is turned.</summary>
        readonly struct Place
        {
            public readonly string Model;
            public readonly Vector3 At;
            public readonly float Turned;
            public Place(string model, float x, float y, float z, float turned) { Model = model; At = new Vector3(x, y, z); Turned = turned; }
        }

        static readonly Place[] Layout =
        {
            new Place("room", 0, 0, 0, 0),
            new Place("door-casing", 0, 0, DoorWall, 0),
            new Place("bed", 0, 0, FarWall, 180),
            new Place("painting-pastoral", 0, 2.28f, FarWall, 180),
            new Place(HiddenPainting, 0, 2.28f, FarWall + AlcoveDepth, 180),
            new Place("ottoman", 0, 0, FarWall - 2.18f, 180),
            new Place("sofa", -Width / 2, 0, Middle, 90),
            new Place("painting-gallery", -Width / 2, 1.76f, Middle, 90),
            new Place("icosahedron", -Width / 2 - 0.225f, 1.33f, Middle, 90), // in the alcove behind it
            new Place("desk", Width / 2, 0, DeskAt, -90),
            new Place("ink-and-quill", Width / 2 - 0.41f, 0.7705f, DeskAt + 0.17f, -90),
            new Place("painting-portrait", Width / 2, 1.85f, DeskAt, -90),
            new Place("dodecahedron", Width / 2 + 0.20f, 1.535f, DeskAt, -90), // in the alcove behind it
            // The closet: two doors that don't open, 2 mm apart, and what you see between them and through their keyholes.
            new Place("closet-casing", Width / 2, 0, Middle, -90),
            new Place("closet-door-left", Width / 2, 0, Middle + 0.476f, -90),
            new Place("closet-door-right", Width / 2, 0, Middle - 0.476f, -90),
            new Place("closet", Width / 2, 0, Middle, -90),
            new Place("sputnik", Width / 2 + 0.62f, 0, Middle, -90),
        };

        // There is an alcove in the wall behind every painting, a few inches inside its frame. They are part of the model of the room. The one
        // behind the pastoral is shallow, and the hidden painting hangs in it. To give it a better picture, save that over painting-hidden.png in the Textures folder.
        const string HiddenPainting = "painting-hidden";
        const float AlcoveDepth = 0.064f;

        /// <summary>What you can't walk through and the ray stops at: the middle and the size of a box, in the room.</summary>
        static readonly (Vector3 at, Vector3 size)[] Furniture =
        {
            (new Vector3(0, 0.45f, FarWall - 1.10f), new Vector3(2.08f, 0.9f, 2.20f)),   // bed
            (new Vector3(0, 0.25f, FarWall - 2.46f), new Vector3(1.48f, 0.5f, 0.57f)),   // ottoman
            (new Vector3(-Width / 2 + 0.43f, 0.45f, Middle), new Vector3(0.86f, 0.9f, 2.10f)), // sofa
            (new Vector3(Width / 2 - 0.32f, 0.39f, DeskAt), new Vector3(0.64f, 0.78f, 1.24f)), // desk
        };

        const float FromWall = 0.25f, FromFurniture = 0.2f; // meters that your head keeps away when the thumbstick moves you
        const float NoseRoom = 0.1f;                // and when you walk up to a wall yourself
        const float Threshold = -0.12f;             // past this, you are through the doorway
        const float OrbsFadeFrom = -0.36f, OrbsGoneAt = -0.15f; // where the middle of a tempo orb is then. The largest ones are 0.33 m from there to their surface
        const float WellClear = 0.65f, BesideIt = 1.05f; // meters from the middle of the monolith, in front of it and beside it

        const float WhiteFor = 0.6f, WhiteFades = 5f; // seconds
        const float FacedUntil = WhiteFor + 0.4f;   // until then you are kept facing the bed. The white has only just begun to fade, by about 2%
        const float WaltzAfter = 3.5f, WaltzFades = 5f, WaltzLoudness = 0.4f;
        const float WaltzFadesFrom = 2.4f, WaltzInDoorway = 0.35f; // meters from the doorway, and how much of it is left when you stand there
        const float WaltzEnds = 1.2f;               // seconds that the rest takes to fade outside, while Enso's music comes back
        const float MusicReturns = 1.5f;            // seconds that Enso's music, which plays on unheard, takes to its usual loudness outside

        // After everything on the moon. The room's own queues are in its shaders: 3320 and 3340.
        // Unity goes by a renderer's sortingOrder before it looks at the queue, and some glows on the moon have one of up to 6. So
        // everything in the room has a higher one.
        const int RoomOrder = 100;
        // Within the room, each shadow comes after what it falls on and before what stands there. It is drawn a little closer than
        // it is, or it would flicker, and drawn last it would come through a thin thing just above it, such as the paper on the desk.
        const int FloorShadows = RoomOrder + 1, Pieces = RoomOrder + 2, DeskShadows = RoomOrder + 3, OnDesk = RoomOrder + 4;
        const int DoorwayOrder = RoomOrder + 5, HandsOrder = RoomOrder + 10;
        const string ShadowPart = "Floor shadow"; // what it is called in the models
        const int ClearQueue = 3300, DoorwayQueue = 3390, HandsQueue = 3500, RaysQueue = 3600;
        const int RoomLayer = 8;
        const string Folder = "EnsoBedroom/";

        static Bedroom current;
        static readonly int WhiteId = Shader.PropertyToID("_EnsoRoomWhite"), FarId = Shader.PropertyToID("_Far");

        Monolith monolith;
        Action playerLeft;
        WalkPlan plan;
        GameObject room;
        AudioSource waltz;
        Material doorwayWhite;
        readonly List<Material> made = new List<Material>();
        readonly List<Renderer> first = new List<Renderer>(); // these are drawn before the moon
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        readonly Dictionary<Material, int> usualQueue = new Dictionary<Material, int>();
        readonly Dictionary<Renderer, int> usualOrder = new Dictionary<Renderer, int>();
        Locomotion walking;
        Func<Vector3, Vector3, Vector3> usualLimit;
        Func<float, float, float> usualGround;
        float usualReach, age, moonBack, waltzLeft;
        bool inside, underway, songStarted;

        // ---------------- coming in and going out ----------------

        /// <summary>
        /// Loads the room in the background, so that Begin doesn't make the picture stutter. It keeps until Begin is called.
        /// </summary>
        public static void Prepare() => Get();

        static Bedroom Get()
        {
            if (current == null)
            {
                current = new GameObject("Bedroom").AddComponent<Bedroom>();
                current.StartCoroutine(current.LoadSlowly());
            }
            return current;
        }

        /// <summary>
        /// Puts you in the bedroom, all white at first. This is the only way in, whatever leads to it. Its doorway stands in the monolith's place, and
        /// leads out on the side with the text. When you are well clear of that place, the room is gone and the monolith stands there, even if
        /// it didn't when you came in. Then playerLeft is called, once.
        /// </summary>
        public static void Begin(Monolith monolith, Action playerLeft = null)
        {
            var b = Get();
            if (b.underway) return;
            b.Enter(monolith, playerLeft);
        }

        void Enter(Monolith monolith, Action left)
        {
            StopAllCoroutines();
            if (room == null) Build();
            this.monolith = monolith;
            monolith.MakeRoom();
            underway = inside = true;
            playerLeft = left;
            age = 0;
            transform.SetPositionAndRotation(new Vector3(monolith.transform.position.x, 0, monolith.transform.position.z),
                Quaternion.Euler(0, monolith.transform.eulerAngles.y, 0));

            var rig = EnsoRig.Instance;
            rig.PassThrough.Set(false); // the way out leads to the moon
            foreach (var hand in new[] { rig.Left, rig.Right, rig.MousePointer }) (hand.Held as Grabbable)?.Drop();
            walking = rig.Locomotion;
            usualLimit = walking.Limit;
            usualGround = walking.GroundAt;
            usualReach = walking.Reach;
            walking.Reach = 30; // the far corners are about 17 m from the middle of the moon base
            walking.GroundAt = (x, z) => transform.InverseTransformPoint(x, 0, z).z < 0 ? MoonGround.HeightAt(x, z) : 0; // the floor, and the moon outside
            walking.Limit = Allowed;
            FaceTheBed();

            Pointer.Sees = 1 << RoomLayer;
            BringForward(rig.GetComponentsInChildren<Renderer>(true));
            BringForward(walking.Lines);
            Shader.SetGlobalFloat(WhiteId, 1);
            room.SetActive(true);
            OrbitArray.Seen = OnTheMoon;
            EnsoAudio.Ambience = 0;
            KeepPlaying();
        }

        /// <summary>Before the ottoman, with the bed behind it straight ahead, whichever way you have turned.</summary>
        void FaceTheBed() => walking.MoveTo(transform.TransformPoint(0, 0, StartsAt), transform.forward);

        /// <summary>Enso plays on unheard while you are in the room, also if you had stopped it, so that you come back to its music and moving orbs.</summary>
        static void KeepPlaying() => EnsoApp.Instance.Conductor.SetPlaying(true); // does nothing if it is playing already

        /// <summary>
        /// Starts SongOutside from its beginning, with auto-cycle on, so that you step out into music that has just got going, and not into
        /// one of its quiet stretches. After that it goes on as usual, however long you stay.
        /// </summary>
        void StartSong()
        {
            songStarted = true;
            var conductor = EnsoApp.Instance.Conductor;
            conductor.Cycler.SetEnabled(true);
            foreach (var song in EnsoData.Presets)
            {
                if (song.Value.Name != SongOutside) continue;
                conductor.SelectTrack(song.Key);
                return;
            }
            Debug.LogWarning("[Enso] There is no song called \"" + SongOutside + "\", so the music just plays on. See SongOutside in Bedroom.cs.");
        }

        /// <summary>You are through the doorway. What is behind you goes, and only the moon is left.</summary>
        void Vanish()
        {
            inside = false;
            waltzLeft = waltz.volume;
            Destroy(room);
            Pointer.Sees = ~0;
            foreach (var m in usualQueue) if (m.Key != null) m.Key.renderQueue = m.Value;
            usualQueue.Clear();
            foreach (var r in usualOrder) if (r.Key != null) r.Key.sortingOrder = r.Value;
            usualOrder.Clear();
            Shader.SetGlobalFloat(WhiteId, 0);
            StartCoroutine(BringMoonBack());
        }

        /// <summary>
        /// For OrbitArray: how much you see of what is on the rings at this place. In the room there is nothing, and what gets near the wall with
        /// the doorway from outside fades away before any of it comes through. Once you are out, all of that comes back.
        /// </summary>
        float OnTheMoon(Vector3 at)
        {
            float z = transform.InverseTransformPoint(at).z;
            return Mathf.Max(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(OrbsGoneAt, OrbsFadeFrom, z)), moonBack);
        }

        /// <summary>Enso's music, which the waltz makes way for, and the tempo orbs and rings where the room was.</summary>
        IEnumerator BringMoonBack()
        {
            for (float t = 0; t < MusicReturns; t += Time.deltaTime)
            {
                EnsoAudio.Ambience = moonBack = t / MusicReturns;
                waltz.volume = waltzLeft * (1 - Mathf.SmoothStep(0, 1, t / WaltzEnds));
                yield return null;
            }
            waltz.Stop();
            EnsoAudio.Ambience = 1;
            OrbitArray.Seen = null;
        }

        void Leave()
        {
            walking.Limit = usualLimit;
            walking.GroundAt = usualGround;
            walking.Reach = usualReach;
            underway = false;
            current = null;
            Destroy(gameObject, 2 * MusicReturns); // the music and the tempo orbs may still be coming back
            monolith.StandAgain();
            playerLeft?.Invoke();
        }

        void OnDestroy()
        {
            foreach (var m in made) Destroy(m);
            if (current == this) current = null;
            if (inside) { Pointer.Sees = ~0; Shader.SetGlobalFloat(WhiteId, 0); } // the app is closing
            if (OrbitArray.Seen == OnTheMoon) OrbitArray.Seen = null;
        }

        /// <summary>Hands and rays are drawn after the room, or its walls would cover them.</summary>
        void BringForward(IEnumerable<Renderer> renderers)
        {
            foreach (var r in renderers)
            {
                if (!usualOrder.ContainsKey(r)) usualOrder[r] = r.sortingOrder;
                r.sortingOrder = HandsOrder + usualOrder[r];
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || usualQueue.ContainsKey(m)) continue;
                    usualQueue[m] = m.renderQueue;
                    m.renderQueue = m.renderQueue > 2500 ? RaysQueue : HandsQueue;
                }
            }
        }

        void Update()
        {
            if (!underway) return;
            age += Time.deltaTime;
            Vector3 head = transform.InverseTransformPoint(EnsoRig.HeadPosition);
            if (inside && head.z < Threshold) // on foot, or in one jump from anywhere in the room
            {
                if (!songStarted) StartSong();
                Vanish();
            }
            else if (inside)
            {
                KeepPlaying();
                if (age < FacedUntil) FaceTheBed();
                float white = 1 - Mathf.SmoothStep(0, 1, (age - WhiteFor) / WhiteFades);
                Shader.SetGlobalFloat(WhiteId, white);
                if (doorwayWhite != null) Ui3D.SetColor(doorwayWhite, new Color(1, 1, 1, white));

                float toDoorway = new Vector2(head.x, Mathf.Max(0, head.z - DoorWall)).magnitude;
                if (!songStarted && toDoorway < WaltzFadesFrom) StartSong(); // once, or it would start over each time you come near
                float loud = Mathf.Lerp(WaltzInDoorway, 1, Mathf.SmoothStep(0, 1, toDoorway / WaltzFadesFrom));
                EnsoAudio.Ambience = 0;
                if (waltz.clip != null && !waltz.isPlaying && age - Time.deltaTime < WaltzAfter && age >= WaltzAfter) waltz.Play();
                waltz.volume = WaltzLoudness * loud * Mathf.Clamp01((age - WaltzAfter) / WaltzFades);

                KeepIn(head);
            }
            if (!inside && (head.z <= -WellClear || Mathf.Abs(head.x) >= BesideIt || head.z >= WellClear)) Leave();
        }

        // ---------------- walking ----------------

        static WalkPlan MakePlan()
        {
            var solid = new WalkPlan.Area[Furniture.Length];
            for (int i = 0; i < solid.Length; i++)
            {
                var (at, size) = Furniture[i];
                solid[i] = new WalkPlan.Area(at.x - size.x / 2, at.x + size.x / 2, at.z - size.z / 2, at.z + size.z / 2).Grown(FromFurniture);
            }
            float side = DoorWidth / 2 - 0.18f;
            return new WalkPlan(new WalkPlan.Area(-Width / 2 + FromWall, Width / 2 - FromWall, DoorWall + FromWall, FarWall - FromWall),
                new WalkPlan.Area(-side, side, -WellClear - 0.25f, DoorWall + FromWall + 0.1f), solid);
        }

        /// <summary>
        /// For Locomotion: where a step or a teleport to this place takes you. Through the doorway you can teleport as far out on the moon as
        /// from anywhere else. A place that a wall hides from you takes you to that wall.
        /// </summary>
        Vector3 Allowed(Vector3 from, Vector3 to)
        {
            Vector3 at = transform.InverseTransformPoint(to);
            if (inside)
            {
                Vector3 you = transform.InverseTransformPoint(from);
                bool past = at.z < DoorWall, through = past && WalkPlan.Through(you.x, you.z, at.x, at.z, DoorWall, DoorWidth / 2);
                if (through && at.z <= -WellClear) return OnMoon(at, to.y);
                if (past && !through) at.z = DoorWall + FromWall;
                plan.Nearest(ref at.x, ref at.z);
                Vector3 spot = transform.TransformPoint(at);
                return new Vector3(spot.x, to.y, spot.z);
            }
            at.z = Mathf.Min(at.z, -WellClear); // the monolith is about to stand here again
            return OnMoon(at, to.y);
        }

        /// <summary>This place in front of the doorway, or the nearest one that you can get to on the moon.</summary>
        Vector3 OnMoon(Vector3 at, float height)
        {
            Vector3 spot = transform.TransformPoint(at);
            spot.y = 0;
            spot = Vector3.ClampMagnitude(spot, usualReach);
            return new Vector3(spot.x, height, spot.z);
        }

        /// <summary>When you walk into a wall on your own feet, the room moves along with you, so that you never see behind it.</summary>
        void KeepIn(Vector3 head)
        {
            float x = head.x, z = head.z;
            if (!EnsoRig.Instance.XrActive) plan.Nearest(ref x, ref z); // the keyboard doesn't ask Locomotion
            else if (z < DoorWall + NoseRoom && Mathf.Abs(x) < DoorWidth / 2) x = Mathf.Clamp(x, -DoorWidth / 2 + NoseRoom, DoorWidth / 2 - NoseRoom);
            else
            {
                x = Mathf.Clamp(x, -Width / 2 + NoseRoom, Width / 2 - NoseRoom);
                z = Mathf.Clamp(z, DoorWall + NoseRoom, FarWall - NoseRoom);
            }
            if (x == head.x && z == head.z) return;
            EnsoRig.Instance.transform.position += transform.TransformVector(x - head.x, 0, z - head.z);
        }

        // ---------------- building ----------------

        IEnumerator LoadSlowly()
        {
            foreach (var piece in Layout)
                yield return Resources.LoadAsync<GameObject>(Folder + "Models/" + piece.Model);
            foreach (string name in MaterialNames())
                yield return Resources.LoadAsync<Material>(Folder + "Materials/" + name);
            yield return Resources.LoadAsync<AudioClip>(Folder + "Sounds/blue-danube");
            if (room == null) Build();
        }

        static IEnumerable<string> MaterialNames()
        {
            var names = new HashSet<string>();
            foreach (var piece in Layout)
            {
                var model = Resources.Load<GameObject>(Folder + "Models/" + piece.Model);
                if (model == null) continue;
                foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials) if (m != null) names.Add(m.name);
            }
            return names;
        }

        void Build()
        {
            plan = MakePlan();
            room = new GameObject("Room");
            room.SetActive(false);
            room.transform.SetParent(transform, false);
            var down = Resources.Load<AudioClip>(Folder + "Sounds/door-handle-down");
            var up = Resources.Load<AudioClip>(Folder + "Sounds/door-handle-up");
            var scrape = Resources.Load<AudioClip>(Folder + "Sounds/painting-scrape");
            foreach (var place in Layout)
            {
                var piece = Piece(place);
                if (piece == null) continue;
                if (place.Model == "room" || place.Model == "closet") Mask(piece);
                var lever = place.Model.StartsWith("closet-door") ? Find(piece, "Handle") : null;
                if (lever != null) DoorHandle.Create(piece, lever, down, up);
                if (place.Model.StartsWith("painting-") && place.Model != HiddenPainting) WallPainting.Create(piece, scrape);
            }
            Colliders();

            // Until the white has faded, the doorway is white too.
            var quad = Ui3D.Quad(room.transform, "White doorway", new Vector2(DoorWidth + 0.2f, DoorHeight + 0.2f), Color.white,
                new Vector3(0, DoorHeight / 2, -0.24f), false);
            quad.transform.localRotation = Quaternion.Euler(0, 180, 0);
            doorwayWhite = Ui3D.Transparent(Color.white);
            doorwayWhite.renderQueue = DoorwayQueue;
            made.Add(doorwayWhite);
            quad.GetComponent<MeshRenderer>().sharedMaterial = doorwayWhite;

            waltz = gameObject.AddComponent<AudioSource>(); // not in the room, because it still fades when that is gone
            waltz.clip = Resources.Load<AudioClip>(Folder + "Sounds/blue-danube");
            if (waltz.clip == null) Debug.LogWarning("[Enso] blue-danube is missing from Resources/EnsoBedroom/Sounds, so the bedroom is silent.");
            waltz.playOnAwake = false;
            waltz.spatialBlend = 0;
            waltz.volume = 0;

            foreach (var t in room.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = RoomLayer;
            foreach (var r in room.GetComponentsInChildren<Renderer>(true)) if (!first.Contains(r)) r.sortingOrder = OrderOf(r);
        }

        /// <summary>When this is drawn, among the things in the room.</summary>
        int OrderOf(Renderer r)
        {
            if (r.sharedMaterial == doorwayWhite) return DoorwayOrder;
            Transform piece = r.transform;
            while (piece.parent != room.transform) piece = piece.parent;
            if (piece.name == "room" || piece.name == "closet") return RoomOrder;
            bool shadow = r.name == ShadowPart;
            if (piece.name == "ink-and-quill") return shadow ? DeskShadows : OnDesk;
            return shadow ? FloorShadows : Pieces;
        }

        /// <summary>One model at its place, in the app's materials.</summary>
        Transform Piece(Place place)
        {
            var model = Resources.Load<GameObject>(Folder + "Models/" + place.Model);
            if (model == null) { Debug.LogWarning("[Enso] " + place.Model + " is missing from Resources/EnsoBedroom/Models."); return null; }
            var piece = new GameObject(place.Model).transform;
            piece.SetParent(room.transform, false);
            piece.localPosition = place.At;
            piece.localRotation = Quaternion.Euler(0, place.Turned, 0);
            // The model keeps the turn and scale that it was imported with.
            Instantiate(model, piece, false);
            foreach (var r in piece.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Named(mats[i] != null ? mats[i].name : "");
                r.sharedMaterials = mats;
            }
            return piece;
        }

        Material Named(string name)
        {
            if (materials.TryGetValue(name, out var found)) return found;
            var m = Resources.Load<Material>(Folder + "Materials/" + name);
            if (m == null)
            {
                Debug.LogWarning("[Enso] There is no material called \"" + name + "\" in Resources/EnsoBedroom/Materials, so what uses it is plain white.");
                m = Resources.Load<Material>(Folder + "Materials/Chalk");
            }
            return materials[name] = m;
        }

        static Transform Find(Transform piece, string name)
        {
            foreach (var t in piece.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            Debug.LogWarning("[Enso] The model " + piece.name + " has no part called " + name + ".");
            return null;
        }

        /// <summary>Draws the walls, floor and ceiling of the room or the closet twice more, to keep the moon out. See EnsoBedroomMask.shader.</summary>
        void Mask(Transform shell)
        {
            var shader = Resources.Load<Shader>("EnsoBedroomMask");
            if (shader == null) { Debug.LogWarning("[Enso] EnsoBedroomMask shader not found, so the moon shows inside the bedroom."); return; }
            var close = new Material(shader) { name = "Keep the moon out" };
            var far = new Material(shader) { name = "Make room for the room", renderQueue = ClearQueue };
            far.SetFloat(FarId, 1);
            made.Add(close);
            made.Add(far);
            foreach (var filter in shell.GetComponentsInChildren<MeshFilter>(true))
                foreach (var material in new[] { close, far })
                {
                    var go = new GameObject(material.name);
                    go.transform.SetParent(filter.transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                    var all = new Material[filter.sharedMesh.subMeshCount];
                    for (int i = 0; i < all.Length; i++) all[i] = material;
                    var drawn = go.AddComponent<MeshRenderer>();
                    drawn.sharedMaterials = all;
                    if (material == close) first.Add(drawn);
                }
        }

        void Colliders()
        {
            const float thick = 0.3f;
            float side = (Width - DoorWidth) / 2;
            void Solid(Vector3 at, Vector3 size)
            {
                var box = room.AddComponent<BoxCollider>();
                box.center = at;
                box.size = size;
            }
            foreach (var (at, size) in Furniture) Solid(at, size);
            foreach (int s in new[] { -1, 1 })
            {
                Solid(new Vector3(s * (Width + thick) / 2, Height / 2, Middle), new Vector3(thick, Height, Length));
                Solid(new Vector3(s * (DoorWidth + side) / 2, Height / 2, DoorWall - thick / 2), new Vector3(side, Height, thick));
            }
            Solid(new Vector3(0, Height / 2, FarWall + thick / 2), new Vector3(Width, Height, thick));
            Solid(new Vector3(0, (Height + DoorHeight) / 2, DoorWall - thick / 2), new Vector3(DoorWidth, Height - DoorHeight, thick));
            Solid(new Vector3(0, -thick / 2, Middle), new Vector3(Width, thick, Length));
            Solid(new Vector3(0, Height + thick / 2, Middle), new Vector3(Width, thick, Length));
        }
    }
}
