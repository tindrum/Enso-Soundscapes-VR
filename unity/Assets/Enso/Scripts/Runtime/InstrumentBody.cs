// Enso Soundscapes (Unity port) — the shape of a sound orb: a round metal
// instrument with a thick wall and a flat gauge in the middle. It is a Blender model,
// unity/Models/sound-orb.blend, exported to Resources/EnsoInstrument/sound-orb.fbx. All six share it.
// EnsoInstrument.shader draws it, and picks the look of each part by its material's name in Blender.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    public static class InstrumentBody
    {
        // These follow the model. Instrument.cginc also has the core and the plates.
        /// <summary>The size of the whole instrument and of its core, in meters.</summary>
        public const float Radius = 0.2f, CoreRadius = Radius * 0.27f;
        /// <summary>The middle of the ring of notes, and how far it stands in front of the instrument's middle, in meters.</summary>
        public const float PlateRadius = Radius * 0.62f, PlateFront = Radius * 0.07f;
        /// <summary>How far the wall reaches behind the instrument's middle, in meters.</summary>
        public const float WallBack = Radius * 0.42f;
        /// <summary>How far the rims reach in front of and behind the orb's middle.</summary>
        public const float RimFront = Radius * 0.14f, RimBack = Radius * 0.44f;

        /// <summary>Material names in Blender, in the order of the part numbers in Instrument.cginc.</summary>
        static readonly string[] Parts = { "Core", "Metal", "Plates", "Wall", "Back" };
        // The FBX arrives facing backwards, like the moon base.
        static readonly Matrix4x4 FromBlender = Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0));
        const int DiscSides = 32, Notes = 2; // Notes: the part that is see-through
        const int GelQueue = 2990;           // before the letters, which stand in front of it
        const string SnapRingName = "Snap ring";    // the material of the snap indication rings
        const float SnapRingMiddle = 0.14f;         // an edge in front of this depth is the front one
        const float GlowRadius = 0.17f;             // of the soft glow round a snap ring
        const int GlowSides = 96, GlowSteps = 14;
        /// <summary>Material names of the controls on the sides, in the order of the part numbers in Control.cginc.</summary>
        static readonly string[] ControlParts = { "Panel black", "Knob gray", "Color cap", "Slider black", "Label white", "Switch metal", "Switch tip", "Switch blue" };
        const int SeeThroughControl = 7, ControlGlow = 8; // the first part number that is see-through, and the one of GlowBall
        /// <summary>The objects in the model that the app moves. The other controls are one shape, which stays where it is.</summary>
        static readonly string[] Moving = { "Octave knob", "Volume slider", "Switch lever", "Switch cover" };
        public const string StillControls = "Still controls";
        const float GlowBallRadius = 0.09f;
        static readonly Dictionary<string, ControlMesh> controls = new Dictionary<string, ControlMesh>();
        /// <summary>The boxes that the controls stand on, in the orb's radius.</summary>
        public static readonly List<Bounds> Panels = new List<Bounds>();
        /// <summary>What the volume slider runs along, in the orb's radius.</summary>
        public static Bounds VolumeSlot { get; private set; }
        static Mesh shape;
        static readonly Mesh[] snapRings = new Mesh[2]; // front, back

        /// <summary>Returns two materials: one for the metal and the core, and one for the notes, which are see-through.</summary>
        public static Material[] Create(Transform parent)
        {
            if (shape == null) shape = Load();
            var go = new GameObject("Body");
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * Radius;
            go.AddComponent<MeshFilter>().sharedMesh = shape;
            var shader = Resources.Load<Shader>("EnsoInstrument");
            if (shader == null) Debug.LogWarning("[Enso] EnsoInstrument shader not found, so the sound orbs are plain.");
            var solid = shader != null ? new Material(shader) : Ui3D.Unlit(Color.gray);
            var gel = shader != null ? new Material(shader) : Ui3D.Unlit(Color.gray);
            gel.SetFloat("_Source", (float)UnityEngine.Rendering.BlendMode.One);
            gel.SetFloat("_Depth", 0);
            gel.SetFloat("_Sides", (float)UnityEngine.Rendering.CullMode.Off);
            gel.renderQueue = GelQueue;
            var mats = new[] { solid, gel };
            go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            return mats;
        }

        /// <summary>The snap indication ring on the front or back edge, with a tube round it for its glow. UV.x is 0 on the ring and 1 on the tube.</summary>
        public static Mesh SnapRingShape(bool front)
        {
            if (shape == null) shape = Load();
            return snapRings[front ? 0 : 1];
        }

        sealed class ControlMesh
        {
            public readonly List<Vector3> Verts = new List<Vector3>(), Normals = new List<Vector3>();
            public readonly List<Vector2> Parts = new List<Vector2>();
            public readonly List<int> Solid = new List<int>(), Clear = new List<int>();
            public Vector3 Pivot;
            public Mesh Mesh;
        }

        /// <summary>One of the controls that move, by its name in the model, or StillControls. Its size is in the orb's radius, and it is measured from its pivot.</summary>
        public static Mesh ControlShape(string name)
        {
            if (shape == null) shape = Load();
            if (!controls.TryGetValue(name, out var c))
            {
                Debug.LogWarning("[Enso] The sound orb model has no object named \"" + name + "\", so that control can't be seen.");
                controls[name] = c = new ControlMesh();
            }
            if (c.Mesh != null) return c.Mesh;
            c.Mesh = new Mesh { name = name, subMeshCount = 2 };
            c.Mesh.SetVertices(c.Verts);
            c.Mesh.SetNormals(c.Normals);
            c.Mesh.SetUVs(0, c.Parts);
            c.Mesh.subMeshCount = 2;
            c.Mesh.SetTriangles(c.Solid, 0);
            c.Mesh.SetTriangles(c.Clear, 1);
            c.Mesh.RecalculateBounds();
            return c.Mesh;
        }

        /// <summary>Where that control's origin is, in the orb's radius.</summary>
        public static Vector3 ControlPivot(string name) => controls.TryGetValue(name, out var c) ? c.Pivot : Vector3.zero;

        /// <summary>A soft ball of light for the tip of the switch.</summary>
        public static Mesh GlowBall
        {
            get
            {
                const string name = "Glow";
                if (controls.ContainsKey(name)) return ControlShape(name);
                var c = controls[name] = new ControlMesh();
                const int around = 20, down = 10;
                for (int i = 0; i <= around; i++)
                    for (int k = 0; k <= down; k++)
                    {
                        float a = i * 2 * Mathf.PI / around, b = k * Mathf.PI / down;
                        var n = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a));
                        c.Verts.Add(n * GlowBallRadius);
                        c.Normals.Add(n);
                        c.Parts.Add(new Vector2(ControlGlow, 0));
                        if (i == around || k == down) continue;
                        int at = i * (down + 1) + k, next = at + down + 1;
                        c.Clear.AddRange(new[] { at, next, next + 1, at, next + 1, at + 1 });
                    }
                return ControlShape(name);
            }
        }

        /// <summary>The model as one mesh, with its radius as the unit and each part's number in UV.x.</summary>
        static Mesh Load()
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var parts = new List<Vector2>();
            List<int> solid = new List<int>(), gel = new List<int>();
            var ringVerts = new[] { new List<Vector3>(), new List<Vector3>() };
            var ringNormals = new[] { new List<Vector3>(), new List<Vector3>() };
            var ringTris = new[] { new List<int>(), new List<int>() };
            var model = Resources.Load<GameObject>("EnsoInstrument/sound-orb");
            if (model == null) Debug.LogError("[Enso] sound-orb.fbx is missing from Resources/EnsoInstrument, so the sound orbs can't be seen.");
            else foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                if (mesh == null) continue;
                if (!mesh.isReadable)
                {
                    Debug.LogError("[Enso] Turn on Read/Write in the import settings of sound-orb.fbx.");
                    break;
                }
                Matrix4x4 place = Matrix4x4.Scale(Vector3.one / Radius) * FromBlender * filter.transform.localToWorldMatrix;
                Matrix4x4 turn = place.inverse.transpose;
                bool mirrored = place.determinant < 0;
                Vector3[] at = mesh.vertices, way = mesh.normals;
                bool control = false; // whether it has any of the materials for controls
                var materials = filter.TryGetComponent(out MeshRenderer look) ? look.sharedMaterials : new Material[0];
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    string name = sub < materials.Length && materials[sub] != null ? materials[sub].name : "";
                    int[] corners = mesh.GetTriangles(sub);
                    if (name.StartsWith(SnapRingName, StringComparison.Ordinal))
                    {
                        for (int i = 0; i < corners.Length; i += 3)
                        {
                            Vector3 a = place.MultiplyPoint3x4(at[corners[i]]), b = place.MultiplyPoint3x4(at[corners[i + 1]]), c = place.MultiplyPoint3x4(at[corners[i + 2]]);
                            int which = (a.z + b.z + c.z) / 3 < SnapRingMiddle ? 0 : 1;
                            int next = ringVerts[which].Count;
                            ringVerts[which].AddRange(new[] { a, b, c });
                            for (int k = 0; k < 3; k++) ringNormals[which].Add(turn.MultiplyVector(way[corners[i + k]]).normalized);
                            ringTris[which].AddRange(mirrored ? new[] { next, next + 2, next + 1 } : new[] { next, next + 1, next + 2 });
                        }
                        continue;
                    }
                    int kind = Array.FindIndex(ControlParts, p => name.StartsWith(p, StringComparison.Ordinal));
                    if (kind >= 0)
                    {
                        control = true;
                        string own = Array.IndexOf(Moving, filter.name) >= 0 ? filter.name : StillControls;
                        if (!controls.TryGetValue(own, out var c)) controls[own] = c = new ControlMesh();
                        if (own != StillControls) c.Pivot = place.MultiplyPoint3x4(Vector3.zero);
                        var list = kind >= SeeThroughControl ? c.Clear : c.Solid;
                        for (int i = 0; i < corners.Length; i += 3)
                        {
                            for (int k = 0; k < 3; k++)
                            {
                                int corner = corners[mirrored ? i + 2 - k : i + k];
                                list.Add(c.Verts.Count);
                                c.Verts.Add(place.MultiplyPoint3x4(at[corner]) - c.Pivot);
                                c.Normals.Add(turn.MultiplyVector(way[corner]).normalized);
                                c.Parts.Add(new Vector2(kind, 0));
                            }
                        }
                        continue;
                    }
                    int part = Array.FindIndex(Parts, p => name.StartsWith(p, StringComparison.Ordinal));
                    if (part < 0)
                    {
                        Debug.LogWarning("[Enso] \"" + filter.name + "\" in the sound orb model has the material \"" + name + "\", which the app doesn't know, so it looks like plain metal.");
                        part = 1;
                    }
                    int first = verts.Count;
                    for (int i = 0; i < at.Length; i++)
                    {
                        verts.Add(place.MultiplyPoint3x4(at[i]));
                        normals.Add(turn.MultiplyVector(way[i]).normalized);
                        parts.Add(new Vector2(part, 0));
                    }
                    var tris = part == Notes ? gel : solid;
                    for (int i = 0; i < corners.Length; i += 3)
                    {
                        tris.Add(first + corners[i]);
                        tris.Add(first + corners[mirrored ? i + 2 : i + 1]);
                        tris.Add(first + corners[mirrored ? i + 1 : i + 2]);
                    }
                }
                if (!control || at.Length == 0) continue;
                var size = new Bounds(place.MultiplyPoint3x4(at[0]), Vector3.zero);
                foreach (var v in at) size.Encapsulate(place.MultiplyPoint3x4(v));
                if (filter.name == "Octave panel" || filter.name == "Volume panel") Panels.Add(size);
                if (filter.name == "Volume slot") VolumeSlot = size;
            }

            for (int i = 0; i < 2; i++) snapRings[i] = WithGlow(ringVerts[i], ringNormals[i], ringTris[i]);

            var whole = new Mesh { name = "Instrument", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            whole.SetVertices(verts);
            whole.SetNormals(normals);
            whole.SetUVs(0, parts);
            whole.subMeshCount = 2;
            whole.SetTriangles(solid, 0);
            whole.SetTriangles(gel, 1);
            whole.RecalculateBounds();
            return whole;
        }

        /// <summary>Adds a tube round a ring, as wide as its glow.</summary>
        static Mesh WithGlow(List<Vector3> verts, List<Vector3> normals, List<int> tris)
        {
            var mesh = new Mesh { name = "Snap ring" };
            int ring = verts.Count;
            if (ring == 0) return mesh; // it isn't in the model
            float wide = 0, depth = 0;
            foreach (var v in verts)
            {
                wide += new Vector2(v.x, v.y).magnitude / ring;
                depth += v.z / ring;
            }
            for (int i = 0; i <= GlowSides; i++)
                for (int k = 0; k <= GlowSteps; k++)
                {
                    float a = i * 2 * Mathf.PI / GlowSides, b = k * 2 * Mathf.PI / GlowSteps;
                    var normal = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b));
                    verts.Add(new Vector3(Mathf.Sin(a) * wide, Mathf.Cos(a) * wide, depth) + normal * GlowRadius);
                    normals.Add(normal);
                    if (i == GlowSides || k == GlowSteps) continue;
                    int at = ring + i * (GlowSteps + 1) + k, over = at + GlowSteps + 1;
                    tris.AddRange(new[] { at, at + 1, over + 1, at, over + 1, over });
                }
            var parts = new Vector2[verts.Count];
            for (int i = ring; i < parts.Length; i++) parts[i] = new Vector2(1, 0);
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.uv = parts;
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Something to point at, this wide, from one depth to another. Its front is at negative depth.</summary>
        public static Collider Disc(Transform parent, string name, float radius, float front, float back)
        {
            var verts = new Vector3[DiscSides * 2];
            var tris = new List<int>();
            for (int i = 0; i < DiscSides; i++)
            {
                float a = i * 2 * Mathf.PI / DiscSides;
                verts[i] = new Vector3(Mathf.Sin(a) * radius, Mathf.Cos(a) * radius, front);
                verts[i + DiscSides] = new Vector3(verts[i].x, verts[i].y, back);
                int j = (i + 1) % DiscSides;
                tris.AddRange(new[] { i, i + DiscSides, j + DiscSides, i, j + DiscSides, j });
                if (i > 0 && i < DiscSides - 1) tris.AddRange(new[] { 0, i, i + 1, DiscSides, DiscSides + i + 1, DiscSides + i });
            }
            var mesh = new Mesh { name = name, vertices = verts, triangles = tris.ToArray() };
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var hit = go.AddComponent<MeshCollider>();
            hit.convex = true;
            hit.sharedMesh = mesh;
            return hit;
        }
    }
}
