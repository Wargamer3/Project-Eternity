namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The scene of the town the way on from a floor plays before the next one (d01's gate and floor start programs), once: its flag is set when seen.
    /// It comes before the dungeon's map, or once the next floor was chosen on it.
    /// </summary>
    public class FloorTownEvent
    {
        public readonly int DungeonNumber;
        public readonly int LeftFloorNumber;
        public readonly int SeenFlag;
        public readonly int MapNumber;
        public readonly int EventNumber;
        public readonly bool IsAfterMap;

        public static readonly FloorTownEvent[] ArrayEvent =
        {
            new FloorTownEvent(1, 1, 101, 43, 151, false),
            new FloorTownEvent(1, 2, 102, 41, 500, true),
            new FloorTownEvent(1, 5, 9, 38, 510, false),
        };

        public FloorTownEvent(int DungeonNumber, int LeftFloorNumber, int SeenFlag, int MapNumber, int EventNumber, bool IsAfterMap)
        {
            this.DungeonNumber = DungeonNumber;
            this.LeftFloorNumber = LeftFloorNumber;
            this.SeenFlag = SeenFlag;
            this.MapNumber = MapNumber;
            this.EventNumber = EventNumber;
            this.IsAfterMap = IsAfterMap;
        }

        /// <summary>
        /// The scene that follows a floor, or null.
        /// </summary>
        public static FloorTownEvent GetEvent(int DungeonNumber, int LeftFloorNumber, bool IsAfterMap)
        {
            foreach (FloorTownEvent ActiveEvent in ArrayEvent)
            {
                if (ActiveEvent.DungeonNumber == DungeonNumber && ActiveEvent.LeftFloorNumber == LeftFloorNumber && ActiveEvent.IsAfterMap == IsAfterMap)
                {
                    return ActiveEvent;
                }
            }

            return null;
        }
    }
}
