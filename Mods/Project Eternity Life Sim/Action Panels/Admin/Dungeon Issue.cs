using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One problem the floor check found, and the cell to look at.
    sealed class DungeonIssue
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
