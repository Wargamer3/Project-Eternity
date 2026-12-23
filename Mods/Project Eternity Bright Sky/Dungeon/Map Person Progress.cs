using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Where someone is at a point of the story (PROGRESS of npc_place4.cfg): the numbers of their places by day, for that point only or from it on.
    /// </summary>
    public class MapPersonProgress
    {
        public readonly int Progress;
        public readonly bool IsKept;
        public readonly List<int> ListPlaceNumber;

        public MapPersonProgress(int Progress, bool IsKept)
        {
            this.Progress = Progress;
            this.IsKept = IsKept;
            ListPlaceNumber = new List<int>();
        }
    }
}
