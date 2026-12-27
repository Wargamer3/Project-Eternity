using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A place with what is in it: its floor, its people and its events. The party has one; a player who goes into a house alone has the house's, and the
    /// town stays as it is around the other.
    /// </summary>
    public class TownPlace
    {
        public GridFloor Floor;

        /// <summary>
        /// The map of the town the party is in, or null in the dungeon, and the map it came from.
        /// </summary>
        public TownRoom ActiveTownRoom;
        public int LeftMapNumber;

        /// <summary>
        /// The program the place started with, and the hour it shows.
        /// </summary>
        public int EntryProgram;
        public float EventHour;

        /// <summary>
        /// The people of the map, and the events with their characters.
        /// </summary>
        public MapPeople PeopleOfMap;
        public StoryEventPlayer StoryEvents;

        /// <summary>
        /// The pools of the room or null, the sky or null, and the pieces of the map that move on their own.
        /// </summary>
        public RoomWaterView RoomWater;
        public GridSky Sky;
        public readonly List<GridMapCharacter> ListMapCharacter;
        public SavePoint MapSavePoint;
        public readonly TownTreasureBoxes TownBoxes;

        /// <summary>
        /// Who stands at the Chinese Stand now, and whether the screen is dark for the next one to come.
        /// </summary>
        public int StandResident;
        public bool IsStandFading;

        /// <summary>
        /// The shop takes its usual look once the event running in it is over.
        /// </summary>
        public bool IsShopWalkDue;

        /// <summary>
        /// The town around a house a player entered alone, null for the party's own place.
        /// </summary>
        public readonly TownPlace OuterPlace;

        public TownPlace(TownPlace OuterPlace, List<int> ListOpenedFlag)
        {
            this.OuterPlace = OuterPlace;
            Floor = null;
            ActiveTownRoom = null;
            LeftMapNumber = 0;
            EntryProgram = 0;
            EventHour = 0f;
            PeopleOfMap = null;
            StoryEvents = null;
            RoomWater = null;
            Sky = null;
            ListMapCharacter = new List<GridMapCharacter>();
            MapSavePoint = null;
            TownBoxes = new TownTreasureBoxes(ListOpenedFlag);
            StandResident = VillagePlacedPart.NoResident;
            IsStandFading = false;
            IsShopWalkDue = false;
        }

        /// <summary>
        /// Nobody is in the house any more.
        /// </summary>
        public void Leave()
        {
            StoryEvents.Stop();
            if (RoomWater != null)
            {
                RoomWater.Dispose();
                RoomWater = null;
            }

            if (Sky != null)
            {
                Sky.Dispose();
                Sky = null;
            }
        }
    }
}
