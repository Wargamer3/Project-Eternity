using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A cell of rock the line of the walls goes through, with some open ground before the walls.
    public sealed class DungeonOpening
    {
        public readonly Point Cell;
        // The open cell its ground goes on from.
        public DungeonCell NearCell;
        // The height of the ceilings over it: two where a room meets a lower hall.
        public readonly List<float> ListCeiling;

        public DungeonOpening(Point Cell)
        {
            this.Cell = Cell;
            ListCeiling = new List<float>();
        }
    }
}
