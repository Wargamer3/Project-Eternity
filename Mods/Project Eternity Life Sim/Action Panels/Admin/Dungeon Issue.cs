using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One problem a floor check found, and the cell to look at.
    public sealed class DungeonIssue
    {
        public readonly string Text;
        public readonly Point Cell;

        public DungeonIssue(string Text, Point Cell)
        {
            this.Text = Text;
            this.Cell = Cell;
        }
    }
}
