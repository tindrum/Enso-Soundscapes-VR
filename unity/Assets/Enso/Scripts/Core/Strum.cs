// Enso Soundscapes (Unity port) — which notes a trigger drag plays on one sound orb. It skips a note whose neighbor on
// that orb it has just played, so a sweep sounds every other one. With the seven notes of a key, a second time
// round plays the ones that the first left out. Plain numbers, so it can be tested without a headset.
namespace Enso
{
    public sealed class Strum
    {
        const float Forget = 0.3f; // seconds off the notes, after which the next one always plays
        int last = -1, pull;
        float seen;

        /// <summary>Call it every frame that the drag is on the notes. pull: which pull of the trigger it is.</summary>
        public void On(int pull, float now)
        {
            if (pull != this.pull || now - seen > Forget) last = -1;
            this.pull = pull;
            seen = now;
        }

        /// <summary>The drag has come to this one of the notes, which go round in a circle. Whether it plays.</summary>
        public bool Plays(int region, int count)
        {
            int apart = last < 0 ? count : (region - last + count) % count;
            if (apart == 1 || apart == count - 1) return false;
            last = region;
            return true;
        }
    }
}
