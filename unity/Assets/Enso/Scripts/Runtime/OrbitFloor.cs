// Enso Soundscapes (Unity port) — the web version's "Loop orbits" view, laid
// out on the floor. Each instrument has a ring and a planet in its color. One
// lap is one loop of that instrument. When its planet reaches the start line
// (straight ahead), the instrument rolls its dice: a wide colored ripple means
// it plays, a small gray one means it rests until the next lap. Bigger planets
// are more likely to play. Muted instruments keep a faint ring but no planet.
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class OrbitFloor : MonoBehaviour
    {
        /// <summary>Height above the floor, meters: enough to stay clear of the floor and its grid.</summary>
        const float Height = 0.02f;
        const float InnerRadius = 0.8f;
        const float TrailDegrees = 20f;
        const float RippleSeconds = 3f, RestSeconds = 1.4f;
        static readonly Color RestColor = new Color(0.56f, 0.57f, 0.56f);

        sealed class Orbit
        {
            public VoiceState Voice;
            public Color Color;
            public float Radius;
            public Transform Arm, Planet, Ripple; // the arm turns around the center, carrying the planet and its trail
            public Material RingMat, PlanetMat, RippleMat;
            public int Passes, Rests;
            public float Pulse, RippleAge = float.MaxValue;
            public bool RippleIsRest;
        }

        readonly List<Orbit> orbits = new List<Orbit>();
        readonly List<Mesh> meshes = new List<Mesh>();
        Conductor conductor;

        /// <summary>Rings are spread evenly from near your feet out to outerRadius (meters).</summary>
        public static OrbitFloor Create(Transform parent, Conductor conductor, float outerRadius)
        {
            var go = new GameObject("Orbit Floor");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0, Height, 0);
            var floor = go.AddComponent<OrbitFloor>();
            floor.Build(conductor, Mathf.Max(InnerRadius + 0.5f, outerRadius));
            return floor;
        }

        void Build(Conductor c, float outerRadius)
        {
            conductor = c;
            var voices = EnsoData.Voices;
            var rippleMesh = Arc(0.94f, 1f, 0, 360, 48, 1, 1);
            var glowMesh = Arc(0, 1f, 0, 360, 24, 1, 1, 0);

            var startLine = Flat("Start Line", transform, Arc(InnerRadius - 0.1f, outerRadius + 0.1f, -0.3f, 0.3f, 1, 1, 1),
                Ui3D.Transparent(new Color(1, 1, 1, 0.3f)), 0);
            startLine.localPosition = Vector3.zero;

            for (int i = 0; i < voices.Length; i++)
            {
                var def = voices[i];
                var o = new Orbit
                {
                    Voice = conductor.Prob.Voice(def.Id),
                    Color = VoiceOrb.Hues.TryGetValue(def.Hue, out var col) ? col : Color.white,
                    Radius = Mathf.Lerp(InnerRadius, outerRadius, i / (float)(voices.Length - 1))
                };
                o.Passes = o.Voice.PassCount;
                o.Rests = o.Voice.RestCount;

                o.RingMat = Ui3D.Transparent(o.Color);
                Flat(def.Name + " Ring", transform, Arc(o.Radius - 0.004f, o.Radius + 0.004f, 0, 360, 96, 1, 1), o.RingMat, 0);

                o.Arm = new GameObject(def.Name + " Orbit").transform;
                o.Arm.SetParent(transform, false);
                Flat("Trail", o.Arm, Arc(o.Radius - 0.01f, o.Radius + 0.01f, -TrailDegrees, 0, 16, 0, 1),
                    Ui3D.Transparent(WithAlpha(o.Color, 0.6f)), 1);
                var glow = Flat("Glow", o.Arm, glowMesh, Ui3D.Transparent(WithAlpha(o.Color, 0.45f)), 1);
                glow.localPosition = new Vector3(0, 0, o.Radius);
                glow.localScale = Vector3.one * 0.12f;

                var planet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                planet.name = "Planet";
                Destroy(planet.GetComponent<Collider>()); // never in the way of the controller rays
                planet.transform.SetParent(o.Arm, false);
                o.PlanetMat = Ui3D.Unlit(o.Color);
                planet.GetComponent<MeshRenderer>().sharedMaterial = o.PlanetMat;
                o.Planet = planet.transform;

                o.RippleMat = Ui3D.Transparent(o.Color);
                o.Ripple = Flat(def.Name + " Ripple", transform, rippleMesh, o.RippleMat, 2);
                o.Ripple.gameObject.SetActive(false);

                orbits.Add(o);
            }
            conductor.Prob.NotePlayed += OnNote;
        }

        void OnDestroy()
        {
            if (conductor != null) conductor.Prob.NotePlayed -= OnNote;
            foreach (var m in meshes) Destroy(m);
        }

        void OnNote(string voiceId, int midi)
        {
            foreach (var o in orbits)
                if (o.Voice.Id == voiceId) o.Pulse = 1f;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            foreach (var o in orbits)
            {
                var v = o.Voice;
                bool muted = v.Muted || v.UserMuted;
                Ui3D.SetColor(o.RingMat, muted ? new Color(0.5f, 0.5f, 0.5f, 0.08f) : WithAlpha(o.Color, 0.28f));
                if (o.Arm.gameObject.activeSelf == muted) o.Arm.gameObject.SetActive(!muted);

                // Phase runs 0 to 1 over a lap; 0 is straight ahead, clockwise seen from above.
                var turn = Quaternion.Euler(0, v.Phase * 360f, 0);
                o.Arm.localRotation = turn;

                o.Pulse = Mathf.MoveTowards(o.Pulse, 0, dt * 1.5f);
                float size = (0.05f + 0.06f * v.Prob) * (1f + 0.3f * o.Pulse);
                o.Planet.localScale = Vector3.one * size;
                o.Planet.localPosition = new Vector3(0, size * 0.5f, o.Radius); // resting on its ring
                Ui3D.SetColor(o.PlanetMat, Color.Lerp(o.Color, Color.white, o.Pulse * 0.6f));

                if (v.PassCount != o.Passes) StartRipple(o, turn, false);
                else if (v.RestCount != o.Rests) StartRipple(o, turn, true);
                o.Passes = v.PassCount;
                o.Rests = v.RestCount;
                UpdateRipple(o, dt);
            }
        }

        static void StartRipple(Orbit o, Quaternion turn, bool rest)
        {
            o.RippleAge = 0;
            o.RippleIsRest = rest;
            o.Ripple.localPosition = turn * new Vector3(0, 0, o.Radius);
            o.Ripple.gameObject.SetActive(true);
        }

        static void UpdateRipple(Orbit o, float dt)
        {
            if (!o.Ripple.gameObject.activeSelf) return;
            o.RippleAge += dt;
            float t = o.RippleAge / (o.RippleIsRest ? RestSeconds : RippleSeconds);
            if (t >= 1f) { o.Ripple.gameObject.SetActive(false); return; }
            float ease = 1f - (1f - t) * (1f - t);
            o.Ripple.localScale = Vector3.one * (o.RippleIsRest ? Mathf.Lerp(0.05f, 0.11f, ease) : Mathf.Lerp(0.06f, 0.4f, ease));
            Ui3D.SetColor(o.RippleMat, WithAlpha(o.RippleIsRest ? RestColor : o.Color, (o.RippleIsRest ? 0.45f : 0.8f) * (1f - t)));
        }

        static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        static Transform Flat(string name, Transform parent, Mesh mesh, Material mat, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = order; // these all lie in one plane, so fix who is drawn on top
            return go.transform;
        }

        /// <summary>
        /// A flat band around the center, facing up. Angles are clockwise from straight ahead, in degrees.
        /// Opacity runs from alphaStart to alphaEnd along the band, times outerAlpha at its outer edge.
        /// </summary>
        Mesh Arc(float inner, float outer, float fromDeg, float toDeg, int segments, float alphaStart, float alphaEnd, float outerAlpha = 1f)
        {
            var verts = new Vector3[(segments + 1) * 2];
            var colors = new Color[verts.Length];
            var tris = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float a = Mathf.Lerp(fromDeg, toDeg, t) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                float alpha = Mathf.Lerp(alphaStart, alphaEnd, t);
                verts[i * 2] = dir * inner;
                verts[i * 2 + 1] = dir * outer;
                colors[i * 2] = new Color(1, 1, 1, alpha);
                colors[i * 2 + 1] = new Color(1, 1, 1, alpha * outerAlpha);
                if (i == segments) break;
                int v = i * 2, k = i * 6;
                tris[k] = v; tris[k + 1] = v + 1; tris[k + 2] = v + 3;
                tris[k + 3] = v; tris[k + 4] = v + 3; tris[k + 5] = v + 2;
            }
            var mesh = new Mesh { name = "Orbit Arc", vertices = verts, colors = colors, triangles = tris };
            mesh.RecalculateBounds();
            meshes.Add(mesh);
            return mesh;
        }
    }
}
