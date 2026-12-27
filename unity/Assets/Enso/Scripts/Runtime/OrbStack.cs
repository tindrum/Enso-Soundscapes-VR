// Enso Soundscapes (Unity port) — sound orbs that lie on one another like checkers, evenly spaced
// along the line they face. Bring one close in front of or behind another and it snaps
// into place; let go, and they are a stack. A stack moves, turns and tilts as one, whichever orb you grip.
// Only orbs that show the same kind of notes snap together, all 12 or the key, and their notes line up: each is
// turned a whole number of notes from the next. The controls on their sides slide round to line up too. The two edges that will meet light up first (SnapRing.cs). A yank takes only the orb you hold, and the others go back to where they were. An orb by itself is a stack of one.
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class OrbStack
    {
        const float Spacing = InstrumentBody.Radius * 0.66f;  // the rims are 0.57 of the radius thick, so this leaves a small gap
        const float SnapNear = 0.09f, SnapKeep = 0.13f;       // meters from its place in the stack: snaps in, and stays in
        const float Close = 0.3f, StayWith = 0.04f;           // and this far away their edges start to pulse; how much nearer another place must be to take over
        const float SnapSeconds = 0.1f, SettleSpeed = 14f;
        const float PulledClear = 0.2f;                       // after a yank, it must be this far from any place before it can snap again
        const float GoBackSeconds = 0.3f;                     // the others go back if the hand left its resting point this recently
        const float SnapRumble = 0.6f, PullRumble = 0.9f, NotchRumble = 0.35f;
        const float LevelSpeed = 240f, Sticky = 2f;           // degrees per second; degrees past halfway before it moves on to the next note

        static readonly List<OrbStack> all = new List<OrbStack>();
        static int placedFrame = -1;

        readonly List<VoiceOrb> orbs = new List<VoiceOrb>();  // front, the side with the notes, to back
        VoiceOrb lead;                                        // the one that the others follow
        OrbStack near;                                        // the stack it is snapped to while you still hold it
        bool inFront;                                         // on which side of it
        bool twoHands;                                        // the other hand holds that one
        float snap;
        OrbStack closeTo;                                     // the stack it is nearly close enough to snap to
        bool closeInFront;
        float closeFor;                                       // for how many seconds
        bool pulled;                                          // yanked out, and not clear of the others yet
        VoiceOrb level;                                       // turning this one upright again
        float snapSpin, snapTo;                               // how far the lead is turned against the other stack, and where that is going
        int alignedFor;                                       // the number of notes that they were last lined up for
        Quaternion shown = Quaternion.identity;               // which way they face in this frame, before each one's own spin
        Vector3? home;                                        // where the lead slides back to after a yank

        public OrbStack(VoiceOrb orb)
        {
            orbs.Add(orb);
            lead = orb;
            all.Add(this);
        }

        public VoiceOrb Front => orbs[0];
        /// <summary>The orb that says which way they all face.</summary>
        public VoiceOrb Lead => lead;

        /// <summary>The names of the orbs in each stack of two or more, front to back.</summary>
        public static List<string> Save()
        {
            var lines = new List<string>();
            foreach (var s in all)
                if (s.orbs.Count > 1) lines.Add(string.Join(",", s.orbs.ConvertAll(o => o.VoiceId)));
            return lines;
        }

        /// <summary>Puts this orb at the back of the stack.</summary>
        public void Add(VoiceOrb orb)
        {
            if (orb.Stack == this) return;
            orb.Stack.Remove(orb);
            orbs.Add(orb);
            orb.Stack = this;
            orb.ShowKey(Front.InKeyOnly);
            alignedFor = 0;
        }

        /// <summary>All of them switch between all 12 notes and the key, since only one kind fits together.</summary>
        public void ShowKey(bool inKey) { foreach (var o in orbs) o.ShowKey(inKey); }

        /// <summary>Turns all of them round the line they lie on, clockwise as you look at their front, in degrees.</summary>
        public void Roll(float degrees)
        {
            level = null;
            Spin(degrees);
        }

        /// <summary>
        /// Where the controls of this orb belong, in degrees clockwise from the stack's own upright. They
        /// keep that place on the orb while the stack rolls.
        /// </summary>
        static float ControlsAt(VoiceOrb orb) => orb.Spin + orb.Controls.Goal;
        void SlideControls(float at) { foreach (var o in orbs) o.Controls.SlideTo(at - o.Spin); }

        /// <summary>
        /// Slides the controls of two stacks that join into line. Two single orbs take the level places: the dial on the left and
        /// the slider on the right. Otherwise a single orb does as the stack does, and of two stacks, the one you hold does as the
        /// other, or with one in each hand, the front one as the back one.
        /// </summary>
        void LineUpControls(OrbStack with)
        {
            bool one = orbs.Count == 1, otherOne = with.orbs.Count == 1;
            if (one && otherOne)
            {
                float level = Front.LevelAt(with.shown);
                SlideControls(level);
                with.SlideControls(level);
            }
            else if (otherOne || !one && twoHands && !inFront) with.SlideControls(ControlsAt(Front));
            else SlideControls(ControlsAt(with.Front));
        }

        /// <summary>For a stack from before the controls lined up.</summary>
        public void LevelControls()
        {
            float level = Front.LevelAt(lead.Way);
            foreach (var o in orbs) o.Controls.Put(level - o.Spin);
        }

        void Spin(float degrees) { foreach (var o in orbs) o.Spin = Mathf.Repeat(o.Spin + degrees, 360f); }

        /// <summary>Rolls the stack until this one is upright.</summary>
        public void Level(VoiceOrb orb) => level = orb;

        /// <summary>A turn clockwise as you look at the front.</summary>
        static Quaternion Turned(float degrees) => Quaternion.AngleAxis(-degrees, Vector3.forward);

        /// <summary>The nearest spin that lines up the notes with one at another spin. Exactly in between, it goes counterclockwise.</summary>
        static float LineUp(float spin, float with, float note) =>
            with + Mathf.Ceil(Mathf.DeltaAngle(with, spin) / note - 0.5f - 0.001f) * note;

        /// <summary>When the number of notes changes, lines them up again with the front one.</summary>
        void Align()
        {
            if (alignedFor == Front.NoteCount) return;
            alignedFor = Front.NoteCount;
            foreach (var o in orbs)
            {
                float to = LineUp(o.Spin, Front.Spin, 360f / alignedFor);
                if (Mathf.Abs(Mathf.DeltaAngle(to, o.Spin)) > 0.01f) o.Settled = 0;
                o.Controls.SlideTo(ControlsAt(o) - to); // they stay in line
                o.Spin = Mathf.Repeat(to, 360f);
            }
        }

        public static void Forget(VoiceOrb orb)
        {
            orb.Stack?.Remove(orb);
            orb.Stack = null;
        }

        public static void TakeApart()
        {
            foreach (var s in all) { s.near = null; s.home = null; }
            foreach (var s in all.ToArray())
                while (s.orbs.Count > 1) s.Split(s.orbs[s.orbs.Count - 1]);
        }

        void Remove(VoiceOrb orb)
        {
            int at = orbs.IndexOf(orb);
            orbs.RemoveAt(at);
            if (level == orb) level = null;
            for (int i = at; i < orbs.Count; i++) orbs[i].Settled = 0;
            if (orbs.Count == 0) all.Remove(this);
            else if (lead == orb) Follow(Front);
        }

        /// <summary>This one leads from now on, facing the same way.</summary>
        void Follow(VoiceOrb orb)
        {
            if (orb == lead) return;
            orb.FaceLike(lead);
            lead = orb;
        }

        /// <summary>Takes it out. Those behind it close the gap.</summary>
        void Split(VoiceOrb orb)
        {
            bool goBack = orb == lead && orb.Grab.Yanked && orb.Grab.SinceRest < GoBackSeconds;
            int at = orbs.IndexOf(orb);
            Remove(orb);
            orb.FaceLike(lead);
            orb.Stack = new OrbStack(orb) { pulled = orb.Grab.Grabbed };
            if (goBack) home = orb.Grab.RestedAt + lead.transform.forward * (Spacing * ((at == 0 ? 1 : 0) - at));
        }

        /// <summary>Puts every orb in its place. The first call in a frame does it, after all hands have moved.</summary>
        public static void PlaceAll()
        {
            if (placedFrame == Time.frameCount) return;
            placedFrame = Time.frameCount;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var s = all[i];
                for (int k = s.orbs.Count - 1; k >= 0 && s.orbs.Count > 1; k--)
                {
                    var orb = s.orbs[k];
                    if (!orb.Grab.Yanked) continue;
                    s.Split(orb);
                    orb.Grab.Holder.Feel(PullRumble);
                }
            }
            foreach (var s in all) s.PickLead();
            foreach (var s in all) if (!s.lead.Grab.Grabbed) s.Place(); // first, so that what you hold snaps to where they are now
            foreach (var s in all) if (s.lead.Grab.Grabbed) { s.Snap(); s.Place(); }
            foreach (var s in all) s.ShowReady();
            foreach (var s in all) s.ShowClose();
        }

        void PickLead()
        {
            if (lead.Grab.Grabbed) return;
            foreach (var o in orbs) if (o.Grab.Grabbed) { Follow(o); return; }
            Follow(Front);
        }

        /// <summary>Where the lead goes for its stack to lie in front of or behind another.</summary>
        Vector3 PlaceBeside(OrbStack other, bool front)
        {
            int at = orbs.IndexOf(lead);
            Vector3 back = other.lead.transform.forward;
            return front ? other.Front.transform.position - back * Spacing * (orbs.Count - at)
                : other.orbs[other.orbs.Count - 1].transform.position + back * Spacing * (at + 1);
        }

        /// <summary>While you hold it: finds a stack that is close enough to snap to, and moves there.</summary>
        void Snap()
        {
            Vector3 hand = lead.transform.position;
            if (near != null && (!all.Contains(near) || near.Front.InKeyOnly != Front.InKeyOnly || Vector3.Distance(hand, PlaceBeside(near, inFront)) > SnapKeep)) near = null;
            if (near == null)
            {
                float best = pulled ? PulledClear : SnapNear;
                foreach (var other in all)
                {
                    if (!Fits(other)) continue;
                    for (int side = 0; side < 2; side++)
                    {
                        float far = Vector3.Distance(hand, PlaceBeside(other, side == 0));
                        if (far >= best) continue;
                        best = far;
                        near = other;
                        inFront = side == 0;
                    }
                }
                if (pulled)
                {
                    pulled = near != null;
                    near = null;
                }
                else if (near != null)
                {
                    snap = 0;
                    twoHands = false;
                    snapSpin = SpinAgainst(near);
                    snapTo = LineUp(snapSpin, near.Front.Spin, 360f / near.Front.NoteCount);
                    lead.Grab.Holder.Feel(SnapRumble);
                }
            }
        }

        /// <summary>Whether it can snap to that one. Back to back they don't, so that you can place them like that yourself.</summary>
        bool Fits(OrbStack other) =>
            Vector3.Dot(lead.Way * Vector3.forward, other.shown * Vector3.forward) > 0 && other != this && other.near != this && other.Front.InKeyOnly == Front.InKeyOnly && !other.lead.Grab.Marker.Hiding;

        /// <summary>The two edges that meet when this lies in front of or behind another stack: its own, and the other's.</summary>
        void Edges(OrbStack other, bool front, out SnapRing own, out SnapRing others)
        {
            own = front ? orbs[orbs.Count - 1].BackRing : Front.FrontRing;
            others = front ? other.Front.FrontRing : other.orbs[other.orbs.Count - 1].BackRing;
        }

        /// <summary>It has snapped to another, and joins it if you let go.</summary>
        void ShowReady()
        {
            if (near == null) return;
            Edges(near, inFront, out var own, out var others);
            own.Ready();
            others.Ready();
        }

        /// <summary>While you hold it, and it is nearly close enough to snap to another.</summary>
        void ShowClose()
        {
            OrbStack best = null;
            bool front = false;
            if (lead.Grab.Grabbed && near == null && !pulled)
            {
                float nearest = Close;
                foreach (var other in all)
                {
                    if (!Fits(other)) continue;
                    for (int side = 0; side < 2; side++)
                    {
                        float far = Vector3.Distance(lead.transform.position, PlaceBeside(other, side == 0));
                        if (other == closeTo && side == 0 == closeInFront) far -= StayWith;
                        if (far >= nearest) continue;
                        nearest = far;
                        best = other;
                        front = side == 0;
                    }
                }
            }
            if (best == null || best != closeTo || front != closeInFront) closeFor = 0;
            closeTo = best;
            closeInFront = front;
            if (best == null) return;
            Edges(best, front, out var own, out var others);
            if (own.Busy || others.Busy) return; // the other hand's orb lights them
            closeFor += Time.unscaledDeltaTime;
            own.Pulse(closeFor);
            others.Pulse(closeFor);
        }

        /// <summary>How far the lead, as you hold it, is turned from the other stack's own upright.</summary>
        float SpinAgainst(OrbStack other)
        {
            Vector3 up = Quaternion.Inverse(other.shown) * (lead.Way * Turned(lead.Spin) * Vector3.up);
            return Mathf.Atan2(up.x, up.y) * Mathf.Rad2Deg;
        }

        void Place()
        {
            Align();
            if (lead.Grab.Grabbed) home = null;
            else if (home is Vector3 to)
            {
                lead.transform.position = Vector3.Lerp(to, lead.transform.position, Mathf.Exp(-SettleSpeed * Time.unscaledDeltaTime));
                if (Vector3.Distance(to, lead.transform.position) < 0.001f) home = null;
            }
            lead.TurnToYou();
            if (level != null)
            {
                float off = Mathf.DeltaAngle(level.Spin, 0), most = LevelSpeed * Time.unscaledDeltaTime;
                Spin(Mathf.Clamp(off, -most, most));
                if (Mathf.Abs(off) <= most) level = null;
            }
            float left = Mathf.Exp(-SettleSpeed * Time.unscaledDeltaTime);
            shown = lead.Way;
            if (near != null)
            {
                twoHands |= near.lead.Grab.Grabbed;
                snap = Mathf.MoveTowards(snap, 1f, Time.unscaledDeltaTime / SnapSeconds);
                lead.transform.position = Vector3.Lerp(lead.transform.position, PlaceBeside(near, inFront), snap);
                // The stick still rolls it, one note at a time.
                float spin = SpinAgainst(near), note = 360f / near.Front.NoteCount;
                if (Mathf.Abs(Mathf.DeltaAngle(spin, snapTo)) > note / 2 + Sticky)
                {
                    snapTo = LineUp(spin, near.Front.Spin, note);
                    lead.Grab.Holder.Feel(NotchRumble);
                }
                snapSpin += Mathf.DeltaAngle(snapSpin, snapTo) * (1f - left);
                shown = Quaternion.Slerp(shown, near.shown * Turned(snapSpin - lead.Spin), snap);
            }
            lead.transform.rotation = shown * Turned(lead.Spin);
            for (int i = 0, at = orbs.IndexOf(lead); i < orbs.Count; i++)
            {
                var orb = orbs[i];
                if (orb == lead) { orb.Settled = 1f; continue; }
                Vector3 place = lead.transform.position + shown * Vector3.forward * (Spacing * (i - at));
                orb.Settled = 1f - (1f - orb.Settled) * left;
                if (orb.Settled > 0.99f) orb.Settled = 1f;
                // Slides into place when it joins or the gap closes, and from then on moves as one with the rest.
                orb.transform.SetPositionAndRotation(Vector3.Lerp(orb.transform.position, place, orb.Settled), Quaternion.Slerp(orb.transform.rotation, shown * Turned(orb.Spin), orb.Settled));
                orb.Grab.HoldHere(); // a second hand on the same stack only pulls one off
            }
        }

        /// <summary>You let go of one of its orbs. If they had snapped to another stack, now they belong to it.</summary>
        public void LetGo(VoiceOrb orb)
        {
            if (orb == lead) pulled = false;
            if (orb != lead || near == null) return;
            var other = near;
            near = null;
            var joining = orbs.ToArray();
            Edges(other, inFront, out var own, out var others);
            own.Join();
            others.Join();
            Spin(snapTo - lead.Spin);
            level = null;
            LineUpControls(other);
            lead.transform.SetPositionAndRotation(PlaceBeside(other, inFront), other.shown * Turned(lead.Spin));
            int slot = inFront ? 0 : other.orbs.Count;
            foreach (var o in joining)
            {
                o.FaceLike(other.lead);
                o.Settled = 0;
                o.Stack = other;
                other.orbs.Insert(slot++, o);
            }
            orbs.Clear();
            all.Remove(this);
            // What the others had snapped to is gone.
            foreach (var s in all) if (s.near == this) s.near = null;
        }
    }
}
