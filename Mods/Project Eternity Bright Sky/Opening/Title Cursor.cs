namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The title's hand (CCursol, title/cursol.cpp): the row it is on and its height, a quarter of the way nearer to the row's every tick.
    /// </summary>
    public class TitleCursor
    {
        public const int NewGameRow = 0;
        public const int LoadRow = 1;
        public const int OptionRow = 2;
        private const int RowCount = 3;

        private const float EaseDivisor = 4f;
        private const float ArrivalDistance = 1f;

        /// <summary>
        /// CCursol.Set's heights on the 448 line screen.
        /// </summary>
        private static readonly float[] ArrayRowY = { 288f, 316f, 348f };

        public int Row;
        public float Y;
        private float TargetY;

        public TitleCursor()
        {
            Reset();
        }

        public void Reset()
        {
            Row = NewGameRow;
            Y = ArrayRowY[NewGameRow];
            TargetY = Y;
        }

        /// <summary>
        /// The hand starts on a row, as after a screen the row opened.
        /// </summary>
        public void Place(int NewRow)
        {
            Row = NewRow;
            Y = ArrayRowY[NewRow];
            TargetY = Y;
        }

        /// <summary>
        /// Move: true once the hand is at its row, where the pads are read again.
        /// </summary>
        public bool Step()
        {
            if (TargetY != Y)
            {
                Y += (TargetY - Y) / EaseDivisor;
                if (System.Math.Abs(TargetY - Y) < ArrivalDistance)
                {
                    Y = TargetY;
                }
            }

            return TargetY == Y;
        }

        /// <summary>
        /// The row above or below, round the ends.
        /// </summary>
        public void Select(int Direction)
        {
            Row = (Row + Direction + RowCount) % RowCount;
            TargetY = ArrayRowY[Row];
        }
    }
}
