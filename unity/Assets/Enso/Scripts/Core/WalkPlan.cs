// Enso Soundscapes (Unity port) — where your feet may go in a furnished room with one open doorway. Plain math on
// a floor plan, in meters: x to the right and z into the room, with the middle of the doorway at x = 0.
using System;

namespace Enso
{
    public sealed class WalkPlan
    {
        /// <summary>A rectangle on the floor.</summary>
        public readonly struct Area
        {
            public readonly float X0, X1, Z0, Z1;
            public Area(float x0, float x1, float z0, float z1) { X0 = x0; X1 = x1; Z0 = z0; Z1 = z1; }
            public Area Grown(float by) => new Area(X0 - by, X1 + by, Z0 - by, Z1 + by);
            public bool Holds(float x, float z) => x > X0 && x < X1 && z > Z0 && z < Z1;
        }

        readonly Area room, passage;
        readonly Area[] furniture;
        const float Hair = 0.001f; // meters; puts you clear of an edge, not on it

        /// <summary>passage: from inside the room to where the way out ends. It must overlap the room.</summary>
        public WalkPlan(Area room, Area passage, params Area[] furniture)
        {
            this.room = room;
            this.passage = passage;
            this.furniture = furniture;
        }

        /// <summary>The nearest place to this one where you can stand.</summary>
        public void Nearest(ref float x, ref float z)
        {
            float bestX = x, bestZ = z, best = float.MaxValue;
            float fromX = x, fromZ = z;
            void Try(float px, float pz)
            {
                float far = (px - fromX) * (px - fromX) + (pz - fromZ) * (pz - fromZ);
                if (far < best && Free(px, pz)) { best = far; bestX = px; bestZ = pz; }
            }
            foreach (var area in new[] { room, passage })
            {
                float cx = Math.Min(Math.Max(x, area.X0), area.X1), cz = Math.Min(Math.Max(z, area.Z0), area.Z1);
                Try(cx, cz);
                // Out of the furniture by its sides, kept inside the walls.
                foreach (var f in furniture)
                {
                    float ix = Math.Min(Math.Max(cx, f.X0), f.X1), iz = Math.Min(Math.Max(cz, f.Z0), f.Z1);
                    foreach (float sx in new[] { f.X0 - Hair, f.X1 + Hair }) Try(sx, iz);
                    foreach (float sz in new[] { f.Z0 - Hair, f.Z1 + Hair }) Try(ix, sz);
                }
            }
            x = bestX;
            z = bestZ;
        }

        /// <summary>
        /// Whether the straight way from one place to another, which is past the wall at this z, goes through an opening in it that reaches this
        /// far to both sides. From in the opening or past the wall, it always does.
        /// </summary>
        public static bool Through(float fromX, float fromZ, float toX, float toZ, float wall, float halfWidth)
        {
            if (fromZ <= wall) return true;
            return Math.Abs(fromX + (toX - fromX) * (fromZ - wall) / (fromZ - toZ)) < halfWidth;
        }

        bool Free(float x, float z)
        {
            bool inside = false;
            foreach (var a in new[] { room, passage }) inside |= x >= a.X0 && x <= a.X1 && z >= a.Z0 && z <= a.Z1;
            if (!inside) return false;
            foreach (var f in furniture) if (f.Holds(x, z)) return false;
            return true;
        }
    }
}
