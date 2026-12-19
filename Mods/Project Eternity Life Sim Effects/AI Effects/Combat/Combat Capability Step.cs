namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Activates a capability the AI chose: stores the choice in the owner's activation context, then lets each effect of the capability queue its own step.
    /// The turn ends when no effect queues a step.
    /// </summary>
    public sealed class CombatCapabilityStep : CombatTurnStep
    {
        private readonly CharacterCapability ChosenCapability;
        private readonly PlayerCharacter Target;
        private readonly Weapon ChosenWeapon;

        public CombatCapabilityStep(PlayerCharacter Owner, OverworldEncounter Encounter, CharacterCapability ChosenCapability, PlayerCharacter Target, Weapon ChosenWeapon)
            : base("UseCapability", Owner, Encounter)
        {
            this.ChosenCapability = ChosenCapability;
            this.Target = Target;
            this.ChosenWeapon = ChosenWeapon;
        }

        protected override bool UseTurnAction()
        {
            LifeSimCharacterParams OwnerParams = Owner.SharedMapContex;
            OwnerParams.ActivationContext.ActivatedAction = ChosenCapability;
            OwnerParams.ActivationContext.User = Owner;
            OwnerParams.ActivationContext.Target = Target;
            OwnerParams.ActivationContext.Weapon = ChosenWeapon;

            int StepCountBeforeActivation = Owner.Orders.ListCurrentAIObjectiveStep.Count;
            ChosenCapability.Init(OwnerParams);
            foreach (ActionEffect ActiveEffect in ChosenCapability.ListActionEffect)
            {
                ActiveEffect.ActivateAutomatedAction();
            }

            return Owner.Orders.ListCurrentAIObjectiveStep.Count > StepCountBeforeActivation;
        }

        protected override AutomatedAction Copy()
        {
            return new CombatCapabilityStep(Owner, Encounter, ChosenCapability, Target, ChosenWeapon);
        }
    }
}
