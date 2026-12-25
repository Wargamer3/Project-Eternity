using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What stands on a cell of a drawn floor.
    public sealed class DungeonDrawnMark
    {
        public enum Kinds { StairsUp, StairsDown, Chest, Creatures, Captive, Wanderer, Gate, Key, Fountain }

        public readonly Kinds Kind;
        public readonly Point Cell;

        public DungeonDrawnMark(Kinds Kind, Point Cell)
        {
            this.Kind = Kind;
            this.Cell = Cell;
        }
    }
}
