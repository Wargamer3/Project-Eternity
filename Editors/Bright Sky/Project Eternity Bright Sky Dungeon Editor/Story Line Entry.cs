using System.ComponentModel;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// A line said in the story as the editor shows it.
    /// </summary>
    public class StoryLineEntry
    {
        private readonly EditedStoryFile StoryFile;
        private readonly int LineIndex;

        public StoryLineEntry(EditedStoryFile StoryFile, int LineIndex)
        {
            this.StoryFile = StoryFile;
            this.LineIndex = LineIndex;
        }

        #region Properties

        [Category("Line"),
        Description("The number the scripts say the line by, which is the one of its voice too.")]
        public long Number
        {
            get
            {
                return StoryFile.File.ListLine[LineIndex].Number;
            }
        }

        [Category("Line"),
        Description("What is said. The window takes the size of the text and breaks no line by itself: a line holds about 40 letters. <page> starts another window. The font has no accents.")]
        public string Text
        {
            get
            {
                return StoryFile.File.ListLine[LineIndex].Text;
            }
            set
            {
                StoryFile.SetText(LineIndex, value);
            }
        }

        [Category("Line"),
        Browsable(false),
        Description("The text on one row, for the list.")]
        public string ShownText
        {
            get
            {
                return Text.Replace('\n', ' ');
            }
        }

        [Category("Line"),
        Description("The line's voice. It can be replaced by another sound file of the same name in the content's sounds.")]
        public string VoicePath
        {
            get
            {
                return BrightSky2Content.GetSoundPath(BrightSky2Content.StoryVoiceBank, (int)Number);
            }
        }

        #endregion
    }
}
