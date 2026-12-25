namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user chooses which of the held creatures the spell lets Escape.
    public sealed class SpellEscapeChoice : ChosenCreatureSequence
    {
        private readonly PlayerCharacter SpellUser;
        private readonly string SpellUserSkillNames;
        private readonly string CooldownKey;
        private readonly bool IsFreeAction;

        public SpellEscapeChoice(Skirmish Fight, SpellTargetChoice Choice, string SpellUserSkillNames, string CooldownKey, bool IsFreeAction)
            : base(Fight, Choice)
        {
            SpellUser = Choice.Chooser;
            this.SpellUserSkillNames = SpellUserSkillNames;
            this.CooldownKey = CooldownKey;
            this.IsFreeAction = IsFreeAction;
        }

        protected override EncounterSequence CreateSequenceFor(PlayerCharacter ChosenCreature)
        {
            return new GrantedEscape(SpellUser.Combat.CombatEncounter, ChosenCreature, SpellUser, SpellUserSkillNames, CooldownKey, IsFreeAction);
        }
    }
}
