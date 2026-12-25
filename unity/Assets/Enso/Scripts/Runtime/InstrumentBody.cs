// Enso Soundscapes (Unity port) — the shape of a sound orb: a round metal
// instrument, turned as if on a lathe, with a glass ball in the middle. All six share one mesh.
// EnsoInstrument.shader draws it.
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    public static class InstrumentBody
    {
        /// <summary>The size of the whole instrument and of its core, in meters.</summary>
        public const float Radius = 0.2f, CoreRadius = Radius * Core;
        /// <summary>The middle of the ring of plates, and how far it stands in front of the instrument's middle, in meters.</summary>
        public const float PlateRadius = Radius * 0.72f, PlateFront = Radius * 0.07f;

        // Parts of the radius. Instrument.cginc has the same numbers.
        const float Core = 0.47f, PlateIn = 0.55f, PlateOut = 0.89f;
        const int Sides = 96;
        static Mesh shape;

        public static Material Create(Transform parent)
        {
            if (shape == null) shape = Build();
            var go = new GameObject("Body");
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * Radius;
            go.AddComponent<MeshFilter>().sharedMesh = shape;
            var shader = Resources.Load<Shader>("EnsoInstrument");
            if (shader == null) Debug.LogWarning("[Enso] EnsoInstrument shader not found, so the sound orbs are plain.");
            var mat = shader != null ? new Material(shader) : Ui3D.Unlit(Color.gray);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return mat;
        }

        static Mesh Build()
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var parts = new List<Vector2>();
            var tris = new List<int>();

            // Turns an outline of points (distance from the axis, depth) round the axis. The front is at negative depth.
            void Turn(int part, params Vector2[] line)
            {
                int first = verts.Count, n = line.Length;
                for (int k = 0; k < n; k++)
                {
                    Vector2 along = (line[Mathf.Min(k + 1, n - 1)] - line[Mathf.Max(k - 1, 0)]).normalized;
                    for (int i = 0; i <= Sides; i++)
                    {
                        float a = i * 2 * Mathf.PI / Sides, x = Mathf.Sin(a), y = Mathf.Cos(a);
                        verts.Add(new Vector3(x * line[k].x, y * line[k].x, line[k].y));
                        normals.Add(new Vector3(x * along.y, y * along.y, -along.x));
                        parts.Add(new Vector2(part, 0));
                    }
                }
                for (int k = 0; k + 1 < n; k++)
                    for (int i = 0; i < Sides; i++)
                    {
                        int v = first + k * (Sides + 1) + i, w = v + Sides + 1;
                        tris.AddRange(new[] { v, w, w + 1, v, w + 1, v + 1 });
                    }
            }

            // A rounded ridge from one point to the next, bulging toward the front.
            Vector2[] Ridge(float r0, float z0, float r1, float z1, float height)
            {
                var line = new Vector2[9];
                for (int k = 0; k < 9; k++)
                {
                    float t = k / 8f, a = Mathf.PI * t;
                    line[k] = new Vector2(Mathf.Lerp(r0, r1, 0.5f - 0.5f * Mathf.Cos(a)), Mathf.Lerp(z0, z1, t) - Mathf.Sin(a) * height);
                }
                return line;
            }

            var ball = new Vector2[17];
            for (int k = 0; k < 17; k++)
            {
                float a = k * Mathf.PI / 32;
                ball[k] = new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * Core;
            }
            Turn(0, ball);
            Turn(1, Ridge(Core - 0.01f, 0f, PlateIn, -0.03f, 0.09f));
            Turn(2, new Vector2(PlateIn, -0.03f), new Vector2((PlateIn + PlateOut) / 2, -0.05f), new Vector2(PlateOut, -0.09f));
            Turn(1, Ridge(PlateOut, -0.09f, 0.975f, -0.06f, 0.06f));
            Turn(3, new Vector2(0.975f, -0.06f), new Vector2(0.995f, -0.045f), new Vector2(1f, 0f), new Vector2(0.995f, 0.045f), new Vector2(0.97f, 0.07f));
            Turn(4, new Vector2(0.97f, 0.07f), new Vector2(0.8f, 0.12f), new Vector2(0.5f, 0.17f), new Vector2(0.2f, 0.19f), new Vector2(0f, 0.195f));

            var mesh = new Mesh { name = "Instrument" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, parts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
