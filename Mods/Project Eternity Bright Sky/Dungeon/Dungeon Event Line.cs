namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One line of an event message, highlighted when its text starts with the highlight colour (the right guess Mardan Garayan shows).
    /// </summary>
    public class DungeonEventLine
    {
        public readonly string Text;
        public readonly bool IsHighlighted;

        public DungeonEventLine(string Text, bool IsHighlighted)
        {
            this.Text = Text;
            this.IsHighlighted = IsHighlighted;
        }
    }
}
