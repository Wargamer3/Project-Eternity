namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The modifier a battle form gives a skill, such as the Stealth of a mouse.
    public sealed class BattleFormSkill
    {
        public readonly string SkillName;
        public readonly int Modifier;
        // The creature's own modifier is used instead when it is higher.
        public readonly bool KeepsHigherModifier;

        public BattleFormSkill(string SkillName, int Modifier, bool KeepsHigherModifier)
        {
            this.SkillName = SkillName;
            this.Modifier = Modifier;
            this.KeepsHigherModifier = KeepsHigherModifier;
        }
    }
}
