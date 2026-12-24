namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How much of a corner of rock is dug, along both of its walls, in the floor's units.
    public sealed class DungeonCornerCut
    {
        public readonly DungeonWallCorner Corner;
        public readonly float LengthBefore;
        public readonly float LengthAfter;

        public DungeonCornerCut(DungeonWallCorner Corner, float LengthBefore, float LengthAfter)
        {
            this.Corner = Corner;
            this.LengthBefore = LengthBefore;
            this.LengthAfter = LengthAfter;
        }
    }
}
