using System;
using System.Text;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The important words of a scene's dialogue, in the blinking red of the messages: "Go to the {{Red:Divine Beast's Den}}". A name's tag may stand
    /// between them.
    /// </summary>
    public static class RedWords
    {
        private const string TagStart = "{{";
        private const string RedStart = "{{Red:";
        private const string TagEnd = "}}";

        /// <summary>
        /// The text with GaijiFont's colour marks in place of the red tags, its other tags kept.
        /// </summary>
        public static string WriteMarks(string Text)
        {
            if (Text.IndexOf(RedStart, StringComparison.Ordinal) < 0)
            {
                return Text;
            }

            StringBuilder MarkedText = new StringBuilder();
            List<bool> ListOpenTag = new List<bool>();
            int Place = 0;
            while (Place < Text.Length)
            {
                if (IsAt(Text, Place, RedStart))
                {
                    MarkedText.Append(GaijiFont.GetColorMark(GaijiFont.Red));
                    ListOpenTag.Add(true);
                    Place += RedStart.Length;
                }
                else if (IsAt(Text, Place, TagStart))
                {
                    MarkedText.Append(TagStart);
                    ListOpenTag.Add(false);
                    Place += TagStart.Length;
                }
                else if (ListOpenTag.Count > 0 && IsAt(Text, Place, TagEnd))
                {
                    string EndText = TagEnd;
                    if (ListOpenTag[ListOpenTag.Count - 1])
                    {
                        EndText = GaijiFont.GetColorMark(GaijiFont.DefaultColor);
                    }

                    MarkedText.Append(EndText);
                    ListOpenTag.RemoveAt(ListOpenTag.Count - 1);
                    Place += TagEnd.Length;
                }
                else
                {
                    MarkedText.Append(Text[Place]);
                    ++Place;
                }
            }

            return MarkedText.ToString();
        }

        private static bool IsAt(string Text, int Place, string Part)
        {
            return string.CompareOrdinal(Text, Place, Part, 0, Part.Length) == 0;
        }
    }
}
