using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The sounds a story event loads, by the numbers its script keeps them under (sndLoadSound's result): its own bank of the sound table's row
    /// (CScene::GetDefEventSeFile), or a bank by its file.
    /// </summary>
    public static class StoryEventSoundBanks
    {
        private const int FirstBankId = 1000;

        /// <summary>
        /// The event banks of the boss rooms' and the town's scenes (MAP_index.txt) and the ones its scripts name.
        /// </summary>
        private static readonly int[] ArraySoundRow = { 1810, 1813, 1816, 1819, 1822, 1825, 1828, 1831, 1222, 1225, 1228, 1231, 1237, 1240, 1243,
            1246, 1804, 1807, 1837, 2800, 2803, 2806, 2809, 2812, 2815, 2818, 2821, 2824, 2827, 2830, 2833, 2836, 2841, 2200, 2203, 2206, 2209, 2211,
            2223, 2214, 2217, 2220, 2226, 2229, 2231, 2234, 2238, 2239, 2500, 2503, 2506, 2509, 2511, 2514, 2517,
            3200, 3203, 3206, 3209, 3211, 3214, 3217, 3220, 3223, 3500, 3503, 3506, 3509, 3511, 3514, 3800, 3801, 3803, 3806, 3809, 3811, 3814, 3817, 3820, 3823,
            3826, 3829, 3831, 3833, 3836, 3839, 3841, 3847, 3850, 4801, 1251, 1253, 7803,
            4200, 4203, 4206, 4207, 4209, 4211, 4214, 4215, 4216, 4217, 4220, 4223, 4500, 4503, 4506, 4509, 4511, 4514, 4517, 4520, 4800, 4803, 4806,
            4809, 4811, 4814, 4817, 4820, 4821, 4822, 4826, 4829, 4831 };
        private static readonly string[] ArrayBank = { "EV_100_120", "EV_100_125", "EV_100_130", "EV_100_135", "EV_100_136", "EV_100_137", "EV_100_140",
            "EV_100_145", "EV_000_135", "EV_000_140", "EV_000_145", "EV_000_150", "EV_100_137", "EV_000_155", "EV_000_160", "EV_000_160", "EV_100_110", "EV_100_115",
            "EV_100_155", "EV_110_100", "EV_110_105", "EV_110_110", "EV_110_115", "EV_110_120", "EV_110_125", "EV_010_130", "EV_010_140", "EV_110_130",
            "EV_110_135", "EV_110_140", "EV_110_145", "EV_110_150", "EV_110_160", "EV_300_100", "EV_010_100", "EV_010_105",
            "EV_010_110", "EV_010_115", "EV_010_125", "EV_010_120", "EV_010_125", "EV_010_125", "EV_010_135", "EV_010_135", "EV_010_135", "EV_010_135", "EV_010_141",
            "EV_010_141", "EV_010_145", "EV_010_150", "EV_010_155", "EV_010_160", "EV_010_165", "EV_010_165", "EV_010_180",
            "EV_015_100", "EV_015_105", "EV_015_110", "EV_015_115", "EV_015_115", "EV_015_130", "EV_015_135", "EV_015_155", "EV_015_140", "EV_015_120",
            "EV_015_125", "EV_015_145", "EV_015_150", "EV_015_155", "EV_015_160", "EV_115_100", "EV_115_100", "EV_115_105", "EV_115_110", "EV_115_115",
            "EV_115_120", "EV_115_125", "EV_115_130", "EV_115_135", "EV_115_140", "EV_115_145", "EV_115_150", "EV_115_155", "EV_115_156", "EV_115_157",
            "EV_115_158", "EV_115_160", "EV_115_160", "EV_115_165", "EV_120_100", "EV_000_170", "EV_000_175", "EV_030_100",
            "EV_020_100", "EV_020_105", "EV_020_110", "EV_020_110", "EV_120_105", "EV_120_120", "EV_120_140", "EV_120_140", "EV_120_140",
            "EV_120_140", "EV_020_130", "EV_020_135", "EV_020_115", "EV_020_120", "EV_020_125", "EV_020_130", "EV_020_140", "EV_020_145",
            "EV_020_150", "EV_020_155", "EV_120_100", "EV_120_105", "EV_120_110", "EV_120_115", "EV_120_120", "EV_120_125", "EV_120_130",
            "EV_120_135", "EV_120_135", "EV_120_135", "EV_120_145", "EV_120_150", "EV_120_155",
            "sp_040", "EV_200_000", "sp_030", "sp_006", "CH_040", "sp_014", "sp_028",
            "sp_031", "sp_050", "EN_281", "sp_044", "sp_013", "sp_018", "sp_019", "sp_043", "sp_032", "sp_000", "sp_010", "sp_011",
            "EN_283", "EN_900", "sp_033", "sp_034", "sp_041", "EN_284", "EN_360" };

        /// <summary>
        /// The number of a row's bank, 0 for a row the mod does not have.
        /// </summary>
        public static int GetRowBankId(int SoundRow)
        {
            int Row = Array.IndexOf(ArraySoundRow, SoundRow);
            if (Row < 0)
            {
                return 0;
            }

            return FirstBankId + Row;
        }

        public static int GetFileBankId(string BankPath)
        {
            string BankName = BankPath.Substring(BankPath.LastIndexOf('/') + 1).Replace(".snd", string.Empty);
            int Bank = Array.IndexOf(ArrayBank, BankName);
            if (Bank < 0)
            {
                return 0;
            }

            return FirstBankId + Bank;
        }

        /// <summary>
        /// The bank of a number, or an empty name.
        /// </summary>
        public static string GetBank(int BankId)
        {
            int Bank = BankId - FirstBankId;
            if (Bank < 0 || Bank >= ArrayBank.Length)
            {
                return string.Empty;
            }

            return ArrayBank[Bank];
        }
    }
}
