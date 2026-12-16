using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The cards a board gives at the end of a match.
    /// Each card is drawn from a category picked with the weights, out of 100. Each rank receives a number of Normal, Strange and Rare cards.
    /// </summary>
    public class BoardCardReward
    {
        public enum RewardCategories
        {
            NeutralCreature,
            FireCreature,
            WaterCreature,
            EarthCreature,
            AirCreature,
            MultiElementCreature,
            Weapon,
            Armor,
            Tool,
            Scroll,
            SingleFlash,
            MultiFlash,
            SingleEnchant,
            MultiEnchant,
            //Cards that no category draws. They can still be given as a card the player doesn't own.
            None
        }

        public const int TotalWeight = 100;

        public Dictionary<RewardCategories, byte> DicWeightByCategory;
        public List<RankCardQuota> ListRankQuota;//The quota of a rank is at the rank minus one.

        /// <summary>The weights and quotas of the multiplayer boards.</summary>
        public BoardCardReward()
        {
            DicWeightByCategory = new Dictionary<RewardCategories, byte>();
            DicWeightByCategory.Add(RewardCategories.NeutralCreature, 12);
            DicWeightByCategory.Add(RewardCategories.FireCreature, 9);
            DicWeightByCategory.Add(RewardCategories.WaterCreature, 9);
            DicWeightByCategory.Add(RewardCategories.EarthCreature, 9);
            DicWeightByCategory.Add(RewardCategories.AirCreature, 9);
            DicWeightByCategory.Add(RewardCategories.MultiElementCreature, 2);
            DicWeightByCategory.Add(RewardCategories.Weapon, 5);
            DicWeightByCategory.Add(RewardCategories.Armor, 5);
            DicWeightByCategory.Add(RewardCategories.Tool, 6);
            DicWeightByCategory.Add(RewardCategories.Scroll, 2);
            DicWeightByCategory.Add(RewardCategories.SingleFlash, 14);
            DicWeightByCategory.Add(RewardCategories.MultiFlash, 6);
            DicWeightByCategory.Add(RewardCategories.SingleEnchant, 11);
            DicWeightByCategory.Add(RewardCategories.MultiEnchant, 1);

            ListRankQuota = new List<RankCardQuota>();
            ListRankQuota.Add(new RankCardQuota(5, 3, 1));
            ListRankQuota.Add(new RankCardQuota(2, 2, 1));
            ListRankQuota.Add(new RankCardQuota(2, 1, 0));
            ListRankQuota.Add(new RankCardQuota(1, 1, 0));
        }

        public BoardCardReward(BinaryReader BR)
        {
            int DicWeightByCategoryCount = BR.ReadInt32();
            DicWeightByCategory = new Dictionary<RewardCategories, byte>(DicWeightByCategoryCount);
            for (int C = 0; C < DicWeightByCategoryCount; C++)
            {
                RewardCategories RewardCategory = (RewardCategories)BR.ReadByte();
                DicWeightByCategory.Add(RewardCategory, BR.ReadByte());
            }

            int ListRankQuotaCount = BR.ReadInt32();
            ListRankQuota = new List<RankCardQuota>(ListRankQuotaCount);
            for (int R = 0; R < ListRankQuotaCount; R++)
            {
                ListRankQuota.Add(new RankCardQuota(BR));
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(DicWeightByCategory.Count);
            foreach (KeyValuePair<RewardCategories, byte> ActiveCategoryWeight in DicWeightByCategory)
            {
                BW.Write((byte)ActiveCategoryWeight.Key);
                BW.Write(ActiveCategoryWeight.Value);
            }

            BW.Write(ListRankQuota.Count);
            foreach (RankCardQuota ActiveRankQuota in ListRankQuota)
            {
                ActiveRankQuota.Save(BW);
            }
        }
    }
}
