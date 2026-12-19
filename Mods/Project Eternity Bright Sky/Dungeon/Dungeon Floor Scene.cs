namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A story scene program 100 jumps to on a random floor's first visit: on floor FloorNumber, counted from 1, while GameFlag is not set, it
    /// sets the flag and jumps to the scene map's event (_MAP_JUMP(SceneMap, SceneEvent)), which comes back to the same floor
    /// (_SET_DUNGEON_FLOOR, then _MAP_JUMP to the dungeon's map). Such as the Sun and Moon Temple's floors 4 and 7 and Muska Racka's scenes.
    /// </summary>
    public class DungeonFloorScene
    {
        public readonly int FloorNumber;
        public readonly int SceneMap;
        public readonly int SceneEvent;
        public readonly int GameFlag;

        public DungeonFloorScene(int FloorNumber, int SceneMap, int SceneEvent, int GameFlag)
        {
            this.FloorNumber = FloorNumber;
            this.SceneMap = SceneMap;
            this.SceneEvent = SceneEvent;
            this.GameFlag = GameFlag;
        }
    }
}
