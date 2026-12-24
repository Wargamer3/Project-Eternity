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
        /// The arrows beside a weapon's Build Up once it can become another.
        /// </summary>
        public bool IsMarked;

        /// <summary>
        /// A line written out in place of the command's message (the monster box's badges and forms), empty for the message.
        /// </summary>
        public readonly string Text;

        public DarkCloud2ItemCommand(int Number)
        {
            this.Number = Number;
            IsGrey = false;
            IsMarked = false;
            Text = string.Empty;
        }

        public DarkCloud2ItemCommand(int Number, string Text)
        {
            this.Number = Number;
            IsGrey = false;
            IsMarked = false;
            this.Text = Text;
        }
    }
}
