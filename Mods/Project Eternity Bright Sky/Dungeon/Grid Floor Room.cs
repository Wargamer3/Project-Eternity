namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A room layout placed on a Dark Cloud 2 floor grid: where its top left cell sits and how many cells it covers.
    /// </summary>
    public class GridFloorRoom
    {
        public readonly int Number;
        public readonly int Column;
        public readonly int Row;
        public readonly int Width;
        public readonly int Height;

        public float CenterColumn
        {
            get
            {
                return Column + (Width - 1) * 0.5f;
            }
        }

        public float CenterRow
        {
            get
            {
                return Row + (Height - 1) * 0.5f;
            }
        }

        public GridFloorRoom(int Number, int Column, int Row, int Width, int Height)
        {
            this.Number = Number;
            this.Column = Column;
            this.Row = Row;
            this.Width = Width;
            this.Height = Height;
        }
    }
}
