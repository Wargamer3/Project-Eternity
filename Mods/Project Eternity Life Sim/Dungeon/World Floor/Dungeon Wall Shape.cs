namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How the line of the walls leaves the cells they close. It always runs slanted past the steps of the cells, and can be worn at its sharp corners, or uneven as in a cave.
    public sealed class DungeonWallShape
    {
        // Whether the wall runs slanted where a hall only shifts by one cell. It stays square otherwise.
        public readonly bool CutsHallShifts;
        // The corners of rock that turn at least this much, in radians, lose their tip.
        public readonly float TipTurn;
        // How far along both of its walls a tip is dug, once after the other. None for tips that stay whole.
        public readonly float[] ArrayTipLength;
        public readonly bool IsRough;

        public DungeonWallShape(bool CutsHallShifts, float TipTurn, float[] ArrayTipLength, bool IsRough)
        {
            this.CutsHallShifts = CutsHallShifts;
            this.TipTurn = TipTurn;
            this.ArrayTipLength = ArrayTipLength;
            this.IsRough = IsRough;
        }
    }
}
