// Enso Soundscapes (Unity port) — where you may walk or teleport to when something with a
// rectangular outline stands on the ground, such as the monolith: not too close to it from outside,
// and not out of it from inside. Seen from above, in meters.
using System;

namespace Enso
{
    public readonly struct SlabLimits
    {
        readonly float x, z, wideX, wideZ, halfWidth, halfDepth;

        /// <summary>x, z: its middle. wideX, wideZ: the direction its width runs in, 1 long.</summary>
        public SlabLimits(float x, float z, float wideX, float wideZ, float halfWidth, float halfDepth)
        {
            this.x = x; this.z = z;
            this.wideX = wideX; this.wideZ = wideZ;
            this.halfWidth = halfWidth; this.halfDepth = halfDepth;
        }

        /// <summary>How far this place is from its sides. 0 inside.</summary>
        public float Distance(float px, float pz)
        {
            var (a, b) = ToSlab(px, pz);
            return Length(a - Clamp(a, halfWidth), b - Clamp(b, halfDepth));
        }

        /// <summary>
        /// Where you end up on the way to a place: there, or as near to it as you may come. If you are already too close, as
        /// when it appeared next to you, you can go anywhere that isn't closer still.
        /// </summary>
        public (float x, float z) KeepOut(float fromX, float fromZ, float toX, float toZ, float clearance)
        {
            float room = Math.Min(clearance, Distance(fromX, fromZ));
            var (a, b) = ToSlab(toX, toZ);
            float nearA = Clamp(a, halfWidth), nearB = Clamp(b, halfDepth), offA = a - nearA, offB = b - nearB, off = Length(offA, offB);
            if (off >= room) return (toX, toZ);
            if (off > 1e-5f) return FromSlab(nearA + offA / off * room, nearB + offB / off * room);
            // Right on it: stop on the side that you come from.
            var (fromA, fromB) = ToSlab(fromX, fromZ);
            if (Math.Abs(fromB) - halfDepth >= Math.Abs(fromA) - halfWidth) return FromSlab(a, (halfDepth + room) * (fromB < 0 ? -1 : 1));
            return FromSlab((halfWidth + room) * (fromA < 0 ? -1 : 1), b);
        }

        /// <summary>The same, for someone inside who may not come closer than this to its sides.</summary>
        public (float x, float z) KeepIn(float toX, float toZ, float sideRoom, float faceRoom)
        {
            var (a, b) = ToSlab(toX, toZ);
            return FromSlab(Clamp(a, halfWidth - sideRoom), Clamp(b, halfDepth - faceRoom));
        }

        (float, float) ToSlab(float px, float pz)
        {
            float dx = px - x, dz = pz - z;
            return (dx * wideX + dz * wideZ, dz * wideX - dx * wideZ);
        }

        (float, float) FromSlab(float a, float b) => (x + a * wideX - b * wideZ, z + a * wideZ + b * wideX);

        static float Clamp(float v, float most) => Math.Max(-most, Math.Min(most, v));
        static float Length(float a, float b) => (float)Math.Sqrt(a * a + b * b);
    }
}
