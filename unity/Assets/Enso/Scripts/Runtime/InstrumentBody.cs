// Enso Soundscapes (Unity port) — the shape of a sound orb: a round metal
// instrument with a thick wall and a glass ball in the middle. It is a Blender model,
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
        /// <summary>The middle of the ring of notes, how far it stands in front of the instrument's middle, and its outer edge, in meters.</summary>
        public const float PlateRadius = Radius * 0.62f, PlateFront = Radius * 0.07f, PlateOuter = Radius * 0.89f;
        /// <summary>How far the wall reaches behind the instrument's middle, in meters.</summary>
        public const float WallBack = Radius * 0.42f;

        /// <summary>Material names in Blender, in the order of the part numbers in Instrument.cginc.</summary>
        static readonly string[] Parts = { "Core", "Metal", "Plates", "Wall", "Back" };
        // The FBX arrives facing backwards, like the moon base.
        static readonly Matrix4x4 FromBlender = Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0));
        const int DiscSides = 32, Notes = 2; // Notes: the part that is see-through
        const int GelQueue = 2990;           // before the letters, which stand in front of it
        static Mesh shape;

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

        /// <summary>The model as one mesh, with its radius as the unit and each part's number in UV.x.</summary>
        static Mesh Load()
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var parts = new List<Vector2>();
            List<int> solid = new List<int>(), gel = new List<int>();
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
                var materials = filter.TryGetComponent(out MeshRenderer look) ? look.sharedMaterials : new Material[0];
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    string name = sub < materials.Length && materials[sub] != null ? materials[sub].name : "";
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
                    int[] corners = mesh.GetTriangles(sub);
                    for (int i = 0; i < corners.Length; i += 3)
                    {
                        tris.Add(first + corners[i]);
                        tris.Add(first + corners[mirrored ? i + 2 : i + 1]);
                        tris.Add(first + corners[mirrored ? i + 1 : i + 2]);
                    }
                }
            }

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

        /// <summary>Something to point at, as wide as the instrument, from one depth to another. Its front is at negative depth.</summary>
        public static Collider Disc(Transform parent, string name, float front, float back)
        {
            var verts = new Vector3[DiscSides * 2];
            var tris = new List<int>();
            for (int i = 0; i < DiscSides; i++)
            {
                float a = i * 2 * Mathf.PI / DiscSides;
                verts[i] = new Vector3(Mathf.Sin(a) * Radius, Mathf.Cos(a) * Radius, front);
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
