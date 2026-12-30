// Enso Soundscapes (Unity port) — paints still pictures of the Mandelbrot set in the background, on a few threads of its own, so that the
// app never waits for them. MandelbrotRide.cs decides which ones, and MonolithFractal.cs shows them.
//
// How it stays exact far in: only the middle of a picture is worked out with all 36 decimal places. Every other point is followed by its small
// distance from that one, which fits in a double. This is known as perturbation, here with Zhuoran's rebasing.
using System;
using System.Diagnostics;
using System.Threading;

namespace Enso
{
    /// <summary>What a view shows: its middle, its height, and how far it is turned, counterclockwise in radians.</summary>
    public struct MandelbrotPlace
    {
        public DeepNumber X, Y;
        public double Height, Turn;

        /// <summary>From here to the middle of another place, in heights of this view: to the right and up.</summary>
        public void ToView(DeepNumber x, DeepNumber y, out double right, out double up)
        {
            double dx = (x - X).Value / Height, dy = (y - Y).Value / Height, c = Math.Cos(Turn), s = Math.Sin(Turn);
            right = dx * c + dy * s;
            up = dy * c - dx * s;
        }

        /// <summary>The other way round.</summary>
        public void FromView(double right, double up, out DeepNumber x, out DeepNumber y)
        {
            double c = Math.Cos(Turn), s = Math.Sin(Turn);
            x = X + (right * c - up * s) * Height;
            y = Y + (right * s + up * c) * Height;
        }
    }

    public sealed class MandelbrotPicture
    {
        // What a picture shows around its middle, in heights of the view: a little more than the monolith's 4 by 9.
        public const double HalfWide = 0.5 * 4 / 9 * 1.25, HalfHigh = 0.5 * 1.1;
        public const int Cell = 16;             // pixels

        public MandelbrotPlace Place;
        public int Wide, High, MostSteps;
        public double FocusRight, FocusUp;      // look for a copy near here
        public bool Search;
        public int Lap;                         // see MandelbrotRide
        public uint[] Pixels = new uint[0];     // red in the lowest byte
        /// <summary>For each square of 16 pixels: the edge of the set, or its threads, pass through it.</summary>
        public bool[] Busy = new bool[0];
        /// <summary>For each of the same squares: most of it is inside the set, so it is black.</summary>
        public bool[] Black = new bool[0];
        /// <summary>The color of each of them without its black, as on a screen: red, green and blue, bright enough for a beam. Red is -1 where there is none.</summary>
        public float[] Colors = new float[0];
        public int CellsWide, CellsHigh;
        public double Seconds;
        public MandelbrotCopy Copy;
        public int NextSteps;                   // how many steps the next one needs
    }

    public sealed class MandelbrotPainter : IDisposable
    {
        const double Escaped = 1e6;             // squared distance. Large, so that the colors have no steps
        const int Block = 32;                   // pixels: the threads take the picture in squares of this
        const float Inside = -1, Unknown = -2;

        readonly Thread[] threads;
        readonly SemaphoreSlim begin = new SemaphoreSlim(0), help = new SemaphoreSlim(0);
        readonly CountdownEvent finished;
        readonly System.Random random;
        readonly int[] periods = new int[4];
        volatile bool stop;
        volatile int state;                     // 0 idle, 1 painting, 2 done
        MandelbrotPicture picture;
        float[] steps = new float[0];
        int[] inside = new int[0];              // black pixels in each square
        double[] middle = new double[0];        // the path of the middle: x, y, x, y ...
        int middleLast, nextBlock, blocksWide, blocksHigh;

        /// <summary>What went wrong, if anything did. Then it paints no more.</summary>
        public Exception Error { get; private set; }
        public bool Done => state == 2 || Error != null;
        public bool Idle => state == 0 && Error == null;

        public MandelbrotPainter(int threadCount, int seed)
        {
            random = new System.Random(seed);
            finished = new CountdownEvent(threadCount);
            threads = new Thread[threadCount];
            for (int i = 0; i < threadCount; i++)
            {
                threads[i] = new Thread(i == 0 ? (ThreadStart)Lead : Help) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Mandelbrot " + i };
                threads[i].Start();
            }
        }

