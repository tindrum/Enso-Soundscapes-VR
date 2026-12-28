// Enso Soundscapes (Unity port) — the green dome on a hatch. It is always there, and the
// trigger or the bumper on it shows or hides whatever belongs to the hatch: a pop-out panel
// (PanelHatch.cs) or the monolith (Monolith.cs). It pulses while that is inside, and glows
// faintly while it is out. While you are held inside the monolith, only its own dome is left,
// lit red like an exit sign.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class HatchDome : MonoBehaviour, ITouchable, ISwitchable
    {
        const float Radius = 0.05f, HaloRadius = 0.2f;          // meters; the dome fits inside the hatch's rim
        const float PulseSeconds = 1.5f;
        const float Dimmest = 0.12f, Steady = 0.22f, PointedAt = 0.8f; // brightness: between pulses, while its thing is out, and at least this when pointed at
        // The red light's pulse. Two a second is the most, whether or not "Photosensitive safe" is checked:
        // three red flashes a second can harm people.
        const float ExitPace = 0.25f, ExitFastest = 2f;         // pulses in a second, slow and when time is nearly up
        const float ExitDimmest = 0.12f, ExitBrightest = 0.5f;
        const float LightPerSecond = 4f;                        // how fast it can change, a little faster than the pulse does
        const float Reach = 0.1f, ReachWithDistance = 0.045f;   // you can point this far beside it, or more from far away

        /// <summary>Something is inside.</summary>
        public bool Pulsing;
        /// <summary>It can be pressed.</summary>
        public bool Usable;
        /// <summary>Its light is off.</summary>
        public bool Dark;
        /// <summary>It is red, pulses slowly, and shows through whatever is drawn before BeaconQueue: the way out of the monolith.</summary>
        public bool Beacon;
        /// <summary>How soon something happens to you if you don't take the way out, 0 to 1. The red light pulses faster and faster.</summary>
        public float Hurry;
        public const int BeaconQueue = 4010;
        public Collider Ball => ball;
        /// <summary>While this is set, the other domes are out of sight. Pointer.Only keeps the rays off them.</summary>
        public static HatchDome Alone;

        Action<Pointer> onUse;
        Mesh mesh;
        Material mat;
        MeshRenderer shape;
        SphereCollider ball;
        float light = Steady, pulse;
        bool hover;

        public static HatchDome Create(Transform parent, string name, Vector3 at, Action<Pointer> onUse)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var h = go.AddComponent<HatchDome>();
            h.onUse = onUse;
            h.ball = go.AddComponent<SphereCollider>();
            h.ball.isTrigger = true;
            h.ball.enabled = false;
            var dome = new GameObject("Dome");
            dome.transform.SetParent(go.transform, false);
            dome.transform.localScale = Vector3.one * Radius;
            dome.AddComponent<MeshFilter>().sharedMesh = h.mesh = BuildDome();
            var shader = Resources.Load<Shader>("EnsoHatchDome");
            if (shader == null) Debug.LogWarning("[Enso] EnsoHatchDome shader not found, so the domes on the hatches look plain.");
            h.mat = shader != null ? new Material(shader) : Ui3D.Transparent(Color.green);
            h.mat.SetFloat("_Halo", HaloRadius);
            h.shape = dome.AddComponent<MeshRenderer>();
            h.shape.sharedMaterial = h.mat;
            return h;
        }

        void OnDestroy()
        {
            Destroy(mesh);
            Destroy(mat);
        }

        void LateUpdate()
        {
            ball.enabled = Usable;
            ball.radius = Mathf.Max(Reach, ReachWithDistance * Vector3.Distance(transform.position, EnsoRig.HeadPosition));
            // Every spell of pulsing starts at its brightest, as its thing arrives.
            bool pulsing = Pulsing || Beacon;
            float pace = Beacon ? ExitPace * Mathf.Pow(ExitFastest / ExitPace, Mathf.Clamp01(Hurry)) : 1 / PulseSeconds;
            pulse = pulsing ? Mathf.Repeat(pulse + pace * Time.deltaTime, 1) : 0;
            float target = !pulsing ? Steady : Mathf.Lerp(Beacon ? ExitDimmest : Dimmest, Beacon ? ExitBrightest : 1,
                0.5f + 0.5f * Mathf.Cos(pulse * 2 * Mathf.PI));
            if (hover && Usable) target = Mathf.Max(target, PointedAt);
            if (Dark) target = 0;
            light = Mathf.MoveTowards(light, target, LightPerSecond * Time.deltaTime);
            mat.SetFloat("_Light", light);
            mat.SetFloat("_Exit", Beacon || Alone == this ? 1 : 0);
            shape.enabled = Alone == null || Alone == this;
            mat.renderQueue = Beacon ? BeaconQueue : -1;
        }

        public void Hover(bool on) => hover = on;
        public void Press(Pointer p, RaycastHit hit) => Switch(p);
        public void Drag(Pointer p) { }
        public void Release(Pointer p) { }
        public void Switch(Pointer p) { if (Usable) onUse(p); }

        /// <summary>Half a sphere of radius 1, and four corners for the halo.</summary>
        static Mesh BuildDome()
        {
            const int around = 32, up = 8;
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var corners = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < 4; i++)
            {
                verts.Add(new Vector3(0, 0.5f, 0));
                normals.Add(Vector3.up);
                corners.Add(new Vector3(i % 2 * 2 - 1, i < 2 ? -1 : 1, 1));
            }
            // Drawn before the dome. Its corners run right and up as you see them.
            tris.AddRange(new[] { 0, 2, 3, 0, 3, 1 });
            int first = verts.Count;
            for (int j = 0; j <= up; j++)
                for (int i = 0; i <= around; i++)
                {
                    float a = i * 2 * Mathf.PI / around, h = j * Mathf.PI / 2 / up;
                    var n = new Vector3(Mathf.Sin(a) * Mathf.Cos(h), Mathf.Sin(h), Mathf.Cos(a) * Mathf.Cos(h));
                    verts.Add(n);
                    normals.Add(n);
                    corners.Add(Vector3.zero);
                    if (i == around || j == up) continue;
                    int v = first + j * (around + 1) + i, over = v + around + 1;
                    tris.AddRange(new[] { v, v + 1, over + 1, v, over + 1, over });
                }
            var mesh = new Mesh { name = "Hatch Dome" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, corners);
            mesh.SetTriangles(tris, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (4 * HaloRadius / Radius));
            return mesh;
        }
    }
}
