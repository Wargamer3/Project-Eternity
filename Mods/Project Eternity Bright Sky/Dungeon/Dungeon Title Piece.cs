namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One piece of a dungeon's name on its floor title (MainDraw's set2DSprite on TEX_Floor1): the texels from U on the title's first row,
    /// drawn at X on the title's row. A piece that moves with the tens is drawn one digit further left from floor 10 on (floor_no -0x24).
    /// </summary>
    public class DungeonTitlePiece
    {
        public readonly int X;
        public readonly int U;
        public readonly int Width;
        public readonly bool MovesWithTens;

        public DungeonTitlePiece(int X, int U, int Width, bool MovesWithTens)
        {
            this.X = X;
            this.U = U;
            this.Width = Width;
            this.MovesWithTens = MovesWithTens;
        }
    }
}