        /// <summary>Starts on a picture. Leave it alone until Finished returns it.</summary>
        public void Paint(MandelbrotPicture p)
        {
            if (!Idle) throw new InvalidOperationException("Still painting.");
            picture = p;
            state = 1;
            begin.Release();
        }

        /// <summary>The finished picture, once, or null.</summary>
        public MandelbrotPicture Finished()
        {
            if (state != 2) return null;
            state = 0;
            return picture;
        }

        public void Dispose()
        {
            stop = true;
            begin.Release();
            help.Release(threads.Length);
        }

        void Lead()
        {
            while (true)
            {
                begin.Wait();
                if (stop) return;
                try
                {
                    var watch = Stopwatch.StartNew();
                    Prepare();
                    finished.Reset();
                    if (threads.Length > 1) help.Release(threads.Length - 1);
                    try { PaintBlocks(); }
                    finally { finished.Signal(); }
                    finished.Wait();
                    if (Error == null && !stop)
                    {
                        Color();
                        picture.Copy = picture.Search ? Search() : null;
                        picture.Seconds = watch.Elapsed.TotalSeconds;
                        state = 2;
                    }
                }
                catch (Exception e) { Error = e; }
            }
        }

        void Help()
        {
            while (true)
            {
                help.Wait();
                if (stop) return;
                try { PaintBlocks(); }
                catch (Exception e) { Error = e; }
                finally { finished.Signal(); }
            }
        }

        void Prepare()
        {
            var p = picture;
            int count = p.Wide * p.High;
            if (steps.Length != count) steps = new float[count];
            if (p.Pixels.Length != count) p.Pixels = new uint[count];
            for (int i = 0; i < count; i++) steps[i] = Unknown;
            p.CellsWide = (p.Wide + MandelbrotPicture.Cell - 1) / MandelbrotPicture.Cell;
            p.CellsHigh = (p.High + MandelbrotPicture.Cell - 1) / MandelbrotPicture.Cell;
            if (p.Busy.Length != p.CellsWide * p.CellsHigh) p.Busy = new bool[p.CellsWide * p.CellsHigh];
            if (p.Black.Length != p.Busy.Length) p.Black = new bool[p.Busy.Length];
            if (p.Colors.Length != 3 * p.Busy.Length) p.Colors = new float[3 * p.Busy.Length];
            if (inside.Length != p.Busy.Length) inside = new int[p.Busy.Length];
            if (middle.Length < 2 * p.MostSteps + 2) middle = new double[2 * p.MostSteps + 2];
            DeepNumber x = default, y = default;
            middle[0] = middle[1] = 0;
            middleLast = 0;
            while (middleLast < p.MostSteps)
            {
                MandelbrotCopies.Step(ref x, ref y, p.Place.X, p.Place.Y);
                double zx = x.Value, zy = y.Value;
                middleLast++;
                middle[2 * middleLast] = zx;
                middle[2 * middleLast + 1] = zy;
                if (zx * zx + zy * zy > 16) break; // the next one might not fit in a DeepNumber
            }
            blocksWide = (p.Wide + Block - 1) / Block;
            blocksHigh = (p.High + Block - 1) / Block;
            nextBlock = 0;
        }

        // ---------------- the points ----------------

        void PaintBlocks()
        {
            var p = picture;
            var brush = new Brush(this);
            while (!stop)
            {
                int block = Interlocked.Increment(ref nextBlock) - 1;
                if (block >= blocksWide * blocksHigh) return;
                int x = block % blocksWide * Block, y = block / blocksWide * Block;
                brush.Fill(x, y, Math.Min(x + Block, p.Wide) - 1, Math.Min(y + Block, p.High) - 1);
            }
        }

