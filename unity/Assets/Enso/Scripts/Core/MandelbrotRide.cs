// Enso Soundscapes (Unity port) — an endless ride into the Mandelbrot set, for the monolith (MonolithFractal.cs). It zooms in all the time.
// While you steer, it zooms toward where you point. Otherwise it picks a tiny copy of the whole set ahead, and heads for that. When it gets
// there, the copy fades over into the real thing and the ride goes on, so it never runs out of decimal places.
//
// There is a new picture every second or two (MandelbrotPainter.cs), of a smaller part than the one before. In between, the newest few
// are stretched, each on top of the last. Zooming toward a point in view never shows anything that wasn't in view before, so
// there is always a picture for all of it.
//
// If you steer into the black, where points never get away, there is no way back once it fills more than 60% of the view. The ride goes on
// into the black by itself, and is over when there is nothing else.
//
// Places on the monolith are in heights of the view, to the right of its middle and up.
using System;

namespace Enso
{
    public sealed class MandelbrotRide : IDisposable
    {
        // ---- how it moves. A doubling makes everything twice as large ----
        public const double SecondsPerDoubling = 3.6, SecondsSteering = 2.6;
        /// <summary>With "Photosensitive safe" checked it takes this many times as long.</summary>
        public const double CalmFactor = 1.6;
        const double Settle = 0.35;             // seconds for the direction to follow your hand
        const double PaceSettle = 0.6;          // seconds to change speed
        const double Pull = 1.0;                // how fast what it heads for comes to the middle, or what you steer for under your ray
        const double Near = 0.03;               // steering this near the edge of the set is exact
        const double CaughtFrom = 0.6;          // steering at black while more than this much of the view is black: no way back
        const double Clear = 0.08;              // caught, you still steer within the black, but not nearer to its edge than this
        const double Rest = 2.5;                // seconds that the whole set stands still at the very first

        // ---- the whole set, upright on a tall narrow face: its long thread points up ----
        public const double WholeHeight = 5.6, WholeX = -0.6, Upright = Math.PI / 2;
        const double DeepEnough = 2e-27;        // the height of the view where it fades back to the whole set, wherever it is

        // ---- pictures ----
        public const int Layers = 5;
        const double NextFrom = 1.3;            // how much smaller the next picture must be
        const double FadeIn = 0.45, FadeAtCopy = 3.0; // seconds
        const double SlowFrom = 2.4, StopAt = 3.4; // slower when the newest picture is stretched this far, on a slow or busy processor
        static readonly int[] Sizes = { 1408, 1152, 896, 704 }; // pixels high, the best first
        const double TooSlow = 1.7, FastEnough = 0.6; // seconds for one picture, to go to a smaller or a larger size

        public sealed class Layer
        {
            public MandelbrotPlace Place;
            public double Shown, FadeSeconds;   // 0 to 1
            public double HalfWide;             // exact, because its width is rounded to whole pixels
            public bool Ready;
        }

        readonly MandelbrotPainter painter;
        readonly MandelbrotPicture picture = new MandelbrotPicture(), map = new MandelbrotPicture(); // the one in work, and the last one's squares
        readonly Layer[] layers = new Layer[Layers]; // the oldest first
        MandelbrotPlace view;
        MandelbrotCopy ahead;
        double towardX, towardY, pace, rest = Rest, lastX, lastY, took = 0.5;
        int lap, size, steps = MandelbrotPainter.FewestSteps;
        bool painting, delivering, steering, fadeSlowly = true;

        /// <summary>For testing without a clock.</summary>
        public bool Painting => painting;
        public bool PaintingDone => painter.Done;
        public MandelbrotPlace View => view;
        public int Lap => lap;
        /// <summary>You steered so far into the black that there is no way back. Only steering does that.</summary>
        public bool Caught { get; private set; }
        /// <summary>You were caught, and now everything is black.</summary>
        public bool Over { get; private set; }
        public MandelbrotCopy Ahead => ahead;
        public int Steps => steps;
        public double Took => took;
        public Exception Error => painter.Error;
        /// <summary>Where it zooms to at the moment.</summary>
        public double TowardX => towardX;
        public double TowardY => towardY;

        public MandelbrotRide(int threads, int seed)
        {
            painter = new MandelbrotPainter(threads, seed);
            for (int i = 0; i < Layers; i++) layers[i] = new Layer();
            view = Whole;
        }

        public void Dispose() => painter.Dispose();

        static MandelbrotPlace Whole => new MandelbrotPlace { X = DeepNumber.From(WholeX), Height = WholeHeight, Turn = Upright };

