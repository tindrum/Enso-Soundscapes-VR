// Enso Soundscapes (Unity port) — shadows of the decorations on the moon: of every
// model placed in the Enso scene. They come from the main light, the low yellow sun.
//
// The graphics chip draws the models as that light sees them, into a picture that holds
// how far along the light each one is. The moon's shader (MoonLight.cginc) looks up each
// point of the ground there: whatever lies farther along than a model is in its shadow.
//
// The light creeps along with the minute hand, so the picture is drawn again twice a
// second. Models can be heavy, so each drawing is spread over several frames, on a second
// picture that takes over once it is finished.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Enso.UnityApp
{
    public static class DecorationShadows
    {
        const int Width = 2048, Height = 512;       // pixels, spread over all the decorations together
        const int TrianglesPerFrame = 60000;        // goes over it only for a single part with more than this
        const float DegreesBetweenDrawings = 0.05f; // the minute hand takes half a second
        const float Bias = 0.05f;                   // meters behind a model before its shadow starts
        const float Nothing = 1000f;                // stands for "no model here"

        struct Part { public Renderer Renderer; public Mesh Mesh; public int Submesh, Triangles; }

        static readonly List<Part> parts = new List<Part>();
        static readonly RenderTexture[] maps = new RenderTexture[2];
        static readonly int AcrossId = Shader.PropertyToID("_DecorationAcross"), UpId = Shader.PropertyToID("_DecorationUp"),
            AlongId = Shader.PropertyToID("_DecorationAlong"), MapId = Shader.PropertyToID("_DecorationShadow"),
            MapSizeId = Shader.PropertyToID("_DecorationShadowSize"),
            DrawAcrossId = Shader.PropertyToID("_Across"), DrawUpId = Shader.PropertyToID("_Up"), DrawAlongId = Shader.PropertyToID("_Along");

        static Material material;
        static CommandBuffer commands;
        static Bounds bounds;
        static int next, shown;     // the part to draw next, and which picture the ground uses
        static bool ready;          // that picture has been drawn
        static float drawnBearing;
        static bool hidden;

        /// <summary>The decorations are out of sight, so the ground is without their shadows.</summary>
        public static bool Hidden
        {
            set
            {
                hidden = value;
                ShowOnGround();
            }
        }

        /// <summary>
        /// Call when the scene opens, with the objects at the top of its hierarchy. Models with
        /// "Cast Shadows" off are left out.
        /// </summary>
        public static void Find(IEnumerable<GameObject> roots)
        {
            parts.Clear();
            ready = false;
            next = 0;
            drawnBearing = float.NaN;
            foreach (var root in roots)
            {
                if (root == null || (root.hideFlags & HideFlags.DontSave) != 0 || root.GetComponentInChildren<PopOutPanel>(true) != null) continue; // panels cast no shadow
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!renderer.enabled || renderer.shadowCastingMode == ShadowCastingMode.Off) continue;
                    var filter = renderer.GetComponent<MeshFilter>();
                    if (filter == null || filter.sharedMesh == null) continue;
                    if (parts.Count == 0) bounds = renderer.bounds; else bounds.Encapsulate(renderer.bounds);
                    // Unity joins the meshes of objects marked static. Each then owns only some of the joint mesh's parts.
                    var mesh = filter.sharedMesh;
                    int first = renderer.isPartOfStaticBatch ? renderer.subMeshStartIndex : 0;
                    int last = renderer.isPartOfStaticBatch ? first + renderer.sharedMaterials.Length : mesh.subMeshCount;
                    for (int i = first; i < Mathf.Min(last, mesh.subMeshCount); i++)
                        if (mesh.GetTopology(i) == MeshTopology.Triangles)
                            parts.Add(new Part { Renderer = renderer, Mesh = mesh, Submesh = i, Triangles = (int)(mesh.GetIndexCount(i) / 3) });
                }
            }
            Shader.SetGlobalVector(MapSizeId, Vector4.zero); // no shadows until the first picture is ready
            if (parts.Count == 0) return;
            if (material == null)
            {
                var shader = Resources.Load<Shader>("EnsoDecorationShadow");
                if (shader == null) { Debug.LogError("[Enso] The decorations' shadow shader is missing from Resources."); parts.Clear(); return; }
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            for (int i = 0; i < maps.Length; i++)
                if (maps[i] == null)
                    maps[i] = new RenderTexture(Width, Height, 24, RenderTextureFormat.RHalf, RenderTextureReadWrite.Linear)
                    {
                        name = "Decoration Shadows", hideFlags = HideFlags.HideAndDontSave,
                        wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point
                    };
            commands ??= new CommandBuffer { name = "Decoration Shadows" };
        }

        /// <summary>Gives back the pictures. Find makes them again.</summary>
        public static void Release()
        {
            parts.Clear();
            for (int i = 0; i < maps.Length; i++) if (maps[i] != null) { Object.DestroyImmediate(maps[i]); maps[i] = null; }
            if (material != null) Object.DestroyImmediate(material);
            material = null;
        }

        /// <summary>Call every frame with where the main light is, in degrees.</summary>
        public static void Draw(float bearing, float height)
        {
            if (parts.Count == 0) return;
            if (next == 0 && (!ready || !maps[shown].IsCreated() || Mathf.Abs(Mathf.DeltaAngle(bearing, drawnBearing)) >= DegreesBetweenDrawings))
            {
                drawnBearing = bearing;
                View(bearing, height, out Vector4 a, out Vector4 u, out Vector4 l);
                material.SetVector(DrawAcrossId, a);
                material.SetVector(DrawUpId, u);
                material.SetVector(DrawAlongId, l);
                DrawParts(true);
            }
            else if (next > 0) DrawParts(false);
            if (!ready) return;

            // The ground looks at the picture from where the light is now, not from where it was when
            // the picture was drawn. That turns the shadow smoothly in between.
            View(bearing, height, out Vector4 across, out Vector4 up, out Vector4 along);
            Shader.SetGlobalVector(AcrossId, across);
            Shader.SetGlobalVector(UpId, up);
            Shader.SetGlobalVector(AlongId, along);
        }

        static void DrawParts(bool start)
        {
            var target = maps[1 - shown];
            commands.Clear();
            commands.SetRenderTarget(target);
            if (start) commands.ClearRenderTarget(true, true, new Color(Nothing, 0, 0, 0));
            int triangles = 0;
            // The very first picture is drawn at once, and so is every one while the scene is being edited.
            while (next < parts.Count && (!ready || triangles == 0 || triangles + parts[next].Triangles <= TrianglesPerFrame))
            {
                var part = parts[next++];
                if (part.Renderer == null || part.Mesh == null) continue; // deleted since
                triangles += part.Triangles;
                commands.DrawMesh(part.Mesh, part.Renderer.isPartOfStaticBatch ? Matrix4x4.identity : part.Renderer.localToWorldMatrix, material, part.Submesh, 0);
            }
            var before = RenderTexture.active;
            Graphics.ExecuteCommandBuffer(commands);
            RenderTexture.active = before;
            if (next < parts.Count) return;

            next = 0;
            shown = 1 - shown;
            ready = true;
            Shader.SetGlobalTexture(MapId, target);
            ShowOnGround();
        }

        static void ShowOnGround() =>
            Shader.SetGlobalVector(MapSizeId, ready && !hidden ? new Vector4(Width, Height, Bias / Depth, 1) : Vector4.zero);

        static float Depth => 2 * Reach.magnitude; // meters from the near side of the picture to the far side
        static Vector2 Reach => new Vector2(new Vector2(bounds.extents.x, bounds.extents.z).magnitude, bounds.extents.y);

        /// <summary>From a place in the room to a place in the picture: across and up it, and how far along the light. All go from 0 to 1.</summary>
        static void View(float bearing, float height, out Vector4 across, out Vector4 up, out Vector4 along)
        {
            float b = bearing * Mathf.Deg2Rad, h = height * Mathf.Deg2Rad;
            // The same size at every bearing, and a little larger than needed, so that the border stays empty.
            Vector2 reach = Reach;
            float halfWidth = reach.x * 1.02f + 0.05f, halfHeight = (reach.y * Mathf.Cos(h) + reach.x * Mathf.Sin(h)) * 1.02f + 0.05f;
            across = Axis(new Vector3(Mathf.Cos(b), 0, -Mathf.Sin(b)), 2 * halfWidth);
            up = Axis(new Vector3(-Mathf.Sin(b) * Mathf.Sin(h), Mathf.Cos(h), -Mathf.Cos(b) * Mathf.Sin(h)), 2 * halfHeight);
            along = Axis(MoonGround.Toward(bearing, height) * -1f, Depth);
        }

        static Vector4 Axis(Vector3 direction, float meters)
        {
            direction /= meters;
            return new Vector4(direction.x, direction.y, direction.z, 0.5f - Vector3.Dot(direction, bounds.center));
        }
    }
}
