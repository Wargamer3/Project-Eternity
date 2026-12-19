namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Enters the stance the AI chose through Qi Center, which pays for it without a Focus Point.
    /// </summary>
    public sealed class CombatQiCenterStep : CombatTurnStep
    {
        private readonly CharacterCapability QiCenterCapability;
        private readonly CharacterCapability StanceCapability;
        private readonly string CooldownKey;

        public CombatQiCenterStep(PlayerCharacter Owner, OverworldEncounter Encounter, CharacterCapability QiCenterCapability, CharacterCapability StanceCapability, string CooldownKey)
            : base("QiCenter", Owner, Encounter)
        {
            this.QiCenterCapability = QiCenterCapability;
            this.StanceCapability = StanceCapability;
            this.CooldownKey = CooldownKey;
        }

        protected override bool UseTurnAction()
        {
            return QiCenterEffect.EnterQiCenterStance(Encounter, Owner, QiCenterCapability, StanceCapability, CooldownKey);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatQiCenterStep(Owner, Encounter, QiCenterCapability, StanceCapability, CooldownKey);
        }
    }
}
