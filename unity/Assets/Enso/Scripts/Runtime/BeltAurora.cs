// Enso Soundscapes (Unity port) — auroras where the belts of two planets overlap, and hot ones where a belt is caught in the energy beam:
// a few curtains of light in the space between them, each several thin sheets deep. EnsoAurora.shader waves and
// colors them. The charged particles there are dots that OrbitModel places.
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class BeltAurora
    {
        const int Curtains = 5, Sheets = 5, Segments = 24; // Aurora.cginc places the curtains by number

        readonly Transform parent;
        readonly Shader shader;
        readonly Mesh mesh;
        readonly List<MeshRenderer> shapes = new List<MeshRenderer>(); // made when first needed
        readonly List<Material> mats = new List<Material>();

        BeltAurora(Transform parent, Shader shader)
        {
            this.parent = parent;
            this.shader = shader;
            mesh = BuildMesh();
        }

        public static BeltAurora Create(Transform parent)
        {
            var shader = Resources.Load<Shader>("EnsoAurora");
            if (shader == null) Debug.LogWarning("[Enso] EnsoAurora shader not found, so there are no auroras between belts.");
            return new BeltAurora(parent, shader);
        }

        public void Dispose()
        {
            Object.Destroy(mesh);
            foreach (var m in mats) Object.Destroy(m);
        }

        public void Show(OrbitModel model)
        {
            if (shader == null) return;
            for (int i = 0; i < model.MeetingCount; i++)
            {
                if (i == shapes.Count) Add();
                var m = model.Meetings[i];
                var t = shapes[i].transform;
                t.localPosition = m.Middle;
                t.localRotation = Quaternion.LookRotation(m.Along);
                t.localScale = new Vector3(m.Width, m.Width * 0.75f, m.Length);
                var c = m.Color;
                c.a = m.Glow;
                mats[i].SetColor("_Color", c);
                mats[i].SetFloat("_Seed", m.Seed % 50f);
                mats[i].SetFloat("_Clock", model.Clock);
                mats[i].SetFloat("_Hot", m.Hot ? 1f : 0f);
                if (!shapes[i].enabled) shapes[i].enabled = true;
            }
            for (int i = model.MeetingCount; i < shapes.Count; i++)
                if (shapes[i].enabled) shapes[i].enabled = false;
        }

        void Add()
        {
            var go = new GameObject("Aurora");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mat = new Material(shader);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = 3; // with the belts
            mats.Add(mat);
            shapes.Add(mr);
        }

        /// <summary>Each corner holds how far along its curtain it is, how far up, and the curtain's number.</summary>
        static Mesh BuildMesh()
        {
            var verts = new List<Vector3>();
            var sheets = new List<Vector2>();
            var tris = new List<int>();
            for (int c = 0; c < Curtains; c++)
            for (int s = 0; s < Sheets; s++)
                for (int i = 0; i <= Segments; i++)
                {
                    int v = verts.Count;
                    verts.Add(new Vector3(i / (float)Segments, 0, c));
                    verts.Add(new Vector3(i / (float)Segments, 1, c));
                    var sheet = new Vector2(2f * s / (Sheets - 1) - 1f, 0);
                    sheets.Add(sheet); sheets.Add(sheet);
                    if (i < Segments) tris.AddRange(new[] { v, v + 1, v + 3, v, v + 3, v + 2 });
                }
            var m = new Mesh { name = "Aurora" };
            m.SetVertices(verts);
            m.SetUVs(0, sheets);
            m.SetTriangles(tris, 0);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 1.8f); // where the shader puts them
            return m;
        }
    }
}
