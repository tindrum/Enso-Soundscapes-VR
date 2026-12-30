// Enso Soundscapes (Unity port) — one instrument's timing, as orbs going round a
// ring. Each time an orb reaches the start line, the instrument rolls its dice.
// Left alone, the orbs are evenly spaced and one arrives per loop, exactly like
// the web version's phase counter. You can also hold an orb back or push it on
// by hand, which really does delay or advance the notes it brings.
//
// You can add and remove orbs too. The ring keeps its speed, so more of them arrive.
//
// Positions are measured in loops: an orb moves 1 every loop, and a whole turn
// of the ring is Count. (With added orbs, 1 is the space between two of them.) They keep counting up, so orbs never change order.
using System;
using System.Collections.Generic;

namespace Enso
{
    public sealed class VoiceOrbit
    {
        public sealed class Orb
        {
            internal double X, Target;
            internal long NextLine;
            public bool Held { get; internal set; }
            /// <summary>Slowed or stopped by the belt around a held orb farther along.</summary>
            public bool Waiting { get; internal set; }
            /// <summary>Stays in one piece after the start line, because a hand has it or had it there.</summary>
            public bool Whole { get; internal set; }
            /// <summary>It came on top of the usual number.</summary>
            internal bool Extra;
            /// <summary>On its way out: it fades, and its instrument no longer gets a turn from it.</summary>
            public bool Leaving { get; internal set; }
            /// <summary>What it will play when it next reaches the start line. Null until the engine has thrown its dice.</summary>
            public Turn Turn { get; internal set; }
        }

        /// <summary>How far back past the line an orb must go before it can sound again there, so a trembling hand doesn't repeat it.</summary>
        const double Rearm = 0.04;
        /// <summary>The belt starts slowing an approaching orb this many gaps before stopping it.</summary>
        const double SoftEdge = 0.6;
        /// <summary>How fast the belt pushes back orbs that were already inside it, in gaps per second.</summary>
        const double PushBack = 2;

        /// <summary>How fast orbs bump each other aside when a new one comes. They cover two thirds of the way in 1 / this many seconds.</summary>
        const double BumpSpeed = 3;

        /// <summary>How long re-spacing takes.</summary>
        const double RespaceSeconds = 2.5;

        /// <summary>From the front backward: Orbs[1] follows Orbs[0], and Orbs[0] follows the last one.</summary>
        public Orb[] Orbs { get; private set; } = Array.Empty<Orb>();
        public int Count => Orbs.Length;
        /// <summary>The closest that the belt lets another orb come to a held one, in loops.</summary>
        public double Gap = 0.2;
        /// <summary>How far an orb has traveled that nothing held up. Like all positions, a whole turn is Count.</summary>
        public double Travel { get; private set; }
        /// <summary>How often an orb has rolled the dice at the start line, and whether the latest one played.</summary>
        public int Rolls { get; private set; }
        public bool LastRollPlayed { get; private set; }
        /// <summary>What the latest one brought.</summary>
        public TurnPlan LastPlan { get; private set; } = TurnPlan.Rest;
        /// <summary>The orbs that reached the line in the latest Advance.</summary>
        internal readonly List<Orb> Arrivals = new List<Orb>();
        /// <summary>The orb that reached the start line most recently.</summary>
        public int LastArrived { get; private set; }

        public VoiceOrbit(double phase) => Spread(1, 1 - phase);

        /// <summary>The most orbs that a ring can hold.</summary>
        public const int Most = 8;
        /// <summary>How many orbs the ring has when nobody has added or removed any. One of those arrives per loop.</summary>
        public int Usual { get; private set; }
        /// <summary>Orbs that arrive per loop. Extra ones don't slow the ring down, so its instrument gets more turns to play.</summary>
        public double PerLoop => Usual > 0 ? (double)Count / Usual : 1;

        /// <summary>
        /// Changes how many orbs usually share the ring, and keeps any that were added or removed by hand.
        /// Spaces them evenly; the next one arrives when it would have.
        /// </summary>
        public void SetCount(int usual)
        {
            int count = Usual > 0 ? Math.Max(1, Math.Min(Most, usual + Staying - Usual)) : usual;
            double wait = LoopsToNext();
            Usual = usual;
            if (count != Count || Staying != Count) Spread(count, wait);
        }

