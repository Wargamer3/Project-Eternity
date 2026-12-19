namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A part's water (PT_WATER x1, y1, z1, x2, y2, z2, r, g, b at a tenth of world scale): a level rectangle from the first corner to the second,
    /// at the first corner's height, around the part's cell centre. The game never turns it with the cell, and never reads its colour.
    /// </summary>
    public class DungeonWaterArea
    {
        public readonly float MinimumX;
        public readonly float MinimumZ;
        public readonly float MaximumX;
        public readonly float MaximumZ;
        public readonly float Height;

        public DungeonWaterArea(float MinimumX, float MinimumZ, float MaximumX, float MaximumZ, float Height)
        {
            this.MinimumX = MinimumX;
            this.MinimumZ = MinimumZ;
            this.MaximumX = MaximumX;
            this.MaximumZ = MaximumZ;
            this.Height = Height;
        }
    }
}
