using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The lines of a story event, by their numbers (StoryTextFile). Some scenes name a file the game does not have, and say their lines from their script.
    /// </summary>
    public class StoryEventTexts
    {
        private readonly Dictionary<long, string> DicTextByNumber;

        public StoryEventTexts(string TextPath)
        {
            DicTextByNumber = new Dictionary<long, string>();
            if (!File.Exists(TextPath))
            {
                return;
            }

            foreach (StoryTextLine ActiveLine in new StoryTextFile(TextPath).ListLine)
            {
                DicTextByNumber.TryAdd(ActiveLine.Number, ActiveLine.Text);
            }
        }

        /// <summary>
        /// The text of a number, or the empty text when the event has none.
        /// </summary>
        public string GetText(int Number)
        {
            string Text;
            if (DicTextByNumber.TryGetValue(Number, out Text))
            {
                return Text;
            }

            return string.Empty;
        }
    }
}
