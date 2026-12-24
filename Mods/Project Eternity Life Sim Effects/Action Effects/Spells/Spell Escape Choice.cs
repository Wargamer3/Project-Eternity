namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user chooses which of the held creatures the spell lets Escape.
    public sealed class SpellEscapeChoice : ChosenCreatureSequence
    {
        private readonly PlayerCharacter SpellUser;
        private readonly string SpellUserSkillNames;
        private readonly string CooldownKey;

        public SpellEscapeChoice(Skirmish Fight, SpellTargetChoice Choice, string SpellUserSkillNames, string CooldownKey)
            : base(Fight, Choice)
        {
            SpellUser = Choice.Chooser;
            this.SpellUserSkillNames = SpellUserSkillNames;
            this.CooldownKey = CooldownKey;
        }

        protected override EncounterSequence CreateSequenceFor(PlayerCharacter ChosenCreature)
        {
            return new GrantedEscape(SpellUser.Combat.CombatEncounter, ChosenCreature, SpellUser, SpellUserSkillNames, CooldownKey);
        }
    }
}
