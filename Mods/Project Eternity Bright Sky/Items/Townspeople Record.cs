using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The townspeople who joined the party (party_chara) and what they asked for before it (quest_etc).
    /// </summary>
    public class TownspeopleRecord
    {
        public enum QuestStates { None, Accepted, Cleared }

        private readonly List<int> ListJoined;
        private readonly List<int> ListAcceptedQuest;
        private readonly List<int> ListClearedQuest;

        public TownspeopleRecord()
        {
            ListJoined = new List<int>();
            ListAcceptedQuest = new List<int>();
            ListClearedQuest = new List<int>();
        }

        public bool HasJoined(int TownspersonNumber)
        {
            return ListJoined.Contains(TownspersonNumber);
        }

        public void Join(int TownspersonNumber)
        {
            if (!ListJoined.Contains(TownspersonNumber))
            {
                ListJoined.Add(TownspersonNumber);
            }
        }

        public QuestStates GetQuest(int QuestNumber)
        {
            if (ListClearedQuest.Contains(QuestNumber))
            {
                return QuestStates.Cleared;
            }

            if (ListAcceptedQuest.Contains(QuestNumber))
            {
                return QuestStates.Accepted;
            }

            return QuestStates.None;
        }

        public void SetQuest(int QuestNumber, QuestStates State)
        {
            ListAcceptedQuest.Remove(QuestNumber);
            ListClearedQuest.Remove(QuestNumber);
            if (State == QuestStates.Cleared)
            {
                ListClearedQuest.Add(QuestNumber);
            }
            else if (State == QuestStates.Accepted)
            {
                ListAcceptedQuest.Add(QuestNumber);
            }
        }

        public void Save(BinaryWriter BW)
        {
            BrightSky2SaveData.WriteNumbers(BW, ListJoined);
            BrightSky2SaveData.WriteNumbers(BW, ListAcceptedQuest);
            BrightSky2SaveData.WriteNumbers(BW, ListClearedQuest);
        }

        public void Load(BinaryReader BR)
        {
            BrightSky2SaveData.ReadNumbers(BR, ListJoined);
            BrightSky2SaveData.ReadNumbers(BR, ListAcceptedQuest);
            BrightSky2SaveData.ReadNumbers(BR, ListClearedQuest);
        }
    }
}
