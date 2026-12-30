// Enso Soundscapes (Unity port) — planets orbiting around you, just overhead,
// grown out of the web version's "Loop orbits" view. Each instrument has a ring
// in its color, fastest loop in the middle, slowest on the outside. Several
// planets share a ring, spaced so that one reaches the start line exactly once per
// loop. That line is the energy between the sun and Planet X (SunAndPlanetX.cs). There
// the instrument rolls its dice: a wide colored ripple and burst mean it plays, a small gray one means it rests.
// You can hold a planet and drag it along its ring (see TempoOrb); its note
// waits with it, because VoiceOrbit in Core times the music by the same planets.
// Rings and moons show beforehand what a planet will play (PlanetMoons).
//
// Each planet is a ball with a cell-patterned surface (EnsoOrb.shader). The glow
// around it, its tail and its sparks are one particle system (one draw call). At
// the start line it shatters along the seams of that pattern (PlanetShatter).
// OrbitModel works out where things are; OrbitArray puts them on screen.
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    /// <summary>One instrument's ring: where it is, and what its planets are doing.</summary>
    public sealed class OrbitRing
    {
        public VoiceState Voice;
        public Color Color;
        /// <summary>Place from the middle: 0 is the innermost ring. Changes when another track has other loop times.</summary>
        public int Rank;
        /// <summary>0 = invisible, 1 = fully shown. Drops to 0 while the ring changes place.</summary>
        public float Shown;
        /// <summary>The ring is about to change place, or doing so.</summary>
        public bool Moving;
        public float Pulse;
        public int LastRolls;
        public double BurstTurns; // how many times round an undisturbed planet had been by then
        public float BurstAge = float.MaxValue;
        public bool BurstPlayed;
        public Vector3[] SparkDirs;
        /// <summary>The hot aurora where one of this ring's belts is caught in the energy beam: 0 to 1.</summary>
        public float Blaze;
        /// <summary>How fast the latest planet was still going when it exploded, as a part of its usual speed. Its remains keep that speed.</summary>
        public float BurstSpeed = OrbitModel.SlowTo;
        /// <summary>
        /// The planet that pushes into the energy beams now (see BeamThreads): where its middle is or was, and its radius. NetPress is how deep
        /// it is in them, in radiuses: 0 = its front only just touches. NetSide is 1 if it came the usual way, and -1 if a hand brings it back
        /// through from behind. NetBurst is how far the beams have sprung back after they lost it, 0 to 1.
        /// </summary>
        public Vector3 NetAt;
        public float NetRadius, NetPress, NetSide, NetBurst;
        /// <summary>Makes the beams part differently round each planet.</summary>
        public float NetSeed;
        /// <summary>The planet that a hand has pulled all the way through them is still near, and doesn't count.</summary>
        public bool NetSlipped;
        /// <summary>The rings and moons that planets have left at the start line, and that haven't rung out or landed yet.</summary>
        public readonly List<MoonSet> Falling = new List<MoonSet>();
        public readonly OrbView[] Views = new OrbView[OrbitModel.MaxPlanets];

        /// <summary>Degrees between evenly spaced planets, which is how far each one travels per loop.</summary>
        public float StepDegrees => 360f / Voice.Orbit.Count;
        /// <summary>Degrees since planet i was last at the start line.</summary>
        public float PastDegrees(int i) => (float)(Voice.Orbit.Past(i) * StepDegrees);
        public float Radius => OrbitModel.RadiusOf(Rank);
        public bool Muted => Voice.Muted || Voice.UserMuted;
    }

    /// <summary>How one planet looks right now. Everything eases, so nothing jumps when you drag it.</summary>
    public struct OrbView
    {
        /// <summary>Which of the many surfaces it has. It keeps that for good, even when its number changes.</summary>
        public int Seed;
        public float Alpha;
        /// <summary>It is new, and still fading in.</summary>
        public bool Forming;
        /// <summary>Width in meters and whitening, as last drawn.</summary>
        public float Size, Bright;
        /// <summary>Degrees the planet has turned around itself. It stops turning while it's held up.</summary>
        public float Spin;
        /// <summary>0 = normal size, 1 = as big and bright as it gets at the start line.</summary>
        public float Grow;
        /// <summary>Lit up because you point at it or hold it.</summary>
        public float Lit;
        /// <summary>Length of the tail: 0 when it has stopped.</summary>
        public float Tail;
        /// <summary>How much of the belt around it shows.</summary>
        public float Belt;
        /// <summary>The belt turns to lightning as it grows back. 0 to 1.</summary>
        public float BeltZap;
        /// <summary>How far the belt has grown back from the middle since its planet exploded. 1 = all the way.</summary>
        public float BeltReach;
        /// <summary>How far the belt has drifted apart after its planet exploded. 0 = whole.</summary>
        public float BeltRelease;
        /// <summary>Switched on by hand. A belt that is off still shows by itself when it is needed.</summary>
        public bool BeltOn;
        /// <summary>It was only just switched, so it answers quickly.</summary>
        public bool BeltSwitched;
        /// <summary>How far its belt overlaps one on another ring: 0 = they only touch, 1 = as far as they ever do.</summary>
        public float Near;
        /// <summary>How close it is to the energy beam: 0 = its belt is well clear, 1 = its surface touches the beam.</summary>
        public float Beam;
        /// <summary>How much of a grip the hand has had on it lately, 0 to 1. A planet you move doesn't get slowed by the beam.</summary>
        public float Handled;
        /// <summary>Where it is, seen from the middle of the rings.</summary>
        public Vector3 At;
        /// <summary>How much of it OrbitArray.Seen lets you see: 0 to 1.</summary>
        public float Seen;
        public bool Hovered;
        /// <summary>How close the hand is to losing its grip, 0 to 1.</summary>
        public float Strain;
        /// <summary>Its ring or moons, for the notes it will play. Empty for a rest, null at the very start.</summary>
        public MoonSet Moons;
    }

    /// <summary>Two belts that overlap, or one that is caught in the energy beam, and the glow in the space they share.</summary>
    public struct BeltMeeting
    {
        public Vector3 Middle, Along; // the middle of the shared space, and the direction from one planet to the other
        public float Length, Width;   // of the shared space, in meters: along that direction, and across it
        public Color Color;
        public float Glow, Seed;      // Glow: 0 to 1
        /// <summary>In the energy beam, so it burns in hot colors.</summary>
        public bool Hot;
    }

    public sealed class OrbitModel
    {
        // ---- the layout: distances in meters, angles in degrees clockwise from straight ahead ----
        public const float InnerRadius = 1.2f;
        public const float OuterRadius = MoonGround.FloorRadius * 0.8f;
        /// <summary>From the middle outward. The wide gap after the third ring is kept free for an asteroid belt, and
        /// for the monolith, whose nearest corner is 3.54 m from the middle.</summary>
        static readonly float[] RingRadii = { InnerRadius, 2.5f, 3.24f, 5.6f, 6.8f, OuterRadius };
        /// <summary>Planet widths, loosely after the solar system: three small ones, then three giants.</summary>
        static readonly float[] PlanetWidths = { 0.10f, 0.16f, 0.13f, 0.39f, 0.34f, 0.27f };
        /// <summary>Off to the right, because the control panel would hide it straight ahead.</summary>
        public const float StartAngle = 45f;
        /// <summary>
        /// Planets on each ring, from the middle outward. More planets means a slower-turning ring. Rings whose
        /// belts can touch need different numbers, or else all their planets pass each other at the same moment.
        /// </summary>
        static readonly int[] PlanetsPerRing = { 3, 4, 5, 5, 6, 5 };
        public const int MaxPlanets = VoiceOrbit.Most;
        /// <summary>How close another planet may come to one you hold, center to center, in planet widths.</summary>
        public const float BeltGap = 4f;

        /// <summary>
        /// How far the belts on each ring reach from their planets, in meters. Only the giants' belts are large
        /// enough to touch one on another ring, and then only while the planets pass each other.
        /// </summary>
        static readonly float[] BeltSizes = { 0.34f, 0.40f, 0.33f, 0.70f, 0.60f, 0.67f };

        const float GrowTo = 2.46f, GiantGrowTo = 1.68f;  // size on reaching the start line, times normal
        const float GiantSize = 0.2f;                   // planets wider than this are giants. They grow less, to stay clear of heads
        const float ReturnAngle = 30f, ReturnFade = 12f; // where a planet starts to fade back in, and over how far
        const float FormSpeed = 2f;  // how much faster a new planet forms than one that returns
        const float SpinSpeed = 14f; // degrees per second
        const float RingFadeSeconds = 0.8f;
        const float BurstSeconds = 2.2f, VanishSeconds = 0.3f;
        const float ShatterSeconds = 3.6f, CrumbleSeconds = 2f; // when the instrument plays, and when it rests
        /// <summary>
        /// How deep a planet has pushed into the energy beams when it explodes, in grown radiuses from where its front first touches them. Less than
        /// 1, so its middle never gets there. The beams are what slows it down: that starts as it touches them, and SlowTo is what is left of its
        /// speed when it explodes. The planet moves a little faster before all that, so that it is still on time for the music.
        /// </summary>
        const float PressAtLine = 0.9f;
        public const float SlowTo = 0.4f;
        const float CatchUp = 30f; // degrees over which it moves faster
        const float NetSpringSeconds = 1.3f; // how long the beams swing after they lose a planet
        const float NetSlips = 1.3f;         // how deep a hand can push a planet before the beams slip off it
        const float BeltReleaseSeconds = 1.3f, BeltRegrowSeconds = 3f;
        const float FoldSeconds = 0.3f, UnfoldSeconds = 0.8f;
        const float BeamBeltFade = 1.4f; // per second, for a belt that reaches the energy beam
        const float BeamNotice = 2.2f;   // a belt starts to show this many times its own reach from the beam
        const float BeltFade = 0.4f, QuickBeltFade = 2.5f; // per second: by itself, and when you switch it or need it
        const float GlowInSeconds = 1.2f, GlowOutSeconds = 1.8f;
        public const int MaxMeetings = 18;     // up to 6 of them in the energy beam
        const int Motes = 16, HotMotes = 30;   // charged particles in each meeting
        const float BlazeInSeconds = 0.5f, BlazeOutSeconds = 2.4f, BlazeHold = 0.9f;
        const float LargestRipple = 1.1f; // meters
        const int Sparks = 40, TailDots = 6, FlashDots = 10;
        const float CalmGlare = 0.02f; // of the flash of an explosion, while "Photosensitive safe" is checked
        const float FlashSeconds = 0.5f, ShockSeconds = 1.3f, LargestShock = 2.4f; // meters
        public const int MaxDots = 6 * MaxPlanets * (1 + TailDots) + 6 * (Sparks + FlashDots) + MaxMeetings * HotMotes;

        public readonly List<OrbitRing> Rings = new List<OrbitRing>();
        readonly List<OrbitRing> bySpeed = new List<OrbitRing>();

        /// <summary>The belts that overlap now: the first MeetingCount of these.</summary>
        public readonly BeltMeeting[] Meetings = new BeltMeeting[MaxMeetings];
        public int MeetingCount { get; private set; }
        /// <summary>Set to fold all belts into their planets, out of the way of the menu.</summary>
        public bool FoldBelts;
        /// <summary>How far they are folded away: 0 = not at all, 1 = gone.</summary>
        public float Fold { get; private set; }
        /// <summary>Seconds since the start, for things that move by themselves.</summary>
        public float Clock { get; private set; }
        float[] glows; // for each pair of planets on different rings
        bool[] together; // pairs that have been close from the start: their belts stay hidden until they next meet

        readonly ProbabilityEngine prob;
        int nextSet; // makes each set of moons a little different

        public OrbitModel(ProbabilityEngine prob, VoiceDef[] voices, System.Func<string, Color> colorOf)
        {
            this.prob = prob;
            var rnd = new System.Random(7);
            foreach (var def in voices)
            {
                var v = prob.Voice(def.Id);
                var ring = new OrbitRing { Voice = v, Color = colorOf(def.Hue), SparkDirs = new Vector3[Sparks] };
                for (int i = 0; i < Sparks; i++)
                {
                    // Evenly spread directions with a little irregularity.
                    float y = 1f - 2f * (i + 0.5f) / Sparks, a = i * 2.4f + (float)rnd.NextDouble() * 0.8f, r = Mathf.Sqrt(1f - y * y);
                    ring.SparkDirs[i] = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r) * (0.55f + 0.45f * (float)rnd.NextDouble());
                }
                for (int i = 0; i < MaxPlanets; i++) ring.Views[i].Seed = Rings.Count * MaxPlanets + i;
                Rings.Add(ring);
                bySpeed.Add(ring);
            }
            glows = new float[Rings.Count * (Rings.Count - 1) / 2 * MaxPlanets * MaxPlanets];
            together = new bool[glows.Length];
            for (int i = 0; i < together.Length; i++) together[i] = true;
            SortBySpeed();
            for (int i = 0; i < bySpeed.Count; i++) { Place(bySpeed[i], i); bySpeed[i].Shown = 1f; }
        }

        public static float RadiusOf(int rank) => RingRadii[rank];

        static float GrownRadius(OrbitRing r) => PlanetSize(r) * (PlanetSize(r) > GiantSize ? GiantGrowTo : GrowTo) * 0.5f;

        /// <summary>
        /// Where a planet's middle is when it explodes: just short of the beams, with its front pushed far into them. That is when it gets its turn, so
        /// every ring is turned back a little, depending on how large its planets are when fully grown. The timing of the music stays the same.
        /// </summary>
        public static float LineAngle(OrbitRing r) => StartAngle - Mathf.Asin(GrownRadius(r) * (1f - PressAtLine) / r.Radius) * Mathf.Rad2Deg;

        /// <summary>Where a planet is that got its turn this many degrees ago. handled: see OrbView.</summary>
        public static Vector3 PlaceOf(OrbitRing r, float past, float handled = 0f) => PointAt(LineAngle(r) + past + SlowedBy(r, past) * (1f - handled), r.Radius);

        /// <summary>
        /// How many degrees farther on a planet looks than it is, or back if less than 0. Its speed eases from normal, as it touches the beams, down to
        /// SlowTo at the line. One that a hand has brought past the line in one piece speeds up again in the same way.
        /// </summary>
        static float SlowedBy(OrbitRing r, float past)
        {
            if (past > 180f) past -= 360f;
            // How far an unhindered planet goes while this one crosses the beams at the average of the two speeds.
            float stretch = PressAtLine * GrownRadius(r) / r.Radius * Mathf.Rad2Deg / ((1f + SlowTo) * 0.5f);
            float far = Mathf.Abs(past), u = Mathf.Min(far / stretch, 1f);
            float lead = (1f - SlowTo) * (Mathf.Min(far, stretch) - stretch * u * u * u * (1f - u * 0.5f));
            lead *= 1f - Mathf.SmoothStep(0f, 1f, (far - stretch * 1.2f) / CatchUp);
            return past > 0f ? -lead : lead;
        }

        /// <summary>
        /// How far a planet's middle is from the energy beam, and the level direction from it straight to the beam. False on the far side of the sun.
        /// broken: it exploded there, so its belt stays pressed in from the front, even once it has drifted past the beam.
        /// </summary>
        public static bool FromBeam(Vector3 at, bool broken, out Vector3 toward, out float far)
        {
            Vector3 beam = PointAt(StartAngle, 1f), across = new Vector3(beam.z, 0, -beam.x); // clockwise
            float side = Vector3.Dot(at, across);
            far = broken ? Mathf.Max(0f, -side) : Mathf.Abs(side);
            toward = side > 0 && !broken ? across * -1f : across;
            return Vector3.Dot(at, beam) > 0;
        }

        public static Vector3 PointAt(float degrees, float radius)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * radius, 0, Mathf.Cos(a) * radius);
        }

        /// <summary>Clockwise from straight ahead, in degrees: the opposite of PointAt.</summary>
        public static float AngleOf(Vector3 p) => Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg;

        /// <summary>How much of a push goes clockwise along a ring at this angle: 1 = all of it, -1 = straight against.</summary>
        public static float Along(Vector3 push, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return push.x * Mathf.Cos(a) - push.z * Mathf.Sin(a);
        }

        /// <summary>
        /// Where a ray meets the upright wall through a ring. Of two such places, the one nearer to where
        /// it was last; if it misses the wall, its closest point. (Not where it meets the ring's level:
        /// hands can be at about that height, so the ray runs almost along it.)
        /// </summary>
        public static Vector3 OnWall(Vector3 from, Vector3 dir, float radius, Vector3 last)
        {
            float a = dir.x * dir.x + dir.z * dir.z, b = from.x * dir.x + from.z * dir.z;
            if (a < 1e-6f) return from;
            float root = b * b - a * (from.x * from.x + from.z * from.z - radius * radius);
            root = root > 0 ? Mathf.Sqrt(root) : 0;
            Vector3 far = from + dir * Mathf.Max(0, (root - b) / a);
            if (root + b >= 0) return far; // the nearer place is behind the hand
            Vector3 near = from + dir * ((-b - root) / a);
            return (near - last).sqrMagnitude < (far - last).sqrMagnitude ? near : far;
        }

        static void Place(OrbitRing r, int rank)
        {
            r.Rank = rank;
            r.Voice.Orbit.SetCount(PlanetsPerRing[rank]);
        }

        public static float PlanetSize(OrbitRing r) => PlanetWidths[r.Rank];
        public static float BeltSize(OrbitRing r) => BeltSizes[r.Rank];

        /// <summary>Adds a planet this far round from the start line, 0 up to 1. It forms like one that returns, but faster.</summary>
        public static void Add(OrbitRing r, double turn)
        {
            if (r.Voice.Orbit.Count >= MaxPlanets) return;
            int at = r.Voice.Orbit.Add(turn);
            int seed = r.Views[MaxPlanets - 1].Seed;
            System.Array.Copy(r.Views, at, r.Views, at + 1, MaxPlanets - 1 - at);
            r.Views[at] = new OrbView { Seed = seed, Forming = true };
        }

        /// <summary>Brings back the usual number of planets. Added ones go first, and new ones come where there is most room.</summary>
        public static void ResetCount(OrbitRing r)
        {
            var orbit = r.Voice.Orbit;
            while (orbit.Staying > orbit.Usual) orbit.Leave(orbit.MostSpare());
            for (int k = 0; k < orbit.Count && orbit.Staying < orbit.Usual; k++) // first any that are only just leaving
            {
                if (!orbit.Orbs[k].Leaving) continue;
                orbit.Stay(k);
                r.Views[k].Forming = true;
            }
            while (orbit.Staying < orbit.Usual && orbit.Count < MaxPlanets) Add(r, orbit.WidestGap());
        }

        static void Remove(OrbitRing r, int k)
        {
            if (r.Voice.Orbit.Count < 2) return;
            r.Voice.Orbit.Remove(k);
            int seed = r.Views[k].Seed;
            System.Array.Copy(r.Views, k + 1, r.Views, k, MaxPlanets - 1 - k);
            r.Views[MaxPlanets - 1] = new OrbView { Seed = seed };
        }

        /// <summary>Insertion sort: six rings, nearly always in order already, and equal loops never swap.</summary>
        void SortBySpeed()
        {
            for (int i = 1; i < bySpeed.Count; i++)
                for (int j = i; j > 0 && bySpeed[j].Voice.Cycle < bySpeed[j - 1].Voice.Cycle; j--)
                    (bySpeed[j], bySpeed[j - 1]) = (bySpeed[j - 1], bySpeed[j]);
        }

        public void Tick(float dt)
        {
            Clock += dt;
            Fold = Mathf.MoveTowards(Fold, FoldBelts ? 1f : 0f, dt / (FoldBelts ? FoldSeconds : UnfoldSeconds));
            SortBySpeed();
            for (int i = 0; i < bySpeed.Count; i++)
            {
                var r = bySpeed[i];
                // A ring whose place has changed fades out, moves, and fades back in.
                if (r.Rank != i && r.Shown <= 0f) { Place(r, i); r.BurstAge = float.MaxValue; r.Falling.Clear(); }
                r.Moving = r.Rank != i;
                r.Shown = Mathf.MoveTowards(r.Shown, r.Rank == i ? 1f : 0f, dt / RingFadeSeconds);

                r.Pulse = Mathf.MoveTowards(r.Pulse, 0, dt * 1.5f);
                r.BurstAge = r.BurstAge > 100f ? r.BurstAge : r.BurstAge + dt;
                var orbit = r.Voice.Orbit;
                orbit.Gap = BeltGap * PlanetSize(r) / r.Radius * Mathf.Rad2Deg / r.StepDegrees;
                if (orbit.Rolls != r.LastRolls) // a planet has reached the start line
                {
                    r.LastRolls = orbit.Rolls;
                    r.BurstAge = 0;
                    r.BurstPlayed = orbit.LastRollPlayed;
                    r.BurstTurns = orbit.Travel / orbit.Count;
                    r.BurstSpeed = Mathf.Lerp(SlowTo, 1f, r.Views[orbit.LastArrived].Handled); // a hand's planet wasn't slowed
                    LeaveMoons(r, orbit.LastArrived);
                }
            }
            MeetBelts(dt);
            foreach (var r in Rings)
            {
                DropMoons(r, dt);
                for (int k = r.Voice.Orbit.Count - 1; k >= 0; k--)
                {
                    Look(r, k, dt);
                    r.Views[k].Seen = OrbitArray.SeenAt(r.Views[k].At);
                    CarryMoons(r, k, dt);
                    // While a hand holds one of this ring's planets, their numbers mustn't change.
                    if (r.Voice.Orbit.Orbs[k].Leaving && r.Views[k].Alpha <= 0f && !AnyHeld(r)) Remove(r, k);
                }
            }
        }

        /// <summary>Degrees from the energy beam to this place, clockwise: -180 to 180.</summary>
        static float PastBeam(Vector3 at) => Mathf.Repeat(AngleOf(at) - StartAngle + 180f, 360f) - 180f;

        /// <summary>Gives a planet the ring or moons for what it will play now, and moves them along with it.</summary>
        void CarryMoons(OrbitRing r, int k, float dt)
        {
            ref var v = ref r.Views[k];
            var turn = r.Voice.Orbit.Orbs[k].Turn;
            var plan = turn != null ? turn.Plan : TurnPlan.Rest;
            bool same = v.Moons != null && v.Moons.Plan.SameNotes(plan);
            if (same) v.Moons.Plan = plan; // perhaps faster or slower
            else if (v.Moons == null || v.Moons.Shown <= 0f || v.Alpha <= 0f || Broken(r, k)) { v.Moons = new MoonSet(plan, nextSet++); same = true; }
            v.Moons.Move(r, dt, (float)r.Voice.Orbit.LoopsToLine(k) * prob.LoopSeconds(r.Voice), PastBeam(v.At), same);
        }

        /// <summary>The planet has got its turn. Its ring or moons stay at the line until all its notes have sounded.</summary>
        void LeaveMoons(OrbitRing r, int k)
        {
            ref var v = ref r.Views[k];
            var plan = r.Voice.Orbit.LastPlan;
            var set = v.Moons;
            v.Moons = null;
            if (r.Muted || plan.Notes.Length == 0) return;
            if (set == null || !set.Plan.SameNotes(plan)) set = new MoonSet(plan, nextSet++) { Shown = 1f, Radius = v.Size * 0.5f, Angle = LineAngle(r) - StartAngle };
            set.Plan = plan;
            set.Age = 0f;
            set.CutsBefore = prob.Phrase.PhrasesCut;
            r.Falling.Add(set);
        }

        void DropMoons(OrbitRing r, float dt)
        {
            for (int i = r.Falling.Count - 1; i >= 0; i--)
            {
                var set = r.Falling[i];
                set.Age += dt;
                // Only the piano's notes come later than the planet itself. A new phrase, or stopping, puts an end to them.
                if (r.Voice.Id == "piano" && prob.Phrase.PhrasesCut != set.CutsBefore) set.Cut = true;
                set.Move(r, dt, -set.Age, set.Angle, true);
                if (set.Done) r.Falling.RemoveAt(i);
            }
        }

        /// <summary>How much of a planet there is to see: 0 = nothing, or only its pieces.</summary>
        static float Presence(OrbitRing r, int k) =>
            k >= r.Voice.Orbit.Count || r.Muted || Broken(r, k) ? 0f : r.Views[k].Alpha * r.Shown;

        /// <summary>Finds the planets on different rings whose belts are close or overlap, whether or not the belts show.</summary>
        void MeetBelts(float dt)
        {
            foreach (var r in Rings)
                for (int k = 0; k < r.Voice.Orbit.Count; k++)
                {
                    r.Views[k].Near = 0;
                    ref var v = ref r.Views[k];
                    v.Handled = Mathf.MoveTowards(v.Handled, r.Voice.Orbit.Orbs[k].Held ? 1f : 0f, dt * 1.5f);
                    // What is left of the belt stays with the pieces.
                    v.At = Broken(r, k) ? RemainsAt(r, r.PastDegrees(k)) : PlaceOf(r, r.PastDegrees(k), v.Handled);
                }
            MeetingCount = 0;
            foreach (var r in Rings) MeetBeam(r, dt);
            int pair = 0;
            for (int i = 0; i < Rings.Count; i++)
                for (int j = i + 1; j < Rings.Count; j++)
                    for (int k = 0; k < MaxPlanets; k++)
                    {
                        float here = Presence(Rings[i], k);
                        for (int l = 0; l < MaxPlanets; l++) Meet(Rings[i], k, here, Rings[j], l, pair++, dt);
                    }
        }

        /// <summary>
        /// A planet that runs into the energy beams pushes them out of the way. They do nothing by themselves: they only give way while it is in them,
        /// and spring back when it explodes or gets away.
        /// </summary>
        static void PushBeams(OrbitRing r, float dt)
        {
            if (r.NetBurst > 0f)
            {
                r.NetBurst += dt / NetSpringSeconds;
                if (r.NetBurst < 1f) return;
                r.NetBurst = r.NetPress = 0f;
            }
            Vector3 beam = PointAt(StartAngle, 1f), across = new Vector3(beam.z, 0, -beam.x); // clockwise
            float press = 0f;
            bool near = false;
            for (int k = 0; k < r.Voice.Orbit.Count; k++)
            {
                ref var v = ref r.Views[k];
                float here = Presence(r, k), radius = v.Size * 0.5f, side = Vector3.Dot(v.At, across);
                if (here <= 0f || radius <= 0f || Mathf.Abs(side) >= radius || Vector3.Dot(v.At, beam) <= 0f) continue;
                near = true;
                if (r.NetSlipped) continue;
                float from = r.NetPress > 0f ? r.NetSide : side < 0f ? 1f : -1f;
                float deep = (1f + side * from / radius) * here;
                if (deep <= press) continue;
                press = deep;
                r.NetSide = from;
                r.NetAt = v.At;
                r.NetRadius = radius;
            }
            r.NetSlipped &= near;
            if (press > NetSlips || press <= 0f && r.NetPress > 0.2f) // off its back, or it is suddenly gone
            {
                r.NetSlipped = press > 0f;
                r.NetBurst = 0.0001f;
                return;
            }
            if (r.NetPress <= 0f) r.NetSeed = Random01(r.LastRolls % 97, r.Rank + 1f) * 50f;
            r.NetPress = Mathf.Min(press, r.NetPress + dt * 5f);
        }

        /// <summary>Belts that reach the energy beam show, and burn there in a hot aurora. It flares up when the planet explodes.</summary>
        void MeetBeam(OrbitRing r, float dt)
        {
            float reach = BeltSize(r), touch = GrownRadius(r), burning = 0f;
            PushBeams(r, dt);
            for (int k = 0; k < r.Voice.Orbit.Count; k++)
            {
                ref var v = ref r.Views[k];
                float here = Presence(r, k);
                v.Beam = 0;
                if (here <= 0f || !FromBeam(v.At, false, out _, out float far)) continue;
                float past = r.PastDegrees(k);
                if (past < 90f && !r.Voice.Orbit.Orbs[k].Whole) continue; // it has been through, and only just come back
                v.Beam = Mathf.InverseLerp(reach * BeamNotice, touch, far) * here;
                burning = Mathf.Max(burning, Mathf.InverseLerp(reach, touch, far) * Mathf.Min(here, v.Belt));
            }
            bool exploding = r.BurstAge < BlazeHold;
            if (exploding) burning = r.BurstPlayed ? 1f : 0.5f;
            r.Blaze = Mathf.MoveTowards(r.Blaze, burning, dt / (exploding ? 0.15f : burning > r.Blaze ? BlazeInSeconds : BlazeOutSeconds));
            float glow = r.Blaze * r.Shown * (1f - Fold);
            if (glow <= 0.01f || r.Muted || MeetingCount == MaxMeetings) return;
            float flare = r.BurstAge < BlazeHold + BlazeOutSeconds ? 1f - Mathf.Exp(-2.2f * r.BurstAge) : 0f;
            if (!r.BurstPlayed) flare *= 0.4f;
            Meetings[MeetingCount++] = new BeltMeeting
            {
                Middle = PointAt(Mathf.Lerp(LineAngle(r), StartAngle, 0.6f), r.Radius), Along = PointAt(StartAngle, 1f),
                Length = reach * (1.5f + 1.1f * flare), Width = reach * (1f + 1.1f * flare),
                Color = r.Color, Glow = glow * OrbitArray.SeenAt(PointAt(StartAngle, r.Radius)), Seed = 1000 + Rings.IndexOf(r), Hot = true
            };
        }

        static bool AnyHeld(OrbitRing r)
        {
            foreach (var o in r.Voice.Orbit.Orbs) if (o.Held) return true;
            return false;
        }

        static bool IsHeld(OrbitRing r, int k) => k < r.Voice.Orbit.Count && r.Voice.Orbit.Orbs[k].Held;

        void Meet(OrbitRing a, int k, float hereA, OrbitRing b, int l, int pair, float dt)
        {
            ref var va = ref a.Views[k];
            ref var vb = ref b.Views[l];
            float reachA = BeltSize(a), reachB = BeltSize(b), touch = reachA + reachB;
            Vector3 between = vb.At - va.At;
            float far = between.magnitude, glow = 0f;
            float closest = Mathf.Abs(a.Radius - b.Radius); // as they pass each other
            bool close = far < touch;
            together[pair] &= close && !IsHeld(a, k) && !IsHeld(b, l);
            float both = close && !together[pair] ? hereA * Presence(b, l) : 0f;
            if (both > 0f)
            {
                float near = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(touch, closest, far)) * both;
                va.Near = Mathf.Max(va.Near, near);
                vb.Near = Mathf.Max(vb.Near, near);
                glow = near * Mathf.Min(va.Belt, vb.Belt);
            }
            glows[pair] = Mathf.MoveTowards(glows[pair], glow, dt / (glow > glows[pair] ? GlowInSeconds : GlowOutSeconds));
            if (glows[pair] <= 0.01f || far < 0.01f || MeetingCount == MaxMeetings) return;
            // The belts share the stretch from where b's begins to where a's ends, but not the planets themselves.
            float from = Mathf.Max(far - reachB, PlanetSize(a) * 0.5f), to = Mathf.Min(reachA, far - PlanetSize(b) * 0.5f);
            Vector3 along = between * (1f / far);
            Meetings[MeetingCount++] = new BeltMeeting
            {
                Middle = va.At + along * ((from + to) * 0.5f), Along = along,
                Length = Mathf.Max(to - from, PlanetSize(a)), Width = Mathf.Min(reachA, reachB),
                Color = Color.Lerp(a.Color, b.Color, 0.5f), Glow = glows[pair] * (1f - Fold) * OrbitArray.SeenAt(va.At + along * ((from + to) * 0.5f)), Seed = pair
            };
        }

        /// <summary>How long a new planet takes to form, and a deleted one to go: half as long as one that returns after the line.</summary>
        static float FormSeconds(OrbitRing r) =>
            Mathf.Max(0.3f, ReturnFade / 360f * r.Voice.Orbit.Usual * Mathf.Max(1.5f, r.Voice.Cycle) / FormSpeed);

        void Look(OrbitRing r, int k, float dt)
        {
            var orbit = r.Voice.Orbit;
            var orb = orbit.Orbs[k];
            ref var v = ref r.Views[k];
            float past = r.PastDegrees(k);
            if (orb.Leaving) // forming backward: the belt draws in, in lightning, and the planet shrinks and fades
            {
                v.Alpha = Mathf.MoveTowards(v.Alpha, 0f, dt / FormSeconds(r));
                v.BeltReach = Mathf.Min(Mathf.Min(Mathf.MoveTowards(v.BeltReach, 0f, dt * FormSpeed / BeltRegrowSeconds), 1f - Fold), v.Alpha);
                v.BeltZap = 1f - 0.6f * v.BeltReach;
                v.Spin = (v.Spin + dt * SpinSpeed * v.Tail) % 360f;
                return;
            }
            if (past < ReturnAngle + ReturnFade && !orb.Whole) // just passed the line: breaks up, then returns farther round
            {
                v.Alpha = Mathf.MoveTowards(v.Alpha, Mathf.Clamp01((past - ReturnAngle) / ReturnFade), dt / VanishSeconds);
                if (v.Alpha <= 0f || past >= ReturnAngle) v.Grow = 0;
            }
            else
            {
                v.Alpha = Mathf.MoveTowards(v.Alpha, 1f, dt / (v.Forming ? FormSeconds(r) : VanishSeconds));
                v.Forming &= v.Alpha < 1f;
                // Grows and brightens over the last loop before the line.
                float near = Mathf.Clamp01((float)orbit.Past(k) - (orbit.Count - 1));
                v.Grow = Mathf.MoveTowards(v.Grow, near * near, dt * 4f);
            }
            v.Lit = Mathf.MoveTowards(v.Lit, orb.Held ? 1f : v.Hovered ? 0.6f : 0f, dt * 6f);
            v.Spin = (v.Spin + dt * SpinSpeed * v.Tail) % 360f;
            v.Tail = Mathf.MoveTowards(v.Tail, orb.Held || orb.Waiting ? 0f : 1f, dt * 2f);
            // The belt shows once another planet is within two gaps, or when you are about to lose your grip.
            float belt = orb.Held ? Mathf.Max(Mathf.InverseLerp(2f, 1.1f, (float)(orbit.Nearest(k) / orbit.Gap)), Mathf.InverseLerp(0.4f, 0.8f, v.Strain)) : 0f;
            bool quick = v.BeltOn || v.BeltSwitched || belt > 0f;
            // It also shows while it overlaps a belt on another ring.
            belt = v.BeltOn ? 1f : Mathf.Max(belt, Mathf.Max(v.Near, v.Beam));
            bool gone = !orb.Whole && past < ReturnAngle + ReturnFade / 2; // exploded, or only just coming back
            if (v.BeltRelease > 0f || (gone && v.Belt > 0f)) // nothing holds the belt together now, so it drifts apart
            {
                v.BeltRelease += dt / Mathf.Min(BeltReleaseSeconds, ReturnAngle / r.StepDegrees * r.Voice.Cycle * 0.9f); // before the planet returns
                v.BeltZap = Mathf.MoveTowards(v.BeltZap, 0f, dt * 2f);
                if (v.BeltRelease < 1f) return;
                v.BeltRelease = v.Belt = 0f;
                gone = true;
            }
            if (gone) { v.BeltReach = 0f; return; }
            if (belt <= 0f && v.Belt <= 0f) v.BeltReach = 1f; // no belt to grow back
            v.BeltReach = Mathf.MoveTowards(v.BeltReach, 1f, dt / BeltRegrowSeconds);
            v.Belt = Mathf.MoveTowards(v.Belt, belt, dt * (quick ? QuickBeltFade : v.Beam > 0f ? BeamBeltFade : BeltFade));
            v.BeltSwitched &= v.Belt != belt;
            v.BeltZap = v.BeltReach < 1f ? 1f - 0.6f * v.BeltReach : Mathf.MoveTowards(v.BeltZap, 0f, dt);
        }

        /// <summary>The spreading ring at the start line. False when there is none to draw.</summary>
        public static bool Ripple(OrbitRing r, out float radius, out Color color)
        {
            float t = r.BurstAge / (r.BurstPlayed ? BurstSeconds : BurstSeconds * 0.6f);
            radius = 0; color = default;
            if (t >= 1f || r.Muted) return false;
            float ease = 1f - (1f - t) * (1f - t);
            float size = PlanetSize(r);
            radius = r.BurstPlayed ? Mathf.Lerp(size, Mathf.Min(size * 4.5f, LargestRipple), ease) : size * Mathf.Lerp(0.9f, 1.6f, ease);
            color = r.BurstPlayed ? r.Color : new Color(0.56f, 0.57f, 0.56f);
            color.a = (r.BurstPlayed ? 0.8f : 0.45f) * (1f - t) * r.Shown;
            return true;
        }

        /// <summary>The blast wave of a planet that exploded: a level ring that races outward. False when there is none to draw.</summary>
        public static bool Shock(OrbitRing r, out float radius, out Color color)
        {
            float t = r.BurstAge / ShockSeconds;
            radius = 0; color = default;
            if (t >= 1f || r.Muted || !r.BurstPlayed) return false;
            float size = PlanetSize(r);
            radius = Mathf.Lerp(size * 0.5f, Mathf.Min(size * 9f, LargestShock), 1f - (1f - t) * (1f - t));
            color = Color.Lerp(new Color(1f, 0.92f, 0.7f), new Color(1f, 0.25f, 0.35f), t);
            color.a = 0.75f * (1f - t) * (1f - t) * r.Shown;
            return true;
        }

        /// <summary>Where the remains of the latest planet have drifted to: they fly on just as fast as it still went.</summary>
        public static Vector3 BurstCenter(OrbitRing r) =>
            RemainsAt(r, (float)(r.Voice.Orbit.Travel / r.Voice.Orbit.Count - r.BurstTurns) * 360f);

        /// <summary>Where the remains are of a planet that got its turn this many degrees ago.</summary>
        static Vector3 RemainsAt(OrbitRing r, float past) => PointAt(LineAngle(r) + past * r.BurstSpeed, r.Radius);

        /// <summary>How far gone the remains are: 0 = just broken, 1 or more = nothing left. Always over before the next planet arrives.</summary>
        public static float BurstProgress(OrbitRing r) =>
            r.BurstAge / Mathf.Min(r.BurstPlayed ? ShatterSeconds : CrumbleSeconds, Mathf.Max(1.5f, r.Voice.Cycle) / (float)r.Voice.Orbit.PerLoop * 0.9f);

        /// <summary>Planet k is in pieces, or hasn't returned yet.</summary>
        public static bool Broken(OrbitRing r, int k) => r.PastDegrees(k) < ReturnAngle && !r.Voice.Orbit.Orbs[k].Whole;

        /// <summary>Writes every planet, tail and spark into the array and returns how many there are.</summary>
        public int Fill(ParticleSystem.Particle[] dots)
        {
            int n = 0;
            foreach (var r in Rings)
            {
                if (r.Muted || r.Shown <= 0f) continue;
                var orbit = r.Voice.Orbit;
                float radius = r.Radius, beat = 1f + 0.2f * r.Pulse, normal = PlanetSize(r) * beat;
                float growTo = PlanetSize(r) > GiantSize ? GiantGrowTo : GrowTo;

                for (int k = 0; k < orbit.Count; k++)
                {
                    ref var v = ref r.Views[k];
                    float alpha = v.Alpha * r.Shown;
                    if (alpha <= 0f) continue;
                    alpha *= v.Seen;
                    float past = r.PastDegrees(k);
                    float size = PlanetSize(r) * Mathf.Max(beat, Mathf.Lerp(1f, growTo, v.Grow)) * (1f + 0.15f * v.Lit);
                    if (!Broken(r, k)) size *= Mathf.Lerp(0.5f, 1f, v.Alpha); // grows as it fades in
                    float bright = Mathf.Max(r.Pulse * (Photosensitive.Safe ? 0.08f : 0.25f), 0.85f * v.Grow, 0.5f * v.Lit);
                    if (Broken(r, k)) bright = Mathf.Lerp(1f, bright, v.Alpha); // a flash inside the pieces
                    else { v.Size = size; v.Bright = bright; }
                    var c = Color.Lerp(r.Color, Color.white, bright);
                    for (int j = TailDots; j >= 1 && v.Tail > 0f; j--)
                    {
                        float back = 1f - j / (TailDots + 1f);
                        float behind = size * 0.32f * v.Tail * j / radius * Mathf.Rad2Deg;
                        Put(dots, n++, PlaceOf(r, past - behind, v.Handled), size * back * 0.75f, c, alpha * back * back * 0.22f * v.Tail);
                    }
                    Put(dots, n++, v.At, size, c, alpha);
                    if (alpha > 0f) OrbShadows.Add(OrbitArray.InRoom(v.At), size, alpha);
                }

                // Sparks: thrown out among the pieces, cooling as they go.
                float f = BurstProgress(r);
                if (f >= 1f || !r.BurstPlayed) continue;
                float outward = (1f - (1f - f) * (1f - f)) * normal * 5f;
                var center = BurstCenter(r);
                float shown = r.Shown * OrbitArray.SeenAt(center);
                float flash = r.BurstAge / FlashSeconds; // one white-hot swell, before anything flies
                float glare = Photosensitive.Safe ? CalmGlare : 0.28f;
                for (int i = 1; i <= FlashDots && flash < 1f; i++) // each in the next larger one, so that it has no edge
                    Put(dots, n++, center, normal * Mathf.Lerp(2f, 6f, Mathf.Sqrt(flash)) * i / FlashDots, new Color(1f, 0.9f, 0.7f), glare * (1f - flash) * (1f - flash) * shown);
                var hot = Color.Lerp(new Color(1f, 0.85f, 0.5f), new Color(0.9f, 0.2f, 0.05f), f);
                for (int i = 0; i < Sparks; i++)
                    Put(dots, n++, center + r.SparkDirs[i] * (outward + normal * 0.5f), normal * 0.13f * (1f - 0.5f * f) * (0.4f + 0.25f * (i % 4)), hot, (1f - f) * shown);
            }
            for (int i = 0; i < MeetingCount; i++) n = FillMotes(dots, n, Meetings[i]);
            return n;
        }

        static float Random01(float a, float b)
        {
            float x = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.547f;
            return x - Mathf.Floor(x);
        }

        /// <summary>
        /// Charged particles that swirl between two planets, or in the energy beam. Each one appears somewhere, races
        /// off along the aurora while it swells, and dissolves. Then another one starts in another place.
        /// </summary>
        int FillMotes(ParticleSystem.Particle[] dots, int n, in BeltMeeting m)
        {
            var side = new Vector3(m.Along.z, 0, -m.Along.x); // level, and at right angles to Along
            int count = m.Hot ? HotMotes : Motes;
            for (int i = 0; i < count; i++)
            {
                float rate = (m.Hot ? 0.75f : 0.5f) * (0.7f + 0.8f * Random01(i, 3f));
                float lives = Clock * rate + Random01(i, m.Seed), life = Mathf.Repeat(lives, 1f), who = Mathf.Floor(lives) % 1000f + i * 7.31f;
                float a = Random01(who, 1f), b = Random01(who, 2f), c = Random01(who, 5f);
                float eased = life * (2f - life);
                float along = (a - 0.5f) * 0.7f + (b > 0.5f ? 0.45f : -0.45f) * eased;
                float turn = c * 6.283f + (b > 0.5f ? 5f : -5f) * eased, wide = m.Width * (0.08f + 0.42f * eased * (0.4f + 0.6f * c));
                Vector3 at = m.Middle + m.Along * (along * m.Length)
                    + side * (Mathf.Cos(turn) * wide) + new Vector3(0, Mathf.Sin(turn) * wide * 0.7f, 0);
                Color color = !m.Hot ? Color.Lerp(b > 0.5f ? new Color(0.75f, 0.5f, 1f) : new Color(0.45f, 1f, 0.75f), Color.white, 0.35f)
                    : a < 0.3f ? new Color(1f, 0.12f, 0.75f)  // magenta
                    : a < 0.55f ? new Color(1f, 0.22f, 0.08f) // red
                    : a < 0.8f ? new Color(1f, 0.52f, 0.1f)   // orange
                    : new Color(1f, 0.85f, 0.3f);             // yellow
                float shown = Mathf.Clamp01(life * 6f) * (1f - life) * (1f - life) * 1.3f;
                float size = m.Width * (0.02f + 0.03f * c) * (0.5f + 3f * eased);
                Put(dots, n++, at, size, color, m.Glow * Mathf.Min(shown, 1f));
            }
            return n;
        }

        static void Put(ParticleSystem.Particle[] dots, int i, Vector3 pos, float size, Color c, float alpha)
        {
            c.a = alpha;
            dots[i].position = pos;
            dots[i].startSize = size * OrbitArray.HaloScale;
            dots[i].startColor = c;
            dots[i].startLifetime = 10f;
            dots[i].remainingLifetime = 10f;
        }
    }

    public sealed class OrbitArray : MonoBehaviour
    {
        /// <summary>How high the rings are above the floor, in meters. They start at StartHeight on every run.</summary>
        public const float LowestHeight = 0.1f, StartHeight = 2.5f, HighestHeight = 5f;
        public static float Height { get; private set; } = StartHeight;

        /// <summary>
        /// Which way the energy beam points from the sun, in degrees clockwise from straight ahead (+Z), seen from above: 0 up to 360.
        /// The rings, the sun and Planet X all turn with it. It starts at OrbitModel.StartAngle on every run.
        /// </summary>
        public static float BeamAngle => Mathf.Repeat(OrbitModel.StartAngle + turn, 360f);
        /// <summary>How fast that grows, in degrees per second: half as fast as the hour hand of a clock, so once round a day. Raise it to see it move.</summary>
        public static float BeamSpeed = 15f / 3600f;
        static double turnSoFar; // each frame's step is too small for a float to add up exactly
        static float turn;

        /// <summary>From a place or direction on the rings to the same one in the room, apart from the height.</summary>
        public static Vector3 InRoom(Vector3 onRing) => Quaternion.Euler(0, turn, 0) * onRing;

        /// <summary>The dot texture is a round planet with a soft halo; the whole picture is this much wider than the planet.</summary>
        public const float HaloScale = 2f;

        OrbitModel model;
        Conductor conductor;
        ParticleSystem dots;
        ParticleSystemRenderer dotsRenderer;
        readonly ParticleSystem.Particle[] buffer = new ParticleSystem.Particle[OrbitModel.MaxDots];
        Transform[] hoops, ripples, shocks;
        MeshFilter[] hoopShapes;
        Mesh smallHoop, largeHoop;
        Material[] hoopMats, rippleMats, shockMats;
        TempoOrb[] orbs;
        MeshRenderer[] balls; // one for each of the orbs, or empty if the surface's shader is missing
        Material[] ballMats;
        OrbitMenu menu;
        OrbitRing menuRing; // the one it was opened on, and how far round
        double menuTurn;
        const int DeleteSlice = 2;
        PlanetShatter[] shatters; // one for each ring, or empty likewise
        int[] shownRolls;
        readonly List<OrbitBelt> belts = new List<OrbitBelt>(); // made when first needed
        Mesh beltMesh;
        Shader beltShader;
        BeltAurora aurora;
        SunAndPlanetX sunAndX;
        BeamThreads threads;
        PlanetMoons moons;
        readonly List<Object> owned = new List<Object>();

        /// <summary>
        /// Set to hide a part of the rings: it tells how much of what is at a place in the room you can see, 0 to 1. Hands let go of all
        /// the planets then, and don't feel them until it is null again. The music goes on, and the sun and Planet X stay.
        /// </summary>
        public static System.Func<Vector3, float> Seen;
        bool wasInReach = true;
        Mesh[] cutHoops; // for each ring, made when it is first needed: a hoop that is only partly there
        Color[] cutColors;

        /// <summary>How much you can see of what is at this place on the rings.</summary>
        public static float SeenAt(Vector3 onRing) => Seen == null ? 1f : Seen(InRoom(onRing) + new Vector3(0, Height, 0));

        public static OrbitArray Create(Transform parent, Conductor conductor)
        {
            var go = new GameObject("Orbits");
            go.transform.SetParent(parent, false);
            Height = StartHeight;
            turnSoFar = turn = 0;
            Seen = null;
            go.transform.localPosition = new Vector3(0, Height, 0);
            var a = go.AddComponent<OrbitArray>();
            a.Build(conductor);
            return a;
        }

        /// <summary>Moves all the rings together, until the next run.</summary>
        public static void SetHeight(float meters) => Height = Mathf.Clamp(meters, LowestHeight, HighestHeight);

        /// <summary>Puts the rings back at the height they start at.</summary>
        public static void FitHeight() => Height = StartHeight;

        void Build(Conductor c)
        {
            conductor = c;
            model = new OrbitModel(c.Prob, EnsoData.Voices, hue => VoiceOrb.Hues.TryGetValue(hue, out var col) ? col : Color.white);

            sunAndX = new SunAndPlanetX(transform);
            threads = new BeamThreads(transform, model.Rings.Count);
            moons = new PlanetMoons(transform);

            smallHoop = HoopMesh(SmallHoopSides);
            largeHoop = HoopMesh(LargeHoopSides);
            hoopShapes = new MeshFilter[model.Rings.Count];
            cutHoops = new Mesh[model.Rings.Count];
            var rippleMesh = RippleMesh();
            int count = model.Rings.Count;
            hoops = new Transform[count]; ripples = new Transform[count]; shocks = new Transform[count];
            hoopMats = new Material[count]; rippleMats = new Material[count]; shockMats = new Material[count];
            for (int i = 0; i < count; i++)
            {
                var ring = model.Rings[i];
                hoops[i] = Shape(ring.Voice.Name + " Ring", smallHoop, ring.Color, 0, out hoopMats[i]);
                hoopShapes[i] = hoops[i].GetComponent<MeshFilter>();
                ripples[i] = Shape(ring.Voice.Name + " Ripple", rippleMesh, ring.Color, 1, out rippleMats[i]);
                ripples[i].gameObject.SetActive(false);
                shocks[i] = Shape(ring.Voice.Name + " Blast Wave", rippleMesh, ring.Color, 1, out shockMats[i]);
                shocks[i].localRotation = Quaternion.Euler(90, 0, 0); // level
                shocks[i].gameObject.SetActive(false);
            }

            orbs = new TempoOrb[count * OrbitModel.MaxPlanets];
            for (int i = 0; i < orbs.Length; i++)
                orbs[i] = TempoOrb.Create(transform, model.Rings[i / OrbitModel.MaxPlanets], i % OrbitModel.MaxPlanets);
            BuildBalls();
            shatters = PlanetShatter.CreateAll(transform, model.Rings.Count);
            menu = OrbitMenu.Create(transform.parent);
            foreach (var o in orbs) { o.Menu = menu; o.OpenMenu = OpenMenu; }
            shownRolls = new int[model.Rings.Count];
            beltMesh = OrbitBelt.BuildMesh();
            owned.Add(beltMesh);
            beltShader = Resources.Load<Shader>("EnsoBelt");
            if (beltShader == null) Debug.LogWarning("[Enso] EnsoBelt shader not found, so the belts won't show.");

            aurora = BeltAurora.Create(transform);

            var go = new GameObject("Planets");
            go.transform.SetParent(transform, false);
            dots = go.AddComponent<ParticleSystem>();
            var main = dots.main;
            main.maxParticles = buffer.Length;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var emission = dots.emission;
            emission.enabled = false; // we place every dot ourselves
            dotsRenderer = go.GetComponent<ParticleSystemRenderer>();
            var mat = Ui3D.Transparent(Color.white);
            mat.mainTexture = PlanetTexture();
            owned.Add(mat);
            owned.Add(mat.mainTexture);
            dotsRenderer.sharedMaterial = mat;
            dotsRenderer.alignment = ParticleSystemRenderSpace.Facing; // face the eye, without rolling with the head
            dotsRenderer.sortMode = ParticleSystemSortMode.Distance;
            dotsRenderer.sortingOrder = 2;
            dots.Play();

            conductor.Prob.NotePlayed += OnNote;
        }

        void OnDestroy()
        {
            if (conductor != null) conductor.Prob.NotePlayed -= OnNote;
            foreach (var s in shatters) s.Dispose();
            aurora.Dispose();
            sunAndX.Dispose();
            threads.Dispose();
            moons.Dispose();
            foreach (var o in owned) Destroy(o);
            foreach (var m in cutHoops) if (m != null) Destroy(m);
        }

        void OnNote(string voiceId, int midi)
        {
            foreach (var r in model.Rings)
                if (r.Voice.Id == voiceId) r.Pulse = 1f;
        }

        void LateUpdate()
        {
            turnSoFar = (turnSoFar + (double)BeamSpeed * Time.deltaTime) % 360;
            turn = (float)turnSoFar;
            transform.localPosition = new Vector3(0, Height, 0);
            transform.localRotation = Quaternion.Euler(0, turn, 0);
            sunAndX.Show(Time.deltaTime, conductor.IsPlaying ? conductor.Cycler.SecondsToSwitch : null);
            // While you point at Delete, the orb that would go lights up.
            int doomed = menu.IsOpen && menu.PointedAt == DeleteSlice ? menuRing.Voice.Orbit.Behind(menuTurn) : -1;
            foreach (var o in orbs)
            {
                ref var v = ref o.Ring.Views[o.Index];
                v.Hovered = o.Hovered || o.Ring == menuRing && o.Index == doomed;
                if (o.Held) v.Strain = o.Strain;
            }
            model.FoldBelts = menu.IsOpen;
            model.Tick(Time.deltaTime);
            foreach (var o in orbs) o.Follow();
            ShowBelts();
            aurora.Show(model);
            threads.Show(model);
            for (int i = 0; i < hoops.Length; i++)
            {
                var r = model.Rings[i];
                hoops[i].localScale = Vector3.one * r.Radius;
                var hoop = r.Radius < LargeHoopFrom ? smallHoop : largeHoop;
                if (Seen != null) hoop = CutHoop(i, hoop, r.Radius);
                if (hoopShapes[i].sharedMesh != hoop) hoopShapes[i].sharedMesh = hoop;
                var c = r.Muted ? new Color(0.5f, 0.5f, 0.5f, 0.07f) : new Color(r.Color.r, r.Color.g, r.Color.b, 0.22f);
                c.a *= r.Shown;
                Ui3D.SetColor(hoopMats[i], c);

                bool blast = OrbitModel.Shock(r, out float shockSize, out var shockColor);
                if (shocks[i].gameObject.activeSelf != blast) shocks[i].gameObject.SetActive(blast);
                if (blast)
                {
                    shocks[i].localPosition = OrbitModel.PlaceOf(r, 0);
                    shocks[i].localScale = Vector3.one * shockSize;
                    shockColor.a *= SeenAt(shocks[i].localPosition);
                    Ui3D.SetColor(shockMats[i], shockColor);
                }

                bool on = OrbitModel.Ripple(r, out float size, out var rippleColor);
                if (ripples[i].gameObject.activeSelf != on) ripples[i].gameObject.SetActive(on);
                if (!on) continue;
                ripples[i].localPosition = OrbitModel.PlaceOf(r, 0);
                ripples[i].localScale = Vector3.one * size;
                var toRipple = ripples[i].position - EnsoRig.HeadPosition;
                if (toRipple.sqrMagnitude > 1e-4f) ripples[i].rotation = Quaternion.LookRotation(toRipple);
                rippleColor.a *= SeenAt(ripples[i].localPosition);
                Ui3D.SetColor(rippleMats[i], rippleColor);
            }
            ShowShatters(); // before Fill, while each planet's last size is still that of the moment it broke
            dots.SetParticles(buffer, model.Fill(buffer));
            moons.Show(model);
            ShowBalls();
            if (Seen != null && wasInReach) foreach (var o in orbs) o.LetGo();
            wasInReach = Seen == null;
            FeelHands();
        }

        void BuildBalls()
        {
            var shader = Resources.Load<Shader>("EnsoOrb");
            if (shader == null) Debug.LogWarning("[Enso] EnsoOrb shader not found, so the planets stay plain.");
            int count = shader == null ? 0 : orbs.Length;
            balls = new MeshRenderer[count];
            ballMats = new Material[count];
            for (int i = 0; i < count; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "Surface";
                if (go.TryGetComponent(out Collider solid)) Destroy(solid);
                go.transform.SetParent(orbs[i].transform, false);
                ballMats[i] = new Material(shader);
                owned.Add(ballMats[i]);
                balls[i] = go.GetComponent<MeshRenderer>();
                balls[i].sharedMaterial = ballMats[i];
                balls[i].sortingOrder = 1; // over the ring, and before the glow
                balls[i].enabled = false;
            }
        }

        static Quaternion Turned(in OrbView v) => Quaternion.Euler(0, v.Spin, 12f);

        void ShowShatters()
        {
            for (int i = 0; i < shatters.Length; i++)
            {
                var r = model.Rings[i];
                var orbit = r.Voice.Orbit;
                if (shownRolls[i] != r.LastRolls)
                {
                    shownRolls[i] = r.LastRolls;
                    int k = orbit.LastArrived;
                    // One you carry over the line by hand stays in one piece, and so has no pieces to show.
                    if (orbit.Orbs[k].Whole || r.Muted) shatters[i].Hide();
                    else shatters[i].Break(r.Views[k].Seed, r.Color, r.Views[k].Bright, r.Views[k].Size, r.BurstPlayed);
                }
                float age = OrbitModel.BurstProgress(r);
                var center = OrbitModel.BurstCenter(r);
                if (age >= 1f || r.Muted) shatters[i].Hide();
                else shatters[i].Show(center, Turned(r.Views[Mathf.Min(orbit.LastArrived, orbit.Count - 1)]), age, r.BurstAge, r.Shown * SeenAt(center)); // it goes on turning, too
            }
        }

        // ---------------- the menu ----------------

        void OpenMenu(TempoOrb o, Pointer p, bool byHand)
        {
            var ring = o.Ring;
            var orbit = ring.Voice.Orbit;
            double turn = orbit.Past(o.Index) / orbit.Count; // new orbs come here, although this one moves on
            menuRing = ring;
            menuTurn = turn;
            menu.Open(p, byHand, o.transform.position, ring.Views[o.Index].Size * 0.5f, ring.Color,
                new OrbitMenu.Item("Add\nan orb", () => orbit.Count < OrbitModel.MaxPlanets, () => { DropAll(ring); OrbitModel.Add(ring, turn); }),
                new OrbitMenu.Item("Space\nevenly", () => orbit.Uneven, () => { DropAll(ring); orbit.Respace(); }),
                new OrbitMenu.Item("Delete\nan orb", () => orbit.Staying > 1, () => orbit.Leave(orbit.Behind(turn))),
                new OrbitMenu.Item("Reset\norb\ncount", () => orbit.Staying != orbit.Usual, () => { DropAll(ring); OrbitModel.ResetCount(ring); }));
        }

        /// <summary>Hands lose their hold on this ring's planets, because their numbers are about to change.</summary>
        void DropAll(OrbitRing ring)
        {
            foreach (var o in orbs) if (o.Ring == ring) o.LetGo();
        }

        void ShowBalls()
        {
            for (int i = 0; i < balls.Length; i++)
            {
                var o = orbs[i];
                var r = o.Ring;
                var v = r.Views[o.Index];
                var c = r.Color;
                c.a = v.Alpha * r.Shown * v.Seen;
                bool on = o.Index < r.Voice.Orbit.Count && !r.Muted && c.a > 0.01f && !OrbitModel.Broken(r, o.Index);
                if (balls[i].enabled != on) balls[i].enabled = on;
                if (!on) continue;
                balls[i].transform.localScale = Vector3.one * v.Size;
                balls[i].transform.localRotation = Turned(v);
                ballMats[i].SetColor("_Color", c);
                ballMats[i].SetFloat("_Bright", v.Bright);
                ballMats[i].SetFloat("_Seed", v.Seed); // PlanetShatter is given the same number
            }
        }

        OrbitBelt NewBelt()
        {
            var shape = Shape("Belt", beltMesh, Color.white, 3, out _);
            var mat = new Material(beltShader);
            owned.Add(mat);
            shape.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return new OrbitBelt(shape, mat);
        }

        void ShowBelts()
        {
            int used = 0;
            foreach (var o in orbs)
            {
                var r = o.Ring;
                var v = r.Views[o.Index];
                o.Belt = null;
                if (v.Belt * r.Shown * v.Seen <= 0.01f || model.Fold >= 1f || o.Index >= r.Voice.Orbit.Count || r.Muted || beltShader == null) continue;
                if (used == belts.Count) belts.Add(NewBelt());
                var belt = belts[used++];
                // Its height follows from its width, so it always has the same shape.
                belt.Place(v.At, OrbitModel.BeltSize(r));
                foreach (var other in orbs)
                {
                    ref var ov = ref other.Ring.Views[other.Index];
                    if (other != o && other.Index < other.Ring.Voice.Orbit.Count && !other.Ring.Muted && !OrbitModel.Broken(other.Ring, other.Index))
                        belt.PressedBy(ov.At, ov.Size * 0.5f * ov.Alpha * other.Ring.Shown);
                }
                // The beams lie against the planet's front, and the belt is caught between the two.
                if (OrbitModel.FromBeam(v.At, v.BeltRelease > 0f, out var toBeam, out float fromBeam)) belt.CrushedBy(toBeam, Mathf.Max(fromBeam, v.Size * 0.55f));
                belt.Show(r.Color, r.Shown * v.Seen, v, model.Fold);
                o.Belt = belt;
            }
            for (; used < belts.Count; used++) belts[used].Hide();
        }

        /// <summary>Lets empty hands feel the belts and planets they touch.</summary>
        void FeelHands()
        {
            var rig = EnsoRig.Instance;
            if (rig == null) return;
            Feel(rig.Left, 0);
            Feel(rig.Right, 1);
        }

        void Feel(Pointer p, int hand)
        {
            p.Touch = 0;
            if (Seen != null) return;
            foreach (var o in orbs)
                if (p.Tracked) p.Touch = Mathf.Max(p.Touch, o.Feel(hand, p.Origin));
                else o.LoseHand(hand);
        }

        // ---------------- shapes ----------------

        Transform Shape(string name, Mesh mesh, Color color, int order, out Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            mat = Ui3D.Transparent(color);
            owned.Add(mat);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = order;
            return go.transform;
        }

        // The more sides, the rounder. The large rings bend past you slowly, so their corners show most.
        const int SmallHoopSides = 192, LargeHoopSides = 288;
        const float LargeHoopFrom = 3f; // meters

        /// <summary>Upright ribbon of radius 1. Scaled up, distant rings get thicker, so all look equally fine from the middle.</summary>
        Mesh HoopMesh(int sides) => Band(sides, a => new Vector3(Mathf.Sin(a), -0.0018f, Mathf.Cos(a)), a => new Vector3(Mathf.Sin(a), 0.0018f, Mathf.Cos(a)));

        /// <summary>This ring's own copy of the hoop, with as much of each part of it as you can see now.</summary>
        Mesh CutHoop(int ring, Mesh whole, float radius)
        {
            int corners = whole.vertexCount, sides = corners / 2 - 1; // two at each place, see Band
            if (cutHoops[ring] == null || cutHoops[ring].vertexCount != corners)
            {
                if (cutHoops[ring] != null) Destroy(cutHoops[ring]);
                cutHoops[ring] = Instantiate(whole);
            }
            if (cutColors == null || cutColors.Length != corners) cutColors = new Color[corners];
            for (int i = 0; i <= sides; i++)
                cutColors[i * 2] = cutColors[i * 2 + 1] = new Color(1, 1, 1, SeenAt(OrbitModel.PointAt(360f * i / sides, radius)));
            cutHoops[ring].colors = cutColors;
            return cutHoops[ring];
        }

        /// <summary>Thin circle of radius 1 in the XY plane.</summary>
        Mesh RippleMesh() => Band(48, a => new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0) * 0.95f, a => new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0));

        Mesh Band(int segments, System.Func<float, Vector3> edgeA, System.Func<float, Vector3> edgeB)
        {
            var verts = new Vector3[(segments + 1) * 2];
            var tris = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2 / segments;
                verts[i * 2] = edgeA(a);
                verts[i * 2 + 1] = edgeB(a);
                if (i == segments) break;
                int v = i * 2, k = i * 6;
                tris[k] = v; tris[k + 1] = v + 1; tris[k + 2] = v + 3;
                tris[k + 3] = v; tris[k + 4] = v + 3; tris[k + 5] = v + 2;
            }
            return Finish(verts, tris);
        }

        Mesh Finish(Vector3[] verts, int[] tris)
        {
            var colors = new Color[verts.Length]; // the see-through shader multiplies by these
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
            var m = new Mesh { name = "Orbit Shape", vertices = verts, colors = colors, triangles = tris };
            m.RecalculateBounds();
            owned.Add(m);
            return m;
        }

        /// <summary>A round planet, slightly darker toward its edge, in a soft halo.</summary>
        static Texture2D PlanetTexture()
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Planet", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2 - 1, dy = (y + 0.5f) / n * 2 - 1;
                    float d = Mathf.Sqrt(dx * dx + dy * dy), edge = 1f / HaloScale;
                    float body = Mathf.Clamp01((edge - d) * n / 4f);
                    float halo = Mathf.Pow(Mathf.Clamp01((1f - d) / (1f - edge)), 2f) * 0.3f;
                    float shade = Mathf.Lerp(1f, 1f - 0.35f * Mathf.Pow(Mathf.Clamp01(d / edge), 3f), body);
                    byte g = (byte)(shade * 255);
                    px[y * n + x] = new Color32(g, g, g, (byte)(Mathf.Clamp01(Mathf.Max(body, halo)) * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }
    }
}
