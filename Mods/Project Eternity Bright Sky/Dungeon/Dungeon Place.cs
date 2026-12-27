using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Where players are in Dark Cloud: the floor or map with its script, and the town kept outside while they are in a house.
    /// </summary>
    public class DungeonPlace
    {
        public DungeonFloor Floor;

        /// <summary>
        /// The scene map shown (_MAP_JUMP to a DungeonSceneMap) while its script runs, null on the dungeon's floors; DungeonScript keeps the
        /// dungeon's event script meanwhile.
        /// </summary>
        public DungeonSceneMap SceneMap;

        /// <summary>
        /// The dungeon's event script, which asks how to open a trapped large box and plays the Happy Clown.
        /// </summary>
        public DungeonEventScript EventScript;
        public DungeonEventScript DungeonScript;

        /// <summary>
        /// The town (edit_in) while this place is one of its houses, and the floor it had when the house was entered; null outside.
        /// </summary>
        public readonly DungeonPlace OuterPlace;
        public readonly DungeonFloor OuterFloor;

        public GeoramaVillagers Villagers;

        public readonly List<DungeonEventCharacter> ListMotionPartCharacter;

        /// <summary>
        /// _SET_OUT_BGM_NO: the music the map plays once the player leaves the interior, NoMusic for the map's own.
        /// </summary>
        public int OutsideMusic;

        /// <summary>
        /// The music playing as the player went through a house's door (EdBeforeInBgmNo = SndGetBgmNo()).
        /// </summary>
        public int DoorInMusic;

        /// <summary>
        /// What was done here for the tick, when two players are in the same place.
        /// </summary>
        public bool IsFloorStepped;
        public bool IsClockStepped;

        public DungeonPlace(DungeonPlace OuterPlace)
        {
            this.OuterPlace = OuterPlace;
            OuterFloor = null;
            IsFloorStepped = false;
            IsClockStepped = false;
            Floor = null;
            SceneMap = null;
            EventScript = null;
            DungeonScript = null;
            Villagers = null;
            ListMotionPartCharacter = new List<DungeonEventCharacter>();
            OutsideMusic = DungeonMusic.NoMusic;
            DoorInMusic = DungeonMusic.NoMusic;
            if (OuterPlace != null)
            {
                OuterFloor = OuterPlace.Floor;
                DoorInMusic = OuterPlace.DoorInMusic;
            }
        }
    }
}