        /// <summary>Undoes any holding, dragging, adding and removing.</summary>
        public void SpreadEvenly() => Spread(Usual > 0 ? Usual : Count, LoopsToNext());

        /// <summary>
        /// Puts a new orb on the ring, this far round from the start line: 0 up to 1. If others are too near, they
        /// and the new one bump each other aside over the next moments. The new one takes a place in
        /// Orbs, so the ones after it move up. Returns that place.
        /// </summary>
        public int Add(double turn)
        {
            int ahead = 0;
            double far = double.MaxValue;
            for (int i = 0; i < Count; i++)
            {
                double d = Past(i) - turn * Count;
                if (d < 0) d += Count;
                if (d < far) { far = d; ahead = i; }
            }
            double x = Orbs[ahead].X - far;
            int at = ahead + 1;
            var orbs = new List<Orb>(Orbs);
            orbs.Insert(at, new Orb { X = x, Target = x, NextLine = (long)Math.Floor(x / Count) + 1, Whole = true, Extra = Staying >= Usual });
            if (LastArrived >= at) LastArrived++;
            Resize(orbs);
            strayed = null;
            bumping = true;
            return at;
        }

        /// <summary>The first orb behind this place on the ring, 0 up to 1 from the start line. An orb right on it doesn't count, nor one that is leaving.</summary>
        public int Behind(double turn)
        {
            int behind = -1;
            double near = double.MaxValue;
            for (int i = 0; i < Count; i++)
            {
                if (Orbs[i].Leaving) continue;
                double d = turn - Past(i) / Count;
                if (d < 1e-6) d += 1;
                if (d < near) { near = d; behind = i; }
            }
            return behind;
        }

        /// <summary>How many orbs there are without the ones that are leaving.</summary>
        public int Staying
        {
            get { int n = 0; foreach (var o in Orbs) if (!o.Leaving) n++; return n; }
        }

        /// <summary>The orb to take away first when there are too many: one that was added, or else the most crowded one.</summary>
        public int MostSpare()
        {
            int spare = -1;
            double least = double.MaxValue;
            for (int i = 0; i < Count; i++)
            {
                if (Orbs[i].Leaving) continue;
                double room = Spacing(i + 1) + Spacing(i + Count) + (Orbs[i].Extra ? 0 : 2 * Count);
                if (room < least) { least = room; spare = i; }
            }
            return spare;
        }

        /// <summary>The middle of the widest gap between orbs that stay: 0 up to 1 round from the start line.</summary>
        public double WidestGap()
        {
            double widest = 0, middle = 0;
            for (int i = 0; i < Count; i++)
            {
                if (Orbs[i].Leaving) continue;
                int j = i + 1;
                while (Orbs[j % Count].Leaving) j++;
                double gap = At(i) - At(j);
                if (gap <= widest) continue;
                widest = gap;
                middle = (Past(i) - gap / 2 + Count) % Count / Count;
            }
            return middle;
        }

        /// <summary>This orb makes no more notes. Call Remove once it is out of sight.</summary>
        public void Leave(int i) { if (Staying > 1) Orbs[i].Leaving = true; }

        /// <summary>Calls back an orb that is leaving.</summary>
        public void Stay(int i)
        {
            if (Orbs[i].Leaving) Orbs[i].Whole = true;
            Orbs[i].Leaving = false;
        }

        /// <summary>Takes orb i away. The others stay where they are. A ring keeps at least one.</summary>
        public void Remove(int i)
        {
            if (Count < 2) return;
            var orbs = new List<Orb>(Orbs);
            orbs.RemoveAt(i);
            if (LastArrived > i || LastArrived == orbs.Count) LastArrived--;
            Resize(orbs);
            if (strayed != null) Respace(); // to what is even now
        }

        /// <summary>A whole turn is always Count long, so with another count every position is measured anew.</summary>
        void Resize(List<Orb> orbs)
        {
            double scale = (double)orbs.Count / Count;
            foreach (var o in orbs) { o.X *= scale; o.Target *= scale; }
            Travel *= scale;
            Orbs = orbs.ToArray();
        }

        /// <summary>Pushes orbs apart that are closer than half the belt's gap, each pair as far ahead as back.</summary>
        void Bump(double seconds)
        {
            double room = Math.Min(Gap / 2, 0.9), part = (1 - Math.Exp(-BumpSpeed * seconds)) / 2;
            var push = new double[Count];
            bumping = false;
            for (int j = 1; j <= Count; j++)
            {
                double near = room - Spacing(j);
                if (near <= 0) continue;
                bumping = true;
                near = (near + room * 0.02) * part; // a little more than needed, or it would never quite get there
                push[j - 1] += near;
                push[j % Count] -= near;
            }
            for (int i = 0; i < Count; i++) Orbs[i].X += push[i];
        }

