namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of a spell goes back to the moment it was cast: the fight is as it was then, and the spell ends. It ends too when a harmful effect holds its user back.
    public sealed class EncounterMomentReturn : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly ActiveSpell BeaconSpell;

        public EncounterMomentReturn(Skirmish Fight, ActiveSpell BeaconSpell)
        {
            this.Fight = Fight;
            this.BeaconSpell = BeaconSpell;
        }

        public override void PlayStages()
        {
            PlayerCharacter SpellUser = BeaconSpell.SpellUser;
            string ResultText = " can't go back: something holds it to this moment.";
            if (BeaconSpell.Moment.Return(Fight, BeaconSpell))
            {
                ResultText = " goes back to when it cast the spell: nothing that happened since did.";
            }

            SpellUser.ActiveSpells.EndSpell(BeaconSpell);
            Fight.ReportOutcome(new CombatLogLine().AddAction(BeaconSpell.CastSpell.Name).AddText(": ").AddCombatant(SpellUser).AddText(ResultText));
            IsComplete = true;
        }
    }
}
