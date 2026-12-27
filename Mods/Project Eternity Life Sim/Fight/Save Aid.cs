using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The circumstance bonus a reaction gives the save that triggered it when the check of that reaction has a result, as an ally that shows how to twist away.
    public sealed class SaveAid
    {
        private readonly SaveReaction HelpingReaction;
        private readonly string When;
        private readonly int CircumstanceBonus;

        public SaveAid(SaveReaction HelpingReaction, string When, int CircumstanceBonus)
        {
            this.HelpingReaction = HelpingReaction;
            this.When = When;
            this.CircumstanceBonus = CircumstanceBonus;
        }

        public void Apply(StrikeDegree Degree)
        {
            if (!FightRoll.ConditionMatches(When, Degree))
            {
                return;
            }

            if (CircumstanceBonus < 0)
            {
                HelpingReaction.CircumstancePenalty = Math.Max(HelpingReaction.CircumstancePenalty, -CircumstanceBonus);
                return;
            }

            HelpingReaction.CircumstanceBonus = Math.Max(HelpingReaction.CircumstanceBonus, CircumstanceBonus);
        }
    }
}