        /// <summary>Moves on. steer: you are pointing at (x, y). going: it moves by itself. calm: slower.</summary>
        public void Move(double seconds, bool steer, double x, double y, bool going, bool calm)
        {
            if (seconds <= 0) return;
            seconds = Math.Min(seconds, 0.1);
            if (steer && !steering) ahead = null;   // you decide now
            steering = steer;
            if (steer)
            {
                rest = 0;
                lastX = x = Clamp(x, HalfWide);
                lastY = y = Clamp(y, HalfHigh);
            }
            if (steer && !Caught && BlackAt(x, y) && BlackShare() > CaughtFrom)
            {
                Caught = true;
                ahead = null;
                FindDeep();
            }
            Head(seconds);

            if (rest > 0 && layers[Layers - 1].Shown >= 1) rest -= seconds;
            double doublings = steer || Caught ? 1 / SecondsSteering : going && rest <= 0 ? 1 / SecondsPerDoubling : 0;
            if (calm) doublings /= CalmFactor;
            pace += (doublings - pace) * (1 - Math.Exp(-seconds / PaceSettle));
            if (!steer && !Caught && !going && pace < 0.002) pace = 0;
            var newest = Newest;
            double sharp = newest == null ? 0 : Math.Max(0, Math.Min(1, (StopAt - newest.Place.Height / view.Height) / (StopAt - SlowFrom)));
            Zoom(pace * sharp * seconds);
            if (Caught) Over |= AllBlack();
            else Arrive();
            foreach (var layer in layers)
                if (layer.Ready) layer.Shown = Math.Min(1, layer.Shown + seconds / layer.FadeSeconds);
        }

        const double HalfWide = 0.5 * 4 / 9, HalfHigh = 0.5;
        static double Clamp(double v, double most) => Math.Max(-most, Math.Min(most, v));
        Layer Newest => layers[Layers - 1].Ready ? layers[Layers - 1] : null;

        /// <summary>Chooses the point to zoom toward, which stays where it is while everything else moves away from it.</summary>
        void Head(double seconds)
        {
            double x, y;
            if (Caught)
            {
                // Where you point, if that is well inside the black. Otherwise to the middle of the black.
                x = lastX;
                y = lastY;
                if (!steering || Clearance(x, y) < Clear) view.ToView(deepX, deepY, out x, out y);
            }
            else if (!steering && ahead != null)
            {
                // Beyond the copy, so that it slides to the middle.
                double c = ahead.SizeX * WholeX, s = ahead.SizeY * WholeX;
                view.ToView(ahead.X + c, ahead.Y + s, out x, out y);
                x *= 1 + Pull;
                y *= 1 + Pull;
            }
            else
            {
                // Toward your ray. If there is only plain color there, the nearest edge of the set comes to it. Black doesn't do that while you steer.
                x = lastX;
                y = lastY;
                if (!(steering && BlackAt(x, y)) && Edge(x, y, out double ex, out double ey))
                {
                    double off = Math.Sqrt((ex - x) * (ex - x) + (ey - y) * (ey - y));
                    double part = off <= Near ? 0 : (1 + Pull) * (1 - Near / off);
                    x += (ex - x) * part;
                    y += (ey - y) * part;
                }
            }
            x = Clamp(x, HalfWide);
            y = Clamp(y, HalfHigh);
            double follow = 1 - Math.Exp(-seconds / Settle);
            towardX += (x - towardX) * follow;
            towardY += (y - towardY) * follow;
        }

        /// <summary>The place nearest to this one where the edge of the set or one of its threads is.</summary>
        bool Edge(double x, double y, out double ex, out double ey)
        {
            ex = ey = 0;
            if (map.Wide == 0) return false;
            double best = double.MaxValue, scale = map.Place.Height / view.Height, turn = map.Place.Turn - view.Turn;
            view.ToView(map.Place.X, map.Place.Y, out double midX, out double midY);
            double c = Math.Cos(turn) * scale, s = Math.Sin(turn) * scale;
            for (int j = 0; j < map.CellsHigh; j++)
                for (int i = 0; i < map.CellsWide; i++)
                {
                    if (!map.Busy[j * map.CellsWide + i]) continue;
                    double px = ((i + 0.5) * MandelbrotPicture.Cell / map.Wide * 2 - 1) * MandelbrotPicture.HalfWide;
                    double py = ((j + 0.5) * MandelbrotPicture.Cell / map.High * 2 - 1) * MandelbrotPicture.HalfHigh;
                    double vx = midX + px * c - py * s, vy = midY + px * s + py * c;
                    if (Math.Abs(vx) > HalfWide || Math.Abs(vy) > HalfHigh) continue;
                    double off = (vx - x) * (vx - x) + (vy - y) * (vy - y);
                    if (off >= best) continue;
                    best = off;
                    ex = vx;
                    ey = vy;
                }
            return best < double.MaxValue;
        }

