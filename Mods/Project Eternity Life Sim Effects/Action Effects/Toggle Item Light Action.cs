namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The lighting of an item in an encounter, or its putting out, whose cost is paid.
    public sealed class ToggleItemLightAction : EncounterWatchedAction
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter LightCarrier;
        private readonly CharacterCapability Capability;

        public ToggleItemLightAction(OverworldEncounter Encounter, PlayerCharacter LightCarrier, CharacterCapability Capability)
            : base(Encounter, LightCarrier, Capability)
        {
            Fight = Encounter.Fight;
            this.LightCarrier = LightCarrier;
            this.Capability = Capability;
        }

        protected override void TakeEffect()
        {
            Item ToggledCopy = LightCarrier.Inventory.ToggleLight(Capability.SourceItem);
            Fight.Report(new CombatLogLine().AddCombatant(LightCarrier).AddText(ToggleItemLightEffect.GetResultText(ToggledCopy)).AddAction(ToggledCopy.Name).AddText("."));
        }
    }
}
