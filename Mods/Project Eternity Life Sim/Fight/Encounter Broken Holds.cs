namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures that hold another one let it go at once.
    public sealed class EncounterBrokenHolds : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter HeldCreature;

        public EncounterBrokenHolds(Skirmish Fight, PlayerCharacter HeldCreature)
        {
            this.Fight = Fight;
            this.HeldCreature = HeldCreature;
        }

        public override void PlayStages()
        {
            foreach (PlayerCharacter Holder in Fight.Bodies)
            {
                if (HeldCreature.Combat.IsHeldBy(Holder))
                {
                    HeldCreature.Combat.ReleaseGrapple(Holder);
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(HeldCreature).AddText(" breaks free from ").AddCombatant(Holder).AddText("."));
                }
            }

            IsComplete = true;
        }
    }
}
