using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// A text file of the story open in the dialogue editor. It is only written when one of its lines changed.
    /// </summary>
    public class EditedStoryFile
    {
        public readonly StoryTextFile File;
        private bool IsChanged;

        public EditedStoryFile(string FilePath)
        {
            File = new StoryTextFile(FilePath);
            IsChanged = false;
        }

        public void SetText(int LineIndex, string Text)
        {
            File.SetText(LineIndex, Text);
            IsChanged = true;
        }

        public void Save()
        {
            if (IsChanged)
            {
                File.Save();
                IsChanged = false;
            }
        }
    }
}
