// Enso Soundscapes (Unity port) — rings and moons, which show what each planet will play when it reaches the
// start line (see TurnPlan in Core):
//   a bare planet     it will be silent
//   a ring            one note. When the planet explodes, the ring spreads and fades as the note rings out
//   moons             one for each note. The highest note is closest and fastest, the lowest farthest out and slowest
// Their colors are those of the same notes on the sound orbs. Before the energy beams, the moons lose hold of their
// planet and stay behind. From there each one falls into the beams just as its note sounds.
//
// MoonSet is what one planet carries, and works out where everything is. PlanetMoons puts them all on screen in one mesh.
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    /// <summary>The ring or the moons of one planet. It outlives the planet by as long as its notes take.</summary>
    public sealed class MoonSet
    {
        // ---- looks and timing: distances in meters, times in seconds ----
        const float FallSeconds = 1.3f;    // from leaving its orbit to landing in the beam
        const float CatchUpSeconds = 0.25f; // the fastest a moon falls when a hand rushes its planet
        const float LandingSeconds = 1.1f, RingOutSeconds = 2.4f;
        const float ShowSeconds = 0.8f, HideSeconds = 0.4f;
        const float FirstRound = 3.5f;     // how long the closest moon takes to go round. The others follow Kepler: farther is slower
        const float FirstOrbit = 1.6f;     // the closest orbit, in planet radiuses
        const float OrbitGap = 0.5f;       // from one orbit to the next, likewise, as long as they all fit
        const float LastOrbit = 0.9f;      // the farthest one, in belt sizes, so moons on neighboring rings never meet
        const float LandingSpread = 0.6f;  // how far along the beam they land on each side, in belt sizes: high notes toward the sun
        const float Lean = 24f, LeanVaries = 8f; // degrees that rings and orbits lean toward the middle, so that you see them open
        public const float RingFrom = 1.35f, RingTo = 2.2f; // in planet radiuses

        public TurnPlan Plan;
        /// <summary>0 = hidden, 1 = fully shown.</summary>
        public float Shown;
        /// <summary>Its planet has reached the start line this many seconds ago. Below 0 until then.</summary>
        public float Age = -1f;
        /// <summary>The rest of its notes won't come, so its moons fade.</summary>
        public bool Cut;
        /// <summary>PhraseEngine.PhrasesCut when its planet arrived.</summary>
        public int CutsBefore;
        /// <summary>The planet it belongs to: its radius, and where it is, in degrees past the energy beam. Kept from its last moment.</summary>
        public float Radius, Angle;
        /// <summary>How far each moon has fallen, 0 to 1, and how long ago it landed (below 0: not yet).</summary>
        readonly float[] fall, landed;
        readonly int[] rank;               // 0 = the highest note
        readonly float turn, lean;         // different for every set
        float behind;                      // degrees that the moons stay behind the planet
        bool placed;

        public int Count => Plan.Notes.Length;
        public bool HasRing => Count == 1;

        public MoonSet(TurnPlan plan, int seed)
        {
            Plan = plan;
            int n = plan.Notes.Length;
            fall = new float[n]; landed = new float[n]; rank = new int[n];
            for (int i = 0; i < n; i++)
            {
                landed[i] = -1f;
                for (int j = 0; j < n; j++)
                    if (plan.Notes[j].Midi > plan.Notes[i].Midi || plan.Notes[j].Midi == plan.Notes[i].Midi && j < i) rank[i]++;
            }
            var dice = new Dice(seed + 1);
            turn = dice.Next() * 360f;
            lean = Lean + (dice.Next() * 2f - 1f) * LeanVaries;
        }

        /// <summary>Everything has rung out, landed or faded.</summary>
        public bool Done
        {
            get
            {
                if (HasRing || Count == 0) return Age >= RingOutSeconds;
                foreach (float l in landed) if (l < LandingSeconds && !(Cut && Shown <= 0f && l < 0f)) return false;
                return true;
            }
        }

        /// <summary>
        /// Moves everything on. seconds: until the planet reaches the line, or below 0 for how long ago that was. angle: where the
        /// planet is, in degrees past the beam, -180 to 180.
        /// </summary>
        public void Move(OrbitRing r, float dt, float seconds, float angle, bool show)
        {
            Shown = Mathf.MoveTowards(Shown, show && !Cut ? 1f : 0f, dt / (show && !Cut ? ShowSeconds : HideSeconds));
            Angle = angle;
            if (HasRing || Count == 0) return;
            // The moons come to rest where the farthest one just clears the beam.
            float stop = (FarthestOrbit(r) + MoonSize(r, Count - 1) * 0.5f + 0.02f) / r.Radius * Mathf.Rad2Deg, ease = stop * 0.3f;
            float hold = 0f;
            if (Age >= 0f || angle <= 0f) hold = Mathf.Max(0f, angle + stop + ease * Mathf.Log(1f + Mathf.Exp(Mathf.Min(-(angle + stop) / ease, 60f))));
            behind = placed ? Mathf.MoveTowards(behind, hold, dt * 90f) : hold; // eases when a hand jerks the planet through
            placed = true;
            for (int i = 0; i < Count; i++)
            {
                if (landed[i] >= 0f) { landed[i] += dt; continue; }
                if (Cut) continue;
                float left = seconds + Plan.Notes[i].Delay;
                fall[i] = Mathf.MoveTowards(fall[i], Mathf.Clamp01(1f - left / FallSeconds), dt / CatchUpSeconds);
                if (fall[i] >= 1f && Age >= 0f) landed[i] = 0f;
            }
        }

        // ---------------- where things are, on the rings ----------------

        static float FarthestOrbit(OrbitRing r) => OrbitModel.BeltSize(r) * LastOrbit;

        /// <summary>How large the orbit of the moon of this rank is.</summary>
        float OrbitOf(OrbitRing r, int place)
        {
            float first = Mathf.Min(Radius * FirstOrbit, FarthestOrbit(r));
            return first + place * Mathf.Min(OrbitModel.PlanetSize(r) * 0.5f * OrbitGap, (FarthestOrbit(r) - first) / Mathf.Max(1, Count - 1));
        }

        /// <summary>Width of a moon. Lower notes have larger ones.</summary>
        float MoonSize(OrbitRing r, int place) =>
            Mathf.Lerp(0.022f, 0.075f, Mathf.InverseLerp(0.1f, 0.39f, OrbitModel.PlanetSize(r))) * Mathf.Lerp(0.8f, 1.3f, place / Mathf.Max(1f, Count - 1f))
            * Mathf.Lerp(1f, 0.75f, Mathf.InverseLerp(6f, 16f, Count));

        /// <summary>Two directions at right angles in the plane of the ring and the orbits, for a planet at this angle.</summary>
        void Plane(float angle, out Vector3 along, out Vector3 inward)
        {
            Vector3 outward = OrbitModel.PointAt(OrbitModel.StartAngle + angle, 1f);
            along = new Vector3(outward.z, 0, -outward.x);
            float a = lean * Mathf.Deg2Rad;
            inward = outward * -Mathf.Cos(a) + new Vector3(0, Mathf.Sin(a), 0);
        }

        /// <summary>A moon that is still there: where it is, and its width. False once it has landed.</summary>
        public bool MoonAt(OrbitRing r, float clock, int i, out Vector3 at, out float size)
        {
            int place = rank[i];
            float angle = Angle - behind, far = OrbitOf(r, place);
            Plane(angle, out var along, out var inward);
            // Speeds come from the orbits' usual sizes, so that nothing jumps when they grow with the planet.
            float usual = 1f + place * OrbitGap / FirstOrbit;
            float round = (turn + place * 137.5f + clock * 360f / (FirstRound * usual * Mathf.Sqrt(usual)) % 360f) * Mathf.Deg2Rad;
            Vector3 orbiting = OrbitModel.PointAt(OrbitModel.StartAngle + angle, r.Radius) + (along * Mathf.Cos(round) + inward * Mathf.Sin(round)) * far;
            at = Vector3.Lerp(orbiting, LandingAt(r, i), fall[i] * fall[i]); // faster and faster, as things fall
            size = MoonSize(r, place);
            return landed[i] < 0f;
        }

        /// <summary>Where on the beam a moon lands.</summary>
        Vector3 LandingAt(OrbitRing r, int i) =>
            OrbitModel.PointAt(OrbitModel.StartAngle, r.Radius + (rank[i] / Mathf.Max(1f, Count - 1f) * 2f - 1f) * LandingSpread * OrbitModel.BeltSize(r));

        /// <summary>The light where a moon has landed. age: 0 to 1. False if there is none.</summary>
        public bool Landing(OrbitRing r, int i, out Vector3 at, out float size, out float age)
        {
            at = LandingAt(r, i);
            age = landed[i] / LandingSeconds;
            size = MoonSize(r, rank[i]) * 6f;
            return landed[i] >= 0f && age < 1f;
        }

        /// <summary>The ring round the planet, or spreading from where it was: its middle, two directions, how far it reaches, where it begins (as a part of that), and how much is left.</summary>
        public bool Ring(OrbitRing r, out Vector3 at, out Vector3 along, out Vector3 inward, out float reach, out float from, out float left)
        {
            float t = Mathf.Clamp01(Age / RingOutSeconds), eased = 1f - (1f - t) * (1f - t);
            Plane(Angle, out along, out inward);
            at = OrbitModel.PointAt(OrbitModel.StartAngle + Angle, r.Radius);
            // It gets wider as it spreads, but slower than it spreads, so it thins out.
            float inner = Radius * RingFrom * Mathf.Lerp(1f, 3f, eased);
            reach = inner + Radius * (RingTo - RingFrom) * Mathf.Lerp(1f, 1.4f, eased);
            from = reach > 0f ? inner / reach : 0f;
            left = (1f - t) * (1f - t);
            return HasRing && left > 0f;
        }
    }

    public sealed class PlanetMoons
    {
        const float RingAlpha = 0.9f, LandingLight = 0.9f, CalmLanding = 0.5f; // calm: while "Photosensitive safe" is checked
        const float Moon = 2f, Landing = 3f; // EnsoMoons.shader knows these too

        readonly Mesh mesh;
        readonly Material mat;
        readonly MeshRenderer look;
        readonly List<Vector3> places = new List<Vector3>();
        readonly List<Vector4> parts = new List<Vector4>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> corners = new List<int>();

        public PlanetMoons(Transform rings)
        {
            var shader = Resources.Load<Shader>("EnsoMoons");
            if (shader == null) { Debug.LogWarning("[Enso] EnsoMoons shader not found, so the planets have no rings or moons."); return; }
            mesh = new Mesh { name = "Rings and Moons" };
            mesh.MarkDynamic();
            mat = new Material(shader);
            var go = new GameObject("Rings and Moons");
            go.transform.SetParent(rings, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            look = go.AddComponent<MeshRenderer>();
            look.sharedMaterial = mat;
            look.sortingOrder = 3; // over the planets' glow
        }

        /// <summary>Call it once the planets have their sizes for this frame.</summary>
        public void Show(OrbitModel model)
        {
            if (mesh == null) return;
            places.Clear(); parts.Clear(); colors.Clear();
            Fill(model, places, parts, colors);
            look.enabled = places.Count > 0;
            if (places.Count == 0) return;
            corners.Clear();
            for (int i = 0; i < places.Count; i += 4)
            {
                corners.Add(i); corners.Add(i + 1); corners.Add(i + 2);
                corners.Add(i); corners.Add(i + 2); corners.Add(i + 3);
            }
            mesh.Clear();
            mesh.SetVertices(places);
            mesh.SetUVs(0, parts);
            mesh.SetColors(colors);
            mesh.SetTriangles(corners, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (OrbitModel.OuterRadius * 2f + 3f));
        }

        /// <summary>Writes the four corners of each square. Rings come first, because moons and lights belong on top.</summary>
        public static void Fill(OrbitModel model, List<Vector3> places, List<Vector4> parts, List<Color> colors)
        {
            for (int pass = 0; pass < 2; pass++)
                foreach (var r in model.Rings)
                {
                    if (r.Muted || r.Shown <= 0f) continue;
                    for (int k = 0; k < r.Voice.Orbit.Count; k++)
                    {
                        ref var v = ref r.Views[k];
                        if (v.Moons == null || v.Alpha <= 0f || OrbitModel.Broken(r, k)) continue;
                        v.Moons.Radius = v.Size * 0.5f;
                        Add(model, r, v.Moons, v.Alpha, pass == 0, places, parts, colors);
                    }
                    foreach (var set in r.Falling) Add(model, r, set, 1f, pass == 0, places, parts, colors);
                }
        }

        static void Add(OrbitModel model, OrbitRing r, MoonSet set, float alpha, bool rings, List<Vector3> places, List<Vector4> parts, List<Color> colors)
        {
            alpha *= r.Shown;
            if (rings)
            {
                if (!set.HasRing || !set.Ring(r, out var at, out var along, out var inward, out float reach, out float from, out float left)) return;
                float shown = alpha * set.Shown * left * RingAlpha * OrbitArray.SeenAt(at);
                if (shown <= 0.004f) return;
                var c = ColorOf(set, 0, shown);
                for (int i = 0; i < 4; i++)
                {
                    float x = i == 0 || i == 3 ? -1f : 1f, y = i < 2 ? -1f : 1f;
                    places.Add(at + (along * x + inward * y) * reach);
                    parts.Add(new Vector4(x, y, 0f, from));
                    colors.Add(c);
                }
                return;
            }
            if (set.HasRing) return;
            for (int i = 0; i < set.Count; i++)
            {
                if (set.MoonAt(r, model.Clock, i, out var at, out float size))
                    Facing(at, size * 0.9f, Moon, ColorOf(set, i, alpha * set.Shown * OrbitArray.SeenAt(at)), places, parts, colors);
                else if (set.Landing(r, i, out at, out size, out float age))
                    Facing(at, size, Landing + age, ColorOf(set, i, alpha * (Photosensitive.Safe ? CalmLanding : LandingLight) * OrbitArray.SeenAt(at)), places, parts, colors);
            }
        }

        static Color ColorOf(MoonSet set, int note, float alpha)
        {
            var c = VoiceOrb.NoteColor(set.Plan.Notes[note].Midi);
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) c = c.linear;
            c.a = alpha;
            return c;
        }

        static void Facing(Vector3 at, float half, float kind, Color c, List<Vector3> places, List<Vector4> parts, List<Color> colors)
        {
            if (c.a <= 0.004f) return;
            for (int i = 0; i < 4; i++)
            {
                places.Add(at);
                parts.Add(new Vector4(i == 0 || i == 3 ? -1f : 1f, i < 2 ? -1f : 1f, half, kind));
                colors.Add(c);
            }
        }

        public void Dispose()
        {
            if (mesh != null) Object.Destroy(mesh);
            if (mat != null) Object.Destroy(mat);
        }
    }
}
