// Enso Soundscapes (Unity port) — Moonbase Alpha in low relief on the ground
// around you, traced from the plan in images/Moonbase_alpha.jpg. Every shape
// below is given in that picture's pixels, so it can be checked against it.
//
// It also works out the shadows the main light casts from the base. Each point
// of a square map gets the height below which it is in shadow, found by sweeping
// across the base away from the light. The map is refreshed a slice per frame,
// which is plenty for a light that moves with the minute hand.
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class MoonBase
    {
        // ---- the picture ----
        const float CenterX = 576f, CenterY = 303f;     // the Main Mission tower, where you start
        const float PixelsPerMeter = 116f;              // makes the buildings as wide as the 4 m instrument ring

        /// <summary>1 = as listed below. Raise or lower the whole base with this.</summary>
        const float Relief = 1f;
        const float TubeWidth = 6f, TubeHeight = 0.022f, PadHeight = 0.03f; // width in pixels, heights in meters

        // ---- the shadow map: a square centered on the base ----
        const int MapSize = 512;
        const float MapHalf = 3f;                       // meters from the middle to its edge
        const float MaxHeight = 0.2f * Relief;
        const int RowsPerFrame = 64;
        const float DegreesBetweenSweeps = 0.05f;       // the minute hand takes half a second

        /// <summary>The ground has to be level out to here for the base to sit on it.</summary>
        public const float LevelRadius = MapHalf * 1.42f;

        readonly float[] heights = new float[MapSize * MapSize];    // top of the base
        readonly float[] shadowTop = new float[MapSize * MapSize];
        readonly byte[] pixels = new byte[MapSize * MapSize];
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<int> tris = new List<int>();
        Texture2D map;
        float sweepBearing = float.NaN, sweepDrop;
        Vector2 sweepDir;
        int sweepRow = MapSize;

        void Shapes()
        {
            // ---- buildings: height in meters, then the corners ----
            Block(0.10f, 567,276, 597,283, 596,321, 588,328, 556,323, 549,310, 556,285, 565,287);                     // Main Mission
            Disc(0.14f, 576,303, 20);
            Disc(0.155f, 576,303, 6);
            Block(0.07f, 345,284, 524,299, 526,318, 370,357, 360,360, 357,349, 349,351, 344,310);                     // Recreation and dining
            Block(0.07f, 487,180, 496,191, 480,204, 520,241, 523,245, 519,248, 562,286, 552,292, 526,274, 525,276,    // Medical center
                         508,265, 509,260, 478,240, 475,244, 456,232, 460,226, 450,218);
            Block(0.08f, 510,228, 525,216, 541,208, 556,204, 569,223, 584,223, 582,279, 568,276, 564,285, 524,236, 520,239); // Astrophysics
            Block(0.08f, 565,147, 540,151, 521,157, 523,164, 515,167, 532,205, 569,196, 569,181, 566,168);            // Nuclear generating 1
            Block(0.06f, 566,155, 591,156, 588,182, 568,182);                                                         // Life support stores
            Block(0.075f, 591,150, 610,152, 630,158, 645,164, 659,173, 627,211, 610,205, 586,199, 588,182);           // Life support systems
            Block(0.085f, 697,135, 713,147, 642,230, 598,282, 582,279, 593,217, 601,218, 620,226);                    // Technical section
            Block(0.05f, 710,153, 733,176, 714,190, 695,169);                                                         // Alien life unit
            Block(0.055f, 671,198, 682,210, 653,239, 642,230);                                                        // Technical stores
            Block(0.07f, 684,212, 699,233, 708,254, 714,277, 673,283, 663,257, 654,241, 668,227);                     // Technical experiments
            Block(0.06f, 656,264, 665,291, 634,293, 628,277);                                                         // Weapons stores
            Block(0.045f, 622,281, 626,293, 601,296);
            Block(0.065f, 602,296, 665,291, 668,315, 662,336, 598,316);                                               // Chemical labs
            Block(0.06f, 598,316, 655,333, 645,353, 640,356, 623,342, 613,351, 602,358, 587,323);                     // Weapons section
            Block(0.075f, 673,284, 710,281, 712,310, 706,340, 695,368, 676,394, 663,405, 640,376, 651,362, 664,335, 671,310); // Geological labs
            Block(0.065f, 634,372, 661,411, 634,427, 602,437, 567,439, 537,434, 542,414, 537,413, 545,389, 572,394, 600,390, 618,383); // Accommodation
            Block(0.075f, 507,326, 553,310, 560,323, 586,329, 597,375, 575,377, 553,373, 535,364, 521,350);           // Computer section
            Block(0.07f, 475,381, 490,371, 497,378, 516,394, 521,404, 525,399, 538,405, 525,437, 497,423, 480,411, 466,394, 461,386, 470,378); // Nuclear generating 3
            Block(0.055f, 481,340, 498,334, 513,360, 502,369);                                                        // Fuel storage
            Block(0.05f, 513,366, 518,371, 522,367, 546,381, 540,400, 524,392, 503,375);                              // Deep space tracking
            Block(0.07f, 454,396, 472,419, 459,435, 445,447, 447,450, 410,489, 377,453, 380,448, 391,441, 400,434, 450,396); // Maintenance
            Block(0.075f, 672,405, 680,394, 732,442, 720,454, 706,467, 692,476, 656,495, 633,437, 640,434, 673,414);  // Observatory
            Block(0.055f, 384,241, 401,202, 419,213, 428,200, 443,181, 447,183, 459,195, 443,213, 430,236, 423,256, 417,290, 396,288, 404,246); // Hydroponics
            Block(0.05f, 538,287, 553,292, 549,305, 534,305);

            // ---- round things and boxes on the roofs: height above the ground, then middle and radius ----
            Disc(0.085f, 358,311, 12); Disc(0.085f, 367,335, 11); Disc(0.08f, 399,331, 8); Disc(0.09f, 452,305, 11); Disc(0.085f, 485,315, 11);
            Block(0.08f, 390,302, 424,302, 424,316, 390,318);
            Disc(0.10f, 603,237, 11); Disc(0.10f, 595,269, 11); Disc(0.095f, 609,257, 5); Disc(0.10f, 638,219, 9);
            Disc(0.10f, 543,175, 11); Disc(0.09f, 536,195, 5.5f);
            Disc(0.085f, 678,233, 5); Disc(0.08f, 694,263, 4); Disc(0.08f, 699,272, 5);
            Disc(0.08f, 611,305, 10); Disc(0.075f, 655,296, 4); Disc(0.09f, 696,302, 11); Disc(0.085f, 697,340, 4);
            Disc(0.075f, 624,334, 5); Disc(0.09f, 531,345, 7); Disc(0.085f, 528,325, 5); Disc(0.085f, 540,319, 4);
            Disc(0.08f, 567,424, 6); Disc(0.075f, 628,392, 4);
            Disc(0.08f, 503,397, 6); Disc(0.085f, 508,414, 9); Disc(0.09f, 468,386, 5);
            Disc(0.09f, 433,425, 9); Disc(0.085f, 424,443, 9);
            Disc(0.11f, 689,427, 11); Disc(0.085f, 671,464, 9); Disc(0.085f, 708,453, 6);
            Disc(0.065f, 543,297, 6); Disc(0.08f, 505,236, 3.5f);
            Block(0.09f, 541,226, 575,230, 574,262, 556,250);

            // ---- travel tubes: the points they run through ----
            Tube(333,97, 436,187); Tube(425,122, 412,126, 472,193); Tube(468,120, 525,217);
            Tube(265,149, 396,213); Tube(316,270, 397,281); Tube(517,115, 529,155);
            Tube(582,37, 579,155); Tube(702,34, 642,162); Tube(845,113, 834,97, 730,171);
            Tube(848,158, 701,236); Tube(863,160, 838,257, 710,281); Tube(838,257, 832,306, 711,304); Tube(878,385, 705,339);
            Tube(690,478, 757,577); Tube(720,455, 754,488); Tube(602,437, 616,522); Tube(511,432, 457,542);
            Tube(485,352, 322,425); Tube(369,358, 382,394); Tube(490,360, 369,434); Tube(361,426, 378,447); Tube(375,443, 343,468);
            Tube(326,453, 394,521);
            Tube(422,258, 538,290); Tube(458,268, 469,243); Tube(487,279, 487,294); Tube(449,241, 466,248);
            Tube(566,195, 569,222); Tube(606,203, 603,218); Tube(663,257, 598,290); Tube(589,327, 612,386); Tube(571,376, 570,393);
            Tube(520,357, 501,375); Tube(454,398, 468,386); Tube(650,402, 660,412);

            // ---- domes and nodes at the ends of the tubes ----
            foreach (var p in new[] { (331, 96), (582, 31), (703, 28), (456, 543), (832, 306), (382, 396), (449, 241) }) Disc(0.04f, p.Item1, p.Item2, 6);
            foreach (var p in new[] { (838, 257), (263, 148), (313, 270), (516, 112), (880, 385), (616, 524), (757, 577), (360, 424) }) Disc(0.032f, p.Item1, p.Item2, 4);

            // ---- launch pads: middle, the far end of the boarding arm, and the block on the tube side ----
            Pad(863,148, 844,114, 843,160);
            Pad(310,436, 281,462, 324,453);
            Pad(458,101, 422,124, 468,118);
            Pad(767,503, 795,476, 751,489);
            Pad(410,541, 440,518, 394,525);
        }

        public static MoonBase Create(Transform parent)
        {
            var b = new MoonBase();
            b.Shapes();
            var template = Resources.Load<Material>("EnsoMaterials/EnsoMoonBase");
            if (template == null) Debug.LogError("[Enso] The moon base's material is missing from Resources.");
            var go = new GameObject("Moonbase Alpha");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = b.BuildMesh();
            go.AddComponent<MeshRenderer>().sharedMaterial = template;

            b.map = new Texture2D(MapSize, MapSize, TextureFormat.R8, false, true)
            {
                name = "Moon Shadows", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            Shader.SetGlobalTexture("_MoonShadow", b.map);
            Shader.SetGlobalVector("_MoonShadowScale", new Vector4(0.5f / MapHalf, MaxHeight, 1f / MapSize, 0));
            return b;
        }

        /// <summary>Top of the base at a spot in the room, meters. 0 where there is only ground.</summary>
        public float HeightAt(float x, float z)
        {
            int i = Mathf.FloorToInt((x / MapHalf + 1) * 0.5f * MapSize), j = Mathf.FloorToInt((z / MapHalf + 1) * 0.5f * MapSize);
            return i < 0 || j < 0 || i >= MapSize || j >= MapSize ? 0 : heights[j * MapSize + i];
        }

        // ---------------- shadows ----------------

        /// <summary>Call every frame with where the main light is, in degrees.</summary>
        public void Light(float bearing, float height)
        {
            if (sweepRow >= MapSize)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(bearing, sweepBearing)) < DegreesBetweenSweeps) return;
                bool first = float.IsNaN(sweepBearing);
                sweepBearing = bearing;
                sweepDir = new Vector2(Mathf.Sin(bearing * Mathf.Deg2Rad), Mathf.Cos(bearing * Mathf.Deg2Rad));
                sweepDrop = Mathf.Tan(height * Mathf.Deg2Rad);
                sweepRow = 0;
                if (first) Sweep(MapSize);
            }
            if (sweepRow < MapSize) Sweep(RowsPerFrame);
            if (sweepRow < MapSize) return;
            for (int i = 0; i < pixels.Length; i++) pixels[i] = (byte)(shadowTop[i] / MaxHeight * 255f + 0.5f);
            map.LoadRawTextureData(pixels);
            map.Apply(false);
        }

        /// <summary>
        /// Works through lines of the map from the light's side to the far side. A point's shadow
        /// reaches as high as whatever stands, or is itself in shadow, one line nearer the light,
        /// less the amount the light comes down over that distance.
        /// </summary>
        void Sweep(int lines)
        {
            bool alongX = Mathf.Abs(sweepDir.x) > Mathf.Abs(sweepDir.y);
            float main = alongX ? sweepDir.x : sweepDir.y, side = (alongX ? sweepDir.y : sweepDir.x) / Mathf.Abs(main);
            float drop = 2 * MapHalf / MapSize / Mathf.Abs(main) * sweepDrop;
            int lineStride = alongX ? 1 : MapSize, stride = alongX ? MapSize : 1;
            for (int end = Mathf.Min(sweepRow + lines, MapSize); sweepRow < end; sweepRow++)
            {
                int line = main > 0 ? MapSize - 1 - sweepRow : sweepRow, nearer = line + (main > 0 ? 1 : -1);
                for (int k = 0; k < MapSize; k++)
                {
                    float top = 0;
                    if (sweepRow > 0)
                    {
                        float at = Mathf.Clamp(k + side, 0, MapSize - 1.001f);
                        int k0 = (int)at, a = nearer * lineStride + k0 * stride, b = a + stride;
                        float ha = heights[a] > shadowTop[a] ? heights[a] : shadowTop[a], hb = heights[b] > shadowTop[b] ? heights[b] : shadowTop[b];
                        top = ha + (hb - ha) * (at - k0) - drop;
                    }
                    shadowTop[line * lineStride + k * stride] = top > 0 ? top : 0;
                }
            }
        }

        // ---------------- building ----------------

        static Vector2 ToRoom(float px, float py) => new Vector2((px - CenterX) / PixelsPerMeter, (CenterY - py) / PixelsPerMeter);

        void Block(float height, params float[] corners)
        {
            var p = new Vector2[corners.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = ToRoom(corners[i * 2], corners[i * 2 + 1]);
            Extrude(p, height * Relief, false);
        }

        void Disc(float height, float x, float y, float radius)
        {
            var p = new Vector2[radius > 8 ? 32 : 16];
            for (int i = 0; i < p.Length; i++)
            {
                float a = i * Mathf.PI * 2 / p.Length;
                p[i] = ToRoom(x + Mathf.Cos(a) * radius, y + Mathf.Sin(a) * radius);
            }
            Extrude(p, height * Relief, true);
        }

        void Tube(params float[] points)
        {
            for (int i = 0; i + 3 < points.Length; i += 2) Beam(TubeHeight, TubeWidth, points[i], points[i + 1], points[i + 2], points[i + 3]);
        }

        /// <summary>A straight bar, reaching half its width past each end so that bent tubes join up.</summary>
        void Beam(float height, float width, float x0, float y0, float x1, float y1)
        {
            float dx = x1 - x0, dy = y1 - y0, scale = width / 2 / Mathf.Sqrt(dx * dx + dy * dy);
            dx *= scale; dy *= scale;
            Block(height, x0 - dx - dy, y0 - dy + dx, x0 - dx + dy, y0 - dy - dx, x1 + dx + dy, y1 + dy - dx, x1 + dx - dy, y1 + dy + dx);
        }

        void Pad(float x, float y, float armX, float armY, float blockX, float blockY)
        {
            Disc(PadHeight, x, y, 17);
            Beam(PadHeight + 0.006f, 5, x - 7, y - 7, x + 7, y + 7);
            Beam(PadHeight + 0.006f, 5, x - 7, y + 7, x + 7, y - 7);
            Beam(0.042f, 11, x + (armX - x) * 0.5f, y + (armY - y) * 0.5f, armX, armY);
            Beam(0.05f, 13, x + (blockX - x) * 0.9f, y + (blockY - y) * 0.9f, blockX, blockY);
        }

        /// <summary>Walls up from the ground and a flat roof, and the same shape on the height map.</summary>
        void Extrude(Vector2[] p, float height, bool round)
        {
            float area = 0;
            Vector2 min = p[0], max = p[0];
            for (int i = 0; i < p.Length; i++)
            {
                area += Cross(p[i], p[(i + 1) % p.Length]);
                min = Vector2.Min(min, p[i]);
                max = Vector2.Max(max, p[i]);
            }
            if (area > 0) System.Array.Reverse(p); // clockwise from above, which Unity draws as the outside

            int roof = verts.Count;
            foreach (var c in p) { verts.Add(new Vector3(c.x, height, c.y)); normals.Add(Vector3.up); }
            FillRoof(p, roof);
            for (int i = 0; i < p.Length; i++)
            {
                Vector2 a = p[i], b = p[(i + 1) % p.Length], along = (b - a).normalized;
                var flat = new Vector3(-along.y, 0, along.x);
                Vector2 middle = (min + max) / 2;
                Vector2 outA = (a - middle).normalized, outB = (b - middle).normalized;
                Vector3 na = round ? new Vector3(outA.x, 0, outA.y) : flat, nb = round ? new Vector3(outB.x, 0, outB.y) : flat;
                int v = verts.Count;
                verts.Add(new Vector3(a.x, 0, a.y)); verts.Add(new Vector3(a.x, height, a.y));
                verts.Add(new Vector3(b.x, height, b.y)); verts.Add(new Vector3(b.x, 0, b.y));
                normals.Add(na); normals.Add(na); normals.Add(nb); normals.Add(nb);
                tris.Add(v); tris.Add(v + 2); tris.Add(v + 1);
                tris.Add(v); tris.Add(v + 3); tris.Add(v + 2);
            }

            const float texel = 2 * MapHalf / MapSize;
            for (int j = Mathf.Max(0, (int)((min.y + MapHalf) / texel)); j < MapSize && (j + 0.5f) * texel - MapHalf <= max.y; j++)
                for (int i = Mathf.Max(0, (int)((min.x + MapHalf) / texel)); i < MapSize && (i + 0.5f) * texel - MapHalf <= max.x; i++)
                    if (heights[j * MapSize + i] < height && Inside(p, new Vector2((i + 0.5f) * texel - MapHalf, (j + 0.5f) * texel - MapHalf)))
                        heights[j * MapSize + i] = height;
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        static bool Inside(Vector2[] p, Vector2 at)
        {
            bool inside = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if (p[i].y > at.y != p[j].y > at.y && at.x < (p[j].x - p[i].x) * (at.y - p[i].y) / (p[j].y - p[i].y) + p[i].x) inside = !inside;
            return inside;
        }

        /// <summary>Cuts a clockwise outline into triangles by snipping off one corner at a time.</summary>
        void FillRoof(Vector2[] p, int first)
        {
            var left = new List<int>();
            for (int i = 0; i < p.Length; i++) left.Add(i);
            while (left.Count > 2)
            {
                int ear = 0;
                for (int i = 0; i < left.Count; i++)
                    if (IsEar(p, left, i)) { ear = i; break; }
                int n = left.Count;
                tris.Add(first + left[(ear + n - 1) % n]); tris.Add(first + left[ear]); tris.Add(first + left[(ear + 1) % n]);
                left.RemoveAt(ear);
            }
        }

        static bool IsEar(Vector2[] p, List<int> left, int i)
        {
            int n = left.Count;
            Vector2 a = p[left[(i + n - 1) % n]], b = p[left[i]], c = p[left[(i + 1) % n]];
            if (Cross(b - a, c - b) >= 0) return false; // turns inward here
            foreach (int k in left)
            {
                Vector2 q = p[k];
                if (q == a || q == b || q == c) continue;
                if (Cross(b - a, q - a) <= 0 && Cross(c - b, q - b) <= 0 && Cross(a - c, q - c) <= 0) return false;
            }
            return true;
        }

        Mesh BuildMesh()
        {
            var mesh = new Mesh { name = "Moonbase Alpha", vertices = verts.ToArray(), normals = normals.ToArray(), triangles = tris.ToArray() };
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
