// Enso Soundscapes (Unity port) — the ground: NASA's model of the Apollo 15
// landing site (Hadley Rille and the mountains around it), with you standing on
// the plain beside the rille. Heights are squashed so there is nothing to fall
// off, and the part you can move around in is close to flat. Moonbase Alpha
// (MoonBase.cs) stands in the middle, on ground leveled for it.
//
// Three lights infinitely far away light the ground and the base, nothing else. The main
// one stands where the minute hand points on a clock lying on the floor, with 12
// straight ahead of where you start; the other two keep their places beside it.
// MoonSuns.cs shows them in the sky.
using System;
using UnityEngine;

namespace Enso.UnityApp
{
    [DefaultExecutionOrder(100)] // after the tempo orbs have moved, so their shadows keep up
    public sealed class MoonGround : MonoBehaviour
    {
        /// <summary>Radius of the space the app uses, meters. The land carries on well past it.</summary>
        public const float FloorRadius = 10f;

        // ---- the land ----
        const float Width = 120f;                       // meters across the whole model
        /// <summary>Height compared with the model's own proportions: 1 = as NASA made it, 0.4 = 60% lower.</summary>
        const float HeightScale = 0.4f;
        /// <summary>The light falls as if the land still had its full height, which keeps the shadows stark.</summary>
        const float LitHeightScale = 1f;
        const int StartX = 280, StartZ = 275;           // where you stand, in height map cells from the southwest corner
        const float SlopeBackBy = 6f;                   // the leveled middle eases back to the real land by here, meters
        const int DetailCells = 51, FarStep = 3;        // full detail out to 12 m, every third height beyond

        // ---- the height map, made by Tools/moon_heights.py ----
        const int Size = 512;
        const float ModelWidth = 255.5f, ModelHeight = 24f;
        const float Cell = Width / (Size - 1);

        // ---- fine dust and pebble-sized craters, invented because the model has nothing smaller than a step ----
        const int DustSize = 1024;                          // pixels: 3 mm each in the first layer, 7 mm in the second
        const int Craters = 170;                            // in each repeat
        const float SmallestCrease = 9f;                    // craters below this radius in pixels stay plain; creases wouldn't show
        const float DustMeters = 3.1f, DustMeters2 = 7.3f;  // size of one repeat of each layer
        const float DustSteepness = 0.35f;                  // 0 = perfectly smooth ground
        const float FilledRadius = 3.6f, CratersFrom = 5.2f; // craters are filled level around the base, and full depth from here on

        // ---- the pictures that color the ground, in Resources/EnsoMoon ----
        const float BasePictureMeters = 12f;                // moon-color-base.png covers a square this wide, with the base in the middle
        const float BasePictureBorder = 0.3f;               // its outermost strip fades out, so the edge never shows

        // ---- the lights: angles in degrees; bearings clockwise seen from above ----
        const float SunHeight = 10f, MagentaHeight = 60f, CyanHeight = 45f;
        // The tempo orbs' shadows come from a light nobody sees, on the main light's side but only 20 degrees
        // from straight overhead. The low main light would throw them meters away, stretched beyond recognition.
        const float OrbLightHeight = 70f;
        const float MagentaBearing = -120f, CyanBearing = 120f; // from the main light
        static readonly Color SunColor = new Color(1f, 0.95f, 0.82f);
        static readonly Color MagentaColor = new Color(1f, 0.1f, 1f);
        static readonly Color CyanColor = new Color(0.1f, 1f, 1f);
        const float SunPower = 0.6f, MagentaPower = 0.025f, CyanPower = 0.025f;

        static float[] heights; // meters, 0 where you start

        static MoonBase moonBase;
        static MoonGround ground;

        Material material;

        /// <summary>False hides the ground and the base, for seeing the real floor instead.</summary>
        public static bool Shown
        {
            get => ground != null && ground.gameObject.activeSelf;
            set { if (ground != null) ground.gameObject.SetActive(value); }
        }

