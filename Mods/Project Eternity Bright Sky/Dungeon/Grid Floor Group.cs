using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The floors of a dungeon that share one library map (a branch of its story script's program 1010), such as the three first ones of a valley.
    /// </summary>
    public class GridFloorGroup
    {
        private const int RainDraw = 100;

        public readonly int FirstFloor;
        public readonly int LastFloor;

        /// <summary>
        /// The folder of the library map, the name of the room script that lays the floors out, and the maps those floors show: the usual one, and the
        /// one of the rain, empty for floors where it never rains.
        /// </summary>
        public readonly string Folder;
        public readonly string LayoutName;
        public readonly string MapName;
        public readonly string RainMapName;

        /// <summary>
        /// FAR_CLIP of the floors' templates: cells farther than this from the view are not drawn.
        /// </summary>
        public readonly float DrawDistance;
        public readonly string AmbienceBank;

        /// <summary>
        /// CAutoMapGen's flags (_LOAD_DUNGEON_MAP_FILE's third argument).
        /// </summary>
        public readonly int GenerationFlags;

        public GridFloorGroup(int FirstFloor, int LastFloor, string Folder, string LayoutName, string MapName, string RainMapName, float DrawDistance, string AmbienceBank,
            int GenerationFlags)
        {
            this.FirstFloor = FirstFloor;
            this.LastFloor = LastFloor;
            this.Folder = Folder;
            this.LayoutName = LayoutName;
            this.MapName = MapName;
            this.RainMapName = RainMapName;
            this.DrawDistance = DrawDistance;
            this.AmbienceBank = AmbienceBank;
            this.GenerationFlags = GenerationFlags;
        }

        /// <summary>
        /// The library map of a floor just made: one out of RainPeriod is in the rain.
        /// </summary>
        public string ChooseMapName(int RainPeriod, Random GameRandom)
        {
            if (RainMapName != string.Empty && GameRandom.Next(RainDraw) % RainPeriod == 0)
            {
                return RainMapName;
            }

            return MapName;
        }
    }
}
