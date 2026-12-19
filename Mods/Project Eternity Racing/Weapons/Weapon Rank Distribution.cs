using System;
using System.Globalization;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The weapons one rank can draw, each with its weight. The weight of an intense weapon is multiplied by the intense weight factor
    /// and its fraction dropped. A weapon left with no weight is never drawn.
    /// </summary>
    public class WeaponRankDistribution
    {
        private readonly List<RacingWeapon.WeaponTypes> ListWeaponType;
        private readonly List<int> ListWeight;
        private readonly int TotalWeight;

        public WeaponRankDistribution(Dictionary<string, string> DicWeightByWeaponName, RacingWeaponSettings WeaponSettings, float IntenseWeightFactor)
        {
            ListWeaponType = new List<RacingWeapon.WeaponTypes>();
            ListWeight = new List<int>();
            TotalWeight = 0;

            foreach (KeyValuePair<string, string> WeaponWeight in DicWeightByWeaponName)
            {
                RacingWeapon.WeaponTypes WeaponType = Enum.Parse<RacingWeapon.WeaponTypes>(WeaponWeight.Key);
                int Weight = int.Parse(WeaponWeight.Value, CultureInfo.InvariantCulture);
                if (WeaponSettings.GetSettings(WeaponType).IsIntense)
                {
                    Weight = (int)(Weight * IntenseWeightFactor);
                }

                if (Weight != 0)
                {
                    ListWeaponType.Add(WeaponType);
                    ListWeight.Add(Weight);
                    TotalWeight += Weight;
                }
            }
        }

        /// <summary>
        /// The draw goes from 1 to the total weight less one, as in the original game, so the last weapon's last unit of weight is never drawn.
        /// </summary>
        public RacingWeapon.WeaponTypes PickWeapon(Random WeaponRandom)
        {
            int Draw = WeaponRandom.Next(TotalWeight - 1) + 1;
            int CumulativeWeight = 0;

            for (int W = 0; W < ListWeight.Count; ++W)
            {
                CumulativeWeight += ListWeight[W];
                if (Draw <= CumulativeWeight)
                {
                    return ListWeaponType[W];
                }
            }

            return ListWeaponType[0];
        }
    }
}
