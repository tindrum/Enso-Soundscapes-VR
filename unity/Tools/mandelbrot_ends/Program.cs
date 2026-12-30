// Finds tiny copies of the Mandelbrot set for MandelbrotEnds.cs, and picks the ones with the most color around them. It takes about a minute.
// With .NET 8 installed, in this folder: dotnet run -c Release > list.txt
// Then put the lines into MandelbrotEnds.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Enso;

static class Program
{
    // Where to look, how far around it, and how far apart they must be. The two halves of the set are mirror images, so it looks only at positive y, and
    // keeps the picks apart there, so that none is the mirror image of another. With one name, every second pick goes to the other side of the middle line.
    // With two, each gets its own six. (Negative y is on the left on the monolith.)
    static readonly (string Name, string Left, double X, double Y, double Around, double Apart)[] Areas =
    {
        ("The spike at the top", null, -1.72, 0, 0.13, 0.008),
        ("The right side branch", "The left side branch", -0.16, 1.03, 0.09, 0.008),
        ("The right cleft between the head and the body", "The left cleft", -0.76, 0.13, 0.09, 0.008),
        ("The dimple at the bottom", null, 0.29, 0.018, 0.03, 0.003),
    };
    const int Depths = 6;                           // one pick at each, in each area
    const double Shallowest = 12.5, Step = 1.25;    // doublings from the whole set to a copy: how long a ride is
    const int Candidates = 22, Tries = 6000;        // candidates at each depth

    static void Main()
    {
        var random = new Random(5);
        var painter = new MandelbrotPainter(Environment.ProcessorCount);
        var periods = new int[4];
        foreach (var area in Areas)
        {
            var found = new Dictionary<string, MandelbrotCopy>[Depths];
            for (int d = 0; d < Depths; d++) found[d] = new Dictionary<string, MandelbrotCopy>();
            for (int t = 0; t < Tries && found.Any(f => f.Count < Candidates); t++)
            {
                double x = area.X + (random.NextDouble() * 2 - 1) * area.Around;
                double y = area.Y > 0 ? Math.Abs(area.Y + (random.NextDouble() * 2 - 1) * area.Around) : random.NextDouble() * 0.02;
                DeepNumber cx = DeepNumber.From(x), cy = DeepNumber.From(y);
                int n = MandelbrotCopies.Periods(cx, cy, 400, periods);
                for (int k = 0; k < n; k++)
                {
                    if (periods[k] < 6) continue;
                    var copy = MandelbrotCopies.Find(cx, cy, periods[k], 0.03);
                    if (copy == null || copy.Y.Value < (area.Y > 0 ? 0.002 : -1e-9)) continue;
                    if (Math.Abs(copy.X.Value - area.X) > area.Around || Math.Abs(copy.Y.Value - area.Y) > area.Around) continue;
                    double depth = (-Math.Log(copy.Size, 2) - Shallowest) / Step;
                    if (depth < 0 || depth >= Depths || found[(int)depth].Count >= Candidates) continue;
                    found[(int)depth][copy.X.Value.ToString("F9") + copy.Y.Value.ToString("F9")] = copy;
                }
            }
            Console.Error.WriteLine(area.Name + ": found " + string.Join(" ", found.Select(f => f.Count)));
            var picks = new List<MandelbrotCopy>();
            string[] lists = { "", "" };
            int each = area.Left == null ? 1 : 2;
            for (int d = 0; d < Depths; d++)
            {
                int left = each;
                foreach (var copy in found[d].Values.OrderByDescending(c => Color(painter, c, 2.2) + Color(painter, c, 12)).ToList())
                {
                    if (left == 0) break;
                    if (picks.Any(p => Math.Sqrt(Math.Pow((p.X - copy.X).Value, 2) + Math.Pow((p.Y - copy.Y).Value, 2)) < area.Apart)) continue;
                    picks.Add(copy);
                    left--;
                    int side = picks.Count % 2 == (d / 2) % 2 * (each - 1) ? -1 : 1, list = each == 1 || side > 0 ? 0 : 1; // the more colorful one goes to each side in turn
                    lists[list] += FormattableString.Invariant($"            new MandelbrotEnd({copy.X.Value:R}, {Tidy(side * copy.Y.Value):R}, {copy.SizeX:R}, {Tidy(side * copy.SizeY):R}),\n");
                }
                if (left > 0) Console.Error.WriteLine("Too few at depth " + d);
            }
            Console.Write("            // " + area.Name + "\n" + lists[0]);
            if (each > 1) Console.Write("            // " + area.Left + "\n" + lists[1]);
        }
        painter.Dispose();
    }

    /// <summary>On the middle line, y is exactly 0.</summary>
    static double Tidy(double y) => Math.Abs(y) < 1e-30 ? 0 : y;

    /// <summary>How colorful it is around a copy: strong colors, and many different ones.</summary>
    static double Color(MandelbrotPainter painter, MandelbrotCopy copy, double zoom)
    {
        var picture = new MandelbrotPicture { High = 288, Wide = 146, MostSteps = 6000 };
        picture.Place = new MandelbrotPlace { X = copy.X, Y = copy.Y, Height = MandelbrotRide.WholeHeight * copy.Size * zoom, Turn = MandelbrotRide.Upright + copy.Slant };
        painter.Paint(picture);
        while (!painter.Done) Thread.Sleep(0);
        if (painter.Error != null) throw painter.Error;
        painter.Finished();
        var hues = new double[12];
        double sum = 0;
        foreach (uint pixel in picture.Pixels)
        {
            double r = pixel & 255, g = pixel >> 8 & 255, b = pixel >> 16 & 255, most = Math.Max(r, Math.Max(g, b)), least = Math.Min(r, Math.Min(g, b));
            if (most < 40 || most == least) continue;
            double strong = (most - least) / 255;
            double hue = most == r ? ((g - b) / (most - least) + 6) % 6 : most == g ? (b - r) / (most - least) + 2 : (r - g) / (most - least) + 4;
            hues[(int)(hue * 2) % 12] += strong;
            sum += strong;
        }
        double many = hues.Where(h => h > 0).Sum(h => -h / sum * Math.Log(h / sum));
        return sum / picture.Pixels.Length * (0.4 + many);
    }
}
