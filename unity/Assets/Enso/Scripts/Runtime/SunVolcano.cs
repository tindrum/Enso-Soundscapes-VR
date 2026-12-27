// Enso Soundscapes (Unity port) — volcanoes on the sun. Pull the trigger on the sun, and one
// erupts at the same longitude but on the other half, north or south, so that it doesn't
// shoot at you. The mountain is Daniel's function: a Gaussian that grows, minus a narrower one that
// opens a crater in it:
//
//   z(x, y, t) = H(t) * exp(-(x² + y²) / σm²)  -  C(t) * exp(-(x² + y²) / σc²)
//
// Height() and Crater() below are H and C, and everything to play with is at the top. EnsoVolcano.shader bends
// the surface by the function, EnsoFireball.shader draws what flies out, and EnsoSmoke.shader the trail it leaves.
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class SunVolcano : MonoBehaviour, IPointerTarget, IBackdrop
    {
        // ================= things to play with (meters and seconds) =================
        const float MountainHeight = 0.26f, MountainWidth = 0.19f; // the most that H gets to, and σm
        const float CraterDepth = 0.17f, CraterWidth = 0.075f;     // the same for C and σc
        const float RiseSeconds = 1.8f;                            // the mountain grows
        const float CraterAt = 1.1f, CraterSeconds = 1.1f;         // its top falls in
        const float FireAt = 1.9f, FireSeconds = 5.5f;             // the fireball leaves, and has burned out
        const float SinkAt = 5f, SinkSeconds = 3.5f;               // all of it melts back into the sun
        const float FireReach = 4.4f, FireSlowing = 2.6f;          // how far the fireball gets, and how much it slows down on the way
        const float FireSize = 0.11f, FireLeft = 0.25f;            // its radius, and the part that is left at the end: it burns away as it flies
        const float SmokeSeconds = 5f;                             // how long each puff of its smoke takes to widen and thin out to nothing. They stay where they are
        const float LeastLatitude = 30f;                           // degrees from the equator. There, the other half would be right in front of you

        const int MostAtOnce = 4;
        static readonly float OverAt = Mathf.Max(SinkAt + SinkSeconds, FireAt + FireSeconds + SmokeSeconds);

        /// <summary>H(t): how high the mountain is, this many seconds after the click.</summary>
        static float Height(float t) => MountainHeight * Smooth(t / RiseSeconds) * (1f - Smooth((t - SinkAt) / SinkSeconds));
        /// <summary>C(t): how deep the crater is, measured from the top that the mountain would have.</summary>
        static float Crater(float t) => CraterDepth * Smooth((t - CraterAt) / CraterSeconds) * (1f - Smooth((t - SinkAt) / SinkSeconds));

        /// <summary>The function itself: how far the surface is raised, this far from the middle of the volcano.</summary>
        public static float Raised(float far, float t) =>
            Height(t) * Mathf.Exp(-far * far / (MountainWidth * MountainWidth)) - Crater(t) * Mathf.Exp(-far * far / (CraterWidth * CraterWidth));

        /// <summary>Where the volcano goes for a click there. Both are directions from the middle of the sun, with Y to its north.</summary>
        public static Vector3 Opposite(Vector3 clicked)
        {
            clicked = clicked.normalized;
            float latitude = Mathf.Asin(Mathf.Clamp(clicked.y, -1f, 1f)) * Mathf.Rad2Deg, longitude = Mathf.Atan2(clicked.x, clicked.z);
            latitude = clicked.y < 0f ? Mathf.Max(-latitude, LeastLatitude) : Mathf.Min(-latitude, -LeastLatitude);
            float flat = Mathf.Cos(latitude * Mathf.Deg2Rad);
            return new Vector3(Mathf.Sin(longitude) * flat, Mathf.Sin(latitude * Mathf.Deg2Rad), Mathf.Cos(longitude) * flat);
        }

        static float Smooth(float x) => Mathf.SmoothStep(0f, 1f, x);

        // =================== how it works ======================

        sealed class Eruption
        {
            public GameObject Mountain, Fire, Smoke;
            public Material MountainMat, FireMat, SmokeMat;
            public float Age = float.MaxValue;
        }

        readonly List<Eruption> eruptions = new List<Eruption>(); // made when first needed
        Mesh mountain, fire, smoke;
        Shader mountainShader, fireShader, smokeShader;
        float radius;

        /// <summary>parent: with the middle of the sun at its own middle.</summary>
        public static SunVolcano Create(Transform parent, float sunRadius)
        {
            var go = new GameObject("Sun Volcanoes");
            go.transform.SetParent(parent, false);
            go.AddComponent<SphereCollider>().radius = sunRadius;
            var v = go.AddComponent<SunVolcano>();
            v.radius = sunRadius;
            v.mountainShader = Resources.Load<Shader>("EnsoVolcano");
            v.fireShader = Resources.Load<Shader>("EnsoFireball");
            v.smokeShader = Resources.Load<Shader>("EnsoSmoke");
            if (!v.Ready) Debug.LogWarning("[Enso] EnsoVolcano, EnsoFireball or EnsoSmoke shader not found, so the sun won't erupt.");
            v.mountain = MountainMesh();
            v.fire = FireMesh();
            v.smoke = SmokeMesh();
            v.mountain.bounds = v.fire.bounds = v.smoke.bounds = new Bounds(Vector3.zero, Vector3.one * 2f * (sunRadius + FireReach + 0.5f));
            return v;
        }

        bool Ready => mountainShader != null && fireShader != null && smokeShader != null;

        void OnDestroy()
        {
            Destroy(mountain);
            Destroy(fire);
            Destroy(smoke);
            foreach (var e in eruptions) { Destroy(e.MountainMat); Destroy(e.FireMat); Destroy(e.SmokeMat); }
        }

        // The grip does nothing here, and the trigger sets off a volcano.
        public void Hover(bool on) { }
        public void Drag(Pointer p) { }
        public void Release(Pointer p) { }
        public void Press(Pointer p, RaycastHit hit)
        {
            if (!p.Aiming && !OrbitMenu.AnyOpen) Erupt(Opposite(transform.InverseTransformPoint(hit.point)));
        }

        /// <summary>Starts a volcano in this direction from the middle of the sun. When there are too many, the oldest one makes way.</summary>
        public void Erupt(Vector3 toward)
        {
            if (!Ready) return;
            Eruption e = null;
            foreach (var old in eruptions) if (e == null || old.Age > e.Age) e = old;
            if (e == null || e.Age < OverAt && eruptions.Count < MostAtOnce) eruptions.Add(e = New());
            e.Age = 0;
            // Up is out of the sun.
            var way = Quaternion.FromToRotation(Vector3.up, toward);
            e.Mountain.transform.localRotation = e.Fire.transform.localRotation = e.Smoke.transform.localRotation = way;
            float seed = Random.value * 50f;
            e.MountainMat.SetFloat("_Seed", seed);
            e.FireMat.SetFloat("_Seed", seed);
            e.SmokeMat.SetFloat("_Seed", seed);
        }

        Eruption New()
        {
            var e = new Eruption { MountainMat = new Material(mountainShader), FireMat = new Material(fireShader), SmokeMat = new Material(smokeShader) };
            e.MountainMat.SetVector("_Shape", new Vector4(radius, MountainWidth, CraterWidth, 0));
            e.Mountain = Part("Volcano", mountain, e.MountainMat, 5); // after the sun, which is drawn at 4
            e.Smoke = Part("Smoke", smoke, e.SmokeMat, 6);
            e.Fire = Part("Fireball", fire, e.FireMat, 7);
            foreach (var mat in new[] { e.FireMat, e.SmokeMat }) mat.SetVector("_Ball", new Vector4(FireSize, FireLeft, 0, 0));
            e.SmokeMat.SetVector("_Flight", new Vector4(FireReach, FireSlowing, FireSeconds, SmokeSeconds));
            return e;
        }

        GameObject Part(string name, Mesh mesh, Material mat, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = order;
            return go;
        }

        void LateUpdate()
        {
            foreach (var e in eruptions)
            {
                e.Age += Time.deltaTime;
                bool there = e.Age < SinkAt + SinkSeconds, burning = e.Age > FireAt && e.Age < FireAt + FireSeconds,
                    smoking = e.Age > FireAt && e.Age < FireAt + FireSeconds + SmokeSeconds;
                if (e.Mountain.activeSelf != there) e.Mountain.SetActive(there);
                if (e.Fire.activeSelf != burning) e.Fire.SetActive(burning);
                if (e.Smoke.activeSelf != smoking) e.Smoke.SetActive(smoking);
                if (there)
                {
                    e.MountainMat.SetVector("_Now", new Vector4(Height(e.Age), Crater(e.Age), Heat(e.Age), e.Age));
                    e.MountainMat.SetFloat("_Most", MountainHeight);
                }
                if (smoking) e.SmokeMat.SetVector("_Now", new Vector4(e.Age - FireAt, radius, 0, 0));
                if (!burning) continue;
                float t = (e.Age - FireAt) / FireSeconds;
                e.FireMat.SetVector("_Now", new Vector4(t, e.Age - FireAt, Way(t), Way(t) - Way(t - 0.25f / FireSeconds)));
                e.FireMat.SetFloat("_Base", radius + Raised(0, e.Age));
            }
        }

        /// <summary>How brightly the crater glows: most when the fireball leaves.</summary>
        static float Heat(float t) => Smooth(t / FireAt) * (1f - 0.75f * Smooth((t - FireAt - 0.6f) / 3f));

        /// <summary>How far the fireball has flown: fast at first, then slower. t: 0 to 1.</summary>
        static float Way(float t) => t <= 0f ? 0f : FireReach * (1f - Mathf.Exp(-FireSlowing * t)) / (1f - Mathf.Exp(-FireSlowing));

        /// <summary>A round patch. Each corner holds how far from the middle it is (0 to 1), and the angle.</summary>
        static Mesh MountainMesh()
        {
            const int rings = 40, around = 64;
            var corners = new List<Vector3>();
            var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
                for (int a = 0; a <= around; a++)
                {
                    float far = r / (float)rings, angle = a * 2f * Mathf.PI / around;
                    corners.Add(new Vector3(far * far * 0.4f + far * 0.6f, angle, 0)); // closer together near the crater
                    if (r == rings || a == around) continue;
                    int v = corners.Count - 1, up = v + around + 1;
                    tris.AddRange(new[] { v, up, up + 1, v, up + 1, v + 1 });
                }
            return Made("Volcano", corners, tris);
        }

        const int Embers = 60;

        /// <summary>First a ball that the shader draws out into a flame. Then the embers, as squares: corner, and number from 1.</summary>
        static Mesh FireMesh()
        {
            const int around = 28, up = 20;
            var corners = new List<Vector3>();
            var tris = new List<int>();
            for (int y = 0; y <= up; y++)
                for (int x = 0; x <= around; x++)
                {
                    float lat = (y / (float)up - 0.5f) * Mathf.PI, lon = x * 2f * Mathf.PI / around;
                    corners.Add(new Vector3(lat, lon, 0));
                    if (y == up || x == around) continue;
                    int v = corners.Count - 1, above = v + around + 1;
                    tris.AddRange(new[] { v, above, above + 1, v, above + 1, v + 1 });
                }
            for (int e = 1; e <= Embers; e++)
            {
                int v = corners.Count;
                corners.Add(new Vector3(-1, -1, e)); corners.Add(new Vector3(-1, 1, e)); corners.Add(new Vector3(1, 1, e)); corners.Add(new Vector3(1, -1, e));
                tris.AddRange(new[] { v, v + 1, v + 2, v, v + 2, v + 3 });
            }
            return Made("Fireball", corners, tris);
        }

        const int Puffs = 60;

        /// <summary>Squares, one for each puff of smoke: corner, and number from 0 to 1 along the trail.</summary>
        static Mesh SmokeMesh()
        {
            var corners = new List<Vector3>();
            var tris = new List<int>();
            for (int p = 0; p < Puffs; p++)
            {
                int v = corners.Count;
                float n = (p + 0.5f) / Puffs;
                corners.Add(new Vector3(-1, -1, n)); corners.Add(new Vector3(-1, 1, n)); corners.Add(new Vector3(1, 1, n)); corners.Add(new Vector3(1, -1, n));
                tris.AddRange(new[] { v, v + 1, v + 2, v, v + 2, v + 3 });
            }
            return Made("Smoke", corners, tris);
        }

        static Mesh Made(string name, List<Vector3> corners, List<int> tris)
        {
            var m = new Mesh { name = name };
            m.SetVertices(corners);
            m.SetTriangles(tris, 0);
            return m;
        }
    }
}