        bool BlackAt(double x, double y)
        {
            if (map.Wide == 0) return false;
            view.FromView(x, y, out var atX, out var atY);
            map.Place.ToView(atX, atY, out double right, out double up);
            int cell = MandelbrotPainter.CellAt(map, right, up);
            return cell >= 0 && map.Black[cell];
        }

        /// <summary>The color to point a beam at, as on a screen, 0 to 1. False where it is black: then the beam keeps the color it has.</summary>
        public bool ColorAt(double x, double y, out float r, out float g, out float b)
        {
            r = g = b = 0;
            if (map.Wide == 0) return false;
            view.FromView(Clamp(x, HalfWide), Clamp(y, HalfHigh), out var atX, out var atY);
            map.Place.ToView(atX, atY, out double right, out double up);
            int cell = MandelbrotPainter.CellAt(map, right, up);
            if (cell < 0 || map.Colors[3 * cell] < 0) return false;
            r = map.Colors[3 * cell];
            g = map.Colors[3 * cell + 1];
            b = map.Colors[3 * cell + 2];
            return true;
        }

        const int Across = 12, Up = 27;         // places to look at in the view
        static double PlaceX(int i) => ((i + 0.5) / Across * 2 - 1) * HalfWide;
        static double PlaceY(int j) => ((j + 0.5) / Up * 2 - 1) * HalfHigh;
        readonly bool[] blackAt = new bool[Across * Up];
        DeepNumber deepX, deepY;                // the middle of the black, once you are caught

        /// <summary>How far this place is from anything in view that isn't black. 0 if it isn't black itself.</summary>
        double Clearance(double x, double y)
        {
            if (!BlackAt(x, y)) return 0;
            for (int i = 0; i < blackAt.Length; i++) blackAt[i] = BlackAt(PlaceX(i % Across), PlaceY(i / Across));
            return ClearanceIn(x, y);
        }

        double ClearanceIn(double x, double y)
        {
            double least = 4;
            for (int i = 0; i < blackAt.Length; i++)
            {
                if (blackAt[i]) continue;
                double dx = PlaceX(i % Across) - x, dy = PlaceY(i / Across) - y;
                least = Math.Min(least, dx * dx + dy * dy);
            }
            return Math.Sqrt(least);
        }

        /// <summary>Finds the place in the black that is farthest from its edges, and near the middle of the view if there are several.</summary>
        void FindDeep()
        {
            for (int i = 0; i < blackAt.Length; i++) blackAt[i] = BlackAt(PlaceX(i % Across), PlaceY(i / Across));
            double best = double.MinValue, x = lastX, y = lastY;
            for (int i = 0; i < blackAt.Length; i++)
            {
                if (!blackAt[i]) continue;
                double px = PlaceX(i % Across), py = PlaceY(i / Across), score = ClearanceIn(px, py) - 0.1 * Math.Sqrt(px * px + py * py);
                if (score <= best) continue;
                best = score;
                x = px;
                y = py;
            }
            view.FromView(x, y, out deepX, out deepY);
        }

        /// <summary>There is nothing but black in view, and the picture that shows it has faded in.</summary>
        bool AllBlack()
        {
            if (Newest == null || Newest.Shown < 1) return false;
            const int across = 36, up = 80;     // about every square of the picture
            for (int j = 0; j <= up; j++)
                for (int i = 0; i <= across; i++)
                {
                    view.FromView(((double)i / across * 2 - 1) * HalfWide, ((double)j / up * 2 - 1) * HalfHigh, out var atX, out var atY);
                    map.Place.ToView(atX, atY, out double right, out double high);
                    int cell = MandelbrotPainter.CellAt(map, right, high);
                    if (cell < 0 || !map.Black[cell] || map.Busy[cell]) return false;
                }
            return true;
        }

        /// <summary>How much of the view is black, 0 to 1.</summary>
        double BlackShare()
        {
            int black = 0;
            for (int j = 0; j < Up; j++)
                for (int i = 0; i < Across; i++)
                    if (BlackAt(PlaceX(i), PlaceY(j))) black++;
            return (double)black / (Across * Up);
        }

