using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The statistics a companion takes from its master instead of its own attributes and proficiencies, such as a familiar's saves and AC.
    // The unlockables of the companion's class set them again on every pass.
    public sealed class CharacterMasterStatistics
    {
        public const string ArmorClassName = "AC";

        private readonly PlayerCharacter Owner;
        private readonly Dictionary<string, MasterStatistic> DicMasterStatisticByName;

        public CharacterMasterStatistics(PlayerCharacter Owner)
        {
            this.Owner = Owner;
            DicMasterStatisticByName = new Dictionary<string, MasterStatistic>();
        }

        public void ClearMasterStatistics()
        {
            DicMasterStatisticByName.Clear();
        }

        public void SetMasterStatistic(string StatisticName, MasterStatistic FollowedStatistic)
        {
            DicMasterStatisticByName[StatisticName] = FollowedStatistic;
        }

        public bool HasMasterStatistic(string StatisticName)
        {
            return DicMasterStatisticByName.ContainsKey(StatisticName);
        }

        // The master's own value of the statistic, such as its Fortitude, or the companion's level plus the bonus,
        // or plus the master's spellcasting attribute modifier when it is higher.
        public int GetMasterStatisticValue(string StatisticName)
        {
            MasterStatistic FollowedStatistic = DicMasterStatisticByName[StatisticName];
            PlayerCharacter Master = Owner.Combat.Owner;
            if (FollowedStatistic.Source == MasterStatistic.Sources.MasterValue)
            {
                if (StatisticName == ArmorClassName)
                {
                    return Master.Combat.AC;
                }

                return Master.DicProficiencyLevelByName[StatisticName].GetValue() + Master.GetProficiencyItemBonus(StatisticName);
            }

            int Bonus = FollowedStatistic.LevelBonus;
            if (FollowedStatistic.UsesSpellcastingAttribute && Master.Combat.HasSpellcastingSources())
            {
                int SpellcastingModifier = Master.Combat.GetHighestSpellcastingAttributeModifier();
                if (SpellcastingModifier > Bonus)
                {
                    Bonus = SpellcastingModifier;
                }
            }

            return Owner.Level + Bonus;
        }

        // Replaces the combat scores computed from the companion's own attributes with the ones that follow the master.
        public void WriteCombatScores()
        {
            foreach (string StatisticName in DicMasterStatisticByName.Keys)
            {
                int Value = GetMasterStatisticValue(StatisticName);
                switch (StatisticName)
                {
                    case ArmorClassName:
                        Owner.Combat.AC = Value;
                        Owner.Combat.PrintedArmor = true;
                        break;

                    case "Perception":
                        Owner.Combat.Perception = Value;
                        break;

                    case "Fortitude":
                        Owner.Combat.Fortitude = Value;
                        break;

                    case "Reflex":
                        Owner.Combat.Reflex = Value;
                        break;

                    case "Will":
                        Owner.Combat.Will = Value;
                        break;

                    case "Athletics":
                        Owner.Combat.Athletics = Value;
                        break;
                }
            }
        }
    }
}
