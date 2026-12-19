using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// An entry of a menu list: its text, whether it can be chosen, and the logo the scene shows while it is the current entry.
    /// A disabled entry is drawn faded and the list skips it, as the original's lists do without bAllowDisabledItemSelection.
    /// A menu whose entries open with the career sets them again as it becomes active, so that what a series opened shows at once.
    /// </summary>
    public class RacingMenuEntry
    {
        public readonly string Label;
        public bool IsEnabled;
        public readonly Texture2D sprLogo;

        public RacingMenuEntry(string Label, bool IsEnabled, Texture2D sprLogo)
        {
            this.Label = Label;
            this.IsEnabled = IsEnabled;
            this.sprLogo = sprLogo;
        }
    }
}