        void Zoom(double doublings)
        {
            if (doublings <= 0) return;
            view.FromView(towardX, towardY, out var x, out var y);
            view.Height *= Math.Pow(2, -doublings);
            if (!steering && ahead != null)
            {
                double left = Math.Log(view.Height / (WholeHeight * ahead.Size)) * 1.4426950408889634;
                double turn = Math.IEEERemainder(Upright + ahead.Slant - view.Turn, 2 * Math.PI);
                // Copies are slanted, and it rolls until the next one is upright. Only so fast that no corner turns out of the pictures.
                double wide = (HalfWide - Math.Abs(towardX)) / (HalfHigh + Math.Abs(towardY)), high = (HalfHigh - Math.Abs(towardY)) / (HalfWide + Math.Abs(towardX));
                double most = doublings * 0.693 * Math.Min(wide, high);
                view.Turn += Clamp(left > 0.01 ? turn * Math.Min(1, 1.5 * doublings / left) : turn, most);
            }
            // The middle goes where that point stays put.
            double c = Math.Cos(view.Turn), s = Math.Sin(view.Turn);
            view.X = x + (towardY * s - towardX * c) * view.Height;
            view.Y = y + (-towardX * s - towardY * c) * view.Height;
        }

        // ---------------- from a copy to the whole set ----------------

        void Arrive()
        {
            if (ahead != null)
            {
                double whole = view.Height / (WholeHeight * ahead.Size);
                if (whole <= 1)
                {
                    ToWhole((view.X - ahead.X).Value, (view.Y - ahead.Y).Value, ahead.SizeX, ahead.SizeY, out double x, out double y);
                    if (whole > 0.3 && (x - WholeX) * (x - WholeX) + y * y < 1.5 * 1.5) BeginAgain(ahead.X, ahead.Y, ahead.SizeX, ahead.SizeY);
                    ahead = null; // or you steered past it
                }
            }
            if (view.Height < DeepEnough)
            {
                // Out of decimal places, before it reached a copy. What is in view fades into the whole set.
                double size = view.Height / WholeHeight, slant = view.Turn - Upright, sx = size * Math.Cos(slant), sy = size * Math.Sin(slant);
                BeginAgain(view.X + -sx * WholeX, view.Y + -sy * WholeX, sx, sy);
            }
        }

        static void ToWhole(double dx, double dy, double sx, double sy, out double x, out double y)
        {
            double most = Math.Max(Math.Abs(sx), Math.Abs(sy));
            sx /= most;
            sy /= most;
            double square = sx * sx + sy * sy;
            x = (dx * sx + dy * sy) / square / most;
            y = (dy * sx - dx * sy) / square / most;
        }

        /// <summary>Counts everything from a copy instead: nothing in view changes, but the next picture is of the whole set, and fades in slowly.</summary>
        void BeginAgain(DeepNumber midX, DeepNumber midY, double sx, double sy)
        {
            double size = Math.Sqrt(sx * sx + sy * sy), slant = Math.Atan2(sy, sx);
            void Turn(ref MandelbrotPlace p)
            {
                ToWhole((p.X - midX).Value, (p.Y - midY).Value, sx, sy, out double x, out double y);
                p.X = DeepNumber.From(Clamp(x, 100));
                p.Y = DeepNumber.From(Clamp(y, 100));
                p.Height /= size;
                p.Turn -= slant;
            }
            Turn(ref view);
            Turn(ref map.Place);
            foreach (var layer in layers) if (layer.Ready) Turn(ref layer.Place);
            if (painting) Turn(ref shifted);
            lap++;
            ahead = null;
            fadeSlowly = true;
            steps = MandelbrotPainter.FewestSteps;
        }

        // ---------------- pictures ----------------

        MandelbrotPlace shifted; // the place of the one in work, which can change meanwhile (see BeginAgain)
        bool slowly;

