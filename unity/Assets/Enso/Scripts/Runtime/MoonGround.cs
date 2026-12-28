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
//
// This sits on the Moon object in the Enso scene. Whatever is put inside that object
// decorates the moon, and hides along with it. The land itself shows in the Editor too.
using System;
using UnityEngine;

namespace Enso.UnityApp
{
    [ExecuteAlways, DisallowMultipleComponent]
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

        // ---- pebble-sized craters, invented because the model has nothing smaller than a step. Their shapes are in
        // the normal map moon-craters-normal.png, laid twice at different sizes and angles so that repeats don't show ----
        const float DustMeters = 3.1f, DustMeters2 = 7.3f;  // size of one repeat of each layer
        const float DustSteepness = 0.35f;                  // 1 = as steep as the normal map says, 0 = perfectly smooth ground
        const float FilledRadius = 3.6f, CratersFrom = 5.2f; // craters are filled level around the base, and full depth from here on

        // ---- three craters in a straight line, to make you wonder about the place where the monolith comes out ----
        // They fit inside the monolith's footprint, 1.46 by 0.36 m, with their lips, which reach 1.3 times as far as the rim.
        const float BigCrater = 0.135f, SmallCrater = 0.07f; // radius, meters: the middle one, and one at each side of it
        const float CraterSpacing = 0.55f;                  // from the middle of the big one to the middle of each small one
        const float CraterSteepness = 0.3f;                 // slope of their walls, just inside the rim
        const float ClearedTo = 1.7f, CratersAgainFrom = 2.2f; // no other craters this close to the line, meters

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

        /// <summary>How brightly the lights fall on decorations, compared with the ground, whose own dark color is already counted in.</summary>
        const float DecorationPower = 2f;

        static float[] heights; // meters, 0 where you start

        static MoonBase moonBase;
        static MoonGround ground;
        static Light sunLight, magentaLight, cyanLight; // for decorations only

        // ---- only while editing the scene ----
        static GameObject preview;
        static readonly System.Collections.Generic.List<UnityEngine.Object> made = new System.Collections.Generic.List<UnityEngine.Object>();

        /// <summary>False hides the ground, the base and the decorations, for seeing the real floor instead.</summary>
        public static bool Shown
        {
            get => ground != null && ground.gameObject.activeSelf;
            set { if (ground != null) ground.gameObject.SetActive(value); }
        }

        static readonly System.Collections.Generic.List<Renderer> decorations = new System.Collections.Generic.List<Renderer>();

        /// <summary>False hides only the decorations and their shadows.</summary>
        public static bool DecorationsShown
        {
            set
            {
                foreach (var model in decorations) if (model != null) model.forceRenderingOff = !value;
                DecorationShadows.Hidden = !value;
            }
        }

        /// <summary>Call once when the app starts. Uses the scene's Moon object, or makes one if the scene has none.</summary>
        public static void Create()
        {
            FindGround();
            Build(ground.transform);
        }

        static void FindGround()
        {
            RemovePreview();
            ground = FindAnyObjectByType<MoonGround>();
            if (ground == null) ground = new GameObject("Moon").AddComponent<MoonGround>();
        }

        /// <summary>
        /// Call before the app builds anything of its own, with the objects at the top of the scene's hierarchy.
        /// Every model among them is a decoration: it casts a shadow, and hides along with the moon.
        /// </summary>
        public static void AddDecorations(GameObject[] roots)
        {
            FindGround();
            foreach (var root in roots)
                if (root != ground.gameObject && root.GetComponentInChildren<PopOutPanel>(true) == null && root.GetComponentInChildren<Renderer>(true) != null) root.transform.SetParent(ground.transform, true);
            // Decorations are only to look at. A collider on one would stop the controllers' beams.
            foreach (var hit in ground.GetComponentsInChildren<Collider>(true)) hit.enabled = false;
            DecorationShadows.Find(new[] { ground.gameObject });
            ground.GetComponentsInChildren(true, decorations);
            DecorationsShown = true;
        }

