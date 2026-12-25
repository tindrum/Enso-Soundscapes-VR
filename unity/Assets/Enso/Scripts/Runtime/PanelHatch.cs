// Enso Soundscapes (Unity port) — puts the control panel away and brings it back.
// The bumper on the panel breaks it into energy that pours down into Hatch 12, and a
// green dome swells out of the hatch and pulses. The trigger or the bumper on the dome
// brings the panel back where it was. The app always starts with the panel out.
//
// The effect needs a picture of the panel, taken once each time by a camera of its own.
// Meanwhile the real panel is on a layer that only that camera sees.
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class PanelHatch : MonoBehaviour, ITouchable, ISwitchable
    {
        const float HideSeconds = 2.25f, RezSeconds = 1.2f;      // the timing inside is in PanelEnergy.cginc
        const float DomeFrom = 1.45f, DomeGrowth = 0.6f;         // seconds into hiding, as the first energy arrives
        const float DomeFade = 0.3f;
        const float DomeRadius = 0.05f, HaloRadius = 0.2f;       // the dome fits inside the hatch's rim
        const float PulseSeconds = 1.5f;
        const float Reach = 0.1f, ReachWithDistance = 0.045f;    // you can point this far beside it, or more from far away
        const float Rumble = 0.6f;
        const int Columns = 56, Rows = 62, Bolts = 4, BoltSteps = 24;
        const int PictureLayer = 30;
        const int PictureWidth = 1024;

        enum State { Out, Hiding, Hidden, Returning }

        State state = State.Out;
        ControlPanel panel;
        Transform dome;
        MeshRenderer domeShape;
        Material domeMat, energyMat;
        Transform energy;
        MeshRenderer energyShape;
        Mesh energyMesh;
        SphereCollider ball;
        Camera pictureCamera;
        RenderTexture picture;
        float age, domeSize, pulseFrom;
        int returnFrame;
        bool hover, pictured;

        public static PanelHatch Create(Transform parent, ControlPanel panel)
        {
            var go = new GameObject("Hatch 12 Dome");
            go.transform.SetParent(parent, false);
            go.transform.position = MoonGround.Hatch;
            var h = go.AddComponent<PanelHatch>();
            h.panel = panel;
            panel.OnHide = h.Hide;
            h.Build();
            return h;
        }

        void Build()
        {
            ball = gameObject.AddComponent<SphereCollider>();
            ball.isTrigger = true;
            ball.enabled = false;

            dome = new GameObject("Dome").transform;
            dome.SetParent(transform, false);
            dome.gameObject.AddComponent<MeshFilter>().sharedMesh = BuildDome();
            domeShape = dome.gameObject.AddComponent<MeshRenderer>();
            var shader = Resources.Load<Shader>("EnsoHatchDome");
            if (shader == null) Debug.LogWarning("[Enso] EnsoHatchDome shader not found, so the dome on Hatch 12 looks plain.");
            domeMat = shader != null ? new Material(shader) : Ui3D.Transparent(Color.green);
            domeMat.SetFloat("_Halo", HaloRadius);
            domeShape.sharedMaterial = domeMat;
            domeShape.enabled = false;

            shader = Resources.Load<Shader>("EnsoPanelEnergy");
            if (shader == null)
            {
                Debug.LogWarning("[Enso] EnsoPanelEnergy shader not found, so the control panel hides without an effect.");
                return;
            }
            energyMat = new Material(shader);
            energyMat.SetVector("_Panel", new Vector4(ControlPanel.W, ControlPanel.H, 0, 0));
            energyMat.SetVector("_Block", new Vector4(ControlPanel.W / Columns / 2, ControlPanel.H / Rows / 2, 0, 0));
            energyMat.SetColor("_Plain", Ui3D.PanelColor);
            energyMat.SetVector("_Hatch", transform.position);
            energyMesh = BuildEnergy();
            var go = new GameObject("Panel Energy");
            energy = go.transform;
            energy.SetParent(transform.parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = energyMesh;
            energyShape = go.AddComponent<MeshRenderer>();
            energyShape.sharedMaterial = energyMat;
            energyShape.enabled = false;

            var camGo = new GameObject("Panel Picture Camera");
            camGo.transform.SetParent(transform.parent, false);
            pictureCamera = camGo.AddComponent<Camera>();
            pictureCamera.enabled = false; // only when asked
            pictureCamera.stereoTargetEye = StereoTargetEyeMask.None;
            pictureCamera.orthographic = true;
            pictureCamera.orthographicSize = ControlPanel.H / 2;
            pictureCamera.aspect = ControlPanel.W / ControlPanel.H;
            pictureCamera.nearClipPlane = 0.4f;
            pictureCamera.farClipPlane = 0.6f;
            pictureCamera.clearFlags = CameraClearFlags.SolidColor;
            pictureCamera.backgroundColor = Color.clear;
            pictureCamera.cullingMask = 1 << PictureLayer;
            pictureCamera.allowHDR = false;
            EnsoRig.Instance.Cam.cullingMask &= ~(1 << PictureLayer);
        }

        void OnDestroy()
        {
            DropPicture();
            Destroy(dome.GetComponent<MeshFilter>().sharedMesh);
            Destroy(domeMat);
            if (energyMesh != null) Destroy(energyMesh);
            if (energyMat != null) Destroy(energyMat);
        }

        // ---------------- hiding and showing ----------------

        void Hide(Pointer p)
        {
            if (state != State.Out) return;
            p.Rumble = Rumble;
            panel.Grab.Drop();
            age = 0;
            hover = false;
            state = State.Hiding;
            if (energyMat != null)
            {
                SetLayer(PictureLayer);
                TakePicture();
                SetLayer(0);
                ShowEnergy(false);
            }
            else age = DomeFrom;
            panel.gameObject.SetActive(false);
        }

        void Show(Pointer p)
        {
            if (state != State.Hidden) return;
            p.Rumble = Rumble;
            age = 0;
            ball.enabled = false;
            state = State.Returning;
            panel.gameObject.SetActive(true);
            pictured = energyMat == null;
            if (pictured) return;
            // Give the panel one frame to bring its text up to date, out of sight.
            SetLayer(PictureLayer);
            returnFrame = Time.frameCount;
        }

        void LateUpdate()
        {
            if (state == State.Out) return;
            if (state == State.Hiding)
            {
                age += Time.deltaTime;
                float grown = Mathf.Clamp01((age - DomeFrom) / DomeGrowth);
                if (domeSize == 0 && grown > 0) pulseFrom = Time.time - PulseSeconds / 2; // bright as the energy lands
                domeSize = Mathf.SmoothStep(0, 1, grown);
                if (energyMat != null) energyMat.SetFloat("_Age", age);
                if (age >= HideSeconds)
                {
                    EndEnergy();
                    ball.enabled = true;
                    state = State.Hidden;
                }
            }
            else if (state == State.Returning)
            {
                if (!pictured)
                {
                    if (Time.frameCount == returnFrame) return;
                    TakePicture();
                    pictured = true;
                    ShowEnergy(true);
                }
                else age += Time.deltaTime;
                domeSize = Mathf.SmoothStep(1, 0, age / DomeFade);
                if (energyMat != null)
                {
                    energy.SetPositionAndRotation(panel.transform.position, panel.transform.rotation); // you may already be moving it
                    energyMat.SetFloat("_Age", age);
                }
                if (energyMat == null ? domeSize <= 0 : age >= RezSeconds)
                {
                    if (energyMat != null) SetLayer(0);
                    EndEnergy();
                    domeSize = 0;
                    state = State.Out;
                }
            }
            DrawDome();
        }

        void DrawDome()
        {
            domeShape.enabled = domeSize > 0;
            if (domeSize <= 0) return;
            float beat = 0.5f - 0.5f * Mathf.Cos((Time.time - pulseFrom) / PulseSeconds * 2 * Mathf.PI);
            float light = Mathf.Lerp(0.12f, 1, beat);
            if (hover) light = Mathf.Max(light, 0.8f);
            domeMat.SetFloat("_Light", light * domeSize);
            dome.localScale = Vector3.one * (DomeRadius * domeSize);
            ball.radius = Mathf.Max(Reach, ReachWithDistance * Vector3.Distance(transform.position, EnsoRig.HeadPosition));
        }

        // ---------------- pointing at the dome ----------------

        public void Hover(bool on) => hover = on;
        public void Press(Pointer p, RaycastHit hit) => Show(p);
        public void Drag(Pointer p) { }
        public void Release(Pointer p) { }
        public void Switch(Pointer p) => Show(p);

        // ---------------- the energy ----------------

        void SetLayer(int layer)
        {
            foreach (var t in panel.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        void TakePicture()
        {
            if (picture == null)
            {
                int height = Mathf.RoundToInt(PictureWidth * ControlPanel.H / ControlPanel.W);
                picture = new RenderTexture(PictureWidth, height, 16, RenderTextureFormat.ARGB32) { name = "Panel Picture", antiAliasing = 4 };
            }
            var t = panel.transform;
            pictureCamera.transform.SetPositionAndRotation(t.position - t.forward * 0.5f, t.rotation);
            pictureCamera.targetTexture = picture;
            pictureCamera.Render();
            pictureCamera.targetTexture = null;
            energyMat.SetTexture("_MainTex", picture);
        }

        void DropPicture()
        {
            if (picture == null) return;
            picture.Release();
            Destroy(picture);
            picture = null;
        }

        void ShowEnergy(bool returning)
        {
            energy.SetPositionAndRotation(panel.transform.position, panel.transform.rotation);
            energyMat.SetFloat("_Rez", returning ? 1 : 0);
            energyMat.SetFloat("_Age", 0);
            // Room for everything between the panel and the hatch, so that Unity doesn't skip drawing it.
            var room = new Bounds(Vector3.zero, new Vector3(ControlPanel.W + 0.4f, ControlPanel.H + 0.4f, 0.4f));
            if (!returning)
            {
                room.Encapsulate(energy.InverseTransformPoint(transform.position));
                room.Encapsulate(energy.InverseTransformPoint(transform.position + Vector3.up * 1.2f));
                room.Expand(0.5f);
            }
            energyMesh.bounds = room;
            energyShape.enabled = true;
        }

        void EndEnergy()
        {
            if (energyShape != null) energyShape.enabled = false;
            DropPicture();
        }

        // ---------------- shapes ----------------

        /// <summary>The panel as a grid of blocks, and a few bolts. What each number means is in EnsoPanelEnergy.shader.</summary>
        static Mesh BuildEnergy()
        {
            var verts = new List<Vector3>();
            var corners = new List<Vector4>();
            var tris = new List<int>();
            void Quad(Vector3 at, float left, float right, float random, float bolt)
            {
                int v = verts.Count;
                for (int i = 0; i < 4; i++)
                {
                    verts.Add(at);
                    corners.Add(new Vector4(i % 2 == 0 ? left : right, i < 2 ? -1 : 1, random, bolt));
                }
                tris.AddRange(new[] { v, v + 2, v + 3, v, v + 3, v + 1 });
            }

            var rnd = new System.Random(12);
            float Random() => (float)rnd.NextDouble();
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Columns; x++)
                {
                    // Neighbors go at about the same time, in patches, with some stragglers.
                    float patch = Mathf.Clamp01(Mathf.PerlinNoise(x * 0.13f + 7.3f, y * 0.13f + 3.1f));
                    float order = Mathf.Clamp01((patch - 0.15f) * 1.1f + 0.25f * Random());
                    var at = new Vector3(((x + 0.5f) / Columns - 0.5f) * ControlPanel.W, ((y + 0.5f) / Rows - 0.5f) * ControlPanel.H, order);
                    Quad(at, -1, 1, Random(), 0);
                }
            for (int b = 0; b < Bolts; b++)
            {
                var from = new Vector3(((b + 0.5f) / Bolts - 0.5f) * ControlPanel.W * 0.8f, (Random() * 0.5f - 0.5f) * ControlPanel.H, b);
                for (int i = 0; i < BoltSteps; i++) Quad(from, i * 2f / BoltSteps - 1, (i + 1) * 2f / BoltSteps - 1, 0, 1);
            }
            var mesh = new Mesh { name = "Panel Energy" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, corners);
            mesh.SetTriangles(tris, 0);
            return mesh;
        }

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
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (4 * HaloRadius / DomeRadius));
            return mesh;
        }
    }
}
