namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One room layout of a Dark Cloud 2 room script (ROOM_ID ... ROOM_END): a block of cells, each a part index of the floor parts table (-1 empty)
    /// and an attribute (bit 1 hides the cell from the minimap and keeps chests, monsters and stones off it).
    /// </summary>
    public class GridRoomLayout
    {
        public const int AttributeHidden = 0x1;

        public readonly int Width;
        public readonly int Height;
        public readonly int[] ArrayPart;
        public readonly int[] ArrayAttribute;

        /// <summary>
        /// Percent: how often random selection keeps this layout (ROOM_RATE).
        /// </summary>
        public int Rate;

        /// <summary>
        /// Above 0, random selection never picks this layout (ROOM_FIXED); preset floors still use it.
        /// </summary>
        public int Fixed;

        /// <summary>
        /// The RD rows read so far; a layout is complete when it holds Height rows.
        /// </summary>
        public int RowCount;

        public GridRoomLayout(int Width, int Height)
        {
            this.Width = Width;
            this.Height = Height;
            ArrayPart = new int[Width * Height];
            ArrayAttribute = new int[Width * Height];
            for (int C = 0; C < ArrayPart.Length; ++C)
            {
                ArrayPart[C] = -1;
            }

            Rate = 100;
        }

        public int GetPart(int Column, int Row)
        {
            return ArrayPart[Row * Width + Column];
        }

        public int GetAttribute(int Column, int Row)
        {
            return ArrayAttribute[Row * Width + Column];
        }
    }
}