        /// <summary>
        /// Call every frame. When a picture is finished, returns it once. Copy it for as many frames as you like, into the texture that goes with the oldest
        /// layer, and then call Show.
        /// </summary>
        public MandelbrotPicture Paint()
        {
            if (delivering) return null;
            if (painting)
            {
                var done = painter.Finished();
                if (done == null) return null;
                painting = false;
                delivering = true;
                took += (done.Seconds - took) * 0.5;
                if (done.Seconds > TooSlow && size < Sizes.Length - 1) size++;
                else if (done.Seconds < FastEnough && size > 0) size--;
                if (done.Lap == lap)
                {
                    steps = done.NextSteps;
                    // Some places, such as the necks between two discs, never get finer with more steps, only slower.
                    if (done.Seconds > TooSlow) steps = Math.Min(steps, (int)(done.MostSteps * 0.7));
                    else if (done.Seconds > TooSlow / 2) steps = Math.Min(steps, done.MostSteps);
                    steps = Math.Max(steps, MandelbrotPainter.FewestSteps);
                    if (done.Copy != null && !Caught && (ahead == null || steering)) ahead = done.Copy;
                }
                return done;
            }
            if (!painter.Idle || layers[1].Ready && layers[1].Shown < 1) return null; // the oldest can still be seen through it
            var newest = Newest;
            // What will be in view when it is ready.
            double later = pace * (took + 0.4);
            var place = view;
            view.FromView(towardX, towardY, out var x, out var y);
            place.Height *= Math.Pow(2, -later);
            double c = Math.Cos(place.Turn), s = Math.Sin(place.Turn);
            place.X = x + (towardY * s - towardX * c) * place.Height;
            place.Y = y + (-towardX * s - towardY * c) * place.Height;
            if (newest != null && !fadeSlowly && newest.Place.Height < place.Height * NextFrom)
            {
                // Early if you steered away from where the last one was expected to be needed.
                newest.Place.ToView(view.X, view.Y, out double offX, out double offY);
                double half = view.Height / newest.Place.Height;
                bool covers = Math.Abs(offX) + HalfWide * half < MandelbrotPicture.HalfWide * 1.15 && Math.Abs(offY) + HalfHigh * half < MandelbrotPicture.HalfHigh * 1.1;
                if (covers || pace < 0.02) return null;
            }
            picture.Place = shifted = place;
            picture.High = Sizes[size];
            picture.Wide = (int)(picture.High * MandelbrotPicture.HalfWide / MandelbrotPicture.HalfHigh) / 2 * 2;
            picture.MostSteps = steps;
            picture.Lap = lap;
            picture.Search = !Caught && (ahead == null || steering);
            if (!steering && ahead == null && lastX == 0 && lastY == 0) { picture.FocusRight = towardX; picture.FocusUp = towardY; }
            else { picture.FocusRight = lastX; picture.FocusUp = lastY; }
            slowly = fadeSlowly;
            fadeSlowly = false;
            painting = true;
            painter.Paint(picture);
            return null;
        }

        /// <summary>The picture is in its texture. It becomes the newest layer, in place of the oldest: move the textures along in the same way.</summary>
        public void Show()
        {
            if (!delivering) return;
            delivering = false;
            var oldest = layers[0];
            Array.Copy(layers, 1, layers, 0, Layers - 1);
            layers[Layers - 1] = oldest;
            oldest.Place = shifted;
            oldest.Ready = true;
            oldest.HalfWide = MandelbrotPicture.HalfHigh * picture.Wide / picture.High;
            oldest.Shown = 0;
            oldest.FadeSeconds = slowly ? FadeAtCopy : FadeIn;
            map.Place = shifted;
            map.Wide = picture.Wide;
            map.High = picture.High;
            map.CellsWide = picture.CellsWide;
            map.CellsHigh = picture.CellsHigh;
            if (map.Busy.Length != picture.Busy.Length) { map.Busy = new bool[picture.Busy.Length]; map.Black = new bool[picture.Busy.Length]; map.Colors = new float[picture.Colors.Length]; }
            Array.Copy(picture.Colors, map.Colors, map.Colors.Length);
            Array.Copy(picture.Black, map.Black, map.Black.Length);
            Array.Copy(picture.Busy, map.Busy, map.Busy.Length);
            if (Caught) FindDeep();
        }

        /// <summary>
        /// Where a layer is. A place (x, y) in the view is at (ax * x - ay * y + bx, ay * x + ax * y + by) from the middle of the picture, in heights
        /// of the view it was made for. The picture reaches halfWide to each side, and MandelbrotPicture.HalfHigh up and down. False while there is none.
        /// </summary>
        public bool LayerAt(int i, out double ax, out double ay, out double bx, out double by, out double halfWide, out double shown)
        {
            var layer = layers[i];
            ax = ay = bx = by = halfWide = shown = 0;
            if (!layer.Ready) return false;
            double scale = view.Height / layer.Place.Height, turn = view.Turn - layer.Place.Turn;
            ax = Math.Cos(turn) * scale;
            ay = Math.Sin(turn) * scale;
            layer.Place.ToView(view.X, view.Y, out bx, out by);
            halfWide = layer.HalfWide;
            shown = layer.Shown;
            return true;
        }
    }
}
