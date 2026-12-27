// Enso Soundscapes (Unity port) — what marks the place where planets get their turn: a
// faint sun in the middle of the rings, Planet X beyond the last ring, and beams of
// orange energy that crackle from one to the other, and wrap Planet X in a halo. All of it is
// level with the rings, and moves up and down with them. How the beams move is in EnergyBeams.cs,
// and what they do at the end of a track is in OmegaShow.cs. Near your head the sun and the
// energy make way for a plain white line (see HeadBubble.cs).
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
        const float SunRadius = 0.495f;
        const float PlanetRadius = 0.225f;
        const float HaloRadius = PlanetRadius * 4f / 3f;
        const float PlanetPlace = OrbitModel.OuterRadius + 1.1f; // its middle: clear of the belts on the last ring
        const float LineStart = SunRadius, LineEnd = PlanetPlace - HaloRadius;
        const float TurnSpeed = 1f;          // degrees per second, so once round in 6 minutes
        const float FirstView = 81f;         // the longitude on Dione that faces the sun at the start: where most chasms meet

        readonly Transform rings, planet;
        readonly Material sunMat, planetMat, haloMat;
        readonly EnergyBeams beams;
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

            haloMat = Load("EnsoGasBall");
            if (haloMat != null)
            {
                haloMat.SetFloat("_Radius", HaloRadius);
                haloMat.SetFloat("_Cells", 3f);
                haloMat.SetFloat("_Pace", 1.1f);
                haloMat.SetFloat("_Flow", 0.35f);
                haloMat.SetFloat("_Gas", 0.012f);
                haloMat.SetFloat("_Mottle", 0.17f);
                haloMat.SetFloat("_Arrive", 0.05f);
                haloMat.SetColor("_Color", new Color(1f, 0.42f, 0.06f));
                var halo = Shape(rings, "Halo", ball, haloMat, 4);
                halo.localScale = Vector3.one * (HaloRadius * 1.02f);
                halo.localPosition = along * PlanetPlace;
            }

            var lines = Load("EnsoEnergy");
            var circles = EnergyBeams.CirclesMesh();
            owned.Add(circles);
            beams = new EnergyBeams(lines, circles, along, along * PlanetPlace, HaloRadius);
            var circleMat = Load("EnsoBeamEnd");
            if (circleMat != null)
            {
                Shape(rings, "Beam Ends", circles, circleMat, 4);
                circles.bounds = new Bounds(along * PlanetPlace, Vector3.one * (HaloRadius * 2.2f)); // they stay on the halo
            }
            if (lines == null) return;
            var beamMesh = EnergyBeams.LinesMesh();
            owned.Add(beamMesh);
            // The shader puts the beams in place, so Unity has to be told where that is.
            var room = new Bounds(Vector3.zero, Vector3.one * (SunRadius * 2f + 0.5f));
            room.Encapsulate(new Bounds(along * PlanetPlace, Vector3.one * (HaloRadius * 2f + 0.5f)));
            beamMesh.bounds = room;
            lines.SetVector("_Along", along);
            lines.SetVector("_Sizes", new Vector4(SunRadius, HaloRadius, PlanetPlace, 0));
            Shape(rings, "Energy", beamMesh, lines, 0);
            var white = Load("EnsoEnergy");
            white.SetFloat("_White", 1f);
            white.SetColor("_Color", new Color(1, 1, 1, 0.35f));
            Shape(rings, "White Line", WhiteLineMesh(), white, 0);
        }

        /// <summary>Call every frame, once the rings are at their height. secondsLeft: until the music changes over to the next track, or null when it isn't going to.</summary>
        public void Show(float dt, float? secondsLeft)
        {
            HeadBubble.Follow();
            float clock = Time.time;
            Vector3 toSun = rings.TransformDirection(-along);
            ShowBall(sunMat, rings.position, SunRadius, clock, toSun);
            ShowBall(haloMat, rings.TransformPoint(along * PlanetPlace), HaloRadius, clock, toSun);
            beams.Tick(dt, secondsLeft);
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
