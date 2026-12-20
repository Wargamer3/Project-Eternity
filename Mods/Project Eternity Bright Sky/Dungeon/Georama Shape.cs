namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The cells a georama part covers (EPARTS_INFO_HEADER's width, height and cell map, or a cfg's PARTS_INFO): one byte per cell, row by row
    /// from the part's north-west corner. 0 is a cell the part leaves free, below 0x80 a cell it raises by that many height units, and from
    /// 0x80 a cell it stands on: 0x81 ('d') a flat one the grid is not drawn over, such as a road's or the oasis', 0x80 ('x') any other.
    /// </summary>
    public class GeoramaShape
    {
        public const int FreeCell = 0;
        public const int StandCell = 0x80;
        public const int FlatCell = 0x81;

        public readonly int Width;
        public readonly int Height;
        public readonly byte[] ArrayCell;

        public GeoramaShape(int Width, int Height, byte[] ArrayCell)
        {
            this.Width = Width;
            this.Height = Height;
            this.ArrayCell = ArrayCell;
        }

        /// <summary>
        /// CommandPARTS_INFO's shape text: a digit raises a cell, 'd' is a flat cell and 'x' any other, each kept until Width by Height are
        /// read; every other character is skipped.
        /// </summary>
        public static GeoramaShape Parse(int Width, int Height, string Text)
        {
            byte[] ArrayCell = new byte[System.Math.Max(Width * Height, 0)];
            int Count = 0;
            for (int C = 0; C < Text.Length && Count < ArrayCell.Length; ++C)
            {
                char Letter = Text[C];
                if (Letter >= '0' && Letter <= '9')
                {
                    ArrayCell[Count] = (byte)(Letter - '0');
                    ++Count;
                }
                else if (Letter == 'd')
                {
                    ArrayCell[Count] = FlatCell;
                    ++Count;
                }
                else if (Letter == 'x')
                {
                    ArrayCell[Count] = StandCell;
                    ++Count;
                }
            }

            return new GeoramaShape(Width, Height, ArrayCell);
        }

        /// <summary>
        /// The cell at column X and row Y of the part turned by Turn quarter turns (CMapParts::GetInfoData, rot_y from -1 to 2): every turn reads
        /// the same map from the corner it puts first, along the axis it puts first. TurnedWidth and TurnedHeight are the turned part's sides.
        /// </summary>
        public int GetCell(int X, int Y, int Turn)
        {
            int TurnedWidth = GetTurnedWidth(Turn);
            int TurnedHeight = GetTurnedHeight(Turn);
            int Index = -1;
            if (Turn == -1)
            {
                Index = Y + TurnedHeight * (TurnedWidth - X - 1);
            }
            else if (Turn == 0)
            {
                Index = X + Y * TurnedWidth;
            }
            else if (Turn == 1)
            {
                Index = X * TurnedHeight + (TurnedHeight - Y) - 1;
            }
            else if (Turn == 2)
            {
                Index = (TurnedWidth - X) + TurnedWidth * (TurnedHeight - Y - 1) - 1;
            }

            if (Index < 0 || Index >= ArrayCell.Length)
            {
                return FreeCell;
            }

            return ArrayCell[Index];
        }

        /// <summary>
        /// CMapParts::GetWidth: a part facing east or west covers the grid the other way round.
        /// </summary>
        public int GetTurnedWidth(int Turn)
        {
            if (Turn % 2 != 0)
            {
                return Height;
            }

            return Width;
        }

        public int GetTurnedHeight(int Turn)
        {
            if (Turn % 2 != 0)
            {
                return Width;
            }

            return Height;
        }

        /// <summary>
        /// CMapParts::ChangeAltData: whether a cell raises the ground, so that the load puts the part down before the others.
        /// </summary>
        /// <summary>
        /// CMapParts::ChangeDigData: whether a cell is flat (0x81, a river, bridge, water mill, pond or road), which no clip point hides.
        /// </summary>
        public bool HasFlatCell()
        {
            foreach (byte Cell in ArrayCell)
            {
                if (Cell == FlatCell)
                {
                    return true;
                }
            }

            return false;
        }

        public bool RaisesGround()
        {
            foreach (byte Cell in ArrayCell)
            {
                if (Cell != FreeCell && Cell < StandCell)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
