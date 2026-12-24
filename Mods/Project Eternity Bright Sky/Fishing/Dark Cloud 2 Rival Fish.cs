using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The rivals of the fish races (rfd1.cfg): 54 for each class, 18 of them for each heat.
    /// </summary>
    public class DarkCloud2RivalFish
    {
        public const string RivalPath = "sg/gyo/rfd1.cfg";
        private const string ClassTag = "NUM";
        private const string FishTag = "DAT";
        private const int FirstStatArgument = 3;

        /// <summary>
        /// The order of a rival's abilities in the file.
        /// </summary>
        private static readonly DarkCloud2Fish.Stats[] ArrayStat =
            {
                DarkCloud2Fish.Stats.Battle, DarkCloud2Fish.Stats.Boost, DarkCloud2Fish.Stats.Endurance, DarkCloud2Fish.Stats.Tenacity, DarkCloud2Fish.Stats.Stamina
            };

        private readonly List<PartyBagSlot>[] ArrayListRival;

        public DarkCloud2RivalFish(Random FishRandom, List<string> ListLoadError)
        {
            ArrayListRival = new List<PartyBagSlot>[DarkCloud2FishPrizes.ClassCount];
            for (int C = 0; C < ArrayListRival.Length; ++C)
            {
                ArrayListRival[C] = new List<PartyBagSlot>();
            }

            string FilePath = BrightSky2Content.DataPath + RivalPath;
            if (!File.Exists(FilePath))
            {
                ListLoadError.Add("Missing " + FilePath);
                return;
            }

            List<PartyBagSlot> ListRival = ArrayListRival[0];
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(File.ReadAllText(FilePath)))
            {
                if (ActiveStatement.Tag == ClassTag)
                {
                    ListRival = ArrayListRival[ActiveStatement.GetInteger(0)];
                }
                else if (ActiveStatement.Tag == FishTag)
                {
                    ListRival.Add(CreateRival(ActiveStatement, FishRandom));
                }
            }
        }

        private static PartyBagSlot CreateRival(GridMapStatement Row, Random FishRandom)
        {
            PartyBagSlot Rival = new PartyBagSlot();
            Rival.ItemNumber = Row.GetInteger(0);
            Rival.Count = 1;
            Rival.Fish.Create(DarkCloud2FishTable.GetKindOfItem(Rival.ItemNumber), FishRandom);
            Rival.Fish.Name = Row.ListArgument[1];
            Rival.Fish.Variety = Row.GetInteger(2);
            for (int S = 0; S < ArrayStat.Length; ++S)
            {
                Rival.Fish.ArrayStat[(int)ArrayStat[S]] = Row.GetInteger(FirstStatArgument + S);
            }

            Rival.Fish.Size = Row.GetInteger(FirstStatArgument + ArrayStat.Length);
            return Rival;
        }

        public bool HasRivals(int RaceClass)
        {
            return ArrayListRival[RaceClass].Count > 0;
        }

        /// <summary>
        /// GetRaceFish.
        /// </summary>
        public PartyBagSlot GetRival(int RaceClass, int RivalNumber)
        {
            return ArrayListRival[RaceClass][RivalNumber];
        }
    }
}
