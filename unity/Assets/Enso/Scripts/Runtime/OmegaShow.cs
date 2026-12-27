// Enso Soundscapes (Unity port) — THE OMEGA SHOW. This is the place to play with it.
//
// As a track nears its end, more energy beams grow from the sun to the halo around
// Planet X and get more and more agitated. Then their ends gather inside the shape of a
// capital omega, the last letter of the Greek alphabet, and swirl around in there like
// particles in a reactor, until the music changes over to the next track.
//
// The tools it uses are in SphereShapes.cs: the outline, the swirling, and pressing it onto the halo.
//
// To run the show whenever you like, from any script, with any shape:
//
//   OmegaShow.Play(Shapes.Star(5));
//
// To see it over and over while you try things out, set RehearseEvery below.
// What the beams do the rest of the time is in EnergyBeams.cs.
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class OmegaShow
    {
        // ================= things to play with =================

        /// <summary>The shape at the end of each track. Try Shapes.Star(5), or write your own in SphereShapes.cs.</summary>
        static Vector2[] Shape() => Shapes.Omega();

        /// <summary>How large it is on the halo, whose edge is 1 away from the middle. Up to about 0.85 looks good.</summary>
        const float ShapeSize = 0.75f;

        /// <summary>For trying things out: runs the show over and over, every this many seconds, also without music. 0 = off. 70 is good.</summary>
        static readonly float RehearseEvery = 0f;

        // When, in seconds before the music changes over to the next track.
        const float BuildUpAt = 60f;   // the first extra beam sets off
        const float ShapeAt = 20f;     // all the beams are there, and their ends start to gather in the shape
        const float GatherSeconds = 5f;
        const float ReleaseSeconds = 1.5f; // and afterward, to let go of the shape

        /// <summary>How many beams there are at the height of the show. EnergyBeams.Usual is the number at other times.</summary>
        public const int MostBeams = 24;

        // The circles at the ends of the beams while they are in the shape, and how fast they swirl.
        const float SmallCircle = 0.055f, MediumCircle = 0.09f;
        const float Slowest = 0.22f, Fastest = 0.5f;
        const float CalmSwirl = 0.4f;  // as a part of that, while "Photosensitive safe" is checked

        // =================== how it works ======================

        static Vector2[] asked; // by Play
        static float askedLeft;

        Swarm swarm;            // only there while the shape shows
        readonly Vector2[] cameFrom = new Vector2[MostBeams];
        readonly bool[] joined = new bool[MostBeams];
        float gathered, rehearsal;

        /// <summary>How many beams there should be now.</summary>
        public int Beams { get; private set; }
        /// <summary>How restless the beams are, 0 to 1.</summary>
        public float Agitation { get; private set; }
        /// <summary>The ends of the beams belong in the shape now.</summary>
        public bool ShapeOn => swarm != null;
        /// <summary>How far they have got there: 0 = still where they were, 1 = all inside.</summary>
        public float Gathered => Mathf.SmoothStep(0f, 1f, gathered);

        /// <summary>
        /// Runs the show now, whatever the music is doing. seconds: how long all of it takes. The shape itself shows for the
        /// last 20 of them. A track that ends meanwhile has to wait its turn.
        /// </summary>
        public static void Play(Vector2[] shape, float seconds = 40f) { asked = shape; askedLeft = seconds; }

        /// <summary>secondsLeft: until the music changes over, or null when it isn't going to.</summary>
        public void Tick(float dt, float? secondsLeft)
        {
            Vector2[] shape = null;
            if (asked != null)
            {
                askedLeft -= dt;
                shape = asked;
                secondsLeft = askedLeft;
                if (askedLeft <= 0f) asked = null;
            }
            else if (RehearseEvery > 0f)
            {
                rehearsal = (rehearsal + dt) % RehearseEvery;
                secondsLeft = RehearseEvery - rehearsal - 8f; // with 8 seconds of rest
            }

            float left = secondsLeft ?? 0f;
            bool ending = left > 0f && left < BuildUpAt;
            float built = ending ? Mathf.InverseLerp(BuildUpAt, ShapeAt, left) : 0f;
            int extra = MostBeams - EnergyBeams.Usual;
            Beams = EnergyBeams.Usual + (ending ? Mathf.Min(1 + (int)(built * extra), extra) : 0);
            Agitation = Mathf.MoveTowards(Agitation, built, dt / 3f);

            if (!ending || left > ShapeAt) swarm = null;
            if (swarm == null && gathered > 0f) // the beams swing back from the last shape first
            {
                gathered = Mathf.MoveTowards(gathered, 0f, dt / ReleaseSeconds);
                return;
            }
            if (!ending || left > ShapeAt) return;
            if (swarm == null)
            {
                swarm = new Swarm(Shapes.Scaled(shape ?? Shape(), ShapeSize), Swarm.SmallAndMedium(MostBeams, SmallCircle, MediumCircle)) { Slowest = Slowest, Fastest = Fastest };
                for (int i = 0; i < MostBeams; i++) joined[i] = false;
            }
            swarm.Swirl(Photosensitive.Safe ? dt * CalmSwirl : dt);
            gathered = Mathf.MoveTowards(gathered, 1f, dt / GatherSeconds);
        }

        /// <summary>The radius of beam i's circle in the shape.</summary>
        public float CircleOf(int i) => swarm.RadiusOf(i);

        /// <summary>Where the end of beam i belongs, on the flat paper. now: where it is before it joins in.</summary>
        public Vector2 PlaceOf(int i, Vector2 now)
        {
            if (!joined[i]) { joined[i] = true; cameFrom[i] = now; }
            return Vector2.Lerp(cameFrom[i], swarm.At(i), Gathered);
        }
    }
}
