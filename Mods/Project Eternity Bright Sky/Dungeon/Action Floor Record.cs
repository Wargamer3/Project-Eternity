namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A floor of the dungeon's table (RF_INFO, RF_INFO2 and RI_TITLE) and what the party did there (DNG_FLOOR_SAVE): the time to clear it of
    /// its monsters in 60ths of a second, the task that gives a medal, its best time and whether the task was done.
    /// </summary>
    public class ActionFloorRecord
    {
        public enum TaskTypes { Time, ItemOnly, WeaponOnly, RidepodOnly, MonsterOnly, NoHeal, None }

        public readonly int FloorNumber;
        public string Title;
        public int ClearTime;

        /// <summary>
        /// Whether one of the village's geostones lies on the floor.
        /// </summary>
        public bool HasGeostone;
        public GridFloorDefinition.SealTypes SealType;
        /// <summary>
        /// What _GET_FLOOR_INFO reads and _SET_FLOOR_INFO writes, by its number.
        /// </summary>
        public enum InfoKinds { FastestTime = 1, SphedaClears = 4, Flags = 5, Kills = 6, Visits = 7 }

        private const int FlagOpen = 0x1;
        private const int FlagCleared = 0x2;
        private const int FlagSealBroken = 0x400;

        public TaskTypes TaskType;
        public int TaskParameter;

        /// <summary>
        /// The size in centimetres of the fish that gives a medal, 0 on a floor without one.
        /// </summary>
        public int FishingRecord;
        public int BestTime;
        public bool IsTaskDone;
        public bool IsFishingDone;

        /// <summary>
        /// spheda_clear: how many times the floor's Spheda was won.
        /// </summary>
        public int SphedaClearCount;

        /// <summary>
        /// DNG_FLOOR_FLAG_OPEN and DNG_FLOOR_FLAG_CLEAR: the dungeon's map lets the party go to an open floor, and marks it until it was left by its way on.
        /// </summary>
        public bool IsOpen;
        public bool IsCleared;

        /// <summary>
        /// A seal broken once does not come back.
        /// </summary>
        public bool IsSealBroken;
        public int VisitCount;

        /// <summary>
        /// The monsters beaten on the floor in all.
        /// </summary>
        public int KillCount;

        /// <summary>
        /// A new game knows the way into each dungeon and its first floor.
        /// </summary>
        private const int EntranceFloor = 0;
        private const int FirstFloor = 1;

        public ActionFloorRecord(int FloorNumber)
        {
            this.FloorNumber = FloorNumber;
            Title = string.Empty;
            ClearTime = 0;
            HasGeostone = false;
            SealType = GridFloorDefinition.SealTypes.None;
            TaskType = TaskTypes.None;
            TaskParameter = 0;
            FishingRecord = 0;
            BestTime = 0;
            IsTaskDone = false;
            IsFishingDone = false;
            SphedaClearCount = 0;
            IsOpen = FloorNumber <= FirstFloor;
            IsCleared = FloorNumber == EntranceFloor;
            IsSealBroken = false;
            VisitCount = 0;
            if (FloorNumber == EntranceFloor)
            {
                VisitCount = 1;
            }

            KillCount = 0;
        }

        public int GetInfo(InfoKinds Kind)
        {
            switch (Kind)
            {
                case InfoKinds.FastestTime:
                    return BestTime;

                case InfoKinds.SphedaClears:
                    return SphedaClearCount;

                case InfoKinds.Kills:
                    return KillCount;

                case InfoKinds.Visits:
                    return VisitCount;
            }

            int Flags = 0;
            if (IsOpen)
            {
                Flags |= FlagOpen;
            }

            if (IsCleared)
            {
                Flags |= FlagCleared;
            }

            if (IsSealBroken)
            {
                Flags |= FlagSealBroken;
            }

            return Flags;
        }

        /// <summary>
        /// The flags are only ever added; the floor's medals and its geostone are kept by those who give them.
        /// </summary>
        public void SetInfo(InfoKinds Kind, int Value)
        {
            switch (Kind)
            {
                case InfoKinds.SphedaClears:
                    SphedaClearCount = Value;
                    break;

                case InfoKinds.Flags:
                    IsOpen |= (Value & FlagOpen) != 0;
                    IsCleared |= (Value & FlagCleared) != 0;
                    IsSealBroken |= (Value & FlagSealBroken) != 0;
                    break;

                case InfoKinds.Kills:
                    KillCount = Value;
                    break;

                case InfoKinds.Visits:
                    VisitCount = Value;
                    break;
            }
        }
    }
}
