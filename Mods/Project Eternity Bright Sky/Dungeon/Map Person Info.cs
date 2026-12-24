using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Someone of npc_place4.cfg (NPC_INFO and NPC): their pack, the frames it shows and hides, what they say and where they are along the story.
    /// </summary>
    public class MapPersonInfo
    {
        private const int FirstProgress = 1;

        public readonly int Number;
        public string PackName;
        public string ShownNodes;
        public string HiddenNodes;

        /// <summary>
        /// The place they live in and who they are there, from which the number of what they say is made.
        /// </summary>
        public int TalkPlace;
        public int TalkPerson;
        public readonly List<MapPersonProgress> ListProgress;

        public MapPersonInfo(int Number)
        {
            this.Number = Number;
            PackName = string.Empty;
            ShownNodes = string.Empty;
            HiddenNodes = string.Empty;
            TalkPlace = 0;
            TalkPerson = 0;
            ListProgress = new List<MapPersonProgress>();
        }

        public void ReadInfo(GridMapStatement InfoStatement)
        {
            PackName = InfoStatement.GetText(1);
            ShownNodes = InfoStatement.GetText(3);
            HiddenNodes = InfoStatement.GetText(4);
            TalkPlace = InfoStatement.GetInteger(5);
            TalkPerson = InfoStatement.GetInteger(6);
        }

        /// <summary>
        /// CVillagerMngr::GetAppearVlgr: the places of the last point of the story that gives some, the first ones when it gives none.
        /// </summary>
        public List<int> GetPlaces(int Progress, bool IsNight)
        {
            for (int P = ListProgress.Count - 1; P >= 0; --P)
            {
                MapPersonProgress ActiveProgress = ListProgress[P];
                if (ActiveProgress.Progress > Progress)
                {
                    continue;
                }

                if (ActiveProgress.Progress != Progress && !ActiveProgress.IsKept)
                {
                    break;
                }

                if (ActiveProgress.GetPlaces(IsNight).Count > 0)
                {
                    return ActiveProgress.GetPlaces(IsNight);
                }
            }

            if (ListProgress[0].Progress == FirstProgress)
            {
                return ListProgress[0].GetPlaces(IsNight);
            }

            return new List<int>();
        }
    }
}
