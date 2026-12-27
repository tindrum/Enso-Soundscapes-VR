// Enso Soundscapes (Unity port) — shadows of the tempo orbs on the moon.
// They come from a hidden light of their own, high up on the main light's side, so
// that they are nearly round and close to their orbs (see MoonGround.cs). Seen from
// that light, every orb is a plain disc, and whatever lies behind a disc is in its
// shadow: it gets none of the main light. So each frame the discs are drawn into one small
// picture taken from the light's side, and the moon's shader (MoonLight.cginc)
// looks up each point of the ground in it. The headset does one lookup per
// pixel, however many orbs there are.
using UnityEngine;

namespace Enso.UnityApp
{
    public static class OrbShadows
    {
        const int Width = 1024, Height = 1024;      // pixels, under 2 cm each
        const float LargestOrb = 0.7f;              // room around the outer ring, meters
        const float HalfWidth = OrbitModel.OuterRadius + LargestOrb;
        const int MaxOrbs = 64;

        static readonly Vector4[] orbs = new Vector4[MaxOrbs]; // position, and radius in w
        static readonly float[] solid = new float[MaxOrbs];
        static readonly byte[] pixels = new byte[Width * Height];
        static int count;
        static bool blank;
        static Texture2D map;

        public static void Create()
        {
            count = 0;
            blank = false;
            map = MoonGround.Made(new Texture2D(Width, Height, TextureFormat.R8, false, true)
            {
                name = "Orb Shadows", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            });
            Shader.SetGlobalTexture("_OrbShadow", map);
        }

        /// <summary>
        /// Call once per frame for each orb you can see: where it is from the middle of the rings, how wide
        /// it is in meters, and how solid (0 to 1). Does nothing while the moon is hidden.
        /// </summary>
        public static void Add(Vector3 onRing, float size, float alpha)
        {
            if (!MoonGround.Shown || count == MaxOrbs) return;
            orbs[count] = new Vector4(onRing.x, onRing.y + OrbitArray.Height, onRing.z, size / 2);
            solid[count++] = alpha;
        }

        /// <summary>Draws the orbs added this frame, as seen from a light at this bearing and height in degrees.</summary>
        public static void Draw(float bearing, float height)
        {
            float b = bearing * Mathf.Deg2Rad, h = height * Mathf.Deg2Rad;
            // Across and up in the picture. Both are at right angles to the light.
            var across = new Vector3(Mathf.Cos(b), 0, -Mathf.Sin(b));
            var up = new Vector3(-Mathf.Sin(b) * Mathf.Sin(h), Mathf.Cos(h), -Mathf.Cos(b) * Mathf.Sin(h));
            float halfHeight = OrbitModel.OuterRadius * Mathf.Sin(h) + LargestOrb, middle = OrbitArray.Height * Mathf.Cos(h);
            float perX = 0.5f / HalfWidth, perY = 0.5f / halfHeight; // picture widths and heights per meter
            Shader.SetGlobalVector("_OrbShadowAcross", new Vector4(across.x * perX, 0, across.z * perX, 0.5f));
            Shader.SetGlobalVector("_OrbShadowUp", new Vector4(up.x * perY, up.y * perY, up.z * perY, 0.5f - middle * perY));
            Shader.SetGlobalFloat("_OrbShadowBelow", OrbitArray.Height);

            if (count == 0 && blank) return;
            System.Array.Clear(pixels, 0, pixels.Length);
            for (int i = 0; i < count; i++)
            {
                Vector4 o = orbs[i];
                Disc((o.x * across.x + o.z * across.z) * perX + 0.5f, (o.x * up.x + o.y * up.y + o.z * up.z - middle) * perY + 0.5f,
                     o.w, 1f / (perX * Width), 1f / (perY * Height), solid[i]);
            }
            blank = count == 0;
            count = 0;
            map.LoadRawTextureData(pixels);
            map.Apply(false);
        }

        /// <summary>One disc with a smooth edge a pixel wide. Leaves the picture's border empty, because it stands for everything outside.</summary>
        static void Disc(float u, float v, float radius, float metersX, float metersY, float alpha)
        {
            float cx = u * Width - 0.5f, cy = v * Height - 0.5f, reachX = radius / metersX + 1, reachY = radius / metersY + 1;
            int x0 = Mathf.Max(1, Mathf.FloorToInt(cx - reachX)), x1 = Mathf.Min(Width - 2, Mathf.CeilToInt(cx + reachX));
            int y0 = Mathf.Max(1, Mathf.FloorToInt(cy - reachY)), y1 = Mathf.Min(Height - 2, Mathf.CeilToInt(cy + reachY));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x - cx) * metersX, dy = (y - cy) * metersY;
                    float cover = Mathf.Clamp01((radius - Mathf.Sqrt(dx * dx + dy * dy)) / metersX + 0.5f);
                    byte shade = (byte)(cover * Mathf.Clamp01(alpha) * 255f);
                    if (shade > pixels[y * Width + x]) pixels[y * Width + x] = shade;
                }
        }
    }
}
