// Enso Soundscapes (Unity port) — draws a whole page of letters as one mesh, which is much
// cheaper than a text object per line. GuideText.cs says where each letter goes.
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class GuideLetters : MonoBehaviour
    {
        const int Pixels = 64; // height that the font draws the letters at
        static readonly Color Yellow = new Color(1f, 0.85f, 0.2f), Gray = new Color(0.72f, 0.74f, 0.78f), White = new Color(0.95f, 0.95f, 0.95f);

        public Material Material { get; private set; }
        List<Letter> letters = new List<Letter>();
        Color? paint;
        Mesh mesh;
        bool asking, stale;

        /// <param name="paint">One color for all the letters, or null for the monolith's own colors.</param>
        public static GuideLetters Create(Transform parent, string name, Color? paint = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<GuideLetters>();
            g.paint = paint;
            g.mesh = new Mesh { name = name };
            go.AddComponent<MeshFilter>().sharedMesh = g.mesh;
            var shader = Resources.Load<Shader>("EnsoGuideText");
            if (shader == null) Debug.LogWarning("[Enso] EnsoGuideText shader not found, so the monolith's letters show through things.");
            g.Material = shader != null ? new Material(shader) : new Material(Ui3D.Font.material);
            go.AddComponent<MeshRenderer>().sharedMaterial = g.Material;
            Font.textureRebuilt += g.FontChanged;
            return g;
        }

        void OnDestroy()
        {
            Font.textureRebuilt -= FontChanged;
            Destroy(mesh);
            Destroy(Material);
        }

        /// <summary>How far a letter moves the next one along, for letters of size 1.</summary>
        public static float Advance(char letter, bool bold)
        {
            var style = bold ? FontStyle.Bold : FontStyle.Normal;
            if (!Ui3D.Font.GetCharacterInfo(letter, out CharacterInfo info, Pixels, style))
            {
                Ui3D.Font.RequestCharactersInTexture(letter.ToString(), Pixels, style);
                Ui3D.Font.GetCharacterInfo(letter, out info, Pixels, style);
            }
            return info.advance / (float)Pixels;
        }

        public void Set(List<Letter> text)
        {
            letters = text;
            Build();
        }

        // Unity may rearrange the font's picture when other text needs new letters.
        void FontChanged(Font font)
        {
            if (font == Ui3D.Font && !asking) stale = true;
        }

        void LateUpdate()
        {
            if (stale) Build();
        }

        void Build()
        {
            stale = false;
            var font = Ui3D.Font;
            StringBuilder plain = new StringBuilder(), bold = new StringBuilder();
            foreach (var letter in letters) (letter.Bold ? bold : plain).Append(letter.Char);
            // Asking for one style can move the other, so ask again until both stay put.
            bool moved = false;
            void Moved(Font f) { if (f == font) moved = true; }
            asking = true;
            Font.textureRebuilt += Moved;
            for (int i = 0; i < 3; i++)
            {
                moved = false;
                font.RequestCharactersInTexture(plain.ToString(), Pixels, FontStyle.Normal);
                font.RequestCharactersInTexture(bold.ToString(), Pixels, FontStyle.Bold);
                if (!moved) break;
            }
            Font.textureRebuilt -= Moved;
            asking = false;

            var verts = new List<Vector3>(letters.Count * 4);
            var uvs = new List<Vector2>(letters.Count * 4);
            var colors = new List<Color>(letters.Count * 4);
            var tris = new List<int>(letters.Count * 6);
            foreach (var letter in letters)
            {
                if (!font.GetCharacterInfo(letter.Char, out CharacterInfo info, Pixels, letter.Bold ? FontStyle.Bold : FontStyle.Normal)) continue;
                float scale = letter.Size / Pixels;
                float left = letter.X + info.minX * scale, right = letter.X + info.maxX * scale;
                float bottom = letter.Y + info.minY * scale, top = letter.Y + info.maxY * scale;
                int v = verts.Count;
                verts.Add(new Vector3(left, bottom)); uvs.Add(info.uvBottomLeft);
                verts.Add(new Vector3(left, top)); uvs.Add(info.uvTopLeft);
                verts.Add(new Vector3(right, top)); uvs.Add(info.uvTopRight);
                verts.Add(new Vector3(right, bottom)); uvs.Add(info.uvBottomRight);
                Color color = (paint ?? (letter.Ink == Ink.Heading ? Yellow : letter.Ink == Ink.Small ? Gray : White)).linear;
                for (int i = 0; i < 4; i++) colors.Add(color);
                tris.AddRange(new[] { v, v + 1, v + 2, v, v + 2, v + 3 });
            }
            mesh.Clear();
            mesh.indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            Material.mainTexture = font.material.mainTexture;
        }
    }
}