        static void Build(Transform home)
        {
            moonBase = null;
            var data = Resources.Load<TextAsset>("EnsoMoon/apollo15-heights");
            var template = Resources.Load<Material>("EnsoMaterials/EnsoMoon");
            if (data == null || template == null)
            {
                Debug.LogError("[Enso] The moon ground's files are missing from Resources.");
                return;
            }
            heights = ReadHeights(data.bytes);
            Resources.UnloadAsset(data);

            var go = new GameObject("Land");
            go.transform.SetParent(home, false);
            go.AddComponent<MeshFilter>().sharedMesh = BuildMesh();
            var material = Made(new Material(template));
            material.SetTexture("_Slopes", BuildSlopes());
            material.SetVector("_DustScale", new Vector4(1 / DustMeters, 1 / DustMeters2, DustSteepness, 0));
            material.SetVector("_DustFade", new Vector4(FilledRadius, 1 / (CratersFrom - FilledRadius), 0, 0));
            material.SetVector("_BaseScale", new Vector4(1 / BasePictureMeters, BasePictureMeters / 2 / BasePictureBorder, 0, 0));
            Vector3 spot = Monolith.Place, along = Monolith.Along;
            material.SetVector("_Line", new Vector4(spot.x, spot.z, along.x, along.z));
            material.SetVector("_LineCraters", new Vector4(BigCrater, SmallCrater, CraterSpacing, CraterSteepness));
            material.SetVector("_LineCleared", new Vector4(ClearedTo, CratersAgainFrom, 0, 0));
            SetPicture(material, "_Craters", "moon-craters-normal");
            SetPicture(material, "_LandColor", "moon-color-land");
            SetPicture(material, "_BaseColor", "moon-color-base");
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            moonBase = MoonBase.Create(home);
            OrbShadows.Create();
            MoonSuns.Create(home);
            sunLight = AddLight(home, "Sunlight", LightRenderMode.ForcePixel);
            magentaLight = AddLight(home, "Magenta Light", LightRenderMode.ForceVertex); // the cheap way: these two are faint
            cyanLight = AddLight(home, "Cyan Light", LightRenderMode.ForceVertex);
        }

        void LateUpdate()
        {
            // The land is built in room coordinates, so it can't be anywhere else.
            if (transform.localToWorldMatrix != Matrix4x4.identity)
            {
                transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                transform.localScale = Vector3.one;
            }
            if (moonBase == null || ground != this) return;
            if (!Application.isPlaying) DecorationShadows.Find(gameObject.scene.GetRootGameObjects()); // you may have moved one
            Shine();
        }

        static void Shine()
        {
            float hand = MinuteHand(DateTime.Now); // every frame, so the shadows never jump
            moonBase.Light(hand, SunHeight);
            OrbShadows.Draw(hand, OrbLightHeight);
            DecorationShadows.Draw(hand, SunHeight);
            SetLight("_MoonSun", sunLight, hand, SunHeight, SunColor, SunPower);
            SetLight("_MoonMagenta", magentaLight, hand + MagentaBearing, MagentaHeight, MagentaColor, MagentaPower);
            SetLight("_MoonCyan", cyanLight, hand + CyanBearing, CyanHeight, CyanColor, CyanPower);
        }

        // ---------------- in the Editor ----------------
        // While you edit the scene, the same moon stands in it as when the app runs, on a hidden
        // object that is never saved. When the app starts, it is taken away and built afresh.

        void OnEnable()
        {
            if (!Application.isPlaying) ShowPreview();
        }

        void OnDisable()
        {
            if (preview != null && ground == this) RemovePreview();
        }

        /// <summary>Builds the Editor's moon again, after one of its files has changed.</summary>
        public static void RefreshPreview()
        {
            if (preview != null && ground != null && !Application.isPlaying) ground.ShowPreview();
        }

