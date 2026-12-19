namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A command of the item menu's command window: its number (ITEM_MENU_COMMAND, its name is system.mes's 5000 + it) and whether it is
    /// shown faint (0x80202020), which refuses it.
    /// </summary>
    public class DarkCloud2ItemCommand
    {
        public readonly int Number;
        public bool IsGrey;

        /// <summary>
        /// A line written out in place of the command's message (the monster box's badges and forms), empty for the message.
        /// </summary>
        public readonly string Text;

        public DarkCloud2ItemCommand(int Number)
        {
            this.Number = Number;
            IsGrey = false;
            Text = string.Empty;
        }

        public DarkCloud2ItemCommand(int Number, string Text)
        {
            this.Number = Number;
            IsGrey = false;
            this.Text = Text;
        }
    }
}
