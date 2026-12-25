// Enso Soundscapes (Unity port) — a button like a circuit breaker. While there is nothing
// for it to do it sits flush in the panel, beside gray text. When it trips, the text turns to
// the normal color and a black button pops out on red walls, for you to push back in.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class BreakerButton : MonoBehaviour, IPointerTarget
    {
        const float Radius = 0.0135f, Collar = 0.0165f; // meters
        const float PopSeconds = 0.25f, PushSeconds = 0.12f, PushRumble = 0.6f;
        const int Sides = 28;
        static readonly Color OffText = new Color(0.36f, 0.37f, 0.39f);
        static Mesh shape;

        Func<bool> tripped;
        Action onPush;
        TextMesh label;
        Material mat;
        float time; // 0 = all the way in, 1 = all the way out
        bool hover, isOut;

        /// <summary>The button goes at localPos, with its text to the left.</summary>
        public static BreakerButton Create(Transform parent, string text, Vector3 localPos, Func<bool> tripped, Action onPush)
        {
            var go = new GameObject(text + " Breaker");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var b = go.AddComponent<BreakerButton>();
            b.tripped = tripped;
            b.onPush = onPush;
            b.label = Ui3D.Text(parent, text, 0.02f, OffText, localPos + new Vector3(-0.024f, 0, -0.008f), TextAnchor.MiddleRight);
            var box = go.AddComponent<BoxCollider>(); // takes in the text too
            box.center = new Vector3(-0.04f, 0, -0.008f);
            box.size = new Vector3(0.12f, 0.04f, 0.012f);

            var shader = Resources.Load<Shader>("EnsoBreaker");
            if (shader == null) Debug.LogWarning("[Enso] EnsoBreaker shader not found, so breakers show only their text.");
            else
            {
                b.mat = new Material(shader);
                go.AddComponent<MeshFilter>().sharedMesh = shape != null ? shape : shape = BuildMesh();
                go.AddComponent<MeshRenderer>().sharedMaterial = b.mat;
            }
            return b;
        }

        void OnDestroy() { if (mat != null) Destroy(mat); }

        void Update()
        {
            isOut = tripped();
            label.color = isOut ? Ui3D.TextColor : OffText;
            time = Mathf.MoveTowards(time, isOut ? 1f : 0f, Time.unscaledDeltaTime / (isOut ? PopSeconds : PushSeconds));
            if (mat == null) return;
            mat.SetFloat("_Out", isOut ? Spring(time) : time);
            mat.SetFloat("_Glow", hover && isOut ? 1f : 0f);
        }

        /// <summary>From 0 to 1, shooting a little past it on the way.</summary>
        static float Spring(float t)
        {
            float left = t - 1f;
            return 1f + left * left * (2.7f * left + 1.7f);
        }

        public void Hover(bool on) => hover = on;

        public void Press(Pointer p, RaycastHit hit)
        {
            if (!isOut) return;
            onPush();
            if (!tripped()) p.Rumble = PushRumble; // it stays out while you hold one of the orbs
        }

        public void Drag(Pointer p) { }
        public void Release(Pointer p) { }

        /// <summary>
        /// The button at rest. In z, how far each corner is carried along as it pops out (0 to 1), or -1 for
        /// the collar. Breaker.cginc turns that into a place. In the color's alpha, whether pointing lights it up.
        /// </summary>
        static Mesh BuildMesh()
        {
            var verts = new List<Vector3>();
            var colors = new List<Color>();
            var tris = new List<int>();

            // A band around the axis between two circles. Lit from above, like a real knob.
            void Band(float r0, float z0, float r1, float z1, Color c, float lit)
            {
                int first = verts.Count;
                for (int i = 0; i <= Sides; i++)
                {
                    float a = i * 2 * Mathf.PI / Sides, x = Mathf.Sin(a), y = Mathf.Cos(a);
                    var shade = c * (1f + lit * y);
                    shade.a = z1 > 0.7f ? 1f : 0f;
                    verts.Add(new Vector3(x * r0, y * r0, z0)); colors.Add(shade);
                    verts.Add(new Vector3(x * r1, y * r1, z1)); colors.Add(shade);
                    if (i == Sides) break;
                    int v = first + i * 2;
                    tris.AddRange(new[] { v, v + 1, v + 3, v, v + 3, v + 2 });
                }
            }

            var black = new Color(0.03f, 0.03f, 0.035f);
            Band(Radius, -1f, Collar, -1f, new Color(0.42f, 0.43f, 0.46f), 0.3f);
            Band(Radius, 0f, Radius, 0.75f, new Color(0.86f, 0.09f, 0.07f), 0.2f);
            Band(Radius, 0.75f, Radius, 1f, black, 0.5f);
            Band(Radius, 1f, Radius * 0.84f, 1f, new Color(0.14f, 0.14f, 0.155f), 0.7f);
            Band(Radius * 0.84f, 1f, 0f, 1f, black, 0f);

            var m = new Mesh { name = "Breaker" };
            m.SetVertices(verts);
            m.SetColors(colors);
            m.SetTriangles(tris, 0);
            m.bounds = new Bounds(new Vector3(0, 0, -0.018f), new Vector3(0.05f, 0.06f, 0.05f)); // where the shader puts it
            return m;
        }
    }
}
