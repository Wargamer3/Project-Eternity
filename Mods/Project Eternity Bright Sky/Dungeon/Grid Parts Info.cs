namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One entry of Dark Cloud 2's floor parts table (PartsInfoData, AUTOMAP_PARTS_INFO): the PARTS template a grid cell places, what kind of cell
    /// it is, its open sides and, for a room entrance, the side the corridor comes in from. Room scripts name parts by their index in this table.
    /// Open sides and entrances use the game's bits: 1 toward -z, 2 toward +z, 4 toward +x, 8 toward -x.
    /// </summary>
    public class GridPartsInfo
    {
        public const int KindCorridor = 0x1;
        public const int KindFirstRoom = 0x2;
        public const int KindSecondRoom = 0x4;
        public const int KindEntrance = 0x8;
        public const int KindClosed = 0x10;
        public const int KindWayInOut = 0x200;
        public const int KindHealing = 0x400;

        public const int SideNegativeZ = 1;
        public const int SidePositiveZ = 2;
        public const int SidePositiveX = 4;
        public const int SideNegativeX = 8;

        public readonly string Name;
        public readonly int Kind;
        public readonly int Link;
        public readonly int Entrance;

        public GridPartsInfo(string Name, int Kind, int Link, int Entrance)
        {
            this.Name = Name;
            this.Kind = Kind;
            this.Link = Link;
            this.Entrance = Entrance;
        }

        /// <summary>
        /// The side facing back toward a neighbour reached through Side.
        /// </summary>
        public static int GetOppositeSide(int Side)
        {
            switch (Side)
            {
                case SideNegativeZ:
                    return SidePositiveZ;

                case SidePositiveZ:
                    return SideNegativeZ;

                case SidePositiveX:
                    return SideNegativeX;

                default:
                    return SidePositiveX;
            }
        }

        public static int GetColumnStep(int Side)
        {
            if (Side == SidePositiveX)
            {
                return 1;
            }

            if (Side == SideNegativeX)
            {
                return -1;
            }

            return 0;
        }

        public static int GetRowStep(int Side)
        {
            if (Side == SidePositiveZ)
            {
                return 1;
            }

            if (Side == SideNegativeZ)
            {
                return -1;
            }

            return 0;
        }

        /// <summary>
        /// The number of open sides in a link mask.
        /// </summary>
        public static int GetSideCount(int Link)
        {
            int SideCount = 0;
            for (int S = 1; S <= SideNegativeX; S <<= 1)
            {
                if ((Link & S) != 0)
                {
                    ++SideCount;
                }
            }

            return SideCount;
        }
    }
}
