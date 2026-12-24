using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CSphidaData: the 64 best players of the nine holes, the best first.
    /// </summary>
    public class SphedaRecords
    {
        public const int PlayerCount = 64;

        public readonly List<SphedaRecord> ListRecord;

        public SphedaRecords()
        {
            ListRecord = new List<SphedaRecord>();
            for (int P = 0; P < PlayerCount; ++P)
            {
                ListRecord.Add(new SphedaRecord());
            }
        }

        public void Save(BinaryWriter BW)
        {
            foreach (SphedaRecord ActiveRecord in ListRecord)
            {
                ActiveRecord.Write(BW);
            }
        }

        public void Load(BinaryReader BR)
        {
            for (int P = 0; P < PlayerCount; ++P)
            {
                ListRecord[P] = new SphedaRecord(BR);
            }
        }

        /// <summary>
        /// CSphidaData::EnterScore: before the first player who does not have more points; the last one leaves.
        /// </summary>
        public void Enter(SphedaRecord NewRecord)
        {
            for (int P = 0; P < PlayerCount; ++P)
            {
                if (ListRecord[P].TotalScore <= NewRecord.TotalScore)
                {
                    ListRecord.Insert(P, NewRecord);
                    ListRecord.RemoveAt(PlayerCount);
                    return;
                }
            }
        }

        public void Remove(int Index)
        {
            ListRecord.RemoveAt(Index);
            ListRecord.Add(new SphedaRecord());
        }
    }
}
