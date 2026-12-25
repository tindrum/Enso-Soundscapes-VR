// Enso Soundscapes (Unity port) — breaks a planet along the seams of its cell
// pattern. The pattern exists only in the shader, so this works out the same
// cells again, for the moment the planet breaks, and cuts a sphere along them.
// That happens once per burst; EnsoShards.shader then moves and burns the pieces.
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    /// <summary>A sphere of radius 1 cut into cells.</summary>
    public sealed class ShardCutter
    {
        // These must match OrbSurface.cginc.
        const float Cells = 1.7f;
        static float Offset(float seed) => 20f + seed * 7f;

        /// <summary>Results, per corner: its place, its piece's middle and random number, and its piece's twirl.</summary>
        public readonly List<Vector3> Corners = new List<Vector3>();
        public readonly List<Vector4> Middles = new List<Vector4>(), Axes = new List<Vector4>();
        public readonly List<int> Triangles = new List<int>();
        public int Pieces { get; private set; }

        readonly List<int> owners = new List<int>();     // the cell each corner belongs to
        readonly List<Vector3> centers = new List<Vector3>(); // of the cells near the surface, from the planet's middle
        readonly List<Vector4> sums = new List<Vector4>();
        readonly List<Vector3> polygon = new List<Vector3>(), clipped = new List<Vector3>();
        readonly List<int> near = new List<int>();
        float[] distances = new float[256];

        static float Frac(float x) => x - Mathf.Floor(x);

        static Vector3 Hash3(Vector3 p)
        {
            float x = Frac(p.x * 0.1031f), y = Frac(p.y * 0.1030f), z = Frac(p.z * 0.0973f);
            float d = x * (y + 33.33f) + y * (x + 33.33f) + z * (z + 33.33f);
            x += d; y += d; z += d;
            return new Vector3(Frac((x + y) * z), Frac((x + x) * y), Frac((y + x) * x));
        }

        void FindCells(float seed, float time)
        {
            centers.Clear();
            float offset = Offset(seed), first = Mathf.Floor(offset - Cells) - 1, last = Mathf.Floor(offset + Cells) + 1;
            for (float x = first; x <= last; x++)
                for (float y = first; y <= last; y++)
                    for (float z = first; z <= last; z++)
                    {
                        Vector3 h = Hash3(new Vector3(x, y, z));
                        var c = new Vector3(
                            x + 0.5f + 0.4f * Mathf.Sin(h.x * 6.2832f + time * (0.15f + 0.25f * h.y)) - offset,
                            y + 0.5f + 0.4f * Mathf.Sin(h.y * 6.2832f + time * (0.15f + 0.25f * h.z)) - offset,
                            z + 0.5f + 0.4f * Mathf.Sin(h.z * 6.2832f + time * (0.15f + 0.25f * h.x)) - offset);
                        float fromSurface = Mathf.Abs(Mathf.Sqrt(Vector3.Dot(c, c)) - Cells);
                        if (fromSurface < 1.3f) centers.Add(c * (1f / Cells));
                    }
        }

        public void Cut(Vector3[] sphere, float seed, float time)
        {
            Corners.Clear(); Middles.Clear(); Axes.Clear(); Triangles.Clear(); owners.Clear(); sums.Clear();
            FindCells(seed, time);
            if (distances.Length < centers.Count) distances = new float[centers.Count * 2];
            for (int i = 0; i < centers.Count; i++) sums.Add(default);

            for (int t = 0; t < sphere.Length; t += 3)
            {
                Vector3 a = sphere[t], b = sphere[t + 1], c = sphere[t + 2], mid = (a + b + c) * (1f / 3f);
                float size = Mathf.Sqrt(Mathf.Max((a - mid).sqrMagnitude, (b - mid).sqrMagnitude, (c - mid).sqrMagnitude));
                float nearest = float.MaxValue;
                for (int i = 0; i < centers.Count; i++)
                {
                    distances[i] = Mathf.Sqrt((centers[i] - mid).sqrMagnitude);
                    nearest = Mathf.Min(nearest, distances[i]);
                }
                near.Clear(); // only these can own a part of this triangle
                for (int i = 0; i < centers.Count; i++) if (distances[i] <= nearest + 2 * size) near.Add(i);
                foreach (int cell in near)
                {
                    polygon.Clear();
                    polygon.Add(a); polygon.Add(b); polygon.Add(c);
                    foreach (int other in near)
                        if (other != cell && polygon.Count > 0) KeepNearer(centers[cell], centers[other]);
                    if (polygon.Count >= 3) AddPolygon(cell);
                }
            }
            Finish(seed);
        }

        /// <summary>Cuts off the part of the polygon that is nearer to the other cell.</summary>
        void KeepNearer(Vector3 mine, Vector3 other)
        {
            Vector3 toward = other - mine;
            float limit = (Vector3.Dot(other, other) - Vector3.Dot(mine, mine)) * 0.5f;
            int kept = 0;
            foreach (var p in polygon) if (Vector3.Dot(p, toward) <= limit) kept++;
            if (kept == polygon.Count) return;
            if (kept == 0) { polygon.Clear(); return; }
            clipped.Clear();
            for (int i = 0; i < polygon.Count; i++)
            {
                Vector3 p = polygon[i], q = polygon[(i + 1) % polygon.Count];
                float dp = Vector3.Dot(p, toward) - limit, dq = Vector3.Dot(q, toward) - limit;
                if (dp <= 0) clipped.Add(p);
                if (dp <= 0 != dq <= 0) clipped.Add(p + (q - p) * (dp / (dp - dq)));
            }
            polygon.Clear();
            polygon.AddRange(clipped);
        }

        void AddPolygon(int cell)
        {
            int first = Corners.Count;
            var sum = sums[cell];
            foreach (var p in polygon)
            {
                Vector3 on = p * (1f / Mathf.Sqrt(p.sqrMagnitude));
                Corners.Add(on);
                owners.Add(cell);
                sum = new Vector4(sum.x + on.x, sum.y + on.y, sum.z + on.z, sum.w + 1);
            }
            sums[cell] = sum;
            for (int i = 2; i < polygon.Count; i++) { Triangles.Add(first); Triangles.Add(first + i - 1); Triangles.Add(first + i); }
        }

        /// <summary>Gives every piece its middle, a random number and a slow twirl.</summary>
        void Finish(float seed)
        {
            Pieces = 0;
            foreach (var s in sums) if (s.w > 0) Pieces++;
            foreach (int cell in owners)
            {
                Vector4 s = sums[cell];
                Vector3 r = Hash3(new Vector3(cell + 3, seed + 11, 5));
                float up = r.x * 2 - 1, around = r.y * 2 * Mathf.PI, flat = Mathf.Sqrt(1 - up * up);
                Middles.Add(new Vector4(s.x / s.w, s.y / s.w, s.z / s.w, r.z));
                Axes.Add(new Vector4(Mathf.Cos(around) * flat, up, Mathf.Sin(around) * flat, 0.5f + 1.2f * r.y));
            }
        }

        /// <summary>A ball of 320 triangles, as a plain list of corners.</summary>
        public static Vector3[] Sphere()
        {
            float g = (1 + Mathf.Sqrt(5)) / 2;
            var c = new[]
            {
                new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0),
                new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g),
                new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1)
            };
            int[] faces =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            Vector3 Out(Vector3 p) => p * (1f / Mathf.Sqrt(p.sqrMagnitude));
            var corners = new List<Vector3>();
            foreach (int f in faces) corners.Add(Out(c[f]));
            for (int level = 0; level < 2; level++)
            {
                var finer = new List<Vector3>();
                for (int i = 0; i < corners.Count; i += 3)
                {
                    Vector3 p = corners[i], q = corners[i + 1], r = corners[i + 2], pq = Out(p + q), qr = Out(q + r), rp = Out(r + p);
                    finer.AddRange(new[] { p, pq, rp, pq, q, qr, rp, qr, r, pq, qr, rp });
                }
                corners = finer;
            }
            return corners.ToArray();
        }
    }

    /// <summary>The pieces of the planet that last broke on one ring.</summary>
    public sealed class PlanetShatter
    {
        static readonly ShardCutter cutter = new ShardCutter();
        static Vector3[] sphere;

        readonly Transform shape;
        readonly MeshRenderer renderer;
        readonly Material mat;
        readonly Mesh mesh;
        Color color;
        bool broken;

        /// <summary>None if the shader is missing; the planets then just flash and vanish.</summary>
        public static PlanetShatter[] CreateAll(Transform parent, int count)
        {
            var shader = Resources.Load<Shader>("EnsoShards");
            if (shader == null) Debug.LogWarning("[Enso] EnsoShards shader not found, so the planets won't shatter.");
            var all = new PlanetShatter[shader == null ? 0 : count];
            for (int i = 0; i < all.Length; i++) all[i] = new PlanetShatter(parent, shader);
            return all;
        }

        PlanetShatter(Transform parent, Shader shader)
        {
            if (sphere == null) sphere = ShardCutter.Sphere();
            var go = new GameObject("Shards");
            shape = go.transform;
            shape.SetParent(parent, false);
            mesh = new Mesh { name = "Shards" };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            mat = new Material(shader);
            renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = 1; // like the planets: over the ring, and before the glow
            renderer.enabled = false;
        }

        public void Dispose() { Object.Destroy(mesh); Object.Destroy(mat); }

        public void Break(float seed, Color planetColor, float bright, float size, Quaternion turned, bool burns)
        {
            float now = Time.timeSinceLevelLoad; // the shaders' own clock
            cutter.Cut(sphere, seed, now);
            mesh.Clear();
            mesh.SetVertices(cutter.Corners);
            mesh.SetUVs(0, cutter.Middles);
            mesh.SetUVs(1, cutter.Axes);
            mesh.SetTriangles(cutter.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 7f); // room for the pieces to fly
            color = planetColor;
            broken = true;
            shape.localScale = Vector3.one * (size / 2);
            shape.localRotation = turned;
            mat.SetFloat("_Seed", seed);
            mat.SetFloat("_Bright", bright);
            mat.SetFloat("_BrokeAt", now);
            mat.SetFloat("_Fire", burns ? 1 : 0);
        }

        public void Show(Vector3 at, float age, float seconds, float alpha)
        {
            if (!broken) return;
            if (!renderer.enabled) renderer.enabled = true;
            shape.localPosition = at;
            color.a = alpha;
            mat.SetColor("_Color", color);
            mat.SetFloat("_Age", age);
            mat.SetFloat("_Seconds", seconds);
        }

        public void Hide() { broken = false; if (renderer.enabled) renderer.enabled = false; }
    }
}