        readonly struct Brush
        {
            readonly float[] steps;
            readonly double[] middle;
            readonly int wide, last, most;
            readonly double originX, originY, rightX, rightY; // the first pixel seen from the middle, and one pixel to the right

            public Brush(MandelbrotPainter from)
            {
                var p = from.picture;
                steps = from.steps;
                middle = from.middle;
                wide = p.Wide;
                last = from.middleLast;
                most = p.MostSteps;
                double pixel = 2 * MandelbrotPicture.HalfHigh * p.Place.Height / p.High;
                rightX = pixel * Math.Cos(p.Place.Turn);
                rightY = pixel * Math.Sin(p.Place.Turn);
                double left = 0.5 - p.Wide * 0.5, bottom = 0.5 - p.High * 0.5;
                originX = left * rightX - bottom * rightY;
                originY = left * rightY + bottom * rightX;
            }

            /// <summary>
            /// The set has no holes. So if the whole outline of a square is inside it, then all of the square is. That saves the
            /// slowest points.
            /// </summary>
            public void Fill(int x0, int y0, int x1, int y1)
            {
                if (x1 - x0 < 6 || y1 - y0 < 6)
                {
                    for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) At(x, y);
                    return;
                }
                bool inside = true;
                for (int x = x0; x <= x1; x++) inside = At(x, y0) & At(x, y1) & inside;
                for (int y = y0 + 1; y < y1; y++) inside = At(x0, y) & At(x1, y) & inside;
                if (inside)
                {
                    for (int y = y0 + 1; y < y1; y++) for (int x = x0 + 1; x < x1; x++) steps[y * wide + x] = Inside;
                    return;
                }
                int midX = (x0 + x1) / 2, midY = (y0 + y1) / 2;
                Fill(x0 + 1, y0 + 1, midX, midY);
                Fill(midX + 1, y0 + 1, x1 - 1, midY);
                Fill(x0 + 1, midY + 1, midX, y1 - 1);
                Fill(midX + 1, midY + 1, x1 - 1, y1 - 1);
            }

            /// <summary>Works out one point. True if it is in the set.</summary>
            bool At(int px, int py)
            {
                double cx = originX + px * rightX - py * rightY, cy = originY + px * rightY + py * rightX;
                double dx = 0, dy = 0;
                var path = middle;
                int m = 0;
                for (int n = 1; n <= most; n++)
                {
                    double ax = path[m] + path[m] + dx, ay = path[m + 1] + path[m + 1] + dy;
                    double next = ax * dx - ay * dy + cx;
                    dy = ax * dy + ay * dx + cy;
                    dx = next;
                    m += 2;
                    double zx = path[m] + dx, zy = path[m + 1] + dy, size = zx * zx + zy * zy;
                    if (size > Escaped)
                    {
                        steps[py * wide + px] = (float)Math.Max(0, n + 1 - Math.Log(Math.Log(size) * 0.5) * 1.4426950408889634);
                        return false;
                    }
                    if (size < dx * dx + dy * dy || m == 2 * last)
                    {
                        dx = zx;
                        dy = zy;
                        m = 0;
                    }
                }
                steps[py * wide + px] = Inside;
                return true;
            }
        }

        // ---------------- the colors ----------------

        // One turn of the colors, as on a screen: red, green and blue. The set itself is black, like the monolith.
        static readonly float[] Wheel =
        {
            0.02f, 0.03f, 0.16f,   0.03f, 0.16f, 0.52f,   0.10f, 0.48f, 0.80f,   0.62f, 0.88f, 0.92f,
            0.98f, 0.86f, 0.55f,   0.94f, 0.52f, 0.12f,   0.58f, 0.12f, 0.20f,   0.22f, 0.04f, 0.30f
        };
        const int Shades = 1024;
        static readonly float[] Smooth = SmoothWheel();
        const float Turns = 0.85f;              // turns of the wheel for every doubling of the steps
        const float DarkBelow = 3, FullFrom = 16; // steps. Far from the set it is as black as the monolith
        const float BusyFrom = 0.35f;           // steps from one pixel to the next: close to the edge
        const float ThreadFrom = 0.8f, ThreadFull = 6f; // the same, for the glow of the edge and its threads
        const float Relief = 0.45f;             // how strongly slopes are lit, from the upper left

        const float DarkestForBeam = 0.08f, BeamAtLeast = 0.7f, LessGray = 0.8f; // a beam doesn't take on anything darker, is at least this bright, and is
        // stronger in color than the picture, because white has a meaning of its own: the ride is over

