using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The Cepters of the world a sorcerer can meet, and what happened between them.
    /// </summary>
    public sealed class CepterCircle
    {
        private readonly List<MetCepter> ListCepter;
        private readonly Dictionary<string, CepterRecord> DicRecordByFileName;

        public CepterCircle()
        {
            ListCepter = new List<MetCepter>();
            DicRecordByFileName = new Dictionary<string, CepterRecord>();
        }

        public CepterCircle(BinaryReader BR)
            : this()
        {
            int RecordCount = BR.ReadInt32();
            for (int R = 0; R < RecordCount; R++)
            {
                string FileName = BR.ReadString();
                DicRecordByFileName.Add(FileName, new CepterRecord(BR));
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(DicRecordByFileName.Count);
            foreach (KeyValuePair<string, CepterRecord> SavedRecord in DicRecordByFileName)
            {
                BW.Write(SavedRecord.Key);
                SavedRecord.Value.Write(BW);
            }
        }

        public void Welcome(Cepter Person, List<Vector2> ListStop, CepterRun Run)
        {
            CepterRecord Record;
            if (!DicRecordByFileName.TryGetValue(Person.FileName, out Record))
            {
                Record = new CepterRecord();
                DicRecordByFileName.Add(Person.FileName, Record);
            }

            ListCepter.Add(new MetCepter(Person, Record, Run, ListStop));
        }

        // The world closes: they come again with the next one.
        public void Leave()
        {
            foreach (MetCepter LeftCepter in ListCepter)
            {
                LeftCepter.Hide();
            }

            ListCepter.Clear();
        }

        public void Update(NavMapGameManager MapManager, PlayerCharacter Visitor, double Seconds, double Hours)
        {
            foreach (MetCepter LivingCepter in ListCepter)
            {
                LivingCepter.Update(MapManager, Visitor, Seconds, Hours);
            }
        }

        // The one the sorcerer can talk to from where they stand, or null.
        public MetCepter GetCepterInReach(PlayerCharacter Visitor)
        {
            MetCepter NearestCepter = null;
            float NearestDistance = float.MaxValue;
            foreach (MetCepter LivingCepter in ListCepter)
            {
                if (LivingCepter.Walker != null && LivingCepter.Walker.CanTalkTo(Visitor) && LivingCepter.Walker.GetDistance(Visitor) < NearestDistance)
                {
                    NearestCepter = LivingCepter;
                    NearestDistance = LivingCepter.Walker.GetDistance(Visitor);
                }
            }

            return NearestCepter;
        }

        // The one who came to the sorcerer to speak, or null.
        public MetCepter GetSpeakingCepter(PlayerCharacter Visitor)
        {
            foreach (MetCepter LivingCepter in ListCepter)
            {
                if (LivingCepter.Walker != null && LivingCepter.Walker.IsSpeakingFirst(Visitor))
                {
                    return LivingCepter;
                }
            }

            return null;
        }
    }
}
