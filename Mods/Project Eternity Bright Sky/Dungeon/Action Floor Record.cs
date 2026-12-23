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
        public TaskTypes TaskType;
        public int TaskParameter;

        /// <summary>
        /// The size in centimetres of the fish that gives a medal, 0 on a floor without one.
        /// </summary>
        public int FishingRecord;
        public int BestTime;
        public bool IsTaskDone;
        public bool IsFishingDone;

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
        }
    }
}