        static float[] SmoothWheel()
        {
            var smooth = new float[Shades * 3];
            int stops = Wheel.Length / 3;
            for (int i = 0; i < Shades; i++)
            {
                float at = (float)i * stops / Shades;
                int a = (int)at, b = (a + 1) % stops;
                float t = at - a;
                t = t * t * (3 - 2 * t);
                for (int k = 0; k < 3; k++) smooth[3 * i + k] = Wheel[3 * a + k] + (Wheel[3 * b + k] - Wheel[3 * a + k]) * t;
            }
            return smooth;
        }

        static float Ramp(float from, float to, float v)
        {
            float t = Math.Max(0, Math.Min(1, (v - from) / (to - from)));
            return t * t * (3 - 2 * t);
        }

        void Color()
        {
            var p = picture;
            int wide = p.Wide, high = p.High;
            Array.Clear(p.Busy, 0, p.Busy.Length);
            Array.Clear(inside, 0, inside.Length);
            Array.Clear(p.Colors, 0, p.Colors.Length);
            double highest = 0;
            int outside = 0, late = 0;
            for (int y = 0; y < high; y++)
                for (int x = 0; x < wide; x++)
                {
                    int i = y * wide + x;
                    float here = steps[i];
                    float left = steps[x > 0 ? i - 1 : i], right = steps[x < wide - 1 ? i + 1 : i];
                    float below = steps[y > 0 ? i - wide : i], above = steps[y < high - 1 ? i + wide : i];
                    if (here < 0)
                    {
                        p.Pixels[i] = 0xff000000;
                        inside[y / MandelbrotPicture.Cell * p.CellsWide + x / MandelbrotPicture.Cell]++;
                        if (left >= 0 || right >= 0 || below >= 0 || above >= 0) p.Busy[y / MandelbrotPicture.Cell * p.CellsWide + x / MandelbrotPicture.Cell] = true;
                        continue;
                    }
                    outside++;
                    if (here > p.MostSteps * 0.7f) late++;
                    if (here > highest) highest = here;
                    // How fast the steps change here says how near the edge is.
                    bool edge = left < 0 || right < 0 || below < 0 || above < 0;
                    if (left < 0) left = here;
                    if (right < 0) right = here;
                    if (below < 0) below = here;
                    if (above < 0) above = here;
                    float gx = (right - left) * 0.5f, gy = (above - below) * 0.5f;
                    float slope = (float)Math.Sqrt(gx * gx + gy * gy);
                    if (edge || slope > BusyFrom) p.Busy[y / MandelbrotPicture.Cell * p.CellsWide + x / MandelbrotPicture.Cell] = true;

                    float turn = (float)Math.Log(here + 4) * 1.442695f * Turns;
                    int shade = (int)((turn - (float)Math.Floor(turn)) * Shades) % Shades * 3;
                    float lit = Ramp(DarkBelow, FullFrom, here);
                    float light = 1 + Relief * (gx - gy) / (slope + 0.12f);
                    float thread = Ramp(ThreadFrom, ThreadFull, slope) * 0.6f;
                    float r = Smooth[shade] * light, g = Smooth[shade + 1] * light, b = Smooth[shade + 2] * light;
                    r += (1f - r) * thread;
                    g += (0.93f - g) * thread;
                    b += (0.78f - b) * thread;
                    int cell = 3 * (y / MandelbrotPicture.Cell * p.CellsWide + x / MandelbrotPicture.Cell);
                    p.Colors[cell] += Smooth[shade] * lit; // without the glow of the threads, which would make every beam white
                    p.Colors[cell + 1] += Smooth[shade + 1] * lit;
                    p.Colors[cell + 2] += Smooth[shade + 2] * lit;
                    p.Pixels[i] = Byte(r * lit) | Byte(g * lit) << 8 | Byte(b * lit) << 16 | 0xff000000;
                }
            for (int i = 0; i < inside.Length; i++)
            {
                const int all = MandelbrotPicture.Cell * MandelbrotPicture.Cell;
                p.Black[i] = inside[i] * 2 > all;
                float r = p.Colors[3 * i], g = p.Colors[3 * i + 1], b = p.Colors[3 * i + 2], most = Math.Max(r, Math.Max(g, b));
                bool none = p.Black[i] || most < DarkestForBeam * (all - inside[i]);
                float gray = Math.Min(r, Math.Min(g, b)) * LessGray, left = most > 0 ? most / (most - gray) : 0;
                r = (r - gray) * left;
                g = (g - gray) * left;
                b = (b - gray) * left;
                float bright = none ? 0 : (BeamAtLeast + (1 - BeamAtLeast) * Math.Min(1, most / (all - inside[i]))) / most;
                p.Colors[3 * i] = none ? -1 : r * bright;
                p.Colors[3 * i + 1] = g * bright;
                p.Colors[3 * i + 2] = b * bright;
            }
            // More steps if many points only just got away, and fewer if none came near the limit.
            double next = p.MostSteps;
            if (late > outside * 0.004) next *= 1.6;
            else if (highest < p.MostSteps * 0.4) next *= 0.75;
            p.NextSteps = (int)Math.Max(FewestSteps, Math.Min(next, MostStepsEver));
        }

