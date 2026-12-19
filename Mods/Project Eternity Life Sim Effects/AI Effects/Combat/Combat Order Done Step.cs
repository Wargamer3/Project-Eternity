namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Ends the one-time order of the owner, so its posture takes over again.
    /// </summary>
    public sealed class CombatOrderDoneStep : LifeSimStep
    {
        public CombatOrderDoneStep(PlayerCharacter Owner)
            : base("OrderDone", Owner, 0d)
        {
        }

        protected override void OnFinished()
        {
            Owner.Combat.Tactics.CompleteOrder();
        }

        protected override AutomatedAction Copy()
        {
            return new CombatOrderDoneStep(Owner);
        }
    }
}
