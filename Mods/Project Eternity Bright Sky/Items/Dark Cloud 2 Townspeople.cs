using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The townspeople who can join the party (LoadNPCCfg: npc1.cfg, the English names): the NPC_INFO lines the game's party selector lists
    /// (debug_flag set, Cedric to Granny Rosa), in their order.
    /// </summary>
    public class DarkCloud2Townspeople
    {
        public const string FileName = "npc1.cfg";

        public readonly List<DarkCloud2Townsperson> ListTownsperson;

        /// <summary>
        /// The names of everyone, those who never join the party too.
        /// </summary>
        private readonly Dictionary<int, string> DicNameByNumber;

        public DarkCloud2Townspeople(List<string> ListLoadError)
        {
            ListTownsperson = new List<DarkCloud2Townsperson>();
            DicNameByNumber = new Dictionary<int, string>();
            string FilePath = BrightSky2Content.DataPath + FileName;
            if (!File.Exists(FilePath))
            {
                ListLoadError.Add("Missing " + FilePath);
                return;
            }

            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(FilePath))))
            {
                if (ActiveStatement.Tag == "NPC_INFO")
                {
                    DicNameByNumber[ActiveStatement.GetInteger(0)] = ActiveStatement.GetText(1);
                }

                if (ActiveStatement.Tag != "NPC_INFO" || ActiveStatement.ListArgument.Count < 11 || ActiveStatement.GetInteger(10) == 0)
                {
                    continue;
                }

                DarkCloud2Townsperson NewTownsperson = new DarkCloud2Townsperson(ActiveStatement.GetInteger(0), ActiveStatement.GetText(1),
                    ActiveStatement.GetText(2));
                NewTownsperson.ServiceCount = ActiveStatement.GetInteger(3);
                NewTownsperson.AbilityNumber = ActiveStatement.GetInteger(4);
                NewTownsperson.MaximumPoints = ActiveStatement.GetInteger(5);
                for (int A = 0; A < DarkCloud2Townsperson.AbilityCount; ++A)
                {
                    NewTownsperson.ArrayAbilityCost[A] = ActiveStatement.GetInteger(6 + A);
                }

                ListTownsperson.Add(NewTownsperson);
            }
        }

        /// <summary>
        /// GetNPCName: empty for a number without anyone.
        /// </summary>
        public string GetName(int Number)
        {
            string Name;
            if (DicNameByNumber.TryGetValue(Number, out Name))
            {
                return Name;
            }

            return string.Empty;
        }

        /// <summary>
        /// GetPartyNPCData: the townsperson of that number, or null.
        /// </summary>
        public DarkCloud2Townsperson GetTownsperson(int Number)
        {
            foreach (DarkCloud2Townsperson ActiveTownsperson in ListTownsperson)
            {
                if (ActiveTownsperson.Number == Number)
                {
                    return ActiveTownsperson;
                }
            }

            return null;
        }
    }
}
