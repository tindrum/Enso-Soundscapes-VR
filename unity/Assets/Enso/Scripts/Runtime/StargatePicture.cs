// Enso Soundscapes (Unity port) — one of the pictures from space in the light show (StargateShow.cs). It finds out by itself how
// colorful and how round the picture is, so that a picture you add takes its place among the others without any setup.
using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Enso.UnityApp
{
    sealed class StargatePicture
    {
        // Lower this and more pictures turn about their middle. NASA's round ones score 0.5 to 1.1, and the others less than 0.3.
        const float RoundFrom = 0.4f;

        const int Size = 32;               // it is looked at this small
        const float Black = 0.07f;         // the same as on the Nebula material
        const int Rings = 8;

        public Texture2D Picture;
        public bool Large;
        public float Away;                 // meters
        /// <summary>0 = gray. The most colorful ones are around 0.25.</summary>
        public float Colorful { get; private set; }
        public bool Round { get; private set; }
        /// <summary>It was asked for, and the answer isn't here yet.</summary>
        public bool Waiting { get; private set; }

        /// <summary>Has the graphics chip shrink the picture and send it back, without waiting for it. Until then it counts as gray and not round.</summary>
        public void Measure()
        {
            if (!SystemInfo.supportsAsyncGPUReadback) return;
            var small = RenderTexture.GetTemporary(Size, Size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var before = RenderTexture.active;
            Graphics.Blit(Picture, small);
            RenderTexture.active = before;
            Waiting = true;
            AsyncGPUReadback.Request(small, 0, TextureFormat.RGBA32, answer =>
            {
                if (answer.hasError) Debug.LogWarning("[Enso] Couldn't look at a picture for the light show, so it counts as a gray one.");
                else Judge(answer.GetData<Color32>());
                RenderTexture.ReleaseTemporary(small);
                Waiting = false;
            });
        }

        void Judge(NativeArray<Color32> dots)
        {
            Tally light = new Tally(), color = new Tally(), redGreen = new Tally(), yellowBlue = new Tally();
            float sum = 0, x1 = 0, y1 = 0, xx = 0, yy = 0, xy = 0;
            for (int i = 0; i < Size * Size; i++)
            {
                float x = (i % Size + 0.5f) / Size * 2 - 1, y = (i / Size + 0.5f) / Size * 2 - 1, away = Mathf.Sqrt(x * x + y * y);
                if (away >= 1) continue; // the corners don't show
                float r = Seen(dots[i].r), g = Seen(dots[i].g), b = Seen(dots[i].b), l = (r + g + b) / 3;
                int ring = (int)(away * Rings);
                light.Add(ring, l);
                color.Add(ring, Mathf.Max(r, g, b) - Mathf.Min(r, g, b));
                redGreen.Add(ring, r - g);
                yellowBlue.Add(ring, (r + g) / 2 - b);
                sum += l; x1 += l * x; y1 += l * y; xx += l * x * x; yy += l * y * y; xy += l * x * y;
            }
            // Many different colors count for more than a lot of one color.
            Colorful = Length(redGreen.Spread, yellowBlue.Spread) + 0.3f * Length(redGreen.Mean, yellowBlue.Mean);
            if (sum < 1e-3f) return;
            x1 /= sum; y1 /= sum;
            xx = xx / sum - x1 * x1; yy = yy / sum - y1 * y1; xy = xy / sum - x1 * y1;
            float stretched = Length(xx - yy, 2 * xy) / Mathf.Max(xx + yy, 1e-5f);
            // Good: light and color depend only on the distance from the middle. Bad: longer one way than the other, or off to one side.
            Round = light.InRings + color.InRings - 1.5f * stretched - 2 * Length(x1, y1) > RoundFrom;
        }

        static float Seen(byte c) => Mathf.Clamp01((c / 255f - Black) / (1 - Black));
        static float Length(float a, float b) => Mathf.Sqrt(a * a + b * b);

        /// <summary>Adds up one property of all the dots, and of those in each ring around the middle.</summary>
        sealed class Tally
        {
            readonly float[] sums = new float[Rings];
            readonly int[] counts = new int[Rings];
            float sum, squares;
            int count;

            public void Add(int ring, float v)
            {
                ring = Math.Min(ring, Rings - 1);
                sums[ring] += v; counts[ring]++;
                sum += v; squares += v * v; count++;
            }

            public float Mean => sum / count;
            float Variance => Mathf.Max(0, squares / count - Mean * Mean);
            public float Spread => Mathf.Sqrt(Variance);

            /// <summary>How much of the difference between the dots is one between rings: 1 = every ring is the same all the way round.</summary>
            public float InRings
            {
                get
                {
                    float between = 0;
                    for (int i = 0; i < Rings; i++)
                        if (counts[i] > 0) between += sums[i] * sums[i] / counts[i];
                    return Mathf.Clamp01((between / count - Mean * Mean) / Mathf.Max(Variance, 1e-6f));
                }
            }
        }
    }
}