        public static void Create()
        {
            var data = Resources.Load<TextAsset>("EnsoMoon/apollo15-heights");
            var template = Resources.Load<Material>("EnsoMaterials/EnsoMoon");
            if (data == null || template == null)
            {
                Debug.LogError("[Enso] The moon ground's files are missing from Resources.");
                return;
            }
            heights = ReadHeights(data.bytes);
            Resources.UnloadAsset(data);

            var go = new GameObject("Moon Ground");
            go.AddComponent<MeshFilter>().sharedMesh = BuildMesh();
            var moon = go.AddComponent<MoonGround>();
            moon.material = new Material(template);
            moon.material.SetTexture("_Slopes", BuildSlopes());
            moon.material.SetTexture("_Dust", BuildDust());
            moon.material.SetVector("_DustScale", new Vector4(1 / DustMeters, 1 / DustMeters2, DustSteepness, 0));
            moon.material.SetVector("_DustFade", new Vector4(FilledRadius, 1 / (CratersFrom - FilledRadius), 0, 0));
            moon.material.SetVector("_BaseScale", new Vector4(1 / BasePictureMeters, BasePictureMeters / 2 / BasePictureBorder, 0, 0));
            SetPicture(moon.material, "_LandColor", "moon-color-land");
            SetPicture(moon.material, "_BaseColor", "moon-color-base");
            go.AddComponent<MeshRenderer>().sharedMaterial = moon.material;
            moonBase = MoonBase.Create(go.transform);
            OrbShadows.Create();
            MoonSuns.Create(go.transform);
            ground = moon;
        }

        void LateUpdate()
        {
            float hand = MinuteHand(DateTime.Now); // every frame, so the shadows never jump
            moonBase.Light(hand, SunHeight);
            OrbShadows.Draw(hand, OrbLightHeight);
            SetLight("_MoonSun", hand, SunHeight, SunColor, SunPower);
            SetLight("_MoonMagenta", hand + MagentaBearing, MagentaHeight, MagentaColor, MagentaPower);
            SetLight("_MoonCyan", hand + CyanBearing, CyanHeight, CyanColor, CyanPower);
        }

        static void SetPicture(Material material, string property, string file)
        {
            var picture = Resources.Load<Texture2D>("EnsoMoon/" + file);
            if (picture != null) material.SetTexture(property, picture); // without it, the shader uses plain middle gray
            else Debug.LogWarning("[Enso] " + file + ".png is missing from Resources/EnsoMoon.");
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }

        /// <summary>Degrees clockwise from 12. Creeps along with the seconds instead of ticking.</summary>
        public static float MinuteHand(DateTime time) => (float)(time.TimeOfDay.TotalMinutes % 60 * 6);

        /// <summary>Points toward something at this bearing (0 = straight ahead, 90 = right) and height above the horizon.</summary>
        public static Vector3 Toward(float bearing, float height)
        {
            float b = bearing * Mathf.Deg2Rad, h = height * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(b) * Mathf.Cos(h), Mathf.Sin(h), Mathf.Cos(b) * Mathf.Cos(h));
        }

        static void SetLight(string name, float bearing, float height, Color color, float power)
        {
            Shader.SetGlobalVector(name + "Dir", Toward(bearing, height));
            Color c = color.linear * power;
            Shader.SetGlobalVector(name + "Color", new Vector4(c.r, c.g, c.b, 1));
        }

        /// <summary>The top of Hatch 12's door, where the control panel hides. It stays there while the base is hidden.</summary>
        public static Vector3 Hatch => moonBase != null ? moonBase.Hatch : MoonBase.UsualHatch;

        /// <summary>The top of Hatch 6's door, where the monolith comes out.</summary>
        public static Vector3 GuideHatch => moonBase != null ? moonBase.GuideHatch : MoonBase.UsualGuideHatch;

        // ---------------- the land ----------------

        /// <summary>Height of whatever is underfoot at a spot in the room, meters: the base, or the ground around it. 0 while they are hidden.</summary>
        public static float HeightAt(float x, float z) => !Shown ? 0 : LandAt(x, z) + (moonBase != null ? moonBase.HeightAt(x, z) : 0);

