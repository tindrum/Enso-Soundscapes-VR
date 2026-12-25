// Enso Soundscapes (Unity port) — a small arrow button that shows which way it was
// pressed: the arrow shoots off that way, comes back in from the other side and glows
// for a moment. When it can't go any further it turns gray and only shakes its head.
using System;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class ArrowButton : MonoBehaviour, IPointerTarget
    {
        const float Width = 0.05f, Height = 0.036f; // meters
        const float Seconds = 0.4f, Travel = 0.03f, Shake = 0.004f, PressRumble = 0.4f;
        static readonly Color OffText = new Color(0.36f, 0.37f, 0.39f);

        int way;
        Func<bool> can;
        Action onPress;
        TextMesh arrow;
        Material mat;
        Vector3 rest;
        float time = 1f; // through the animation, 0 to 1
        bool hover, went;

        /// <summary>way: -1 points left, 1 points right.</summary>
        public static ArrowButton Create(Transform parent, int way, Vector3 localPos, Func<bool> can, Action onPress)
        {
            var go = Ui3D.Quad(parent, way < 0 ? "Left Arrow" : "Right Arrow", new Vector2(Width, Height), Ui3D.ButtonColor, localPos + new Vector3(0, 0, -0.004f), true);
            var b = go.AddComponent<ArrowButton>();
            b.way = way;
            b.can = can;
            b.onPress = onPress;
            b.mat = go.GetComponent<MeshRenderer>().sharedMaterial;
            b.rest = localPos + new Vector3(0, 0, -0.008f);
            b.arrow = Ui3D.Text(parent, way < 0 ? "<" : ">", 0.03f, Ui3D.TextColor, b.rest);
            return b;
        }

        void Update()
        {
            time = Mathf.MoveTowards(time, 1f, Time.unscaledDeltaTime / Seconds);
            float left = 1f - time, slide = 0, shown = 1f;
            if (time < 1f && went)
            {
                // Out in the first third, then in from the other side, slowing down.
                float back = (time - 0.33f) / 0.67f;
                slide = time < 0.33f ? time / 0.33f : -(1f - back) * (1f - back);
                shown = 1f - Mathf.Abs(slide);
            }
            else if (time < 1f) slide = Mathf.Sin(time * 6f * Mathf.PI) * left * Shake / Travel;
            arrow.transform.localPosition = rest + new Vector3(way * slide * Travel, 0, 0);
            Color c = can() ? Color.Lerp(Ui3D.TextColor, Color.white, left) : OffText;
            c.a = shown;
            arrow.color = c;
            Color face = hover && can() ? Ui3D.ButtonHover : Ui3D.ButtonColor;
            Ui3D.SetColor(mat, went ? Color.Lerp(face, Ui3D.Accent, left * left * 0.8f) : face);
        }

        public void Hover(bool on) => hover = on;

        public void Press(Pointer p, RaycastHit hit)
        {
            went = can();
            time = 0;
            if (!went) return;
            p.Rumble = PressRumble;
            onPress();
        }

        public void Drag(Pointer p) { }
        public void Release(Pointer p) { }
    }
}
