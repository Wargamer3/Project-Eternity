using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A line of a scene's dialogue in the gold letters of the messages' important lines: "{{Gold:This is the Cave Key.}}" on a line of its own.
    /// </summary>
    public static class HighlightedLine
    {
        public const string TagStart = "{{Gold:";
        public const string TagEnd = "}}";

        public static bool IsHighlighted(string Line)
        {
            return Line.StartsWith(TagStart, StringComparison.Ordinal) && Line.EndsWith(TagEnd, StringComparison.Ordinal);
        }

        /// <summary>
        /// The line's letters, without its tag.
        /// </summary>
        public static string GetLetters(string Line)
        {
            if (!IsHighlighted(Line))
            {
                return Line;
            }

            return Line.Substring(TagStart.Length, Line.Length - TagStart.Length - TagEnd.Length);
        }

        public static string Highlight(string Letters)
        {
            return TagStart + Letters + TagEnd;
        }
    }
}
