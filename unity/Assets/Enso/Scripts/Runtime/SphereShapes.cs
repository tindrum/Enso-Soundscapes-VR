// Enso Soundscapes (Unity port) — YOUR TOOLBOX for shapes on a sphere. Everything here can be
// called from any script, and nothing in here knows about planets or music. Three tools:
//
//   Shapes.Omega()                      an outline: the corners of a shape on flat paper
//   SpherePress.Onto(at, ball, ...)     presses a point of the flat paper onto a sphere
//   new Swarm(outline, radiuses)        circles that swirl around inside an outline
//
// The paper: (0, 0) is its middle, x goes right, y goes up, and the edge of the sphere is 1 away.
//
// Put together, once at the start and then every frame:
//
//   var swarm = new Swarm(Shapes.Star(5), Swarm.SmallAndMedium(20));
//
//   swarm.Swirl(Time.deltaTime);
//   for (int i = 0; i < swarm.Count; i++)
//       marker[i].position = SpherePress.Onto(swarm.At(i), ball.position, 0.5f, -ball.forward, Vector3.up);
//
// ShapeOnSphere.cs does just that, and you can put it on any object in the Editor to play with it.
// OmegaShow.cs uses the same tools for the end of a track.
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    /// <summary>
    /// Outlines, as corners all the way round. Write your own the same way. The last corner joins up with the first.
    /// An outline must not cross itself, and every part must be wider than the circles you want in it.
    /// </summary>
    public static class Shapes
    {
        public static Vector2[] Omega()
        {
            var middle = new Vector2(0, 0.2f);          // of the round part
            const float outer = 0.8f, inner = 0.48f;    // its outside and its inside
            var o = new List<Vector2>();
            // The right foot, up and over the outside, and the left foot.
            o.Add(new Vector2(0.2f, -0.95f)); o.Add(new Vector2(0.85f, -0.95f)); o.Add(new Vector2(0.85f, -0.65f)); o.Add(new Vector2(0.55f, -0.65f));
            Arc(o, middle, outer, -50, 230);
            o.Add(new Vector2(-0.55f, -0.65f)); o.Add(new Vector2(-0.85f, -0.65f)); o.Add(new Vector2(-0.85f, -0.95f)); o.Add(new Vector2(-0.2f, -0.95f));
            // Back along the inside.
            o.Add(new Vector2(-0.2f, -0.6f));
            Arc(o, middle, inner, 242, -62);
            o.Add(new Vector2(0.2f, -0.6f));
            return o.ToArray();
        }

        public static Vector2[] Triangle() => new[] { new Vector2(-0.95f, -0.7f), new Vector2(0.95f, -0.7f), new Vector2(0, 0.95f) };

        public static Vector2[] Star(int points)
        {
            var o = new Vector2[points * 2];
            for (int i = 0; i < o.Length; i++)
            {
                float a = (90f + i * 180f / points) * Mathf.Deg2Rad, far = i % 2 == 0 ? 1f : 0.5f;
                o[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far;
            }
            return o;
        }

        /// <summary>Adds the points of a part of a circle. Angles in degrees: 0 is right, 90 is up.</summary>
        public static void Arc(List<Vector2> to, Vector2 middle, float radius, float from, float until)
        {
            const int steps = 28;
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(from, until, i / (float)steps) * Mathf.Deg2Rad;
                to.Add(middle + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
            }
        }

        /// <summary>A copy that is this many times as large.</summary>
        public static Vector2[] Scaled(Vector2[] outline, float times)
        {
            var o = new Vector2[outline.Length];
            for (int i = 0; i < o.Length; i++) o[i] = outline[i] * times;
            return o;
        }
    }

    public static class SpherePress
    {
        /// <summary>
        /// Presses a point of the flat paper straight onto a sphere, like a stamp. From straight in front it looks exactly
        /// as drawn. The farther from the middle, the more it is stretched when seen from the side, so shapes that stay
        /// within about 0.85 look best. Gives the direction from the sphere's middle, 1 long.
        /// facing: the side the paper comes from. up: which way is up on the paper.
        /// </summary>
        public static Vector3 Onto(Vector2 at, Vector3 facing, Vector3 up)
        {
            // To the right, for someone who looks at the paper.
            Vector3 right = Vector3.Cross(facing, up).normalized;
            up = Vector3.Cross(right, facing);
            float far = at.magnitude;
            if (far > 1f) at *= 1f / far; // off the edge of the sphere, so take the nearest place on it
            // A sphere's height above its middle, this far from the middle: Pythagoras.
            float deep = Mathf.Sqrt(Mathf.Max(0f, 1f - at.sqrMagnitude));
            return right * at.x + up * at.y + facing * deep;
        }

        /// <summary>The same, as a place on a sphere of this size with its middle there.</summary>
        public static Vector3 Onto(Vector2 at, Vector3 middle, float radius, Vector3 facing, Vector3 up) =>
            middle + Onto(at, facing, up) * radius;
    }

    /// <summary>
    /// Circles that bounce around inside an outline, off its edges and off each other, like particles in a reactor.
    /// No part of a circle ever sticks out.
    /// </summary>
    public sealed class Swarm
    {
        /// <summary>How fast the circles go, in sphere radiuses per second.</summary>
        public float Slowest = 0.22f, Fastest = 0.5f;

        readonly Vector2[] outline, places, speeds;
        readonly float[] radiuses;
        readonly System.Random random = new System.Random();

        public int Count => places.Length;
        /// <summary>Where circle i is on the paper.</summary>
        public Vector2 At(int i) => places[i];
        public float RadiusOf(int i) => radiuses[i];

        /// <summary>One radius for each circle you want.</summary>
        public Swarm(Vector2[] outline, float[] radiuses)
        {
            this.outline = outline;
            this.radiuses = radiuses;
            places = new Vector2[radiuses.Length];
            speeds = new Vector2[radiuses.Length];
            for (int i = 0; i < Count; i++)
            {
                places[i] = RoomyPlace(i);
                float way = Between(0f, 2f * Mathf.PI);
                speeds[i] = new Vector2(Mathf.Cos(way), Mathf.Sin(way)) * Between(Slowest, Fastest);
            }
        }

        /// <summary>Radiuses for a swarm of two sizes: every third circle is a medium one.</summary>
        public static float[] SmallAndMedium(int count, float small = 0.055f, float medium = 0.09f)
        {
            var r = new float[count];
            for (int i = 0; i < count; i++) r[i] = i % 3 == 0 ? medium : small;
            return r;
        }

        /// <summary>
        /// Whether a circle fits here. Its middle has to stay at least its radius away from every edge. That is the
        /// same as keeping the middle inside a smaller outline, inset by the radius: small circles get a small inset, and
        /// medium ones a wider inset.
        /// </summary>
        public bool Fits(Vector2 at, float radius) => Fits(at, radius, out _);

        bool Fits(Vector2 at, float radius, out Vector2 nearest)
        {
            bool inside = false;
            float best = float.MaxValue;
            nearest = at;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
            {
                Vector2 a = outline[i], b = outline[j], edge = b - a;
                // Walk right from here. Crossing the outline an odd number of times means we started inside.
                if (a.y > at.y != b.y > at.y && at.x < edge.x * (at.y - a.y) / edge.y + a.x) inside = !inside;
                // The nearest place on this edge.
                Vector2 on = a + edge * Mathf.Clamp01(Vector2.Dot(at - a, edge) / Mathf.Max(edge.sqrMagnitude, 1e-9f));
                float far = (at - on).sqrMagnitude;
                if (far < best) { best = far; nearest = on; }
            }
            return inside && best >= radius * radius;
        }

        /// <summary>Moves all the circles on. Call it every frame with Time.deltaTime.</summary>
        public void Swirl(float seconds)
        {
            seconds = Mathf.Min(seconds, 0.05f); // after a hiccup, don't leap
            for (int i = 0; i < Count; i++)
            {
                for (int j = 0; j < i; j++) BounceOff(i, j);

                // Bounces pass speed around, so keep everyone within the limits.
                float speed = speeds[i].magnitude;
                if (speed < 1e-4f) { speeds[i] = new Vector2(Slowest, 0); speed = Slowest; }
                speeds[i] *= Mathf.Clamp(speed, Slowest, Fastest) / speed;

                // A circle only ever moves to a place where it fits. If it doesn't, it turns back from the nearest edge.
                Vector2 next = places[i] + speeds[i] * seconds;
                if (Fits(next, radiuses[i], out var wall)) { places[i] = next; continue; }
                Vector2 inward = (places[i] - wall).normalized;
                float into = Vector2.Dot(speeds[i], inward);
                if (into < 0) speeds[i] -= inward * (2f * into);
                else speeds[i] *= -1f;
                next = places[i] + speeds[i] * seconds;
                if (Fits(next, radiuses[i])) places[i] = next;
            }
        }

        /// <summary>Two circles that touch swap the part of their speed that points at each other.</summary>
        void BounceOff(int i, int j)
        {
            Vector2 between = places[i] - places[j];
            float far = between.magnitude;
            if (far >= radiuses[i] + radiuses[j] || far < 1e-5f) return;
            between *= 1f / far;
            float closing = Vector2.Dot(speeds[i] - speeds[j], between);
            if (closing >= 0) return; // already on their way apart
            speeds[i] -= between * closing;
            speeds[j] += between * closing;
        }

        float Between(float a, float b) => a + (b - a) * (float)random.NextDouble();

        /// <summary>The roomiest of some random places inside, so that the circles start spread over all of the shape.</summary>
        Vector2 RoomyPlace(int me)
        {
            float most = float.MinValue;
            Vector2 best = Vector2.zero;
            for (int tries = 0, found = 0; tries < 4000 && found < 40; tries++)
            {
                var at = new Vector2(Between(-1f, 1f), Between(-1f, 1f));
                if (!Fits(at, radiuses[me])) continue;
                found++;
                float room = 10f;
                for (int i = 0; i < me; i++) room = Mathf.Min(room, (places[i] - at).magnitude - radiuses[i] - radiuses[me]);
                if (room > most) { most = room; best = at; }
            }
            return best;
        }
    }
}
