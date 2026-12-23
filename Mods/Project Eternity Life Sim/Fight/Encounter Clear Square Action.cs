namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An Interact action whose cost is paid, that clears a square of a spell.
    public sealed class EncounterClearSquareAction : EncounterWatchedAction
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Creature;
        private readonly SpellZoneSquareTarget Target;

        public EncounterClearSquareAction(OverworldEncounter Encounter, PlayerCharacter Creature, CharacterCapability Capability, SpellZoneSquareTarget Target)
            : base(Encounter, Creature, Capability)
        {
            Fight = Encounter.Fight;
            this.Creature = Creature;
            this.Target = Target;
        }

        protected override void TakeEffect()
        {
            SpellZoneClearing.ClearByHand(Fight, Creature, Target);
        }
    }
}
