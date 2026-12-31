namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One line of an event message.
    /// </summary>
    public class DungeonEventLine
    {
        public readonly string Text;

        /// <summary>
        /// The text as a window draws it: with the message's colours as GaijiFont's marks and its shifts as GaijiFont's shift characters.
        /// </summary>
        public readonly string MarkedText;

        public DungeonEventLine(string Text, string MarkedText)
        {
            this.Text = Text;
            this.MarkedText = MarkedText;
        }
    }
}