        bool bumping; // since a new orb came

        // While re-spacing: the orb the others line up behind, how far each began from its even place, and the time so far.
        int lead;
        double[] strayed;
        double respacing;

        /// <summary>
        /// Smoothly returns the orbs to even spacing behind the next one to reach the start line, which
        /// carries on undisturbed. All set off and arrive together, so the ones with farther to go move
        /// faster, and none pass each other. Does nothing while a hand holds one.
        /// </summary>
        public void Respace()
        {
            foreach (var o in Orbs) if (o.Held) return;
            bumping = false;
            lead = 0;
            for (int i = 1; i < Count; i++)
                if (Orbs[i].NextLine * Count - Orbs[i].X < Orbs[lead].NextLine * Count - Orbs[lead].X) lead = i;
            strayed = new double[Count];
            for (int m = 1; m < Count; m++)
            {
                strayed[m] = At(lead + m) - (At(lead) - m);
                if (Math.Abs(strayed[m]) > Moved) Orbs[(lead + m) % Count].Whole = true; // seen all the way
            }
            respacing = 0;
        }

        /// <summary>Farther from even spacing than this counts as moved, in loops.</summary>
        const double Moved = 0.02;

        /// <summary>Holding or dragging has changed the spacing, and nothing is putting it right yet.</summary>
        public bool Uneven
        {
            get
            {
                if (strayed != null) return false;
                for (int j = 1; j <= Count; j++) if (Math.Abs(Spacing(j) - 1) > Moved) return true;
                return false;
            }
        }

        void MoveToEven(double loops, double seconds)
        {
            Orbs[lead].X += loops;
            respacing = Math.Min(1, respacing + seconds / RespaceSeconds);
            double left = 1 - respacing * respacing * (3 - 2 * respacing); // ease in and out
            for (int m = 1; m < Count; m++) Put(lead + m, At(lead) - m + strayed[m] * left);
            if (respacing >= 1) strayed = null;
        }

        double LoopsToNext()
        {
            double wait = 1;
            foreach (var o in Orbs) wait = Math.Min(wait, o.NextLine * Count - o.X);
            return Math.Max(0, Math.Min(1, wait / PerLoop));
        }

        void Spread(int count, double wait)
        {
            var orbs = new Orb[count];
            if (Usual > 0) wait = Math.Min(1, wait * count / Usual);
            for (int i = 0; i < count; i++) orbs[i] = new Orb { X = count - wait - i, NextLine = 1 };
            if (Count > 0) Travel *= (double)count / Count;
            Orbs = orbs;
            LastArrived = 0;
            strayed = null;
            bumping = false;
        }

        /// <summary>Loops since this orb was last at the start line: 0 up to Count.</summary>
        public double Past(int i)
        {
            double past = Orbs[i].X % Count;
            return past < 0 ? past + Count : past;
        }

        /// <summary>Loops from this orb to the nearest other one, ahead or behind.</summary>
        public double Nearest(int i) => Math.Min(Spacing(i + 1), Spacing(i + Count));

        public void Grab(int i) { Orbs[i].Held = Orbs[i].Whole = true; Orbs[i].Target = Orbs[i].X; strayed = null; }
        public void Drag(int i, double loops) => Orbs[i].Target += loops;
        /// <summary>Steers a held orb. Unlike Drag, pushing against the orb ahead doesn't build up a lead for it to catch up with.</summary>
        public void Drive(int i, double loops)
        {
            var o = Orbs[i];
            if (loops > 0 && o.Target > o.X + 0.02) return;
            if (loops < 0 && o.Target < o.X - 0.02) return;
            o.Target += loops;
        }
        public void Release(int i) => Orbs[i].Held = false;

        public void Rolled(TurnPlan plan) { Rolls++; LastPlan = plan; LastRollPlayed = plan.Notes.Length > 0; }

        /// <summary>Loops of its instrument until orb i reaches the start line, if nothing holds it up.</summary>
        public double LoopsToLine(int i) => Math.Max(0, (Orbs[i].NextLine * Count - Orbs[i].X) / PerLoop);

