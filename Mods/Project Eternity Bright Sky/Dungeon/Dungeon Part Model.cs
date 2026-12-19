using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One model a map part draws, from a PT_BASE line of the floor's cfg.
    /// </summary>
    public class DungeonPartModel
    {
        public readonly string ModelName;
        public readonly Vector3 Offset;
        public readonly int Turn;

        public DungeonPartModel(string ModelName, Vector3 Offset, int Turn)
        {
            this.ModelName = ModelName;
            this.Offset = Offset;
            this.Turn = Turn;
        }

        /// <summary>
        /// Quarter turns of the model in a cell, with the game's wrap (a turn past 3 loses 3, not 4).
        /// </summary>
        public int GetQuarterTurns(int CellDirection)
        {
            int QuarterTurns = CellDirection + Turn;
            if (QuarterTurns > 3)
            {
                QuarterTurns -= 3;
            }

            return QuarterTurns;
        }
    }
}
