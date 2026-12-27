namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// How a creature with springy legs helps an ally beside it that attempts a High Jump or a Long Jump, with its reaction. The rules read a check at once: it does so
    /// without being asked, as for the reroll of a check.
    /// </summary>
    public sealed class JumpBoost
    {
        private const int ReachFeet = 5;

        private readonly string ReactionName;
        private readonly string SkillName;
        // How much farther a successful jump goes, up or forward.
        public readonly int HighFeet;
        public readonly int LongFeet;

        public JumpBoost(string ReactionName, string SkillName, int HighFeet, int LongFeet)
        {
            this.ReactionName = ReactionName;
            this.SkillName = SkillName;
            this.HighFeet = HighFeet;
            this.LongFeet = LongFeet;
        }

        // The circumstance bonus to the check: the rank of the helper in the skill, from 1 for trained to 4 for legendary.
        public int GetCheckBonus(PlayerCharacter Helper)
        {
            switch (Helper.Combat.GetSkillRank(SkillName))
            {
                case Proficiency.ProficiencyRanks.Legendary:
                    return 4;

                case Proficiency.ProficiencyRanks.Master:
                    return 3;

                case Proficiency.ProficiencyRanks.Expert:
                    return 2;

                default:
                    return 1;
            }
        }

        // An ally beside the jumper that has a reaction left spends it to help. Null when none does.
        public static PlayerCharacter SpendHelp(Skirmish Fight, PlayerCharacter Jumper)
        {
            foreach (PlayerCharacter Helper in Fight.Bodies)
            {
                JumpBoost Boost = Helper.Combat.AllyJumpBoost;
                bool CanHelp = Boost != null && Helper != Jumper && Fight.Relations.IsAllied(Helper, Jumper)
                    && CombatFrame.Distance(Helper, Jumper) <= OverworldEncounter.GetReachUnits(Helper, Jumper, ReachFeet);
                if (CanHelp && Fight.HasReaction(Helper, Boost.ReactionName) && Fight.SpendReaction(Helper, Boost.ReactionName))
                {
                    Fight.Report(new CombatLogLine().AddCombatant(Helper).AddText(" uses ").AddAction(Boost.ReactionName).AddText(" to help ").AddCombatant(Jumper).AddText(" jump."));
                    return Helper;
                }
            }

            return null;
        }
    }
}
