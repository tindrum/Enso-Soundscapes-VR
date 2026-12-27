// Enso Soundscapes (Unity port) — tiny toolkit for building world-space UI out
// of primitives: unlit materials, quads, 3D text, buttons and sliders that the
// controller rays (Pointer.cs) can use. Everything is created from code, so
// there is no scene setup to do by hand.
using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Enso.UnityApp
{
    public static class Ui3D
    {
        static Material unlitTemplate, transparentTemplate, textMaterial;
        static Font font;

        public static readonly Color PanelColor = new Color(0.094f, 0.102f, 0.118f);
        public static readonly Color HeaderColor = new Color(0.137f, 0.149f, 0.173f);
        public static readonly Color ButtonColor = new Color(0.165f, 0.180f, 0.204f);
        public static readonly Color ButtonHover = new Color(0.231f, 0.255f, 0.298f);
        public static readonly Color ActiveColor = new Color(0.031f, 0.259f, 0.631f);
        public static readonly Color Accent = new Color(0.655f, 0.780f, 0.980f);
        public static readonly Color TextColor = new Color(0.89f, 0.89f, 0.89f);
        public static readonly Color MutedText = new Color(0.66f, 0.67f, 0.69f);

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        /// <summary>Material for all 3D text (see EnsoText.shader), or the font's own if that shader is missing.</summary>
        static Material TextMaterial
        {
            get
            {
                if (textMaterial != null) return textMaterial;
                var shader = Resources.Load<Shader>("EnsoText");
                if (shader == null) return Font.material;
                textMaterial = new Material(shader) { mainTexture = Font.material.mainTexture };
                // Unity may replace the picture of the letters when new ones are needed.
                Font.textureRebuilt += f => { if (f == font && textMaterial != null) textMaterial.mainTexture = f.material.mainTexture; };
                return textMaterial;
            }
        }

        static Shader FindFirst(params string[] names)
        {
            foreach (var n in names) { var s = Shader.Find(n); if (s != null) return s; }
            return null;
        }

        /// <summary>
        /// Opaque unlit material. Uses the material made by "Enso > Configure Project" (so the shader
        /// is included in builds), falling back to Shader.Find in the Editor.
        /// </summary>
        public static Material Unlit(Color c)
        {
            if (unlitTemplate == null)
            {
                unlitTemplate = Resources.Load<Material>("EnsoMaterials/EnsoUnlit");
                if (unlitTemplate == null)
                {
                    bool srp = GraphicsSettings.currentRenderPipeline != null;
                    var sh = srp ? FindFirst("Universal Render Pipeline/Unlit", "Unlit/Color") : FindFirst("Unlit/Color", "Universal Render Pipeline/Unlit");
                    unlitTemplate = new Material(sh != null ? sh : Shader.Find("Sprites/Default"));
                }
            }
            var m = new Material(unlitTemplate);
            SetColor(m, c);
            return m;
        }

        /// <summary>Alpha-blended material for glows and rings.</summary>
        public static Material Transparent(Color c)
        {
            if (transparentTemplate == null)
            {
                transparentTemplate = Resources.Load<Material>("EnsoMaterials/EnsoTransparent");
                if (transparentTemplate == null) transparentTemplate = new Material(Shader.Find("Sprites/Default"));
            }
            var m = new Material(transparentTemplate);
            SetColor(m, c);
            return m;
        }

        public static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        public static GameObject Quad(Transform parent, string name, Vector2 size, Color color, Vector3 localPos, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            UnityEngine.Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(size.x, size.y, 1);
            // Quads face -Z; panels are built so their front faces the viewer.
            go.GetComponent<MeshRenderer>().sharedMaterial = Unlit(color);
            if (collider)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.size = new Vector3(1, 1, 0.02f);
            }
            return go;
        }

        public static TextMesh Text(Transform parent, string text, float height, Color color, Vector3 localPos, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = Font;
            tm.GetComponent<MeshRenderer>().sharedMaterial = TextMaterial;
            tm.fontSize = 96;
            tm.characterSize = height / 9.6f; // a TextMesh line is about characterSize × fontSize / 10 units tall
            tm.anchor = anchor;
            tm.alignment = anchor == TextAnchor.MiddleLeft ? TextAlignment.Left : (anchor == TextAnchor.MiddleRight ? TextAlignment.Right : TextAlignment.Center);
            tm.color = color;
            tm.text = text;
            return tm;
        }

        public static Button3D Button(Transform parent, Vector2 size, Vector3 localPos, Func<string> label, Action onPress, Func<bool> isActive = null, float textHeight = 0.028f)
        {
            var go = Quad(parent, "Button", size, ButtonColor, localPos + new Vector3(0, 0, -0.004f), true);
            var b = go.AddComponent<Button3D>();
            // Text is a child of the button's parent so the quad's scale doesn't squash it.
            b.Label = Text(parent, label(), textHeight, TextColor, localPos + new Vector3(0, 0, -0.008f));
            b.LabelFn = label;
            b.OnPress = onPress;
            b.IsActive = isActive;
            return b;
        }

        /// <summary>A box with a tick while it is on. You can point at the label as well, which takes up labelWidth to its right.</summary>
        public static Button3D Checkbox(Transform parent, float size, Vector3 localPos, string label, float labelWidth, float textHeight, Func<bool> isOn, Action<bool> set)
        {
            const float gap = 0.012f;
            var box = Quad(parent, "Checkbox", new Vector2(size, size), ButtonColor, localPos + new Vector3(0, 0, -0.004f), true);
            float wide = 1 + (gap + labelWidth) / size; // in boxes
            var reach = box.GetComponent<BoxCollider>();
            reach.size = new Vector3(wide, 1.3f, 0.02f);
            reach.center = new Vector3((wide - 1) / 2, 0, 0);
            var b = box.AddComponent<Button3D>();
            b.Label = Text(parent, label, textHeight, TextColor, localPos + new Vector3(size / 2 + gap, 0, -0.008f), TextAnchor.MiddleLeft);
            b.OnPress = () => set(!isOn());
            b.IsActive = isOn;
            // The two strokes of the tick, with the box 1 wide.
            GameObject Stroke(Vector2 from, Vector2 to)
            {
                Vector2 way = to - from;
                var s = Quad(box.transform, "Tick", new Vector2(way.magnitude + 0.1f, 0.12f), Color.white, (Vector3)((from + to) / 2) + new Vector3(0, 0, -0.002f), false);
                s.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                s.SetActive(false);
                return s;
            }
            var corner = new Vector2(-0.1f, -0.22f);
            b.Marks = new[] { Stroke(new Vector2(-0.3f, 0), corner), Stroke(corner, new Vector2(0.3f, 0.25f)) };
            return b;
        }

        public static Slider3D Slider(Transform parent, float width, Vector3 localPos, Func<float> get, Action<float> set)
        {
            var root = new GameObject("Slider").transform;
            root.SetParent(parent, false);
            root.localPosition = localPos;
            var track = Quad(root, "Track", new Vector2(width, 0.012f), new Color(0.23f, 0.24f, 0.27f), new Vector3(0, 0, -0.004f), false);
            var fill = Quad(root, "Fill", new Vector2(width, 0.012f), new Color(0.31f, 0.42f, 0.58f), new Vector3(0, 0, -0.006f), false);
            var knob = Quad(root, "Knob", new Vector2(0.03f, 0.03f), Accent, new Vector3(0, 0, -0.008f), false);
            var hit = Quad(root, "Hit", new Vector2(width + 0.04f, 0.05f), PanelColor, new Vector3(0, 0, -0.002f), true);
            hit.GetComponent<MeshRenderer>().enabled = false;
            var s = hit.AddComponent<Slider3D>();
            s.Width = width; s.Get = get; s.Set = set;
            s.Knob = knob.transform; s.Fill = fill.transform; s.Track = track.transform;
            return s;
        }

        static Mesh arrowMesh;

        /// <summary>A button with an arrow that points up or down. Returns the arrow's material, to gray it out.</summary>
        public static Material ArrowButton(Transform parent, Vector2 size, Vector3 localPos, bool up, Action onPress)
        {
            Button(parent, size, localPos, () => "", onPress);
            if (arrowMesh == null)
            {
                // Drawn, because not every headset's font has arrows.
                arrowMesh = new Mesh { name = "Arrow", vertices = new[] { new Vector3(-0.5f, -0.4f), new Vector3(0, 0.4f), new Vector3(0.5f, -0.4f) }, triangles = new[] { 0, 1, 2 } };
                arrowMesh.RecalculateBounds();
            }
            var go = new GameObject(up ? "Up" : "Down");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos + new Vector3(0, 0, -0.008f);
            go.transform.localRotation = Quaternion.Euler(0, 0, up ? 0 : 180);
            go.transform.localScale = Vector3.one * (size.y * 0.5f);
            go.AddComponent<MeshFilter>().sharedMesh = arrowMesh;
            var mat = Unlit(TextColor);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return mat;
        }
    }
}