        public const int FewestSteps = 400, MostStepsEver = 30000;

        static uint Byte(float v) => (uint)(Math.Max(0, Math.Min(1, v)) * 255 + 0.5f);

        // ---------------- a copy to arrive at ----------------

        // The best number of doublings to reach a copy, and how much worse a doubling more or less is than being farther from the focus.
        const double BestDoublings = 13, FarOff = 6, Chance = 3;
        const double SmallestCopy = 1e-28;      // see DeepNumber
        const int Tries = 48;
        const double SearchSeconds = 0.25;      // at most

        MandelbrotCopy Search()
        {
            var p = picture;
            MandelbrotCopy best = null;
            double bestScore = double.MaxValue;
            var watch = Stopwatch.StartNew();
            for (int i = 0; i < Tries && !stop && watch.Elapsed.TotalSeconds < SearchSeconds; i++)
            {
                // Close to the focus at first, and then farther and farther from it.
                double spread = 0.02 + 0.4 * i / Tries;
                double right = p.FocusRight + (random.NextDouble() * 2 - 1) * spread, up = p.FocusUp + (random.NextDouble() * 2 - 1) * spread;
                if (Math.Abs(right) > 0.5 * 4 / 9 || Math.Abs(up) > 0.5) continue;
                int cell = CellAt(p, right, up);
                if (cell < 0 || !p.Busy[cell]) continue;
                p.Place.FromView(right, up, out var x, out var y);
                int found = MandelbrotCopies.Periods(x, y, p.MostSteps, periods);
                for (int k = 0; k < found; k++)
                {
                    if (periods[k] < 3) continue;
                    var copy = MandelbrotCopies.Find(x, y, periods[k], p.Place.Height * 0.25);
                    if (copy == null || copy.Size < SmallestCopy) continue;
                    p.Place.ToView(copy.X, copy.Y, out double r, out double u);
                    if (Math.Abs(r) > 0.5 * 4 / 9 || Math.Abs(u) > 0.5) continue;
                    double doublings = Math.Log(p.Place.Height / (MandelbrotRide.WholeHeight * copy.Size)) * 1.4426950408889634;
                    if (doublings < 0.5) continue;
                    double off = Math.Sqrt((r - p.FocusRight) * (r - p.FocusRight) + (u - p.FocusUp) * (u - p.FocusUp));
                    double score = Math.Abs(doublings - BestDoublings) + off * FarOff + random.NextDouble() * Chance;
                    if (score >= bestScore) continue;
                    bestScore = score;
                    best = copy;
                }
            }
            return best;
        }

        /// <summary>The square of 16 pixels at this place in the picture, or -1 if it is outside.</summary>
        public static int CellAt(MandelbrotPicture p, double right, double up)
        {
            int x = (int)Math.Floor((right / MandelbrotPicture.HalfWide * 0.5 + 0.5) * p.Wide / MandelbrotPicture.Cell);
            int y = (int)Math.Floor((up / MandelbrotPicture.HalfHigh * 0.5 + 0.5) * p.High / MandelbrotPicture.Cell);
            return x < 0 || y < 0 || x >= p.CellsWide || y >= p.CellsHigh ? -1 : y * p.CellsWide + x;
        }
    }
}
