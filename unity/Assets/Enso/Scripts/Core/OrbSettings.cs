// Enso Soundscapes (Unity port) — whose volume and octave a sound orb uses: its own, or those of the first
// orb in its stack. Plain numbers, so it can be tested without a headset. OrbControls.cs has the switch.
namespace Enso
{
    public sealed class OrbSettings
    {
        /// <summary>The orb's own volume, 0 to 1, and how far its lowest note is shifted, in semitones. Kept while it follows another.</summary>
        public float Fill;
        public int Shift;

        /// <summary>The switch and its cover. The switch can only be on while the cover is open.</summary>
        public bool CoverOpen { get; private set; }
        public bool Local { get; private set; }

        /// <summary>Closing the cover pushes the switch off, as on a real one.</summary>
        public void SetCover(bool open)
        {
            CoverOpen = open;
            if (!open) Local = false;
        }

        /// <summary>Does nothing under a closed cover.</summary>
        public void SetLocal(bool on) => Local = on && CoverOpen;

        /// <summary>The settings it uses. first: those of the first orb in its stack, which can be itself.</summary>
        public OrbSettings From(OrbSettings first) => Local ? this : first;
    }
}
