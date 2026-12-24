namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A place of the world map (WMAP_POS_DATA of wldmap.cfg): a map, or a dungeon with the floor to go to.
    /// </summary>
    public class WorldMapPlace
    {
        private const string PlaceTag = "POS";
        private const int DungeonLoop = 2;
        private const int GeoramaKind = 1;
        private const int GeoramaIcon = 3;

        /// <summary>
        /// The dungeon's map is asked for the floor.
        /// </summary>
        public const int AskedFloor = -1;

        public readonly int MapNumber;
        public readonly bool IsDungeon;
        public readonly int AreaNumber;
        public readonly int DungeonNumber;
        public readonly int FloorNumber;
        public readonly int OpenFlag;
        public readonly bool IsGeorama;

        /// <summary>
        /// The picture before its name, from the left of the row.
        /// </summary>
        public readonly int IconNumber;

        public WorldMapPlace(GridMapStatement Statement)
        {
            MapNumber = Statement.GetInteger(1);
            IsDungeon = Statement.GetInteger(2) == DungeonLoop;
            AreaNumber = Statement.GetInteger(3);
            DungeonNumber = Statement.GetInteger(4) + 1;
            FloorNumber = Statement.GetInteger(5);
            OpenFlag = Statement.GetInteger(6);
            IconNumber = Statement.GetInteger(7);
            IsGeorama = IconNumber == GeoramaKind;
            if (IsGeorama)
            {
                IconNumber = GeoramaIcon;
            }
        }

        public static bool IsPlace(GridMapStatement Statement)
        {
            return Statement.Tag == PlaceTag;
        }
    }
}
