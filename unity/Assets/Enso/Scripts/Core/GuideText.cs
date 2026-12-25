// Enso Soundscapes (Unity port) — reads the text for the monolith and works out where each
// letter goes. The text is Resources/EnsoGuide/monolith-guide.txt, and the notes at the
// top of that file explain its markup.
using System;
using System.Collections.Generic;

namespace Enso
{
    public enum Ink { Body, Bold, Heading, Small }

    /// <summary>One letter. X is its left edge and Y its baseline, in meters right and up from the top left of the text.</summary>
    public struct Letter
    {
        public char Char;
        public Ink Ink;
        public float X, Y, Size;
        public bool Bold => Ink == Ink.Bold || Ink == Ink.Heading;
    }

    public sealed class GuideText
    {
        /// <summary>How far a letter moves the next one along, for letters of size 1.</summary>
        public delegate float Advance(char letter, bool bold);

        public string Playing { get; private set; } = "";
        public string Paused { get; private set; } = "";
        public string Below { get; private set; } = "";
        public readonly List<Letter> Letters = new List<Letter>();
        /// <summary>From the top of the text to its bottom, meters.</summary>
        public float Height { get; private set; }

        const float TitleSize = 1.75f, HeadingSize = 1.35f, SmallSize = 0.8f;   // compared with plain text
        const float Leading = 1.28f, Gap = 0.55f, Indent = 0.9f;                // line height, empty line and bullet, in letter sizes
        const char Bullet = '\u2022';

        readonly Advance advance;
        readonly float width;

        public GuideText(string source, float size, float width, Advance advance)
        {
            this.advance = advance;
            this.width = width;
            bool gap = false; // several empty lines in a row count as one, and none at the top
            foreach (string raw in source.TrimStart('\uFEFF').Split('\n'))
            {
                string line = raw.Trim();
                if (line.StartsWith("//")) continue;
                if (Take(line, "@playing", out string rest)) { Playing = rest; continue; }
                if (Take(line, "@paused", out rest)) { Paused = rest; continue; }
                if (Take(line, "@below", out rest)) { Below = rest; continue; }
                if (line.Length == 0) { gap = Letters.Count > 0; continue; }
                if (gap) Height += size * Gap;
                gap = false;
                if (Take(line, "##", out rest))
                {
                    if (Letters.Count > 0) Height += size * Gap;
                    Add(rest, size * HeadingSize, Ink.Heading, true, 0);
                }
                else if (Take(line, "#", out rest)) Add(rest, size * TitleSize, Ink.Heading, true, 0);
                else if (Take(line, ">", out rest)) Add(rest, size * SmallSize, Ink.Small, true, 0);
                else if (Take(line, "-", out rest))
                {
                    Letters.Add(new Letter { Char = Bullet, Ink = Ink.Body, Size = size, Y = -Height - size });
                    Add(rest, size, Ink.Body, false, size * Indent);
                }
                else Add(line, size, Ink.Body, false, 0);
            }
        }

        /// <summary>A single line of text on its own, centered on the origin's X with its baseline at 0.</summary>
        public static List<Letter> OneLine(string text, float size, Ink ink, Advance advance)
        {
            var letters = new List<Letter>();
            float x = 0;
            foreach (char c in text)
            {
                letters.Add(new Letter { Char = c, Ink = ink, X = x, Size = size });
                x += advance(c, letters[letters.Count - 1].Bold) * size;
            }
            Shift(letters, 0, letters.Count, -x / 2);
            return letters;
        }

        static bool Take(string line, string mark, out string rest)
        {
            bool found = line.StartsWith(mark, StringComparison.Ordinal)
                && (line.Length == mark.Length || char.IsWhiteSpace(line[mark.Length]));
            rest = found ? line.Substring(mark.Length).Trim() : null;
            return found;
        }

        /// <summary>Adds a paragraph, wrapped between words, or inside a word that is wider than a whole line.</summary>
        void Add(string text, float size, Ink ink, bool centered, float indent)
        {
            int start = Letters.Count, word = start;   // where the line and the word being written begin
            float x = indent;
            bool bold = false;
            float baseline = -Height - size;

            void EndLine(int next, float right)
            {
                if (centered)
                    Shift(Letters, start, next, (width - right) / 2);
                start = next;
                baseline -= size * Leading;
                Height += size * Leading;
            }

            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '*' && i + 1 < text.Length && text[i + 1] == '*') { bold = !bold; i++; continue; }
                var letter = new Letter { Char = text[i], Ink = bold && ink == Ink.Body ? Ink.Bold : ink, X = x, Y = baseline, Size = size };
                float wide = advance(letter.Char, letter.Bold) * size;
                if (letter.Char == ' ')
                {
                    x += wide;
                    word = Letters.Count;
                    continue; // nothing to draw
                }
                if (x + wide > width && Letters.Count > start)
                {
                    if (word == start) word = Letters.Count; // one long word: break it here
                    int last = word - 1;
                    EndLine(word, Letters[last].X + advance(Letters[last].Char, Letters[last].Bold) * size);
                    float back = (word < Letters.Count ? Letters[word].X : x) - indent;
                    for (int k = word; k < Letters.Count; k++)
                    {
                        var moved = Moved(Letters[k], -back);
                        moved.Y = baseline;
                        Letters[k] = moved;
                    }
                    x -= back;
                    letter.X = x;
                    letter.Y = baseline;
                }
                Letters.Add(letter);
                x += wide;
            }
            EndLine(Letters.Count, x);
        }

        static Letter Moved(Letter letter, float right) { letter.X += right; return letter; }

        static void Shift(List<Letter> letters, int from, int to, float right)
        {
            for (int i = from; i < to; i++) letters[i] = Moved(letters[i], right);
        }
    }
}
