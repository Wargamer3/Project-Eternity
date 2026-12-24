namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell that granted an action has less time left once the action is used, and ends when it has none.
    public sealed class GrantingSpellShortening : EncounterSequence
    {
        private readonly ActiveSpell GrantingSpell;
        private readonly int Rounds;

        public GrantingSpellShortening(ActiveSpell GrantingSpell, int Rounds)
        {
            this.GrantingSpell = GrantingSpell;
            this.Rounds = Rounds;
        }

        public override void PlayStages()
        {
            GrantingSpell.RoundsLeft -= Rounds;
            if (GrantingSpell.RoundsLeft <= 0)
            {
                GrantingSpell.SpellUser.ActiveSpells.EndSpell(GrantingSpell);
            }

            IsComplete = true;
        }
    }
}
