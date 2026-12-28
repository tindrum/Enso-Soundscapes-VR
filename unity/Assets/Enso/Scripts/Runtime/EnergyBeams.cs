// Enso Soundscapes (Unity port) — the beams of energy from the sun to the halo around
// Planet X. They run together along the line where planets get their turn, and spread at
// both ends. There they dance over the surface like the sparks in a plasma globe: mostly
// slowly, but now and then one darts off. A bright circle marks where each one meets the halo.
//
// At the end of a track more of them come, and their ends write an omega. OmegaShow.cs
// decides about that. Afterward the extra ones let go of the sun and fade out toward Planet X.
//
// The ends move here, on flat paper that SpherePress puts onto the two balls (see SphereShapes.cs).
// The path and crackle of the beams are in Energy.cginc. A planet that runs into them pushes them aside: see BeamThreads.cs.
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class EnergyBeams
    {
        /// <summary>How many beams there usually are.</summary>
        public const int Usual = 6;
        const int Most = OmegaShow.MostBeams; // Energy.cginc has room for this many (MostBeams there)

        const float SlowDance = 0.12f, QuickDance = 1.6f; // how fast the ends wander, in halo radiuses per second
        const float DartChance = 0.2f;                    // how often one darts to its next place
        const float DanceReach = 0.94f;                   // how far from the middle, seen from the other end. 1 = the edge
        const float SmallestEnd = 0.055f, LargestEnd = 0.1f; // radius of the bright circles, in halo radiuses
        const float GrowSeconds = 2.6f, FadeSeconds = 2.2f;
        const float BetweenArrivals = 0.6f, BetweenDepartures = 0.22f; // seconds from one beam to the next
        const float AgitatedDance = 3.5f, AgitatedClock = 0.7f;        // how much livelier it gets at the end of a track

        struct Tip // one end of a beam, in the flat picture of the side that faces the other end
        {
            public Vector2 At, Goal;
            public float Speed;
        }

        struct Beam
        {
            public Tip Sun, Halo;
            public bool Here, Leaving;
            /// <summary>How far it has grown from the sun, and how far it has faded from there. 0 to 1, and a little more to finish.</summary>
            public float Grown, Gone;
        }

        const float Done = 1.1f;

        readonly OmegaShow show = new OmegaShow();
        readonly Beam[] beams = new Beam[Most];
        readonly System.Random random = new System.Random();
        // For the shaders, for each beam: the directions of its ends from the middle of their balls, and how far it has grown, how far it has faded, and 1 if it is there.
        readonly Vector4[] starts = new Vector4[Most], ends = new Vector4[Most], lives = new Vector4[Most];
        readonly Material lines;
        readonly Mesh circles;
        readonly Vector3[] corners = new Vector3[Most * (Around + 1)];
        readonly Vector3 along, haloMiddle;
        readonly float haloRadius;
        float clock, wait;

        /// <summary>along: from the sun to Planet X. circles: from CirclesMesh. This keeps moving its corners.</summary>
        public EnergyBeams(Material lines, Mesh circles, Vector3 along, Vector3 haloMiddle, float haloRadius)
        {
            this.lines = lines;
            this.circles = circles;
            this.along = along;
            this.haloMiddle = haloMiddle;
            this.haloRadius = haloRadius;
            for (int i = 0; i < Usual; i++)
            {
                Arrive(i);
                beams[i].Grown = Done;
            }
        }

        /// <summary>secondsLeft: until the music changes over to the next track, or null when it isn't going to.</summary>
        public void Tick(float dt, float? secondsLeft)
        {
            Move(dt, secondsLeft);
            Send();
        }

        void Move(float dt, float? secondsLeft)
        {
            show.Tick(dt, secondsLeft);
            clock += dt * (1f + AgitatedClock * show.Agitation) * Photosensitive.Pace;
            ComeAndGo(dt);
            for (int i = 0; i < Most; i++)
            {
                ref var b = ref beams[i];
                if (b.Leaving)
                {
                    b.Gone += dt / FadeSeconds;
                    if (b.Gone >= Done) b.Here = false;
                }
                if (!b.Here) { lives[i] = Vector4.zero; Circle(i, Vector2.zero, 0f); continue; }
                if (!b.Leaving) b.Grown = Mathf.Min(Done, b.Grown + dt / GrowSeconds);

                Dance(ref b.Sun, i, false, dt);
                float circle = Mathf.Lerp(SmallestEnd, LargestEnd, 0.5f + 0.5f * Mathf.Sin(clock * (0.9f + 0.13f * (i % 5)) + i * 2.4f));
                if (show.ShapeOn && !b.Leaving)
                {
                    b.Halo.At = b.Halo.Goal = show.PlaceOf(i, b.Halo.At);
                    circle = Mathf.Lerp(circle, show.CircleOf(i), show.Gathered);
                }
                else if (!b.Leaving) Dance(ref b.Halo, i, true, dt); // one that leaves holds on to its last place
                circle *= Mathf.Clamp01((b.Grown - 0.96f) * 8f) * Mathf.Clamp01((Done - b.Gone) * 6f);
                // Seen from Planet X, left and right on the sun are the other way round. For a dance that makes no difference.
                starts[i] = SpherePress.Onto(b.Sun.At, along, Vector3.up);
                ends[i] = SpherePress.Onto(b.Halo.At, -along, Vector3.up);
                lives[i] = new Vector4(b.Grown, b.Gone, 1f, 0f);
                Circle(i, b.Halo.At, circle);
            }
        }

        void Send()
        {
            circles.SetVertices(corners);
            if (lines == null) return;
            lines.SetFloat("_Clock", clock);
            lines.SetFloat("_Agitation", show.Agitation);
            lines.SetFloat("_Letter", show.Gathered);
            lines.SetVectorArray("_Starts", starts);
            lines.SetVectorArray("_Ends", ends);
            lines.SetVectorArray("_Lives", lives);
        }

        /// <summary>Lays a circle on the halo, around this point of the flat paper.</summary>
        void Circle(int beam, Vector2 at, float radius)
        {
            int first = beam * (Around + 1);
            const float lift = 1.01f; // just over the halo
            Vector3 middle = SpherePress.Onto(at, -along, Vector3.up);
            Vector3 right = Vector3.Cross(Vector3.up, middle).normalized, up = Vector3.Cross(middle, right);
            corners[first] = haloMiddle + middle * (haloRadius * lift);
            for (int i = 0; i < Around; i++)
            {
                float a = i * 2f * Mathf.PI / Around;
                var corner = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                Vector3 place = (middle + right * corner.x + up * corner.y).normalized; // round on the halo
                // In a shape, the circle is round on the paper instead, so that it stays exactly inside the lines.
                if (show.Gathered > 0f) place = Vector3.Lerp(place, SpherePress.Onto(at + new Vector2(-corner.x, corner.y), -along, Vector3.up), show.Gathered).normalized;
                corners[first + 1 + i] = haloMiddle + place * (haloRadius * lift);
            }
        }

        /// <summary>One beam at a time sets off or lets go, until there are as many as the show wants.</summary>
        void ComeAndGo(float dt)
        {
            wait -= dt;
            if (wait > 0f) return;
            for (int i = Usual; i < show.Beams; i++)
                if (!beams[i].Here) { Arrive(i); wait = BetweenArrivals; return; }
            for (int i = Most - 1; i >= show.Beams; i--)
                if (beams[i].Here && !beams[i].Leaving) { beams[i].Leaving = true; wait = BetweenDepartures; return; }
        }

        void Arrive(int i)
        {
            beams[i] = new Beam { Here = true };
            beams[i].Sun.At = beams[i].Sun.Goal = RoomyPlace(i, false);
            beams[i].Halo.At = beams[i].Halo.Goal = RoomyPlace(i, true);
        }

        void Dance(ref Tip tip, int me, bool halo, float dt)
        {
            Vector2 way = tip.Goal - tip.At;
            float far = way.magnitude;
            if (far < 0.02f)
            {
                tip.Goal = RoomyPlace(me, halo);
                bool dart = random.NextDouble() < DartChance;
                tip.Speed = (dart ? QuickDance : SlowDance) * Mathf.Lerp(0.7f, 1.5f, (float)random.NextDouble());
                return;
            }
            float step = tip.Speed * (1f + AgitatedDance * show.Agitation) * dt;
            tip.At += way * (Mathf.Min(step, far) / far);
        }

        /// <summary>The one of a few random places that is farthest from the other beams, so that they stay spread out.</summary>
        Vector2 RoomyPlace(int me, bool halo)
        {
            float most = -1f;
            Vector2 best = Vector2.zero;
            for (int tries = 0; tries < 20; tries++)
            {
                float a = (float)random.NextDouble() * 2f * Mathf.PI, r = Mathf.Lerp(0.3f, DanceReach, Mathf.Sqrt((float)random.NextDouble())); // none straight in
                var at = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                float room = 9f;
                for (int i = 0; i < Most; i++)
                {
                    if (i == me || !beams[i].Here) continue;
                    room = Mathf.Min(room, ((halo ? beams[i].Halo.Goal : beams[i].Sun.Goal) - at).sqrMagnitude);
                }
                if (room > most) { most = room; best = at; }
            }
            return best;
        }

        // ---------------- meshes: Energy.cginc puts every corner in its place ----------------

        const int Twigs = 3; // thin side sparks of each beam: two at the halo, and one at the sun

        /// <summary>Ribbons. Each corner holds how far along the beam it is (0 to 1), its side (-1 or 1), the beam, and the strand: 0 = the beam itself.</summary>
        public static Mesh LinesMesh()
        {
            var corners = new List<Vector4>();
            var plasma = new List<Vector4>();
            var tris = new List<int>();
            var random = new System.Random(5);
            void Ribbon(int beam, int strand, float from, float until, int steps)
            {
                float[] a = Jagged(steps, random), b = Jagged(steps, random), c = Jagged(steps, random), d = Jagged(steps, random);
                for (int s = 0; s <= steps; s++)
                {
                    float t = Mathf.Lerp(from, until, s / (float)steps);
                    corners.Add(new Vector4(t, -1, beam, strand));
                    corners.Add(new Vector4(t, 1, beam, strand));
                    var stray = new Vector4(a[s], b[s], c[s], d[s]);
                    plasma.Add(stray); plasma.Add(stray);
                    if (s == steps) break;
                    int v = corners.Count - 2;
                    tris.AddRange(new[] { v, v + 1, v + 3, v, v + 3, v + 2 });
                }
            }
            for (int b = 0; b < Most; b++)
            {
                Ribbon(b, 0, 0f, 1f, 220);
                for (int k = 1; k <= Twigs; k++)
                    if (k < Twigs) Ribbon(b, k, 0.88f, 1f, 20);
                    else Ribbon(b, k, 0f, 0.12f, 20);
            }
            var m = Finish("Energy Beams", corners, tris);
            m.SetUVs(1, plasma);
            return m;
        }

        /// <summary>Thinner ribbons, for BeamThreads. Each corner holds how far along it is (0 to 1), its side (-1 or 1), its thread, and how many there are.</summary>
        public static Mesh ThreadMesh(int threads, int steps)
        {
            var corners = new List<Vector4>();
            var plasma = new List<Vector4>();
            var tris = new List<int>();
            var random = new System.Random(9);
            for (int f = 0; f < threads; f++)
            {
                float[] a = Jagged(steps, random), b = Jagged(steps, random), c = Jagged(steps, random), d = Jagged(steps, random);
                for (int s = 0; s <= steps; s++)
                {
                    corners.Add(new Vector4(s / (float)steps, -1, f, threads));
                    corners.Add(new Vector4(s / (float)steps, 1, f, threads));
                    var stray = new Vector4(a[s], b[s], c[s], d[s]);
                    plasma.Add(stray); plasma.Add(stray);
                    if (s == steps) break;
                    int v = corners.Count - 2;
                    tris.AddRange(new[] { v, v + 1, v + 3, v, v + 3, v + 2 });
                }
            }
            var m = Finish("Beam Threads", corners, tris);
            m.SetUVs(1, plasma);
            return m;
        }

        /// <summary>
        /// A random jagged line like a spark, worked out once so that the headset doesn't have to: -1 to 1 on either side of straight.
        /// Kinks of every size, each half as wide as one twice its length, and never far from straight.
        /// </summary>
        static float[] Jagged(int steps, System.Random random)
        {
            var line = new float[steps + 1];
            float strength = 0.5f, whole = 0f;
            for (float length = 16f; length >= 1f; length *= 0.5f, strength *= 0.62f)
            {
                whole += strength;
                float before = 0, after = (float)random.NextDouble() * 2f - 1f, from = 0, until = length * (0.4f + (float)random.NextDouble());
                for (int i = 0; i <= steps; i++)
                {
                    while (i > until) // kinks come at uneven distances
                    {
                        from = until;
                        until += length * (0.5f + (float)random.NextDouble());
                        before = after;
                        after = (float)random.NextDouble() * 2f - 1f;
                    }
                    line[i] += Mathf.Lerp(before, after, (i - from) / (until - from)) * strength;
                }
            }
            for (int i = 0; i <= steps; i++) line[i] /= whole;
            return line;
        }

        const int Around = 20; // corners of a circle

        /// <summary>Discs. Each corner holds its place in a disc of radius 1. Circle() moves them.</summary>
        public static Mesh CirclesMesh()
        {
            var corners = new List<Vector4>();
            var tris = new List<int>();
            for (int b = 0; b < Most; b++)
            {
                int middle = corners.Count;
                corners.Add(new Vector4(0, 0, b, 0));
                for (int i = 0; i < Around; i++)
                {
                    float a = i * 2f * Mathf.PI / Around;
                    corners.Add(new Vector4(Mathf.Cos(a), Mathf.Sin(a), b, 0));
                    tris.AddRange(new[] { middle, middle + 1 + i, middle + 1 + (i + 1) % Around });
                }
            }
            var m = Finish("Beam Ends", corners, tris);
            m.MarkDynamic();
            return m;
        }

        static Mesh Finish(string name, List<Vector4> corners, List<int> tris)
        {
            var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(new Vector3[corners.Count]);
            m.SetUVs(0, corners);
            m.SetTriangles(tris, 0);
            return m; // SunAndPlanetX sets the bounds
        }
    }
}
