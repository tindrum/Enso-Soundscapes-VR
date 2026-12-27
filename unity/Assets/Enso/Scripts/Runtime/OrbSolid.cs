// Enso Soundscapes (Unity port) — the space that a stack of sound orbs takes up, as a cylinder, so that one
// that you hold can't be pushed inside another. OrbStack.cs uses it.
using UnityEngine;

namespace Enso.UnityApp
{
    public readonly struct OrbSolid
    {
        readonly Vector3 middle, axis;
        readonly float half, radius;

        /// <summary>from, to: how far it reaches from a point along the axis, which has a length of 1.</summary>
        public OrbSolid(Vector3 point, Vector3 axis, float from, float to, float radius)
        {
            middle = point + axis * ((from + to) / 2);
            this.axis = axis;
            half = (to - from) / 2;
            this.radius = radius;
        }

        /// <summary>How far it is from the middle to the farthest point in a direction.</summary>
        float Reach(Vector3 way)
        {
            float along = Mathf.Abs(Vector3.Dot(axis, way));
            return half * along + radius * Mathf.Sqrt(Mathf.Max(0, 1f - along * along));
        }

        /// <summary>How deep the two are in each other along a direction. Negative if there is a gap.</summary>
        static float Depth(in OrbSolid a, in OrbSolid b, Vector3 way) => a.Reach(way) + b.Reach(way) - Mathf.Abs(Vector3.Dot(a.middle - b.middle, way));

        /// <summary>Whether this overlaps another, and the shortest move that takes it out.</summary>
        public bool Inside(in OrbSolid other, out Vector3 wayOut)
        {
            wayOut = default;
            Vector3 off = middle - other.middle;
            if (off.magnitude > half + radius + other.half + other.radius) return false;
            // Two round solids are apart if there is a gap in any direction. For parallel ones it is along the axis or straight
            // out from it. For others, look round from the best of these.
            Vector3 best = axis;
            float least = Depth(this, other, best);
            Try(other, other.axis, ref best, ref least);
            Try(other, off, ref best, ref least);
            Try(other, off - axis * Vector3.Dot(off, axis), ref best, ref least);
            Try(other, off - other.axis * Vector3.Dot(off, other.axis), ref best, ref least);
            Try(other, Vector3.Cross(axis, other.axis), ref best, ref least);
            for (float step = 0.4f; step > 0.004f && least > 0; step /= 2)
            {
                Vector3 side = Vector3.Cross(best, Mathf.Abs(best.y) < 0.9f ? Vector3.up : Vector3.forward).normalized, up = Vector3.Cross(best, side), from = best;
                Try(other, from + side * step, ref best, ref least);
                Try(other, from - side * step, ref best, ref least);
                Try(other, from + up * step, ref best, ref least);
                Try(other, from - up * step, ref best, ref least);
            }
            if (least <= 0.0002f) return false;
            wayOut = best * (Vector3.Dot(off, best) < 0 ? -least : least);
            return true;
        }

        void Try(in OrbSolid other, Vector3 way, ref Vector3 best, ref float least)
        {
            if (way.magnitude < 0.001f) return;
            way = way.normalized;
            float depth = Depth(this, other, way);
            if (depth >= least) return;
            least = depth;
            best = way;
        }
    }
}
