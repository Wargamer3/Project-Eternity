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
        // The section of a barrier the capability is used on instead of a creature. Null for none.
        private readonly BarrierSectionTarget TargetSection;

        public CombatCapabilityStep(PlayerCharacter Owner, OverworldEncounter Encounter, CharacterCapability ChosenCapability, PlayerCharacter Target, Weapon ChosenWeapon)
            : this(Owner, Encounter, ChosenCapability, Target, ChosenWeapon, null)
        {
        }

        // A capability used on a section of a spell's barrier, as a spell cast at a wall to break it.
        public CombatCapabilityStep(PlayerCharacter Owner, OverworldEncounter Encounter, CharacterCapability ChosenCapability, BarrierSectionTarget TargetSection)
            : this(Owner, Encounter, ChosenCapability, null, null, TargetSection)
        {
        }

        private CombatCapabilityStep(PlayerCharacter Owner, OverworldEncounter Encounter, CharacterCapability ChosenCapability, PlayerCharacter Target, Weapon ChosenWeapon,
            BarrierSectionTarget TargetSection)
            : base("UseCapability", Owner, Encounter)
        {
            this.ChosenCapability = ChosenCapability;
            this.Target = Target;
            this.ChosenWeapon = ChosenWeapon;
            this.TargetSection = TargetSection;
        }

        protected override bool UseTurnAction()
        {
            LifeSimCharacterParams OwnerParams = Owner.SharedMapContex;
            OwnerParams.ActivationContext.ActivatedAction = ChosenCapability;
            OwnerParams.ActivationContext.User = Owner;
            OwnerParams.ActivationContext.Target = Target;
            OwnerParams.ActivationContext.Weapon = ChosenWeapon;
            OwnerParams.ActivationContext.TargetSection = TargetSection;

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
            return new CombatCapabilityStep(Owner, Encounter, ChosenCapability, Target, ChosenWeapon, TargetSection);
        }
    }
}
