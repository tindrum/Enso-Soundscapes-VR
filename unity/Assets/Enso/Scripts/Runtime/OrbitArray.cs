// Enso Soundscapes (Unity port) — planets orbiting around you at waist height,
// grown out of the web version's "Loop orbits" view. Each instrument has a ring
// in its color, fastest loop in the middle, slowest on the outside. Several
// planets share a ring, spaced so that one reaches the white start line exactly
// once per loop. That is the moment the instrument rolls its dice: a wide
// colored ripple and burst mean it plays, a small gray one means it rests.
//
// Everything that moves is drawn by one particle system (one draw call).
// OrbitModel works out where things are; OrbitArray puts them on screen.
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    /// <summary>One instrument's ring: where it is, and what its planets are doing.</summary>
    public sealed class OrbitRing
    {
        public VoiceState Voice;
        public Color Color;
        /// <summary>Place from the middle: 0 is the innermost ring. Changes when another track has other loop times.</summary>
        public int Rank;
        /// <summary>0 = invisible, 1 = fully shown. Drops to 0 while the ring changes place.</summary>
        public float Shown;
        public float LastPhase, Pulse;
        public int LastPasses;
        public float BurstAge = float.MaxValue;
        public bool BurstPlayed;
        public Vector3[] ShardDirs;

        public float Radius => OrbitModel.RadiusOf(Rank);
        public bool Muted => Voice.Muted || Voice.UserMuted;
    }

    public sealed class OrbitModel
    {
        // ---- the layout: distances in meters, angles in degrees clockwise from straight ahead ----
        public const float InnerRadius = 1.2f;
        public const float OuterRadius = MoonGround.FloorRadius * 0.8f;
        /// <summary>Off to the right, because the control panel would hide it straight ahead.</summary>
        public const float StartAngle = 45f;
        /// <summary>Planets on each ring, from the middle outward. More planets means a slower-turning ring.</summary>
        static readonly int[] PlanetsPerRing = { 3, 4, 5, 5, 5, 5 };

        const float GrowTo = 2.2f;                      // size on reaching the start line, times normal
        const float ReturnAngle = 30f, ReturnFade = 12f; // where a planet starts to fade back in, and over how far
        const float RingFadeSeconds = 0.8f;
        const float BurstSeconds = 2.2f, VanishSeconds = 0.3f;
        const int Shards = 14, TailDots = 6;
        public const int MaxDots = 6 * 5 * (1 + TailDots) + 6 * Shards;

        public readonly List<OrbitRing> Rings = new List<OrbitRing>();
        readonly List<OrbitRing> bySpeed = new List<OrbitRing>();

        public OrbitModel(ProbabilityEngine prob, VoiceDef[] voices, System.Func<string, Color> colorOf)
        {
            var rnd = new System.Random(7);
            foreach (var def in voices)
            {
                var v = prob.Voice(def.Id);
                var ring = new OrbitRing { Voice = v, Color = colorOf(def.Hue), LastPhase = v.Phase, LastPasses = v.PassCount, ShardDirs = new Vector3[Shards] };
                for (int i = 0; i < Shards; i++)
                {
                    // Evenly spread directions with a little irregularity.
                    float y = 1f - 2f * (i + 0.5f) / Shards, a = i * 2.4f + (float)rnd.NextDouble() * 0.8f, r = Mathf.Sqrt(1f - y * y);
                    ring.ShardDirs[i] = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r) * (0.55f + 0.45f * (float)rnd.NextDouble());
                }
                Rings.Add(ring);
                bySpeed.Add(ring);
            }
            SortBySpeed();
            for (int i = 0; i < bySpeed.Count; i++) { bySpeed[i].Rank = i; bySpeed[i].Shown = 1f; }
        }

        public static float RadiusOf(int rank) => Mathf.Lerp(InnerRadius, OuterRadius, rank / 5f);

        public static Vector3 PointAt(float degrees, float radius)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * radius, 0, Mathf.Cos(a) * radius);
        }

        static float PlanetSize(OrbitRing r) => (0.07f + 0.022f * r.Radius) * (0.8f + 0.4f * r.Voice.Prob);

        /// <summary>Insertion sort: six rings, nearly always in order already, and equal loops never swap.</summary>
        void SortBySpeed()
        {
            for (int i = 1; i < bySpeed.Count; i++)
                for (int j = i; j > 0 && bySpeed[j].Voice.Cycle < bySpeed[j - 1].Voice.Cycle; j--)
                    (bySpeed[j], bySpeed[j - 1]) = (bySpeed[j - 1], bySpeed[j]);
        }

        public void Tick(float dt)
        {
            SortBySpeed();
            for (int i = 0; i < bySpeed.Count; i++)
            {
                var r = bySpeed[i];
                // A ring whose place has changed fades out, moves, and fades back in.
                if (r.Rank != i && r.Shown <= 0f) { r.Rank = i; r.BurstAge = float.MaxValue; }
                r.Shown = Mathf.MoveTowards(r.Shown, r.Rank == i ? 1f : 0f, dt / RingFadeSeconds);

                r.Pulse = Mathf.MoveTowards(r.Pulse, 0, dt * 1.5f);
                r.BurstAge = r.BurstAge > 100f ? r.BurstAge : r.BurstAge + dt;
                if (r.Voice.Phase < r.LastPhase) // the loop came round: a planet is on the start line
                {
                    r.BurstAge = 0;
                    r.BurstPlayed = r.Voice.PassCount != r.LastPasses;
                }
                r.LastPhase = r.Voice.Phase;
                r.LastPasses = r.Voice.PassCount;
            }
        }

        /// <summary>The spreading ring at the start line. False when there is none to draw.</summary>
        public static bool Ripple(OrbitRing r, out float radius, out Color color)
        {
            float t = r.BurstAge / (r.BurstPlayed ? BurstSeconds : BurstSeconds * 0.6f);
            radius = 0; color = default;
            if (t >= 1f || r.Muted) return false;
            float ease = 1f - (1f - t) * (1f - t);
            radius = PlanetSize(r) * (r.BurstPlayed ? Mathf.Lerp(1f, 4.5f, ease) : Mathf.Lerp(0.9f, 1.6f, ease));
            color = r.BurstPlayed ? r.Color : new Color(0.56f, 0.57f, 0.56f);
            color.a = (r.BurstPlayed ? 0.8f : 0.45f) * (1f - t) * r.Shown;
            return true;
        }

        /// <summary>Writes every planet, tail and fragment into the array and returns how many there are.</summary>
        public int Fill(ParticleSystem.Particle[] dots)
        {
            int n = 0;
            foreach (var r in Rings)
            {
                if (r.Muted || r.Shown <= 0f) continue;
                int count = PlanetsPerRing[r.Rank];
                float radius = r.Radius, normal = PlanetSize(r) * (1f + 0.2f * r.Pulse), phase = r.Voice.Phase;
                float step = 360f / count;

                for (int k = 0; k < count; k++)
                {
                    float past = (k + phase) * step; // degrees since the start line
                    float size = normal, alpha = 1f, bright = r.Pulse * 0.25f;
                    if (k == count - 1) // next to reach the line: grows and brightens all the way there
                    {
                        float near = phase * phase;
                        size *= Mathf.Lerp(1f, GrowTo, near);
                        bright = Mathf.Max(bright, 0.6f * near);
                    }
                    if (past < ReturnAngle + ReturnFade) // just passed it: breaks up, then returns farther round
                    {
                        alpha = Mathf.Clamp01((past - ReturnAngle) / ReturnFade);
                        if (past < ReturnAngle && r.BurstAge < VanishSeconds)
                        {
                            float t = r.BurstAge / VanishSeconds;
                            alpha = 1f - t;
                            size *= GrowTo;
                            bright = Mathf.Lerp(0.6f, 1f, t);
                        }
                    }
                    alpha *= r.Shown;
                    if (alpha <= 0f) continue;
                    var c = Color.Lerp(r.Color, Color.white, bright);
                    for (int j = TailDots; j >= 1; j--)
                    {
                        float back = 1f - j / (TailDots + 1f);
                        float behind = size * 0.32f * j / radius * Mathf.Rad2Deg;
                        Put(dots, n++, PointAt(StartAngle + past - behind, radius), size * back * 0.75f, c, alpha * back * back * 0.22f);
                    }
                    Put(dots, n++, PointAt(StartAngle + past, radius), size, c, alpha);
                }

                // Fragments: carried on by the planet's motion, spreading, whitening and fading away.
                float loop = Mathf.Max(1.5f, r.Voice.Cycle);
                float f = r.BurstAge / Mathf.Min(BurstSeconds, loop * 0.9f);
                if (f >= 1f) continue;
                float outward = (1f - (1f - f) * (1f - f)) * normal * (r.BurstPlayed ? 3.2f : 1.3f);
                var center = PointAt(StartAngle + phase * step, radius);
                var white = Color.Lerp(r.Color, Color.white, 0.6f + 0.4f * Mathf.Clamp01(f * 2f));
                float fade = (1f - f) * (r.BurstPlayed ? 1f : 0.5f) * r.Shown;
                for (int i = 0; i < Shards; i++)
                    Put(dots, n++, center + r.ShardDirs[i] * (outward + normal * 0.5f), normal * (0.6f - 0.35f * f) * (0.6f + 0.4f * (i % 3) * 0.5f), white, fade);
            }
            return n;
        }

        static void Put(ParticleSystem.Particle[] dots, int i, Vector3 pos, float size, Color c, float alpha)
        {
            c.a = alpha;
            dots[i].position = pos;
            dots[i].startSize = size * OrbitArray.HaloScale;
            dots[i].startColor = c;
            dots[i].startLifetime = 10f;
            dots[i].remainingLifetime = 10f;
        }
    }

    public sealed class OrbitArray : MonoBehaviour
    {
        const float WaistHeight = 0.95f;
        /// <summary>The dot texture is a round planet with a soft halo; the whole picture is this much wider than the planet.</summary>
        public const float HaloScale = 2f;

        OrbitModel model;
        Conductor conductor;
        ParticleSystem dots;
        ParticleSystemRenderer dotsRenderer;
        readonly ParticleSystem.Particle[] buffer = new ParticleSystem.Particle[OrbitModel.MaxDots];
        Transform[] hoops, ripples;
        Material[] hoopMats, rippleMats;
        readonly List<Object> owned = new List<Object>();

        public static OrbitArray Create(Transform parent, Conductor conductor)
        {
            var go = new GameObject("Orbits");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0, WaistHeight, 0);
            var a = go.AddComponent<OrbitArray>();
            a.Build(conductor);
            return a;
        }

        void Build(Conductor c)
        {
            conductor = c;
            model = new OrbitModel(c.Prob, EnsoData.Voices, hue => VoiceOrb.Hues.TryGetValue(hue, out var col) ? col : Color.white);

            Shape("Start Line", StartLineMesh(), new Color(1, 1, 1, 0.45f), 0, out _);

            var hoopMesh = HoopMesh();
            var rippleMesh = RippleMesh();
            int count = model.Rings.Count;
            hoops = new Transform[count]; ripples = new Transform[count];
            hoopMats = new Material[count]; rippleMats = new Material[count];
            for (int i = 0; i < count; i++)
            {
                var ring = model.Rings[i];
                hoops[i] = Shape(ring.Voice.Name + " Ring", hoopMesh, ring.Color, 0, out hoopMats[i]);
                ripples[i] = Shape(ring.Voice.Name + " Ripple", rippleMesh, ring.Color, 1, out rippleMats[i]);
                ripples[i].gameObject.SetActive(false);
            }

            var go = new GameObject("Planets");
            go.transform.SetParent(transform, false);
            dots = go.AddComponent<ParticleSystem>();
            var main = dots.main;
            main.maxParticles = buffer.Length;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var emission = dots.emission;
            emission.enabled = false; // we place every dot ourselves
            dotsRenderer = go.GetComponent<ParticleSystemRenderer>();
            var mat = Ui3D.Transparent(Color.white);
            mat.mainTexture = PlanetTexture();
            owned.Add(mat);
            owned.Add(mat.mainTexture);
            dotsRenderer.sharedMaterial = mat;
            dotsRenderer.alignment = ParticleSystemRenderSpace.Facing; // face the eye, without rolling with the head
            dotsRenderer.sortMode = ParticleSystemSortMode.Distance;
            dotsRenderer.sortingOrder = 2;
            dots.Play();

            conductor.Prob.NotePlayed += OnNote;
        }

        void OnDestroy()
        {
            if (conductor != null) conductor.Prob.NotePlayed -= OnNote;
            foreach (var o in owned) Destroy(o);
        }

        void OnNote(string voiceId, int midi)
        {
            foreach (var r in model.Rings)
                if (r.Voice.Id == voiceId) r.Pulse = 1f;
        }

        void LateUpdate()
        {
            model.Tick(Time.deltaTime);
            for (int i = 0; i < hoops.Length; i++)
            {
                var r = model.Rings[i];
                hoops[i].localScale = Vector3.one * r.Radius;
                var c = r.Muted ? new Color(0.5f, 0.5f, 0.5f, 0.1f) : new Color(r.Color.r, r.Color.g, r.Color.b, 0.35f);
                c.a *= r.Shown;
                Ui3D.SetColor(hoopMats[i], c);

                bool on = OrbitModel.Ripple(r, out float size, out var rippleColor);
                if (ripples[i].gameObject.activeSelf != on) ripples[i].gameObject.SetActive(on);
                if (!on) continue;
                ripples[i].localPosition = OrbitModel.PointAt(OrbitModel.StartAngle, r.Radius);
                ripples[i].localScale = Vector3.one * size;
                var toRipple = ripples[i].position - EnsoRig.HeadPosition;
                if (toRipple.sqrMagnitude > 1e-4f) ripples[i].rotation = Quaternion.LookRotation(toRipple);
                Ui3D.SetColor(rippleMats[i], rippleColor);
            }
            dots.SetParticles(buffer, model.Fill(buffer));
        }

        // ---------------- shapes ----------------

        Transform Shape(string name, Mesh mesh, Color color, int order, out Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            mat = Ui3D.Transparent(color);
            owned.Add(mat);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = order;
            return go.transform;
        }

        /// <summary>Upright ribbon of radius 1. Scaled up, distant rings get thicker, so all look equally fine from the middle.</summary>
        Mesh HoopMesh() => Band(96, a => new Vector3(Mathf.Sin(a), -0.0018f, Mathf.Cos(a)), a => new Vector3(Mathf.Sin(a), 0.0018f, Mathf.Cos(a)));

        /// <summary>Thin circle of radius 1 in the XY plane.</summary>
        Mesh RippleMesh() => Band(48, a => new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0) * 0.95f, a => new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0));

        Mesh Band(int segments, System.Func<float, Vector3> edgeA, System.Func<float, Vector3> edgeB)
        {
            var verts = new Vector3[(segments + 1) * 2];
            var tris = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2 / segments;
                verts[i * 2] = edgeA(a);
                verts[i * 2 + 1] = edgeB(a);
                if (i == segments) break;
                int v = i * 2, k = i * 6;
                tris[k] = v; tris[k + 1] = v + 1; tris[k + 2] = v + 3;
                tris[k + 3] = v; tris[k + 4] = v + 3; tris[k + 5] = v + 2;
            }
            return Finish(verts, tris);
        }

        static Vector3 Edge(float offset, float radius) => OrbitModel.PointAt(OrbitModel.StartAngle + offset, radius);

        Mesh StartLineMesh() => Finish(new[]
        {
            Edge(-0.25f, OrbitModel.InnerRadius - 0.2f), Edge(0.25f, OrbitModel.InnerRadius - 0.2f),
            Edge(-0.25f, OrbitModel.OuterRadius + 0.4f), Edge(0.25f, OrbitModel.OuterRadius + 0.4f)
        }, new[] { 0, 2, 3, 0, 3, 1 });

        Mesh Finish(Vector3[] verts, int[] tris)
        {
            var colors = new Color[verts.Length]; // the see-through shader multiplies by these
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
            var m = new Mesh { name = "Orbit Shape", vertices = verts, colors = colors, triangles = tris };
            m.RecalculateBounds();
            owned.Add(m);
            return m;
        }

        /// <summary>A round planet, slightly darker toward its edge, in a soft halo.</summary>
        static Texture2D PlanetTexture()
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Planet", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2 - 1, dy = (y + 0.5f) / n * 2 - 1;
                    float d = Mathf.Sqrt(dx * dx + dy * dy), edge = 1f / HaloScale;
                    float body = Mathf.Clamp01((edge - d) * n / 4f);
                    float halo = Mathf.Pow(Mathf.Clamp01((1f - d) / (1f - edge)), 2f) * 0.3f;
                    float shade = Mathf.Lerp(1f, 1f - 0.35f * Mathf.Pow(Mathf.Clamp01(d / edge), 3f), body);
                    byte g = (byte)(shade * 255);
                    px[y * n + x] = new Color32(g, g, g, (byte)(Mathf.Clamp01(Mathf.Max(body, halo)) * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }
    }
}
