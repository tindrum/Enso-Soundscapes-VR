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
        static Material unlitTemplate, transparentTemplate, textMaterial, panelTextMaterial;
        static Font font;

        public static readonly Color PanelColor = new Color(0.094f, 0.102f, 0.118f);
        public static readonly Color HeaderColor = new Color(0.137f, 0.149f, 0.173f);
        public static readonly Color ButtonColor = new Color(0.165f, 0.180f, 0.204f);
        public static readonly Color ButtonHover = new Color(0.231f, 0.255f, 0.298f);
        public static readonly Color ActiveColor = new Color(0.031f, 0.259f, 0.631f);
        public static readonly Color Accent = new Color(0.655f, 0.780f, 0.980f);
        public static readonly Color TextColor = new Color(0.89f, 0.89f, 0.89f);
        public static readonly Color MutedText = new Color(0.66f, 0.67f, 0.69f);

        // How far things stand out from the front of a panel: buttons and lines, what lies on those, and lettering.
        public const float PartOut = -0.004f, OnPartOut = -0.006f, TextOut = -0.008f;

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        /// <summary>Material for all 3D text (see EnsoText.shader), or the font's own if that shader is missing.</summary>
        static Material TextMaterial => textMaterial != null ? textMaterial : textMaterial = MakeTextMaterial(CompareFunction.Always);

        /// <summary>The same for lettering on a solid thing, which hides it from behind.</summary>
        static Material PanelTextMaterial => panelTextMaterial != null ? panelTextMaterial : panelTextMaterial = MakeTextMaterial(CompareFunction.LessEqual);

        static Material MakeTextMaterial(CompareFunction shownWhen)
        {
            var shader = Resources.Load<Shader>("EnsoText");
            if (shader == null) return Font.material;
            var material = new Material(shader) { mainTexture = Font.material.mainTexture };
            if (!Application.isPlaying) material.hideFlags = HideFlags.HideAndDontSave;
            material.SetFloat("_ZTest", (float)shownWhen);
            // Unity may replace the picture of the letters when new ones are needed.
            Font.textureRebuilt += f => { if (f == font && material != null) material.mainTexture = f.material.mainTexture; };
            return material;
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

        /// <summary>Takes something away, also while the app isn't running.</summary>
        public static void Remove(UnityEngine.Object thing)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(thing); else UnityEngine.Object.DestroyImmediate(thing);
        }

        /// <summary>A solid box that the ray can hit.</summary>
        public static GameObject Box(Transform parent, string name, Vector3 size, Color color, Vector3 localPos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); // comes with a collider that fits
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = Unlit(color);
            return go;
        }

        public static GameObject Quad(Transform parent, string name, Vector2 size, Color color, Vector3 localPos, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Remove(go.GetComponent<Collider>());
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

        // ---------------- parts of a panel ----------------
        // Say what a button does with Calls, giving a method of a component, not a lambda:
        //     Ui3D.Button(...).Calls(StepKey, -1);
        // Then the button's On Click in the Inspector shows that method.

        /// <summary>Lettering on a panel, which can't be seen through it.</summary>
        public static TextMesh PanelText(Transform parent, string text, float height, Color color, Vector2 at, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var tm = Text(parent, text, height, color, new Vector3(at.x, at.y, TextOut), anchor);
            OnPanel(tm);
            if (text != "") tm.name = "Text " + text;
            return tm;
        }

        public static void OnPanel(TextMesh text) => text.GetComponent<MeshRenderer>().sharedMaterial = PanelTextMaterial;

        public static Button3D Button(Transform parent, Vector2 size, Vector2 at, string label, float textHeight = 0.026f, Func<bool> isActive = null)
        {
            var go = Quad(parent, label + " button", size, ButtonColor, new Vector3(at.x, at.y, PartOut), true);
            var b = go.AddComponent<Button3D>();
            // Text is a child of the button's parent so the quad's scale doesn't squash it.
            if (label != "") b.Label = PanelText(parent, label, textHeight, TextColor, at);
            b.IsActive = isActive;
            return b;
        }

        /// <summary>A box with a tick while it is on. You can point at the label as well, which takes up labelWidth to its right.</summary>
        public static Button3D Checkbox(Transform parent, float size, Vector2 at, string label, float labelWidth, float textHeight, Func<bool> isOn)
        {
            const float gap = 0.012f;
            var box = Quad(parent, label + " checkbox", new Vector2(size, size), ButtonColor, new Vector3(at.x, at.y, PartOut), true);
            float wide = 1 + (gap + labelWidth) / size; // in boxes
            var reach = box.GetComponent<BoxCollider>();
            reach.size = new Vector3(wide, 1.3f, 0.02f);
            reach.center = new Vector3((wide - 1) / 2, 0, 0);
            var b = box.AddComponent<Button3D>();
            b.Label = PanelText(parent, label, textHeight, TextColor, at + new Vector2(size / 2 + gap, 0), TextAnchor.MiddleLeft);
            b.IsActive = isOn;
            // The two strokes of the tick, with the box 1 wide.
            GameObject Stroke(Vector2 from, Vector2 to)
            {
                Vector2 way = to - from;
                var s = Quad(box.transform, "Tick", new Vector2(way.magnitude + 0.1f, 0.12f), Color.white, (Vector3)((from + to) / 2) + new Vector3(0, 0, OnPartOut - PartOut), false);
                s.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                s.SetActive(false);
                return s;
            }
            var corner = new Vector2(-0.1f, -0.22f);
            b.Marks = new[] { Stroke(new Vector2(-0.3f, 0), corner), Stroke(corner, new Vector2(0.3f, 0.25f)) };
            return b;
        }

        /// <summary>get: where the knob is, 0 to 1.</summary>
        public static Slider3D Slider(Transform parent, string name, float width, Vector2 at, Func<float> get)
        {
            var root = new GameObject(name + " slider").transform;
            root.SetParent(parent, false);
            root.localPosition = at;
            var track = Quad(root, "Track", new Vector2(width, 0.012f), new Color(0.23f, 0.24f, 0.27f), new Vector3(0, 0, PartOut), false);
            var fill = Quad(root, "Fill", new Vector2(width, 0.012f), new Color(0.31f, 0.42f, 0.58f), new Vector3(0, 0, OnPartOut), false);
            var knob = Quad(root, "Knob", new Vector2(0.03f, 0.03f), Accent, new Vector3(0, 0, TextOut), false);
            var hit = Quad(root, "Handle", new Vector2(width + 0.04f, 0.05f), PanelColor, new Vector3(0, 0, -0.002f), true);
            hit.GetComponent<MeshRenderer>().enabled = false;
            var s = hit.AddComponent<Slider3D>();
            s.Width = width; s.Get = get;
            s.Knob = knob.transform; s.Fill = fill.transform; s.Track = track.transform;
            return s;
        }

        static Mesh arrowMesh;

        /// <summary>A button with an arrow that points up or down. Gives the arrow's material too, to gray it out.</summary>
        public static Button3D ArrowButton(Transform parent, string name, Vector2 size, Vector2 at, bool up, out Material arrow)
        {
            var button = Button(parent, size, at, "");
            button.name = name + (up ? " up" : " down");
            if (arrowMesh == null)
            {
                // Drawn, because not every headset's font has arrows.
                arrowMesh = new Mesh { name = "Arrow", vertices = new[] { new Vector3(-0.5f, -0.4f), new Vector3(0, 0.4f), new Vector3(0.5f, -0.4f) }, triangles = new[] { 0, 1, 2 } };
                arrowMesh.RecalculateBounds();
                if (!Application.isPlaying) arrowMesh.hideFlags = HideFlags.HideAndDontSave;
            }
            var go = new GameObject(up ? "Up" : "Down");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(at.x, at.y, TextOut);
            go.transform.localRotation = Quaternion.Euler(0, 0, up ? 0 : 180);
            go.transform.localScale = Vector3.one * (size.y * 0.5f);
            go.AddComponent<MeshFilter>().sharedMesh = arrowMesh;
            arrow = Unlit(TextColor);
            go.AddComponent<MeshRenderer>().sharedMaterial = arrow;
            return button;
        }
    }
}
