// Enso Soundscapes (Unity port) — names the buttons that your controllers have. The app's own words say
// "bumper" and "thumbstick", as on the Steam Frame. Most other controllers have no bumper, and there the A button on the
// right hand and X on the left do its job, so the words become "A/X" while such controllers are in use. On the
// wands of the VIVE and VIVE Pro the menu button does it, and the touchpad stands in for the thumbstick.
using System.Text.RegularExpressions;

namespace Enso
{
    public static class ButtonWords
    {
        public enum Kind { Bumper, Letters, Wand }

        /// <summary>The kind of controllers in use. EnsoRig keeps this up to date.</summary>
        public static Kind Now;

        const RegexOptions AnyCase = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        static readonly Regex Bumper = new Regex(@"\bbumper\b", AnyCase), Thumbstick = new Regex(@"\bthumbstick\b", AnyCase),
            StickIn = new Regex(@"\bthat stick in\b", AnyCase);

        /// <summary>The same words, naming the right button.</summary>
        public static string Fit(string text)
        {
            if (Now == Kind.Bumper) return text;
            if (Now == Kind.Letters) return Bumper.Replace(text, "A/X");
            text = Bumper.Replace(text, m => Like(m.Value, "menu button"));
            text = StickIn.Replace(text, "its middle in");
            return Thumbstick.Replace(text, m => Like(m.Value, "touchpad"));
        }

        /// <summary>With a capital if the word it replaces had one.</summary>
        static string Like(string old, string word) => char.IsUpper(old[0]) ? char.ToUpperInvariant(word[0]) + word.Substring(1) : word;
    }
}
