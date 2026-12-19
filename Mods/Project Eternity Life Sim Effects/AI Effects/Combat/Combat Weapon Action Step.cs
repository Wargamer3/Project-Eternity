namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Uses a weapon action, such as Disarm or Pick Up, on the weapon the AI chose.
    /// </summary>
    public sealed class CombatWeaponActionStep : CombatTurnStep
    {
        private readonly CharacterCapability WeaponCapability;
        private readonly EncounterWeaponAction ActionRules;
        private readonly EncounterWeaponTarget Selection;

        public CombatWeaponActionStep(PlayerCharacter Owner, OverworldEncounter Encounter, CharacterCapability WeaponCapability, EncounterWeaponAction ActionRules,
            EncounterWeaponTarget Selection)
            : base("WeaponAction", Owner, Encounter)
        {
            this.WeaponCapability = WeaponCapability;
            this.ActionRules = ActionRules;
            this.Selection = Selection;
        }

        protected override bool UseTurnAction()
        {
            return Encounter.UseWeaponAction(Owner, WeaponCapability, ActionRules, Selection);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatWeaponActionStep(Owner, Encounter, WeaponCapability, ActionRules, Selection);
        }
    }
}