        /// <summary>Height of the bare ground at a spot in the room, meters. 0 around where you start.</summary>
        public static float LandAt(float x, float z)
        {
            if (heights == null) return 0;
            float cx = Mathf.Clamp(x / Cell + StartX, 0, Size - 1.001f), cz = Mathf.Clamp(z / Cell + StartZ, 0, Size - 1.001f);
            int ix = (int)cx, iz = (int)cz, i = iz * Size + ix;
            return Mathf.Lerp(
                Mathf.Lerp(heights[i], heights[i + 1], cx - ix),
                Mathf.Lerp(heights[i + Size], heights[i + Size + 1], cx - ix), cz - iz);
        }

        static float[] ReadHeights(byte[] data)
        {
            var h = new float[Size * Size];
            const float scale = ModelHeight / 65535f * (Width / ModelWidth) * HeightScale;
            for (int i = 0; i < h.Length; i++) h[i] = (data[i * 2] | data[i * 2 + 1] << 8) * scale;
            float start = h[StartZ * Size + StartX];
            for (int i = 0; i < h.Length; i++)
            {
                float x = (i % Size - StartX) * Cell, z = (i / Size - StartZ) * Cell;
                h[i] = (h[i] - start) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(MoonBase.LevelRadius, SlopeBackBy, Mathf.Sqrt(x * x + z * z)));
            }
            return h;
        }

        /// <summary>Which rows (or columns) of the height map become rows of the mesh.</summary>
        static int[] MeshLines(int start)
        {
            var lines = new System.Collections.Generic.List<int>();
            for (int i = 0; i < Size - 1; i += Mathf.Abs(i - start) <= DetailCells ? 1 : FarStep) lines.Add(i);
            lines.Add(Size - 1);
            return lines.ToArray();
        }

        static Mesh BuildMesh()
        {
            int[] xs = MeshLines(StartX), zs = MeshLines(StartZ);
            var verts = new Vector3[xs.Length * zs.Length];
            var uvs = new Vector2[verts.Length];
            var tris = new int[(xs.Length - 1) * (zs.Length - 1) * 6];
            int v = 0, t = 0;
            for (int j = 0; j < zs.Length; j++)
                for (int i = 0; i < xs.Length; i++, v++)
                {
                    verts[v] = new Vector3((xs[i] - StartX) * Cell, heights[zs[j] * Size + xs[i]], (zs[j] - StartZ) * Cell);
                    uvs[v] = new Vector2((xs[i] + 0.5f) / Size, (zs[j] + 0.5f) / Size);
                    if (i == xs.Length - 1 || j == zs.Length - 1) continue;
                    int next = v + xs.Length;
                    tris[t++] = v; tris[t++] = next; tris[t++] = next + 1;
                    tris[t++] = v; tris[t++] = next + 1; tris[t++] = v + 1;
                }
            var mesh = new Mesh
            {
                name = "Moon Ground", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32,
                vertices = verts, uv = uvs, triangles = tris
            };
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        /// <summary>How steeply the land rises to the east and to the north, for lighting each pixel.</summary>
        static Texture2D BuildSlopes()
        {
            var px = new Color[Size * Size];
            const float perMeter = LitHeightScale / HeightScale / Cell;
            for (int z = 0; z < Size; z++)
                for (int x = 0; x < Size; x++)
                {
                    int w = Mathf.Max(x - 1, 0), e = Mathf.Min(x + 1, Size - 1), s = Mathf.Max(z - 1, 0), n = Mathf.Min(z + 1, Size - 1);
                    px[z * Size + x] = new Color(
                        (heights[z * Size + e] - heights[z * Size + w]) / (e - w) * perMeter,
                        (heights[n * Size + x] - heights[s * Size + x]) / (n - s) * perMeter, 0, 1);
                }
            // Half floats: with 8 bits, low light would show bands on the plain.
            var tex = new Texture2D(Size, Size, TextureFormat.RGHalf, true, true)
            {
                name = "Moon Slopes", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4
            };
            tex.SetPixels(px);
            tex.Apply(true, true);
            return tex;
        }

        // ---------------- the dust ----------------

        /// <summary>A repeating square of small craters, stored as slopes. Its mipmaps smooth it out with distance.</summary>
        static Texture2D BuildDust()
        {
            var h = new float[DustSize * DustSize];
            var rnd = new System.Random(15);
            int big = 0;
            for (int k = 0; k < Craters; k++)
            {
                // Many small craters, few large ones: 5 to 50 pixels in radius.
                float r = 5f / Mathf.Sqrt(0.01f + 0.99f * (float)rnd.NextDouble());
                float cx = (float)rnd.NextDouble() * DustSize, cy = (float)rnd.NextDouble() * DustSize;
                float depth = r * (0.12f + 0.2f * (float)rnd.NextDouble()); // some fresh, some worn
                // Every other crater that is big enough gets creases.
                float[] creases = r >= SmallestCrease && big++ % 2 == 0 ? Creases(rnd) : null;
                int reach = Mathf.CeilToInt(r * 1.8f);
                for (int y = -reach; y <= reach; y++)
                    for (int x = -reach; x <= reach; x++)
                    {
                        int px = (int)cx + x, py = (int)cy + y;
                        float dx = px - cx, dy = py - cy, d = Mathf.Sqrt(dx * dx + dy * dy) / r;
                        if (d >= 1.8f) continue;
                        // A bowl up to the rim, then a low bank easing back to level ground.
                        float bank = (1.8f - d) / 0.8f;
                        float shape = d < 1f ? d * d * 1.25f - 1f : 0.25f * bank * bank;
                        if (creases != null) shape -= CreaseDepth(creases, dx, dy, d);
                        h[Wrap(py) * DustSize + Wrap(px)] += shape * depth;
                    }
            }
            var colors = new Color32[h.Length];
            for (int y = 0; y < DustSize; y++)
                for (int x = 0; x < DustSize; x++)
                {
                    float sx = (h[y * DustSize + Wrap(x + 1)] - h[y * DustSize + Wrap(x - 1)]) / 2;
                    float sy = (h[Wrap(y + 1) * DustSize + x] - h[Wrap(y - 1) * DustSize + x]) / 2;
                    colors[y * DustSize + x] = new Color32(Pack(sx), Pack(sy), 0, 255);
                }
            var tex = new Texture2D(DustSize, DustSize, TextureFormat.RGBA32, true, true)
            {
                name = "Moon Dust", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4
            };
            tex.SetPixels32(colors);
            tex.Apply(true, true);
            return tex;
        }

        /// <summary>Directions of the creases around one crater, in radians: evenly spread, but not too neatly.</summary>
        static float[] Creases(System.Random rnd)
        {
            var angles = new float[rnd.Next(9, 15)];
            float turn = (float)rnd.NextDouble();
            for (int i = 0; i < angles.Length; i++)
                angles[i] = (i + turn + 0.5f * (float)rnd.NextDouble()) * Mathf.PI * 2 / angles.Length;
            return angles;
        }

        /// <summary>
        /// Creases start a third of the way out from the middle, get wider and deeper up to the
        /// rim, and run out down the bank. Everything is relative to the crater's radius and depth.
        /// </summary>
        static float CreaseDepth(float[] angles, float dx, float dy, float d)
        {
            float grow = (d - 1f / 3f) * 1.5f;
            if (grow <= 0) return 0;
            float strength = d < 1f ? grow : (1.8f - d) / 0.8f, width = 0.025f + 0.055f * Mathf.Min(grow, 1f);
            float deepest = 0, length = Mathf.Sqrt(dx * dx + dy * dy);
            foreach (float a in angles)
            {
                float cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                if (dx * cos + dy * sin <= 0) continue; // on the other side of the crater
                float off = (dx * sin - dy * cos) / length * d / width;
                deepest = Mathf.Max(deepest, 1f - off * off);
            }
            return deepest * strength * 0.16f;
        }

        static int Wrap(int i) => i & (DustSize - 1);
        static byte Pack(float slope) => (byte)Mathf.RoundToInt(Mathf.Clamp(slope * 0.5f + 0.5f, 0, 1) * 255);
    }
}
