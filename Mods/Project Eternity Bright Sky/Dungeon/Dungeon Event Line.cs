namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One line of an event message, highlighted when its text starts with the highlight colour (the right guess Mardan Garayan shows).
    /// </summary>
    public class DungeonEventLine
    {
        public readonly string Text;

        /// <summary>
        /// The text as a menu's window draws it: with the message's colours as GaijiFont's marks and its shifts as GaijiFont's shift characters.
        /// </summary>
        public readonly string MarkedText;
        public readonly bool IsHighlighted;

        public DungeonEventLine(string Text, string MarkedText, bool IsHighlighted)
        {
            this.Text = Text;
            this.MarkedText = MarkedText;
            this.IsHighlighted = IsHighlighted;
        }
    }
}
