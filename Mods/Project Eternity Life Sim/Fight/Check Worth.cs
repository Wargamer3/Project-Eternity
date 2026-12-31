using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the result of a check with a trait is worth to its user besides what the action does, as the panache it gains from it: how the AI knows it wants that result.
    public sealed class CheckWorth
    {
        public readonly string TraitName;
        // The condition the result gives: the check is worth nothing more to a creature that has it already.
        public readonly string ConditionName;
        // The degrees that give it, separated by |.
        public readonly string Degrees;
        // In average damage.
        public readonly int Damage;

        public CheckWorth(string TraitName, string ConditionName, string Degrees, int Damage)
        {
            this.TraitName = TraitName;
            this.ConditionName = ConditionName;
            this.Degrees = Degrees;
            this.Damage = Damage;
        }

        public int GetAIDamage(PlayerCharacter CheckUser, string ActionName, AIDegreeOdds Odds)
        {
            if (CheckUser.Combat.FindCondition(ConditionName) != null || !CheckUser.Combat.CheckTraits.Has(ActionName, TraitName))
            {
                return 0;
            }

            int WantedNaturals = 0;
            foreach (string Degree in Degrees.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                WantedNaturals += Odds.GetNaturals(Enum.Parse<StrikeDegree>(Degree));
            }

            return Damage * WantedNaturals / AIDegreeOdds.NaturalCount;
        }
    }
}
