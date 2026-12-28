// Enso Soundscapes (Unity port) — which of Enso's own controller models fits a headset.
// SteamVR presents most controllers as Oculus Touch, so their name doesn't tell. The headset's does. The VIVE wands are
// the exception: Enso knows them by their own name (Pointer.IsWand).
using System;

namespace Enso
{
    public static class KnownHeadsets
    {
        public const string ViveFocus3 = "vive-focus3", Quest3 = "quest3", ViveWand = "vive-wand";

        /// <summary>The model for this headset, or null if Enso has none. The arguments are SteamVR's: its driver, the maker and the headset.</summary>
        public static string ModelFor(string driver, string maker, string headset)
        {
            // Base stations: the VIVE, VIVE Pro and Index. Their wands have a name of their own, so these are other controllers.
            if (Has(driver, "lighthouse")) return null;
            if (Has(headset, "Cosmos")) return null; // its controllers are different
            // First, because its streaming app may present the headset as another maker's.
            if (Has(driver, "Vive") || Has(driver, "HTC") || Has(maker, "HTC") || Has(headset, "Vive")) return ViveFocus3;
            return Has(headset, "Quest3") || Has(headset, "Quest 3") ? Quest3 : null; // the 3S has the same controllers
        }

        static bool Has(string text, string part) => text != null && text.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
