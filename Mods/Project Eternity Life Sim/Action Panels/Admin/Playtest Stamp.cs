using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The result of a playtest's last run and the structures it used then.
    sealed class PlaytestStamp
    {
        public readonly ScenePlaytestResult Result;
        public readonly List<StructureStamp> ListStructures;

        public PlaytestStamp(ScenePlaytestResult Result)
        {
            this.Result = Result;
            ListStructures = new List<StructureStamp>();
        }

        public bool IsStale()
        {
            foreach (StructureStamp UsedStructure in ListStructures)
            {
                if (UsedStructure.Changed)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
