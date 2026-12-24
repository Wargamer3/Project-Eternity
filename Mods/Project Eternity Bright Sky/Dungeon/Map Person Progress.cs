using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Where someone is at a point of the story (PROGRESS of npc_place4.cfg): the numbers of their places by day and by night, for that point only or from it on.
    /// </summary>
    public class MapPersonProgress
    {
        public readonly int Progress;
        public readonly bool IsKept;
        private readonly List<int> ListDayPlace;
        private readonly List<int> ListNightPlace;

        public MapPersonProgress(int Progress, bool IsKept)
        {
            this.Progress = Progress;
            this.IsKept = IsKept;
            ListDayPlace = new List<int>();
            ListNightPlace = new List<int>();
        }

        public List<int> GetPlaces(bool IsNight)
        {
            if (IsNight)
            {
                return ListNightPlace;
            }

            return ListDayPlace;
        }
    }
}
