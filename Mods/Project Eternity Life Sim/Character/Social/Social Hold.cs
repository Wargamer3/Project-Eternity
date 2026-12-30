namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How long the people someone talked round with an action go along with it at the most, as a week for those who fear them.
    public sealed class SocialHold
    {
        public readonly string ActionName;
        private readonly string SkillPath;
        private readonly double Hours;
        private readonly double LegendaryHours;

        public SocialHold(string ActionName, string SkillPath, double Hours, double LegendaryHours)
        {
            this.ActionName = ActionName;
            this.SkillPath = SkillPath;
            this.Hours = Hours;
            this.LegendaryHours = LegendaryHours;
        }

        public double GetHours(PlayerCharacter Speaker)
        {
            if (Speaker.Combat.GetSkillRank(SkillPath) == Proficiency.ProficiencyRanks.Legendary)
            {
                return LegendaryHours;
            }

            return Hours;
        }
    }
}
