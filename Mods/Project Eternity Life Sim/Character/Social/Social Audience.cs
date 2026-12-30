namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How many people someone can talk round at once with an action, by their rank with the skill.
    public sealed class SocialAudience
    {
        public readonly string ActionName;
        private readonly string SkillPath;
        private readonly int TrainedCount;
        private readonly int ExpertCount;
        private readonly int MasterCount;
        private readonly int LegendaryCount;

        public SocialAudience(string ActionName, string SkillPath, int TrainedCount, int ExpertCount, int MasterCount, int LegendaryCount)
        {
            this.ActionName = ActionName;
            this.SkillPath = SkillPath;
            this.TrainedCount = TrainedCount;
            this.ExpertCount = ExpertCount;
            this.MasterCount = MasterCount;
            this.LegendaryCount = LegendaryCount;
        }

        public int GetCount(PlayerCharacter Speaker)
        {
            switch (Speaker.Combat.GetSkillRank(SkillPath))
            {
                case Proficiency.ProficiencyRanks.Legendary:
                    return LegendaryCount;

                case Proficiency.ProficiencyRanks.Master:
                    return MasterCount;

                case Proficiency.ProficiencyRanks.Expert:
                    return ExpertCount;

                default:
                    return TrainedCount;
            }
        }
    }
}
