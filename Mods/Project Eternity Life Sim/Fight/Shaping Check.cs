namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The skill check a creature makes as it shapes its next spell, against the standard DC of its own level, as a flourish that makes a song last. The spell reads its result.
    public sealed class ShapingCheck
    {
        private readonly string Skill;
        private readonly bool ReturnsFocusOnFailure;

        public ShapingCheck(string Skill, bool ReturnsFocusOnFailure)
        {
            this.Skill = Skill;
            this.ReturnsFocusOnFailure = ReturnsFocusOnFailure;
        }

        public StrikeDegree Roll(Skirmish Fight, PlayerCharacter SpellUser, int Natural)
        {
            int Modifier = SpellUser.Combat.GetSkillCheckModifier(Skill);
            StrikeDegree Degree = FightRoll.RollCheck(SpellUser, CheckEvent.CheckKinds.Skill, Skill, Natural, Modifier, SpellUser.Combat.CircumstancePenalty(Skill),
                CounteractRules.GetLevelDifficulty(SpellUser.Level));
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" rolled ").AddAction(Skill).AddText(": ").AddDegree(Degree).AddText("."));
            if (Degree < StrikeDegree.Success && ReturnsFocusOnFailure)
            {
                SpellUser.Combat.Focus.RecoverPoints(1);
            }

            return Degree;
        }
    }
}
