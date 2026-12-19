namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A room of a random floor, in grid cells.
    /// </summary>
    public class DungeonRoom
    {
        public readonly int X;
        public readonly int Y;
        public readonly int Width;
        public readonly int Height;

        public int CenterX
        {
            get
            {
                return X + Width / 2;
            }
        }

        public int CenterY
        {
            get
            {
                return Y + Height / 2;
            }
        }

        public DungeonRoom(int X, int Y, int Width, int Height)
        {
            this.X = X;
            this.Y = Y;
            this.Width = Width;
            this.Height = Height;
        }
    }
}
