// Enso Soundscapes (Unity port) — Moonbase Alpha in low relief on the ground
// around you. Its shapes come from Resources/EnsoMoon/moonbase-alpha.fbx, which is
// exported from Models/moonbase-alpha.blend: edit that in Blender, not this file. Only Hatches 3, 6
// and 9 are made here, as copies of Hatch 12.
// The whole model is joined into one mesh. Parts with the material "Moon base" are colored
// by the picture Resources/EnsoMoon/moonbase-color.png, others by their own base color.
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
        // Blender's FBX files come into Unity facing backwards. Half a turn puts
        // Blender's +Y (north on the base) straight ahead of where you start.
        static readonly Matrix4x4 FromBlender = Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0));

        // ---- the shadow map: a square centered on the base ----
        const int MapSize = 512;
        const float MapHalf = 3.3f;                     // meters from the middle to its edge
        const float LeastTop = 0.2f;                    // meters a full-brightness pixel stands for, or more if the base is taller
        const int RowsPerFrame = 64;
        const float DegreesBetweenSweeps = 0.05f;       // the minute hand takes half a second

        /// <summary>The ground has to be level out to here for the base to sit on it.</summary>
        public const float LevelRadius = MapHalf * 1.42f;

        /// <summary>Meters from the middle to the circle round the edge of the base, where the panels and the sound orbs start. The farthest
        /// building ends at 2.15 m. Only the thin tubes, the launch pads and the small stores at their ends reach farther out.</summary>
        public const float CityEdge = 2.35f;

        // ---- the hatches, by their hour on a clock lying on the floor. Hatch 12 is found by the name of its door, so
        // that it can be moved in Blender. The others are copies of it, unless the model has a door named for that hour ----
        const string HatchParts = "Hatch 12 ", ApronPart = "Hatch 12 Apron";
        static string DoorName(int hour) => "Hatch " + hour + " Door";
        /// <summary>The middle of the top of each door, in the free places nearest to those hours.</summary>
        static readonly Dictionary<int, Vector3> usualHatches = new Dictionary<int, Vector3>
        {
            { 12, new Vector3(0, 0.059f, 1.245f) }, { 3, new Vector3(1.69f, 0.059f, 0) }, { 6, new Vector3(0, 0.059f, -1.43f) }, { 9, new Vector3(-1.3f, 0.059f, 0) }
        };
        const int TubeHour = 9;                 // a travel tube runs under this one,
        const float ApronOverTube = 2.1f;       // so its apron is this many times as thick
        const float ElsewhereOut = 1.43f;       // meters from the middle, for an hour that has no hatch
        readonly Dictionary<int, Vector3> hatches = new Dictionary<int, Vector3>();
        readonly List<int> copied = new List<int>();

        /// <summary>The middle of the top of the door at this hour, 1 to 12, or a place on the ground if there is none.</summary>
        public Vector3 HatchAt(int hour) => hatches.TryGetValue(hour, out Vector3 at) ? at : UsualHatchAt(hour);
        public static Vector3 UsualHatchAt(int hour) => usualHatches.TryGetValue(hour, out Vector3 at) ? at : Outward(hour) * ElsewhereOut;
        static Vector3 Outward(int hour) => Quaternion.Euler(0, hour * 30, 0) * Vector3.forward;

        // The copies' lettering, in the same places and as tall as Hatch 12's. Meters from the middle of the door, outward.
        const float LabelOut = 0.188f, ApronHeight = 0.012f, LabelAbove = 0.0025f, LabelSize = 0.078f, NumberSize = 0.054f, CapitalHeight = 0.72f;

        readonly float[] heights = new float[MapSize * MapSize];    // top of the base
        readonly float[] shadowTop = new float[MapSize * MapSize];
        readonly byte[] pixels = new byte[MapSize * MapSize];
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();            // alpha 1 = shows the picture
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> tris = new List<int>();
        float mapTop = LeastTop, top, reach;
        Texture2D map;
        float sweepBearing = float.NaN, sweepDrop;
        Vector2 sweepDir;
        int sweepRow = MapSize;

        public static MoonBase Create(Transform parent)
        {
            var b = new MoonBase();
            var model = Resources.Load<GameObject>("EnsoMoon/moonbase-alpha");
            if (model == null) Debug.LogError("[Enso] moonbase-alpha.fbx is missing from Resources/EnsoMoon.");
            else b.Add(model);
            var template = Resources.Load<Material>("EnsoMaterials/EnsoMoonBase");
            if (template == null) Debug.LogError("[Enso] The moon base's material is missing from Resources.");
            var go = new GameObject("Moonbase Alpha");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = b.BuildMesh();
            go.AddComponent<MeshRenderer>().sharedMaterial = template;
            var picture = Resources.Load<Texture2D>("EnsoMoon/moonbase-color");
            if (picture != null) Shader.SetGlobalTexture("_MoonBasePicture", picture);
            else Debug.LogWarning("[Enso] moonbase-color.png is missing from Resources/EnsoMoon.");
            Shader.SetGlobalFloat("_MoonBasePainted", picture != null ? 1 : 0);

            if (Application.isPlaying) // lettering needs the app running
                foreach (int hour in b.copied)
                {
                    Vector3 door = b.hatches[hour], label = door + Outward(hour) * LabelOut;
                    label.y = ApronHeight * (hour == TubeHour ? ApronOverTube : 1) + LabelAbove;
                    AddLettering(go.transform, hour.ToString(), NumberSize, door + Vector3.up * 0.002f, Outward(hour));
                    AddLettering(go.transform, "HATCH " + hour, LabelSize, label, Outward(hour));
                }

            b.map = MoonGround.Made(new Texture2D(MapSize, MapSize, TextureFormat.R8, false, true)
            {
                name = "Moon Shadows", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            });
            Shader.SetGlobalTexture("_MoonShadow", b.map);
            Shader.SetGlobalVector("_MoonShadowScale", new Vector4(0.5f / MapHalf, b.mapTop, 1f / MapSize, 0));
            return b;
        }

        /// <summary>Lettering that lies flat, to be read by someone in the middle of the base who faces outward.</summary>
        static void AddLettering(Transform parent, string text, float size, Vector3 middle, Vector3 outward)
        {
            var letters = GuideLetters.Create(parent, "Lettering " + text, new Color(0.1f, 0.1f, 0.1f));
            letters.Set(GuideText.OneLine(text, size, Ink.Heading, GuideLetters.Advance));
            letters.transform.position = middle - outward * (size * CapitalHeight / 2);
            letters.transform.rotation = Quaternion.LookRotation(Vector3.down, outward);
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
            for (int i = 0; i < pixels.Length; i++) pixels[i] = (byte)(shadowTop[i] / mapTop * 255f + 0.5f);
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

        /// <summary>Joins every mesh in the model, wherever and however large it is placed, and draws it on the height map.</summary>
        void Add(GameObject model)
        {
            top = reach = 0;
            var parts = model.GetComponentsInChildren<MeshFilter>(true);
            foreach (var part in parts)
            {
                if (part.sharedMesh == null) continue;
                if (!part.sharedMesh.isReadable)
                {
                    Debug.LogError("[Enso] Turn on Read/Write in the import settings of moonbase-alpha.fbx.");
                    return;
                }
                Matrix4x4 place = FromBlender * part.transform.localToWorldMatrix;
                foreach (int hour in usualHatches.Keys)
                    if (part.name == DoorName(hour) && TopMiddle(part.sharedMesh, place, out Vector3 at)) hatches[hour] = at;
                AddPart(part, place);
            }
            if (!hatches.TryGetValue(12, out Vector3 original)) Debug.LogWarning("[Enso] The moon base has no part named " + DoorName(12) + ", so the panels hide at their usual places.");
            else foreach (var spot in usualHatches)
            {
                int hour = spot.Key;
                if (hatches.ContainsKey(hour)) continue;
                hatches[hour] = new Vector3(spot.Value.x, original.y, spot.Value.z);
                copied.Add(hour);
                Matrix4x4 across = Matrix4x4.Translate(hatches[hour]) * Matrix4x4.Rotate(Quaternion.Euler(0, hour * 30, 0)) * Matrix4x4.Translate(-original);
                foreach (var part in parts)
                {
                    if (part.sharedMesh == null || !part.name.StartsWith(HatchParts, System.StringComparison.Ordinal) || part.name.EndsWith("Label") || part.name.EndsWith("Number")) continue;
                    Matrix4x4 place = across * FromBlender * part.transform.localToWorldMatrix;
                    if (hour == TubeHour && part.name == ApronPart) place = Matrix4x4.Scale(new Vector3(1, ApronOverTube, 1)) * place;
                    AddPart(part, place);
                }
            }
            mapTop = Mathf.Max(LeastTop, top);
            if (reach > MapHalf) Debug.LogWarning("[Enso] Parts of the moon base are more than " + MapHalf + " m from the middle. They will cast no shadows.");
        }

        static bool TopMiddle(Mesh mesh, Matrix4x4 place, out Vector3 at)
        {
            at = default;
            Vector3[] corners = mesh.vertices;
            if (corners.Length == 0) return false;
            var door = new Bounds(place.MultiplyPoint3x4(corners[0]), Vector3.zero);
            foreach (var corner in corners) door.Encapsulate(place.MultiplyPoint3x4(corner));
            at = new Vector3(door.center.x, door.max.y, door.center.z);
            return true;
        }

        /// <summary>Adds one mesh of the model, moved by this matrix.</summary>
        void AddPart(MeshFilter filter, Matrix4x4 place)
        {
            var mesh = filter.sharedMesh;
            Matrix4x4 turn = place.inverse.transpose;
            bool mirrored = place.determinant < 0;
            Vector3[] from = mesh.vertices, fromNormals = mesh.normals;
            Vector2[] fromUvs = mesh.uv; // empty if the part was never unwrapped
            var renderer = filter.GetComponent<MeshRenderer>();
            Material[] materials = renderer != null ? renderer.sharedMaterials : new Material[0];
            for (int part = 0; part < mesh.subMeshCount; part++)
            {
                if (mesh.GetTopology(part) != MeshTopology.Triangles) continue;
                var material = part < materials.Length ? materials[part] : null;
                Color color = material != null && material.HasProperty("_Color") ? material.GetColor("_Color").linear : Color.white;
                bool painted = fromUvs.Length > 0 && material != null && material.HasProperty("_Painted") && material.GetFloat("_Painted") > 0.5f;
                color.a = painted ? 1 : 0;
                var added = new Dictionary<int, int>();
                int[] corners = mesh.GetTriangles(part);
                for (int t = 0; t < corners.Length; t += 3)
                {
                    int first = tris.Count;
                    for (int k = 0; k < 3; k++)
                    {
                        int corner = corners[t + (mirrored ? 2 - k : k)];
                        if (!added.TryGetValue(corner, out int v))
                        {
                            added[corner] = v = verts.Count;
                            Vector3 at = place.MultiplyPoint3x4(from[corner]);
                            verts.Add(at);
                            normals.Add(turn.MultiplyVector(fromNormals[corner]).normalized);
                            colors.Add(color);
                            uvs.Add(painted ? fromUvs[corner] : Vector2.zero);
                            top = Mathf.Max(top, at.y);
                            reach = Mathf.Max(reach, Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.z)));
                        }
                        tris.Add(v);
                    }
                    Raise(verts[tris[first]], verts[tris[first + 1]], verts[tris[first + 2]]);
                }
            }
        }

        /// <summary>Raises the height map to one triangle of the model. Whatever is under it counts as solid.</summary>
        void Raise(Vector3 a, Vector3 b, Vector3 c)
        {
            float area = (b.x - a.x) * (c.z - a.z) - (b.z - a.z) * (c.x - a.x);
            if (Mathf.Abs(area) < 1e-9f) return; // a wall
            const float texel = 2 * MapHalf / MapSize, edge = -1e-4f;
            int i0 = Texel(Mathf.Min(a.x, Mathf.Min(b.x, c.x))), i1 = Texel(Mathf.Max(a.x, Mathf.Max(b.x, c.x)));
            int j0 = Texel(Mathf.Min(a.z, Mathf.Min(b.z, c.z))), j1 = Texel(Mathf.Max(a.z, Mathf.Max(b.z, c.z)));
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    float x = (i + 0.5f) * texel - MapHalf - a.x, z = (j + 0.5f) * texel - MapHalf - a.z;
                    float toB = (x * (c.z - a.z) - z * (c.x - a.x)) / area, toC = (z * (b.x - a.x) - x * (b.z - a.z)) / area;
                    if (toB < edge || toC < edge || toB + toC > 1 - edge) continue;
                    float height = a.y + toB * (b.y - a.y) + toC * (c.y - a.y);
                    if (height > heights[j * MapSize + i]) heights[j * MapSize + i] = height;
                }
        }

        static int Texel(float meters) => Mathf.Clamp(Mathf.FloorToInt((meters / MapHalf + 1) * 0.5f * MapSize), 0, MapSize - 1);

        Mesh BuildMesh()
        {
            var mesh = new Mesh
            {
                name = "Moonbase Alpha", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, // room for detailed models
                vertices = verts.ToArray(), normals = normals.ToArray(), colors = colors.ToArray(),
                uv = uvs.ToArray(), triangles = tris.ToArray()
            };
            return MoonGround.Finished(mesh);
        }
    }
}
