using System.Collections.Generic;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// The lines of a text file of the story under a title.
    /// </summary>
    public class DialogueGroup
    {
        public readonly string Title;
        public readonly List<StoryLineEntry> ListLine;

        public DialogueGroup(string Title, EditedStoryFile StoryFile)
        {
            this.Title = Title;
            ListLine = new List<StoryLineEntry>();

            // The game takes the first of the lines of a number; the last mark of the file has no text.
            HashSet<long> SetNumber = new HashSet<long>();
            for (int L = 0; L < StoryFile.File.ListLine.Count; ++L)
            {
                bool IsEndMark = L == StoryFile.File.ListLine.Count - 1 && StoryFile.File.ListLine[L].Text.Length == 0;
                if (SetNumber.Add(StoryFile.File.ListLine[L].Number) && !IsEndMark)
                {
                    ListLine.Add(new StoryLineEntry(StoryFile, L));
                }
            }
        }
    }
}
