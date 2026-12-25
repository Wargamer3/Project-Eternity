namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A line of a text file of the story: its number, and the rows of the file from the one after it to the next number.
    /// </summary>
    public class StoryTextLine
    {
        public readonly long Number;
        public readonly int FirstRow;
        public readonly int EndRow;
        public readonly string Text;

        public StoryTextLine(long Number, int FirstRow, int EndRow, string Text)
        {
            this.Number = Number;
            this.FirstRow = FirstRow;
            this.EndRow = EndRow;
            this.Text = Text;
        }
    }
}