        void ShowPreview()
        {
#if UNITY_EDITOR
            if (UnityEditor.BuildPipeline.isBuildingPlayer) return;
            RemovePreview();
            ground = this;
            preview = new GameObject("Moon Preview") { hideFlags = HideFlags.HideAndDontSave };
            Build(preview.transform);
            // Things dragged into the scene land on whatever has a collider.
            foreach (var filter in preview.GetComponentsInChildren<MeshFilter>())
                if (filter.name != MoonSuns.ObjectName) filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            foreach (var part in preview.GetComponentsInChildren<Transform>()) part.gameObject.hideFlags = HideFlags.HideAndDontSave;
            UnityEditor.SceneVisibilityManager.instance.DisablePicking(preview, true); // so that clicks select the decorations
            Shader.SetGlobalVector("_MonolithShade", Vector4.zero); // it may have been out when you last pressed Stop
            // The scene may still be opening here, so the decorations' shadows wait for the first LateUpdate.
            DecorationShadows.Find(new GameObject[0]);
            if (moonBase != null) Shine();
            UnityEditor.EditorApplication.delayCall += UnityEditor.EditorApplication.QueuePlayerLoopUpdate;
#endif
        }

        static void RemovePreview()
        {
            if (preview != null)
            {
                DestroyImmediate(preview);
                DecorationShadows.Release();
            }
            preview = null;
            foreach (var thing in made) if (thing != null) DestroyImmediate(thing);
            made.Clear();
        }

        /// <summary>
        /// Pass every mesh, texture and material made for the moon through here. In the Editor, Unity would
        /// otherwise clear away some that are in use, and leave others behind.
        /// </summary>
        public static T Made<T>(T thing) where T : UnityEngine.Object
        {
            if (Application.isPlaying) return thing;
            thing.hideFlags = HideFlags.HideAndDontSave;
            made.Add(thing);
            return thing;
        }

        /// <summary>Hands a finished mesh to the graphics chip. Only the Editor keeps a copy, for the colliders.</summary>
        public static Mesh Finished(Mesh mesh)
        {
            mesh.RecalculateBounds();
            mesh.UploadMeshData(Application.isPlaying);
            return Made(mesh);
        }

        // ---------------- the lights and pictures ----------------

        static void SetPicture(Material material, string property, string file)
        {
            var picture = Resources.Load<Texture2D>("EnsoMoon/" + file);
            if (picture != null) material.SetTexture(property, picture); // without it, the shader uses plain middle gray
            else Debug.LogWarning("[Enso] " + file + ".png is missing from Resources/EnsoMoon.");
        }

        /// <summary>Degrees clockwise from 12. Creeps along with the seconds instead of ticking.</summary>
        public static float MinuteHand(DateTime time) => (float)(time.TimeOfDay.TotalMinutes % 60 * 6);

        /// <summary>Points toward something at this bearing (0 = straight ahead, 90 = right) and height above the horizon.</summary>
        public static Vector3 Toward(float bearing, float height)
        {
            float b = bearing * Mathf.Deg2Rad, h = height * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(b) * Mathf.Cos(h), Mathf.Sin(h), Mathf.Cos(b) * Mathf.Cos(h));
        }

        /// <summary>An ordinary light, which the ground and the app's own things ignore. It lights decorations with Unity's Standard material.</summary>
        static Light AddLight(Transform home, string name, LightRenderMode mode)
        {
            var go = new GameObject(name);
            go.transform.SetParent(home, false);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.None;
            light.renderMode = mode;
            return light;
        }

        static void SetLight(string name, Light forDecorations, float bearing, float height, Color color, float power)
        {
            Vector3 toward = Toward(bearing, height);
            forDecorations.transform.rotation = Quaternion.LookRotation(-toward);
            forDecorations.color = color;
            forDecorations.intensity = Mathf.LinearToGammaSpace(power * DecorationPower); // Unity turns it back
            Shader.SetGlobalVector(name + "Dir", toward);
            Color c = color.linear * power;
            Shader.SetGlobalVector(name + "Color", new Vector4(c.r, c.g, c.b, 1));
        }

        /// <summary>The top of the door of the hatch at this hour, 1 to 12, on a clock lying on the floor. It stays there while the base is hidden.</summary>
        public static Vector3 HatchAt(int hour) => moonBase != null ? moonBase.HatchAt(hour) : MoonBase.UsualHatchAt(hour);

        /// <summary>The top of Hatch 6's door, where the monolith comes out.</summary>
        public static Vector3 GuideHatch => HatchAt(6);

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
            return Finished(mesh);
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
            return Made(tex);
        }
    }
}
