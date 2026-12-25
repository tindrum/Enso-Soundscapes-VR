// Enso Soundscapes (Unity port) — the green dome on Hatch 6. It pulses while something is
// waiting inside. Hatch 12's dome looks the same, but PanelHatch.cs runs that one.
using System;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class HatchDome : MonoBehaviour, ITouchable, ISwitchable
    {
        const float GrowSeconds = 0.4f, HoverSize = 0.6f;

        /// <summary>Something is inside. If not, the dome only shows while you point at the hatch.</summary>
        public bool Pulsing;
        /// <summary>It can be pressed.</summary>
        public bool Usable;

        Action<Pointer> onUse;
        Transform dome;
        Material mat;
        SphereCollider ball;
        float size;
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
            h.dome = new GameObject("Dome").transform;
            h.dome.SetParent(go.transform, false);
            h.dome.gameObject.AddComponent<MeshFilter>().sharedMesh = PanelHatch.BuildDome();
            var shader = Resources.Load<Shader>("EnsoHatchDome");
            h.mat = shader != null ? new Material(shader) : Ui3D.Transparent(Color.green);
            h.mat.SetFloat("_Halo", PanelHatch.HaloRadius);
            h.dome.gameObject.AddComponent<MeshRenderer>().sharedMaterial = h.mat;
            return h;
        }

        void OnDestroy()
        {
            Destroy(dome.GetComponent<MeshFilter>().sharedMesh);
            Destroy(mat);
        }

        void LateUpdate()
        {
            size = Mathf.MoveTowards(size, Pulsing ? 1 : hover && Usable ? HoverSize : 0, Time.deltaTime / GrowSeconds);
            dome.gameObject.SetActive(size > 0);
            ball.enabled = Usable;
            ball.radius = PanelHatch.ReachFrom(transform.position);
            if (size <= 0) return;
            float light = Mathf.Lerp(0.12f, 1, 0.5f - 0.5f * Mathf.Cos(Time.time / PanelHatch.PulseSeconds * 2 * Mathf.PI));
            if (hover || !Pulsing) light = Mathf.Max(light, 0.8f);
            float eased = Mathf.SmoothStep(0, 1, size);
            mat.SetFloat("_Light", light * eased);
            dome.localScale = Vector3.one * (PanelHatch.DomeRadius * eased);
        }

        public void Hover(bool on) => hover = on;
        public void Press(Pointer p, RaycastHit hit) => Switch(p);
        public void Drag(Pointer p) { }
        public void Release(Pointer p) { }
        public void Switch(Pointer p) { if (Usable) onUse(p); }
    }
}
