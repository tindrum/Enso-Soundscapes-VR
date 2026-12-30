// Enso Soundscapes (Unity port) — the colors along the beam of a controller that points at the Mandelbrot set on the monolith. The far end slowly takes
// on the color that it points at, and every color wanders down the beam to your hand, so that the last few are in it at once.
using System;

namespace Enso
{
    public sealed class BeamColors
    {
        public const int Points = 8;            // along the beam, from your hand to its end
        const double Follow = 0.6;              // seconds for the far end to take on a color
        const double Wander = 0.45;              // seconds from each point to the next
        const double ToWhite = 0.25;            // seconds, once the ride is over

        /// <summary>Red, green and blue of every point, 0 to 1, as on a screen.</summary>
        public readonly float[] Rgb = new float[3 * Points];
        readonly float[] toward = { 1, 1, 1 };

        public BeamColors() => Begin();

        /// <summary>All white, as when you begin to point.</summary>
        public void Begin()
        {
            for (int i = 0; i < Rgb.Length; i++) Rgb[i] = 1;
            toward[0] = toward[1] = toward[2] = 1;
        }

        /// <summary>From now on it turns to this color, until another one comes. Over black there is none, so it keeps the last.</summary>
        public void PointAt(float r, float g, float b)
        {
            toward[0] = r;
            toward[1] = g;
            toward[2] = b;
        }

        public void Move(double seconds, bool over)
        {
            if (over) toward[0] = toward[1] = toward[2] = 1;
            float end = Part(seconds, over ? ToWhite : Follow), next = Part(seconds, over ? ToWhite : Wander);
            for (int i = 0; i < Points; i++)    // from your hand outward, so that each takes the color its neighbor had
                for (int k = 0; k < 3; k++)
                {
                    int at = 3 * i + k;
                    if (i == Points - 1 || over) Rgb[at] += (toward[k] - Rgb[at]) * end;
                    else Rgb[at] += (Rgb[at + 3] - Rgb[at]) * next;
                }
        }

        static float Part(double seconds, double settle) => (float)(1 - Math.Exp(-seconds / settle));
    }
}
