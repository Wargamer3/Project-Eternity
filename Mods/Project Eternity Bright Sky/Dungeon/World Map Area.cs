using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An area of the world map (WMAP_AREA_DATA of wldmap.cfg): where its mark and its name are, and its places.
    /// </summary>
    public class WorldMapArea
    {
        private const string AreaTag = "AREA";
        private const int LeftSide = 1;

        public readonly int Number;
        public readonly int X;
        public readonly int Y;
        public readonly int NameX;
        public readonly int NameY;
        public readonly bool IsNameAtLeft;
        public readonly string Name;
        public readonly List<WorldMapPlace> ListPlace;

        public WorldMapArea(GridMapStatement Statement)
        {
            Number = Statement.GetInteger(0);
            X = Statement.GetInteger(2);
            Y = Statement.GetInteger(3);
            NameX = Statement.GetInteger(4);
            NameY = Statement.GetInteger(5);
            IsNameAtLeft = Statement.GetInteger(6) == LeftSide;
            Name = Statement.GetText(7);
            ListPlace = new List<WorldMapPlace>();
        }

        public static bool IsArea(GridMapStatement Statement)
        {
            return Statement.Tag == AreaTag;
        }
    }
}
