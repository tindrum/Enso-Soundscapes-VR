// Enso Soundscapes (Unity port) — what marks the place where planets get their turn: a
// faint sun in the middle of the rings, Planet X beyond the last ring, and a line of
// orange energy that crackles from one to the other, and wraps Planet X in a shroud. All three are level with the rings
// and move up and down with them. Near your head the sun and the energy make way for a
// plain white line (see HeadBubble.cs).
//
// Planet X is Saturn's moon Dione, with glowing fissures along its real chasms.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Enso.UnityApp
{
    public sealed class SunAndPlanetX
    {
        // Distances in meters.
        const float SunRadius = 0.45f;
        const float PlanetRadius = 0.45f;
        const float ShroudRadius = PlanetRadius * 4f / 3f;
        const float PlanetPlace = OrbitModel.OuterRadius + 1.45f; // its middle. The old white line ended 0.4 m past the last ring
        const float LineStart = SunRadius, LineEnd = PlanetPlace - ShroudRadius;
        const float TurnSpeed = 1f;          // degrees per second, so once round in 6 minutes
        const float FirstView = 81f;         // the longitude on Dione that faces the sun at the start: where most chasms meet
        const int Bolts = 4;
        const float Corner = 0.04f;          // between the corners of a bolt
        const float Spread = 0.42f, SpreadFrom = 0.9f; // the thinner bolts part ways before they reach the shroud

        readonly Transform rings, planet;
        readonly Material sunMat, planetMat, shroudMat, energyMat;
        readonly Vector3 along = OrbitModel.PointAt(OrbitModel.StartAngle, 1f);
        readonly List<Object> owned = new List<Object>();
        float turned;

        public SunAndPlanetX(Transform rings)
        {
            this.rings = rings;
            var ball = BallMesh();
            sunMat = Load("EnsoGasBall");
            if (sunMat != null)
            {
                sunMat.SetFloat("_Radius", SunRadius);
                sunMat.SetFloat("_Cells", 1.6f); // large, and in no hurry
                sunMat.SetFloat("_Pace", 0.12f);
                // The shader draws the exact ball inside this slightly larger one. Drawn after the planets and
                // their belts, so that those behind it are seen through it.
                Shape(rings, "Sun", ball, sunMat, 4).localScale = Vector3.one * (SunRadius * 1.02f);
            }

            planetMat = Load("EnsoPlanetX");
            if (planetMat != null)
            {
                var picture = Resources.Load<Texture2D>("EnsoPlanetX/planet-x");
                if (picture != null) planetMat.SetTexture("_Surface", picture);
                else Debug.LogWarning("[Enso] planet-x.png is missing from Resources/EnsoPlanetX.");
                planet = Shape(rings, "Planet X", ball, planetMat, 0);
                planet.localScale = Vector3.one * PlanetRadius;
                planet.localPosition = along * PlanetPlace;
            }

            shroudMat = Load("EnsoGasBall");
            if (shroudMat != null)
            {
                shroudMat.SetFloat("_Radius", ShroudRadius);
                shroudMat.SetFloat("_Cells", 4.5f);
                shroudMat.SetFloat("_Pace", 1.1f);
                shroudMat.SetFloat("_Flow", 0.35f);
                shroudMat.SetFloat("_Gas", 0.012f);
                shroudMat.SetFloat("_Mottle", 0.17f);
                shroudMat.SetFloat("_Arrive", 0.18f);
                shroudMat.SetColor("_Color", new Color(1f, 0.42f, 0.06f));
                var shroud = Shape(rings, "Shroud", ball, shroudMat, 4);
                shroud.localScale = Vector3.one * (ShroudRadius * 1.02f);
                shroud.localPosition = along * PlanetPlace;
            }

            energyMat = Load("EnsoEnergy");
            if (energyMat == null) return;
            energyMat.SetVector("_Along", along);
            Shape(rings, "Energy", EnergyMesh(), energyMat, 0);
            var white = Load("EnsoEnergy");
            white.SetFloat("_White", 1f);
            white.SetColor("_Color", new Color(1, 1, 1, 0.35f));
            Shape(rings, "White Line", WhiteLineMesh(), white, 0);
        }

        /// <summary>Call every frame, once the rings are at their height.</summary>
        public void Show(float dt)
        {
            HeadBubble.Follow();
            float clock = Time.time;
            Vector3 toSun = rings.TransformDirection(-along);
            ShowBall(sunMat, rings.position, SunRadius, clock, toSun);
            ShowBall(shroudMat, rings.TransformPoint(along * PlanetPlace), ShroudRadius, clock, toSun);
            if (energyMat != null) energyMat.SetFloat("_Clock", clock);
            if (planet == null) return;
            turned = Mathf.Repeat(turned + TurnSpeed * dt, 360f);
            planet.localRotation = Quaternion.Euler(0, OrbitModel.StartAngle + FirstView - turned, 0);
            planetMat.SetFloat("_Clock", clock);
            planetMat.SetVector("_ToSun", toSun);
        }

        static void ShowBall(Material mat, Vector3 middle, float radius, float clock, Vector3 toSun)
        {
            if (mat == null) return;
            bool inside = Vector3.Distance(EnsoRig.HeadPosition, middle) < radius + 0.15f; // with room for the eyes
            mat.SetFloat("_Cull", (float)(inside ? CullMode.Front : CullMode.Back));
            mat.SetFloat("_Clock", clock);
            mat.SetVector("_ToSun", toSun);
        }

        public void Dispose()
        {
            foreach (var o in owned) Object.Destroy(o);
        }

        Material Load(string name)
        {
            var shader = Resources.Load<Shader>(name);
            if (shader == null) { Debug.LogWarning("[Enso] " + name + " shader not found, so part of the sun and Planet X won't show."); return null; }
            var mat = new Material(shader);
            owned.Add(mat);
            return mat;
        }

        static Transform Shape(Transform parent, string name, Mesh mesh, Material mat, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = order;
            return go.transform;
        }

        Mesh Finish(string name, Vector3[] verts, int[] tris)
        {
            var m = new Mesh { name = name, vertices = verts, triangles = tris };
            owned.Add(m);
            return m;
        }

        /// <summary>A ball of radius 1 with a world map around it. Longitude 0 faces backward (-Z), and east is to its right.</summary>
        Mesh BallMesh()
        {
            const int around = 72, up = 36;
            var verts = new Vector3[(around + 1) * (up + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new int[around * up * 6];
            for (int y = 0, i = 0, k = 0; y <= up; y++)
                for (int x = 0; x <= around; x++, i++)
                {
                    uvs[i] = new Vector2((float)x / around, (float)y / up);
                    float lon = (uvs[i].x - 0.5f) * 2f * Mathf.PI, lat = (uvs[i].y - 0.5f) * Mathf.PI;
                    verts[i] = new Vector3(Mathf.Sin(lon) * Mathf.Cos(lat), Mathf.Sin(lat), -Mathf.Cos(lon) * Mathf.Cos(lat));
                    if (x == around || y == up) continue;
                    int above = i + around + 1;
                    tris[k++] = i; tris[k++] = above; tris[k++] = above + 1;
                    tris[k++] = i; tris[k++] = above + 1; tris[k++] = i + 1;
                }
            var m = Finish("Ball", verts, tris);
            m.normals = verts;
            m.uv = uvs;
            m.RecalculateBounds();
            return m;
        }

        /// <summary>The bolts as flat ribbons. The shader gives them their width and makes them stray.</summary>
        Mesh EnergyMesh()
        {
            int steps = Mathf.CeilToInt((LineEnd - LineStart) / Corner);
            var verts = new Vector3[Bolts * (steps + 1) * 2];
            var bolts = new List<Vector4>(verts.Length);
            var tris = new int[Bolts * steps * 6];
            var side = new Vector3(along.z, 0, -along.x);
            for (int b = 0, i = 0, k = 0; b < Bolts; b++)
            {
                // The first goes straight across. The others land around it.
                float turn = b * 2f * Mathf.PI / (Bolts - 1) + 0.5f;
                Vector3 off = b == 0 ? Vector3.zero : (Vector3.up * Mathf.Sin(turn) + side * Mathf.Cos(turn)) * Spread;
                float reach = PlanetPlace - Mathf.Sqrt(ShroudRadius * ShroudRadius - off.sqrMagnitude); // the shroud there
                for (int s = 0; s <= steps; s++)
                {
                    float t = (float)s / steps, far = Mathf.Lerp(LineStart, reach, t);
                    float part = Mathf.Clamp01((t - SpreadFrom) / (1f - SpreadFrom));
                    float free = Mathf.Clamp01(Mathf.Min(t, 1f - t) * 20f); // held at both ends
                    for (int e = -1; e <= 1; e += 2)
                    {
                        verts[i++] = along * far + off * (part * part);
                        bolts.Add(new Vector4(far, e, b, free));
                    }
                    if (s == steps) break;
                    int v = i - 2;
                    tris[k++] = v; tris[k++] = v + 1; tris[k++] = v + 3;
                    tris[k++] = v; tris[k++] = v + 3; tris[k++] = v + 2;
                }
            }
            var m = Finish("Energy", verts, tris);
            m.SetUVs(0, bolts);
            m.RecalculateBounds();
            var room = m.bounds;
            room.Expand(0.4f); // for straying, which Unity can't know about
            m.bounds = room;
            return m;
        }

        /// <summary>A level ribbon. It only ever shows close to you, so it is as thin all along.</summary>
        Mesh WhiteLineMesh()
        {
            var half = new Vector3(along.z, 0, -along.x) * 0.004f;
            var m = Finish("White Line", new[]
            {
                along * LineStart - half, along * LineStart + half, along * LineEnd - half, along * LineEnd + half
            }, new[] { 0, 2, 3, 0, 3, 1 });
            m.RecalculateBounds();
            return m;
        }
    }
}
