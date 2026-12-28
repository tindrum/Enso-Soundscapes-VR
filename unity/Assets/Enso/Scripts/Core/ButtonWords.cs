// Enso Soundscapes (Unity port) — names the buttons that your controllers have. The app's own words say
// "bumper", as on the Steam Frame. Most other controllers have none, and there the A button on the
// right hand and X on the left do its job, so the words become "A/X" while such controllers are in use.
using System.Text.RegularExpressions;

namespace Enso
{
    public static class ButtonWords
    {
        /// <summary>The controllers in use have no bumper. EnsoRig keeps this up to date.</summary>
        public static bool NoBumper;

        static readonly Regex Bumper = new Regex(@"\bbumper\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>The same words, naming the right button.</summary>
        public static string Fit(string text) => NoBumper ? Bumper.Replace(text, "A/X") : text;
    }
}
