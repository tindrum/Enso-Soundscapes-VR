// Enso Soundscapes (Unity port) — the moon's three lights, seen as small suns in
// the sky, each where its light comes from. They belong to the moon ground, so
// they are hidden along with it. The shader (MoonSuns.shader) puts them in place.
using UnityEngine;

namespace Enso.UnityApp
{
    public static class MoonSuns
    {
        public const string ObjectName = "Suns";

        // how wide each looks, in degrees; the real sun and moon are about 0.53
        const float SunWidth = 0.53f, ColoredWidth = 0.265f;
        const float Margin = 0.3f; // empty space around each disc, for the shader to enlarge and soften it

        // ---- mostly white, with a cast of the light they give; the last number is how strongly they show ----
        static readonly Color Sun = new Color(1f, 0.96f, 0.80f);
        static readonly Color Magenta = new Color(1f, 0.75f, 1f, 0.15f);
        static readonly Color Cyan = new Color(0.75f, 1f, 1f, 0.15f);

        public static void Create(Transform moon)
        {
            var material = Resources.Load<Material>("EnsoMaterials/EnsoMoonSuns");
            if (material == null) { Debug.LogError("[Enso] The suns' material is missing from Resources."); return; }

            var verts = new Vector3[12];
            var colors = new Color[12];
            var sizes = new Vector2[12];
            var tris = new int[18];
            for (int i = 0; i < 3; i++)
            {
                float radius = (i == 0 ? SunWidth : ColoredWidth) / 2 * Mathf.Deg2Rad, half = radius + Margin * Mathf.Deg2Rad;
                for (int k = 0; k < 4; k++)
                {
                    int v = i * 4 + k;
                    verts[v] = new Vector3(k % 2 == 0 ? -half : half, k < 2 ? -half : half, i);
                    colors[v] = (i == 0 ? Sun : i == 1 ? Magenta : Cyan).linear; // mesh colors reach the shader as they are
                    sizes[v] = new Vector2(radius, 0);
                }
                int t = i * 6, first = i * 4;
                tris[t] = first; tris[t + 1] = first + 2; tris[t + 2] = first + 3;
                tris[t + 3] = first; tris[t + 4] = first + 3; tris[t + 5] = first + 1;
            }
            var mesh = MoonGround.Made(new Mesh { name = "Moon Suns", vertices = verts, colors = colors, uv = sizes, triangles = tris });
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000); // the shader moves them, so never skip them as out of view

            var go = new GameObject(ObjectName);
            go.transform.SetParent(moon, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
