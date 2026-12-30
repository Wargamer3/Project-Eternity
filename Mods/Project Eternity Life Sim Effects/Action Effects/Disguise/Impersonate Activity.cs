namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Puts on a disguise. The skill is the one used against everyone who looks at it closely.
    public sealed class ImpersonateActivity : TimedActivity
    {
        private readonly string SkillPath;
        private readonly bool IsUsualOne;

        public ImpersonateActivity(string SkillPath, bool IsUsualOne, double Hours)
            : base("Putting on a disguise", Hours)
        {
            this.SkillPath = SkillPath;
            this.IsUsualOne = IsUsualOne;
        }

        public override bool CanGoOn(PlayerCharacter Character)
        {
            return Character.Combat.CombatEncounter == null;
        }

        public override void Complete(PlayerCharacter Character)
        {
            Character.Disguise.Wear(SkillPath, IsUsualOne);
            string News = Character.Name + " looks like someone else. Those who come close can still see through it.";
            Character.Logs.AddLog(News);
            TownLife.ShowMessage(Character, News);
        }
    }
}
