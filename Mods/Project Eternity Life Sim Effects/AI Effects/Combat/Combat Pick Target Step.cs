namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The owner goes after the hostile it chose from now on.
    /// </summary>
    public sealed class CombatPickTargetStep : LifeSimStep
    {
        private readonly PlayerCharacter Target;

        public CombatPickTargetStep(PlayerCharacter Owner, PlayerCharacter Target)
            : base("PickTarget", Owner, 0d)
        {
            this.Target = Target;
        }

        protected override void OnFinished()
        {
            Owner.Combat.Tactics.OrderFocus(Target);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatPickTargetStep(Owner, Target);
        }
    }
}
