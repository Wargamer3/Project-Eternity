namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Enters the stance the AI chose through a capability that pays for it without a Focus Point.
    /// </summary>
    public sealed class CombatFreeStanceStep : CombatTurnStep
    {
        private readonly CharacterCapability PayingCapability;
        private readonly CharacterCapability StanceCapability;
        private readonly string CooldownKey;
        private readonly int CooldownMinutes;

        public CombatFreeStanceStep(PlayerCharacter Owner, OverworldEncounter Encounter, CharacterCapability PayingCapability, CharacterCapability StanceCapability, string CooldownKey,
            int CooldownMinutes)
            : base("FreeStance", Owner, Encounter)
        {
            this.PayingCapability = PayingCapability;
            this.StanceCapability = StanceCapability;
            this.CooldownKey = CooldownKey;
            this.CooldownMinutes = CooldownMinutes;
        }

        protected override bool UseTurnAction()
        {
            return FreeFocusStanceEffect.EnterFreeStance(Encounter, Owner, PayingCapability, StanceCapability, CooldownKey, CooldownMinutes);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatFreeStanceStep(Owner, Encounter, PayingCapability, StanceCapability, CooldownKey, CooldownMinutes);
        }
    }
}
