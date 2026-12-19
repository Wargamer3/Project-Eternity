using System;
using System.Globalization;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The weapons a depot draws from in a race, one distribution per rank: rank 0 for the leader up to the last rank for the ships farthest behind.
    /// The race starts with the intense weapons cut by the starting decrease factor; increasing them gives back their full weights.
    /// A velocity race reads its own distributions, like the native Velocity_Distribution; the other modes read the race ones.
    /// A training event can read others in their place, for the player and for the bots, as FIWeaponDistribution.Initialize gives the player
    /// PlayerWeaponDistribution and the bots AIWeaponDistribution when the tutorial profile uses custom distributions.
    /// </summary>
    public class WeaponDistribution
    {
        public const int RankCount = 16;
        private const string DistributionsIniPath = "Content/Racing/Racing Weapon Distributions.ini";
        private const string SettingsHeader = "Settings";
        private const string RaceRankHeader = "Race Rank";
        private const string VelocityRankHeader = "Velocity Rank";

        private readonly IniFile DistributionsIni;
        private readonly RacingWeaponSettings WeaponSettings;
        private readonly string RankHeader;
        private readonly List<WeaponRankDistribution> ListRankDistribution;

        /// <summary>
        /// The rank header names the sections of the distribution, each followed by its rank from 1.
        /// </summary>
        public WeaponDistribution(RacingWeaponSettings WeaponSettings, string RankHeader)
        {
            this.WeaponSettings = WeaponSettings;
            this.RankHeader = RankHeader;

            DistributionsIni = IniFile.ReadFromFile(DistributionsIniPath);
            ListRankDistribution = new List<WeaponRankDistribution>();

            float StartingDecreaseFactor = float.Parse(DistributionsIni.ReadField(SettingsHeader, "StartingDecreaseFactor"), CultureInfo.InvariantCulture);
            FillRankDistributions(StartingDecreaseFactor);
        }

        public void IncreaseIntenseWeapons()
        {
            FillRankDistributions(1f);
        }

        private void FillRankDistributions(float IntenseWeightFactor)
        {
            ListRankDistribution.Clear();

            for (int R = 0; R < RankCount; ++R)
            {
                Dictionary<string, string> DicWeightByWeaponName = DistributionsIni.ReadHeader(RankHeader + (R + 1));
                ListRankDistribution.Add(new WeaponRankDistribution(DicWeightByWeaponName, WeaponSettings, IntenseWeightFactor));
            }
        }

        /// <summary>
        /// The rank header of the race mode's own distribution.
        /// </summary>
        public static string GetRankHeader(RacingMap.RaceModes RaceMode)
        {
            if (RaceMode == RacingMap.RaceModes.Velocity)
            {
                return VelocityRankHeader;
            }

            return RaceRankHeader;
        }

        public RacingWeapon.WeaponTypes PickWeapon(int RankIndex, Random WeaponRandom)
        {
            return ListRankDistribution[RankIndex].PickWeapon(WeaponRandom);
        }
    }
}
