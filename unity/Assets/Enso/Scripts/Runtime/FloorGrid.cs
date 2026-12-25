// Enso Soundscapes (Unity port) — the grid on the floor: 1 m squares that stay
// put as you move, fading out toward the edge of the room. It is one flat disc
// with a small repeating texture, so it costs a single draw call, and the
// texture's mipmaps keep distant lines from shimmering in the headset.
using UnityEngine;

namespace Enso.UnityApp
{
    public static class FloorGrid
    {
        /// <summary>Radius of the floor, meters.</summary>
        public const float FloorRadius = 10f;
        const float FadeStart = 4f, Height = 0.001f;
        const int Segments = 64, TexSize = 256, LinePixels = 4; // 4/256 of a 1 m square = lines about 1.6 cm wide

        public static void Create()
        {
            var go = new GameObject("Floor Grid");
            go.transform.position = new Vector3(0, Height, 0);
            go.AddComponent<MeshFilter>().sharedMesh = BuildMesh();
            var mat = Ui3D.Transparent(new Color(0.65f, 0.78f, 0.98f, 0.3f));
            mat.mainTexture = BuildTexture();
            mat.renderQueue = 2900; // under everything else that is see-through
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        /// <summary>One 1 m square, with lines along its edges.</summary>
        static Texture2D BuildTexture()
        {
            var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, true)
            {
                name = "Floor Grid", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8
            };
            var px = new Color32[TexSize * TexSize];
            for (int y = 0; y < TexSize; y++)
                for (int x = 0; x < TexSize; x++)
                    px[y * TexSize + x] = new Color32(255, 255, 255, (byte)(OnLine(x) || OnLine(y) ? 255 : 0));
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        static bool OnLine(int p) => p < LinePixels / 2 || p >= TexSize - LinePixels / 2;

        /// <summary>A center point and two rings: solid out to FadeStart, then fading to nothing at FloorRadius.</summary>
        static Mesh BuildMesh()
        {
            var verts = new Vector3[1 + Segments * 2];
            var uvs = new Vector2[verts.Length];
            var colors = new Color[verts.Length];
            var tris = new int[Segments * 9];
            colors[0] = Color.white;
            for (int i = 0; i < Segments; i++)
            {
                float a = i * Mathf.PI * 2 / Segments;
                var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                int inner = 1 + i, outer = inner + Segments;
                verts[inner] = dir * FadeStart;
                verts[outer] = dir * FloorRadius;
                colors[inner] = Color.white;
                colors[outer] = new Color(1, 1, 1, 0);

                int nextInner = 1 + (i + 1) % Segments, nextOuter = nextInner + Segments, t = i * 9;
                tris[t] = 0; tris[t + 1] = inner; tris[t + 2] = nextInner;
                tris[t + 3] = inner; tris[t + 4] = outer; tris[t + 5] = nextOuter;
                tris[t + 6] = inner; tris[t + 7] = nextOuter; tris[t + 8] = nextInner;
            }
            for (int i = 0; i < verts.Length; i++) uvs[i] = new Vector2(verts[i].x, verts[i].z); // 1 texture repeat per meter

            var mesh = new Mesh { name = "Floor Grid", vertices = verts, uv = uvs, colors = colors, triangles = tris };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
