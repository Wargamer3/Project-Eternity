using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// What a favorite creature did with its points. A step or an ability can be taken back, and its points serve again.
    /// </summary>
    public sealed class FavoriteGrowth
    {
        // One point for each step.
        public const int StatStep = 5;
        // No creature of the boards starts with more.
        public const int HighestStat = 80;
        public const int MaximumAbilityCount = 2;
        // What the creatures without ability pay for the same difference.
        public const int GoldPerSTStep = 5;
        public const int GoldPerHPStep = 10;
        // What a step gives to the creature in the fights of the world, where its Hit Points are counted another way.
        public const int WorldDamagePerSTStep = 1;
        public const int WorldHPPerHPStep = 5;

        public readonly List<FavoriteAbility> ListAbility;
        public int STStepCount;
        public int HPStepCount;

        public FavoriteGrowth()
        {
            ListAbility = new List<FavoriteAbility>();
        }

        public FavoriteGrowth(BinaryReader BR)
        {
            STStepCount = BR.ReadInt32();
            HPStepCount = BR.ReadInt32();
            int AbilityCount = BR.ReadInt32();
            ListAbility = new List<FavoriteAbility>(AbilityCount);
            for (int A = 0; A < AbilityCount; A++)
            {
                ListAbility.Add(FavoriteAbilities.GetAbility(BR.ReadString()));
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(STStepCount);
            BW.Write(HPStepCount);
            BW.Write(ListAbility.Count);
            foreach (FavoriteAbility LearnedAbility in ListAbility)
            {
                BW.Write(LearnedAbility.Name);
            }
        }

        public void Clear()
        {
            STStepCount = 0;
            HPStepCount = 0;
            ListAbility.Clear();
        }

        public int GetAddedST()
        {
            return STStepCount * StatStep;
        }

        public int GetAddedHP()
        {
            return HPStepCount * StatStep;
        }

        public int GetWorldDamage()
        {
            return STStepCount * WorldDamagePerSTStep;
        }

        public int GetWorldHP()
        {
            return HPStepCount * WorldHPPerHPStep;
        }

        public int GetAddedGold()
        {
            int AddedGold = STStepCount * GoldPerSTStep + HPStepCount * GoldPerHPStep;
            foreach (FavoriteAbility LearnedAbility in ListAbility)
            {
                AddedGold += LearnedAbility.GoldCost;
            }

            return AddedGold;
        }

        public int GetSpentPoints()
        {
            int SpentPoints = STStepCount + HPStepCount;
            foreach (FavoriteAbility LearnedAbility in ListAbility)
            {
                SpentPoints += LearnedAbility.PointCost;
            }

            return SpentPoints;
        }
    }
}
