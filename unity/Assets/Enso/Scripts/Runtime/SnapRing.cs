// Enso Soundscapes (Unity port) — a snap indication ring: the thin cylinder on the front or the back edge of a sound
// orb. It is dark until another orb comes close. Then the two edges that will meet pulse in the colors of
// the two orbs, turn gold once they will snap together, and flash when they have joined. OrbStack.cs says when, and
// SnapLight.cs how brightly. Its shape is in the Blender model; EnsoSnapRing.shader draws it with a soft glow round it.
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class SnapRing : MonoBehaviour
    {
        static readonly Color Gold = new Color(1f, 0.70f, 0.24f);
        readonly SnapLight light = new SnapLight();
        MeshRenderer look;
        Material mat;
        Color pulse;
        float wanted;
        bool ready;

        /// <summary>The main color of its orb.</summary>
        public Color Color { get; private set; }
        /// <summary>It already shows something in this frame.</summary>
        public bool Busy => ready || wanted > 0;

        public static SnapRing Create(Transform parent, bool front, Color color)
        {
            var go = new GameObject(front ? "Snap ring front" : "Snap ring back");
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * InstrumentBody.Radius;
            go.AddComponent<MeshFilter>().sharedMesh = InstrumentBody.SnapRingShape(front);
            var ring = go.AddComponent<SnapRing>();
            ring.Color = ring.pulse = color;
            var shader = Resources.Load<Shader>("EnsoSnapRing");
            if (shader == null) Debug.LogWarning("[Enso] EnsoSnapRing shader not found, so the snap rings are plain.");
            ring.mat = shader != null ? new Material(shader) : Ui3D.Transparent(color);
            ring.look = go.AddComponent<MeshRenderer>();
            ring.look.sharedMaterial = ring.mat;
            ring.look.enabled = false;
            return ring;
        }

        /// <summary>Close, but not close enough to snap. Call it every frame, with the seconds since they came close.</summary>
        public void Pulse(Color first, Color second, float seconds)
        {
            wanted = Mathf.Max(0.0001f, SnapLight.Pulse(seconds));
            pulse = SnapLight.SecondColor(seconds) ? second : first;
        }

        /// <summary>They will snap together. Call it every frame.</summary>
        public void Ready() => ready = true;

        /// <summary>They have joined.</summary>
        public void Join() => light.Join();

        void LateUpdate()
        {
            light.Move(Time.unscaledDeltaTime, ready, wanted);
            ready = false;
            wanted = 0;
            bool lit = light.Light > 0.002f;
            if (look.enabled != lit) look.enabled = lit;
            if (!lit) return;
            Ui3D.SetColor(mat, UnityEngine.Color.Lerp(pulse, Gold, light.Gold));
            mat.SetFloat("_Light", light.Light);
        }
    }
}
