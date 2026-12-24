using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A place the train and Ixion go to (wldmap.cfg): from the flag of the story that opens it to the one that closes it. Ixion also goes to the future of the
    /// villages, which the party then reaches as if it came from the village.
    /// </summary>
    public class TrainStop
    {
        private const int NoFlag = -1;

        /// <summary>
        /// Ixion runs from the first of these flags; the end of the palace closes the futures, the chapter after it the stonehenge and the palace's stops.
        /// </summary>
        private const int IxionFlag = 616;
        private const int PastPalaceFlag = 600;
        private const int PalaceStopFlag = 648;
        private const int RestoredPalaceFlag = 700;
        private const int FutureCloseFlag = 736;
        private const int LastChapterFlag = 800;

        private readonly int MapNumber;
        private readonly int OpenFlag;
        private readonly int CloseFlag;

        /// <summary>
        /// The village whose future the stop is, TownRoom.NoMap for any other.
        /// </summary>
        public readonly int VillageNumber;

        private static readonly TrainStop[] ArrayStop = new TrainStop[]
        {
            new TrainStop(PalmBrinksRoom.StationMap, PalmBrinksRoom.OpenFlag, NoFlag, TownRoom.NoMap),
            new TrainStop(TownRoom.SindainMap, PalmBrinksRoom.OpenFlag, NoFlag, TownRoom.NoMap),
            new TrainStop(TownRoom.BalanceStationMap, TownRoom.BalanceArrivalFlag, NoFlag, TownRoom.NoMap),
            new TrainStop(TownRoom.VeniccioStationMap, 400, NoFlag, TownRoom.NoMap),
            new TrainStop(TownRoom.HeimRadaStationMap, TownRoom.HeimRadaArrivalFlag, NoFlag, TownRoom.NoMap),
            new TrainStop(TownRoom.MallMap, IxionFlag, FutureCloseFlag, VillagePlace.SindainNumber),
            new TrainStop(TownRoom.TempleMap, IxionFlag, FutureCloseFlag, VillagePlace.BalanceValleyNumber),
            new TrainStop(TownRoom.LabMap, IxionFlag, FutureCloseFlag, VillagePlace.VeniccioNumber),
            new TrainStop(TownRoom.WorkshopMap, IxionFlag, FutureCloseFlag, VillagePlace.HeimRadaNumber),
            new TrainStop(TownRoom.StonehengeMap, IxionFlag, LastChapterFlag, TownRoom.NoMap),
            new TrainStop(TownRoom.PastPalaceStopMap, PastPalaceFlag, IxionFlag, TownRoom.NoMap),
            new TrainStop(TownRoom.PalaceStopMap, PalaceStopFlag, RestoredPalaceFlag, TownRoom.NoMap),
            new TrainStop(TownRoom.RestoredPalaceStopMap, RestoredPalaceFlag, LastChapterFlag, TownRoom.NoMap)
        };

        private TrainStop(int MapNumber, int OpenFlag, int CloseFlag, int VillageNumber)
        {
            this.MapNumber = MapNumber;
            this.OpenFlag = OpenFlag;
            this.CloseFlag = CloseFlag;
            this.VillageNumber = VillageNumber;
        }

        public TownRoom GetRoom()
        {
            return TownRoom.GetRoom(MapNumber);
        }

        private bool IsOpen(StoryEventPlayer StoryEvents)
        {
            return StoryEvents.GetFlag(OpenFlag) != 0 && (CloseFlag == NoFlag || StoryEvents.GetFlag(CloseFlag) == 0);
        }

        public static List<TrainStop> GetOpenStops(StoryEventPlayer StoryEvents)
        {
            List<TrainStop> ListStop = new List<TrainStop>();
            foreach (TrainStop ActiveStop in ArrayStop)
            {
                if (ActiveStop.IsOpen(StoryEvents))
                {
                    ListStop.Add(ActiveStop);
                }
            }

            return ListStop;
        }
    }
}