        /// <summary>The orb that arrives next. The others follow in the order of Orbs, round and round.</summary>
        public int Next
        {
            get
            {
                int next = 0;
                for (int i = 1; i < Count; i++) if (LoopsToLine(i) < LoopsToLine(next)) next = i;
                return next;
            }
        }

        // Orbs counted on past the last one: At(i + Count) is orb i again, one turn behind itself.
        double At(int j) => Orbs[j % Count].X - (double)(j / Count) * Count;
        void Put(int j, double x) => Orbs[j % Count].X = x + (double)(j / Count) * Count;
        double Spacing(int j) => At(j - 1) - At(j);

        /// <summary>The first held orb behind orb h. That is h itself, a turn behind, when it's the only one.</summary>
        int NextHeld(int h)
        {
            int j = h + 1;
            while (!Orbs[j % Count].Held) j++;
            return j;
        }

        /// <summary>Moves every orb on by this many loops, apart from held and waiting ones. Returns how many reached the start line.</summary>
        public int Advance(double loops, double seconds)
        {
            loops *= PerLoop;
            Travel += loops;
            bool anyHeld = false;
            foreach (var o in Orbs) { anyHeld |= o.Held; o.Waiting = false; }
            if (anyHeld)
            {
                for (int h = 0; h < Count; h++) if (Orbs[h].Held) FollowHand(h);
                for (int h = 0; h < Count; h++) if (Orbs[h].Held) MoveFollowers(h, loops, seconds);
            }
            else if (strayed != null) MoveToEven(loops, seconds);
            else
            {
                foreach (var o in Orbs) o.X += loops;
                if (bumping) Bump(seconds);
            }

            Arrivals.Clear();
            for (int i = 0; i < Count; i++)
            {
                var o = Orbs[i];
                while (o.X < (o.NextLine - 1) * Count - Rearm) o.NextLine--;
                while (o.X >= o.NextLine * Count) 
                {
                    o.NextLine++;
                    o.Whole = o.Held || o.Leaving;
                    if (o.Leaving) continue;
                    LastArrived = i;
                    Arrivals.Add(o);
                }
            }
            return Arrivals.Count;
        }

        /// <summary>Takes a held orb where the hand wants it: up to the orb ahead, or back, pushing the ones behind.</summary>
        void FollowHand(int h)
        {
            int end = NextHeld(h);
            double forward = Math.Max(0, Spacing(h + Count) - Gap), back = double.MaxValue;
            if (end < h + Count) // another hand holds an orb behind, and that one won't budge
            {
                back = 0;
                for (int j = h + 1; j <= end; j++) back += Math.Max(0, Spacing(j) - Gap);
            }
            double aheadWas = At(h), ahead = aheadWas + Math.Max(-back, Math.Min(forward, Orbs[h].Target - aheadWas));
            Put(h, ahead);
            for (int j = h + 1; j < end; j++)
            {
                double x = At(j), limit = ahead - Math.Min(Gap, aheadWas - x);
                if (x <= limit) break;
                Put(j, limit);
                aheadWas = x;
                ahead = limit;
            }
        }

        /// <summary>Moves the orbs behind a held one, which queue up at the belt.</summary>
        void MoveFollowers(int h, double loops, double seconds)
        {
            int end = NextHeld(h);
            double aheadWas = At(h), ahead = aheadWas;
            bool queue = true;
            for (int j = h + 1; j < end; j++)
            {
                double x = At(j), spacing = aheadWas - x, next = x + loops;
                if (queue)
                {
                    double slow = (spacing - Gap) / (SoftEdge * Gap);
                    queue = slow < 1;
                    if (queue)
                    {
                        next = x + loops * Math.Max(0, slow);
                        double limit = ahead - Math.Min(Gap, spacing + PushBack * Gap * seconds);
                        if (next > limit) next = Math.Max(limit, Math.Min(x, BackStop(j, end)));
                        Orbs[j % Count].Waiting = true;
                    }
                }
                Put(j, next);
                aheadWas = x;
                ahead = next;
            }
        }

        /// <summary>As far back as orb j can be pushed before the ones behind it are squeezed against the next held orb.</summary>
        double BackStop(int j, int end)
        {
            double stop = At(end);
            for (int k = j + 1; k <= end; k++) stop += Math.Min(Gap, Spacing(k));
            return stop;
        }
    }
}
